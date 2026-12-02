using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
public static class ThrowTrace
{
    public static async Task<string> Run()
    {
        var g = KW.Presentation.GameRoot.Instance;
        var s = g.Session;
        var th = (KW.Presentation.Player.StoneThrow)typeof(KW.Presentation.GameRoot).GetField("_throw", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(g);
        var line = g.Belts.Lines[0];
        var mouth = line.Intake;
        var cam = Camera.main.transform;
        var from = cam.TransformPoint(new Vector3(0.18f, -0.12f, 0.35f));
        string r = $"mouth {mouth} from {from} lines {g.Belts.Lines.Count}\n";
        string landed = "none";
        System.Action<KW.Presentation.Player.StoneThrow.Flight, KW.Presentation.Player.StoneThrow.Target, Vector3> h = (f, t, p) => landed = t.Hit + " at " + p;
        th.Landed += h;
        s.TakeThrow(out double v, out bool m);
        // aim straight at the mouth with a fixed 35° lob
        float vv = KW.Presentation.Player.StoneThrow.Speed, gg = -Physics.gravity.y * KW.Presentation.World.LooseStones.GravityScale;
        var d = mouth - from; var flat = new Vector3(d.x, 0, d.z); float x = flat.magnitude, y = d.y;
        float disc = Mathf.Max(0, vv * vv * vv * vv - gg * (gg * x * x + 2 * y * vv * vv));
        float ang = Mathf.Atan((vv * vv - Mathf.Sqrt(disc)) / (gg * x));
        var dir = (flat.normalized * Mathf.Cos(ang) + Vector3.up * Mathf.Sin(ang)).normalized;
        var cls = typeof(KW.Presentation.GameRoot).GetMethod("ClassifyThrow", BindingFlags.NonPublic | BindingFlags.Instance);
        var f0 = th.Throw(from, dir, v, m);
        Vector3 last = from;
        for (int i = 0; i < 25 && f0.Go != null; i++)
        {
            var p = f0.Go.transform.position;
            var t = (KW.Presentation.Player.StoneThrow.Target)cls.Invoke(g, new object[] { last, p });
            r += p.ToString("F2") + ":" + t.Hit + " ";
            last = p;
            await Task.Delay(60);
        }
        th.Landed -= h;
        return r + "\nlanded " + landed;
    }
}
