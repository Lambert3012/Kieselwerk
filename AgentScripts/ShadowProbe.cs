using KW.Presentation;
using UnityEngine;

public static class ShadowProbe
{
    public static string Probe()
    {
        var g = GameRoot.Instance;
        var cam = Camera.main;
        var sun = RenderSettings.sun != null ? RenderSettings.sun : Object.FindFirstObjectByType<Light>();
        var sb = new System.Text.StringBuilder();
        foreach (var sp in new[] { new Vector2(1000, 350), new Vector2(100, 270) })
        {
            var ray = cam.ScreenPointToRay(new Vector3(sp.x / 1280f * cam.pixelWidth, (720 - sp.y) / 720f * cam.pixelHeight, 0));
            if (!g.Terrain.Raycast(ray, 200, out var p)) { sb.Append("no terrain hit; "); continue; }
            var toSun = -sun.transform.forward;
            var hits = Physics.RaycastAll(p + toSun * 0.05f, toSun, 500f);
            sb.Append($"point {p}: ");
            foreach (var h in hits) sb.Append(h.collider.name + "/" + h.collider.transform.root.name + $"@{h.distance:0.0} ");
            sb.Append("; ");
        }
        return sb.ToString();
    }
}
