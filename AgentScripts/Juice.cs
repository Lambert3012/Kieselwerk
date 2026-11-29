using KW.Presentation;
using UnityEngine;

/// <summary>Agent checks for the feel effects: a dig in front of the player, a sale with coins flying into the counter
/// (slowed down so a CLI capture catches them mid-flight).</summary>
public static class Juice
{
    public static string Dig()
    {
        var g = GameRoot.Instance;
        if (g == null) return "no game";
        var cam = Camera.main.transform;
        if (!Physics.Raycast(cam.position, cam.forward, out var hit, 12f)) return "nothing in front";
        g.TestScoopAt(hit.point);
        return $"dug at {hit.point} bag {g.Session.State.bag}";
    }

    public static string Sell(int stones, float timeScale)
    {
        var g = GameRoot.Instance;
        if (g == null) return "no game";
        g.Session.State.bag = Mathf.Max(g.Session.State.bag, stones);
        g.TestSell();
        Time.timeScale = timeScale;
        return $"sold, money {g.Session.State.money:0.00}";
    }

    public static string Normal()
    {
        Time.timeScale = 1f;
        return "normal";
    }
}
