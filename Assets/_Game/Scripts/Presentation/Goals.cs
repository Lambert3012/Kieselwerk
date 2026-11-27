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
            new Goal { Title = "Heb 10 Kiesel auf", TitleEn = "Pick up 10 pebbles", HintEn = "Hold the left mouse button while looking at the gravel", Hint = "Linke Maustaste gedrückt halten, Blick auf den Kies", Reward = 0.5,
                       Progress = s => s.stats.dugByHand / 10f },
            new Goal { Title = "Verkauf deinen Eimer am Silo", TitleEn = "Sell your bucket at the silo", HintEn = "The white silo on the right · press E there", Hint = "Das weiße Silo rechts im Hof · dort E drücken", Reward = 1,
                       Progress = s => s.stats.sales },
            new Goal { Title = "Kauf die Sandschaufel", TitleEn = "Buy the sand shovel", HintEn = "In the yellow site office on the left (E) or anywhere with T", Hint = "Im gelben Baucontainer links (E) oder überall mit T", Reward = 1,
                       Progress = s => s.Level("shov") },
            new Goal { Title = "Kauf einen größeren Eimer", TitleEn = "Buy a bigger bucket", HintEn = "Skill tree · Body · Container", Hint = "Skilltree · Körper · Behälter", Reward = 2,
                       Progress = s => s.Level("bin") },
            new Goal { Title = "Verdiene insgesamt 10 €", TitleEn = "Earn 10 € in total", HintEn = "Dig, sell, repeat", Hint = "Graben, verkaufen, wiederholen", Reward = 3,
                       Progress = s => (float)(s.stats.earned / 10) },
            new Goal { Title = "Kauf den Spaten", TitleEn = "Buy the spade", HintEn = "More pebbles per scoop", Hint = "Mehr Kiesel pro Stich", Reward = 5,
                       Progress = s => s.Level("shov") / 2f },
            new Goal { Title = "Grab 1.000 Kiesel ab", TitleEn = "Dig up 1,000 pebbles", HintEn = "The foot of the mountain has plenty · careful, it slides", Hint = "Am Fuß des Bergs liegt genug · Vorsicht, er rutscht nach", Reward = 10,
                       Progress = s => s.stats.dugByHand / 1000f },
            new Goal { Title = "Verdiene insgesamt 100 €", TitleEn = "Earn 100 € in total", HintEn = "The dealer and the screen make every pebble worth more", Hint = "Händler und Sieb machen jeden Kiesel mehr wert", Reward = 25,
                       Progress = s => (float)(s.stats.earned / 100) },
            new Goal { Title = "Kauf das Sieb", TitleEn = "Buy the screen", HintEn = "Refining · every pebble worth double", Hint = "Veredelung · jeder Kiesel doppelt so viel wert", Reward = 100,
                       Progress = s => s.Level("sieb") },
        };
    }
}
