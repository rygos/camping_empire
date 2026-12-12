using CampingEmpire.Application;
using CampingEmpire.Core;
using CampingEmpire.Infrastructure;
using UnityEngine;

namespace CampingEmpire.UnityAdapters
{
    public sealed class PlayerPreferencesRepository : ISettingsRepository
    {
        public const string Key = "CampingEmpire.Settings.v1";

        public GameSettings Load()
        {
            SettingsCodec.TryDecode(PlayerPrefs.GetString(Key, ""), out var settings);
            return settings;
        }

        public void Save(GameSettings settings)
        {
            PlayerPrefs.SetString(Key, SettingsCodec.Encode(settings));
            PlayerPrefs.Save();
        }
    }
}
