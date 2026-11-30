using System.Linq;
using KW.Core.Economy;
using NUnit.Framework;

namespace KW.Core.Tests
{
    public class MachineTests
    {
        static GameSession NewSession(double money = 1e6)
        {
            var s = new GameSession(TestData.Config(), TestData.SmallWorld());
            s.State.money = money;
            s.State.SetLevel("shov", 2);   // the first machine comes after the spade
            return s;
        }

        [Test]
        public void TheCrane_EmptiesTheFullestSkipWithoutABelt_IntoTheSilo()
        {
            var s = NewSession(1e6);
            s.State.milestone = 99;
            var a = s.Machines.Buy("arm", -400, -400, 0);
            var b = s.Machines.Buy("arm", -420, -400, 0);
            var c = s.Machines.Buy("arm", -440, -400, 0);
            a.stock = 50; b.stock = 200; c.stock = 10;
            Assert.That(s.Crane.Buy(), Is.EqualTo(BuyResult.Ok));
            double money0 = s.State.money;
            for (int i = 0; i < (int)(s.Crane.Cycle / 0.1f) + 2; i++) s.Tick(0.1f);
            Assert.That(b.stock, Is.EqualTo(0), "the fullest skip went first");
            Assert.That(s.State.money - money0, Is.EqualTo(200 * s.Economy.PricePerPebble).Within(1e-6));
            Assert.That(a.stock + c.stock, Is.EqualTo(60));
        }

        [Test]
        public void AnIdleMachine_DrivesAfterTheGravel_AndDigsAgain()
        {
            var s = NewSession(10);
            s.State.milestone = 99;
            // find the mountain foot on x = 0 and stand 6 m in front of it: nothing in reach (1.6 m)
            float foot = 0;
            while (s.Field.Count(s.Field.CellAt(0, foot)) < 2 && foot < 100) foot += 1;
            var m = s.Machines.Buy("arm", 0, foot - 6f, 0);
            Assert.That(s.Machines.Target(m), Is.LessThan(0), "starts with nothing in reach");
            float x0 = m.x, z0 = m.z;
            for (int i = 0; i < 200; i++) s.Tick(0.1f);   // 20 s
            Assert.That(System.Math.Abs(m.x - x0) + System.Math.Abs(m.z - z0), Is.GreaterThan(0.3f), "drove towards the gravel");
            Assert.That(m.dug, Is.GreaterThan(0), "and digs again");
        }

        [Test]
        public void TechSkills_AreGeneratedOncePerMachine_AsAChain()
        {
            var cfg = TestData.Config();
            cfg.GenerateTechSkills();
            cfg.GenerateTechSkills();
            var tech = cfg.skills.Where(k => k.id.StartsWith("tech_")).ToArray();
            Assert.That(tech.Length, Is.EqualTo(cfg.machines.Length));
            Assert.That(cfg.Skill("tech_arm").requires, Is.Empty);
            Assert.That(cfg.Skill("tech_mini").requires, Is.EqualTo(new[] { "tech_arm" }));
            Assert.That(cfg.Skill("tech_arm").CostForLevel(0), Is.EqualTo(60).Within(1e-9), "6 x 10 EUR");
            Assert.That(cfg.Validate(), Is.Empty);
        }

        [Test]
        public void TheFirstMachine_NeedsTheSpade()
        {
            var s = new GameSession(TestData.Config(), TestData.SmallWorld());
            s.State.money = 1e6;
            s.State.SetLevel("shov", 1);
            Assert.That(s.Machines.CanBuy("arm"), Is.EqualTo(BuyResult.Locked));
            s.State.SetLevel("shov", 2);
            Assert.That(s.Machines.CanBuy("arm"), Is.EqualTo(BuyResult.Ok));
        }

        [Test]
        public void EachFurtherMachine_Costs25PercentMore()
        {
            var s = NewSession();
            Assert.That(s.Machines.NextCost("arm"), Is.EqualTo(10).Within(1e-9));
            s.Machines.Buy("arm", 0, 30, 0);
            Assert.That(s.Machines.NextCost("arm"), Is.EqualTo(12.5).Within(1e-9));
            Assert.That(s.State.money, Is.EqualTo(1e6 - 10).Within(1e-6));
        }

        [Test]
        public void Buying_WithoutMoney_Fails()
        {
            var s = NewSession(3);
            Assert.That(s.Machines.Buy("arm", 0, 30, 0), Is.Null);
            Assert.That(s.State.machines, Is.Empty);
        }

        [Test]
        public void LaterMachines_NeedTheTechOfTheMachineBefore()
        {
            var s = NewSession();
            Assert.That(s.Machines.CanBuy("arm"), Is.EqualTo(BuyResult.Ok));
            Assert.That(s.Machines.CanBuy("mini"), Is.EqualTo(BuyResult.Locked));
            Assert.That(s.Machines.Buy("mini", 0, 30, 0), Is.Null);
            s.State.SetLevel("tech_arm", 1);
            Assert.That(s.Machines.CanBuy("mini"), Is.EqualTo(BuyResult.Ok));
        }

