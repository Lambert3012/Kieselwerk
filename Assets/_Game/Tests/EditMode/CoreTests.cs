using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using KW.Core.Economy;
using KW.Core.Save;
using KW.Core.World;
using NUnit.Framework;

namespace KW.Core.Tests
{
    public class ConfigTests
    {
        [Test]
        public void EconomyJson_IsConsistent()
        {
            var problems = TestData.Config().Validate();
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        [Test]
        public void SkillTree_HasSevenBranchesAndEveryBranchHasARoot()
        {
            var cfg = TestData.Config();
            Assert.That(cfg.branches.Length, Is.EqualTo(7));
            foreach (var b in cfg.branches)
                if (b.id != "auto") // automation techs are generated from the machine list (M3)
                    Assert.That(Array.Exists(cfg.skills, s => s.branch == b.id && s.requires.Length == 0), Is.True, b.id + " has no root skill");
        }
    }

    public class WorldTests
    {
        static PebbleField _full;
        static SlideSimulation _fullSlide;
        static long _genMs;

        static PebbleField Full()
        {
            if (_full != null) return _full;
            var sw = Stopwatch.StartNew();
            _full = WorldGenerator.Generate(new WorldSettings(), out _fullSlide);
            _genMs = sw.ElapsedMilliseconds;
            return _full;
        }

        [Test]
        public void FullWorld_HasExactly5MillionPebbles()
        {
            Assert.That(Full().Total, Is.EqualTo(5_000_000L));
        }

        [Test]
        public void FullWorld_MountainIs28To38MetresHigh()
        {
            var f = Full();
            float peak = 0;
            for (int q = 0; q < f.CellCount; q++) peak = Math.Max(peak, f.CellHeight(q));
            TestContext.WriteLine($"peak {peak:0.0} m, generated in {_genMs} ms");
            Assert.That(peak, Is.InRange(28f, 38f));
        }

        [Test]
        public void FullWorld_IsSettledAfterGeneration()
        {
            var f = Full();
            Assert.That(MaxExcessSlope(f, 0.72f), Is.LessThanOrEqualTo(0.72f + 2f / f.PerMeter));
        }

        [Test]
        public void FullWorld_GeneratesInUnderTenSeconds()
        {
            Full();
            Assert.That(_genMs, Is.LessThan(10000));
        }

        [Test]
        public void Generation_IsDeterministic()
        {
            var a = WorldGenerator.Generate(TestData.SmallWorld(), out _);
            var b = WorldGenerator.Generate(TestData.SmallWorld(), out _);
            Assert.That(a.CopyCounts(), Is.EqualTo(b.CopyCounts()));
        }

        [Test]
        public void Dig_RemovesExactlyWhatItReturns()
        {
            var f = WorldGenerator.Generate(TestData.SmallWorld(), out var slide);
            long before = f.Total;
            int got = Digging.Dig(f, slide, 0, 35, 1.2f, 12);
            Assert.That(got, Is.EqualTo(12));
            Assert.That(f.Total, Is.EqualTo(before - 12));
        }

        [Test]
        public void Dig_OnEmptyGroundReturnsZero()
        {
            var f = WorldGenerator.Generate(TestData.SmallWorld(), out var slide);
            Assert.That(Digging.Dig(f, slide, 0, -15, 0.6f, 10), Is.EqualTo(0));
        }

        [Test]
        public void Slide_AfterDiggingAHole_KeepsPebbleCountAndSettles()
        {
            var f = WorldGenerator.Generate(TestData.SmallWorld(), out var slide);
            int taken = 0;
            // undercut the foot of the mountain heavily
            for (int k = 0; k < 400; k++) taken += Digging.Dig(f, slide, 0, 24, 3f, 200);
            long afterDig = f.Total;
            long moved = 0;
            int guard = 0;
            while (slide.ActiveCount > 0 && guard++ < 100000) moved += slide.Step(500);
            Assert.That(taken, Is.GreaterThan(0));
            Assert.That(moved, Is.GreaterThan(0), "undercutting should cause slides");
            Assert.That(f.Total, Is.EqualTo(afterDig), "sliding must never create or destroy pebbles");
            Assert.That(MaxExcessSlope(f, slide.Repose), Is.LessThanOrEqualTo(slide.Repose + 2f / f.PerMeter));
        }

        [Test]
        public void CellEmptied_FiresWhenACellRunsOut()
        {
            var f = new PebbleField(5, 64);
            int fired = -1;
            f.CellEmptied += q => fired = q;
            f.Add(7, 3);
            f.Take(7, 2);
            Assert.That(fired, Is.EqualTo(-1));
            f.Take(7, 5);
            Assert.That(fired, Is.EqualTo(7));
        }

