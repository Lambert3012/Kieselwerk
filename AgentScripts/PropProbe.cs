using System.Linq;
using UnityEngine;

public static class PropProbe
{
    public static string Go()
    {
        var all = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
            .Where(t => t.parent != null && (t.parent.name == "Yard" || t.parent.name == "Props" || t.parent.name.Contains("Prop") || t.parent.name.Contains("Scan")))
            .Select(t =>
            {
                var r = t.GetComponentsInChildren<Renderer>();
                var size = r.Length > 0 ? r.Aggregate(r[0].bounds, (b, x) => { b.Encapsulate(x.bounds); return b; }).size : Vector3.zero;
                return $"{t.parent.name}/{t.name} @{t.position:F0} size {size:F1} col {(t.GetComponentInChildren<Collider>() != null ? t.GetComponentInChildren<Collider>().GetType().Name : "-")}";
            });
        var parents = string.Join(",", Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.parent == null).Select(t => t.name));
        return parents + "\n" + string.Join("\n", all.Take(70));
    }
}
