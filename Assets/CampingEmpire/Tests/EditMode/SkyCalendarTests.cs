using System;
using CampingEmpire.Application;
using CampingEmpire.Core;
using CampingEmpire.UI;
using CampingEmpire.UnityAdapters;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace CampingEmpire.Tests
{
    public sealed class SkyCalendarTests
    {
        [TearDown]
        public void DestroyProbes()
        {
            DestroyNamed<OfflineScreen>("Pace Screen");
            DestroyNamed<Light>("Sky Light");
        }

        [Test]
        public void YearChangeReplaysAndKeepsTheSameWinterSample()
        {
            var clock = new SimClock(new DateTime(2027, 12, 31, 23, 59, 0));
            SkySample eve = SkyCalendar.Sample(clock.CalendarTime, SkyCalendar.DemonstrationSeed);
            clock.AdvanceMinute();
            SkySample day = SkyCalendar.Sample(clock.CalendarTime, SkyCalendar.DemonstrationSeed);

            Assert.That(eve.Season, Is.EqualTo(Season.Winter));
            Assert.That(day.Season, Is.EqualTo(Season.Winter));
            Assert.That(day.Time, Is.EqualTo(new DateTime(2028, 1, 1, 0, 0, 0)));
            Assert.That(eve.HolidayId, Is.Null);
            Assert.That(day.HolidayId, Is.EqualTo("holiday.new-year"));
            Assert.That(eve.WinterBreak, Is.True);
            Assert.That(day.WinterBreak, Is.True);
            Assert.That(eve.Roll, Is.EqualTo(8719));
            Assert.That(eve.Weather, Is.EqualTo(WeatherKind.Clear));
            Assert.That(day.Roll, Is.EqualTo(3656));
            Assert.That(day.Weather, Is.EqualTo(WeatherKind.Rain));
            Assert.That(SkyCalendar.Sample(eve.Time, SkyCalendar.DemonstrationSeed), Is.EqualTo(eve));
            Assert.That(SkyCalendar.Sample(clock.CalendarTime, SkyCalendar.DemonstrationSeed), Is.EqualTo(day));
            Assert.That(SaveDocument.CurrentSchemaVersion, Is.EqualTo(2));

            SkySample morning = SkyCalendar.Sample(SkyCalendar.DemonstrationEpoch, SkyCalendar.DemonstrationSeed);
            SkySample sameMorning = SkyCalendar.Sample(new DateTime(2028, 1, 15, 8, 0, 59), SkyCalendar.DemonstrationSeed);
            SkySample evening = SkyCalendar.Sample(new DateTime(2028, 1, 15, 18, 0, 0), SkyCalendar.DemonstrationSeed);
            Assert.That(morning.Roll, Is.EqualTo(7410));
            Assert.That(morning.Weather, Is.EqualTo(WeatherKind.Clear));
            Assert.That(sameMorning, Is.EqualTo(morning));
            Assert.That(evening.Roll, Is.EqualTo(morning.Roll));
            Assert.That(evening.Weather, Is.EqualTo(morning.Weather));
            Assert.That(evening.Phase, Is.EqualTo(DayPhase.Night));
            Assert.That(morning.Phase, Is.EqualTo(DayPhase.Day));
        }

        [Test]
        public void WinterProfileHasFrostHolidaysAndDaylight()
        {
            SkySample frost = SkyCalendar.Sample(new DateTime(2028, 1, 4), SkyCalendar.DemonstrationSeed);
            Assert.That(frost.Season, Is.EqualTo(Season.Winter));
            Assert.That(frost.Roll, Is.EqualTo(510));
            Assert.That(frost.Weather, Is.EqualTo(WeatherKind.Frost));
            Assert.That(frost.HolidayId, Is.Null);
            Assert.That(frost.WinterBreak, Is.True);

            SkySample twelfth = SkyCalendar.Sample(new DateTime(2028, 1, 6), SkyCalendar.DemonstrationSeed);
            Assert.That(twelfth.HolidayId, Is.EqualTo("holiday.twelfth-day"));
            Assert.That(twelfth.WinterBreak, Is.True);
            Assert.That(twelfth.Roll, Is.EqualTo(6547));
            SkySample afterBreak = SkyCalendar.Sample(new DateTime(2028, 1, 7), SkyCalendar.DemonstrationSeed);
            Assert.That(afterBreak.HolidayId, Is.Null);
            Assert.That(afterBreak.WinterBreak, Is.False);
            Assert.That(afterBreak.Season, Is.EqualTo(Season.Winter));
            Assert.That(afterBreak.Roll, Is.EqualTo(4720));
            Assert.That(afterBreak.Weather, Is.EqualTo(WeatherKind.Storm));

            SkySample beforeBreak = SkyCalendar.Sample(new DateTime(2028, 12, 19), SkyCalendar.DemonstrationSeed);
            SkySample breakStarts = SkyCalendar.Sample(new DateTime(2028, 12, 20), SkyCalendar.DemonstrationSeed);
            SkySample eve = SkyCalendar.Sample(new DateTime(2028, 12, 24), SkyCalendar.DemonstrationSeed);
            SkySample midwinter = SkyCalendar.Sample(new DateTime(2028, 12, 25), SkyCalendar.DemonstrationSeed);
            SkySample second = SkyCalendar.Sample(new DateTime(2028, 12, 26), SkyCalendar.DemonstrationSeed);
            Assert.That(beforeBreak.WinterBreak, Is.False);
            Assert.That(beforeBreak.Roll, Is.EqualTo(1263));
            Assert.That(beforeBreak.Weather, Is.EqualTo(WeatherKind.Frost));
            Assert.That(breakStarts.WinterBreak, Is.True);
            Assert.That(breakStarts.Roll, Is.EqualTo(984));
            Assert.That(eve.HolidayId, Is.EqualTo("holiday.midwinter-eve"));
            Assert.That(midwinter.HolidayId, Is.EqualTo("holiday.midwinter"));
            Assert.That(midwinter.Season, Is.EqualTo(Season.Winter));
            Assert.That(midwinter.WinterBreak, Is.True);
            Assert.That(midwinter.Roll, Is.EqualTo(7788));
            Assert.That(second.HolidayId, Is.EqualTo("holiday.midwinter-second"));
            Assert.That(second.WinterBreak, Is.True);

            SkySample dawn = SkyCalendar.Sample(new DateTime(2028, 1, 15, 7, 30, 0), SkyCalendar.DemonstrationSeed);
            SkySample day = SkyCalendar.Sample(new DateTime(2028, 1, 15, 8, 0, 0), SkyCalendar.DemonstrationSeed);
            SkySample dusk = SkyCalendar.Sample(new DateTime(2028, 1, 15, 16, 0, 0), SkyCalendar.DemonstrationSeed);
            SkySample duskHalf = SkyCalendar.Sample(new DateTime(2028, 1, 15, 16, 30, 0), SkyCalendar.DemonstrationSeed);
            SkySample midnight = SkyCalendar.Sample(new DateTime(2028, 1, 15, 0, 0, 0), SkyCalendar.DemonstrationSeed);
            Assert.That(dawn.Phase, Is.EqualTo(DayPhase.Dawn));
            Assert.That(dawn.IlluminationPerMille, Is.EqualTo(500));
            Assert.That(day.Phase, Is.EqualTo(DayPhase.Day));
            Assert.That(day.IlluminationPerMille, Is.EqualTo(1000));
            Assert.That(dusk.Phase, Is.EqualTo(DayPhase.Dusk));
            Assert.That(dusk.IlluminationPerMille, Is.EqualTo(1000));
            Assert.That(duskHalf.IlluminationPerMille, Is.EqualTo(500));
            Assert.That(midnight.Phase, Is.EqualTo(DayPhase.Night));
            Assert.That(midnight.IlluminationPerMille, Is.Zero);

            SkySample spring = SkyCalendar.Sample(new DateTime(2028, 3, 1, 6, 0, 0), SkyCalendar.DemonstrationSeed);
            SkySample summer = SkyCalendar.Sample(new DateTime(2028, 6, 21, 5, 0, 0), SkyCalendar.DemonstrationSeed);
            SkySample summerDusk = SkyCalendar.Sample(new DateTime(2028, 6, 21, 21, 0, 0), SkyCalendar.DemonstrationSeed);
            SkySample autumn = SkyCalendar.Sample(new DateTime(2028, 9, 1, 6, 0, 0), SkyCalendar.DemonstrationSeed);
            Assert.That(spring.Season, Is.EqualTo(Season.Spring));
            Assert.That(spring.Phase, Is.EqualTo(DayPhase.Day));
            Assert.That(spring.Roll, Is.EqualTo(1736));
            Assert.That(spring.Weather, Is.EqualTo(WeatherKind.Rain));
            Assert.That(summer.Season, Is.EqualTo(Season.Summer));
            Assert.That(summer.Phase, Is.EqualTo(DayPhase.Day));
            Assert.That(summer.Roll, Is.EqualTo(114));
            Assert.That(summer.Weather, Is.EqualTo(WeatherKind.Heat));
            Assert.That(summerDusk.Phase, Is.EqualTo(DayPhase.Dusk));
            Assert.That(autumn.Season, Is.EqualTo(Season.Autumn));
            Assert.That(autumn.Phase, Is.EqualTo(DayPhase.Day));

            bool winterFrost = false;
            var cursor = new DateTime(2028, 1, 1);
            for (int i = 0; i < 366; i++)
            {
                SkySample sample = SkyCalendar.Sample(cursor, SkyCalendar.DemonstrationSeed);
                Assert.That(SkyCalendar.Sample(cursor, SkyCalendar.DemonstrationSeed), Is.EqualTo(sample));
                if (sample.Season == Season.Winter)
                {
                    Assert.That(sample.Weather, Is.Not.EqualTo(WeatherKind.Heat));
                    if (sample.Weather == WeatherKind.Frost)
                        winterFrost = true;
                }

                if (sample.Season == Season.Summer)
                    Assert.That(sample.Weather, Is.Not.EqualTo(WeatherKind.Frost));
                cursor = cursor.AddDays(1);
            }

            Assert.That(winterFrost, Is.True);
            Assert.That(cursor, Is.EqualTo(new DateTime(2029, 1, 1)));
        }

        [Test]
        public void DaylightFollowsTheSampleWithoutAdvancingTheClock()
        {
            var clock = new SimClock(SkyCalendar.DemonstrationEpoch);
            SkySample day = SkyCalendar.Sample(clock.CalendarTime, SkyCalendar.DemonstrationSeed);
            SkySample night = SkyCalendar.Sample(new DateTime(2028, 1, 15, 0, 0, 0), SkyCalendar.DemonstrationSeed);
            var probe = new GameObject("Sky Light");
            var light = probe.AddComponent<Light>();

            DaylightView applied = DaylightView.Apply(light, day);
            Assert.That(applied.IlluminationPerMille, Is.EqualTo(1000));
            Assert.That(applied.Weather, Is.EqualTo(WeatherKind.Clear));
            Assert.That(applied.Phase, Is.EqualTo(DayPhase.Day));
            Assert.That(light.intensity, Is.EqualTo(1f));
            DaylightView.Apply(light, night);
            Assert.That(light.intensity, Is.EqualTo(0f));
            Assert.That(applied.IlluminationPerMille, Is.Zero);
            Assert.That(applied.Phase, Is.EqualTo(DayPhase.Night));
            Assert.That(clock.ElapsedMinutes, Is.Zero);
            Assert.That(probe.GetComponent<AudioListener>() == null, Is.True);
            Assert.That(probe.GetComponent<DaylightView>() == null, Is.False);

            int suns = CountNamed(DaylightView.SunName);
            Assert.That(DaylightView.Present(day), Is.EqualTo(suns > 0));
            Assert.That(CountNamed(DaylightView.SunName), Is.EqualTo(suns));
            var created = new GameObject(DaylightView.SunName);
            created.AddComponent<Light>();
            try
            {
                Assert.That(DaylightView.Present(day), Is.True);
                DaylightView painted = created.GetComponent<DaylightView>();
                Assert.That(painted == null, Is.False);
                Assert.That(painted.IlluminationPerMille, Is.EqualTo(1000));
                Assert.That(created.GetComponent<AudioListener>() == null, Is.True);
            }
            finally
            {
                if (created != null)
                    UnityEngine.Object.DestroyImmediate(created);
            }

            Assert.That(CountNamed(DaylightView.SunName), Is.EqualTo(suns));

            Assert.Throws<ArgumentNullException>(() => DaylightView.Apply(null, day));
            Assert.Throws<ArgumentException>(() => DaylightView.Apply(light, default));
        }

        [Test]
        public void PauseAndTenfoldAreVisibleOnTheWorldScreen()
        {
            OfflineScreen screen = NewScreen();
            var document = screen.GetComponent<UIDocument>();
            Assert.That(document.rootVisualElement, Is.Not.Null);
            screen.ShowWorld(GameSettings.Defaults, () => { });
            screen.ShowPace(GameLanguage.German, SimulationSpeed.Normal, () => { }, () => { });

            VisualElement root = document.rootVisualElement;
            Assert.That(root.Q<Button>("return-menu"), Is.Not.Null);
            Label label = root.Q<Label>("simulation-speed");
            Assert.That(label, Is.Not.Null);
            Assert.That(label.text, Is.EqualTo("1\u00d7"));
            Assert.That(root.Q<Button>("speed-pause").text, Is.EqualTo("Pause"));
            Assert.That(root.Q<Button>("speed-tenfold").text, Is.EqualTo("10\u00d7"));

            screen.SetPace(GameLanguage.German, SimulationSpeed.Paused);
            Assert.That(label.text, Is.EqualTo("Pause"));
            screen.SetPace(GameLanguage.German, SimulationSpeed.Tenfold);
            Assert.That(label.text, Is.EqualTo("10\u00d7"));
            screen.ShowWorld(new GameSettings(GameLanguage.English, 80), () => { });
            screen.ShowPace(GameLanguage.English, SimulationSpeed.Paused, () => { }, () => { });
            Assert.That(document.rootVisualElement.Q<Label>("simulation-speed").text, Is.EqualTo("Paused"));
            Assert.That(document.rootVisualElement.Q<Button>("speed-pause").text, Is.EqualTo("Pause"));
            Assert.That(document.rootVisualElement.Q<Button>("speed-tenfold").text, Is.EqualTo("10\u00d7"));

            Assert.That(OfflineScreen.PaceText(GameLanguage.German, SimulationSpeed.Double), Is.EqualTo("2\u00d7"));
            Assert.That(OfflineScreen.PaceText(GameLanguage.English, SimulationSpeed.Fivefold), Is.EqualTo("5\u00d7"));
            Assert.That(OfflineScreen.PaceText(GameLanguage.English, SimulationSpeed.Tenfold), Is.EqualTo("10\u00d7"));
            Assert.Throws<ArgumentOutOfRangeException>(() => OfflineScreen.PaceText(GameLanguage.German, (SimulationSpeed)3));

            screen.ShowMenu(GameSettings.Defaults, () => { }, (_, __) => { });
            VisualElement menu = document.rootVisualElement;
            Assert.That(menu.Q<Button>("start-game"), Is.Not.Null);
            Assert.That(menu.Q<Button>("toggle-language"), Is.Not.Null);
            Assert.That(menu.Q<SliderInt>("master-volume"), Is.Not.Null);
            Assert.That(menu.Q("simulation-speed"), Is.Null);
            Assert.That(menu.Q("speed-pause"), Is.Null);
            Assert.That(menu.Q("speed-tenfold"), Is.Null);
            Assert.Throws<ArgumentNullException>(() => screen.ShowPace(GameLanguage.German, SimulationSpeed.Normal, null, () => { }));
        }

        private static OfflineScreen NewScreen()
        {
            var host = new GameObject("Pace Screen");
            var document = host.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/CampingEmpire/UI/OfflinePanelSettings.asset");
            Assert.That(document.panelSettings, Is.Not.Null);
            return host.AddComponent<OfflineScreen>();
        }

        private static void DestroyNamed<T>(string name) where T : Component
        {
            var found = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include);
            foreach (var item in found)
            {
                if (item != null && item.gameObject.name == name)
                    UnityEngine.Object.DestroyImmediate(item.gameObject);
            }
        }

        private static int CountNamed(string name)
        {
            int count = 0;
            var lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include);
            foreach (var light in lights)
            {
                if (light != null && light.gameObject.name == name)
                    count++;
            }

            return count;
        }
    }
}
