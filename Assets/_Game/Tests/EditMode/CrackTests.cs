using NUnit.Framework;

namespace KW.Core.Tests
{
    /// <summary>Cracking pebbles with the hammer (plan 18): one stone, sold at once, sometimes worth far more.</summary>
    public class CrackTests
    {
        static GameSession NewSession(int bag, int shovel = 2)
        {
            var s = new GameSession(TestData.Config(), TestData.SmallWorld());
            s.State.SetLevel("bin", 4);
            s.State.SetLevel("shov", shovel);
            s.State.bag = bag;
            return s;
        }

        [Test]
        public void TheHammerComesWithTheSpade()
        {
            var s = NewSession(5, 1);
            Assert.That(s.Crack(out _, out _), Is.False);
            s.State.SetLevel("shov", 2);
            Assert.That(s.Crack(out _, out _), Is.True);
            Assert.That(s.State.bag, Is.EqualTo(4));
        }

        [Test]
        public void ACrackedStone_IsSoldAtOnce_WithTheFactorOfWhatWasInside()
        {
            var s = NewSession(3);
            double each = s.Economy.BagValue / 3;
            double money = s.State.money;
            s.Crack(out var kind, out double v);
            double mult = 1;
            foreach (var row in GameSession.CrackTable) if (row.kind == kind) mult = row.mult;
            Assert.That(v, Is.EqualTo(each * mult).Within(1e-9));
            Assert.That(s.State.money - money, Is.EqualTo(v).Within(1e-9));
            Assert.That(s.State.stats.cracked, Is.EqualTo(1));
        }

        [Test]
        public void OverManyCracks_TheFindsComeAtTheirRates()
        {
            var s = NewSession(0);
            int n = 20000, finds = 0;
            double sum = 0, each = 0;
            for (int i = 0; i < n; i++)
            {
                s.State.bag = 1;
                each = s.Economy.BagValue;
                s.Crack(out var kind, out double v);
                if (kind != GameSession.CrackKind.Plain) finds++;
                sum += v / each;
            }
            Assert.That(finds / (double)n, Is.EqualTo(0.081).Within(0.008), "druse + gold + fossil ~8 %");
            Assert.That(sum / n, Is.EqualTo(3.74).Within(0.45), "on average worth ~3.7 stones");
            Assert.That(s.State.stats.crackFinds, Is.EqualTo(finds));
        }
    }
}
