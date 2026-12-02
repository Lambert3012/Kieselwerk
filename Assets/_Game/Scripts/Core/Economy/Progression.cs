using System;
using System.Collections.Generic;
using KW.Core.Config;

namespace KW.Core.Economy
{
    /// <summary>Progress that survives selling the works (prestige): reputation stars, resets, achievements.</summary>
    [Serializable]
    public class Meta
    {
        public int stars;                 // claimed reputation stars (each = +prestigeBonusPerStar income)
        public int prestiges;             // how often the works were sold
        public double bestRunEarned;
        public List<string> achievements = new List<string>();
        public List<AlbumEntry> album = new List<AlbumEntry>();   // pebble book (plan 18), survives selling the works
    }

    /// <summary>
    /// Selling the works: lifetime earnings give reputation stars (sqrt curve), the new run starts from scratch
    /// but every star raises all income. Lifetime statistics and achievements stay.
    /// </summary>
    public static class Prestige
    {
        public static int TotalStars(EconomyConfig c, GameState s) =>
            c.prestigeBase <= 0 ? 0 : (int)Math.Floor(Math.Sqrt(Math.Max(0, s.stats.earned) / c.prestigeBase));

        public static int Pending(EconomyConfig c, GameState s) => Math.Max(0, TotalStars(c, s) - s.meta.stars);

        /// <summary>Lifetime earnings needed for the next star.</summary>
        public static double NextStarAt(EconomyConfig c, GameState s)
        {
            int n = TotalStars(c, s) + 1;
            return c.prestigeBase * n * n;
        }

        public static double Multiplier(EconomyConfig c, int stars) => 1 + c.prestigeBonusPerStar * stars;

        /// <summary>The state of the next run (call only with Pending &gt; 0).</summary>
        public static GameState Reset(EconomyConfig c, GameState s)
        {
            var n = new GameState
            {
                meta = s.meta ?? new Meta(),
                stats = s.stats ?? new Stats(),
                goal = s.goal,                         // the tutorial jobs are not repeated
            };
            n.meta.stars = Math.Max(n.meta.stars, TotalStars(c, s));
            n.meta.prestiges++;
            n.meta.bestRunEarned = Math.Max(n.meta.bestRunEarned, s.stats.runEarned);
            n.stats.runEarned = 0;
            return n;
        }
    }

    public sealed class AchievementDef
    {
        public string Id, De, En, DescDe, DescEn;
        public double Goal;
        public Func<GameState, double, double> Value;    // state, share of the mountain removed -> current value
    }

    /// <summary>Achievements (ids are stable: they will map 1:1 to Steam achievements).</summary>
    public static class Achievements
    {
        static AchievementDef A(string id, string de, string en, string dDe, string dEn, double goal, Func<GameState, double, double> v) =>
            new AchievementDef { Id = id, De = de, En = en, DescDe = dDe, DescEn = dEn, Goal = goal, Value = v };

        static double Dug(GameState s) => s.stats.dugByHand + s.stats.dugByMachines;
        static int Types(GameState s)
        {
            var t = new HashSet<string>();
            foreach (var m in s.machines) t.Add(m.type);
            return t.Count;
        }

