using UnityEngine;
/// <summary>Design screenshots: holds the field strip at a given state every frame (Go), Stop removes it.</summary>
public static class HudForce
{
    public static string Go(float progress, int done)
    {
        var go = GameObject.Find("HudForce");
        if (go == null) go = new GameObject("HudForce");
        var b = go.GetComponent<HudForceB>();
        if (b == null) b = go.AddComponent<HudForceB>();
        b.P = progress; b.D = done;
        return "ok";
    }
    public static string Stop() { var go = GameObject.Find("HudForce"); if (go != null) Object.Destroy(go); return "stopped"; }
}
public class HudForceB : MonoBehaviour
{
    public float P; public int D;
    void LateUpdate() => KW.Presentation.GameRoot.Instance.Hud.SetSector("H2", P, P >= 1f, D, 108);
}