        [Test]
        public void Machine_DigsIntoItsBin_SellsNothingByItself_AndStopsWhenFull()
        {
            var s = NewSession(10);
            var m = s.Machines.Buy("arm", 0, 30, 0);     // at the mountain foot
            s.State.milestone = 99;                      // keep milestone rewards out of the sum
            double money0 = s.State.money;
            long before = s.Field.Total;
            for (int i = 0; i < 100; i++) s.Tick(0.1f);  // 10 s at the arm's rate
            long expect = (long)System.Math.Round(s.Machines.Rate("arm") * 10);
            Assert.That(before - s.Field.Total, Is.EqualTo(expect).Within(1));
            Assert.That(m.stock, Is.EqualTo(before - s.Field.Total), "the stones wait in the machine's bin");
            Assert.That(s.State.money, Is.EqualTo(money0), "no money until unloaded");
            for (int i = 0; i < 2000; i++) s.Tick(0.1f); // long enough to fill the bin
            Assert.That(m.stock, Is.EqualTo(s.Machines.Capacity(m)));
            Assert.That(s.Machines.IsFull(m), Is.True);
            long dug = m.dug;
            for (int i = 0; i < 100; i++) s.Tick(0.1f);
            Assert.That(m.dug, Is.EqualTo(dug), "a full machine stops digging");
        }

        [Test]
        public void UnloadingByHand_FillsTheBucket_AndSellingPays()
        {
            var s = NewSession(10);
            var m = s.Machines.Buy("arm", 0, 30, 0);
            s.State.milestone = 99;
            for (int i = 0; i < 300; i++) s.Tick(0.1f);
            long stock = m.stock;
            Assert.That(stock, Is.GreaterThan(0));
            int got = s.Machines.Unload(m, s.Economy.Room);
            s.Economy.AddToBag(got);
            Assert.That(m.stock, Is.EqualTo(stock - got));
            Assert.That(s.State.bag, Is.EqualTo(got));
            Assert.That(s.Economy.SellBag(), Is.GreaterThan(0));
        }

        [Test]
        public void AHopperNextToTheMachine_SellsAtTheFullPrice_AndEmptiesTheBin()
        {
            var s = NewSession(10);
            var m = s.Machines.Buy("arm", 0, 30, 0);
            s.State.milestone = 99;
            for (int i = 0; i < 100; i++) s.Tick(0.1f);
            Assert.That(m.stock, Is.GreaterThan(0));
            s.State.money = 1000;
            Assert.That(s.Belts.Buy(0, 26), Is.Not.Null);
            double money0 = s.State.money;
            for (int i = 0; i < 600; i++) s.Tick(0.1f);   // the stones ride ~26 m to the silo before they pay
            Assert.That(m.stock, Is.EqualTo(0), "the belt took the bin");
            Assert.That(s.State.money - money0, Is.EqualTo(s.State.stats.machineSold * s.Economy.PricePerPebble).Within(1e-6));
            Assert.That(s.State.stats.machineSold, Is.GreaterThan(5));
        }

        [Test]
        public void Machine_WithoutGravelInReach_IsIdle()
        {
            var s = NewSession();
            s.Machines.Buy("arm", -400, -400, 0);          // far outside the world: no gravel within the 20 m it would drive
            for (int i = 0; i < 100; i++) s.Tick(0.1f);
            Assert.That(s.State.stats.dugByMachines, Is.EqualTo(0));
        }

        [Test]
        public void NightShift_DigsWhileAway_OnlyWithTheSkill_AndCapped()
        {
            var s = NewSession(10);
            s.Machines.Buy("arm", 0, 30, 0);
            s.State.milestone = 99;
            Assert.That(s.RunOffline(3600), Is.EqualTo(0), "no night shift skill");
            s.State.SetLevel("offl", 1);
            long before = s.Field.Total;
            s.State.money = 1000;
            s.Belts.Buy(0, 26);                                    // only belted machines earn while away
            double money0 = s.State.money;
            double v = s.RunOffline(10 * 3600);                    // 10 h away, 2 h allowed
            double twoHours = s.Machines.Rate("arm") * 7200;
            Assert.That(before - s.Field.Total, Is.EqualTo(twoHours).Within(twoHours * 0.002 + 2), "the arm's rate for 2 h");
            // paid is what reached the silo; the rest still rides on the belt (nothing lost)
            Assert.That(v, Is.EqualTo(s.State.stats.machineSold * s.Economy.PricePerPebble).Within(1e-6));
            Assert.That(s.State.stats.machineSold + s.Network.StonesOnBelts, Is.EqualTo(before - s.Field.Total));
        }

        [Test]
        public void Tech_AndMaintenanceCrew_RaiseIncome_BigSkipsRaiseTheBin()
        {
            var s = NewSession();
            var m = s.Machines.Buy("arm", 0, 30, 0);
            Assert.That(s.Machines.IncomePerSecond, Is.EqualTo(0), "no belt, no income");
            s.State.money = 1000;
            s.Belts.Buy(0, 26);
            double baseIncome = s.Machines.IncomePerSecond;
            Assert.That(baseIncome, Is.GreaterThan(0));
            s.State.SetLevel("tech_arm", 2);
            s.State.SetLevel("crew", 1);
            Assert.That(s.Machines.IncomePerSecond, Is.EqualTo(baseIncome * 1.3 * 1.1).Within(1e-9));
            long cap = s.Machines.Capacity(m);
            s.State.SetLevel("truck", 2);
            Assert.That(s.Machines.Capacity(m), Is.GreaterThanOrEqualTo(cap * 2 - 1), "twice the skip (rounding)");
        }
    }
}
