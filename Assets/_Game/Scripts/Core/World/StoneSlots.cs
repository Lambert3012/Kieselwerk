using System;
using System.Collections.Generic;

namespace KW.Core.World
{
    /// <summary>
    /// Which single stones of a cell still lie where (user, 02.12.: "loose stones, picked up one by one, not a mass
    /// that slowly sinks"). A cell's stones are numbered bottom to top (slot 0, 1, ...); <see cref="PerLayer"/> slots
    /// make one layer. The pebble count in <see cref="PebbleField"/> stays the only truth for money and bookkeeping;
    /// this only remembers the gaps the hand left, so the exact stone you picked disappears and every other stone
    /// keeps its place. Cells nobody picked from cost nothing (no entry: slots 0..count-1 are all there).
    /// Machines, slides and loaders change counts on their own; <see cref="Sync"/> then takes stones off the top or
    /// lays new ones on top.
    /// </summary>
    public sealed class StoneSlots
    {
        readonly PebbleField _f;
        public readonly int PerLayer;

        sealed class Stack
        {
            public int Top;                                  // slots 0..Top-1 are in use (stones or gaps)
            public readonly List<int> Holes = new List<int>(); // picked slots below Top, ascending
        }

        readonly Dictionary<int, Stack> _cells = new Dictionary<int, Stack>();

        readonly double[] _sortChance;   // rare sorts (economy.json "sorts"), decided in config order
        /// <summary>True if the rare stone of this place was taken already (it then reads as ordinary gravel).</summary>
        public Func<int, int, bool> Spent;

        public static long Key(int q, int slot) => ((long)q << 32) | (uint)slot;

        public StoneSlots(PebbleField field, int perLayer, double[] sortChances = null)
        {
            if (perLayer < 1) throw new ArgumentException("perLayer must be >= 1");
            _f = field ?? throw new ArgumentNullException(nameof(field));
            PerLayer = perLayer;
            _sortChance = sortChances ?? new double[0];
        }

        /// <summary>
        /// The rare sort of exactly this stone (index into economy.json "sorts"), -1 for ordinary gravel.
        /// Fixed per cell and slot, so the agate you see lying in the heap is the agate you pick up.
        /// Same odds as the old roll at pickup (each sort's chance of one stone).
        /// </summary>
        public int SortAt(int q, int slot)
        {
            if (_sortChance.Length == 0) return -1;
            if (Spent != null && Spent(q, slot)) return -1;
            double u = Unit(q, slot);
            double acc = 0;
            for (int i = 0; i < _sortChance.Length; i++)
            {
                acc += _sortChance[i];
                if (u < acc) return i;
            }
            return -1;
        }

        static double Unit(int q, int slot)
        {
            unchecked
            {
                ulong h = (ulong)(uint)q * 0x9E3779B97F4A7C15UL ^ (ulong)(uint)slot * 0xC2B2AE3D27D4EB4FUL;
                h ^= h >> 31; h *= 0xBF58476D1CE4E5B9UL; h ^= h >> 27; h *= 0x94D049BB133111EBUL; h ^= h >> 31;
                return (h >> 11) * (1.0 / (1UL << 53));
            }
        }

        /// <summary>Stones per layer for a field: one layer is a stone thick (~0.2 m at 64 stones per metre).</summary>
        public static int LayerFor(int perMeter, float stoneMetres = 0.2f) => Math.Max(1, (int)Math.Round(perMeter * stoneMetres));

        /// <summary>Highest slot in use + 1 (stones and gaps).</summary>
        public int Top(int q) => _cells.TryGetValue(q, out var s) ? s.Top : _f.Count(q);

        /// <summary>Layer of the topmost stone (0 = bottom layer), -1 if the cell is empty.</summary>
        public int TopLayer(int q)
        {
            int t = Top(q);
            return t <= 0 ? -1 : (t - 1) / PerLayer;
        }

        public int HoleCount(int q) => _cells.TryGetValue(q, out var s) ? s.Holes.Count : 0;

        /// <summary>Cells that currently remember gaps.</summary>
        public int TrackedCells => _cells.Count;

        public bool IsPresent(int q, int slot)
        {
            if (slot < 0) return false;
            if (!_cells.TryGetValue(q, out var s)) return slot < _f.Count(q);
            return slot < s.Top && s.Holes.BinarySearch(slot) < 0;
        }

        /// <summary>
        /// Brings the slots in line with the field's count after machines, slides or loaders changed it:
        /// fewer stones are taken off the top, more are laid on top. Cheap for cells without gaps.
        /// </summary>
        public void Sync(int q)
        {
            if (!_cells.TryGetValue(q, out var s)) return;
            int count = _f.Count(q);
            int present = s.Top - s.Holes.Count;
            while (present > count && s.Top > 0)
            {
                int top = s.Top - 1;
                int hi = s.Holes.Count - 1;
                if (hi >= 0 && s.Holes[hi] == top) s.Holes.RemoveAt(hi);   // a gap on top: just drop it
                else present--;                                             // a stone on top leaves
                s.Top--;
            }
            if (present < count) s.Top += count - present;                 // new stones land on top
            Trim(q, s);
        }

        /// <summary>
        /// Takes exactly this stone out of the cell (the field count drops by one). False if the slot holds no
        /// stone. Nothing else moves; a gap below the top stays a gap until the stones above it are gone.
        /// </summary>
        public bool Pick(int q, int slot)
        {
            Sync(q);
            if (!IsPresent(q, slot)) return false;
            if (!_cells.TryGetValue(q, out var s))
            {
                s = new Stack { Top = _f.Count(q) };
                _cells[q] = s;
            }
            if (_f.Take(q, 1) != 1) return false;
            if (slot == s.Top - 1) s.Top--;
            else s.Holes.Insert(~s.Holes.BinarySearch(slot), slot);
            Trim(q, s);
            return true;
        }

        void Trim(int q, Stack s)
        {
            // gaps that reached the top are no gaps any more
            while (s.Holes.Count > 0 && s.Holes[s.Holes.Count - 1] == s.Top - 1)
            {
                s.Holes.RemoveAt(s.Holes.Count - 1);
                s.Top--;
            }
            if (s.Holes.Count == 0) _cells.Remove(q);
        }

        /// <summary>Slots with a stone in the top <paramref name="layers"/> layers of the cell, bottom to top.</summary>
        public void Visible(int q, int layers, List<int> into)
        {
            into.Clear();
            int top = Top(q);
            if (top <= 0) return;
            int from = Math.Max(0, ((top - 1) / PerLayer - (layers - 1)) * PerLayer);
            _cells.TryGetValue(q, out var s);
            for (int slot = from; slot < top; slot++)
                if (s == null || s.Holes.BinarySearch(slot) < 0) into.Add(slot);
        }

        /// <summary>Forget all gaps (new game, loaded save): every cell is a full stack again.</summary>
        public void Clear() => _cells.Clear();
    }
}
