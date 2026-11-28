using System.Linq;
using UnityEngine;

public static class LadderProbe
{
    public static string Go()
    {
        string Describe(string name)
        {
            var go = GameObject.Find(name);
            if (go == null) return name + ": missing";
            var t = go.transform;
            var cols = string.Join(",", go.GetComponentsInChildren<Collider>().Select(c => c.GetType().Name + (c is BoxCollider b ? $"[{b.center} {b.size}]" : "")).Take(6));
            var kids = string.Join(",", Enumerable.Range(0, t.childCount).Select(i => t.GetChild(i).name + "@" + t.GetChild(i).localPosition.ToString("F2")).Take(8));
            var r = go.GetComponentsInChildren<Renderer>().FirstOrDefault();
            return $"{name}: pos {t.position:F2} rot {t.eulerAngles:F0} scale {t.lossyScale:F2} bounds {(r != null ? r.bounds.ToString() : "-")} cols {cols} kids {kids}";
        }
        // Blender (x, y, z) -> Unity local after the FBX export (axis_forward -Z, axis_up Y)
        var silo = GameObject.Find("Silo");
        string map = "";
        if (silo != null)
        {
            var mf = silo.GetComponentInChildren<MeshFilter>();
            map = mf != null ? $" mesh bounds local {mf.sharedMesh.bounds} child rot {mf.transform.localEulerAngles:F0} child scale {mf.transform.localScale:F2}" : "";
        }
        return Describe("Silo") + map + "\n" + Describe("ScreenPlant") + "\n" + Describe("SiloChute") + "\n" + Describe("SiteContainer");
    }
}
