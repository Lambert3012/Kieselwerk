using KW.Presentation;
using UnityEngine;
/// <summary>Belt redesign: give the first hopper's belt one corner and look at the transfer.</summary>
public static class CornerShot
{
    public static string Run()
    {
        var g = GameRoot.Instance;
        var line = g.Belts.Lines[0];
        var h = line.Rec;
        float y = g.Session.Field.SampleHeight(h.x + 6f, h.z) + 2.2f;
        h.path = new[] { h.x + 6f, y, h.z };
        var n = g.Belts.Rebuild(line);
        var corner = new Vector3(h.x + 6f, y, h.z);
        var go = GameObject.Find("DbgCam");
        go.transform.position = corner + new Vector3(-3.5f, 2.2f, -3.5f);
        go.transform.LookAt(corner);
        return $"segs {n.Segs.Count} len {n.Len:0.0}";
    }
}
