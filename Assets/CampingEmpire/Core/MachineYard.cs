using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace CampingEmpire.Core
{
    public enum MachineKind
    {
        Rider = 1,
        Trimmer = 2,
        Washer = 3,
        Cart = 4,
        Tractor = 5,
        Van = 6,
        Trailer = 7,
        Plow = 8
    }

    public enum DetailBand
    {
        Near = 1,
        Mid = 2,
        Far = 3
    }

    public sealed class WorkMachine
    {
        public string Id { get; }
        public MachineKind Kind { get; }
        public int Place { get; }
        public int Home { get; }
        public int Length { get; }
        public int Fuel { get; }
        public int Runtime { get; }
        public string Holder { get; }
        public string Occupant { get; }
        public DetailBand Detail { get; }

        internal WorkMachine(string id, MachineKind kind, int place, int home, int length, int fuel, int runtime,
            string holder, string occupant, DetailBand detail)
        {
            Id = id;
            Kind = kind;
            Place = place;
            Home = home;
            Length = length;
            Fuel = fuel;
            Runtime = runtime;
            Holder = holder;
            Occupant = occupant;
            Detail = detail;
        }
    }

    /// <summary>
    /// Eight work machines share one yard. One actor holds one machine. Fuel burns only while that machine is in use.
    /// Overlap rejects the move. Return spends nothing. The yard does not post and does not draw a random number.
    /// </summary>
    public sealed class MachineYard
    {
        public const int OpeningFuel = 40;
        public const int BurnPerMinute = 1;
        public const int NearCentimeters = 2_000;
        public const int MidCentimeters = 8_000;
        public const string PlayerId = "actor.player";
        public const string KeeperId = "actor.keeper";
        public const string RiderId = "rig.rider";
        public const string TrimmerId = "rig.trimmer";
        public const string WasherId = "rig.washer";
        public const string CartId = "rig.cart";
        public const string TractorId = "rig.tractor";
        public const string VanId = "rig.van";
        public const string TrailerId = "rig.trailer";
        public const string PlowId = "rig.plow";
        public const string PointId = "point.yard";

        private const int SaveVersion = 1;
        private const string EmptyActor = "-";

        private readonly Dictionary<string, Item> machines = new Dictionary<string, Item>(StringComparer.Ordinal);
        private int clock;
        private int viewer;
        private bool paused;

        public bool Paused => paused;

        public int Clock => clock;

        public int Viewer => viewer;

        public static MachineYard Open()
        {
            var yard = new MachineYard();
            yard.Add(RiderId, MachineKind.Rider, 0, 200);
            yard.Add(TrimmerId, MachineKind.Trimmer, 300, 80);
            yard.Add(WasherId, MachineKind.Washer, 500, 90);
            yard.Add(CartId, MachineKind.Cart, 800, 250);
            yard.Add(TractorId, MachineKind.Tractor, 1_200, 400);
            yard.Add(VanId, MachineKind.Van, 1_800, 500);
            yard.Add(TrailerId, MachineKind.Trailer, 2_500, 350);
            yard.Add(PlowId, MachineKind.Plow, 3_000, 180);
            return yard;
        }

        public WorkMachine Board(string machineId, string actorId)
        {
            if (paused)
                throw new InvalidDataException("Yard is paused.");
            Item item = Require(machineId);
            RequireActor(actorId);
            if (!Rideable(item.Kind))
                throw new InvalidDataException("Machine is not ridden.");
            if (string.Equals(item.Occupant, actorId, StringComparison.Ordinal))
                throw new InvalidDataException("Actor is already aboard.");
            Item held = HeldBy(actorId);
            if (held != null && !string.Equals(held.Id, item.Id, StringComparison.Ordinal))
                throw new InvalidDataException("Actor already holds a machine.");
            if (item.Holder != null && !string.Equals(item.Holder, actorId, StringComparison.Ordinal))
                throw new InvalidDataException("Machine is reserved.");
            if (item.Occupant != null)
                throw new InvalidDataException("Machine is occupied.");
            item.Holder = actorId;
            item.Occupant = actorId;
            return Copy(item);
        }

        public WorkMachine Disembark(string machineId, string actorId)
        {
            if (paused)
                throw new InvalidDataException("Yard is paused.");
            Item item = Require(machineId);
            RequireActor(actorId);
            if (!string.Equals(item.Occupant, actorId, StringComparison.Ordinal))
                throw new InvalidDataException("Actor is not aboard.");
            item.Occupant = null;
            return Copy(item);
        }

        public WorkMachine Reserve(string machineId, string actorId)
        {
            if (paused)
                throw new InvalidDataException("Yard is paused.");
            Item item = Require(machineId);
            RequireActor(actorId);
            Item held = HeldBy(actorId);
            if (held != null && !string.Equals(held.Id, item.Id, StringComparison.Ordinal))
                throw new InvalidDataException("Actor already holds a machine.");
            if (item.Holder != null)
                throw new InvalidDataException("Machine is reserved.");
            item.Holder = actorId;
            return Copy(item);
        }

        public WorkMachine Move(string machineId, string actorId, int place)
        {
            if (paused)
                throw new InvalidDataException("Yard is paused.");
            Item item = Require(machineId);
            RequireActor(actorId);
            if (!string.Equals(item.Holder, actorId, StringComparison.Ordinal))
                throw new InvalidDataException("Actor does not hold the machine.");
            if (Rideable(item.Kind) && !string.Equals(item.Occupant, actorId, StringComparison.Ordinal))
                throw new InvalidDataException("Actor is not aboard.");
            if (place < 0)
                throw new InvalidDataException("Place cannot be negative.");
            if (Hits(item, place))
                throw new InvalidDataException("Machines overlap.");
            item.Place = place;
            return Copy(item);
        }

        public WorkMachine ReturnMachine(string machineId, string actorId)
        {
            if (paused)
                throw new InvalidDataException("Yard is paused.");
            Item item = Require(machineId);
            RequireActor(actorId);
            if (!string.Equals(item.Holder, actorId, StringComparison.Ordinal))
                throw new InvalidDataException("Actor does not hold the machine.");
            if (Hits(item, item.Home))
                throw new InvalidDataException("Machines overlap.");
            item.Place = item.Home;
            item.Occupant = null;
            item.Holder = null;
            return Copy(item);
        }

        public void Tick(int minutes)
        {
            if (minutes < 0)
                throw new InvalidDataException("Yard minutes cannot be negative.");
            if (paused)
                throw new InvalidDataException("Yard is paused.");
            if (minutes == 0)
                return;

            int burn = checked(minutes * BurnPerMinute);
            foreach (Item item in machines.Values)
            {
                if (Burning(item) && item.Fuel < burn)
                    throw new InvalidDataException("Fuel is short.");
            }

            foreach (Item item in machines.Values)
            {
                if (!Burning(item))
                    continue;
                item.Fuel -= burn;
                item.Runtime = checked(item.Runtime + minutes);
            }

            clock = checked(clock + minutes);
        }

        public void Pause() => paused = true;

        public void Resume() => paused = false;

        public int SetViewer(int place)
        {
            if (place < 0)
                throw new InvalidDataException("Place cannot be negative.");
            viewer = place;
            return viewer;
        }

        public DetailBand Detail(string machineId) => Band(Require(machineId).Place);

        public WorkMachine Find(string machineId) => Copy(Require(machineId));

        public IReadOnlyList<WorkMachine> Machines()
        {
            var ids = SortedKeys();
            var copy = new WorkMachine[ids.Count];
            for (int i = 0; i < ids.Count; i++)
                copy[i] = Copy(machines[ids[i]]);
            return copy;
        }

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
                Item item = machines[ids[i]];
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
            if (!text.StartsWith("1\n", StringComparison.Ordinal))
                throw new InvalidDataException("Yard save is unreadable.");

            var yard = new MachineYard();
            var reader = new StringReader(text);
            if (reader.ReadLine() != "1")
                throw new InvalidDataException("Yard save is unreadable.");
            yard.clock = ReadCount(reader, "clock");
            yard.paused = ReadFlag(reader, "paused");
            yard.viewer = ReadCount(reader, "viewer");
            ReadMachines(reader, yard);
            if (reader.ReadLine() != null)
                throw new InvalidDataException("Yard save is unreadable.");
            if (yard.machines.Count != 8 || yard.HeldClash())
                throw new InvalidDataException("Yard save is unreadable.");
            return yard;
        }

        private void Add(string id, MachineKind kind, int home, int length)
        {
            machines.Add(id, new Item(id, kind, home, home, length, OpeningFuel, 0, null, null));
        }

        private bool Hits(Item item, int place)
        {
            foreach (Item other in machines.Values)
            {
                if (string.Equals(other.Id, item.Id, StringComparison.Ordinal))
                    continue;
                long end = (long)place + item.Length;
                long otherEnd = (long)other.Place + other.Length;
                if (place < otherEnd && other.Place < end)
                    return true;
            }

            return false;
        }

        private bool Burning(Item item)
        {
            if (Carried(item.Kind))
                return item.Holder != null;
            if (Rideable(item.Kind))
                return item.Occupant != null;
            return false;
        }

        private Item HeldBy(string actorId)
        {
            foreach (Item item in machines.Values)
            {
                if (string.Equals(item.Holder, actorId, StringComparison.Ordinal))
                    return item;
            }

            return null;
        }

        private bool HeldClash()
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (Item item in machines.Values)
            {
                if (Hits(item, item.Place))
                    return true;
                if (item.Holder == null)
                {
                    if (item.Occupant != null)
                        return true;
                    continue;
                }

                if (!seen.Add(item.Holder))
                    return true;
                if (item.Occupant != null && !string.Equals(item.Occupant, item.Holder, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }

        private DetailBand Band(int place)
        {
            int gap = place - viewer;
            if (gap < 0)
                gap = -gap;
            if (gap <= NearCentimeters)
                return DetailBand.Near;
            if (gap <= MidCentimeters)
                return DetailBand.Mid;
            return DetailBand.Far;
        }

        private static void ReadMachines(StringReader reader, MachineYard yard)
        {
            int count = ReadCount(reader, "machines");
            if (count != 8)
                throw new InvalidDataException("Yard save is unreadable.");
            for (int i = 0; i < count; i++)
            {
                string[] parts = Split(Read(reader), 7);
                if (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int kindValue))
                    throw new InvalidDataException("Yard save is unreadable.");
                var kind = (MachineKind)kindValue;
                if (!Known(kind) || !string.Equals(parts[0], IdFor(kind), StringComparison.Ordinal))
                    throw new InvalidDataException("Yard save is unreadable.");
                int place = ParseCount(parts[2]);
                int fuel = ParseCount(parts[3]);
                int runtime = ParseCount(parts[4]);
                if (yard.machines.ContainsKey(parts[0]))
                    throw new InvalidDataException("Yard save is unreadable.");
                string holder = ActorOrEmpty(parts[5]);
                string occupant = ActorOrEmpty(parts[6]);
                yard.machines.Add(parts[0], new Item(parts[0], kind, place, HomeFor(kind), LengthFor(kind), fuel, runtime,
                    holder, occupant));
            }
        }

        private static string ActorOrEmpty(string token)
        {
            if (string.Equals(token, EmptyActor, StringComparison.Ordinal))
                return null;
            if (string.Equals(token, PlayerId, StringComparison.Ordinal)
                || string.Equals(token, KeeperId, StringComparison.Ordinal))
                return token;
            throw new InvalidDataException("Yard save is unreadable.");
        }

        private static bool Rideable(MachineKind kind) =>
            kind == MachineKind.Rider || kind == MachineKind.Cart || kind == MachineKind.Tractor
            || kind == MachineKind.Van;

        private static bool Carried(MachineKind kind) =>
            kind == MachineKind.Trimmer || kind == MachineKind.Washer;

        private static bool Known(MachineKind kind) =>
            Rideable(kind) || Carried(kind) || kind == MachineKind.Trailer || kind == MachineKind.Plow;

        private static string IdFor(MachineKind kind)
        {
            if (kind == MachineKind.Rider)
                return RiderId;
            if (kind == MachineKind.Trimmer)
                return TrimmerId;
            if (kind == MachineKind.Washer)
                return WasherId;
            if (kind == MachineKind.Cart)
                return CartId;
            if (kind == MachineKind.Tractor)
                return TractorId;
            if (kind == MachineKind.Van)
                return VanId;
            if (kind == MachineKind.Trailer)
                return TrailerId;
            if (kind == MachineKind.Plow)
                return PlowId;
            throw new InvalidDataException("Unknown machine.");
        }

        private static int HomeFor(MachineKind kind)
        {
            if (kind == MachineKind.Rider)
                return 0;
            if (kind == MachineKind.Trimmer)
                return 300;
            if (kind == MachineKind.Washer)
                return 500;
            if (kind == MachineKind.Cart)
                return 800;
            if (kind == MachineKind.Tractor)
                return 1_200;
            if (kind == MachineKind.Van)
                return 1_800;
            if (kind == MachineKind.Trailer)
                return 2_500;
            if (kind == MachineKind.Plow)
                return 3_000;
            throw new InvalidDataException("Unknown machine.");
        }

        private static int LengthFor(MachineKind kind)
        {
            if (kind == MachineKind.Rider)
                return 200;
            if (kind == MachineKind.Trimmer)
                return 80;
            if (kind == MachineKind.Washer)
                return 90;
            if (kind == MachineKind.Cart)
                return 250;
            if (kind == MachineKind.Tractor)
                return 400;
            if (kind == MachineKind.Van)
                return 500;
            if (kind == MachineKind.Trailer)
                return 350;
            if (kind == MachineKind.Plow)
                return 180;
            throw new InvalidDataException("Unknown machine.");
        }

        private Item Require(string machineId)
        {
            if (machineId == null)
                throw new ArgumentNullException(nameof(machineId));
            if (!machines.TryGetValue(machineId, out Item item))
                throw new InvalidDataException("Unknown machine.");
            return item;
        }

        private static void RequireActor(string actorId)
        {
            if (actorId == null)
                throw new ArgumentNullException(nameof(actorId));
            if (!string.Equals(actorId, PlayerId, StringComparison.Ordinal)
                && !string.Equals(actorId, KeeperId, StringComparison.Ordinal))
                throw new InvalidDataException("Unknown actor.");
        }

        private List<string> SortedKeys()
        {
            var ids = new List<string>(machines.Keys);
            ids.Sort(StringComparer.Ordinal);
            return ids;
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

        private WorkMachine Copy(Item item) => new WorkMachine(item.Id, item.Kind, item.Place, item.Home, item.Length,
            item.Fuel, item.Runtime, item.Holder, item.Occupant, Band(item.Place));

        private sealed class Item
        {
            public string Id;
            public MachineKind Kind;
            public int Place;
            public int Home;
            public int Length;
            public int Fuel;
            public int Runtime;
            public string Holder;
            public string Occupant;

            public Item(string id, MachineKind kind, int place, int home, int length, int fuel, int runtime,
                string holder, string occupant)
            {
                Id = id;
                Kind = kind;
                Place = place;
                Home = home;
                Length = length;
                Fuel = fuel;
                Runtime = runtime;
                Holder = holder;
                Occupant = occupant;
            }
        }
    }
}
