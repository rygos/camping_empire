using System.IO;
using CampingEmpire.Core;
using CampingEmpire.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace CampingEmpire.Tests
{
    public sealed class RepairTests
    {
        [TearDown]
        public void DestroyScreen()
        {
            var screens = UnityEngine.Object.FindObjectsByType<RepairScreen>(FindObjectsInactive.Include);
            foreach (var screen in screens)
            {
                if (screen != null)
                    UnityEngine.Object.DestroyImmediate(screen.gameObject);
            }
        }

        [Test]
        public void AFaultClearsOnceWithTheFittingTool()
        {
            SiteRepair repair = OpenFixtures();
            repair.Pause();
            InvalidDataException paused = Assert.Throws<InvalidDataException>(() =>
                repair.FinishRepair("fix.lamp", SiteRepair.PlayerId));
            Assert.That(paused.Message, Is.EqualTo("Repair is paused."));
            Assert.That(repair.Find("fix.lamp").Fault, Is.EqualTo(40));
            Assert.That(repair.Stock(SiteRepair.BulbId), Is.EqualTo(SiteRepair.OpeningStock));
            repair.Resume();

            Assert.That(repair.Gap(SiteRepair.PlayerId, "fix.lamp"), Is.EqualTo(800));
            InvalidDataException far = Assert.Throws<InvalidDataException>(() =>
                repair.FinishRepair("fix.lamp", SiteRepair.PlayerId));
            Assert.That(far.Message, Is.EqualTo("Repair is out of reach."));
            Assert.That(repair.Find("fix.lamp").Fault, Is.EqualTo(40));
            Assert.That(repair.Stock(SiteRepair.BulbId), Is.EqualTo(SiteRepair.OpeningStock));
            Assert.That(repair.PendingOrders(), Is.EqualTo(0));
            InvalidDataException missing = Assert.Throws<InvalidDataException>(() => repair.RepairOrder("fix.lamp"));
            Assert.That(missing.Message, Is.EqualTo("Unknown order."));

            InvalidDataException wrong = Assert.Throws<InvalidDataException>(() =>
                repair.PlanRepair("fix.lamp", SiteRepair.WrenchId));
            Assert.That(wrong.Message, Is.EqualTo("Tool does not fit the fixture."));
            Assert.That(repair.Find("fix.lamp").Fault, Is.EqualTo(40));
            Assert.That(repair.PendingOrders(), Is.EqualTo(0));
            Assert.That(repair.Stock(SiteRepair.BulbId), Is.EqualTo(SiteRepair.OpeningStock));

            WorkOrder planned = repair.PlanRepair("fix.lamp", SiteRepair.DriverId);
            Assert.That(planned.Id, Is.EqualTo("order.fix.lamp.1"));
            Assert.That(planned.DurationMinutes, Is.EqualTo(SiteRepair.RepairMinutes));
            Assert.That(planned.MaterialId, Is.EqualTo(SiteRepair.BulbId));
            Assert.That(planned.MaterialCount, Is.EqualTo(SiteRepair.PartsPerRepair));
            Assert.That(planned.ToolId, Is.EqualTo(SiteRepair.DriverId));
            Assert.That(planned.Priority, Is.EqualTo(6));
            Assert.That(repair.Find("fix.lamp").Fault, Is.EqualTo(40));
            Fixture mended = repair.FinishRepair("fix.lamp", SiteRepair.PlayerId);
            Assert.That(mended.Fault, Is.EqualTo(0));
            Assert.That(repair.Find("fix.fuse").Fault, Is.EqualTo(40));
            Assert.That(repair.Find("fix.water").Fault, Is.EqualTo(40));
            Assert.That(repair.Find("fix.fence").Fault, Is.EqualTo(40));
            Assert.That(repair.Find("fix.path").Fault, Is.EqualTo(40));
            Assert.That(repair.Stock(SiteRepair.BulbId), Is.EqualTo(SiteRepair.OpeningStock - SiteRepair.PartsPerRepair));
            Assert.That(repair.Stock(SiteRepair.FuseId), Is.EqualTo(SiteRepair.OpeningStock));
            InvalidDataException twice = Assert.Throws<InvalidDataException>(() =>
                repair.FinishRepair("fix.lamp", SiteRepair.PlayerId));
            Assert.That(twice.Message, Is.EqualTo("Fixture needs no repair."));
            Assert.That(repair.Stock(SiteRepair.BulbId), Is.EqualTo(1));
            Assert.That(repair.Find("fix.lamp").Fault, Is.EqualTo(0));

            WorkOrder fuse = repair.PlanRepair("fix.fuse", SiteRepair.TesterId);
            Assert.That(fuse.DurationMinutes, Is.EqualTo(SiteRepair.RepairMinutes));
            Assert.That(fuse.MaterialCount, Is.EqualTo(SiteRepair.PartsPerRepair));
            Assert.That(repair.FinishRepair("fix.fuse", SiteRepair.KeeperId).Fault, Is.EqualTo(0));
            Assert.That(repair.Stock(SiteRepair.FuseId), Is.EqualTo(1));
            Assert.That(repair.Find("fix.lamp").Fault, Is.EqualTo(0));
            Assert.That(repair.Stock(SiteRepair.BulbId), Is.EqualTo(1));

            Assert.That(repair.FinishRepair("fix.fence", SiteRepair.PlayerId).Fault, Is.EqualTo(0));
            Assert.That(repair.Stock(SiteRepair.PicketId), Is.EqualTo(1));
            Assert.That(repair.Find("fix.water").Fault, Is.EqualTo(40));
            InvalidDataException again = Assert.Throws<InvalidDataException>(() =>
                repair.FinishRepair("fix.fence", SiteRepair.PlayerId));
            Assert.That(again.Message, Is.EqualTo("Fixture needs no repair."));
            Assert.That(repair.Stock(SiteRepair.PicketId), Is.EqualTo(1));

            InvalidDataException water = Assert.Throws<InvalidDataException>(() =>
                repair.FinishRepair("fix.water", SiteRepair.PlayerId));
            Assert.That(water.Message, Is.EqualTo("Repair is out of reach."));
            InvalidDataException mismatched = Assert.Throws<InvalidDataException>(() =>
                repair.PlanRepair("fix.water", SiteRepair.DriverId));
            Assert.That(mismatched.Message, Is.EqualTo("Tool does not fit the fixture."));
            Assert.That(repair.Find("fix.water").Fault, Is.EqualTo(40));
            Assert.That(repair.Find("fix.path").Fault, Is.EqualTo(40));
            Assert.That(repair.Stock(SiteRepair.WasherId), Is.EqualTo(SiteRepair.OpeningStock));
            Assert.That(repair.Stock(SiteRepair.GravelId), Is.EqualTo(SiteRepair.OpeningStock));

            SiteRepair loaded = SiteRepair.Load(repair.Save());
            Assert.That(loaded.Find("fix.lamp").Fault, Is.EqualTo(0));
            Assert.That(loaded.Find("fix.lamp").Place, Is.EqualTo(800));
            Assert.That(loaded.Find("fix.fuse").Fault, Is.EqualTo(0));
            Assert.That(loaded.Find("fix.fence").Fault, Is.EqualTo(0));
            Assert.That(loaded.Find("fix.water").Fault, Is.EqualTo(40));
            Assert.That(loaded.Find("fix.path").Fault, Is.EqualTo(40));
            Assert.That(loaded.Stock(SiteRepair.BulbId), Is.EqualTo(1));
            Assert.That(loaded.Stock(SiteRepair.FuseId), Is.EqualTo(1));
            Assert.That(loaded.Stock(SiteRepair.PicketId), Is.EqualTo(1));
            Assert.That(loaded.Stock(SiteRepair.WasherId), Is.EqualTo(repair.Stock(SiteRepair.WasherId)));
            Assert.That(loaded.Stance(SiteRepair.PlayerId), Is.EqualTo(0));
            loaded.Break("fix.lamp", 8);
            WorkOrder next = loaded.PlanRepair("fix.lamp", SiteRepair.DriverId);
            Assert.That(next.Id, Is.EqualTo("order.fix.lamp.2"));
            Assert.That(next.MaterialCount, Is.EqualTo(SiteRepair.PartsPerRepair));
            Assert.That(loaded.Find("fix.lamp").Fault, Is.EqualTo(8));
            Assert.That(repair.Find("fix.lamp").Fault, Is.EqualTo(0));
            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));
        }

        [Test]
        public void TheMendedBarIsLower()
        {
            SiteRepair repair = SiteRepair.Open();
            repair.AddFixture("fix.lamp", FixtureKind.Lamp, 800);
            repair.AddFixture("fix.fuse", FixtureKind.Fuse, 0);
            repair.Break("fix.lamp", 40);
            repair.Break("fix.fuse", 40);
            RepairScreen screen = NewScreen();
            screen.Show(repair, "fix.lamp", GameLanguage.German);
            var root = screen.GetComponent<UIDocument>().rootVisualElement;
            Assert.That(root.Q<Label>("repair-title").text, Is.EqualTo("Reparatur"));
            Assert.That(root.Q<Label>("point-caption").text, Is.EqualTo("Werkbank"));
            Assert.That(root.Q<Label>("point-id").text, Is.EqualTo(SiteRepair.PointId));
            Assert.That(root.Q<Label>("fault-caption").text, Is.EqualTo("Defekt"));
            Assert.That(root.Q<Label>("distance-caption").text, Is.EqualTo("Abstand"));
            Assert.That(root.Q<Label>("kind-fix.lamp").text, Is.EqualTo("Lampe"));
            Assert.That(root.Q<Label>("kind-fix.fuse").text, Is.EqualTo("Sicherung"));
            Assert.That(root.Q<Label>("fault-fix.lamp").text, Is.EqualTo("40"));
            Assert.That(root.Q<Label>("fault-fix.fuse").text, Is.EqualTo("40"));
            Assert.That(root.Q<Label>("gap-fix.lamp").text, Is.EqualTo("800"));
            Assert.That(root.Q<Label>("gap-fix.fuse").text, Is.EqualTo("0"));
            Assert.That(root.Q<Label>("tool-fix.lamp").text, Is.EqualTo(SiteRepair.DriverId));
            Assert.That(root.Q<Label>("reach-value").text, Is.EqualTo("200"));
            Assert.That(root.Q<Label>("supply-value").text, Is.EqualTo("2"));
            Assert.That(BarHeight(root, "fix.lamp"), Is.EqualTo(40f));
            Assert.That(root.Q<Button>("mend").text, Is.EqualTo("Reparieren"));
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo(string.Empty));

            screen.Mend();
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo("Repair is out of reach."));
            Assert.That(root.Q<Label>("fault-fix.lamp").text, Is.EqualTo("40"));
            Assert.That(root.Q<Label>("fault-fix.fuse").text, Is.EqualTo("40"));
            Assert.That(root.Q<Label>("supply-value").text, Is.EqualTo("2"));
            Assert.That(BarHeight(root, "fix.lamp"), Is.EqualTo(40f));

            repair.SetStance(SiteRepair.PlayerId, 800);
            screen.Mend();
            Assert.That(root.Q<Label>("fault-fix.lamp").text, Is.EqualTo("0"));
            Assert.That(root.Q<Label>("fault-fix.fuse").text, Is.EqualTo("40"));
            Assert.That(BarHeight(root, "fix.lamp"), Is.LessThan(BarHeight(root, "fix.fuse")));
            Assert.That(BarHeight(root, "fix.lamp"), Is.EqualTo(0f));
            Assert.That(root.Q<Label>("gap-fix.lamp").text, Is.EqualTo("0"));
            Assert.That(root.Q<Label>("supply-value").text, Is.EqualTo("1"));
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo(string.Empty));

            screen.Mend();
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo("Fixture needs no repair."));
            Assert.That(root.Q<Label>("supply-value").text, Is.EqualTo("1"));
            Assert.That(root.Q<Label>("fault-fix.lamp").text, Is.EqualTo("0"));

            screen.UseLanguage(GameLanguage.English);
            Assert.That(root.Q<Label>("repair-title").text, Is.EqualTo("Repair"));
            Assert.That(root.Q<Label>("point-caption").text, Is.EqualTo("Workbench"));
            Assert.That(root.Q<Label>("fault-caption").text, Is.EqualTo("Fault"));
            Assert.That(root.Q<Label>("supply-caption").text, Is.EqualTo("Part"));
            Assert.That(root.Q<Label>("distance-caption").text, Is.EqualTo("Distance"));
            Assert.That(root.Q<Label>("kind-fix.lamp").text, Is.EqualTo("Lamp"));
            Assert.That(root.Q<Label>("kind-fix.fuse").text, Is.EqualTo("Fuse"));
            Assert.That(root.Q<Button>("mend").text, Is.EqualTo("Repair"));
            Assert.That(root.Q<Label>("fault-fix.lamp").text, Is.EqualTo("0"));
            Assert.That(root.Q<Label>("fault-fix.fuse").text, Is.EqualTo("40"));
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

        private static SiteRepair OpenFixtures()
        {
            SiteRepair repair = SiteRepair.Open();
            repair.AddFixture("fix.lamp", FixtureKind.Lamp, 800);
            repair.AddFixture("fix.fuse", FixtureKind.Fuse, 0);
            repair.AddFixture("fix.water", FixtureKind.Water, 400);
            repair.AddFixture("fix.fence", FixtureKind.Fence, 100);
            repair.AddFixture("fix.path", FixtureKind.Path, 900);
            repair.Break("fix.lamp", 40);
            repair.Break("fix.fuse", 40);
            repair.Break("fix.water", 40);
            repair.Break("fix.fence", 40);
            repair.Break("fix.path", 40);
            return repair;
        }

        private static RepairScreen NewScreen()
        {
            var host = new GameObject("Repair Screen");
            var document = host.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(
                "Assets/CampingEmpire/UI/OfflinePanelSettings.asset");
            Assert.That(document.panelSettings, Is.Not.Null);
            return host.AddComponent<RepairScreen>();
        }
    }
}
