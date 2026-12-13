using System;

namespace CampingEmpire.RenderSpike.Benchmark
{
    // Pure, pipeline-independent layout. Coordinates are in metres relative
    // to the existing tree or hedge anchor, never world-space random state.
    public static class VegetationLayout
    {
        public const string Revision = "seeded-vegetation-v1";
        public const int TreeCount = 12;
        public const int HedgeCount = 8;
        public const int BranchesPerTree = 5;
        public const int LobesPerTree = 13;
        public const int LobesPerHedge = 16;

        public readonly struct Point
        {
            public readonly float X, Y, Z;
            public Point(float x, float y, float z) { X = x; Y = y; Z = z; }
        }

        public readonly struct Branch
        {
            public readonly Point Start, End;
            public readonly float Radius;
            public Branch(Point start, Point end, float radius)
            {
                Start = start; End = end; Radius = radius;
            }
        }

        public readonly struct Lobe
        {
            public readonly Point Center, Radii;
            public readonly int Palette;
            public Lobe(Point center, Point radii, int palette)
            {
                Center = center; Radii = radii; Palette = palette;
            }
        }

        public static Branch TreeBranch(int tree, int branch)
        {
            Check(tree, TreeCount);
            Check(branch, BranchesPerTree);
            float angle = (float)(2 * Math.PI * (branch + .25 * Unit(tree, branch, 0)) / BranchesPerTree
                + 2 * Math.PI * Unit(tree, 0, 1));
            float reach = .65f + .5f * Unit(tree, branch, 2);
            return new Branch(new Point(0, 2.35f + .85f * Unit(tree, branch, 3), 0),
                new Point(reach * (float)Math.Cos(angle), 3.9f + .7f * Unit(tree, branch, 4),
                    reach * (float)Math.Sin(angle)), .07f + .04f * Unit(tree, branch, 5));
        }

        public static Lobe TreeLobe(int tree, int lobe)
        {
            Check(tree, TreeCount);
            Check(lobe, LobesPerTree);
            if (lobe == 0)
                return new Lobe(new Point(0, 5.4f, 0), new Point(.85f, 1.05f, .85f), Palette(tree, lobe));
            float angle = (float)(2 * Math.PI * ((lobe - 1) % 6) / 6
                + .4 * Unit(tree, lobe, 6) + 2 * Math.PI * Unit(tree, 0, 1));
            float reach = .60f + .40f * Unit(tree, lobe, 7);
            float height = lobe <= 6 ? 3.8f : 4.8f;
            return new Lobe(new Point(reach * (float)Math.Cos(angle), height + .25f * Unit(tree, lobe, 8),
                    reach * (float)Math.Sin(angle)),
                new Point(.65f + .20f * Unit(tree, lobe, 9), .75f + .2f * Unit(tree, lobe, 10),
                    .65f + .20f * Unit(tree, lobe, 11)), Palette(tree, lobe));
        }

        // Local hedge origin is the centre of the original 0.7 x 1.3 x 8 m box.
        public static Lobe HedgeLobe(int hedge, int lobe)
        {
            Check(hedge, HedgeCount);
            Check(lobe, LobesPerHedge);
            int cell = lobe / 2;
            float z = -3.36f + .96f * cell + .06f * (Unit(hedge + TreeCount, lobe, 12) - .5f);
            float x = .12f * (Unit(hedge + TreeCount, lobe, 13) - .5f);
            float y = lobe % 2 == 0 ? -.23f : .23f;
            return new Lobe(new Point(x, y, z), new Point(.27f, .39f, .51f),
                Palette(hedge + TreeCount, lobe));
        }

        private static int Palette(int id, int index) => (int)(Unit(id, index, 14) * 3);
        private static void Check(int value, int count)
        {
            if (value < 0 || value >= count) throw new ArgumentOutOfRangeException(nameof(value));
        }

        private static float Unit(int id, int index, int channel)
        {
            unchecked
            {
                uint h = (uint)BenchmarkProtocol.Seed ^ ((uint)id * 0x9e3779b9u)
                    ^ ((uint)index * 0x85ebca6bu) ^ ((uint)channel * 0xc2b2ae35u);
                h ^= h >> 16;
                h *= 0x7feb352du;
                h ^= h >> 15;
                h *= 0x846ca68bu;
                h ^= h >> 16;
                return (h & 0x00ffffffu) / 16777216f;
            }
        }
    }
}
