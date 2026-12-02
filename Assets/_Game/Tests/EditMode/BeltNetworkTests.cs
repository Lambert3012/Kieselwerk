using KW.Core.Economy;
using NUnit.Framework;

namespace KW.Core.Tests
{
    /// <summary>Plan 16 step 1.1 / spec 12 part A: belts carry, stations process, money only in the silo.</summary>
    public class BeltNetworkTests
    {
        static (GameSession s, BeltNetwork net, HopperRecord h) Setup(float length = 12f)
        {
            var s = new GameSession(TestData.Config(), TestData.SmallWorld());
            var h = new HopperRecord { x = 0, z = 0, target = 0 };
            s.State.hoppers.Add(h);
            var net = new BeltNetwork(s.Config, s.Economy, s.Stations) { SiloX = length, SiloZ = 0 };
            return (s, net, h);
        }

        static void Run(BeltNetwork net, float seconds, float dt = 0.05f)
        {
            for (float t = 0; t < seconds; t += dt) net.Tick(dt);
        }

        [Test]
        public void Stones_EarnNothing_UntilTheyFallIntoTheSilo()
        {
            var (_, net, h) = Setup(12f);
            long arrived = 0; double money = 0;
            net.ArrivedAtSilo += (hand, mach, v) => { arrived += hand + mach; money += v; };
            net.Feed(h, 10, 0.5, false);
            Run(net, 12f / net.Speed - 0.5f);
            Assert.That(arrived, Is.EqualTo(0), "still on the belt");
            Assert.That(net.StonesOnBelts, Is.EqualTo(10));
            Run(net, 10 * net.Gap / net.Speed + 2f);
            Assert.That(arrived, Is.EqualTo(10));
            Assert.That(money, Is.EqualTo(5.0).Within(1e-9));
            Assert.That(net.StonesOnBelts, Is.EqualTo(0));
        }

        [Test]
        public void ASteadyFlowBelowCapacity_RidesAsSingleStones_AndArrivesAtTheSameRate()
        {
            var (_, net, h) = Setup(20f);
            long arrived = 0;
            net.ArrivedAtSilo += (hand, mach, v) => arrived += hand + mach;
            int maxBundle = 0;
            double acc = 0;
            for (int i = 0; i < 1800; i++)            // 90 s at 3 stones/s (belt carries ~3.7/s)
            {
                acc += 3.0 * 0.05;
                int n = (int)acc; acc -= n;
                net.Feed(h, n, 1, true);
                net.Tick(0.05f);
                foreach (var st in net.Line(h).Stones) maxBundle = System.Math.Max(maxBundle, st.Count);
                if (i == 600) arrived = 0;            // measure after the belt filled up
            }
            Assert.That(maxBundle, Is.EqualTo(1), "below capacity every belt stone is one stone");
            Assert.That(net.Line(h).Flow, Is.EqualTo(3.0).Within(0.4), "the belt scale reads the flow");
            Assert.That(arrived / 60.0, Is.EqualTo(3.0).Within(0.3));
        }

        [Test]
        public void BeltStages_AreUnlockedByBeltMotors_AndCostPerMetre()
        {
            var (s, net, h) = Setup(20f);
            var l = net.Line(h);
            s.State.money = 1e6;
            Assert.That(net.CanUpgrade(l), Is.EqualTo(BuyResult.Locked), "stage II needs Belt motors 1");
            s.State.SetLevel("bspd", 1);
            Assert.That(net.CanUpgrade(l), Is.EqualTo(BuyResult.Ok));
            double cost = net.UpgradeCost(l);
            Assert.That(cost, Is.EqualTo(System.Math.Max(5, l.Length * 0.5)).Within(1e-6));   // 0.50 €/m since 03.12. (only speed)
            Assert.That(net.Upgrade(l), Is.True);
            Assert.That(h.stage, Is.EqualTo(1));
            Assert.That(s.State.money, Is.EqualTo(1e6 - cost).Within(1e-6));
            Assert.That(net.CanUpgrade(l), Is.EqualTo(BuyResult.Locked), "stage III needs Belt motors 2");
            Assert.That(net.Capacity(l), Is.GreaterThan(6.0));
        }

