using System;
using System.Collections.Generic;
using KW.Core.Config;

namespace KW.Core.Economy
{
    /// <summary>
    /// Processing chain (docs/plan/11_VERARBEITUNG.md, idea from Find The Needle): crusher, washing plant and
    /// sorting plant stand in the yard. Every source - a hopper or a station - has exactly one outgoing belt, to a
    /// station or to the silo, so chains form: machines -> hopper -> crusher -> washer -> silo.
    /// Each station multiplies the value of the stones it processes. It manages only so many stones per second; the
    /// flow itself (feed bunker, jams) runs in <see cref="BeltNetwork"/> since plan 16 step 1.1.
    /// Targets: 0 = silo, k + 1 = station k (so old saves, which read 0, keep selling at the silo).
    /// </summary>
    public sealed class Stations
    {
        readonly EconomyConfig _cfg;
        readonly EconomyRules _eco;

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
    }
}
