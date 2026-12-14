using System;
using System.IO;
using CampingEmpire.Core;
using NUnit.Framework;

namespace CampingEmpire.Tests
{
    public sealed class ReservationTests
    {
        private const long Opening = 100_000;
        private static readonly DateTime Epoch = new DateTime(1, 4, 1);

        [Test]
        public void AdjacentIntervalsAreAcceptedAndOverlapsRejected()
        {
            ReservationBook left = OpenBook();
            ReservationBook right = OpenBook();
            ConfirmedQuote first = Quote(Epoch);
            ConfirmedQuote next = Quote(Epoch.AddDays(3));
            left.Hold("hold:a", 0, first, new[] { 1L });
            right.Hold("hold:a", 0, first, new[] { 1L });
            left.Hold("hold:b", 0, next, new[] { 1L });
            right.Hold("hold:b", 0, next, new[] { 1L });

            Assert.That(left.Find("hold:a", 0).Departure, Is.EqualTo(Epoch.AddDays(3)));
            Assert.That(left.Find("hold:b", 0).Arrival, Is.EqualTo(Epoch.AddDays(3)));
            Assert.That(left.Hash, Is.EqualTo(right.Hash));
            Assert.That(Assert.Throws<InvalidDataException>(() => left.Hold("hold:c", 0, Quote(Epoch.AddDays(2)), new[] { 1L })).Message,
                Does.Contain("overlap"));
            Assert.That(left.Find("hold:a", 0).Status, Is.EqualTo(ReservationStatus.Hold));
            Assert.That(left.Find("hold:b", 0).Status, Is.EqualTo(ReservationStatus.Hold));

            ReservationBook same = OpenBook();
            same.Hold("hold:a", 0, first, new[] { 1L });
            same.Hold("hold:b", 0, next, new[] { 1L });
            same.Hold("hold:c", 0, first, new[] { 2L });
            left.Hold("hold:c", 0, first, new[] { 2L });
            Assert.That(left.Hash, Is.EqualTo(same.Hash));
            Assert.That(left.IsAvailable(1, Epoch.AddDays(6), Epoch.AddDays(9), 0), Is.True);
            Assert.That(left.IsAvailable(1, Epoch, Epoch.AddDays(3), 0), Is.False);
        }

        [Test]
        public void GroupMoveIsAtomic()
        {
            ReservationBook book = OpenBook();
            Ledger ledger = OpenLedger();
            ConfirmedQuote quote = Quote(Epoch);
            book.Hold("stay:group", 0, quote, new[] { 1L, 2L });
            book.Hold("stay:other", 0, quote, new[] { 3L });
            book.Confirm("stay:group", "deposit:group", 0, ledger);
            long bank = ledger.BankCents;

            Assert.That(Assert.Throws<InvalidDataException>(() => book.AssignPitches("stay:group", 0, new[] { 2L, 3L })).Message,
                Does.Contain("overlap"));
            Assert.That(book.Find("stay:group", 0).Pitches, Is.EqualTo(new[] { 1L, 2L }));
            Assert.That(book.Find("stay:other", 0).Pitches, Is.EqualTo(new[] { 3L }));
            Assert.That(book.IsAvailable(1, Epoch, Epoch.AddDays(3), 0), Is.False);
            Assert.That(ledger.BankCents, Is.EqualTo(bank));

            book.AssignPitches("stay:group", 0, new[] { 2L, 4L });
            Assert.That(book.Find("stay:group", 0).Pitches, Is.EqualTo(new[] { 2L, 4L }));
            Assert.That(book.Find("stay:group", 0).DepositedCents, Is.EqualTo(2_460));
            Assert.That(book.IsAvailable(1, Epoch, Epoch.AddDays(3), 0), Is.True);
            Assert.That(book.IsAvailable(2, Epoch, Epoch.AddDays(3), 0), Is.False);
            Assert.That(ledger.BankCents, Is.EqualTo(bank));
            Assert.That(ledger.Balance(LedgerAccount.CustomerDeposit), Is.EqualTo(-2_460));
        }