        static (long waiting, int maxBundle) SteadyFeed(BeltNetwork net, HopperRecord h, double perSecond, float seconds)
        {
            double acc = 0; int maxBundle = 0;
            for (float t = 0; t < seconds; t += 0.05f)
            {
                acc += perSecond * 0.05;
                int n = (int)acc; acc -= n;
                net.Feed(h, n, 1, true);
                net.Tick(0.05f);
                foreach (var st in net.Line(h).Stones) maxBundle = System.Math.Max(maxBundle, st.Count);
            }
            return (net.Line(h).Waiting, maxBundle);
        }

        [Test]
        public void AStageIBelt_CarriesEverything_ItsStonesStandForSeveral_StageIIIsFaster()
        {
            // user 03.12.: belts never jam – stage I bundles what it cannot carry one by one, stages only add speed
            var (_, a, ha) = Setup(15f);
            var (_, b, hb) = Setup(15f);
            hb.stage = 1;
            Assert.That(a.Capacity(a.Line(ha)), Is.LessThan(9), "stage I carries less than 9 single stones/s");
            Assert.That(b.SpeedOf(b.Line(hb)), Is.GreaterThan(a.SpeedOf(a.Line(ha))), "stage II runs faster");
            var ra = SteadyFeed(a, ha, 9, 60);
            var rb = SteadyFeed(b, hb, 9, 60);
            Assert.That(ra.maxBundle, Is.GreaterThan(1), "stage I bundles");
            Assert.That(ra.waiting, Is.LessThan(30), "and keeps up: no backlog in the hopper");
            Assert.That(rb.waiting, Is.LessThan(30));
        }

        [Test]
        public void OnlyBeyondStageIV_OneBeltStoneStandsForSeveral()
        {
            var (_, net, h) = Setup(15f);
            h.stage = 3;
            var r = SteadyFeed(net, h, 80, 60);   // stage IV carries ~36/s
            Assert.That(r.maxBundle, Is.GreaterThan(1));
            Assert.That(r.waiting, Is.LessThan(200), "bundles drain the flow");
        }

        [Test]
        public void BigTicks_GiveTheSameThroughput_AsSmallTicks()
        {
            var (_, a, ha) = Setup(6f);
            var (_, b, hb) = Setup(6f);
            long na = 0, nb = 0;
            a.ArrivedAtSilo += (x, y, v) => na += x + y;
            b.ArrivedAtSilo += (x, y, v) => nb += x + y;
            a.Feed(ha, 5000, 1, false);
            b.Feed(hb, 5000, 1, false);
            Run(a, 120f, 0.02f);
            Run(b, 120f, 2f);         // night shift steps
            Assert.That(nb, Is.EqualTo(na).Within(na * 0.08));
        }

        [Test]
        public void TheChain_MultipliesTheValue_OnTheWayToTheSilo()
        {
            var (s, net, h) = Setup();
            var crusher = new StationRecord { type = "crusher", x = 8, z = 0, target = 0 };
            s.State.stations.Add(crusher);
            h.target = 1;
            net.Remeasure();
            double money = 0; long arrived = 0;
            net.ArrivedAtSilo += (hand, mach, v) => { money += v; arrived += hand + mach; };
            net.Feed(h, 20, 1.0, false);
            Run(net, 120f);
            double f = s.Stations.Def("crusher").factor;
            Assert.That(arrived, Is.EqualTo(20));
            Assert.That(money, Is.EqualTo(20 * f).Within(1e-6));
            Assert.That(crusher.processed, Is.EqualTo(20));
        }

