using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using CampingEmpire.Core;

namespace CampingEmpire.Infrastructure
{
    public static class SaveJson
    {
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

        public static byte[] Encode(SaveDocument document)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));
            return Finish(document.Schema, EncodeBody(document));
        }

        public static byte[] EncodeSchema0(DateTime scenarioEpoch, long elapsedMinutes, ulong seed, IReadOnlyList<ResourceStock> resources)
        {
            if (resources == null) throw new ArgumentNullException(nameof(resources));
            // Constructing the clock rejects epochs and minute counts the simulation cannot restore.
            _ = new SimClock(scenarioEpoch, elapsedMinutes);
            var body = new StringBuilder();
            body.Append("{\"epoch\":");
            Quoted(body, FormatEpoch(scenarioEpoch));
            body.Append(",\"elapsedMinutes\":");
            Quoted(body, elapsedMinutes);
            body.Append(",\"seed\":");
            Quoted(body, seed);
            body.Append(",\"resources\":");
            AppendResources(body, resources);
            body.Append('}');
            return Finish(0, body);
        }

        public static SaveDocument Decode(byte[] document, string catalogHash) => Decode(document, catalogHash, null);

        public static SaveDocument Decode(byte[] document, string catalogHash, IReadOnlyList<ModIdentity> activeMods)
        {
            if (!SaveDocument.IsCatalogHash(catalogHash))
                throw new InvalidDataException("Save catalog hash must be 64 lowercase hex characters.");

            ParsedSave parsed = Parse(document);
            if (parsed.Schema == 0)
            {
                SaveDocument migrated = SaveDocument.MigrateSchema0(parsed.Epoch, parsed.ElapsedMinutes, parsed.Seed, parsed.Resources, catalogHash);
                migrated.RequireActiveMods(activeMods);
                return migrated;
            }

            if (!string.Equals(parsed.Document.CatalogHash, catalogHash, StringComparison.Ordinal))
                throw new InvalidDataException("The content catalog does not match the save.");

            parsed.Document.RequireActiveMods(activeMods);
            return parsed.Document;
        }

        public static bool IsPublishable(byte[] document)
        {
            try
            {
                Parse(document);
                return true;
            }
            catch (InvalidDataException)
            {
                return false;
            }
        }

        private static byte[] Finish(int schema, StringBuilder body)
        {
            byte[] bodyBytes = Utf8.GetBytes(body.ToString());
            string checksum;
            using (var sha256 = SHA256.Create())
                checksum = BitConverter.ToString(sha256.ComputeHash(bodyBytes)).Replace("-", string.Empty).ToLowerInvariant();

            var file = new StringBuilder(body.Length + 160);
            file.Append("{\"header\":{\"magic\":");
            Quoted(file, SaveDocument.Magic);
            file.Append(",\"schemaVersion\":").Append(schema.ToString(CultureInfo.InvariantCulture));
            file.Append(",\"checksum\":");
            Quoted(file, checksum);
            file.Append("},\"body\":");
            file.Append(body);
            file.Append('}');
            byte[] encoded = Utf8.GetBytes(file.ToString());
            if (encoded.Length > SaveLimits.MaximumDocumentBytes)
                throw new InvalidDataException("The save document exceeds the size limit.");
            return encoded;
        }

        private static StringBuilder EncodeBody(SaveDocument document)
        {
            PersistedSimulation simulation = document.Simulation;
            var body = new StringBuilder();
            body.Append("{\"catalogHash\":");
            Quoted(body, document.CatalogHash);
            body.Append(",\"seed\":");
            Quoted(body, document.Seed);
            body.Append(",\"epoch\":");
            Quoted(body, FormatEpoch(simulation.ScenarioEpoch));
            body.Append(",\"elapsedMinutes\":");
            Quoted(body, simulation.ElapsedMinutes);
            body.Append(",\"revision\":");
            Quoted(body, simulation.Revision);
            body.Append(",\"lastIssuedId\":");
            Quoted(body, document.LastIssuedId);
            body.Append(",\"commandSequence\":");
            Quoted(body, simulation.CommandSequence);
            body.Append(",\"mods\":[");
            if (document.Schema == 1)
                Quoted(body, SaveDocument.BaseMod);
            else
            {
                for (int i = 0; i < document.DocumentedMods.Count; i++)
                {
                    if (i != 0) body.Append(',');
                    ModIdentity mod = document.DocumentedMods[i];
                    body.Append("{\"id\":");
                    Quoted(body, mod.Id);
                    body.Append(",\"version\":");
                    Quoted(body, mod.Version);
                    body.Append('}');
                }
            }

            body.Append("],\"randomStreams\":[");
            for (int i = 0; i < document.RandomStreams.Count; i++)
            {
                if (i != 0) body.Append(',');
                PersistedRandomStream stream = document.RandomStreams[i];
                body.Append("{\"id\":");
                Quoted(body, ((int)stream.Id).ToString(CultureInfo.InvariantCulture));
                body.Append(",\"state\":");
                Quoted(body, stream.State);
                body.Append('}');
            }

            body.Append("],\"resources\":");
            AppendResources(body, simulation.Resources);
            body.Append(",\"journal\":[");
            for (int i = 0; i < simulation.Journal.Count; i++)
            {
                if (i != 0) body.Append(',');
                PersistedJournalEntry entry = simulation.Journal[i];
                body.Append("{\"commandId\":");
                Quoted(body, entry.CommandId);
                body.Append(",\"actorId\":");
                Quoted(body, entry.ActorId);
                body.Append(",\"minute\":");
                Quoted(body, entry.Minute);
                body.Append(",\"revision\":");
                Quoted(body, entry.Revision);
                body.Append(",\"sourceId\":");
                Quoted(body, entry.Transfer.SourceId);
                body.Append(",\"targetId\":");
                Quoted(body, entry.Transfer.TargetId);
                body.Append(",\"units\":");
                Quoted(body, entry.Transfer.Units);
                body.Append('}');
            }

            body.Append("],\"pendingCommands\":[");
            for (int i = 0; i < simulation.PendingCommands.Count; i++)
            {
                if (i != 0) body.Append(',');
                PersistedCommand command = simulation.PendingCommands[i];
                body.Append("{\"minute\":");
                Quoted(body, command.Minute);
                body.Append(",\"sequence\":");
                Quoted(body, command.Sequence);
                body.Append(",\"id\":");
                Quoted(body, command.Command.Id);
                body.Append(",\"actorId\":");
                Quoted(body, command.Command.ActorId);
                body.Append(",\"expectedRevision\":");
                if (command.Command.ExpectedRevision.HasValue)
                    Quoted(body, command.Command.ExpectedRevision.Value);
                else
                    body.Append("null");
                body.Append(",\"transfers\":[");
                for (int leg = 0; leg < command.Command.Transfers.Count; leg++)
                {
                    if (leg != 0) body.Append(',');
                    AppendTransfer(body, command.Command.Transfers[leg]);
                }

                body.Append("]}");
            }

            body.Append("],\"acceptedCommandIds\":[");
            for (int i = 0; i < simulation.AcceptedCommandIds.Count; i++)
            {
                if (i != 0) body.Append(',');
                Quoted(body, simulation.AcceptedCommandIds[i]);
            }

            body.Append("],\"entities\":[");
            for (int i = 0; i < document.Entities.Count; i++)
            {
                if (i != 0) body.Append(',');
                body.Append("{\"id\":");
                Quoted(body, document.Entities[i].Id);
                body.Append(",\"definitionId\":");
                Quoted(body, document.Entities[i].DefinitionId);
                body.Append('}');
            }

            body.Append("]}");
            return body;
        }

        private static void AppendResources(StringBuilder body, IReadOnlyList<ResourceStock> resources)
        {
            body.Append('[');
            for (int i = 0; i < resources.Count; i++)
            {
                if (i != 0) body.Append(',');
                ResourceStock stock = resources[i];
                body.Append("{\"id\":");
                Quoted(body, stock.Id);
                body.Append(",\"ownerId\":");
                Quoted(body, stock.OwnerId);
                body.Append(",\"resourceTypeId\":");
                Quoted(body, stock.ResourceTypeId);
                body.Append(",\"units\":");
                Quoted(body, stock.Units);
                body.Append(",\"capacity\":");
                Quoted(body, stock.Capacity);
                body.Append('}');
            }

            body.Append(']');
        }

        private static void AppendTransfer(StringBuilder body, ResourceTransfer transfer)
        {
            body.Append("{\"sourceId\":");
            Quoted(body, transfer.SourceId);
            body.Append(",\"targetId\":");
            Quoted(body, transfer.TargetId);
            body.Append(",\"units\":");
            Quoted(body, transfer.Units);
            body.Append('}');
        }

        private static ParsedSave Parse(byte[] document)
        {
            if (document == null || document.Length == 0 || document.Length > SaveLimits.MaximumDocumentBytes)
                throw new InvalidDataException("Invalid save document size.");

            string text;
            try
            {
                text = Utf8.GetString(document);
            }
            catch (DecoderFallbackException error)
            {
                throw new InvalidDataException("Save JSON must be UTF-8.", error);
            }

            int index = 0;
            JsonNode root = ParseValue(text, ref index, 0);
            if (index != text.Length)
                throw new InvalidDataException("Unexpected data after the save JSON object.");

            int headerIndex = 0;
            JsonObject header = ObjectField(root, "header", ref headerIndex);
            int bodyIndex = headerIndex;
            JsonNode bodyNode = Field(AsObject(root), "body", ref bodyIndex);
            End(AsObject(root), bodyIndex);
            int field = 0;
            string magic = ReadString(Field(header, "magic", ref field));
            int schema = ReadSchema(Field(header, "schemaVersion", ref field));
            string checksum = ReadString(Field(header, "checksum", ref field));
            End(header, field);
            if (magic != SaveDocument.Magic)
                throw new InvalidDataException("Save magic does not match.");
            if (schema > SaveDocument.CurrentSchemaVersion)
                throw new InvalidDataException($"Unsupported future save schema {schema}.");
            if (schema < 0)
                throw new InvalidDataException("Unsupported save schema.");

            ParsedSave parsed = schema == 0 ? ParseSchema0(bodyNode) : schema == 1 ? ParseSchema1(bodyNode) : ParseSchema2(bodyNode);
            byte[] canonical = schema == 0
                ? EncodeSchema0(parsed.Epoch, parsed.ElapsedMinutes, parsed.Seed, parsed.Resources)
                : Encode(parsed.Document);
            if (!BytesEqual(document, canonical))
                throw new InvalidDataException(Checksum(BodyBytes(canonical)) == checksum
                    ? "Save JSON is not in canonical form."
                    : "Save checksum does not match.");
            return parsed;
        }

        private static ParsedSave ParseSchema0(JsonNode bodyNode)
        {
            JsonObject body = AsObject(bodyNode);
            int field = 0;
            DateTime epoch = ReadEpoch(Field(body, "epoch", ref field));
            long elapsed = ReadLong(Field(body, "elapsedMinutes", ref field), false);
            ulong seed = ReadUInt64(Field(body, "seed", ref field));
            var resources = ReadResources(Field(body, "resources", ref field));
            End(body, field);
            // Reject content the simulation cannot restore before treating the file as publishable.
            _ = new PersistedSimulation(epoch, elapsed, 0, 0, resources, Array.Empty<PersistedJournalEntry>(),
                Array.Empty<PersistedCommand>(), Array.Empty<long>());
            return new ParsedSave(0, epoch, elapsed, seed, resources, null);
        }

        private static ParsedSave ParseSchema1(JsonNode bodyNode)
        {
            JsonObject body = AsObject(bodyNode);
            int field = 0;
            string catalogHash = ReadString(Field(body, "catalogHash", ref field));
            ulong seed = ReadUInt64(Field(body, "seed", ref field));
            DateTime epoch = ReadEpoch(Field(body, "epoch", ref field));
            long elapsed = ReadLong(Field(body, "elapsedMinutes", ref field), false);
            long revision = ReadLong(Field(body, "revision", ref field), false);
            long lastIssued = ReadLong(Field(body, "lastIssuedId", ref field), false);
            long sequence = ReadLong(Field(body, "commandSequence", ref field), false);
            var mods = ReadStrings(Field(body, "mods", ref field));
            var streams = ReadStreams(Field(body, "randomStreams", ref field));
            var resources = ReadResources(Field(body, "resources", ref field));
            var journal = ReadJournal(Field(body, "journal", ref field));
            var pending = ReadPending(Field(body, "pendingCommands", ref field));
            var accepted = ReadLongs(Field(body, "acceptedCommandIds", ref field));
            var entities = ReadEntities(Field(body, "entities", ref field));
            End(body, field);
            var simulation = new PersistedSimulation(epoch, elapsed, revision, sequence, resources, journal, pending, accepted);
            var document = new SaveDocument(catalogHash, seed, simulation, lastIssued, streams, entities, mods);
            return new ParsedSave(1, epoch, elapsed, seed, resources, document);
        }

        private static ParsedSave ParseSchema2(JsonNode bodyNode)
        {
            JsonObject body = AsObject(bodyNode);
            int field = 0;
            string catalogHash = ReadString(Field(body, "catalogHash", ref field));
            ulong seed = ReadUInt64(Field(body, "seed", ref field));
            DateTime epoch = ReadEpoch(Field(body, "epoch", ref field));
            long elapsed = ReadLong(Field(body, "elapsedMinutes", ref field), false);
            long revision = ReadLong(Field(body, "revision", ref field), false);
            long lastIssued = ReadLong(Field(body, "lastIssuedId", ref field), false);
            long sequence = ReadLong(Field(body, "commandSequence", ref field), false);
            var mods = ReadMods(Field(body, "mods", ref field));
            var streams = ReadStreams(Field(body, "randomStreams", ref field));
            var resources = ReadResources(Field(body, "resources", ref field));
            var journal = ReadJournal(Field(body, "journal", ref field));
            var pending = ReadPending(Field(body, "pendingCommands", ref field));
            var accepted = ReadLongs(Field(body, "acceptedCommandIds", ref field));
            var entities = ReadEntities(Field(body, "entities", ref field));
            End(body, field);
            var simulation = new PersistedSimulation(epoch, elapsed, revision, sequence, resources, journal, pending, accepted);
            var document = new SaveDocument(catalogHash, seed, simulation, lastIssued, streams, entities, mods);
            return new ParsedSave(2, epoch, elapsed, seed, resources, document);
        }

        private static byte[] BodyBytes(byte[] canonical)
        {
            string text = Utf8.GetString(canonical);
            const string marker = ",\"body\":";
            int start = text.IndexOf(marker, StringComparison.Ordinal);
            if (start < 0 || text[text.Length - 1] != '}')
                throw new InvalidDataException("Canonical save body is missing.");
            return Utf8.GetBytes(text.Substring(start + marker.Length, text.Length - (start + marker.Length) - 1));
        }

        private static string Checksum(byte[] body)
        {
            using var sha256 = SHA256.Create();
            return BitConverter.ToString(sha256.ComputeHash(body)).Replace("-", string.Empty).ToLowerInvariant();
        }

        private static bool BytesEqual(byte[] left, byte[] right)
        {
            if (left.Length != right.Length)
                return false;
            for (int i = 0; i < left.Length; i++)
            {
                if (left[i] != right[i])
                    return false;
            }

            return true;
        }

        private static List<ResourceStock> ReadResources(JsonNode node)
        {
            JsonArray array = AsArray(node);
            var resources = new List<ResourceStock>(array.Items.Count);
            foreach (JsonNode item in array.Items)
            {
                JsonObject stock = AsObject(item);
                int field = 0;
                long id = ReadLong(Field(stock, "id", ref field), false);
                long owner = ReadLong(Field(stock, "ownerId", ref field), false);
                long type = ReadLong(Field(stock, "resourceTypeId", ref field), false);
                long units = ReadLong(Field(stock, "units", ref field), false);
                long capacity = ReadLong(Field(stock, "capacity", ref field), false);
                End(stock, field);
                try
                {
                    resources.Add(new ResourceStock(id, owner, type, units, capacity));
                }
                catch (ArgumentOutOfRangeException error)
                {
                    throw new InvalidDataException("Resource stock is outside the supported range.", error);
                }
            }

            return resources;
        }

        private static List<PersistedJournalEntry> ReadJournal(JsonNode node)
        {
            JsonArray array = AsArray(node);
            var journal = new List<PersistedJournalEntry>(array.Items.Count);
            foreach (JsonNode item in array.Items)
            {
                JsonObject entry = AsObject(item);
                int field = 0;
                long command = ReadLong(Field(entry, "commandId", ref field), false);
                long actor = ReadLong(Field(entry, "actorId", ref field), false);
                long minute = ReadLong(Field(entry, "minute", ref field), false);
                long revision = ReadLong(Field(entry, "revision", ref field), false);
                long source = ReadLong(Field(entry, "sourceId", ref field), false);
                long target = ReadLong(Field(entry, "targetId", ref field), false);
                long units = ReadLong(Field(entry, "units", ref field), false);
                End(entry, field);
                journal.Add(new PersistedJournalEntry(command, actor, minute, revision, new ResourceTransfer(source, target, units)));
            }

            return journal;
        }

        private static List<PersistedCommand> ReadPending(JsonNode node)
        {
            JsonArray array = AsArray(node);
            var pending = new List<PersistedCommand>(array.Items.Count);
            foreach (JsonNode item in array.Items)
            {
                JsonObject command = AsObject(item);
                int field = 0;
                long minute = ReadLong(Field(command, "minute", ref field), false);
                long sequence = ReadLong(Field(command, "sequence", ref field), false);
                long id = ReadLong(Field(command, "id", ref field), false);
                long actor = ReadLong(Field(command, "actorId", ref field), false);
                JsonNode expectedNode = Field(command, "expectedRevision", ref field);
                long? expected = expectedNode is JsonNull ? (long?)null : ReadLong(expectedNode, false);
                var transfers = new List<ResourceTransfer>();
                foreach (JsonNode leg in AsArray(Field(command, "transfers", ref field)).Items)
                {
                    JsonObject transfer = AsObject(leg);
                    int transferField = 0;
                    long source = ReadLong(Field(transfer, "sourceId", ref transferField), true);
                    long target = ReadLong(Field(transfer, "targetId", ref transferField), true);
                    long units = ReadLong(Field(transfer, "units", ref transferField), true);
                    End(transfer, transferField);
                    transfers.Add(new ResourceTransfer(source, target, units));
                }

                End(command, field);
                pending.Add(new PersistedCommand(minute, sequence, new TransferResourcesCommand(id, actor, expected, transfers)));
            }

            return pending;
        }

        private static List<PersistedRandomStream> ReadStreams(JsonNode node)
        {
            JsonArray array = AsArray(node);
            var streams = new List<PersistedRandomStream>(array.Items.Count);
            foreach (JsonNode item in array.Items)
            {
                JsonObject stream = AsObject(item);
                int field = 0;
                long id = ReadLong(Field(stream, "id", ref field), false);
                ulong state = ReadUInt64(Field(stream, "state", ref field));
                End(stream, field);
                if (id < 1 || id > 5)
                    throw new InvalidDataException("Unknown random stream.");
                streams.Add(new PersistedRandomStream((RandomStreamId)id, state));
            }

            return streams;
        }

        private static List<EntityEntry> ReadEntities(JsonNode node)
        {
            JsonArray array = AsArray(node);
            var entities = new List<EntityEntry>(array.Items.Count);
            foreach (JsonNode item in array.Items)
            {
                JsonObject entity = AsObject(item);
                int field = 0;
                long id = ReadLong(Field(entity, "id", ref field), false);
                string definition = ReadString(Field(entity, "definitionId", ref field));
                End(entity, field);
                entities.Add(new EntityEntry(id, definition));
            }

            return entities;
        }

        private static List<long> ReadLongs(JsonNode node)
        {
            JsonArray array = AsArray(node);
            var values = new List<long>(array.Items.Count);
            foreach (JsonNode item in array.Items)
                values.Add(ReadLong(item, false));
            return values;
        }

        private static List<ModIdentity> ReadMods(JsonNode node)
        {
            JsonArray array = AsArray(node);
            if (array.Items.Count > SaveLimits.MaximumMods)
                throw new InvalidDataException("The save mod list is outside the supported range.");

            var mods = new List<ModIdentity>(array.Items.Count);
            foreach (JsonNode item in array.Items)
            {
                JsonObject mod = AsObject(item);
                int field = 0;
                string id = ReadString(Field(mod, "id", ref field));
                long version = ReadLong(Field(mod, "version", ref field), false);
                End(mod, field);
                if (version > int.MaxValue)
                    throw new InvalidDataException("Mod version is outside the 32-bit range.");
                mods.Add(new ModIdentity(id, (int)version));
            }

            return mods;
        }

        private static List<string> ReadStrings(JsonNode node)
        {
            JsonArray array = AsArray(node);
            var values = new List<string>(array.Items.Count);
            foreach (JsonNode item in array.Items)
                values.Add(ReadString(item));
            return values;
        }

        private static int ReadSchema(JsonNode node)
        {
            if (!(node is JsonNumber number) || !IsCanonicalInteger(number.Text, false)
                || !int.TryParse(number.Text, NumberStyles.None, CultureInfo.InvariantCulture, out int schema))
                throw new InvalidDataException("Save schema version must be a canonical integer.");
            return schema;
        }

        private static DateTime ReadEpoch(JsonNode node)
        {
            string text = ReadString(node);
            if (!DateTime.TryParseExact(text, "yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime epoch)
                || FormatEpoch(epoch) != text)
                throw new InvalidDataException("Save epoch must be a calendar minute without a time zone.");
            return epoch;
        }

        private static string FormatEpoch(DateTime epoch) => epoch.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);

        private static string ReadString(JsonNode node)
        {
            if (node is JsonString value)
                return value.Text;
            throw new InvalidDataException("Expected a save JSON string.");
        }

        private static long ReadLong(JsonNode node, bool negativeAllowed)
        {
            string text = ReadString(node);
            if (!IsCanonicalInteger(text, negativeAllowed))
                throw new InvalidDataException("Save integers must be canonical decimals.");
            if (!long.TryParse(text, negativeAllowed ? NumberStyles.AllowLeadingSign : NumberStyles.None,
                CultureInfo.InvariantCulture, out long value))
                throw new InvalidDataException("Save integer is outside the 64-bit range.");
            if (!negativeAllowed && value < 0)
                throw new InvalidDataException("Save integer must be non-negative.");
            return value;
        }

        private static ulong ReadUInt64(JsonNode node)
        {
            string text = ReadString(node);
            if (!IsCanonicalInteger(text, false) || !ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out ulong value))
                throw new InvalidDataException("Save integer is outside the unsigned 64-bit range.");
            return value;
        }

        private static bool IsCanonicalInteger(string text, bool negativeAllowed)
        {
            if (string.IsNullOrEmpty(text))
                return false;
            int start = 0;
            if (text[0] == '-')
            {
                if (!negativeAllowed || text.Length == 1)
                    return false;
                start = 1;
            }

            if (text[start] == '0')
                return start == 0 && text.Length == 1;
            for (int i = start; i < text.Length; i++)
            {
                if (text[i] < '0' || text[i] > '9')
                    return false;
            }

            return true;
        }

        private static JsonObject ObjectField(JsonNode node, string name, ref int index)
            => AsObject(Field(AsObject(node), name, ref index));

        private static JsonNode Field(JsonObject obj, string name, ref int index)
        {
            if (obj == null || index >= obj.Fields.Count || obj.Fields[index].Name != name)
                throw new InvalidDataException("Unexpected or missing save field.");
            return obj.Fields[index++].Value;
        }

        private static void End(JsonObject obj, int index)
        {
            if (index != obj.Fields.Count)
                throw new InvalidDataException("Unexpected save field.");
        }

        private static JsonObject AsObject(JsonNode node)
        {
            if (node is JsonObject obj)
                return obj;
            throw new InvalidDataException("Expected a save JSON object.");
        }

        private static JsonArray AsArray(JsonNode node)
        {
            if (node is JsonArray array)
                return array;
            throw new InvalidDataException("Expected a save JSON array.");
        }

        private static JsonNode ParseValue(string text, ref int index, int depth)
        {
            if (depth > 8)
                throw new InvalidDataException("Save JSON exceeds the nesting limit.");
            if (index >= text.Length)
                throw new InvalidDataException("Incomplete save JSON.");

            char current = text[index];
            if (current == '{') return ParseObject(text, ref index, depth + 1);
            if (current == '[') return ParseArray(text, ref index, depth + 1);
            if (current == '"') return new JsonString(ParseString(text, ref index));
            if (current == 'n' && Match(text, ref index, "null")) return new JsonNull();
            if (current == '-' || (current >= '0' && current <= '9')) return new JsonNumber(ParseNumber(text, ref index));
            throw new InvalidDataException("Malformed save JSON.");
        }

        private static JsonObject ParseObject(string text, ref int index, int depth)
        {
            index++;
            var fields = new List<(string Name, JsonNode Value)>();
            if (index < text.Length && text[index] == '}')
            {
                index++;
                return new JsonObject(fields);
            }

            while (index < text.Length)
            {
                if (text[index] != '"')
                    throw new InvalidDataException("Malformed save JSON.");
                string name = ParseString(text, ref index);
                Expect(text, ref index, ':');
                JsonNode value = ParseValue(text, ref index, depth);
                foreach (var field in fields)
                {
                    if (field.Name == name)
                        throw new InvalidDataException("Repeated save field.");
                }

                fields.Add((name, value));
                if (fields.Count > 16)
                    throw new InvalidDataException("Save object exceeds the field limit.");
                if (index < text.Length && text[index] == ',')
                {
                    index++;
                    continue;
                }

                Expect(text, ref index, '}');
                return new JsonObject(fields);
            }

            throw new InvalidDataException("Incomplete save JSON.");
        }

        private static JsonArray ParseArray(string text, ref int index, int depth)
        {
            index++;
            var items = new List<JsonNode>();
            if (index < text.Length && text[index] == ']')
            {
                index++;
                return new JsonArray(items);
            }

            while (index < text.Length)
            {
                items.Add(ParseValue(text, ref index, depth));
                if (items.Count > SaveLimits.MaximumJournalEntries)
                    throw new InvalidDataException("Save array exceeds the length limit.");
                if (index < text.Length && text[index] == ',')
                {
                    index++;
                    continue;
                }

                Expect(text, ref index, ']');
                return new JsonArray(items);
            }

            throw new InvalidDataException("Incomplete save JSON.");
        }

        private static string ParseString(string text, ref int index)
        {
            index++;
            var builder = new StringBuilder();
            while (index < text.Length)
            {
                char current = text[index++];
                if (current == '"')
                    return builder.ToString();
                if (current == '\\')
                {
                    if (index >= text.Length)
                        throw new InvalidDataException("Incomplete save JSON.");
                    char escaped = text[index++];
                    switch (escaped)
                    {
                        case '"':
                        case '\\':
                        case '/':
                            builder.Append(escaped);
                            break;
                        case 'b': builder.Append('\b'); break;
                        case 'f': builder.Append('\f'); break;
                        case 'n': builder.Append('\n'); break;
                        case 'r': builder.Append('\r'); break;
                        case 't': builder.Append('\t'); break;
                        case 'u':
                            if (index + 4 > text.Length)
                                throw new InvalidDataException("Incomplete save JSON.");
                            int code = 0;
                            for (int i = 0; i < 4; i++)
                            {
                                char hex = text[index++];
                                code <<= 4;
                                if (hex >= '0' && hex <= '9') code += hex - '0';
                                else if (hex >= 'a' && hex <= 'f') code += hex - 'a' + 10;
                                else if (hex >= 'A' && hex <= 'F') code += hex - 'A' + 10;
                                else throw new InvalidDataException("Malformed save JSON.");
                            }

                            builder.Append((char)code);
                            break;
                        default:
                            throw new InvalidDataException("Malformed save JSON.");
                    }
                }
                else if (current < 0x20)
                    throw new InvalidDataException("Save JSON contains an unescaped control character.");
                else
                    builder.Append(current);

                if (builder.Length > 127)
                    throw new InvalidDataException("Save string exceeds the length limit.");
            }

            throw new InvalidDataException("Incomplete save JSON.");
        }

        private static string ParseNumber(string text, ref int index)
        {
            int start = index;
            if (text[index] == '-')
                index++;
            if (index >= text.Length || text[index] < '0' || text[index] > '9')
                throw new InvalidDataException("Malformed save JSON.");
            if (text[index] == '0')
                index++;
            else
            {
                while (index < text.Length && text[index] >= '0' && text[index] <= '9')
                    index++;
            }

            if (index < text.Length && (text[index] == '.' || text[index] == 'e' || text[index] == 'E'))
                throw new InvalidDataException("Save JSON numbers must be integers.");
            return text.Substring(start, index - start);
        }

        private static bool Match(string text, ref int index, string expected)
        {
            if (index + expected.Length > text.Length || text.Substring(index, expected.Length) != expected)
                throw new InvalidDataException("Malformed save JSON.");
            index += expected.Length;
            return true;
        }

        private static void Expect(string text, ref int index, char expected)
        {
            if (index >= text.Length || text[index] != expected)
                throw new InvalidDataException("Malformed save JSON.");
            index++;
        }

        private static void Quoted(StringBuilder builder, string value)
        {
            builder.Append('"');
            foreach (char character in value)
            {
                switch (character)
                {
                    case '"': builder.Append("\\\""); break;
                    case '\\': builder.Append("\\\\"); break;
                    default:
                        if (character < 0x20)
                            builder.Append("\\u").Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
                        else
                            builder.Append(character);
                        break;
                }
            }

            builder.Append('"');
        }

        private static void Quoted(StringBuilder builder, long value)
            => Quoted(builder, value.ToString(CultureInfo.InvariantCulture));

        private static void Quoted(StringBuilder builder, ulong value)
            => Quoted(builder, value.ToString(CultureInfo.InvariantCulture));

        private sealed class ParsedSave
        {
            public int Schema { get; }
            public DateTime Epoch { get; }
            public long ElapsedMinutes { get; }
            public ulong Seed { get; }
            public IReadOnlyList<ResourceStock> Resources { get; }
            public SaveDocument Document { get; }

            public ParsedSave(int schema, DateTime epoch, long elapsedMinutes, ulong seed, IReadOnlyList<ResourceStock> resources, SaveDocument document)
            {
                Schema = schema;
                Epoch = epoch;
                ElapsedMinutes = elapsedMinutes;
                Seed = seed;
                Resources = resources;
                Document = document;
            }
        }

        private abstract class JsonNode { }
        private sealed class JsonNull : JsonNode { }
        private sealed class JsonNumber : JsonNode
        {
            public string Text { get; }
            public JsonNumber(string text) => Text = text;
        }
        private sealed class JsonString : JsonNode
        {
            public string Text { get; }
            public JsonString(string text) => Text = text;
        }
        private sealed class JsonArray : JsonNode
        {
            public List<JsonNode> Items { get; }
            public JsonArray(List<JsonNode> items) => Items = items;
        }
        private sealed class JsonObject : JsonNode
        {
            public List<(string Name, JsonNode Value)> Fields { get; }
            public JsonObject(List<(string Name, JsonNode Value)> fields) => Fields = fields;
        }
    }
}
