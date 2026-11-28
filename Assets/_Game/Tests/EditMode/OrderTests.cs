using KW.Core.Economy;
using NUnit.Framework;

namespace KW.Core.Tests
{
    public class OrderTests
    {
        static GameSession NewSession() => new GameSession(TestData.Config(), TestData.SmallWorld());

        [Test]
        public void AnOrder_StartsAtTheFirstTick_SizedToThePlayersPace()
        {
            var s = NewSession();
            s.TickOrders(0.1f);
            var o = s.State.order;
            Assert.That(o, Is.Not.Null);
            Assert.That(o.active, Is.True);
            Assert.That(o.amount, Is.GreaterThanOrEqualTo(10));
            Assert.That(o.reward, Is.GreaterThan(0));
            Assert.That(o.duration, Is.InRange(150f, 330f));
            double pace = Orders.Pace(s.Economy, s.Machines);
            Assert.That(o.amount, Is.LessThan(pace * o.duration), "reachable within the time limit");
        }

        [Test]
        public void DeliveringTheAmount_PaysTheBonusOnce()
        {
            var s = NewSession();
            s.TickOrders(0.1f);
            var o = s.State.order;
            int finished = 0;
            s.OrderFinished += (r, rec) => finished += r;
            double money = s.State.money;
            s.State.stats.sold += o.amount;   // as if sold at the silo
            s.TickOrders(0.1f);
            Assert.That(finished, Is.EqualTo(1));
            Assert.That(s.State.money - money, Is.EqualTo(o.reward).Within(1e-9));
            Assert.That(s.State.stats.ordersDone, Is.EqualTo(1));
            Assert.That(o.active, Is.False);
            s.TickOrders(0.1f);
            Assert.That(s.State.stats.ordersDone, Is.EqualTo(1), "paid only once");
            s.TickOrders(10f);
            Assert.That(s.State.order.active, Is.True, "the next customer calls after a short break");
        }

        [Test]
        public void AnOrderRunsOut_WithoutPenalty()
        {
            var s = NewSession();
            s.TickOrders(0.1f);
            int finished = 0;
            s.OrderFinished += (r, rec) => finished = r;
            double money = s.State.money;
            s.TickOrders(s.State.order.timeLeft + 1f);
            Assert.That(finished, Is.EqualTo(-1));
            Assert.That(s.State.money, Is.EqualTo(money));
        }

        [Test]
        public void MachineDeliveries_CountToo()
        {
            var s = NewSession();
            s.TickOrders(0.1f);
            s.State.stats.dugByMachines += 7;
            Assert.That(Orders.Progress(s.State), Is.EqualTo(System.Math.Min(7, s.State.order.amount)));
        }

        [Test]
        public void GradeOrders_AreServedFromTheStockpile()
        {
            var s = NewSession();
            s.State.skills.Add(new SkillLevel { id = "sieb", level = 1 });
            OrderRecord o = null;
            for (int i = 0; i < 40 && (o == null || o.grade < 0); i++)
            {
                if (s.State.order != null) s.State.order.active = false;
                if (s.State.order != null) s.State.order.cooldown = 0;
                s.TickOrders(0.01f);
                o = s.State.order;
            }
            Assert.That(o.grade, Is.GreaterThanOrEqualTo(0), "with the sieve some customers want a grain size");
            s.State.gradeStock = new long[Grades.All.Length];
            s.State.gradeStock[o.grade] = o.amount + 5;
            double money = s.State.money;
            s.TickOrders(0.01f);
            Assert.That(s.State.stats.ordersDone, Is.EqualTo(1));
            Assert.That(s.State.gradeStock[o.grade], Is.EqualTo(5), "the order empties the pile by its amount");
            Assert.That(s.State.money - money, Is.EqualTo(o.reward).Within(1e-9));
        }

        [TestCase(7, 10)]
        [TestCase(43, 45)]
        [TestCase(137, 140)]
        [TestCase(2468, 2500)]
        public void Amounts_AreNiceNumbers(long raw, long nice) => Assert.That(Orders.Nice(raw), Is.EqualTo(nice));
    }
}
