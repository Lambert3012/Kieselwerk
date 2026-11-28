public static class Refresh
{
    /// <summary>Re-imports changed assets (USS hot reload in Play Mode).</summary>
    public static string Go()
    {
        UnityEditor.AssetDatabase.Refresh();
        return "refreshed";
    }
}