        [Test]
        public void ExpiredHoldFreesThePitchWithoutMoney()
        {
            ReservationBook book = OpenBook();
            Ledger ledger = OpenLedger();
            ConfirmedQuote quote = Quote(Epoch);
            book.Hold("hold:first", 0, quote, new[] { 1L });
            Assert.That(Assert.Throws<InvalidDataException>(() => book.Hold("hold:second", 29, quote, new[] { 1L })).Message,
                Does.Contain("overlap"));
            Assert.That(book.Find("hold:first", 29).Status, Is.EqualTo(ReservationStatus.Hold));

            book.Hold("hold:second", 30, quote, new[] { 1L });
            Assert.That(book.Find("hold:first", 30).Status, Is.EqualTo(ReservationStatus.Expired));
            Assert.That(book.Find("hold:second", 30).Status, Is.EqualTo(ReservationStatus.Hold));
            Assert.That(Assert.Throws<InvalidDataException>(() => book.Confirm("hold:first", "deposit:late", 30, ledger)).Message,
                Does.Contain("expired"));
            Assert.That(ledger.BankCents, Is.EqualTo(Opening));
            Assert.That(ledger.Entries, Has.Count.EqualTo(1));
        }

        [Test]
        public void DepositIsTakenOnce()
        {
            ReservationBook book = OpenBook();
            Ledger ledger = OpenLedger();
            ConfirmedQuote quote = Quote(Epoch);
            Assert.That(quote.LodgingCents, Is.EqualTo(12_300));
            Assert.That(MoneyMath.ScaleBasisPoints(12_300, 2_000), Is.EqualTo(2_460));
            book.Hold("hold:a", 0, quote, new[] { 1L });
            book.Hold("hold:b", 0, quote, new[] { 2L });
            book.Confirm("hold:a", "deposit:one", 0, ledger);

            Assert.That(ledger.BankCents, Is.EqualTo(Opening + 2_460));
            Assert.That(Assert.Throws<InvalidDataException>(() => book.Confirm("hold:a", "deposit:again", 0, ledger)).Message,
                Does.Contain("already booked"));
            Assert.That(ledger.BankCents, Is.EqualTo(Opening + 2_460));
            Assert.That(Assert.Throws<InvalidDataException>(() => book.Confirm("hold:b", "deposit:one", 0, ledger)).Message,
                Does.Contain("already exists"));
            Assert.That(ledger.BankCents, Is.EqualTo(Opening + 2_460));
            Assert.That(book.Find("hold:b", 0).Status, Is.EqualTo(ReservationStatus.Hold));

            book.Confirm("hold:b", "deposit:two", 0, ledger);
            Assert.That(ledger.BankCents, Is.EqualTo(Opening + 4_920));
            Assert.That(ledger.Reconcile().Matches, Is.True);
            Assert.That(ledger.Reconcile().OpenDepositCents, Is.EqualTo(4_920));
        }

        [Test]
        public void CancellationFeeReplacesLodgingRevenue()
        {
            AssertFee(Epoch.AddDays(14), 0, 14, 0, 2_000);
            AssertFee(Epoch.AddDays(7), 0, 7, 6_150, 2_000);
            AssertFee(Epoch.AddDays(6), 0, 6, 12_300, 2_000);
            AssertFee(Epoch, Minute(Epoch.AddDays(1)), 0, 12_300, 2_000);
            AssertFee(Epoch.AddDays(7), 0, 7, 6_150, 8_000);
            AssertFee(Epoch, 0, 0, 12_300, 0);
        }

        [Test]
        public void WaitlistPromotesTheOldestHoldWithoutMoney()
        {
            ReservationBook book = OpenBook();
            Ledger ledger = OpenLedger();
            ConfirmedQuote quote = Quote(Epoch);
            book.Hold("hold:block", 0, quote, new[] { 1L, 2L });
            book.JoinWaitlist("wait:old", 0, quote, new[] { 1L });
            book.JoinWaitlist("wait:new", 0, quote, new[] { 1L });
            book.JoinWaitlist("wait:other", 0, quote, new[] { 2L });
            Assert.That(book.WaitlistCount(0), Is.EqualTo(3));
            Assert.That(book.IsWaiting("wait:old", 0), Is.True);

            book.Cancel("hold:block", "settle:none", 0, ledger);
            Assert.That(book.Find("wait:old", 0).Status, Is.EqualTo(ReservationStatus.Hold));
            Assert.That(book.Find("wait:old", 0).DepositedCents, Is.EqualTo(0));
            Assert.That(book.Find("wait:other", 0).Status, Is.EqualTo(ReservationStatus.Hold));
            Assert.That(book.Find("wait:other", 0).DepositedCents, Is.EqualTo(0));
            Assert.That(book.IsWaiting("wait:new", 0), Is.True);
            Assert.That(book.WaitlistCount(0), Is.EqualTo(1));
            Assert.That(ledger.BankCents, Is.EqualTo(Opening));

            book.Confirm("wait:old", "deposit:promoted", 0, ledger);
            Assert.That(ledger.BankCents, Is.EqualTo(Opening + 2_460));
            Assert.That(book.IsWaiting("wait:new", 0), Is.True);
            Assert.That(book.Find("wait:other", 0).Status, Is.EqualTo(ReservationStatus.Hold));
            Assert.That(ledger.Reconcile().Matches, Is.True);
        }

