using System;
using System.IO;
using CampingEmpire.Core;
using CampingEmpire.UnityAdapters;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CampingEmpire.Tests
{
    public sealed class FacilityBoardTests
    {
        [TearDown]
        public void DestroyYard()
        {
            var views = UnityEngine.Object.FindObjectsByType<FacilityView>(FindObjectsInactive.Include);
            foreach (var view in views)
            {
                if (view != null)
                    UnityEngine.Object.DestroyImmediate(view.gameObject);
            }
        }

        [Test]
        public void DefinitionsPlaceCleanAndOperational()
        {
            ChunkWorld world = ChunkWorld.CreateGraybox();
            FacilityBoard board = FacilityBoard.Open(world);
            Assert.That(FacilityBoard.Reception.WidthCentimeters, Is.EqualTo(800));
            Assert.That(FacilityBoard.Reception.DepthCentimeters, Is.EqualTo(600));
            Assert.That(FacilityBoard.Reception.HeightCentimeters, Is.EqualTo(300));
            Assert.That(FacilityBoard.Sanitary.WidthCentimeters, Is.EqualTo(1_200));
            Assert.That(FacilityBoard.Sanitary.DepthCentimeters, Is.EqualTo(800));
            Assert.That(FacilityBoard.PitchHookup.WidthCentimeters, Is.EqualTo(40));
            Assert.That(FacilityBoard.PitchHookup.HeightCentimeters, Is.EqualTo(100));

            Facility reception = board.Place("reception.one", FacilityBoard.ReceptionId, 80_000, 54_000);
            Assert.That(reception.Condition, Is.EqualTo(FacilityCondition.Clean));
            Assert.That(reception.Operational, Is.True);
            Assert.That(reception.WorldState, Is.EqualTo("clean"));
            Assert.That(reception.Address, Is.EqualTo(new ChunkAddress(12, 8)));
            Assert.That(world.TryGet("reception.one", out WorldRecord record), Is.True);
            Assert.That(record.State, Is.EqualTo("clean"));
            Assert.That(record.YCentimeters, Is.Zero);
            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));

            Facility sanitary = board.Place("sanitary.one", FacilityBoard.SanitaryId, 80_800, 54_000);
            Assert.That(sanitary.Definition.Kind, Is.EqualTo(FacilityKind.Sanitary));
            Assert.That(sanitary.Operational, Is.True);
            Facility hookup = board.Place("hookup.one", FacilityBoard.PitchHookupId, 81_000, 55_000);
            Assert.That(hookup.Definition.Kind, Is.EqualTo(FacilityKind.PitchHookup));
            Assert.That(board.Facilities.Count, Is.EqualTo(3));

            InvalidDataException overlap = Assert.Throws<InvalidDataException>(() =>
                board.Place("reception.lap", FacilityBoard.ReceptionId, 80_700, 54_000));
            Assert.That(overlap.Message, Is.EqualTo("Facility overlaps another facility."));
            Assert.That(board.Facilities.Count, Is.EqualTo(3));
            Assert.That(world.TryGet("reception.lap", out _), Is.False);
        }

        [Test]
        public void ConditionSurvivesTheChunkAndShowsInTheYard()
        {
            ChunkWorld world = ChunkWorld.CreateGraybox();
            FacilityBoard board = FacilityBoard.Open(world);
            var anchor = new ChunkAddress(12, 8);
            world.Load(anchor);
            Facility reception = board.Place("reception.one", FacilityBoard.ReceptionId, 80_000, 54_000);

            FacilityView view = FacilityView.Present(board);
            FacilityMarker marker = view.GetComponentInChildren<FacilityMarker>();
            Assert.That(view.gameObject.name, Is.EqualTo(FacilityView.RootName));
            Assert.That(marker.gameObject.name, Is.EqualTo("facility-reception.one"));
            Assert.That(marker.Condition, Is.EqualTo(FacilityCondition.Clean));
            Assert.That(marker.Operational, Is.True);
            Assert.That(marker.DefinitionId, Is.EqualTo(FacilityBoard.ReceptionId));
            Assert.That(marker.transform.localPosition, Is.EqualTo(new Vector3(800f, 0f, 540f)));
            Mesh mesh = marker.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.hideFlags, Is.EqualTo(HideFlags.HideAndDontSave));
            Assert.That(mesh.bounds.min, Is.EqualTo(Vector3.zero));
            Assert.That(mesh.bounds.max, Is.EqualTo(new Vector3(8f, 3f, 6f)));
            Assert.That(marker.GetComponent<Collider>() == null, Is.True);
            Assert.That(view.GetComponent<AudioListener>() == null, Is.True);
            Assert.That(PrefabUtility.GetCorrespondingObjectFromSource(marker.gameObject) == null, Is.True);
            foreach (Component component in marker.GetComponents<Component>())
                Assert.That(component.GetType().Name, Does.Not.Contain("NavMesh"));

            board.Soil("reception.one");
            Assert.That(reception.Condition, Is.EqualTo(FacilityCondition.Dirty));
            Assert.That(reception.Operational, Is.True);
            FacilityView.Present(board);
            marker = view.GetComponentInChildren<FacilityMarker>();
            Assert.That(marker.Condition, Is.EqualTo(FacilityCondition.Dirty));
            Assert.That(world.TryGet("reception.one", out WorldRecord soiled), Is.True);
            Assert.That(soiled.State, Is.EqualTo("dirty"));

            world.Unload(anchor);
            FacilityView.Present(board);
            Assert.That(view.transform.childCount, Is.Zero);
            Assert.That(reception.Condition, Is.EqualTo(FacilityCondition.Dirty));
            Assert.That(world.TryGet("reception.one", out WorldRecord hidden), Is.True);
            Assert.That(hidden.State, Is.EqualTo("dirty"));

            board.Break("reception.one");
            Assert.That(reception.Operational, Is.False);
            world.Load(anchor);
            FacilityView.Present(board);
            marker = view.GetComponentInChildren<FacilityMarker>();
            Assert.That(marker.Condition, Is.EqualTo(FacilityCondition.Defect));
            Assert.That(marker.Operational, Is.False);
            Assert.That(marker.transform.localPosition, Is.EqualTo(new Vector3(800f, 0f, 540f)));
            Assert.That(PrefabUtility.GetCorrespondingObjectFromSource(marker.gameObject) == null, Is.True);

            board.Care("reception.one");
            FacilityView.Present(board);
            marker = view.GetComponentInChildren<FacilityMarker>();
            Assert.That(marker.Condition, Is.EqualTo(FacilityCondition.Clean));
            Assert.That(marker.Operational, Is.True);
            Assert.That(world.TryGet("reception.one", out WorldRecord cared), Is.True);
            Assert.That(cared.State, Is.EqualTo("clean"));
            Assert.That(UnityEngine.Object.FindObjectsByType<FacilityView>(FindObjectsInactive.Include), Has.Length.EqualTo(1));
            Assert.Throws<ArgumentNullException>(() => FacilityView.Present(null));
        }

        [Test]
        public void RejectsBadGroundDuplicateCareAndTheSixtyFifth()
        {
            ChunkWorld world = ChunkWorld.CreateGraybox();
            FacilityBoard board = FacilityBoard.Open(world);
            Assert.Throws<ArgumentNullException>(() => FacilityBoard.Open(null));

            InvalidDataException road = Assert.Throws<InvalidDataException>(() =>
                board.Place("reception.road", FacilityBoard.ReceptionId, 80_000, 51_100));
            Assert.That(road.Message, Is.EqualTo("Facility is outside the meadow."));
            InvalidDataException water = Assert.Throws<InvalidDataException>(() =>
                board.Place("sanitary.lake", FacilityBoard.SanitaryId, 144_000, 144_000));
            Assert.That(water.Message, Is.EqualTo("Facility is outside the meadow."));
            InvalidDataException unknown = Assert.Throws<InvalidDataException>(() =>
                board.Place("pad.one", "base.pitch-pad", 80_000, 54_000));
            Assert.That(unknown.Message, Is.EqualTo("Unknown facility."));
            InvalidDataException id = Assert.Throws<InvalidDataException>(() =>
                board.Place("Reception", FacilityBoard.ReceptionId, 80_000, 54_000));
            Assert.That(id.Message, Is.EqualTo("Facility ids must use lowercase letters, digits, '.', '_' or '-'."));
            Assert.That(board.Facilities.Count, Is.Zero);
            Assert.That(world.TryGet("reception.road", out _), Is.False);

            Facility hookup = board.Place("hookup.one", FacilityBoard.PitchHookupId, 80_000, 54_000);
            InvalidDataException duplicate = Assert.Throws<InvalidDataException>(() =>
                board.Place("hookup.one", FacilityBoard.PitchHookupId, 82_000, 54_000));
            Assert.That(duplicate.Message, Is.EqualTo("Facility id is already used."));
            InvalidDataException cared = Assert.Throws<InvalidDataException>(() => board.Care("hookup.one"));
            Assert.That(cared.Message, Is.EqualTo("Facility is already cared for."));
            Assert.That(hookup.Condition, Is.EqualTo(FacilityCondition.Clean));

            board.Soil("hookup.one");
            InvalidDataException again = Assert.Throws<InvalidDataException>(() => board.Soil("hookup.one"));
            Assert.That(again.Message, Is.EqualTo("Facility is already dirty."));
            board.Break("hookup.one");
            InvalidDataException soil = Assert.Throws<InvalidDataException>(() => board.Soil("hookup.one"));
            Assert.That(soil.Message, Is.EqualTo("A defective facility is not soiled."));
            InvalidDataException broken = Assert.Throws<InvalidDataException>(() => board.Break("hookup.one"));
            Assert.That(broken.Message, Is.EqualTo("Facility is already defective."));
            Assert.That(hookup.Condition, Is.EqualTo(FacilityCondition.Defect));
            board.Care("hookup.one");
            Assert.That(hookup.Operational, Is.True);
            InvalidDataException missing = Assert.Throws<InvalidDataException>(() => board.Soil("hookup.missing"));
            Assert.That(missing.Message, Is.EqualTo("Unknown facility id."));

            ChunkWorld packed = ChunkWorld.CreateGraybox();
            FacilityBoard yard = FacilityBoard.Open(packed);
            for (int i = 0; i < FacilityBoard.MaximumFacilities; i++)
            {
                long x = 52_000 + i * 50;
                yard.Place("hook-" + i.ToString("00"), FacilityBoard.PitchHookupId, x, 52_000);
            }

            Assert.That(yard.Facilities.Count, Is.EqualTo(64));
            InvalidDataException limit = Assert.Throws<InvalidDataException>(() =>
                yard.Place("hook-overflow", FacilityBoard.PitchHookupId, 60_000, 53_000));
            Assert.That(limit.Message, Is.EqualTo("Facility limit reached."));
            Assert.That(yard.Facilities.Count, Is.EqualTo(64));
            Assert.That(packed.TryGet("hook-overflow", out _), Is.False);
        }
    }
}
