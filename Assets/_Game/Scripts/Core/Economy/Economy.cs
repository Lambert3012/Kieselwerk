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

        public int CapacityAt(int binLevel) => Cfg.ContainerCapacity(binLevel);

        public int Capacity => CapacityAt(S.Level("bin"));
        public int JunkCount { get { int n = 0; if (S.junk != null) foreach (var j in S.junk) n += j; return n; } }
        /// <summary>Junk takes container space unless the junk pouch is bought.</summary>
        public int Room => Math.Max(0, Capacity - S.bag - (S.Level("pockets") > 0 ? 0 : JunkCount));
        public bool BagFull => Room <= 0;

        /// <summary>Price multiplier from temporary effects (gravel rush). Not saved.</summary>
        public double Boost = 1;

        /// <summary>Income multiplier from reputation stars (prestige).</summary>
        public double PrestigeMult => Prestige.Multiplier(Cfg, S.meta == null ? 0 : S.meta.stars) * ModeIncome;

        /// <summary>Hard mode pays less for everything that goes through the stone price (sales, machines, fields).</summary>
        public double ModeIncome => S.mode == (int)GameMode.Hard && Cfg.modes != null ? Cfg.modes.hardIncome : 1.0;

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
                return p * Boost * PrestigeMult;
            }
        }

        /// <summary>Average value factor of a hand-dug stone with the rare sorts (1 + Σ chance × (mult − 1)).</summary>
        public double SortAverage
        {
            get
            {
                double a = 1;
                if (Cfg.sorts != null) foreach (var d in Cfg.sorts) a += d.chance * (d.mult - 1);
                return a;
            }
        }

        /// <summary>A common hand-dug stone: the silo price divided by the sort average, so that common stones plus the
        /// bonus of the rare ones pay exactly the silo price on average (the economy stays where the bot put it).</summary>
        public double HandStonePrice => PricePerPebble / SortAverage;

        /// <summary>What selling the current bag at the silo would earn.</summary>
        public double BagValue
        {
            get
            {
                if (S.bag <= 0) return 0;
                double v = S.bag * HandStonePrice * (1 + Cfg.handBonusPerLevel * S.Level("hand") + Album.Bonus(S));   // + pebble book pages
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
            if (d == null || d.planned) return false;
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

        // ---------- junk, finds ----------
        /// <summary>Share of the junk a machine digs up that rides along on the belt and is sold at the silo
        /// (the rest gets lost in the gravel); block F: junk was hand-only income.</summary>
        public const double MachineJunkShare = 0.5;

        /// <summary>Expected junk money per machine-dug stone (paid with the stone in the silo).</summary>
        public double MachineJunkPerStone
        {
            get
            {
                if (Cfg.junk == null || Cfg.junk.Length == 0 || Cfg.junkChance <= 0) return 0;
                double w = 0, wv = 0;
                foreach (var j in Cfg.junk) { w += j.weight; wv += j.weight * j.value; }
                if (w <= 0) return 0;
                return MachineJunkShare * Cfg.junkChance * wv / w
                       * (1 + 0.25 * S.Level("trade")) * (1 + Cfg.junkDealerPerLevel * S.Level("junkV"));
            }
        }

        public double JunkValue
        {
            get
            {
                if (S.junk == null || Cfg.junk == null) return 0;
                double v = 0;
                for (int i = 0; i < S.junk.Length && i < Cfg.junk.Length; i++) v += S.junk[i] * Cfg.junk[i].value;
                return v * (1 + 0.25 * S.Level("trade")) * (1 + Cfg.junkDealerPerLevel * S.Level("junkV"));
            }
        }

        public event Action<int, double> JunkSorted;   // pieces, money

        /// <summary>Sorts all junk at the sorting table: money for it, container space back.</summary>
        public double SortJunk()
        {
            int n = JunkCount;
            if (n == 0) return 0;
            double v = JunkValue;
            for (int i = 0; i < S.junk.Length; i++) S.junk[i] = 0;
            S.money += v;
            S.stats.earned += v;
            S.stats.runEarned += v;
            S.stats.junkSorted += n;
            JunkSorted?.Invoke(n, v);
            return v;
        }

        /// <summary>Value of a find when picked up (treasure hunter skill makes finds worth more).</summary>
        public double FindValue(double baseValue) => baseValue * (1 + Cfg.treasureBonusPerLevel * S.Level("treasure"));

        public void Earn(double v)
        {
            S.money += v;
            S.stats.earned += v;
            S.stats.runEarned += v;
        }

        // ---------- pebbles ----------
        /// <summary>Puts dug pebbles into the bag (clamped to the room left). Returns how many fit.</summary>
        /// <summary>Stones from a machine's skip into the bag (hand unloading): they stay machine stones.</summary>
        public int AddMachineStones(int n)
        {
            int fit = Math.Min(n, Room);
            if (fit <= 0) return 0;
            S.bag += fit;
            S.bagMachine += fit;
            return fit;
        }

        /// <summary>How many stones of the bag a machine dug; resets the count (the bag is being emptied).</summary>
        public int TakeBagMachine()
        {
            int m = Math.Max(0, Math.Min(S.bagMachine, S.bag));
            S.bagMachine = 0;
            return m;
        }

        public int AddToBag(int n)
        {
            int fit = Math.Min(n, Room);
            if (fit <= 0) return 0;
            S.bag += fit;
            S.stats.dugByHand += fit;
            return fit;
        }

        /// <summary>Sells the whole bag. Returns the money earned (0 if the bag was empty).</summary>
        public double SellBag() => SellBag(1.0);

        /// <summary>Sells the whole bag, its value scaled by the processing chain it went through (see Stations).</summary>
        public double SellBag(double chainFactor)
        {
            if (S.Level("sorter") > 0) SortJunk();
            if (S.bag <= 0) return 0;
            int n = S.bag;
            double v = BagValue * chainFactor;
            int fromMachines = TakeBagMachine();
            S.bag = 0;
            S.money += v;
            S.stats.sold += n - fromMachines;
            S.stats.machineSold += fromMachines;
            S.stats.machineEarned += v * fromMachines / n;
            S.stats.earned += v;
            S.stats.runEarned += v;
            S.stats.sales++;
            Sold?.Invoke(n, v);
            return v;
        }

        /// <summary>Stones that fell into the silo from a belt (plan 16 step 1.1): value already includes the stations.</summary>
        public void SellArrived(long hand, long machine, double v)
        {
            long n = hand + machine;
            if (n <= 0) return;
            S.money += v;
            S.stats.earned += v;
            S.stats.runEarned += v;
            S.stats.sold += hand;
            S.stats.machineSold += machine;
            if (machine > 0) S.stats.machineEarned += v * machine / n;
            Sold?.Invoke((int)Math.Min(int.MaxValue, n), v);
        }

        /// <summary>Sells stones that never went into the hand bucket (wheel loader bucket) at the silo price.</summary>
        public double SellStones(int n)
        {
            if (n <= 0) return 0;
            double v = n * PricePerPebble;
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
