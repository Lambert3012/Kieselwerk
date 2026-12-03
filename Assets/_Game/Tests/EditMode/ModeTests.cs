using NUnit.Framework;

namespace KW.Core.Tests
{
    /// <summary>Game modes (plan 20 L10): normal, hard (less income), contract (mountain in time).</summary>
    public class ModeTests
    {
        static GameSession New() => new GameSession(TestData.Config(), TestData.SmallWorld());

        [Test]
        public void Hard_PaysLess_ForEveryStone()
        {
            var normal = New();
            var hard = New();
            hard.StartMode(GameMode.Hard);
            Assert.That(hard.Economy.PricePerPebble, Is.EqualTo(normal.Economy.PricePerPebble * TestData.Config().modes.hardIncome).Within(1e-12));
            Assert.That(hard.Economy.HandStonePrice, Is.LessThan(normal.Economy.HandStonePrice));
        }

        [Test]
        public void Contract_IsMet_WhenEnoughMountainIsGone()
        {
            var s = New();
            s.StartMode(GameMode.Contract);
            bool? ended = null;
            s.ContractEnded += met => ended = met;
            Assert.That(s.ContractLeft, Is.EqualTo(TestData.Config().modes.contractSeconds));
            // remove most of the mountain directly
            for (int q = 0; q < s.Field.CellCount && s.Removed < s.ContractGoal; q++) s.Field.Take(q, s.Field.Count(q));
            s.CheckContract();
            Assert.That(ended, Is.True);
            Assert.That(s.State.contractResult, Is.EqualTo(1));
            ended = null;
            s.CheckContract();
            Assert.That(ended, Is.Null, "fires once");
        }

        [Test]
        public void Contract_IsMissed_WhenTimeRunsOut()
        {
            var s = New();
            s.StartMode(GameMode.Contract);
            bool? ended = null;
            s.ContractEnded += met => ended = met;
            s.State.stats.playSeconds += TestData.Config().modes.contractSeconds + 1;
            Assert.That(s.ContractLeft, Is.EqualTo(0));
            s.CheckContract();
            Assert.That(ended, Is.False);
            Assert.That(s.State.contractResult, Is.EqualTo(-1));
        }

        [Test]
        public void Normal_HasNoClock()
        {
            var s = New();
            Assert.That(s.Mode, Is.EqualTo(GameMode.Normal));
            Assert.That(double.IsPositiveInfinity(s.ContractLeft), Is.True);
            s.CheckContract();
            Assert.That(s.State.contractResult, Is.EqualTo(0));
        }
    }
}
