using System.Linq;
using KW.Core.Economy;
using NUnit.Framework;

namespace KW.Core.Tests
{
    public class GradeTests
    {
        [Test]
        public void Split_IsExact_AndKeepsTheLongRunShares()
        {
            var s = new GameState();
            long total = 0;
            for (int i = 0; i < 2000; i++)
            {
                long n = 1 + i % 23;
                var parts = Grades.Split(s, n);
                Assert.That(parts.Sum(), Is.EqualTo(n));
                Assert.That(parts.All(p => p >= 0), Is.True);
                total += n;
            }
            for (int g = 0; g < Grades.All.Length; g++)
                Assert.That(s.gradeStock[g] / (double)total, Is.EqualTo(Grades.All[g].share).Within(0.002), Grades.All[g].en);
            Assert.That(Grades.All.Sum(g => g.share), Is.EqualTo(1.0).Within(1e-9));
        }

        [Test]
        public void SellingWithTheSieve_FillsTheStockpiles_WithoutChangingTheMoney()
        {
            var s = new GameSession(TestData.Config(), TestData.SmallWorld());
            long[] seen = null;
            s.Graded += p => seen = p;
            s.State.bag = 10;
            s.Economy.SellBag();
            Assert.That(seen, Is.Null, "no sieve, no grades");

            s.State.skills.Add(new SkillLevel { id = "sieb", level = 1 });
            s.State.bag = 10;
            double price = s.Economy.BagValue;
            double money = s.State.money;
            s.Economy.SellBag();
            Assert.That(seen, Is.Not.Null);
            Assert.That(seen.Sum(), Is.EqualTo(10));
            Assert.That(s.State.money - money, Is.EqualTo(price).Within(1e-9), "grades are the visible side of the sieve, not a second bonus");
            Assert.That(s.State.gradeStock.Sum(), Is.EqualTo(10));
        }
    }
}
