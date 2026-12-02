using System.Collections.Generic;
using KW.Core.World;
using NUnit.Framework;

namespace KW.Core.Tests
{
    /// <summary>Loose single stones: picking one takes exactly that stone, nothing else moves (user, 02.12.).</summary>
    public class StoneSlotsTests
    {
        static (PebbleField f, StoneSlots s, int q) Cell(int count, int perLayer = 13)
        {
            var f = new PebbleField(5, 64);
            int q = f.Index(2, 2);
            f.Add(q, count);
            return (f, new StoneSlots(f, perLayer), q);
        }

        static List<int> Visible(StoneSlots s, int q, int layers = 2)
        {
            var l = new List<int>();
            s.Visible(q, layers, l);
            return l;
        }

        [Test]
        public void LayerFor_MatchesStoneSize()
        {
            Assert.That(StoneSlots.LayerFor(64), Is.EqualTo(13));
            Assert.That(StoneSlots.LayerFor(1), Is.EqualTo(1));
        }

        [Test]
        public void PickingAStoneInTheMiddle_LeavesAGapAndKeepsTheOthers()
        {
            var (f, s, q) = Cell(26);
            var before = Visible(s, q);
            Assert.That(before.Count, Is.EqualTo(26));
            Assert.That(s.Pick(q, 20), Is.True);
            Assert.That(f.Count(q), Is.EqualTo(25));
            var after = Visible(s, q);
            Assert.That(after, Has.No.Member(20));   // Unity's NUnit 3.5 has no Does.Contain(object)
            before.Remove(20);
            Assert.That(after, Is.EqualTo(before), "every other stone keeps its slot");
            Assert.That(s.Top(q), Is.EqualTo(26));
            Assert.That(s.Pick(q, 20), Is.False, "the same stone cannot be taken twice");
            Assert.That(f.Count(q), Is.EqualTo(25));
        }

        [Test]
        public void PickingTheTopStone_LowersTheTopAndSwallowsGapsBelow()
        {
            var (f, s, q) = Cell(26);
            s.Pick(q, 24);
            s.Pick(q, 23);
            Assert.That(s.HoleCount(q), Is.EqualTo(2));
            s.Pick(q, 25);                       // top goes, gaps 24 and 23 are now on top and disappear
            Assert.That(s.Top(q), Is.EqualTo(23));
            Assert.That(s.HoleCount(q), Is.EqualTo(0));
            Assert.That(s.TrackedCells, Is.EqualTo(0), "no gaps left: nothing to remember");
            Assert.That(f.Count(q), Is.EqualTo(23));
        }

        [Test]
        public void MachineDigging_TakesFromTheTop_GapsStay()
        {
            var (f, s, q) = Cell(30);
            s.Pick(q, 10);
            f.Take(q, 5);                        // a machine took five
            s.Sync(q);
            Assert.That(s.Top(q) - s.HoleCount(q), Is.EqualTo(f.Count(q)));
            Assert.That(s.IsPresent(q, 10), Is.False, "the hand's gap is still there");
            Assert.That(s.IsPresent(q, 24), Is.True);
            Assert.That(s.IsPresent(q, 25), Is.False);
        }

        [Test]
        public void StonesSlidingIn_LandOnTop()
        {
            var (f, s, q) = Cell(20);
            s.Pick(q, 5);
            f.Add(q, 3);
            s.Sync(q);
            Assert.That(s.Top(q), Is.EqualTo(23));
            Assert.That(s.IsPresent(q, 22), Is.True);
            Assert.That(s.IsPresent(q, 5), Is.False);
        }

        [Test]
        public void EmptyingTheCellFromOutside_ClearsEverything()
        {
            var (f, s, q) = Cell(15);
            s.Pick(q, 3);
            f.Take(q, f.Count(q));
            s.Sync(q);
            Assert.That(s.Top(q), Is.EqualTo(0));
            Assert.That(s.TrackedCells, Is.EqualTo(0));
            Assert.That(s.Pick(q, 0), Is.False);
        }

