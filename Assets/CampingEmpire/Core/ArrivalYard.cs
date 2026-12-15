using System;
using System.Collections.Generic;
using System.IO;

namespace CampingEmpire.Core
{
    public enum ArrivalVehicle
    {
        Tent = 1,
        Caravan = 2,
        Motorhome = 3
    }

    public enum ArrivalPhase
    {
        Expected = 1,
        Waiting = 2,
        Driving = 3,
        Parked = 4,
        Departing = 5,
        Left = 6,
        NoShow = 7
    }

    public sealed class ArrivalPitch
    {
        public string Id { get; }
        public PathPoint Point { get; }
        public int MaxWidthCentimeters { get; }
        public int MaxLengthCentimeters { get; }

        public ArrivalPitch(string id, PathPoint point, int maxWidthCentimeters, int maxLengthCentimeters)
        {
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            if (!ModIdentity.IsValidId(id))
                throw new InvalidDataException("Pitch ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (maxWidthCentimeters <= 0 || maxLengthCentimeters <= 0)
                throw new InvalidDataException("Pitch vehicle limits must be positive.");

            Id = id;
            Point = point;
            MaxWidthCentimeters = maxWidthCentimeters;
            MaxLengthCentimeters = maxLengthCentimeters;
        }
    }

    public sealed class ArrivalVehicleState
    {
        public string HouseholdId { get; }
        public ArrivalVehicle Vehicle { get; }
        public ArrivalPhase Phase { get; }
        public string PitchId { get; }
        public long XCentimeters { get; }
        public long ZCentimeters { get; }
        public bool OnDrive { get; }
        public long FromCentimeters { get; }
        public long UntilCentimeters { get; }
        public bool Late { get; }

        internal ArrivalVehicleState(string householdId, ArrivalVehicle vehicle, ArrivalPhase phase, string pitchId,
            long xCentimeters, long zCentimeters, bool onDrive, long fromCentimeters, long untilCentimeters, bool late)
        {
            HouseholdId = householdId;
            Vehicle = vehicle;
            Phase = phase;
            PitchId = pitchId;
            XCentimeters = xCentimeters;
            ZCentimeters = zCentimeters;
            OnDrive = onDrive;
            FromCentimeters = fromCentimeters;
            UntilCentimeters = untilCentimeters;
            Late = late;
        }
    }

    /// <summary>
    /// One vehicle at a time through the drive mouth. A pitch that is too small and a drive that is too narrow
    /// refuse the vehicle. The purse and the ledger are not touched.
    /// </summary>
    public sealed class ArrivalYard
    {
        public const int DriveCentimetersPerMinute = 500;
        public const int NarrowDriveCentimeters = 250;

        private readonly PathNetwork paths;
        private readonly GuestBook book;
        private readonly ArrivalPitch[] pitches;
        private readonly List<Trip> order = new List<Trip>();
        private readonly Dictionary<string, Trip> byHousehold = new Dictionary<string, Trip>(StringComparer.Ordinal);
        private int clock;

        private ArrivalYard(PathNetwork paths, GuestBook book, ArrivalPitch[] pitches)
        {
            this.paths = paths;
            this.book = book;
            this.pitches = pitches;
        }

        public static int WidthCentimeters(ArrivalVehicle vehicle)
        {
            if (vehicle == ArrivalVehicle.Tent)
                return 180;
            if (vehicle == ArrivalVehicle.Caravan)
                return 250;
            if (vehicle == ArrivalVehicle.Motorhome)
                return 300;
            throw new InvalidDataException("Unknown vehicle.");
        }

        public static int LengthCentimeters(ArrivalVehicle vehicle)
        {
            if (vehicle == ArrivalVehicle.Tent)
                return 400;
            if (vehicle == ArrivalVehicle.Caravan)
                return 500;
            if (vehicle == ArrivalVehicle.Motorhome)
                return 800;
            throw new InvalidDataException("Unknown vehicle.");
        }

