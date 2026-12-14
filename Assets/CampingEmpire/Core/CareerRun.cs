using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace CampingEmpire.Core
{
    /// <summary>
    /// One simulated career day. Revenue and expense are the journal lines posted that calendar day.
    /// </summary>
    public sealed class CareerDayReport
    {
        public DateTime Date { get; }
        public long RevenueCents { get; }
        public long ExpenseCents { get; }
        public long BankCents { get; }
        public int Arrivals { get; }
        public int Departures { get; }
        public int Bookings { get; }
        public int OccupiedNights { get; }
        public long OpenPayableCents { get; }

        internal CareerDayReport(DateTime date, long revenueCents, long expenseCents, long bankCents, int arrivals,
            int departures, int bookings, int occupiedNights, long openPayableCents)
        {
            Date = date;
            RevenueCents = revenueCents;
            ExpenseCents = expenseCents;
            BankCents = bankCents;
            Arrivals = arrivals;
            Departures = departures;
            Bookings = bookings;
            OccupiedNights = occupiedNights;
            OpenPayableCents = openPayableCents;
        }
    }

    /// <summary>
    /// Harness inputs that are not part of the career scenario. Rent stays on the lease.
    /// </summary>
    public sealed class CareerRunSettings
    {
        public int Nights { get; }
        public int Adults { get; }
        public int Dogs { get; }
        public int DepositBasisPoints { get; }
        public long HoldMinutes { get; }
        public int BaseCandidates { get; }
        public int PriceSensitivity { get; }
        public long BudgetCents { get; }
        public long EnergyCents { get; }
        public long WaterCents { get; }
        public long MaintenanceCents { get; }

        public CareerRunSettings(int nights, int adults, int dogs, int depositBasisPoints, long holdMinutes,
            int baseCandidates, int priceSensitivity, long budgetCents, long energyCents, long waterCents,
            long maintenanceCents)
        {
            if (nights < 1)
                throw new InvalidDataException("Stay length must be positive.");
            if (nights > QuoteSchedule.MaximumNights)
                throw new InvalidDataException("Stay length exceeds the night limit.");
            if (dogs < 0 || energyCents < 0 || waterCents < 0 || maintenanceCents < 0 || priceSensitivity < 0
                || budgetCents < 0 || baseCandidates < 0)
                throw new InvalidDataException("Operating amounts cannot be negative.");
            if (adults < 1)
                throw new InvalidDataException("Party size must be positive.");
            if (adults > DemandSegment.MaximumParty || dogs > DemandSegment.MaximumParty)
                throw new InvalidDataException("Quote party size exceeds the limit.");
            if (depositBasisPoints < 0 || depositBasisPoints > 10_000)
                throw new InvalidDataException("Basis points must be between 0 and 10000.");
            if (holdMinutes <= 0)
                throw new InvalidDataException("Hold duration must be positive.");
            if (baseCandidates > DemandMarket.MaximumCandidates)
                throw new InvalidDataException("Demand exceeds the candidate limit.");

            Nights = nights;
            Adults = adults;
            Dogs = dogs;
            DepositBasisPoints = depositBasisPoints;
            HoldMinutes = holdMinutes;
            BaseCandidates = baseCandidates;
            PriceSensitivity = priceSensitivity;
            BudgetCents = budgetCents;
            EnergyCents = energyCents;
            WaterCents = waterCents;
            MaintenanceCents = maintenanceCents;
        }
    }

    /// <summary>
    /// Thirty-day career harness. Standing costs, check-in and check-out stay here; the world save schema does not change.
    /// </summary>
    public sealed class CareerRun
    {
        public const int MaximumDays = 366;
        private const string Magic = "CampingEmpire.CareerRun";
        private const int OwnQuality = 100_000;
        private const int RivalQuality = 1_000;

        private readonly OpenedCareer career;
        private readonly CareerRunSettings settings;
        private readonly QuoteSchedule schedule;
        private readonly SimulationRandom random;
        private readonly long[] pitchIds;
        private readonly List<CareerDayReport> reports = new List<CareerDayReport>();
        private readonly List<string> inHouse = new List<string>();
        private readonly List<string> booked = new List<string>();
        private readonly HashSet<string> departed = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> depositEvents = new Dictionary<string, string>(StringComparer.Ordinal);
        private long unpaidCents;

        private CareerRun(OpenedCareer career, CareerRunSettings settings)
        {
            this.career = career;
            this.settings = settings;
            StandardTariff tariff = career.Scenario.Tariffs;
            schedule = new QuoteSchedule(tariff.PitchNightCents, tariff.AdultCents, 0, 0, tariff.DogCents,
                tariff.PowerCentsPerKwh, tariff.WaterCentsPerCubicMeter, tariff.Season, SeasonCalendar.Meteorological,
                0, 0, 0, new[] { new ChannelRule("direct", 0) }, Array.Empty<DiscountRule>(), new[]
                {
                    new CancellationRule(0, 10_000),
                    new CancellationRule(7, 5_000),
                    new CancellationRule(14, 0)
                });
            random = SimulationRandom.ForSubsystem(career.Seed, RandomStreamId.GuestDemand);
            var pitches = new List<long>();
            foreach (ScenarioParcel parcel in career.Scenario.Parcels)
                pitches.Add(parcel.Id);
            pitches.Sort();
            pitchIds = pitches.ToArray();
            Ledger = Ledger.Open(career);
            Reservations = new ReservationBook(career.Scenario.Epoch, pitchIds, settings.HoldMinutes,
                settings.DepositBasisPoints, "stay");
        }

        public Ledger Ledger { get; }
        public ReservationBook Reservations { get; }
        public int DaysCompleted { get; private set; }
        public ulong RandomState => random.State;
        public long OpenPayableCents => unpaidCents;
        public IReadOnlyList<CareerDayReport> Reports => reports;
        public string ReportHash => ComputeReportHash();

        public static CareerRun Start(OpenedCareer career, CareerRunSettings settings)
        {
            if (career == null)
                throw new ArgumentNullException(nameof(career));
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));
            if (career.Scenario.Epoch.TimeOfDay != TimeSpan.Zero)
                throw new InvalidDataException("Career run starts at local midnight.");
            if (career.Scenario.Parcels.Count == 0)
                throw new InvalidDataException("Reservation book needs a pitch.");

            return new CareerRun(career, settings);
        }

        public void Advance(int days)
        {
            if (days <= 0)
                throw new InvalidDataException("Advance days must be positive.");
            if ((long)DaysCompleted + days > MaximumDays)
                throw new InvalidDataException("Career run exceeds the day limit.");

            for (int i = 0; i < days; i++)
                SimulateDay();
        }

        public byte[] Export()
        {
            using var data = new MemoryStream();
            using (var writer = new BinaryWriter(data, Encoding.UTF8, true))
            {
                writer.Write(Magic);
                writer.Write(1);
                writer.Write(career.Seed);
                writer.Write(DaysCompleted);
                writer.Write(Ledger.Hash);
                writer.Write(Reservations.Hash);
                writer.Write(ReportHash);
                writer.Write(random.State);
                writer.Flush();
                return data.ToArray();
            }
        }

        public static CareerRun Import(OpenedCareer career, CareerRunSettings settings, byte[] checkpoint)
        {
            if (checkpoint == null)
                throw new ArgumentNullException(nameof(checkpoint));

            Checkpoint parsed = Read(checkpoint);
            CareerRun run = Start(career, settings);
            if (parsed.Days > 0)
                run.Advance(parsed.Days);
            if (run.career.Seed != parsed.Seed || run.DaysCompleted != parsed.Days || run.Ledger.Hash != parsed.LedgerHash
                || run.Reservations.Hash != parsed.ReservationHash || run.ReportHash != parsed.ReportHash
                || run.RandomState != parsed.RandomState)
                throw new InvalidDataException("Career checkpoint does not match the replay.");

            return run;
        }

        private void SimulateDay()
        {
            long morning = (long)DaysCompleted * 1440L;
            DateTime today = career.Scenario.Epoch.AddDays(DaysCompleted);
            Reservations.ReleaseExpired(morning);
            int departures = CheckOut(morning, today);
            int bookings = settings.BaseCandidates == 0 ? 0 : Book(morning, today);
            int arrivals = CheckIn(morning, today);
            if (today.Day == 1)
                PostStandingCharges(morning, today);

            long revenue = 0;
            long expense = 0;
            foreach (LedgerEntry entry in Ledger.Entries)
            {
                if (entry.IsReversed || entry.ElapsedMinutes < morning || entry.ElapsedMinutes > morning + 1439L)
                    continue;
                foreach (LedgerLine line in entry.Lines)
                {
                    if (line.Account.Kind == AccountKind.Revenue)
                        revenue = checked(revenue - line.AmountCents);
                    else if (line.Account.Kind == AccountKind.Expense)
                        expense = checked(expense + line.AmountCents);
                }
            }

            reports.Add(new CareerDayReport(today, revenue, expense, Ledger.Balance(LedgerAccount.Bank), arrivals,
                departures, bookings, inHouse.Count, unpaidCents));
            long closeMinute = morning + 1439L;
            Ledger.CloseDay(closeMinute);
            if (today.Day == DateTime.DaysInMonth(today.Year, today.Month))
                Ledger.CloseMonth(closeMinute);
            DaysCompleted++;
        }

        private int CheckOut(long morning, DateTime today)
        {
            int departures = 0;
            var staying = new List<string>();
            foreach (string id in inHouse)
            {
                ReservationRecord record = Reservations.Find(id, morning);
                if (record.Departure != today)
                {
                    staying.Add(id);
                    continue;
                }

                Settle(record, morning);
                departed.Add(id);
                departures++;
            }

            inHouse.Clear();
            inHouse.AddRange(staying);
            return departures;
        }

        private void Settle(ReservationRecord record, long morning)
        {
            long deposited = record.DepositedCents;
            long lodging = record.LodgingCents;
            if (deposited > 0)
            {
                if (!depositEvents.TryGetValue(record.Id, out string depositEvent))
                    throw new InvalidDataException("Reservation deposit is missing.");

                long invoice = checked(lodging - deposited);
                string settlement = "settle:" + record.Id;
                Ledger.SettleDeposit(settlement, morning, depositEvent, deposited, 0, invoice, "stay");
                if (invoice > 0)
                    Ledger.PayInvoice("pay:" + record.Id, morning, settlement, invoice, Tender.Bank);
                return;
            }

            if (lodging <= 0)
                return;

            string invoiceId = "invoice:" + record.Id;
            Ledger.IssueInvoice(invoiceId, morning, "stay", lodging, 0, 0);
            Ledger.PayInvoice("pay:" + record.Id, morning, invoiceId, lodging, Tender.Bank);
        }

        private int Book(long morning, DateTime today)
        {
            ConfirmedQuote quote = schedule.Confirm(new StayRequest(today, today.AddDays(settings.Nights), settings.Adults,
                0, 0, settings.Dogs, 0, 0, "direct", Array.Empty<string>()));
            if (quote.GuestCents <= 0)
                throw new InvalidDataException("Demand prices must be positive.");

            // Harness tuning, not an economy law: equal prices and a large quality gap make the own park the usual choice.
            var segment = new DemandSegment("touring", settings.BaseCandidates, settings.PriceSensitivity, 1,
                settings.BudgetCents, 0, settings.Adults, 0, settings.Dogs > 0, false);
            var offers = new[]
            {
                new DemandOffer("own", true, quote.GuestCents, quote.GuestCents, OwnQuality, 0, 0, 0, 1,
                    DemandSegment.MaximumParty, true, false, true, "direct", 0),
                new DemandOffer("rival", false, quote.GuestCents, quote.GuestCents, RivalQuality, 0, 0, 0, 1,
                    DemandSegment.MaximumParty, true, false, true, "rival", 0)
            };
            DemandDay demand = DemandMarket.Resolve(career.Seed, random, new[] { segment }, offers, DemandFactors.Neutral);
            int bookings = 0;
            for (int i = 0; i < demand.Choices.Count; i++)
            {
                if (demand.Choices[i].Outcome != DemandOutcome.OwnPark)
                    continue;

                long pitch = 0;
                bool free = false;
                for (int p = 0; p < pitchIds.Length; p++)
                {
                    if (!Reservations.IsAvailable(pitchIds[p], quote.Arrival, quote.Departure, morning))
                        continue;
                    pitch = pitchIds[p];
                    free = true;
                    break;
                }

                if (!free)
                    continue;

                string id = "stay:" + DaysCompleted.ToString(CultureInfo.InvariantCulture) + ":"
                    + i.ToString(CultureInfo.InvariantCulture);
                Reservations.Hold(id, morning, quote, new[] { pitch });
                string depositEvent = "deposit:" + id;
                Reservations.Confirm(id, depositEvent, morning, Ledger);
                if (MoneyMath.ScaleBasisPoints(quote.LodgingCents, settings.DepositBasisPoints) > 0)
                    depositEvents.Add(id, depositEvent);
                booked.Add(id);
                bookings++;
            }

            return bookings;
        }

        private int CheckIn(long morning, DateTime today)
        {
            int arrivals = 0;
            foreach (string id in booked)
            {
                if (departed.Contains(id) || inHouse.Contains(id))
                    continue;

                ReservationRecord record = Reservations.Find(id, morning);
                if (record.Status != ReservationStatus.Booked || record.Arrival != today)
                    continue;

                inHouse.Add(id);
                arrivals++;
            }

            return arrivals;
        }

        private void PostStandingCharges(long morning, DateTime today)
        {
            PostCharge(morning, today, "rent", career.Scenario.Lease.MonthlyRentCents);
            PostCharge(morning, today, "energy", settings.EnergyCents);
            PostCharge(morning, today, "water", settings.WaterCents);
            PostCharge(morning, today, "maintenance", settings.MaintenanceCents);
        }

        private void PostCharge(long morning, DateTime today, string name, long amount)
        {
            if (amount == 0)
                return;

            string stamp = today.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            Ledger.Post("charge:" + name + ":" + stamp, morning, new[]
            {
                new LedgerLine(LedgerAccount.Expense(name), amount),
                new LedgerLine(LedgerAccount.Payable, checked(-amount))
            });
            if (Ledger.Balance(LedgerAccount.Bank) < amount)
            {
                unpaidCents = checked(unpaidCents + amount);
                return;
            }

            Ledger.Post("pay:" + name + ":" + stamp, morning, new[]
            {
                new LedgerLine(LedgerAccount.Payable, amount),
                new LedgerLine(LedgerAccount.Bank, checked(-amount))
            });
        }

        private string ComputeReportHash()
        {
            using var data = new MemoryStream();
            using (var writer = new BinaryWriter(data, Encoding.UTF8, true))
            {
                writer.Write(Magic);
                writer.Write(reports.Count);
                foreach (CareerDayReport report in reports)
                {
                    writer.Write(report.Date.Ticks);
                    writer.Write(report.RevenueCents);
                    writer.Write(report.ExpenseCents);
                    writer.Write(report.BankCents);
                    writer.Write(report.Arrivals);
                    writer.Write(report.Departures);
                    writer.Write(report.Bookings);
                    writer.Write(report.OccupiedNights);
                    writer.Write(report.OpenPayableCents);
                }

                writer.Flush();
                using var sha256 = SHA256.Create();
                return BitConverter.ToString(sha256.ComputeHash(data.ToArray())).Replace("-", string.Empty).ToLowerInvariant();
            }
        }

        private static Checkpoint Read(byte[] checkpoint)
        {
            try
            {
                using var data = new MemoryStream(checkpoint, false);
                using var reader = new BinaryReader(data, Encoding.UTF8, true);
                string magic = reader.ReadString();
                if (!string.Equals(magic, Magic, StringComparison.Ordinal))
                    throw new InvalidDataException("Career checkpoint is unreadable.");
                if (reader.ReadInt32() != 1)
                    throw new InvalidDataException("Career checkpoint is unreadable.");

                ulong seed = reader.ReadUInt64();
                int days = reader.ReadInt32();
                if (days < 0 || days > MaximumDays)
                    throw new InvalidDataException("Career checkpoint is unreadable.");

                var parsed = new Checkpoint
                {
                    Seed = seed,
                    Days = days,
                    LedgerHash = reader.ReadString(),
                    ReservationHash = reader.ReadString(),
                    ReportHash = reader.ReadString(),
                    RandomState = reader.ReadUInt64()
                };
                if (data.Position != data.Length)
                    throw new InvalidDataException("Career checkpoint is unreadable.");
                return parsed;
            }
            catch (InvalidDataException)
            {
                throw;
            }
            catch (Exception error)
            {
                throw new InvalidDataException("Career checkpoint is unreadable.", error);
            }
        }

        private struct Checkpoint
        {
            public ulong Seed;
            public int Days;
            public string LedgerHash;
            public string ReservationHash;
            public string ReportHash;
            public ulong RandomState;
        }
    }
}
