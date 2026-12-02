using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
public static class CrackDbg2
{
    public static async Task<string> Run()
    {
        var g = KW.Presentation.GameRoot.Instance;
        var cv = (KW.Presentation.Feedback.CrackView)typeof(KW.Presentation.GameRoot).GetField("_crack", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(g);
        var root = (Transform)typeof(KW.Presentation.Feedback.CrackView).GetField("_root", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(cv);
        cv.Play(KW.Core.GameSession.CrackKind.Plain);
        await Task.Delay(800);
        var cam = Camera.main;
        string s = $"busy {cv.Busy} active {root.gameObject.activeInHierarchy} lpos {root.localPosition} lscale {root.localScale}\n";
        foreach (var r in root.GetComponentsInChildren<Renderer>())
        {
            var vp = cam.WorldToViewportPoint(r.bounds.center);
            s += $" {r.name} en {r.enabled} vis {r.isVisible} size {r.bounds.size} vp {vp} mat {(r.sharedMaterial == null ? "null" : r.sharedMaterial.shader.name)}\n";
        }
        return s;
    }
}