        public static ArrivalYard Open(PathNetwork paths, GuestBook book, IReadOnlyList<ArrivalPitch> pitches)
        {
            if (paths == null)
                throw new ArgumentNullException(nameof(paths));
            if (book == null)
                throw new ArgumentNullException(nameof(book));
            if (pitches == null)
                throw new ArgumentNullException(nameof(pitches));
            if (pitches.Count == 0)
                throw new InvalidDataException("Arrival yard needs a pitch.");

            var copy = new ArrivalPitch[pitches.Count];
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < copy.Length; i++)
            {
                ArrivalPitch pitch = pitches[i];
                if (pitch == null)
                    throw new ArgumentNullException(nameof(pitches));
                if (!ids.Add(pitch.Id))
                    throw new InvalidDataException("Pitch id is already used.");
                try
                {
                    paths.FindRoute(new RouteRequest(PathUse.Vehicle, false, false, NarrowDriveCentimeters,
                        PathNetwork.Gate, pitch.Point));
                }
                catch (InvalidDataException exception)
                {
                    if (exception.Message == "Route is unreachable.")
                        throw new InvalidDataException("Pitch is not on a drive.");
                    throw;
                }

                copy[i] = pitch;
            }

            return new ArrivalYard(paths, book, copy);
        }

        public int Clock => clock;

        public ArrivalVehicleState Book(string householdId, ArrivalVehicle vehicle, string pitchId)
        {
            GuestHousehold household = book.Require(householdId);
            if (!Enum.IsDefined(typeof(ArrivalVehicle), vehicle))
                throw new InvalidDataException("Unknown vehicle.");
            if (byHousehold.ContainsKey(household.Id))
                throw new InvalidDataException("Guest is already booked.");

            ArrivalPitch pitch = FindPitch(pitchId);
            int width = WidthCentimeters(vehicle);
            int length = LengthCentimeters(vehicle);
            if (width > pitch.MaxWidthCentimeters || length > pitch.MaxLengthCentimeters)
                throw new InvalidDataException("Pitch rejects this vehicle.");
            for (int i = 0; i < order.Count; i++)
            {
                Trip held = order[i];
                if (held.PitchId == pitch.Id && held.Phase != ArrivalPhase.Left && held.Phase != ArrivalPhase.NoShow)
                    throw new InvalidDataException("Pitch is already assigned.");
            }

            Route route = FitRoute(pitch.Point, width);
            var trip = new Trip(household.Id, vehicle, pitch.Id, route, household.ArrivalMinute, household.DepartureMinute);
            order.Add(trip);
            byHousehold.Add(household.Id, trip);
            return Snapshot(trip);
        }

        public ArrivalVehicleState Approach(string householdId, int minute)
        {
            Trip trip = Require(householdId);
            if (trip.Phase == ArrivalPhase.NoShow)
                throw new InvalidDataException("Guest did not arrive.");
            if (trip.Phase == ArrivalPhase.Left)
                throw new InvalidDataException("Guest has already left.");
            if (trip.Phase != ArrivalPhase.Expected)
                throw new InvalidDataException("Guest is already on the drive.");
            if (minute != clock)
                throw new InvalidDataException("Arrival minute does not match the yard.");
            if (minute < trip.ArrivalMinute)
                throw new InvalidDataException("Guest has not arrived.");
            if (minute >= trip.DepartureMinute)
            {
                trip.Phase = ArrivalPhase.NoShow;
                throw new InvalidDataException("Guest has departed.");
            }

            trip.Late = minute > trip.ArrivalMinute;
            trip.Phase = ArrivalPhase.Waiting;
            return Snapshot(trip);
        }

        public ArrivalVehicleState Depart(string householdId, int minute)
        {
            Trip trip = Require(householdId);
            if (trip.Phase == ArrivalPhase.Left)
                throw new InvalidDataException("Guest has already left.");
            if (minute != clock)
                throw new InvalidDataException("Arrival minute does not match the yard.");
            if (trip.Phase != ArrivalPhase.Parked)
                throw new InvalidDataException("Guest is not parked.");

            trip.Phase = ArrivalPhase.Departing;
            trip.OnDrive = false;
            trip.From = 0;
            trip.Until = 0;
            return Snapshot(trip);
        }

        public ArrivalVehicleState Vehicle(string householdId) => Snapshot(Require(householdId));

