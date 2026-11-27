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
            return s;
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
            Assert.That(cfg.Skill("tech_arm").CostForLevel(0), Is.EqualTo(24).Within(1e-9), "6 x 4 EUR");
            Assert.That(cfg.Validate(), Is.Empty);
        }

        [Test]
        public void EachFurtherMachine_Costs25PercentMore()
        {
            var s = NewSession();
            Assert.That(s.Machines.NextCost("arm"), Is.EqualTo(4).Within(1e-9));
            s.Machines.Buy("arm", 0, 30, 0);
            Assert.That(s.Machines.NextCost("arm"), Is.EqualTo(5).Within(1e-9));
            Assert.That(s.State.money, Is.EqualTo(1e6 - 4).Within(1e-6));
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
        public void Machine_DigsAtItsRate_AndTheTruckPaysHalfPrice()
        {
            var s = NewSession(4);
            var m = s.Machines.Buy("arm", 0, 30, 0);     // at the mountain foot
            s.State.milestone = 99;                      // keep milestone rewards out of the sum
            long before = s.Field.Total;
            for (int i = 0; i < 100; i++) s.Tick(0.1f);  // 10 s at 0.5 pebbles/s
            long dug = before - s.Field.Total;
            Assert.That(dug, Is.EqualTo(5));
            Assert.That(m.dug, Is.EqualTo(5));
            Assert.That(s.State.money, Is.EqualTo(5 * 0.05 * 0.5).Within(1e-9));
        }

        [Test]
        public void Machine_WithoutGravelInReach_IsIdle()
        {
            var s = NewSession();
            s.Machines.Buy("arm", 0, -15, 0);              // empty yard
            for (int i = 0; i < 100; i++) s.Tick(0.1f);
            Assert.That(s.State.stats.dugByMachines, Is.EqualTo(0));
        }

        [Test]
        public void NightShift_DigsWhileAway_OnlyWithTheSkill_AndCapped()
        {
            var s = NewSession(4);
            s.Machines.Buy("arm", 0, 30, 0);
            s.State.milestone = 99;
            Assert.That(s.RunOffline(3600), Is.EqualTo(0), "no night shift skill");
            s.State.SetLevel("offl", 1);
            long before = s.Field.Total;
            double v = s.RunOffline(10 * 3600);                    // 10 h away, 2 h allowed
            Assert.That(before - s.Field.Total, Is.EqualTo(3600).Within(2), "0.5 pebbles/s for 2 h");
            Assert.That(v, Is.EqualTo((before - s.Field.Total) * s.Machines.TruckPrice).Within(1e-6));
        }

        [Test]
        public void Tech_MaintenanceCrew_AndTruckPickup_RaiseIncome()
        {
            var s = NewSession();
            s.Machines.Buy("arm", 0, 30, 0);
            double baseIncome = s.Machines.IncomePerSecond;
            s.State.SetLevel("tech_arm", 2);
            s.State.SetLevel("crew", 1);
            s.State.SetLevel("truck", 4);
            Assert.That(s.Machines.IncomePerSecond, Is.EqualTo(baseIncome * 1.3 * 1.1 * (0.9 / 0.5)).Within(1e-9));
        }
    }
}
