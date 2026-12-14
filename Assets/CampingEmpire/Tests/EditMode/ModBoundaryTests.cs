using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using CampingEmpire.Core;
using CampingEmpire.Infrastructure;
using NUnit.Framework;

namespace CampingEmpire.Tests
{
    public sealed class ModBoundaryTests
    {
        private static readonly DateTime Epoch = new DateTime(2028, 4, 1);

        [DllImport("libc", SetLastError = true)]
        private static extern int symlink(string target, string linkpath);

        [DllImport("libc", SetLastError = true)]
        private static extern int unlink(string pathname);

        [Test]
        public void ExampleDefinitionIsCreatedThroughTheRegistryAndSaveDocumentsTheModList()
        {
            string mods = TempRoot();
            string saves = TempRoot();
            try
            {
                WriteBase(mods);
                WriteSample(mods);
                ResolvedMods resolved = ModResolver.Resolve(ModDirectoryLoader.LoadEnabled(mods, new[] { "sample", "base" }));
                Assert.That(resolved.LoadOrder.Select(package => package.Manifest.Id), Is.EqualTo(new[] { "base", "sample" }));
                Assert.That(resolved.Identities.Select(identity => identity.Id), Is.EqualTo(new[] { "base", "sample" }));
                Assert.That(resolved.Catalog.TryGetDefinition("sample:lantern", out _), Is.True);

                var registry = new EntityRegistry(resolved.Catalog);
                EntityEntry lantern = registry.Create("sample:lantern");
                Assert.That(lantern.Id, Is.EqualTo(1));

                var host = new SimulationHost(Epoch, Array.Empty<ResourceStock>());
                SaveDocument save = SaveDocument.Capture(host, registry, 417, Streams(417), resolved.Catalog.Hash, resolved.Identities);
                Assert.That(save.Schema, Is.EqualTo(2));
                Assert.That(save.DocumentedMods, Is.EqualTo(resolved.Identities));

                var store = new SaveSlotStore(saves);
                store.Save("career", save);
                string slot = Path.Combine(saves, "career", "save.json");
                byte[] published = File.ReadAllBytes(slot);
                string text = Encoding.UTF8.GetString(published);
                Assert.That(text, Does.Contain("\"schemaVersion\":2"));
                Assert.That(text, Does.Contain("{\"id\":\"base\",\"version\":\"1\"}"));
                Assert.That(text, Does.Contain("{\"id\":\"sample\",\"version\":\"1\"}"));

                ResolvedMods disabled = ModResolver.Resolve(ModDirectoryLoader.LoadEnabled(mods, new[] { "base" }));
                InvalidDataException blocked = Assert.Throws<InvalidDataException>(() => store.Load("career", resolved.Catalog.Hash, disabled.Identities));
                Assert.That(blocked.Message, Does.Contain("mod list"));
                Assert.That(File.ReadAllBytes(slot), Is.EqualTo(published));
                Assert.That(File.ReadAllText(Path.Combine(mods, "sample", "content.json")), Does.Contain("sample:lantern"));

                SaveDocument loaded = store.Load("career", resolved.Catalog.Hash, resolved.Identities);
                Assert.That(loaded.StateHash, Is.EqualTo(save.StateHash));
                Assert.That(loaded.DocumentedMods, Is.EqualTo(save.DocumentedMods));
                Assert.That(SaveJson.Encode(loaded), Is.EqualTo(published));
                EntityRegistry restored = loaded.RestoreRegistry(resolved.Catalog);
                Assert.That(restored.TryGet(1, out EntityEntry entry), Is.True);
                Assert.That(entry.DefinitionId, Is.EqualTo("sample:lantern"));
            }
            finally
            {
                Directory.Delete(mods, true);
                Directory.Delete(saves, true);
            }
        }

        [Test]
        public void DuplicateModIdIsAVisibleConflict()
        {
            InvalidDataException error = Assert.Throws<InvalidDataException>(() => ModResolver.Resolve(new[] { Base(), Base() }));
            Assert.That(error.Message, Does.Contain("conflicts").And.Contain("base"));
        }

