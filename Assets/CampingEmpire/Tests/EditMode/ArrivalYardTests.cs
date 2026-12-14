using System;
using System.Collections.Generic;
using System.IO;
using CampingEmpire.Core;
using CampingEmpire.UnityAdapters;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CampingEmpire.Tests
{
    public sealed class ArrivalYardTests
    {
        private static readonly DateTime Epoch = new DateTime(1, 4, 1);
        private static readonly PathPoint Apron = new PathPoint(80_000, 53_199);

        [TearDown]
        public void DestroyYard()
        {
            var views = UnityEngine.Object.FindObjectsByType<ArrivalView>(FindObjectsInactive.Include);
            foreach (var view in views)
            {
                if (view != null)
                    UnityEngine.Object.DestroyImmediate(view.gameObject);
            }
        }

        [Test]
        public void TwoArrivalsQueueWithoutOverlapAndThenLeave()
        {
            Assert.That(ArrivalYard.WidthCentimeters(ArrivalVehicle.Caravan), Is.EqualTo(250));
            Assert.That(ArrivalYard.LengthCentimeters(ArrivalVehicle.Caravan), Is.EqualTo(500));
            Desk desk = OpenDesk();
            long bank = desk.Ledger.BankCents;
            int entries = desk.Ledger.Entries.Count;
            desk.Book.Draw("party.one", GuestBook.FamilyProfileId, 60, 200);
            desk.Book.Draw("party.two", GuestBook.FamilyProfileId, 60, 200);
            desk.Yard.Book("party.one", ArrivalVehicle.Caravan, "pitch.one");
            desk.Yard.Book("party.two", ArrivalVehicle.Caravan, "pitch.two");
            desk.Yard.AdvanceTo(60);
            desk.Yard.Approach("party.one", 60);
            desk.Yard.Approach("party.two", 60);

            desk.Yard.AdvanceTo(61);
            ArrivalVehicleState first = desk.Yard.Vehicle("party.one");
            ArrivalVehicleState second = desk.Yard.Vehicle("party.two");
            Assert.That(first.Phase, Is.EqualTo(ArrivalPhase.Driving));
            Assert.That(first.OnDrive, Is.True);
            Assert.That(first.FromCentimeters, Is.EqualTo(0));
            Assert.That(first.UntilCentimeters, Is.EqualTo(500));
            Assert.That(first.XCentimeters, Is.EqualTo(80_000));
            Assert.That(first.ZCentimeters, Is.EqualTo(51_699));
            Assert.That(first.Late, Is.False);
            Assert.That(second.Phase, Is.EqualTo(ArrivalPhase.Waiting));
            Assert.That(second.OnDrive, Is.False);
            Assert.That(second.ZCentimeters, Is.EqualTo(51_199));
            Assert.That(IntervalsOverlap(first, second), Is.False);

            desk.Yard.AdvanceTo(62);
            first = desk.Yard.Vehicle("party.one");
            second = desk.Yard.Vehicle("party.two");
            Assert.That(first.FromCentimeters, Is.EqualTo(500));
            Assert.That(first.UntilCentimeters, Is.EqualTo(1_000));
            Assert.That(first.ZCentimeters, Is.EqualTo(52_199));
            Assert.That(second.Phase, Is.EqualTo(ArrivalPhase.Driving));
            Assert.That(second.FromCentimeters, Is.EqualTo(0));
            Assert.That(second.UntilCentimeters, Is.EqualTo(500));
            Assert.That(second.ZCentimeters, Is.EqualTo(51_699));
            Assert.That(IntervalsOverlap(first, second), Is.False);

            desk.Yard.AdvanceTo(65);
            first = desk.Yard.Vehicle("party.one");
            second = desk.Yard.Vehicle("party.two");
            Assert.That(first.Phase, Is.EqualTo(ArrivalPhase.Parked));
            Assert.That(first.OnDrive, Is.False);
            Assert.That(first.ZCentimeters, Is.EqualTo(53_199));
            Assert.That(second.Phase, Is.EqualTo(ArrivalPhase.Parked));
            Assert.That(second.OnDrive, Is.False);
            Assert.That(desk.Yard.Visible().Count, Is.EqualTo(2));

            desk.Yard.Depart("party.one", 65);
            desk.Yard.AdvanceTo(66);
            first = desk.Yard.Vehicle("party.one");
            second = desk.Yard.Vehicle("party.two");
            Assert.That(first.Phase, Is.EqualTo(ArrivalPhase.Departing));
            Assert.That(first.OnDrive, Is.True);
            Assert.That(first.FromCentimeters, Is.EqualTo(1_500));
            Assert.That(first.UntilCentimeters, Is.EqualTo(2_000));
            Assert.That(second.Phase, Is.EqualTo(ArrivalPhase.Parked));
            Assert.That(second.OnDrive, Is.False);
            Assert.That(IntervalsOverlap(first, second), Is.False);

            desk.Yard.AdvanceTo(70);
            first = desk.Yard.Vehicle("party.one");
            Assert.That(first.Phase, Is.EqualTo(ArrivalPhase.Left));
            Assert.That(first.OnDrive, Is.False);
            Assert.That(desk.Yard.Visible().Count, Is.EqualTo(1));
            Assert.That(desk.Book.Require("party.one").SpentCents, Is.EqualTo(0));
            Assert.That(desk.Ledger.BankCents, Is.EqualTo(bank));
            Assert.That(desk.Ledger.Entries.Count, Is.EqualTo(entries));
            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));

            ArrivalView view = ArrivalView.Present(desk.Yard);
            ArrivalMarker marker = view.transform.Find("arrival-party.two").GetComponent<ArrivalMarker>();
            Assert.That(marker.HouseholdId, Is.EqualTo("party.two"));
            Assert.That(marker.Phase, Is.EqualTo(ArrivalPhase.Parked));
            Assert.That(marker.Vehicle, Is.EqualTo(ArrivalVehicle.Caravan));
            Assert.That(marker.transform.localPosition, Is.EqualTo(new Vector3(800f, 0f, 53_199 / 100f)));
            Mesh mesh = marker.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.name, Is.EqualTo("arrival-volume"));
            Assert.That(mesh.hideFlags, Is.EqualTo(HideFlags.HideAndDontSave));
            Assert.That(mesh.bounds.min, Is.EqualTo(Vector3.zero));
            Assert.That(mesh.bounds.max, Is.EqualTo(new Vector3(2.5f, 2f, 5f)));
            Assert.That(marker.GetComponent<Collider>() == null, Is.True);
            Assert.That(view.GetComponent<AudioListener>() == null, Is.True);
            Assert.That(PrefabUtility.GetCorrespondingObjectFromSource(marker.gameObject) == null, Is.True);
            Assert.That(UnityEngine.Object.FindObjectsByType<ArrivalView>(FindObjectsInactive.Include).Length, Is.EqualTo(1));
        }

        [Test]
        public void WrongVehicleSizeNeverEnters()
        {
            Desk desk = OpenDesk();
            long bank = desk.Ledger.BankCents;
            int entries = desk.Ledger.Entries.Count;
            desk.Book.Draw("party.tent", GuestBook.NatureProfileId, 60, 200);
            desk.Book.Draw("party.home", GuestBook.NatureProfileId, 60, 200);
            desk.Yard.AdvanceTo(60);

            InvalidDataException pitch = Assert.Throws<InvalidDataException>(() =>
                desk.Yard.Book("party.tent", ArrivalVehicle.Caravan, "pitch.tent"));
            Assert.That(pitch.Message, Is.EqualTo("Pitch rejects this vehicle."));
            InvalidDataException drive = Assert.Throws<InvalidDataException>(() =>
                desk.Yard.Book("party.home", ArrivalVehicle.Motorhome, "pitch.wide"));
            Assert.That(drive.Message, Is.EqualTo("Vehicle does not fit the drive."));
            Assert.That(desk.Yard.Visible().Count, Is.EqualTo(0));
            Assert.That(desk.Ledger.BankCents, Is.EqualTo(bank));
            Assert.That(desk.Ledger.Entries.Count, Is.EqualTo(entries));
            Assert.That(desk.Book.Require("party.tent").SpentCents, Is.EqualTo(0));
        }

        [Test]
        public void NoShowAndLateArrivalStayDistinct()
        {
            Desk desk = OpenDesk();
            desk.Book.Draw("party.miss", GuestBook.FamilyProfileId, 60, 90);
            desk.Book.Draw("party.late", GuestBook.FamilyProfileId, 60, 120);
            desk.Yard.Book("party.miss", ArrivalVehicle.Tent, "pitch.tent");
            desk.Yard.Book("party.late", ArrivalVehicle.Tent, "pitch.one");

            desk.Yard.AdvanceTo(59);
            InvalidDataException early = Assert.Throws<InvalidDataException>(() => desk.Yard.Approach("party.late", 59));
            Assert.That(early.Message, Is.EqualTo("Guest has not arrived."));
            Assert.That(desk.Yard.Vehicle("party.late").Phase, Is.EqualTo(ArrivalPhase.Expected));

            desk.Yard.AdvanceTo(61);
            desk.Yard.Approach("party.late", 61);
            ArrivalVehicleState late = desk.Yard.Vehicle("party.late");
            Assert.That(late.Late, Is.True);
            Assert.That(late.Phase, Is.EqualTo(ArrivalPhase.Waiting));

            desk.Yard.AdvanceTo(89);
            Assert.That(desk.Yard.Vehicle("party.miss").Phase, Is.EqualTo(ArrivalPhase.Expected));
            Assert.That(desk.Yard.Vehicle("party.late").Phase, Is.EqualTo(ArrivalPhase.Parked));
            desk.Yard.AdvanceTo(90);
            Assert.That(desk.Yard.Vehicle("party.miss").Phase, Is.EqualTo(ArrivalPhase.NoShow));
            Assert.That(desk.Yard.Vehicle("party.late").Phase, Is.EqualTo(ArrivalPhase.Parked));
            Assert.That(desk.Yard.Visible().Count, Is.EqualTo(1));
            InvalidDataException missed = Assert.Throws<InvalidDataException>(() => desk.Yard.Approach("party.miss", 90));
            Assert.That(missed.Message, Is.EqualTo("Guest did not arrive."));
            InvalidDataException backwards = Assert.Throws<InvalidDataException>(() => desk.Yard.AdvanceTo(89));
            Assert.That(backwards.Message, Is.EqualTo("Day minute cannot go backwards."));
        }

        private static bool IntervalsOverlap(ArrivalVehicleState left, ArrivalVehicleState right)
        {
            if (!left.OnDrive || !right.OnDrive)
                return false;
            return left.FromCentimeters < right.UntilCentimeters && right.FromCentimeters < left.UntilCentimeters;
        }

        private static Desk OpenDesk()
        {
            Ledger ledger = Open(200_000);
            PathNetwork network = PathNetwork.Open(ledger);
            BuiltPath drive = network.Apply(new BuildPathCommand(
                "lane.drive", PathUse.Vehicle, PathSurface.Paved, ArrivalYard.NarrowDriveCentimeters, false, 40,
                new[] { PathNetwork.Gate, Apron }));
            Assert.That(drive.LengthCentimeters, Is.EqualTo(2_000));
            Assert.That(drive.Points.Count, Is.EqualTo(21));
            var pitches = new List<ArrivalPitch>
            {
                new ArrivalPitch("pitch.one", Apron, 250, 500),
                new ArrivalPitch("pitch.two", Apron, 250, 500),
                new ArrivalPitch("pitch.tent", Apron, 200, 400),
                new ArrivalPitch("pitch.wide", Apron, 300, 800)
            };
            GuestBook guests = GuestBook.Open(417);
            return new Desk(ledger, ArrivalYard.Open(network, guests, pitches), guests);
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
            public Desk(Ledger ledger, ArrivalYard yard, GuestBook book)
            {
                Ledger = ledger;
                Yard = yard;
                Book = book;
            }

            public Ledger Ledger { get; }
            public ArrivalYard Yard { get; }
            public GuestBook Book { get; }
        }
    }
}
