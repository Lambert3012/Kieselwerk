using System.Reflection;
using System.Threading.Tasks;
using KW.Presentation;
using UnityEngine;

/// <summary>Plan 18 throwing: stand in front of the silo intake, aim ballistically, throw, check the hit.</summary>
public static class ThrowCheck
{
    static T Get<T>(object o, string name) => (T)o.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o);

    /// <summary>Direction to hit `to` from `from` with the throw speed (low arc).</summary>
    static Vector3 Solve(Vector3 from, Vector3 to)
    {
        float v = KW.Presentation.Player.StoneThrow.Speed, g = -Physics.gravity.y * KW.Presentation.World.LooseStones.GravityScale;
        var d = to - from; var flat = new Vector3(d.x, 0, d.z); float x = flat.magnitude, y = d.y;
        float disc = v * v * v * v - g * (g * x * x + 2 * y * v * v);
        if (disc < 0) disc = 0;
        float ang = Mathf.Atan((v * v - Mathf.Sqrt(disc)) / (g * x));
        return (flat.normalized * Mathf.Cos(ang) + Vector3.up * Mathf.Sin(ang)).normalized;
    }

    public static string Where()
    {
        var g = GameRoot.Instance;
        return $"chute {(g.SiloChute != null ? g.SiloChute.position.ToString() : "-")} silo {g.Silo.position}";
    }

    /// <summary>Stand `dist` m from the silo intake (towards the yard), aim and show the arc for a screenshot.</summary>
    public static string Aim(float dist)
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        UnityEditor.EditorUtility.audioMasterMute = true;
        g.Session.State.SetLevel("bin", 3);
        g.Session.State.bag = 8;
        var chute = g.SiloChute != null ? g.SiloChute.position : g.Silo.position + Vector3.up * 1.5f;
        var away = new Vector3(-chute.x, 0, -chute.z).normalized;   // towards the yard centre
        var stand = new Vector3(chute.x, 0, chute.z) + away * dist;
        stand.y = g.Session.Field.SampleHeight(stand.x, stand.z) + 0.05f;
        float yaw = Mathf.Atan2(-away.x, -away.z) * Mathf.Rad2Deg;
        g.Player.Teleport(stand, yaw, 2f);
        return $"stand {stand} yaw {yaw:0}";
    }

    public static string ShowArc()
    {
        var g = GameRoot.Instance;
        var th = Get<KW.Presentation.Player.StoneThrow>(g, "_throw");
        var cam = Camera.main.transform;
        var from = cam.TransformPoint(new Vector3(0.18f, -0.12f, 0.35f));
        var chute = g.SiloChute != null ? g.SiloChute.position : g.Silo.position + Vector3.up * 1.5f;
        GameRoot.AgentAim = true;   // the game aims along the view: look a little above the silo
        return "aiming";
    }

    public static string ArcInfo()
    {
        var th = Get<KW.Presentation.Player.StoneThrow>(GameRoot.Instance, "_throw");
        GameRoot.AgentAim = false;
        return "arc target " + th.AimTarget.Hit + " aiming " + th.Aiming;
    }

    public static async Task<string> Throw(int n)
    {
        var g = GameRoot.Instance;
        var th = Get<KW.Presentation.Player.StoneThrow>(g, "_throw");
        var s = g.Session;
        double money = s.State.money; int bag = s.State.bag, hits = s.State.stats.throwHits;
        var cam = Camera.main.transform;
        var chute = g.SiloChute != null ? g.SiloChute.position : g.Silo.position + Vector3.up * 1.5f;
        for (int i = 0; i < n; i++)
        {
            var from = cam.TransformPoint(new Vector3(0.18f, -0.12f, 0.35f));
            if (!s.TakeThrow(out double v, out bool m)) break;
            th.Throw(from, Solve(from, g.Silo.position + Vector3.up * 2.6f), v, m);
            await Task.Delay(250);
        }
        float t0 = Time.realtimeSinceStartup;
        while (th.Flying > 0 && Time.realtimeSinceStartup - t0 < 12f) await Task.Delay(100);
        return $"hits {s.State.stats.throwHits - hits} combo {s.ThrowCombo} money +{s.State.money - money:0.00} bag {bag}->{s.State.bag} flying {th.Flying}";
    }

    /// <summary>A hopper at (x, z) with its belt to the silo; stand `dist` m away and throw n stones into its mouth,
    /// then n onto the middle of the belt. Returns what the core counted.</summary>
    public static async Task<string> Hopper(float x, float z, float dist, int n)
    {
        var g = GameRoot.Instance;
        var s = g.Session;
        s.State.money = 1e6;
        s.State.SetLevel("shov", 2);
        s.State.SetLevel("bin", 3);
        s.State.bag = 2 * n + 2;
        if (s.State.machines.Count == 0) g.TestPlaceMachine("arm", x + 3, z + 3, 0);
        var line = g.TestPlaceHopper(x, z);
        if (line == null) return "no hopper";
        var th = Get<KW.Presentation.Player.StoneThrow>(g, "_throw");
        var mouth = line.Intake;
        var stand = new Vector3(mouth.x - dist, 0, mouth.z - 1f);
        stand.y = s.Field.SampleHeight(stand.x, stand.z) + 0.05f;
        g.Player.Teleport(stand, 90f, 10f);
        await Task.Delay(300);
        var cam = Camera.main.transform;
        long back0 = s.Network.Backlog(line.Rec);
        int hits0 = s.State.stats.throwHits, bag0 = s.State.bag;
        for (int i = 0; i < n; i++)
        {
            var from = cam.TransformPoint(new Vector3(0.18f, -0.12f, 0.35f));
            if (!s.TakeThrow(out double v, out bool m)) break;
            th.Throw(from, Solve(from, mouth), v, m);
            await Task.Delay(200);
        }
        float t0 = Time.realtimeSinceStartup;
        while (th.Flying > 0 && Time.realtimeSinceStartup - t0 < 10f) await Task.Delay(100);
        int hopperHits = s.State.stats.throwHits - hits0;
        var mid = g.Belts.PointOn(line, 2.5f);   // low on the belt (it climbs steeply to the silo)
        for (int i = 0; i < n; i++)
        {
            var from = cam.TransformPoint(new Vector3(0.18f, -0.12f, 0.35f));
            if (!s.TakeThrow(out double v, out bool m)) break;
            th.Throw(from, Solve(from, mid), v, m);
            await Task.Delay(200);
        }
        t0 = Time.realtimeSinceStartup;
        while (th.Flying > 0 && Time.realtimeSinceStartup - t0 < 10f) await Task.Delay(100);
        return $"hopper hits {hopperHits}/{n}, belt hits {s.State.stats.throwHits - hits0 - hopperHits}/{n}, combo {s.ThrowCombo}, bag {bag0}->{s.State.bag}, hopper backlog {back0}->{s.Network.Backlog(line.Rec)}, belt len {line.Len:0.0}";
    }
}
