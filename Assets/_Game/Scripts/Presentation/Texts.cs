using System;
using System.Globalization;
using KW.Core.Config;

namespace KW.Presentation
{
    /// <summary>
    /// All player-facing text and number formats in one place (German first; English follows with #45).
    /// Number formats never use CurrentCulture (would differ per machine).
    /// </summary>
    public static class Texts
    {
        public static bool English;
        static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
        static readonly CultureInfo En = CultureInfo.GetCultureInfo("en-US");
        static CultureInfo C => English ? En : De;

        public static string Money(double v)
        {
            if (v < 1) return Math.Floor(v * 100 + 1e-6).ToString("0", C) + " ct";
            if (v < 100) return v.ToString("0.00", C) + " €";
            if (v < 1e6) return Math.Floor(v).ToString("#,0", C) + " €";
            return Big(v) + " €";
        }

        public static string Count(double v) => v < 1e6 ? Math.Floor(v).ToString("#,0", C) : Big(v);

        public static string Big(double v)
        {
            string[] de = { "Mio.", "Mrd.", "Bio." }, en = { "M", "B", "T" };
            int k = -1;
            while (v >= 1e6 && k < 2) { v /= 1000; k++; }
            v /= 1000;
            if (k < 0) return v.ToString("0", C);
            return v.ToString(v < 10 ? "0.00" : v < 100 ? "0.0" : "0", C) + " " + (English ? en[k] : de[k]);
        }

        public static string Percent(double frac, int decimals) =>
            (frac * 100).ToString("0." + new string('0', decimals), C) + " %";

        public static string Name(SkillDef s) => English ? s.nameEn : s.nameDe;
        public static string Name(ShovelDef s) => English ? s.nameEn : s.nameDe;
        public static string Name(ContainerDef s) => English ? s.nameEn : s.nameDe;
        public static string Name(BranchDef s) => English ? s.nameEn : s.nameDe;

        /// <summary>What the next level of a skill does.</summary>
        public static string Effect(EconomyConfig cfg, string id, int nextLevel)
        {
            switch (id)
            {
                case "shov":
                    if (nextLevel >= cfg.shovels.Length) return "Beste Schaufel";
                    var s = cfg.shovels[nextLevel];
                    return $"{Name(s)}: {s.perScoop} Kiesel pro Stich";
                case "bin":
                    if (nextLevel >= cfg.containers.Length) return "Größter Behälter";
                    int cap = (int)Math.Round(cfg.containerBaseCapacity * Math.Pow(cfg.containerCapacityFactor, nextLevel));
                    return $"{Name(cfg.containers[nextLevel])}: fasst {Count(cap)}";
                case "pow": return $"Graben {Math.Round(100 / Math.Pow(0.85, nextLevel) - 100)} % schneller";
                case "reach": return $"Reichweite {cfg.baseReach + nextLevel:0.#} m";
                case "wide": return $"Schaufel {15 * nextLevel} % breiter";
                case "hand": return $"Selbst gegrabener Kies +{20 * nextLevel} % wert";
                case "crit": return $"{5 * nextLevel} % Chance auf doppelte Ladung";
                case "shoes": return $"Laufen {15 * nextLevel} % schneller";
                case "jump": return $"Springen {15 * nextLevel} % höher";
                case "sprint": return $"Rennen {10 * nextLevel} % schneller";
                case "magnet": return "Zieht Kiesel in den Behälter (bald)";
                case "pockets": return "Kram braucht keinen Platz (bald)";
                case "radio": return "Taste Q verkauft von überall (bald)";
                case "trade": return $"Grundpreis +{25 * nextLevel} %";
                case "sieb": return "Jeder Kiesel doppelt so viel wert";
                case "silo": return $"Kiesel +{10 * nextLevel} % wert";
                case "shake": return $"Kiesel +{50 * nextLevel} % wert";
                case "wash": return $"Kiesel +{25 * nextLevel} % wert";
                case "press": return $"Steinblöcke: +{30 * nextLevel} % Wert";
                case "polish": return $"Edelkies: +{20 * nextLevel} % Wert";
                case "market": return $"Alle Preise +{10 * nextLevel} %";
                case "bulk": return $"Voller Behälter: +{5 * nextLevel} % Bonus";
                default: return "Kommt mit den Maschinen (M3/M4)";
            }
        }

        /// <summary>Skills whose effect is already wired into the vertical slice.</summary>
        public static bool IsActiveInSlice(string id) =>
            id is "shov" or "bin" or "pow" or "reach" or "wide" or "hand" or "shoes" or "jump" or "sprint"
                or "trade" or "sieb" or "silo" or "shake" or "wash" or "press" or "polish" or "market" or "bulk";
    }
}