        static float MaxExcessSlope(PebbleField f, float repose)
        {
            float worst = 0;
            int n = f.N;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int q = f.Index(i, j);
                    if (f.Count(q) == 0) continue;
                    float h = f.CellHeight(q);
                    if (i < n - 1) worst = Math.Max(worst, h - f.CellHeight(q + 1));
                    if (i > 0) worst = Math.Max(worst, h - f.CellHeight(q - 1));
                    if (j < n - 1) worst = Math.Max(worst, h - f.CellHeight(q + n));
                    if (j > 0) worst = Math.Max(worst, h - f.CellHeight(q - n));
                }
            return worst;
        }
    }

    public class EconomyTests
    {
        static EconomyRules Fresh(double money = 0) =>
            new EconomyRules(TestData.Config(), new GameState { money = money });

        [Test]
        public void StartValues_MatchTheDesign()
        {
            var e = Fresh();
            Assert.That(e.Capacity, Is.EqualTo(1), "one stone in the hand, then off to the silo");
            Assert.That(e.Shovel.perScoop, Is.EqualTo(1));
            Assert.That(e.PricePerPebble, Is.EqualTo(0.05).Within(1e-12));
            Assert.That(e.Container.nameDe, Is.EqualTo("Hand"));
            Assert.That(e.NextCost("bin"), Is.EqualTo(0.1).Within(1e-9), "pockets after two stones");
        }

        [Test]
        public void BuyingWithExactMoney_Works()
        {
            var e = Fresh(2.5);
            Assert.That(e.Buy("shov"), Is.EqualTo(BuyResult.Ok));
            Assert.That(e.S.money, Is.EqualTo(0).Within(1e-9));
            Assert.That(e.Shovel.nameDe, Is.EqualTo("Sandschaufel"));
        }

        [Test]
        public void CentSums_DoNotBlockAnExactPurchase()
        {
            var e = Fresh();
            for (int i = 0; i < 50; i++) e.S.money += 0.05; // 2.5 as a float sum
            Assert.That(e.CanBuy("shov"), Is.EqualTo(BuyResult.Ok));
        }

        [Test]
        public void SkillsNeedTheirParent()
        {
            var e = Fresh(1e9);
            Assert.That(e.CanBuy("pow"), Is.EqualTo(BuyResult.Locked));
            e.Buy("shov");
            Assert.That(e.CanBuy("pow"), Is.EqualTo(BuyResult.Ok));
        }

        [Test]
        public void MaxLevel_StopsBuying()
        {
            var e = Fresh(1e12);
            for (int i = 0; i < 20; i++) e.Buy("sieb");
            Assert.That(e.S.Level("sieb"), Is.EqualTo(1));
            Assert.That(e.CanBuy("sieb"), Is.EqualTo(BuyResult.MaxLevel));
        }

        [Test]
        public void Selling_PaysPricePerPebbleAndEmptiesTheBag()
        {
            var e = Fresh();
            e.S.SetLevel("bin", 2);
            Assert.That(e.AddToBag(25), Is.EqualTo(10), "bucket holds 10");
            Assert.That(e.SellBag(), Is.EqualTo(10 * e.HandStonePrice).Within(1e-9), "a common hand stone: silo price / sort average");
            Assert.That(e.S.bag, Is.EqualTo(0));
            Assert.That(e.S.stats.sold, Is.EqualTo(10));
        }

        [Test]
        public void Sieb_DoublesThePrice_AndTradeAddsQuarter()
        {
            var e = Fresh(1e6);
            e.Buy("sieb");
            e.Buy("trade");
            Assert.That(e.PricePerPebble, Is.EqualTo(0.05 * 2 * 1.25).Within(1e-12));
        }

        [Test]
        public void Carrying_StartsWithOneStoneInTheHand_ThenPockets_ThenTheBucket()
        {
            var e = Fresh();
            Assert.That(e.Capacity, Is.EqualTo(1));
            Assert.That(e.CapacityAt(1), Is.EqualTo(3));
            Assert.That(e.CapacityAt(2), Is.EqualTo(10));
            Assert.That(e.CapacityAt(3), Is.EqualTo(19));
            Assert.That(e.CapacityAt(5), Is.EqualTo(69));
        }

        [Test]
        public void ArmStrength_MakesDiggingFaster()
        {
            var e = Fresh(1e6);
            float before = e.DigCooldown;
            e.Buy("shov"); e.Buy("pow");
            Assert.That(e.DigCooldown, Is.LessThan(before));
        }
    }

