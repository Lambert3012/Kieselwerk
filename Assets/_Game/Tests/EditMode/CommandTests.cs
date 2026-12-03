using System.Collections.Generic;
using KW.Core.Economy;
using NUnit.Framework;

namespace KW.Core.Tests
{
    /// <summary>The command door (co-op groundwork): every player action runs through GameSession.Do.</summary>
    public class CommandTests
    {
        static GameSession New() => new GameSession(TestData.Config(), TestData.SmallWorld());

        static int RichCell(GameSession s)
        {
            for (int i = 0; i < s.Field.CellCount; i++) if (s.Field.Count(i) > 40) return i;
            return -1;
        }

        [Test]
        public void Commands_SurviveJson_ForTheNetwork()
        {
            var c = GameCommand.Pick(new[] { 5, 6 }, new[] { 10, 11 }, 2, player: 3);
            var back = TestData.Parse<GameCommand>(TestData.Write(c));
            Assert.That(back.kind, Is.EqualTo(CommandKind.Pick));
            Assert.That(back.player, Is.EqualTo(3));
            Assert.That(back.cells, Is.EqualTo(new[] { 5, 6 }));
            Assert.That(back.slots, Is.EqualTo(new[] { 10, 11 }));
            Assert.That(back.a, Is.EqualTo(2));
            var m = TestData.Parse<GameCommand>(TestData.Write(GameCommand.BuyMachine("arm", 1.5f, -2f, 90f)));
            Assert.That(m.id, Is.EqualTo("arm"));
            Assert.That(m.x, Is.EqualTo(1.5f));
            Assert.That(m.yaw, Is.EqualTo(90f));
        }

        [Test]
        public void Do_CountsAndAnnounces()
        {
            var s = New();
            int seen = 0;
            s.CommandDone += (c, r) => seen++;
            s.Do(GameCommand.SortJunk());
            s.Do(null);
            Assert.That(seen, Is.EqualTo(1), "null is refused before it counts");
            Assert.That(s.CommandCount, Is.EqualTo(1));
        }

        [Test]
        public void Pick_TakesThoseStones_AndSellBag_PaysThem()
        {
            var s = New();
            int q = RichCell(s);
            int top = s.Slots.Top(q);
            long total = s.Field.Total;
            var r = s.Do(GameCommand.Pick(new[] { q, q, q }, new[] { top - 1, top - 2, top - 3 }));
            Assert.That(r.Ok, Is.True);
            Assert.That(r.Count, Is.EqualTo(s.State.bag));
            Assert.That(s.Field.Total, Is.EqualTo(total - r.Count));
            double money = s.State.money;
            var sell = s.Do(GameCommand.SellBag());
            Assert.That(sell.Ok, Is.True);
            Assert.That(sell.Value, Is.GreaterThan(0));
            Assert.That(s.State.money, Is.GreaterThan(money));
            Assert.That(s.State.bag, Is.EqualTo(0));
            Assert.That(s.Do(GameCommand.SellBag()).Ok, Is.False, "empty bucket");
        }

        [Test]
        public void Pick_HostCapsToTheShovel()
        {
            var s = New();
            s.State.money = 0;
            int q = RichCell(s);
            int top = s.Slots.Top(q);
            var cells = new int[30]; var slots = new int[30];
            for (int i = 0; i < 30; i++) { cells[i] = q; slots[i] = top - 1 - i; }
            var r = s.Do(GameCommand.Pick(cells, slots));
            Assert.That(r.Count, Is.LessThanOrEqualTo(System.Math.Max(1, s.Economy.Shovel.perScoop * 2)), "a guest cannot grab more than the shovel holds");
            Assert.That(s.LastPickTaken.Count, Is.LessThanOrEqualTo(30));
        }

        [Test]
        public void Scoop_Digs()
        {
            var s = New();
            int q = RichCell(s);
            var r = s.Do(GameCommand.Scoop(s.Field.CellX(q), s.Field.CellZ(q)));
            Assert.That(r.Ok, Is.True);
            Assert.That(s.State.bag, Is.EqualTo(r.Count));
        }

        [Test]
        public void BuySkill_AndMachine_ThroughCommands()
        {
            var s = New();
            s.State.money = 1e9;
            var b = s.Do(GameCommand.BuySkill("shov"));
            Assert.That(b.Ok, Is.True);
            Assert.That(s.State.Level("shov"), Is.EqualTo(1));
            Assert.That(s.Do(GameCommand.BuySkill("no-such-skill")).Ok, Is.False);
            s.State.SetLevel("shov", 2);   // the first machine comes after the spade
            var m = s.Do(GameCommand.BuyMachine("arm", 3, 3, 0));
            Assert.That(m.Ok, Is.True);
            Assert.That(m.Machine, Is.Not.Null);
            int idx = s.State.machines.IndexOf(m.Machine);
            Assert.That(s.Do(GameCommand.MoveMachine(idx, 5, 6, 45)).Ok, Is.True);
            Assert.That(m.Machine.x, Is.EqualTo(5f));
            Assert.That(s.Do(GameCommand.UpgradeMachine(idx)).Buy, Is.EqualTo(BuyResult.Locked), "stage II needs its tech");
            s.State.SetLevel("tech_arm", 10);
            Assert.That(s.Do(GameCommand.UpgradeMachine(idx)).Ok, Is.True);
            Assert.That(m.Machine.level, Is.EqualTo(1));
        }

        [Test]
        public void UnloadMachine_MovesTheSkipIntoTheBucket()
        {
            var s = New();
            s.State.money = 1e9;
            s.State.SetLevel("shov", 2);
            var m = s.Do(GameCommand.BuyMachine("arm", 3, 3, 0)).Machine;
            m.stock = 5;
            int idx = s.State.machines.IndexOf(m);
            var r = s.Do(GameCommand.UnloadMachine(idx));
            Assert.That(r.Count, Is.EqualTo(System.Math.Min(5, s.Economy.Capacity)));
            Assert.That(s.State.bag, Is.EqualTo(r.Count));
            Assert.That(m.stock, Is.EqualTo(5 - r.Count), "nothing is lost");
        }

        [Test]
        public void BadIndexes_FailCleanly()
        {
            var s = New();
            Assert.That(s.Do(GameCommand.UpgradeMachine(99)).Ok, Is.False);
            Assert.That(s.Do(GameCommand.MoveMachine(-1, 0, 0, 0)).Ok, Is.False);
            Assert.That(s.Do(GameCommand.UnloadMachine(7)).Ok, Is.False);
            Assert.That(s.Do(GameCommand.SellIntoHopper(3)).Ok, Is.False);
            Assert.That(s.Do(GameCommand.Pick(new[] { 1 }, new int[0])).Ok, Is.False);
        }

        [Test]
        public void Spin_ThroughCommand()
        {
            var s = New();
            s.State.money = 100;
            var r = s.Do(GameCommand.Spin(10));
            Assert.That(r.Ok, Is.True);
            Assert.That(r.Spin.Bet, Is.EqualTo(10));
            Assert.That(s.State.money, Is.EqualTo(90 + r.Spin.Win).Within(1e-9));
        }
    }
}
