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

public static class MapCheck
{
    public static string Open()
    {
        var g = GameRoot.Instance;
        var s = g.Session;
        var f = s.Field;
        // clear a second field next to the first so the map shows a little progress
        int t2 = System.Linq.Enumerable.First(System.Linq.Enumerable.OrderBy(System.Linq.Enumerable.Range(0, s.Sectors.Count),
            i => UnityEngine.Mathf.Abs(s.Sectors.CenterX(i) - 13f) + UnityEngine.Mathf.Abs(s.Sectors.CenterZ(i) - 15f)));
        for (int q = 0; q < f.CellCount; q++)
            if (s.Sectors.At(f.CellX(q), f.CellZ(q)) == t2 && f.Count(q) > 0) f.Take(q, f.Count(q) / 2);
        s.CheckSectors();
        g.Map.Open();
        g.Map.Refresh(new UnityEngine.Vector2(g.Player.transform.position.x, g.Player.transform.position.z), g.Player.Yaw);
        return "map open, diamond field " + s.DiamondSector;
    }
}

public static class OrderCheck
{
    public static string Skip()
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        g.Session.State.goal = 99;   // tutorial done
        g.Session.State.stats.sold += 0;
        return "tutorial skipped";
    }

    public static string Deliver()
    {
        var g = GameRoot.Instance;
        var o = g.Session.State.order;
        g.Session.State.stats.sold += o.amount / 2;
        return $"order {o.amount} reward {o.reward}";
    }
}

public static class SieveCheck
{
    public static string Run()
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        var s = g.Session.State;
        s.skills.Add(new KW.Core.Economy.SkillLevel { id = "sieb", level = 1 });
        for (int i = 0; i < 40; i++) { s.bag = 25 + i * 9; g.Session.Economy.SellBag(); }
        return string.Join(",", s.gradeStock);
    }
}

public static class DiamondCheck
{
    public static string Reveal()
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        var s = g.Session;
        int q = s.State.diamondCell;
        s.Field.Take(q, s.Field.Count(q));
        g.Terrain.MarkDug(q);
        return $"diamond at {s.Field.CellX(q)},{s.Field.CellZ(q)} state {s.State.diamondState}";
    }
}

public static class StepCheck
{
    static int Target(GameRoot g) => System.Linq.Enumerable.First(System.Linq.Enumerable.OrderBy(
        System.Linq.Enumerable.Where(System.Linq.Enumerable.Range(0, g.Session.Sectors.Count), i => !g.Session.State.sectorsDone.Contains(i) && g.Session.Sectors.Initial(i) > 3000),
        i => UnityEngine.Mathf.Abs(g.Session.Sectors.CenterX(i)) + UnityEngine.Mathf.Abs(g.Session.Sectors.CenterZ(i) - 15f)));

    public static string Stand()
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        int t = Target(g);
        float cx = g.Session.Sectors.CenterX(t), cz = g.Session.Sectors.CenterZ(t);
        g.Player.Teleport(new UnityEngine.Vector3(cx, g.Session.Field.SampleHeight(cx, cz) + 0.2f, cz), 0, 30);
        return g.Session.Sectors.Name(t) + " " + g.Session.Sectors.Progress(t);
    }

    public static string Dig(float share)
    {
        var g = GameRoot.Instance;
        var s = g.Session; var f = s.Field;
        int t = Target(g);
        long want = (long)(s.Sectors.Initial(t) * share) - (s.Sectors.Initial(t) - s.Sectors.Left(t));
        for (int q = 0; q < f.CellCount && want > 0; q++)
            if (s.Sectors.At(f.CellX(q), f.CellZ(q)) == t && f.Count(q) > 0) want -= f.Take(q, (int)System.Math.Min(want, f.Count(q)));
        return s.Sectors.Name(t) + " " + s.Sectors.Progress(t).ToString("0.00");
    }
}
