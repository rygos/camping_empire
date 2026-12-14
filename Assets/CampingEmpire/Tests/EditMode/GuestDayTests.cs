using System;
using System.IO;
using CampingEmpire.Core;
using CampingEmpire.UnityAdapters;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CampingEmpire.Tests
{
    public sealed class GuestDayTests
    {
        private static readonly DateTime Epoch = new DateTime(1, 4, 1);
        private static readonly PathPoint Stand = new PathPoint(80_000, 54_000);

        [TearDown]
        public void DestroyYard()
        {
            var found = GameObject.Find(GuestView.RootName);
            if (found != null)
                UnityEngine.Object.DestroyImmediate(found);

            var views = UnityEngine.Object.FindObjectsByType<GuestView>(FindObjectsInactive.Include);
            foreach (var view in views)
            {
                if (view != null)
                    UnityEngine.Object.DestroyImmediate(view.gameObject);
            }
        }

        [Test]
        public void GuestShowersThenRestsAlongThePath()
        {
            Assert.That(GuestDay.ShowerUtility - 20_000, Is.GreaterThan(GuestDay.RestUtility));
            Yard yard = OpenYard(false, true);
            Assert.That(yard.Ledger.BankCents, Is.EqualTo(700_000));
            Assert.That(yard.Ledger.Entries.Count, Is.EqualTo(2));
            GuestHousehold household = Arrive(yard, "party.one", 60);

            yard.Day.AdvanceTo(60);
            GuestWalker walker = yard.Day.Walker("party.one");
            Assert.That(walker.Activity, Is.EqualTo(GuestActivity.Idle));
            Assert.That(walker.XCentimeters, Is.EqualTo(80_000));
            Assert.That(walker.ZCentimeters, Is.EqualTo(54_000));
            Assert.That(walker.Showered, Is.False);
            Assert.That(walker.Rested, Is.False);

            yard.Day.AdvanceTo(61);
            walker = yard.Day.Walker("party.one");
            Assert.That(walker.Activity, Is.EqualTo(GuestActivity.Walking));
            Assert.That(walker.TargetId, Is.EqualTo("sanitary.far"));
            Assert.That(walker.XCentimeters, Is.EqualTo(89_000));
            Assert.That(walker.ZCentimeters, Is.EqualTo(54_000));

            yard.Day.AdvanceTo(62);
            walker = yard.Day.Walker("party.one");
            Assert.That(walker.Activity, Is.EqualTo(GuestActivity.Showering));
            Assert.That(walker.TargetId, Is.EqualTo("sanitary.far"));
            Assert.That(walker.XCentimeters, Is.EqualTo(90_000));
            Assert.That(walker.ZCentimeters, Is.EqualTo(54_000));

            yard.Day.AdvanceTo(72);
            walker = yard.Day.Walker("party.one");
            Assert.That(walker.Showered, Is.True);
            Assert.That(walker.Rested, Is.False);
            Assert.That(walker.Activity, Is.EqualTo(GuestActivity.Walking));
            Assert.That(walker.TargetId, Is.EqualTo(GuestDay.StandGoalId));
            Assert.That(walker.XCentimeters, Is.EqualTo(81_000));
            Assert.That(walker.ZCentimeters, Is.EqualTo(54_000));

            yard.Day.AdvanceTo(73);
            walker = yard.Day.Walker("party.one");
            Assert.That(walker.Activity, Is.EqualTo(GuestActivity.Resting));
            Assert.That(walker.XCentimeters, Is.EqualTo(80_000));
            Assert.That(walker.ZCentimeters, Is.EqualTo(54_000));

            yard.Day.AdvanceTo(83);
            walker = yard.Day.Walker("party.one");
            Assert.That(walker.Activity, Is.EqualTo(GuestActivity.Idle));
            Assert.That(walker.Showered, Is.True);
            Assert.That(walker.Rested, Is.True);
            Assert.That(walker.XCentimeters, Is.EqualTo(80_000));
            Assert.That(walker.ZCentimeters, Is.EqualTo(54_000));
            Assert.That(household.SpentCents, Is.EqualTo(0));
            Assert.That(yard.Ledger.BankCents, Is.EqualTo(700_000));
            Assert.That(yard.Ledger.Entries.Count, Is.EqualTo(2));
            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));
        }

        [Test]
        public void SecondGuestWaitsWhenTheShowerIsFull()
        {
            Yard yard = OpenYard(true, true);
            GuestHousehold firstHousehold = Arrive(yard, "party.a", 60);
            GuestHousehold secondHousehold = Arrive(yard, "party.b", 60);

            yard.Day.AdvanceTo(61);
            GuestWalker first = yard.Day.Walker("party.a");
            GuestWalker second = yard.Day.Walker("party.b");
            Assert.That(first.Activity, Is.EqualTo(GuestActivity.Showering));
            Assert.That(first.TargetId, Is.EqualTo("sanitary.near"));
            Assert.That(first.XCentimeters, Is.EqualTo(81_000));
            Assert.That(second.Activity, Is.EqualTo(GuestActivity.Waiting));
            Assert.That(second.TargetId, Is.EqualTo("sanitary.near"));
            Assert.That(second.XCentimeters, Is.EqualTo(81_000));
            Assert.That(second.ZCentimeters, Is.EqualTo(54_000));

            yard.Day.AdvanceTo(70);
            first = yard.Day.Walker("party.a");
            second = yard.Day.Walker("party.b");
            Assert.That(first.Activity, Is.EqualTo(GuestActivity.Showering));
            Assert.That(second.Activity, Is.EqualTo(GuestActivity.Waiting));
            Assert.That(second.TargetId, Is.EqualTo("sanitary.near"));

            yard.Day.AdvanceTo(71);
            first = yard.Day.Walker("party.a");
            second = yard.Day.Walker("party.b");
            Assert.That(second.Activity, Is.EqualTo(GuestActivity.Showering));
            Assert.That(second.TargetId, Is.EqualTo("sanitary.near"));
            Assert.That(second.XCentimeters, Is.EqualTo(81_000));
            Assert.That(first.Activity, Is.EqualTo(GuestActivity.Resting));
            Assert.That(first.Showered, Is.True);
            Assert.That(first.XCentimeters, Is.EqualTo(80_000));
            Assert.That(first.ZCentimeters, Is.EqualTo(54_000));
            Assert.That(firstHousehold.SpentCents, Is.EqualTo(0));
            Assert.That(secondHousehold.SpentCents, Is.EqualTo(0));
            Assert.That(yard.Ledger.BankCents, Is.EqualTo(700_000));
            Assert.That(yard.Ledger.Entries.Count, Is.EqualTo(2));
        }

        [Test]
        public void BlockedShowerUsesTheOpenAlternative()
        {
            Yard yard = OpenYard(true, true);
            yard.Facilities.Break("sanitary.near");
            Arrive(yard, "party.one", 60);

            yard.Day.AdvanceTo(61);
            GuestWalker walker = yard.Day.Walker("party.one");
            Assert.That(walker.Activity, Is.EqualTo(GuestActivity.Walking));
            Assert.That(walker.TargetId, Is.EqualTo("sanitary.far"));
            Assert.That(walker.XCentimeters, Is.EqualTo(89_000));
            Assert.That(walker.ZCentimeters, Is.EqualTo(54_000));

            yard.Day.AdvanceTo(62);
            walker = yard.Day.Walker("party.one");
            Assert.That(walker.Activity, Is.EqualTo(GuestActivity.Showering));
            Assert.That(walker.TargetId, Is.EqualTo("sanitary.far"));
            Assert.That(walker.XCentimeters, Is.EqualTo(90_000));
            Assert.That(walker.ZCentimeters, Is.EqualTo(54_000));
            Assert.That(yard.Ledger.Entries.Count, Is.EqualTo(2));
        }

        [Test]
        public void ArrivalBlocksServiceAndTheMarkerFollowsTheWalk()
        {
            Yard yard = OpenYard(false, true);
            yard.Book.Draw("party.one", GuestBook.FamilyProfileId, 30, 1_440);
            yard.Day.SetStand("party.one", Stand);

            InvalidDataException early = Assert.Throws<InvalidDataException>(() => yard.Book.CheckIn("party.one", 29));
            Assert.That(early.Message, Is.EqualTo("Guest has not arrived."));
            yard.Day.AdvanceTo(29);
            GuestWalker walker = yard.Day.Walker("party.one");
            Assert.That(walker.Activity, Is.EqualTo(GuestActivity.Idle));
            Assert.That(walker.XCentimeters, Is.EqualTo(80_000));
            Assert.That(walker.ZCentimeters, Is.EqualTo(54_000));
            Assert.That(yard.Day.Visible().Count, Is.EqualTo(0));

            GuestView hidden = GuestView.Present(yard.Day);
            Assert.That(hidden.gameObject.name, Is.EqualTo(GuestView.RootName));
            Assert.That(hidden.transform.childCount, Is.Zero);
            Assert.That(hidden.GetComponent<AudioListener>() == null, Is.True);

            yard.Book.CheckIn("party.one", 30);
            yard.Day.AdvanceTo(30);
            GuestView view = GuestView.Present(yard.Day);
            GuestMarker marker = view.GetComponentInChildren<GuestMarker>();
            Assert.That(marker.gameObject.name, Is.EqualTo("guest-party.one"));
            Assert.That(marker.HouseholdId, Is.EqualTo("party.one"));
            Assert.That(marker.Activity, Is.EqualTo(GuestActivity.Idle));
            Assert.That(marker.transform.localPosition, Is.EqualTo(new Vector3(800f, 0f, 540f)));
            Assert.That(marker.transform.localRotation, Is.EqualTo(Quaternion.identity));
            Assert.That(marker.transform.localScale, Is.EqualTo(Vector3.one));
            Mesh mesh = marker.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.name, Is.EqualTo("guest-volume"));
            Assert.That(mesh.hideFlags, Is.EqualTo(HideFlags.HideAndDontSave));
            Assert.That(mesh.bounds.min, Is.EqualTo(Vector3.zero));
            Assert.That(mesh.bounds.max, Is.EqualTo(new Vector3(0.6f, 1.8f, 0.6f)));
            Assert.That(marker.GetComponent<Collider>() == null, Is.True);
            Assert.That(view.GetComponent<AudioListener>() == null, Is.True);
            Assert.That(PrefabUtility.GetCorrespondingObjectFromSource(marker.gameObject) == null, Is.True);
            foreach (Component component in marker.GetComponents<Component>())
                Assert.That(component.GetType().Name, Does.Not.Contain("NavMesh"));

            yard.Day.AdvanceTo(31);
            GuestView.Present(yard.Day);
            marker = view.GetComponentInChildren<GuestMarker>();
            Assert.That(marker.Activity, Is.EqualTo(GuestActivity.Walking));
            Assert.That(marker.TargetId, Is.EqualTo("sanitary.far"));
            Assert.That(marker.transform.localPosition, Is.EqualTo(new Vector3(890f, 0f, 540f)));
            Assert.That(PrefabUtility.GetCorrespondingObjectFromSource(marker.gameObject) == null, Is.True);

            InvalidDataException backwards = Assert.Throws<InvalidDataException>(() => yard.Day.AdvanceTo(30));
            Assert.That(backwards.Message, Is.EqualTo("Day minute cannot go backwards."));
            InvalidDataException negative = Assert.Throws<InvalidDataException>(() => yard.Day.AdvanceTo(-1));
            Assert.That(negative.Message, Is.EqualTo("Day minute cannot be negative."));
            Assert.Throws<ArgumentNullException>(() => GuestView.Present(null));
            Assert.That(UnityEngine.Object.FindObjectsByType<GuestView>(FindObjectsInactive.Include), Has.Length.EqualTo(1));
            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));
        }

        private static GuestHousehold Arrive(Yard yard, string id, int minute)
        {
            GuestHousehold household = yard.Book.Draw(id, GuestBook.FamilyProfileId, minute, 1_440);
            yard.Day.SetStand(id, Stand);
            yard.Book.CheckIn(id, minute);
            return household;
        }

        private static Yard OpenYard(bool near, bool far)
        {
            Ledger ledger = Open(1_000_000);
            PathNetwork paths = PathNetwork.Open(ledger);
            paths.Apply(Foot("lane.day", 80_000, 54_000, 100_000, 54_000));
            FacilityBoard facilities = FacilityBoard.Open(ChunkWorld.CreateGraybox());
            if (near)
                facilities.Place("sanitary.near", FacilityBoard.SanitaryId, 81_000, 54_000);
            if (far)
                facilities.Place("sanitary.far", FacilityBoard.SanitaryId, 90_000, 54_000);
            GuestBook book = GuestBook.Open(417);
            return new Yard(ledger, book, GuestDay.Open(book, paths, facilities), facilities);
        }

        private static BuildPathCommand Foot(string id, long x0, long z0, long x1, long z1, int width = 120,
            bool wheelchair = true, PathSurface surface = PathSurface.Paved) =>
            new BuildPathCommand(id, PathUse.Foot, surface, width, wheelchair, 40, new[]
            {
                new PathPoint(x0, z0),
                new PathPoint(x1, z1)
            });

        private static Ledger Open(long bankCents)
        {
            var scenario = new CareerScenario(1, "career", Epoch, new Lease("meadow-county", 10_000, 0),
                new StandardTariff(0, 0, 0, 0, 0, new SeasonBasisPoints(0, 0, 0, 0)),
                Array.Empty<ScenarioParcel>(), Array.Empty<ScenarioSupply>(),
                new[] { new OpeningEntry(1, OpeningKind.Bank, 0, bankCents) });
            return Ledger.Open(scenario.Open(1, new ContentCatalog(1, Array.Empty<ContentDefinition>())));
        }

        private sealed class Yard
        {
            public Ledger Ledger { get; }
            public GuestBook Book { get; }
            public GuestDay Day { get; }
            public FacilityBoard Facilities { get; }

            public Yard(Ledger ledger, GuestBook book, GuestDay day, FacilityBoard facilities)
            {
                Ledger = ledger;
                Book = book;
                Day = day;
                Facilities = facilities;
            }
        }
    }
}
