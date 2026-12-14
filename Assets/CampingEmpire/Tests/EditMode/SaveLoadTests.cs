using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using CampingEmpire.Core;
using CampingEmpire.Infrastructure;
using NUnit.Framework;

namespace CampingEmpire.Tests
{
    public sealed class SaveLoadTests
    {
        private const string Schema0Fixture =
            "{\"header\":{\"magic\":\"CampingEmpire.Save\",\"schemaVersion\":0,\"checksum\":\"c013ea918226101e7d5acdaba4f2c74029fbd1e73ff66c1f7940e3d30ea0557d\"},\"body\":{\"epoch\":\"2028-04-01T00:00:00\",\"elapsedMinutes\":\"16\",\"seed\":\"417\",\"resources\":[{\"id\":\"1\",\"ownerId\":\"1\",\"resourceTypeId\":\"1\",\"units\":\"4\",\"capacity\":\"9\"}]}}";

        private static readonly DateTime Epoch = new DateTime(2028, 4, 1);

        [DllImport("libc", SetLastError = true)]
        private static extern int symlink(string target, string linkpath);

        [Test]
        public void RoundTripPreservesStateHashAndContinuesThePendingCommand()
        {
            ContentCatalog catalog = Catalog();
            BuiltWorld world = BuildWorld(catalog);
            byte[] encoded = SaveJson.Encode(world.Save);
            string root = TempRoot();
            try
            {
                var store = new SaveSlotStore(root);
                store.Save("career", world.Save);
                SaveDocument loaded = store.Load("career", catalog.Hash);

                Assert.That(loaded.StateHash, Is.EqualTo(world.Save.StateHash));
                Assert.That(File.ReadAllBytes(Path.Combine(root, "career", "save.json")), Is.EqualTo(encoded));
                Assert.That(SaveJson.Encode(loaded), Is.EqualTo(encoded));

                SimulationHost restored = loaded.RestoreHost();
                EntityRegistry registry = loaded.RestoreRegistry(catalog);
                Dictionary<RandomStreamId, SimulationRandom> random = loaded.RestoreRandom();
                Assert.That(registry.Create("base:pitch").Id, Is.EqualTo(3));
                Assert.That(restored.Schedule(1, world.Pending), Is.EqualTo(CommandError.DuplicateCommand));
                Assert.That(random[RandomStreamId.Weather].NextInt(5), Is.EqualTo(world.Random[RandomStreamId.Weather].NextInt(5)));
                Continue(world.Host);
                Continue(restored);
                Assert.That(restored.CaptureSnapshot().Revision, Is.EqualTo(world.Host.CaptureSnapshot().Revision));
                Assert.That(restored.CaptureSnapshot().Resources.Select(stock => stock.Units),
                    Is.EqualTo(world.Host.CaptureSnapshot().Resources.Select(stock => stock.Units)));
                Assert.That(restored.CaptureJournal().Count, Is.EqualTo(2));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        [Test]
        public void SlotsAndAutosaveStayIsolated()
        {
            ContentCatalog catalog = Catalog();
            SaveDocument first = BuildWorld(catalog).Save;
            SaveDocument second = BuildWorld(catalog, seed: 900).Save;
            string root = TempRoot();
            try
            {
                var store = new SaveSlotStore(root);
                store.Save("pitch", first);
                byte[] pitch = File.ReadAllBytes(Path.Combine(root, "pitch", "save.json"));
                store.Save("sanitary", second);
                store.SaveAutosave(second);

                Assert.That(File.ReadAllBytes(Path.Combine(root, "pitch", "save.json")), Is.EqualTo(pitch));
                Assert.That(store.Load("pitch", catalog.Hash).StateHash, Is.EqualTo(first.StateHash));
                Assert.That(store.Load("sanitary", catalog.Hash).StateHash, Is.EqualTo(second.StateHash));
                Assert.That(store.Load(SaveSlotStore.AutosaveSlot, catalog.Hash).StateHash, Is.EqualTo(second.StateHash));
                Assert.That(store.Load("pitch", catalog.Hash).Seed, Is.Not.EqualTo(store.Load("sanitary", catalog.Hash).Seed));

                store.Save("pitch", second);
                Assert.That(File.ReadAllBytes(Path.Combine(root, "sanitary", "save.json")), Is.EqualTo(SaveJson.Encode(second)));
                Assert.That(File.ReadAllBytes(Path.Combine(root, SaveSlotStore.AutosaveSlot, "save.json")), Is.EqualTo(SaveJson.Encode(second)));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        [Test]
        public void InterruptedPublicationKeepsThePreviousGeneration()
        {
            ContentCatalog catalog = Catalog();
            SaveDocument first = BuildWorld(catalog).Save;
            SaveDocument second = BuildWorld(catalog, seed: 900).Save;
            string root = TempRoot();
            try
            {
                var store = new SaveSlotStore(root);
                store.Save("career", first);
                byte[] original = File.ReadAllBytes(Path.Combine(root, "career", "save.json"));
                var interrupted = new SaveSlotStore(root, SaveInterruptAfter.TempValidated);
                Assert.Throws<SaveWriteInterruptedException>(() => interrupted.Save("career", second));

                Assert.That(File.ReadAllBytes(Path.Combine(root, "career", "save.json")), Is.EqualTo(original));
                Assert.That(File.Exists(Path.Combine(root, "career", "save.json.bak")), Is.False);
                Assert.That(store.Load("career", catalog.Hash).StateHash, Is.EqualTo(first.StateHash));

                var rotated = new SaveSlotStore(root, SaveInterruptAfter.BackupRotated);
                Assert.Throws<SaveWriteInterruptedException>(() => rotated.Save("career", second));
                Assert.That(File.Exists(Path.Combine(root, "career", "save.json")), Is.False);
                Assert.That(File.ReadAllBytes(Path.Combine(root, "career", "save.json.bak")), Is.EqualTo(original));
                Assert.That(store.Load("career", catalog.Hash).StateHash, Is.EqualTo(first.StateHash));

                store.Save("career", second);
                Assert.That(store.Load("career", catalog.Hash).StateHash, Is.EqualTo(second.StateHash));
                Assert.That(File.ReadAllBytes(Path.Combine(root, "career", "save.json.bak")), Is.EqualTo(original));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        [Test]
        public void FutureSchemaAndCorruptFileDoNotOverwriteAReadableGeneration()
        {
            ContentCatalog catalog = Catalog();
            SaveDocument first = BuildWorld(catalog).Save;
            SaveDocument second = BuildWorld(catalog, seed: 900).Save;
            SaveDocument third = BuildWorld(catalog, seed: 901).Save;
            string root = TempRoot();
            try
            {
                var store = new SaveSlotStore(root);
                store.Save("career", first);
                store.Save("career", second);
                string slot = Path.Combine(root, "career");
                byte[] backup = File.ReadAllBytes(Path.Combine(slot, "save.json.bak"));
                byte[] future = Encoding.UTF8.GetBytes("{\"header\":{\"magic\":\"CampingEmpire.Save\",\"schemaVersion\":3,\"checksum\":\"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\"},\"body\":{}}");
                File.WriteAllBytes(Path.Combine(slot, "save.json"), future);

                SaveDocument recovered = store.Load("career", catalog.Hash);
                Assert.That(recovered.StateHash, Is.EqualTo(first.StateHash));
                Assert.That(File.ReadAllBytes(Path.Combine(slot, "save.json")), Is.EqualTo(future));
                Assert.That(File.ReadAllBytes(Path.Combine(slot, "save.json.bak")), Is.EqualTo(backup));

                store.Save("career", third);
                Assert.That(store.Load("career", catalog.Hash).StateHash, Is.EqualTo(third.StateHash));
                Assert.That(File.ReadAllBytes(Path.Combine(slot, "save.json.bak")), Is.EqualTo(backup));
                Assert.That(File.ReadAllBytes(Path.Combine(slot, "save.json.rejected")), Is.EqualTo(future));

                byte[] current = File.ReadAllBytes(Path.Combine(slot, "save.json"));
                current[current.Length / 2] ^= 0x20;
                File.WriteAllBytes(Path.Combine(slot, "save.json"), current);
                Assert.That(store.Load("career", catalog.Hash).StateHash, Is.EqualTo(first.StateHash));
                Assert.That(File.ReadAllBytes(Path.Combine(slot, "save.json")), Is.EqualTo(current));
                Assert.That(File.ReadAllBytes(Path.Combine(slot, "save.json.bak")), Is.EqualTo(backup));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        [Test]
        public void Schema0FixtureMigratesWithoutRewritingTheFile()
        {
            ContentCatalog catalog = Catalog();
            byte[] fixture = Encoding.UTF8.GetBytes(Schema0Fixture);
            Assert.That(SaveJson.EncodeSchema0(Epoch, 16, 417, new[]
            {
                new ResourceStock(1, 1, 1, 4, 9)
            }), Is.EqualTo(fixture));

            string root = TempRoot();
            try
            {
                string slot = Path.Combine(root, "legacy");
                Directory.CreateDirectory(slot);
                File.WriteAllBytes(Path.Combine(slot, "save.json"), fixture);
                SaveDocument loaded = new SaveSlotStore(root).Load("legacy", catalog.Hash);

                Assert.That(File.ReadAllBytes(Path.Combine(slot, "save.json")), Is.EqualTo(fixture));
                Assert.That(loaded.Seed, Is.EqualTo(417));
                Assert.That(loaded.Simulation.ElapsedMinutes, Is.EqualTo(16));
                Assert.That(loaded.Simulation.Revision, Is.Zero);
                Assert.That(loaded.Simulation.Journal, Is.Empty);
                Assert.That(loaded.Simulation.Resources.Single().Units, Is.EqualTo(4));
                Assert.That(loaded.Mods, Is.EqualTo(new[] { "base" }));
                Assert.That(loaded.RandomStreams.Select(stream => stream.State), Is.EqualTo(new[]
                {
                    3989350255173011575UL,
                    1559612183903967604UL,
                    6927598033308149761UL,
                    12944860006970812815UL,
                    9320023071812288005UL
                }));
                Assert.That(loaded.RestoreHost().CaptureSnapshot().ElapsedMinutes, Is.EqualTo(16));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        [Test]
        public void EscapingSlotNamesAreRejected()
        {
            ContentCatalog catalog = Catalog();
            SaveDocument save = BuildWorld(catalog).Save;
            string root = TempRoot();
            string outside = TempRoot();
            try
            {
                File.WriteAllText(Path.Combine(outside, "marker.txt"), "keep");
                Assert.Throws<InvalidDataException>(() => new SaveSlotStore(root).Save("../escape", save));
                Assert.That(File.ReadAllText(Path.Combine(outside, "marker.txt")), Is.EqualTo("keep"));
                Assert.That(Directory.GetFiles(outside), Has.Length.EqualTo(1));
                Assert.That(Directory.GetFileSystemEntries(root), Is.Empty);
            }
            finally
            {
                Directory.Delete(root, true);
                Directory.Delete(outside, true);
            }
        }

        [Test]
        [Platform("Linux")]
        public void SymlinkSlotCannotPublishOutsideTheRoot()
        {
            ContentCatalog catalog = Catalog();
            SaveDocument save = BuildWorld(catalog).Save;
            string root = TempRoot();
            string outside = TempRoot();
            try
            {
                File.WriteAllText(Path.Combine(outside, "marker.txt"), "keep");
                string link = Path.Combine(root, "linked");
                Assert.That(symlink(outside, link), Is.Zero, "symlink failed");
                Assert.Throws<IOException>(() => new SaveSlotStore(root).Save("linked", save));
                Assert.That(File.ReadAllText(Path.Combine(outside, "marker.txt")), Is.EqualTo("keep"));
                Assert.That(File.Exists(Path.Combine(outside, "save.json")), Is.False);
            }
            finally
            {
                Directory.Delete(root, true);
                Directory.Delete(outside, true);
            }
        }

        [Test]
        public void CatalogMismatchRejectsTheNewestGenerationWithoutUsingTheBackup()
        {
            ContentCatalog catalog = Catalog();
            ContentCatalog other = new ContentCatalog(1, new[] { new ContentDefinition("base:tap", 1, Array.Empty<string>()) });
            SaveDocument save = BuildWorld(catalog).Save;
            string root = TempRoot();
            try
            {
                var store = new SaveSlotStore(root);
                store.Save("career", save);
                store.Save("career", save);
                byte[] backup = File.ReadAllBytes(Path.Combine(root, "career", "save.json.bak"));
                byte[] current = File.ReadAllBytes(Path.Combine(root, "career", "save.json"));

                Assert.That(Assert.Throws<InvalidDataException>(() => store.Load("career", other.Hash)).Message, Does.Contain("catalog"));
                Assert.That(File.ReadAllBytes(Path.Combine(root, "career", "save.json")), Is.EqualTo(current));
                Assert.That(File.ReadAllBytes(Path.Combine(root, "career", "save.json.bak")), Is.EqualTo(backup));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        [Test]
        public void InconsistentRevisionAndExtraFieldAreRejected()
        {
            var resources = new[] { new ResourceStock(1, 1, 1, 1, 2) };
            Assert.That(Assert.Throws<InvalidDataException>(() => new PersistedSimulation(Epoch, 0, 1, 0, resources,
                Array.Empty<PersistedJournalEntry>(), Array.Empty<PersistedCommand>(), Array.Empty<long>())).Message,
                Does.Contain("revision"));

            byte[] extra = Encoding.UTF8.GetBytes("{\"header\":{\"magic\":\"CampingEmpire.Save\",\"schemaVersion\":1,\"checksum\":\"0000000000000000000000000000000000000000000000000000000000000000\"},\"body\":{\"extra\":\"no\"}}");
            Assert.That(Assert.Throws<InvalidDataException>(() => SaveJson.Decode(extra, new string('a', 64))).Message,
                Does.Contain("field"));
        }

        [Test]
        public void ThousandEntryRoundTripKeepsTheJournal()
        {
            const int count = 1000;
            ContentCatalog catalog = Catalog();
            var host = new SimulationHost(Epoch, new[]
            {
                new ResourceStock(1, 7, 1, 10, 20),
                new ResourceStock(2, 7, 1, 0, 20)
            });
            var forward = new[] { new ResourceTransfer(1, 2, 1) };
            var backward = new[] { new ResourceTransfer(2, 1, 1) };
            for (int id = 1; id <= count; id++)
                host.Schedule(0, new TransferResourcesCommand(id, 7, id - 1, id % 2 == 1 ? forward : backward));
            Assert.That(host.ProcessCurrentMinute().All(result => result.Error == CommandError.None), Is.True);

            var registry = new EntityRegistry(catalog);
            SaveDocument save = SaveDocument.Capture(host, registry, 417, Streams(417), catalog.Hash);
            var timer = Stopwatch.StartNew();
            byte[] encoded = SaveJson.Encode(save);
            SaveDocument loaded = SaveJson.Decode(encoded, catalog.Hash);
            timer.Stop();

            Assert.That(loaded.StateHash, Is.EqualTo(save.StateHash));
            Assert.That(loaded.RestoreHost().CaptureJournal().Count, Is.EqualTo(count));
            TestContext.WriteLine(FormattableString.Invariant($"P01-05: {count} journal entries saved and loaded in {timer.Elapsed.TotalMilliseconds:F3} ms, {encoded.Length} bytes"));
        }

        private static void Continue(SimulationHost host)
        {
            host.AdvanceMinute();
            Assert.That(host.ProcessCurrentMinute(), Is.Empty);
            host.AdvanceMinute();
            Assert.That(host.ProcessCurrentMinute().Single().Error, Is.EqualTo(CommandError.None));
        }

        private static BuiltWorld BuildWorld(ContentCatalog catalog, ulong seed = 417)
        {
            var registry = new EntityRegistry(catalog);
            EntityEntry source = registry.Create("base:water");
            EntityEntry pitch = registry.Create("base:pitch");
            Dictionary<RandomStreamId, SimulationRandom> random = Streams(seed);
            var host = new SimulationHost(Epoch, new[]
            {
                new ResourceStock(source.Id, source.Id, source.Id, 20, 50),
                new ResourceStock(pitch.Id, source.Id, source.Id, 0, 50)
            });
            host.AdvanceMinute();
            var applied = new TransferResourcesCommand(1, source.Id, 0, new[] { new ResourceTransfer(source.Id, pitch.Id, 4) });
            Assert.That(host.Schedule(1, applied), Is.EqualTo(CommandError.None));
            Assert.That(host.ProcessCurrentMinute().Single().Error, Is.EqualTo(CommandError.None));
            var pending = new TransferResourcesCommand(2, source.Id, 1, new[] { new ResourceTransfer(source.Id, pitch.Id, 1) });
            Assert.That(host.Schedule(3, pending), Is.EqualTo(CommandError.None));
            random[RandomStreamId.Weather].NextInt(5);
            random[RandomStreamId.GuestDemand].NextUInt64();
            return new BuiltWorld(host, random, pending, SaveDocument.Capture(host, registry, seed, random, catalog.Hash));
        }

        private static Dictionary<RandomStreamId, SimulationRandom> Streams(ulong seed)
        {
            var streams = new Dictionary<RandomStreamId, SimulationRandom>();
            foreach (RandomStreamId id in Enum.GetValues(typeof(RandomStreamId)))
                streams.Add(id, SimulationRandom.ForSubsystem(seed, id));
            return streams;
        }

        private static ContentCatalog Catalog() => new ContentCatalog(1, new[]
        {
            new ContentDefinition("base:water", 1, Array.Empty<string>()),
            new ContentDefinition("base:pitch", 1, Array.Empty<string>())
        });

        private static string TempRoot()
        {
            string path = Path.Combine(Path.GetTempPath(), "camping-empire-save-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }

        private sealed class BuiltWorld
        {
            public SimulationHost Host { get; }
            public Dictionary<RandomStreamId, SimulationRandom> Random { get; }
            public TransferResourcesCommand Pending { get; }
            public SaveDocument Save { get; }

            public BuiltWorld(SimulationHost host, Dictionary<RandomStreamId, SimulationRandom> random, TransferResourcesCommand pending, SaveDocument save)
            {
                Host = host;
                Random = random;
                Pending = pending;
                Save = save;
            }
        }
    }
}
