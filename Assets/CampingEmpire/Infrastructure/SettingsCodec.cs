using System.Globalization;
using CampingEmpire.Core;

namespace CampingEmpire.Infrastructure
{
    // Versioned local preferences only. Gameplay saves will use their own schema.
    public static class SettingsCodec
    {
        public static string Encode(GameSettings settings)
        {
            var language = settings.Language == GameLanguage.German ? "de" : "en";
            return "1|" + language + "|" + settings.MasterVolumePercent.ToString(CultureInfo.InvariantCulture);
        }

        public static bool TryDecode(string value, out GameSettings settings)
        {
            settings = GameSettings.Defaults;
            if (string.IsNullOrEmpty(value))
                return false;
            var parts = value.Split('|');
            if (parts.Length != 3 || parts[0] != "1")
                return false;
            if (parts[1] != "de" && parts[1] != "en")
                return false;
            if (!int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var volume)
                || volume < 0 || volume > 100)
                return false;
            settings = new GameSettings(parts[1] == "de" ? GameLanguage.German : GameLanguage.English, volume);
            return true;
        }
    }
}
