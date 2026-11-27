using System;
using System.Collections.Generic;

namespace KW.Core.World
{
    public static class Digging
    {
        [ThreadStatic] static List<(float d, int q)> _cells;

        /// <summary>
        /// Takes up to <paramref name="want"/> pebbles from the cells within <paramref name="radius"/> of (x, z):
        /// proportionally from all cells first, the rest from the nearest cells. Wakes the slide simulation.
        /// Returns the number of pebbles taken (exact).
        /// </summary>
        public static int Dig(PebbleField f, SlideSimulation slide, float x, float z, float radius, int want)
        {
            if (want <= 0) return 0;
            var cells = _cells ??= new List<(float, int)>();
            cells.Clear();
            int r = (int)Math.Ceiling(radius);
            int cx = (int)Math.Round(x), cz = (int)Math.Round(z);
            long avail = 0;
            for (int zz = cz - r; zz <= cz + r; zz++)
                for (int xx = cx - r; xx <= cx + r; xx++)
                {
                    int i = xx + f.Half, j = zz + f.Half;
                    if (!f.InBounds(i, j)) continue;
                    float d = (float)Math.Sqrt((xx - x) * (xx - x) + (zz - z) * (zz - z));
                    if (d > radius + 0.5f) continue;
                    int q = f.Index(i, j);
                    if (f.Count(q) < 1) continue;
                    cells.Add((d, q));
                    avail += f.Count(q);
                }
            if (avail == 0) return 0;
            int need = (int)Math.Min(want, avail);
            int got = 0;
            if (need >= avail)
            {
                foreach (var (_, q) in cells) { got += f.Take(q, f.Count(q)); slide?.Wake(q); }
                return got;
            }
            cells.Sort((a, b) => a.d.CompareTo(b.d));
            double frac = need / (double)avail;
            foreach (var (_, q) in cells)
            {
                int a = (int)Math.Floor(f.Count(q) * frac);
                if (a > 0) { got += f.Take(q, a); slide?.Wake(q); }
            }
            foreach (var (_, q) in cells)
            {
                if (got >= need) break;
                int a = Math.Min(need - got, f.Count(q));
                if (a > 0) { got += f.Take(q, a); slide?.Wake(q); }
            }
            return got;
        }
    }
}
