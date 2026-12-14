using System;
using System.Collections.Generic;
using System.IO;

namespace CampingEmpire.Core
{
    public enum FacilityKind
    {
        Reception = 1,
        Sanitary = 2,
        PitchHookup = 3
    }

    public enum FacilityCondition
    {
        Clean = 1,
        Dirty = 2,
        Defect = 3
    }

    /// <summary>Graybox size of one facility. The definition is the only geometry.</summary>
    public sealed class FacilityDefinition
    {
        public string Id { get; }
        public FacilityKind Kind { get; }
        public int WidthCentimeters { get; }
        public int DepthCentimeters { get; }
        public int HeightCentimeters { get; }

        internal FacilityDefinition(string id, FacilityKind kind, int widthCentimeters, int depthCentimeters, int heightCentimeters)
        {
            Id = id;
            Kind = kind;
            WidthCentimeters = widthCentimeters;
            DepthCentimeters = depthCentimeters;
            HeightCentimeters = heightCentimeters;
        }
    }

    public sealed class Facility
    {
        public string Id { get; }
        public FacilityDefinition Definition { get; }
        public long XCentimeters { get; }
        public long ZCentimeters { get; }
        public FacilityCondition Condition { get; private set; }
        public ChunkAddress Address { get; }

        public bool Operational => Condition != FacilityCondition.Defect;

        public string WorldState => FacilityBoard.StateOf(Condition);

        internal Facility(string id, FacilityDefinition definition, long xCentimeters, long zCentimeters, ChunkAddress address)
        {
            Id = id;
            Definition = definition;
            XCentimeters = xCentimeters;
            ZCentimeters = zCentimeters;
            Address = address;
            Condition = FacilityCondition.Clean;
        }

        internal void SetCondition(FacilityCondition condition) => Condition = condition;
    }

    /// <summary>
    /// Reception, sanitary building and pitch hookups. Condition lives here. A chunk unload does not clear it.
    /// </summary>
    public sealed class FacilityBoard
    {
        public const int MaximumFacilities = 64;
        public const string ReceptionId = "base.reception";
        public const string SanitaryId = "base.sanitary";
        public const string PitchHookupId = "base.pitch-hookup";

        public static FacilityDefinition Reception { get; } = new FacilityDefinition(ReceptionId, FacilityKind.Reception, 800, 600, 300);
        public static FacilityDefinition Sanitary { get; } = new FacilityDefinition(SanitaryId, FacilityKind.Sanitary, 1_200, 800, 300);
        public static FacilityDefinition PitchHookup { get; } = new FacilityDefinition(PitchHookupId, FacilityKind.PitchHookup, 40, 40, 100);

        private static readonly FacilityDefinition[] Catalog = { Reception, Sanitary, PitchHookup };

        private readonly ChunkWorld world;
        private readonly List<Facility> facilities = new List<Facility>();
        private readonly HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);

        private FacilityBoard(ChunkWorld world) => this.world = world;

        public static FacilityBoard Open(ChunkWorld world)
        {
            if (world == null)
                throw new ArgumentNullException(nameof(world));
            return new FacilityBoard(world);
        }

        public ChunkWorld World => world;

        public IReadOnlyList<Facility> Facilities => facilities.ToArray();

        public static string StateOf(FacilityCondition condition)
        {
            switch (condition)
            {
                case FacilityCondition.Clean:
                    return "clean";
                case FacilityCondition.Dirty:
                    return "dirty";
                case FacilityCondition.Defect:
                    return "defect";
                default:
                    throw new InvalidDataException("Unknown facility condition.");
            }
        }

        public Facility Place(string id, string definitionId, long xCentimeters, long zCentimeters)
        {
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            if (definitionId == null)
                throw new ArgumentNullException(nameof(definitionId));
            if (!ModIdentity.IsValidId(id))
                throw new InvalidDataException("Facility ids must use lowercase letters, digits, '.', '_' or '-'.");
            FacilityDefinition definition = Find(definitionId);
            if (facilities.Count == MaximumFacilities)
                throw new InvalidDataException("Facility limit reached.");
            if (ids.Contains(id) || world.TryGet(id, out _))
                throw new InvalidDataException("Facility id is already used.");

            long maxX = xCentimeters + definition.WidthCentimeters;
            long maxZ = zCentimeters + definition.DepthCentimeters;
            if (xCentimeters < ChunkWorld.MeadowMinCentimeters || zCentimeters < ChunkWorld.MeadowMinCentimeters
                || maxX > ChunkWorld.MeadowMaxCentimeters || maxZ > ChunkWorld.MeadowMaxCentimeters)
                throw new InvalidDataException("Facility is outside the meadow.");
            if (Overlaps(xCentimeters, maxX, zCentimeters, maxZ))
                throw new InvalidDataException("Facility overlaps another facility.");

            ChunkAddress address = world.AddressOf(xCentimeters, zCentimeters);
            world.Place(id, xCentimeters, 0, zCentimeters, StateOf(FacilityCondition.Clean));
            var facility = new Facility(id, definition, xCentimeters, zCentimeters, address);
            facilities.Add(facility);
            ids.Add(id);
            return facility;
        }

        public Facility Soil(string id)
        {
            Facility facility = Require(id);
            if (facility.Condition == FacilityCondition.Defect)
                throw new InvalidDataException("A defective facility is not soiled.");
            if (facility.Condition == FacilityCondition.Dirty)
                throw new InvalidDataException("Facility is already dirty.");
            return Apply(facility, FacilityCondition.Dirty);
        }

        public Facility Break(string id)
        {
            Facility facility = Require(id);
            if (facility.Condition == FacilityCondition.Defect)
                throw new InvalidDataException("Facility is already defective.");
            return Apply(facility, FacilityCondition.Defect);
        }

        public Facility Care(string id)
        {
            Facility facility = Require(id);
            if (facility.Condition == FacilityCondition.Clean)
                throw new InvalidDataException("Facility is already cared for.");
            return Apply(facility, FacilityCondition.Clean);
        }

        private Facility Apply(Facility facility, FacilityCondition condition)
        {
            facility.SetCondition(condition);
            world.SetState(facility.Id, StateOf(condition));
            return facility;
        }

        private Facility Require(string id)
        {
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            for (int i = 0; i < facilities.Count; i++)
            {
                if (string.Equals(facilities[i].Id, id, StringComparison.Ordinal))
                    return facilities[i];
            }

            throw new InvalidDataException("Unknown facility id.");
        }

        private static FacilityDefinition Find(string definitionId)
        {
            for (int i = 0; i < Catalog.Length; i++)
            {
                if (string.Equals(Catalog[i].Id, definitionId, StringComparison.Ordinal))
                    return Catalog[i];
            }

            throw new InvalidDataException("Unknown facility.");
        }

        private bool Overlaps(long minX, long maxX, long minZ, long maxZ)
        {
            for (int i = 0; i < facilities.Count; i++)
            {
                Facility other = facilities[i];
                long otherMaxX = other.XCentimeters + other.Definition.WidthCentimeters;
                long otherMaxZ = other.ZCentimeters + other.Definition.DepthCentimeters;
                bool separated = maxX <= other.XCentimeters || otherMaxX <= minX
                    || maxZ <= other.ZCentimeters || otherMaxZ <= minZ;
                if (!separated)
                    return true;
            }

            return false;
        }
    }
}
