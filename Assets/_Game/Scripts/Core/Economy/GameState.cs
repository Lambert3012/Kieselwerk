using System;
using System.Collections.Generic;

namespace KW.Core.Economy
{
    /// <summary>Save v4: what one belt line or one station bunker held (count, money value, machine stones).
    /// hopper/station = index of the source in GameState.hoppers / stations (-1 = not that kind).</summary>
    [Serializable]
    public class BeltContent
    {
        public int hopper = -1, station = -1;
        public long n, machine;
        public double value;
    }

    [Serializable]
    public class SkillLevel
    {
        public string id;
        public int level;
    }

    /// <summary>A treasure hidden in (or lying on) the gravel. kind -1 = the diamond.</summary>
    [Serializable]
    public class FindRecord
    {
        public int cell;
        public int kind;
        public double value;
    }

    /// <summary>A hopper with its belt to the silo (#24).</summary>
    [Serializable]
    public class HopperRecord
    {
        public float x, z;
        public long carried;
        public int target;        // where its belt leads: 0 = silo, k + 1 = station k (Stations)
        public int stage;         // belt stage 0..3 = I..IV (spec 12 part B)
        public float[] path;      // corner points between hopper and target as x, y, z triples (empty = straight belt; plan 17)
    }

    /// <summary>A placed processing station (crusher, washer, sorter) - see Stations.</summary>
    [Serializable]
    public class StationRecord
    {
        public string type;
        public float x, z, yaw;
        public int level;
        public int target;        // 0 = silo, k + 1 = station k
        public int stage;         // stage of its outgoing belt 0..3 = I..IV
        public float[] path;      // corner points of its outgoing belt (x, y, z triples; empty = straight)
        public long processed;    // stones it refined
        public long passed;       // stones that rode through unprocessed (bottleneck)
    }

    /// <summary>A placed machine. acc = fractional pebbles carried over between ticks.</summary>
    [Serializable]
    public class MachineRecord
    {
        public string type;
        public float x, z, yaw;
        public double acc;
        public long dug;
        public long stock;    // stones in the machine's own bin, waiting to be unloaded (hand or belt)
        public int shuttle;   // 0 = at its post, 1 = out digging beyond its hopper's feed circle, 2 = driving back
        public float hx, hz;  // its post next to the hopper while it shuttles
        public int level;     // upgrade stage 0..2 = I..III (block F, like Mk I/II/III): faster, longer reach
    }

    [Serializable]
    public class Stats
    {
        public long dugByHand;
        public long sold;
        public double earned;
        public double runEarned;
        public double playSeconds;
        public int sales;
        public int throwHits;             // thrown stones that landed in the silo, a hopper or on a belt (plan 18)
        public int cracked;               // pebbles cracked with the hammer (plan 18)
        public int crackFinds;            // of them with a druse, a gold vein or a fossil inside
        public int junkSorted;
        public int findsFound;
        public int glitterCaught;
        public long dugByMachines;
        public double machineEarned;
        public long machineSold;   // machine stones that left over a belt (hand-unloaded ones count as sold)
        public int ordersDone;
        // slot machine "Steinreich" (winnings are not "earned" income)
        public int slotSpins;
        public double slotStaked;
        public double slotWon;
        public int slotJackpots;
        public double slotBiggestWin;
    }

    /// <summary>Everything about the player's progress that is saved (the pebble field is saved separately).</summary>
    [Serializable]
    public class GameState
    {
        public double money;
        public int bag;                   // pebbles in the container
        public int bagMachine;            // of them: unloaded from a machine's skip (machine income when sold, block F)
        public List<SkillLevel> skills = new List<SkillLevel>();
        public Stats stats = new Stats();
        /// <summary>Rare stones the hand already took (cell &lt;&lt; 32 | slot): that place never pays a rare sort again,
        /// not after a reload (gaps are not saved, slots get renumbered) nor when slides refill the cell.</summary>
        public List<long> rareTaken = new List<long>();
        // game mode (plan 20 L10): 0 normal, 1 hard (less income), 2 contract (clear the mountain in time)
        public int mode;
        public double contractLimit;      // seconds of play the contract allows
        public double contractStart;      // stats.playSeconds when this works started
        public int contractResult;        // 0 running, 1 met, -1 missed
        public float playerX, playerY = 2f, playerZ = -6f, playerYaw, playerPitch;
        public int day = 1;
        public int goal;                  // index of the current onboarding goal
        public int[] junk = new int[4];   // per junk type, carried in the container
        public bool treasuresSeeded;
        public List<FindRecord> hidden = new List<FindRecord>();     // still buried
        public List<FindRecord> revealed = new List<FindRecord>();   // lying on the surface, not picked up
        public int diamondCell = -1;
        public int diamondState;          // 0 buried, 1 revealed, 2 found
        public int milestone;             // index of the next mountain milestone
        public List<MachineRecord> machines = new List<MachineRecord>();
        public List<HopperRecord> hoppers = new List<HopperRecord>();
        public List<StationRecord> stations = new List<StationRecord>();
        public int craneLevel;                                   // overhead crane in the hall (0 = not bought)
        public bool loaderParked;                                // the drivable wheel loader was moved by the player
        public float loaderX, loaderZ, loaderYaw;               // its parking spot
        public bool loaderOwned;                                // bought with money (WheelLoader)
        public long beltPending;                                 // v3 interim: stones on belts/in bunkers as one sum (read only)
        public double beltPendingValue;
        public List<BeltContent> beltLines = new List<BeltContent>();      // v4: every belt line's stones
        public List<BeltContent> bunkers = new List<BeltContent>();        // v4: every station's feed bunker
        public int loaderLoad;                                  // stones in its bucket
        public List<int> sectorsDone = new List<int>();   // cleared mountain fields of this run
        public OrderRecord order;                          // current delivery order (after the tutorial)
        public long[] gradeStock;                          // screened stock per grain size (Grades.All), this run
        public double[] gradeCarry;                        // fractional carry of the grade split
        public Meta meta = new Meta();    // survives selling the works
        public float timeOfDay = 0.35f;    // 0..1, 0.35 = morning

        public int Level(string id)
        {
            foreach (var s in skills) if (s.id == id) return s.level;
            return 0;
        }

        public void SetLevel(string id, int level)
        {
            foreach (var s in skills) if (s.id == id) { s.level = level; return; }
            skills.Add(new SkillLevel { id = id, level = level });
        }
    }
}
