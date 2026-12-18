using System.IO;
using CampingEmpire.Core;
using CampingEmpire.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace CampingEmpire.Tests
{
    public sealed class YardTests
    {
        [TearDown]
        public void DestroyScreen()
        {
            var screens = UnityEngine.Object.FindObjectsByType<YardScreen>(FindObjectsInactive.Include);
            foreach (var screen in screens)
            {
                if (screen != null)
                    UnityEngine.Object.DestroyImmediate(screen.gameObject);
            }
        }

        [Test]
        public void ABoardedRiderBurnsOnceAndTheSecondActorWaits()
        {
            MachineYard yard = MachineYard.Open();
            Assert.That(yard.Machines().Count, Is.EqualTo(8));
            yard.Pause();
            InvalidDataException paused = Assert.Throws<InvalidDataException>(() =>
                yard.Board(MachineYard.RiderId, MachineYard.PlayerId));
            Assert.That(paused.Message, Is.EqualTo("Yard is paused."));
            Assert.That(yard.Find(MachineYard.RiderId).Fuel, Is.EqualTo(MachineYard.OpeningFuel));
            Assert.That(yard.Find(MachineYard.RiderId).Occupant, Is.Null);
            yard.Resume();

            WorkMachine boarded = yard.Board(MachineYard.RiderId, MachineYard.PlayerId);
            Assert.That(boarded.Holder, Is.EqualTo(MachineYard.PlayerId));
            Assert.That(boarded.Occupant, Is.EqualTo(MachineYard.PlayerId));
            Assert.That(boarded.Fuel, Is.EqualTo(MachineYard.OpeningFuel));
            InvalidDataException reserved = Assert.Throws<InvalidDataException>(() =>
                yard.Board(MachineYard.RiderId, MachineYard.KeeperId));
            Assert.That(reserved.Message, Is.EqualTo("Machine is reserved."));
            InvalidDataException second = Assert.Throws<InvalidDataException>(() =>
                yard.Reserve(MachineYard.TrimmerId, MachineYard.PlayerId));
            Assert.That(second.Message, Is.EqualTo("Actor already holds a machine."));
            Assert.That(yard.Find(MachineYard.TrimmerId).Holder, Is.Null);

            yard.Tick(10);
            Assert.That(yard.Find(MachineYard.RiderId).Fuel, Is.EqualTo(MachineYard.OpeningFuel - 10));
            Assert.That(yard.Find(MachineYard.RiderId).Runtime, Is.EqualTo(10));
            Assert.That(yard.Clock, Is.EqualTo(10));
            Assert.That(yard.Find(MachineYard.CartId).Fuel, Is.EqualTo(MachineYard.OpeningFuel));
            Assert.That(yard.Find(MachineYard.TrimmerId).Fuel, Is.EqualTo(MachineYard.OpeningFuel));
            Assert.That(yard.Find(MachineYard.TrailerId).Runtime, Is.EqualTo(0));
            InvalidDataException shortFuel = Assert.Throws<InvalidDataException>(() => yard.Tick(100));
            Assert.That(shortFuel.Message, Is.EqualTo("Fuel is short."));
            Assert.That(yard.Find(MachineYard.RiderId).Fuel, Is.EqualTo(30));
            Assert.That(yard.Find(MachineYard.RiderId).Runtime, Is.EqualTo(10));
            Assert.That(yard.Clock, Is.EqualTo(10));

            Assert.That(yard.Disembark(MachineYard.RiderId, MachineYard.PlayerId).Occupant, Is.Null);
            Assert.That(yard.Find(MachineYard.RiderId).Holder, Is.EqualTo(MachineYard.PlayerId));
            InvalidDataException still = Assert.Throws<InvalidDataException>(() =>
                yard.Board(MachineYard.RiderId, MachineYard.KeeperId));
            Assert.That(still.Message, Is.EqualTo("Machine is reserved."));
            yard.Tick(5);
            Assert.That(yard.Find(MachineYard.RiderId).Fuel, Is.EqualTo(30));
            Assert.That(yard.Find(MachineYard.RiderId).Runtime, Is.EqualTo(10));
            Assert.That(yard.Clock, Is.EqualTo(15));
            InvalidDataException walking = Assert.Throws<InvalidDataException>(() =>
                yard.Move(MachineYard.RiderId, MachineYard.PlayerId, 4_000));
            Assert.That(walking.Message, Is.EqualTo("Actor is not aboard."));
            Assert.That(yard.Find(MachineYard.RiderId).Place, Is.EqualTo(0));

            yard.Board(MachineYard.RiderId, MachineYard.PlayerId);
            InvalidDataException blocked = Assert.Throws<InvalidDataException>(() =>
                yard.Move(MachineYard.RiderId, MachineYard.PlayerId, 180));
            Assert.That(blocked.Message, Is.EqualTo("Machines overlap."));
            Assert.That(yard.Find(MachineYard.RiderId).Place, Is.EqualTo(0));
            Assert.That(yard.Move(MachineYard.RiderId, MachineYard.PlayerId, 4_000).Place, Is.EqualTo(4_000));
            Assert.That(yard.Detail(MachineYard.RiderId), Is.EqualTo(DetailBand.Mid));

            yard.Reserve(MachineYard.TrimmerId, MachineYard.KeeperId);
            Assert.That(yard.Move(MachineYard.TrimmerId, MachineYard.KeeperId, 0).Place, Is.EqualTo(0));
            Assert.That(yard.Find(MachineYard.TrimmerId).Fuel, Is.EqualTo(MachineYard.OpeningFuel));
            InvalidDataException homeBlocked = Assert.Throws<InvalidDataException>(() =>
                yard.ReturnMachine(MachineYard.RiderId, MachineYard.PlayerId));
            Assert.That(homeBlocked.Message, Is.EqualTo("Machines overlap."));
            Assert.That(yard.Find(MachineYard.RiderId).Place, Is.EqualTo(4_000));
            Assert.That(yard.Find(MachineYard.RiderId).Holder, Is.EqualTo(MachineYard.PlayerId));
            Assert.That(yard.Find(MachineYard.RiderId).Fuel, Is.EqualTo(30));

            yard.SetViewer(20_000);
            Assert.That(yard.Detail(MachineYard.RiderId), Is.EqualTo(DetailBand.Far));
            MachineYard loaded = MachineYard.Load(yard.Save());
            Assert.That(loaded.Find(MachineYard.RiderId).Place, Is.EqualTo(4_000));
            Assert.That(loaded.Find(MachineYard.RiderId).Fuel, Is.EqualTo(30));
            Assert.That(loaded.Find(MachineYard.RiderId).Runtime, Is.EqualTo(10));
            Assert.That(loaded.Find(MachineYard.RiderId).Holder, Is.EqualTo(MachineYard.PlayerId));
            Assert.That(loaded.Find(MachineYard.RiderId).Occupant, Is.EqualTo(MachineYard.PlayerId));
            Assert.That(loaded.Find(MachineYard.TrimmerId).Place, Is.EqualTo(0));
            Assert.That(loaded.Find(MachineYard.TrimmerId).Holder, Is.EqualTo(MachineYard.KeeperId));
            Assert.That(loaded.Detail(MachineYard.RiderId), Is.EqualTo(DetailBand.Far));
            Assert.That(loaded.Clock, Is.EqualTo(15));
            Assert.That(loaded.Find(MachineYard.CartId).Fuel, Is.EqualTo(MachineYard.OpeningFuel));
            Assert.That(loaded.Find(MachineYard.PlowId).Runtime, Is.EqualTo(0));
            InvalidDataException loadedBlock = Assert.Throws<InvalidDataException>(() =>
                loaded.ReturnMachine(MachineYard.RiderId, MachineYard.PlayerId));
            Assert.That(loadedBlock.Message, Is.EqualTo("Machines overlap."));

            Assert.That(loaded.ReturnMachine(MachineYard.TrimmerId, MachineYard.KeeperId).Place, Is.EqualTo(300));
            Assert.That(loaded.Find(MachineYard.TrimmerId).Holder, Is.Null);
            WorkMachine returned = loaded.ReturnMachine(MachineYard.RiderId, MachineYard.PlayerId);
            Assert.That(returned.Place, Is.EqualTo(0));
            Assert.That(returned.Holder, Is.Null);
            Assert.That(returned.Occupant, Is.Null);
            Assert.That(returned.Fuel, Is.EqualTo(30));
            Assert.That(returned.Runtime, Is.EqualTo(10));
            InvalidDataException twice = Assert.Throws<InvalidDataException>(() =>
                loaded.ReturnMachine(MachineYard.RiderId, MachineYard.PlayerId));
            Assert.That(twice.Message, Is.EqualTo("Actor does not hold the machine."));
            Assert.That(loaded.Board(MachineYard.RiderId, MachineYard.KeeperId).Occupant, Is.EqualTo(MachineYard.KeeperId));
            Assert.That(yard.Find(MachineYard.RiderId).Place, Is.EqualTo(4_000));
            Assert.That(yard.Find(MachineYard.RiderId).Fuel, Is.EqualTo(30));
            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));
        }

        [Test]
        public void YardPanelKeepsTheReferenceHeightOnUltrawideDisplays()
        {
            var settings = NewScreen().GetComponent<UIDocument>().panelSettings;
            Assert.That(settings.scaleMode, Is.EqualTo(PanelScaleMode.ScaleWithScreenSize));
            Assert.That(settings.referenceResolution, Is.EqualTo(new Vector2Int(1920, 1080)));
            Assert.That(settings.screenMatchMode, Is.EqualTo(PanelScreenMatchMode.Expand));
        }

        [Test]
        public void WorldYardUsesLocalizedFeedbackAndCannotAdvanceItsOwnClock()
        {
            var yard = MachineYard.Open();
            yard.Board(MachineYard.RiderId, MachineYard.KeeperId);
            var screen = NewScreen();
            screen.ShowWorld(yard, GameLanguage.German, screen.Hide);
            var root = screen.GetComponent<UIDocument>().rootVisualElement;
            string before = yard.Save();

            Assert.That(root.Q<Button>("drive"), Is.Null);
            Assert.That(root.Q<Button>("toggle-pause"), Is.Null);
            Assert.That(root.Q<Label>("fuel-rig.trailer").text, Is.EqualTo("–"));
            Assert.That(root.Q<Label>("runtime-rig.plow").text, Is.EqualTo("–"));
            Assert.That(root.Q<Label>("hold-rig.cart").text, Is.EqualTo("Frei"));
            screen.Board();
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo("Das Gerät ist bereits belegt."));
            screen.UseLanguage(GameLanguage.English);
            screen.Board();
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo("This machine is taken."));
            Assert.That(root.Q<Label>("hold-rig.cart").text, Is.EqualTo("Free"));
            Assert.Throws<System.InvalidOperationException>(screen.TogglePause);
            Assert.Throws<System.InvalidOperationException>(screen.Drive);
            Assert.That(yard.Save(), Is.EqualTo(before));
        }

        [Test]
        public void AnotherActorCannotRunThePlayersMachine()
        {
            var yard = MachineYard.Open();
            var screen = NewScreen();
            screen.Show(yard, MachineYard.CartId, GameLanguage.English);
            screen.Board();
            screen.Arm(MachineYard.KeeperId);
            string before = yard.Save();

            screen.Drive();

            Assert.That(yard.Save(), Is.EqualTo(before));
            var root = screen.GetComponent<UIDocument>().rootVisualElement;
            Assert.That(root.Q<Label>("screen-error").text, Is.Not.Empty);
        }

        [Test]
        public void TheFuelBarIsLower()
        {
            MachineYard yard = MachineYard.Open();
            YardScreen screen = NewScreen();
            screen.Show(yard, MachineYard.RiderId, GameLanguage.German);
            var root = screen.GetComponent<UIDocument>().rootVisualElement;
            Assert.That(root.Q<Label>("yard-title").text, Is.EqualTo("Geräte"));
            Assert.That(root.Q<Label>("point-caption").text, Is.EqualTo("Gerätehof"));
            Assert.That(root.Q<Label>("point-id").text, Is.EqualTo(MachineYard.PointId));
            Assert.That(root.Q<Label>("fuel-caption").text, Is.EqualTo("Kraftstoff"));
            Assert.That(root.Q<Label>("runtime-caption").text, Is.EqualTo("Laufzeit"));
            Assert.That(root.Q<Label>("detail-caption").text, Is.EqualTo("Detailstufe"));
            Assert.That(root.Q<Label>("kind-rig.rider").text, Is.EqualTo("Aufsitzmäher"));
            Assert.That(root.Q<Label>("kind-rig.cart").text, Is.EqualTo("Golfcart"));
            Assert.That(root.Q<Label>("kind-rig.trimmer").text, Is.EqualTo("Motorsense"));
            Assert.That(root.Q<Label>("kind-rig.washer").text, Is.EqualTo("Hochdruckreiniger"));
            Assert.That(root.Q<Label>("kind-rig.tractor").text, Is.EqualTo("Traktor"));
            Assert.That(root.Q<Label>("kind-rig.van").text, Is.EqualTo("Transporter"));
            Assert.That(root.Q<Label>("kind-rig.trailer").text, Is.EqualTo("Anhänger"));
            Assert.That(root.Q<Label>("kind-rig.plow").text, Is.EqualTo("Schneepflug"));
            Assert.That(root.Q<Label>("fuel-rig.rider").text, Is.EqualTo("40"));
            Assert.That(root.Q<Label>("fuel-rig.cart").text, Is.EqualTo("40"));
            Assert.That(root.Q<Label>("runtime-rig.rider").text, Is.EqualTo("0"));
            Assert.That(root.Q<Label>("lod-rig.rider").text, Is.EqualTo("Nah"));
            Assert.That(root.Q<Label>("hold-rig.rider").text, Is.EqualTo("-"));
            Assert.That(BarHeight(root, MachineYard.RiderId), Is.EqualTo(40f));
            Assert.That(root.Q<Button>("board").text, Is.EqualTo("Einsteigen"));
            Assert.That(root.Q<Button>("give-back").text, Is.EqualTo("Zurückgeben"));
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo(string.Empty));

            screen.Board();
            screen.Drive();
            Assert.That(root.Q<Label>("fuel-rig.rider").text, Is.EqualTo("30"));
            Assert.That(root.Q<Label>("fuel-rig.cart").text, Is.EqualTo("40"));
            Assert.That(root.Q<Label>("runtime-rig.rider").text, Is.EqualTo("10"));
            Assert.That(BarHeight(root, MachineYard.RiderId), Is.LessThan(BarHeight(root, MachineYard.CartId)));
            Assert.That(BarHeight(root, MachineYard.RiderId), Is.EqualTo(30f));
            Assert.That(root.Q<Label>("hold-rig.rider").text, Is.EqualTo(MachineYard.PlayerId));
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo(string.Empty));

            screen.GiveBack();
            Assert.That(root.Q<Label>("fuel-rig.rider").text, Is.EqualTo("30"));
            Assert.That(root.Q<Label>("runtime-rig.rider").text, Is.EqualTo("10"));
            Assert.That(root.Q<Label>("hold-rig.rider").text, Is.EqualTo("-"));
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo(string.Empty));

            screen.GiveBack();
            Assert.That(root.Q<Label>("screen-error").text, Is.EqualTo("Actor does not hold the machine."));
            Assert.That(root.Q<Label>("fuel-rig.rider").text, Is.EqualTo("30"));

            yard.SetViewer(20_000);
            screen.UseLanguage(GameLanguage.English);
            Assert.That(root.Q<Label>("yard-title").text, Is.EqualTo("Machines"));
            Assert.That(root.Q<Label>("point-caption").text, Is.EqualTo("Machine yard"));
            Assert.That(root.Q<Label>("fuel-caption").text, Is.EqualTo("Fuel"));
            Assert.That(root.Q<Label>("runtime-caption").text, Is.EqualTo("Runtime"));
            Assert.That(root.Q<Label>("detail-caption").text, Is.EqualTo("Detail"));
            Assert.That(root.Q<Label>("kind-rig.rider").text, Is.EqualTo("Rider"));
            Assert.That(root.Q<Label>("kind-rig.cart").text, Is.EqualTo("Golf cart"));
            Assert.That(root.Q<Button>("board").text, Is.EqualTo("Board"));
            Assert.That(root.Q<Button>("leave").text, Is.EqualTo("Exit"));
            Assert.That(root.Q<Button>("drive").text, Is.EqualTo("Run"));
            Assert.That(root.Q<Button>("give-back").text, Is.EqualTo("Return"));
            Assert.That(root.Q<Label>("lod-rig.rider").text, Is.EqualTo("Far"));
            Assert.That(root.Q<Label>("lod-rig.cart").text, Is.EqualTo("Far"));
            Assert.That(root.Q<Label>("fuel-rig.rider").text, Is.EqualTo("30"));
            Assert.That(root.Q<Label>("fuel-rig.cart").text, Is.EqualTo("40"));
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

        private static YardScreen NewScreen()
        {
            var host = new GameObject("Yard Screen");
            var document = host.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(
                "Assets/CampingEmpire/UI/OfflinePanelSettings.asset");
            Assert.That(document.panelSettings, Is.Not.Null);
            return host.AddComponent<YardScreen>();
        }
    }
}
