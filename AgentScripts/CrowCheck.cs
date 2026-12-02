using System.Reflection;
using System.Threading.Tasks;
using KW.Presentation;
using UnityEngine;
/// <summary>Plan 18 crow: belt with stones, call the crow now, look at it perched, then throw at it.</summary>
public static class CrowCheck
{
    static object F(object o, string n) => o.GetType().GetField(n, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o);

    public static async Task<string> Come()
    {
        var g = GameRoot.Instance;
        var s = g.Session;
        s.State.money = 1e6; s.State.SetLevel("shov", 2); s.State.SetLevel("bin", 3);
        if (g.Belts.Lines.Count == 0) { g.TestPlaceMachine("arm", 3, 11, 0); g.TestPlaceHopper(0, 8); }
        var line = g.Belts.Lines[0];
        s.Network.Feed(line.Rec, 300, 0.05, false);
        await Task.Delay(2500);   // stones spread over the belt
        var stand = g.Belts.PointOn(line, 5f) + new Vector3(-6f, 0, -4f);
        stand.y = s.Field.SampleHeight(stand.x, stand.z) + 0.05f;
        var look = g.Belts.PointOn(line, 5f) - stand; 
        g.Player.Teleport(stand, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, 8f);
        var crow = (KW.Presentation.World.Crow)F(g, "_crow");
        typeof(KW.Presentation.World.Crow).GetField("_next", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(crow, 0f);
        await Task.Delay(3800);
        return $"present {crow.Present} at {crow.Position} dist {Vector3.Distance(crow.Position, g.Player.transform.position):0.0}";
    }

    public static async Task<string> Throw()
    {
        var g = GameRoot.Instance;
        var s = g.Session;
        var crow = (KW.Presentation.World.Crow)F(g, "_crow");
        var th = (KW.Presentation.Player.StoneThrow)F(g, "_throw");
        string saved = "none";
        System.Action<double, bool> h = (v, ok) => saved = ok ? "saved" : "stolen";
        crow.Outcome += h;
        var cam = Camera.main.transform;
        var from = cam.TransformPoint(new Vector3(0.18f, -0.12f, 0.35f));
        var to = crow.Position + Vector3.up * 0.18f;
        float v0 = KW.Presentation.Player.StoneThrow.Speed, gg = -Physics.gravity.y * KW.Presentation.World.LooseStones.GravityScale;
        var d = to - from; var flat = new Vector3(d.x, 0, d.z); float x = flat.magnitude, y = d.y;
        float disc = Mathf.Max(0, v0 * v0 * v0 * v0 - gg * (gg * x * x + 2 * y * v0 * v0));
        float ang = Mathf.Atan((v0 * v0 - Mathf.Sqrt(disc)) / (gg * x));
        var dir = (flat.normalized * Mathf.Cos(ang) + Vector3.up * Mathf.Sin(ang)).normalized;
        s.State.bag = System.Math.Max(s.State.bag, 3);
        s.TakeThrow(out double val, out bool m);
        var fl = th.Throw(from, dir, val, m);
        float minD = 99f; Vector3 at = Vector3.zero;
        for (int i = 0; i < 40 && fl.Go != null; i++)
        {
            float dd = Vector3.Distance(fl.Go.transform.position, crow.Position + Vector3.up * 0.18f);
            if (dd < minD) { minD = dd; at = fl.Go.transform.position; }
            await Task.Delay(25);
        }
        await Task.Delay(800);
        saved += $" minDist {minD:0.00} at {at} crow {crow.Position} hitTest(at) {crow.HitTest(at)}";
        crow.Outcome -= h;
        return $"after throw: present {crow.Present}, outcome {saved}";
    }
}