        [Test]
        public void Visible_ShowsOnlyTheTopLayers()
        {
            var (_, s, q) = Cell(40, 13);       // layers 0..3, top layer 3 holds 1 stone (slot 39)
            Assert.That(s.TopLayer(q), Is.EqualTo(3));
            var v = Visible(s, q, 2);
            Assert.That(v[0], Is.EqualTo(26));
            Assert.That(v[v.Count - 1], Is.EqualTo(39));
            Assert.That(v.Count, Is.EqualTo(14));
        }

        [Test]
        public void ManyRandomPicksAndMachineSteps_KeepTheCountExact()
        {
            var (f, s, q) = Cell(500);
            var rng = new System.Random(3);
            for (int i = 0; i < 2000 && f.Count(q) > 0; i++)
            {
                int r = rng.Next(10);
                if (r < 6)
                {
                    var v = Visible(s, q);
                    if (v.Count > 0) s.Pick(q, v[rng.Next(v.Count)]);
                }
                else if (r < 8) { f.Take(q, rng.Next(1, 4)); s.Sync(q); }
                else { f.Add(q, rng.Next(1, 3)); s.Sync(q); }
                Assert.That(s.Top(q) - s.HoleCount(q), Is.EqualTo(f.Count(q)), "step " + i);
            }
        }

        [Test]
        public void ScoopPicked_PutsExactlyThoseStonesInTheBucket()
        {
            var session = new GameSession(TestData.Config(), TestData.SmallWorld());
            var f = session.Field;
            int q = -1;
            for (int i = 0; i < f.CellCount; i++) if (f.Count(i) > 40) { q = i; break; }
            Assert.That(q, Is.GreaterThanOrEqualTo(0));
            long total = f.Total;
            int top = session.Slots.Top(q);
            // the starting bucket holds one stone: empty it between grabs
            int got = 0;
            foreach (var slot in new[] { top - 3, top - 5, top - 3 })
            {
                session.State.bag = 0;
                got += session.ScoopPicked(new[] { q }, new[] { slot });
            }
            Assert.That(got, Is.EqualTo(2), "the third pick names a stone that is gone");
            Assert.That(f.Total, Is.EqualTo(total - 2));
            Assert.That(session.State.bag, Is.EqualTo(0), "the gone stone added nothing");
            Assert.That(session.ScoopPicked(new[] { q, q }, new[] { top - 1, top - 2 }), Is.EqualTo(1), "one stone of room: only the first is taken");
            Assert.That(session.Slots.IsPresent(q, top - 2), Is.True);
            Assert.That(session.Slots.IsPresent(q, top - 3), Is.False);
        }

        [Test]
        public void ScoopWant_RespectsTheBucketRoom()
        {
            var session = new GameSession(TestData.Config(), TestData.SmallWorld());
            int want = session.ScoopWant(1, out _);
            Assert.That(want, Is.GreaterThan(0));
            Assert.That(want, Is.LessThanOrEqualTo(session.Economy.Room));
        }

        [Test]
        public void SortAt_IsFixedPerStone_AndMatchesTheOdds()
        {
            var f = new PebbleField(5, 64);
            var s = new StoneSlots(f, 13, new[] { 0.04, 0.008, 0.001 });
            int n = 400000, quartz = 0, agate = 0, fossil = 0;
            for (int i = 0; i < n; i++)
            {
                int q = i % 25, slot = i / 25;
                int a = s.SortAt(q, slot);
                Assert.That(s.SortAt(q, slot), Is.EqualTo(a), "same stone, same sort");
                if (a == 0) quartz++; else if (a == 1) agate++; else if (a == 2) fossil++;
            }
            Assert.That(quartz / (double)n, Is.EqualTo(0.04).Within(0.002));
            Assert.That(agate / (double)n, Is.EqualTo(0.008).Within(0.0008));
            Assert.That(fossil / (double)n, Is.EqualTo(0.001).Within(0.0003));
            Assert.That(new StoneSlots(f, 13).SortAt(0, 0), Is.EqualTo(-1), "no sorts configured: all ordinary");
        }

