using System;
using System.Collections.Generic;
using System.IO;

namespace CampingEmpire.Core
{
    public enum GuestActivity
    {
        Idle = 1,
        Walking = 2,
        Waiting = 3,
        Showering = 4,
        Resting = 5
    }

    public sealed class GuestWalker
    {
        public string HouseholdId { get; }
        public long XCentimeters { get; }
        public long ZCentimeters { get; }
        public GuestActivity Activity { get; }
        public string TargetId { get; }
        public bool Showered { get; }
        public bool Rested { get; }

        internal GuestWalker(string householdId, long xCentimeters, long zCentimeters, GuestActivity activity,
            string targetId, bool showered, bool rested)
        {
            HouseholdId = householdId;
            XCentimeters = xCentimeters;
            ZCentimeters = zCentimeters;
            Activity = activity;
            TargetId = targetId;
            Showered = showered;
            Rested = rested;
        }
    }

    /// <summary>
    /// One walk, one shower queue and one rest. The purse and the ledger are not touched.
    /// </summary>
    public sealed class GuestDay
    {
        public const int WalkCentimetersPerMinute = 9_000;
        public const int ShowerMinutes = 10;
        public const int RestMinutes = 10;
        public const int ShowerSlots = 1;
        public const long ShowerUtility = 1_000_000;
        public const long RestUtility = 500_000;
        public const string StandGoalId = "stand";

        private readonly GuestBook book;
        private readonly PathNetwork paths;
        private readonly FacilityBoard facilities;
        private readonly List<WalkerState> order = new List<WalkerState>();
        private readonly Dictionary<string, WalkerState> byId = new Dictionary<string, WalkerState>(StringComparer.Ordinal);
        private int clock;
        private int nextQueueOrder = 1;

        private GuestDay(GuestBook book, PathNetwork paths, FacilityBoard facilities)
        {
            this.book = book;
            this.paths = paths;
            this.facilities = facilities;
        }

        public static GuestDay Open(GuestBook book, PathNetwork paths, FacilityBoard facilities)
        {
            if (book == null)
                throw new ArgumentNullException(nameof(book));
            if (paths == null)
                throw new ArgumentNullException(nameof(paths));
            if (facilities == null)
                throw new ArgumentNullException(nameof(facilities));
            return new GuestDay(book, paths, facilities);
        }

        public int Clock => clock;

        public void SetStand(string householdId, PathPoint stand)
        {
            GuestHousehold household = book.Require(householdId);
            if (byId.ContainsKey(household.Id))
                throw new InvalidDataException("Guest stand is already set.");

            try
            {
                paths.FindRoute(Request(household, stand, stand));
            }
            catch (InvalidDataException exception)
            {
                if (exception.Message == "Route is unreachable.")
                    throw new InvalidDataException("Guest stand is not on a path.");
                throw;
            }

            var walker = new WalkerState(household.Id, stand);
            order.Add(walker);
            byId.Add(household.Id, walker);
        }

        public GuestWalker Walker(string householdId)
        {
            if (!byId.TryGetValue(householdId, out WalkerState walker))
            {
                book.Require(householdId);
                throw new InvalidDataException("Guest has no stand.");
            }

            return Snapshot(walker);
        }

        public IReadOnlyList<GuestWalker> Visible()
        {
            var list = new List<GuestWalker>();
            for (int i = 0; i < order.Count; i++)
            {
                WalkerState walker = order[i];
                if (walker.Joined && CanAct(book.Require(walker.Id)))
                    list.Add(Snapshot(walker));
            }

            return list;
        }

        public void AdvanceTo(int minute)
        {
            if (minute < 0)
                throw new InvalidDataException("Day minute cannot be negative.");
            if (minute < clock)
                throw new InvalidDataException("Day minute cannot go backwards.");

            while (clock < minute)
            {
                clock++;
                StepOneMinute();
            }
        }

        private void StepOneMinute()
        {
            for (int i = 0; i < order.Count; i++)
            {
                WalkerState walker = order[i];
                if (!CanAct(book.Require(walker.Id)))
                {
                    Release(walker);
                    continue;
                }

                if ((walker.Activity == GuestActivity.Showering || walker.Activity == GuestActivity.Resting)
                    && clock >= walker.ServiceEndsAt)
                    FinishService(walker);
            }

            PromoteQueues();

            for (int i = 0; i < order.Count; i++)
            {
                WalkerState walker = order[i];
                GuestHousehold household = book.Require(walker.Id);
                if (!CanAct(household))
                    continue;
                if (!walker.Joined)
                {
                    walker.Joined = true;
                    continue;
                }

                if (walker.Activity == GuestActivity.Waiting && !Operational(walker.TargetId))
                    Release(walker);
                if (walker.Activity == GuestActivity.Idle)
                    BeginGoal(walker, household);
                if (walker.Activity == GuestActivity.Walking)
                    Walk(walker, household);
            }
        }

