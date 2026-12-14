using System;

namespace CampingEmpire.Core
{
    public enum WeatherKind
    {
        Clear = 1,
        Rain = 2,
        Heat = 3,
        Frost = 4,
        Storm = 5
    }

    public enum DayPhase
    {
        Night = 1,
        Dawn = 2,
        Day = 3,
        Dusk = 4
    }

    /// <summary>One calendar minute of season, holiday, daylight and weather. Rendering is not part of this value.</summary>
    public readonly struct SkySample : IEquatable<SkySample>
    {
        public DateTime Time { get; }
        public Season Season { get; }
        public WeatherKind Weather { get; }
        public int Roll { get; }
        public DayPhase Phase { get; }
        public int IlluminationPerMille { get; }
        public string HolidayId { get; }
        public bool WinterBreak { get; }

        public SkySample(DateTime time, Season season, WeatherKind weather, int roll, DayPhase phase,
            int illuminationPerMille, string holidayId, bool winterBreak)
        {
            if (time.Kind != DateTimeKind.Unspecified || time.Second != 0 || time.Millisecond != 0)
                throw new ArgumentException("A sky sample is a local calendar minute.", nameof(time));
            if (!Enum.IsDefined(typeof(Season), season))
                throw new ArgumentOutOfRangeException(nameof(season));
            if (!Enum.IsDefined(typeof(WeatherKind), weather))
                throw new ArgumentOutOfRangeException(nameof(weather));
            if (roll < 0 || roll >= 10_000)
                throw new ArgumentOutOfRangeException(nameof(roll));
            if (!Enum.IsDefined(typeof(DayPhase), phase))
                throw new ArgumentOutOfRangeException(nameof(phase));
            if (illuminationPerMille < 0 || illuminationPerMille > 1000)
                throw new ArgumentOutOfRangeException(nameof(illuminationPerMille));

            Time = time;
            Season = season;
            Weather = weather;
            Roll = roll;
            Phase = phase;
            IlluminationPerMille = illuminationPerMille;
            HolidayId = holidayId;
            WinterBreak = winterBreak;
        }

        public bool Equals(SkySample other)
        {
            return Time == other.Time && Season == other.Season && Weather == other.Weather && Roll == other.Roll
                && Phase == other.Phase && IlluminationPerMille == other.IlluminationPerMille
                && HolidayId == other.HolidayId && WinterBreak == other.WinterBreak;
        }

        public override bool Equals(object obj) => obj is SkySample other && Equals(other);

        public override int GetHashCode()
        {
            return HashCode.Combine(Time, (int)Season, (int)Weather, Roll, (int)Phase, IlluminationPerMille, HolidayId, WinterBreak);
        }
    }

    /// <summary>Pure season, holiday, daylight and daily weather. The draw is a function of the seed and the calendar day.</summary>
    public static class SkyCalendar
    {
        public const ulong DemonstrationSeed = 417;
        public static DateTime DemonstrationEpoch => new DateTime(2028, 1, 15, 8, 0, 0, DateTimeKind.Unspecified);

        private const ulong DayMix = 0x9E3779B97F4A7C15UL;
        private const int TwilightMinutes = 60;

        public static SkySample Sample(DateTime time, ulong seed)
        {
            var minute = new DateTime(time.Year, time.Month, time.Day, time.Hour, time.Minute, 0, DateTimeKind.Unspecified);
            Season season = SeasonCalendar.Meteorological.SeasonOf(minute);
            int roll = Roll(seed, minute);
            int minuteOfDay = minute.Hour * 60 + minute.Minute;
            LightOf(season, minuteOfDay, out DayPhase phase, out int light);
            return new SkySample(minute, season, WeatherOf(season, roll), roll, phase, light,
                HolidayOf(minute.Month, minute.Day), IsWinterBreak(minute.Month, minute.Day));
        }

        private static int Roll(ulong seed, DateTime minute)
        {
            long dayNumber = minute.Date.Ticks / TimeSpan.TicksPerDay;
            ulong daySeed = seed ^ unchecked((ulong)dayNumber * DayMix);
            return SimulationRandom.ForSubsystem(daySeed, RandomStreamId.Weather).NextInt(10_000);
        }

        private static WeatherKind WeatherOf(Season season, int roll)
        {
            if (season == Season.Winter)
            {
                if (roll < 2500)
                    return WeatherKind.Frost;
                if (roll < 4500)
                    return WeatherKind.Rain;
                if (roll < 5000)
                    return WeatherKind.Storm;
                return WeatherKind.Clear;
            }

            if (season == Season.Summer)
            {
                if (roll < 3000)
                    return WeatherKind.Heat;
                if (roll < 4500)
                    return WeatherKind.Rain;
                if (roll < 5000)
                    return WeatherKind.Storm;
                return WeatherKind.Clear;
            }

            if (season != Season.Spring && season != Season.Autumn)
                throw new ArgumentOutOfRangeException(nameof(season));

            if (roll < 2000)
                return WeatherKind.Rain;
            if (roll < 2600)
                return WeatherKind.Storm;
            if (roll < 3100)
                return WeatherKind.Heat;
            if (roll < 3400)
                return WeatherKind.Frost;
            return WeatherKind.Clear;
        }

        private static void LightOf(Season season, int minuteOfDay, out DayPhase phase, out int illuminationPerMille)
        {
            int dawn;
            int day;
            int dusk;
            switch (season)
            {
                case Season.Winter:
                    dawn = 7 * 60;
                    day = 8 * 60;
                    dusk = 16 * 60;
                    break;
                case Season.Summer:
                    dawn = 4 * 60;
                    day = 5 * 60;
                    dusk = 21 * 60;
                    break;
                case Season.Spring:
                case Season.Autumn:
                    dawn = 5 * 60;
                    day = 6 * 60;
                    dusk = 18 * 60;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(season));
            }

            if (minuteOfDay >= dawn && minuteOfDay < day)
            {
                phase = DayPhase.Dawn;
                illuminationPerMille = (minuteOfDay - dawn) * 1000 / TwilightMinutes;
                return;
            }

            if (minuteOfDay >= day && minuteOfDay < dusk)
            {
                phase = DayPhase.Day;
                illuminationPerMille = 1000;
                return;
            }

            if (minuteOfDay >= dusk && minuteOfDay < dusk + TwilightMinutes)
            {
                phase = DayPhase.Dusk;
                illuminationPerMille = (TwilightMinutes - (minuteOfDay - dusk)) * 1000 / TwilightMinutes;
                return;
            }

            phase = DayPhase.Night;
            illuminationPerMille = 0;
        }

        private static string HolidayOf(int month, int day)
        {
            if (month == 1 && day == 1)
                return "holiday.new-year";
            if (month == 1 && day == 6)
                return "holiday.twelfth-day";
            if (month == 12 && day == 24)
                return "holiday.midwinter-eve";
            if (month == 12 && day == 25)
                return "holiday.midwinter";
            if (month == 12 && day == 26)
                return "holiday.midwinter-second";
            return null;
        }

        private static bool IsWinterBreak(int month, int day)
        {
            int key = month * 32 + day;
            return key >= 12 * 32 + 20 || key <= 1 * 32 + 6;
        }
    }
}
