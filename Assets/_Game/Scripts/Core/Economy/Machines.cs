using System;
using System.Collections.Generic;
using KW.Core.Config;
using KW.Core.World;

namespace KW.Core.Economy
{
    /// <summary>
    /// Placed machines: buying, rates (tech, maintenance crew), reach (long booms) and digging.
    /// A machine digs into its own bin. Nothing is sold by itself: the player unloads the bin by hand (E) and sells
    /// the bucket, or a belt hopper within reach takes the stones and sells them at the full price (user rule 2026-11-28).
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
        public Stations Stations;
        public BeltNetwork Network;  // set by the session: belt stones are paid in the silo, not here   // processing chain behind the hoppers (null = straight to the silo)
        readonly Dictionary<MachineRecord, (int cell, float age)> _targets = new Dictionary<MachineRecord, (int, float)>();
        readonly Dictionary<MachineRecord, (float x, float z, float age)> _goals = new Dictionary<MachineRecord, (float, float, float)>();
        public const float CreepRange = 20f, CreepSpeed = 0.9f;

        /// <summary>A machine moved by itself (it creeps after the gravel). Views follow the record anyway.</summary>
        public event Action<MachineRecord> Moved;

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
            return d != null && S.Level("shov") >= d.shovelRequires
                   && (string.IsNullOrEmpty(d.techRequires) || S.Level("tech_" + d.techRequires) > 0);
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

        /// <summary>Income per second of the machines on a belt (the others only fill their bins).</summary>
        public double IncomePerSecond
        {
            get
            {
                double r = 0, belt = _eco.PricePerPebble;
                foreach (var m in S.machines) if (OnBelt(m)) r += Rate(m.type) * belt;
                return r;
            }
        }

        /// <summary>Stones a machine's bin holds (about 40 s of work, more with "big skips").</summary>
        public long Capacity(MachineRecord m) =>
            Math.Max(_cfg.machineBinMin, (long)Math.Ceiling(Rate(m.type) * _cfg.machineBinSeconds * (1 + _cfg.binBonusPerLevel * S.Level("truck"))));

        public bool IsFull(MachineRecord m) => m.stock >= Capacity(m) && !OnBelt(m);

        /// <summary>Takes up to max stones out of a machine's bin (hand unloading). Returns how many.</summary>
        public int Unload(MachineRecord m, int max)
        {
            int n = (int)Math.Min(m.stock, Math.Max(0, max));
            m.stock -= n;
            return n;
        }

        /// <summary>Machine stands next to a hopper: its gravel goes over the belt at the full price.</summary>
        public bool OnBelt(MachineRecord m) => Belts != null && Belts.Feeding(m.x, m.z) != null;

        /// <summary>Money per stone this machine earns right now (belt = full price, else 0 until unloaded).</summary>
        public double PriceFor(MachineRecord m) => OnBelt(m) && Network == null ? _eco.PricePerPebble : 0;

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

        /// <summary>
        /// Nothing in reach: the machine drives towards the nearest gravel within <see cref="CreepRange"/> m
        /// (like the harvesters in Find The Needle). A machine on a belt stays inside its hopper's feed circle.
        /// </summary>
        void Creep(MachineRecord m, HopperRecord hopper, float dt)
        {
            if (!_goals.TryGetValue(m, out var g) || g.age > 4f)
            {
                g = FindGoal(m, hopper);
                _goals[m] = g;
                if (float.IsNaN(g.x)) return;
            }
            _goals[m] = (g.x, g.z, g.age + dt);
            if (float.IsNaN(g.x)) return;
            float dx = g.x - m.x, dz = g.z - m.z, d = (float)Math.Sqrt(dx * dx + dz * dz);
            float reach = Reach(m.type) * 0.75f;
            if (d <= reach) { _targets.Remove(m); return; }
            float step = Math.Min(CreepSpeed * dt, d - reach);
            m.x += dx / d * step;
            m.z += dz / d * step;
            m.yaw = (float)(Math.Atan2(dx, dz) * 180.0 / Math.PI);
            _targets.Remove(m);
            Moved?.Invoke(m);
        }

