using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using CampingEmpire.Core;

namespace CampingEmpire.Editor
{
    public sealed class HeadlessScenarioSettings
    {
        public const int FixtureVersion = 1;
        public const int MaximumMinutes = 30 * 24 * 60;

        public int Pitches { get; }
        public ulong Seed { get; }
        public int Minutes { get; }

        public HeadlessScenarioSettings(int pitches, ulong seed, int minutes)
        {
            if (pitches != 8 && pitches != 150 && pitches != 1000)
                throw new ArgumentOutOfRangeException(nameof(pitches), "Choose 8, 150 or 1000 pitches.");
            if (minutes < 1 || minutes > MaximumMinutes)
                throw new ArgumentOutOfRangeException(nameof(minutes), "Choose between 1 and 43200 minutes.");

            Pitches = pitches;
            Seed = seed;
            Minutes = minutes;
        }
    }

    public sealed class HeadlessScenarioResult
    {
        public HeadlessScenarioSettings Settings { get; }
        public string CatalogHash { get; }
        public string StateHash { get; }
        public WorldSnapshot Snapshot { get; }
        public IReadOnlyList<EntityEntry> Entities { get; }
        public IReadOnlyList<ResourceTransferred> Journal { get; }

        internal HeadlessScenarioResult(HeadlessScenarioSettings settings, string catalogHash, WorldSnapshot snapshot,
            IReadOnlyList<EntityEntry> entities, IReadOnlyList<ResourceTransferred> journal, ulong randomState)
        {
            Settings = settings;
            CatalogHash = catalogHash;
            Snapshot = snapshot;
            Entities = entities;
            Journal = journal;
            StateHash = ComputeHash(randomState);
        }

        private string ComputeHash(ulong randomState)
        {
            using var data = new MemoryStream();
            using var writer = new BinaryWriter(data);
            writer.Write("CampingEmpire.HeadlessScenario");
            writer.Write(HeadlessScenarioSettings.FixtureVersion);
            writer.Write(CatalogHash);
            writer.Write(Settings.Seed);
            writer.Write(Settings.Pitches);
            writer.Write(Snapshot.ScenarioEpoch.Ticks);
            writer.Write(Snapshot.ElapsedMinutes);
            writer.Write(Snapshot.Revision);
            writer.Write(randomState);
            writer.Write(Entities.Count);
            foreach (EntityEntry entity in Entities)
            {
                writer.Write(entity.Id);
                writer.Write(entity.DefinitionId);
            }

            writer.Write(Snapshot.Resources.Count);
            foreach (ResourceStock stock in Snapshot.Resources)
            {
                writer.Write(stock.Id);
                writer.Write(stock.OwnerId);
                writer.Write(stock.ResourceTypeId);
                writer.Write(stock.Units);
                writer.Write(stock.Capacity);
            }

            writer.Write(Journal.Count);
            foreach (ResourceTransferred entry in Journal)
            {
                writer.Write(entry.CommandId);
                writer.Write(entry.ActorId);
                writer.Write(entry.Minute);
                writer.Write(entry.Revision);
                writer.Write(entry.Transfer.SourceId);
                writer.Write(entry.Transfer.TargetId);
                writer.Write(entry.Transfer.Units);
            }

            writer.Flush();
            data.Position = 0;
            using var sha256 = SHA256.Create();
            return BitConverter.ToString(sha256.ComputeHash(data)).Replace("-", string.Empty).ToLowerInvariant();
        }
    }

    public static class HeadlessScenario
    {
        public static HeadlessScenarioResult Run(ContentCatalog catalog, HeadlessScenarioSettings settings, Action checkBudget = null)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));

            const long capacity = 500_000;
            var registry = new EntityRegistry(catalog);
            var random = SimulationRandom.Restore(settings.Seed);
            EntityEntry source = registry.Create("base:water");
            var pitches = new long[settings.Pitches];
            var stock = new List<ResourceStock>(pitches.Length + 1)
            {
                new ResourceStock(source.Id, source.Id, source.Id, capacity, capacity)
            };

            for (int i = 0; i < pitches.Length; i++)
            {
                checkBudget?.Invoke();
                pitches[i] = registry.Create("base:pitch").Id;
                stock.Add(new ResourceStock(pitches[i], source.Id, source.Id, random.NextInt(64), capacity));
            }

            var host = new SimulationHost(new DateTime(2028, 4, 1), stock);
            for (int minute = 1; minute <= settings.Minutes; minute++)
            {
                checkBudget?.Invoke();
                host.AdvanceMinute();
                long target = pitches[random.NextInt(pitches.Length)];
                var transfer = new ResourceTransfer(source.Id, target, 1 + random.NextInt(3));
                var command = new TransferResourcesCommand(minute, source.Id, minute - 1, new[] { transfer });
                CommandError scheduled = host.Schedule(minute, command);
                if (scheduled != CommandError.None)
                    throw new InvalidOperationException($"Headless minute {minute}: scheduling failed with {scheduled}.");

                IReadOnlyList<CommandResult> results = host.ProcessCurrentMinute();
                if (results.Count != 1)
                    throw new InvalidOperationException($"Headless minute {minute}: expected one command result, found {results.Count}.");
                if (results[0].Error != CommandError.None)
                    throw new InvalidOperationException($"Headless minute {minute}: command failed with {results[0].Error}.");
            }

            var result = new HeadlessScenarioResult(settings, catalog.Hash, host.CaptureSnapshot(),
                registry.CaptureEntries(), host.CaptureJournal(), random.State);
            checkBudget?.Invoke();
            return result;
        }
    }
}
