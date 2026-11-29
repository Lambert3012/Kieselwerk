using System;
using System.Collections.Generic;
using KW.Core.Config;

namespace KW.Core.Economy
{
    /// <summary>
    /// Processing chain (docs/plan/11_VERARBEITUNG.md, idea from Find The Needle): crusher, washing plant and
    /// sorting plant stand in the yard. Every source - a hopper or a station - has exactly one outgoing belt, to a
    /// station or to the silo, so chains form: machines -> hopper -> crusher -> washer -> silo.
    /// Each station multiplies the value of the stones it processes. It manages only so many stones per second:
    /// the rest rides through unprocessed (no jam, no dead end) and shows up as a bottleneck.
    /// Targets: 0 = silo, k + 1 = station k (so old saves, which read 0, keep selling at the silo).
    /// </summary>
    public sealed class Stations
    {
        readonly EconomyConfig _cfg;
        readonly EconomyRules _eco;
        readonly Dictionary<StationRecord, double> _budget = new Dictionary<StationRecord, double>();
        readonly Dictionary<StationRecord, double> _load = new Dictionary<StationRecord, double>();   // stones/s arriving (smoothed)

        public Stations(EconomyConfig cfg, EconomyRules eco)
        {
            _cfg = cfg;
            _eco = eco;
        }

        GameState S => _eco.S;
        public IReadOnlyList<StationRecord> All => S.stations;
        public StationDef Def(string type) => _cfg.Station(type);

        public int Count(string type)
        {
            int n = 0;
            foreach (var s in S.stations) if (s.type == type) n++;
            return n;
        }

        public double NextCost(string type)
        {
            var d = Def(type);
            return d == null ? double.PositiveInfinity : d.cost * Math.Pow(_cfg.stationCostFactor, Count(type));
        }

        /// <summary>The crusher opens with the first belt; every later station once the one before it stands.</summary>
        public bool IsUnlocked(string type)
        {
            var d = Def(type);
            if (d == null) return false;
            if (string.IsNullOrEmpty(d.requires) || d.requires == "belt") return S.hoppers.Count > 0;
            return Count(d.requires) > 0;
        }

        public BuyResult CanBuy(string type)
        {
            if (Def(type) == null) return BuyResult.Unknown;
            if (!IsUnlocked(type)) return BuyResult.Locked;
            return S.money + 1e-9 < NextCost(type) ? BuyResult.TooExpensive : BuyResult.Ok;
        }

        /// <summary>Buys and places a station; its belt runs to the silo until the player turns it elsewhere.</summary>
        public StationRecord Buy(string type, float x, float z, float yaw)
        {
            if (CanBuy(type) != BuyResult.Ok) return null;
            S.money = Math.Max(0, S.money - NextCost(type));
            var st = new StationRecord { type = type, x = x, z = z, yaw = yaw, target = 0 };
            S.stations.Add(st);
            return st;
        }

        // ------------------------------------------------------------------ upgrades
        public double UpgradeCost(StationRecord st)
        {
            var d = Def(st.type);
            if (d == null || st.level >= _cfg.stationMaxLevel) return double.PositiveInfinity;
            return d.cost * _cfg.stationUpgradeShare * Math.Pow(_cfg.stationUpgradeFactor, st.level);
        }

        public bool Upgrade(StationRecord st)
        {
            double c = UpgradeCost(st);
            if (double.IsInfinity(c) || S.money + 1e-9 < c) return false;
            S.money = Math.Max(0, S.money - c);
            st.level++;
            return true;
        }

        /// <summary>Stones per second the station can process.</summary>
        public double Throughput(StationRecord st)
        {
            var d = Def(st.type);
            return d == null ? 0 : d.rate * Math.Pow(_cfg.stationRateFactor, st.level);
        }

        /// <summary>Stones per second arriving at the station recently (for the bottleneck display).</summary>
        public double Load(StationRecord st) => _load.TryGetValue(st, out var v) ? v : 0;

        // ------------------------------------------------------------------ belts between sources
        public int IndexOf(StationRecord st) => S.stations.IndexOf(st);
        public StationRecord TargetStation(int target) => target > 0 && target <= S.stations.Count ? S.stations[target - 1] : null;

        /// <summary>Can a source (hopper: from = null, or a station) send its belt to `target`? No loops.</summary>
        public bool CanLink(StationRecord from, int target)
        {
            if (target == 0) return true;
            var to = TargetStation(target);
            if (to == null || to == from) return false;
            // walk downstream from the new target: reaching `from` again would close a loop
            var seen = new HashSet<StationRecord>();
            for (var s = to; s != null; s = TargetStation(s.target))
            {
                if (s == from || !seen.Add(s)) return false;
            }
            return true;
        }

        public bool Link(HopperRecord h, int target)
        {
            if (!CanLink(null, target)) return false;
            h.target = target;
            return true;
        }

        public bool Link(StationRecord st, int target)
        {
            if (!CanLink(st, target)) return false;
            st.target = target;
            return true;
        }

        /// <summary>The value factor a stone gets on the way from `target` to the silo if every station had room.</summary>
        public double ChainFactor(int target)
        {
            double f = 1;
            int guard = 0;
            for (var s = TargetStation(target); s != null && guard++ < 64; s = TargetStation(s.target))
                f *= Def(s.type)?.factor ?? 1;
            return f;
        }

        // ------------------------------------------------------------------ flow
        /// <summary>Refills the station budgets (its feed bunker banks up to stationBufferSeconds of work).</summary>
        public void Tick(float dt)
        {
            foreach (var st in S.stations)
            {
                double rate = Throughput(st);
                _budget.TryGetValue(st, out var b);
                _budget[st] = Math.Min(rate * _cfg.stationBufferSeconds, b + rate * dt);
                _load.TryGetValue(st, out var l);
                _load[st] = l * Math.Exp(-dt / 2.0);   // decays; Deliver adds the arrivals
            }
        }

        /// <summary>
        /// n stones enter the belt that leads to `target`. Returns the stone-equivalents they are worth at the silo
        /// (n x the factor each part got), so the caller multiplies with its price per stone.
        /// </summary>
        public double Deliver(int target, long n) => Flow(target, n, 1.0, 0);

        double Flow(int target, long n, double mult, int depth)
        {
            if (n <= 0) return 0;
            var st = TargetStation(target);
            if (st == null || depth > 64) return n * mult;
            _load.TryGetValue(st, out var l);
            _load[st] = l + n / 2.0;                       // ~ stones per second over the decay window
            _budget.TryGetValue(st, out var b);
            long done = Math.Min(n, (long)Math.Floor(b));
            _budget[st] = b - done;
            st.processed += done;
            st.passed += n - done;
            double factor = Def(st.type)?.factor ?? 1;
            return Flow(st.target, done, mult * factor, depth + 1) + Flow(st.target, n - done, mult, depth + 1);
        }
    }
}
