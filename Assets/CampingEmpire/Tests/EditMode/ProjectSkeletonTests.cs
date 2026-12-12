using System;
using System.Linq;
using CampingEmpire.Application;
using CampingEmpire.Core;
using CampingEmpire.Infrastructure;
using NUnit.Framework;
using UnityEditor;
using SettingsService = CampingEmpire.Application.SettingsService;

namespace CampingEmpire.Tests
{
    public sealed class ProjectSkeletonTests
    {
        [Test]
        public void PureAssembliesHaveNoEngineReferences()
        {
            foreach (var assembly in new[] { typeof(GameSettings).Assembly, typeof(SettingsService).Assembly, typeof(SettingsCodec).Assembly })
            {
                Assert.That(assembly.GetReferencedAssemblies().Any(r =>
                    r.Name.StartsWith("UnityEngine", StringComparison.Ordinal)
                    || r.Name.StartsWith("UnityEditor", StringComparison.Ordinal)), Is.False, assembly.FullName);
            }
        }

        [TestCase(-1)]
        [TestCase(101)]
        public void SettingsRejectInvalidVolume(int value)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new GameSettings(GameLanguage.German, value));
        }

        [Test]
        public void SettingsRejectUnknownLanguage()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new GameSettings((GameLanguage)99, 50));
        }

        [TestCase(GameLanguage.German, 0)]
        [TestCase(GameLanguage.English, 100)]
        [TestCase(GameLanguage.English, 47)]
        public void SettingsRoundTrip(GameLanguage language, int volume)
        {
            var text = SettingsCodec.Encode(new GameSettings(language, volume));
            Assert.That(SettingsCodec.TryDecode(text, out var settings), Is.True);
            Assert.That(settings.Language, Is.EqualTo(language));
            Assert.That(settings.MasterVolumePercent, Is.EqualTo(volume));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("2|de|80")]
        [TestCase("1|xx|80")]
        [TestCase("1|en|101")]
        [TestCase("1|en|-1")]
        [TestCase("1|de|not-a-number")]
        public void InvalidPreferencesFallBack(string text)
        {
            Assert.That(SettingsCodec.TryDecode(text, out var settings), Is.False);
            Assert.That(settings.Language, Is.EqualTo(GameSettings.Defaults.Language));
            Assert.That(settings.MasterVolumePercent, Is.EqualTo(GameSettings.Defaults.MasterVolumePercent));
        }

        [Test]
        public void UpdatePersistsValidatedSettings()
        {
            var repository = new MemorySettingsRepository();
            var service = new SettingsService(repository);
            service.Update(GameLanguage.English, 35);
            Assert.That(repository.Stored, Is.SameAs(service.Current));
            Assert.That(service.Current.MasterVolumePercent, Is.EqualTo(35));
            Assert.That(service.Current.Language, Is.EqualTo(GameLanguage.English));
        }

        [Test]
        public void FailedSaveDoesNotChangeCurrentSettings()
        {
            var repository = new MemorySettingsRepository { RejectWrites = true };
            var service = new SettingsService(repository);
            var prior = service.Current;
            Assert.Throws<InvalidOperationException>(() => service.Update(GameLanguage.English, 20));
            Assert.That(service.Current, Is.SameAs(prior));
            Assert.That(repository.Stored, Is.Null);
        }

        [Test]
        public void BuildScenesExistAndHaveStableOrder()
        {
            string[] names = { SceneCatalog.Bootstrap, SceneCatalog.MainMenu, SceneCatalog.World };
            var paths = names.Select(SceneCatalog.PathFor).ToArray();
            Assert.That(EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path), Is.EqualTo(paths));
            foreach (string path in paths)
                Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(path), Is.Not.Null, path);
        }

        [Test]
        public void NativeBuildProfilesExist()
        {
            foreach (string target in new[] { "StandaloneLinux64", "StandaloneWindows64" })
            {
                string path = "Assets/Settings/Build Profiles/" + target + ".asset";
                var profile = AssetDatabase.LoadAssetAtPath<UnityEditor.Build.Profile.BuildProfile>(path);
                Assert.That(profile, Is.Not.Null, path);
                Assert.That(profile.name, Is.EqualTo(target));
            }
        }

        private sealed class MemorySettingsRepository : ISettingsRepository
        {
            public GameSettings Stored;
            public bool RejectWrites;
            public GameSettings Load() => Stored;

            public void Save(GameSettings settings)
            {
                if (RejectWrites)
                    throw new InvalidOperationException("Fixture write failure.");
                Stored = settings;
            }
        }
    }
}
