using System;
using System.Collections.Generic;
using System.IO;

namespace CampingEmpire.Core
{
    public enum GroundCover
    {
        Road = 1,
        Meadow = 2,
        Forest = 3,
        Water = 4
    }

    /// <summary>Chunk column. X increases east and Z increases north, in the same frame as the player.</summary>
    public readonly struct ChunkAddress : IEquatable<ChunkAddress>
    {
        public int X { get; }
        public int Z { get; }

        public ChunkAddress(int x, int z)
        {
            if (x < 0 || z < 0 || x >= ChunkWorld.ChunkCount || z >= ChunkWorld.ChunkCount)
                throw new InvalidDataException("Coordinates are outside the map.");
            X = x;
            Z = z;
        }

        public bool Equals(ChunkAddress other) => X == other.X && Z == other.Z;

        public override bool Equals(object obj) => obj is ChunkAddress other && Equals(other);

        public override int GetHashCode() => (X * 397) ^ Z;
    }

    public readonly struct GroundSample
    {
        public string RegionId { get; }
        public GroundCover Cover { get; }

        public GroundSample(string regionId, GroundCover cover)
        {
            RegionId = regionId;
            Cover = cover;
        }

        public bool Walkable => Cover != GroundCover.Water;
    }

    public readonly struct WorldRecord
    {
        public string Id { get; }
        public long XCentimeters { get; }
        public long YCentimeters { get; }
        public long ZCentimeters { get; }
        public string State { get; }
        public ChunkAddress Address { get; }

        public WorldRecord(string id, long xCentimeters, long yCentimeters, long zCentimeters, string state, ChunkAddress address)
        {
            Id = id;
            XCentimeters = xCentimeters;
            YCentimeters = yCentimeters;
            ZCentimeters = zCentimeters;
            State = state;
            Address = address;
        }
    }

    /// <summary>
    /// Flat graybox, 2048 m on a side. Positions are centimeters. +X is east and +Z is north.
    /// Chunk residency is a view; entity records stay when a chunk unloads.
    /// </summary>
    public sealed class ChunkWorld
    {
        public const int ChunkCentimeters = 6_400;
        public const int ChunkCount = 32;
        public const long MapCentimeters = (long)ChunkCentimeters * ChunkCount;
        public const long StartXCentimeters = 80_000;
        public const long StartZCentimeters = 52_000;
        public const long MeadowMinCentimeters = 51_200;
        public const long MeadowMaxCentimeters = 115_200;
        public const long RoadMinXCentimeters = 76_800;
        public const long RoadMaxXCentimeters = 83_200;
        public const long RoadMaxZCentimeters = 51_200;
        public const long LakeMinCentimeters = 120_000;
        public const long LakeMaxCentimeters = 168_000;
        public const int TrunkHalfCentimeters = 40;
        public const int MaximumStateLength = 32;
        public const string RoadId = "base.access-road";
        public const string MeadowId = "base.meadow";
        public const string ForestId = "base.forest";
        public const string LakeId = "base.lake";
        public const string StartId = "marker.start";

        private readonly SolidBox[] solids;
        private readonly Dictionary<string, WorldRecord> records = new Dictionary<string, WorldRecord>(StringComparer.Ordinal);
        private readonly HashSet<long> loaded = new HashSet<long>();

        private ChunkWorld(SolidBox[] solids)
        {
            this.solids = solids;
            var start = AddressOf(StartXCentimeters, StartZCentimeters);
            records.Add(StartId, new WorldRecord(StartId, StartXCentimeters, 0, StartZCentimeters, "ready", start));
        }

        public static ChunkWorld CreateGraybox() => new ChunkWorld(BuildSolids());

        public static long OriginX(ChunkAddress address) => (long)address.X * ChunkCentimeters;

        public static long OriginZ(ChunkAddress address) => (long)address.Z * ChunkCentimeters;

        public IReadOnlyList<SolidBox> Solids() => solids;

        public ChunkAddress AddressOf(long xCentimeters, long zCentimeters)
        {
            RequireInside(xCentimeters, zCentimeters);
            return new ChunkAddress((int)(xCentimeters / ChunkCentimeters), (int)(zCentimeters / ChunkCentimeters));
        }

        public GroundSample Sample(long xCentimeters, long zCentimeters)
        {
            RequireInside(xCentimeters, zCentimeters);
            for (int i = 0; i < Regions.Length; i++)
            {
                Region region = Regions[i];
                if (xCentimeters >= region.MinX && xCentimeters < region.MaxX
                    && zCentimeters >= region.MinZ && zCentimeters < region.MaxZ)
                    return new GroundSample(region.Id, region.Cover);
            }

            return new GroundSample(ForestId, GroundCover.Forest);
        }

        public void Load(ChunkAddress address) => loaded.Add(Key(address));

        public void Unload(ChunkAddress address) => loaded.Remove(Key(address));

        public bool IsLoaded(ChunkAddress address) => loaded.Contains(Key(address));

        public void LoadAround(long xCentimeters, long zCentimeters, int radius)
        {
            if (radius < 0 || radius > 8)
                throw new InvalidDataException("Chunk radius exceeds the limit.");
            ChunkAddress center = AddressOf(xCentimeters, zCentimeters);
            for (int dz = -radius; dz <= radius; dz++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    int x = center.X + dx;
                    int z = center.Z + dz;
                    if (x < 0 || z < 0 || x >= ChunkCount || z >= ChunkCount)
                        continue;
                    Load(new ChunkAddress(x, z));
                }
            }
        }

