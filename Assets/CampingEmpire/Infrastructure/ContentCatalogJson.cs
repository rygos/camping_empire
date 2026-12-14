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
    public static class ContentCatalogJson
    {
        public const int MaximumDocumentBytes = 1024 * 1024;

        public static ContentCatalog Decode(byte[] document)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));
            if (document.Length == 0 || document.Length > MaximumDocumentBytes)
                throw new InvalidDataException("Invalid content catalog document size.");

            var fields = ReadObject(Parse(document), "schemaVersion", "definitions");
            return new ContentCatalog(ReadInteger(fields["schemaVersion"]), ReadArray(fields["definitions"]).Select(ReadDefinition));
        }

        public static IReadOnlyList<ContentDefinition> ReadDefinitions(byte[] document)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));
            if (document.Length == 0 || document.Length > MaximumDocumentBytes)
                throw new InvalidDataException("Invalid content catalog document size.");

            var fields = ReadObject(Parse(document), "schemaVersion", "definitions");
            int schema = ReadInteger(fields["schemaVersion"]);
            if (schema != ContentCatalog.CurrentSchemaVersion)
                throw new InvalidDataException($"Unsupported content catalog schema version {schema}.");

            var definitions = new List<ContentDefinition>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (XElement element in ReadArray(fields["definitions"]))
            {
                ContentDefinition definition = ReadDefinition(element);
                if (!seen.Add(definition.Id))
                    throw new InvalidDataException($"Duplicate definition '{definition.Id}'.");
                if (definitions.Count == ContentCatalog.MaximumDefinitions)
                    throw new InvalidDataException("The content catalog exceeds the definition limit.");
                definitions.Add(definition);
            }

            return definitions.AsReadOnly();
        }

        private static XElement Parse(byte[] document)
        {
            int offset = CheckDocumentFrame(document);
            // Read the JSON type information without coercing strings to numbers or enabling polymorphic types.
            var quotas = new XmlDictionaryReaderQuotas { MaxDepth = 8, MaxStringContentLength = 4096 };
            try
            {
                using var reader = JsonReaderWriterFactory.CreateJsonReader(document, offset, document.Length - offset, Encoding.UTF8, quotas, null);
                return XDocument.Load(reader).Root;
            }
            catch (XmlException error)
            {
                throw new InvalidDataException("Malformed content catalog JSON.", error);
            }
        }

        // The framework reader stops after the first value. Check the outer frame independently;
        // decoding and validating nested JSON remain the reader's responsibility.
        private static int CheckDocumentFrame(byte[] document)
        {
            int start = document.Length >= 3 && document[0] == 0xEF && document[1] == 0xBB && document[2] == 0xBF ? 3 : 0;
            while (start < document.Length && IsJsonSpace(document[start])) start++;
            if (start == document.Length || document[start] != '{')
                throw new InvalidDataException("Content catalog JSON must have a root object.");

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
                            throw new InvalidDataException("Content catalog JSON has an invalid closing token.");

                        for (int trailing = i + 1; trailing < document.Length; trailing++)
                        {
                            if (!IsJsonSpace(document[trailing]))
                                throw new InvalidDataException("Unexpected data after the content catalog JSON object.");
                        }

                        return start;
                }
            }

            throw new InvalidDataException("Incomplete content catalog JSON object.");
        }

        private static bool IsJsonSpace(byte value) => value == ' ' || value == '\t' || value == '\r' || value == '\n';

        private static ContentDefinition ReadDefinition(XElement element)
        {
            var fields = ReadObject(element, "id", "version", "references");
            return new ContentDefinition(ReadString(fields["id"]), ReadInteger(fields["version"]),
                ReadArray(fields["references"]).Select(ReadString));
        }

        private static Dictionary<string, XElement> ReadObject(XElement element, params string[] expected)
        {
            RequireType(element, "object");
            var fields = new Dictionary<string, XElement>(StringComparer.Ordinal);
            foreach (XElement field in element.Elements())
            {
                string name = field.Name.ToString();
                if (!expected.Contains(name, StringComparer.Ordinal) || !fields.TryAdd(name, field))
                    throw new InvalidDataException("Unexpected or repeated content catalog field.");
            }

            if (fields.Count != expected.Length)
                throw new InvalidDataException("Required content catalog field is missing.");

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
                throw new InvalidDataException("Content catalog versions must be 32-bit integers.");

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
                throw new InvalidDataException($"Expected a content catalog JSON {expected}.");
        }
    }
}
