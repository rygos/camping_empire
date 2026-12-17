#if DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Linq;
using CampingEmpire.Application;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace CampingEmpire.UnityAdapters
{
    // Only compiled into development players; never a release feature.
    public sealed class NativeSmokeProbe : MonoBehaviour
    {
        private bool ready;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartIfRequested()
        {
            if (!Environment.GetCommandLineArgs().Contains("--ce-smoke"))
                return;
            var probe = new GameObject("Development Native Smoke Probe");
            DontDestroyOnLoad(probe);
            probe.AddComponent<NativeSmokeProbe>();
        }

        private IEnumerator Start()
        {
            if (SceneManager.GetActiveScene().name != SceneCatalog.Bootstrap)
            {
                Finish(false, "initial scene");
                yield break;
            }
            yield return WaitFor(SceneCatalog.MainMenu, "start-game");
            if (!ready)
            {
                Finish(false, "main menu");
                yield break;
            }
            var menu = FindAnyObjectByType<OfflineEntry>();
            if (menu == null)
            {
                Finish(false, "menu entry");
                yield break;
            }
            menu.Navigate();
            yield return WaitFor(SceneCatalog.World, "return-menu");
            var world = FindAnyObjectByType<OfflineEntry>();
            if (!ready || world == null || GameObject.Find("Development Ground") == null
                || !IsClickable(world.GetComponent<UIDocument>(), "open-yard"))
            {
                Finish(false, "world");
                yield break;
            }
            world.Navigate();
            yield return WaitFor(SceneCatalog.MainMenu, "start-game");
            Finish(ready, "bootstrap-menu-world-menu");
        }

        private IEnumerator WaitFor(string scene, string button)
        {
            ready = false;
            float deadline = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (SceneManager.GetActiveScene().name == scene)
                {
                    if (IsClickable(FindAnyObjectByType<UIDocument>(), button))
                    {
                        ready = true;
                        yield break;
                    }
                }
                yield return null;
            }
        }

        private static bool IsClickable(UIDocument screen, string name)
        {
            var button = screen != null ? screen.rootVisualElement?.Q<Button>(name) : null;
            return button?.panel != null && button.enabledInHierarchy
                && button.worldBound.width > 0 && button.worldBound.height > 0
                && button.panel.Pick(button.worldBound.center) == button;
        }

        private static void Finish(bool passed, string stage)
        {
            if (passed)
                Debug.Log("CE_NATIVE_SMOKE_PASS " + stage);
            else
                Debug.LogError("CE_NATIVE_SMOKE_FAIL " + stage);
            UnityEngine.Application.Quit(passed ? 0 : 1);
        }
    }
}
#endif