        private void FinishService(WalkerState walker)
        {
            if (walker.Activity == GuestActivity.Showering)
                walker.Showered = true;
            else
                walker.Rested = true;
            Release(walker);
        }

        private void Release(WalkerState walker)
        {
            walker.Activity = GuestActivity.Idle;
            walker.TargetId = null;
            walker.Route = null;
            walker.ServiceEndsAt = 0;
        }

        private void PromoteQueues()
        {
            var facilitiesInQueue = new List<string>();
            for (int i = 0; i < order.Count; i++)
            {
                WalkerState waiter = order[i];
                if (waiter.Activity != GuestActivity.Waiting || facilitiesInQueue.Contains(waiter.TargetId))
                    continue;
                facilitiesInQueue.Add(waiter.TargetId);
            }

            for (int i = 0; i < facilitiesInQueue.Count; i++)
            {
                string facilityId = facilitiesInQueue[i];
                if (!Operational(facilityId))
                    continue;
                while (Showering(facilityId) < ShowerSlots)
                {
                    WalkerState next = NextWaiter(facilityId);
                    if (next == null)
                        break;
                    StartShower(next);
                }
            }
        }

        private WalkerState NextWaiter(string facilityId)
        {
            WalkerState best = null;
            for (int i = 0; i < order.Count; i++)
            {
                WalkerState walker = order[i];
                if (walker.Activity != GuestActivity.Waiting || !string.Equals(walker.TargetId, facilityId, StringComparison.Ordinal))
                    continue;
                if (!CanAct(book.Require(walker.Id)))
                    continue;
                if (best == null || walker.QueueOrder < best.QueueOrder)
                    best = walker;
            }

            return best;
        }

        private void BeginGoal(WalkerState walker, GuestHousehold household)
        {
            if (!walker.Showered)
            {
                ShowerChoice choice = BestShower(walker, household);
                Follow(walker, household, choice.Route, choice.FacilityId, true);
                return;
            }

            if (!walker.Rested)
            {
                Route route = paths.FindRoute(Request(household, walker.Point, walker.Stand));
                Follow(walker, household, route, StandGoalId, false);
                return;
            }

            walker.Activity = GuestActivity.Idle;
        }

        private void Follow(WalkerState walker, GuestHousehold household, Route route, string targetId, bool shower)
        {
            var points = new List<PathPoint>(route.Points.Count);
            for (int i = 0; i < route.Points.Count; i++)
                points.Add(route.Points[i]);

            walker.Route = points;
            walker.TargetId = targetId;
            walker.Activity = GuestActivity.Walking;
            walker.ShowerGoal = shower;
            if (route.LengthCentimeters == 0 || points.Count <= 1)
                Arrive(walker, household);
        }

        private void Walk(WalkerState walker, GuestHousehold household)
        {
            int budget = WalkCentimetersPerMinute;
            while (budget > 0 && walker.Route != null && walker.Route.Count > 1)
            {
                PathPoint from = walker.Route[0];
                PathPoint to = walker.Route[1];
                long span = Span(from, to);
                if (span <= budget)
                {
                    budget -= (int)span;
                    walker.Route.RemoveAt(0);
                    walker.X = to.XCentimeters;
                    walker.Z = to.ZCentimeters;
                    walker.Route[0] = to;
                }
                else
                {
                    walker.X = from.XCentimeters + (to.XCentimeters - from.XCentimeters) * budget / span;
                    walker.Z = from.ZCentimeters + (to.ZCentimeters - from.ZCentimeters) * budget / span;
                    walker.Route[0] = new PathPoint(walker.X, walker.Z);
                    budget = 0;
                }
            }

            if (walker.Route == null || walker.Route.Count <= 1)
                Arrive(walker, household);
        }

        private void Arrive(WalkerState walker, GuestHousehold household)
        {
            if (walker.Route != null && walker.Route.Count > 0)
            {
                PathPoint end = walker.Route[walker.Route.Count - 1];
                walker.X = end.XCentimeters;
                walker.Z = end.ZCentimeters;
            }

            walker.Route = null;
            if (walker.ShowerGoal)
            {
                if (!Operational(walker.TargetId))
                {
                    Release(walker);
                    BeginGoal(walker, household);
                    return;
                }

                if (Showering(walker.TargetId) < ShowerSlots)
                    StartShower(walker);
                else
                    StartWait(walker);
                return;
            }

            StartRest(walker);
        }

        private void StartShower(WalkerState walker)
        {
            walker.Activity = GuestActivity.Showering;
            walker.ServiceEndsAt = clock + ShowerMinutes;
            walker.QueueOrder = 0;
        }

