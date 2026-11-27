using System.IO;
using KW.Core.Config;

namespace KW.Core.Tests
{
    /// <summary>Loads the real economy.json for tests (Unity: JsonUtility, dotnet: System.Text.Json).</summary>
    public static class TestData
    {
        public static string RepoRoot()
        {
            var d = new DirectoryInfo(Directory.GetCurrentDirectory());
            while (d != null && !File.Exists(Path.Combine(d.FullName, "Assets", "_Game", "Config", "economy.json")))
                d = d.Parent;
            if (d == null) throw new FileNotFoundException("economy.json not found above " + Directory.GetCurrentDirectory());
            return d.FullName;
        }

        public static string ConfigJson() =>
            File.ReadAllText(Path.Combine(RepoRoot(), "Assets", "_Game", "Config", "economy.json"));

        static EconomyConfig _cfg;
        public static EconomyConfig Config() => _cfg ??= Parse<EconomyConfig>(ConfigJson());

        public static T Parse<T>(string json)
        {
#if UNITY_5_3_OR_NEWER
            return UnityEngine.JsonUtility.FromJson<T>(json);
#else
            return System.Text.Json.JsonSerializer.Deserialize<T>(json, new System.Text.Json.JsonSerializerOptions { IncludeFields = true });
#endif
        }

        public static string Write<T>(T obj)
        {
#if UNITY_5_3_OR_NEWER
            return UnityEngine.JsonUtility.ToJson(obj);
#else
            return System.Text.Json.JsonSerializer.Serialize(obj, new System.Text.Json.JsonSerializerOptions { IncludeFields = true });
#endif
        }

        /// <summary>Small world for fast tests (same rules, fewer pebbles).</summary>
        public static World.WorldSettings SmallWorld() => new World.WorldSettings
        {
            Size = 121,
            YardPebbles = 5000,
            MountainPebbles = 400000,
            Lobes = new[] { new World.Lobe(0, 42, 30, 1f), new World.Lobe(-20, 38, 18, 0.6f) },
        };
    }
}
