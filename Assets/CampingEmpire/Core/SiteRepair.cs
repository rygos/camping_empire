using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace CampingEmpire.Core
{
    public enum FixtureKind
    {
        Lamp = 1,
        Fuse = 2,
        Water = 3,
        Fence = 4,
        Path = 5
    }

    public sealed class Fixture
    {
        public string Id { get; }
        public FixtureKind Kind { get; }
        public int Fault { get; }
        public int Place { get; }

        internal Fixture(string id, FixtureKind kind, int fault, int place)
        {
            Id = id;
            Kind = kind;
            Fault = fault;
            Place = place;
        }
    }

    /// <summary>
    /// Lamps, fuses, water, fences and paths share one bench. A finished order spends one fitting part.
    /// Distance without an order does not repair. The bench does not post and does not draw a random number.
    /// </summary>
    public sealed class SiteRepair
    {
        public const int RepairMinutes = 20;
        public const int PartsPerRepair = 1;
        public const int ReachCentimeters = 200;
        public const int OpeningStock = 2;
        public const string SkillId = "skill.repair";
        public const string PlayerId = "actor.player";
        public const string KeeperId = "actor.keeper";
        public const string DriverId = "tool.driver";
        public const string TesterId = "tool.tester";
        public const string WrenchId = "tool.wrench";
        public const string MalletId = "tool.mallet";
        public const string TamperId = "tool.tamper";
        public const string BulbId = "mat.bulb";
        public const string FuseId = "mat.fuse";
        public const string WasherId = "mat.washer";
        public const string PicketId = "mat.picket";
        public const string GravelId = "mat.gravel";
        public const string PointId = "point.bench";

        private const int SaveVersion = 1;

        private readonly Dictionary<string, Item> fixtures = new Dictionary<string, Item>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> stances = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly HashSet<string> applied = new HashSet<string>(StringComparer.Ordinal);
        private WorkOrderBoard board;

        public bool Paused => board.Paused;

        public int Clock => board.Clock;

        public static SiteRepair Open()
        {
            var repair = new SiteRepair();
            var work = WorkOrderBoard.Open();
            work.AddActor(PlayerId, WorkActorKind.Player, SkillId);
            work.AddActor(KeeperId, WorkActorKind.Npc, SkillId);
            work.AddTool(DriverId);
            work.AddTool(TesterId);
            work.AddTool(WrenchId);
            work.AddTool(MalletId);
            work.AddTool(TamperId);
            work.AddMaterial(BulbId, OpeningStock);
            work.AddMaterial(FuseId, OpeningStock);
            work.AddMaterial(WasherId, OpeningStock);
            work.AddMaterial(PicketId, OpeningStock);
            work.AddMaterial(GravelId, OpeningStock);
            repair.board = work;
            repair.stances.Add(PlayerId, 0);
            repair.stances.Add(KeeperId, 0);
            return repair;
        }

        public static string ToolFor(FixtureKind kind)
        {
            if (kind == FixtureKind.Lamp)
                return DriverId;
            if (kind == FixtureKind.Fuse)
                return TesterId;
            if (kind == FixtureKind.Water)
                return WrenchId;
            if (kind == FixtureKind.Fence)
                return MalletId;
            if (kind == FixtureKind.Path)
                return TamperId;
            throw new InvalidDataException("Unknown fixture.");
        }

        public static string PartFor(FixtureKind kind)
        {
            if (kind == FixtureKind.Lamp)
                return BulbId;
            if (kind == FixtureKind.Fuse)
                return FuseId;
            if (kind == FixtureKind.Water)
                return WasherId;
            if (kind == FixtureKind.Fence)
                return PicketId;
            if (kind == FixtureKind.Path)
                return GravelId;
            throw new InvalidDataException("Unknown fixture.");
        }

        public Fixture AddFixture(string id, FixtureKind kind, int place)
        {
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            RequireToken(id, "Fixture ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (!id.StartsWith("fix.", StringComparison.Ordinal) || id.Length < "fix.x".Length)
                throw new InvalidDataException("Fixture ids must start with 'fix.'.");
            if (!Known(kind))
                throw new InvalidDataException("Unknown fixture.");
            if (place < 0)
                throw new InvalidDataException("Place cannot be negative.");
            if (fixtures.ContainsKey(id))
                throw new InvalidDataException("Fixture id is already used.");
            var item = new Item(id, kind, 0, place, 1);
            fixtures.Add(id, item);
            return Copy(item);
        }

        public Fixture Break(string fixtureId, int points)
        {
            if (points <= 0)
                throw new InvalidDataException("Fault must be positive.");
            Item item = Require(fixtureId);
            item.Fault = checked(item.Fault + points);
            return Copy(item);
        }

        public int SetStance(string actorId, int place)
        {
            if (actorId == null)
                throw new ArgumentNullException(nameof(actorId));
            if (!stances.ContainsKey(actorId))
                throw new InvalidDataException("Unknown actor.");
            if (place < 0)
                throw new InvalidDataException("Place cannot be negative.");
            stances[actorId] = place;
            return place;
        }

        public int Stance(string actorId)
        {
            if (actorId == null)
                throw new ArgumentNullException(nameof(actorId));
            if (!stances.TryGetValue(actorId, out int place))
                throw new InvalidDataException("Unknown actor.");
            return place;
        }

        public int Gap(string actorId, string fixtureId)
        {
            int actorPlace = Stance(actorId);
            int fixturePlace = Require(fixtureId).Place;
            int gap = actorPlace - fixturePlace;
            if (gap < 0)
                gap = -gap;
            return gap;
        }

        public WorkOrder PlanRepair(string fixtureId, string toolId)
        {
            if (toolId == null)
                throw new ArgumentNullException(nameof(toolId));
            Item item = Require(fixtureId);
            if (!string.Equals(toolId, ToolFor(item.Kind), StringComparison.Ordinal))
                throw new InvalidDataException("Tool does not fit the fixture.");
            if (item.Fault <= 0)
                throw new InvalidDataException("Fixture needs no repair.");
            return board.Generate(
                OrderId(item),
                item.Id,
                SkillId,
                RepairMinutes,
                toolId,
                PartFor(item.Kind),
                PartsPerRepair,
                PriorityFor(item.Kind));
        }

        public Fixture FinishRepair(string fixtureId, string actorId)
        {
            if (actorId == null)
                throw new ArgumentNullException(nameof(actorId));
            if (Paused)
                throw new InvalidDataException("Repair is paused.");
            Item item = Require(fixtureId);
            Stance(actorId);
            if (OpenRepair(item) == null)
            {
                if (item.Fault <= 0)
                    throw new InvalidDataException("Fixture needs no repair.");
                if (Gap(actorId, fixtureId) > ReachCentimeters)
                    throw new InvalidDataException("Repair is out of reach.");
                PlanRepair(fixtureId, ToolFor(item.Kind));
            }

            WorkOrder order = board.Find(OrderId(item));
            if (order.Status == WorkStatus.Pending)
                board.Claim(order.Id, actorId);
            order = board.Find(OrderId(item));
            if (order.Status == WorkStatus.Claimed)
                board.Start(order.Id);
            order = board.Find(OrderId(item));
            Tick(order.RemainingMinutes);
            return Find(fixtureId);
        }

        public void Tick(int minutes)
        {
            if (minutes < 0)
                throw new InvalidDataException("Repair minutes cannot be negative.");
            if (Paused)
                throw new InvalidDataException("Repair is paused.");
            if (minutes == 0)
                return;

            board.Tick(minutes);
            Apply();
        }

        public void Pause() => board.Pause();

        public void Resume() => board.Resume();

        public Fixture Find(string fixtureId) => Copy(Require(fixtureId));

        public WorkOrder RepairOrder(string fixtureId) => board.Find(OrderId(Require(fixtureId)));

        public int PendingOrders() => board.ByPriority().Count;

        public IReadOnlyList<Fixture> Fixtures()
        {
            var ids = SortedKeys();
            var copy = new Fixture[ids.Count];
            for (int i = 0; i < ids.Count; i++)
                copy[i] = Copy(fixtures[ids[i]]);
            return copy;
        }

        public int Stock(string materialId) => board.Stock(materialId);

        public string Save()
        {
            var builder = new StringBuilder();
            builder.Append(SaveVersion.ToString(CultureInfo.InvariantCulture)).Append('\n');
            var ids = SortedKeys();
            builder.Append("fixtures ").Append(ids.Count.ToString(CultureInfo.InvariantCulture)).Append('\n');
            for (int i = 0; i < ids.Count; i++)
            {
                Item item = fixtures[ids[i]];
                builder.Append(item.Id).Append(' ').Append(((int)item.Kind).ToString(CultureInfo.InvariantCulture));
                builder.Append(' ').Append(item.Fault.ToString(CultureInfo.InvariantCulture));
                builder.Append(' ').Append(item.Place.ToString(CultureInfo.InvariantCulture));
                builder.Append(' ').Append(item.Cycle.ToString(CultureInfo.InvariantCulture)).Append('\n');
            }

            var actors = new List<string>(stances.Keys);
            actors.Sort(StringComparer.Ordinal);
            builder.Append("stances ").Append(actors.Count.ToString(CultureInfo.InvariantCulture)).Append('\n');
            for (int i = 0; i < actors.Count; i++)
            {
                builder.Append(actors[i]).Append(' ');
                builder.Append(stances[actors[i]].ToString(CultureInfo.InvariantCulture)).Append('\n');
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

        public static SiteRepair Load(string text)
        {
            if (text == null)
                throw new ArgumentNullException(nameof(text));
            const string marker = "\nboard\n";
            int split = text.IndexOf(marker, StringComparison.Ordinal);
            if (split < 0 || !text.StartsWith("1\n", StringComparison.Ordinal))
                throw new InvalidDataException("Repair save is unreadable.");

            var repair = new SiteRepair();
            var reader = new StringReader(text.Substring(0, split));
            if (reader.ReadLine() != "1")
                throw new InvalidDataException("Repair save is unreadable.");
            ReadFixtures(reader, repair);
            ReadStances(reader, repair);
            ReadApplied(reader, repair);
            if (reader.ReadLine() != null)
                throw new InvalidDataException("Repair save is unreadable.");
            repair.board = WorkOrderBoard.Load(text.Substring(split + marker.Length));
            repair.Apply();
            return repair;
        }

        private void Apply()
        {
            var results = board.Results;
            for (int i = 0; i < results.Count; i++)
            {
                WorkResult result = results[i];
                if (!applied.Add(result.OrderId))
                    continue;
                if (!fixtures.TryGetValue(result.TargetId, out Item item))
                    continue;
                item.Fault = 0;
                item.Cycle = checked(item.Cycle + 1);
            }
        }

        private WorkOrder OpenRepair(Item item) => Open(OrderId(item));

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

        private static int PriorityFor(FixtureKind kind)
        {
            if (kind == FixtureKind.Fuse)
                return 8;
            if (kind == FixtureKind.Water)
                return 7;
            if (kind == FixtureKind.Lamp)
                return 6;
            if (kind == FixtureKind.Fence)
                return 4;
            if (kind == FixtureKind.Path)
                return 3;
            throw new InvalidDataException("Unknown fixture.");
        }

        private static void ReadFixtures(StringReader reader, SiteRepair repair)
        {
            int count = ReadCount(reader, "fixtures");
            for (int i = 0; i < count; i++)
            {
                string[] parts = Split(Read(reader), 5);
                if (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int kindValue))
                    throw new InvalidDataException("Repair save is unreadable.");
                var kind = (FixtureKind)kindValue;
                if (!Known(kind))
                    throw new InvalidDataException("Repair save is unreadable.");
                int fault = ParseCount(parts[2]);
                int place = ParseCount(parts[3]);
                int cycle = ParseCount(parts[4]);
                if (fault < 0 || place < 0 || cycle <= 0)
                    throw new InvalidDataException("Repair save is unreadable.");
                if (!parts[0].StartsWith("fix.", StringComparison.Ordinal) || !ModIdentity.IsValidId(parts[0]))
                    throw new InvalidDataException("Repair save is unreadable.");
                if (repair.fixtures.ContainsKey(parts[0]))
                    throw new InvalidDataException("Repair save is unreadable.");
                repair.fixtures.Add(parts[0], new Item(parts[0], kind, fault, place, cycle));
            }
        }

        private static void ReadStances(StringReader reader, SiteRepair repair)
        {
            int count = ReadCount(reader, "stances");
            for (int i = 0; i < count; i++)
            {
                string[] parts = Split(Read(reader), 2);
                if (!string.Equals(parts[0], PlayerId, StringComparison.Ordinal)
                    && !string.Equals(parts[0], KeeperId, StringComparison.Ordinal))
                    throw new InvalidDataException("Repair save is unreadable.");
                if (repair.stances.ContainsKey(parts[0]))
                    throw new InvalidDataException("Repair save is unreadable.");
                repair.stances.Add(parts[0], ParseCount(parts[1]));
            }

            if (repair.stances.Count != 2)
                throw new InvalidDataException("Repair save is unreadable.");
        }

        private static void ReadApplied(StringReader reader, SiteRepair repair)
        {
            int count = ReadCount(reader, "applied");
            for (int i = 0; i < count; i++)
            {
                string id = Read(reader);
                if (!ModIdentity.IsValidId(id) || !repair.applied.Add(id))
                    throw new InvalidDataException("Repair save is unreadable.");
            }
        }

        private static bool Known(FixtureKind kind) =>
            kind == FixtureKind.Lamp || kind == FixtureKind.Fuse || kind == FixtureKind.Water
            || kind == FixtureKind.Fence || kind == FixtureKind.Path;

        private static string OrderId(Item item) =>
            "order." + item.Id + "." + item.Cycle.ToString(CultureInfo.InvariantCulture);

        private Item Require(string fixtureId)
        {
            if (fixtureId == null)
                throw new ArgumentNullException(nameof(fixtureId));
            if (!fixtures.TryGetValue(fixtureId, out Item item))
                throw new InvalidDataException("Unknown fixture.");
            return item;
        }

        private List<string> SortedKeys()
        {
            var ids = new List<string>(fixtures.Keys);
            ids.Sort(StringComparer.Ordinal);
            return ids;
        }

        private static int ReadCount(StringReader reader, string name)
        {
            string line = Read(reader);
            string prefix = name + " ";
            if (!line.StartsWith(prefix, StringComparison.Ordinal))
                throw new InvalidDataException("Repair save is unreadable.");
            return ParseCount(line.Substring(prefix.Length));
        }

        private static int ParseCount(string text)
        {
            if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int value))
                throw new InvalidDataException("Repair save is unreadable.");
            return value;
        }

        private static string Read(StringReader reader)
        {
            string line = reader.ReadLine();
            if (line == null)
                throw new InvalidDataException("Repair save is unreadable.");
            return line;
        }

        private static string[] Split(string line, int count)
        {
            string[] parts = line.Split(new[] { ' ' }, StringSplitOptions.None);
            if (parts.Length != count)
                throw new InvalidDataException("Repair save is unreadable.");
            return parts;
        }

        private static void RequireToken(string id, string message)
        {
            if (!ModIdentity.IsValidId(id))
                throw new InvalidDataException(message);
        }

        private static Fixture Copy(Item item) => new Fixture(item.Id, item.Kind, item.Fault, item.Place);

        private sealed class Item
        {
            public string Id;
            public FixtureKind Kind;
            public int Fault;
            public int Place;
            public int Cycle;

            public Item(string id, FixtureKind kind, int fault, int place, int cycle)
            {
                Id = id;
                Kind = kind;
                Fault = fault;
                Place = place;
                Cycle = cycle;
            }
        }
    }
}
