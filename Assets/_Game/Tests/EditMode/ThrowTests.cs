using KW.Core.Economy;
using NUnit.Framework;

namespace KW.Core.Tests
{
    /// <summary>Throwing single stones (plan 18, top 1): out of the bag, into the silo, a hopper or onto a belt –
    /// a miss rolls back into the bucket, nothing is lost.</summary>
    public class ThrowTests
    {
        static GameSession NewSession(int bag)
        {
            var s = new GameSession(TestData.Config(), TestData.SmallWorld());
            s.State.money = 1000;
            s.State.SetLevel("bin", 3);
            s.State.bag = bag;
            return s;
        }

        [Test]
        public void AThrowTakesOneStone_WithItsShareOfTheBagPrice()
        {
            var s = NewSession(5);
            double each = s.Economy.BagValue / 5;
            Assert.That(s.TakeThrow(out double v, out bool machine), Is.True);
            Assert.That(s.State.bag, Is.EqualTo(4));
            Assert.That(v, Is.EqualTo(each).Within(1e-12));
            Assert.That(machine, Is.False);
            s.State.bag = 0;
            Assert.That(s.TakeThrow(out _, out _), Is.False, "an empty bag throws nothing");
        }

        [Test]
        public void IntoTheSilo_PaysAtOnce_AMissRollsBackIntoTheBucket()
        {
            var s = NewSession(2);
            double money = s.State.money;
            s.TakeThrow(out double v, out bool m);
            Assert.That(s.ThrowLanded(GameSession.ThrowHit.Silo, v, m), Is.EqualTo(GameSession.ThrowHit.Silo));
            Assert.That(s.State.money - money, Is.EqualTo(v).Within(1e-12));
            Assert.That(s.State.stats.sold, Is.EqualTo(1));

            s.TakeThrow(out v, out m);
            Assert.That(s.State.bag, Is.EqualTo(0));
            Assert.That(s.ThrowLanded(GameSession.ThrowHit.Miss, v, m), Is.EqualTo(GameSession.ThrowHit.Miss));
            Assert.That(s.State.bag, Is.EqualTo(1), "back in the bucket");
        }

        [Test]
        public void IntoAHopper_RidesTheBelt_AFullHopperLetsItBounceOff()
        {
            var s = NewSession(3);
            var h = new HopperRecord { x = 0, z = -20 };   // a hopper as the belt tool leaves it (no machine needed here)
            s.State.hoppers.Add(h);
            s.TakeThrow(out double v, out bool m);
            Assert.That(s.ThrowLanded(GameSession.ThrowHit.Hopper, v, m, h), Is.EqualTo(GameSession.ThrowHit.Hopper));
            Assert.That(s.Network.Backlog(h), Is.EqualTo(1));
            // fill the hopper to the brim: the next stone bounces off and lands back in the bucket
            s.Network.Feed(h, s.Network.Room(h), v, false);
            s.TakeThrow(out v, out m);
            Assert.That(s.ThrowLanded(GameSession.ThrowHit.Hopper, v, m, h), Is.EqualTo(GameSession.ThrowHit.Miss));
            Assert.That(s.State.bag, Is.EqualTo(2));
        }

        [Test]
        public void HitsInARow_BuildACombo_AMissResetsIt()
        {
            var s = NewSession(4);
            for (int i = 0; i < 3; i++)
            {
                s.TakeThrow(out double v, out bool m);
                s.ThrowLanded(GameSession.ThrowHit.Silo, v, m);
            }
            Assert.That(s.ThrowCombo, Is.EqualTo(3));
            Assert.That(s.State.stats.throwHits, Is.EqualTo(3));
            s.TakeThrow(out double v2, out bool m2);
            s.ThrowLanded(GameSession.ThrowHit.Miss, v2, m2);
            Assert.That(s.ThrowCombo, Is.EqualTo(0));
        }

        [Test]
        public void MachineStonesStayMachineStones_WhenThrown()
        {
            var s = NewSession(3);
            s.State.bagMachine = 1;
            s.TakeThrow(out _, out bool m1);
            s.TakeThrow(out _, out bool m2);
            s.TakeThrow(out _, out bool m3);
            Assert.That(new[] { m1, m2, m3 }, Is.EqualTo(new[] { false, false, true }), "hand stones fly first");
            Assert.That(s.State.bagMachine, Is.EqualTo(0));
        }
    }
}
