using System.Reflection;
using System.Threading.Tasks;
using KW.Presentation;
using UnityEngine;
/// <summary>Plan 18 works dog: look at it at home, throw a miss onto open ground, watch it fetch.</summary>
public static class DogCheck
{
    static object F(object o, string n) => o.GetType().GetField(n, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o);

    public static string Look()
    {
        var g = GameRoot.Instance;
        var dog = (KW.Presentation.World.Dog)F(g, "_dog");
        var p = dog.Position + new Vector3(-2.2f, 0, -2.2f);
        p.y = g.Session.Field.SampleHeight(p.x, p.z) + 0.05f;
        g.Player.Teleport(p, 45f, 28f);
        return "dog at " + dog.Position;
    }

    public static async Task<string> Throw()
    {
        var g = GameRoot.Instance;
        var s = g.Session;
        var dog = (KW.Presentation.World.Dog)F(g, "_dog");
        var th = (KW.Presentation.Player.StoneThrow)F(g, "_throw");
        bool? got = null;
        System.Action<bool> h = f => got = f;
        dog.Fetched += h;
        s.State.SetLevel("bin", 3); s.State.bag = System.Math.Max(s.State.bag, 3);
        var cam = Camera.main.transform;
        var from = cam.TransformPoint(new Vector3(0.18f, -0.12f, 0.35f));
        var dir = (g.Player.transform.forward + Vector3.up * 0.55f).normalized;
        s.TakeThrow(out double v, out bool m);
        th.Throw(from, dir, v, m);
        await Task.Delay(2600);
        string mid = $"busy {dog.Busy} at {dog.Position}";
        float t0 = Time.realtimeSinceStartup;
        while (got == null && Time.realtimeSinceStartup - t0 < 12f) await Task.Delay(100);
        dog.Fetched -= h;
        return $"{mid}; fetched {(got == null ? "no" : got.Value ? "find" : "stone")}";
    }
}
