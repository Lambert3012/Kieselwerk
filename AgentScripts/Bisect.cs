using System.Linq;
using UnityEngine;
public static class Bisect
{
    public static string Roots()
    {
        var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
        string s = "";
        foreach (var r in roots) s += r.name + "(" + r.GetComponentsInChildren<Renderer>().Length + ") ";
        foreach (var r in roots) if (r.name.Contains("Root") || r.name.Contains("Game")) foreach (Transform c in r.transform) s += "\n  " + c.name + "(" + c.GetComponentsInChildren<Renderer>().Length + ")";
        return s;
    }

    public static string Hide(string names, bool hide)
    {
        int n = 0;
        foreach (var nm in names.Split(','))
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name == nm) foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { r.enabled = !hide; n++; }
        return "toggled " + n;
    }
}
