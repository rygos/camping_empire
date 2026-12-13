using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CampingEmpire.Core
{
    public readonly struct EntityEntry
    {
        public long Id { get; }
        public string DefinitionId { get; }

        public EntityEntry(long id, string definitionId)
        {
            Id = id;
            DefinitionId = definitionId;
        }
    }

    public sealed class EntityRegistry
    {
        private readonly ContentCatalog catalog;
        private readonly EntityIdSequence ids;
        private readonly SortedDictionary<long, EntityEntry> entities = new SortedDictionary<long, EntityEntry>();

        public long LastIssuedId => ids.LastIssued;

        public EntityRegistry(ContentCatalog catalog) : this(catalog, 0, Array.Empty<EntityEntry>()) { }

        public EntityRegistry(ContentCatalog catalog, long lastIssuedId, IEnumerable<EntityEntry> restoredEntries)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            if (restoredEntries == null) throw new ArgumentNullException(nameof(restoredEntries));
            ids = new EntityIdSequence(lastIssuedId);

            foreach (EntityEntry entry in restoredEntries)
            {
                if (entry.Id <= 0 || entry.Id > lastIssuedId)
                    throw new InvalidDataException("Restored entity IDs must be positive and within the saved ID range.");
                if (entities.ContainsKey(entry.Id))
                    throw new InvalidDataException($"Duplicate entity ID {entry.Id}.");

                RequireDefinition(entry.DefinitionId);
                entities.Add(entry.Id, entry);
            }
        }

        public EntityEntry Create(string definitionId)
        {
            RequireDefinition(definitionId);
            var entry = new EntityEntry(ids.Next(), definitionId);
            entities.Add(entry.Id, entry);
            return entry;
        }

        public bool TryGet(long id, out EntityEntry entry) => entities.TryGetValue(id, out entry);

        public bool Remove(long id) => entities.Remove(id);

        public IReadOnlyList<EntityEntry> CaptureEntries() => Array.AsReadOnly(entities.Values.ToArray());

        private void RequireDefinition(string definitionId)
        {
            if (!catalog.TryGetDefinition(definitionId, out _))
                throw new InvalidDataException("Entity must reference a definition present in the content catalog.");
        }
    }
}
