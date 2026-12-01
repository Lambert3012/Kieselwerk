using System.Reflection;
using KW.Presentation;
using KW.Presentation.UI;
using UnityEngine;

/// <summary>Opens the skill tree on the blueprint and hovers one skill (capture with `capture game_view`).</summary>
public static class TreeShot
{
    public static string Show(string id)
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        UnityEditor.EditorUtility.audioMasterMute = true;
        if (g.Menu.IsOpen)
        {
            g.Menu.Show(MenuPanel.Page.None);
            typeof(GameRoot).GetMethod("CloseMenu", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(g, null);
        }
        g.Session.State.money = 1e6;
        g.Session.State.SetLevel("bspd", Mathf.Max(1, g.Session.State.Level("bspd")));
        g.Shop.Open();
        g.Hud.Visible = false;
        g.Shop.Show(ShopPanel.Tab.Skills);
        g.Shop.Tree.Fit();
        g.Shop.Tree.TestHover(id);
        return "tree open, hover " + id + " level " + g.Session.State.Level(id);
    }
}
