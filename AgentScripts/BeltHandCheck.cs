using System.Reflection;
using KW.Core;
using KW.Presentation;
using KW.Presentation.World;
using UnityEngine;

/// <summary>Plan 16 step 1.6: stand next to a low belt section, tip the bucket onto it, take a stone off again.
/// Reports the interaction state, belt counts and the stone ledger.</summary>
public static class BeltHandCheck
{
    public static string Run()
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        UnityEditor.EditorUtility.audioMasterMute = true;
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        if (g.Menu.IsOpen) { g.Menu.Show(KW.Presentation.UI.MenuPanel.Page.None); typeof(GameRoot).GetMethod("CloseMenu", flags).Invoke(g, null); }
        var bv = Object.FindFirstObjectByType<BeltView>();
        BeltView.Line line = null; float along = 0;
        foreach (var l in bv.Lines)
            for (float s = 3.5f; s < l.Len - 1f; s += 0.5f)
            {
                var top = bv.PointOn(l, s);
                float ground = g.Session.Field.SampleHeight(top.x, top.z);
                if (top.y - Mathf.Max(0, ground) < 2.4f) { line = l; along = s; break; }
                if (line != null) break;
            }
        if (line == null) return "no low belt section";
        var p = bv.PointOn(line, along) - line.R * 1.0f;
        p.y = Mathf.Max(0.05f, g.Session.Field.SampleHeight(p.x, p.z)) + 0.05f;
        g.Player.Teleport(p, Quaternion.LookRotation(line.R).eulerAngles.y, 20f);
        Physics.SyncTransforms();
        string near = (string)typeof(GameRoot).GetMethod("NearInteractable", flags).Invoke(g, null);
        var s0 = g.Session;
        var ledger = new StoneLedger(s0);
        var net = s0.Network;
        var bl = line.Rec != null ? net.Line(line.Rec) : net.Line(line.Station);
        long before = net.StonesOnBelts;
        s0.State.bag = 20;
        ledger = new StoneLedger(s0);
        float pos = along * (bl.Length / line.Len);
        typeof(GameRoot).GetMethod("TipOntoBelt", flags).Invoke(g, new object[] { line, bl, along, pos });
        long afterTip = net.StonesOnBelts;
        int bagAfterTip = s0.State.bag;
        typeof(GameRoot).GetMethod("TakeFromBelt", flags).Invoke(g, new object[] { line, bl, pos });
        return $"near={near} · belt stones {before} -> {afterTip} after tipping 20 (bag {bagAfterTip}) -> {net.StonesOnBelts} after taking one (bag {s0.State.bag}) · ledger drift {ledger.Drift}";
    }
}
