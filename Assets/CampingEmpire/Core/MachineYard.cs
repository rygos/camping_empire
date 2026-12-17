using System;
using System.Collections.Generic;
using System.IO;

namespace CampingEmpire.Core
{
    /// <summary>
    /// Eight work machines share one yard. One actor holds one machine. Fuel burns only while that machine is in use.
    /// Overlap rejects the move. Return spends nothing. The yard does not post and does not draw a random number.
    /// </summary>
    public sealed partial class MachineYard
    {
        public const int OpeningFuel = 40;
        public const int BurnPerMinute = 1;
        public const int NearCentimeters = 2_000;
        public const int MidCentimeters = 8_000;
        public const int WorkBayCentimeters = 4_000;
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

        private readonly Dictionary<string, MachineState> machines = new Dictionary<string, MachineState>(StringComparer.Ordinal);
        private int clock;
        private int viewer;
        private bool paused;

        public bool Paused => paused;

        public int Clock => clock;

        public int Viewer => viewer;

        public static MachineYard Open()
        {
            var yard = new MachineYard();
            yard.Add(RiderId, MachineKind.Rider, (0, 200));
            yard.Add(TrimmerId, MachineKind.Trimmer, (300, 80));
            yard.Add(WasherId, MachineKind.Washer, (500, 90));
            yard.Add(CartId, MachineKind.Cart, (800, 250));
            yard.Add(TractorId, MachineKind.Tractor, (1_200, 400));
            yard.Add(VanId, MachineKind.Van, (1_800, 500));
            yard.Add(TrailerId, MachineKind.Trailer, (2_500, 350));
            yard.Add(PlowId, MachineKind.Plow, (3_000, 180));
            return yard;
        }

        public WorkMachine Board(string machineId, string actorId)
        {
            if (paused)
                throw new InvalidDataException("Yard is paused.");
            MachineState item = Require(machineId);
            RequireActor(actorId);
            if (!item.CanBoard)
                throw new InvalidDataException("Machine is not ridden.");
            if (string.Equals(item.Occupant, actorId, StringComparison.Ordinal))
                throw new InvalidDataException("Actor is already aboard.");
            MachineState held = HeldBy(actorId);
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
            MachineState item = Require(machineId);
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
            MachineState item = Require(machineId);
            RequireActor(actorId);
            MachineState held = HeldBy(actorId);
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
            MachineState item = Require(machineId);
            RequireActor(actorId);
            if (!string.Equals(item.Holder, actorId, StringComparison.Ordinal))
                throw new InvalidDataException("Actor does not hold the machine.");
            if (item.CanBoard && !string.Equals(item.Occupant, actorId, StringComparison.Ordinal))
                throw new InvalidDataException("Actor is not aboard.");
            if (item.CanBoard && item.Fuel < BurnPerMinute && place != item.Place)
                throw new InvalidDataException("Fuel is short.");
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
            MachineState item = Require(machineId);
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

        public void Run(string machineId, string actorId, int minutes)
        {
            MachineState item = Require(machineId);
            RequireActor(actorId);
            if (item.Holder != actorId)
                throw new InvalidDataException("Actor does not hold the machine.");
            if (!item.InUse)
                throw new InvalidDataException("Machine is idle.");
            Tick(minutes);
        }

        public void Tick(int minutes) => Advance(minutes, requireFullRun: true);

        // An empty tank stops only its machine. The rest of the world keeps ticking.
        public void AdvanceMinute() => Advance(1, requireFullRun: false);

        private void Advance(int minutes, bool requireFullRun)
        {
            if (minutes < 0)
                throw new InvalidDataException("Yard minutes cannot be negative.");
            if (paused)
                throw new InvalidDataException("Yard is paused.");
            if (minutes == 0)
                return;

            int burn = checked(minutes * BurnPerMinute);
            if (requireFullRun)
            {
                foreach (MachineState item in machines.Values)
                {
                    if (item.InUse && item.Fuel < burn)
                        throw new InvalidDataException("Fuel is short.");
                }
            }

            int nextClock = checked(clock + minutes);
            foreach (MachineState item in machines.Values)
            {
                if (!item.InUse || item.Fuel < burn)
                    continue;
                item.Fuel -= burn;
                item.Runtime = checked(item.Runtime + minutes);
            }

            clock = nextClock;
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

        private void Add(string id, MachineKind kind, (int Home, int Length) bay)
        {
            machines.Add(id, new MachineState(id, kind, bay));
        }

        private bool Hits(MachineState item, int place)
        {
            foreach (MachineState other in machines.Values)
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

        private MachineState HeldBy(string actorId)
        {
            foreach (MachineState item in machines.Values)
            {
                if (string.Equals(item.Holder, actorId, StringComparison.Ordinal))
                    return item;
            }

            return null;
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

        private MachineState Require(string machineId)
        {
            if (machineId == null)
                throw new ArgumentNullException(nameof(machineId));
            if (!machines.TryGetValue(machineId, out MachineState item))
                throw new InvalidDataException("Unknown machine.");
            return item;
        }

        private static bool KnownActor(string actorId) => actorId is PlayerId or KeeperId;

        private static void RequireActor(string actorId)
        {
            if (actorId == null)
                throw new ArgumentNullException(nameof(actorId));
            if (!KnownActor(actorId))
                throw new InvalidDataException("Unknown actor.");
        }

        private List<string> SortedKeys()
        {
            var ids = new List<string>(machines.Keys);
            ids.Sort(StringComparer.Ordinal);
            return ids;
        }

        private WorkMachine Copy(MachineState item) => new WorkMachine(item, Band(item.Place));
    }
}
