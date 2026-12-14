using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;

namespace CampingEmpire.Core
{
    public sealed class SaveDocument
    {
        public const int CurrentSchemaVersion = 1;
        public const string Magic = "CampingEmpire.Save";
        public const string BaseMod = "base";

        public string CatalogHash { get; }
        public ulong Seed { get; }
        public PersistedSimulation Simulation { get; }
        public long LastIssuedId { get; }
        public IReadOnlyList<PersistedRandomStream> RandomStreams { get; }
        public IReadOnlyList<EntityEntry> Entities { get; }
        public IReadOnlyList<string> Mods { get; }
        public string StateHash { get; }

        public SaveDocument(string catalogHash, ulong seed, PersistedSimulation simulation, long lastIssuedId,
            IReadOnlyList<PersistedRandomStream> randomStreams, IReadOnlyList<EntityEntry> entities, IReadOnlyList<string> mods)
        {
            if (!IsCatalogHash(catalogHash))
                throw new InvalidDataException("Save catalog hash must be 64 lowercase hex characters.");
            if (simulation == null || randomStreams == null || entities == null || mods == null)
                throw new InvalidDataException("Save is missing simulation, random streams, entities or mods.");
            if (lastIssuedId < 0 || entities.Count > SaveLimits.MaximumEntities)
                throw new InvalidDataException("Saved entity identity is outside the supported range.");
            if (mods.Count != 1 || mods[0] != BaseMod)
                throw new InvalidDataException("This save schema accepts only the base mod.");

            CatalogHash = catalogHash;
            Seed = seed;
            Simulation = simulation;
            LastIssuedId = lastIssuedId;
            RandomStreams = CopyStreams(randomStreams);
            Entities = CopyEntities(entities, lastIssuedId);
            Mods = Array.AsReadOnly(new[] { BaseMod });
            StateHash = ComputeHash();
        }

        public static SaveDocument Capture(SimulationHost host, EntityRegistry registry, ulong seed,
            IReadOnlyDictionary<RandomStreamId, SimulationRandom> streams, string catalogHash)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            if (registry == null) throw new ArgumentNullException(nameof(registry));
            if (streams == null) throw new ArgumentNullException(nameof(streams));

            var persisted = new PersistedRandomStream[Enum.GetValues(typeof(RandomStreamId)).Length];
            int index = 0;
            foreach (RandomStreamId id in Enum.GetValues(typeof(RandomStreamId)))
            {
                if (!streams.TryGetValue(id, out SimulationRandom random) || random == null)
                    throw new InvalidDataException("Save is missing a required random stream.");
                persisted[index++] = new PersistedRandomStream(id, random.State);
            }

            if (streams.Count != persisted.Length)
                throw new InvalidDataException("Save contains an unknown random stream.");

            return new SaveDocument(catalogHash, seed, host.CapturePersisted(), registry.LastIssuedId,
                persisted, registry.CaptureEntries(), new[] { BaseMod });
        }

        public static SaveDocument MigrateSchema0(DateTime scenarioEpoch, long elapsedMinutes, ulong seed,
            IReadOnlyList<ResourceStock> resources, string catalogHash)
        {
            var streams = new PersistedRandomStream[Enum.GetValues(typeof(RandomStreamId)).Length];
            int index = 0;
            foreach (RandomStreamId id in Enum.GetValues(typeof(RandomStreamId)))
                streams[index++] = new PersistedRandomStream(id, SimulationRandom.ForSubsystem(seed, id).State);

            var simulation = new PersistedSimulation(scenarioEpoch, elapsedMinutes, 0, 0, resources,
                Array.Empty<PersistedJournalEntry>(), Array.Empty<PersistedCommand>(), Array.Empty<long>());
            return new SaveDocument(catalogHash, seed, simulation, 0, streams, Array.Empty<EntityEntry>(), new[] { BaseMod });
        }

        public SimulationHost RestoreHost() => SimulationHost.Restore(Simulation);

        public EntityRegistry RestoreRegistry(ContentCatalog catalog)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            if (!string.Equals(catalog.Hash, CatalogHash, StringComparison.Ordinal))
                throw new InvalidDataException("The content catalog does not match the save.");

