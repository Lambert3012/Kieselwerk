using System.Reflection;
using KW.Presentation;
using KW.Presentation.UI;
using UnityEngine;

/// <summary>Design pass: fixed viewpoints for before/after comparisons (fresh world, menu closed).</summary>
public static class DesignShots
{
    static readonly BindingFlags NP = BindingFlags.NonPublic | BindingFlags.Instance;

    public static string Fresh()
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        UnityEditor.EditorUtility.audioMasterMute = true;
        typeof(GameRoot).GetMethod("NewGame", NP).Invoke(g, null);
        if (g.Menu.IsOpen)
        {
            g.Menu.Show(MenuPanel.Page.None);
            typeof(GameRoot).GetMethod("CloseMenu", NP).Invoke(g, null);
        }
        return "fresh";
    }

    /// <summary>View 0..5: yard wide, mountain, silo, hall interior, close gravel, container/HUD.</summary>
    public static string View(int i)
    {
        var g = GameRoot.Instance;
        UnityEditor.EditorUtility.audioMasterMute = true;
        if (g.Menu.IsOpen)
        {
            g.Menu.Show(MenuPanel.Page.None);
            typeof(GameRoot).GetMethod("CloseMenu", NP).Invoke(g, null);
        }
        (float x, float z, float yaw, float pitch)[] v =
        {
            (-2f, -19f, 15f, 2f),     // 0 from the gate towards the mountain
            (4f, 8f, 5f, -12f),       // 1 at the mountain foot, looking up
            (4f, -8f, 120f, -4f),     // 2 silo + screen plant
            (-15f, 10f, 140f, 6f),    // 3 across the yard to the hall wall
            (0f, 14f, 0f, 38f),       // 4 close gravel
            (-9f, -9f, 230f, 8f),     // 5 container, sorting table, dog
            (0f, 10f, 180f, -14f),    // 6 back towards the gate wall (wordmark)
            (-50f, 0f, 290f, -4f),    // 7 long wall: band, zone letters
        };
        var p = v[Mathf.Clamp(i, 0, v.Length - 1)];
        g.Player.Teleport(new Vector3(p.x, g.Session.Field.SampleHeight(p.x, p.z) + 0.1f, p.z), p.yaw, p.pitch);
        return $"view {i}";
    }

    /// <summary>Free camera spot: player at (x, z) on the ground, looking along yaw / pitch.</summary>
    public static string At(float x, float z, float yaw, float pitch)
    {
        var g = GameRoot.Instance;
        UnityEditor.EditorUtility.audioMasterMute = true;
        g.Player.Teleport(new Vector3(x, g.Session.Field.SampleHeight(x, z) + 0.1f, z), yaw, pitch);
        return "at";
    }
}

public static class DesignUi
{
    static readonly BindingFlags NP = BindingFlags.NonPublic | BindingFlags.Instance;

    /// <summary>tab: Skills, Fleet, Buero, Slots, Album, or "Menu" for the main menu, "None" to close all.</summary>
    public static string Show(string tab)
    {
        var g = GameRoot.Instance;
        UnityEditor.EditorUtility.audioMasterMute = true;
        if (tab == "Menu") { typeof(GameRoot).GetMethod("OpenMenu", NP).Invoke(g, new object[] { MenuPanel.Page.Main }); return "menu"; }
        if (g.Menu.IsOpen)
        {
            g.Menu.Show(MenuPanel.Page.None);
            typeof(GameRoot).GetMethod("CloseMenu", NP).Invoke(g, null);
        }
        if (tab == "None") { g.Shop.Close(); g.Hud.Visible = true; return "closed"; }
        g.Session.State.money = System.Math.Max(25000, g.Session.State.money);
        g.Shop.Open();
        g.Hud.Visible = false;
        g.Shop.Show((ShopPanel.Tab)System.Enum.Parse(typeof(ShopPanel.Tab), tab));
        if (tab == "Skills") g.Shop.Tree.Fit();
        return "tab " + tab;
    }
}

public static class DesignUnlock
{
    /// <summary>Unlock the early fleet for screenshots: some skills, money.</summary>
    public static string Go()
    {
        var g = GameRoot.Instance;
        g.Session.State.SetLevel("shov", 3); foreach (var id in new[] { "tech_arm", "tech_vac", "tech_mini" }) g.Session.State.SetLevel(id, 1);
        g.Session.State.money = 250000;
        return "ok";
    }
}
