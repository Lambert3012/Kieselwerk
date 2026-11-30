using System.Reflection;
using System.Threading.Tasks;
using KW.Presentation;
using KW.Presentation.World;
using UnityEngine;

/// <summary>Spec 12 part B: the player standing on a running belt is carried along. Stands on a low belt section,
/// waits, and compares the way along the belt with belt speed × game time.</summary>
public static class RideCheck
{
    public static async Task<string> Run(float seconds)
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        UnityEditor.EditorUtility.audioMasterMute = true;
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        if (g.Menu.IsOpen) { g.Menu.Show(KW.Presentation.UI.MenuPanel.Page.None); typeof(GameRoot).GetMethod("CloseMenu", flags).Invoke(g, null); }
        var bv = Object.FindFirstObjectByType<BeltView>();
        BeltView.Line line = null; float along = 0;
        foreach (var l in bv.Lines)
        {
            for (float s = 4f; s < l.Len - 4f; s += 0.5f)
            {
                var top = bv.PointOn(l, s);
                if (top.y < 2.2f) { line = l; along = s; break; }
            }
            if (line != null) break;
        }
        if (line == null) return "no low belt section";
        var start = bv.PointOn(line, along) + line.N * 0.35f;
        g.Player.Teleport(start, Quaternion.LookRotation(line.R).eulerAngles.y, 10f);
        await Task.Delay(300);
        var p0 = g.Player.transform.position; float t0 = Time.time;
        float wall = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - wall < seconds) await Task.Yield();
        var p1 = g.Player.transform.position; float t1 = Time.time;
        float moved = Vector3.Dot(p1 - p0, line.F);
        float expect = g.Session.Network.Speed * (t1 - t0);
        return $"rode {moved:0.00} m along the belt in {t1 - t0:0.00} s game time (belt {expect:0.00} m) · height {p0.y:0.00} -> {p1.y:0.00}";
    }
}
