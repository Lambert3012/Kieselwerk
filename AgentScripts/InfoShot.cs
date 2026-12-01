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

/// <summary>Hopper rule (block F): stand at the hopper nearest to (x, z) with a full bucket. fillHopper = stones put
/// into the hopper first (its belt stands still for the shot), so the prompt shows "N stones still fit" or "full".</summary>
public static class HopperFullShot
{
    public static string Shot(float x, float z, int fillHopper, bool tip)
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
        KW.Core.Economy.HopperRecord best = null;
        float bd = float.MaxValue;
        foreach (var h in s.State.hoppers) { float d = (h.x - x) * (h.x - x) + (h.z - z) * (h.z - z); if (d < bd) { bd = d; best = h; } }
        if (best == null) return "no hopper";
        s.Network.Speed = 0.0001f;
        long have = s.Network.Backlog(best);
        if (fillHopper > have) s.Network.Feed(best, fillHopper - have, 0.1, false);
        s.State.SetLevel("bin", Mathf.Max(3, s.State.Level("bin")));
        s.Economy.AddToBag(s.Economy.Room);
        g.Player.Teleport(new Vector3(best.x - 2.2f, s.Field.SampleHeight(best.x - 2.2f, best.z - 1.4f) + 0.1f, best.z - 1.4f), 50f, 5f);
        string r = $"hopper ({best.x:0},{best.z:0}) {s.Network.Backlog(best)}/{s.Network.CapacityOf(best)} room {s.Network.Room(best)} bag {s.State.bag}";
        if (tip) { s.SellBagInto(best, out int t); r += $" tipped {t}, bag now {s.State.bag}"; }
        return r;
    }
}

/// <summary>Machine stages (block F): places three grabber arms side by side at stage I, II, III and points the
/// debug camera at them (capture with `capture game_view --camera DbgCam`). Shot(x, type).</summary>
public static class StageShot
{
    public static string Shot(float x, string type)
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
        s.State.money = 1e9;
        s.State.SetLevel("tech_" + type, 5);
        s.State.SetLevel("shov", 8);
        float foot = 5f;
        while (s.Field.SampleHeight(x, foot) < 0.3f && foot < 80f) foot += 0.25f;
        string r = "";
        for (int i = 0; i < 3; i++)
        {
            var rig = g.TestPlaceMachine(type, x + (i - 1) * 4.5f, foot - 2.5f, 0);
            if (rig == null) return "place failed " + i;
            for (int k = 0; k < i; k++) s.Machines.Upgrade(rig.Rec);
            g.Machines.ApplyLevel(rig);
            r += $"{type}{rig.Rec.level} ";
        }
        var go = GameObject.Find("DbgCam");
        if (go == null) go = new GameObject("DbgCam");
        var c = go.GetComponent<Camera>();
        if (c == null) c = go.AddComponent<Camera>();
        c.enabled = false;
        c.nearClipPlane = 0.05f;
        c.fieldOfView = 45;
        var mid = new Vector3(x, s.Field.SampleHeight(x, foot - 2.5f) + 1.0f, foot - 2.5f);
        go.transform.position = mid + new Vector3(2.5f, 2.6f, -9.5f);
        go.transform.LookAt(mid + new Vector3(0, 0.2f, 0));
        return r;
    }
}
