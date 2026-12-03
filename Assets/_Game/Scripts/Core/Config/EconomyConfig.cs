using System;
using System.Collections.Generic;

namespace KW.Core.Config
{
    // Plain data loaded from Assets/_Game/Config/economy.json.
    // Unity loads it with JsonUtility, the dotnet tests with System.Text.Json (IncludeFields).
    // Public fields only, arrays only (JsonUtility has no dictionaries).

    [Serializable]
    public class ShovelDef
    {
        public string id;
        public string nameDe;
        public string nameEn;
        public int perScoop;
        public float radius;
        public double cost;
    }

    [Serializable]
    public class ContainerDef
    {
        public string nameDe;
        public string nameEn;
        public int capacity;        // stones it holds (0 = from containerBaseCapacity * factor^level)
    }

    [Serializable]
    public class BranchDef
    {
        public string id;
        public string nameDe;
        public string nameEn;
    }

    [Serializable]
    public class SkillDef
    {
        public string id;
        public string branch;
        public int row;
        public int col;
        public string nameDe;
        public string nameEn;
        public int max;
        public double baseCost;
        public double factor;
        public double[] costs;      // explicit cost per level; overrides baseCost*factor^level when present
        public string[] requires;
        public bool planned;        // shown in the tree, not for sale yet (its effect is not built)

        public double CostForLevel(int currentLevel)
        {
            if (costs != null && costs.Length > 0)
                return currentLevel < costs.Length ? costs[currentLevel] : double.PositiveInfinity;
            return baseCost * Math.Pow(factor, currentLevel);
        }
    }

    /// <summary>Game modes (plan 20 L10): hard pays less, a contract asks for most of the mountain within a play time.</summary>
    [Serializable]
    public class ModeConfig
    {
        public double hardIncome = 0.7;          // all income × this in hard mode
        public double contractSeconds = 10800;   // 3 h of play
        public double contractGoal = 0.95;       // share of the mountain to remove
    }

    /// <summary>One picture on the reels of the slot machine "Steinreich" (plan 18 Pausenraum).</summary>
    [Serializable]
    public class SlotSymbolDef
    {
        public string id;
        public string nameDe;
        public string nameEn;
        public int weight;      // stops per reel (all three reels are the same)
        public double pay3;     // three in a row: multiple of the bet
        public double pay2;     // the first two reels match (the third does not): multiple of the bet
    }

    /// <summary>The slot machine in the site office: honest odds, played with the works' real money.</summary>
    [Serializable]
    public class SlotConfig
    {
        public string nameDe;
        public string nameEn;
        public SlotSymbolDef[] symbols = new SlotSymbolDef[0];
        public string wildId;   // the diamond: one or two anywhere pay something, three is the jackpot
        public double oneWild;
        public double twoWild;
        public double[] bets = new double[0];
    }

    /// <summary>A rarer stone sort (plan 16 step 3.1): chance per hand-dug stone and its value multiplier.</summary>
    [Serializable]
    public class StoneSortDef
    {
        public string id;
        public string nameDe;
        public string nameEn;
        public double chance;
        public double mult;
    }

    [Serializable]
    public class PriceMultiplierDef
    {
        public string skill;
        public double perLevel;
    }

    [Serializable]
    public class StationDef
    {
        public string id;
        public string nameDe;
        public string nameEn;
        public double factor;          // value multiplier for every stone it processes
        public double rate;            // stones per second at level 0
        public double cost;
        public string requires;        // "belt" = the first hopper, else the station type that must stand first
    }

    [Serializable]
    public class MachineDef
    {
        public string id;
        public string nameDe;
        public string nameEn;
        public double rate;
        public float reach;
        public double cost;
        public string techRequires;    // machine id whose tech must be level 1 first ("" = none)
        public int shovelRequires;     // shovel level needed first (the first machine comes after the spade)
        public string TechSkillId => "tech_" + id;
    }

    [Serializable]
    public class JunkDef
    {
        public string id;
        public string nameDe;
        public string nameEn;
        public double value;
        public double weight;
    }

    [Serializable]
    public class FindDef
    {
        public string id;
        public string nameDe;
        public string nameEn;
        public double mult;
    }

    [Serializable]
    public class MilestoneDef
    {
        public double fraction;
        public double reward;
    }

