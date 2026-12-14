using System;
using System.Collections.Generic;
using System.IO;

namespace CampingEmpire.Core
{
    /// <summary>One night on the reception calendar. A null reservation id is a free pitch.</summary>
    public sealed class ReceptionNight
    {
        public DateTime Date { get; }
        public long PitchId { get; }
        public string ReservationId { get; }

        internal ReceptionNight(DateTime date, long pitchId, string reservationId)
        {
            Date = date;
            PitchId = pitchId;
            ReservationId = reservationId;
        }
    }

    /// <summary>One group stay as the desk last drew it. Money stays on the quote and the journal.</summary>
    public sealed class ReceptionStay
    {
        public string ReservationId { get; }
        public string HouseholdId { get; }
        public long PitchId { get; }
        public DateTime Arrival { get; }
        public DateTime Departure { get; }
        public int Nights { get; }
        public long LodgingCents { get; }
        public long DepositCents { get; }
        public long MeterCents { get; }
        public long DueCents { get; }
        public string KeyId { get; }
        public bool InHouse { get; }
        public bool Departed { get; }

        internal ReceptionStay(string reservationId, string householdId, long pitchId, DateTime arrival, DateTime departure,
            int nights, long lodgingCents, long depositCents, long meterCents, long dueCents, string keyId, bool inHouse,
            bool departed)
        {
            ReservationId = reservationId;
            HouseholdId = householdId;
            PitchId = pitchId;
            Arrival = arrival;
            Departure = departure;
            Nights = nights;
            LodgingCents = lodgingCents;
            DepositCents = depositCents;
            MeterCents = meterCents;
            DueCents = dueCents;
            KeyId = keyId;
            InHouse = inHouse;
            Departed = departed;
        }
    }

    /// <summary>
    /// Books a quoted group, takes the reservation deposit, and settles meters at departure.
    /// The purse is not the journal. Cleaning starts when the sanitary is soiled.
    /// </summary>
    public sealed class ReceptionDesk
    {
        private readonly Ledger ledger;
        private readonly ReservationBook reservations;
        private readonly QuoteSchedule schedule;
        private readonly GuestBook guests;
        private readonly FacilityBoard facilities;
        private readonly string sanitaryId;
        private readonly GuestPitch accessPitch;
        private readonly string channelId;
        private readonly string costCenter;
        private readonly long[] pitches;
        private readonly List<Booking> order = new List<Booking>();
        private readonly Dictionary<string, Booking> byId = new Dictionary<string, Booking>(StringComparer.Ordinal);

        private ReceptionDesk(Ledger ledger, ReservationBook reservations, QuoteSchedule schedule, GuestBook guests,
            FacilityBoard facilities, string sanitaryId, GuestPitch accessPitch, string channelId, string costCenter,
            long[] pitches)
        {
            this.ledger = ledger;
            this.reservations = reservations;
            this.schedule = schedule;
            this.guests = guests;
            this.facilities = facilities;
            this.sanitaryId = sanitaryId;
            this.accessPitch = accessPitch;
            this.channelId = channelId;
            this.costCenter = costCenter;
            this.pitches = pitches;
        }

        public static ReceptionDesk Open(Ledger ledger, ReservationBook reservations, QuoteSchedule schedule, GuestBook guests,
            FacilityBoard facilities, string sanitaryId, GuestPitch accessPitch, string channelId, string costCenter,
            DateTime epoch, IReadOnlyList<long> pitches)
        {
            if (ledger == null)
                throw new ArgumentNullException(nameof(ledger));
            if (reservations == null)
                throw new ArgumentNullException(nameof(reservations));
            if (schedule == null)
                throw new ArgumentNullException(nameof(schedule));
            if (guests == null)
                throw new ArgumentNullException(nameof(guests));
            if (facilities == null)
                throw new ArgumentNullException(nameof(facilities));
            if (sanitaryId == null)
                throw new ArgumentNullException(nameof(sanitaryId));
            if (accessPitch == null)
                throw new ArgumentNullException(nameof(accessPitch));
            if (channelId == null)
                throw new ArgumentNullException(nameof(channelId));
            if (costCenter == null)
                throw new ArgumentNullException(nameof(costCenter));
            if (pitches == null)
                throw new ArgumentNullException(nameof(pitches));
            if (accessPitch.PriceCents != 0)
                throw new InvalidDataException("The reception pitch does not bill the purse.");
            if (!KnownFacility(facilities, sanitaryId))
                throw new InvalidDataException("Unknown facility id.");

            var copy = new long[pitches.Count];
            for (int i = 0; i < copy.Length; i++)
            {
                copy[i] = pitches[i];
                reservations.IsAvailable(copy[i], epoch, epoch.AddDays(1), 0);
            }

            if (copy.Length == 0)
                throw new InvalidDataException("Reservation book needs a pitch.");

            return new ReceptionDesk(ledger, reservations, schedule, guests, facilities, sanitaryId, accessPitch,
                channelId, costCenter, copy);
        }

        public ReceptionStay Find(string reservationId) => Snapshot(Require(reservationId));

