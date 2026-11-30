using KW.Core.Economy;
using NUnit.Framework;

namespace KW.Core.Tests
{
    /// <summary>Plan 16 step 0.4: the sum over all stone places stays constant through a whole play sequence.</summary>
    public class StoneLedgerTests
    {
        static GameSession NewSession()
        {
            var s = new GameSession(TestData.Config(), TestData.SmallWorld());
            s.State.money = 1e7;
            s.State.SetLevel("shov", 2);
            s.State.milestone = 99;
            return s;
        }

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
        public void ANewGame_Balances_AndCountsTheWholeMountain()
        {
            var s = NewSession();
            var l = new StoneLedger(s);
            Assert.That(l.Drift, Is.EqualTo(0));
            Assert.That(l.Count().Mountain, Is.EqualTo(s.StartTotal));
        }

        [Test]
        public void TheSumStaysConstant_ByHand_Machines_Unloading_Loader_AndSelling()
        {
            var s = NewSession();
            var l = new StoneLedger(s);
            var (px, pz) = Peak(s);

            // by hand: scoops into the bucket, sell at the silo
            for (int i = 0; i < 40; i++) s.Scoop(px + (i % 5) * 0.4f, pz + (i / 5) * 0.4f);
            Assert.That(l.Drift, Is.EqualTo(0), "after scooping: " + l.Count());
            Assert.That(l.Count().Hand, Is.GreaterThan(0));
            s.Economy.SellBag(1.0);
            Assert.That(l.Drift, Is.EqualTo(0), "after selling: " + l.Count());

            // machines dig into their skips; the player unloads one by hand
            float foot = 0;
            while (s.Field.Count(s.Field.CellAt(0, foot)) < 2 && foot < 100) foot += 1;
            var arm = s.Machines.Buy("arm", 0, foot - 1f, 0);
            Assert.That(arm, Is.Not.Null);
            for (int i = 0; i < 300; i++) s.Tick(0.1f);
            Assert.That(l.Count().MachineBins, Is.GreaterThan(0), "the arm dug something");
            Assert.That(l.Drift, Is.EqualTo(0), "after machines: " + l.Count());
            int n = s.Machines.Unload(arm, s.Economy.Room);
            int taken = s.Economy.AddToBag(n);
            arm.stock += n - taken;   // what did not fit stays in the skip (as GameRoot does)
            Assert.That(l.Drift, Is.EqualTo(0), "after unloading: " + l.Count());

            // a stone the presentation holds for a moment (flying into the bucket) is still counted
            l.InTransit += 3;
            s.State.bag -= 3;
            Assert.That(l.Drift, Is.EqualTo(0), "in transit");
            l.InTransit -= 3;
            s.State.bag += 3;

            // wheel loader: push into the mountain, dump at the silo
            s.State.stats.earned = 1e9;
            Assert.That(s.Loader.Buy(), Is.EqualTo(BuyResult.Ok));
            for (int i = 0; i < 60; i++) s.Loader.Dig(px, pz, 2.5f, 1f, 0.1f);
            Assert.That(l.Count().LoaderBucket, Is.GreaterThan(0));
            Assert.That(l.Drift, Is.EqualTo(0), "loader full: " + l.Count());
            s.Loader.Dump(out _);
            Assert.That(l.Drift, Is.EqualTo(0), "loader dumped: " + l.Count());

            // the mountain settles: slides move stones, never create or lose them
            s.Slide.SettleAll(50);
            Assert.That(l.Drift, Is.EqualTo(0), "after settling: " + l.Count());
        }

        [Test]
        public void ALostStone_IsCaught()
        {
            var s = NewSession();
            var l = new StoneLedger(s);
            var (px, pz) = Peak(s);
            s.Scoop(px, pz);
            s.State.bag -= 1;   // a bug that drops a stone
            Assert.That(l.Drift, Is.EqualTo(-1));
        }

        [Test]
        public void ExternalPlaces_CountAsBeltsOrStations()
        {
            var s = NewSession();
            var l = new StoneLedger(s);
            var (px, pz) = Peak(s);
            int got = s.Scoop(px, pz);
            s.State.bag -= got;
            l.External["belt:0"] = got - 1;
            l.External["station:crusher"] = 1;
            var c = l.Count();
            Assert.That(c.Belts, Is.EqualTo(got - 1));
            Assert.That(c.Stations, Is.EqualTo(1));
            Assert.That(l.Drift, Is.EqualTo(0));
        }
    }
}
