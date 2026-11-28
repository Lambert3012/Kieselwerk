using System.Reflection;
using KW.Presentation;
using KW.Presentation.UI;
using UnityEngine;

public static class LookCheck
{
    static GameRoot Prep()
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;   // never write a save from an agent run
        UnityEditor.EditorUtility.audioMasterMute = true;
        if (g.Menu.IsOpen)
        {
            g.Menu.Show(MenuPanel.Page.None);
            typeof(GameRoot).GetMethod("CloseMenu", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(g, null);
        }
        return g;
    }

    /// <summary>Cut a pit into the mountain foot (like the player would) and stand in front of the wall.</summary>
    public static string Wall()
    {
        var g = Prep();
        var f = g.Session.Field;
        for (int pass = 0; pass < 6; pass++)
            for (int x = -4; x <= 4; x++)
                for (int z = 24; z <= 30; z++)
                {
                    int q = f.CellAt(x, z);
                    if (q >= 0 && f.Count(q) > 0) { f.Take(q, f.Count(q)); g.Terrain.MarkDug(q); }
                }
        g.Session.Slide.SettleAll(40);
        for (int x = -6; x <= 6; x++) for (int z = 20; z <= 34; z++) { int q = f.CellAt(x, z); if (q >= 0) g.Terrain.MarkDug(q); }
        g.Scatter?.MarkDirty();
        float y = f.SampleHeight(0, 22) + 0.1f;
        g.Player.Teleport(new Vector3(0.5f, y, 22.5f), 8f, 12f);
        return "wall ready";
    }

    public static string Yard()
    {
        var g = Prep();
        g.Player.Teleport(new Vector3(-4, 0.2f, -14), 20f, 4f);
        return "yard";
    }
}

public static class LookCheck2
{
    public static string Back()
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        float y = g.Session.Field.SampleHeight(1, 12) + 0.1f;
        g.Player.Teleport(new Vector3(1, y, 12), 0f, 22f);
        return "back";
    }
}
