using UnityEngine;
using KW.Presentation;

/// <summary>Skip heap check (block F): after InfoShot.Shot placed a machine, point DbgCam at its skip.</summary>
public static class PileShot
{
    public static string Aim(float right, float up, float back)
    {
        var g = GameRoot.Instance;
        var r = g.Machines.Rigs[g.Machines.Rigs.Count - 1];
        var go = GameObject.Find("DbgCam");
        if (go == null) go = new GameObject("DbgCam");
        var c = go.GetComponent<Camera>();
        if (c == null) c = go.AddComponent<Camera>();
        c.enabled = false; c.fieldOfView = 45; c.nearClipPlane = 0.05f;
        var p = r.Arm.BinWorld;
        go.transform.position = p + new Vector3(right, up, -back);
        go.transform.LookAt(p);
        return $"stock {r.Rec.stock} shown {r.PileShown}";
    }
}
