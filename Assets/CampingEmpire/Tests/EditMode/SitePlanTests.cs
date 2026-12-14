using System;
using System.IO;
using CampingEmpire.Core;
using CampingEmpire.UnityAdapters;
using NUnit.Framework;
using UnityEngine;

namespace CampingEmpire.Tests
{
    public sealed class SitePlanTests
    {
        private static readonly DateTime Epoch = new DateTime(1, 4, 1);

        [TearDown]
        public void DestroyPlanner()
        {
            var views = UnityEngine.Object.FindObjectsByType<PlannerView>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var view in views)
            {
                if (view != null)
                    UnityEngine.Object.DestroyImmediate(view.gameObject);
            }

            var cameras = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var camera in cameras)
            {
                if (camera != null && camera.gameObject.name == "Plan Camera")
                    UnityEngine.Object.DestroyImmediate(camera.gameObject);
            }
        }

        [Test]
        public void FreeSeventeenDegreesAndGridSnap()
        {
            Ledger ledger = Open(100);
            SitePlan plan = SitePlan.Open(ledger);
            PlanDraft free = plan.PoseOf(Command("pad.one", 80_000, 54_000, 17_000, false));

            Assert.That(free.RotationMillidegrees, Is.EqualTo(17_000));
            Assert.That(free.PivotXCentimeters, Is.EqualTo(80_000));
            Assert.That(free.PivotZCentimeters, Is.EqualTo(54_000));
            Assert.That(free.CostCents, Is.EqualTo(180_000));
            Assert.That(600L * 1_000L * SitePlan.CentsPerSquareMeter / 10_000L, Is.EqualTo(180_000));
            Assert.That(free.Footprint[0], Is.EqualTo(new PlanPoint(79_567, 53_610)));
            Assert.That(free.Footprint[1], Is.EqualTo(new PlanPoint(80_141, 53_434)));
            Assert.That(free.Footprint[2], Is.EqualTo(new PlanPoint(80_433, 54_390)));
            Assert.That(free.Footprint[3], Is.EqualTo(new PlanPoint(79_859, 54_566)));

            PlanDraft grid = plan.PoseOf(Command("pad.grid", 80_050, 54_040, 17_000, true));
            Assert.That(grid.RotationMillidegrees, Is.EqualTo(15_000));
            Assert.That(grid.PivotXCentimeters, Is.EqualTo(80_100));
            Assert.That(grid.PivotZCentimeters, Is.EqualTo(54_000));
            Assert.That(grid.Footprint[0], Is.EqualTo(new PlanPoint(79_681, 53_595)));
            Assert.That(grid.Footprint[0], Is.Not.EqualTo(free.Footprint[0]));

            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));
            Assert.That(ChunkWorld.StartXCentimeters, Is.GreaterThanOrEqualTo(SitePlan.LandMinXCentimeters));
            Assert.That(ChunkWorld.StartXCentimeters, Is.LessThan(SitePlan.LandMaxXCentimeters));
            Assert.That(ChunkWorld.StartZCentimeters, Is.GreaterThanOrEqualTo(SitePlan.LandMinZCentimeters));
            Assert.That(ChunkWorld.StartZCentimeters, Is.LessThan(SitePlan.LandMaxZCentimeters));
            Assert.That((SitePlan.LandMaxXCentimeters - SitePlan.LandMinXCentimeters)
                * (SitePlan.LandMaxZCentimeters - SitePlan.LandMinZCentimeters), Is.EqualTo(100_000_000L));
            Assert.That(plan.Parcels, Is.Empty);
            Assert.That(ledger.Entries, Has.Count.EqualTo(1));
            Assert.That(ledger.BankCents, Is.EqualTo(100));
        }

        [Test]
        public void OverlapOutsideAndShortFundsLeaveTheBank()
        {
            Ledger rich = Open(500_000);
            SitePlan plan = SitePlan.Open(rich);
            plan.Apply(Command("pad.one", 80_000, 54_000, 0, false));
            long bank = rich.BankCents;
            int entries = rich.Entries.Count;
            Assert.That(bank, Is.EqualTo(320_000));

            InvalidDataException overlap = Assert.Throws<InvalidDataException>(() =>
                plan.Apply(Command("pad.lap", 80_000, 54_000, 0, false)));
            Assert.That(overlap.Message, Does.Contain("overlaps"));
            InvalidDataException outside = Assert.Throws<InvalidDataException>(() =>
                plan.Apply(Command("pad.out", 70_000, 54_000, 0, false)));
            Assert.That(outside.Message, Does.Contain("outside"));
            Assert.That(rich.BankCents, Is.EqualTo(bank));
            Assert.That(rich.Entries, Has.Count.EqualTo(entries));

            PlacedParcel adjacent = plan.Apply(Command("pad.edge", 80_600, 54_000, 0, false));
            Assert.That(adjacent.Footprint[0].XCentimeters, Is.EqualTo(80_300));
            Assert.That(rich.BankCents, Is.EqualTo(140_000));
            Assert.That(rich.Entries, Has.Count.EqualTo(entries + 1));

            Ledger poor = Open(200_000);
            SitePlan shortFunds = SitePlan.Open(poor);
            shortFunds.Apply(Command("pad.one", 80_000, 54_000, 0, false));
            Assert.That(poor.BankCents, Is.EqualTo(20_000));
            InvalidDataException broke = Assert.Throws<InvalidDataException>(() =>
                shortFunds.Apply(Command("pad.two", 82_000, 54_000, 0, false)));
            Assert.That(broke.Message, Does.Contain("bank"));
            Assert.That(poor.BankCents, Is.EqualTo(20_000));
            Assert.That(poor.Entries, Has.Count.EqualTo(2));
            Assert.That(poor.Balance(LedgerAccount.Expense(SitePlan.BuildCostCenter)), Is.EqualTo(180_000));
        }

        [Test]
        public void ValidBuildPostsOneManualEntry()
        {
            Ledger ledger = Open(500_000);
            SitePlan plan = SitePlan.Open(ledger);
            PlacedParcel placed = plan.Apply(new PlaceParcelCommand(
                "pad.one", SitePlan.PitchPadId, 80_000, 54_000, 0, false, 40, SitePlan.PitchPolygon()));

            Assert.That(placed.Id, Is.EqualTo("pad.one"));
            Assert.That(placed.EventId, Is.EqualTo("build:pad.one"));
            Assert.That(placed.CostCents, Is.EqualTo(180_000));
            Assert.That(placed.RotationMillidegrees, Is.EqualTo(0));
            Assert.That(plan.Parcels, Has.Count.EqualTo(1));
            Assert.That(ledger.BankCents, Is.EqualTo(320_000));
            Assert.That(ledger.Balance(LedgerAccount.Expense("build")), Is.EqualTo(180_000));
            Assert.That(ledger.Balance(LedgerAccount.Equity), Is.EqualTo(-500_000));

            LedgerEntry entry = ledger.Entries[ledger.Entries.Count - 1];
            Assert.That(entry.Kind, Is.EqualTo(LedgerEntryKind.Manual));
            Assert.That(entry.EventId, Is.EqualTo("build:pad.one"));
            Assert.That(entry.ElapsedMinutes, Is.EqualTo(40));
            Assert.That(entry.Lines[0].Account.Kind, Is.EqualTo(AccountKind.Expense));
            Assert.That(entry.Lines[0].Account.CostCenter, Is.EqualTo("build"));
            Assert.That(entry.Lines[0].AmountCents, Is.EqualTo(180_000));
            Assert.That(entry.Lines[1].Account.Kind, Is.EqualTo(AccountKind.Bank));
            Assert.That(entry.Lines[1].AmountCents, Is.EqualTo(-180_000));

            long bank = ledger.BankCents;
            Assert.Throws<InvalidDataException>(() => plan.Apply(Command("pad.one", 82_000, 54_000, 0, false)));
            Assert.That(ledger.BankCents, Is.EqualTo(bank));
            Assert.That(ledger.Entries, Has.Count.EqualTo(2));
            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));
        }

        [Test]
        public void MalformedPolygonsDoNotPost()
        {
            Ledger ledger = Open(500_000);
            SitePlan plan = SitePlan.Open(ledger);
            PlanPoint[] clockwise = SitePlan.PitchPolygon();
            Array.Reverse(clockwise);
            PlanPoint[] dent =
            {
                new PlanPoint(0, 0),
                new PlanPoint(500, 0),
                new PlanPoint(500, 500),
                new PlanPoint(250, 100)
            };
            PlanPoint[] tiny =
            {
                new PlanPoint(-50, -50),
                new PlanPoint(50, -50),
                new PlanPoint(50, 50),
                new PlanPoint(-50, 50)
            };

            Assert.Throws<ArgumentNullException>(() => SitePlan.Open(null));
            Assert.Throws<ArgumentNullException>(() => plan.Apply(null));
            Assert.Throws<InvalidDataException>(() => plan.Apply(new PlaceParcelCommand(
                "pad.bad", "base.other", 80_000, 54_000, 0, false, 0, SitePlan.PitchPolygon())));
            Assert.That(Assert.Throws<InvalidDataException>(() => plan.Apply(new PlaceParcelCommand(
                "pad.cw", SitePlan.PitchPadId, 80_000, 54_000, 0, false, 0, clockwise))).Message,
                Does.Contain("convex"));
            Assert.That(Assert.Throws<InvalidDataException>(() => plan.Apply(new PlaceParcelCommand(
                "pad.dent", SitePlan.PitchPadId, 80_000, 54_000, 0, false, 0, dent))).Message,
                Does.Contain("convex"));
            Assert.That(Assert.Throws<InvalidDataException>(() => plan.Apply(new PlaceParcelCommand(
                "pad.tiny", SitePlan.PitchPadId, 80_000, 54_000, 0, false, 0, tiny))).Message,
                Does.Contain("area"));
            Assert.That(ledger.Entries, Has.Count.EqualTo(1));
            Assert.That(ledger.BankCents, Is.EqualTo(500_000));
            Assert.That(plan.Parcels, Is.Empty);
        }

        [Test]
        public void GhostFramesTheDraftWithoutPosting()
        {
            Ledger ledger = Open(500_000);
            SitePlan plan = SitePlan.Open(ledger);
            var cameraObject = new GameObject("Plan Camera");
            var camera = cameraObject.AddComponent<Camera>();
            PlanDraft level = plan.PoseOf(Command("pad.one", 80_000, 54_000, 0, false));
            PlannerView view = PlannerView.Present(camera, level);

            Assert.That(view.gameObject.name, Is.EqualTo("Planner View"));
            Assert.That(camera.transform.position, Is.EqualTo(new Vector3(800f, 12f, 540f)));
            Assert.That(camera.transform.eulerAngles.x, Is.EqualTo(90f).Within(0.01f));
            Assert.That(view.GetComponent<AudioListener>() == null, Is.True);
            ParcelGhost ghost = view.GetComponentInChildren<ParcelGhost>();
            Assert.That(ghost.gameObject.name, Is.EqualTo("parcel-ghost"));
            Assert.That(ghost.GetComponent<Collider>() == null, Is.True);
            Assert.That(ghost.GetComponent<AudioListener>() == null, Is.True);
            Assert.That(ghost.transform.localPosition, Is.EqualTo(new Vector3(800f, 0.05f, 540f)));
            Mesh mesh = ghost.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.vertexCount, Is.EqualTo(4));
            Assert.That(mesh.vertices[0], Is.EqualTo(new Vector3(-3f, 0f, -5f)));

            PlanDraft turned = plan.PoseOf(Command("pad.turn", 80_000, 54_000, 17_000, false));
            PlannerView.Present(camera, turned);
            Assert.That(ghost.RotationMillidegrees, Is.EqualTo(17_000));
            Assert.That(ghost.Footprint[0], Is.EqualTo(new PlanPoint(79_567, 53_610)));
            Assert.That(UnityEngine.Object.FindObjectsByType<PlannerView>(FindObjectsInactive.Include, FindObjectsSortMode.None),
                Has.Length.EqualTo(1));

            PlanDraft snapped = plan.PoseOf(Command("pad.grid", 80_050, 54_040, 17_000, true));
            PlannerView.Present(camera, snapped);
            Assert.That(camera.transform.position, Is.EqualTo(new Vector3(801f, 12f, 540f)));
            Assert.That(ghost.RotationMillidegrees, Is.EqualTo(15_000));
            Assert.That(ledger.Entries, Has.Count.EqualTo(1));
            Assert.That(ledger.BankCents, Is.EqualTo(500_000));
            Assert.Throws<ArgumentNullException>(() => PlannerView.Present(null, level));
            Assert.Throws<ArgumentNullException>(() => PlannerView.Present(camera, default));
        }

        private static PlaceParcelCommand Command(string id, long x, long z, int rotation, bool grid) =>
            new PlaceParcelCommand(id, SitePlan.PitchPadId, x, z, rotation, grid, 40, SitePlan.PitchPolygon());

        private static Ledger Open(long bankCents)
        {
            var scenario = new CareerScenario(1, "career", Epoch, new Lease("meadow-county", 10_000, 0),
                new StandardTariff(0, 0, 0, 0, 0, new SeasonBasisPoints(0, 0, 0, 0)),
                Array.Empty<ScenarioParcel>(), Array.Empty<ScenarioSupply>(),
                new[] { new OpeningEntry(1, OpeningKind.Bank, 0, bankCents) });
            return Ledger.Open(scenario.Open(1, new ContentCatalog(1, Array.Empty<ContentDefinition>())));
        }
    }
}
