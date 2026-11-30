using System;
using KW.Core.Config;

namespace KW.Core.Economy
{
    /// <summary>
    /// Conveyor belts (#24, idea from Find The Needle / Moon Sweepers): the player buys a hopper, sets it down at
    /// the mountain foot and a belt on trestles runs from it to the silo.
    /// - Tipping the bucket into a hopper sells like the silo (no long walk).
    /// - Machines within <see cref="EconomyConfig.beltFeedRadius"/> of a hopper deliver over the belt at the full
    ///   pebble price instead of the truck share.
    /// </summary>
    public sealed class Belts
    {
        public const string Type = "hopper";
        public const float SiloClearance = 16f;  // the belt climbs to the silo roof: closer would be too steep
        public const float MinSpacing = 4f;

        readonly EconomyConfig _cfg;
        readonly EconomyRules _eco;

        public Belts(EconomyConfig cfg, EconomyRules eco)
        {
            _cfg = cfg;
            _eco = eco;
        }

        GameState S => _eco.S;
        public int Count => S.hoppers == null ? 0 : S.hoppers.Count;

        public double NextCost => _cfg.beltCost * Math.Pow(_cfg.beltCostFactor, Count);

        /// <summary>Open as soon as the first machine stands (the belt is the next step of automation).</summary>
        public bool IsUnlocked => S.machines.Count > 0 || Count > 0;

        public BuyResult CanBuy()
        {
            if (!IsUnlocked) return BuyResult.Locked;
            if (Count >= _cfg.beltMax) return BuyResult.Unknown;
            return S.money + 1e-9 < NextCost ? BuyResult.TooExpensive : BuyResult.Ok;
        }

        /// <summary>Belt length from a hopper at (x, z) to the silo intake at (sx, sz).</summary>
        public static float Length(float x, float z, float sx, float sz) => (float)Math.Sqrt((x - sx) * (x - sx) + (z - sz) * (z - sz));

        /// <summary>Is (x, z) a legal hopper spot for a silo at (sx, sz)? (flatness is checked by the host)</summary>
        public bool SpotOk(float x, float z, float sx, float sz, HopperRecord ignore = null)
        {
            float len = Length(x, z, sx, sz);
            if (len < SiloClearance || len > _cfg.beltMaxLength) return false;
            if (S.hoppers != null)
                foreach (var h in S.hoppers)
                    if (h != ignore && (h.x - x) * (h.x - x) + (h.z - z) * (h.z - z) < MinSpacing * MinSpacing) return false;
            return true;
        }

        public HopperRecord Buy(float x, float z)
        {
            if (CanBuy() != BuyResult.Ok) return null;
            S.money = Math.Max(0, S.money - NextCost);
            var h = new HopperRecord { x = x, z = z };
            S.hoppers.Add(h);
            return h;
        }

        /// <summary>What taking a belt down pays back: the price of the most recent belt (prices rise per belt).</summary>
        public double RefundValue => Count <= 0 ? 0 : _cfg.beltCost * Math.Pow(_cfg.beltCostFactor, Count - 1);

        /// <summary>Takes a hopper (and its belt) down; pays back <see cref="RefundValue"/>. Stations that the belt
        /// fed are unaffected. Returns the money paid back (0 if the hopper is unknown).</summary>
        public double Remove(HopperRecord h)
        {
            if (h == null || S.hoppers == null || !S.hoppers.Contains(h)) return 0;
            double refund = RefundValue;
            S.hoppers.Remove(h);
            S.money += refund;
            return refund;
        }

        /// <summary>Nearest hopper within maxDist (flat distance), or null.</summary>
        public HopperRecord Nearest(float x, float z, float maxDist)
        {
            HopperRecord best = null;
            float bd = maxDist * maxDist;
            if (S.hoppers == null) return null;
            foreach (var h in S.hoppers)
            {
                float d = (h.x - x) * (h.x - x) + (h.z - z) * (h.z - z);
                if (d < bd) { bd = d; best = h; }
            }
            return best;
        }

        /// <summary>The hopper a machine at (x, z) feeds, or null (then a truck picks up).</summary>
        public HopperRecord Feeding(float x, float z) => Nearest(x, z, _cfg.beltFeedRadius);
    }
}
