using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using CampingEmpire.Core;

namespace CampingEmpire.Infrastructure
{
    public static class ModJson
    {
        public const int MaximumManifestBytes = 64 * 1024;

        public static ModManifest DecodeManifest(byte[] document)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));
            if (document.Length == 0 || document.Length > MaximumManifestBytes)
                throw new InvalidDataException("Invalid mod manifest document size.");

            var fields = ReadObject(Parse(document), "schemaVersion", "id", "version", "dependencies");
            int schema = ReadInteger(fields["schemaVersion"]);
            if (schema != ModManifest.CurrentSchemaVersion)
                throw new InvalidDataException($"Unsupported mod manifest schema version {schema}.");

            var dependencies = new List<ModDependency>();
            foreach (XElement element in ReadArray(fields["dependencies"]))
            {
                var dependency = ReadObject(element, "id", "version");
                dependencies.Add(new ModDependency(ReadString(dependency["id"]), ReadInteger(dependency["version"])));
                if (dependencies.Count > ModManifest.MaximumDependencies)
                    throw new InvalidDataException("Mod dependencies exceed the limit.");
            }

            dependencies.Sort((left, right) => string.CompareOrdinal(left.Id, right.Id));
            return new ModManifest(ReadString(fields["id"]), ReadInteger(fields["version"]), dependencies);
        }

        private static XElement Parse(byte[] document)
        {
            int offset = CheckDocumentFrame(document);
            var quotas = new XmlDictionaryReaderQuotas { MaxDepth = 8, MaxStringContentLength = 4096 };
            try
            {
                using var reader = JsonReaderWriterFactory.CreateJsonReader(document, offset, document.Length - offset, Encoding.UTF8, quotas, null);
                return XDocument.Load(reader).Root;
            }
            catch (XmlException error)
            {
                throw new InvalidDataException("Malformed mod manifest JSON.", error);
            }
        }

        private static int CheckDocumentFrame(byte[] document)
        {
            int start = document.Length >= 3 && document[0] == 0xEF && document[1] == 0xBB && document[2] == 0xBF ? 3 : 0;
            while (start < document.Length && IsJsonSpace(document[start])) start++;
            if (start == document.Length || document[start] != '{')
                throw new InvalidDataException("Mod manifest JSON must have a root object.");

            bool inString = false;
            int depth = 1;
            for (int i = start + 1; i < document.Length; i++)
            {
                byte current = document[i];
                if (inString)
                {
                    if (current == '\\') i++;
                    else if (current == '"') inString = false;
                    continue;
                }

                switch (current)
                {
                    case (byte)'"':
                        inString = true;
                        break;
                    case (byte)'{':
                    case (byte)'[':
                        depth++;
                        break;
                    case (byte)'}':
                    case (byte)']':
                        depth--;
                        if (depth > 0) break;
                        if (current != '}')
                            throw new InvalidDataException("Mod manifest JSON has an invalid closing token.");

                        for (int trailing = i + 1; trailing < document.Length; trailing++)
                        {
                            if (!IsJsonSpace(document[trailing]))
                                throw new InvalidDataException("Unexpected data after the mod manifest JSON object.");
                        }

                        return start;
                }
            }

            throw new InvalidDataException("Incomplete mod manifest JSON object.");
        }

        private static bool IsJsonSpace(byte value) => value == ' ' || value == '\t' || value == '\r' || value == '\n';

        private static Dictionary<string, XElement> ReadObject(XElement element, params string[] expected)
        {
            RequireType(element, "object");
            var fields = new Dictionary<string, XElement>(StringComparer.Ordinal);
            foreach (XElement field in element.Elements())
            {
                string name = field.Name.ToString();
                if (!expected.Contains(name, StringComparer.Ordinal) || !fields.TryAdd(name, field))
                    throw new InvalidDataException("Unexpected or repeated mod manifest field.");
            }

            if (fields.Count != expected.Length)
                throw new InvalidDataException("Required mod manifest field is missing.");

            return fields;
        }

        private static IEnumerable<XElement> ReadArray(XElement element)
        {
            RequireType(element, "array");
            return element.Elements();
        }

        private static int ReadInteger(XElement element)
        {
            RequireType(element, "number");
            string text = element.Value;
            if ((text.Length > 1 && text[0] == '0')
                || !int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int value))
                throw new InvalidDataException("Mod manifest versions must be 32-bit integers.");

            return value;
        }

        private static string ReadString(XElement element)
        {
            RequireType(element, "string");
            return element.Value;
        }

        private static void RequireType(XElement element, string expected)
        {
            if (element == null || (string)element.Attribute("type") != expected || element.Attributes().Any(attribute => attribute.Name != "type"))
                throw new InvalidDataException($"Expected a mod manifest JSON {expected}.");
        }
    }
}
