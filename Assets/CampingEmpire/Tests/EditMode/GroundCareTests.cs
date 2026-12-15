using System.IO;
using CampingEmpire.Core;
using CampingEmpire.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace CampingEmpire.Tests
{
    public sealed class GroundCareTests
    {
        [TearDown]
        public void DestroyScreen()
        {
            var screens = UnityEngine.Object.FindObjectsByType<GroundScreen>(FindObjectsInactive.Include);
            foreach (var screen in screens)
            {
                if (screen != null)
                    UnityEngine.Object.DestroyImmediate(screen.gameObject);
            }
        }

        [Test]
        public void MowingShortensOnlyTheWorkedPatch()
        {
            GroundCare care = OpenCare();
            care.Pause();
            InvalidDataException paused = Assert.Throws<InvalidDataException>(() => care.Tick(GroundCare.LawnGrowthMinutes));
            Assert.That(paused.Message, Is.EqualTo("Ground care is paused."));
            Assert.That(care.Find("lawn.west").HeightMillimeters, Is.EqualTo(80));
            Assert.That(care.Clock, Is.EqualTo(0));
            care.Resume();

            InvalidDataException tool = Assert.Throws<InvalidDataException>(() => care.Plan("lawn.west", GroundCare.ShearsId));
            Assert.That(tool.Message, Is.EqualTo("Tool does not fit the patch."));
            WorkOrder west = care.Plan("lawn.west", GroundCare.MowerId);
            WorkOrder east = care.Plan("lawn.east", GroundCare.MowerId);
            WorkOrder north = care.Plan("lawn.north", GroundCare.MowerId);
            Assert.That(west.DurationMinutes, Is.EqualTo(1));
            Assert.That(west.MaterialCount, Is.EqualTo(20));
            Assert.That(east.DurationMinutes, Is.EqualTo(west.DurationMinutes * 2));
            Assert.That(east.MaterialCount, Is.EqualTo(west.MaterialCount * 2));
            Assert.That(north.DurationMinutes, Is.EqualTo(west.DurationMinutes));
            Assert.That(north.MaterialCount, Is.EqualTo(west.MaterialCount));
            care.Plan("hedge.south", GroundCare.ShearsId);
            care.Plan("leaves.court", GroundCare.RakeId);
            care.Plan("bed.roses", GroundCare.CanId);

            int fuel = care.Stock(GroundCare.FuelId);
            GroundPatch mowed = care.Finish("lawn.west", GroundCare.PlayerId);
            Assert.That(mowed.HeightMillimeters, Is.EqualTo(GroundCare.LawnCutMillimeters));
            Assert.That(care.Find("lawn.east").HeightMillimeters, Is.EqualTo(80));
            Assert.That(care.Find("lawn.north").HeightMillimeters, Is.EqualTo(80));
            Assert.That(care.Find("hedge.south").HeightMillimeters, Is.EqualTo(160));
            Assert.That(care.Find("leaves.court").HeightMillimeters, Is.EqualTo(30));
            Assert.That(care.Find("bed.roses").HeightMillimeters, Is.EqualTo(20));
            Assert.That(fuel - care.Stock(GroundCare.FuelId), Is.EqualTo(west.MaterialCount));
            Assert.That(care.Clock, Is.EqualTo(west.DurationMinutes));
            InvalidDataException again = Assert.Throws<InvalidDataException>(() => care.Finish("lawn.west", GroundCare.PlayerId));
            Assert.That(again.Message, Is.EqualTo("Patch needs no care."));
            Assert.That(care.Stock(GroundCare.FuelId), Is.EqualTo(fuel - west.MaterialCount));

            GroundPatch keeper = care.Finish("lawn.north", GroundCare.KeeperId);
            Assert.That(keeper.HeightMillimeters, Is.EqualTo(mowed.HeightMillimeters));
            Assert.That(care.Find("lawn.east").HeightMillimeters, Is.EqualTo(80));
            Assert.That(fuel - care.Stock(GroundCare.FuelId), Is.EqualTo(west.MaterialCount * 2));

            Assert.That(care.Finish("leaves.court", GroundCare.PlayerId).HeightMillimeters, Is.EqualTo(0));
            Assert.That(care.Find("hedge.south").HeightMillimeters, Is.EqualTo(160));
            Assert.That(care.Finish("bed.roses", GroundCare.KeeperId).HeightMillimeters, Is.EqualTo(0));
            Assert.That(care.Find("lawn.west").HeightMillimeters, Is.EqualTo(GroundCare.LawnCutMillimeters));
            Assert.That(care.Finish("hedge.south", GroundCare.PlayerId).HeightMillimeters, Is.EqualTo(GroundCare.HedgeCutMillimeters));
            Assert.That(care.Find("lawn.east").HeightMillimeters, Is.EqualTo(80));
            Assert.That(care.Find("leaves.court").HeightMillimeters, Is.EqualTo(0));

            care.Tick(GroundCare.LawnGrowthMinutes);
            Assert.That(care.Find("lawn.west").HeightMillimeters, Is.EqualTo(GroundCare.LawnCutMillimeters + 1));
            Assert.That(care.Find("lawn.north").HeightMillimeters, Is.EqualTo(GroundCare.LawnCutMillimeters + 1));
            Assert.That(care.Find("lawn.east").HeightMillimeters, Is.EqualTo(81));
            Assert.That(care.Find("hedge.south").HeightMillimeters, Is.EqualTo(GroundCare.HedgeCutMillimeters));

            string saved = care.Save();
            GroundCare loaded = GroundCare.Load(saved);
            Assert.That(loaded.Paused, Is.False);
            Assert.That(loaded.Find("lawn.west").HeightMillimeters, Is.EqualTo(care.Find("lawn.west").HeightMillimeters));
            Assert.That(loaded.Find("lawn.east").HeightMillimeters, Is.EqualTo(81));
            Assert.That(loaded.Find("hedge.south").HeightMillimeters, Is.EqualTo(GroundCare.HedgeCutMillimeters));
            Assert.That(loaded.Find("leaves.court").HeightMillimeters, Is.EqualTo(0));
            Assert.That(loaded.Find("bed.roses").HeightMillimeters, Is.EqualTo(1));
            Assert.That(loaded.Stock(GroundCare.FuelId), Is.EqualTo(care.Stock(GroundCare.FuelId)));
            Assert.That(care.Find("lawn.west").HeightMillimeters, Is.EqualTo(GroundCare.LawnCutMillimeters + 1));
            WorkOrder next = loaded.Plan("lawn.west", GroundCare.MowerId);
            Assert.That(next.Id, Is.EqualTo("order.lawn.west.2"));
            Assert.That(next.MaterialCount, Is.EqualTo(1));
            Assert.That(loaded.Find("lawn.west").HeightMillimeters, Is.EqualTo(GroundCare.LawnCutMillimeters + 1));
            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));
        }

        [Test]
        public void TheMowedBarIsShorter()
        {
            GroundCare care = GroundCare.Open();
            care.AddPatch("lawn.west", PatchCover.Lawn, 30, 80);
            care.AddPatch("lawn.east", PatchCover.Lawn, 30, 80);
            GroundScreen screen = NewScreen();
            screen.Show(care, "lawn.west", GameLanguage.German);
            var root = screen.GetComponent<UIDocument>().rootVisualElement;
            Assert.That(root.Q<Label>("ground-title").text, Is.EqualTo("Pflege"));
            Assert.That(root.Q<Label>("height-caption").text, Is.EqualTo("Höhe"));
            Assert.That(root.Q<Label>("cover-lawn.west").text, Is.EqualTo("Rasen"));
            Assert.That(root.Q<Label>("mm-lawn.west").text, Is.EqualTo("80"));
            Assert.That(root.Q<Label>("mm-lawn.east").text, Is.EqualTo("80"));
            Assert.That(BarHeight(root, "lawn.west"), Is.EqualTo(80f));
            Assert.That(BarHeight(root, "lawn.east"), Is.EqualTo(80f));
            Assert.That(root.Q<Button>("tend").text, Is.EqualTo("Mähen"));
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo(string.Empty));

            screen.Tend();
            Assert.That(root.Q<Label>("mm-lawn.west").text, Is.EqualTo("40"));
            Assert.That(root.Q<Label>("mm-lawn.east").text, Is.EqualTo("80"));
            Assert.That(BarHeight(root, "lawn.west"), Is.LessThan(BarHeight(root, "lawn.east")));
            Assert.That(BarHeight(root, "lawn.west"), Is.EqualTo(40f));
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo(string.Empty));

            screen.UseLanguage(GameLanguage.English);
            Assert.That(root.Q<Label>("ground-title").text, Is.EqualTo("Grounds"));
            Assert.That(root.Q<Label>("height-caption").text, Is.EqualTo("Height"));
            Assert.That(root.Q<Label>("cover-lawn.west").text, Is.EqualTo("Lawn"));
            Assert.That(root.Q<Button>("tend").text, Is.EqualTo("Mow"));
            Assert.That(root.Q<Label>("mm-lawn.west").text, Is.EqualTo("40"));
            Assert.That(root.Q<Label>("mm-lawn.east").text, Is.EqualTo("80"));
            Assert.That(UnityEngine.Object.FindObjectsByType<UIDocument>(FindObjectsInactive.Include), Has.Length.EqualTo(1));
            Assert.That(screen.GetComponent<AudioListener>() == null, Is.True);
            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));
        }

        private static float BarHeight(VisualElement root, string id)
        {
            VisualElement bar = root.Q<VisualElement>("bar-" + id);
            Assert.That(bar, Is.Not.Null);
            return bar.style.height.value.value;
        }

        private static GroundCare OpenCare()
        {
            GroundCare care = GroundCare.Open();
            care.AddPatch("lawn.west", PatchCover.Lawn, 30, 80);
            care.AddPatch("lawn.east", PatchCover.Lawn, 60, 80);
            care.AddPatch("lawn.north", PatchCover.Lawn, 30, 80);
            care.AddPatch("hedge.south", PatchCover.Hedge, 20, 160);
            care.AddPatch("leaves.court", PatchCover.Leaves, 40, 30);
            care.AddPatch("bed.roses", PatchCover.Bed, 15, 20);
            return care;
        }

        private static GroundScreen NewScreen()
        {
            var host = new GameObject("Ground Screen");
            var document = host.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(
                "Assets/CampingEmpire/UI/OfflinePanelSettings.asset");
            Assert.That(document.panelSettings, Is.Not.Null);
            return host.AddComponent<GroundScreen>();
        }
    }
}
