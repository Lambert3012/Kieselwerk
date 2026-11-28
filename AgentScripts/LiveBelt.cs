using System.Reflection;
using KW.Presentation;
using KW.Presentation.UI;
using UnityEngine;

/// <summary>Live checks in the open editor (Play Mode): belts, HUD v2, skill tree. Never saves, never plays sound.</summary>
public static class LiveBelt
{
    /// <summary>What the player is doing right now (to avoid disturbing a human who plays).</summary>
    public static string Activity()
    {
        var g = GameRoot.Instance;
        if (g == null) return "no game";
        var p = g.Player.transform.position;
        return $"money {g.Session.State.money:0.00} bag {g.Session.State.bag} shop {g.Shop.IsOpen} menu {g.Menu.IsOpen} pos {p.x:0.0},{p.z:0.0} skills {g.Session.State.skills.Count}";
    }

    public static string Info() =>
        UnityEngine.SceneManagement.SceneManager.GetActiveScene().path + " | playing " + Application.isPlaying + " | root " + (GameRoot.Instance != null);

    /// <summary>Edit Mode only: open the game scene (the editor may start with another scene).</summary>
    public static string OpenGameScene()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Game/Scenes/Kieselwerk.unity");
        return Info();
    }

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

    /// <summary>A mid-game yard: machines at the mountain foot, one belt, stones on it.</summary>
    public static string Setup()
    {
        var g = Prepare();
        var s = g.Session;
        s.State.money = 1e6;
        foreach (var id in new[] { "shov", "shov", "bin", "bin", "bin", "tech_arm", "tech_vac", "tech_mini", "det" }) s.Economy.Buy(id);
        float foot = 12f;
        while (s.Field.SampleHeight(0.5f, foot) < 0.3f && foot < 80f) foot += 0.25f;
        g.TestPlaceMachine("arm", -3.5f, foot - 1.2f, 0);
        g.TestPlaceMachine("mini", 4.5f, foot - 2f, 0);
        var line = g.TestPlaceHopper(0.5f, foot - 7f);
        g.Belts.Pour(line, 60);
        s.State.money = 1850;
        s.State.bag = 40;
        return $"foot z {foot:0.0}, belt {line?.Len:0.0} m, machines {s.State.machines.Count}";
    }

    public static string Look(float x, float z, float lx, float ly, float lz)
    {
        var g = Prepare();
        var f = g.Session.Field;
        var feet = new Vector3(x, f.SampleHeight(x, z) + 0.05f, z);
        var d = new Vector3(lx, ly, lz) - (feet + Vector3.up * 1.62f);
        g.Player.Teleport(feet, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
        return "ok";
    }

    /// <summary>Ladder check: how many ladders, and stand on top of ladder i looking over the works.</summary>
    public static string Ladders(int i, float yaw, float pitch)
    {
        var g = Prepare();
        var ls = g.Player.Ladders;
        if (ls.Count == 0) return "no ladders";
        var l = ls[Mathf.Clamp(i, 0, ls.Count - 1)];
        g.Player.Teleport(l.Exit, yaw, pitch);
        return $"{ls.Count} ladders; {l.Name}: bottom {l.Bottom:F2} top {l.Top:F2} exit {l.Exit:F2} out {l.Out:F2}";
    }

    public static string Shop(int tab)
    {
        var g = Prepare();
        if (tab < 0) { if (g.Shop.IsOpen) g.Shop.Close(); g.Hud.Visible = true; return "closed"; }
        if (!g.Shop.IsOpen) g.Shop.Open();
        g.Hud.Visible = false;
        g.Shop.Show((ShopPanel.Tab)tab);
        return "tab " + tab;
    }
}
