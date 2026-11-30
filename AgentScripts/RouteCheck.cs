using System.Collections.Generic;
using System.Reflection;
using KW.Core;
using KW.Presentation;
using KW.Presentation.World;
using UnityEngine;

/// <summary>Plan 17 step 3: the route tool. Start() opens it at the first hopper and aims the player at a spot beside
/// the belt (capture to see the ghost); Finish() puts one corner there, finishes and reports cost, sections, ledger.</summary>
public static class RouteCheck
{
    const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;

    static BeltView.Line FirstHopperLine(out BeltView bv)
    {
        bv = Object.FindFirstObjectByType<BeltView>();
        foreach (var l in bv.Lines) if (l.Rec != null) return l;
        return null;
    }

    public static string Start(float side, float ahead)
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        UnityEditor.EditorUtility.audioMasterMute = true;
        if (g.Menu.IsOpen) { g.Menu.Show(KW.Presentation.UI.MenuPanel.Page.None); typeof(GameRoot).GetMethod("CloseMenu", F).Invoke(g, null); }
        var line = FirstHopperLine(out _);
        if (line == null) return "no hopper";
        line.Rec.path = null;
        typeof(GameRoot).GetMethod("BeginRoute", F).Invoke(g, new object[] { line });
        // stand behind the hopper and look at a spot to the side of the belt
        var target = line.Tail + line.F * ahead + line.R * side;
        target.y = Mathf.Max(0, g.Session.Field.SampleHeight(target.x, target.z));
        var stand = line.Tail - line.F * 3f + line.R * side * 0.3f;
        stand.y = Mathf.Max(0.05f, g.Session.Field.SampleHeight(stand.x, stand.z)) + 0.05f;
        var look = target - (stand + Vector3.up * 1.6f);
        float yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
        float pitch = -Mathf.Atan2(look.y, new Vector2(look.x, look.z).magnitude) * Mathf.Rad2Deg;
        g.Player.Teleport(stand, yaw, pitch);
        return $"route tool open · aiming at {target}";
    }

    public static string Finish(float side, float ahead, float lift)
    {
        var g = GameRoot.Instance;
        var line = FirstHopperLine(out var bv);
        var pts = (List<Vector3>)typeof(GameRoot).GetField("_routePts", F).GetValue(g);
        var corner = line.Tail + line.F * ahead + line.R * side;
        corner.y = Mathf.Max(0, g.Session.Field.SampleHeight(corner.x, corner.z)) + 0.9f + lift;
        pts.Add(corner);
        var rec = line.Rec;
        var ledger = new StoneLedger(g.Session);
        double m0 = g.Session.State.money;
        typeof(GameRoot).GetMethod("FinishRoute", F).Invoke(g, null);
        BeltView.Line now = null;
        foreach (var l in bv.Lines) if (l.Rec == rec) now = l;
        return $"path points {(rec.path == null ? 0 : rec.path.Length / 3)} · sections {now?.Segs.Count} · length {now?.Len:0.0} m (core {g.Session.Network.Line(rec).Length:0.0}) · paid {m0 - g.Session.State.money:0.00} € · ledger drift {ledger.Drift}";
    }
}
