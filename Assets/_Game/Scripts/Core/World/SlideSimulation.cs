using System;
using System.Collections.Generic;

namespace KW.Core.World
{
    /// <summary>
    /// Angle-of-repose slide (cellular automaton): if a cell stands more than <see cref="Repose"/> metres
    /// above its lowest 4-neighbour, the excess slides down. Only cells on the active list are checked,
    /// so a settled mountain costs nothing.
    /// </summary>
    public sealed class SlideSimulation
    {
        public readonly PebbleField Field;
        public readonly float Repose;
        readonly Queue<int> _queue = new Queue<int>();
        readonly bool[] _queued;

        /// <summary>from cell, to cell, pebbles moved. Presentation turns this into rolling stones and sound.</summary>
        public event Action<int, int, int> Slid;

        public SlideSimulation(PebbleField field, float repose)
        {
            Field = field;
            Repose = repose;
            _queued = new bool[field.CellCount];
        }

        public int ActiveCount => _queue.Count;

        public void Wake(int q)
        {
            Enqueue(q);
            int n = Field.N, i = q % n, j = q / n;
            if (i > 0) Enqueue(q - 1);
            if (i < n - 1) Enqueue(q + 1);
            if (j > 0) Enqueue(q - n);
            if (j < n - 1) Enqueue(q + n);
        }

        void Enqueue(int q)
        {
            if (_queued[q]) return;
            _queued[q] = true;
            _queue.Enqueue(q);
        }

        /// <summary>Processes up to <paramref name="budget"/> active cells. Returns pebbles moved.</summary>
        public long Step(int budget)
        {
            long moved = 0;
            int n = Field.N;
            float per = Field.PerMeter;
            while (budget-- > 0 && _queue.Count > 0)
            {
                int q = _queue.Dequeue();
                _queued[q] = false;
                if (Field.Count(q) < 1) continue;
                int i = q % n, j = q / n;
                float h = Field.CellHeight(q);
                int best = -1;
                float bestDrop = Repose;
                Check(q - 1, i > 0);
                Check(q + 1, i < n - 1);
                Check(q - n, j > 0);
                Check(q + n, j < n - 1);
                if (best < 0) continue;
                int want = Math.Max(1, (int)Math.Ceiling((bestDrop - Repose) * per / 2f));
                int got = Field.Move(q, best, want);
                if (got <= 0) continue;
                moved += got;
                Slid?.Invoke(q, best, got);
                Wake(q);
                Wake(best);

                void Check(int nb, bool ok)
                {
                    if (!ok) return;
                    float d = h - Field.CellHeight(nb);
                    if (d > bestDrop) { bestDrop = d; best = nb; }
                }
            }
            return moved;
        }

        /// <summary>Settles the whole field (world generation / loading). Returns iterations used.</summary>
        public int SettleAll(int maxPasses = 2000)
        {
            for (int q = 0; q < Field.CellCount; q++) if (Field.Count(q) > 0) Enqueue(q);
            int passes = 0;
            while (_queue.Count > 0 && passes++ < maxPasses) Step(_queue.Count);
            return passes;
        }

        public void Clear()
        {
            while (_queue.Count > 0) _queued[_queue.Dequeue()] = false;
        }
    }
}
