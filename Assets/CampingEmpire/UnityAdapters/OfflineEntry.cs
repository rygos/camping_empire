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
        private FirstPersonPresence presence;
        private MachineYard yard;
        private YardScreen yardScreen;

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
            if (!world || pace == null || navigating || !UnityEngine.Application.isPlaying)
                return;

            if (presence != null && presence.CancelPressed)
            {
                if (yardScreen.IsOpen)
                    CloseYard();
                else
                    SetMenu(presence.Presence.Channel == PresenceChannel.Gameplay);
            }

            pace.AddFrameSeconds(Time.deltaTime);
            bool moved = false;
            for (int i = 0; i < 30 && pace.TryAdvanceMinute(); i++)
            {
                yard.AdvanceMinute();
                moved = true;
            }
            if (moved)
            {
                screen.ShowTime(skyClock.CalendarTime, settings.Current.Language);
                if (yardScreen.IsOpen)
                    yardScreen.RefreshState();
                DaylightView.Present(SkyCalendar.Sample(skyClock.CalendarTime, SkyCalendar.DemonstrationSeed));
            }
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
                screen.ShowSiteActions(language, OpenYard, () => SetMenu(false));
                screen.ShowPace(language, pace.Speed,
                    () => SetPace(language, SimulationSpeed.Paused),
                    () => SetPace(language, SimulationSpeed.Tenfold),
                    () => SetPace(language, SimulationSpeed.Normal));
                screen.ShowTime(skyClock.CalendarTime, language);
                yardScreen = GetComponent<YardScreen>() ?? gameObject.AddComponent<YardScreen>();
                var camera = Camera.main;
                if (camera != null)
                {
                    presence = FirstPersonPresence.Ensure(camera);
                    presence.SetLanguage(settings.Current.Language);
                    presence.SetPrompt(screen.ShowPrompt);
                }
                SetMenu(true);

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

        private void SetMenu(bool visible)
        {
            if (presence != null)
                presence.SetChannel(visible ? PresenceChannel.Ui : PresenceChannel.Gameplay);
            screen.SetSiteMenu(visible, !visible);
        }

        private void OpenYard()
        {
            screen.SetSiteMenu(false, false);
            yardScreen.ShowWorld(yard, settings.Current.Language, CloseYard);
        }

        private void CloseYard()
        {
            yardScreen.Hide();
            SetMenu(true);
        }

        private void EnsurePace()
        {
            if (pace != null)
                return;

            skyClock = new SimClock(SkyCalendar.DemonstrationEpoch);
            pace = new SimulationClockDriver(skyClock);
            yard = MachineYard.Open();
        }

        private void SetPace(GameLanguage language, SimulationSpeed speed)
        {
            pace.Speed = speed;
            if (speed == SimulationSpeed.Paused)
                yard.Pause();
            else
                yard.Resume();
            screen.SetPace(language, speed);
            if (yardScreen.IsOpen)
                yardScreen.RefreshState();
        }
    }
}