            return new EntityRegistry(catalog, LastIssuedId, Entities);
        }

        public Dictionary<RandomStreamId, SimulationRandom> RestoreRandom()
        {
            var streams = new Dictionary<RandomStreamId, SimulationRandom>();
            foreach (PersistedRandomStream stream in RandomStreams)
                streams.Add(stream.Id, SimulationRandom.Restore(stream.State));
            return streams;
        }

        public static bool IsCatalogHash(string value)
        {
            if (value == null || value.Length != 64)
                return false;
            foreach (char character in value)
            {
                bool digit = character >= '0' && character <= '9';
                bool lower = character >= 'a' && character <= 'f';
                if (!digit && !lower)
                    return false;
            }

            return true;
        }

        private static IReadOnlyList<PersistedRandomStream> CopyStreams(IReadOnlyList<PersistedRandomStream> streams)
        {
            var expected = (RandomStreamId[])Enum.GetValues(typeof(RandomStreamId));
            if (streams.Count != expected.Length)
                throw new InvalidDataException("Save must contain every random stream exactly once.");

            var copy = new PersistedRandomStream[streams.Count];
            for (int i = 0; i < streams.Count; i++)
            {
                if (streams[i].Id != expected[i])
                    throw new InvalidDataException("Random streams must be sorted by their stable IDs.");
                copy[i] = streams[i];
            }

            return Array.AsReadOnly(copy);
        }

        private static IReadOnlyList<EntityEntry> CopyEntities(IReadOnlyList<EntityEntry> entities, long lastIssuedId)
        {
            var copy = new EntityEntry[entities.Count];
            for (int i = 0; i < entities.Count; i++)
            {
                EntityEntry entry = entities[i];
                if (entry.Id <= 0 || entry.Id > lastIssuedId || !ContentDefinition.IsValidId(entry.DefinitionId)
                    || (i > 0 && entry.Id <= entities[i - 1].Id))
                    throw new InvalidDataException("Saved entities must use sorted IDs inside the issued range and known definition syntax.");

                copy[i] = entry;
            }

            return Array.AsReadOnly(copy);
        }

        private string ComputeHash()
        {
            using var data = new MemoryStream();
            using var writer = new BinaryWriter(data);
            writer.Write(Magic);
            writer.Write(CurrentSchemaVersion);
            writer.Write(CatalogHash);
            writer.Write(Seed);
            writer.Write(Simulation.ScenarioEpoch.Ticks);
            writer.Write(Simulation.ElapsedMinutes);
            writer.Write(Simulation.Revision);
            writer.Write(LastIssuedId);
            writer.Write(Simulation.CommandSequence);
            writer.Write(Mods.Count);
            foreach (string mod in Mods)
                writer.Write(mod);
            writer.Write(RandomStreams.Count);
            foreach (PersistedRandomStream stream in RandomStreams)
            {
                writer.Write((int)stream.Id);
                writer.Write(stream.State);
            }

            writer.Write(Simulation.Resources.Count);
            foreach (ResourceStock stock in Simulation.Resources)
            {
                writer.Write(stock.Id);
                writer.Write(stock.OwnerId);
                writer.Write(stock.ResourceTypeId);
                writer.Write(stock.Units);
                writer.Write(stock.Capacity);
            }

            writer.Write(Simulation.Journal.Count);
            foreach (PersistedJournalEntry entry in Simulation.Journal)
            {
                writer.Write(entry.CommandId);
                writer.Write(entry.ActorId);
                writer.Write(entry.Minute);
                writer.Write(entry.Revision);
                writer.Write(entry.Transfer.SourceId);
                writer.Write(entry.Transfer.TargetId);
                writer.Write(entry.Transfer.Units);
            }

            writer.Write(Simulation.PendingCommands.Count);
            foreach (PersistedCommand command in Simulation.PendingCommands)
            {
                writer.Write(command.Minute);
                writer.Write(command.Sequence);
                writer.Write(command.Command.Id);
                writer.Write(command.Command.ActorId);
                writer.Write(command.Command.ExpectedRevision.HasValue);
                if (command.Command.ExpectedRevision.HasValue)
                    writer.Write(command.Command.ExpectedRevision.Value);
                writer.Write(command.Command.Transfers.Count);
                foreach (ResourceTransfer transfer in command.Command.Transfers)
                {
                    writer.Write(transfer.SourceId);
                    writer.Write(transfer.TargetId);
                    writer.Write(transfer.Units);
                }
            }

            writer.Write(Simulation.AcceptedCommandIds.Count);
            foreach (long id in Simulation.AcceptedCommandIds)
                writer.Write(id);
            writer.Write(Entities.Count);
            foreach (EntityEntry entity in Entities)
            {
                writer.Write(entity.Id);
                writer.Write(entity.DefinitionId);
            }

            writer.Flush();
            data.Position = 0;
            using var sha256 = SHA256.Create();
            return BitConverter.ToString(sha256.ComputeHash(data)).Replace("-", string.Empty).ToLowerInvariant();
        }
    }
}
