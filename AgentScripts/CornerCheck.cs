using KW.Core;
using KW.Presentation;
using KW.Presentation.World;
using UnityEngine;

/// <summary>Plan 17 step 2: a hopper belt with one corner point. Rebuilds it, checks that core and view agree on the
/// length, ticks stones around the corner and aims the debug camera at the corner.</summary>
public static class CornerCheck
{
    public static string Run(float side, float up)
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        UnityEditor.EditorUtility.audioMasterMute = true;
        var s = g.Session;
        var bv = Object.FindFirstObjectByType<BeltView>();
        BeltView.Line line = null;
        foreach (var l in bv.Lines) if (l.Rec != null) { line = l; break; }
        if (line == null) return "no hopper";
        var h = line.Rec;
        // corner: halfway to the head, pushed sideways and up
        var mid = Vector3.Lerp(line.Tail, line.Head, 0.45f) + line.R * side + Vector3.up * up;
        h.path = new[] { mid.x, mid.y, mid.z };
        var nl = bv.Rebuild(line);
        var net = s.Network.Line(h);
        var ledger = new StoneLedger(s);
        s.Network.Feed(h, 60, 0.1, true);
        ledger = new StoneLedger(s);
        for (int i = 0; i < 200; i++) s.Tick(0.05f);
        var go = GameObject.Find("DbgCam");
        if (go == null) go = new GameObject("DbgCam");
        var c = go.GetComponent<Camera>();
        if (c == null) c = go.AddComponent<Camera>();
        c.enabled = false;
        c.fieldOfView = 60;
        go.transform.position = mid + nl.R * 7f + Vector3.up * 3f - nl.F * 4f;
        go.transform.LookAt(mid);
        return $"sections {nl.Segs.Count} · view len {nl.Len:0.0} m · core len {net.Length:0.0} m · stones on it {net.Stones.Count} · ledger drift {ledger.Drift}";
    }
}
