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
    /// <summary>What a machine is doing right now (machine info: the reason when it does not dig).</summary>
    public enum MachineState { Digging, ShuttleOut, ShuttleBack, SkipFull, BeltJammed, NoGravel }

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
        /// <summary>Shuttle mode (block F "less babysitting"): a belt machine whose feed circle is dug out drives up to
        /// this far from its post, fills its skip, drives back and tips it into the hopper.</summary>
        public const float ShuttleRange = 28f, DriveSpeed = 2.6f, UnloadSeconds = 4f;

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
            m.shuttle = 0;   // the player gives it a new post
            _targets.Remove(m);
            _goals.Remove(m);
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

        // ------------------------------------------------------------------ roles (block F "own role per machine")
        /// <summary>Drop to the lowest neighbour below which a spot counts as flat / above which as a steep slope,
        /// as a share of the angle of repose.</summary>
        public const float FlatShare = 0.2f, SteepShare = 0.6f;

        public enum Ground { Normal, Flat, Steep }

        /// <summary>How steep the gravel at a cell is: drop to its lowest neighbour (m per m).</summary>
        public float Drop(int q)
        {
            if (q < 0) return 0;
            float h = _field.CellHeight(q), low = h;
            int x = _field.CellX(q), z = _field.CellZ(q);
            for (int i = 0; i < 4; i++)
            {
                int n = _field.CellAt(x + (i == 0 ? 1 : i == 1 ? -1 : 0), z + (i == 2 ? 1 : i == 3 ? -1 : 0));
                if (n >= 0) low = Math.Min(low, _field.CellHeight(n));
            }
            return h - low;
        }

        public Ground GroundAt(int q)
        {
            if (q < 0) return Ground.Normal;
            float d = Drop(q), rep = (float)_cfg.reposeHeight;
            return d < FlatShare * rep ? Ground.Flat : d > SteepShare * rep ? Ground.Steep : Ground.Normal;
        }

        /// <summary>The suction pipe is quick on flat gravel and weak on slopes; the diggers (mini, excavator, big
        /// excavator) loosen slopes and are slow on flat ground. Everything else digs the same everywhere.</summary>
        public static float GroundFactor(string type, Ground g)
        {
            switch (type)
            {
                case "vac": return g == Ground.Flat ? 1.6f : g == Ground.Steep ? 0.6f : 1f;
                case "mini":
                case "bag":
                case "big": return g == Ground.Steep ? 1.5f : g == Ground.Flat ? 0.75f : 1f;
                default: return 1f;
            }
        }

        /// <summary>Does this type care about the ground at all (machine info shows the line only then)?</summary>
        public static bool HasGroundRole(string type) => type == "vac" || type == "mini" || type == "bag" || type == "big";

        /// <summary>Ground factor at the spot the machine digs right now (1 when it has none).</summary>
        public float GroundFactor(MachineRecord m) => GroundFactor(m.type, GroundAt(Target(m)));

        // ------------------------------------------------------------------ upgrade stages (block F, Mk I/II/III)
        public const int MaxLevel = 2;
        /// <summary>Per stage I/II/III: dig rate (the skip grows with it), reach, price × a new machine of the type,
        /// level of the type's technology skill needed.</summary>
        public static readonly double[] LevelRate = { 1.0, 2.0, 4.0 };
        public static readonly float[] LevelReach = { 1f, 1.15f, 1.3f };
        static readonly double[] LevelCostFactor = { 1.0, 2.0 };
        public static readonly int[] LevelTech = { 0, 2, 5 };

        public static string LevelName(int level) => level <= 0 ? "I" : level == 1 ? "II" : "III";

        /// <summary>This machine's dig rate (type, technology, crew, its own stage).</summary>
        public double Rate(MachineRecord m) => Rate(m.type) * LevelRate[Math.Max(0, Math.Min(MaxLevel, m.level))];

        public float Reach(MachineRecord m) => Reach(m.type) * LevelReach[Math.Max(0, Math.Min(MaxLevel, m.level))];

        public double UpgradeCost(MachineRecord m) =>
            m.level >= MaxLevel ? double.PositiveInfinity : NextCost(m.type) * LevelCostFactor[m.level];

        public BuyResult CanUpgrade(MachineRecord m)
        {
            if (m == null || _cfg.Machine(m.type) == null || m.level >= MaxLevel) return BuyResult.Unknown;
            if (S.Level("tech_" + m.type) < LevelTech[m.level + 1]) return BuyResult.Locked;
            return S.money + 1e-9 < UpgradeCost(m) ? BuyResult.TooExpensive : BuyResult.Ok;
        }

        public bool Upgrade(MachineRecord m)
        {
            if (CanUpgrade(m) != BuyResult.Ok) return false;
            S.money = Math.Max(0, S.money - UpgradeCost(m));
            m.level++;
            _targets.Remove(m);
            return true;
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
                foreach (var m in S.machines) r += Rate(m);
                return r;
            }
        }

        /// <summary>Income per second of the machines on a belt (the others only fill their bins).</summary>
        public double IncomePerSecond
        {
            get
            {
                double r = 0, belt = _eco.PricePerPebble;
                foreach (var m in S.machines) if (OnBelt(m)) r += Rate(m) * belt;
                return r;
            }
        }

        /// <summary>Stones a machine's bin holds (about 40 s of work, more with "big skips").</summary>
        public long Capacity(MachineRecord m) =>
            Math.Max(_cfg.machineBinMin, (long)Math.Ceiling(Rate(m) * _cfg.machineBinSeconds * (1 + _cfg.binBonusPerLevel * S.Level("truck"))));

        public bool IsFull(MachineRecord m) => m.stock >= Capacity(m) && !OnBelt(m);

        /// <summary>Takes up to max stones out of a machine's bin (hand unloading). Returns how many.</summary>
        public int Unload(MachineRecord m, int max)
        {
            int n = (int)Math.Min(m.stock, Math.Max(0, max));
            m.stock -= n;
            return n;
        }

        /// <summary>Machine belongs to a hopper (stands next to it, or shuttles from its post there): its gravel goes
        /// over the belt at the full price.</summary>
        public bool OnBelt(MachineRecord m) => HopperOf(m) != null;

        /// <summary>The hopper a machine delivers to: the one next to it, or the one at its post while it shuttles.</summary>
        public HopperRecord HopperOf(MachineRecord m) =>
            Belts == null ? null : m.shuttle != 0 ? Belts.Feeding(m.hx, m.hz) : Belts.Feeding(m.x, m.z);

        /// <summary>What the machine does now; the reason when it stands still (block F machine info).</summary>
        public MachineState StateOf(MachineRecord m)
        {
            if (m.shuttle == 1) return MachineState.ShuttleOut;
            if (m.shuttle == 2) return MachineState.ShuttleBack;
            var h = HopperOf(m);
            if (h == null && m.stock >= Capacity(m)) return MachineState.SkipFull;
            if (h != null && Network != null && !Network.CanAccept(h)) return MachineState.BeltJammed;
            if (Target(m) < 0) return MachineState.NoGravel;
            return MachineState.Digging;
        }

        /// <summary>How many machines are in each <see cref="MachineState"/> (index = state): fleet card + HUD hint.</summary>
        public int[] CountStates(string type = null)
        {
            var n = new int[Enum.GetValues(typeof(MachineState)).Length];
            foreach (var m in S.machines) if (type == null || m.type == type) n[(int)StateOf(m)]++;
            return n;
        }

        /// <summary>Out digging beyond the feed circle or driving back to its hopper.</summary>
        public bool Shuttling(MachineRecord m) => m.shuttle != 0;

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
            float reach = Reach(m);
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
        /// <returns>1 = moving / arrived, 0 = no gravel found by a fresh search, -1 = none (remembered search)</returns>
        int Creep(MachineRecord m, HopperRecord hopper, float dt)
        {
            if (!_goals.TryGetValue(m, out var g) || g.age > 4f)
            {
                g = FindGoal(m, m.shuttle == 1 ? null : hopper, m.shuttle == 1);
                _goals[m] = g;
                if (float.IsNaN(g.x)) return 0;
            }
            _goals[m] = (g.x, g.z, g.age + dt);
            if (float.IsNaN(g.x)) return -1;
            float dx = g.x - m.x, dz = g.z - m.z, d = (float)Math.Sqrt(dx * dx + dz * dz);
            float reach = Reach(m) * 0.75f;
            if (d <= reach) { _targets.Remove(m); return 1; }
            float step = Math.Min((m.shuttle == 1 ? DriveSpeed : CreepSpeed) * dt, d - reach);
            m.x += dx / d * step;
            m.z += dz / d * step;
            if (hopper != null && m.shuttle != 1)
            {
                // safety net: a machine at its post never leaves its hopper's feed circle
                float lim = _cfg.beltFeedRadius * 0.95f, hx = m.x - hopper.x, hz = m.z - hopper.z, hd = (float)Math.Sqrt(hx * hx + hz * hz);
                if (hd > lim) { m.x = hopper.x + hx / hd * lim; m.z = hopper.z + hz / hd * lim; }
            }
            m.yaw = (float)(Math.Atan2(dx, dz) * 180.0 / Math.PI);
            _targets.Remove(m);
            Moved?.Invoke(m);
            return 1;
        }

        /// <param name="far">shuttle search: anything within <see cref="ShuttleRange"/> of the post (hx, hz), nearest to the machine</param>
        (float x, float z, float age) FindGoal(MachineRecord m, HopperRecord hopper, bool far = false)
        {
            float range = far ? ShuttleRange : CreepRange;
            float ox = far ? m.hx : m.x, oz = far ? m.hz : m.z;   // centre of the search circle
            int r = (int)range;
            int cx = (int)Math.Round(ox), cz = (int)Math.Round(oz);
            float bestD = float.MaxValue, bx = float.NaN, bz = float.NaN;
            float feed = _cfg.beltFeedRadius * 0.95f;
            for (int z = cz - r; z <= cz + r; z += 2)
                for (int x = cx - r; x <= cx + r; x += 2)
                {
                    if ((x - ox) * (x - ox) + (z - oz) * (z - oz) > range * range) continue;
                    float d2 = (x - m.x) * (x - m.x) + (z - m.z) * (z - m.z);
                    if (d2 >= bestD) continue;
                    int q = _field.CellAt(x, z);
                    if (q < 0 || _field.Count(q) < 2) continue;
                    // stay on the belt: the stop point (where Creep halts, 0.75 reach short of the gravel on the way
                    // from here) must be inside the feed circle – else the machine leaves its belt and fills its skip
                    if (hopper != null)
                    {
                        float dd = (float)Math.Sqrt(d2), stopR = Reach(m) * 0.75f;
                        float sx = dd > stopR ? x - (x - m.x) / dd * stopR : m.x, sz = dd > stopR ? z - (z - m.z) / dd * stopR : m.z;
                        if ((sx - hopper.x) * (sx - hopper.x) + (sz - hopper.z) * (sz - hopper.z) > feed * feed) continue;
                    }
                    bestD = d2; bx = x; bz = z;
                }
            return (bx, bz, 0f);
        }

        /// <summary>The feed circle is dug out: look for gravel within reach of a shuttle run from here (the post).</summary>
        bool StartShuttle(MachineRecord m)
        {
            m.hx = m.x; m.hz = m.z;
            var g = FindGoal(m, null, true);
            if (float.IsNaN(g.x)) return false;
            m.shuttle = 1;
            _goals[m] = g;
            _targets.Remove(m);
            return true;
        }

        /// <summary>Most machines a dispatcher sends to one hopper (its feed circle stays workable).</summary>
        public const int DispatchCrew = 10;

        /// <summary>Skill "disp" (dispatcher): a machine without any gravel within a shuttle run drives by itself to a
        /// free place at the nearest hopper that still has gravel around it and fewer than <see cref="DispatchCrew"/>
        /// machines. Returns false if there is none (it stays idle).</summary>
        public bool Dispatch(MachineRecord m)
        {
            if (Belts == null || S.hoppers == null) return false;
            var own = HopperOf(m);
            HopperRecord best = null;
            float bestD = float.MaxValue, bx = 0, bz = 0;
            float r = _cfg.beltFeedRadius * 0.9f;
            foreach (var h in S.hoppers)
            {
                if (h == own) continue;
                float dh = (h.x - m.x) * (h.x - m.x) + (h.z - m.z) * (h.z - m.z);
                if (dh >= bestD || !GravelWithin(h.x, h.z)) continue;
                int crew = 0;
                foreach (var o in S.machines) if (o != m && HopperOf(o) == h) crew++;
                if (crew >= DispatchCrew) continue;
                if (!FreeSpot(h, m, r, out float sx, out float sz)) continue;
                best = h; bestD = dh; bx = sx; bz = sz;
            }
            if (best == null) return false;
            Relocate(m, bx, bz);
            return true;
        }

        bool FreeSpot(HopperRecord h, MachineRecord self, float r, out float x, out float z)
        {
            for (float dz = -r; dz <= r; dz += 2.5f)
                for (float dx = -r; dx <= r; dx += 2.5f)
                {
                    float d2 = dx * dx + dz * dz;
                    if (d2 > r * r || d2 < 4f) continue;
                    x = h.x + dx; z = h.z + dz;
                    bool taken = false;
                    foreach (var o in S.machines)
                    {
                        if (o == self) continue;
                        float ox = o.shuttle != 0 ? o.hx : o.x, oz = o.shuttle != 0 ? o.hz : o.z;   // its post
                        if ((ox - x) * (ox - x) + (oz - z) * (oz - z) < 6.25f) { taken = true; break; }
                    }
                    if (taken || Belts.Feeding(x, z) != h || !GravelWithin(x, z)) continue;
                    return true;
                }
            x = z = 0;
            return false;
        }

        /// <summary>Is there gravel within a shuttle run of this spot (for placing a machine next to a dug-out hopper)?</summary>
        public bool GravelWithin(float x, float z, float range = ShuttleRange)
        {
            int r = (int)range;
            for (int dz = -r; dz <= r; dz += 2)
                for (int dx = -r; dx <= r; dx += 2)
                {
                    if (dx * dx + dz * dz > range * range) continue;
                    int q = _field.CellAt(x + dx, z + dz);
                    if (q >= 0 && _field.Count(q) >= 2) return true;
                }
            return false;
        }

        /// <summary>Gives a machine a new post and lets it drive there (its hopper was moved); its skip comes along.</summary>
        public void Relocate(MachineRecord m, float x, float z)
        {
            m.hx = x; m.hz = z;
            GoHome(m);
        }

        void GoHome(MachineRecord m)
        {
            m.shuttle = 2;
            _goals.Remove(m);
            _targets.Remove(m);
        }

        /// <summary>Drives back to the post at the hopper; there the normal belt code tips the skip.</summary>
        void DriveHome(MachineRecord m, float dt)
        {
            float dx = m.hx - m.x, dz = m.hz - m.z, d = (float)Math.Sqrt(dx * dx + dz * dz);
            float step = DriveSpeed * dt;
            if (d <= step)
            {
                m.x = m.hx; m.z = m.hz;
                m.shuttle = 0;
            }
            else
            {
                m.x += dx / d * step;
                m.z += dz / d * step;
                m.yaw = (float)(Math.Atan2(dx, dz) * 180.0 / Math.PI);
            }
            _targets.Remove(m);
            Moved?.Invoke(m);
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
            double beltPrice = _eco.PricePerPebble + _eco.MachineJunkPerStone;   // junk rides along (half of it)
            foreach (var m in S.machines)
            {
                if (_targets.TryGetValue(m, out var t)) _targets[m] = (t.cell, t.age + dt);
                var hopper = HopperOf(m);
                if (hopper == null && m.shuttle != 0) m.shuttle = 0;   // its hopper is gone: it stays where it is
                if (m.shuttle == 2) { DriveHome(m, dt); continue; }
                bool away = m.shuttle == 1;
                // a full hopper (its belt or the stations behind it cannot keep up) takes nothing: the machine fills
                // its own skip and finally stands still with "!" – a visible reason instead of a hidden backlog
                bool belt = !away && hopper != null && (Network == null || Network.CanAccept(hopper));
                if (belt && m.stock > 0)
                {
                    // the belt also empties what piled up before it was built (a shuttle tips its skip in a few seconds)
                    double per = Math.Max(Rate(m) * 2, Capacity(m) / UnloadSeconds);
                    int drain = (int)Math.Min(m.stock, Math.Max(1, Math.Ceiling(per * dt)));
                    m.stock -= drain;
                    SellOverBelt(hopper, drain, beltPrice);
                }
                if (!belt && !away && hopper != null && Network != null) Network.Offer(hopper, Rate(m) * dt);   // jammed: its demand
                if (!belt && m.stock >= Capacity(m))
                {
                    m.acc = 0;
                    if (away) GoHome(m);   // skip full out there: back to the hopper
                    continue;              // full bin: waits for the player (or a jammed belt)
                }
                m.acc += Rate(m) * GroundFactor(m) * dt;   // its role: flat ground / slopes
                int n = (int)Math.Floor(m.acc);
                if (!belt) n = (int)Math.Min(n, Capacity(m) - m.stock);
                if (n <= 0) continue;
                int q = Target(m);
                if (q < 0)
                {
                    // idle: drive after the gravel – inside the feed circle, or out on a shuttle run when that is dug out
                    m.acc = Math.Min(m.acc, 1);
                    int found = Creep(m, hopper, dt);
                    if (found <= 0 && away) GoHome(m);   // nothing left out there: back with what it has
                    else if (found == 0 && m.stock == 0 && (hopper == null || !StartShuttle(m)) && S.Level("disp") > 0)
                        Dispatch(m);   // nothing even for a shuttle run: the dispatcher sends it to a hopper with gravel
                    continue;
                }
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
