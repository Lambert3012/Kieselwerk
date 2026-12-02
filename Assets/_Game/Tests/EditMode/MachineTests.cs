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
            long byHand = s.State.stats.dugByHand;
            s.Economy.AddMachineStones(got);
            Assert.That(m.stock, Is.EqualTo(stock - got));
            Assert.That(s.State.bag, Is.EqualTo(got));
            Assert.That(s.State.stats.dugByHand, Is.EqualTo(byHand), "not counted twice as hand digging");
            double v = s.Economy.SellBag();
            Assert.That(v, Is.GreaterThan(0));
            Assert.That(s.State.stats.machineEarned, Is.EqualTo(v).Within(1e-9), "a machine dug them: machine income");
            Assert.That(s.State.stats.machineSold, Is.EqualTo(got));
            Assert.That(s.State.bagMachine, Is.EqualTo(0));
        }

        [Test]
        public void AMixedBucketTippedIntoAHopper_KeepsTheMachineShare()
        {
            var s = NewSession(1000);
            s.State.milestone = 99;
            s.Machines.Buy("arm", -400, -400, 0);
            var h = s.Belts.Buy(-400, -403);
            s.State.SetLevel("bin", 3);   // a container that holds 10
            Assert.That(s.Economy.Room, Is.GreaterThanOrEqualTo(10));
            s.Economy.AddToBag(4);
            s.Economy.AddMachineStones(6);
            s.SellBagInto(h);
            var l = s.Network.Line(h);
            Assert.That(l.Waiting, Is.EqualTo(10));
            Assert.That(l.WaitingMachine, Is.EqualTo(6));
            Assert.That(s.State.bagMachine, Is.EqualTo(0));
        }

        [Test]
        public void ATippedBucket_OnlyFillsTheHopper_TheRestStaysInTheBucket()
        {
            // bot 01.12.: every bucket went into the first hopper - 7,959 stones waited there and the player's own
            // machines could not deliver for 20 minutes
            var s = NewSession(1000);
            s.State.milestone = 99;
            s.Machines.Buy("arm", -400, -400, 0);      // the belt opens with the first machine
            var h = s.Belts.Buy(-400, -403);
            Assume.That(h, Is.Not.Null);
            s.Network.Speed = 0;                       // nothing drains during the test
            long cap = s.Network.CapacityOf(h);
            Assert.That(cap, Is.EqualTo(s.Network.HopperCapacity), "a standing belt: the smallest hopper");
            s.Network.Feed(h, cap - 10, 1, false);     // room for 10 more
            s.State.SetLevel("bin", 3);
            s.Economy.AddToBag(4);
            s.Economy.AddMachineStones(12);
            int before = s.State.bag;
            s.SellBagInto(h, out int tipped);
            Assert.That(tipped, Is.EqualTo(10));
            Assert.That(s.State.bag, Is.EqualTo(before - 10), "the rest stays in the bucket");
            Assert.That(s.Network.Backlog(h), Is.EqualTo(cap));
            Assert.That(s.State.bagMachine + s.Network.Line(h).WaitingMachine, Is.EqualTo(12), "machine stones are neither lost nor doubled");
            s.SellBagInto(h, out tipped);
            Assert.That(tipped, Is.EqualTo(0), "a full hopper takes nothing");
            s.Network.Speed = 1.4f;
            Assert.That(s.Network.CapacityOf(h), Is.GreaterThanOrEqualTo(s.Network.HopperCapacity), "a running belt: about a minute of it");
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
            Assert.That(s.State.money - money0, Is.EqualTo(s.State.stats.machineSold * (s.Economy.PricePerPebble + s.Economy.MachineJunkPerStone)).Within(1e-6));
            Assert.That(s.State.stats.machineSold, Is.GreaterThan(5));
        }

        [Test]
        public void ABeltMachine_WhoseFeedCircleIsDugOut_ShuttlesToTheGravel_AndTipsItsSkipIntoTheHopper()
        {
            var s = NewSession(1000);
            s.State.milestone = 99;
            float foot = 0;
            while (s.Field.Count(s.Field.CellAt(0, foot)) < 2 && foot < 100) foot += 1;
            // the hopper stands 20 m in front of the foot: nothing in its 11 m feed circle, gravel within a shuttle run
            var m = s.Machines.Buy("arm", 0, foot - 18f, 0);   // a hopper comes after the first machine
            var h = s.Belts.Buy(0, foot - 20f);
            Assert.That(h, Is.Not.Null, $"hopper at z {foot - 20f}");
            Assert.That(s.Machines.OnBelt(m), Is.True);
            bool wentOut = false, cameBack = false, everFull = false;
            int before = 0;
            for (int i = 0; i < 3000; i++)   // 5 min
            {
                s.Tick(0.1f);
                if (m.shuttle == 1) wentOut = true;
                if (before == 2 && m.shuttle == 0 && m.x == m.hx && m.z == m.hz) cameBack = true;
                before = m.shuttle;
                if (s.Machines.IsFull(m)) everFull = true;
                Assert.That(s.Machines.OnBelt(m), Is.True, "still belongs to its hopper while it shuttles");
            }
            Assert.That(wentOut, Is.True, "drove out to the gravel");
            Assert.That(cameBack, Is.True, "came back to its post");
            Assert.That(everFull, Is.False, "never stands with a full skip waiting for the player");
            long delivered = s.State.stats.machineSold + s.Network.StonesOnBelts;   // includes the hopper
            Assert.That(delivered, Is.GreaterThan(Capacity(s, m)), "more than one skip went over the belt");
            Assert.That(delivered + m.stock, Is.EqualTo(m.dug), "nothing lost");
        }

        static long Capacity(GameSession s, MachineRecord m) => s.Machines.Capacity(m);

        [Test]
        public void TheDispatcher_SendsAMachineWithoutGravel_ToAHopperWithGravel()
        {
            var s = NewSession(1e6);
            s.State.milestone = 99;
            float foot = 0;
            while (s.Field.Count(s.Field.CellAt(0, foot)) < 2 && foot < 100) foot += 1;
            var idle = s.Machines.Buy("arm", -400, -400, 0);              // far outside the world: no gravel at all
            var h = s.Belts.Buy(0, foot - 6f);                            // a hopper right at the mountain foot
            Assert.That(h, Is.Not.Null);
            for (int i = 0; i < 100; i++) s.Tick(0.1f);
            Assert.That(idle.x, Is.EqualTo(-400f), "without the skill it waits for the player");
            s.State.SetLevel("disp", 1);
            for (int i = 0; i < 100; i++) s.Tick(0.1f);
            Assert.That(idle.shuttle, Is.EqualTo(2), "drives to its new post");
            Assert.That(s.Machines.HopperOf(idle), Is.SameAs(h), "and belongs to the hopper with gravel");
            for (int i = 0; i < 3000 && idle.shuttle != 0; i++) s.Tick(0.1f);
            Assert.That(idle.shuttle, Is.Not.EqualTo(2), "arrived");
            long dug = idle.dug;
            for (int i = 0; i < 600; i++) s.Tick(0.1f);
            Assert.That(idle.dug, Is.GreaterThan(dug), "and digs there");
        }

        [Test]
        public void MachineState_TellsWhatItDoes_OrWhyItWaits()
        {
            var s = NewSession(1e6);
            s.State.milestone = 99;
            var far = s.Machines.Buy("arm", -400, -400, 0);
            Assert.That(s.Machines.StateOf(far), Is.EqualTo(MachineState.NoGravel));
            far.stock = s.Machines.Capacity(far);
            Assert.That(s.Machines.StateOf(far), Is.EqualTo(MachineState.SkipFull));
            var dig = s.Machines.Buy("arm", 0, 30, 0);
            Assume.That(s.Machines.Target(dig), Is.GreaterThanOrEqualTo(0));
            Assert.That(s.Machines.StateOf(dig), Is.EqualTo(MachineState.Digging));
            dig.shuttle = 1; Assert.That(s.Machines.StateOf(dig), Is.EqualTo(MachineState.ShuttleOut));
            dig.shuttle = 2; Assert.That(s.Machines.StateOf(dig), Is.EqualTo(MachineState.ShuttleBack));
            var n = s.Machines.CountStates();
            Assert.That(n[(int)MachineState.SkipFull], Is.EqualTo(1), "the HUD counts full skips");
            Assert.That(n[(int)MachineState.ShuttleBack], Is.EqualTo(1));
            Assert.That(n.Sum(), Is.EqualTo(2), "every machine in exactly one state");
        }

        [Test]
        public void ABeltMachine_NeverCreepsOutOfItsFeedCircle_ButShuttlesInstead()
        {
            // seen in the game (fresh world, ShuttleShot): hopper 20 m before the mountain foot, an arm next to it crept
            // along the rim of the feed circle until it was outside, lost its belt, filled its skip and stood still
            var s = NewSession(1e6);
            s.State.milestone = 99;
            s.State.SetLevel("shov", 2);
            float foot = 5f;
            while (s.Field.SampleHeight(-20, foot) < 0.3f && foot < 80f) foot += 0.25f;
            var m = s.Machines.Buy("arm", -20, foot - 18f, 0);
            var h = s.Belts.Buy(-20, foot - 20.5f);
            Assume.That(h, Is.Not.Null);
            bool shuttled = false;
            for (int i = 0; i < 6000; i++)
            {
                s.Tick(0.1f);
                if (m.shuttle != 0) shuttled = true;
                if (m.shuttle == 0)
                    Assert.That(s.Machines.HopperOf(m), Is.SameAs(h), $"at its post it stays on its belt (tick {i}, at {m.x:0.0},{m.z:0.0})");
            }
            Assert.That(shuttled, "the feed circle is empty: it shuttles to the gravel");
            Assert.That(s.Machines.StateOf(m), Is.Not.EqualTo(MachineState.SkipFull));
        }

        [Test]
        public void AMachineUpgrade_MakesItFasterAndReachFarther_AndNeedsItsTechnology()
        {
            var s = NewSession(1e6);
            s.State.milestone = 99;
            var m = s.Machines.Buy("arm", -400, -400, 0);
            double rate = s.Machines.Rate(m), reach = s.Machines.Reach(m);
            long cap = s.Machines.Capacity(m);
            Assert.That(s.Machines.CanUpgrade(m), Is.EqualTo(BuyResult.Locked), "stage II needs the arm technology level 2");
            s.State.SetLevel("tech_arm", 2);
            double rate2 = s.Machines.Rate(m);   // the technology alone already speeds it up
            double cost = s.Machines.UpgradeCost(m);
            Assert.That(cost, Is.EqualTo(s.Machines.NextCost("arm") * 1.0).Within(1e-9));
            double money = s.State.money;
            Assert.That(s.Machines.Upgrade(m), Is.True);
            Assert.That(m.level, Is.EqualTo(1));
            Assert.That(s.State.money, Is.EqualTo(money - cost).Within(1e-9));
            Assert.That(s.Machines.Rate(m), Is.EqualTo(rate2 * 2.0).Within(1e-9));
            Assert.That(s.Machines.Reach(m), Is.EqualTo(reach * 1.15f).Within(1e-4));
            Assert.That(s.Machines.Capacity(m), Is.GreaterThan(cap), "the skip grows with the rate");
            Assert.That(s.Machines.CanUpgrade(m), Is.EqualTo(BuyResult.Locked), "stage III needs level 5");
            s.State.SetLevel("tech_arm", 5);
            Assert.That(s.Machines.Upgrade(m), Is.True);
            Assert.That(Machines.LevelName(m.level), Is.EqualTo("III"));
            Assert.That(s.Machines.CanUpgrade(m), Is.EqualTo(BuyResult.Unknown), "III is the last stage");
            Assert.That(double.IsInfinity(s.Machines.UpgradeCost(m)));
            Assert.That(rate, Is.GreaterThan(0));
        }

        [Test]
        public void AnUpgradedMachine_DigsFaster()
        {
            var s = NewSession(1e6);
            s.State.milestone = 99;
            s.State.SetLevel("tech_arm", 5);
            var a = s.Machines.Buy("arm", -10, 30, 0);
            var b = s.Machines.Buy("arm", 10, 30, 0);
            Assume.That(s.Machines.Target(a), Is.GreaterThanOrEqualTo(0));
            Assume.That(s.Machines.Target(b), Is.GreaterThanOrEqualTo(0));
            s.Machines.Upgrade(b); s.Machines.Upgrade(b);
            for (int i = 0; i < 100; i++) s.Tick(0.1f);
            Assert.That(b.dug, Is.GreaterThan(a.dug * 2), "stage III digs about four times as fast");
        }

        [Test]
        public void IncomeWindow_ShowsTheMachineShareOfTheLastMinutes()
        {
            var w = new IncomeWindow(60f, 10f);
            Assert.That(double.IsNaN(w.MachineShare), "no income yet");
            double all = 0, mach = 0;
            for (int t = 0; t <= 120; t++)
            {
                // first minute: hand only (1 €/s); second minute: 3 €/s from machines on top
                all += 1; if (t > 60) { all += 3; mach += 3; }
                w.Sample(t, all, mach);
            }
            Assert.That(w.Span, Is.EqualTo(60).Within(0.01), "the window slides");
            Assert.That(w.MachineShare, Is.EqualTo(0.75).Within(0.02), "only the last minute counts");
            w.Sample(5, 10, 0);
            Assert.That(w.Span, Is.EqualTo(0), "time running backwards = new run, window starts over");
        }

        [Test]
        public void TheDispatcher_FillsAHopperWithAtMostTenMachines()
        {
            var s = NewSession(1e6);
            s.State.milestone = 99;
            s.State.SetLevel("disp", 1);
            float foot = 0;
            while (s.Field.Count(s.Field.CellAt(0, foot)) < 2 && foot < 100) foot += 1;
            var ms = Enumerable.Range(0, 14).Select(i => s.Machines.Buy("arm", -400 - 3 * i, -400, 0)).ToList();
            var h = s.Belts.Buy(0, foot - 6f);
            for (int i = 0; i < 100; i++) s.Tick(0.1f);
            Assert.That(ms.Count(m => s.Machines.HopperOf(m) == h), Is.EqualTo(Machines.DispatchCrew));
        }

        [Test]
        public void MovingAHopper_ItsMachinesDriveAlong_AndKeepTheirPlaces()
        {
            var s = NewSession(1000);
            var a = s.Machines.Buy("arm", -398, -400, 0);   // far outside the world: no gravel, nothing else moves them
            var b = s.Machines.Buy("arm", -402, -397, 0);
            var other = s.Machines.Buy("arm", -300, -300, 0);
            var h = s.Belts.Buy(-400, -402);
            Assert.That(h, Is.Not.Null);
            a.stock = 30;
            Assert.That(s.MoveHopper(h, -380, -402), Is.EqualTo(2), "both machines of this hopper follow");
            Assert.That(s.Machines.OnBelt(a) && s.Machines.OnBelt(b), Is.True, "they stay on the belt on the way");
            for (int i = 0; i < 200; i++) s.Tick(0.1f);   // 20 m at 2.6 m/s
            Assert.That(a.x, Is.EqualTo(-378f).Within(0.01f));
            Assert.That(a.z, Is.EqualTo(-400f).Within(0.01f));
            Assert.That(b.x, Is.EqualTo(-382f).Within(0.01f));
            Assert.That(a.shuttle + b.shuttle, Is.EqualTo(0), "arrived at their new posts");
            Assert.That(a.stock, Is.EqualTo(0), "the skip it brought went onto the belt");
            Assert.That(other.x, Is.EqualTo(-300f), "machines of no hopper stay");
        }

        [Test]
        public void MovingAShuttlingMachine_GivesItANewPost()
        {
            var s = NewSession(1000);
            var m = s.Machines.Buy("arm", 0, 0, 0);
            m.shuttle = 1; m.hx = 5; m.hz = 5;
            s.Machines.Move(m, 3, 3, 0);
            Assert.That(m.shuttle, Is.EqualTo(0));
            Assert.That(s.Machines.Shuttling(m), Is.False);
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
            Assert.That(before - s.Field.Total, Is.EqualTo(twoHours).Within(twoHours * 0.03), "the arm's rate for 2 h (minus a little creeping after the gravel)");
            // paid is what reached the silo; the rest still rides on the belt (nothing lost)
            Assert.That(v, Is.EqualTo(s.State.stats.machineSold * (s.Economy.PricePerPebble + s.Economy.MachineJunkPerStone)).Within(1e-6));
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

        // ------------------------------------------------------------------ roles (block F)
        [Test]
        public void Roles_SuctionPipeLikesFlatGround_DiggersLikeSlopes_ArmDoesNotCare()
        {
            Assert.That(Machines.GroundFactor("vac", Machines.Ground.Flat), Is.GreaterThan(1f));
            Assert.That(Machines.GroundFactor("vac", Machines.Ground.Steep), Is.LessThan(1f));
            foreach (var t in new[] { "mini", "bag", "big" })
            {
                Assert.That(Machines.GroundFactor(t, Machines.Ground.Steep), Is.GreaterThan(1f), t);
                Assert.That(Machines.GroundFactor(t, Machines.Ground.Flat), Is.LessThan(1f), t);
            }
            foreach (var g in new[] { Machines.Ground.Flat, Machines.Ground.Normal, Machines.Ground.Steep })
                Assert.That(Machines.GroundFactor("arm", g), Is.EqualTo(1f));
        }

        [Test]
        public void TheMountainFlank_IsSteep_TheOpenYardIsFlat()
        {
            var s = NewSession();
            float foot = 0;
            while (s.Field.Count(s.Field.CellAt(0, foot)) < 2 && foot < 100) foot += 1;
            Assert.That(s.Machines.GroundAt(s.Field.CellAt(0, foot - 10)), Is.EqualTo(Machines.Ground.Flat), "open yard");
            bool steep = false;
            for (float z = foot; z < foot + 30 && !steep; z += 1)
                steep = s.Machines.GroundAt(s.Field.CellAt(0, z)) == Machines.Ground.Steep;
            Assert.That(steep, "somewhere on the flank the slope is steep");
        }
    }
}
