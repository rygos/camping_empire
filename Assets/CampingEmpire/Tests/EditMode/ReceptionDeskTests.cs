using System;
using System.Collections.Generic;
using System.IO;
using CampingEmpire.Core;
using CampingEmpire.Infrastructure;
using CampingEmpire.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace CampingEmpire.Tests
{
    public sealed class ReceptionDeskTests
    {
        private static readonly DateTime Epoch = new DateTime(1, 4, 1);
        private const long OpeningBank = 100_000;
        private const int DepartureMinute = 4_320;

        [TearDown]
        public void DestroyScreen()
        {
            var screens = UnityEngine.Object.FindObjectsByType<ReceptionScreen>(FindObjectsInactive.Include);
            foreach (var screen in screens)
            {
                if (screen != null)
                    UnityEngine.Object.DestroyImmediate(screen.gameObject);
            }
        }

        [Test]
        public void ThreeNightsTakeADepositMetersAndTheFinalInvoice()
        {
            Desk desk = OpenDesk();
            GuestHousehold household = desk.Guests.Draw("party.family", GuestBook.FamilyProfileId, 0, DepartureMinute);
            Assert.That(household.Dog, Is.True);
            Assert.That(household.People.Count, Is.EqualTo(4));
            GuestHousehold other = desk.Guests.Draw("party.other", GuestBook.FamilyProfileId, 0, DepartureMinute);

            ReceptionStay booked = desk.Front.Book("stay.family", "party.family", 1, Epoch, Epoch.AddDays(3), 0);
            Assert.That(booked.Nights, Is.EqualTo(3));
            Assert.That(booked.LodgingCents, Is.EqualTo(9_360));
            Assert.That(booked.DepositCents, Is.EqualTo(1_872));
            Assert.That(booked.MeterCents, Is.EqualTo(0));
            Assert.That(booked.DueCents, Is.EqualTo(0));
            Assert.That(booked.KeyId, Is.Null);
            Assert.That(desk.Ledger.BankCents, Is.EqualTo(OpeningBank + 1_872));
            Assert.That(desk.Ledger.Balance(LedgerAccount.CustomerDeposit), Is.EqualTo(-1_872));
            Assert.That(household.SpentCents, Is.EqualTo(0));

            InvalidDataException overlap = Assert.Throws<InvalidDataException>(() =>
                desk.Front.Book("stay.other", "party.other", 1, Epoch, Epoch.AddDays(3), 0));
            Assert.That(overlap.Message, Is.EqualTo("Reservation intervals overlap."));
            Assert.That(desk.Ledger.BankCents, Is.EqualTo(OpeningBank + 1_872));
            Assert.That(desk.Ledger.Entries.Count, Is.EqualTo(2));
            Assert.That(other.OnSite, Is.False);

            IReadOnlyList<ReceptionNight> calendar = desk.Front.Calendar(Epoch, Epoch.AddDays(4), 0);
            Assert.That(calendar.Count, Is.EqualTo(8));
            Assert.That(calendar[0].ReservationId, Is.EqualTo("stay.family"));
            Assert.That(calendar[0].Date, Is.EqualTo(Epoch));
            Assert.That(calendar[1].ReservationId, Is.EqualTo("stay.family"));
            Assert.That(calendar[2].ReservationId, Is.EqualTo("stay.family"));
            Assert.That(calendar[3].ReservationId, Is.Null);
            Assert.That(calendar[3].Date, Is.EqualTo(Epoch.AddDays(3)));
            Assert.That(calendar[4].ReservationId, Is.Null);
            Assert.That(calendar[4].PitchId, Is.EqualTo(2));
            Assert.That(desk.Reservations.IsAvailable(1, Epoch, Epoch.AddDays(3), 0), Is.False);
            Assert.That(desk.Reservations.IsAvailable(2, Epoch, Epoch.AddDays(3), 0), Is.True);

            InvalidDataException locked = Assert.Throws<InvalidDataException>(() => desk.Front.RequireAccess("party.family"));
            Assert.That(locked.Message, Is.EqualTo("Guest has no key."));

            ReceptionStay present = desk.Front.CheckIn("stay.family", 0, 0, 0);
            Assert.That(present.InHouse, Is.True);
            Assert.That(present.KeyId, Is.EqualTo("key.stay.family"));
            Assert.That(desk.Front.HasKey("party.family"), Is.True);
            Assert.That(household.OnSite, Is.True);
            Assert.That(household.SpentCents, Is.EqualTo(0));
            Assert.That(household.PitchId, Is.EqualTo("pitch.family"));
            desk.Front.RequireAccess("party.family");

            Assert.That(MoneyMath.ScalePerThousand(2_000, 32), Is.EqualTo(64));
            Assert.That(MoneyMath.ScalePerThousand(1_000, 500), Is.EqualTo(500));
            ReceptionStay left = desk.Front.CheckOut("stay.family", DepartureMinute, 2_000, 1_000);
            Assert.That(left.Departed, Is.True);
            Assert.That(left.MeterCents, Is.EqualTo(564));
            Assert.That(left.DueCents, Is.EqualTo(7_488 + 564));
            Assert.That(left.KeyId, Is.Null);
            Assert.That(desk.Front.HasKey("party.family"), Is.False);
            InvalidDataException cleared = Assert.Throws<InvalidDataException>(() => desk.Front.RequireAccess("party.family"));
            Assert.That(cleared.Message, Is.EqualTo("Guest has no key."));
            Assert.That(household.OnSite, Is.False);
            Assert.That(household.CheckedOut, Is.True);
            Assert.That(household.SpentCents, Is.EqualTo(0));
            Assert.That(desk.Guests.Memories.Count, Is.EqualTo(1));
            Assert.That(desk.Guests.Memories[0].PitchId, Is.EqualTo("pitch.family"));

            Assert.That(desk.Sanitary.Condition, Is.EqualTo(FacilityCondition.Dirty));
            Assert.That(desk.Sanitary.Operational, Is.True);
            Assert.That(desk.Sanitary.WorldState, Is.EqualTo("dirty"));
            Assert.That(desk.World.TryGet("sanitary.desk", out WorldRecord record), Is.True);
            Assert.That(record.State, Is.EqualTo("dirty"));
            Assert.That(Revenue(desk.Ledger), Is.EqualTo(9_360 + 564));
            Assert.That(desk.Ledger.BankCents, Is.EqualTo(OpeningBank + 9_360 + 564));
            Assert.That(desk.Ledger.Balance(LedgerAccount.CustomerDeposit), Is.EqualTo(0));
            Assert.That(desk.Ledger.Balance(LedgerAccount.Receivable), Is.EqualTo(0));
            Assert.That(desk.Ledger.Reconcile().Matches, Is.True);
            Assert.That(desk.Ledger.Reconcile().OpenDepositCents, Is.EqualTo(0));
            Assert.That(desk.Ledger.Entries.Count, Is.EqualTo(6));
            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));
            Assert.That(desk.Reservations.IsAvailable(1, Epoch.AddDays(3), Epoch.AddDays(4), DepartureMinute), Is.True);

            ReceptionStay next = desk.Front.Book("stay.next", "party.other", 1, Epoch.AddDays(3), Epoch.AddDays(4), DepartureMinute);
            Assert.That(next.Nights, Is.EqualTo(1));
            Assert.That(next.PitchId, Is.EqualTo(1));
            InvalidDataException again = Assert.Throws<InvalidDataException>(() =>
                desk.Front.CheckOut("stay.family", DepartureMinute, 2_000, 1_000));
            Assert.That(again.Message, Is.EqualTo("Guest has already departed."));
        }

        [Test]
        public void TheDeskShowsTheStayInBothLanguages()
        {
            Desk desk = OpenDesk();
            desk.Guests.Draw("party.family", GuestBook.FamilyProfileId, 0, DepartureMinute);
            desk.Front.Book("stay.family", "party.family", 1, Epoch, Epoch.AddDays(3), 0);

            ReceptionScreen screen = NewScreen();
            screen.Show(desk.Front, "stay.family", GameLanguage.German, 0);
            screen.Arm(0, DepartureMinute, 0, 0, 2_000, 1_000);
            VisualElement root = screen.GetComponent<UIDocument>().rootVisualElement;
            Assert.That(root.Q<Label>("reception-title").text, Is.EqualTo("Rezeption"));
            Assert.That(root.Q<Label>("lodging-caption").text, Is.EqualTo("Übernachtung"));
            Assert.That(root.Q<Label>("deposit-caption").text, Is.EqualTo("Anzahlung"));
            Assert.That(root.Q<Label>("meter-caption").text, Is.EqualTo("Zähler"));
            Assert.That(root.Q<Label>("due-caption").text, Is.EqualTo("Schlussrechnung"));
            Assert.That(root.Q<Label>("key-caption").text, Is.EqualTo("Schlüssel"));
            Assert.That(root.Q<Label>("lodging-cents").text, Is.EqualTo("9360"));
            Assert.That(root.Q<Label>("deposit-cents").text, Is.EqualTo("1872"));
            Assert.That(root.Q<Label>("meter-cents").text, Is.EqualTo("0"));
            Assert.That(root.Q<Label>("due-cents").text, Is.EqualTo("0"));
            Assert.That(root.Q<Label>("night-count").text, Is.EqualTo("3"));
            Assert.That(root.Q<Label>("key-state").text, Is.EqualTo("kein Schlüssel"));
            Assert.That(root.Q<Label>("night-0").text, Is.EqualTo("0001-04-01 1 stay.family"));
            Assert.That(root.Q<Label>("night-3").text, Is.EqualTo("0001-04-04 1 frei"));
            Assert.That(root.Q<Label>("night-4").text, Is.EqualTo("0001-04-01 2 frei"));
            Assert.That(root.Q<Button>("check-in").text, Is.EqualTo("Einchecken"));
            Assert.That(root.Q<Button>("check-out").text, Is.EqualTo("Abreise"));
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo(string.Empty));

            screen.CheckOut();
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo("Guest is not in house."));
            Assert.That(root.Q<Label>("key-state").text, Is.EqualTo("kein Schlüssel"));

            screen.CheckIn();
            Assert.That(root.Q<Label>("key-state").text, Is.EqualTo("key.stay.family"));
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo(string.Empty));
            screen.CheckOut();
            Assert.That(root.Q<Label>("meter-cents").text, Is.EqualTo("564"));
            Assert.That(root.Q<Label>("due-cents").text, Is.EqualTo("8052"));
            Assert.That(root.Q<Label>("key-state").text, Is.EqualTo("kein Schlüssel"));
            Assert.That(desk.Sanitary.Condition, Is.EqualTo(FacilityCondition.Dirty));
            Assert.That(desk.Front.HasKey("party.family"), Is.False);

            screen.UseLanguage(GameLanguage.English);
            Assert.That(root.Q<Label>("reception-title").text, Is.EqualTo("Reception"));
            Assert.That(root.Q<Label>("lodging-caption").text, Is.EqualTo("Lodging"));
            Assert.That(root.Q<Label>("due-caption").text, Is.EqualTo("Final invoice"));
            Assert.That(root.Q<Label>("key-caption").text, Is.EqualTo("Key"));
            Assert.That(root.Q<Label>("key-state").text, Is.EqualTo("no key"));
            Assert.That(root.Q<Label>("night-3").text, Is.EqualTo("0001-04-04 1 free"));
            Assert.That(root.Q<Button>("check-in").text, Is.EqualTo("Check in"));
            Assert.That(root.Q<Button>("check-out").text, Is.EqualTo("Depart"));
            Assert.That(root.Q<Button>("toggle-language").text, Is.EqualTo("Language: English"));
            Assert.That(root.Q<Label>("lodging-cents").text, Is.EqualTo("9360"));
            Assert.That(root.Q<Label>("due-cents").text, Is.EqualTo("8052"));
            Assert.That(UnityEngine.Object.FindObjectsByType<UIDocument>(FindObjectsInactive.Include), Has.Length.EqualTo(1));
            Assert.That(screen.GetComponent<AudioListener>() == null, Is.True);
            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));
        }

        private static ReceptionScreen NewScreen()
        {
            var host = new GameObject("Reception Screen");
            var document = host.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(
                "Assets/CampingEmpire/UI/OfflinePanelSettings.asset");
            Assert.That(document.panelSettings, Is.Not.Null);
            return host.AddComponent<ReceptionScreen>();
        }

        private static long Revenue(Ledger ledger)
        {
            long revenue = 0;
            foreach (LedgerEntry entry in ledger.Entries)
            {
                if (entry.IsReversed)
                    continue;
                foreach (LedgerLine line in entry.Lines)
                {
                    if (line.Account.Kind == AccountKind.Revenue)
                        revenue -= line.AmountCents;
                }
            }

            return revenue;
        }

        private static Desk OpenDesk()
        {
            Ledger ledger = Open(OpeningBank);
            var reservations = new ReservationBook(Epoch, new long[] { 1, 2 }, 1_440, 2_000, "stay");
            ChunkWorld world = ChunkWorld.CreateGraybox();
            FacilityBoard facilities = FacilityBoard.Open(world);
            Facility sanitary = facilities.Place("sanitary.desk", FacilityBoard.SanitaryId, 82_000, 56_000);
            GuestBook guests = GuestBook.Open(417);
            var pitch = new GuestPitch("pitch.family", 4, 0, true, false, true, false);
            ReceptionDesk front = ReceptionDesk.Open(ledger, reservations, Schedule(), guests, facilities, "sanitary.desk",
                pitch, "direct", "stay", Epoch, new long[] { 1, 2 });
            return new Desk(ledger, reservations, guests, facilities, world, sanitary, front);
        }

        private static QuoteSchedule Schedule()
        {
            CareerScenario scenario = CareerScenarioJson.Decode(
                File.ReadAllBytes("Assets/CampingEmpire/Content/CareerScenario.json"));
            StandardTariff tariff = scenario.Tariffs;
            return new QuoteSchedule(tariff.PitchNightCents, tariff.AdultCents, 0, 0, tariff.DogCents,
                tariff.PowerCentsPerKwh, tariff.WaterCentsPerCubicMeter, tariff.Season, SeasonCalendar.Meteorological,
                0, 0, 0, new[] { new ChannelRule("direct", 0) }, Array.Empty<DiscountRule>(), new[]
                {
                    new CancellationRule(0, 10_000),
                    new CancellationRule(7, 5_000),
                    new CancellationRule(14, 0)
                });
        }

        private static Ledger Open(long bankCents)
        {
            var scenario = new CareerScenario(1, "career", Epoch, new Lease("meadow-county", 10_000, 0),
                new StandardTariff(0, 0, 0, 0, 0, new SeasonBasisPoints(0, 0, 0, 0)),
                Array.Empty<ScenarioParcel>(), Array.Empty<ScenarioSupply>(),
                new[] { new OpeningEntry(1, OpeningKind.Bank, 0, bankCents) });
            return Ledger.Open(scenario.Open(1, new ContentCatalog(1, Array.Empty<ContentDefinition>())));
        }

        private sealed class Desk
        {
            public Ledger Ledger { get; }
            public ReservationBook Reservations { get; }
            public GuestBook Guests { get; }
            public FacilityBoard Facilities { get; }
            public ChunkWorld World { get; }
            public Facility Sanitary { get; }
            public ReceptionDesk Front { get; }

            public Desk(Ledger ledger, ReservationBook reservations, GuestBook guests, FacilityBoard facilities, ChunkWorld world,
                Facility sanitary, ReceptionDesk front)
            {
                Ledger = ledger;
                Reservations = reservations;
                Guests = guests;
                Facilities = facilities;
                World = world;
                Sanitary = sanitary;
                Front = front;
            }
        }
    }
}
