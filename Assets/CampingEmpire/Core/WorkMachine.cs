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
        public bool CanBoard { get; }
        public bool Carried { get; }
        public bool InUse { get; }

        internal WorkMachine(MachineState machine, DetailBand detail)
        {
            Id = machine.Id;
            Kind = machine.Kind;
            Place = machine.Place;
            Home = machine.Home;
            Length = machine.Length;
            Fuel = machine.Fuel;
            Runtime = machine.Runtime;
            Holder = machine.Holder;
            Occupant = machine.Occupant;
            Detail = detail;
            CanBoard = machine.CanBoard;
            Carried = machine.Carried;
            InUse = machine.InUse;
        }
    }

    internal sealed class MachineState
    {
        public string Id { get; }
        public MachineKind Kind { get; }
        public int Home { get; }
        public int Length { get; }
        public int Place;
        public int Fuel = MachineYard.OpeningFuel;
        public int Runtime;
        public string Holder;
        public string Occupant;

        public bool CanBoard => Kind is MachineKind.Rider or MachineKind.Cart or MachineKind.Tractor or MachineKind.Van;
        public bool Carried => Kind is MachineKind.Trimmer or MachineKind.Washer;
        public bool InUse => CanBoard ? Occupant != null : Carried && Holder != null;

        public MachineState(string id, MachineKind kind, (int Home, int Length) bay)
        {
            Id = id;
            Kind = kind;
            Place = Home = bay.Home;
            Length = bay.Length;
        }
    }
}
