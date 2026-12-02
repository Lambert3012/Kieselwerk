using System.Reflection;
using KW.Presentation;
using UnityEngine;

/// <summary>Belt overhaul: camera views of the first belt line (side, along, close, wide) via DbgCam.</summary>
public static class BeltShots
{
    static Camera Cam()
    {
        var go = GameObject.Find("DbgCam");
        if (go == null) go = new GameObject("DbgCam");
        var c = go.GetComponent<Camera>();
        if (c == null) c = go.AddComponent<Camera>();
        c.enabled = false; c.nearClipPlane = 0.03f; c.fieldOfView = 50;
        return c;
    }

    /// <summary>Feeds stones so the belt runs full, then places the camera. view: 0 side, 1 along from the hopper, 2 close on the gurt, 3 wide, 4 head at the silo.</summary>
    public static string View(int view, float along)
    {
        var g = GameRoot.Instance;
        var line = g.Belts.Lines[0];
        var s = g.Session;
        var bl = s.Network.Line(line.Rec);
        if (bl != null && bl.Waiting < 50) s.Network.Feed(line.Rec, 400, 0.05, false);
        var p = g.Belts.PointOn(line, Mathf.Min(along, line.Len - 0.5f));
        var seg = line.SegAt(Mathf.Min(along, line.Len - 0.5f));
        var f = seg.F; var side = Vector3.Cross(Vector3.up, f).normalized;
        var c = Cam().transform;
        switch (view)
        {
            case 0: c.position = p + side * 3.2f + Vector3.up * 0.6f; c.LookAt(p); break;
            case 1: c.position = line.Intake + Vector3.up * 1.2f - f * 1.5f + side * 0.6f; c.LookAt(p); break;
            case 2: c.position = p + side * 0.9f + Vector3.up * 0.55f - f * 0.6f; c.LookAt(p + f * 0.4f); break;
            case 3: c.position = p + side * 12f + Vector3.up * 5f - f * 4f; c.LookAt(p + f * 6f); break;
            case 4: { var h = g.Belts.PointOn(line, line.Len - 0.3f); c.position = h + side * 3.5f + Vector3.up * 0.5f - f * 2f; c.LookAt(h); break; }
        }
        return $"len {line.Len:0.0} segs {line.Segs.Count} p {p}";
    }
}
