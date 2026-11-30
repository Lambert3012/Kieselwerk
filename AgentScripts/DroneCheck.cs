using System.Reflection;
using System.Threading.Tasks;
using KW.Presentation;
using KW.Presentation.World;
using UnityEngine;

/// <summary>Skill "drone": a find lying in the open is fetched by the drone and brought to the player.
/// Reveals one buried find ~15 m away, then drives the treasure view's tick with game time.</summary>
public static class DroneCheck
{
    public static string Run()
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        UnityEditor.EditorUtility.audioMasterMute = true;
        var s = g.Session;
        var tv = Object.FindFirstObjectByType<TreasureView>();
        if (s.State.hidden.Count == 0) return "no hidden finds";
        var p = g.Player.transform.position;
        // the buried find nearest to 15 m from the player
        var f = s.State.hidden[0];
        float best = float.MaxValue;
        foreach (var h in s.State.hidden)
        {
            float d = Mathf.Abs(Vector2.Distance(new Vector2(s.Field.CellX(h.cell), s.Field.CellZ(h.cell)), new Vector2(p.x, p.z)) - 15f);
            if (d < best) { best = d; f = h; }
        }
        s.State.hidden.Remove(f);
        s.State.revealed.Add(f);
        typeof(TreasureView).GetMethod("Spawn", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(tv, new object[] { f });
        s.State.SetLevel("drone", 1);
        int found0 = s.State.stats.findsFound;
        double money0 = s.State.money;
        var tick = typeof(TreasureView).GetMethod("TickDrone", BindingFlags.NonPublic | BindingFlags.Instance);
        float maxH = 0; int steps = 0;
        for (; steps < 600 && s.State.revealed.Contains(f); steps++)
        {
            tick.Invoke(tv, new object[] { 0.05f });
            var d = GameObject.Find("FinderDrone");
            if (d != null && d.activeSelf) maxH = Mathf.Max(maxH, d.transform.position.y - p.y);
        }
        return $"find at {Vector2.Distance(new Vector2(s.Field.CellX(f.cell), s.Field.CellZ(f.cell)), new Vector2(p.x, p.z)):0} m · fetched after {steps * 0.05f:0.0} s game time · " +
               $"finds +{s.State.stats.findsFound - found0} · money +{s.State.money - money0:0.00} · drone flew up to {maxH:0.0} m above you";
    }
}