    [Serializable]
    public class EconomyConfig
    {
        public int version;
        public double basePrice;
        public int pebblesPerMeter;
        public float reposeHeight;
        public float digCooldown;
        public float digCooldownFactorPerPow;
        public float baseReach;
        public ShovelDef[] shovels;
        public int containerBaseCapacity;
        public double containerCapacityFactor;
        public ContainerDef[] containers;
        public BranchDef[] branches;
        public SkillDef[] skills;
        public PriceMultiplierDef[] priceMultipliers;
        public double siebMultiplier;
        public StoneSortDef[] sorts = new StoneSortDef[0];   // rare sorts among hand-dug stones (spec 12 part E)
        public SlotConfig slots;                             // slot machine "Steinreich" (null = none)
        public ModeConfig modes = new ModeConfig();
        public double handBonusPerLevel;
        public double bulkBonusPerLevel;
        public double bulkThreshold;
        public float walkSpeed;
        public float walkPerShoes;
        public float sprintMultiplier;
        public float sprintPerLevel;
        public float jumpVelocity;
        public float jumpPerLevel;
        public MachineDef[] machines;
        public double machineCostFactor;
        public double offlineHoursPerLevel;
        public double sectorRewardShare;     // clearing a field pays this share of its pebbles' base value
        public double prestigeBase;          // lifetime earnings for the first reputation star (stars = sqrt(earned / base))
        public double prestigeBonusPerStar;  // income bonus per star
        public int techMaxLevel;
        public double techCostMultiplier;
        public double techCostFactor;
        public double techBonusPerLevel;
        public double junkChance;
        public JunkDef[] junk;
        public FindDef[] finds;
        public int yardFinds;
        public double yardFindValue;
        public int mountainFinds;
        public double mountainFindValue;
        public double diamondValue;
        public MilestoneDef[] milestones;
        public float glitterMinSeconds;
        public float glitterMaxSeconds;
        public float glitterLifetime;
        public float rushSeconds;
        public double rushMultiplier;
        public double critChancePerLevel;
        public float magnetBaseInterval;
        public float magnetRadiusBase;
        public float magnetRadiusPerLevel;
        public float detectorRangeBase;
        public float detectorRangePerLevel;
        public double treasureBonusPerLevel;
        public double junkDealerPerLevel;
        public double truckBase;
        public double truckPerLevel;
        public double truckMax;
        public double crewBonusPerLevel;
        public double boomReachPerLevel;
        // conveyor belts (#24): a hopper at the mountain foot, a belt on trestles to the silo
        public double beltCost = 25;
        public double beltCostFactor = 1.6;
        public float beltFeedRadius = 11f;      // machines this close to a hopper deliver over the belt (full price)
        public float beltMaxLength = 75f;
        public float beltSpeed = 1.6f;          // m/s, also how long sold stones take to reach the silo
        public int beltMax = 24;
        // processing chain (docs/plan/11_VERARBEITUNG.md)
        public StationDef[] stations = new StationDef[0];
        public double stationCostFactor = 1.35;
        public double stationUpgradeShare = 0.6;
        public double stationUpgradeFactor = 2.2;
        public double stationRateFactor = 1.6;
        public int stationMaxLevel = 8;
        public double stationBufferSeconds = 20;   // a station's feed bunker holds this many seconds of work
        // machine bins: a machine digs into its own bin; full = it stops until unloaded (E) or a belt takes it
        public float machineBinSeconds = 40f;
        public int machineBinMin = 12;
        public double binBonusPerLevel = 0.5;   // skill "truck" (big skips): +50 % bin per level
        // overhead crane: empties the fullest skip without a belt every cycle into the silo
        public double craneCost = 40000;
        public double craneCostFactor = 4;
        public int craneLoad = 300;             // stones per cycle at level 1, doubles per level
        public float craneCycle = 16f;
        public int craneMaxLevel = 5;
        // drivable wheel loader in the yard: bought once with money, digs into its own big bucket
        public double loaderCost = 2500;
        public int loaderBucket = 1200;         // stones per bucket at least ...
        public int loaderBucketPerBin = 12;     // ... or this many hand buckets, whatever is bigger
        public float loaderDigRate = 420f;      // stones per second while pushing into gravel at full speed
        public float craneMaxZ = 38f;           // the bridge works over the yard and the mountain foot (higher up the pile is in the way)

        public StationDef Station(string id)
        {
            if (stations != null) foreach (var s in stations) if (s.id == id) return s;
            return null;
        }

        public MachineDef Machine(string id)
        {
            if (machines != null) foreach (var m in machines) if (m.id == id) return m;
            return null;
        }

