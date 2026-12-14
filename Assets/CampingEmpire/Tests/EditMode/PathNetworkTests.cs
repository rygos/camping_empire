using System;
using System.Collections.Generic;
using System.IO;
using CampingEmpire.Core;
using CampingEmpire.UnityAdapters;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace CampingEmpire.Tests
{
    public sealed class PathNetworkTests
    {
        private static readonly DateTime Epoch = new DateTime(1, 4, 1);

        [TearDown]
        public void DestroyPaths()
        {
            var views = UnityEngine.Object.FindObjectsByType<PathView>(FindObjectsInactive.Include);
            foreach (var view in views)
            {
                if (view != null)
                    UnityEngine.Object.DestroyImmediate(view.gameObject);
            }

            DestroyNamed("Traveler");
        }

        [Test]
        public void NewFootPathConnectsAlongItsSamples()
        {
            Ledger ledger = Open(500_000);
            PathNetwork network = PathNetwork.Open(ledger);
            BuildPathCommand command = Foot("lane.east", 80_000, 52_000, 81_000, 52_000);
            PathDraft quote = network.Quote(command);

            Assert.That(quote.LengthCentimeters, Is.EqualTo(1_000));
            Assert.That(quote.CostCents, Is.EqualTo(15_000));
            Assert.That(quote.Points.Count, Is.EqualTo(11));
            Assert.That(quote.Points[1], Is.EqualTo(new PathPoint(80_100, 52_000)));
            Assert.That(quote.Points[1], Is.Not.EqualTo(quote.Points[10]));
            Assert.That(quote.Chunks, Is.EqualTo(new[] { new ChunkAddress(12, 8) }));
            Assert.That(network.DirtyChunks, Is.Empty);
            Assert.That(network.Paths, Is.Empty);
            Assert.That(ledger.Entries, Has.Count.EqualTo(1));
            Assert.That(ledger.BankCents, Is.EqualTo(500_000));

            BuiltPath built = network.Apply(command);
            Assert.That(built.EventId, Is.EqualTo("path:lane.east"));
            Assert.That(built.CostCents, Is.EqualTo(15_000));
            Assert.That(network.Paths.Count, Is.EqualTo(1));
            Assert.That(network.DirtyChunks, Is.EqualTo(new[] { new ChunkAddress(12, 8) }));
            Assert.That(ledger.BankCents, Is.EqualTo(485_000));
            Assert.That(ledger.Balance(LedgerAccount.Expense(PathNetwork.PathCostCenter)), Is.EqualTo(15_000));
            Assert.That(ledger.Balance(LedgerAccount.Equity), Is.EqualTo(-500_000));
            Assert.That(ledger.Entries, Has.Count.EqualTo(2));

            LedgerEntry entry = ledger.Entries[ledger.Entries.Count - 1];
            Assert.That(entry.Kind, Is.EqualTo(LedgerEntryKind.Manual));
            Assert.That(entry.EventId, Is.EqualTo("path:lane.east"));
            Assert.That(entry.ElapsedMinutes, Is.EqualTo(40));
            Assert.That(entry.Lines[0].Account.Kind, Is.EqualTo(AccountKind.Expense));
            Assert.That(entry.Lines[0].Account.CostCenter, Is.EqualTo("path"));
            Assert.That(entry.Lines[0].AmountCents, Is.EqualTo(15_000));
            Assert.That(entry.Lines[1].Account.Kind, Is.EqualTo(AccountKind.Bank));
            Assert.That(entry.Lines[1].AmountCents, Is.EqualTo(-15_000));
            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));

            Route route = network.FindRoute(new RouteRequest(
                PathUse.Foot, true, false, PathNetwork.WheelchairWidthCentimeters,
                built.Points[0], built.Points[10]));
            Assert.That(route.LengthCentimeters, Is.EqualTo(1_000));
            Assert.That(route.Points.Count, Is.EqualTo(11));
            Assert.That(route.Points[1], Is.EqualTo(new PathPoint(80_100, 52_000)));
            Assert.That(route.Points[0], Is.EqualTo(built.Points[0]));
            Assert.That(route.Points[10], Is.EqualTo(built.Points[10]));

            Route same = network.FindRoute(new RouteRequest(
                PathUse.Foot, true, false, 120, built.Points[0], built.Points[0]));
            Assert.That(same.Points.Count, Is.EqualTo(1));
            Assert.That(same.LengthCentimeters, Is.Zero);
        }

        [Test]
        public void DiagonalSampleKeepsTheThreeFourFivePoint()
        {
            PathNetwork network = PathNetwork.Open(Open(20_000));
            BuiltPath built = network.Apply(Foot("lane.diagonal", 80_000, 52_000, 80_300, 52_400));

            Assert.That(built.LengthCentimeters, Is.EqualTo(500));
            Assert.That(built.CostCents, Is.EqualTo(7_500));
            Assert.That(built.Points.Count, Is.EqualTo(6));
            Assert.That(built.Points[3], Is.EqualTo(new PathPoint(80_180, 52_240)));
            Route route = network.FindRoute(new RouteRequest(
                PathUse.Foot, true, false, 120, built.Points[0], built.Points[5]));
            Assert.That(route.LengthCentimeters, Is.EqualTo(500));
            Assert.That(route.Points[3], Is.EqualTo(new PathPoint(80_180, 52_240)));
        }

        [Test]
        public void DemolitionBlocksTheRouteAndDoesNotMoveTheTraveler()
        {
            Ledger ledger = Open(500_000);
            PathNetwork network = PathNetwork.Open(ledger);
            BuiltPath built = network.Apply(Foot("lane.east", 80_000, 52_000, 81_000, 52_000));
            var traveler = new GameObject("Traveler");
            traveler.transform.position = new Vector3(1f, 2f, 3f);
            network.ClearDirty();

            network.Demolish("lane.east", 41);
            Assert.That(network.Paths, Is.Empty);
            Assert.That(ledger.BankCents, Is.EqualTo(477_500));
            Assert.That(ledger.Entries, Has.Count.EqualTo(3));
            LedgerEntry fee = ledger.Entries[ledger.Entries.Count - 1];
            Assert.That(fee.Kind, Is.EqualTo(LedgerEntryKind.Manual));
            Assert.That(fee.EventId, Is.EqualTo("demolish:lane.east"));
            Assert.That(fee.ElapsedMinutes, Is.EqualTo(41));
            Assert.That(fee.Lines[0].AmountCents, Is.EqualTo(7_500));
            Assert.That(fee.Lines[0].Account.CostCenter, Is.EqualTo("path"));
            Assert.That(fee.Lines[1].Account.Kind, Is.EqualTo(AccountKind.Bank));
            Assert.That(fee.Lines[1].AmountCents, Is.EqualTo(-7_500));
            Assert.That(network.DirtyChunks, Is.EqualTo(new[] { new ChunkAddress(12, 8) }));

            var request = new RouteRequest(PathUse.Foot, true, false, 120, built.Points[0], built.Points[10]);
            InvalidDataException missing = Assert.Throws<InvalidDataException>(() => network.FindRoute(request));
            Assert.That(missing.Message, Is.EqualTo("Route is unreachable."));
            Assert.That(traveler.transform.position, Is.EqualTo(new Vector3(1f, 2f, 3f)));

            long bank = ledger.BankCents;
            InvalidDataException again = Assert.Throws<InvalidDataException>(() => network.Demolish("lane.east", 42));
            Assert.That(again.Message, Is.EqualTo("Unknown path."));
            Assert.That(ledger.BankCents, Is.EqualTo(bank));
            Assert.That(ledger.Entries, Has.Count.EqualTo(3));
        }

        [Test]
        public void RescueAccessRejectsTheLastDemolition()
        {
            Ledger ledger = Open(700_000);
            PathNetwork network = PathNetwork.Open(ledger);
            Assert.That(PathNetwork.Gate, Is.EqualTo(new PathPoint(80_000, 51_199)));
            ChunkWorld map = ChunkWorld.CreateGraybox();
            Assert.That(map.Sample(80_000, 51_199).Cover, Is.EqualTo(GroundCover.Road));
            Assert.That(map.Sample(80_000, 51_200).Cover, Is.EqualTo(GroundCover.Meadow));

            BuiltPath main = network.Apply(Vehicle("rescue.main", new[]
            {
                PathNetwork.Gate,
                new PathPoint(80_000, 55_199)
            }, 300, PathSurface.Paved));
            Assert.That(main.LengthCentimeters, Is.EqualTo(4_000));
            Assert.That(main.CostCents, Is.EqualTo(160_000));
            Assert.That(main.Points.Count, Is.EqualTo(41));
            Assert.That(main.Points[1], Is.EqualTo(new PathPoint(80_000, 51_299)));
            Assert.That(main.Chunks, Is.EqualTo(new[] { new ChunkAddress(12, 7), new ChunkAddress(12, 8) }));
            Assert.That(network.HasRescueAccess(new PathPoint(80_000, 55_199)), Is.True);

            BuiltPath side = network.Apply(Vehicle("rescue.side", new[]
            {
                PathNetwork.Gate,
                new PathPoint(81_000, 51_199),
                new PathPoint(81_000, 55_199),
                new PathPoint(80_000, 55_199)
            }, 300, PathSurface.Paved));
            Assert.That(side.LengthCentimeters, Is.EqualTo(6_000));
            Assert.That(side.CostCents, Is.EqualTo(240_000));

            BuiltPath narrow = network.Apply(Vehicle("lane.narrow", new[]
            {
                PathNetwork.Gate,
                new PathPoint(80_000, 50_199)
            }, 250, PathSurface.Paved));
            Route vehicles = network.FindRoute(new RouteRequest(
                PathUse.Vehicle, false, false, 250, PathNetwork.Gate, narrow.Points[narrow.Points.Count - 1]));
            Assert.That(vehicles.LengthCentimeters, Is.EqualTo(1_000));
            Assert.That(network.HasRescueAccess(narrow.Points[narrow.Points.Count - 1]), Is.False);

            BuiltPath gravel = network.Apply(Vehicle("lane.gravel", new[]
            {
                PathNetwork.Gate,
                new PathPoint(79_000, 51_199)
            }, 300, PathSurface.Gravel));
            Route gravelRoute = network.FindRoute(new RouteRequest(
                PathUse.Vehicle, false, false, 250, PathNetwork.Gate, gravel.Points[gravel.Points.Count - 1]));
            Assert.That(gravelRoute.LengthCentimeters, Is.EqualTo(1_000));
            Assert.That(network.HasRescueAccess(gravel.Points[gravel.Points.Count - 1]), Is.False);
            InvalidDataException gravelRescue = Assert.Throws<InvalidDataException>(() => network.FindRoute(new RouteRequest(
                PathUse.Vehicle, false, true, PathNetwork.RescueWidthCentimeters,
                PathNetwork.Gate, gravel.Points[gravel.Points.Count - 1])));
            Assert.That(gravelRescue.Message, Is.EqualTo("Route is unreachable."));

            var stand = new PathPoint(80_000, 55_199);
            network.WatchRescue("stand.north", stand);
            InvalidDataException duplicate = Assert.Throws<InvalidDataException>(() => network.WatchRescue("stand.north", stand));
            Assert.That(duplicate.Message, Is.EqualTo("Rescue point id is already used."));
            Assert.That(network.HasRescueAccess(stand), Is.True);

            network.Demolish("rescue.side", 50);
            Assert.That(ledger.BankCents, Is.EqualTo(700_000 - 480_000 - 120_000));
            Assert.That(network.HasRescueAccess(stand), Is.True);
            network.ClearDirty();
            long bank = ledger.BankCents;
            int entries = ledger.Entries.Count;
            InvalidDataException blocked = Assert.Throws<InvalidDataException>(() => network.Demolish("rescue.main", 51));
            Assert.That(blocked.Message, Is.EqualTo("Demolition would remove rescue access."));
            Assert.That(ledger.BankCents, Is.EqualTo(bank));
            Assert.That(ledger.Entries, Has.Count.EqualTo(entries));
            Assert.That(network.Paths.Count, Is.EqualTo(3));
            Assert.That(network.HasRescueAccess(stand), Is.True);
            Assert.That(network.DirtyChunks, Is.Empty);
        }

        [Test]
        public void ShortFundsWaterAndACrossingDoNotConnect()
        {
            Ledger poor = Open(10_000);
            PathNetwork broke = PathNetwork.Open(poor);
            InvalidDataException funds = Assert.Throws<InvalidDataException>(() =>
                broke.Apply(Foot("lane.east", 80_000, 52_000, 81_000, 52_000)));
            Assert.That(funds.Message, Is.EqualTo("Path cost exceeds the bank balance."));
            Assert.That(poor.BankCents, Is.EqualTo(10_000));
            Assert.That(poor.Entries, Has.Count.EqualTo(1));
            Assert.That(broke.Paths.Count, Is.Zero);
            Assert.That(broke.DirtyChunks, Is.Empty);

            Ledger ledger = Open(500_000);
            PathNetwork network = PathNetwork.Open(ledger);
            InvalidDataException water = Assert.Throws<InvalidDataException>(() =>
                network.Apply(Foot("lane.water", 119_000, 144_000, 120_000, 144_000, wheelchair: false)));
            Assert.That(water.Message, Is.EqualTo("Path cannot cross water."));
            InvalidDataException outside = Assert.Throws<InvalidDataException>(() =>
                network.Apply(Foot("lane.edge", 204_700, 52_000, 204_800, 52_000, wheelchair: false)));
            Assert.That(outside.Message, Is.EqualTo("Path is outside the map."));
            Assert.That(ledger.Entries, Has.Count.EqualTo(1));
            Assert.That(ledger.BankCents, Is.EqualTo(500_000));

            network.Apply(Foot("lane.east", 80_000, 52_000, 81_000, 52_000));
            network.Apply(Foot("lane.far", 82_000, 52_000, 83_000, 52_000));
            network.Apply(Foot("lane.cross", 80_550, 51_500, 80_550, 52_500));
            InvalidDataException gap = Assert.Throws<InvalidDataException>(() => network.FindRoute(new RouteRequest(
                PathUse.Foot, true, false, 120, new PathPoint(80_000, 52_000), new PathPoint(83_000, 52_000))));
            Assert.That(gap.Message, Is.EqualTo("Route is unreachable."));
            InvalidDataException cross = Assert.Throws<InvalidDataException>(() => network.FindRoute(new RouteRequest(
                PathUse.Foot, true, false, 120, new PathPoint(80_000, 52_000), new PathPoint(80_550, 52_500))));
            Assert.That(cross.Message, Is.EqualTo("Route is unreachable."));

            network.Apply(Foot("lane.join", 81_000, 52_000, 82_000, 52_000));
            Route chained = network.FindRoute(new RouteRequest(
                PathUse.Foot, true, false, 120, new PathPoint(80_000, 52_000), new PathPoint(83_000, 52_000)));
            Assert.That(chained.LengthCentimeters, Is.EqualTo(3_000));
            Assert.That(chained.Points.Count, Is.EqualTo(31));
            Assert.That(chained.Points[10], Is.EqualTo(new PathPoint(81_000, 52_000)));
            Assert.That(chained.Points[20], Is.EqualTo(new PathPoint(82_000, 52_000)));
            Assert.That(chained.Points[30], Is.EqualTo(new PathPoint(83_000, 52_000)));

            Ledger thin = Open(200_000);
            PathNetwork demolition = PathNetwork.Open(thin);
            demolition.Apply(Vehicle("lane.haul", new[]
            {
                new PathPoint(80_000, 52_000),
                new PathPoint(80_000, 56_000)
            }, 300, PathSurface.Paved));
            Assert.That(thin.BankCents, Is.EqualTo(40_000));
            InvalidDataException fee = Assert.Throws<InvalidDataException>(() => demolition.Demolish("lane.haul", 60));
            Assert.That(fee.Message, Is.EqualTo("Demolition cost exceeds the bank balance."));
            Assert.That(thin.BankCents, Is.EqualTo(40_000));
            Assert.That(thin.Entries, Has.Count.EqualTo(2));
            Assert.That(demolition.Paths.Count, Is.EqualTo(1));
        }

        [Test]
        public void WheelchairRoutesRejectVehicleAndNarrowFootPaths()
        {
            Ledger ledger = Open(100_000);
            PathNetwork network = PathNetwork.Open(ledger);
            InvalidDataException vehicle = Assert.Throws<InvalidDataException>(() =>
                network.Apply(new BuildPathCommand("lane.car", PathUse.Vehicle, PathSurface.Paved, 300, true, 40, new[]
                {
                    new PathPoint(80_000, 52_000),
                    new PathPoint(81_000, 52_000)
                })));
            Assert.That(vehicle.Message, Is.EqualTo("A vehicle path is not a wheelchair path."));
            InvalidDataException narrow = Assert.Throws<InvalidDataException>(() =>
                network.Apply(Foot("lane.tight", 80_000, 52_000, 81_000, 52_000, 100, true)));
            Assert.That(narrow.Message, Is.EqualTo("Wheelchair width is below the limit."));
            Assert.That(ledger.Entries, Has.Count.EqualTo(1));

            network.Apply(Foot("lane.plain", 80_000, 52_000, 81_000, 52_000, 120, false));
            InvalidDataException denied = Assert.Throws<InvalidDataException>(() => network.FindRoute(new RouteRequest(
                PathUse.Foot, true, false, 120, new PathPoint(80_000, 52_000), new PathPoint(81_000, 52_000))));
            Assert.That(denied.Message, Is.EqualTo("Route is unreachable."));
            Route walking = network.FindRoute(new RouteRequest(
                PathUse.Foot, false, false, 80, new PathPoint(80_000, 52_000), new PathPoint(81_000, 52_000)));
            Assert.That(walking.LengthCentimeters, Is.EqualTo(1_000));

            InvalidDataException rescueOnFoot = Assert.Throws<InvalidDataException>(() =>
                new RouteRequest(PathUse.Foot, false, true, 300, PathNetwork.Gate, new PathPoint(80_000, 52_000)));
            Assert.That(rescueOnFoot.Message, Is.EqualTo("Rescue access uses the vehicle paths."));
        }

        [Test]
        public void MalformedPathsDoNotPost()
        {
            Ledger ledger = Open(500_000);
            PathNetwork network = PathNetwork.Open(ledger);
            Assert.Throws<ArgumentNullException>(() => PathNetwork.Open(null));
            Assert.Throws<ArgumentNullException>(() => network.Quote(null));

            InvalidDataException id = Assert.Throws<InvalidDataException>(() =>
                Foot("Lane", 80_000, 52_000, 81_000, 52_000));
            Assert.That(id.Message, Is.EqualTo("Path ids must use lowercase letters, digits, '.', '_' or '-'."));
            InvalidDataException elapsed = Assert.Throws<InvalidDataException>(() =>
                new BuildPathCommand("lane.east", PathUse.Foot, PathSurface.Paved, 120, true, -1, new[]
                {
                    new PathPoint(80_000, 52_000),
                    new PathPoint(81_000, 52_000)
                }));
            Assert.That(elapsed.Message, Is.EqualTo("Elapsed minute cannot be negative."));
            InvalidDataException longId = Assert.Throws<InvalidDataException>(() =>
                network.Quote(Foot(new string('a', 56), 80_000, 52_000, 81_000, 52_000)));
            Assert.That(longId.Message, Is.EqualTo("Path id exceeds the limit."));
            InvalidDataException spline = Assert.Throws<InvalidDataException>(() =>
                network.Quote(new BuildPathCommand("lane.east", PathUse.Foot, PathSurface.Paved, 120, true, 40, new[]
                {
                    new PathPoint(80_000, 52_000)
                })));
            Assert.That(spline.Message, Is.EqualTo("Path spline needs two to eight points."));
            InvalidDataException collapsed = Assert.Throws<InvalidDataException>(() =>
                network.Quote(Foot("lane.east", 80_000, 52_000, 80_000, 52_000)));
            Assert.That(collapsed.Message, Is.EqualTo("Path spline collapsed."));
            InvalidDataException length = Assert.Throws<InvalidDataException>(() =>
                network.Quote(Foot("lane.east", 80_000, 52_000, 80_050, 52_000, wheelchair: false, width: 80)));
            Assert.That(length.Message, Is.EqualTo("Path length is outside the limits."));
            InvalidDataException width = Assert.Throws<InvalidDataException>(() =>
                network.Quote(Foot("lane.east", 80_000, 52_000, 81_000, 52_000, 79, false)));
            Assert.That(width.Message, Is.EqualTo("Path width is outside the limits."));
            InvalidDataException use = Assert.Throws<InvalidDataException>(() =>
                network.Quote(new BuildPathCommand("lane.east", (PathUse)0, PathSurface.Paved, 120, false, 40, new[]
                {
                    new PathPoint(80_000, 52_000),
                    new PathPoint(81_000, 52_000)
                })));
            Assert.That(use.Message, Is.EqualTo("Unknown path use."));
            InvalidDataException surface = Assert.Throws<InvalidDataException>(() =>
                network.Quote(new BuildPathCommand("lane.east", PathUse.Foot, (PathSurface)0, 120, false, 40, new[]
                {
                    new PathPoint(80_000, 52_000),
                    new PathPoint(81_000, 52_000)
                })));
            Assert.That(surface.Message, Is.EqualTo("Unknown path surface."));
            InvalidDataException routeWidth = Assert.Throws<InvalidDataException>(() =>
                new RouteRequest(PathUse.Foot, false, false, 0, new PathPoint(80_000, 52_000), new PathPoint(81_000, 52_000)));
            Assert.That(routeWidth.Message, Is.EqualTo("Route width must be positive."));

            network.Apply(Foot("lane.east", 80_000, 52_000, 81_000, 52_000));
            InvalidDataException duplicate = Assert.Throws<InvalidDataException>(() =>
                network.Apply(Foot("lane.east", 82_000, 52_000, 83_000, 52_000)));
            Assert.That(duplicate.Message, Is.EqualTo("Path id is already used."));
            Assert.That(ledger.BankCents, Is.EqualTo(485_000));
            Assert.That(ledger.Entries, Has.Count.EqualTo(2));
            InvalidDataException minute = Assert.Throws<InvalidDataException>(() => network.Demolish("lane.east", -1));
            Assert.That(minute.Message, Is.EqualTo("Elapsed minute cannot be negative."));
            Assert.That(network.Paths.Count, Is.EqualTo(1));
        }

        [Test]
        public void TheSixtyFifthPathDoesNotPost()
        {
            Ledger ledger = Open(1_000_000);
            PathNetwork network = PathNetwork.Open(ledger);
            for (int i = 0; i < PathNetwork.MaximumPaths; i++)
            {
                long x = 78_000 + i * 150;
                network.Apply(Foot("lane-" + i.ToString("00"), x, 53_000, x, 53_100, 80, false));
            }

            Assert.That(network.Paths.Count, Is.EqualTo(64));
            Assert.That(ledger.BankCents, Is.EqualTo(1_000_000 - 64 * 1_500));
            InvalidDataException limit = Assert.Throws<InvalidDataException>(() =>
                network.Apply(Foot("lane-overflow", 90_000, 53_000, 90_000, 53_100, 80, false)));
            Assert.That(limit.Message, Is.EqualTo("Path limit reached."));
            Assert.That(ledger.BankCents, Is.EqualTo(1_000_000 - 64 * 1_500));
            Assert.That(ledger.Entries, Has.Count.EqualTo(65));
            Assert.That(network.Paths.Count, Is.EqualTo(64));
        }

        [Test]
        public void RibbonStaysAboveTheGroundWithoutNavMesh()
        {
            Ledger ledger = Open(500_000);
            PathNetwork network = PathNetwork.Open(ledger);
            BuiltPath built = network.Apply(Foot("lane.east", 80_000, 52_000, 81_000, 52_000));
            var traveler = new GameObject("Traveler");
            traveler.transform.position = new Vector3(4f, 5f, 6f);
            int lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include).Length;
            int documents = UnityEngine.Object.FindObjectsByType<UIDocument>(FindObjectsInactive.Include).Length;

            PathView view = PathView.Present(network.Paths);
            Assert.That(view.gameObject.name, Is.EqualTo(PathView.RootName));
            Assert.That(view.GetComponent<AudioListener>() == null, Is.True);
            Assert.That(view.GetComponent<Collider>() == null, Is.True);
            Assert.That(view.transform.childCount, Is.EqualTo(1));
            Transform child = view.transform.GetChild(0);
            Assert.That(child.name, Is.EqualTo("path-lane.east"));
            Assert.That(child.localPosition, Is.EqualTo(new Vector3(0f, PathView.LiftMeters, 0f)));
            Assert.That(child.GetComponent<Collider>() == null, Is.True);
            Assert.That(child.GetComponent<AudioListener>() == null, Is.True);
            Assert.That(child.GetComponent<Light>() == null, Is.True);
            foreach (Component component in child.GetComponents<Component>())
                Assert.That(component.GetType().Name, Does.Not.Contain("NavMesh"));

            Mesh mesh = child.GetComponent<MeshFilter>().sharedMesh;
            float half = built.WidthCentimeters / 200f;
            Assert.That(mesh.hideFlags, Is.EqualTo(HideFlags.HideAndDontSave));
            Assert.That(mesh.vertexCount, Is.EqualTo(22));
            Assert.That(mesh.triangles, Has.Length.EqualTo(120));
            Assert.That(mesh.vertices[0], Is.EqualTo(new Vector3(800f, 0f, 520f + half)));
            Assert.That(mesh.vertices[1], Is.EqualTo(new Vector3(800f, 0f, 520f - half)));
            Assert.That(traveler.transform.position, Is.EqualTo(new Vector3(4f, 5f, 6f)));
            Assert.That(UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include), Has.Length.EqualTo(lights));
            Assert.That(UnityEngine.Object.FindObjectsByType<UIDocument>(FindObjectsInactive.Include), Has.Length.EqualTo(documents));

            PathView.Present(network.Paths);
            Assert.That(UnityEngine.Object.FindObjectsByType<PathView>(FindObjectsInactive.Include), Has.Length.EqualTo(1));
            Assert.That(view.transform.childCount, Is.EqualTo(1));

            network.Demolish("lane.east", 70);
            var request = new RouteRequest(PathUse.Foot, true, false, 120, built.Points[0], built.Points[10]);
            Assert.Throws<InvalidDataException>(() => network.FindRoute(request));
            Assert.That(traveler.transform.position, Is.EqualTo(new Vector3(4f, 5f, 6f)));
            PathView.Present(network.Paths);
            Assert.That(view.transform.childCount, Is.Zero);
            Assert.Throws<ArgumentNullException>(() => PathView.Present(null));
        }

        private static void DestroyNamed(string name)
        {
            var found = GameObject.Find(name);
            if (found != null)
                UnityEngine.Object.DestroyImmediate(found);
        }

        private static BuildPathCommand Foot(string id, long x0, long z0, long x1, long z1, int width = 120,
            bool wheelchair = true, PathSurface surface = PathSurface.Paved) =>
            new BuildPathCommand(id, PathUse.Foot, surface, width, wheelchair, 40, new[]
            {
                new PathPoint(x0, z0),
                new PathPoint(x1, z1)
            });

        private static BuildPathCommand Vehicle(string id, IReadOnlyList<PathPoint> spline, int width, PathSurface surface) =>
            new BuildPathCommand(id, PathUse.Vehicle, surface, width, false, 40, spline);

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
