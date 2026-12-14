using System;
using System.Collections.Generic;
using System.IO;
using CampingEmpire.Core;
using CampingEmpire.Infrastructure;
using NUnit.Framework;

namespace CampingEmpire.Tests
{
    public sealed class CareerRunTests
    {
        private const string ReferencePath = "Assets/CampingEmpire/Content/CareerScenario.json";
        private const string ReferenceHash = "d01a22eef74c3d0e720fa028867b88405dfd12f5a0f7618e753707bbaa39483c";
        // Catalog of the eight pitches plus the seven supply definitions. ReferenceCatalog.json is a different document.
        private const string CatalogHash = "173641ed448c1594e417c4d426700bb8148cd504ab136dff2fd7f970b943d03a";

        private static readonly DateTime Epoch = new DateTime(1, 4, 1);
        private static readonly string[] SupplyDefinitions =
        {
            "base:reception",
            "base:sanitary",
            "base:power-grid",
            "base:water-grid",
            "base:wastewater-grid",
            "base:hand-mower",
            "base:basic-tools"
        };

        [Test]
        public void ThirtyDaysBalanceReplayAndStayInsideTheJournal()
        {
            byte[] before = File.ReadAllBytes(ReferencePath);
            CareerScenario scenario = CareerScenarioJson.Decode(before);
            OpenedCareer opened = scenario.Open(417, ReferenceCatalog());
            Assert.That(opened.Hash, Is.EqualTo(ReferenceHash));
            Assert.That(opened.CatalogHash, Is.EqualTo(CatalogHash));
            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));

            ConfirmedQuote april = Quote(scenario, Epoch, Epoch.AddDays(3));
            Assert.That(april.LodgingCents, Is.EqualTo(9_360));
            Assert.That(april.GuestCents, Is.EqualTo(april.LodgingCents));
            Assert.That(MoneyMath.ScaleBasisPoints(april.LodgingCents, 2_000), Is.EqualTo(1_872));

            CareerRunSettings settings = ReferenceSettings();
            CareerRun straight = CareerRun.Start(opened, settings);
            straight.Advance(30);
            CareerRun paused = CareerRun.Start(opened, settings);
            paused.Advance(15);
            byte[] first = paused.Export();
            byte[] second = paused.Export();
            Assert.That(second, Is.EqualTo(first));

            CareerRun restored = CareerRun.Import(opened, settings, first);
            Assert.That(restored.Ledger.Hash, Is.EqualTo(paused.Ledger.Hash));
            Assert.That(restored.Reservations.Hash, Is.EqualTo(paused.Reservations.Hash));
            Assert.That(restored.ReportHash, Is.EqualTo(paused.ReportHash));
            Assert.That(restored.RandomState, Is.EqualTo(paused.RandomState));
            Assert.That(restored.Export(), Is.EqualTo(first));

            byte[] tampered = (byte[])first.Clone();
            tampered[tampered.Length - 1] ^= 0x5A;
            Assert.That(Assert.Throws<InvalidDataException>(() => CareerRun.Import(opened, settings, tampered)).Message,
                Does.Contain("replay"));
            CareerRunSettings otherCharges = new CareerRunSettings(3, 2, 1, 2_000, 1_440, 4, 1_500, 100_000, 1, 5_000, 12_000);
            Assert.That(Assert.Throws<InvalidDataException>(() => CareerRun.Import(opened, otherCharges, first)).Message,
                Does.Contain("replay"));

            paused.Advance(15);
            restored.Advance(15);
            AssertSameRun(paused, straight);
            AssertSameRun(restored, straight);
            Assert.That(File.ReadAllBytes(ReferencePath), Is.EqualTo(before));

