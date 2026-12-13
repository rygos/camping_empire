using System;

namespace CampingEmpire.RenderSpike.Benchmark
{
    // Original, tileable RGB modulation for reference materials. No external art.
    public static class SurfacePattern
    {
        public const int Size = 128;
        public const string Revision = "procedural-surface-v1";
        public const string NormalRevision = "procedural-normal-v1";
        public enum Kind { Grass, Gravel, Road }

        public static byte Sample(Kind kind, int x, int y)
        {
            x = Wrap(x, Size);
            y = Wrap(y, Size);
            double fine = Hash01(x, y, 417);
            double medium = Noise(x, y, 16, 1103);
            double coarse = Noise(x, y, 4, 701);
            double value;
            switch (kind)
            {
                case Kind.Grass:
                    value = .58 + .17 * fine + .17 * medium + .08 * coarse;
                    break;
                case Kind.Gravel:
                    value = .48 + .31 * Pebble(x, y) + .13 * fine + .08 * coarse;
                    break;
                case Kind.Road:
                    value = .76 + .14 * fine + .07 * medium + .03 * coarse;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind));
            }
            return (byte)Math.Round(value * 255, MidpointRounding.AwayFromZero);
        }

        // Periodic central differences of a deterministic height proxy, encoded
        // as a tangent-space RGB normal for Unity's normal-map importer.
        public static (byte R, byte G, byte B) NormalSample(Kind kind, int x, int y)
        {
            x = Wrap(x, Size);
            y = Wrap(y, Size);
            double strength = kind == Kind.Grass ? 1.4 : kind == Kind.Gravel ? 2.4
                : kind == Kind.Road ? .65 : throw new ArgumentOutOfRangeException(nameof(kind));
            double nx = strength * (Height(kind, x - 1, y) - Height(kind, x + 1, y));
            double ny = strength * (Height(kind, x, y - 1) - Height(kind, x, y + 1));
            double length = Math.Sqrt(nx * nx + ny * ny + 1);
            return (EncodeNormal(nx / length), EncodeNormal(ny / length), EncodeNormal(1 / length));
        }

        private static byte EncodeNormal(double value)
            => (byte)Math.Round((value * .5 + .5) * 255, MidpointRounding.AwayFromZero);

        private static double Height(Kind kind, int x, int y)
        {
            x = Wrap(x, Size);
            y = Wrap(y, Size);
            double fine = Hash01(x, y, 417);
            double medium = Noise(x, y, 16, 1103);
            double coarse = Noise(x, y, 4, 701);
            switch (kind)
            {
                case Kind.Grass: return .16 * fine + .60 * medium + .24 * coarse;
                case Kind.Gravel: return .70 * Pebble(x, y) + .20 * fine + .10 * coarse;
                case Kind.Road: return .70 * fine + .30 * medium;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        private static double Noise(int x, int y, int cells, int seed)
        {
            double fx = x * cells / (double)Size, fy = y * cells / (double)Size;
            int ix = (int)fx, iy = (int)fy;
            double tx = Smooth(fx - ix), ty = Smooth(fy - iy);
            double a = Lerp(Hash01(ix, iy, seed), Hash01(Wrap(ix + 1, cells), iy, seed), tx);
            double b = Lerp(Hash01(ix, Wrap(iy + 1, cells), seed), Hash01(Wrap(ix + 1, cells), Wrap(iy + 1, cells), seed), tx);
            return Lerp(a, b, ty);
        }

        private static double Pebble(int x, int y)
        {
            const int cells = 24;
            double px = x * cells / (double)Size, py = y * cells / (double)Size;
            int cx = (int)px, cy = (int)py;
            double first = double.MaxValue, second = double.MaxValue;
            double tone = 0;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int gx = cx + dx, gy = cy + dy;
                int wx = Wrap(gx, cells), wy = Wrap(gy, cells);
                double ox = gx + .15 + .7 * Hash01(wx, wy, 83) - px;
                double oy = gy + .15 + .7 * Hash01(wx, wy, 129) - py;
                double d = ox * ox + oy * oy;
                if (d < first)
                {
                    second = first;
                    first = d;
                    tone = Hash01(wx, wy, 239);
                }
                else if (d < second) second = d;
            }
            double seam = Math.Min(1, (second - first) * 5);
            return seam * (.5 + .5 * tone);
        }

        private static int Wrap(int v, int period) => ((v % period) + period) % period;
        private static double Smooth(double t) => t * t * (3 - 2 * t);
        private static double Lerp(double a, double b, double t) => a + (b - a) * t;

        private static double Hash01(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)seed * 2246822519u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return (h ^ (h >> 16)) / (double)uint.MaxValue;
            }
        }
    }
}