        (float x, float z, float age) FindGoal(MachineRecord m, HopperRecord hopper)
        {
            int r = (int)CreepRange;
            int cx = (int)Math.Round(m.x), cz = (int)Math.Round(m.z);
            float bestD = float.MaxValue, bx = float.NaN, bz = float.NaN;
            float feed = _cfg.beltFeedRadius * 0.95f;
            for (int z = cz - r; z <= cz + r; z += 2)
                for (int x = cx - r; x <= cx + r; x += 2)
                {
                    float d2 = (x - m.x) * (x - m.x) + (z - m.z) * (z - m.z);
                    if (d2 > CreepRange * CreepRange || d2 >= bestD) continue;
                    int q = _field.CellAt(x, z);
                    if (q < 0 || _field.Count(q) < 2) continue;
                    // stay on the belt: the stop point (reach in front of the gravel) must be inside the feed circle
                    if (hopper != null && (x - hopper.x) * (x - hopper.x) + (z - hopper.z) * (z - hopper.z) > (feed + Reach(m.type)) * (feed + Reach(m.type))) continue;
                    bestD = d2; bx = x; bz = z;
                }
            return (bx, bz, 0f);
        }

        void SellOverBelt(HopperRecord hopper, int n, double price)
        {
            if (Network != null) { Network.Feed(hopper, n, price, true); return; }   // paid when it reaches the silo
            hopper.carried += n;
            double v = n * price;   // only without a BeltNetwork (never in the game): straight to the silo
            S.money += v;
            S.stats.earned += v;
            S.stats.runEarned += v;
            S.stats.machineEarned += v;
            S.stats.machineSold += n;
        }

        /// <summary>Advances all machines. Returns pebbles dug this tick.</summary>
        public long Tick(float dt)
        {
            long total = 0;
            double beltPrice = _eco.PricePerPebble;
            foreach (var m in S.machines)
            {
                if (_targets.TryGetValue(m, out var t)) _targets[m] = (t.cell, t.age + dt);
                var hopper = Belts?.Feeding(m.x, m.z);
                // a full hopper (its belt or the stations behind it cannot keep up) takes nothing: the machine fills
                // its own skip and finally stands still with "!" – a visible reason instead of a hidden backlog
                bool belt = hopper != null && (Network == null || Network.CanAccept(hopper));
                if (belt && m.stock > 0)
                {
                    // the belt also empties what piled up before it was built
                    int drain = (int)Math.Min(m.stock, Math.Max(1, Math.Ceiling(Rate(m.type) * 2 * dt)));
                    m.stock -= drain;
                    SellOverBelt(hopper, drain, beltPrice);
                }
                if (!belt && m.stock >= Capacity(m)) { m.acc = 0; continue; }   // full bin: waits for the player
                m.acc += Rate(m.type) * dt;
                int n = (int)Math.Floor(m.acc);
                if (!belt) n = (int)Math.Min(n, Capacity(m) - m.stock);
                if (n <= 0) continue;
                int q = Target(m);
                if (q < 0) { m.acc = Math.Min(m.acc, 1); Creep(m, hopper, dt); continue; }   // idle: drive after the gravel
                float tx = _field.CellX(q), tz = _field.CellZ(q);
                int got = Digging.Dig(_field, _slide, tx, tz, 0.8f, n);
                m.acc -= n;
                if (got <= 0) { _targets.Remove(m); continue; }
                m.dug += got;
                S.stats.dugByMachines += got;
                if (belt) SellOverBelt(hopper, got, beltPrice);
                else m.stock += got;
                total += got;
                Dug?.Invoke(m, got, tx, tz);
            }
            return total;
        }
    }
}
