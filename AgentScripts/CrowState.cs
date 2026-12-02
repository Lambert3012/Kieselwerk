using System.Reflection;
public static class CrowState
{
    public static string Get()
    {
        var g = KW.Presentation.GameRoot.Instance;
        var crow = typeof(KW.Presentation.GameRoot).GetField("_crow", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(g);
        var t = crow.GetType();
        string f(string n) => t.GetField(n, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(crow).ToString();
        return $"phase {f("_phase")} scared {f("_scared")} stolen {f("_stolen")} next {f("_next")}";
    }
}
