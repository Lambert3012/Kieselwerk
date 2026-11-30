using System.Reflection;
using KW.Core;
using KW.Presentation;
using KW.Presentation.World;
using UnityEngine;

/// <summary>Spec 12 part C: a hopper can be moved (R); its belt is rebuilt from the new spot, stones on it stay.</summary>
public static class HopperMoveCheck
{
    public static string Run(float dx, float dz)
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        UnityEditor.EditorUtility.audioMasterMute = true;
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var s = g.Session;
        var bv = Object.FindFirstObjectByType<BeltView>();
        BeltView.Line line = null;
        foreach (var l in bv.Lines) if (l.Rec != null) { line = l; break; }
        if (line == null) return "no hopper";
        var rec = line.Rec;
        s.Network.Feed(rec, 30, 0.1, true);
        for (int i = 0; i < 40; i++) s.Tick(0.05f);
        var ledger = new StoneLedger(s);
        long onBelts = s.Network.StonesOnBelts;
        var from = new Vector3(rec.x, 0, rec.z);
        var to = from + new Vector3(dx, 0, dz);
        to.y = Mathf.Max(0.05f, s.Field.SampleHeight(to.x, to.z));
        bool ok = g.HopperSpotOk(to, rec);
        typeof(GameRoot).GetMethod("BeginHopperMove", flags).Invoke(g, new object[] { line });
        typeof(GameRoot).GetMethod("PlaceHopper", flags).Invoke(g, new object[] { to });
        BeltView.Line now = null;
        foreach (var l in bv.Lines) if (l.Rec == rec) now = l;
        bool placing = (bool)typeof(GameRoot).GetProperty("Placing", flags).GetValue(g);
        return $"spot ok {ok} · moved {from} -> ({rec.x:0.0}, {rec.z:0.0}) · line rebuilt {now != null && now != line} len {line.Len:0.0} -> {(now != null ? now.Len : 0):0.0} · " +
               $"belt stones {onBelts} -> {s.Network.StonesOnBelts} · ledger drift {ledger.Drift} · still placing {placing} · hoppers {s.State.hoppers.Count}";
    }
}