        [Test]
        public void MissingDependencyIsRejected()
        {
            var sample = new ModPackage(
                new ModManifest("sample", 1, new[] { new ModDependency("base", 1), new ModDependency("lighting", 1) }),
                new[] { new ContentDefinition("sample:lantern", 1, new[] { "base:pitch" }) });

            InvalidDataException error = Assert.Throws<InvalidDataException>(() => ModResolver.Resolve(new[] { Base(), sample }));
            Assert.That(error.Message, Does.Contain("missing mod 'lighting'"));
        }

        [Test]
        public void DependencyVersionTooLowIsRejected()
        {
            InvalidDataException error = Assert.Throws<InvalidDataException>(() => ModResolver.Resolve(new[] { Base(version: 1), Sample(baseMinimum: 2) }));
            Assert.That(error.Message, Does.Contain("version 2 or newer").And.Contain("version 1 is enabled"));
        }

        [Test]
        public void DependencyCycleAndMissingFoundationAreRejected()
        {
            var left = new ModPackage(
                new ModManifest("left", 1, new[] { new ModDependency("base", 1), new ModDependency("right", 1) }),
                Array.Empty<ContentDefinition>());
            var right = new ModPackage(
                new ModManifest("right", 1, new[] { new ModDependency("base", 1), new ModDependency("left", 1) }),
                Array.Empty<ContentDefinition>());
            Assert.That(Assert.Throws<InvalidDataException>(() => ModResolver.Resolve(new[] { Base(), left, right })).Message,
                Does.Contain("cycle"));

            var orphan = new ModPackage(new ModManifest("orphan", 1, Array.Empty<ModDependency>()), Array.Empty<ContentDefinition>());
            Assert.That(Assert.Throws<InvalidDataException>(() => ModResolver.Resolve(new[] { Base(), orphan })).Message,
                Does.Contain("must depend on 'base'"));
        }

        [Test]
        public void UndeclaredReferenceIsRejectedAndTransitiveDependenciesResolve()
        {
            var other = new ModPackage(
                new ModManifest("other", 1, new[] { new ModDependency("base", 1) }),
                new[] { new ContentDefinition("other:thing", 1, Array.Empty<string>()) });
            var coupled = new ModPackage(
                new ModManifest("sample", 1, new[] { new ModDependency("base", 1) }),
                new[] { new ContentDefinition("sample:lantern", 1, new[] { "other:thing" }) });
            Assert.That(Assert.Throws<InvalidDataException>(() => ModResolver.Resolve(new[] { Base(), other, coupled })).Message,
                Does.Contain("without declaring"));

            var addon = new ModPackage(
                new ModManifest("addon", 1, new[] { new ModDependency("sample", 1) }),
                new[] { new ContentDefinition("addon:pole", 1, new[] { "base:pitch", "sample:lantern" }) });
            ResolvedMods resolved = ModResolver.Resolve(new[] { addon, Sample(), Base() });
            Assert.That(resolved.LoadOrder.Select(package => package.Manifest.Id), Is.EqualTo(new[] { "base", "sample", "addon" }));
            Assert.That(resolved.Identities.Select(identity => identity.Id), Is.EqualTo(new[] { "addon", "base", "sample" }));
            Assert.That(new EntityRegistry(resolved.Catalog).Create("addon:pole").Id, Is.EqualTo(1));
        }

        [Test]
        public void ModCannotDefineAnotherNamespace()
        {
            Assert.That(Assert.Throws<InvalidDataException>(() => new ModPackage(
                new ModManifest("sample", 1, new[] { new ModDependency("base", 1) }),
                new[] { new ContentDefinition("base:extra", 1, Array.Empty<string>()) })).Message,
                Does.Contain("cannot define 'base:extra'"));
        }

