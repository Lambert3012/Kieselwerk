using System.Reflection;
using UnityEngine;
public static class ArcDbg
{
    public static string Run()
    {
        var g = KW.Presentation.GameRoot.Instance;
        KW.Presentation.GameRoot.AgentAim = true;
        var th = (KW.Presentation.Player.StoneThrow)typeof(KW.Presentation.GameRoot).GetField("_throw", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(g);
        var lr = th.GetComponentInChildren<LineRenderer>();
        var cam = Camera.main.transform;
        string s = $"n {lr.positionCount} world {lr.useWorldSpace} width {lr.widthMultiplier} cam {cam.position} fwd {cam.forward}\n";
        for (int i = 0; i < lr.positionCount; i += Mathf.Max(1, lr.positionCount / 8)) s += lr.GetPosition(i) + " ";
        s += "\nlast " + lr.GetPosition(lr.positionCount - 1);
        var from = cam.TransformPoint(new Vector3(0.18f, -0.12f, 0.35f));
        if (Physics.Linecast(from, from + cam.forward * 0.5f, out var hit)) s += "\nfirst hit " + hit.collider.name + " at " + hit.point;
        return s;
    }
}
