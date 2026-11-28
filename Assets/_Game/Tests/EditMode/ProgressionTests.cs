using System;
using System.Linq;
using KW.Core.Economy;
using KW.Core.Save;
using NUnit.Framework;

namespace KW.Core.Tests
{
    public class ProgressionTests
    {
        static GameSession NewSession(GameState s = null) => new GameSession(TestData.Config(), TestData.SmallWorld(), s);

        [Test]
        public void Stars_FollowASquareRootOfLifetimeEarnings()
        {
            var c = TestData.Config();
            var s = new GameState();
            Assert.That(Prestige.TotalStars(c, s), Is.EqualTo(0));
            s.stats.earned = c.prestigeBase;
            Assert.That(Prestige.TotalStars(c, s), Is.EqualTo(1));
            s.stats.earned = c.prestigeBase * 4 - 1;
            Assert.That(Prestige.TotalStars(c, s), Is.EqualTo(1));
            s.stats.earned = c.prestigeBase * 4;
            Assert.That(Prestige.TotalStars(c, s), Is.EqualTo(2));
            Assert.That(Prestige.NextStarAt(c, s), Is.EqualTo(c.prestigeBase * 9));
            s.meta.stars = 1;
            Assert.That(Prestige.Pending(c, s), Is.EqualTo(1));
        }

        [Test]
        public void SellingTheWorks_KeepsStarsStatsAndAchievements_AndResetsTheRun()
        {
            var c = TestData.Config();
            var s = new GameState { money = 5000, bag = 12, goal = 9, milestone = 3, diamondState = 2 };
            s.stats.earned = c.prestigeBase * 9;    // 3 stars
            s.stats.runEarned = 777;
            s.stats.dugByHand = 4242;
            s.skills.Add(new SkillLevel { id = "shov", level = 3 });
            s.machines.Add(new MachineRecord { type = "grabber" });
            s.meta.achievements.Add("first_pebble");

            var n = Prestige.Reset(c, s);
            Assert.That(n.money, Is.EqualTo(0));
            Assert.That(n.bag, Is.EqualTo(0));
            Assert.That(n.Level("shov"), Is.EqualTo(0));
            Assert.That(n.machines, Is.Empty);
            Assert.That(n.milestone, Is.EqualTo(0));
            Assert.That(n.diamondState, Is.EqualTo(0));
            Assert.That(n.treasuresSeeded, Is.False, "a new mountain hides new finds");
            Assert.That(n.goal, Is.EqualTo(9), "the tutorial jobs are not repeated");
            Assert.That(n.meta.stars, Is.EqualTo(3));
            Assert.That(n.meta.prestiges, Is.EqualTo(1));
            Assert.That(n.meta.bestRunEarned, Is.EqualTo(777));
            Assert.That(n.meta.achievements, Does.Contain("first_pebble"));
            Assert.That(n.stats.dugByHand, Is.EqualTo(4242), "lifetime statistics stay");
            Assert.That(n.stats.earned, Is.EqualTo(c.prestigeBase * 9));
            Assert.That(n.stats.runEarned, Is.EqualTo(0));
            Assert.That(Prestige.Pending(c, n), Is.EqualTo(0), "the same earnings never pay twice");
        }

        [Test]
        public void Stars_RaiseThePebblePriceAndTheTruckPrice()
        {
            var s = NewSession();
            double p0 = s.Economy.PricePerPebble, t0 = s.Machines.TruckPrice;
            s.State.meta.stars = 5;
            double m = 1 + 5 * s.Config.prestigeBonusPerStar;
            Assert.That(s.Economy.PricePerPebble, Is.EqualTo(p0 * m).Within(1e-9));
            Assert.That(s.Machines.TruckPrice, Is.EqualTo(t0 * m).Within(1e-9));
        }

        [Test]
        public void Achievements_UnlockOnce_WhenTheirGoalIsReached()
        {
            var s = NewSession();
            var got = new System.Collections.Generic.List<string>();
            s.AchievementUnlocked += a => got.Add(a.Id);
            s.CheckAchievements();
            Assert.That(got, Is.Empty);
            s.State.stats.dugByHand = 1;
            s.State.stats.earned = 12;
            s.CheckAchievements();
            Assert.That(got, Is.EquivalentTo(new[] { "first_pebble", "earn_10" }));
            s.CheckAchievements();
            Assert.That(got.Count, Is.EqualTo(2), "no achievement fires twice");
            Assert.That(Achievements.Has(s.State, "earn_10"), Is.True);
        }

        [Test]
        public void AchievementIds_AreUnique_AndEveryTextIsTranslated()
        {
            var all = Achievements.All;
            Assert.That(all.Select(a => a.Id).Distinct().Count(), Is.EqualTo(all.Length));
            foreach (var a in all)
            {
                Assert.That(string.IsNullOrWhiteSpace(a.De) || string.IsNullOrWhiteSpace(a.En), Is.False, a.Id);
                Assert.That(string.IsNullOrWhiteSpace(a.DescDe) || string.IsNullOrWhiteSpace(a.DescEn), Is.False, a.Id);
                Assert.That(a.Goal, Is.GreaterThan(0), a.Id);
            }
        }

        [Test]
        public void ASaveWithoutPebbleCounts_KeepsTheFreshMountain_AndTheMeta()
        {
            var c = TestData.Config();
            var old = new GameState();
            old.stats.earned = c.prestigeBase * 4;
            var next = Prestige.Reset(c, old);
            var file = new SaveFile { savedAtUtc = DateTime.UtcNow.ToString("o"), state = next };   // no field: a new mountain
            var json = TestData.Write(file);

            var s = NewSession();
            long fresh = s.Field.Total;
            var restored = SaveSystem.Restore(TestData.Parse<SaveFile>(json), s.Field);
            Assert.That(s.Field.Total, Is.EqualTo(fresh));
            Assert.That(restored.meta.stars, Is.EqualTo(2));
            Assert.That(restored.meta.prestiges, Is.EqualTo(1));
        }
    }
}