        [Test]
        public void EscapingModNamesAndForeignPayloadsAreRejected()
        {
            string root = TempRoot();
            string outside = TempRoot();
            try
            {
                File.WriteAllText(Path.Combine(outside, "marker.txt"), "keep");
                Assert.That(Assert.Throws<InvalidDataException>(() => ModDirectoryLoader.LoadEnabled(root, new[] { "../escape" })).Message,
                    Does.Contain("escapes"));
                Assert.That(File.ReadAllText(Path.Combine(outside, "marker.txt")), Is.EqualTo("keep"));
                Assert.That(Directory.GetFileSystemEntries(root), Is.Empty);

                WriteBase(root);
                WriteSample(root);
                string sample = Path.Combine(root, "sample");
                File.WriteAllBytes(Path.Combine(sample, "plugin.dll"), new byte[] { 0x4D, 0x5A });
                File.WriteAllBytes(Path.Combine(sample, "pack.zip"), new byte[] { 0x50, 0x4B, 0x03, 0x04 });
                Assert.That(Assert.Throws<InvalidDataException>(() => ModDirectoryLoader.LoadEnabled(root, new[] { "base", "sample" })).Message,
                    Does.Contain("Foreign code"));
                Assert.That(File.ReadAllBytes(Path.Combine(sample, "plugin.dll")), Is.EqualTo(new byte[] { 0x4D, 0x5A }));
                Assert.That(File.Exists(Path.Combine(sample, "pack.zip")), Is.True);

                ResolvedMods foundation = ModResolver.Resolve(ModDirectoryLoader.LoadEnabled(root, new[] { "base" }));
                Assert.That(foundation.Catalog.TryGetDefinition("base:pitch", out _), Is.True);
                Assert.That(foundation.Catalog.TryGetDefinition("sample:lantern", out _), Is.False);
            }
            finally
            {
                Directory.Delete(root, true);
                Directory.Delete(outside, true);
            }
        }

        [Test]
        [Platform("Linux")]
        public void SymlinkModCannotLeaveTheRoot()
        {
            string root = TempRoot();
            string outside = TempRoot();
            try
            {
                WriteSample(outside);
                File.WriteAllText(Path.Combine(outside, "sample", "marker.txt"), "keep");
                string link = Path.Combine(root, "sample");
                Assert.That(symlink(Path.Combine(outside, "sample"), link), Is.Zero, "symlink failed");

                Assert.Throws<IOException>(() => ModDirectoryLoader.LoadEnabled(root, new[] { "sample" }));
                Assert.That(File.ReadAllText(Path.Combine(outside, "sample", "marker.txt")), Is.EqualTo("keep"));
                Assert.That(File.Exists(Path.Combine(outside, "sample", "content.json")), Is.True);
                Assert.That(unlink(link), Is.Zero, "unlink failed");

                WriteSample(root);
                string content = Path.Combine(root, "sample", "content.json");
                string stolen = Path.Combine(outside, "stolen.json");
                File.WriteAllText(stolen, "{\"schemaVersion\":1,\"definitions\":[{\"id\":\"sample:stolen\",\"version\":1,\"references\":[]}]}");
                File.Delete(content);
                Assert.That(symlink(stolen, content), Is.Zero, "content symlink failed");
                Assert.Throws<IOException>(() => ModDirectoryLoader.LoadEnabled(root, new[] { "sample" }));
                Assert.That(File.ReadAllText(stolen), Does.Contain("sample:stolen"));
            }
            finally
            {
                unlink(Path.Combine(root, "sample"));
                Directory.Delete(root, true);
                Directory.Delete(outside, true);
            }
        }

