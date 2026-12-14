using System;
using System.IO;
using CampingEmpire.Core;
using CampingEmpire.UnityAdapters;
using NUnit.Framework;
using UnityEngine;

namespace CampingEmpire.Tests
{
    public sealed class ChunkWorldTests
    {
        [TearDown]
        public void DestroyGraybox()
        {
            var found = UnityEngine.Object.FindObjectsByType<GrayboxTerrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var terrain in found)
            {
                if (terrain != null)
                    UnityEngine.Object.DestroyImmediate(terrain.gameObject);
            }
        }

        [Test]
        public void StartStanceIsWalkable()
        {
            ChunkWorld world = ChunkWorld.CreateGraybox();
            GroundSample start = world.Sample(ChunkWorld.StartXCentimeters, ChunkWorld.StartZCentimeters);
            Assert.That(start.RegionId, Is.EqualTo("base.meadow"));
            Assert.That(start.Walkable, Is.True);
            Assert.That(world.Sample(80_000, 51_199).RegionId, Is.EqualTo("base.access-road"));
            Assert.That(world.Sample(80_000, 51_200).RegionId, Is.EqualTo("base.meadow"));
            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));

            var presence = PlayerPresence.Start().WithPosition(ChunkWorld.StartXCentimeters, ChunkWorld.StartZCentimeters);
            for (int i = 0; i < 5; i++)
                presence = presence.Step(new MoveIntent(1000, 0, 0, 0, false), 1000, world.Solids());
            Assert.That(presence.Pose.XCentimeters, Is.EqualTo(ChunkWorld.StartXCentimeters));
            Assert.That(presence.Pose.ZCentimeters, Is.EqualTo(ChunkWorld.StartZCentimeters + 750));
            Assert.That(world.Sample(presence.Pose.XCentimeters, presence.Pose.ZCentimeters).Walkable, Is.True);
        }

        [Test]
        public void LakeAndTrunkStopOnTheDocumentedFaces()
        {
            ChunkWorld world = ChunkWorld.CreateGraybox();
            bool lake = false;
            bool trunk = false;
            foreach (SolidBox solid in world.Solids())
            {
                if (solid.MinZ == ChunkWorld.LakeMinCentimeters && solid.MinX == ChunkWorld.LakeMinCentimeters)
                {
                    lake = true;
                    Assert.That(solid.MaxZ, Is.EqualTo(ChunkWorld.LakeMaxCentimeters - 1));
                }

                if (solid.MinX == 3_160 && solid.MinZ == 3_160)
                    trunk = true;
            }

            Assert.That(lake, Is.True);
            Assert.That(trunk, Is.True);
            Assert.That(world.Sample(144_000, 167_999).Cover, Is.EqualTo(GroundCover.Water));
            Assert.That(world.Sample(144_000, 168_000).Cover, Is.EqualTo(GroundCover.Forest));

            var intoLake = PlayerPresence.Start().WithPosition(144_000, 119_900)
                .Step(new MoveIntent(1000, 0, 0, 0, false), 1000, world.Solids());
            Assert.That(intoLake.Pose.ZCentimeters, Is.EqualTo(119_970));
            Assert.That(intoLake.Pose.ZCentimeters, Is.EqualTo(ChunkWorld.LakeMinCentimeters - PlayerPresence.BodyRadiusCentimeters));
            Assert.That(intoLake.Pose.XCentimeters, Is.EqualTo(144_000));

            var intoTrunk = PlayerPresence.Start().WithPosition(3_000, 3_200)
                .Step(new MoveIntent(1000, 0, 90_000, 0, false), 1000, world.Solids());
            Assert.That(intoTrunk.Pose.XCentimeters, Is.EqualTo(3_130));
            Assert.That(intoTrunk.Pose.ZCentimeters, Is.EqualTo(3_200));
            Assert.That(intoTrunk.Pose.YawMillidegrees, Is.EqualTo(90_000));
        }

        [Test]
        public void UnloadKeepsEntityIdentityAndState()
        {
            ChunkWorld world = ChunkWorld.CreateGraybox();
            var start = new ChunkAddress(12, 8);
            var forest = new ChunkAddress(0, 0);
            Assert.That(world.Resident(start), Is.Empty);
            Assert.That(world.TryGet(ChunkWorld.StartId, out WorldRecord marker), Is.True);
            Assert.That(marker.State, Is.EqualTo("ready"));
            Assert.That(marker.XCentimeters, Is.EqualTo(80_000));
            Assert.That(marker.ZCentimeters, Is.EqualTo(52_000));

            world.Load(start);
            world.Load(forest);
            world.Place("marker.post", 3_200, 0, 3_200, "open");
            world.SetState(ChunkWorld.StartId, "marked");
            Assert.That(world.Resident(start).Count, Is.EqualTo(1));
            Assert.That(world.Resident(forest)[0].Id, Is.EqualTo("marker.post"));

            world.Unload(start);
            world.Unload(start);
            Assert.That(world.Resident(start), Is.Empty);
            Assert.That(world.TryGet(ChunkWorld.StartId, out WorldRecord unloaded), Is.True);
            Assert.That(unloaded.State, Is.EqualTo("marked"));
            Assert.That(unloaded.XCentimeters, Is.EqualTo(80_000));
            Assert.That(unloaded.ZCentimeters, Is.EqualTo(52_000));
            Assert.That(world.Resident(forest)[0].State, Is.EqualTo("open"));

            world.SetState(ChunkWorld.StartId, "kept");
            world.Load(start);
            WorldRecord restored = world.Resident(start)[0];
            Assert.That(restored.Id, Is.EqualTo("marker.start"));
            Assert.That(restored.State, Is.EqualTo("kept"));
            Assert.That(restored.XCentimeters, Is.EqualTo(80_000));
            Assert.That(restored.Address.X, Is.EqualTo(12));
            Assert.That(restored.Address.Z, Is.EqualTo(8));
            Assert.Throws<InvalidDataException>(() => world.Place(ChunkWorld.StartId, 1, 0, 1, "again"));
        }

        [Test]
        public void CoordinatesFollowTheChunkGrid()
        {
            Assert.That(ChunkWorld.MapCentimeters, Is.EqualTo(204_800));
            Assert.That(ChunkWorld.ChunkCentimeters, Is.EqualTo(6_400));
            Assert.That(ChunkWorld.ChunkCount, Is.EqualTo(32));
            ChunkWorld world = ChunkWorld.CreateGraybox();
            ChunkAddress start = world.AddressOf(ChunkWorld.StartXCentimeters, ChunkWorld.StartZCentimeters);
            Assert.That(start.X, Is.EqualTo(12));
            Assert.That(start.Z, Is.EqualTo(8));
            Assert.That(ChunkWorld.OriginX(start), Is.EqualTo(76_800));
            Assert.That(ChunkWorld.OriginZ(start), Is.EqualTo(51_200));
            Assert.That(world.AddressOf(6_399, 0).X, Is.EqualTo(0));
            Assert.That(world.AddressOf(6_400, 0).X, Is.EqualTo(1));
            Assert.Throws<InvalidDataException>(() => world.AddressOf(-1, 0));
            Assert.Throws<InvalidDataException>(() => world.AddressOf(ChunkWorld.MapCentimeters, 0));

            world.LoadAround(ChunkWorld.StartXCentimeters, ChunkWorld.StartZCentimeters, 1);
            Assert.That(world.Loaded().Count, Is.EqualTo(9));
            Assert.That(world.IsLoaded(new ChunkAddress(12, 8)), Is.True);
            Assert.That(world.IsLoaded(new ChunkAddress(11, 7)), Is.True);
            Assert.That(world.IsLoaded(new ChunkAddress(10, 8)), Is.False);

            var corner = ChunkWorld.CreateGraybox();
            corner.LoadAround(0, 0, 1);
            Assert.That(corner.Loaded().Count, Is.EqualTo(4));
        }

        [Test]
        public void ViewSitsOnTheChunkOriginAndSurvivesReload()
        {
            ChunkWorld world = ChunkWorld.CreateGraybox();
            world.SetState(ChunkWorld.StartId, "marked");
            var start = new ChunkAddress(12, 8);
            world.Load(start);
            GrayboxTerrain view = GrayboxTerrain.Present(world);
            GrayboxChunk chunk = view.GetComponentInChildren<GrayboxChunk>();
            Assert.That(chunk.X, Is.EqualTo(12));
            Assert.That(chunk.Z, Is.EqualTo(8));
            Assert.That(chunk.RegionId, Is.EqualTo("base.meadow"));
            Assert.That(chunk.name, Is.EqualTo("chunk-12-8"));
            Assert.That(chunk.transform.localPosition.x, Is.EqualTo(768f));
            Assert.That(chunk.transform.localPosition.z, Is.EqualTo(512f));
            Assert.That(chunk.transform.localPosition.y, Is.EqualTo(0f));
            Mesh mesh = chunk.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.bounds.min, Is.EqualTo(Vector3.zero));
            Assert.That(mesh.bounds.max, Is.EqualTo(new Vector3(64f, 0f, 64f)));
            Assert.That(chunk.GetComponent<Collider>(), Is.Null);
            Assert.That(view.GetComponent<AudioListener>(), Is.Null);

            world.Unload(start);
            GrayboxTerrain.Present(world);
            Assert.That(view.GetComponentsInChildren<GrayboxChunk>(), Is.Empty);
            Assert.That(world.TryGet(ChunkWorld.StartId, out WorldRecord kept), Is.True);
            Assert.That(kept.State, Is.EqualTo("marked"));

            world.Load(start);
            GrayboxTerrain.Present(world);
            GrayboxChunk restored = view.GetComponentInChildren<GrayboxChunk>();
            Assert.That(restored.transform.localPosition.x, Is.EqualTo(768f));
            Assert.That(restored.transform.localPosition.z, Is.EqualTo(512f));
            Assert.That(restored.RegionId, Is.EqualTo("base.meadow"));
            Assert.Throws<ArgumentNullException>(() => GrayboxTerrain.Present(null));
        }
    }
}
