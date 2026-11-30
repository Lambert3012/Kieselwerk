using System.Reflection;
using KW.Core;
using KW.Presentation;
using UnityEngine;

/// <summary>Plan 16 step 1.1: in the running game, belt stones are paid only when they fall into the silo.
/// Advances the real session by `seconds` of game time (independent of editor throttling) and reports
/// money, silo arrivals, the presentation's silo display and the stone ledger.</summary>
public static class SiloCheck
{
    public static string Run(float seconds)
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        UnityEditor.EditorUtility.audioMasterMute = true;
        var s = g.Session;
        long arrived = 0; double paid = 0;
        s.Network.ArrivedAtSilo += (h, m, v) => { arrived += h + m; paid += v; };
        double money0 = s.State.money;
        // tip a full bucket into the first hopper, like the player
        string tip = "no hopper";
        var ledger = new StoneLedger(s);
        if (s.State.hoppers.Count > 0)
        {
            s.State.bag = s.Economy.Capacity;   // a full bucket (injected before the ledger is based)
            ledger = new StoneLedger(s);
            double v = s.SellBagInto(s.State.hoppers[0]);
            tip = $"tipped {s.Economy.Capacity} (paid at once {v:0.00})";
        }
        for (float t = 0; t < seconds; t += 0.1f) s.Tick(0.1f);
        var acc = (double)typeof(GameRoot).GetField("_siloAcc", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(g);
        return $"{tip} · after {seconds:0}s: arrived {arrived}, paid {paid:0.00}, money +{s.State.money - money0:0.00}, " +
               $"silo display queued {acc:0.00} · on belts {s.Network.StonesOnBelts}, in bunkers {s.Network.StonesInStations} · ledger drift {ledger.Drift} ({ledger.Count()})";
    }
}