        [Test]
        public void ASlowStation_LetsTheRestPassUnprocessed_NothingJams_AndNoStoneIsLost()
        {
            var (s, net, h) = Setup();
            var crusher = new StationRecord { type = "crusher", x = 6, z = 0, target = 0 };
            s.State.stations.Add(crusher);
            h.target = 1;
            net.Remeasure();
            long arrived = 0;
            net.ArrivedAtSilo += (hand, mach, v) => arrived += hand + mach;
            // two hoppers on one crusher: far more arrives than it can crush
            var h2 = new HopperRecord { x = 0, z = 3, target = 1 };
            s.State.hoppers.Add(h2);
            const long fed = 3000;
            net.Feed(h, fed / 2, 1.0, true);
            net.Feed(h2, fed / 2, 1.0, false);
            long maxWaiting = 0;
            for (int i = 0; i < 2400; i++)
            {
                net.Tick(0.05f);
                maxWaiting = System.Math.Max(maxWaiting, net.Line(h).Waiting + net.Line(h2).Waiting);
                Assert.That(net.Line(h).Jammed || net.Line(h2).Jammed, Is.False, "belts never jam");
                Assert.That(arrived + net.StonesOnBelts + net.StonesInStations, Is.EqualTo(fed), "conserved at tick " + i);
                Assert.That(net.Bunkered(crusher), Is.LessThanOrEqualTo(net.BunkerCapacity(crusher) + 1000));
            }
            Assert.That(crusher.passed, Is.GreaterThan(0), "the rest rides past the full crusher unprocessed");
            Assert.That(crusher.processed, Is.GreaterThan(0), "it still crushes what it can");
            Assert.That(arrived, Is.EqualTo(fed), "everything reached the silo within two minutes");
        }

        [Test]
        public void AFullHopper_StopsTheMachines_TheyFillTheirSkipInstead()
        {
            var s = new GameSession(TestData.Config(), TestData.SmallWorld());
            s.State.money = 1e6;
            s.State.SetLevel("shov", 2);
            s.State.milestone = 99;
            var m = s.Machines.Buy("arm", 0, 30, 0);
            var h = s.Belts.Buy(0, 26);
            s.Network.HopperCapacity = 5;
            s.Network.Speed = 0;                        // its belt stands still: nothing drains (and the hopper stays small)
            s.Network.Feed(h, 5, 1, false);            // the hopper is full
            Assert.That(s.Network.CanAccept(h), Is.False);
            var ledger = new StoneLedger(s);
            for (int i = 0; i < 200; i++) s.Tick(0.1f);
            Assert.That(s.Network.Backlog(h), Is.EqualTo(5), "no machine stone went into the full hopper");
            Assert.That(m.stock, Is.GreaterThan(0), "the arm dug into its own skip");
            Assert.That(ledger.Drift, Is.EqualTo(0));
        }

        [Test]
        public void SaveV4_KeepsEveryStoneOnTheBelts_AndInTheBunkers()
        {
            var a = new GameSession(TestData.Config(), TestData.SmallWorld());
            var h = new HopperRecord { x = 0, z = 0, target = 1 };
            a.State.hoppers.Add(h);
            a.State.stations.Add(new StationRecord { type = "crusher", x = 8, z = 0, target = 0 });
            a.Network.SiloX = 30; a.Network.Remeasure();
            a.Network.Feed(h, 900, 0.5, true);
            for (int i = 0; i < 300; i++) a.Network.Tick(0.1f);
            long onBelts = a.Network.StonesOnBelts, inBunkers = a.Network.StonesInStations;
            double value = a.Network.ValueInTransit;
            Assert.That(inBunkers, Is.GreaterThan(0), "the test needs stones in a bunker");
            a.FlushForSave();
            var json = TestData.Write(a.State);

            var b = new GameSession(TestData.Config(), TestData.SmallWorld(), TestData.Parse<GameState>(json));
            Assert.That(b.Network.StonesOnBelts + b.Network.StonesInStations, Is.EqualTo(onBelts + inBunkers));
            Assert.That(b.Network.StonesInStations, Is.EqualTo(inBunkers));
            Assert.That(b.Network.ValueInTransit, Is.EqualTo(value).Within(1e-6));
            double paid = 0; long mach = 0;
            b.Network.ArrivedAtSilo += (x, y, v) => { paid += v; mach += y; };
            for (int i = 0; i < 6000; i++) b.Network.Tick(0.1f);
            Assert.That(paid, Is.GreaterThan(value * 0.99), "paid at least the saved value (crusher multiplies the unprocessed part)");
            Assert.That(b.Network.StonesOnBelts + b.Network.StonesInStations, Is.EqualTo(0), "everything reached the silo");
            Assert.That(mach, Is.EqualTo(onBelts + inBunkers), "machine stones stay machine stones");
        }

