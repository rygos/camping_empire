using System;
using System.Collections.Generic;
using System.IO;

namespace CampingEmpire.Core
{
    /// <summary>Horizontal point in centimeters. X is east and Z is north.</summary>
    public readonly struct PlanPoint : IEquatable<PlanPoint>
    {
        public long XCentimeters { get; }
        public long ZCentimeters { get; }

        public PlanPoint(long xCentimeters, long zCentimeters)
        {
            XCentimeters = xCentimeters;
            ZCentimeters = zCentimeters;
        }

        public bool Equals(PlanPoint other) =>
            XCentimeters == other.XCentimeters && ZCentimeters == other.ZCentimeters;

        public override bool Equals(object obj) => obj is PlanPoint other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                return (XCentimeters.GetHashCode() * 397) ^ ZCentimeters.GetHashCode();
            }
        }
    }

    /// <summary>Authoritative request to place one convex parcel polygon.</summary>
    public sealed class PlaceParcelCommand
    {
        public string ParcelId { get; }
        public string DefinitionId { get; }
        public long PivotXCentimeters { get; }
        public long PivotZCentimeters { get; }
        public int RotationMillidegrees { get; }
        public bool Grid { get; }
        public long ElapsedMinutes { get; }
        public IReadOnlyList<PlanPoint> LocalPolygon { get; }

        public PlaceParcelCommand(string parcelId, string definitionId, long pivotXCentimeters, long pivotZCentimeters,
            int rotationMillidegrees, bool grid, long elapsedMinutes, IReadOnlyList<PlanPoint> localPolygon)
        {
            if (parcelId == null)
                throw new ArgumentNullException(nameof(parcelId));
            if (definitionId == null)
                throw new ArgumentNullException(nameof(definitionId));
            if (localPolygon == null)
                throw new ArgumentNullException(nameof(localPolygon));
            if (!ModIdentity.IsValidId(parcelId))
                throw new InvalidDataException("Parcel ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (elapsedMinutes < 0)
                throw new InvalidDataException("Elapsed minute cannot be negative.");

            var copy = new PlanPoint[localPolygon.Count];
            for (int i = 0; i < copy.Length; i++)
                copy[i] = localPolygon[i];

            ParcelId = parcelId;
            DefinitionId = definitionId;
            PivotXCentimeters = pivotXCentimeters;
            PivotZCentimeters = pivotZCentimeters;
            RotationMillidegrees = rotationMillidegrees;
            Grid = grid;
            ElapsedMinutes = elapsedMinutes;
            LocalPolygon = Array.AsReadOnly(copy);
        }
    }

    /// <summary>Snapped pose and world footprint. Preview does not post the ledger.</summary>
    public readonly struct PlanDraft
    {
        public long PivotXCentimeters { get; }
        public long PivotZCentimeters { get; }
        public int RotationMillidegrees { get; }
        public long CostCents { get; }
        public IReadOnlyList<PlanPoint> Footprint { get; }

        internal PlanDraft(long pivotX, long pivotZ, int rotation, long costCents, PlanPoint[] footprint)
        {
            PivotXCentimeters = pivotX;
            PivotZCentimeters = pivotZ;
            RotationMillidegrees = rotation;
            CostCents = costCents;
            Footprint = Array.AsReadOnly(footprint);
        }
    }

    /// <summary>One accepted parcel. The footprint is the world polygon in centimeters.</summary>
    public sealed class PlacedParcel
    {
        public string Id { get; }
        public long PivotXCentimeters { get; }
        public long PivotZCentimeters { get; }
        public int RotationMillidegrees { get; }
        public long CostCents { get; }
        public string EventId { get; }
        public IReadOnlyList<PlanPoint> Footprint { get; }

        internal PlacedParcel(string id, PlanDraft draft, string eventId)
        {
            Id = id;
            PivotXCentimeters = draft.PivotXCentimeters;
            PivotZCentimeters = draft.PivotZCentimeters;
            RotationMillidegrees = draft.RotationMillidegrees;
            CostCents = draft.CostCents;
            EventId = eventId;
            Footprint = draft.Footprint;
        }
    }

    /// <summary>
    /// Places convex parcel polygons on the owned meadow plot.
    /// Positive rotation turns from north toward east, the same yaw as the presence.
    /// </summary>
    public sealed class SitePlan
    {
        public const string PitchPadId = "base.pitch-pad";
        public const string BuildCostCenter = "build";
        public const int CentsPerSquareMeter = 3_000;
        public const int GridCentimeters = 100;
        public const int GridRotationMillidegrees = 15_000;
        public const int PitchHalfWidthCentimeters = 300;
        public const int PitchHalfLengthCentimeters = 500;
        public const int MaximumParcels = 64;
        public const long LandMinXCentimeters = 76_800;
        public const long LandMaxXCentimeters = 86_800;
        public const long LandMinZCentimeters = 51_200;
        public const long LandMaxZCentimeters = 61_200;
        public const long MinimumAreaSquareCentimeters = 200_000;
        public const long MaximumAreaSquareCentimeters = 2_000_000;

        private const int VertexLimitCentimeters = 5_000;
        private const int PivotLimitCentimeters = 1_000_000;
        private const int TrigScale = 1_000_000;

        private readonly Ledger ledger;
        private readonly List<PlacedParcel> parcels = new List<PlacedParcel>();
        private readonly HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);

        private SitePlan(Ledger ledger) => this.ledger = ledger;

        public static SitePlan Open(Ledger ledger)
        {
            if (ledger == null)
                throw new ArgumentNullException(nameof(ledger));
            return new SitePlan(ledger);
        }

        public static PlanPoint[] PitchPolygon() => new[]
        {
            new PlanPoint(-PitchHalfWidthCentimeters, -PitchHalfLengthCentimeters),
            new PlanPoint(PitchHalfWidthCentimeters, -PitchHalfLengthCentimeters),
            new PlanPoint(PitchHalfWidthCentimeters, PitchHalfLengthCentimeters),
            new PlanPoint(-PitchHalfWidthCentimeters, PitchHalfLengthCentimeters)
        };

        public IReadOnlyList<PlacedParcel> Parcels => Array.AsReadOnly(parcels.ToArray());

        public PlanDraft PoseOf(PlaceParcelCommand command)
        {
            PlanPoint[] local = Prepare(command);
            long cost = Quote(local);
            return Transform(command, local, cost);
        }

        public PlacedParcel Apply(PlaceParcelCommand command)
        {
            PlanDraft draft = PoseOf(command);
            if (ids.Contains(command.ParcelId))
                throw new InvalidDataException("Parcel id is already used.");
            if (parcels.Count == MaximumParcels)
                throw new InvalidDataException("Parcel limit reached.");

            IReadOnlyList<PlanPoint> footprint = draft.Footprint;
            for (int i = 0; i < footprint.Count; i++)
            {
                PlanPoint point = footprint[i];
                if (point.XCentimeters < LandMinXCentimeters || point.XCentimeters >= LandMaxXCentimeters
                    || point.ZCentimeters < LandMinZCentimeters || point.ZCentimeters >= LandMaxZCentimeters)
                    throw new InvalidDataException("Parcel is outside the owned land.");
            }

            for (int i = 0; i < parcels.Count; i++)
            {
                if (Overlaps(footprint, parcels[i].Footprint))
                    throw new InvalidDataException("Parcel overlaps an existing footprint.");
            }

            if (draft.CostCents > ledger.BankCents)
                throw new InvalidDataException("Parcel cost exceeds the bank balance.");

            string eventId = "build:" + command.ParcelId;
            ledger.Post(eventId, command.ElapsedMinutes, new[]
            {
                new LedgerLine(LedgerAccount.Expense(BuildCostCenter), draft.CostCents),
                new LedgerLine(LedgerAccount.Bank, checked(-draft.CostCents))
            });

            var placed = new PlacedParcel(command.ParcelId, draft, eventId);
            parcels.Add(placed);
            ids.Add(command.ParcelId);
            return placed;
        }

        private static PlanPoint[] Prepare(PlaceParcelCommand command)
        {
            if (command == null)
                throw new ArgumentNullException(nameof(command));
            if (!string.Equals(command.DefinitionId, PitchPadId, StringComparison.Ordinal))
                throw new InvalidDataException("Unknown build definition.");
            if (command.ParcelId.Length > 58)
                throw new InvalidDataException("Parcel id exceeds the limit.");
            if (command.PivotXCentimeters < -PivotLimitCentimeters || command.PivotXCentimeters > PivotLimitCentimeters
                || command.PivotZCentimeters < -PivotLimitCentimeters || command.PivotZCentimeters > PivotLimitCentimeters)
                throw new InvalidDataException("Parcel pivot exceeds the limit.");

            IReadOnlyList<PlanPoint> local = command.LocalPolygon;
            if (local.Count < 3 || local.Count > 8)
                throw new InvalidDataException("Parcel polygon needs three to eight vertices.");

            var copy = new PlanPoint[local.Count];
            for (int i = 0; i < copy.Length; i++)
            {
                PlanPoint point = local[i];
                if (point.XCentimeters < -VertexLimitCentimeters || point.XCentimeters > VertexLimitCentimeters
                    || point.ZCentimeters < -VertexLimitCentimeters || point.ZCentimeters > VertexLimitCentimeters)
                    throw new InvalidDataException("Parcel vertex exceeds the limit.");
                copy[i] = point;
            }

            if (!IsStrictlyConvex(copy))
                throw new InvalidDataException("Parcel polygon is not convex.");

            long area = Area(copy);
            if (area < MinimumAreaSquareCentimeters || area > MaximumAreaSquareCentimeters)
                throw new InvalidDataException("Parcel area is outside the pitch limits.");
            if (area % 10 != 0)
                throw new InvalidDataException("Parcel area is not billable.");
            return copy;
        }

        private static long Quote(PlanPoint[] local) => Area(local) * CentsPerSquareMeter / 10_000;

        private static PlanDraft Transform(PlaceParcelCommand command, PlanPoint[] local, long cost)
        {
            long pivotX = command.Grid ? Snap(command.PivotXCentimeters, GridCentimeters) : command.PivotXCentimeters;
            long pivotZ = command.Grid ? Snap(command.PivotZCentimeters, GridCentimeters) : command.PivotZCentimeters;
            int rotation = command.Grid ? SnapRotation(command.RotationMillidegrees) : Wrap(command.RotationMillidegrees);
            var world = new PlanPoint[local.Length];
            for (int i = 0; i < local.Length; i++)
            {
                PlanPoint offset = Rotate(local[i], rotation);
                world[i] = new PlanPoint(pivotX + offset.XCentimeters, pivotZ + offset.ZCentimeters);
            }

            if (!IsStrictlyConvex(world))
                throw new InvalidDataException("Parcel footprint collapsed.");
            return new PlanDraft(pivotX, pivotZ, rotation, cost, world);
        }

        private static bool Overlaps(IReadOnlyList<PlanPoint> left, IReadOnlyList<PlanPoint> right) =>
            !Separated(left, right) && !Separated(right, left);

        private static bool Separated(IReadOnlyList<PlanPoint> edges, IReadOnlyList<PlanPoint> other)
        {
            for (int i = 0; i < edges.Count; i++)
            {
                PlanPoint start = edges[i];
                PlanPoint end = edges[(i + 1) % edges.Count];
                long normalX = -(end.ZCentimeters - start.ZCentimeters);
                long normalZ = end.XCentimeters - start.XCentimeters;
                Range(edges, normalX, normalZ, out long minLeft, out long maxLeft);
                Range(other, normalX, normalZ, out long minRight, out long maxRight);
                if (maxLeft <= minRight || maxRight <= minLeft)
                    return true;
            }

            return false;
        }

        private static void Range(IReadOnlyList<PlanPoint> polygon, long normalX, long normalZ, out long min, out long max)
        {
            min = max = polygon[0].XCentimeters * normalX + polygon[0].ZCentimeters * normalZ;
            for (int i = 1; i < polygon.Count; i++)
            {
                long dot = polygon[i].XCentimeters * normalX + polygon[i].ZCentimeters * normalZ;
                if (dot < min)
                    min = dot;
                if (dot > max)
                    max = dot;
            }
        }

        private static bool IsStrictlyConvex(PlanPoint[] polygon)
        {
            for (int i = 0; i < polygon.Length; i++)
            {
                PlanPoint a = polygon[i];
                PlanPoint b = polygon[(i + 1) % polygon.Length];
                PlanPoint c = polygon[(i + 2) % polygon.Length];
                long cross = (b.XCentimeters - a.XCentimeters) * (c.ZCentimeters - b.ZCentimeters)
                    - (b.ZCentimeters - a.ZCentimeters) * (c.XCentimeters - b.XCentimeters);
                if (cross <= 0)
                    return false;
            }

            return true;
        }

        private static long Area(PlanPoint[] polygon)
        {
            long twice = 0;
            for (int i = 0; i < polygon.Length; i++)
            {
                PlanPoint current = polygon[i];
                PlanPoint next = polygon[(i + 1) % polygon.Length];
                twice += current.XCentimeters * next.ZCentimeters - next.XCentimeters * current.ZCentimeters;
            }

            return twice / 2;
        }

        private static PlanPoint Rotate(PlanPoint local, int rotation)
        {
            int sin = SinMillions(rotation);
            int cos = SinMillions(rotation + 90_000);
            long x = Round(local.XCentimeters * cos + local.ZCentimeters * sin);
            long z = Round(-local.XCentimeters * sin + local.ZCentimeters * cos);
            return new PlanPoint(x, z);
        }

        private static long Round(long product)
        {
            if (product >= 0)
                return (product + 500_000) / TrigScale;
            return (product - 500_000) / TrigScale;
        }

        private static long Snap(long value, long cell)
        {
            if (value >= 0)
                return ((value + cell / 2) / cell) * cell;
            return -((-value + cell / 2) / cell) * cell;
        }

        private static int SnapRotation(int millidegrees)
        {
            int wrapped = Wrap(millidegrees);
            int snapped = ((wrapped + GridRotationMillidegrees / 2) / GridRotationMillidegrees) * GridRotationMillidegrees;
            return snapped == 360_000 ? 0 : snapped;
        }

        private static int Wrap(int millidegrees)
        {
            int wrapped = millidegrees % 360_000;
            return wrapped < 0 ? wrapped + 360_000 : wrapped;
        }

        // Millionths of sine for whole degrees 0..90. The samples match the presence look vector.
        private static int SinMillions(int millidegrees)
        {
            int angle = Wrap(millidegrees);
            int sign = 1;
            if (angle > 180_000)
            {
                angle = 360_000 - angle;
                sign = -1;
            }

            if (angle > 90_000)
                angle = 180_000 - angle;
            int degree = (angle + 500) / 1000;
            if (degree > 90)
                degree = 90;
            return sign * SineMillionsTable[degree];
        }

        private static readonly int[] SineMillionsTable =
        {
            0, 17452, 34899, 52336, 69756, 87156, 104528, 121869, 139173, 156434,
            173648, 190809, 207912, 224951, 241922, 258819, 275637, 292372, 309017, 325568,
            342020, 358368, 374607, 390731, 406737, 422618, 438371, 453990, 469472, 484810,
            500000, 515038, 529919, 544639, 559193, 573576, 587785, 601815, 615661, 629320,
            642788, 656059, 669131, 681998, 694658, 707107, 719340, 731354, 743145, 754710,
            766044, 777146, 788011, 798636, 809017, 819152, 829038, 838671, 848048, 857167,
            866025, 874620, 882948, 891007, 898794, 906308, 913545, 920505, 927184, 933580,
            939693, 945519, 951057, 956305, 961262, 965926, 970296, 974370, 978148, 981627,
            984808, 987688, 990268, 992546, 994522, 996195, 997564, 998630, 999391, 999848,
            1000000
        };
    }
}