        public IReadOnlyList<ArrivalVehicleState> Visible()
        {
            var list = new List<ArrivalVehicleState>();
            for (int i = 0; i < order.Count; i++)
            {
                Trip trip = order[i];
                if (trip.Phase == ArrivalPhase.Waiting || trip.Phase == ArrivalPhase.Driving
                    || trip.Phase == ArrivalPhase.Parked || trip.Phase == ArrivalPhase.Departing)
                    list.Add(Snapshot(trip));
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
                Trip trip = order[i];
                if (trip.Phase == ArrivalPhase.Expected && clock >= trip.DepartureMinute)
                    trip.Phase = ArrivalPhase.NoShow;
            }

            MoveInbound();
            MoveOutbound();
            EnterOutbound();
            EnterInbound();
        }

        private void MoveInbound()
        {
            var moving = new List<Trip>();
            for (int i = 0; i < order.Count; i++)
            {
                Trip trip = order[i];
                if (trip.Phase == ArrivalPhase.Driving && trip.OnDrive)
                    moving.Add(trip);
            }

            moving.Sort(CompareInbound);
            for (int i = 0; i < moving.Count; i++)
                AdvanceInbound(moving[i]);
        }

        private void MoveOutbound()
        {
            var moving = new List<Trip>();
            for (int i = 0; i < order.Count; i++)
            {
                Trip trip = order[i];
                if (trip.Phase == ArrivalPhase.Departing && trip.OnDrive)
                    moving.Add(trip);
            }

            moving.Sort(CompareOutbound);
            for (int i = 0; i < moving.Count; i++)
                AdvanceOutbound(moving[i]);
        }

        private void EnterOutbound()
        {
            for (int i = 0; i < order.Count; i++)
            {
                Trip trip = order[i];
                if (trip.Phase == ArrivalPhase.Departing && !trip.OnDrive)
                    PullOut(trip);
            }
        }

        private void EnterInbound()
        {
            for (int i = 0; i < order.Count; i++)
            {
                Trip trip = order[i];
                if (trip.Phase == ArrivalPhase.Waiting)
                    AdvanceInbound(trip);
            }
        }

        private void AdvanceInbound(Trip trip)
        {
            long nose = trip.OnDrive ? trip.Until + DriveCentimetersPerMinute : DriveCentimetersPerMinute;
            if (nose > trip.RouteLength)
                nose = trip.RouteLength;
            long tail = nose - LengthCentimeters(trip.Vehicle);
            if (tail < 0)
                tail = 0;
            if (Overlaps(tail, nose, trip))
                return;

            trip.OnDrive = true;
            trip.From = tail;
            trip.Until = nose;
            trip.Phase = ArrivalPhase.Driving;
            if (nose != trip.RouteLength)
                return;

            trip.OnDrive = false;
            trip.From = 0;
            trip.Until = 0;
            trip.Phase = ArrivalPhase.Parked;
        }

        private void PullOut(Trip trip)
        {
            long leading = trip.RouteLength - DriveCentimetersPerMinute;
            if (leading < 0)
                leading = 0;
            long trailing = leading + LengthCentimeters(trip.Vehicle);
            if (trailing > trip.RouteLength)
                trailing = trip.RouteLength;
            if (trailing <= leading)
            {
                trip.Phase = ArrivalPhase.Left;
                return;
            }

            if (Overlaps(leading, trailing, trip))
                return;

            trip.OnDrive = true;
            trip.From = leading;
            trip.Until = trailing;
        }

        private void AdvanceOutbound(Trip trip)
        {
            long leading = trip.From - DriveCentimetersPerMinute;
            long trailing = leading + LengthCentimeters(trip.Vehicle);
            if (trailing <= 0)
            {
                trip.OnDrive = false;
                trip.From = 0;
                trip.Until = 0;
                trip.Phase = ArrivalPhase.Left;
                return;
            }

            if (leading < 0)
                leading = 0;
            if (Overlaps(leading, trailing, trip))
                return;

            trip.From = leading;
            trip.Until = trailing;
        }

        private bool Overlaps(long from, long until, Trip self)
        {
            for (int i = 0; i < order.Count; i++)
            {
                Trip other = order[i];
                if (other == self || !other.OnDrive)
                    continue;
                if (from < other.Until && other.From < until)
                    return true;
            }

            return false;
        }

