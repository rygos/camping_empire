using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using CampingEmpire.Core;

namespace CampingEmpire.Infrastructure
{
    public enum SaveInterruptAfter
    {
        None = 0,
        TempValidated = 1,
        BackupRotated = 2
    }

    public sealed class SaveWriteInterruptedException : InvalidOperationException
    {
        public SaveWriteInterruptedException()
            : base("The save was interrupted before the new generation was published.")
        {
        }
    }

    /// <summary>
    /// One backup generation per slot. A temp file is never loaded. An unreadable current file
    /// does not replace the backup; the next successful save quarantines it as save.json.rejected.
    /// </summary>
    public sealed class SaveSlotStore
    {
        public const string AutosaveSlot = "autosave";
        private const string CurrentName = "save.json";
        private const string BackupName = "save.json.bak";
        private const string TempName = "save.json.tmp";
        private const string RejectedName = "save.json.rejected";
        private static readonly Regex SlotName = new Regex(@"\A[a-z0-9][a-z0-9-]{0,31}\z", RegexOptions.CultureInvariant);

        private readonly string root;
        private readonly SaveInterruptAfter interruptAfter;

        public SaveSlotStore(string rootDirectory, SaveInterruptAfter interruptAfter = SaveInterruptAfter.None)
        {
            if (string.IsNullOrWhiteSpace(rootDirectory))
                throw new ArgumentException("A save root is required.", nameof(rootDirectory));

            root = Path.GetFullPath(rootDirectory);
            if (!Directory.Exists(root) || IsReparsePoint(root))
                throw new IOException("The save root must be an existing real directory.");
            this.interruptAfter = interruptAfter;
        }

        public void Save(string slot, SaveDocument document)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));

            string directory = Prepare(slot, create: true);
            byte[] encoded = SaveJson.Encode(document);
            string current = Path.Combine(directory, CurrentName);
            string backup = Path.Combine(directory, BackupName);
            string temp = Path.Combine(directory, TempName);
            string rejected = Path.Combine(directory, RejectedName);
            RejectReparse(current);
            RejectReparse(backup);
            RejectReparse(temp);
            RejectReparse(rejected);
            WriteDurable(temp, encoded);
            byte[] readBack = File.ReadAllBytes(temp);
            if (!SaveJson.IsPublishable(readBack))
            {
                File.Delete(temp);
                throw new InvalidDataException("The temporary save failed validation.");
            }

            if (interruptAfter == SaveInterruptAfter.TempValidated)
                throw new SaveWriteInterruptedException();

            if (File.Exists(current))
            {
                byte[] existing = ReadBounded(current);
                if (existing != null && SaveJson.IsPublishable(existing))
                {
                    if (File.Exists(backup))
                        File.Delete(backup);
                    File.Move(current, backup);
                }
                else
                {
                    if (File.Exists(rejected))
                        File.Delete(rejected);
                    File.Move(current, rejected);
                }
            }

            if (interruptAfter == SaveInterruptAfter.BackupRotated)
                throw new SaveWriteInterruptedException();

            File.Move(temp, current);
        }

        public void SaveAutosave(SaveDocument document) => Save(AutosaveSlot, document);

        public SaveDocument Load(string slot, string catalogHash) => Load(slot, catalogHash, null);

        public SaveDocument Load(string slot, string catalogHash, IReadOnlyList<ModIdentity> activeMods)
        {
            string directory = Prepare(slot, create: false);
            string current = Path.Combine(directory, CurrentName);
            string backup = Path.Combine(directory, BackupName);
            RejectReparse(current);
            RejectReparse(backup);
            if (File.Exists(current))
            {
                byte[] bytes = ReadBounded(current);
                if (bytes != null && SaveJson.IsPublishable(bytes))
                    return SaveJson.Decode(bytes, catalogHash, activeMods);
            }

            if (File.Exists(backup))
            {
                byte[] bytes = ReadBounded(backup);
                if (bytes != null && SaveJson.IsPublishable(bytes))
                    return SaveJson.Decode(bytes, catalogHash, activeMods);
            }

            throw new InvalidDataException("No readable save generation is available.");
        }

        private string Prepare(string slot, bool create)
        {
            if (slot == null || !SlotName.IsMatch(slot))
                throw new InvalidDataException("Save slot names must be 1 to 32 lowercase letters, digits or hyphens.");

            string prefix = root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string combined = Path.GetFullPath(Path.Combine(root, slot));
            if (!combined.StartsWith(prefix, StringComparison.Ordinal))
                throw new InvalidDataException("Save slot path escapes the save root.");
            if (IsReparsePointIfExists(combined))
                throw new IOException("Save slots cannot be symbolic links.");
            if (!Directory.Exists(combined))
            {
                if (!create)
                    throw new InvalidDataException("The save slot does not exist.");
                Directory.CreateDirectory(combined);
                if (IsReparsePoint(combined))
                    throw new IOException("Save slots cannot be symbolic links.");
            }

            return combined;
        }

        private static byte[] ReadBounded(string path)
        {
            var info = new FileInfo(path);
            if (info.Length == 0 || info.Length > SaveLimits.MaximumDocumentBytes)
                return null;
            return File.ReadAllBytes(path);
        }

        private static void WriteDurable(string path, byte[] content)
        {
            using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough);
            stream.Write(content, 0, content.Length);
            stream.Flush(true);
        }

        private static void RejectReparse(string path)
        {
            if (IsReparsePointIfExists(path))
                throw new IOException("Save files cannot be symbolic links.");
        }

        private static bool IsReparsePointIfExists(string path)
            => (File.Exists(path) || Directory.Exists(path)) && IsReparsePoint(path);

        private static bool IsReparsePoint(string path)
            => (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
    }
}
