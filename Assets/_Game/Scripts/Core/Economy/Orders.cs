using System;

namespace KW.Core.Economy
{
    /// <summary>A delivery order from a customer (saved).</summary>
    [Serializable]
    public class OrderRecord
    {
        public int customer;      // index into Orders.Customers
        public long amount;       // pebbles to deliver
        public long baseline;     // delivered-counter when the order started
        public double reward;     // bonus on top of the normal sale price
        public float timeLeft;    // seconds
        public float duration;
        public bool active;
        public float cooldown;    // seconds until the next order arrives
        public int grade = -1;    // -1 = any pebbles; else a grain size (Grades.All) served from its stockpile
    }

    /// <summary>
    /// Short-term goals after the tutorial: customers order a number of pebbles within a time limit.
    /// The size follows the player's current pace (container, machines), so there is always a reachable
    /// target a few minutes away ("never longer than 3-5 minutes without a new goal").
    /// Everything that leaves the works counts: silo sales, radio sales and machine truck pickups.
    /// </summary>
    public static class Orders
    {
        public static readonly (string de, string en, string what, string whatEn)[] Customers =
        {
            ("Gartencenter Brandt", "Brandt Garden Centre", "für Zierwege", "for garden paths"),
            ("Baufirma Huber & Söhne", "Huber & Sons Construction", "für ein Fundament", "for a foundation"),
            ("Gemeinde Kiesbach", "Kiesbach Council", "für den Spielplatz", "for the playground"),
            ("Aquarium Wassermann", "Wassermann Aquariums", "für Becken-Grund", "for tank beds"),
            ("Bahnbau Nord", "Northern Railworks", "für Gleisschotter", "for track ballast"),
            ("Betonwerk Grau", "Grau Concrete", "für Beton", "for concrete"),
            ("Golfclub Grünfeld", "Greenfield Golf Club", "für Sandbunker", "for bunkers"),
            ("Familie Schmidt", "The Schmidt family", "für die Einfahrt", "for the driveway"),
        };

        public static long Delivered(GameState s) => s.stats.sold + s.stats.dugByMachines;

        /// <summary>Pebbles per second the player can roughly manage right now (hand + machines).</summary>
        public static double Pace(EconomyRules eco, Machines m)
        {
            double hand = eco.Capacity / 25.0;   // one container per ~25 s of digging and walking
            return Math.Max(0.4, hand + (m == null ? 0 : m.RatePerSecond));
        }

        public static void Start(GameState s, EconomyRules eco, Machines m, Random rng)
        {
            var o = s.order ?? (s.order = new OrderRecord());
            double pace = Pace(eco, m);
            float minutes = 2.5f + (float)rng.NextDouble() * 3f;
            long amount = (long)Math.Max(10, Math.Round(pace * minutes * 60 * (0.55 + rng.NextDouble() * 0.25)));
            amount = Nice(amount);
            o.customer = rng.Next(Customers.Length);
            o.grade = -1;
            double bonus = 0.6 + rng.NextDouble() * 0.4;
            // with the screening plant every other customer wants one grain size, taken from its stockpile
            if (s.Level("sieb") > 0 && rng.NextDouble() < 0.5)
            {
                o.grade = rng.Next(Grades.All.Length);
                amount = Nice(Math.Max(10, (long)(amount * Grades.All[o.grade].share * 1.6)));
                bonus *= o.grade == Grades.All.Length - 1 ? 4.0 : 2.2;
            }
            o.amount = amount;
            o.baseline = Delivered(s);
            o.reward = Math.Round(amount * eco.PricePerPebble * bonus + 0.5, 2);
            o.duration = o.timeLeft = minutes * 60f;
            o.active = true;
            o.cooldown = 0;
        }

        /// <summary>Rounds to a "nice" number (10, 25, 50, 120, 300 ...).</summary>
        public static long Nice(long v)
        {
            if (v < 50) return Math.Max(10, (v + 4) / 5 * 5);
            double p = Math.Pow(10, Math.Floor(Math.Log10(v)) - 1);
            return (long)(Math.Round(v / p) * p);
        }

        public static long Progress(GameState s)
        {
            var o = s.order;
            if (o == null) return 0;
            if (o.grade >= 0)
                return Math.Min(o.amount, s.gradeStock != null && o.grade < s.gradeStock.Length ? s.gradeStock[o.grade] : 0);
            return Math.Min(o.amount, Delivered(s) - o.baseline);
        }

        /// <summary>Advances the order. Returns +1 when it was completed (reward paid), -1 when it ran out, 0 otherwise.</summary>
        public static int Tick(GameState s, EconomyRules eco, Machines m, Random rng, float dt)
        {
            var o = s.order;
            if (o == null || !o.active)
            {
                if (o == null) { Start(s, eco, m, rng); return 0; }
                o.cooldown -= dt;
                if (o.cooldown <= 0) Start(s, eco, m, rng);
                return 0;
            }
            if (Progress(s) >= o.amount)
            {
                if (o.grade >= 0) s.gradeStock[o.grade] -= o.amount;   // loaded from the stockpile
                eco.Earn(o.reward);
                s.stats.ordersDone++;
                o.active = false;
                o.cooldown = 6f;
                return 1;
            }
            o.timeLeft -= dt;
            if (o.timeLeft <= 0)
            {
                o.active = false;
                o.cooldown = 4f;
                return -1;
            }
            return 0;
        }
    }
}
