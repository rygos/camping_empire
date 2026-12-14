using System;
using CampingEmpire.Core;
using UnityEngine;

namespace CampingEmpire.UnityAdapters
{
    /// <summary>Paints one existing sun from a sky sample. It does not advance the simulation clock.</summary>
    public sealed class DaylightView : MonoBehaviour
    {
        public const string SunName = "Development Sun";

        public int IlluminationPerMille { get; private set; }
        public WeatherKind Weather { get; private set; }
        public DayPhase Phase { get; private set; }
        public int AppliedRoll { get; private set; }

        public static DaylightView Apply(Light sun, SkySample sample)
        {
            if (sun == null)
                throw new ArgumentNullException(nameof(sun));
            if (!Enum.IsDefined(typeof(WeatherKind), sample.Weather) || !Enum.IsDefined(typeof(DayPhase), sample.Phase))
                throw new ArgumentException("Sky sample is missing.", nameof(sample));

            var view = sun.GetComponent<DaylightView>();
            if (view == null)
                view = sun.gameObject.AddComponent<DaylightView>();

            view.IlluminationPerMille = sample.IlluminationPerMille;
            view.Weather = sample.Weather;
            view.Phase = sample.Phase;
            view.AppliedRoll = sample.Roll;
            sun.intensity = sample.IlluminationPerMille / 1000f * Tint(sample.Weather);
            sun.color = ColorOf(sample.Phase);
            return view;
        }

        public static bool Present(SkySample sample)
        {
            var lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include);
            bool found = false;
            foreach (var light in lights)
            {
                if (light != null && light.gameObject.name == SunName)
                {
                    Apply(light, sample);
                    found = true;
                }
            }

            return found;
        }

        public static float Tint(WeatherKind weather)
        {
            switch (weather)
            {
                case WeatherKind.Clear:
                    return 1f;
                case WeatherKind.Rain:
                    return 0.55f;
                case WeatherKind.Storm:
                    return 0.25f;
                case WeatherKind.Heat:
                    return 1.1f;
                case WeatherKind.Frost:
                    return 0.8f;
                default:
                    throw new ArgumentOutOfRangeException(nameof(weather));
            }
        }

        private static Color ColorOf(DayPhase phase)
        {
            switch (phase)
            {
                case DayPhase.Night:
                    return new Color(0.10f, 0.14f, 0.22f);
                case DayPhase.Dawn:
                case DayPhase.Dusk:
                    return new Color(1f, 0.62f, 0.38f);
                case DayPhase.Day:
                    return new Color(1f, 0.96f, 0.90f);
                default:
                    throw new ArgumentOutOfRangeException(nameof(phase));
            }
        }
    }
}