        /// <summary>
        /// Adds one technology skill per machine type to the automation branch (cost = machine price x techCostMultiplier,
        /// x techCostFactor per level). Idempotent; call once after loading.
        /// </summary>
        public void GenerateTechSkills()
        {
            if (machines == null) return;
            var list = new List<SkillDef>(skills ?? new SkillDef[0]);
            int row = 0;
            foreach (var m in machines)
            {
                if (list.Exists(x => x.id == m.TechSkillId)) { row++; continue; }
                list.Add(new SkillDef
                {
                    id = m.TechSkillId, branch = "auto", row = row++, col = 0,
                    nameDe = m.nameDe + "-Technik", nameEn = m.nameEn + " tech",
                    max = techMaxLevel, baseCost = m.cost * techCostMultiplier, factor = techCostFactor,
                    costs = new double[0],
                    requires = string.IsNullOrEmpty(m.techRequires) ? new string[0] : new[] { "tech_" + m.techRequires },
                });
            }
            skills = list.ToArray();
            _skillIndex = null;
        }

        [NonSerialized] Dictionary<string, SkillDef> _skillIndex;

        public SkillDef Skill(string id)
        {
            if (_skillIndex == null)
            {
                _skillIndex = new Dictionary<string, SkillDef>();
                foreach (var s in skills) _skillIndex[s.id] = s;
            }
            return _skillIndex.TryGetValue(id, out var d) ? d : null;
        }

        /// <summary>Checks the data for contradictions. Returns a list of problems (empty = ok).</summary>
        /// <summary>Stones the container of a given level holds (explicit capacity, else the old growth formula).</summary>
        public int ContainerCapacity(int level)
        {
            level = Math.Max(0, Math.Min(level, containers.Length - 1));
            if (containers[level].capacity > 0) return containers[level].capacity;
            return (int)Math.Round(containerBaseCapacity * Math.Pow(containerCapacityFactor, level));
        }

        public List<string> Validate()
        {
            var problems = new List<string>();
            if (basePrice <= 0) problems.Add("basePrice must be > 0");
            if (pebblesPerMeter <= 0) problems.Add("pebblesPerMeter must be > 0");
            if (slots != null && slots.symbols != null && slots.symbols.Length > 0)
            {
                foreach (var sy in slots.symbols)
                    if (sy.weight <= 0 || sy.pay3 < 0 || sy.pay2 < 0) problems.Add("slot symbol " + sy.id + ": weight must be > 0, pays >= 0");
                if (slots.bets == null || slots.bets.Length == 0) problems.Add("slots need bets");
                else for (int i = 0; i < slots.bets.Length; i++)
                    if (slots.bets[i] <= 0 || (i > 0 && slots.bets[i] <= slots.bets[i - 1])) problems.Add("slot bets must be > 0 and rising");
            }
            if (shovels == null || shovels.Length < 2) problems.Add("need at least 2 shovels");
            if (containers == null || containers.Length < 1) problems.Add("need containers");
            var ids = new HashSet<string>();
            var branchIds = new HashSet<string>();
            foreach (var b in branches ?? new BranchDef[0]) branchIds.Add(b.id);
            foreach (var s in skills ?? new SkillDef[0])
            {
                if (!ids.Add(s.id)) problems.Add("duplicate skill " + s.id);
                if (!branchIds.Contains(s.branch)) problems.Add($"skill {s.id}: unknown branch {s.branch}");
                if (s.max < 1) problems.Add($"skill {s.id}: max < 1");
                if (s.costs != null && s.costs.Length > 0 && s.costs.Length != s.max)
                    problems.Add($"skill {s.id}: costs has {s.costs.Length} entries, max is {s.max}");
            }
            foreach (var s in skills ?? new SkillDef[0])
                foreach (var r in s.requires ?? new string[0])
                    if (!ids.Contains(r)) problems.Add($"skill {s.id}: requires unknown {r}");
            var shov = Skill("shov");
            if (shov != null && shov.max != shovels.Length - 1) problems.Add("skill shov max must equal shovels-1");
            if (shov != null && shov.costs != null)
                for (int i = 0; i < shov.costs.Length && i + 1 < shovels.Length; i++)
                    if (Math.Abs(shov.costs[i] - shovels[i + 1].cost) > 1e-9)
                        problems.Add($"skill shov cost {i} differs from shovel {shovels[i + 1].id}");
            for (int i = 1; i < containers.Length; i++)
                if (ContainerCapacity(i) <= ContainerCapacity(i - 1)) problems.Add($"container {i} must hold more than container {i - 1}");
            var bin = Skill("bin");
            if (bin != null && bin.max != containers.Length - 1) problems.Add("skill bin max must equal containers-1");
            return problems;
        }
    }
}
