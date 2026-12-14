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
        private SimClock skyClock;
        private SimulationClockDriver pace;

        private void Start()
        {
            settings = new SettingsService(new PlayerPreferencesRepository());
            screen = GetComponent<OfflineScreen>();
            if (world)
                EnsurePace();
            Refresh();
        }

        private void Update()
        {
            if (!world || pace == null || !UnityEngine.Application.isPlaying)
                return;

            // One real second is the most one frame may pour into the existing driver.
            double seconds = Time.deltaTime;
            if (seconds <= 0d)
                return;
            if (seconds > 1d)
                seconds = 1d;

            pace.AddElapsed(TimeSpan.FromSeconds(seconds));
            bool moved = false;
            for (int i = 0; i < 30 && pace.TryAdvanceMinute(); i++)
                moved = true;
            if (moved)
                DaylightView.Present(SkyCalendar.Sample(skyClock.CalendarTime, SkyCalendar.DemonstrationSeed));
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
                EnsurePace();
                screen.ShowWorld(settings.Current, Navigate);
                var language = settings.Current.Language;
                screen.ShowPace(language, pace.Speed,
                    () => SetPace(language, SimulationSpeed.Paused),
                    () => SetPace(language, SimulationSpeed.Tenfold));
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
                DaylightView.Present(SkyCalendar.Sample(skyClock.CalendarTime, SkyCalendar.DemonstrationSeed));
            }
            else
                screen.ShowMenu(settings.Current, Navigate, ChangeSettings);
        }

        public void ConfigureAsWorld(bool isWorld)
        {
            world = isWorld;
        }

        private void EnsurePace()
        {
            if (pace != null)
                return;

            skyClock = new SimClock(SkyCalendar.DemonstrationEpoch);
            pace = new SimulationClockDriver(skyClock);
        }

        private void SetPace(GameLanguage language, SimulationSpeed speed)
        {
            pace.Speed = speed;
            screen.SetPace(language, speed);
        }
    }
}
