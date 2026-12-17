using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace CampingEmpire.Core
{
    public sealed partial class MachineYard
    {
        private const int SaveVersion = 1;
        private const string EmptyActor = "-";

        public string Save()
        {
            var builder = new StringBuilder();
            builder.Append(SaveVersion.ToString(CultureInfo.InvariantCulture)).Append('\n');
            builder.Append("clock ").Append(clock.ToString(CultureInfo.InvariantCulture)).Append('\n');
            builder.Append("paused ").Append(paused ? "1" : "0").Append('\n');
            builder.Append("viewer ").Append(viewer.ToString(CultureInfo.InvariantCulture)).Append('\n');
            var ids = SortedKeys();
            builder.Append("machines ").Append(ids.Count.ToString(CultureInfo.InvariantCulture)).Append('\n');
            for (int i = 0; i < ids.Count; i++)
            {
                MachineState item = machines[ids[i]];
                builder.Append(item.Id).Append(' ').Append(((int)item.Kind).ToString(CultureInfo.InvariantCulture));
                builder.Append(' ').Append(item.Place.ToString(CultureInfo.InvariantCulture));
                builder.Append(' ').Append(item.Fuel.ToString(CultureInfo.InvariantCulture));
                builder.Append(' ').Append(item.Runtime.ToString(CultureInfo.InvariantCulture));
                builder.Append(' ').Append(item.Holder ?? EmptyActor);
                builder.Append(' ').Append(item.Occupant ?? EmptyActor).Append('\n');
            }

            return builder.ToString();
        }

        public static MachineYard Load(string text)
        {
            if (text == null)
                throw new ArgumentNullException(nameof(text));
            if (!text.StartsWith(SaveVersion.ToString(CultureInfo.InvariantCulture) + "\n", StringComparison.Ordinal))
                throw new InvalidDataException("Yard save is unreadable.");

            using var reader = new StringReader(text);
            reader.ReadLine();
            var yard = Open();
            yard.clock = ReadCount(reader, "clock");
            yard.paused = ReadFlag(reader, "paused");
            yard.viewer = ReadCount(reader, "viewer");
            yard.ReadMachines(reader);
            if (reader.ReadLine() != null)
                throw new InvalidDataException("Yard save is unreadable.");
            return yard;
        }

        private void ReadMachines(StringReader reader)
        {
            int count = ReadCount(reader, "machines");
            if (count != machines.Count)
                throw new InvalidDataException("Yard save is unreadable.");

            var restored = new HashSet<string>(StringComparer.Ordinal);
            var holders = new HashSet<string>(StringComparer.Ordinal);
            long totalRuntime = 0;
            for (int i = 0; i < count; i++)
            {
                string[] parts = Split(Read(reader), 7);
                if (!machines.TryGetValue(parts[0], out MachineState item) || !restored.Add(item.Id)
                    || ParseCount(parts[1]) != (int)item.Kind)
                    throw new InvalidDataException("Yard save is unreadable.");

                item.Place = ParseCount(parts[2]);
                item.Fuel = ParseCount(parts[3]);
                item.Runtime = ParseCount(parts[4]);
                item.Holder = ActorOrEmpty(parts[5]);
                item.Occupant = ActorOrEmpty(parts[6]);

                if (item.Holder == null ? item.Place != item.Home : !holders.Add(item.Holder))
                    throw new InvalidDataException("Yard save is unreadable.");
                if (item.Occupant != null && (!item.CanBoard || item.Occupant != item.Holder))
                    throw new InvalidDataException("Yard save is unreadable.");

                // Version 1 has no refuelling and attachments never run under their own power.
                if (item.Runtime > clock || (!item.CanBoard && !item.Carried && item.Runtime != 0)
                    || (long)item.Runtime * BurnPerMinute + item.Fuel != OpeningFuel)
                    throw new InvalidDataException("Yard save is unreadable.");
                totalRuntime += item.Runtime;
            }

            // Only the player and keeper can operate machines in this format.
            if (totalRuntime > 2L * clock)
                throw new InvalidDataException("Yard save is unreadable.");
            foreach (MachineState item in machines.Values)
            {
                if (Hits(item, item.Place))
                    throw new InvalidDataException("Yard save is unreadable.");
            }
        }

        private static string ActorOrEmpty(string token)
        {
            if (token == EmptyActor)
                return null;
            if (KnownActor(token))
                return token;
            throw new InvalidDataException("Yard save is unreadable.");
        }

        private static bool ReadFlag(StringReader reader, string name)
        {
            int flag = ReadCount(reader, name);
            if (flag != 0 && flag != 1)
                throw new InvalidDataException("Yard save is unreadable.");
            return flag == 1;
        }

        private static int ReadCount(StringReader reader, string name)
        {
            string line = Read(reader);
            string prefix = name + " ";
            if (!line.StartsWith(prefix, StringComparison.Ordinal))
                throw new InvalidDataException("Yard save is unreadable.");
            return ParseCount(line.Substring(prefix.Length));
        }

        private static int ParseCount(string text)
        {
            if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int value))
                throw new InvalidDataException("Yard save is unreadable.");
            return value;
        }

        private static string Read(StringReader reader)
        {
            string line = reader.ReadLine();
            if (line == null)
                throw new InvalidDataException("Yard save is unreadable.");
            return line;
        }

        private static string[] Split(string line, int count)
        {
            string[] parts = line.Split(new[] { ' ' }, StringSplitOptions.None);
            if (parts.Length != count)
                throw new InvalidDataException("Yard save is unreadable.");
            return parts;
        }
    }
}
