using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace CampingEmpire.Core
{
    public sealed class ContentCatalog
    {
        public const int CurrentSchemaVersion = 1;
        public const int MaximumDefinitions = 4096;
        private readonly Dictionary<string, ContentDefinition> index = new Dictionary<string, ContentDefinition>(StringComparer.Ordinal);

        public IReadOnlyList<ContentDefinition> Definitions { get; }
        public string Hash { get; }

        public ContentCatalog(int schemaVersion, IEnumerable<ContentDefinition> definitions)
        {
            if (schemaVersion != CurrentSchemaVersion)
                throw new InvalidDataException($"Unsupported content catalog schema version {schemaVersion}.");
            if (definitions == null)
                throw new InvalidDataException("A content catalog must provide a definition list.");

            foreach (ContentDefinition definition in definitions)
            {
                if (definition == null)
                    throw new InvalidDataException("A content catalog cannot contain an empty definition.");
                if (!index.TryAdd(definition.Id, definition))
                    throw new InvalidDataException($"Duplicate definition '{definition.Id}'.");
                if (index.Count > MaximumDefinitions)
                    throw new InvalidDataException("The content catalog exceeds the definition limit.");
            }

            Definitions = Array.AsReadOnly(index.Values.OrderBy(definition => definition.Id, StringComparer.Ordinal).ToArray());
            foreach (ContentDefinition definition in Definitions)
            {
                foreach (string reference in definition.References)
                {
                    if (!index.ContainsKey(reference))
                        throw new InvalidDataException($"Definition '{definition.Id}' references missing definition '{reference}'.");
                }
            }

            Hash = ComputeHash(schemaVersion, Definitions);
        }

        public bool TryGetDefinition(string id, out ContentDefinition definition)
        {
            if (id != null)
                return index.TryGetValue(id, out definition);

            definition = null;
            return false;
        }

        private static string ComputeHash(int schemaVersion, IReadOnlyList<ContentDefinition> definitions)
        {
            using var data = new MemoryStream();
            using var writer = new BinaryWriter(data);
            writer.Write("CampingEmpire.Content");
            writer.Write(schemaVersion);
            writer.Write(definitions.Count);
            foreach (ContentDefinition definition in definitions)
            {
                writer.Write(definition.Id);
                writer.Write(definition.Version);
                writer.Write(definition.References.Count);
                foreach (string reference in definition.References)
                    writer.Write(reference);
            }

            writer.Flush();
            data.Position = 0;
            using var sha256 = SHA256.Create();
            return BitConverter.ToString(sha256.ComputeHash(data)).Replace("-", string.Empty).ToLowerInvariant();
        }
    }
}
