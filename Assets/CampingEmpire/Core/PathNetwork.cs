using System;
using System.Collections.Generic;
using System.IO;

namespace CampingEmpire.Core
{
    public enum PathUse
    {
        Foot = 1,
        Vehicle = 2
    }

    public enum PathSurface
    {
        Gravel = 1,
        Paved = 2
    }

    public readonly struct PathPoint : IEquatable<PathPoint>
    {
        public long XCentimeters { get; }
        public long ZCentimeters { get; }

        public PathPoint(long xCentimeters, long zCentimeters)
        {
            XCentimeters = xCentimeters;
            ZCentimeters = zCentimeters;
        }

        public bool Equals(PathPoint other) => XCentimeters == other.XCentimeters && ZCentimeters == other.ZCentimeters;

        public override bool Equals(object obj) => obj is PathPoint other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                return ((int)XCentimeters * 397) ^ (int)ZCentimeters;
            }
        }
    }

    public sealed class BuildPathCommand
    {
        public string PathId { get; }
        public PathUse Use { get; }
        public PathSurface Surface { get; }
        public int WidthCentimeters { get; }
        public bool Wheelchair { get; }
        public long ElapsedMinutes { get; }
        public IReadOnlyList<PathPoint> Spline { get; }

        public BuildPathCommand(string pathId, PathUse use, PathSurface surface, int widthCentimeters, bool wheelchair,
            long elapsedMinutes, IReadOnlyList<PathPoint> spline)
        {
            if (pathId == null)
                throw new ArgumentNullException(nameof(pathId));
            if (spline == null)
                throw new ArgumentNullException(nameof(spline));
            if (!ModIdentity.IsValidId(pathId))
                throw new InvalidDataException("Path ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (elapsedMinutes < 0)
                throw new InvalidDataException("Elapsed minute cannot be negative.");

            var copy = new PathPoint[spline.Count];
            for (int i = 0; i < copy.Length; i++)
                copy[i] = spline[i];

            PathId = pathId;
            Use = use;
            Surface = surface;
            WidthCentimeters = widthCentimeters;
            Wheelchair = wheelchair;
            ElapsedMinutes = elapsedMinutes;
            Spline = copy;
        }
    }

    public sealed class RouteRequest
    {
        public PathUse Use { get; }
        public bool Wheelchair { get; }
        public bool Rescue { get; }
        public int MinimumWidthCentimeters { get; }
        public PathPoint From { get; }
        public PathPoint To { get; }

        public RouteRequest(PathUse use, bool wheelchair, bool rescue, int minimumWidthCentimeters, PathPoint from, PathPoint to)
        {
            if (!Enum.IsDefined(typeof(PathUse), use))
                throw new InvalidDataException("Unknown path use.");
            if (minimumWidthCentimeters <= 0)
                throw new InvalidDataException("Route width must be positive.");
            if (rescue && (use != PathUse.Vehicle || wheelchair))
                throw new InvalidDataException("Rescue access uses the vehicle paths.");

            Use = use;
            Wheelchair = wheelchair;
            Rescue = rescue;
            MinimumWidthCentimeters = minimumWidthCentimeters;
            From = from;
            To = to;
        }
    }

    public sealed class PathDraft
    {
        public string PathId { get; }
        public PathUse Use { get; }
        public PathSurface Surface { get; }
        public int WidthCentimeters { get; }
        public bool Wheelchair { get; }
        public long LengthCentimeters { get; }
        public long CostCents { get; }
        public IReadOnlyList<PathPoint> Points { get; }
        public IReadOnlyList<ChunkAddress> Chunks { get; }

        internal PathDraft(string pathId, PathUse use, PathSurface surface, int widthCentimeters, bool wheelchair,
            long lengthCentimeters, long costCents, PathPoint[] points, ChunkAddress[] chunks)
        {
            PathId = pathId;
            Use = use;
            Surface = surface;
            WidthCentimeters = widthCentimeters;
            Wheelchair = wheelchair;
            LengthCentimeters = lengthCentimeters;
            CostCents = costCents;
            Points = points;
            Chunks = chunks;
        }
    }

    public sealed class BuiltPath
    {
        public string Id { get; }
        public PathUse Use { get; }
        public PathSurface Surface { get; }
        public int WidthCentimeters { get; }
        public bool Wheelchair { get; }
        public long LengthCentimeters { get; }
        public long CostCents { get; }
        public string EventId { get; }
        public IReadOnlyList<PathPoint> Points { get; }
        public IReadOnlyList<ChunkAddress> Chunks { get; }

        internal BuiltPath(PathDraft draft, string eventId)
        {
            Id = draft.PathId;
            Use = draft.Use;
            Surface = draft.Surface;
            WidthCentimeters = draft.WidthCentimeters;
            Wheelchair = draft.Wheelchair;
            LengthCentimeters = draft.LengthCentimeters;
            CostCents = draft.CostCents;
            EventId = eventId;
            Points = draft.Points;
            Chunks = draft.Chunks;
        }
    }

    public sealed class Route
    {
        public IReadOnlyList<PathPoint> Points { get; }
        public long LengthCentimeters { get; }

        internal Route(PathPoint[] points, long lengthCentimeters)
        {
            Points = points;
            LengthCentimeters = lengthCentimeters;
        }
    }

    /// <summary>
    /// Foot and vehicle paths. The sampled centerline is the route. A missing link throws and does not move anyone.
    /// </summary>
    public sealed class PathNetwork
    {
        public const int SampleStepCentimeters = 100;
        public const int FootCentsPerMeter = 1_500;
        public const int VehicleCentsPerMeter = 4_000;
        public const int RescueWidthCentimeters = 300;
        public const int WheelchairWidthCentimeters = 120;
        public const int MaximumPaths = 64;
        public const string PathCostCenter = "path";
        public static PathPoint Gate => new PathPoint(80_000, 51_199);

        private const int MinimumLengthCentimeters = 100;
        private const int MaximumLengthCentimeters = 20_000;
        private const int MaximumControls = 8;
        private const int MaximumIdLength = 55;

        private readonly Ledger ledger;
        private readonly List<BuiltPath> paths = new List<BuiltPath>();
        private readonly HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, PathPoint> watched = new Dictionary<string, PathPoint>(StringComparer.Ordinal);
        private readonly HashSet<ChunkAddress> dirty = new HashSet<ChunkAddress>();

        private PathNetwork(Ledger ledger) => this.ledger = ledger;

        public static PathNetwork Open(Ledger ledger)
        {
            if (ledger == null)
                throw new ArgumentNullException(nameof(ledger));
            return new PathNetwork(ledger);
        }

        public IReadOnlyList<BuiltPath> Paths => paths.ToArray();

        public IReadOnlyList<ChunkAddress> DirtyChunks
        {
            get
            {
                var copy = new ChunkAddress[dirty.Count];
                dirty.CopyTo(copy);
                Array.Sort(copy, CompareChunks);
                return copy;
            }
        }

        public void ClearDirty() => dirty.Clear();

        public PathDraft Quote(BuildPathCommand command)
        {
            if (command == null)
                throw new ArgumentNullException(nameof(command));
            if (command.PathId.Length > MaximumIdLength)
                throw new InvalidDataException("Path id exceeds the limit.");
            if (!Enum.IsDefined(typeof(PathUse), command.Use))
                throw new InvalidDataException("Unknown path use.");
            if (!Enum.IsDefined(typeof(PathSurface), command.Surface))
                throw new InvalidDataException("Unknown path surface.");
            if (command.Spline.Count < 2 || command.Spline.Count > MaximumControls)
                throw new InvalidDataException("Path spline needs two to eight points.");

            int minimumWidth = command.Use == PathUse.Foot ? 80 : 250;
            int maximumWidth = command.Use == PathUse.Foot ? 400 : 800;
            if (command.WidthCentimeters < minimumWidth || command.WidthCentimeters > maximumWidth)
                throw new InvalidDataException("Path width is outside the limits.");
            if (command.Wheelchair && command.Use != PathUse.Foot)
                throw new InvalidDataException("A vehicle path is not a wheelchair path.");
            if (command.Wheelchair && command.WidthCentimeters < WheelchairWidthCentimeters)
                throw new InvalidDataException("Wheelchair width is below the limit.");

            var samples = new List<PathPoint> { command.Spline[0] };
            long length = 0;
            for (int segment = 1; segment < command.Spline.Count; segment++)
            {
                PathPoint from = command.Spline[segment - 1];
                PathPoint to = command.Spline[segment];
                long dx = to.XCentimeters - from.XCentimeters;
                long dz = to.ZCentimeters - from.ZCentimeters;
                long span = Hypot(dx, dz);
                if (span == 0)
                    throw new InvalidDataException("Path spline collapsed.");
                for (long distance = SampleStepCentimeters; distance < span; distance += SampleStepCentimeters)
                {
                    samples.Add(new PathPoint(
                        from.XCentimeters + Scale(dx, distance, span),
                        from.ZCentimeters + Scale(dz, distance, span)));
                }

                samples.Add(to);
                length = checked(length + span);
            }

            if (length < MinimumLengthCentimeters || length > MaximumLengthCentimeters)
                throw new InvalidDataException("Path length is outside the limits.");

            ChunkWorld map = ChunkWorld.CreateGraybox();
            var chunkSet = new HashSet<ChunkAddress>();
            for (int i = 0; i < samples.Count; i++)
            {
                PathPoint point = samples[i];
                if (point.XCentimeters < 0 || point.ZCentimeters < 0
                    || point.XCentimeters >= ChunkWorld.MapCentimeters || point.ZCentimeters >= ChunkWorld.MapCentimeters)
                    throw new InvalidDataException("Path is outside the map.");
                if (map.Sample(point.XCentimeters, point.ZCentimeters).Cover == GroundCover.Water)
                    throw new InvalidDataException("Path cannot cross water.");
                chunkSet.Add(map.AddressOf(point.XCentimeters, point.ZCentimeters));
            }

            int rate = command.Use == PathUse.Foot ? FootCentsPerMeter : VehicleCentsPerMeter;
            long cost = length * rate / 100;
            var chunks = new ChunkAddress[chunkSet.Count];
            chunkSet.CopyTo(chunks);
            Array.Sort(chunks, CompareChunks);
            return new PathDraft(command.PathId, command.Use, command.Surface, command.WidthCentimeters, command.Wheelchair,
                length, cost, samples.ToArray(), chunks);
        }

        public BuiltPath Apply(BuildPathCommand command)
        {
            PathDraft draft = Quote(command);
            if (ids.Contains(command.PathId))
                throw new InvalidDataException("Path id is already used.");
            if (paths.Count == MaximumPaths)
                throw new InvalidDataException("Path limit reached.");
            if (draft.CostCents > ledger.BankCents)
                throw new InvalidDataException("Path cost exceeds the bank balance.");

            string eventId = "path:" + command.PathId;
            ledger.Post(eventId, command.ElapsedMinutes, new[]
            {
                new LedgerLine(LedgerAccount.Expense(PathCostCenter), draft.CostCents),
                new LedgerLine(LedgerAccount.Bank, checked(-draft.CostCents))
            });

            var built = new BuiltPath(draft, eventId);
            paths.Add(built);
            ids.Add(built.Id);
            MarkDirty(built.Chunks);
            return built;
        }

        public void WatchRescue(string id, PathPoint point)
        {
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            if (!ModIdentity.IsValidId(id))
                throw new InvalidDataException("Rescue point ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (point.XCentimeters < 0 || point.ZCentimeters < 0
                || point.XCentimeters >= ChunkWorld.MapCentimeters || point.ZCentimeters >= ChunkWorld.MapCentimeters)
                throw new InvalidDataException("Path is outside the map.");
            if (!watched.TryAdd(id, point))
                throw new InvalidDataException("Rescue point id is already used.");
        }

        public void Demolish(string id, long elapsedMinutes)
        {
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            if (elapsedMinutes < 0)
                throw new InvalidDataException("Elapsed minute cannot be negative.");
            BuiltPath path = Require(id);
            if (BreaksRescue(path))
                throw new InvalidDataException("Demolition would remove rescue access.");

            long fee = path.CostCents / 2;
            if (fee > ledger.BankCents)
                throw new InvalidDataException("Demolition cost exceeds the bank balance.");

            ledger.Post("demolish:" + id, elapsedMinutes, new[]
            {
                new LedgerLine(LedgerAccount.Expense(PathCostCenter), fee),
                new LedgerLine(LedgerAccount.Bank, checked(-fee))
            });
            paths.Remove(path);
            ids.Remove(id);
            MarkDirty(path.Chunks);
        }

        public Route FindRoute(RouteRequest request)
        {
            if (!TryFind(request, out Route route))
                throw new InvalidDataException("Route is unreachable.");
            return route;
        }

        public bool HasRescueAccess(PathPoint point)
        {
            var request = new RouteRequest(PathUse.Vehicle, false, true, RescueWidthCentimeters, Gate, point);
            return TryFind(request, out Route route)
                && route.Points[0].Equals(Gate)
                && route.Points[route.Points.Count - 1].Equals(point);
        }

        private bool BreaksRescue(BuiltPath path)
        {
            var protectedPoints = new List<PathPoint>();
            foreach (PathPoint point in watched.Values)
            {
                if (HasRescueAccess(point))
                    protectedPoints.Add(point);
            }

            if (protectedPoints.Count == 0)
                return false;

            paths.Remove(path);
            bool broken = false;
            for (int i = 0; i < protectedPoints.Count; i++)
            {
                if (!HasRescueAccess(protectedPoints[i]))
                    broken = true;
            }

            paths.Add(path);
            return broken;
        }

        private bool TryFind(RouteRequest request, out Route route)
        {
            route = null;
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            Dictionary<NodeKey, List<Link>> graph = Graph();
            var start = new NodeKey(request.From.XCentimeters, request.From.ZCentimeters);
            var goal = new NodeKey(request.To.XCentimeters, request.To.ZCentimeters);
            if (!graph.ContainsKey(start) || !graph.ContainsKey(goal))
                return false;
            if (start.Equals(goal))
            {
                route = new Route(new[] { request.From }, 0);
                return true;
            }

            var distance = new Dictionary<NodeKey, long>();
            var previous = new Dictionary<NodeKey, NodeKey>();
            var unsettled = new HashSet<NodeKey>();
            foreach (NodeKey key in graph.Keys)
            {
                distance[key] = long.MaxValue;
                unsettled.Add(key);
            }

            distance[start] = 0;
            while (unsettled.Count > 0)
            {
                NodeKey current = default;
                long best = long.MaxValue;
                bool any = false;
                foreach (NodeKey key in unsettled)
                {
                    long candidate = distance[key];
                    if (!any || candidate < best || (candidate == best && CompareNodes(key, current) < 0))
                    {
                        best = candidate;
                        current = key;
                        any = true;
                    }
                }

                if (best == long.MaxValue)
                    break;
                unsettled.Remove(current);
                if (current.Equals(goal))
                    break;

                List<Link> links = graph[current];
                for (int i = 0; i < links.Count; i++)
                {
                    Link link = links[i];
                    if (!unsettled.Contains(link.To) || !Allows(link, request))
                        continue;
                    long next = checked(distance[current] + link.Length);
                    if (next < distance[link.To])
                    {
                        distance[link.To] = next;
                        previous[link.To] = current;
                    }
                }
            }

            if (distance[goal] == long.MaxValue)
                return false;

            var reversed = new List<PathPoint>();
            NodeKey cursor = goal;
            while (true)
            {
                reversed.Add(new PathPoint(cursor.X, cursor.Z));
                if (cursor.Equals(start))
                    break;
                cursor = previous[cursor];
            }

            reversed.Reverse();
            route = new Route(reversed.ToArray(), distance[goal]);
            return true;
        }

        private Dictionary<NodeKey, List<Link>> Graph()
        {
            var graph = new Dictionary<NodeKey, List<Link>>();
            for (int pathIndex = 0; pathIndex < paths.Count; pathIndex++)
            {
                BuiltPath path = paths[pathIndex];
                IReadOnlyList<PathPoint> points = path.Points;
                for (int i = 1; i < points.Count; i++)
                {
                    var from = new NodeKey(points[i - 1].XCentimeters, points[i - 1].ZCentimeters);
                    var to = new NodeKey(points[i].XCentimeters, points[i].ZCentimeters);
                    long length = Hypot(to.X - from.X, to.Z - from.Z);
                    AddLink(graph, from, to, length, path);
                    AddLink(graph, to, from, length, path);
                }
            }

            return graph;
        }

        private static void AddLink(Dictionary<NodeKey, List<Link>> graph, NodeKey from, NodeKey to, long length, BuiltPath path)
        {
            if (!graph.TryGetValue(from, out List<Link> links))
            {
                links = new List<Link>();
                graph.Add(from, links);
            }

            if (!graph.ContainsKey(to))
                graph.Add(to, new List<Link>());
            links.Add(new Link(to, length, path.Use, path.Surface, path.WidthCentimeters, path.Wheelchair));
        }

        private static bool Allows(Link link, RouteRequest request)
        {
            if (link.Use != request.Use || link.Width < request.MinimumWidthCentimeters)
                return false;
            if (request.Wheelchair && !link.Wheelchair)
                return false;
            return !request.Rescue || link.Surface == PathSurface.Paved;
        }

        private BuiltPath Require(string id)
        {
            for (int i = 0; i < paths.Count; i++)
            {
                if (string.Equals(paths[i].Id, id, StringComparison.Ordinal))
                    return paths[i];
            }

            throw new InvalidDataException("Unknown path.");
        }

        private void MarkDirty(IReadOnlyList<ChunkAddress> chunks)
        {
            for (int i = 0; i < chunks.Count; i++)
                dirty.Add(chunks[i]);
        }

        private static long Hypot(long dx, long dz)
        {
            ulong square = checked((ulong)(dx * dx) + (ulong)(dz * dz));
            ulong root = FloorSqrt(square);
            ulong remainder = square - root * root;
            if (remainder * 2 >= root * 2 + 1)
                root++;
            return (long)root;
        }

        private static ulong FloorSqrt(ulong value)
        {
            ulong low = 0;
            ulong high = 1UL << 32;
            while (low < high)
            {
                ulong mid = (low + high + 1) >> 1;
                if (mid <= value / mid)
                    low = mid;
                else
                    high = mid - 1;
            }

            return low;
        }

        private static long Scale(long delta, long distance, long length)
        {
            long product = delta * distance;
            long quotient = product / length;
            long remainder = product % length;
            if (remainder == 0)
                return quotient;
            if (product >= 0)
            {
                if (remainder * 2 >= length)
                    quotient++;
            }
            else if (-remainder * 2 >= length)
                quotient--;
            return quotient;
        }

        private static int CompareChunks(ChunkAddress left, ChunkAddress right)
        {
            int byX = left.X.CompareTo(right.X);
            return byX != 0 ? byX : left.Z.CompareTo(right.Z);
        }

        private static int CompareNodes(NodeKey left, NodeKey right)
        {
            int byX = left.X.CompareTo(right.X);
            return byX != 0 ? byX : left.Z.CompareTo(right.Z);
        }

        private readonly struct NodeKey : IEquatable<NodeKey>
        {
            public long X { get; }
            public long Z { get; }

            public NodeKey(long x, long z)
            {
                X = x;
                Z = z;
            }

            public bool Equals(NodeKey other) => X == other.X && Z == other.Z;

            public override bool Equals(object obj) => obj is NodeKey other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    return ((int)X * 397) ^ (int)Z;
                }
            }
        }

        private readonly struct Link
        {
            public NodeKey To { get; }
            public long Length { get; }
            public PathUse Use { get; }
            public PathSurface Surface { get; }
            public int Width { get; }
            public bool Wheelchair { get; }

            public Link(NodeKey to, long length, PathUse use, PathSurface surface, int width, bool wheelchair)
            {
                To = to;
                Length = length;
                Use = use;
                Surface = surface;
                Width = width;
                Wheelchair = wheelchair;
            }
        }
    }
}