        public static readonly AchievementDef[] All =
        {
            A("first_pebble", "Der erste Stein", "The first pebble", "Grabe einen Stein.", "Dig one pebble.", 1, (s, r) => Dug(s)),
            A("dig_1k", "Schaufelschwinger", "Shovel swinger", "Grabe 1.000 Steine.", "Dig 1,000 pebbles.", 1e3, (s, r) => Dug(s)),
            A("dig_100k", "Kieslaster", "Gravel hauler", "Grabe 100.000 Steine.", "Dig 100,000 pebbles.", 1e5, (s, r) => Dug(s)),
            A("dig_10m", "Bergversetzer", "Mountain mover", "Grabe 1 Million Steine.", "Dig 1 million stones.", 1e6, (s, r) => Dug(s)),
            A("sell_100", "Stammkunde", "Regular", "Verkaufe 100-mal am Silo.", "Sell at the silo 100 times.", 100, (s, r) => s.stats.sales),
            A("earn_10", "Taschengeld", "Pocket money", "Verdiene 10 €.", "Earn 10 €.", 10, (s, r) => s.stats.earned),
            A("earn_1k", "Kleinunternehmer", "Small business", "Verdiene 1.000 €.", "Earn 1,000 €.", 1e3, (s, r) => s.stats.earned),
            A("earn_100k", "Kiesbaron", "Gravel baron", "Verdiene 100.000 €.", "Earn 100,000 €.", 1e5, (s, r) => s.stats.earned),
            A("earn_10m", "Kiesmagnat", "Gravel tycoon", "Verdiene 10 Millionen €.", "Earn 10 million €.", 1e7, (s, r) => s.stats.earned),
            A("earn_1b", "Milliardenberg", "Billion-euro mountain", "Verdiene eine Milliarde €.", "Earn one billion €.", 1e9, (s, r) => s.stats.earned),
            A("machine_1", "Feierabend für die Hände", "Hands off", "Stelle deine erste Maschine auf.", "Place your first machine.", 1, (s, r) => s.machines.Count),
            A("machine_10", "Fuhrpark", "Fleet", "Betreibe 10 Maschinen gleichzeitig.", "Run 10 machines at once.", 10, (s, r) => s.machines.Count),
            A("machine_50", "Großbaustelle", "Megaproject", "Betreibe 50 Maschinen gleichzeitig.", "Run 50 machines at once.", 50, (s, r) => s.machines.Count),
            A("all_types", "Komplette Sammlung", "Full collection", "Betreibe jede Maschinenart.", "Run every kind of machine.", 10, (s, r) => Types(s)),
            A("machine_dug_1m", "Die Maschinen machen das", "The machines do it", "Maschinen graben 1 Million Steine.", "Machines dig 1 million pebbles.", 1e6, (s, r) => s.stats.dugByMachines),
            A("finds_10", "Schatzsucher", "Treasure hunter", "Finde 10 Fundstücke.", "Pick up 10 finds.", 10, (s, r) => s.stats.findsFound),
            A("finds_50", "Museumsreif", "Museum piece", "Finde 50 Fundstücke.", "Pick up 50 finds.", 50, (s, r) => s.stats.findsFound),
            A("glitter_5", "Glitzerjäger", "Glitter hunter", "Fange 5 Glitzerkiesel.", "Catch 5 glitter pebbles.", 5, (s, r) => s.stats.glitterCaught),
            A("junk_100", "Aufräumer", "Tidy-upper", "Sortiere 100 Teile Kram.", "Sort 100 pieces of junk.", 100, (s, r) => s.stats.junkSorted),
            A("mountain_1", "Delle im Berg", "A dent in the mountain", "Trage 1 % des Bergs ab.", "Remove 1% of the mountain.", 0.01, (s, r) => r),
            A("mountain_10", "Ein Zehntel", "One tenth", "Trage 10 % des Bergs ab.", "Remove 10% of the mountain.", 0.1, (s, r) => r),
            A("mountain_50", "Halber Berg", "Half a mountain", "Trage die Hälfte des Bergs ab.", "Remove half of the mountain.", 0.5, (s, r) => r),
            A("mountain_100", "Flachland", "Flatland", "Trage den ganzen Berg ab.", "Remove the whole mountain.", 0.999999, (s, r) => r),
            A("sector_1", "Feld geräumt", "Field cleared", "Räume ein Feld des Bergs.", "Clear a field of the mountain.", 1, (s, r) => s.sectorsDone.Count),
            A("sector_25", "Flurbereinigung", "Land consolidation", "Räume 25 Felder.", "Clear 25 fields.", 25, (s, r) => s.sectorsDone.Count),
            A("sector_100", "Landvermesser", "Surveyor", "Räume 100 Felder.", "Clear 100 fields.", 100, (s, r) => s.sectorsDone.Count),
            A("orders_1", "Pünktlich geliefert", "Delivered on time", "Erfülle einen Lieferauftrag.", "Complete a delivery order.", 1, (s, r) => s.stats.ordersDone),
            A("orders_25", "Zuverlässiger Lieferant", "Reliable supplier", "Erfülle 25 Lieferaufträge.", "Complete 25 delivery orders.", 25, (s, r) => s.stats.ordersDone),
            A("diamond", "Der Diamant", "The diamond", "Finde den Diamanten.", "Find the diamond.", 2, (s, r) => s.diamondState),
            A("prestige_1", "Neuer Anfang", "Fresh start", "Verkaufe dein Kieswerk.", "Sell your gravel works.", 1, (s, r) => s.meta.prestiges),
            A("stars_25", "Guter Ruf", "Good reputation", "Sammle 25 Ruf-Sterne.", "Collect 25 reputation stars.", 25, (s, r) => s.meta.stars),
            A("hour_1", "Kiesliebhaber", "Gravel lover", "Spiele eine Stunde.", "Play for one hour.", 3600, (s, r) => s.stats.playSeconds),
            A("hour_10", "Kiesverrückt", "Gravel crazy", "Spiele zehn Stunden.", "Play for ten hours.", 36000, (s, r) => s.stats.playSeconds),
        };

        /// <summary>Unlocks every achievement whose goal is reached. Returns the new ones.</summary>
        public static List<AchievementDef> Check(GameState s, double removed)
        {
            var got = new List<AchievementDef>();
            if (s.meta == null) s.meta = new Meta();
            foreach (var a in All)
            {
                if (s.meta.achievements.Contains(a.Id)) continue;
                if (a.Value(s, removed) + 1e-12 >= a.Goal)
                {
                    s.meta.achievements.Add(a.Id);
                    got.Add(a);
                }
            }
            return got;
        }

        public static bool Has(GameState s, string id) => s.meta != null && s.meta.achievements.Contains(id);
    }
}
