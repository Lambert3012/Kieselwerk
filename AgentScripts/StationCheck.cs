using System.Reflection;
using KW.Presentation;
using KW.Presentation.UI;
using UnityEngine;

/// <summary>Agent check for the processing chain: machines -> hopper -> crusher -> washer -> silo, with a view of it.</summary>
public static class StationCheck
{
    static GameRoot Prepare()
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        UnityEditor.EditorUtility.audioMasterMute = true;
        if (g.Menu.IsOpen)
        {
            g.Menu.Show(MenuPanel.Page.None);
            typeof(GameRoot).GetMethod("CloseMenu", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(g, null);
        }
        Time.timeScale = 1f;
        return g;
    }

    public static string Chain()
    {
        var g = Prepare();
        var s = g.Session;
        s.State.money = 1e6;
        s.State.SetLevel("shov", 2);
        foreach (var id in new[] { "tech_arm", "tech_vac", "tech_mini" }) s.Economy.Buy(id);
        float foot = 12f;
        while (s.Field.SampleHeight(0.5f, foot) < 0.3f && foot < 80f) foot += 0.25f;
        g.TestPlaceMachine("arm", -3.5f, foot - 1.2f, 0);
        g.TestPlaceMachine("mini", 4.5f, foot - 2f, 0);
        var line = g.TestPlaceHopper(0.5f, foot - 7f);
        var c = g.PlaceStation("crusher", new Vector3(-12f, 0, 2f), 200f);
        var w = g.PlaceStation("washer", new Vector3(-12f, 0, -8f), 160f);
        string r = $"hopper {line != null}, crusher {c != null}, washer {w != null}";
        if (line != null && c != null) r += $", link h->c {g.Stations.Relink(line.Rec, s.State.stations.IndexOf(c.Rec) + 1)}";
        if (c != null && w != null) r += $", link c->w {g.Stations.Relink(c, s.State.stations.IndexOf(w.Rec) + 1)}";
        r += $", chain x{s.Stations.ChainFactor(line.Rec.target):0.00}";
        return r;
    }

    public static string Info()
    {
        var g = GameRoot.Instance;
        var s = g.Session;
        string r = "";
        foreach (var st in s.State.stations)
            r += $"{st.type} L{st.level} processed {st.processed} passed {st.passed} load {s.Stations.Load(st):0.0}/{s.Stations.Throughput(st):0.0} target {st.target} | ";
        return r + $"machineSold {s.State.stats.machineSold}";
    }
}
