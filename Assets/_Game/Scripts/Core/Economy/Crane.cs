using System;
using KW.Core.Config;

namespace KW.Core.Economy
{
    /// <summary>
    /// The overhead crane of the storage hall: every cycle it grabs the fullest machine skip that is not on a belt
    /// and tips it into the silo (full price). Bought and upgraded in the fleet page; each level carries more.
    /// The view animates one cycle per <see cref="Cycle"/> seconds and reads <see cref="Target"/>.
    /// </summary>
    public sealed class Crane
    {
        readonly EconomyConfig _cfg;
        readonly EconomyRules _eco;
        float _t;

        public Crane(EconomyConfig cfg, EconomyRules eco)
        {
            _cfg = cfg;
            _eco = eco;
        }

        GameState S => _eco.S;
        public int Level => S.craneLevel;
        public int MaxLevel => _cfg.craneMaxLevel;
        public float Cycle => _cfg.craneCycle;
        public long Load => (long)(_cfg.craneLoad * Math.Pow(2, Math.Max(0, Level - 1)));
        public double NextCost => _cfg.craneCost * Math.Pow(_cfg.craneCostFactor, Level);
        /// <summary>0..1 position in the current cycle (for the animation).</summary>
        public float Phase => Cycle <= 0 ? 0 : _t / Cycle;
        /// <summary>The machine the crane is fetching from in this cycle (null = parked).</summary>
        public MachineRecord Target { get; private set; }

        public bool IsUnlocked => S.machines.Count >= 3 || Level > 0;

        public BuyResult CanBuy()
        {
            if (Level >= MaxLevel) return BuyResult.Unknown;
            if (!IsUnlocked) return BuyResult.Locked;
            return S.money + 1e-9 < NextCost ? BuyResult.TooExpensive : BuyResult.Ok;
        }

        public BuyResult Buy()
        {
            var r = CanBuy();
            if (r != BuyResult.Ok) return r;
            S.money = Math.Max(0, S.money - NextCost);
            S.craneLevel++;
            return r;
        }

        /// <summary>Advances the crane; returns the stones delivered this tick (0 most of the time).</summary>
        public long Tick(float dt, Machines machines)
        {
            if (Level <= 0) return 0;
            if (Target == null || Target.stock <= 0 && _t < Cycle * 0.45f) { Target = Pick(machines); if (Target == null) { _t = 0; return 0; } }
            _t += dt;
            if (_t < Cycle) return 0;
            _t = 0;
            var m = Target;
            Target = null;
            if (m == null || machines.OnBelt(m)) return 0;
            long n = Math.Min(m.stock, Load);
            m.stock -= n;
            double v = n * _eco.PricePerPebble;
            S.money += v;
            S.stats.earned += v;
            S.stats.runEarned += v;
            S.stats.machineEarned += v;
            S.stats.machineSold += n;
            return n;
        }

        MachineRecord Pick(Machines machines)
        {
            MachineRecord best = null;
            foreach (var m in S.machines)
                if (m.stock > 0 && m.z <= _cfg.craneMaxZ && !machines.OnBelt(m) && (best == null || m.stock > best.stock)) best = m;
            return best;
        }
    }
}