        private void StartWait(WalkerState walker)
        {
            walker.Activity = GuestActivity.Waiting;
            walker.QueueOrder = nextQueueOrder;
            nextQueueOrder++;
        }

        private void StartRest(WalkerState walker)
        {
            walker.Activity = GuestActivity.Resting;
            walker.TargetId = StandGoalId;
            walker.ServiceEndsAt = clock + RestMinutes;
        }

        private ShowerChoice BestShower(WalkerState walker, GuestHousehold household)
        {
            ShowerChoice best = null;
            IReadOnlyList<Facility> placed = facilities.Facilities;
            for (int i = 0; i < placed.Count; i++)
            {
                Facility facility = placed[i];
                if (facility.Definition.Kind != FacilityKind.Sanitary || !facility.Operational)
                    continue;

                var door = new PathPoint(facility.XCentimeters, facility.ZCentimeters);
                Route route;
                try
                {
                    route = paths.FindRoute(Request(household, walker.Point, door));
                }
                catch (InvalidDataException exception)
                {
                    if (exception.Message == "Route is unreachable.")
                        continue;
                    throw;
                }

                long score = ShowerUtility - route.LengthCentimeters;
                if (best == null || score > best.Score
                    || (score == best.Score && string.CompareOrdinal(facility.Id, best.FacilityId) < 0))
                    best = new ShowerChoice(facility.Id, route, score);
            }

            if (best == null)
                throw new InvalidDataException("No open service is reachable.");
            return best;
        }

        private int Showering(string facilityId)
        {
            int count = 0;
            for (int i = 0; i < order.Count; i++)
            {
                WalkerState walker = order[i];
                if (walker.Activity == GuestActivity.Showering
                    && string.Equals(walker.TargetId, facilityId, StringComparison.Ordinal))
                    count++;
            }

            return count;
        }

        private bool Operational(string facilityId)
        {
            if (facilityId == null || string.Equals(facilityId, StandGoalId, StringComparison.Ordinal))
                return false;

            IReadOnlyList<Facility> placed = facilities.Facilities;
            for (int i = 0; i < placed.Count; i++)
            {
                if (string.Equals(placed[i].Id, facilityId, StringComparison.Ordinal))
                    return placed[i].Operational;
            }

            return false;
        }

        private bool CanAct(GuestHousehold household) =>
            household.OnSite && !household.CheckedOut && clock >= household.ArrivalMinute;

        private RouteRequest Request(GuestHousehold household, PathPoint from, PathPoint to)
        {
            bool access = household.NeedsAccess;
            int width = access ? PathNetwork.WheelchairWidthCentimeters : 80;
            return new RouteRequest(PathUse.Foot, access, false, width, from, to);
        }

        private static GuestWalker Snapshot(WalkerState walker) =>
            new GuestWalker(walker.Id, walker.X, walker.Z, walker.Activity, walker.TargetId, walker.Showered, walker.Rested);

        private static long Span(PathPoint from, PathPoint to)
        {
            long dx = to.XCentimeters - from.XCentimeters;
            long dz = to.ZCentimeters - from.ZCentimeters;
            if (dx < 0)
                dx = -dx;
            if (dz < 0)
                dz = -dz;
            if (dx == 0)
                return dz;
            if (dz == 0)
                return dx;

            ulong square = checked((ulong)dx * (ulong)dx + (ulong)dz * (ulong)dz);
            ulong low = 0;
            ulong high = 1UL << 32;
            while (low < high)
            {
                ulong mid = (low + high + 1) >> 1;
                if (mid <= square / mid)
                    low = mid;
                else
                    high = mid - 1;
            }

            ulong remainder = square - low * low;
            if (low < ulong.MaxValue && remainder * 2 >= low * 2 + 1)
                low++;
            return (long)low;
        }

        private sealed class ShowerChoice
        {
            public string FacilityId { get; }
            public Route Route { get; }
            public long Score { get; }

            public ShowerChoice(string facilityId, Route route, long score)
            {
                FacilityId = facilityId;
                Route = route;
                Score = score;
            }
        }

        private sealed class WalkerState
        {
            public string Id { get; }
            public PathPoint Stand { get; }
            public long X { get; set; }
            public long Z { get; set; }
            public GuestActivity Activity { get; set; }
            public string TargetId { get; set; }
            public bool ShowerGoal { get; set; }
            public bool Showered { get; set; }
            public bool Rested { get; set; }
            public bool Joined { get; set; }
            public int ServiceEndsAt { get; set; }
            public int QueueOrder { get; set; }
            public List<PathPoint> Route { get; set; }
            public PathPoint Point => new PathPoint(X, Z);

            public WalkerState(string id, PathPoint stand)
            {
                Id = id;
                Stand = stand;
                X = stand.XCentimeters;
                Z = stand.ZCentimeters;
                Activity = GuestActivity.Idle;
            }
        }
    }
}
