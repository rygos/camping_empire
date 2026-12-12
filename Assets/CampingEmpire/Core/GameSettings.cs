using System;

namespace CampingEmpire.Core
{
    public enum GameLanguage
    {
        German,
        English
    }

    /// <summary>Validated, immutable local player preferences; not simulation state.</summary>
    public sealed class GameSettings
    {
        public GameLanguage Language { get; }
        public int MasterVolumePercent { get; }

        public GameSettings(GameLanguage language, int masterVolumePercent)
        {
            if (language != GameLanguage.German && language != GameLanguage.English)
                throw new ArgumentOutOfRangeException(nameof(language));
            if (masterVolumePercent < 0 || masterVolumePercent > 100)
                throw new ArgumentOutOfRangeException(nameof(masterVolumePercent));
            Language = language;
            MasterVolumePercent = masterVolumePercent;
        }

        public static GameSettings Defaults => new GameSettings(GameLanguage.German, 80);
    }
}
