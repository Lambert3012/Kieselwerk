using System.Linq;
using KW.Core.Economy;
using KW.Core.World;
using NUnit.Framework;

namespace KW.Core.Tests
{
    public class TreasureTests
    {
        static GameSession NewSession()
        {
            var s = new GameSession(TestData.Config(), TestData.SmallWorld());
            s.EnsureTreasures();
            return s;
        }

        [Test]
        public void Treasures_AreHiddenOnce_WithTheConfiguredCounts()
        {
            var s = NewSession();
            var cfg = TestData.Config();
            Assert.That(s.State.hidden.Count, Is.EqualTo(cfg.yardFinds + cfg.mountainFinds));
            Assert.That(s.State.hidden.Select(f => f.cell).Distinct().Count(), Is.EqualTo(s.State.hidden.Count), "one find per cell");
            Assert.That(s.State.diamondCell, Is.GreaterThanOrEqualTo(0));
            Assert.That(s.Field.Count(s.State.diamondCell), Is.GreaterThan(0), "diamond sits under pebbles");
            var before = s.State.hidden.Select(f => f.cell).ToArray();
            s.EnsureTreasures();
            Assert.That(s.State.hidden.Select(f => f.cell).ToArray(), Is.EqualTo(before), "seeding twice must not move finds");
        }

        [Test]
        public void EmptyingAFindCell_RevealsIt_AndPickingUpPays()
        {
            var s = NewSession();
            var f = s.State.hidden[0];
            FindRecord seen = null;
            s.Revealed += r => { if (r.kind >= 0) seen = r; };
            s.Field.Take(f.cell, s.Field.Count(f.cell));
            Assert.That(seen, Is.SameAs(f));
            Assert.That(s.State.revealed.Contains(f), Is.True);
            double money = s.State.money;
            double v = s.PickUp(f);
            Assert.That(v, Is.EqualTo(f.value).Within(1e-9));
            Assert.That(s.State.money - money, Is.EqualTo(v).Within(1e-9));
            Assert.That(s.PickUp(f), Is.EqualTo(0), "a find can only be picked up once");
        }

        [Test]
        public void TheDiamond_IsRevealedWhenItsCellEmpties()
        {
            var s = NewSession();
            bool diamond = false;
            s.Revealed += r => diamond |= r.kind < 0;
            s.Field.Take(s.State.diamondCell, s.Field.Count(s.State.diamondCell));
            Assert.That(diamond, Is.True);
            Assert.That(s.State.diamondState, Is.EqualTo(1));
            Assert.That(s.PickUp(new FindRecord { kind = -1 }), Is.EqualTo(TestData.Config().diamondValue));
            Assert.That(s.State.diamondState, Is.EqualTo(2));
        }

        [Test]
        public void Detector_SignalGrowsWhenCloser()
        {
            var s = NewSession();
            s.State.SetLevel("det", 6);
            var f = s.State.hidden[0];
            float x = s.Field.CellX(f.cell), z = s.Field.CellZ(f.cell);
            Assert.That(s.DetectorSignal(x + 1, z), Is.GreaterThan(s.DetectorSignal(x + 10, z)));
            s.State.SetLevel("det", 0);
            Assert.That(s.DetectorSignal(x, z), Is.EqualTo(0));
        }
    }

    public class JunkAndExtrasTests
    {
        [Test]
        public void Junk_TakesRoom_AndSortingPaysAndFreesIt()
        {
            var s = new GameSession(TestData.Config(), TestData.SmallWorld());
            s.State.SetLevel("bin", 8);
            s.State.SetLevel("shov", 7);
            for (int i = 0; i < 20 && s.Economy.JunkCount == 0; i++) s.Scoop(0, 35);
            int junk = s.Economy.JunkCount;
            Assert.That(junk, Is.GreaterThan(0), "6 % junk chance must produce junk");
            Assert.That(s.Economy.Room, Is.EqualTo(s.Economy.Capacity - s.State.bag - junk));
            double v = s.Economy.JunkValue;
            Assert.That(s.Economy.SortJunk(), Is.EqualTo(v).Within(1e-9));
            Assert.That(s.Economy.JunkCount, Is.EqualTo(0));
            Assert.That(s.State.stats.junkSorted, Is.EqualTo(junk));
        }

        [Test]
        public void JunkPouch_MakesJunkFree()
        {
            var s = new GameSession(TestData.Config(), TestData.SmallWorld());
            s.State.SetLevel("pockets", 1);
            s.State.junk[0] = 5;
            Assert.That(s.Economy.Room, Is.EqualTo(s.Economy.Capacity));
        }

        [Test]
        public void SortingPlant_SortsWhenSelling()
        {
            var s = new GameSession(TestData.Config(), TestData.SmallWorld());
            s.State.SetLevel("sorter", 1);
            s.State.junk[3] = 2;    // two fossil shards
            s.State.SetLevel("bin", 2);   // a bucket (the hand holds only one stone)
            s.Economy.AddToBag(4);
            s.Economy.SellBag();
            Assert.That(s.Economy.JunkCount, Is.EqualTo(0));
            Assert.That(s.State.money, Is.EqualTo(4 * s.Economy.HandStonePrice + 2 * 1.0).Within(1e-9));
        }

        [Test]
        public void GravelRush_TriplesThePrice()
        {
            var e = new EconomyRules(TestData.Config(), new GameState());
            double p = e.PricePerPebble;
            e.Boost = 3;
            Assert.That(e.PricePerPebble, Is.EqualTo(p * 3).Within(1e-12));
        }

        [Test]
        public void Magnet_PullsPebblesWithoutDigging()
        {
            var s = new GameSession(TestData.Config(), TestData.SmallWorld());
            s.State.SetLevel("magnet", 3);
            int got = 0;
            for (int i = 0; i < 20; i++) got += s.MagnetTick(0.5f, 0, 35);
            Assert.That(got, Is.GreaterThan(0));
            Assert.That(s.State.bag, Is.EqualTo(got));
        }

        [Test]
        public void LuckyScoop_CanDoubleTheLoad()
        {
            var s = new GameSession(TestData.Config(), TestData.SmallWorld(), null, 7);
            s.State.SetLevel("bin", 11);
            s.State.SetLevel("shov", 3);
            s.State.SetLevel("crit", 5);   // 25 %
            int lucky = 0;
            for (int i = 0; i < 200; i++) { s.Scoop(0, 35); if (s.LastScoop.Lucky) lucky++; }
            Assert.That(lucky, Is.InRange(20, 90));
        }

        [Test]
        public void Milestones_PayOnceInOrder()
        {
            var s = new GameSession(TestData.Config(), TestData.SmallWorld());
            var hits = new System.Collections.Generic.List<int>();
            s.MilestoneReached += (i, r) => hits.Add(i);
            // small world: 405,000 pebbles -> 0.001 % = 4 pebbles, 0.01 % = 41
            int q = 0;
            for (int i = 0; i < s.Field.CellCount; i++) if (s.Field.Count(i) > s.Field.Count(q)) q = i;
            s.Field.Take(q, 50);
            s.CheckMilestones();
            Assert.That(hits, Is.EqualTo(new[] { 0, 1 }));
            s.CheckMilestones();
            Assert.That(hits.Count, Is.EqualTo(2), "no double payout");
            Assert.That(s.State.money, Is.EqualTo(1 + 5).Within(1e-9));
        }
    }
}
