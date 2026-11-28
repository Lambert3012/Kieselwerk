using System.Collections.Generic;
using System.Linq;
using KW.Core.World;
using NUnit.Framework;

namespace KW.Core.Tests
{
    public class SectorTests
    {
        static GameSession NewSession() => new GameSession(TestData.Config(), TestData.SmallWorld());

        static void Clear(GameSession s, int sector)
        {
            var f = s.Field;
            for (int q = 0; q < f.CellCount; q++)
                if (s.Sectors.At(f.CellX(q), f.CellZ(q)) == sector) f.Take(q, f.Count(q));
        }

        [Test]
        public void Fields_CoverTheMountain_AndKeepLiveCounts()
        {
            var s = NewSession();
            Assert.That(s.Sectors.Count, Is.GreaterThan(3));
            long sum = 0;
            for (int i = 0; i < s.Sectors.Count; i++) sum += s.Sectors.Left(i);
            Assert.That(sum, Is.LessThanOrEqualTo(s.Field.Total));
            Assert.That(sum, Is.GreaterThan(s.Field.Total * 0.9), "almost all pebbles lie in a field");

            int big = Enumerable.Range(0, s.Sectors.Count).OrderByDescending(i => s.Sectors.Initial(i)).First();
            int q = s.Field.CellAt(s.Sectors.CenterX(big), s.Sectors.CenterZ(big));
            long before = s.Sectors.Left(big);
            int got = s.Field.Take(q, 7);
            Assert.That(s.Sectors.Left(big), Is.EqualTo(before - got));
            s.Slide.SettleAll(20);   // slides move pebbles between cells (and fields) but never lose any
            long after = 0;
            for (int i = 0; i < s.Sectors.Count; i++) after += s.Sectors.Left(i);
            long outside = 0;
            for (int c = 0; c < s.Field.CellCount; c++)
                if (s.Sectors.At(s.Field.CellX(c), s.Field.CellZ(c)) < 0) outside += s.Field.Count(c);
            Assert.That(after + outside, Is.EqualTo(s.Field.Total));
        }

        [Test]
        public void ClearingAField_PaysOnce_AndUnlocksTheAchievement()
        {
            var s = NewSession();
            int target = Enumerable.Range(0, s.Sectors.Count).OrderBy(i => s.Sectors.Initial(i)).First();
            var cleared = new List<int>();
            s.SectorCleared += (i, r) => cleared.Add(i);
            double reward = s.SectorReward(target);
            Assert.That(reward, Is.GreaterThan(0));
            double money = s.State.money;
            Clear(s, target);
            s.CheckSectors();
            s.CheckSectors();
            Assert.That(cleared, Is.EqualTo(new[] { target }));
            Assert.That(s.State.money - money, Is.EqualTo(reward).Within(1e-9));
            Assert.That(s.Sectors.Progress(target), Is.EqualTo(1.0));
            s.CheckAchievements();
            Assert.That(KW.Core.Economy.Achievements.Has(s.State, "sector_1"), Is.True);
        }

        [Test]
        public void FieldNames_AreLetterPlusRow_AndUnique()
        {
            var s = NewSession();
            var names = Enumerable.Range(0, s.Sectors.Count).Select(s.Sectors.Name).ToList();
            Assert.That(names.Distinct().Count(), Is.EqualTo(names.Count));
            Assert.That(names.All(n => char.IsUpper(n[0]) && int.TryParse(n.Substring(1), out _)), Is.True);
            Assert.That(names.Any(n => n.StartsWith("A")), Is.True, "letters start at the mountain's west edge");
            Assert.That(names.Any(n => n.EndsWith("1") && n.Length == 2), Is.True, "rows start at 1");
        }

        [Test]
        public void FullMountain_HasAboutAHundredFields()
        {
            var s = new GameSession(TestData.Config(), new WorldSettings());
            TestContext.WriteLine($"fields {s.Sectors.Count}");
            Assert.That(s.Sectors.Count, Is.InRange(70, 140));
            var names = Enumerable.Range(0, s.Sectors.Count).Select(s.Sectors.Name).ToList();
            Assert.That(names.All(n => char.IsUpper(n[0]) && char.IsDigit(n[n.Length - 1])), Is.True);
        }

        [Test]
        public void LoadingASave_RecountsTheFields()
        {
            var a = NewSession();
            int big = Enumerable.Range(0, a.Sectors.Count).OrderByDescending(i => a.Sectors.Initial(i)).First();
            Clear(a, big);
            var counts = a.Field.CopyCounts();
            var b = NewSession();
            b.Field.LoadCounts(counts);
            Assert.That(b.Sectors.IsClear(big), Is.True);
        }
    }
}
