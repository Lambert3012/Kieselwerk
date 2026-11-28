using System;
using System.Collections.Generic;
using KW.Core.Config;
using KW.Core.World;

namespace KW.Core.Economy
{
    /// <summary>
    /// Placed machines: buying, rates (tech, maintenance crew), reach (long booms), digging and truck pickup.
    /// Each machine digs at the highest gravel cell within its reach; the target is cached and re-searched
    /// when it runs dry or every few seconds, so 200 machines stay cheap.
    /// </summary>
    public sealed class Machines
    {
        readonly EconomyConfig _cfg;
        readonly EconomyRules _eco;
        readonly PebbleField _field;
        readonly SlideSimulation _slide;
        public Belts Belts;   // set by the session; null = trucks only
        readonly Dictionary<MachineRecord, (int cell, float age)> _targets = new Dictionary<MachineRecord, (int, float)>();

        /// <summary>machine, pebbles dug, target x, target z (for animation and effects)</summary>
        public event Action<MachineRecord, int, float, float> Dug;

        public Machines(EconomyConfig cfg, EconomyRules eco, PebbleField field, SlideSimulation slide)
        {
            _cfg = cfg;
            _eco = eco;
            _field = field;
            _slide = slide;
        }

        GameState S => _eco.S;

        public int Count(string type)
        {
            int n = 0;
            foreach (var m in S.machines) if (m.type == type) n++;
            return n;
        }

        public double NextCost(string type)
        {
            var d = _cfg.Machine(type);
            return d == null ? double.PositiveInfinity : d.cost * Math.Pow(_cfg.machineCostFactor, Count(type));
        }

        /// <summary>A machine is unlocked once the technology of the machine before it has level 1 (the first is always open).</summary>
        public bool IsUnlocked(string type)
        {
            var d = _cfg.Machine(type);
            return d != null && (string.IsNullOrEmpty(d.techRequires) || S.Level("tech_" + d.techRequires) > 0);
        }

        public BuyResult CanBuy(string type)
        {
            if (_cfg.Machine(type) == null) return BuyResult.Unknown;
            if (!IsUnlocked(type)) return BuyResult.Locked;
            return S.money + 1e-9 < NextCost(type) ? BuyResult.TooExpensive : BuyResult.Ok;
        }

        public MachineRecord Buy(string type, float x, float z, float yaw)
        {
            if (CanBuy(type) != BuyResult.Ok) return null;
            S.money = Math.Max(0, S.money - NextCost(type));
            var m = new MachineRecord { type = type, x = x, z = z, yaw = yaw };
            S.machines.Add(m);
            return m;
        }

        public void Move(MachineRecord m, float x, float z, float yaw)
        {
            m.x = x; m.z = z; m.yaw = yaw;
            _targets.Remove(m);
        }

        public double Rate(string type)
        {
            var d = _cfg.Machine(type);
            if (d == null) return 0;
            return d.rate * (1 + _cfg.techBonusPerLevel * S.Level("tech_" + type)) * (1 + _cfg.crewBonusPerLevel * S.Level("crew"));
        }

        public float Reach(string type)
        {
            var d = _cfg.Machine(type);
            return d == null ? 0 : d.reach * (1f + (float)_cfg.boomReachPerLevel * S.Level("mR"));
        }

        /// <summary>Money per pebble when a truck picks up (no belt): a share of the base price, no refining.</summary>
        public double TruckPrice =>
            _cfg.basePrice * (1 + 0.25 * S.Level("trade")) * (1 + 0.1 * S.Level("market"))
            * Math.Min(_cfg.truckMax, _cfg.truckBase + _cfg.truckPerLevel * S.Level("truck")) * _eco.Boost * _eco.PrestigeMult;

        /// <summary>Pebbles per second of all machines if they never run dry.</summary>
        public double RatePerSecond
        {
            get
            {
                double r = 0;
                foreach (var m in S.machines) r += Rate(m.type);
                return r;
            }
        }

        /// <summary>Income per second of all machines if they never run dry.</summary>
        public double IncomePerSecond
        {
            get
            {
                double r = 0, truck = TruckPrice, belt = _eco.PricePerPebble;
                foreach (var m in S.machines) r += Rate(m.type) * (OnBelt(m) ? belt : truck);
                return r;
            }
        }

        /// <summary>Machine stands next to a hopper: its gravel goes over the belt at the full price.</summary>
        public bool OnBelt(MachineRecord m) => Belts != null && Belts.Feeding(m.x, m.z) != null;

        /// <summary>Money per pebble for this machine (belt = full price, else the truck share).</summary>
        public double PriceFor(MachineRecord m) => OnBelt(m) ? _eco.PricePerPebble : TruckPrice;

        /// <summary>The cell a machine digs at next, or -1 if no gravel is in reach.</summary>
        public int Target(MachineRecord m)
        {
            if (_targets.TryGetValue(m, out var t) && t.cell >= 0 && _field.Count(t.cell) > 0 && t.age < 3f) return t.cell;
            int best = FindTarget(m);
            _targets[m] = (best, 0);
            return best;
        }

        int FindTarget(MachineRecord m)
        {
            float reach = Reach(m.type);
            int r = (int)Math.Ceiling(reach);
            int cx = (int)Math.Round(m.x), cz = (int)Math.Round(m.z);
            int best = -1;
            float bestH = float.MinValue;
            for (int z = cz - r; z <= cz + r; z++)
                for (int x = cx - r; x <= cx + r; x++)
                {
                    float dx = x - m.x, dz = z - m.z;
                    if (dx * dx + dz * dz > reach * reach) continue;
                    int q = _field.CellAt(x, z);
                    if (q < 0 || _field.Count(q) <= 0) continue;
                    float h = _field.CellHeight(q);
                    if (h > bestH) { bestH = h; best = q; }
                }
            return best;
        }

        /// <summary>Advances all machines. Returns pebbles dug this tick.</summary>
        public long Tick(float dt)
        {
            long total = 0;
            double truck = TruckPrice, beltPrice = _eco.PricePerPebble;
            foreach (var m in S.machines)
            {
                if (_targets.TryGetValue(m, out var t)) _targets[m] = (t.cell, t.age + dt);
                m.acc += Rate(m.type) * dt;
                int n = (int)Math.Floor(m.acc);
                if (n <= 0) continue;
                int q = Target(m);
                if (q < 0) { m.acc = Math.Min(m.acc, 1); continue; }   // idle: nothing in reach
                float tx = _field.CellX(q), tz = _field.CellZ(q);
                int got = Digging.Dig(_field, _slide, tx, tz, 0.8f, n);
                m.acc -= n;
                if (got <= 0) { _targets.Remove(m); continue; }
                m.dug += got;
                var hopper = Belts?.Feeding(m.x, m.z);
                if (hopper != null) hopper.carried += got;
                double v = got * (hopper != null ? beltPrice : truck);
                S.money += v;
                S.stats.earned += v;
                S.stats.runEarned += v;
                S.stats.machineEarned += v;
                S.stats.dugByMachines += got;
                total += got;
                Dug?.Invoke(m, got, tx, tz);
            }
            return total;
        }
    }
}
