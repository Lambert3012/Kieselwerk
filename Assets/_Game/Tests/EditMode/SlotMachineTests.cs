using KW.Core.Economy;
using NUnit.Framework;

namespace KW.Core.Tests
{
    /// <summary>Slot machine "Steinreich": honest odds, real money, nothing but cash at stake.</summary>
    public class SlotMachineTests
    {
        static SlotMachine Machine() => new SlotMachine(TestData.Config().slots);

        [Test]
        public void Odds_AreHonest_AroundNinetyFourPercent()
        {
            var m = Machine();
            Assert.That(m.ReturnToPlayer(), Is.InRange(0.92, 0.95), "long run: the house wins a little");
            Assert.That(m.HitRate(), Is.InRange(0.15, 0.30), "about every fifth spin pays something");
            Assert.That(m.JackpotChance(), Is.EqualTo(1.0 / 32768).Within(1e-12));
        }

        [Test]
        public void Paytable_ThreeOfAKind_Wilds_FirstTwo()
        {
            var m = Machine();
            int kiesel = 0, schaufel = 2, achat = 3, diamant = m.WildIndex;
            Assert.That(diamant, Is.GreaterThanOrEqualTo(0));
            Assert.That(m.Multiplier(diamant, diamant, diamant), Is.EqualTo(1000));
            Assert.That(m.IsJackpot(diamant, diamant, diamant), Is.True);
            Assert.That(m.Multiplier(kiesel, kiesel, kiesel), Is.EqualTo(6));
            Assert.That(m.Multiplier(achat, diamant, diamant), Is.EqualTo(10), "two diamonds anywhere");
            Assert.That(m.Multiplier(kiesel, diamant, achat), Is.EqualTo(1), "one diamond: bet back");
            Assert.That(m.Multiplier(achat, achat, kiesel), Is.EqualTo(2), "first two reels match");
            Assert.That(m.Multiplier(achat, achat, diamant), Is.EqualTo(2), "pair beats a single diamond: the better one counts");
            Assert.That(m.Multiplier(kiesel, kiesel, achat), Is.EqualTo(0), "two pebbles pay nothing");
            Assert.That(m.Multiplier(kiesel, schaufel, achat), Is.EqualTo(0));
        }

        [Test]
        public void Simulation_MatchesTheComputedReturn()
        {
            var m = Machine();
            var rng = new System.Random(7);
            double paid = 0;
            int n = 2_000_000;
            for (int i = 0; i < n; i++) paid += m.Multiplier(m.Draw(rng), m.Draw(rng), m.Draw(rng));
            Assert.That(paid / n, Is.EqualTo(m.ReturnToPlayer()).Within(0.03));
        }

        [Test]
        public void Spin_MovesOnlyCash_AndKeepsStats()
        {
            var s = new GameSession(TestData.Config(), TestData.SmallWorld());
            s.State.money = 1000;
            int fired = 0;
            s.SlotSpun += _ => fired++;
            double before = s.State.money;
            var r = s.Spin(100);
            Assert.That(r.Played, Is.True);
            Assert.That(s.State.money, Is.EqualTo(before - 100 + r.Win).Within(1e-9));
            Assert.That(r.Win, Is.EqualTo(100 * r.Multiplier).Within(1e-9));
            Assert.That(s.State.stats.slotSpins, Is.EqualTo(1));
            Assert.That(s.State.stats.slotStaked, Is.EqualTo(100));
            Assert.That(s.State.stats.earned, Is.EqualTo(0), "winnings are not income");
            Assert.That(fired, Is.EqualTo(1));
        }

        [Test]
        public void Spin_RefusesBetsAboveTheTill()
        {
            var s = new GameSession(TestData.Config(), TestData.SmallWorld());
            s.State.money = 50;
            var r = s.Spin(100);
            Assert.That(r.Played, Is.False);
            Assert.That(s.State.money, Is.EqualTo(50));
            Assert.That(s.Spin(0).Played, Is.False);
            Assert.That(s.Spin(50).Played, Is.True, "all in is allowed");
        }
    }
}