    public class SaveTests
    {
        [Test]
        public void SaveAndLoad_RoundTripsStateAndMountain()
        {
            var cfg = TestData.Config();
            var a = new GameSession(cfg, TestData.SmallWorld());
            a.State.money = 12.34;
            a.Economy.S.SetLevel("shov", 2);
            for (int i = 0; i < 30; i++) { a.Scoop(0, 35); a.Economy.SellBag(); }
            var json = TestData.Write(SaveSystem.Capture(a.State, a.Field, new DateTime(2026, 11, 27, 12, 0, 0, DateTimeKind.Utc)));

            var b = new GameSession(cfg, TestData.SmallWorld());
            var state = SaveSystem.Restore(TestData.Parse<SaveFile>(json), b.Field);
            Assert.That(state.money, Is.EqualTo(a.State.money).Within(1e-9));
            Assert.That(state.Level("shov"), Is.EqualTo(2));
            Assert.That(b.Field.Total, Is.EqualTo(a.Field.Total));
            Assert.That(b.Field.CopyCounts(), Is.EqualTo(a.Field.CopyCounts()));
        }

        [Test]
        public void DamagedSave_IsRejected()
        {
            var cfg = TestData.Config();
            var a = new GameSession(cfg, TestData.SmallWorld());
            var file = SaveSystem.Capture(a.State, a.Field, DateTime.UtcNow);
            file.fieldTotal += 1;
            Assert.Throws<InvalidDataException>(() => SaveSystem.Restore(file, a.Field));
            var file2 = SaveSystem.Capture(a.State, a.Field, DateTime.UtcNow);
            file2.countsGzipBase64 = file2.countsGzipBase64.Substring(0, 40);
            Assert.Throws<InvalidDataException>(() => SaveSystem.Restore(file2, a.Field));
            var file3 = SaveSystem.Capture(a.State, a.Field, DateTime.UtcNow);
            file3.version = 99;
            Assert.Throws<InvalidDataException>(() => SaveSystem.Restore(file3, a.Field));
        }

        [Test]
        public void SaveFromThe25MillionWorld_IsNotLoadedIntoTheNewMountain()
        {
            var a = new GameSession(TestData.Config(), TestData.SmallWorld());
            var file = SaveSystem.Capture(a.State, a.Field, DateTime.UtcNow);
            Assert.That(file.version, Is.EqualTo(4));
            file.version = 1;
            var e = Assert.Throws<InvalidDataException>(() => SaveSystem.Restore(file, a.Field));
            Assert.That(e.Message, Does.Contain("25-million"));
        }
    }

    /// <summary>
    /// Plays the first 10 minutes like a simple human: scoop at the nearest pile, walk to the silo when full,
    /// buy the cheapest skill when affordable. Guards the pacing of the vertical slice.
    /// </summary>
    public class OpeningBotTests
    {
        [Test]
        public void FirstTenMinutes_HaveSteadyPurchases()
        {
            var s = new GameSession(TestData.Config(), new WorldSettings());
            const float walkToSiloAndBack = 12f;     // seconds, yard piles to silo
            double t = 0, lastBuy = 0, longestWait = 0;
            var buys = new List<string>();
            while (t < 600)
            {
                if (s.Economy.BagFull)
                {
                    t += walkToSiloAndBack;
                    s.Economy.SortJunk();      // the sorting table is on the way to the silo
                    s.Economy.SellBag();
                    string c;
                    while ((c = s.Economy.CheapestAvailable()) != null && s.Economy.CanBuy(c) == BuyResult.Ok)
                    {
                        s.Economy.Buy(c);
                        buys.Add($"{t:0}s {c}");
                        longestWait = Math.Max(longestWait, t - lastBuy);
                        lastBuy = t;
                    }
                    continue;
                }
                s.Slide.Step(5000);                // the game lets the mountain slide every frame
                int got = s.Scoop(0, 30);          // foot of the mountain, refilled by slides
                Assert.That(got, Is.GreaterThan(0));
                t += s.Economy.DigCooldown;
            }
            TestContext.WriteLine(string.Join("\n", buys));
            TestContext.WriteLine($"money {s.State.money:0.00}, longest wait {longestWait:0}s, buys {buys.Count}");
            Assert.That(buys.Count, Is.GreaterThanOrEqualTo(8), "the opening needs frequent small upgrades");
            Assert.That(longestWait, Is.LessThan(150), "never more than 2.5 min without something to buy");
            Assert.That(s.State.Level("shov"), Is.GreaterThanOrEqualTo(2), "spade within 10 minutes");
        }
    }
}
