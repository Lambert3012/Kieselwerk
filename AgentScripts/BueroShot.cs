using System.Reflection;
using KW.Core.Economy;
using KW.Presentation;
using KW.Presentation.UI;

public static class BueroShot
{
    /// <summary>Play Mode: fake some progress, close the menu, open the site office on the Büro tab.</summary>
    public static string Show()
    {
        var g = GameRoot.Instance;
        if (g == null) return "no GameRoot (not in play mode?)";
        GameRoot.SavesDisabled = true;   // never write a save from an agent run (set before anything can save)
        var s = g.Session.State;
        var c = g.Session.Config;
        s.stats.earned = c.prestigeBase * 30;
        s.stats.runEarned = c.prestigeBase * 12;
        s.stats.dugByHand = 812345; s.stats.dugByMachines = 4100000; s.stats.sales = 140;
        s.stats.findsFound = 23; s.stats.glitterCaught = 6; s.stats.junkSorted = 61; s.stats.playSeconds = 22300;
        s.meta.stars = 2; s.meta.prestiges = 1; s.meta.bestRunEarned = c.prestigeBase * 9;
        s.money = 12480.5;
        g.Session.CheckAchievements();
        g.Menu.Show(MenuPanel.Page.None);
        typeof(GameRoot).GetMethod("CloseMenu", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(g, null);
        g.Shop.Open();
        g.Shop.Show(ShopPanel.Tab.Office);
        UnityEngine.Cursor.lockState = UnityEngine.CursorLockMode.None;
        return $"pending={Prestige.Pending(c, s)} stars={s.meta.stars} ach={s.meta.achievements.Count}";
    }
}

public static class SellCheck
{
    public static string Sell()
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        var c = g.Session.Config;
        g.Session.State.stats.earned = c.prestigeBase * 16;   // 4 stars
        g.Session.State.money = 999;
        g.Session.Field.Take(g.Session.Field.CellAt(0, 0), 5);
        g.SellWorks();
        return "sold";
    }

    public static string After()
    {
        var g = GameRoot.Instance;
        var s = g.Session.State;
        return $"stars={s.meta.stars} prestiges={s.meta.prestiges} money={s.money} pebbles={g.Session.Field.Total} mult={g.Session.Economy.PrestigeMult}";
    }
}
