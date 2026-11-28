using System;
using System.Collections.Generic;

namespace KW.Core.World
{
    /// <summary>
    /// The mountain split into square fields ("K12"). Each field remembers how many pebbles it held when the
    /// world was generated; it counts as cleared once at most <see cref="DoneShare"/> of them are left
    /// (slides keep trickling pebbles in, so 0 % would never be reached).
    /// Many small fields give the player a "done!" moment every few minutes, long before the big percentage moves.
    /// </summary>
    public sealed class Sectors
    {
        public const int Size = 9;               // metres per field side (321 m world -> 36 x 36 grid, ~100 fields on the 5-million mountain)
        public const double DoneShare = 0.03;
        public const long MinPebbles = 300;      // smaller patches are not a field of their own (small fringe fields = quick first wins)

        readonly PebbleField _f;
        public readonly int Cols;
        public readonly int Count;               // fields that take part
        readonly int[] _gridToSector;            // grid cell -> sector index or -1
        readonly int[] _col, _row;
        readonly long[] _initial;
        readonly float[] _cx, _cz;
        readonly int _minCol, _minRow;           // names start at A1 in the mountain's south-west corner

        public Sectors(PebbleField field)
        {
            _f = field;
            Cols = (field.N + Size - 1) / Size;
            var gridInitial = new long[Cols * Cols];
            for (int q = 0; q < field.CellCount; q++) gridInitial[Grid(q)] += field.Count(q);

            _gridToSector = new int[Cols * Cols];
            var col = new List<int>(); var row = new List<int>(); var init = new List<long>();
            for (int g = 0; g < gridInitial.Length; g++)
            {
                if (gridInitial[g] < MinPebbles) { _gridToSector[g] = -1; continue; }
                _gridToSector[g] = init.Count;
                col.Add(g % Cols); row.Add(g / Cols); init.Add(gridInitial[g]);
            }
            Count = init.Count;
            _col = col.ToArray(); _row = row.ToArray(); _initial = init.ToArray();
            _minCol = Count > 0 ? int.MaxValue : 0; _minRow = _minCol;
            for (int s = 0; s < Count; s++) { _minCol = Math.Min(_minCol, _col[s]); _minRow = Math.Min(_minRow, _row[s]); }
            _cx = new float[Count]; _cz = new float[Count];
            for (int s = 0; s < Count; s++)
            {
                _cx[s] = _col[s] * Size + (Size - 1) * 0.5f - field.Half;
                _cz[s] = _row[s] * Size + (Size - 1) * 0.5f - field.Half;
            }

            var cellRegion = new int[field.CellCount];
            for (int q = 0; q < cellRegion.Length; q++) cellRegion[q] = _gridToSector[Grid(q)];
            field.SetRegions(cellRegion, Count);
        }

        int Grid(int q) => (q / _f.N) / Size * Cols + (q % _f.N) / Size;

        /// <summary>Field at a world position, or -1.</summary>
        public int At(float x, float z)
        {
            int q = _f.CellAt(x, z);
            return q < 0 ? -1 : _gridToSector[Grid(q)];
        }

        /// <summary>Nearest field centre within maxDist metres, or -1.</summary>
        public int Nearest(float x, float z, float maxDist)
        {
            int best = -1;
            float bd = maxDist * maxDist;
            for (int s = 0; s < Count; s++)
            {
                float dx = _cx[s] - x, dz = _cz[s] - z, d = dx * dx + dz * dz;
                if (d < bd) { bd = d; best = s; }
            }
            return best;
        }

        public long Initial(int s) => _initial[s];
        public long Left(int s) => Math.Max(0, _f.RegionCount(s));

        /// <summary>Share removed, 0..1, where 1 means "cleared" (DoneShare left).</summary>
        public double Progress(int s) => Math.Min(1.0, (1.0 - Left(s) / (double)_initial[s]) / (1.0 - DoneShare));

        public bool IsClear(int s) => Left(s) <= _initial[s] * DoneShare;

        /// <summary>Name like "K12": column letter (west to east) + row number (south to north).</summary>
        public string Name(int s)
        {
            int c = _col[s] - _minCol;
            string letters = c < 26 ? ((char)('A' + c)).ToString() : ((char)('A' + c / 26 - 1)).ToString() + (char)('A' + c % 26);
            return letters + (_row[s] - _minRow + 1);
        }

        public float CenterX(int s) => _cx[s];
        public float CenterZ(int s) => _cz[s];
    }
}
