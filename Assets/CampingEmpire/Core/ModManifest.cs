using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace CampingEmpire.Core
{
    public readonly struct ModIdentity : IEquatable<ModIdentity>
    {
        private static readonly Regex IdPattern = new Regex(@"\A[a-z0-9][a-z0-9._-]{0,62}\z", RegexOptions.CultureInvariant);

        public string Id { get; }
        public int Version { get; }

        public ModIdentity(string id, int version)
        {
            if (!IsValidId(id))
                throw new InvalidDataException("Mod IDs must use lowercase letters, digits, '.', '_' or '-'.");
            if (version < 1)
                throw new InvalidDataException($"Mod '{id}' must have a positive version.");

            Id = id;
            Version = version;
        }

        public static bool IsValidId(string id) => !string.IsNullOrEmpty(id) && IdPattern.IsMatch(id);

        public bool Equals(ModIdentity other) => string.Equals(Id, other.Id, StringComparison.Ordinal) && Version == other.Version;

        public override bool Equals(object obj) => obj is ModIdentity other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                return ((Id != null ? StringComparer.Ordinal.GetHashCode(Id) : 0) * 397) ^ Version;
            }
        }
    }

    public readonly struct ModDependency
    {
        public string Id { get; }
        public int MinimumVersion { get; }

        public ModDependency(string id, int minimumVersion)
        {
            if (!ModIdentity.IsValidId(id))
                throw new InvalidDataException("Mod IDs must use lowercase letters, digits, '.', '_' or '-'.");
            if (minimumVersion < 1)
                throw new InvalidDataException($"Mod '{id}' must have a positive version.");

            Id = id;
            MinimumVersion = minimumVersion;
        }
    }

    public sealed class ModManifest
    {
        public const int CurrentSchemaVersion = 1;
        public const int MaximumDependencies = 32;
        public const string BaseId = "base";

        public string Id { get; }
        public int Version { get; }
        public IReadOnlyList<ModDependency> Dependencies { get; }

        public ModManifest(string id, int version, IEnumerable<ModDependency> dependencies)
        {
            var identity = new ModIdentity(id, version);
            if (dependencies == null)
                throw new InvalidDataException($"Mod '{identity.Id}' must provide a dependency list.");

            var copy = new List<ModDependency>();
            string previous = null;
            foreach (ModDependency dependency in dependencies)
            {
                if (string.Equals(dependency.Id, identity.Id, StringComparison.Ordinal))
                    throw new InvalidDataException($"Mod '{identity.Id}' cannot depend on itself.");
                if (previous != null && string.CompareOrdinal(dependency.Id, previous) <= 0)
                    throw new InvalidDataException("Mod dependencies must be unique and sorted by ID.");
                if (copy.Count == MaximumDependencies)
                    throw new InvalidDataException($"Mod '{identity.Id}' exceeds the dependency limit.");

                previous = dependency.Id;
                copy.Add(dependency);
            }

            if (string.Equals(identity.Id, BaseId, StringComparison.Ordinal) && copy.Count != 0)
                throw new InvalidDataException("The base mod cannot declare dependencies.");

            Id = identity.Id;
            Version = identity.Version;
            Dependencies = copy.AsReadOnly();
        }
    }
}