        [Test]
        public void RebookChargesOnlyTheDepositDifference()
        {
            ReservationBook book = OpenBook();
            Ledger ledger = OpenLedger();
            ConfirmedQuote low = Quote(Epoch);
            ConfirmedQuote high = Quote(Epoch, pitch: 2_900);
            Assert.That(high.LodgingCents, Is.EqualTo(12_600));
            Assert.That(MoneyMath.ScaleBasisPoints(12_600, 2_000), Is.EqualTo(2_520));
            book.Hold("stay:move", 0, low, new[] { 1L });
            book.Confirm("stay:move", "deposit:base", 0, ledger);
            book.Rebook("stay:move", "deposit:top", 0, high, new[] { 1L }, ledger);
            Assert.That(ledger.BankCents, Is.EqualTo(Opening + 2_520));
            Assert.That(Revenue(ledger), Is.EqualTo(0));

            book.Rebook("stay:move", "deposit:top", 0, high, new[] { 1L }, ledger);
            Assert.That(ledger.BankCents, Is.EqualTo(Opening + 2_520));
            Assert.That(book.Find("stay:move", 0).LodgingCents, Is.EqualTo(12_600));

            ConfirmedQuote beside = Quote(Epoch.AddDays(3));
            book.Hold("stay:beside", 0, beside, new[] { 1L });
            long bank = ledger.BankCents;
            Assert.That(Assert.Throws<InvalidDataException>(() => book.Rebook("stay:move", "deposit:nope", 0, beside, new[] { 1L }, ledger)).Message,
                Does.Contain("overlap"));
            Assert.That(book.Find("stay:move", 0).Arrival, Is.EqualTo(Epoch));
            Assert.That(book.Find("stay:move", 0).LodgingCents, Is.EqualTo(12_600));
            Assert.That(ledger.BankCents, Is.EqualTo(bank));

            book.Cancel("stay:move", "settle:move", 0, ledger);
            Assert.That(high.CancellationFee(0), Is.EqualTo(12_600));
            Assert.That(Revenue(ledger), Is.EqualTo(-12_600));
            Assert.That(ledger.BankCents, Is.EqualTo(Opening + 2_520));
            Assert.That(ledger.Balance(LedgerAccount.Receivable), Is.EqualTo(12_600 - 2_520));
            Assert.That(CountKind(ledger, LedgerEntryKind.DepositRecognition), Is.EqualTo(0));
            Assert.That(ledger.Reconcile().Matches, Is.True);
            Assert.That(book.Find("stay:beside", 0).Status, Is.EqualTo(ReservationStatus.Hold));

            ReservationBook shorter = OpenBook();
            Ledger shortLedger = OpenLedger();
            ConfirmedQuote three = Quote(Epoch.AddDays(7));
            ConfirmedQuote one = Quote(Epoch.AddDays(7), nights: 1);
            Assert.That(one.LodgingCents, Is.EqualTo(4_100));
            Assert.That(MoneyMath.ScaleBasisPoints(4_100, 2_000), Is.EqualTo(820));
            shorter.Hold("stay:short", 0, three, new[] { 1L });
            shorter.Confirm("stay:short", "deposit:short", 0, shortLedger);
            shorter.Rebook("stay:short", "deposit:back", 0, one, new[] { 1L }, shortLedger);
            Assert.That(shortLedger.BankCents, Is.EqualTo(Opening + 820));
            Assert.That(Revenue(shortLedger), Is.EqualTo(0));
            Assert.That(shortLedger.Balance(LedgerAccount.CustomerDeposit), Is.EqualTo(-820));
            Assert.That(shortLedger.Reconcile().OpenDepositCents, Is.EqualTo(820));
            shorter.Rebook("stay:short", "deposit:back", 0, one, new[] { 1L }, shortLedger);
            Assert.That(shortLedger.BankCents, Is.EqualTo(Opening + 820));
            Assert.That(shortLedger.Reconcile().Matches, Is.True);
        }

