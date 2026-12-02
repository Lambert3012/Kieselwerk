using KW.Core.Economy;
using NUnit.Framework;

namespace KW.Core.Tests
{
    public class WheelLoaderTests
    {
        static GameSession NewSession(double money)
        {
            var s = new GameSession(TestData.Config(), TestData.SmallWorld());
            s.State.money = money;
            return s;
        }

        /// <summary>The tallest point of the small world: surely gravel to push the bucket into.</summary>
        static (float x, float z) Peak(GameSession s)
        {
            float bx = 0, bz = 0, bh = -1;
            for (int c = 0; c < s.Field.CellCount; c += 7)
            {
                float x = s.Field.CellX(c), z = s.Field.CellZ(c), h = s.Field.SampleHeight(x, z);
                if (h > bh) { bh = h; bx = x; bz = z; }
            }
            return (bx, bz);
        }

        [Test]
        public void TheLoader_IsBoughtWithMoney_OnceAMachineRuns()
        {
            var s = NewSession(1e6);
            Assert.That(s.Loader.Owned, Is.False);
            Assert.That(s.Loader.Buy(), Is.EqualTo(BuyResult.Locked), "not before the first machine / earnings");
            s.State.stats.earned = s.Loader.Cost;
            double before = s.State.money;
            Assert.That(s.Loader.Buy(), Is.EqualTo(BuyResult.Ok));
            Assert.That(s.Loader.Owned, Is.True);
            Assert.That(before - s.State.money, Is.EqualTo(s.Loader.Cost).Within(1e-9));
            Assert.That(s.Loader.Buy(), Is.EqualTo(BuyResult.Unknown), "bought only once");
        }

        [Test]
        public void TippingIntoAHopper_PaysInTheSilo_NotAtOnce()
        {
            var s = NewSession(1e6);
            s.State.stats.earned = s.Loader.Cost;
            Assert.That(s.Loader.Buy(), Is.EqualTo(BuyResult.Ok));
            var h = new HopperRecord { x = 0, z = 0 };
            s.State.hoppers.Add(h);
            s.State.loaderLoad = 300;
            double m0 = s.State.money;
            Assert.That(s.Loader.TipInto(h, s.Network), Is.EqualTo(300));
            Assert.That(s.State.loaderLoad, Is.EqualTo(0));
            Assert.That(s.State.money, Is.EqualTo(m0), "nothing paid at the hopper");
            Assert.That(s.Network.StonesOnBelts, Is.EqualTo(300));
        }

        [Test]
        public void TheLoader_IsTooExpensive_WithoutMoney()
        {
            var s = NewSession(10);
            s.State.stats.earned = 1e9;
            Assert.That(s.Loader.Buy(), Is.EqualTo(BuyResult.TooExpensive));
            Assert.That(s.Loader.Owned, Is.False);
        }

        [Test]
        public void OldSaves_WithTheLoaderTech_StillOwnTheLoader()
        {
            var s = NewSession(0);
            s.State.SetLevel("tech_loader", 1);
            Assert.That(s.Loader.Owned, Is.True);
        }

        [Test]
        public void PushingTheBucket_TakesStonesFromTheMountain_UpToItsCapacity()
        {
            var s = NewSession(1e6);
            s.State.loaderOwned = true;
            var (x, z) = Peak(s);
            long before = s.Field.Total;
            int got = 0;
            for (int i = 0; i < 600 && !s.Loader.Full; i++) got += s.Loader.Dig(x, z, 2f, 1f, 0.05f);
            Assert.That(got, Is.GreaterThan(0));
            Assert.That(s.Loader.Load, Is.EqualTo(got));
            Assert.That(before - s.Field.Total, Is.EqualTo(got), "every stone in the bucket left the field");
            Assert.That(s.Loader.Load, Is.LessThanOrEqualTo(s.Loader.Capacity));
            Assert.That(s.Loader.Dig(x, z, 2f, 1f, 0.05f), Is.EqualTo(0), "full bucket takes nothing");
        }

        [Test]
        public void ABucketNotPushed_TakesNothing()
        {
            var s = NewSession(1e6);
            s.State.loaderOwned = true;
            var (x, z) = Peak(s);
            Assert.That(s.Loader.Dig(x, z, 2f, 0f, 1f), Is.EqualTo(0));
        }

        [Test]
        public void Dumping_SellsTheBucketAtTheSiloPrice()
        {
            var s = NewSession(0);
            s.State.loaderOwned = true;
            s.State.loaderLoad = 200;
            double expected = 200 * s.Economy.PricePerPebble;
            double v = s.Loader.Dump(out int n);
            Assert.That(n, Is.EqualTo(200));
            Assert.That(v, Is.EqualTo(expected).Within(1e-9));
            Assert.That(s.State.money, Is.EqualTo(expected).Within(1e-9));
            Assert.That(s.Loader.Load, Is.EqualTo(0));
            Assert.That(s.State.stats.sold, Is.EqualTo(200));
        }
    
        [Test]
        public void SpilledStones_FallBackOntoTheGround_NothingIsLost()
        {
            var s = NewSession(1e6);
            s.State.loaderOwned = true;
            s.State.loaderLoad = 120;
            int q = s.Field.CellAt(-30, -30);
            long cell0 = s.Field.Count(q), total0 = s.Field.Total;
            Assert.That(s.Loader.Spill(-30, -30, 15), Is.EqualTo(15));
            Assert.That(s.Loader.Load, Is.EqualTo(105));
            Assert.That(s.Field.Count(q), Is.EqualTo(cell0 + 15));
            Assert.That(s.Field.Total, Is.EqualTo(total0 + 15), "back in the mountain bookkeeping");
            Assert.That(s.Loader.Spill(-30, -30, 500), Is.EqualTo(105), "never more than is in the bucket");
            Assert.That(s.Loader.Load, Is.EqualTo(0));
        }
    }
}