        public bool HasKey(string householdId)
        {
            guests.Require(householdId);
            for (int i = 0; i < order.Count; i++)
            {
                Booking stay = order[i];
                if (stay.HouseholdId == householdId && stay.KeyId != null)
                    return true;
            }

            return false;
        }

        public void RequireAccess(string householdId)
        {
            if (!HasKey(householdId))
                throw new InvalidDataException("Guest has no key.");
        }

        public IReadOnlyList<ReceptionNight> Calendar(DateTime from, DateTime until, long nowMinutes)
        {
            QuoteDates.Require(from);
            QuoteDates.Require(until);
            if (until <= from)
                throw new InvalidDataException("Calendar window must cover at least one night.");

            var nights = new List<ReceptionNight>();
            for (int p = 0; p < pitches.Length; p++)
            {
                for (DateTime day = from; day < until; day = day.AddDays(1))
                {
                    if (nights.Count == QuoteSchedule.MaximumNights)
                        throw new InvalidDataException("Calendar exceeds the night limit.");

                    string reservationId = null;
                    for (int i = 0; i < order.Count; i++)
                    {
                        Booking stay = order[i];
                        if (stay.PitchId == pitches[p] && stay.Arrival <= day && day < stay.Departure)
                            reservationId = stay.ReservationId;
                    }

                    bool free = reservations.IsAvailable(pitches[p], day, day.AddDays(1), nowMinutes);
                    if (free)
                        reservationId = null;
                    nights.Add(new ReceptionNight(day, pitches[p], reservationId));
                }
            }

            return nights;
        }

