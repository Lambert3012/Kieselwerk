using System.Linq;
using System.Reflection;
using KW.Presentation;
using KW.Presentation.UI;
using UnityEngine;

public static class FieldCheck
{
    /// <summary>Clear the smallest field near the yard (as if dug away) and stand next to it.</summary>
    public static string Clear()
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        UnityEditor.EditorUtility.audioMasterMute = true;
        if (g.Menu.IsOpen)
        {
            g.Menu.Show(MenuPanel.Page.None);
            typeof(GameRoot).GetMethod("CloseMenu", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(g, null);
        }
        var s = g.Session;
        var f = s.Field;
        int target = Enumerable.Range(0, s.Sectors.Count)
            .OrderBy(i => Mathf.Abs(s.Sectors.CenterX(i)) + Mathf.Abs(s.Sectors.CenterZ(i) - 15f)).First();
        for (int q = 0; q < f.CellCount; q++)
            if (s.Sectors.At(f.CellX(q), f.CellZ(q)) == target && f.Count(q) > 0) { f.Take(q, f.Count(q)); g.Terrain.MarkDug(q); }
        g.Scatter?.MarkDirty();
        float cx = s.Sectors.CenterX(target), cz = s.Sectors.CenterZ(target);
        var pos = new Vector3(cx + 2.5f, f.SampleHeight(cx + 2.5f, cz - 9f) + 0.1f, cz - 9f);
        g.Player.Teleport(pos, -15f, 8f);
        pos = new Vector3(cx + 1.2f, f.SampleHeight(cx + 1.2f, cz - 3.2f) + 0.1f, cz - 3.2f);
        g.Player.Teleport(pos, -18f, 14f);
        s.CheckSectors();
        return $"cleared {s.Sectors.Name(target)} initial={s.Sectors.Initial(target)} done={s.State.sectorsDone.Count}/{s.Sectors.Count}";
    }
}
