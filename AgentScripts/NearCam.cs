using System.Linq;
using UnityEngine;
public static class NearCam
{
    public static string Run(float maxDist)
    {
        var cam = Camera.main;
        var list = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
            .Where(r => r.enabled && r.gameObject.activeInHierarchy)
            .Select(r => (r, d: Vector3.Distance(r.bounds.center, cam.transform.position), vp: cam.WorldToViewportPoint(r.bounds.center)))
            .Where(x => x.d < maxDist && x.vp.z > 0 && x.vp.x > 0.2f && x.vp.x < 0.8f && x.vp.y > 0.1f && x.vp.y < 0.95f)
            .Where(x => !x.r.name.Contains("Chunk") && x.r.transform.parent != null && x.r.transform.parent.name != "Fx").OrderBy(x => x.d).Take(25);
        string s = $"cam {cam.transform.position} menuOpen {KW.Presentation.GameRoot.Instance.Menu.IsOpen}\n";
        foreach (var x in list) s += $" {x.d:0.0} m {x.r.name} <- {(x.r.transform.parent ? x.r.transform.parent.name : "-")} size {x.r.bounds.size} vp {x.vp}\n";
        return s;
    }
}
