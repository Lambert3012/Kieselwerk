using KW.Core;
using KW.Core.Economy;
using NUnit.Framework;

namespace KW.Core.Tests
{
    /// <summary>Processing chain behind the belts (docs/plan/11_VERARBEITUNG.md).</summary>
    public class StationTests
    {
        static GameSession NewSession(double money = 1e6)
        {
            var s = new GameSession(TestData.Config(), TestData.SmallWorld());
            s.State.money = money;
            s.State.SetLevel("shov", 2);
            return s;
        }

        static HopperRecord Hopper(GameSession s)
        {
            s.Machines.Buy("arm", 0, 30, 0);
            return s.Belts.Buy(0, 26);
        }

        [Test]
        public void TheCrusher_OpensWithTheFirstBelt_TheNextStationsOneAfterAnother()
        {
            var s = NewSession();
            Assert.That(s.Stations.CanBuy("crusher"), Is.EqualTo(BuyResult.Locked));
            Hopper(s);
            Assert.That(s.Stations.CanBuy("crusher"), Is.EqualTo(BuyResult.Ok));
            Assert.That(s.Stations.CanBuy("washer"), Is.EqualTo(BuyResult.Locked));
            s.Stations.Buy("crusher", 5, 0, 0);
            Assert.That(s.Stations.CanBuy("washer"), Is.EqualTo(BuyResult.Ok));
            Assert.That(s.Stations.CanBuy("polisher"), Is.EqualTo(BuyResult.Locked));
        }

        [Test]
        public void ANewStation_SendsItsBeltToTheSilo_AndAHopperStillSellsAtTheSiloUntilTurned()
        {
            var s = NewSession();
            var h = Hopper(s);
            var c = s.Stations.Buy("crusher", 5, 0, 0);
            Assert.That(c.target, Is.EqualTo(0));
            Assert.That(h.target, Is.EqualTo(0));
            Assert.That(s.Stations.ChainFactor(h.target), Is.EqualTo(1).Within(1e-9));
        }

        [Test]
        public void AChain_MultipliesTheFactors()
        {
            var s = NewSession();
            var h = Hopper(s);
            var c = s.Stations.Buy("crusher", 5, 0, 0);
            var w = s.Stations.Buy("washer", 9, 0, 0);
            Assert.That(s.Stations.Link(h, s.Stations.IndexOf(c) + 1), Is.True);
            Assert.That(s.Stations.Link(c, s.Stations.IndexOf(w) + 1), Is.True);
            Assert.That(s.Stations.ChainFactor(h.target), Is.EqualTo(1.3 * 1.3).Within(1e-9));
        }

        [Test]
        public void Belts_CannotFormALoop()
        {
            var s = NewSession();
            Hopper(s);
            var c = s.Stations.Buy("crusher", 5, 0, 0);
            var w = s.Stations.Buy("washer", 9, 0, 0);
            Assert.That(s.Stations.Link(c, s.Stations.IndexOf(w) + 1), Is.True);
            Assert.That(s.Stations.Link(w, s.Stations.IndexOf(c) + 1), Is.False, "washer -> crusher -> washer");
            Assert.That(s.Stations.Link(c, s.Stations.IndexOf(c) + 1), Is.False, "into itself");
        }

        [Test]
        public void ABottleneck_LetsTheRestThroughUnprocessed()
        {
            var s = NewSession();
            var h = Hopper(s);
            var c = s.Stations.Buy("crusher", 5, 0, 0);
            s.Stations.Link(h, 1);
            s.Stations.Tick(1f);                          // one second of work banked: 6 stones
            double eq = s.Stations.Deliver(h.target, 10);
            Assert.That(eq, Is.EqualTo(6 * 1.3 + 4).Within(1e-9));
            Assert.That(c.processed, Is.EqualTo(6));
            Assert.That(c.passed, Is.EqualTo(4));
            for (int i = 0; i < 100; i++) s.Stations.Tick(1f);   // the feed bunker fills up to 20 s of work
            Assert.That(s.Stations.Deliver(h.target, 1000), Is.EqualTo(120 * 1.3 + 880).Within(1e-9));
        }

        [Test]
        public void Upgrades_RaiseTheThroughput()
        {
            var s = NewSession();
            Hopper(s);
            var c = s.Stations.Buy("crusher", 5, 0, 0);
            double r0 = s.Stations.Throughput(c);
            Assert.That(s.Stations.Upgrade(c), Is.True);
            Assert.That(s.Stations.Throughput(c), Is.EqualTo(r0 * 1.6).Within(1e-9));
        }

        [Test]
        public void TippingTheBucketIntoAHopper_GetsTheChainBonus()
        {
            var s = NewSession();
            var h = Hopper(s);
            s.Stations.Buy("crusher", 5, 0, 0);
            s.Stations.Link(h, 1);
            s.Stations.Tick(1f);
            s.State.SetLevel("bin", 2);
            s.Economy.AddToBag(4);
            double plain = s.Economy.BagValue;
            s.State.machines.Clear();   // only the bucket rides this belt
            double paid = 0;
            s.Network.ArrivedAtSilo += (hand, mach, v) => paid += v;
            Assert.That(s.SellBagInto(h), Is.EqualTo(0), "the hopper pays nothing: the silo does");
            Assert.That(s.State.bag, Is.EqualTo(0));
            for (int i = 0; i < 600; i++) s.Tick(0.1f);
            Assert.That(paid, Is.EqualTo(plain * 1.3).Within(1e-9));
        }

        [Test]
        public void MachinesOnABelt_EarnMoreThroughTheChain()
        {
            var a = NewSession(); var ha = Hopper(a);
            var b = NewSession(); var hb = Hopper(b);
            b.Stations.Buy("crusher", 5, 0, 0);
            b.Stations.Link(hb, 1);
            a.State.money = b.State.money = 0;
            a.State.milestone = b.State.milestone = 99;
            for (int i = 0; i < 1800; i++) { a.Tick(0.1f); b.Tick(0.1f); }
            Assert.That(a.State.stats.machineSold, Is.GreaterThan(10));
            Assert.That(b.State.money, Is.GreaterThan(a.State.money * 1.2));
        }
    }
}