        [Test]
        public void InvalidReservationDataIsRejected()
        {
            Assert.That(Assert.Throws<InvalidDataException>(() => new ReservationBook(DateTime.SpecifyKind(Epoch, DateTimeKind.Utc), new[] { 1L }, 30, 2_000, "stay")).Message,
                Does.Contain("time zone"));
            Assert.That(Assert.Throws<InvalidDataException>(() => new ReservationBook(Epoch, new long[] { 1, 1 }, 30, 2_000, "stay")).Message,
                Does.Contain("unique"));
            Assert.That(Assert.Throws<InvalidDataException>(() => new ReservationBook(Epoch, Array.Empty<long>(), 30, 2_000, "stay")).Message,
                Does.Contain("needs a pitch"));
            Assert.That(Assert.Throws<InvalidDataException>(() => new ReservationBook(Epoch, new[] { 0L }, 30, 2_000, "stay")).Message,
                Does.Contain("positive"));
            Assert.That(Assert.Throws<InvalidDataException>(() => new ReservationBook(Epoch, ManyPitches(65), 30, 2_000, "stay")).Message,
                Does.Contain("pitch limit"));
            Assert.That(Assert.Throws<InvalidDataException>(() => OpenBook(0)).Message, Does.Contain("positive"));
            Assert.That(Assert.Throws<InvalidDataException>(() => OpenBook(depositRate: 10_001)).Message, Does.Contain("10000"));

            ReservationBook book = OpenBook();
            Ledger ledger = OpenLedger();
            ConfirmedQuote quote = Quote(Epoch);
            Assert.Throws<ArgumentNullException>(() => book.Hold("hold:a", 0, null, new[] { 1L }));
            Assert.That(Assert.Throws<InvalidDataException>(() => book.Hold("Bad", 0, quote, new[] { 1L })).Message, Does.Contain("lowercase"));
            Assert.That(Assert.Throws<InvalidDataException>(() => book.Hold("hold:a", 0, quote, new long[0])).Message, Does.Contain("needs a pitch"));
            Assert.That(Assert.Throws<InvalidDataException>(() => book.Hold("hold:a", 0, quote, new[] { 1L, 1L })).Message, Does.Contain("unique"));
            Assert.That(Assert.Throws<InvalidDataException>(() => book.Hold("hold:a", 0, quote, new[] { 9L })).Message, Does.Contain("Unknown pitch"));
            Assert.That(Assert.Throws<InvalidDataException>(() => book.IsAvailable(1, Epoch.AddMinutes(1), Epoch.AddDays(1), 0)).Message,
                Does.Contain("calendar dates"));
            book.Hold("hold:a", 0, quote, new[] { 1L });
            Assert.That(Assert.Throws<InvalidDataException>(() => book.Hold("hold:a", 0, quote, new[] { 2L })).Message, Does.Contain("already exists"));

            book.Confirm("hold:a", "deposit:end", 0, ledger);
            long ended = Minute(Epoch.AddDays(3));
            Assert.That(Assert.Throws<InvalidDataException>(() => book.Cancel("hold:a", "settle:end", ended, ledger)).Message,
                Does.Contain("already ended"));
            Assert.That(book.IsAvailable(1, Epoch, Epoch.AddDays(3), 0), Is.False);
            Assert.That(ledger.BankCents, Is.EqualTo(Opening + 2_460));

            ReservationBook waiting = OpenBook();
            waiting.Hold("hold:block", 0, quote, new[] { 1L });
            for (int i = 0; i < ReservationBook.MaximumWaitlist; i++)
                waiting.JoinWaitlist("w:" + i.ToString(System.Globalization.CultureInfo.InvariantCulture), 0, quote, new[] { 1L });
            Assert.That(Assert.Throws<InvalidDataException>(() => waiting.JoinWaitlist("w:full", 0, quote, new[] { 1L })).Message,
                Does.Contain("waitlist limit"));
            Assert.That(waiting.WaitlistCount(0), Is.EqualTo(ReservationBook.MaximumWaitlist));
        }