        public IReadOnlyList<ChunkAddress> Loaded()
        {
            var found = new List<ChunkAddress>();
            for (int z = 0; z < ChunkCount; z++)
            {
                for (int x = 0; x < ChunkCount; x++)
                {
                    if (loaded.Contains(Key(x, z)))
                        found.Add(new ChunkAddress(x, z));
                }
            }

            return found.ToArray();
        }

        public WorldRecord Place(string id, long xCentimeters, long yCentimeters, long zCentimeters, string state)
        {
            id = RequireId(id);
            state = RequireState(state);
            if (records.ContainsKey(id))
                throw new InvalidDataException("World id is already used.");
            RequireHeight(yCentimeters);
            var record = new WorldRecord(id, xCentimeters, yCentimeters, zCentimeters, state, AddressOf(xCentimeters, zCentimeters));
            records.Add(id, record);
            return record;
        }

        public WorldRecord SetState(string id, string state)
        {
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            if (!records.TryGetValue(id, out WorldRecord record))
                throw new InvalidDataException("Unknown world id.");
            state = RequireState(state);
            record = new WorldRecord(record.Id, record.XCentimeters, record.YCentimeters, record.ZCentimeters, state, record.Address);
            records[id] = record;
            return record;
        }

        public bool TryGet(string id, out WorldRecord record)
        {
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            return records.TryGetValue(id, out record);
        }

        public IReadOnlyList<WorldRecord> Resident(ChunkAddress address)
        {
            if (!IsLoaded(address))
                return Array.Empty<WorldRecord>();

            var found = new List<WorldRecord>();
            foreach (WorldRecord record in records.Values)
            {
                if (record.Address.Equals(address))
                    found.Add(record);
            }

            found.Sort((left, right) => string.CompareOrdinal(left.Id, right.Id));
            return found.ToArray();
        }

        private static SolidBox[] BuildSolids()
        {
            var boxes = new List<SolidBox>
            {
                new SolidBox(LakeMinCentimeters, LakeMaxCentimeters - 1, LakeMinCentimeters, LakeMaxCentimeters - 1)
            };
            for (int z = 0; z < ChunkCount; z++)
            {
                for (int x = 0; x < ChunkCount; x++)
                {
                    long centerX = (long)x * ChunkCentimeters + ChunkCentimeters / 2;
                    long centerZ = (long)z * ChunkCentimeters + ChunkCentimeters / 2;
                    if (CoverAt(centerX, centerZ) != GroundCover.Forest)
                        continue;
                    boxes.Add(new SolidBox(
                        centerX - TrunkHalfCentimeters, centerX + TrunkHalfCentimeters - 1,
                        centerZ - TrunkHalfCentimeters, centerZ + TrunkHalfCentimeters - 1));
                }
            }

            return boxes.ToArray();
        }

        private static GroundCover CoverAt(long xCentimeters, long zCentimeters)
        {
            for (int i = 0; i < Regions.Length; i++)
            {
                Region region = Regions[i];
                if (xCentimeters >= region.MinX && xCentimeters < region.MaxX
                    && zCentimeters >= region.MinZ && zCentimeters < region.MaxZ)
                    return region.Cover;
            }

            return GroundCover.Forest;
        }

        private static void RequireInside(long xCentimeters, long zCentimeters)
        {
            if (xCentimeters < 0 || zCentimeters < 0 || xCentimeters >= MapCentimeters || zCentimeters >= MapCentimeters)
                throw new InvalidDataException("Coordinates are outside the map.");
        }

        private static void RequireHeight(long yCentimeters)
        {
            if (yCentimeters < 0 || yCentimeters > 5_000)
                throw new InvalidDataException("World height exceeds the limit.");
        }

        private static string RequireId(string id)
        {
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            if (!ModIdentity.IsValidId(id))
                throw new InvalidDataException("World ids must use lowercase letters, digits, '.', '_' or '-'.");
            return id;
        }

        private static string RequireState(string state)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));
            if (string.IsNullOrWhiteSpace(state))
                throw new InvalidDataException("World state is empty.");
            if (state.Length > MaximumStateLength)
                throw new InvalidDataException("World state exceeds the limit.");
            return state;
        }

        private static long Key(ChunkAddress address) => Key(address.X, address.Z);

        private static long Key(int x, int z) => ((long)x << 32) | (uint)z;

        private readonly struct Region
        {
            public string Id { get; }
            public GroundCover Cover { get; }
            public long MinX { get; }
            public long MaxX { get; }
            public long MinZ { get; }
            public long MaxZ { get; }

            public Region(string id, GroundCover cover, long minX, long maxX, long minZ, long maxZ)
            {
                Id = id;
                Cover = cover;
                MinX = minX;
                MaxX = maxX;
                MinZ = minZ;
                MaxZ = maxZ;
            }
        }

        // Water wins over the road, and the road wins over the meadow. Forest is the remainder.
        private static readonly Region[] Regions =
        {
            new Region(LakeId, GroundCover.Water, LakeMinCentimeters, LakeMaxCentimeters, LakeMinCentimeters, LakeMaxCentimeters),
            new Region(RoadId, GroundCover.Road, RoadMinXCentimeters, RoadMaxXCentimeters, 0, RoadMaxZCentimeters),
            new Region(MeadowId, GroundCover.Meadow, MeadowMinCentimeters, MeadowMaxCentimeters, MeadowMinCentimeters, MeadowMaxCentimeters)
        };
    }
}
