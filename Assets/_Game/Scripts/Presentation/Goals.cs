using System;
using KW.Core.Economy;

namespace KW.Presentation
{
    /// <summary>The first goals teach the loop without a tutorial text wall (dig, sell, buy, grow). Reward on completion.</summary>
    public static class Goals
    {
        public sealed class Goal
        {
            public string Title, Hint, TitleEn, HintEn;
            public double Reward;
            public Func<GameState, float> Progress;
        }

        public static readonly Goal[] All =
        {
            new Goal { Title = "Heb einen Stein auf", TitleEn = "Pick up a stone", HintEn = "Look at a stone and click it", Hint = "Einen Stein anschauen und anklicken", Reward = 0,
                       Progress = s => s.stats.dugByHand },
            new Goal { Title = "Verkauf ihn am Silo", TitleEn = "Sell it at the silo", HintEn = "The white silo on the right · press E there", Hint = "Das weiße Silo rechts im Hof · dort E drücken", Reward = 0.05,
                       Progress = s => s.stats.sales },
            new Goal { Title = "Kauf Hosentaschen", TitleEn = "Buy trouser pockets", HintEn = "T opens the skill tree · Body · Container", Hint = "T öffnet den Skilltree · Körper · Behälter", Reward = 0.1,
                       Progress = s => s.Level("bin") },
            new Goal { Title = "Kauf einen Eimer", TitleEn = "Buy a bucket", HintEn = "Ten stones per trip", Hint = "Zehn Steine pro Weg", Reward = 0.25,
                       Progress = s => s.Level("bin") / 2f },
            new Goal { Title = "Kauf die Sandschaufel", TitleEn = "Buy the sand shovel", HintEn = "Three stones per scoop", Hint = "Drei Steine pro Griff", Reward = 1,
                       Progress = s => s.Level("shov") },
            new Goal { Title = "Verdiene insgesamt 10 €", TitleEn = "Earn 10 € in total", HintEn = "Dig, sell, repeat", Hint = "Graben, verkaufen, wiederholen", Reward = 3,
                       Progress = s => (float)(s.stats.earned / 10) },
            new Goal { Title = "Kauf den Spaten", TitleEn = "Buy the spade", HintEn = "More pebbles per scoop", Hint = "Mehr Steine pro Griff", Reward = 5,
                       Progress = s => s.Level("shov") / 2f },
            new Goal { Title = "Stell einen Greifarm auf", TitleEn = "Place a grabber arm", HintEn = "T · Fleet · it digs on its own", Hint = "T · Fuhrpark · gräbt von allein", Reward = 3,
                       Progress = s => s.machines.Count },
            new Goal { Title = "Bau ein Förderband", TitleEn = "Build a conveyor belt", HintEn = "Hopper next to your machines · full price, no walking", Hint = "Trichter neben die Maschinen · voller Preis, kein Laufen", Reward = 8,
                       Progress = s => s.hoppers.Count },
            new Goal { Title = "Grab 1.000 Steine ab", TitleEn = "Dig up 1,000 pebbles", HintEn = "The foot of the mountain has plenty · careful, it slides", Hint = "Am Fuß des Bergs liegt genug · Vorsicht, er rutscht nach", Reward = 10,
                       Progress = s => s.stats.dugByHand / 1000f },
            new Goal { Title = "Verdiene insgesamt 100 €", TitleEn = "Earn 100 € in total", HintEn = "The dealer and the screen make every pebble worth more", Hint = "Händler und Sieb machen jeden Stein mehr wert", Reward = 25,
                       Progress = s => (float)(s.stats.earned / 100) },
            new Goal { Title = "Stell einen Backenbrecher auf", TitleEn = "Place a jaw crusher", HintEn = "Fleet · crushed stone is worth more", Hint = "Fuhrpark · Splitt ist mehr wert", Reward = 40,
                       Progress = s => s.stations.Exists(x => x.type == "crusher") ? 1 : 0 },
            new Goal { Title = "Lenk ein Band in den Brecher", TitleEn = "Turn a belt into the crusher", HintEn = "At a hopper press B", Hint = "Am Trichter B drücken", Reward = 60,
                       Progress = s => s.hoppers.Exists(h => h.target > 0) ? 1 : 0 },
            new Goal { Title = "Kauf das Sieb", TitleEn = "Buy the screen", HintEn = "Refining · every pebble worth double", Hint = "Veredelung · jeder Stein doppelt so viel wert", Reward = 100,
                       Progress = s => s.Level("sieb") },
        };
    }
}