        [Test]
        public void AnOldV3State_WithoutBeltLists_StillLoads()
        {
            var a = new GameSession(TestData.Config(), TestData.SmallWorld());
            a.State.beltLines = null;
            a.State.bunkers = null;
            var json = TestData.Write(a.State);
            var b = new GameSession(TestData.Config(), TestData.SmallWorld(), TestData.Parse<GameState>(json));
            Assert.That(b.Network.StonesOnBelts, Is.EqualTo(0));
            b.FlushForSave();
        }

        [Test]
        public void TippingOntoTheBelt_FillsGapsBehindTheSpot_AndTakingOneOff_Works()
        {
            var (_, net, h) = Setup(20f);
            var l = net.Line(h);
            net.InsertAt(l, 10f, 12, 0.5, false);
            Assert.That(net.StonesOnBelts, Is.EqualTo(12));
            for (int i = 1; i < l.Stones.Count; i++)
                Assert.That(l.Stones[i - 1].Pos - l.Stones[i].Pos, Is.GreaterThanOrEqualTo(net.Gap * 0.9f - 1e-4f), "gap kept, front first");
            Assert.That(l.Stones[0].Pos, Is.LessThanOrEqualTo(14f), "spread around the spot");
            Assert.That(net.TakeAt(l, 9.1f, 0.5f, out var st), Is.True);
            Assert.That(st.Count, Is.EqualTo(1));
            Assert.That(net.StonesOnBelts, Is.EqualTo(11));
            Assert.That(net.TakeAt(l, 19.5f, 0.3f, out _), Is.False, "nothing there");
            long arrived = 0; double paid = 0;
            net.ArrivedAtSilo += (x, y, v) => { arrived += x + y; paid += v; };
            for (int i = 0; i < 400; i++) net.Tick(0.05f);
            Assert.That(arrived, Is.EqualTo(11));
            Assert.That(paid, Is.EqualTo(5.5).Within(1e-9));
        }

        [Test]
        public void TippingMoreThanTheBeltHasRoomFor_RidesAsOneBundle()
        {
            var (_, net, h) = Setup(3f);
            var l = net.Line(h);
            net.InsertAt(l, 1f, 200, 1, false);
            Assert.That(net.StonesOnBelts, Is.EqualTo(200));
            Assert.That(l.Stones.Count, Is.LessThan(3f / net.Gap + 4), "the belt holds what fits, the rest is one bundle");
            Assert.That(net.TakeAt(l, 1f, 3f, out var one), Is.True);
            Assert.That(one.Count, Is.EqualTo(1), "one stone off a bundle");
            Assert.That(net.StonesOnBelts, Is.EqualTo(199));
        }

        [Test]
        public void PlannedSkills_WithoutEffect_CannotBeBought()
        {
            var s = new GameSession(TestData.Config(), TestData.SmallWorld());
            s.State.money = 1e9;
            s.State.SetLevel("bspd", 4);
            foreach (var id in new[] { "interest" })
                Assert.That(s.Economy.CanBuy(id), Is.EqualTo(BuyResult.Locked), id + " is planned, not built");
        }

