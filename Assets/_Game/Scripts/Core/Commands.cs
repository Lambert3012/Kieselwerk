using System;
using KW.Core.Economy;

namespace KW.Core
{
    /// <summary>What a player can do to the shared works (the co-op groundwork, plan 19 + 20: "everything as a command
    /// through GameSession"). Numbers are part of the save/network format: only append, never reorder.</summary>
    public enum CommandKind
    {
        Scoop = 0,           // dig with the shovel at (x, z): mult, radiusMul in a / amount
        Pick = 1,            // take exactly these loose stones (cells/slots), mult in a
        SellBag = 2,         // empty the bucket into the silo
        SellIntoHopper = 3,  // tip the bucket into hopper a (index in state.hoppers)
        SortJunk = 4,
        BuySkill = 5,        // id
        BuyMachine = 6,      // id = machine type, at (x, z, yaw)
        MoveMachine = 7,     // machine a to (x, z, yaw)
        UpgradeMachine = 8,  // machine a
        UnloadMachine = 9,   // machine a: its skip into the bucket
        Spin = 10,           // slot machine, bet = amount
    }

    /// <summary>
    /// One action of one player, as plain data: JSON-serialisable (JsonUtility and System.Text.Json), so a guest can
    /// send it to the host later and the host runs it with <see cref="GameSession.Do"/>. Records are addressed by their
    /// index in the state lists, never by reference. Build them with the factory methods.
    /// </summary>
    [Serializable]
    public sealed class GameCommand
    {
        public CommandKind kind;
        public int player;           // 0 = host / single player; guests 1..5 (co-op for 1-6 players)
        public float x, z, yaw;
        public int a;
        public double amount;
        public string id;
        public int[] cells, slots;

        public static GameCommand Scoop(float x, float z, int mult = 1, float radiusMul = 1f, int player = 0) =>
            new GameCommand { kind = CommandKind.Scoop, x = x, z = z, a = mult, amount = radiusMul, player = player };
        public static GameCommand Pick(int[] cells, int[] slots, int mult = 1, int player = 0) =>
            new GameCommand { kind = CommandKind.Pick, cells = cells, slots = slots, a = mult, player = player };
        public static GameCommand SellBag(int player = 0) => new GameCommand { kind = CommandKind.SellBag, player = player };
        public static GameCommand SellIntoHopper(int hopper, int player = 0) =>
            new GameCommand { kind = CommandKind.SellIntoHopper, a = hopper, player = player };
        public static GameCommand SortJunk(int player = 0) => new GameCommand { kind = CommandKind.SortJunk, player = player };
        public static GameCommand BuySkill(string id, int player = 0) => new GameCommand { kind = CommandKind.BuySkill, id = id, player = player };
        public static GameCommand BuyMachine(string type, float x, float z, float yaw, int player = 0) =>
            new GameCommand { kind = CommandKind.BuyMachine, id = type, x = x, z = z, yaw = yaw, player = player };
        public static GameCommand MoveMachine(int machine, float x, float z, float yaw, int player = 0) =>
            new GameCommand { kind = CommandKind.MoveMachine, a = machine, x = x, z = z, yaw = yaw, player = player };
        public static GameCommand UpgradeMachine(int machine, int player = 0) =>
            new GameCommand { kind = CommandKind.UpgradeMachine, a = machine, player = player };
        public static GameCommand UnloadMachine(int machine, int player = 0) =>
            new GameCommand { kind = CommandKind.UnloadMachine, a = machine, player = player };
        public static GameCommand Spin(double bet, int player = 0) => new GameCommand { kind = CommandKind.Spin, amount = bet, player = player };
    }

    /// <summary>How a works is played (chosen at "new game"; stored in the save).</summary>
    public enum GameMode { Normal = 0, Hard = 1, Contract = 2 }

    /// <summary>What a command did. Only the fields that belong to its kind are set.</summary>
    public struct CommandResult
    {
        public bool Ok;
        public int Count;            // stones dug / picked / unloaded / tipped
        public double Value;         // money earned (sales, junk)
        public BuyResult Buy;        // BuySkill, UpgradeMachine
        public MachineRecord Machine;   // BuyMachine (host side only, not sent over the wire)
        public SlotSpin Spin;

        public static CommandResult Fail(BuyResult why = BuyResult.Locked) => new CommandResult { Ok = false, Buy = why };
    }
}
