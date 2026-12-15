using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace CampingEmpire.Core
{
    public enum CleanRoomKind
    {
        Toilet = 1,
        Shower = 2,
        Lodging = 3
    }

    public sealed class CleanRoom
    {
        public string Id { get; }
        public CleanRoomKind Kind { get; }
        public int Dirt { get; }
        public int Trash { get; }
        public int Capacity { get; }

        internal CleanRoom(string id, CleanRoomKind kind, int dirt, int trash, int capacity)
        {
            Id = id;
            Kind = kind;
            Dirt = dirt;
            Trash = trash;
            Capacity = capacity;
        }
    }

    /// <summary>
    /// Toilets, showers and lodgings share one cleaning point. A finished order spends its material once.
    /// A full bin raises one haul. The board does not post and does not draw a random number.
    /// </summary>
    public sealed class Housekeeping
    {
        public const int StandardMinutes = 15;
        public const int HaulMinutes = 10;
        public const int SoapPerClean = 1;
        public const int BagsPerHaul = 1;
        public const int BinCapacity = 4;
        public const int OpeningSoap = 2;
        public const int OpeningBags = 2;
        public const string SkillId = "skill.clean";
        public const string PlayerId = "actor.player";
        public const string KeeperId = "actor.keeper";
        public const string BrushId = "tool.brush";
        public const string CartId = "tool.cart";
        public const string SoapId = "mat.soap";
        public const string BagId = "mat.bag";
        public const string PointId = "point.wash";

        private const int SaveVersion = 1;

        private readonly Dictionary<string, Room> rooms = new Dictionary<string, Room>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> binToRoom = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly HashSet<string> applied = new HashSet<string>(StringComparer.Ordinal);
        private WorkOrderBoard board;

        public bool Paused => board.Paused;

        public int Clock => board.Clock;

        public static Housekeeping Open()
        {
            var care = new Housekeeping();
            var work = WorkOrderBoard.Open();
            work.AddActor(PlayerId, WorkActorKind.Player, SkillId);
            work.AddActor(KeeperId, WorkActorKind.Npc, SkillId);
            work.AddTool(BrushId);
            work.AddTool(CartId);
            work.AddMaterial(SoapId, OpeningSoap);
            work.AddMaterial(BagId, OpeningBags);
            care.board = work;
            return care;
        }

        public CleanRoom AddRoom(string id, CleanRoomKind kind)
        {
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            RequireToken(id, "Room ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (!id.StartsWith("room.", StringComparison.Ordinal) || id.Length < "room.x".Length)
                throw new InvalidDataException("Room ids must start with 'room.'.");
            if (!Known(kind))
                throw new InvalidDataException("Unknown room.");
            string binId = "bin." + id.Substring("room.".Length);
            RequireToken(binId, "Room ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (rooms.ContainsKey(id) || binToRoom.ContainsKey(binId))
                throw new InvalidDataException("Room id is already used.");
            var room = new Room(id, binId, kind, 0, 0, 1, 1);
            rooms.Add(id, room);
            binToRoom.Add(binId, id);
            return Copy(room);
        }

        public CleanRoom Soil(string roomId, int points)
        {
            if (points <= 0)
                throw new InvalidDataException("Soil must be positive.");
            Room room = Require(roomId);
            room.Dirt = checked(room.Dirt + points);
            return Copy(room);
        }

        public CleanRoom DropTrash(string roomId, int count)
        {
            if (count <= 0)
                throw new InvalidDataException("Trash must be positive.");
            Room room = Require(roomId);
            if (room.Trash >= BinCapacity)
                throw new InvalidDataException("Bin is full.");
            int space = BinCapacity - room.Trash;
            room.Trash += count < space ? count : space;
            if (room.Trash == BinCapacity && OpenHaul(room) == null)
                PlanHaul(room.Id);
            return Copy(room);
        }

        public WorkOrder PlanClean(string roomId)
        {
            Room room = Require(roomId);
            if (room.Dirt <= 0)
                throw new InvalidDataException("Room needs no care.");
            return board.Generate(CleanOrderId(room), room.Id, SkillId, StandardMinutes, BrushId, SoapId, SoapPerClean, 5);
        }

        public WorkOrder PlanHaul(string roomId)
        {
            Room room = Require(roomId);
            if (room.Trash < BinCapacity)
                throw new InvalidDataException("Bin needs no haul.");
            return board.Generate(HaulOrderId(room), room.BinId, SkillId, HaulMinutes, CartId, BagId, BagsPerHaul, 4);
        }

        public CleanRoom FinishClean(string roomId, string actorId)
        {
            if (actorId == null)
                throw new ArgumentNullException(nameof(actorId));
            if (Paused)
                throw new InvalidDataException("Cleaning is paused.");
            Room room = Require(roomId);
            if (OpenClean(room) == null)
            {
                if (room.Dirt <= 0)
                    throw new InvalidDataException("Room needs no care.");
                PlanClean(roomId);
            }

            WorkOrder order = board.Find(CleanOrderId(room));
            if (order.Status == WorkStatus.Pending)
                board.Claim(order.Id, actorId);
            order = board.Find(CleanOrderId(room));
            if (order.Status == WorkStatus.Claimed)
                board.Start(order.Id);
            order = board.Find(CleanOrderId(room));
            Tick(order.RemainingMinutes);
            return Find(roomId);
        }

        public CleanRoom FinishHaul(string roomId, string actorId)
        {
            if (actorId == null)
                throw new ArgumentNullException(nameof(actorId));
            if (Paused)
                throw new InvalidDataException("Cleaning is paused.");
            Room room = Require(roomId);
            if (OpenHaul(room) == null)
            {
                if (room.Trash < BinCapacity)
                    throw new InvalidDataException("Bin needs no haul.");
                PlanHaul(roomId);
            }

            WorkOrder order = board.Find(HaulOrderId(room));
            if (order.Status == WorkStatus.Pending)
                board.Claim(order.Id, actorId);
            order = board.Find(HaulOrderId(room));
            if (order.Status == WorkStatus.Claimed)
                board.Start(order.Id);
            order = board.Find(HaulOrderId(room));
            Tick(order.RemainingMinutes);
            return Find(roomId);
        }

        public void Tick(int minutes)
        {
            if (minutes < 0)
                throw new InvalidDataException("Cleaning minutes cannot be negative.");
            if (Paused)
                throw new InvalidDataException("Cleaning is paused.");
            if (minutes == 0)
                return;

            board.Tick(minutes);
            Apply();
        }

        public void Pause() => board.Pause();

        public void Resume() => board.Resume();

        public CleanRoom Find(string roomId) => Copy(Require(roomId));

        public WorkOrder CleanOrder(string roomId) => board.Find(CleanOrderId(Require(roomId)));

        public WorkOrder BinOrder(string roomId) => board.Find(HaulOrderId(Require(roomId)));

        public int PendingOrders() => board.ByPriority().Count;

        public IReadOnlyList<CleanRoom> Rooms()
        {
            var ids = SortedKeys();
            var copy = new CleanRoom[ids.Count];
            for (int i = 0; i < ids.Count; i++)
                copy[i] = Copy(rooms[ids[i]]);
            return copy;
        }

        public int Stock(string materialId) => board.Stock(materialId);

        public string Save()
        {
            var builder = new StringBuilder();
            builder.Append(SaveVersion.ToString(CultureInfo.InvariantCulture)).Append('\n');
            var ids = SortedKeys();
            builder.Append("rooms ").Append(ids.Count.ToString(CultureInfo.InvariantCulture)).Append('\n');
            for (int i = 0; i < ids.Count; i++)
            {
                Room room = rooms[ids[i]];
                builder.Append(room.Id).Append(' ').Append(((int)room.Kind).ToString(CultureInfo.InvariantCulture));
                builder.Append(' ').Append(room.Dirt.ToString(CultureInfo.InvariantCulture));
                builder.Append(' ').Append(room.Trash.ToString(CultureInfo.InvariantCulture));
                builder.Append(' ').Append(room.CleanCycle.ToString(CultureInfo.InvariantCulture));
                builder.Append(' ').Append(room.HaulCycle.ToString(CultureInfo.InvariantCulture)).Append('\n');
            }

            var done = new List<string>(applied);
            done.Sort(StringComparer.Ordinal);
            builder.Append("applied ").Append(done.Count.ToString(CultureInfo.InvariantCulture)).Append('\n');
            for (int i = 0; i < done.Count; i++)
                builder.Append(done[i]).Append('\n');
            builder.Append("board\n");
            builder.Append(board.Save());
            return builder.ToString();
        }

        public static Housekeeping Load(string text)
        {
            if (text == null)
                throw new ArgumentNullException(nameof(text));
            const string marker = "\nboard\n";
            int split = text.IndexOf(marker, StringComparison.Ordinal);
            if (split < 0 || !text.StartsWith("1\n", StringComparison.Ordinal))
                throw new InvalidDataException("Cleaning save is unreadable.");

            var care = new Housekeeping();
            var reader = new StringReader(text.Substring(0, split));
            if (reader.ReadLine() != "1")
                throw new InvalidDataException("Cleaning save is unreadable.");
            ReadRooms(reader, care);
            ReadApplied(reader, care);
            if (reader.ReadLine() != null)
                throw new InvalidDataException("Cleaning save is unreadable.");
            care.board = WorkOrderBoard.Load(text.Substring(split + marker.Length));
            care.Apply();
            return care;
        }

        private void Apply()
        {
            var results = board.Results;
            for (int i = 0; i < results.Count; i++)
            {
                WorkResult result = results[i];
                if (!applied.Add(result.OrderId))
                    continue;
                if (rooms.TryGetValue(result.TargetId, out Room cleaned))
                {
                    cleaned.Dirt = 0;
                    cleaned.CleanCycle = checked(cleaned.CleanCycle + 1);
                    continue;
                }

                if (!binToRoom.TryGetValue(result.TargetId, out string roomId))
                    continue;
                Room hauled = rooms[roomId];
                hauled.Trash = 0;
                hauled.HaulCycle = checked(hauled.HaulCycle + 1);
            }
        }

        private WorkOrder OpenClean(Room room) => Open(CleanOrderId(room));

        private WorkOrder OpenHaul(Room room) => Open(HaulOrderId(room));

        private WorkOrder Open(string orderId)
        {
            try
            {
                WorkOrder order = board.Find(orderId);
                if (order.Status == WorkStatus.Pending || order.Status == WorkStatus.Claimed
                    || order.Status == WorkStatus.InProgress)
                    return order;
            }
            catch (InvalidDataException exception)
            {
                if (!string.Equals(exception.Message, "Unknown order.", StringComparison.Ordinal))
                    throw;
            }

            return null;
        }

        private static void ReadRooms(StringReader reader, Housekeeping care)
        {
            int count = ReadCount(reader, "rooms");
            for (int i = 0; i < count; i++)
            {
                string[] parts = Split(Read(reader), 6);
                if (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int kindValue))
                    throw new InvalidDataException("Cleaning save is unreadable.");
                var kind = (CleanRoomKind)kindValue;
                if (!Known(kind))
                    throw new InvalidDataException("Cleaning save is unreadable.");
                int dirt = ParseCount(parts[2]);
                int trash = ParseCount(parts[3]);
                int cleanCycle = ParseCount(parts[4]);
                int haulCycle = ParseCount(parts[5]);
                if (dirt < 0 || trash < 0 || trash > BinCapacity || cleanCycle <= 0 || haulCycle <= 0)
                    throw new InvalidDataException("Cleaning save is unreadable.");
                if (!parts[0].StartsWith("room.", StringComparison.Ordinal) || !ModIdentity.IsValidId(parts[0]))
                    throw new InvalidDataException("Cleaning save is unreadable.");
                string binId = "bin." + parts[0].Substring("room.".Length);
                if (!ModIdentity.IsValidId(binId) || care.rooms.ContainsKey(parts[0]) || care.binToRoom.ContainsKey(binId))
                    throw new InvalidDataException("Cleaning save is unreadable.");
                care.rooms.Add(parts[0], new Room(parts[0], binId, kind, dirt, trash, cleanCycle, haulCycle));
                care.binToRoom.Add(binId, parts[0]);
            }
        }

        private static void ReadApplied(StringReader reader, Housekeeping care)
        {
            int count = ReadCount(reader, "applied");
            for (int i = 0; i < count; i++)
            {
                string id = Read(reader);
                if (!ModIdentity.IsValidId(id) || !care.applied.Add(id))
                    throw new InvalidDataException("Cleaning save is unreadable.");
            }
        }

        private static bool Known(CleanRoomKind kind) =>
            kind == CleanRoomKind.Toilet || kind == CleanRoomKind.Shower || kind == CleanRoomKind.Lodging;

        private static string CleanOrderId(Room room) =>
            "order." + room.Id + "." + room.CleanCycle.ToString(CultureInfo.InvariantCulture);

        private static string HaulOrderId(Room room) =>
            "order." + room.BinId + "." + room.HaulCycle.ToString(CultureInfo.InvariantCulture);

        private Room Require(string roomId)
        {
            if (roomId == null)
                throw new ArgumentNullException(nameof(roomId));
            if (!rooms.TryGetValue(roomId, out Room room))
                throw new InvalidDataException("Unknown room.");
            return room;
        }

        private List<string> SortedKeys()
        {
            var ids = new List<string>(rooms.Keys);
            ids.Sort(StringComparer.Ordinal);
            return ids;
        }

        private static int ReadCount(StringReader reader, string name)
        {
            string line = Read(reader);
            string prefix = name + " ";
            if (!line.StartsWith(prefix, StringComparison.Ordinal))
                throw new InvalidDataException("Cleaning save is unreadable.");
            return ParseCount(line.Substring(prefix.Length));
        }

        private static int ParseCount(string text)
        {
            if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int value))
                throw new InvalidDataException("Cleaning save is unreadable.");
            return value;
        }

        private static string Read(StringReader reader)
        {
            string line = reader.ReadLine();
            if (line == null)
                throw new InvalidDataException("Cleaning save is unreadable.");
            return line;
        }

        private static string[] Split(string line, int count)
        {
            string[] parts = line.Split(new[] { ' ' }, StringSplitOptions.None);
            if (parts.Length != count)
                throw new InvalidDataException("Cleaning save is unreadable.");
            return parts;
        }

        private static void RequireToken(string id, string message)
        {
            if (!ModIdentity.IsValidId(id))
                throw new InvalidDataException(message);
        }

        private static CleanRoom Copy(Room room) => new CleanRoom(room.Id, room.Kind, room.Dirt, room.Trash, BinCapacity);

        private sealed class Room
        {
            public string Id;
            public string BinId;
            public CleanRoomKind Kind;
            public int Dirt;
            public int Trash;
            public int CleanCycle;
            public int HaulCycle;

            public Room(string id, string binId, CleanRoomKind kind, int dirt, int trash, int cleanCycle, int haulCycle)
            {
                Id = id;
                BinId = binId;
                Kind = kind;
                Dirt = dirt;
                Trash = trash;
                CleanCycle = cleanCycle;
                HaulCycle = haulCycle;
            }
        }
    }
}
