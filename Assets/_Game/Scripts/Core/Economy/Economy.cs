using System;
using KW.Core.Config;

namespace KW.Core.Economy
{
    public enum BuyResult { Ok, Unknown, MaxLevel, Locked, TooExpensive }

    /// <summary>All rules about money: prices, capacity, skill costs, buying and selling.</summary>
    public sealed class EconomyRules
    {
        public readonly EconomyConfig Cfg;
        public readonly GameState S;

        public event Action<string, int> SkillBought;     // id, new level
        public event Action<int, double> Sold;            // pebbles, money

        public EconomyRules(EconomyConfig cfg, GameState state)
        {
            Cfg = cfg;
            S = state;
        }

        // ---------- derived values ----------
        public ShovelDef Shovel => Cfg.shovels[Math.Min(S.Level("shov"), Cfg.shovels.Length - 1)];
        public ContainerDef Container => Cfg.containers[Math.Min(S.Level("bin"), Cfg.containers.Length - 1)];

        public int CapacityAt(int binLevel) =>
            (int)Math.Round(Cfg.containerBaseCapacity * Math.Pow(Cfg.containerCapacityFactor, binLevel));

        public int Capacity => CapacityAt(S.Level("bin"));
        public int Room => Math.Max(0, Capacity - S.bag);
        public bool BagFull => S.bag >= Capacity;

        public float DigCooldown => Cfg.digCooldown * (float)Math.Pow(Cfg.digCooldownFactorPerPow, S.Level("pow"));
        public float Reach => Cfg.baseReach + S.Level("reach");
        public float DigRadius => Shovel.radius * (1f + 0.15f * S.Level("wide"));
        public float WalkSpeed => Cfg.walkSpeed * (1f + Cfg.walkPerShoes * S.Level("shoes"));
        public float SprintSpeed => WalkSpeed * Cfg.sprintMultiplier * (1f + Cfg.sprintPerLevel * S.Level("sprint"));
        public float JumpVelocity => Cfg.jumpVelocity * (1f + Cfg.jumpPerLevel * S.Level("jump"));

        /// <summary>Price per pebble at the silo (before hand-work and bulk bonus).</summary>
        public double PricePerPebble
        {
            get
            {
                double p = Cfg.basePrice;
                foreach (var m in Cfg.priceMultipliers) p *= 1 + m.perLevel * S.Level(m.skill);
                if (S.Level("sieb") > 0) p *= Cfg.siebMultiplier;
                return p;
            }
        }

        /// <summary>What selling the current bag at the silo would earn.</summary>
        public double BagValue
        {
            get
            {
                if (S.bag <= 0) return 0;
                double v = S.bag * PricePerPebble * (1 + Cfg.handBonusPerLevel * S.Level("hand"));
                if (S.bag >= Cfg.bulkThreshold * Capacity) v *= 1 + Cfg.bulkBonusPerLevel * S.Level("bulk");
                return v;
            }
        }

        // ---------- skills ----------
        public double NextCost(string id)
        {
            var d = Cfg.Skill(id);
            if (d == null) return double.PositiveInfinity;
            int l = S.Level(id);
            return l >= d.max ? double.PositiveInfinity : d.CostForLevel(l);
        }

        public bool IsUnlocked(string id)
        {
            var d = Cfg.Skill(id);
            if (d == null) return false;
            foreach (var r in d.requires ?? Array.Empty<string>()) if (S.Level(r) < 1) return false;
            return true;
        }

        public BuyResult CanBuy(string id)
        {
            var d = Cfg.Skill(id);
            if (d == null) return BuyResult.Unknown;
            if (S.Level(id) >= d.max) return BuyResult.MaxLevel;
            if (!IsUnlocked(id)) return BuyResult.Locked;
            // tiny epsilon: float sums of cents must not block an exact-price purchase
            if (S.money + 1e-9 < NextCost(id)) return BuyResult.TooExpensive;
            return BuyResult.Ok;
        }

        public BuyResult Buy(string id)
        {
            var r = CanBuy(id);
            if (r != BuyResult.Ok) return r;
            S.money = Math.Max(0, S.money - NextCost(id));
            int nl = S.Level(id) + 1;
            S.SetLevel(id, nl);
            SkillBought?.Invoke(id, nl);
            return BuyResult.Ok;
        }

        /// <summary>The cheapest affordable-or-not skill that can be bought next (for the purchase hint).</summary>
        public string CheapestAvailable()
        {
            string best = null;
            double bc = double.PositiveInfinity;
            foreach (var d in Cfg.skills)
            {
                if (S.Level(d.id) >= d.max || !IsUnlocked(d.id)) continue;
                double c = NextCost(d.id);
                if (c < bc) { bc = c; best = d.id; }
            }
            return best;
        }

        // ---------- pebbles ----------
        /// <summary>Puts dug pebbles into the bag (clamped to the room left). Returns how many fit.</summary>
        public int AddToBag(int n)
        {
            int fit = Math.Min(n, Room);
            if (fit <= 0) return 0;
            S.bag += fit;
            S.stats.dugByHand += fit;
            return fit;
        }

        /// <summary>Sells the whole bag. Returns the money earned (0 if the bag was empty).</summary>
        public double SellBag()
        {
            if (S.bag <= 0) return 0;
            int n = S.bag;
            double v = BagValue;
            S.bag = 0;
            S.money += v;
            S.stats.sold += n;
            S.stats.earned += v;
            S.stats.runEarned += v;
            S.stats.sales++;
            Sold?.Invoke(n, v);
            return v;
        }
    }
}
