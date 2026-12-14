using System;
using System.Collections.Generic;
using System.IO;
using CampingEmpire.Core;

namespace CampingEmpire.Infrastructure
{
    /// <summary>
    /// Reads data-only mod directories. Source files are never deleted, executed, or followed through a symlink.
    /// </summary>
    public static class ModDirectoryLoader
    {
        public const string ManifestFileName = "manifest.json";
        public const string ContentFileName = "content.json";

        public static IReadOnlyList<ModPackage> LoadEnabled(string rootDirectory, IReadOnlyList<string> enabledIds)
        {
            if (string.IsNullOrWhiteSpace(rootDirectory))
                throw new ArgumentException("A mod root is required.", nameof(rootDirectory));
            if (enabledIds == null)
                throw new ArgumentNullException(nameof(enabledIds));

            string root = Path.GetFullPath(rootDirectory);
            if (!Directory.Exists(root) || IsReparsePoint(root))
                throw new IOException("The mod root must be an existing real directory.");

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var packages = new List<ModPackage>(enabledIds.Count);
            foreach (string id in enabledIds)
            {
                if (!ModIdentity.IsValidId(id))
                    throw new InvalidDataException("Mod path escapes the mod root.");
                if (!seen.Add(id))
                    throw new InvalidDataException($"Mod '{id}' conflicts with another enabled mod of the same id.");

                packages.Add(LoadOne(root, id));
            }

            return packages.AsReadOnly();
        }

        private static ModPackage LoadOne(string root, string id)
        {
            string prefix = root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string directory = Path.GetFullPath(Path.Combine(root, id));
            if (!string.Equals(directory, prefix + id, StringComparison.Ordinal))
                throw new InvalidDataException("Mod path escapes the mod root.");
            if (!Directory.Exists(directory))
                throw new InvalidDataException($"Mod '{id}' is not available in the mod root.");
            if (IsReparsePoint(directory))
                throw new IOException("Mod directories cannot be symbolic links.");

            foreach (string entry in Directory.EnumerateFileSystemEntries(directory))
            {
                string name = Path.GetFileName(entry);
                if (!string.Equals(name, ManifestFileName, StringComparison.Ordinal)
                    && !string.Equals(name, ContentFileName, StringComparison.Ordinal))
                    throw new InvalidDataException($"Foreign code or archives are disabled for data mod '{id}'.");
                if (IsReparsePoint(entry))
                    throw new IOException("Mod files cannot be symbolic links.");
            }

            string manifestPath = Path.Combine(directory, ManifestFileName);
            string contentPath = Path.Combine(directory, ContentFileName);
            if (!File.Exists(manifestPath) || !File.Exists(contentPath))
                throw new InvalidDataException($"Mod '{id}' requires manifest.json and content.json.");

            ModManifest manifest = ModJson.DecodeManifest(ReadBounded(manifestPath, ModJson.MaximumManifestBytes, "Invalid mod manifest document size."));
            if (!string.Equals(manifest.Id, id, StringComparison.Ordinal))
                throw new InvalidDataException($"Mod directory '{id}' does not match manifest id '{manifest.Id}'.");

            IReadOnlyList<ContentDefinition> definitions = ContentCatalogJson.ReadDefinitions(
                ReadBounded(contentPath, ContentCatalogJson.MaximumDocumentBytes, "Invalid content catalog document size."));
            return new ModPackage(manifest, definitions);
        }

        private static byte[] ReadBounded(string path, int maximum, string message)
        {
            var info = new FileInfo(path);
            if (info.Length == 0 || info.Length > maximum)
                throw new InvalidDataException(message);
            return File.ReadAllBytes(path);
        }

        private static bool IsReparsePoint(string path)
            => (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
    }
}
