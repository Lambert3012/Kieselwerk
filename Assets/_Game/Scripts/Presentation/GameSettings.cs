using System;
using System.IO;
using UnityEngine;

namespace KW.Presentation
{
    /// <summary>Player settings, stored as JSON next to the save (never in batch/test runs).</summary>
    [Serializable]
    public sealed class GameSettings
    {
        public float mouseSensitivity = 0.11f;
        public float fov = 70f;
        public float master = 0.8f, effects = 1f, ambience = 0.7f;
        public int quality = 2;            // 0 low, 1 medium, 2 high
        public bool english;
        public bool invertY;
        public bool shake = true;
        public int saveSlot = 1;           // 1..5 (plan 20 L10)

        static string PathFor() => System.IO.Path.Combine(Application.persistentDataPath, "kieselwerk_settings.json");

        public static GameSettings Load()
        {
            try
            {
                if (!GameRoot.SavesDisabled && File.Exists(PathFor()))
                    return JsonUtility.FromJson<GameSettings>(File.ReadAllText(PathFor())) ?? new GameSettings();
            }
            catch (Exception e) { Debug.LogWarning("[KW] settings unreadable, using defaults: " + e.Message); }
            return new GameSettings();
        }

        public void Save()
        {
            if (GameRoot.SavesDisabled) return;
            File.WriteAllText(PathFor(), JsonUtility.ToJson(this, true));
        }

        public static readonly string[] QualityDe = { "Niedrig", "Mittel", "Hoch" };
        public static readonly string[] QualityEn = { "Low", "Medium", "High" };
    }
}