        [Test]
        public void TheDowsingRod_MarksAShrinkingAreaThatAlwaysHoldsTheDiamond()
        {
            var s = new GameSession(TestData.Config(), TestData.SmallWorld());
            s.EnsureTreasures();
            Assert.That(s.DowseArea(), Is.Null, "nothing without the skill");
            int ds = s.DiamondSector;
            Assume.That(ds, Is.GreaterThanOrEqualTo(0));
            int last = int.MaxValue;
            for (int lvl = 1; lvl <= 3; lvl++)
            {
                s.State.SetLevel("dowse", lvl);
                var area = s.DowseArea();
                Assert.That(area, Does.Contain(ds), "level " + lvl);
                Assert.That(area.Count, Is.LessThanOrEqualTo((9 - 2 * lvl) * (9 - 2 * lvl)));
                Assert.That(area.Count, Is.LessThanOrEqualTo(last));
                last = area.Count;
            }
        }

        [Test]
        public void ABeltWithCorners_IsAsLongAsItsSections()
        {
            var (_, net, h) = Setup(5f);                 // silo at (5, 0)
            h.path = new[] { 0f, 0f, 4f, 5f, 0f, 4f };  // up 4 m, across 5 m, then down to the silo
            net.Remeasure();
            Assert.That(net.Line(h).Length, Is.EqualTo(13f).Within(1e-3f));
            h.path = null;                               // old saves: straight
            net.Remeasure();
            Assert.That(net.Line(h).Length, Is.EqualTo(5f).Within(1e-3f));
        }

        [Test]
        public void TakingABeltDown_PaysItBack_AndItsStonesRunOffWithoutLoss()
        {
            var s = new GameSession(TestData.Config(), TestData.SmallWorld());
            s.State.money = 1e6;
            s.State.SetLevel("shov", 2);
            s.Machines.Buy("arm", 0, 30, 0);
            var h = s.Belts.Buy(0, 26);
            s.Network.Feed(h, 50, 0.1, true);
            for (int i = 0; i < 20; i++) s.Network.Tick(0.05f);
            var ledger = new StoneLedger(s);
            double money0 = s.State.money, refund = s.Belts.RefundValue;
            s.Network.Flush(s.Network.Line(h));
            Assert.That(s.Belts.Remove(h), Is.EqualTo(refund).Within(1e-9));
            Assert.That(s.State.hoppers.Contains(h), Is.False);
            Assert.That(s.Network.StonesOnBelts, Is.EqualTo(0));
            Assert.That(s.State.money - money0, Is.EqualTo(refund + 50 * 0.1).Within(1e-6), "refund + the 50 stones sold");
            Assert.That(ledger.Drift, Is.EqualTo(0));
        }

        [Test]
        public void RareSorts_PayTheirBonus_AndOnAverageAHandStoneIsWorthTheSiloPrice()
        {
            var s = new GameSession(TestData.Config(), TestData.SmallWorld());
            Assert.That(s.Economy.SortAverage, Is.GreaterThan(1.0));
            int rares = 0; double bonus = 0;
            s.RareStones += (d, k, v) => { rares += k; bonus += v; };
            const int n = 200000;
            for (int i = 0; i < n / 100; i++) s.RollSorts(100);
            double perStone = (n * s.Economy.HandStonePrice + bonus) / n;
            Assert.That(perStone, Is.EqualTo(s.Economy.PricePerPebble).Within(s.Economy.PricePerPebble * 0.04), "neutral on average");
            Assert.That(rares, Is.GreaterThan(n * 0.04), "rare sorts do turn up");
        }

        [Test]
        public void MachineStones_StayMachineStones_UntilTheSilo()
        {
            var (_, net, h) = Setup(5f);
            long hand = 0, mach = 0;
            net.ArrivedAtSilo += (x, y, v) => { hand += x; mach += y; };
            net.Feed(h, 7, 1, true);
            net.Feed(h, 3, 1, false);
            Run(net, 30f);
            Assert.That(mach + hand, Is.EqualTo(10));
            Assert.That(mach, Is.EqualTo(7));
        }
    }
}
