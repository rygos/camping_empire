using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;

namespace CampingEmpire.Core
{
    public sealed class SaveDocument
    {
        public const int CurrentSchemaVersion = 2;
        public const string Magic = "CampingEmpire.Save";
        public const string BaseMod = "base";

        public int Schema { get; }
        public string CatalogHash { get; }
        public ulong Seed { get; }
        public PersistedSimulation Simulation { get; }
        public long LastIssuedId { get; }
        public IReadOnlyList<PersistedRandomStream> RandomStreams { get; }
        public IReadOnlyList<EntityEntry> Entities { get; }
        public IReadOnlyList<string> Mods { get; }
        public IReadOnlyList<ModIdentity> DocumentedMods { get; }
        public string StateHash { get; }

        public SaveDocument(string catalogHash, ulong seed, PersistedSimulation simulation, long lastIssuedId,
            IReadOnlyList<PersistedRandomStream> randomStreams, IReadOnlyList<EntityEntry> entities, IReadOnlyList<string> mods)
            : this(1, catalogHash, seed, simulation, lastIssuedId, randomStreams, entities, Foundation(mods))
        {
        }

        public SaveDocument(string catalogHash, ulong seed, PersistedSimulation simulation, long lastIssuedId,
            IReadOnlyList<PersistedRandomStream> randomStreams, IReadOnlyList<EntityEntry> entities, IReadOnlyList<ModIdentity> mods)
            : this(2, catalogHash, seed, simulation, lastIssuedId, randomStreams, entities, Versioned(mods))
        {
        }

        private SaveDocument(int schema, string catalogHash, ulong seed, PersistedSimulation simulation, long lastIssuedId,
            IReadOnlyList<PersistedRandomStream> randomStreams, IReadOnlyList<EntityEntry> entities,
            (IReadOnlyList<string> Ids, IReadOnlyList<ModIdentity> Identities) mods)
        {
            if (!IsCatalogHash(catalogHash))
                throw new InvalidDataException("Save catalog hash must be 64 lowercase hex characters.");
            if (simulation == null || randomStreams == null || entities == null)
                throw new InvalidDataException("Save is missing simulation, random streams, entities or mods.");
            if (lastIssuedId < 0 || entities.Count > SaveLimits.MaximumEntities)
                throw new InvalidDataException("Saved entity identity is outside the supported range.");

            Schema = schema;
            CatalogHash = catalogHash;
            Seed = seed;
            Simulation = simulation;
            LastIssuedId = lastIssuedId;
            RandomStreams = CopyStreams(randomStreams);
            Entities = CopyEntities(entities, lastIssuedId);
            Mods = mods.Ids;
            DocumentedMods = mods.Identities;
            StateHash = ComputeHash();
        }

        public static SaveDocument Capture(SimulationHost host, EntityRegistry registry, ulong seed,
            IReadOnlyDictionary<RandomStreamId, SimulationRandom> streams, string catalogHash)
            => Capture(host, registry, seed, streams, catalogHash, null);

        public static SaveDocument Capture(SimulationHost host, EntityRegistry registry, ulong seed,
            IReadOnlyDictionary<RandomStreamId, SimulationRandom> streams, string catalogHash, IReadOnlyList<ModIdentity> mods)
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

            PersistedSimulation simulation = host.CapturePersisted();
            IReadOnlyList<EntityEntry> entities = registry.CaptureEntries();
            if (mods == null)
                return new SaveDocument(catalogHash, seed, simulation, registry.LastIssuedId, persisted, entities, new[] { BaseMod });

            return new SaveDocument(catalogHash, seed, simulation, registry.LastIssuedId, persisted, entities, mods);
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

        public void RequireActiveMods(IReadOnlyList<ModIdentity> activeMods)
        {
            if (activeMods == null)
            {
                if (Schema > 1)
                    throw new InvalidDataException("This save documents a mod list that the session did not supply.");
                return;
            }

            for (int i = 0; i < activeMods.Count; i++)
            {
                ModIdentity mod = activeMods[i];
                if (!ModIdentity.IsValidId(mod.Id) || mod.Version < 1)
                    throw new InvalidDataException("An active mod is missing a valid id or version.");
                if (i > 0 && string.CompareOrdinal(mod.Id, activeMods[i - 1].Id) <= 0)
                    throw new InvalidDataException("The active mod list must be unique and sorted by ID.");
            }

            if (Schema <= 1)
            {
                if (activeMods.Count != 1 || activeMods[0].Id != BaseMod)
                    throw new InvalidDataException("This save accepts only the base mod.");
                return;
            }

            if (activeMods.Count != DocumentedMods.Count)
                throw new InvalidDataException("The active mod list does not match the save.");
            for (int i = 0; i < activeMods.Count; i++)
            {
                if (!activeMods[i].Equals(DocumentedMods[i]))
                    throw new InvalidDataException("The active mod list does not match the save.");
            }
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

        private static (IReadOnlyList<string> Ids, IReadOnlyList<ModIdentity> Identities) Foundation(IReadOnlyList<string> mods)
        {
            if (mods == null)
                throw new InvalidDataException("Save is missing simulation, random streams, entities or mods.");
            if (mods.Count != 1 || mods[0] != BaseMod)
                throw new InvalidDataException("This save schema accepts only the base mod.");

            return (Array.AsReadOnly(new[] { BaseMod }), Array.Empty<ModIdentity>());
        }

        private static (IReadOnlyList<string> Ids, IReadOnlyList<ModIdentity> Identities) Versioned(IReadOnlyList<ModIdentity> mods)
        {
            ModIdentity[] identities = CopyIdentities(mods);
            var ids = new string[identities.Length];
            for (int i = 0; i < identities.Length; i++)
                ids[i] = identities[i].Id;
            return (Array.AsReadOnly(ids), Array.AsReadOnly(identities));
        }

        private static ModIdentity[] CopyIdentities(IReadOnlyList<ModIdentity> mods)
        {
            if (mods == null || mods.Count == 0 || mods.Count > SaveLimits.MaximumMods)
                throw new InvalidDataException("The save mod list is outside the supported range.");

            var copy = new ModIdentity[mods.Count];
            bool baseFound = false;
            for (int i = 0; i < mods.Count; i++)
            {
                ModIdentity mod = mods[i];
                if (!ModIdentity.IsValidId(mod.Id) || mod.Version < 1)
                    throw new InvalidDataException("Saved mods must have a valid id and a positive version.");
                if (i > 0 && string.CompareOrdinal(mod.Id, mods[i - 1].Id) <= 0)
                    throw new InvalidDataException("Saved mods must be unique and sorted by ID.");
                if (mod.Id == BaseMod)
                    baseFound = true;
                copy[i] = mod;
            }

            if (!baseFound)
                throw new InvalidDataException("This save schema requires the base mod.");
            return copy;
        }

        private string ComputeHash()
        {
            using var data = new MemoryStream();
            using var writer = new BinaryWriter(data);
            writer.Write(Magic);
            writer.Write(Schema);
            writer.Write(CatalogHash);
            writer.Write(Seed);
            writer.Write(Simulation.ScenarioEpoch.Ticks);
            writer.Write(Simulation.ElapsedMinutes);
            writer.Write(Simulation.Revision);
            writer.Write(LastIssuedId);
            writer.Write(Simulation.CommandSequence);
            writer.Write(Mods.Count);
            for (int i = 0; i < Mods.Count; i++)
            {
                writer.Write(Mods[i]);
                if (Schema == 2)
                    writer.Write(DocumentedMods[i].Version);
            }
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
