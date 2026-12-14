using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace CampingEmpire.Core
{
    public enum ReservationStatus
    {
        Hold = 1,
        Booked = 2,
        Cancelled = 3,
        Expired = 4
    }

    public sealed class ReservationRecord
    {
        public string Id { get; }
        public ReservationStatus Status { get; }
        public DateTime Arrival { get; }
        public DateTime Departure { get; }
        public long LodgingCents { get; }
        public string QuoteHash { get; }
        public IReadOnlyList<long> Pitches { get; }
        public long ExpiryMinute { get; }
        public long DepositedCents { get; }

        internal ReservationRecord(string id, ReservationStatus status, DateTime arrival, DateTime departure, long lodgingCents,
            string quoteHash, long[] pitches, long expiryMinute, long depositedCents)
        {
            Id = id;
            Status = status;
            Arrival = arrival;
            Departure = departure;
            LodgingCents = lodgingCents;
            QuoteHash = quoteHash;
            Pitches = Array.AsReadOnly(pitches);
            ExpiryMinute = expiryMinute;
            DepositedCents = depositedCents;
        }
    }

    /// <summary>In-memory pitch intervals, holds, and the deposit taken once per booking.</summary>
    public sealed class ReservationBook
    {
        public const int MaximumPitches = 64;
        public const int MaximumWaitlist = 256;
        public const int MaximumReservations = 4096;
        public const int MaximumIntervalsPerPitch = 4096;

        private static readonly Regex EventPattern = new Regex(@"\A[a-z0-9][a-z0-9._:-]{0,63}\z", RegexOptions.CultureInvariant);

        private readonly DateTime epoch;
        private readonly long holdMinutes;
        private readonly int depositBasisPoints;
        private readonly string costCenter;
        private readonly long[] pitchIds;
        private readonly Dictionary<long, List<Stay>> index = new Dictionary<long, List<Stay>>();
        private readonly Dictionary<string, Stay> reservations = new Dictionary<string, Stay>(StringComparer.Ordinal);
        private readonly List<Wait> waitlist = new List<Wait>();
        private readonly HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);

        public ReservationBook(DateTime epoch, IEnumerable<long> pitches, long holdMinutes, int depositBasisPoints, string costCenter)
        {
            if (pitches == null)
                throw new ArgumentNullException(nameof(pitches));
            try
            {
                _ = new SimClock(epoch);
            }
            catch (ArgumentException error)
            {
                throw new InvalidDataException("Reservation epoch must be a calendar minute without a time zone.", error);
            }

            if (holdMinutes <= 0)
                throw new InvalidDataException("Hold duration must be positive.");
            if (depositBasisPoints < 0 || depositBasisPoints > 10_000)
                throw new InvalidDataException("Basis points must be between 0 and 10000.");
            try
            {
                _ = new SimClock(epoch, holdMinutes);
            }
            catch (ArgumentOutOfRangeException error)
            {
                throw new InvalidDataException("Hold expiry is outside the scenario calendar.", error);
            }

            _ = new LedgerAccount(AccountKind.Revenue, costCenter);
            var listed = new List<long>();
            foreach (long pitch in pitches)
            {
                if (pitch <= 0)
                    throw new InvalidDataException("Pitch ids must be positive.");
                if (listed.Count == MaximumPitches)
                    throw new InvalidDataException("Reservation book exceeds the pitch limit.");
                if (listed.Contains(pitch))
                    throw new InvalidDataException("Pitch ids must be unique.");
                listed.Add(pitch);
            }

            if (listed.Count == 0)
                throw new InvalidDataException("Reservation book needs a pitch.");

            listed.Sort();
            this.epoch = epoch;
            this.holdMinutes = holdMinutes;
            this.depositBasisPoints = depositBasisPoints;
            this.costCenter = costCenter;
            pitchIds = listed.ToArray();
            foreach (long pitch in pitchIds)
                index.Add(pitch, new List<Stay>());
        }

        public string Hash => ComputeHash();

        public ReservationRecord Find(string reservationId, long nowMinutes)
        {
            Touch(nowMinutes);
            return RequireStay(reservationId).ToRecord();
        }

        public bool IsWaiting(string reservationId, long nowMinutes)
        {
            Touch(nowMinutes);
            if (reservationId == null)
                throw new ArgumentNullException(nameof(reservationId));
            for (int i = 0; i < waitlist.Count; i++)
            {
                if (waitlist[i].Id == reservationId)
                    return true;
            }

            return false;
        }

        public int WaitlistCount(long nowMinutes)
        {
            Touch(nowMinutes);
            return waitlist.Count;
        }

        public bool IsAvailable(long pitchId, DateTime arrival, DateTime departure, long nowMinutes)
        {
            Touch(nowMinutes);
            QuoteDates.Require(arrival);
            QuoteDates.Require(departure);
            if (!index.ContainsKey(pitchId))
                throw new InvalidDataException(pitchId <= 0 ? "Pitch ids must be positive." : "Unknown pitch.");
            if (arrival >= departure)
                throw new InvalidDataException("Reservation stay must cover at least one night.");
            return !Overlaps(new[] { pitchId }, arrival, departure, null);
        }

        public void Hold(string reservationId, long nowMinutes, ConfirmedQuote quote, IReadOnlyList<long> pitches)
        {
            Touch(nowMinutes);
            RequireReservationId(reservationId);
            RequireQuote(quote);
            if (ids.Contains(reservationId))
                throw new InvalidDataException("Reservation id already exists.");
            if (reservations.Count >= MaximumReservations)
                throw new InvalidDataException("Reservation book exceeds the stay limit.");

            long[] chosen = NormalizePitches(pitches);
            if (Overlaps(chosen, quote.Arrival, quote.Departure, null))
                throw new InvalidDataException("Reservation intervals overlap.");
            if (!HasRoom(chosen))
                throw new InvalidDataException("Reservation book exceeds the stay limit.");

            var stay = new Stay
            {
                Id = reservationId,
                Status = ReservationStatus.Hold,
                Quote = quote,
                Pitches = chosen,
                ExpiryMinute = nowMinutes + holdMinutes
            };
            reservations.Add(reservationId, stay);
            ids.Add(reservationId);
            AddToIndex(stay);
        }

        public void JoinWaitlist(string reservationId, long nowMinutes, ConfirmedQuote quote, IReadOnlyList<long> pitches)
        {
            Touch(nowMinutes);
            RequireReservationId(reservationId);
            RequireQuote(quote);
            if (ids.Contains(reservationId))
                throw new InvalidDataException("Reservation id already exists.");
            if (waitlist.Count >= MaximumWaitlist)
                throw new InvalidDataException("Reservation book exceeds the waitlist limit.");

            waitlist.Add(new Wait
            {
                Id = reservationId,
                Quote = quote,
                Pitches = NormalizePitches(pitches)
            });
            ids.Add(reservationId);
        }

        public void Confirm(string reservationId, string depositEventId, long nowMinutes, Ledger ledger)
        {
            Touch(nowMinutes);
            RequireLedger(ledger);
            Stay stay = RequireStay(reservationId);
            if (stay.Status == ReservationStatus.Expired)
                throw new InvalidDataException("Hold has expired.");
            if (stay.Status == ReservationStatus.Booked)
                throw new InvalidDataException("Reservation is already booked.");
            if (stay.Status != ReservationStatus.Hold)
                throw new InvalidDataException("Reservation is not a hold.");

            long deposit = MoneyMath.ScaleBasisPoints(stay.Quote.LodgingCents, depositBasisPoints);
            if (deposit > 0)
            {
                ledger.ReceiveDeposit(depositEventId, nowMinutes, deposit);
                stay.Deposits.Add(new DepositSlice { EventId = depositEventId, Remaining = deposit });
                stay.DepositedCents = deposit;
            }

            stay.Status = ReservationStatus.Booked;
        }

        public void AssignPitches(string reservationId, long nowMinutes, IReadOnlyList<long> pitches)
        {
            Touch(nowMinutes);
            Stay stay = RequireOpen(reservationId);
            long[] chosen = NormalizePitches(pitches);
            if (Overlaps(chosen, stay.Quote.Arrival, stay.Quote.Departure, stay.Id))
                throw new InvalidDataException("Reservation intervals overlap.");
            EnsureRoom(stay, chosen);
            Move(stay, stay.Quote, chosen);
            Promote(nowMinutes);
        }

        public void Rebook(string reservationId, string adjustmentEventId, long nowMinutes, ConfirmedQuote quote, IReadOnlyList<long> pitches, Ledger ledger)
        {
            Touch(nowMinutes);
            RequireLedger(ledger);
            if (quote == null)
                throw new ArgumentNullException(nameof(quote));
            RequireQuote(quote);
            Stay stay = RequireStay(reservationId);
            if (stay.Status == ReservationStatus.Expired)
                throw new InvalidDataException("Hold has expired.");
            if (stay.Status != ReservationStatus.Booked)
                throw new InvalidDataException("Reservation is not booked.");

            long[] chosen = NormalizePitches(pitches);
            if (CalendarDate(nowMinutes) >= quote.Departure)
                throw new InvalidDataException("The stay has already ended.");
            if (Overlaps(chosen, quote.Arrival, quote.Departure, stay.Id))
                throw new InvalidDataException("Reservation intervals overlap.");
            EnsureRoom(stay, chosen);

            long target = MoneyMath.ScaleBasisPoints(quote.LodgingCents, depositBasisPoints);
            long delta;
            try
            {
                delta = checked(target - stay.DepositedCents);
            }
            catch (OverflowException error)
            {
                throw new InvalidDataException("Ledger amount overflows.", error);
            }

            if (delta > 0)
            {
                RequireLedgerEvent(adjustmentEventId);
                ledger.ReceiveDeposit(adjustmentEventId, nowMinutes, delta);
                stay.Deposits.Add(new DepositSlice { EventId = adjustmentEventId, Remaining = delta });
                stay.DepositedCents = target;
            }
            else if (delta < 0)
            {
                foreach (Adjustment plan in PlanRepay(stay, checked(-delta), adjustmentEventId))
                    PostAdjustment(ledger, nowMinutes, stay, plan);
            }
            else
            {
                RequireLedgerEvent(adjustmentEventId);
            }

            Move(stay, quote, chosen);
            Promote(nowMinutes);
        }

        public void Cancel(string reservationId, string settlementEventId, long nowMinutes, Ledger ledger)
        {
            Touch(nowMinutes);
            RequireLedger(ledger);
            Stay stay = RequireStay(reservationId);
            if (stay.Status == ReservationStatus.Expired)
                throw new InvalidDataException("Hold has expired.");
            if (stay.Status == ReservationStatus.Cancelled)
                throw new InvalidDataException("Reservation is already cancelled.");
            if (stay.Status == ReservationStatus.Hold)
            {
                stay.Status = ReservationStatus.Cancelled;
                RemoveFromIndex(stay);
                Promote(nowMinutes);
                return;
            }

            if (stay.Status != ReservationStatus.Booked)
                throw new InvalidDataException("Reservation is not open.");

            DateTime nowDate = CalendarDate(nowMinutes);
            if (nowDate >= stay.Quote.Departure)
                throw new InvalidDataException("The stay has already ended.");

            int days = (int)((stay.Quote.Arrival.Ticks - nowDate.Ticks) / TimeSpan.TicksPerDay);
            if (days < 0)
                days = 0;
            long fee = stay.Quote.CancellationFee(days);
            List<Adjustment> plans = PlanCancel(stay, fee, settlementEventId);
            foreach (Adjustment plan in plans)
                PostAdjustment(ledger, nowMinutes, stay, plan);
            if (plans.Count == 0 && fee > 0)
            {
                RequireLedgerEvent(settlementEventId);
                ledger.IssueInvoice(settlementEventId, nowMinutes, costCenter, fee, 0, 0);
            }

            stay.Status = ReservationStatus.Cancelled;
            RemoveFromIndex(stay);
            Promote(nowMinutes);
        }

        public void ReleaseExpired(long nowMinutes) => Touch(nowMinutes);

        private void Touch(long nowMinutes)
        {
            try
            {
                _ = new SimClock(epoch, nowMinutes);
            }
            catch (ArgumentException error)
            {
                throw new InvalidDataException("Reservation minute is outside the scenario calendar.", error);
            }

            try
            {
                _ = new SimClock(epoch, checked(nowMinutes + holdMinutes));
            }
            catch (Exception error) when (error is ArgumentException || error is OverflowException)
            {
                throw new InvalidDataException("Hold expiry is outside the scenario calendar.", error);
            }

            bool freed = false;
            foreach (Stay stay in reservations.Values)
            {
                if (stay.Status != ReservationStatus.Hold || stay.ExpiryMinute > nowMinutes)
                    continue;
                stay.Status = ReservationStatus.Expired;
                RemoveFromIndex(stay);
                freed = true;
            }

            if (freed)
                Promote(nowMinutes);
        }

        private void Promote(long nowMinutes)
        {
            if (waitlist.Count == 0)
                return;

            long expiry = nowMinutes + holdMinutes;
            var kept = new List<Wait>(waitlist.Count);
            foreach (Wait waiter in waitlist)
            {
                if (reservations.Count >= MaximumReservations
                    || Overlaps(waiter.Pitches, waiter.Quote.Arrival, waiter.Quote.Departure, null)
                    || !HasRoom(waiter.Pitches))
                {
                    kept.Add(waiter);
                    continue;
                }

                var stay = new Stay
                {
                    Id = waiter.Id,
                    Status = ReservationStatus.Hold,
                    Quote = waiter.Quote,
                    Pitches = waiter.Pitches,
                    ExpiryMinute = expiry
                };
                reservations.Add(stay.Id, stay);
                AddToIndex(stay);
            }

            waitlist.Clear();
            waitlist.AddRange(kept);
        }

        private List<Adjustment> PlanCancel(Stay stay, long fee, string eventId)
        {
            long recognizeLeft = stay.DepositedCents < fee ? stay.DepositedCents : fee;
            long invoice;
            try
            {
                invoice = checked(fee - recognizeLeft);
            }
            catch (OverflowException error)
            {
                throw new InvalidDataException("Ledger amount overflows.", error);
            }

            var plans = new List<Adjustment>();
            foreach (DepositSlice slice in stay.Deposits)
            {
                if (slice.Remaining <= 0)
                    continue;
                long recognize = slice.Remaining < recognizeLeft ? slice.Remaining : recognizeLeft;
                plans.Add(new Adjustment
                {
                    Slice = slice,
                    Recognize = recognize,
                    Repay = slice.Remaining - recognize
                });
                recognizeLeft -= recognize;
            }

            if (recognizeLeft != 0)
                throw new InvalidDataException("Settlement does not match the open deposit.");
            if (plans.Count == 0)
                return plans;

            plans[plans.Count - 1].Invoice = invoice;
            AssignEventIds(plans, eventId);
            return plans;
        }

        private List<Adjustment> PlanRepay(Stay stay, long repay, string eventId)
        {
            for (int i = stay.Deposits.Count - 1; i >= 0; i--)
            {
                DepositSlice slice = stay.Deposits[i];
                if (slice.Remaining < repay)
                    continue;
                RequireLedgerEvent(eventId);
                return new List<Adjustment>
                {
                    new Adjustment { Slice = slice, Recognize = 0, Repay = repay, Invoice = 0, EventId = eventId }
                };
            }

            var plans = new List<Adjustment>();
            long left = repay;
            for (int i = stay.Deposits.Count - 1; i >= 0 && left > 0; i--)
            {
                DepositSlice slice = stay.Deposits[i];
                long take = slice.Remaining < left ? slice.Remaining : left;
                plans.Add(new Adjustment { Slice = slice, Recognize = 0, Repay = take, Invoice = 0 });
                left -= take;
            }

            if (left != 0 || plans.Count == 0)
                throw new InvalidDataException("Settlement does not match the open deposit.");
            AssignEventIds(plans, eventId);
            return plans;
        }

        private void AssignEventIds(List<Adjustment> plans, string root)
        {
            RequireLedgerEvent(root);
            for (int i = 0; i < plans.Count; i++)
            {
                string id = i == plans.Count - 1
                    ? root
                    : root + ":" + (i + 1).ToString(CultureInfo.InvariantCulture);
                RequireLedgerEvent(id);
                plans[i].EventId = id;
            }
        }

        private void PostAdjustment(Ledger ledger, long nowMinutes, Stay stay, Adjustment plan)
        {
            long applied;
            try
            {
                applied = checked(plan.Recognize + plan.Repay);
            }
            catch (OverflowException error)
            {
                throw new InvalidDataException("Ledger amount overflows.", error);
            }

            ledger.SettleDeposit(plan.EventId, nowMinutes, plan.Slice.EventId, plan.Recognize, plan.Repay, plan.Invoice, costCenter);
            plan.Slice.Remaining -= applied;
            stay.DepositedCents = checked(stay.DepositedCents - applied);
            if (plan.Slice.Remaining == 0)
                stay.Deposits.Remove(plan.Slice);
        }

        private Stay RequireOpen(string reservationId)
        {
            Stay stay = RequireStay(reservationId);
            if (stay.Status == ReservationStatus.Expired)
                throw new InvalidDataException("Hold has expired.");
            if (stay.Status != ReservationStatus.Hold && stay.Status != ReservationStatus.Booked)
                throw new InvalidDataException("Reservation is not open.");
            return stay;
        }

        private Stay RequireStay(string reservationId)
        {
            RequireReservationId(reservationId);
            if (!reservations.TryGetValue(reservationId, out Stay stay))
                throw new InvalidDataException("Reservation does not exist.");
            return stay;
        }

        private void RequireLedger(Ledger ledger)
        {
            if (ledger == null)
                throw new ArgumentNullException(nameof(ledger));
            if (ledger.Epoch != epoch)
                throw new InvalidDataException("Reservation book and ledger use different epochs.");
        }

        private static void RequireQuote(ConfirmedQuote quote)
        {
            if (quote == null)
                throw new ArgumentNullException(nameof(quote));
            QuoteDates.Require(quote.Arrival);
            QuoteDates.Require(quote.Departure);
        }

        private static void RequireReservationId(string reservationId)
        {
            if (reservationId == null)
                throw new ArgumentNullException(nameof(reservationId));
            if (!EventPattern.IsMatch(reservationId))
                throw new InvalidDataException("Reservation ids must use lowercase letters, digits, '.', '_', ':' or '-'.");
        }

        private static void RequireLedgerEvent(string eventId)
        {
            if (eventId == null)
                throw new ArgumentNullException(nameof(eventId));
            if (!EventPattern.IsMatch(eventId))
                throw new InvalidDataException("Ledger event ids must use lowercase letters, digits, '.', '_', ':' or '-'.");
        }

        private DateTime CalendarDate(long nowMinutes) => new SimClock(epoch, nowMinutes).CalendarTime.Date;

        private long[] NormalizePitches(IReadOnlyList<long> pitches)
        {
            if (pitches == null)
                throw new ArgumentNullException(nameof(pitches));
            if (pitches.Count == 0)
                throw new InvalidDataException("Reservation needs a pitch.");

            var copy = new long[pitches.Count];
            var seen = new HashSet<long>();
            for (int i = 0; i < pitches.Count; i++)
            {
                long id = pitches[i];
                if (!index.ContainsKey(id))
                    throw new InvalidDataException(id <= 0 ? "Pitch ids must be positive." : "Unknown pitch.");
                if (!seen.Add(id))
                    throw new InvalidDataException("Reservation pitches must be unique.");
                copy[i] = id;
            }

            return copy;
        }

        private bool Overlaps(long[] pitches, DateTime arrival, DateTime departure, string ignoreId)
        {
            foreach (long pitch in pitches)
            {
                foreach (Stay other in index[pitch])
                {
                    if (ignoreId != null && other.Id == ignoreId)
                        continue;
                    if (arrival < other.Quote.Departure && other.Quote.Arrival < departure)
                        return true;
                }
            }

            return false;
        }

        private bool HasRoom(long[] pitches)
        {
            foreach (long pitch in pitches)
            {
                if (index[pitch].Count >= MaximumIntervalsPerPitch)
                    return false;
            }

            return true;
        }

        private void EnsureRoom(Stay stay, long[] pitches)
        {
            foreach (long pitch in pitches)
            {
                int count = index[pitch].Count;
                if (ContainsPitch(stay.Pitches, pitch))
                    count--;
                if (count >= MaximumIntervalsPerPitch)
                    throw new InvalidDataException("Reservation book exceeds the stay limit.");
            }
        }

        private void Move(Stay stay, ConfirmedQuote quote, long[] pitches)
        {
            RemoveFromIndex(stay);
            stay.Quote = quote;
            stay.Pitches = pitches;
            AddToIndex(stay);
        }

        private void AddToIndex(Stay stay)
        {
            foreach (long pitch in stay.Pitches)
            {
                List<Stay> list = index[pitch];
                int at = list.Count;
                for (int i = 0; i < list.Count; i++)
                {
                    if (stay.Quote.Arrival < list[i].Quote.Arrival)
                    {
                        at = i;
                        break;
                    }
                }

                list.Insert(at, stay);
            }
        }

        private void RemoveFromIndex(Stay stay)
        {
            foreach (long pitch in stay.Pitches)
                index[pitch].Remove(stay);
        }

        private string ComputeHash()
        {
            var active = new List<Stay>();
            foreach (Stay stay in reservations.Values)
            {
                if (stay.Status == ReservationStatus.Hold || stay.Status == ReservationStatus.Booked)
                    active.Add(stay);
            }

            active.Sort((left, right) => string.CompareOrdinal(left.Id, right.Id));
            using var data = new MemoryStream();
            using var writer = new BinaryWriter(data);
            writer.Write("CampingEmpire.Reservation");
            writer.Write(epoch.Ticks);
            writer.Write(holdMinutes);
            writer.Write(depositBasisPoints);
            writer.Write(costCenter);
            writer.Write(pitchIds.Length);
            foreach (long pitch in pitchIds)
                writer.Write(pitch);
            writer.Write(active.Count);
            foreach (Stay stay in active)
            {
                writer.Write(stay.Id);
                writer.Write((int)stay.Status);
                writer.Write(stay.Quote.Arrival.Ticks);
                writer.Write(stay.Quote.Departure.Ticks);
                writer.Write(stay.Quote.Hash);
                writer.Write(stay.ExpiryMinute);
                writer.Write(stay.DepositedCents);
                writer.Write(stay.Pitches.Length);
                foreach (long pitch in stay.Pitches)
                    writer.Write(pitch);
                writer.Write(stay.Deposits.Count);
                foreach (DepositSlice slice in stay.Deposits)
                {
                    writer.Write(slice.EventId);
                    writer.Write(slice.Remaining);
                }
            }

            writer.Write(waitlist.Count);
            foreach (Wait waiter in waitlist)
            {
                writer.Write(waiter.Id);
                writer.Write(waiter.Quote.Arrival.Ticks);
                writer.Write(waiter.Quote.Departure.Ticks);
                writer.Write(waiter.Quote.Hash);
                writer.Write(waiter.Pitches.Length);
                foreach (long pitch in waiter.Pitches)
                    writer.Write(pitch);
            }

            writer.Flush();
            data.Position = 0;
            using var sha256 = SHA256.Create();
            return BitConverter.ToString(sha256.ComputeHash(data)).Replace("-", string.Empty).ToLowerInvariant();
        }

        private static bool ContainsPitch(long[] pitches, long pitch)
        {
            for (int i = 0; i < pitches.Length; i++)
            {
                if (pitches[i] == pitch)
                    return true;
            }

            return false;
        }

        private sealed class Stay
        {
            public string Id;
            public ReservationStatus Status;
            public ConfirmedQuote Quote;
            public long[] Pitches;
            public long ExpiryMinute;
            public long DepositedCents;
            public readonly List<DepositSlice> Deposits = new List<DepositSlice>();

            public ReservationRecord ToRecord()
            {
                var copy = new long[Pitches.Length];
                Array.Copy(Pitches, copy, Pitches.Length);
                return new ReservationRecord(Id, Status, Quote.Arrival, Quote.Departure, Quote.LodgingCents, Quote.Hash,
                    copy, ExpiryMinute, DepositedCents);
            }
        }

        private sealed class Wait
        {
            public string Id;
            public ConfirmedQuote Quote;
            public long[] Pitches;
        }

        private sealed class DepositSlice
        {
            public string EventId;
            public long Remaining;
        }

        private sealed class Adjustment
        {
            public DepositSlice Slice;
            public long Recognize;
            public long Repay;
            public long Invoice;
            public string EventId;
        }
    }
}
