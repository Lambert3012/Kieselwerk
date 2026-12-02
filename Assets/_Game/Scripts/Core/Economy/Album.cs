using System;
using System.Collections.Generic;

namespace KW.Core.Economy
{
    /// <summary>One page of the pebble book: how many of this sort the player picked by hand, and when the first.</summary>
    [Serializable]
    public class AlbumEntry
    {
        public string id;
        public int count;
        public double first;   // play seconds (lifetime) of the first find
    }

    /// <summary>
    /// "Kieselbuch" (plan 18 top 4): the ten pebble sorts of the loose bed as a collection album. Every stone picked by
    /// hand counts for its sort; the first of a sort is a moment. The seven everyday sorts complete = +10 % hand value,
    /// all ten (with quartz, agate, ammonite) = another +10 %. Kept across selling the works (Meta).
    /// </summary>
    public static class Album
    {
        /// <summary>Everyday sorts first, then the rare ones (same ids as the hero pebbles / textures).</summary>
        public static readonly string[] Ids = { "granit", "kalk", "sandstein", "basalt", "gneis", "flint", "schiefer", "quarz", "achat", "ammonit" };
        public const int Common = 7;
        public const double CommonBonus = 0.10, AllBonus = 0.10;

        static readonly string[] De = { "Granit-Kiesel", "Kalkstein", "Roter Sandstein", "Basalt", "Gebänderter Gneis", "Feuerstein", "Schiefer", "Milchquarz", "Achat", "Ammonit" };
        static readonly string[] En = { "Granite pebble", "Limestone", "Red sandstone", "Basalt", "Banded gneiss", "Flint", "Slate", "Milky quartz", "Agate", "Ammonite" };
        static readonly string[] InfoDe =
        {
            "Gesprenkelt aus Feldspat, Quarz und Glimmer – vom Fluss rund geschliffen.",
            "Hell und porig, aus Muschelschalen eines alten Meeres.",
            "Rost-rot von Eisen, in feinen Schichten abgelagert.",
            "Dunkle, erstarrte Lava mit kleinen Gasbläschen.",
            "Unter Druck gefaltet – die Bänder erzählen von Gebirgen.",
            "Glasig hart, weiße Rinde. Damit wurde einst Feuer geschlagen.",
            "Flach und glatt – perfekt zum Flitschen übers Wasser.",
            "Milchig weiß und glänzend. Selten im Flusskies.",
            "Gebänderte Ringe in Rot und Creme. Ein Schatz.",
            "Die Spirale eines Tieres, 180 Millionen Jahre alt.",
        };
        static readonly string[] InfoEn =
        {
            "Speckled with feldspar, quartz and mica – rounded by the river.",
            "Pale and porous, made of shells from an ancient sea.",
            "Rust red from iron, laid down in thin layers.",
            "Dark solidified lava with tiny gas bubbles.",
            "Folded under pressure – its bands tell of mountains.",
            "Glassy hard with a white rind. Once used to strike fire.",
            "Flat and smooth – perfect for skipping across water.",
            "Milky white and glossy. Rare in river gravel.",
            "Banded rings in red and cream. A treasure.",
            "The spiral of an animal, 180 million years old.",
        };

        public static int IndexOf(string id) => Array.IndexOf(Ids, id);
        public static bool IsRare(string id) => IndexOf(id) >= Common;
        public static string Name(string id, bool english) { int i = IndexOf(id); return i < 0 ? id : english ? En[i] : De[i]; }
        public static string Info(string id, bool english) { int i = IndexOf(id); return i < 0 ? "" : english ? InfoEn[i] : InfoDe[i]; }

        static List<AlbumEntry> Pages(GameState s)
        {
            s.meta ??= new Meta();
            s.meta.album ??= new List<AlbumEntry>();
            return s.meta.album;
        }

        public static AlbumEntry Entry(GameState s, string id)
        {
            foreach (var e in Pages(s)) if (e.id == id) return e;
            return null;
        }

        public static int Count(GameState s, string id) => Entry(s, id)?.count ?? 0;

        /// <summary>n stones of this sort were picked by hand. Returns true if it is the first ever of the sort.</summary>
        public static bool Collect(GameState s, string id, int n = 1)
        {
            if (n <= 0 || IndexOf(id) < 0) return false;
            var e = Entry(s, id);
            if (e != null) { e.count += n; return false; }
            Pages(s).Add(new AlbumEntry { id = id, count = n, first = s.stats != null ? s.stats.playSeconds : 0 });
            return true;
        }

        public static int Found(GameState s)
        {
            int n = 0;
            foreach (var id in Ids) if (Count(s, id) > 0) n++;
            return n;
        }

        public static bool CommonComplete(GameState s)
        {
            for (int i = 0; i < Common; i++) if (Count(s, Ids[i]) <= 0) return false;
            return true;
        }

        public static bool AllComplete(GameState s) => Found(s) == Ids.Length;

        /// <summary>Extra hand value from completed pages.</summary>
        public static double Bonus(GameState s) => (CommonComplete(s) ? CommonBonus : 0) + (AllComplete(s) ? AllBonus : 0);
    }
}
