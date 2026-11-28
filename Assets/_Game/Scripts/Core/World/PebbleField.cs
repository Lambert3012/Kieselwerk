using System;
using System.Collections.Generic;

namespace KW.Core.World
{
    /// <summary>
    /// The gravel as a height field: every 1 x 1 m cell stores an exact pebble count.
    /// Height = ground + count / pebblesPerMeter. Cell (i, j) sits at world x = i - Half, z = j - Half.
    /// The total number of pebbles never changes except through Take/Add (exact bookkeeping).
    /// </summary>
    public sealed class PebbleField
    {
        public readonly int N;
        public readonly int Half;
        public readonly int PerMeter;
        readonly float[] _ground;
        readonly int[] _counts;
        readonly bool[] _dirtyFlag;
        readonly List<int> _dirty = new List<int>();
        long _total;
        int[] _region;        // cell -> region (sector) index, -1 = none
        long[] _regionCounts; // live pebble count per region

        /// <summary>Raised when a cell that held pebbles becomes empty (finds, diamond).</summary>
        public event Action<int> CellEmptied;

        public PebbleField(int n, int perMeter)
        {
            if (n < 3 || n % 2 == 0) throw new ArgumentException("n must be odd and >= 3");
            N = n;
            Half = n / 2;
            PerMeter = perMeter;
            _ground = new float[n * n];
            _counts = new int[n * n];
            _dirtyFlag = new bool[n * n];
        }

        public int CellCount => _counts.Length;
        public long Total => _total;
        public int Count(int q) => _counts[q];
        public float Ground(int q) => _ground[q];
        public void SetGround(int q, float h) { _ground[q] = h; MarkDirty(q); }
        public float CellHeight(int q) => _ground[q] + _counts[q] / (float)PerMeter;

        public int Index(int i, int j) => j * N + i;
        public bool InBounds(int i, int j) => i >= 0 && j >= 0 && i < N && j < N;
        public int CellX(int q) => q % N - Half;
        public int CellZ(int q) => q / N - Half;

        /// <summary>Index of the cell nearest to a world position, or -1 outside.</summary>
        public int CellAt(float x, float z)
        {
            int i = (int)Math.Round(x) + Half, j = (int)Math.Round(z) + Half;
            return InBounds(i, j) ? Index(i, j) : -1;
        }

        /// <summary>Bilinear height between cell centres (cell centres are the mesh vertices).</summary>
        public float SampleHeight(float x, float z)
        {
            float fx = x + Half, fz = z + Half;
            int i = (int)Math.Floor(fx), j = (int)Math.Floor(fz);
            if (i < 0) { i = 0; fx = 0; }
            if (j < 0) { j = 0; fz = 0; }
            if (i >= N - 1) { i = N - 2; fx = N - 1; }
            if (j >= N - 1) { j = N - 2; fz = N - 1; }
            float tx = fx - i, tz = fz - j;
            float a = CellHeight(Index(i, j)), b = CellHeight(Index(i + 1, j));
            float c = CellHeight(Index(i, j + 1)), d = CellHeight(Index(i + 1, j + 1));
            return a + (b - a) * tx + (c - a) * tz + (a - b - c + d) * tx * tz;
        }

        /// <summary>Removes up to n pebbles from a cell, returns how many were removed.</summary>
        public int Take(int q, int n)
        {
            int had = _counts[q];
            int got = Math.Min(had, Math.Max(0, n));
            if (got == 0) return 0;
            _counts[q] = had - got;
            _total -= got;
            if (_region != null && _region[q] >= 0) _regionCounts[_region[q]] -= got;
            MarkDirty(q);
            if (_counts[q] == 0) CellEmptied?.Invoke(q);
            return got;
        }

        public void Add(int q, int n)
        {
            if (n <= 0) return;
            _counts[q] += n;
            _total += n;
            if (_region != null && _region[q] >= 0) _regionCounts[_region[q]] += n;
            MarkDirty(q);
        }

        /// <summary>Moves pebbles between cells (slides). Total stays the same.</summary>
        public int Move(int from, int to, int n)
        {
            int got = Math.Min(_counts[from], Math.Max(0, n));
            if (got == 0) return 0;
            _counts[from] -= got;
            _counts[to] += got;
            if (_region != null)
            {
                if (_region[from] >= 0) _regionCounts[_region[from]] -= got;
                if (_region[to] >= 0) _regionCounts[_region[to]] += got;
            }
            MarkDirty(from);
            MarkDirty(to);
            if (_counts[from] == 0) CellEmptied?.Invoke(from);
            return got;
        }

        void MarkDirty(int q)
        {
            if (_dirtyFlag[q]) return;
            _dirtyFlag[q] = true;
            _dirty.Add(q);
        }

        /// <summary>Hands out the list of changed cells since the last call and clears it.</summary>
        public void DrainDirty(List<int> into)
        {
            into.AddRange(_dirty);
            foreach (var q in _dirty) _dirtyFlag[q] = false;
            _dirty.Clear();
        }

        public void ClearDirty()
        {
            foreach (var q in _dirty) _dirtyFlag[q] = false;
            _dirty.Clear();
        }

        // ---- regions (mountain sectors): live counts kept in step with every change ----
        /// <summary>Assigns every cell to a region (-1 = none) and counts the pebbles per region.</summary>
        public void SetRegions(int[] cellRegion, int regionCount)
        {
            if (cellRegion == null || cellRegion.Length != _counts.Length) throw new ArgumentException("region map size mismatch");
            _region = cellRegion;
            _regionCounts = new long[regionCount];
            RecountRegions();
        }

        public long RegionCount(int r) => _regionCounts[r];

        void RecountRegions()
        {
            if (_region == null) return;
            Array.Clear(_regionCounts, 0, _regionCounts.Length);
            for (int q = 0; q < _counts.Length; q++)
                if (_region[q] >= 0) _regionCounts[_region[q]] += _counts[q];
        }

        // ---- persistence helpers ----
        public int[] CopyCounts() => (int[])_counts.Clone();

        public void LoadCounts(int[] counts)
        {
            if (counts == null || counts.Length != _counts.Length) throw new ArgumentException("count array size mismatch");
            Array.Copy(counts, _counts, counts.Length);
            _total = 0;
            for (int q = 0; q < counts.Length; q++)
            {
                if (counts[q] < 0) throw new ArgumentException("negative pebble count");
                _total += counts[q];
                MarkDirty(q);
            }
            RecountRegions();
        }

        /// <summary>Sets a raw count during world generation (no events).</summary>
        internal void SetCountRaw(int q, int n)
        {
            _total += n - _counts[q];
            if (_region != null && _region[q] >= 0) _regionCounts[_region[q]] += n - _counts[q];
            _counts[q] = n;
            MarkDirty(q);
        }
    }
}
