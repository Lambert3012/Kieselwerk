using System;

namespace KW.Core.Economy
{
    /// <summary>
    /// Block F fleet info: the machines' share of the income over the last few minutes (a sliding window, not the
    /// whole run, so a new belt or a bought skill shows up quickly). Fed with the running totals
    /// (<see cref="Stats.earned"/>, <see cref="Stats.machineEarned"/>); one sample every <see cref="Step"/> s.
    /// </summary>
    public sealed class IncomeWindow
    {
        public readonly float Window, Step;
        readonly double[] _t, _all, _mach;
        int _head, _count;

        public IncomeWindow(float window = 300f, float step = 10f)
        {
            Window = window;
            Step = step;
            int n = Math.Max(2, (int)Math.Ceiling(window / step) + 1);
            _t = new double[n];
            _all = new double[n];
            _mach = new double[n];
        }

        /// <summary>Call often (every frame is fine): keeps one sample per <see cref="Step"/> seconds.</summary>
        public void Sample(double time, double earned, double machineEarned)
        {
            if (_count > 0)
            {
                int last = (_head - 1 + _t.Length) % _t.Length;
                if (time < _t[last]) { _count = 0; _head = 0; }                 // a new run / a loaded save
                else if (time - _t[last] < Step) return;
            }
            _t[_head] = time;
            _all[_head] = earned;
            _mach[_head] = machineEarned;
            _head = (_head + 1) % _t.Length;
            if (_count < _t.Length) _count++;
        }

        /// <summary>Money earned inside the window (all sources).</summary>
        public double Earned => _count < 2 ? 0 : _all[Newest] - _all[Oldest];

        /// <summary>Share of the machines (0..1) inside the window; NaN until there is income to compare.</summary>
        public double MachineShare
        {
            get
            {
                double all = Earned;
                if (all <= 0) return double.NaN;
                return Math.Max(0, Math.Min(1, (_mach[Newest] - _mach[Oldest]) / all));
            }
        }

        /// <summary>Seconds the window covers so far (shorter than <see cref="Window"/> right after the start).</summary>
        public double Span => _count < 2 ? 0 : _t[Newest] - _t[Oldest];

        int Newest => (_head - 1 + _t.Length) % _t.Length;
        int Oldest => (_head - _count + _t.Length) % _t.Length;
    }
}
