using System.Reflection;
using System.Threading.Tasks;
using KW.Presentation;
using UnityEngine;
/// <summary>Plan 18 cracking: one real crack via the game, then show a chosen find opened in front of the camera.</summary>
public static class CrackShot
{
    public static async Task<string> Show(int kind)
    {
        var g = GameRoot.Instance;
        var s = g.Session;
        s.State.SetLevel("shov", 2);
        s.State.SetLevel("bin", 3);
        s.State.bag = 5;
        double money = s.State.money;
        typeof(GameRoot).GetMethod("CrackPebble", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(g, null);
        var cv = (KW.Presentation.Feedback.CrackView)typeof(GameRoot).GetField("_crack", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(g);
        float t0 = Time.realtimeSinceStartup;
        while (cv.Busy && Time.realtimeSinceStartup - t0 < 5f) await Task.Delay(50);
        string real = $"real crack: bag 5->{s.State.bag}, money +{s.State.money - money:0.000}, cracked {s.State.stats.cracked}";
        cv.Play((KW.Core.GameSession.CrackKind)kind);
        await Task.Delay(1000);   // opened, holding
        return real;
    }
}