            Assert.That(straight.DaysCompleted, Is.EqualTo(30));
            Assert.That(straight.Reports.Count, Is.EqualTo(30));
            Assert.That(straight.Reports[0].Date, Is.EqualTo(Epoch));
            Assert.That(straight.Reports[29].Date, Is.EqualTo(new DateTime(1, 4, 30)));
            Assert.That(straight.Ledger.Reconcile().Matches, Is.True);
            Assert.That(straight.OpenPayableCents, Is.EqualTo(0));
            Assert.That(straight.Ledger.Balance(LedgerAccount.Payable), Is.EqualTo(0));
            Assert.That(straight.Ledger.Balance(LedgerAccount.Expense("rent")), Is.EqualTo(60_000));
            Assert.That(straight.Ledger.Balance(LedgerAccount.Expense("energy")), Is.EqualTo(8_000));
            Assert.That(straight.Ledger.Balance(LedgerAccount.Expense("water")), Is.EqualTo(5_000));
            Assert.That(straight.Ledger.Balance(LedgerAccount.Expense("maintenance")), Is.EqualTo(12_000));
            Assert.That(Count(straight, PeriodKind.Day), Is.EqualTo(30));
            Assert.That(Count(straight, PeriodKind.Month), Is.EqualTo(1));

            long revenue = 0;
            int bookings = 0;
            int arrivals = 0;
            int departures = 0;
            int occupied = 0;
            long bank = 0;
            IReadOnlyList<LedgerEntry> entries = straight.Ledger.Entries;
            int entryIndex = 0;
            for (int day = 0; day < straight.Reports.Count; day++)
            {
                CareerDayReport report = straight.Reports[day];
                long morning = day * 1440L;
                long dayRevenue = 0;
                long dayExpense = 0;
                foreach (LedgerEntry entry in entries)
                {
                    if (entry.IsReversed || entry.ElapsedMinutes < morning || entry.ElapsedMinutes > morning + 1439L)
                        continue;
                    long sum = 0;
                    foreach (LedgerLine line in entry.Lines)
                    {
                        sum += line.AmountCents;
                        if (line.Account.Kind == AccountKind.Revenue)
                            dayRevenue -= line.AmountCents;
                        else if (line.Account.Kind == AccountKind.Expense)
                            dayExpense += line.AmountCents;
                    }

                    Assert.That(sum, Is.EqualTo(0));
                }

                while (entryIndex < entries.Count && entries[entryIndex].ElapsedMinutes <= morning + 1439L)
                {
                    if (!entries[entryIndex].IsReversed)
                    {
                        foreach (LedgerLine line in entries[entryIndex].Lines)
                        {
                            if (line.Account.Kind == AccountKind.Bank)
                                bank += line.AmountCents;
                        }
                    }

                    entryIndex++;
                }

                Assert.That(report.RevenueCents, Is.EqualTo(dayRevenue));
                Assert.That(report.ExpenseCents, Is.EqualTo(dayExpense));
                Assert.That(report.BankCents, Is.EqualTo(bank));
                Assert.That(report.RevenueCents % april.LodgingCents, Is.EqualTo(0));
                Assert.That(report.BankCents, Is.GreaterThanOrEqualTo(0));
                Assert.That(report.OccupiedNights, Is.GreaterThanOrEqualTo(0));
                Assert.That(report.OccupiedNights, Is.LessThanOrEqualTo(scenario.Parcels.Count));
                Assert.That(report.OpenPayableCents, Is.GreaterThanOrEqualTo(0));
                Assert.That(report.OpenPayableCents, Is.EqualTo(-straight.Ledger.Balance(LedgerAccount.Payable)));
                revenue += report.RevenueCents;
                bookings += report.Bookings;
                arrivals += report.Arrivals;
                departures += report.Departures;
                occupied += report.OccupiedNights;
            }

