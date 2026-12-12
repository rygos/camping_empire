using System;
using CampingEmpire.Core;

namespace CampingEmpire.Application
{
    public interface ISettingsRepository
    {
        GameSettings Load();
        void Save(GameSettings settings);
    }

    public sealed class SettingsService
    {
        private readonly ISettingsRepository repository;
        public GameSettings Current { get; private set; }

        public SettingsService(ISettingsRepository repository)
        {
            this.repository = repository ?? throw new ArgumentNullException(nameof(repository));
            Current = repository.Load() ?? GameSettings.Defaults;
        }

        public void Update(GameLanguage language, int volumePercent)
        {
            var next = new GameSettings(language, volumePercent);
            repository.Save(next);
            Current = next;
        }
    }
}
