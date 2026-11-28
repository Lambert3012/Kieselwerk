using System;
using System.Collections.Generic;

namespace KW.Core.World
{
    /// <summary>Settings for the generated works site. Defaults match the browser prototype v1.5.</summary>
    public sealed class WorldSettings
    {
        public int Size = 321;                 // cells per side (1 m each), odd
        public int PebblesPerMeter = 64;
        public float Repose = 0.72f;
        public int YardHalf = 20;              // yard is the square -20..20
        public long YardPebbles = 5000;
        public long MountainPebbles = 4995000;   // 5 Mio. Steine insgesamt (Nutzer 2026-11-28)
        public int Seed = 7;
        public Lobe[] Lobes =
        {
            // the 25-million massif scaled by 0.585 towards the yard edge: same shape and pebble size, ~32 m high
            new Lobe(0, 64.5f, 45.6f, 1f),
            new Lobe(-30.4f, 57.4f, 29.3f, 0.62f),
            new Lobe(29.3f, 71.5f, 28.1f, 0.7f),
        };
        /// <summary>Spots in the yard kept free (buildings): x, z, radius.</summary>
        public float[][] YardKeepFree =
        {
            new float[] { 14, -15, 5 },   // silo
            new float[] { -14, -15, 5 },  // container
            new float[] { -7, -11, 3 },   // sorting table
            new float[] { 0, -3, 4 },     // spawn
        };
    }

    public readonly struct Lobe
    {
        public readonly float X, Z, R, H;
        public Lobe(float x, float z, float r, float h) { X = x; Z = z; R = r; H = h; }
    }

    /// <summary>Builds the yard piles and the three-peak gravel massif with an exact pebble count.</summary>
    public static class WorldGenerator
    {
        public static PebbleField Generate(WorldSettings s, out SlideSimulation slide)
        {
            var f = new PebbleField(s.Size, s.PebblesPerMeter);
            int half = f.Half;
            // ground: gentle undulation, a few centimetres
            for (int q = 0; q < f.CellCount; q++)
            {
                int x = f.CellX(q), z = f.CellZ(q);
                f.SetGround(q, (Noise.Value(x / 5f, z / 5f, 9) - 0.5f) * 0.12f);
            }

            var yard = new List<(int q, double w)>();
            var mount = new List<(int q, double w)>();
            double yardW = 0, mountW = 0;
            for (int q = 0; q < f.CellCount; q++)
            {
                int x = f.CellX(q), z = f.CellZ(q);
                bool inYard = Math.Abs(x) <= s.YardHalf && Math.Abs(z) <= s.YardHalf;
                if (inYard)
                {
                    float edge = s.YardHalf - Math.Max(Math.Abs(x), Math.Abs(z));
                    if (edge < 1.5f || z < -7) continue;
                    bool free = false;
                    foreach (var k in s.YardKeepFree)
                        if (Hyp(x - k[0], z - k[1]) < k[2]) { free = true; break; }
                    if (free) continue;
                    double w = Math.Pow(Math.Max(0, Noise.Fbm(x, z, 13) - 0.5), 2)
                               + Math.Max(0, 1 - Hyp(x, z - 6) / 4) * 0.06;
                    if (w > 0) { yard.Add((q, w)); yardW += w; }
                }
                else
                {
                    if (Math.Max(Math.Abs(x), Math.Abs(z)) > half - 2) continue;
                    double w = 0;
                    foreach (var l in s.Lobes)
                    {
                        double d = Hyp(x - l.X, (z - l.Z) * 1.08) / l.R;
                        if (d < 1) w = Math.Max(w, l.H * Math.Pow(1 - d, 1.1));
                    }
                    if (w <= 0) continue;
                    w *= 0.8 + 0.4 * Noise.Fbm(x, z, 27);
                    mount.Add((q, w));
                    mountW += w;
                }
            }
            var rng = new Random(s.Seed);
            Distribute(f, yard, yardW, s.YardPebbles, rng);
            Distribute(f, mount, mountW, s.MountainPebbles, rng);
            slide = new SlideSimulation(f, s.Repose);
            slide.SettleAll();
            f.ClearDirty();
            return f;
        }

        static void Distribute(PebbleField f, List<(int q, double w)> cells, double sumW, long total, Random rng)
        {
            if (cells.Count == 0 || total <= 0) return;
            long left = total;
            foreach (var (q, w) in cells)
            {
                int a = (int)Math.Floor(total * w / sumW);
                f.SetCountRaw(q, f.Count(q) + a);
                left -= a;
            }
            while (left > 0)
            {
                var q = cells[rng.Next(cells.Count)].q;
                f.SetCountRaw(q, f.Count(q) + 1);
                left--;
            }
        }

        static double Hyp(double a, double b) => Math.Sqrt(a * a + b * b);
    }

    /// <summary>Deterministic value noise (same output in Unity and in the dotnet tests).</summary>
    public static class Noise
    {
        static float Hash(int i, int j, int s)
        {
            unchecked
            {
                uint h = (uint)(i * 374761393 + j * 668265263 + s * 2147483647);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        public static float Value(float x, float y, int s)
        {
            int i = (int)Math.Floor(x), j = (int)Math.Floor(y);
            float fx = x - i, fy = y - j;
            float u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy);
            float a = Hash(i, j, s), b = Hash(i + 1, j, s), c = Hash(i, j + 1, s), d = Hash(i + 1, j + 1, s);
            return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
        }

        public static float Fbm(float x, float z, int s) =>
            Value(x / 14f, z / 14f, s) * 0.55f + Value(x / 6f, z / 6f, s + 1) * 0.3f + Value(x / 2.5f, z / 2.5f, s + 2) * 0.15f;
    }
}