        private Route FitRoute(PathPoint point, int width)
        {
            try
            {
                return paths.FindRoute(new RouteRequest(PathUse.Vehicle, false, false, width, PathNetwork.Gate, point));
            }
            catch (InvalidDataException exception)
            {
                if (exception.Message != "Route is unreachable.")
                    throw;
            }

            try
            {
                paths.FindRoute(new RouteRequest(PathUse.Vehicle, false, false, NarrowDriveCentimeters, PathNetwork.Gate, point));
            }
            catch (InvalidDataException exception)
            {
                if (exception.Message == "Route is unreachable.")
                    throw new InvalidDataException("Route is unreachable.");
                throw;
            }

            throw new InvalidDataException("Vehicle does not fit the drive.");
        }

        private ArrivalPitch FindPitch(string pitchId)
        {
            if (pitchId == null)
                throw new ArgumentNullException(nameof(pitchId));
            for (int i = 0; i < pitches.Length; i++)
            {
                if (string.Equals(pitches[i].Id, pitchId, StringComparison.Ordinal))
                    return pitches[i];
            }

            throw new InvalidDataException("Unknown pitch.");
        }

        private Trip Require(string householdId)
        {
            if (!byHousehold.TryGetValue(householdId, out Trip trip))
            {
                book.Require(householdId);
                throw new InvalidDataException("Guest has no arrival.");
            }

            return trip;
        }

        private ArrivalVehicleState Snapshot(Trip trip)
        {
            long distance = trip.Phase == ArrivalPhase.Departing && trip.OnDrive ? trip.From : trip.Until;
            if (!trip.OnDrive && (trip.Phase == ArrivalPhase.Parked || trip.Phase == ArrivalPhase.Departing))
                distance = trip.RouteLength;
            if (!trip.OnDrive && trip.Phase != ArrivalPhase.Parked && trip.Phase != ArrivalPhase.Departing)
                distance = 0;

            PathPoint point = At(trip.Points, distance);
            return new ArrivalVehicleState(trip.HouseholdId, trip.Vehicle, trip.Phase, trip.PitchId,
                point.XCentimeters, point.ZCentimeters, trip.OnDrive, trip.From, trip.Until, trip.Late);
        }

        private static int CompareInbound(Trip left, Trip right)
        {
            int byNose = right.Until.CompareTo(left.Until);
            return byNose != 0 ? byNose : string.CompareOrdinal(left.HouseholdId, right.HouseholdId);
        }

        private static int CompareOutbound(Trip left, Trip right)
        {
            int byNose = left.From.CompareTo(right.From);
            return byNose != 0 ? byNose : string.CompareOrdinal(left.HouseholdId, right.HouseholdId);
        }

        private static PathPoint At(IReadOnlyList<PathPoint> points, long distance)
        {
            if (distance <= 0)
                return points[0];

            long left = distance;
            for (int i = 1; i < points.Count; i++)
            {
                long dx = points[i].XCentimeters - points[i - 1].XCentimeters;
                long dz = points[i].ZCentimeters - points[i - 1].ZCentimeters;
                long span = Hypot(dx, dz);
                if (left < span)
                {
                    return new PathPoint(
                        points[i - 1].XCentimeters + Scale(dx, left, span),
                        points[i - 1].ZCentimeters + Scale(dz, left, span));
                }

                left -= span;
                if (left == 0)
                    return points[i];
            }

            return points[points.Count - 1];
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

        private sealed class Trip
        {
            public string HouseholdId { get; }
            public ArrivalVehicle Vehicle { get; }
            public string PitchId { get; }
            public PathPoint[] Points { get; }
            public long RouteLength { get; }
            public int ArrivalMinute { get; }
            public int DepartureMinute { get; }
            public ArrivalPhase Phase;
            public bool Late;
            public bool OnDrive;
            public long From;
            public long Until;

            public Trip(string householdId, ArrivalVehicle vehicle, string pitchId, Route route, int arrivalMinute,
                int departureMinute)
            {
                HouseholdId = householdId;
                Vehicle = vehicle;
                PitchId = pitchId;
                var points = new PathPoint[route.Points.Count];
                for (int i = 0; i < points.Length; i++)
                    points[i] = route.Points[i];
                Points = points;
                RouteLength = route.LengthCentimeters;
                ArrivalMinute = arrivalMinute;
                DepartureMinute = departureMinute;
                Phase = ArrivalPhase.Expected;
            }
        }
    }
}