        public ReceptionStay Book(string reservationId, string householdId, long pitchId, DateTime arrival, DateTime departure,
            long nowMinutes)
        {
            if (reservationId == null)
                throw new ArgumentNullException(nameof(reservationId));
            if (!ModIdentity.IsValidId(reservationId) || !ModIdentity.IsValidId("key." + reservationId))
                throw new InvalidDataException("Reservation ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (byId.ContainsKey(reservationId))
                throw new InvalidDataException("Reservation id already exists.");

            GuestHousehold household = guests.Require(householdId);
            for (int i = 0; i < order.Count; i++)
            {
                if (order[i].HouseholdId == household.Id && !order[i].Departed)
                    throw new InvalidDataException("Guest is already booked.");
            }

            ConfirmedQuote quote = schedule.Confirm(Request(household, arrival, departure, 0, 0));
            var chosen = new[] { pitchId };
            reservations.Hold(reservationId, nowMinutes, quote, chosen);
            string depositEvent = "deposit:" + reservationId;
            reservations.Confirm(reservationId, depositEvent, nowMinutes, ledger);
            ReservationRecord record = reservations.Find(reservationId, nowMinutes);
            var stay = new Booking(reservationId, household.Id, pitchId, quote, depositEvent, record.DepositedCents);
            order.Add(stay);
            byId.Add(reservationId, stay);
            return Snapshot(stay);
        }

        public ReceptionStay CheckIn(string reservationId, int minute, long wattHours, long liters)
        {
            Booking stay = Require(reservationId);
            if (stay.Departed)
                throw new InvalidDataException("Guest has already departed.");
            if (stay.InHouse)
                throw new InvalidDataException("Guest is already in house.");
            RequireReadings(wattHours, liters);

            GuestHousehold household = guests.Require(stay.HouseholdId);
            if (minute < household.ArrivalMinute)
                throw new InvalidDataException("Guest has not arrived.");
            if (minute >= household.DepartureMinute)
                throw new InvalidDataException("Guest has departed.");
            if (!guests.Matches(stay.HouseholdId, accessPitch))
                throw new InvalidDataException("No pitch matches the party.");

            guests.CheckIn(stay.HouseholdId, minute);
            guests.Accept(stay.HouseholdId, accessPitch);
            stay.InHouse = true;
            stay.KeyId = "key." + stay.ReservationId;
            stay.OpeningWattHours = wattHours;
            stay.OpeningLiters = liters;
            return Snapshot(stay);
        }

        public ReceptionStay CheckOut(string reservationId, int minute, long wattHours, long liters)
        {
            Booking stay = Require(reservationId);
            if (stay.Departed)
                throw new InvalidDataException("Guest has already departed.");
            if (!stay.InHouse)
                throw new InvalidDataException("Guest is not in house.");
            RequireReadings(wattHours, liters);
            if (wattHours < stay.OpeningWattHours || liters < stay.OpeningLiters)
                throw new InvalidDataException("Meter reading cannot go backwards.");

            GuestHousehold household = guests.Require(stay.HouseholdId);
            if (minute < household.ArrivalMinute)
                throw new InvalidDataException("Guest has not arrived.");
            if (minute > household.DepartureMinute)
                throw new InvalidDataException("Guest has departed.");

            StartCleaning();
            long consumedWattHours = wattHours - stay.OpeningWattHours;
            long consumedLiters = liters - stay.OpeningLiters;
            ConfirmedQuote metered = schedule.Confirm(Request(household, stay.Arrival, stay.Departure, consumedWattHours,
                consumedLiters));
            long meterNet = checked(metered.PowerCents + metered.WaterCents);
            long meterTax = checked(metered.TaxCents - stay.Quote.TaxCents);
            long meterTourist = checked(metered.TouristTaxCents - stay.Quote.TouristTaxCents);
            if (meterTax < 0 || meterTourist < 0)
                throw new InvalidDataException("Meter quote fell below the frozen stay.");

            SettleLodging(stay, minute);
            long gross = checked(meterNet + meterTax + meterTourist);
            if (gross > 0)
            {
                string invoiceId = "meter:" + stay.ReservationId;
                ledger.IssueInvoice(invoiceId, minute, costCenter, meterNet, meterTax, meterTourist);
                ledger.PayInvoice("pay:meter:" + stay.ReservationId, minute, invoiceId, gross, Tender.Bank);
            }

            stay.MeterCents = meterNet;
            stay.DueCents = checked(stay.DueCents + gross);
            guests.Checkout(stay.HouseholdId, minute);
            stay.KeyId = null;
            stay.InHouse = false;
            stay.Departed = true;
            stay.ClosingWattHours = wattHours;
            stay.ClosingLiters = liters;
            return Snapshot(stay);
        }

        private void SettleLodging(Booking stay, long minute)
        {
            long deposited = stay.DepositCents;
            long lodging = stay.Quote.LodgingCents;
            if (deposited > 0)
            {
                long invoice = checked(lodging - deposited);
                string settlement = "settle:" + stay.ReservationId;
                ledger.SettleDeposit(settlement, minute, stay.DepositEventId, deposited, 0, invoice, costCenter);
                if (invoice > 0)
                    ledger.PayInvoice("pay:" + stay.ReservationId, minute, settlement, invoice, Tender.Bank);
                stay.DueCents = invoice;
                return;
            }

            if (lodging <= 0)
            {
                stay.DueCents = 0;
                return;
            }

            string invoiceId = "invoice:" + stay.ReservationId;
            ledger.IssueInvoice(invoiceId, minute, costCenter, lodging, 0, 0);
            ledger.PayInvoice("pay:" + stay.ReservationId, minute, invoiceId, lodging, Tender.Bank);
            stay.DueCents = lodging;
        }

        private void StartCleaning()
        {
            try
            {
                facilities.Soil(sanitaryId);
            }
            catch (InvalidDataException exception)
            {
                if (exception.Message == "Facility is already dirty.")
                    return;
                throw;
            }
        }

        private StayRequest Request(GuestHousehold household, DateTime arrival, DateTime departure, long wattHours, long liters)
        {
            int adults = 0;
            int children = 0;
            for (int i = 0; i < household.People.Count; i++)
            {
                if (household.People[i].Role == GuestRole.Adult)
                    adults++;
                else
                    children++;
            }

            int dogs = household.Dog ? 1 : 0;
            return new StayRequest(arrival, departure, adults, children, 0, dogs, wattHours, liters, channelId,
                Array.Empty<string>());
        }

        private Booking Require(string reservationId)
        {
            if (reservationId == null)
                throw new ArgumentNullException(nameof(reservationId));
            if (!byId.TryGetValue(reservationId, out Booking stay))
                throw new InvalidDataException("Unknown reservation.");
            return stay;
        }

        private static void RequireReadings(long wattHours, long liters)
        {
            if (wattHours < 0 || liters < 0)
                throw new InvalidDataException("Meter readings cannot be negative.");
        }

        private static bool KnownFacility(FacilityBoard board, string id)
        {
            IReadOnlyList<Facility> placed = board.Facilities;
            for (int i = 0; i < placed.Count; i++)
            {
                if (placed[i].Id == id)
                    return true;
            }

            return false;
        }

        private static ReceptionStay Snapshot(Booking stay) =>
            new ReceptionStay(stay.ReservationId, stay.HouseholdId, stay.PitchId, stay.Arrival, stay.Departure, stay.Nights,
                stay.Quote.LodgingCents, stay.DepositCents, stay.MeterCents, stay.DueCents, stay.KeyId, stay.InHouse,
                stay.Departed);

        private sealed class Booking
        {
            public string ReservationId { get; }
            public string HouseholdId { get; }
            public long PitchId { get; }
            public DateTime Arrival { get; }
            public DateTime Departure { get; }
            public int Nights { get; }
            public ConfirmedQuote Quote { get; }
            public string DepositEventId { get; }
            public long DepositCents { get; }
            public long MeterCents { get; set; }
            public long DueCents { get; set; }
            public string KeyId { get; set; }
            public bool InHouse { get; set; }
            public bool Departed { get; set; }
            public long OpeningWattHours { get; set; }
            public long OpeningLiters { get; set; }
            public long ClosingWattHours { get; set; }
            public long ClosingLiters { get; set; }

            public Booking(string reservationId, string householdId, long pitchId, ConfirmedQuote quote, string depositEventId,
                long depositCents)
            {
                ReservationId = reservationId;
                HouseholdId = householdId;
                PitchId = pitchId;
                Arrival = quote.Arrival;
                Departure = quote.Departure;
                Nights = quote.Nights.Count;
                Quote = quote;
                DepositEventId = depositEventId;
                DepositCents = depositCents;
            }
        }
    }
}
