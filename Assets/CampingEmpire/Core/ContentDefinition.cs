using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace CampingEmpire.Core
{
    public sealed class ContentDefinition
    {
        public const int MaximumReferences = 128;
        private static readonly Regex IdPattern = new Regex(@"\A[a-z0-9][a-z0-9._-]{0,62}:[a-z0-9][a-z0-9._-]{0,62}\z",
            RegexOptions.CultureInvariant);

        public string Id { get; }
        public int Version { get; }
        public IReadOnlyList<string> References { get; }

        public ContentDefinition(string id, int version, IEnumerable<string> references)
        {
            ValidateId(id);
            if (version < 1)
                throw new InvalidDataException($"Definition '{id}' must have a positive version.");
            if (references == null)
                throw new InvalidDataException($"Definition '{id}' must provide a reference list.");

            var ordered = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string reference in references)
            {
                ValidateId(reference);
                if (!ordered.Add(reference))
                    throw new InvalidDataException($"Definition '{id}' references '{reference}' more than once.");
                if (ordered.Count > MaximumReferences)
                    throw new InvalidDataException($"Definition '{id}' exceeds the reference limit.");
            }

            Id = id;
            Version = version;
            References = Array.AsReadOnly(ordered.ToArray());
        }

        public static bool IsValidId(string id) => !string.IsNullOrEmpty(id) && id.Length <= 127 && IdPattern.IsMatch(id);

        public static string NamespaceOf(string id)
        {
            ValidateId(id);
            return id.Substring(0, id.IndexOf(':'));
        }

        private static void ValidateId(string id)
        {
            if (!IsValidId(id))
                throw new InvalidDataException("Definition IDs must use lowercase 'namespace:name' syntax.");
        }
    }
}