        [Test]
        public void Schema1SaveStillLoadsForTheBaseModOnly()
        {
            ContentCatalog catalog = BaseCatalog();
            var registry = new EntityRegistry(catalog);
            var host = new SimulationHost(Epoch, Array.Empty<ResourceStock>());
            SaveDocument save = SaveDocument.Capture(host, registry, 417, Streams(417), catalog.Hash);
            string root = TempRoot();
            try
            {
                var store = new SaveSlotStore(root);
                store.Save("career", save);
                byte[] published = File.ReadAllBytes(Path.Combine(root, "career", "save.json"));
                Assert.That(Encoding.UTF8.GetString(published), Does.Contain("\"mods\":[\"base\"]"));

                SaveDocument loaded = store.Load("career", catalog.Hash, new[] { new ModIdentity("base", 3) });
                Assert.That(loaded.Schema, Is.EqualTo(1));
                Assert.That(loaded.StateHash, Is.EqualTo(save.StateHash));
                Assert.That(File.ReadAllBytes(Path.Combine(root, "career", "save.json")), Is.EqualTo(published));

                var extra = new[] { new ModIdentity("base", 1), new ModIdentity("sample", 1) };
                Assert.That(Assert.Throws<InvalidDataException>(() => store.Load("career", catalog.Hash, extra)).Message,
                    Does.Contain("only the base mod"));
                Assert.That(File.ReadAllBytes(Path.Combine(root, "career", "save.json")), Is.EqualTo(published));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        [Test]
        public void ModMismatchDoesNotReplaceTheNewestGenerationWithTheBackup()
        {
            ContentCatalog catalog = BaseCatalog();
            var host = new SimulationHost(Epoch, Array.Empty<ResourceStock>());
            SaveDocument schema1 = SaveDocument.Capture(host, new EntityRegistry(catalog), 417, Streams(417), catalog.Hash);
            ResolvedMods resolved = ModResolver.Resolve(new[] { Base(), Sample() });
            SaveDocument schema2 = SaveDocument.Capture(host, new EntityRegistry(resolved.Catalog), 417, Streams(418), resolved.Catalog.Hash, resolved.Identities);
            string root = TempRoot();
            try
            {
                var store = new SaveSlotStore(root);
                store.Save("career", schema1);
                store.Save("career", schema2);
                byte[] backup = File.ReadAllBytes(Path.Combine(root, "career", "save.json.bak"));
                byte[] current = File.ReadAllBytes(Path.Combine(root, "career", "save.json"));
                Assert.That(SaveJson.IsPublishable(current), Is.True);

                Assert.That(Assert.Throws<InvalidDataException>(() => store.Load("career", resolved.Catalog.Hash)).Message,
                    Does.Contain("did not supply"));
                Assert.That(File.ReadAllBytes(Path.Combine(root, "career", "save.json")), Is.EqualTo(current));
                Assert.That(File.ReadAllBytes(Path.Combine(root, "career", "save.json.bak")), Is.EqualTo(backup));
                Assert.That(Encoding.UTF8.GetString(backup), Does.Contain("\"mods\":[\"base\"]"));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        [Test]
        public void Schema3IsStillAFutureSave()
        {
            byte[] future = Encoding.UTF8.GetBytes("{\"header\":{\"magic\":\"CampingEmpire.Save\",\"schemaVersion\":3,\"checksum\":\"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\"},\"body\":{}}");
            Assert.That(Assert.Throws<InvalidDataException>(() => SaveJson.Decode(future, new string('a', 64))).Message, Does.Contain("future"));
            Assert.That(SaveJson.IsPublishable(future), Is.False);
        }

        [Test]
        public void ManifestRejectsForeignFieldsCodeAndBrokenDependencies()
        {
            ModManifest unsorted = ModJson.DecodeManifest(Encoding.UTF8.GetBytes(
                "{\"schemaVersion\":1,\"id\":\"sample\",\"version\":1,\"dependencies\":[{\"id\":\"camp\",\"version\":1},{\"id\":\"base\",\"version\":1}]}"));
            Assert.That(unsorted.Dependencies.Select(dependency => dependency.Id), Is.EqualTo(new[] { "base", "camp" }));

            Assert.That(Assert.Throws<InvalidDataException>(() => ModJson.DecodeManifest(Bytes(
                "{\"schemaVersion\":1,\"id\":\"base\",\"version\":1,\"dependencies\":[],\"assembly\":\"plugin.dll\"}"))).Message,
                Does.Contain("field"));
            Assert.That(Assert.Throws<InvalidDataException>(() => ModJson.DecodeManifest(Bytes(
                "{\"schemaVersion\":1,\"id\":\"base\",\"version\":1,\"dependencies\":[],\"url\":\"https://example.invalid\"}"))).Message,
                Does.Contain("field"));
            Assert.That(Assert.Throws<InvalidDataException>(() => ModJson.DecodeManifest(Bytes(
                "{\"schemaVersion\":1,\"id\":\"sample\",\"version\":1,\"dependencies\":[{\"id\":\"sample\",\"version\":1}]}"))).Message,
                Does.Contain("itself"));
            Assert.That(Assert.Throws<InvalidDataException>(() => ModJson.DecodeManifest(Bytes(
                "{\"schemaVersion\":2,\"id\":\"base\",\"version\":1,\"dependencies\":[]}"))).Message,
                Does.Contain("schema version 2"));
            Assert.That(Assert.Throws<InvalidDataException>(() => ModJson.DecodeManifest(Bytes(
                "{\"schemaVersion\":1,\"id\":\"base\",\"version\":1.5,\"dependencies\":[]}"))).Message,
                Does.Contain("integer"));
            Assert.That(Assert.Throws<InvalidDataException>(() => ModJson.DecodeManifest(Bytes(
                "{\"schemaVersion\":1,\"id\":\"sample\",\"version\":1,\"dependencies\":[{\"id\":\"camp\",\"version\":1},{\"id\":\"camp\",\"version\":2}]}"))).Message,
                Does.Contain("unique"));
            Assert.That(Assert.Throws<InvalidDataException>(() => ModJson.DecodeManifest(new byte[ModJson.MaximumManifestBytes + 1])).Message,
                Does.Contain("size"));

            string nested = "{\"schemaVersion\":1,\"id\":\"base\",\"version\":1,\"dependencies\":";
            for (int i = 0; i < 12; i++) nested += "[";
            for (int i = 0; i < 12; i++) nested += "]";
            nested += "}";
            Assert.That(Assert.Throws<InvalidDataException>(() => ModJson.DecodeManifest(Bytes(nested))).Message, Does.Contain("Malformed"));
        }

        private static ModPackage Base(int version = 1) => new ModPackage(
            new ModManifest("base", version, Array.Empty<ModDependency>()),
            new[]
            {
                new ContentDefinition("base:water", 1, Array.Empty<string>()),
                new ContentDefinition("base:tap", 1, new[] { "base:water", "base:pitch" }),
                new ContentDefinition("base:pitch", 1, Array.Empty<string>())
            });

        private static ModPackage Sample(int version = 1, int baseMinimum = 1) => new ModPackage(
            new ModManifest("sample", version, new[] { new ModDependency("base", baseMinimum) }),
            new[] { new ContentDefinition("sample:lantern", 1, new[] { "base:pitch" }) });

        private static ContentCatalog BaseCatalog() => new ContentCatalog(1, Base().Definitions);

        private static void WriteBase(string root) => WriteMod(root, "base", 1, "",
            "{\"id\":\"base:water\",\"version\":1,\"references\":[]},"
            + "{\"id\":\"base:tap\",\"version\":1,\"references\":[\"base:water\",\"base:pitch\"]},"
            + "{\"id\":\"base:pitch\",\"version\":1,\"references\":[]}");

        private static void WriteSample(string root) => WriteMod(root, "sample", 1, "{\"id\":\"base\",\"version\":1}",
            "{\"id\":\"sample:lantern\",\"version\":1,\"references\":[\"base:pitch\"]}");

        private static void WriteMod(string root, string id, int version, string dependencies, string definitions)
        {
            string directory = Path.Combine(root, id);
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, "manifest.json"),
                "{\"schemaVersion\":1,\"id\":\"" + id + "\",\"version\":" + version.ToString() + ",\"dependencies\":[" + dependencies + "]}");
            File.WriteAllText(Path.Combine(directory, "content.json"),
                "{\"schemaVersion\":1,\"definitions\":[" + definitions + "]}");
        }

        private static Dictionary<RandomStreamId, SimulationRandom> Streams(ulong seed)
        {
            var streams = new Dictionary<RandomStreamId, SimulationRandom>();
            foreach (RandomStreamId id in Enum.GetValues(typeof(RandomStreamId)))
                streams.Add(id, SimulationRandom.ForSubsystem(seed, id));
            return streams;
        }

        private static byte[] Bytes(string json) => Encoding.UTF8.GetBytes(json);

        private static string TempRoot()
        {
            string path = Path.Combine(Path.GetTempPath(), "camping-empire-mod-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }
    }
}
