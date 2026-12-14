using System;
using CampingEmpire.Application;
using CampingEmpire.Core;
using CampingEmpire.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CampingEmpire.UnityAdapters
{
    [RequireComponent(typeof(OfflineScreen))]
    public sealed class OfflineEntry : MonoBehaviour
    {
        [SerializeField] private bool world;
        private SettingsService settings;
        private OfflineScreen screen;
        private bool navigating;

        private void Start()
        {
            settings = new SettingsService(new PlayerPreferencesRepository());
            screen = GetComponent<OfflineScreen>();
            Refresh();
        }

        public void Navigate()
        {
            if (navigating || screen == null)
                return;
            navigating = true;
            screen.SetNavigationPending(true);
            try
            {
                var operation = SceneManager.LoadSceneAsync(world ? SceneCatalog.MainMenu : SceneCatalog.World, LoadSceneMode.Single);
                if (operation == null)
                    throw new InvalidOperationException("Scene load did not start.");
            }
            catch (Exception exception)
            {
                navigating = false;
                screen.SetNavigationPending(false);
                screen.ShowError(settings.Current.Language == GameLanguage.German
                    ? "Die Szene konnte nicht geladen werden." : "The scene could not be loaded.");
                Debug.LogException(exception);
            }
        }

        private void ChangeSettings(GameLanguage language, int volume)
        {
            try
            {
                bool languageChanged = settings.Current.Language != language;
                settings.Update(language, volume);
                AudioListener.volume = settings.Current.MasterVolumePercent / 100f;
                if (languageChanged)
                    Refresh();
                else
                    screen.ShowError("");
            }
            catch (Exception exception)
            {
                screen.ShowError(settings.Current.Language == GameLanguage.German
                    ? "Einstellungen konnten nicht gespeichert werden." : "Settings could not be saved.");
                Debug.LogException(exception);
            }
        }

        private void Refresh()
        {
            AudioListener.volume = settings.Current.MasterVolumePercent / 100f;
            if (world)
            {
                screen.ShowWorld(settings.Current, Navigate);
                var camera = Camera.main;
                if (camera != null)
                {
                    var presence = FirstPersonPresence.Ensure(camera);
                    presence.SetLanguage(settings.Current.Language);
                    presence.SetPrompt(screen.ShowPrompt);
                }

                var map = ChunkWorld.CreateGraybox();
                map.LoadAround(ChunkWorld.StartXCentimeters, ChunkWorld.StartZCentimeters, 1);
                GrayboxTerrain.Present(map);
            }
            else
                screen.ShowMenu(settings.Current, Navigate, ChangeSettings);
        }

        public void ConfigureAsWorld(bool isWorld)
        {
            world = isWorld;
        }
    }
}
