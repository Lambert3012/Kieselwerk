using System.Reflection;
using KW.Presentation;
using KW.Presentation.UI;
using UnityEngine;

/// <summary>Block F machine info: places a grabber arm at the mountain foot (state "digging into the skip"), stands
/// the player 4 m in front of it, looking at it, so the HUD prompt shows the machine info. Capture with
/// `capture game_view`. Shot(x, english, fill) – fill = true fills the skip (state "skip full").</summary>
public static class InfoShot
{
    public static string Shot(float x, bool english, bool fill)
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        UnityEditor.EditorUtility.audioMasterMute = true;
        if (g.Menu.IsOpen)
        {
            g.Menu.Show(MenuPanel.Page.None);
            typeof(GameRoot).GetMethod("CloseMenu", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(g, null);
        }
        Texts.English = english;
        var s = g.Session;
        s.State.money = 1e7;
        s.State.SetLevel("shov", 2);
        float foot = 5f;
        while (s.Field.SampleHeight(x, foot) < 0.3f && foot < 80f) foot += 0.25f;
        var rig = g.TestPlaceMachine("arm", x, foot - 1.2f, 0);
        if (rig == null) return "machine failed";
        var m = rig.Rec;
        for (int i = 0; i < 30; i++) s.Tick(0.1f);
        if (fill) m.stock = s.Machines.Capacity(m);
        float pz = m.z - 2.1f;
        g.Player.Teleport(new Vector3(m.x + 0.3f, s.Field.SampleHeight(m.x, pz) + 0.1f, pz), 0f, 18f);
        return $"arm at ({m.x:0.0},{m.z:0.0}) state {s.Machines.StateOf(m)} stock {m.stock}/{s.Machines.Capacity(m)}";
    }
}

/// <summary>Opens the fleet page (machine share + states). Sample the income window a few times first so the share
/// is measured: Fleet(simSeconds) ticks the session that long and feeds the window.</summary>
public static class FleetShot
{
    public static string Fleet(int simSeconds)
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        UnityEditor.EditorUtility.audioMasterMute = true;
        var s = g.Session;
        for (int i = 0; i < simSeconds * 10; i++)
        {
            s.Tick(0.1f);
            s.State.stats.playSeconds += 0.1f;
            s.Income.Sample(s.State.stats.playSeconds, s.State.stats.earned, s.State.stats.machineEarned);
        }
        g.Shop.Open();
        g.Hud.Visible = false;
        g.Shop.Show(KW.Presentation.UI.ShopPanel.Tab.Fleet);
        return $"share {s.Income.MachineShare:0.00} over {s.Income.Span:0} s · earned {s.Income.Earned:0}";
    }

    public static string Close()
    {
        var g = GameRoot.Instance;
        if (g.Shop.IsOpen) g.Shop.Close();
        g.Hud.Visible = true;
        return "closed";
    }
}
