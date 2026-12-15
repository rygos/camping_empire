using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace CampingEmpire.Core
{
    public enum PatchCover
    {
        Lawn = 1,
        Hedge = 2,
        Leaves = 3,
        Bed = 4
    }

    public sealed class GroundPatch
    {
        public string Id { get; }
        public PatchCover Cover { get; }
        public int AreaSquareMeters { get; }
        public int HeightMillimeters { get; }
        public string ToolId { get; }
        public string MaterialId { get; }

        internal GroundPatch(string id, PatchCover cover, int areaSquareMeters, int heightMillimeters, string toolId,
            string materialId)
        {
            Id = id;
            Cover = cover;
            AreaSquareMeters = areaSquareMeters;
            HeightMillimeters = heightMillimeters;
            ToolId = toolId;
            MaterialId = materialId;
        }
    }

    /// <summary>
    /// Grass, hedges, leaves and beds share one clock. A finished order cuts only its own patch.
    /// Player and staff use the same rates. The care board does not post and does not draw a random number.
    /// </summary>
    public sealed class GroundCare
    {
        public const int LawnCutMillimeters = 40;
        public const int HedgeCutMillimeters = 100;
        public const int MowerSquareMetersPerMinute = 30;
        public const int ShearsSquareMetersPerMinute = 10;
        public const int RakeSquareMetersPerMinute = 20;
        public const int CanSquareMetersPerMinute = 15;
        public const int MaterialUnitsPerCount = 60;
        public const int LawnGrowthMinutes = 60;
        public const int HedgeGrowthMinutes = 120;
        public const int LeafGrowthMinutes = 90;
        public const int BedGrowthMinutes = 45;
        public const int OpeningStock = 1_000;
        public const string SkillId = "skill.grounds";
        public const string PlayerId = "actor.player";
        public const string KeeperId = "actor.keeper";
        public const string MowerId = "tool.mower";
        public const string ShearsId = "tool.shears";
        public const string RakeId = "tool.rake";
        public const string CanId = "tool.can";
        public const string FuelId = "mat.fuel";
        public const string ClipId = "mat.clip";
        public const string BagId = "mat.bag";
        public const string WaterId = "mat.water";

        private const int SaveVersion = 1;

        private readonly Dictionary<string, Patch> patches = new Dictionary<string, Patch>(StringComparer.Ordinal);
        private readonly HashSet<string> applied = new HashSet<string>(StringComparer.Ordinal);
        private WorkOrderBoard board;

        public bool Paused => board.Paused;

        public int Clock => board.Clock;

        public static GroundCare Open()
        {
            var care = new GroundCare();
            var work = WorkOrderBoard.Open();
            work.AddActor(PlayerId, WorkActorKind.Player, SkillId);
            work.AddActor(KeeperId, WorkActorKind.Npc, SkillId);
            work.AddTool(MowerId);
            work.AddTool(ShearsId);
            work.AddTool(RakeId);
            work.AddTool(CanId);
            work.AddMaterial(FuelId, OpeningStock);
            work.AddMaterial(ClipId, OpeningStock);
            work.AddMaterial(BagId, OpeningStock);
            work.AddMaterial(WaterId, OpeningStock);
            care.board = work;
            return care;
        }

        public GroundPatch AddPatch(string id, PatchCover cover, int areaSquareMeters, int heightMillimeters)
        {
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            RequireToken(id, "Patch ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (!Known(cover))
                throw new InvalidDataException("Unknown ground cover.");
            if (areaSquareMeters <= 0)
                throw new InvalidDataException("Patch area must be positive.");
            if (heightMillimeters < 0)
                throw new InvalidDataException("Patch height cannot be negative.");
            if (patches.ContainsKey(id))
                throw new InvalidDataException("Patch id is already used.");
            var patch = new Patch(id, cover, areaSquareMeters, heightMillimeters, 0, 1);
            patches.Add(id, patch);
            return Copy(patch);
        }

        public static int TargetFor(PatchCover cover)
        {
            if (cover == PatchCover.Lawn)
                return LawnCutMillimeters;
            if (cover == PatchCover.Hedge)
                return HedgeCutMillimeters;
            if (cover == PatchCover.Leaves || cover == PatchCover.Bed)
                return 0;
            throw new InvalidDataException("Unknown ground cover.");
        }

        public static string ToolFor(PatchCover cover)
        {
            if (cover == PatchCover.Lawn)
                return MowerId;
            if (cover == PatchCover.Hedge)
                return ShearsId;
            if (cover == PatchCover.Leaves)
                return RakeId;
            if (cover == PatchCover.Bed)
                return CanId;
            throw new InvalidDataException("Unknown ground cover.");
        }

        public static string MaterialFor(PatchCover cover)
        {
            if (cover == PatchCover.Lawn)
                return FuelId;
            if (cover == PatchCover.Hedge)
                return ClipId;
            if (cover == PatchCover.Leaves)
                return BagId;
            if (cover == PatchCover.Bed)
                return WaterId;
            throw new InvalidDataException("Unknown ground cover.");
        }

        public static int MinutesFor(PatchCover cover, int areaSquareMeters)
        {
            if (areaSquareMeters <= 0)
                throw new InvalidDataException("Patch area must be positive.");
            return CeilDiv(areaSquareMeters, Rate(cover));
        }

        public static int MaterialCountFor(int areaSquareMeters, int heightMillimeters, int targetMillimeters)
        {
            if (areaSquareMeters <= 0)
                throw new InvalidDataException("Patch area must be positive.");
            if (heightMillimeters < 0 || targetMillimeters < 0)
                throw new InvalidDataException("Patch height cannot be negative.");
            int excess = heightMillimeters - targetMillimeters;
            if (excess <= 0)
                throw new InvalidDataException("Patch needs no care.");
            long units = (long)areaSquareMeters * excess;
            if (units > int.MaxValue)
                throw new InvalidDataException("Patch work is too large.");
            return CeilDiv((int)units, MaterialUnitsPerCount);
        }

        public WorkOrder Plan(string patchId, string toolId)
        {
            if (toolId == null)
                throw new ArgumentNullException(nameof(toolId));
            Patch patch = Require(patchId);
            if (!string.Equals(toolId, ToolFor(patch.Cover), StringComparison.Ordinal))
                throw new InvalidDataException("Tool does not fit the patch.");
            int target = TargetFor(patch.Cover);
            if (patch.Height <= target)
                throw new InvalidDataException("Patch needs no care.");
            int minutes = MinutesFor(patch.Cover, patch.Area);
            int material = MaterialCountFor(patch.Area, patch.Height, target);
            return board.Generate(OrderId(patch), patch.Id, SkillId, minutes, toolId, MaterialFor(patch.Cover), material,
                PriorityFor(patch.Cover));
        }

        public WorkOrder Claim(string patchId, string actorId) => board.Claim(OrderId(Require(patchId)), actorId);

        public WorkOrder Start(string patchId) => board.Start(OrderId(Require(patchId)));

        public GroundPatch Finish(string patchId, string actorId)
        {
            if (actorId == null)
                throw new ArgumentNullException(nameof(actorId));
            if (Paused)
                throw new InvalidDataException("Ground care is paused.");
            Patch patch = Require(patchId);
            if (OpenOrder(patch) == null)
            {
                if (patch.Height <= TargetFor(patch.Cover))
                    throw new InvalidDataException("Patch needs no care.");
                Plan(patchId, ToolFor(patch.Cover));
            }

            WorkOrder order = board.Find(OrderId(patch));
            if (order.Status == WorkStatus.Pending)
                board.Claim(order.Id, actorId);
            order = board.Find(OrderId(patch));
            if (order.Status == WorkStatus.Claimed)
                board.Start(order.Id);
            order = board.Find(OrderId(patch));
            Tick(order.RemainingMinutes);
            return Find(patchId);
        }

        public void Tick(int minutes)
        {
            if (minutes < 0)
                throw new InvalidDataException("Ground minutes cannot be negative.");
            if (Paused)
                throw new InvalidDataException("Ground care is paused.");
            if (minutes == 0)
                return;

            Grow(minutes);
            board.Tick(minutes);
            Apply();
        }

        public void Pause() => board.Pause();

        public void Resume() => board.Resume();

        public GroundPatch Find(string patchId) => Copy(Require(patchId));

        public WorkOrder Order(string patchId) => board.Find(OrderId(Require(patchId)));

        public IReadOnlyList<GroundPatch> Patches()
        {
            var ids = SortedKeys();
            var copy = new GroundPatch[ids.Count];
            for (int i = 0; i < ids.Count; i++)
                copy[i] = Copy(patches[ids[i]]);
            return copy;
        }

        public int Stock(string materialId) => board.Stock(materialId);

        public string Save()
        {
            var builder = new StringBuilder();
            builder.Append(SaveVersion.ToString(CultureInfo.InvariantCulture)).Append('\n');
            var ids = SortedKeys();
            builder.Append("patches ").Append(ids.Count.ToString(CultureInfo.InvariantCulture)).Append('\n');
            for (int i = 0; i < ids.Count; i++)
            {
                Patch patch = patches[ids[i]];
                builder.Append(patch.Id).Append(' ').Append(((int)patch.Cover).ToString(CultureInfo.InvariantCulture));
                builder.Append(' ').Append(patch.Area.ToString(CultureInfo.InvariantCulture));
                builder.Append(' ').Append(patch.Height.ToString(CultureInfo.InvariantCulture));
                builder.Append(' ').Append(patch.Bank.ToString(CultureInfo.InvariantCulture));
                builder.Append(' ').Append(patch.Cycle.ToString(CultureInfo.InvariantCulture)).Append('\n');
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

        public static GroundCare Load(string text)
        {
            if (text == null)
                throw new ArgumentNullException(nameof(text));
            const string marker = "\nboard\n";
            int split = text.IndexOf(marker, StringComparison.Ordinal);
            if (split < 0 || !text.StartsWith("1\n", StringComparison.Ordinal))
                throw new InvalidDataException("Ground save is unreadable.");

            var care = new GroundCare();
            var reader = new StringReader(text.Substring(0, split));
            if (reader.ReadLine() != "1")
                throw new InvalidDataException("Ground save is unreadable.");
            ReadPatches(reader, care);
            ReadApplied(reader, care);
            if (reader.ReadLine() != null)
                throw new InvalidDataException("Ground save is unreadable.");
            care.board = WorkOrderBoard.Load(text.Substring(split + marker.Length));
            care.Apply();
            return care;
        }

        private void Grow(int minutes)
        {
            var ids = SortedKeys();
            for (int i = 0; i < ids.Count; i++)
            {
                Patch patch = patches[ids[i]];
                patch.Bank = checked(patch.Bank + minutes);
                int interval = GrowthMinutes(patch.Cover);
                if (patch.Bank < interval)
                    continue;
                int steps = patch.Bank / interval;
                patch.Height = checked(patch.Height + steps);
                patch.Bank %= interval;
            }
        }

        private void Apply()
        {
            var results = board.Results;
            for (int i = 0; i < results.Count; i++)
            {
                WorkResult result = results[i];
                if (!applied.Add(result.OrderId))
                    continue;
                if (!patches.TryGetValue(result.TargetId, out Patch patch))
                    continue;
                patch.Height = TargetFor(patch.Cover);
                patch.Cycle = checked(patch.Cycle + 1);
            }
        }

        private WorkOrder OpenOrder(Patch patch)
        {
            try
            {
                WorkOrder order = board.Find(OrderId(patch));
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

        private static void ReadPatches(StringReader reader, GroundCare care)
        {
            int count = ReadCount(reader, "patches");
            for (int i = 0; i < count; i++)
            {
                string[] parts = Split(Read(reader), 6);
                if (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int coverValue))
                    throw new InvalidDataException("Ground save is unreadable.");
                var cover = (PatchCover)coverValue;
                if (!Known(cover))
                    throw new InvalidDataException("Ground save is unreadable.");
                int area = ParseCount(parts[2]);
                int height = ParseCount(parts[3]);
                int bank = ParseCount(parts[4]);
                int cycle = ParseCount(parts[5]);
                if (area <= 0 || height < 0 || bank < 0 || bank >= GrowthMinutes(cover) || cycle <= 0)
                    throw new InvalidDataException("Ground save is unreadable.");
                if (!ModIdentity.IsValidId(parts[0]) || care.patches.ContainsKey(parts[0]))
                    throw new InvalidDataException("Ground save is unreadable.");
                care.patches.Add(parts[0], new Patch(parts[0], cover, area, height, bank, cycle));
            }
        }

        private static void ReadApplied(StringReader reader, GroundCare care)
        {
            int count = ReadCount(reader, "applied");
            for (int i = 0; i < count; i++)
            {
                string id = Read(reader);
                if (!ModIdentity.IsValidId(id) || !care.applied.Add(id))
                    throw new InvalidDataException("Ground save is unreadable.");
            }
        }

        private static int Rate(PatchCover cover)
        {
            if (cover == PatchCover.Lawn)
                return MowerSquareMetersPerMinute;
            if (cover == PatchCover.Hedge)
                return ShearsSquareMetersPerMinute;
            if (cover == PatchCover.Leaves)
                return RakeSquareMetersPerMinute;
            if (cover == PatchCover.Bed)
                return CanSquareMetersPerMinute;
            throw new InvalidDataException("Unknown ground cover.");
        }

        private static int GrowthMinutes(PatchCover cover)
        {
            if (cover == PatchCover.Lawn)
                return LawnGrowthMinutes;
            if (cover == PatchCover.Hedge)
                return HedgeGrowthMinutes;
            if (cover == PatchCover.Leaves)
                return LeafGrowthMinutes;
            if (cover == PatchCover.Bed)
                return BedGrowthMinutes;
            throw new InvalidDataException("Unknown ground cover.");
        }

        private static int PriorityFor(PatchCover cover)
        {
            if (cover == PatchCover.Lawn)
                return 5;
            if (cover == PatchCover.Hedge)
                return 4;
            if (cover == PatchCover.Leaves)
                return 3;
            if (cover == PatchCover.Bed)
                return 2;
            throw new InvalidDataException("Unknown ground cover.");
        }

        private static bool Known(PatchCover cover) =>
            cover == PatchCover.Lawn || cover == PatchCover.Hedge || cover == PatchCover.Leaves
            || cover == PatchCover.Bed;

        private static string OrderId(Patch patch) => "order." + patch.Id + "." + patch.Cycle.ToString(CultureInfo.InvariantCulture);

        private static int CeilDiv(int value, int divisor) => (value + divisor - 1) / divisor;

        private Patch Require(string patchId)
        {
            if (patchId == null)
                throw new ArgumentNullException(nameof(patchId));
            if (!patches.TryGetValue(patchId, out Patch patch))
                throw new InvalidDataException("Unknown patch.");
            return patch;
        }

        private List<string> SortedKeys()
        {
            var ids = new List<string>(patches.Keys);
            ids.Sort(StringComparer.Ordinal);
            return ids;
        }

        private static int ReadCount(StringReader reader, string name)
        {
            string line = Read(reader);
            string prefix = name + " ";
            if (!line.StartsWith(prefix, StringComparison.Ordinal))
                throw new InvalidDataException("Ground save is unreadable.");
            return ParseCount(line.Substring(prefix.Length));
        }

        private static int ParseCount(string text)
        {
            if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int value))
                throw new InvalidDataException("Ground save is unreadable.");
            return value;
        }

        private static string Read(StringReader reader)
        {
            string line = reader.ReadLine();
            if (line == null)
                throw new InvalidDataException("Ground save is unreadable.");
            return line;
        }

        private static string[] Split(string line, int count)
        {
            string[] parts = line.Split(new[] { ' ' }, StringSplitOptions.None);
            if (parts.Length != count)
                throw new InvalidDataException("Ground save is unreadable.");
            return parts;
        }

        private static void RequireToken(string id, string message)
        {
            if (!ModIdentity.IsValidId(id))
                throw new InvalidDataException(message);
        }

        private static GroundPatch Copy(Patch patch) =>
            new GroundPatch(patch.Id, patch.Cover, patch.Area, patch.Height, ToolFor(patch.Cover), MaterialFor(patch.Cover));

        private sealed class Patch
        {
            public string Id;
            public PatchCover Cover;
            public int Area;
            public int Height;
            public int Bank;
            public int Cycle;

            public Patch(string id, PatchCover cover, int area, int height, int bank, int cycle)
            {
                Id = id;
                Cover = cover;
                Area = area;
                Height = height;
                Bank = bank;
                Cycle = cycle;
            }
        }
    }
}
