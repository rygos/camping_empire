using System.Collections;
using CampingEmpire.Application;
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
        public IEnumerator BootstrapMenuWorldMenu()
        {
            yield return SceneManager.LoadSceneAsync(SceneCatalog.Bootstrap, LoadSceneMode.Single);
            yield return WaitForScene(SceneCatalog.MainMenu, "start-game");
            var menu = Object.FindFirstObjectByType<OfflineEntry>();
            Assert.That(menu, Is.Not.Null);
            var ui = menu.GetComponent<UIDocument>().rootVisualElement;
            Assert.That(ui.Q<Button>("toggle-language"), Is.Not.Null);
            Assert.That(ui.Q<SliderInt>("master-volume"), Is.Not.Null);

            menu.Navigate();
            yield return WaitForScene(SceneCatalog.World, "return-menu");
            var world = Object.FindFirstObjectByType<OfflineEntry>();
            Assert.That(world, Is.Not.Null);
            Assert.That(GameObject.Find("Development Ground"), Is.Not.Null);
            world.Navigate();
            yield return WaitForScene(SceneCatalog.MainMenu, "start-game");
        }

        private static IEnumerator WaitForScene(string name, string button)
        {
            float deadline = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (SceneManager.GetActiveScene().name == name)
                {
                    var screen = Object.FindFirstObjectByType<UIDocument>();
                    if (screen != null && screen.rootVisualElement?.Q<Button>(button) != null)
                        yield break;
                }
                yield return null;
            }
            Assert.Fail("Timed out waiting for scene and UI: " + name);
        }
    }
}