            Assert.That(bookings, Is.GreaterThan(0));
            Assert.That(arrivals, Is.GreaterThan(0));
            Assert.That(departures, Is.GreaterThan(0));
            Assert.That(occupied, Is.GreaterThan(0));
            Assert.That(revenue, Is.GreaterThan(0));
            Assert.That(straight.Reports[0].Bookings, Is.GreaterThan(0));
            Assert.That(straight.Reports[0].Arrivals, Is.EqualTo(straight.Reports[0].Bookings));
            Assert.That(straight.Reports[0].Departures, Is.EqualTo(0));
            Assert.That(straight.Reports[0].OccupiedNights, Is.EqualTo(straight.Reports[0].Arrivals));
            Assert.That(straight.Reports[0].ExpenseCents, Is.EqualTo(60_000 + 8_000 + 5_000 + 12_000));
            Assert.That(straight.Reports[3].Departures, Is.GreaterThan(0));
            Assert.That(straight.Reports[3].RevenueCents, Is.GreaterThan(0));
            for (int day = 1; day < straight.Reports.Count; day++)
                Assert.That(straight.Reports[day].ExpenseCents, Is.EqualTo(0));
        }

        [Test]
        public void UnpaidStandingChargeStaysOpen()
        {
            CareerRun run = CareerRun.Start(OpenTiny(1_000, 5_000), QuietSettings());
            run.Advance(1);

            Assert.That(run.Reports[0].BankCents, Is.EqualTo(1_000));
            Assert.That(run.Reports[0].ExpenseCents, Is.EqualTo(5_000));
            Assert.That(run.Reports[0].OpenPayableCents, Is.EqualTo(5_000));
            Assert.That(run.OpenPayableCents, Is.EqualTo(5_000));
            Assert.That(run.Ledger.Balance(LedgerAccount.Bank), Is.EqualTo(1_000));
            Assert.That(run.Ledger.Balance(LedgerAccount.Payable), Is.EqualTo(-5_000));
            Assert.That(run.Ledger.Reconcile().Matches, Is.True);
            Assert.That(Count(run, PeriodKind.Day), Is.EqualTo(1));
            Assert.That(Count(run, PeriodKind.Month), Is.EqualTo(0));
            Assert.That(EventIds(run), Does.Contain("charge:rent:00010401"));
            Assert.That(EventIds(run), Does.Not.Contain("pay:rent:00010401"));
        }

        [Test]
        public void SecondRentPostsWhenTheNextMonthOpens()
        {
            const long bank = 2_500_000;
            CareerRun run = CareerRun.Start(OpenTiny(bank, 60_000), QuietSettings());
            run.Advance(31);

            Assert.That(run.Reports[0].Date, Is.EqualTo(Epoch));
            Assert.That(run.Reports[30].Date, Is.EqualTo(new DateTime(1, 5, 1)));
            Assert.That(run.Reports[0].ExpenseCents, Is.EqualTo(60_000));
            Assert.That(run.Reports[30].ExpenseCents, Is.EqualTo(60_000));
            for (int day = 1; day < 30; day++)
                Assert.That(run.Reports[day].ExpenseCents, Is.EqualTo(0));
            Assert.That(run.Ledger.Balance(LedgerAccount.Expense("rent")), Is.EqualTo(120_000));
            Assert.That(run.Ledger.Balance(LedgerAccount.Bank), Is.EqualTo(bank - 120_000));
            Assert.That(run.OpenPayableCents, Is.EqualTo(0));
            Assert.That(Count(run, PeriodKind.Day), Is.EqualTo(31));
            Assert.That(Count(run, PeriodKind.Month), Is.EqualTo(1));
            Assert.That(run.Ledger.Reconcile().Matches, Is.True);
        }

        [Test]
        public void SettingsAndCheckpointRejectBadInput()
        {
            Assert.That(Assert.Throws<InvalidDataException>(() => QuietSettings(-1)).Message, Does.Contain("negative"));
            Assert.That(Assert.Throws<InvalidDataException>(() => new CareerRunSettings(0, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0)).Message,
                Does.Contain("positive"));
            Assert.That(Assert.Throws<InvalidDataException>(() => new CareerRunSettings(1, 65, 0, 0, 1, 0, 0, 0, 0, 0, 0)).Message,
                Does.Contain("party"));
            Assert.That(Assert.Throws<InvalidDataException>(() => new CareerRunSettings(1, 1, 0, 10_001, 1, 0, 0, 0, 0, 0, 0)).Message,
                Does.Contain("10000"));

            OpenedCareer opened = OpenTiny(1_000, 1);
            CareerRunSettings settings = QuietSettings();
            Assert.Throws<ArgumentNullException>(() => CareerRun.Start(null, settings));
            CareerRun run = CareerRun.Start(opened, settings);
            Assert.That(Assert.Throws<InvalidDataException>(() => run.Advance(0)).Message, Does.Contain("positive"));
            Assert.That(Assert.Throws<InvalidDataException>(() => run.Advance(367)).Message, Does.Contain("limit"));
            Assert.Throws<ArgumentNullException>(() => CareerRun.Import(opened, settings, null));
            Assert.That(Assert.Throws<InvalidDataException>(() => CareerRun.Import(opened, settings, Array.Empty<byte>())).Message,
                Does.Contain("checkpoint"));
            Assert.That(Assert.Throws<InvalidDataException>(() => CareerRun.Import(opened, settings, new byte[] { 1, 2, 3, 4 })).Message,
                Does.Contain("checkpoint"));
        }

        private static void AssertSameRun(CareerRun actual, CareerRun expected)
        {
            Assert.That(actual.DaysCompleted, Is.EqualTo(expected.DaysCompleted));
            Assert.That(actual.Ledger.Hash, Is.EqualTo(expected.Ledger.Hash));
            Assert.That(actual.Reservations.Hash, Is.EqualTo(expected.Reservations.Hash));
            Assert.That(actual.ReportHash, Is.EqualTo(expected.ReportHash));
            Assert.That(actual.RandomState, Is.EqualTo(expected.RandomState));
            Assert.That(Count(actual, PeriodKind.Month), Is.EqualTo(Count(expected, PeriodKind.Month)));
        }

        private static int Count(CareerRun run, PeriodKind kind)
        {
            int count = 0;
            foreach (PeriodClose close in run.Ledger.Closes)
            {
                if (close.Kind == kind)
                    count++;
            }

            return count;
        }

        private static List<string> EventIds(CareerRun run)
        {
            var ids = new List<string>();
            foreach (LedgerEntry entry in run.Ledger.Entries)
                ids.Add(entry.EventId);
            return ids;
        }

        private static CareerRunSettings ReferenceSettings() =>
            new CareerRunSettings(3, 2, 1, 2_000, 1_440, 4, 1_500, 100_000, 8_000, 5_000, 12_000);

        private static CareerRunSettings QuietSettings(long energyCents = 0) =>
            new CareerRunSettings(1, 1, 0, 0, 60, 0, 0, 0, energyCents, 0, 0);

        private static ConfirmedQuote Quote(CareerScenario scenario, DateTime arrival, DateTime departure)
        {
            StandardTariff tariff = scenario.Tariffs;
            var schedule = new QuoteSchedule(tariff.PitchNightCents, tariff.AdultCents, 0, 0, tariff.DogCents,
                tariff.PowerCentsPerKwh, tariff.WaterCentsPerCubicMeter, tariff.Season, SeasonCalendar.Meteorological,
                0, 0, 0, new[] { new ChannelRule("direct", 0) }, Array.Empty<DiscountRule>(), new[]
                {
                    new CancellationRule(0, 10_000),
                    new CancellationRule(7, 5_000),
                    new CancellationRule(14, 0)
                });
            return schedule.Confirm(new StayRequest(arrival, departure, 2, 0, 0, 1, 0, 0, "direct", Array.Empty<string>()));
        }

        private static OpenedCareer OpenTiny(long bankCents, long rentCents)
        {
            var scenario = new CareerScenario(1, "career", Epoch, new Lease("meadow-county", 10_000, rentCents),
                new StandardTariff(0, 0, 0, 0, 0, new SeasonBasisPoints(0, 0, 0, 0)),
                new[] { new ScenarioParcel(1, "base:pitch") }, Array.Empty<ScenarioSupply>(), new[]
                {
                    new OpeningEntry(1, OpeningKind.Bank, 0, bankCents),
                    new OpeningEntry(2, OpeningKind.Parcel, 1, 0)
                });
            return scenario.Open(1, new ContentCatalog(1, new[] { new ContentDefinition("base:pitch", 1, Array.Empty<string>()) }));
        }

        private static ContentCatalog ReferenceCatalog()
        {
            var definitions = new List<ContentDefinition> { new ContentDefinition("base:pitch", 1, Array.Empty<string>()) };
            foreach (string id in SupplyDefinitions)
                definitions.Add(new ContentDefinition(id, 1, Array.Empty<string>()));
            return new ContentCatalog(1, definitions);
        }
    }
}
