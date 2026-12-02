using System.Collections.Generic;
using System.Reflection;
using KW.Presentation;
using KW.Presentation.UI;
using UnityEngine;

/// <summary>PR #88 check (WORKLOG 9-11): loose stone bed, hero pebbles, rare sorts visible in the mountain.
/// Fresh world first (NewGame by reflection), then: Near() stands at the mountain foot looking down at the bed,
/// Rare() looks at the nearest visible rare stone, Pick() takes the stone under the crosshair.</summary>
public static class BedCheck
{
    static GameRoot Prep()
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        UnityEditor.EditorUtility.audioMasterMute = true;
        if (g.Menu.IsOpen)
        {
            g.Menu.Show(MenuPanel.Page.None);
            typeof(GameRoot).GetMethod("CloseMenu", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(g, null);
        }
        return g;
    }

    public static string Near(float x, float back, float pitch)
    {
        var g = Prep();
        var f = g.Session.Field;
        float foot = 5f;
        while (f.SampleHeight(x, foot) < 0.3f && foot < 80f) foot += 0.25f;
        float z = foot - back;
        g.Player.Teleport(new Vector3(x, f.SampleHeight(x, z) + 0.05f, z), 0f, pitch);
        return $"foot {foot:0.0} stand {z:0.0} looseBed {KW.Presentation.World.PebbleScatter.LooseBed}";
    }

    /// <summary>Nearest rare stone (sort > 0) in the visible top layer within r m of (x, foot): stand 1.6 m in front.</summary>
    public static string Rare(float x, float r)
    {
        var g = Prep();
        var s = g.Session;
        var f = s.Field;
        float foot = 5f;
        while (f.SampleHeight(x, foot) < 0.3f && foot < 80f) foot += 0.25f;
        var vis = new List<int>();
        int bestQ = -1, bestSlot = -1, bestSort = 0; float bestD = float.MaxValue;
        for (int dz = 0; dz <= (int)r; dz++)
            for (int dx = -(int)r; dx <= (int)r; dx++)
            {
                int q = f.CellAt(x + dx, foot + dz);
                if (q < 0 || f.Count(q) <= 0) continue;
                vis.Clear();
                s.Slots.Visible(q, 1, vis);
                foreach (var slot in vis)
                {
                    int sort = s.Slots.SortAt(q, slot);
                    if (sort <= 0) continue;
                    float d = dx * dx + dz * dz;
                    if (d < bestD) { bestD = d; bestQ = q; bestSlot = slot; bestSort = sort; }
                }
            }
        if (bestQ < 0) return "no rare stone in reach";
        float cx = f.CellX(bestQ), cz = f.CellZ(bestQ);
        float sz = cz - 1.6f;
        g.Player.Teleport(new Vector3(cx, f.SampleHeight(cx, sz) + 0.05f, sz), 0f, 38f);
        return $"rare sort {bestSort} at cell {cx},{cz} slot {bestSlot}";
    }
}
