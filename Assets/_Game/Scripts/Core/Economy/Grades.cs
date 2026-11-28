using System;

namespace KW.Core.Economy
{
    /// <summary>
    /// Grain sizes the screening plant (skill "sieb") separates every sale into. Purely the visible side of the sieve:
    /// prices stay as configured (siebMultiplier); the shares decide how fast the four stockpiles at the silo grow.
    /// </summary>
    public static class Grades
    {
        public static readonly (string de, string en, double share)[] All =
        {
            ("Sand", "Sand", 0.42),
            ("Feinkies", "Fine gravel", 0.31),
            ("Grobkies", "Coarse gravel", 0.21),
            ("Zierkiesel", "Decorative pebbles", 0.06),
        };

        /// <summary>
        /// Splits n pebbles exactly (sum = n) and adds them to the stock. A fractional carry per grade keeps the
        /// long-run shares exact even for small sales (10 pebbles still yield a decorative pebble every second sale).
        /// </summary>
        public static long[] Split(GameState s, long n)
        {
            int g = All.Length;
            if (s.gradeStock == null || s.gradeStock.Length != g) s.gradeStock = new long[g];
            if (s.gradeCarry == null || s.gradeCarry.Length != g) s.gradeCarry = new double[g];
            var parts = new long[g];
            long sum = 0;
            for (int i = 0; i < g; i++)
            {
                s.gradeCarry[i] += n * All[i].share;
                parts[i] = (long)Math.Floor(s.gradeCarry[i]);
                s.gradeCarry[i] -= parts[i];
                sum += parts[i];
            }
            // rounding can leave a pebble or two over (or short): give / take them where the carry is largest / smallest
            while (sum < n)
            {
                int best = 0;
                for (int i = 1; i < g; i++) if (s.gradeCarry[i] > s.gradeCarry[best]) best = i;
                parts[best]++; s.gradeCarry[best] -= 1; sum++;
            }
            while (sum > n)
            {
                int worst = -1;
                for (int i = 0; i < g; i++) if (parts[i] > 0 && (worst < 0 || s.gradeCarry[i] < s.gradeCarry[worst])) worst = i;
                parts[worst]--; s.gradeCarry[worst] += 1; sum--;
            }
            for (int i = 0; i < g; i++) s.gradeStock[i] += parts[i];
            return parts;
        }
    }
}
