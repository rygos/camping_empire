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
    public static class CareerScenarioJson
    {
        public static CareerScenario Decode(byte[] document)
        {
            if (document == null)
                throw new ArgumentNullException(nameof(document));
            if (document.Length == 0 || document.Length > CareerScenario.MaximumDocumentBytes)
                throw new InvalidDataException("Invalid career scenario document size.");

            var fields = ReadObject(Parse(document), "schemaVersion", "difficulty", "epoch", "lease", "tariffs", "parcels", "supply", "openingEntries");
            int schema = ReadInt(fields["schemaVersion"]);
            if (schema != CareerScenario.CurrentSchemaVersion)
                throw new InvalidDataException($"Unsupported career scenario schema version {schema}.");

            return new CareerScenario(schema, ReadString(fields["difficulty"]), ReadEpoch(fields["epoch"]), ReadLease(fields["lease"]),
                ReadTariffs(fields["tariffs"]), ReadParcels(fields["parcels"]), ReadSupply(fields["supply"]), ReadEntries(fields["openingEntries"]));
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
                throw new InvalidDataException("Malformed career scenario JSON.", error);
            }
        }

        private static int CheckDocumentFrame(byte[] document)
        {
            int start = document.Length >= 3 && document[0] == 0xEF && document[1] == 0xBB && document[2] == 0xBF ? 3 : 0;
            while (start < document.Length && IsJsonSpace(document[start]))
                start++;
            if (start == document.Length || document[start] != '{')
                throw new InvalidDataException("Career scenario JSON must have a root object.");

            bool inString = false;
            int depth = 1;
            for (int i = start + 1; i < document.Length; i++)
            {
                byte current = document[i];
                if (inString)
                {
                    if (current == '\\')
                        i++;
                    else if (current == '"')
                        inString = false;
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
                        if (depth > 0)
                            break;
                        if (current != '}')
                            throw new InvalidDataException("Career scenario JSON has an invalid closing token.");

                        for (int trailing = i + 1; trailing < document.Length; trailing++)
                        {
                            if (!IsJsonSpace(document[trailing]))
                                throw new InvalidDataException("Unexpected data after the career scenario JSON object.");
                        }

                        return start;
                }
            }

            throw new InvalidDataException("Incomplete career scenario JSON object.");
        }

        private static bool IsJsonSpace(byte value) => value == ' ' || value == '\t' || value == '\r' || value == '\n';

        private static Lease ReadLease(XElement element)
        {
            var fields = ReadObject(element, "municipalityId", "areaSquareMeters", "monthlyRentCents");
            return new Lease(ReadString(fields["municipalityId"]), ReadLong(fields["areaSquareMeters"]), ReadLong(fields["monthlyRentCents"]));
        }

        private static StandardTariff ReadTariffs(XElement element)
        {
            var fields = ReadObject(element, "pitchNightCents", "adultCents", "dogCents", "powerCentsPerKwh", "waterCentsPerCubicMeter", "seasonBasisPoints");
            var season = ReadObject(fields["seasonBasisPoints"], "winter", "spring", "summer", "autumn");
            return new StandardTariff(ReadLong(fields["pitchNightCents"]), ReadLong(fields["adultCents"]), ReadLong(fields["dogCents"]),
                ReadLong(fields["powerCentsPerKwh"]), ReadLong(fields["waterCentsPerCubicMeter"]),
                new SeasonBasisPoints(ReadInt(season["winter"]), ReadInt(season["spring"]), ReadInt(season["summer"]), ReadInt(season["autumn"])));
        }

        private static List<ScenarioParcel> ReadParcels(XElement element)
        {
            var parcels = new List<ScenarioParcel>();
            foreach (XElement item in ReadArray(element))
            {
                var fields = ReadObject(item, "id", "definitionId");
                parcels.Add(new ScenarioParcel(ReadLong(fields["id"]), ReadString(fields["definitionId"])));
            }

            return parcels;
        }

        private static List<ScenarioSupply> ReadSupply(XElement element)
        {
            var supply = new List<ScenarioSupply>();
            foreach (XElement item in ReadArray(element))
            {
                var fields = ReadObject(item, "id", "definitionId");
                supply.Add(new ScenarioSupply(ReadLong(fields["id"]), ReadString(fields["definitionId"])));
            }

            return supply;
        }

        private static List<OpeningEntry> ReadEntries(XElement element)
        {
            var entries = new List<OpeningEntry>();
            foreach (XElement item in ReadArray(element))
            {
                var fields = ReadObject(item, "id", "kind", "targetId", "amountCents");
                entries.Add(new OpeningEntry(ReadLong(fields["id"]), ReadKind(fields["kind"]), ReadLong(fields["targetId"]), ReadLong(fields["amountCents"])));
            }

            return entries;
        }

        private static OpeningKind ReadKind(XElement element)
        {
            string kind = ReadString(element);
            if (kind == "bank")
                return OpeningKind.Bank;
            if (kind == "parcel")
                return OpeningKind.Parcel;
            if (kind == "supply")
                return OpeningKind.Supply;
            throw new InvalidDataException("Unknown opening entry kind.");
        }

        private static Dictionary<string, XElement> ReadObject(XElement element, params string[] expected)
        {
            RequireType(element, "object");
            var fields = new Dictionary<string, XElement>(StringComparer.Ordinal);
            foreach (XElement field in element.Elements())
            {
                string name = field.Name.ToString();
                if (!expected.Contains(name, StringComparer.Ordinal) || !fields.TryAdd(name, field))
                    throw new InvalidDataException("Unexpected or repeated career scenario field.");
            }

            if (fields.Count != expected.Length)
                throw new InvalidDataException("Required career scenario field is missing.");

            return fields;
        }

        private static IEnumerable<XElement> ReadArray(XElement element)
        {
            RequireType(element, "array");
            return element.Elements();
        }

        private static int ReadInt(XElement element)
        {
            long value = ReadLong(element);
            if (value > int.MaxValue)
                throw new InvalidDataException("Career scenario integer is outside the 32-bit range.");
            return (int)value;
        }

        private static long ReadLong(XElement element)
        {
            RequireType(element, "number");
            string text = element.Value;
            if (!IsCanonicalNonNegative(text))
                throw new InvalidDataException("Career scenario integers must be canonical non-negative decimals.");
            if (!long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out long value))
                throw new InvalidDataException("Career scenario integer is outside the 64-bit range.");
            return value;
        }

        private static bool IsCanonicalNonNegative(string text)
        {
            if (string.IsNullOrEmpty(text) || text[0] == '0')
                return text == "0";
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] < '0' || text[i] > '9')
                    return false;
            }

            return true;
        }

        private static DateTime ReadEpoch(XElement element)
        {
            string text = ReadString(element);
            if (!DateTime.TryParseExact(text, "yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime epoch)
                || epoch.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture) != text)
                throw new InvalidDataException("Scenario epoch must be a calendar minute without a time zone.");
            return epoch;
        }

        private static string ReadString(XElement element)
        {
            RequireType(element, "string");
            return element.Value;
        }

        private static void RequireType(XElement element, string expected)
        {
            if (element == null || (string)element.Attribute("type") != expected || element.Attributes().Any(attribute => attribute.Name != "type"))
                throw new InvalidDataException($"Expected a career scenario JSON {expected}.");
        }
    }
}
