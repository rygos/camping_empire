using System.Collections;
using CampingEmpire.Application;
using CampingEmpire.Core;
using CampingEmpire.UnityAdapters;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CampingEmpire.Tests
{
    public sealed class OfflineFlowTests
    {
        [UnityTest]
        public IEnumerator YardKeepsItsSelectionAndReservationUntilReturned()
        {
            yield return SceneManager.LoadSceneAsync(SceneCatalog.World, LoadSceneMode.Single);
            yield return WaitForScene(SceneCatalog.World, "return-menu");
            var root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var presence = Object.FindAnyObjectByType<FirstPersonPresence>();
            Assert.That(presence.Presence.Channel, Is.EqualTo(PresenceChannel.Ui));
            yield return Click(root, "open-yard");
            Assert.That(presence.Presence.Channel, Is.EqualTo(PresenceChannel.Ui));
            yield return Click(root, "select-rig.cart");
            string home = root.Q<Label>("yard-location").text;
            string available = root.Q<Label>("hold-rig.cart").text;
            Assert.That(available, Is.EqualTo("Frei").Or.EqualTo("Free"));
            yield return Click(root, "board");
            yield return Click(root, "move-machine");
            yield return Click(root, "leave");
            yield return Click(root, "close-yard");
            yield return Click(root, "open-yard");

            Assert.That(root.Q<Label>("selected-name").text, Is.EqualTo(root.Q<Label>("kind-rig.cart").text));
            Assert.That(root.Q<Label>("yard-location").text, Is.Not.EqualTo(home));
            Assert.That(root.Q<Label>("hold-rig.cart").text, Is.EqualTo("Reserviert").Or.EqualTo("Reserved"));
            yield return Click(root, "select-rig.rider");
            yield return Click(root, "board");
            Assert.That(root.Q<Label>("screen-error").text, Is.Not.Empty);
            Assert.That(root.Q<Label>("hold-rig.rider").text, Is.EqualTo(available));
            yield return Click(root, "select-rig.cart");
            yield return Click(root, "give-back");
            Assert.That(root.Q<Label>("hold-rig.cart").text, Is.EqualTo(available));
            Assert.That(root.Q<Label>("yard-location").text, Is.EqualTo(home));
            Assert.That(root.Q<Label>("screen-error").text, Is.Empty);
            yield return Click(root, "close-yard");
            Assert.That(Object.FindObjectsByType<UIDocument>(FindObjectsInactive.Include), Has.Length.EqualTo(1));
            yield return Click(root, "return-menu");
            yield return WaitForScene(SceneCatalog.MainMenu, "start-game");
        }

        [UnityTest]
        public IEnumerator YardUsesWorldPaceEvenWhenThePanelIsClosed()
        {
            yield return SceneManager.LoadSceneAsync(SceneCatalog.World, LoadSceneMode.Single);
            yield return WaitForScene(SceneCatalog.World, "open-yard");
            var root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            yield return Click(root, "speed-pause");
            yield return Click(root, "open-yard");
            Assert.That(root.Q<Button>("board").enabledInHierarchy, Is.False);
            yield return Click(root, "speed-normal");
            yield return Click(root, "board");
            yield return Click(root, "close-yard");

            var time = root.Q<Label>("world-clock");
            string start = time.text;
            yield return Click(root, "speed-tenfold");
            Assert.That(root.Q<Label>("simulation-speed").text, Is.EqualTo("10×"));
            float deadline = Time.realtimeSinceStartup + 5f;
            while (time.text == start && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(time.text, Is.Not.EqualTo(start));
            yield return Click(root, "speed-pause");
            string pausedAt = time.text;
            yield return Click(root, "open-yard");
            int fuel = int.Parse(root.Q<Label>("fuel-rig.rider").text);
            Assert.That(fuel, Is.LessThan(MachineYard.OpeningFuel));
            Assert.That(root.Q<Label>("runtime-rig.rider").text, Is.EqualTo((MachineYard.OpeningFuel - fuel) + " min"));
            Assert.That(root.Q<Button>("give-back").enabledInHierarchy, Is.False);
            Assert.That(time.text, Is.EqualTo(pausedAt));

            yield return Click(root, "speed-normal");
            yield return Click(root, "give-back");
            yield return Click(root, "close-yard");
            yield return Click(root, "explore");
            Assert.That(Object.FindAnyObjectByType<FirstPersonPresence>().Presence.Channel, Is.EqualTo(PresenceChannel.Gameplay));
            Assert.That(root.Q<Button>("speed-pause").enabledInHierarchy, Is.False);
            yield return SceneManager.LoadSceneAsync(SceneCatalog.MainMenu, LoadSceneMode.Single);
            yield return WaitForScene(SceneCatalog.MainMenu, "start-game");
        }

        private static IEnumerator Click(VisualElement root, string name)
        {
            var button = root.Q<Button>(name);
            Assert.That(button, Is.Not.Null, name);
            Assert.That(button.enabledInHierarchy, Is.True, name);
            float deadline = Time.realtimeSinceStartup + 5f;
            while (!CanClick(button) && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(button.panel, Is.Not.Null, name);
            Assert.That(button.worldBound.width, Is.GreaterThan(0), name);
            Assert.That(button.worldBound.height, Is.GreaterThan(0), name);
            Assert.That(button.panel.Pick(button.worldBound.center), Is.SameAs(button), name);
            bool clicked = false;
            void ConfirmClick() => clicked = true;
            button.clicked += ConfirmClick;
            try
            {
                var pointer = new Event { type = EventType.MouseDown, mousePosition = button.worldBound.center, button = 0 };
                using (var down = PointerDownEvent.GetPooled(pointer))
                {
                    down.target = button;
                    button.SendEvent(down);
                }
                pointer.type = EventType.MouseUp;
                using (var up = PointerUpEvent.GetPooled(pointer))
                {
                    up.target = button;
                    button.SendEvent(up);
                }
                while (!clicked && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Assert.That(clicked, Is.True, name);
            }
            finally
            {
                button.clicked -= ConfirmClick;
            }
        }

        private static bool CanClick(Button button) =>
            button?.panel != null && button.worldBound.width > 0 && button.worldBound.height > 0
            && button.panel.Pick(button.worldBound.center) == button;

        [UnityTest]
        public IEnumerator BootstrapMenuWorldMenu()
        {
            yield return SceneManager.LoadSceneAsync(SceneCatalog.Bootstrap, LoadSceneMode.Single);
            yield return WaitForScene(SceneCatalog.MainMenu, "start-game");
            var menu = Object.FindAnyObjectByType<OfflineEntry>();
            Assert.That(menu, Is.Not.Null);
            var ui = menu.GetComponent<UIDocument>().rootVisualElement;
            Assert.That(ui.Q<Button>("toggle-language"), Is.Not.Null);
            Assert.That(ui.Q<SliderInt>("master-volume"), Is.Not.Null);

            yield return Click(ui, "start-game");
            yield return WaitForScene(SceneCatalog.World, "return-menu");
            var world = Object.FindAnyObjectByType<OfflineEntry>();
            Assert.That(world, Is.Not.Null);
            Assert.That(GameObject.Find("Development Ground"), Is.Not.Null);
            yield return Click(world.GetComponent<UIDocument>().rootVisualElement, "return-menu");
            yield return WaitForScene(SceneCatalog.MainMenu, "start-game");
        }

        private static IEnumerator WaitForScene(string name, string button)
        {
            float deadline = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (SceneManager.GetActiveScene().name == name)
                {
                    var screen = Object.FindAnyObjectByType<UIDocument>();
                    if (screen != null && CanClick(screen.rootVisualElement?.Q<Button>(button)))
                        yield break;
                }
                yield return null;
            }
            Assert.Fail("Timed out waiting for scene and UI: " + name);
        }
    }
}