        private static void AssertFee(DateTime arrival, long now, int daysBefore, long expectedFee, int depositRate)
        {
            ReservationBook book = OpenBook(depositRate: depositRate);
            Ledger ledger = OpenLedger();
            ConfirmedQuote quote = Quote(arrival);
            Assert.That(quote.LodgingCents, Is.EqualTo(12_300));
            Assert.That(quote.CancellationFee(daysBefore), Is.EqualTo(expectedFee));
            book.Hold("hold:stay", 0, quote, new[] { 1L });
            book.Confirm("hold:stay", "deposit:stay", 0, ledger);
            long deposit = MoneyMath.ScaleBasisPoints(12_300, depositRate);
            book.Cancel("hold:stay", "settle:stay", now, ledger);

            long kept = expectedFee < deposit ? expectedFee : deposit;
            Assert.That(Revenue(ledger), Is.EqualTo(-expectedFee));
            Assert.That(ledger.BankCents, Is.EqualTo(Opening + kept));
            Assert.That(ledger.Balance(LedgerAccount.Receivable), Is.EqualTo(expectedFee - kept));
            Assert.That(ledger.Balance(LedgerAccount.CustomerDeposit), Is.EqualTo(0));
            Assert.That(ledger.Reconcile().Matches, Is.True);
            Assert.That(ledger.Reconcile().OpenDepositCents, Is.EqualTo(0));
            Assert.That(CountKind(ledger, LedgerEntryKind.DepositRecognition), Is.EqualTo(0));
            Assert.That(CountKind(ledger, LedgerEntryKind.DepositReceipt), Is.EqualTo(deposit > 0 ? 1 : 0));
            Assert.That(book.Find("hold:stay", now).Status, Is.EqualTo(ReservationStatus.Cancelled));
            Assert.That(book.IsAvailable(1, arrival, arrival.AddDays(3), now), Is.True);
            book.Hold("hold:next", now, quote, new[] { 1L });
            Assert.That(book.Find("hold:next", now).Status, Is.EqualTo(ReservationStatus.Hold));
            if (deposit > 0)
            {
                bool depositRemains = false;
                foreach (LedgerEntry entry in ledger.Entries)
                {
                    if (entry.EventId == "deposit:stay" && !entry.IsReversed)
                        depositRemains = true;
                }

                Assert.That(depositRemains, Is.True);
            }
        }

        private static ReservationBook OpenBook(long holdMinutes = 30, int depositRate = 2_000)
        {
            return new ReservationBook(Epoch, new long[] { 1, 2, 3, 4 }, holdMinutes, depositRate, "stay");
        }

        private static Ledger OpenLedger()
        {
            var scenario = new CareerScenario(1, "career", Epoch, new Lease("meadow-county", 1, 0),
                new StandardTariff(0, 0, 0, 0, 0, new SeasonBasisPoints(0, 0, 0, 0)),
                Array.Empty<ScenarioParcel>(), Array.Empty<ScenarioSupply>(),
                new[] { new OpeningEntry(1, OpeningKind.Bank, 0, Opening) });
            return Ledger.Open(scenario.Open(1, new ContentCatalog(1, Array.Empty<ContentDefinition>())));
        }

        private static ConfirmedQuote Quote(DateTime arrival, int nights = 3, long pitch = 2_800)
        {
            return Schedule(pitch).Confirm(Stay(arrival, arrival.AddDays(nights)));
        }

        private static QuoteSchedule Schedule(long pitch)
        {
            return new QuoteSchedule(pitch, 500, 0, 0, 300, 32, 500,
                new SeasonBasisPoints(10_000, 10_000, 10_000, 10_000), SeasonCalendar.Meteorological,
                0, 0, 1_000_000_000,
                new[] { new ChannelRule("direct", 0), new ChannelRule("portal", 1_000) },
                Array.Empty<DiscountRule>(),
                new[]
                {
                    new CancellationRule(0, 10_000),
                    new CancellationRule(7, 5_000),
                    new CancellationRule(14, 0)
                });
        }

        private static StayRequest Stay(DateTime arrival, DateTime departure)
        {
            return new StayRequest(arrival, departure, 2, 0, 0, 1, 0, 0, "direct", Array.Empty<string>());
        }

        private static long Minute(DateTime stamp) => (stamp.Ticks - Epoch.Ticks) / TimeSpan.TicksPerMinute;

        private static long Revenue(Ledger ledger) => ledger.Balance(LedgerAccount.Revenue("stay"));

        private static int CountKind(Ledger ledger, LedgerEntryKind kind)
        {
            int count = 0;
            foreach (LedgerEntry entry in ledger.Entries)
            {
                if (entry.Kind == kind)
                    count++;
            }

            return count;
        }

        private static long[] ManyPitches(int count)
        {
            var pitches = new long[count];
            for (int i = 0; i < count; i++)
                pitches[i] = i + 1;
            return pitches;
        }
    }
}
