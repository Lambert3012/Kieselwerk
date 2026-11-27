using System;
using System.Collections.Generic;

namespace KW.Core.Economy
{
    [Serializable]
    public class SkillLevel
    {
        public string id;
        public int level;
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
    }

    /// <summary>Everything about the player's progress that is saved (the pebble field is saved separately).</summary>
    [Serializable]
    public class GameState
    {
        public double money;
        public int bag;                   // pebbles in the container
        public List<SkillLevel> skills = new List<SkillLevel>();
        public Stats stats = new Stats();
        public float playerX, playerY = 2f, playerZ = -6f, playerYaw, playerPitch;
        public int day = 1;
        public int goal;                  // index of the current onboarding goal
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
