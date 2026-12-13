using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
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

        private static XElement Parse(byte[] document)
        {
            // Read the JSON type information without coercing strings to numbers or enabling polymorphic types.
            var quotas = new XmlDictionaryReaderQuotas { MaxDepth = 8, MaxStringContentLength = 4096 };
            try
            {
                using var reader = JsonReaderWriterFactory.CreateJsonReader(document, quotas);
                return XDocument.Load(reader).Root;
            }
            catch (XmlException error)
            {
                throw new InvalidDataException("Malformed content catalog JSON.", error);
            }
        }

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
            if (!int.TryParse(element.Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int value))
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
