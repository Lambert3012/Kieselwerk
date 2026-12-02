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
            (frac * 100).ToString("0." + new string('0', decimals), C) + (English ? "%" : " %");

        public static string Name(SkillDef s) => English ? s.nameEn : s.nameDe;
        public static string Name(ShovelDef s) => English ? s.nameEn : s.nameDe;
        public static string Name(ContainerDef s) => English ? s.nameEn : s.nameDe;
        public static string Name(BranchDef s) => English ? s.nameEn : s.nameDe;
        public static string Name(MachineDef s) => English ? s.nameEn : s.nameDe;

        public static string Rate(double perSecond) => perSecond < 10 ? perSecond.ToString("0.0#", C) : Count(perSecond);
        public static string Meters(float m) => m.ToString("0.#", C) + " m";

        public static string L(string de, string en) => English ? en : de;

        /// <summary>What the next level of a skill does.</summary>
        public static string Effect(EconomyConfig cfg, string id, int nextLevel)
        {
            int n = nextLevel;
            switch (id)
            {
                case "shov":
                    if (n >= cfg.shovels.Length) return L("Beste Schaufel", "Best shovel");
                    var s = cfg.shovels[n];
                    return L($"{Name(s)}: {s.perScoop} Steine pro Griff", $"{Name(s)}: {s.perScoop} pebbles per scoop");
                case "bin":
                    if (n >= cfg.containers.Length) return L("Größter Behälter", "Biggest container");
                    int cap = cfg.ContainerCapacity(n);
                    return L($"{Name(cfg.containers[n])}: fasst {Count(cap)}", $"{Name(cfg.containers[n])}: holds {Count(cap)}");
                case "pow": { var v = Math.Round(100 / Math.Pow(0.85, n) - 100); return L($"Graben {v} % schneller", $"Dig {v}% faster"); }
                case "reach": { var v = (cfg.baseReach + n).ToString("0.#", C); return L($"Reichweite {v} m", $"Reach {v} m"); }
                case "wide": return L($"Schaufel {15 * n} % breiter", $"Shovel {15 * n}% wider");
                case "hand": return L($"Selbst gegrabener Kies +{cfg.handBonusPerLevel * 100 * n:0} % wert", $"Hand-dug gravel +{cfg.handBonusPerLevel * 100 * n:0}% value");
                case "crit": return L($"{5 * n} % Chance auf doppelte Ladung", $"{5 * n}% chance of a double load");
                case "shoes": return L($"Laufen {15 * n} % schneller", $"Walk {15 * n}% faster");
                case "jump": return L($"Springen {15 * n} % höher", $"Jump {15 * n}% higher");
                case "sprint": return L($"Rennen {10 * n} % schneller", $"Run {10 * n}% faster");
                case "magnet": return L($"Zieht alle {(cfg.magnetBaseInterval / (1 + 0.3 * n)).ToString("0.#", C)} s Steine in den Behälter", $"Pulls pebbles into your container every {(cfg.magnetBaseInterval / (1 + 0.3 * n)).ToString("0.#", C)} s");
                case "pockets": return L("Kram braucht keinen Platz im Behälter", "Junk takes no space in the container");
                case "radio": return L($"Taste {UI.InputGlyphs.Name("Q")} verkauft von überall", $"Press {UI.InputGlyphs.Name("Q")} to sell from anywhere");
                case "truck": return L($"Maschinen-Mulden fassen +{cfg.binBonusPerLevel * n * 100:0} %", $"Machine skips hold +{cfg.binBonusPerLevel * n * 100:0}%");
                case "crew": return L($"Alle Maschinen +{cfg.crewBonusPerLevel * 100 * n:0} % schneller", $"All machines +{cfg.crewBonusPerLevel * 100 * n:0}% faster");
                case "disp": return L("Maschinen ohne Kies fahren selbst zum nächsten Trichter mit Kies", "Machines without gravel drive to the nearest hopper with gravel by themselves");
                case "mR": return L($"Maschinen-Reichweite +{cfg.boomReachPerLevel * 100 * n:0} %", $"Machine reach +{cfg.boomReachPerLevel * 100 * n:0}%");
                case "det": return L($"Piept bei Funden im Umkreis von {cfg.detectorRangeBase + cfg.detectorRangePerLevel * n:0} m", $"Beeps near finds within {cfg.detectorRangeBase + cfg.detectorRangePerLevel * n:0} m");
                case "treasure": return L($"Funde +{cfg.treasureBonusPerLevel * 100 * n:0} % wert", $"Finds worth +{cfg.treasureBonusPerLevel * 100 * n:0}%");
                case "glitter": return L($"Glitzerkiesel erscheinen öfter (Stufe {n})", $"Glitter pebbles appear more often (level {n})");
                case "junkV": return L($"Kram +{cfg.junkDealerPerLevel * 100 * n:0} % wert", $"Junk worth +{cfg.junkDealerPerLevel * 100 * n:0}%");
                case "sorter": return L("Sortiert Kram automatisch beim Verkaufen", "Sorts junk automatically when selling");
                case "trade": return L($"Grundpreis +{25 * n} %", $"Base price +{25 * n}%");
                case "sieb": return L("Jeder Stein doppelt so viel wert", "Every pebble worth double");
                case "silo": return L($"Steine +{10 * n} % wert", $"Pebbles +{10 * n}% value");
                case "shake": return L($"Steine +{50 * n} % wert", $"Pebbles +{50 * n}% value");
                case "wash": return L($"Steine +{25 * n} % wert", $"Pebbles +{25 * n}% value");
                case "press": return L($"Steinblöcke: +{30 * n} % Wert", $"Stone blocks: +{30 * n}% value");
                case "polish": return L($"Edelkies: +{20 * n} % Wert", $"Polished gravel: +{20 * n}% value");
                case "market": return L($"Alle Preise +{10 * n} %", $"All prices +{10 * n}%");
                case "drone": return L("Eine Drohne holt freiliegende Funde und bringt sie dir", "A drone fetches finds lying in the open and brings them to you");
                case "dowse": { int r = 4 - Math.Min(3, Math.Max(1, n)); int w = 2 * r + 1; return L($"Feldkarte (M): Suchgebiet {w}×{w} Felder, in dem der Diamant liegt", $"Field map (M): a {w}×{w} search area that holds the diamond"); }
                case "bspd":
                    if (n >= 1 && n <= 3) return L($"Band-Stufe {KW.Core.Economy.BeltNetwork.StageName(n)} bauen: schneller, {(n >= 2 ? (n == 2 ? "2 Spuren" : "3 Spuren") : "dichter")}", $"Build belt stage {KW.Core.Economy.BeltNetwork.StageName(n)}: faster, {(n >= 2 ? (n == 2 ? "2 lanes" : "3 lanes") : "denser")}");
                    return L("Alle Bänder 15 % schneller", "All belts 15% faster");
                case "bulk": return L($"Voller Behälter: +{5 * n} % Bonus", $"Full container: +{5 * n}% bonus");
                default:
                    if (id.StartsWith("tech_"))
                        return L($"Maschine +{cfg.techBonusPerLevel * 100 * n:0} % schneller · ab Stufe 2: Ausbau II, ab 5: Ausbau III (U an der Maschine)",
                                 $"Machine +{cfg.techBonusPerLevel * 100 * n:0}% faster · level 2 unlocks upgrade II, level 5 upgrade III (U at the machine)");
                    return L("Kommt in einem späteren Ausbau", "Arrives in a later update");
            }
        }

        /// <summary>Second prompt line at a machine: what it does now (or why it waits), skip and stones dug.</summary>
        public static string MachineInfo(KW.Core.Economy.MachineState st, bool onBelt, long stock, long cap, long dug)
        {
            string skip = L($"Mulde {Count(stock)} / {Count(cap)}", $"skip {Count(stock)} / {Count(cap)}");
            string total = L($"{Count(dug)} gegraben", $"{Count(dug)} dug");
            switch (st)
            {
                case KW.Core.Economy.MachineState.ShuttleOut: return L("pendelt: gräbt draußen", "shuttling: digging out there") + " · " + skip;
                case KW.Core.Economy.MachineState.ShuttleBack: return L("pendelt: fährt zum Trichter", "shuttling: driving to the hopper") + " · " + skip;
                case KW.Core.Economy.MachineState.SkipFull: return L("Mulde voll · E leeren oder Förderband bauen", "skip full · E to empty or build a belt");
                case KW.Core.Economy.MachineState.BeltJammed: return L("wartet: Trichter voll · Band ausbauen (U)", "waiting: hopper full · upgrade the belt (U)") + " · " + skip;
                case KW.Core.Economy.MachineState.NoGravel: return L("steht: kein Kies in Reichweite · umsetzen (R)", "idle: no gravel in reach · move it (R)") + " · " + total;
                default:
                    return (onBelt ? L("gräbt · liefert übers Band", "digging · delivers by belt") : L("gräbt in die Mulde", "digging into the skip") + " · " + skip) + " · " + total;
            }
        }

        /// <summary>Short state word for the "empty the skip" prompt (the skip count is in the first line already).</summary>
        public static string MachineStateShort(KW.Core.Economy.MachineState st)
        {
            switch (st)
            {
                case KW.Core.Economy.MachineState.SkipFull: return L("Mulde voll – steht still", "skip full – stopped");
                case KW.Core.Economy.MachineState.NoGravel: return L("kein Kies in Reichweite", "no gravel in reach");
                case KW.Core.Economy.MachineState.BeltJammed: return L("Trichter voll", "hopper full");
                case KW.Core.Economy.MachineState.ShuttleOut:
                case KW.Core.Economy.MachineState.ShuttleBack: return L("pendelt", "shuttling");
                default: return L("gräbt", "digging");
            }
        }

        /// <summary>Fleet summary: "6 graben · 2 pendeln · 1 Mulde voll" (only the states that occur).</summary>
        /// <summary>Block F: what a machine type is good at (fleet card before the first one is bought).</summary>
        public static string MachineRole(string type)
        {
            switch (type)
            {
                case "vac": return L("Rolle: stark auf flachem Kies ×1,6 · am Hang ×0,6", "Role: strong on flat gravel ×1.6 · on slopes ×0.6");
                case "mini":
                case "bag":
                case "big": return L("Rolle: löst Hänge ×1,5 · auf flachem Grund ×0,75", "Role: loosens slopes ×1.5 · on flat ground ×0.75");
                default: return "";
            }
        }

        public static string FleetStates(int[] n)
        {
            var parts = new System.Collections.Generic.List<string>();
            void Add(KW.Core.Economy.MachineState st, string de, string en) { int k = n[(int)st]; if (k > 0) parts.Add(k + " " + L(de, en)); }
            Add(KW.Core.Economy.MachineState.Digging, n[0] == 1 ? "gräbt" : "graben", "digging");
            int sh = n[(int)KW.Core.Economy.MachineState.ShuttleOut] + n[(int)KW.Core.Economy.MachineState.ShuttleBack];
            if (sh > 0) parts.Add(sh + " " + L(sh == 1 ? "pendelt" : "pendeln", "shuttling"));
            bool oneFull = n[(int)KW.Core.Economy.MachineState.SkipFull] == 1;
            Add(KW.Core.Economy.MachineState.SkipFull, oneFull ? "Mulde voll" : "Mulden voll", oneFull ? "skip full" : "skips full");
            Add(KW.Core.Economy.MachineState.BeltJammed, "am vollen Trichter", "at a full hopper");
            Add(KW.Core.Economy.MachineState.NoGravel, "ohne Kies", "without gravel");
            return string.Join(" · ", parts);
        }

        /// <summary>Skills whose effect is already wired into the vertical slice.</summary>
        public static bool IsActiveInSlice(string id) =>
            id is "shov" or "bin" or "pow" or "reach" or "wide" or "hand" or "shoes" or "jump" or "sprint"
                or "trade" or "sieb" or "silo" or "shake" or "wash" or "press" or "polish" or "market" or "bulk"
                or "crit" or "magnet" or "pockets" or "radio" or "det" or "treasure" or "glitter" or "junkV" or "sorter"
                or "truck" or "crew" or "disp" or "mR" or "bspd" or "dowse" or "drone" || id.StartsWith("tech_");
    }
}