        [Test]
        public void ScoopPicked_PaysTheRareStoneThatWasPicked()
        {
            var session = new GameSession(TestData.Config(), TestData.SmallWorld());
            var f = session.Field;
            // find a visible rare stone somewhere on the heap
            int q = -1, slot = -1, sort = -1;
            var vis = new List<int>();
            for (int c = 0; c < f.CellCount && q < 0; c++)
            {
                if (f.Count(c) == 0) continue;
                session.Slots.Visible(c, 2, vis);
                foreach (int sl in vis)
                {
                    int so = session.Slots.SortAt(c, sl);
                    if (so >= 0) { q = c; slot = sl; sort = so; break; }
                }
            }
            Assert.That(q, Is.GreaterThanOrEqualTo(0), "a small world has rare stones lying on top");
            var def = TestData.Config().sorts[sort];
            int seen = 0;
            session.RareStones += (d, k, v) => { if (d.id == def.id) seen += k; };
            double money = session.State.money;
            Assert.That(session.ScoopPicked(new[] { q }, new[] { slot }), Is.EqualTo(1));
            Assert.That(seen, Is.EqualTo(1));
            Assert.That(session.State.money - money, Is.EqualTo((def.mult - 1) * session.Economy.HandStonePrice).Within(1e-9));
        }

        static (GameSession s, int q, int slot) RareOnTop()
        {
            var session = new GameSession(TestData.Config(), TestData.SmallWorld());
            var f = session.Field;
            var vis = new List<int>();
            for (int c = 0; c < f.CellCount; c++)
            {
                if (f.Count(c) == 0) continue;
                session.Slots.Visible(c, 2, vis);
                foreach (int sl in vis)
                    if (session.Slots.SortAt(c, sl) >= 0) return (session, c, sl);
            }
            return (session, -1, -1);
        }

        [Test]
        public void RareStone_PaysOnlyOnce_EvenWhenTheCellIsRefilled()
        {
            var (s, q, slot) = RareOnTop();
            Assert.That(q, Is.GreaterThanOrEqualTo(0));
            int paid = 0;
            s.RareStones += (d, k, v) => paid += k;
            // take every stone from the rare one up, so the place is on top and gets refilled
            for (int sl = s.Slots.Top(q) - 1; sl >= slot; sl--) { s.State.bag = 0; s.ScoopPicked(new[] { q }, new[] { sl }); }
            int after = paid;
            Assert.That(after, Is.GreaterThanOrEqualTo(1));
            s.Field.Add(q, 30);                    // stones slide in on top: slot numbers are used again
            s.Slots.Sync(q);
            Assert.That(s.Slots.IsPresent(q, slot), Is.True);
            Assert.That(s.Slots.SortAt(q, slot), Is.EqualTo(-1), "the place of a taken rare stone is ordinary now");
            s.State.bag = 0;
            s.ScoopPicked(new[] { q }, new[] { slot });
            Assert.That(paid, Is.EqualTo(after));
        }

        [Test]
        public void RareStone_StaysTakenAfterReload()
        {
            var (s, q, slot) = RareOnTop();
            Assert.That(q, Is.GreaterThanOrEqualTo(0));
            s.ScoopPicked(new[] { q }, new[] { slot });
            Assert.That(s.State.rareTaken, Does.Contain(StoneSlots.Key(q, slot)));
            // a new session with the saved state (gaps are not saved: the slot exists again)
            var json = TestData.Parse<KW.Core.Economy.GameState>(TestData.Write(s.State));
            var s2 = new GameSession(TestData.Config(), TestData.SmallWorld(), json);
            Assert.That(s2.Slots.SortAt(q, slot), Is.EqualTo(-1));
        }

        [Test]
        public void ScoopPicked_ReportsWhichStonesWereTaken()
        {
            var session = new GameSession(TestData.Config(), TestData.SmallWorld());
            var f = session.Field;
            int q = -1;
            for (int i = 0; i < f.CellCount; i++) if (f.Count(i) > 40) { q = i; break; }
            int top = session.Slots.Top(q);
            session.ScoopPicked(new[] { q, q }, new[] { top - 2, top - 3 });   // bucket holds one stone
            Assert.That(session.LastPickTaken, Is.EqualTo(new[] { true, false }));
        }
    }
}
