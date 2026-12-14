using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CampingEmpire.Core
{
    public sealed class ModPackage
    {
        public ModManifest Manifest { get; }
        public IReadOnlyList<ContentDefinition> Definitions { get; }

        public ModPackage(ModManifest manifest, IEnumerable<ContentDefinition> definitions)
        {
            if (manifest == null)
                throw new InvalidDataException("A mod package requires a manifest.");
            if (definitions == null)
                throw new InvalidDataException($"Mod '{manifest.Id}' must provide a definition list.");

            var copy = new List<ContentDefinition>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (ContentDefinition definition in definitions)
            {
                if (definition == null)
                    throw new InvalidDataException($"Mod '{manifest.Id}' cannot contain an empty definition.");
                if (!string.Equals(ContentDefinition.NamespaceOf(definition.Id), manifest.Id, StringComparison.Ordinal))
                    throw new InvalidDataException($"Mod '{manifest.Id}' cannot define '{definition.Id}'.");
                if (!seen.Add(definition.Id))
                    throw new InvalidDataException($"Duplicate definition '{definition.Id}'.");
                if (copy.Count == ContentCatalog.MaximumDefinitions)
                    throw new InvalidDataException("The content catalog exceeds the definition limit.");

                copy.Add(definition);
            }

            Manifest = manifest;
            Definitions = copy.AsReadOnly();
        }
    }

    public sealed class ResolvedMods
    {
        public IReadOnlyList<ModPackage> LoadOrder { get; }
        public IReadOnlyList<ModIdentity> Identities { get; }
        public ContentCatalog Catalog { get; }

        public ResolvedMods(IReadOnlyList<ModPackage> loadOrder, IReadOnlyList<ModIdentity> identities, ContentCatalog catalog)
        {
            LoadOrder = loadOrder ?? throw new ArgumentNullException(nameof(loadOrder));
            Identities = identities ?? throw new ArgumentNullException(nameof(identities));
            Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        }
    }

    public static class ModResolver
    {
        public static ResolvedMods Resolve(IReadOnlyList<ModPackage> enabled)
        {
            if (enabled == null || enabled.Count == 0)
                throw new InvalidDataException("The base mod is required.");
            if (enabled.Count > SaveLimits.MaximumMods)
                throw new InvalidDataException("The enabled mod list exceeds the limit.");

            var byId = new Dictionary<string, ModPackage>(StringComparer.Ordinal);
            foreach (ModPackage package in enabled)
            {
                if (package == null)
                    throw new InvalidDataException("An enabled mod is missing.");
                if (!byId.TryAdd(package.Manifest.Id, package))
                    throw new InvalidDataException($"Mod '{package.Manifest.Id}' conflicts with another enabled mod of the same id.");
            }

            if (!byId.ContainsKey(ModManifest.BaseId))
                throw new InvalidDataException("The base mod is required.");

            foreach (ModPackage package in byId.Values)
            {
                foreach (ModDependency dependency in package.Manifest.Dependencies)
                {
                    if (!byId.TryGetValue(dependency.Id, out ModPackage provider))
                        throw new InvalidDataException($"Mod '{package.Manifest.Id}' requires missing mod '{dependency.Id}'.");
                    if (provider.Manifest.Version < dependency.MinimumVersion)
                        throw new InvalidDataException(
                            $"Mod '{package.Manifest.Id}' requires '{dependency.Id}' version {dependency.MinimumVersion} or newer; version {provider.Manifest.Version} is enabled.");
                }
            }

            RejectCycles(byId);
            Dictionary<string, HashSet<string>> closures = Closures(byId);
            foreach (string id in byId.Keys)
            {
                if (!string.Equals(id, ModManifest.BaseId, StringComparison.Ordinal) && !closures[id].Contains(ModManifest.BaseId))
                    throw new InvalidDataException($"Mod '{id}' must depend on 'base'.");
            }

            var loadOrder = LoadOrder(byId);
            var definitions = new List<ContentDefinition>();
            foreach (ModPackage package in loadOrder)
            {
                HashSet<string> allowed = closures[package.Manifest.Id];
                foreach (ContentDefinition definition in package.Definitions)
                {
                    foreach (string reference in definition.References)
                    {
                        string referenced = ContentDefinition.NamespaceOf(reference);
                        if (!string.Equals(referenced, package.Manifest.Id, StringComparison.Ordinal) && !allowed.Contains(referenced))
                            throw new InvalidDataException(
                                $"Mod '{package.Manifest.Id}' references '{reference}' without declaring that dependency.");
                    }

                    definitions.Add(definition);
                }
            }

            var identities = byId.Values
                .Select(package => new ModIdentity(package.Manifest.Id, package.Manifest.Version))
                .OrderBy(identity => identity.Id, StringComparer.Ordinal)
                .ToArray();
            return new ResolvedMods(loadOrder, Array.AsReadOnly(identities), new ContentCatalog(ContentCatalog.CurrentSchemaVersion, definitions));
        }

        private static void RejectCycles(Dictionary<string, ModPackage> byId)
        {
            var color = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string id in byId.Keys)
                color[id] = 0;
            foreach (string id in byId.Keys.OrderBy(value => value, StringComparer.Ordinal))
                Visit(id, byId, color);
        }

        private static void Visit(string id, Dictionary<string, ModPackage> byId, Dictionary<string, int> color)
        {
            if (color[id] == 1)
                throw new InvalidDataException($"Mod dependency cycle includes '{id}'.");
            if (color[id] == 2)
                return;

            color[id] = 1;
            foreach (ModDependency dependency in byId[id].Manifest.Dependencies)
                Visit(dependency.Id, byId, color);
            color[id] = 2;
        }

        private static Dictionary<string, HashSet<string>> Closures(Dictionary<string, ModPackage> byId)
        {
            var closures = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (string id in byId.Keys)
                closures[id] = new HashSet<string>(StringComparer.Ordinal);

            for (int pass = 0; pass < byId.Count; pass++)
            {
                bool changed = false;
                foreach (KeyValuePair<string, ModPackage> pair in byId)
                {
                    HashSet<string> set = closures[pair.Key];
                    foreach (ModDependency dependency in pair.Value.Manifest.Dependencies)
                    {
                        if (set.Add(dependency.Id))
                            changed = true;
                        foreach (string nested in closures[dependency.Id])
                        {
                            if (set.Add(nested))
                                changed = true;
                        }
                    }
                }

                if (!changed)
                    break;
            }

            return closures;
        }

        private static IReadOnlyList<ModPackage> LoadOrder(Dictionary<string, ModPackage> byId)
        {
            var indegree = new Dictionary<string, int>(StringComparer.Ordinal);
            var dependents = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (string id in byId.Keys)
            {
                indegree[id] = 0;
                dependents[id] = new List<string>();
            }

            foreach (KeyValuePair<string, ModPackage> pair in byId)
            {
                foreach (ModDependency dependency in pair.Value.Manifest.Dependencies)
                {
                    indegree[pair.Key]++;
                    dependents[dependency.Id].Add(pair.Key);
                }
            }

            var ready = new SortedSet<string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, int> pair in indegree)
            {
                if (pair.Value == 0)
                    ready.Add(pair.Key);
            }

            var order = new List<ModPackage>(byId.Count);
            while (ready.Count > 0)
            {
                string id = ready.Min;
                ready.Remove(id);
                order.Add(byId[id]);
                foreach (string dependent in dependents[id])
                {
                    indegree[dependent]--;
                    if (indegree[dependent] == 0)
                        ready.Add(dependent);
                }
            }

            if (order.Count != byId.Count)
                throw new InvalidDataException("Mod dependency cycle includes '" + byId.Keys.OrderBy(id => id, StringComparer.Ordinal).First() + "'.");

            return order.AsReadOnly();
        }
    }
}
