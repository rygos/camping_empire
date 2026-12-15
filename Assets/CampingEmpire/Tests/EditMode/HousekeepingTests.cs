using System.IO;
using CampingEmpire.Core;
using CampingEmpire.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace CampingEmpire.Tests
{
    public sealed class HousekeepingTests
    {
        [TearDown]
        public void DestroyScreen()
        {
            var screens = UnityEngine.Object.FindObjectsByType<CleanScreen>(FindObjectsInactive.Include);
            foreach (var screen in screens)
            {
                if (screen != null)
                    UnityEngine.Object.DestroyImmediate(screen.gameObject);
            }
        }

        [Test]
        public void DirtFallsOnceAndAFullBinOpensOneHaul()
        {
            Housekeeping care = OpenRooms();
            care.Pause();
            InvalidDataException paused = Assert.Throws<InvalidDataException>(() => care.FinishClean("room.wc", Housekeeping.PlayerId));
            Assert.That(paused.Message, Is.EqualTo("Cleaning is paused."));
            Assert.That(care.Find("room.wc").Dirt, Is.EqualTo(40));
            Assert.That(care.Stock(Housekeeping.SoapId), Is.EqualTo(Housekeeping.OpeningSoap));
            care.Resume();

            WorkOrder clean = care.PlanClean("room.wc");
            Assert.That(clean.DurationMinutes, Is.EqualTo(Housekeeping.StandardMinutes));
            Assert.That(clean.MaterialCount, Is.EqualTo(Housekeeping.SoapPerClean));
            CleanRoom washed = care.FinishClean("room.wc", Housekeeping.PlayerId);
            Assert.That(washed.Dirt, Is.EqualTo(0));
            Assert.That(care.Find("room.shower").Dirt, Is.EqualTo(40));
            Assert.That(care.Find("room.lodge").Dirt, Is.EqualTo(40));
            Assert.That(care.Stock(Housekeeping.SoapId), Is.EqualTo(Housekeeping.OpeningSoap - Housekeeping.SoapPerClean));
            InvalidDataException twice = Assert.Throws<InvalidDataException>(() =>
                care.FinishClean("room.wc", Housekeeping.PlayerId));
            Assert.That(twice.Message, Is.EqualTo("Room needs no care."));
            Assert.That(care.Stock(Housekeeping.SoapId), Is.EqualTo(1));
            Assert.That(care.Find("room.wc").Dirt, Is.EqualTo(0));

            Assert.That(care.PendingOrders(), Is.EqualTo(0));
            Assert.That(care.DropTrash("room.wc", 3).Trash, Is.EqualTo(3));
            Assert.That(care.PendingOrders(), Is.EqualTo(0));
            Assert.That(care.DropTrash("room.wc", 1).Trash, Is.EqualTo(Housekeeping.BinCapacity));
            WorkOrder haul = care.BinOrder("room.wc");
            Assert.That(haul.Status, Is.EqualTo(WorkStatus.Pending));
            Assert.That(haul.MaterialCount, Is.EqualTo(Housekeeping.BagsPerHaul));
            Assert.That(care.PendingOrders(), Is.EqualTo(1));
            InvalidDataException full = Assert.Throws<InvalidDataException>(() => care.DropTrash("room.wc", 1));
            Assert.That(full.Message, Is.EqualTo("Bin is full."));
            Assert.That(care.PendingOrders(), Is.EqualTo(1));
            Assert.That(care.BinOrder("room.wc").Id, Is.EqualTo(haul.Id));
            Assert.That(care.Find("room.shower").Trash, Is.EqualTo(0));

            int bags = care.Stock(Housekeeping.BagId);
            Assert.That(care.FinishHaul("room.wc", Housekeeping.KeeperId).Trash, Is.EqualTo(0));
            Assert.That(bags - care.Stock(Housekeeping.BagId), Is.EqualTo(Housekeeping.BagsPerHaul));
            InvalidDataException again = Assert.Throws<InvalidDataException>(() =>
                care.FinishHaul("room.wc", Housekeeping.KeeperId));
            Assert.That(again.Message, Is.EqualTo("Bin needs no haul."));
            Assert.That(care.Stock(Housekeeping.BagId), Is.EqualTo(bags - Housekeeping.BagsPerHaul));
            Assert.That(care.Find("room.wc").Dirt, Is.EqualTo(0));

            Assert.That(care.FinishClean("room.shower", Housekeeping.KeeperId).Dirt, Is.EqualTo(0));
            Assert.That(care.Stock(Housekeeping.SoapId), Is.EqualTo(0));
            Assert.That(care.Find("room.wc").Dirt, Is.EqualTo(0));
            InvalidDataException blocked = Assert.Throws<InvalidDataException>(() =>
                care.FinishClean("room.lodge", Housekeeping.PlayerId));
            Assert.That(blocked.Message, Is.EqualTo("Material is short."));
            Assert.That(care.Find("room.lodge").Dirt, Is.EqualTo(40));
            Assert.That(care.Stock(Housekeeping.SoapId), Is.EqualTo(0));

            Housekeeping loaded = Housekeeping.Load(care.Save());
            Assert.That(loaded.Find("room.wc").Dirt, Is.EqualTo(0));
            Assert.That(loaded.Find("room.wc").Trash, Is.EqualTo(0));
            Assert.That(loaded.Find("room.shower").Dirt, Is.EqualTo(0));
            Assert.That(loaded.Find("room.lodge").Dirt, Is.EqualTo(40));
            Assert.That(loaded.Stock(Housekeeping.SoapId), Is.EqualTo(0));
            Assert.That(loaded.Stock(Housekeeping.BagId), Is.EqualTo(care.Stock(Housekeeping.BagId)));
            loaded.Soil("room.wc", 8);
            WorkOrder next = loaded.PlanClean("room.wc");
            Assert.That(next.Id, Is.EqualTo("order.room.wc.2"));
            Assert.That(next.MaterialCount, Is.EqualTo(Housekeeping.SoapPerClean));
            Assert.That(loaded.Find("room.wc").Dirt, Is.EqualTo(8));
            Assert.That(care.Find("room.lodge").Dirt, Is.EqualTo(40));
            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));
        }

        [Test]
        public void TheWashedBarIsLower()
        {
            Housekeeping care = Housekeeping.Open();
            care.AddRoom("room.wc", CleanRoomKind.Toilet);
            care.AddRoom("room.shower", CleanRoomKind.Shower);
            care.Soil("room.wc", 40);
            care.Soil("room.shower", 40);
            CleanScreen screen = NewScreen();
            screen.Show(care, "room.wc", GameLanguage.German);
            var root = screen.GetComponent<UIDocument>().rootVisualElement;
            Assert.That(root.Q<Label>("clean-title").text, Is.EqualTo("Reinigung"));
            Assert.That(root.Q<Label>("point-caption").text, Is.EqualTo("Reinigungspunkt"));
            Assert.That(root.Q<Label>("point-id").text, Is.EqualTo(Housekeeping.PointId));
            Assert.That(root.Q<Label>("dirt-caption").text, Is.EqualTo("Schmutz"));
            Assert.That(root.Q<Label>("kind-room.wc").text, Is.EqualTo("WC"));
            Assert.That(root.Q<Label>("dirt-room.wc").text, Is.EqualTo("40"));
            Assert.That(root.Q<Label>("dirt-room.shower").text, Is.EqualTo("40"));
            Assert.That(root.Q<Label>("trash-room.wc").text, Is.EqualTo("0/4"));
            Assert.That(root.Q<Label>("supply-value").text, Is.EqualTo("2"));
            Assert.That(BarHeight(root, "room.wc"), Is.EqualTo(40f));
            Assert.That(root.Q<Button>("tend").text, Is.EqualTo("Reinigen"));
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo(string.Empty));

            screen.Tend();
            Assert.That(root.Q<Label>("dirt-room.wc").text, Is.EqualTo("0"));
            Assert.That(root.Q<Label>("dirt-room.shower").text, Is.EqualTo("40"));
            Assert.That(BarHeight(root, "room.wc"), Is.LessThan(BarHeight(root, "room.shower")));
            Assert.That(BarHeight(root, "room.wc"), Is.EqualTo(0f));
            Assert.That(root.Q<Label>("supply-value").text, Is.EqualTo("1"));
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo(string.Empty));

            screen.Tend();
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo("Room needs no care."));
            Assert.That(root.Q<Label>("supply-value").text, Is.EqualTo("1"));
            Assert.That(root.Q<Label>("dirt-room.wc").text, Is.EqualTo("0"));

            screen.UseLanguage(GameLanguage.English);
            Assert.That(root.Q<Label>("clean-title").text, Is.EqualTo("Cleaning"));
            Assert.That(root.Q<Label>("point-caption").text, Is.EqualTo("Cleaning point"));
            Assert.That(root.Q<Label>("dirt-caption").text, Is.EqualTo("Dirt"));
            Assert.That(root.Q<Label>("supply-caption").text, Is.EqualTo("Supply"));
            Assert.That(root.Q<Label>("kind-room.wc").text, Is.EqualTo("Toilet"));
            Assert.That(root.Q<Button>("tend").text, Is.EqualTo("Clean"));
            Assert.That(root.Q<Label>("dirt-room.wc").text, Is.EqualTo("0"));
            Assert.That(root.Q<Label>("dirt-room.shower").text, Is.EqualTo("40"));
            Assert.That(root.Q<Label>("supply-value").text, Is.EqualTo("1"));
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

        private static Housekeeping OpenRooms()
        {
            Housekeeping care = Housekeeping.Open();
            care.AddRoom("room.wc", CleanRoomKind.Toilet);
            care.AddRoom("room.shower", CleanRoomKind.Shower);
            care.AddRoom("room.lodge", CleanRoomKind.Lodging);
            care.Soil("room.wc", 40);
            care.Soil("room.shower", 40);
            care.Soil("room.lodge", 40);
            return care;
        }

        private static CleanScreen NewScreen()
        {
            var host = new GameObject("Clean Screen");
            var document = host.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(
                "Assets/CampingEmpire/UI/OfflinePanelSettings.asset");
            Assert.That(document.panelSettings, Is.Not.Null);
            return host.AddComponent<CleanScreen>();
        }
    }
}
