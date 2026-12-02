using UnityEngine;
public static class FindMat
{
    public static string Run(string part)
    {
        string s = "";
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            foreach (var m in r.sharedMaterials)
                if (m != null && m.name.ToLower().Contains(part.ToLower()))
                { s += $"{r.name} <- {(r.transform.parent ? r.transform.parent.name : "-")} pos {r.bounds.center} size {r.bounds.size} active {r.gameObject.activeInHierarchy} en {r.enabled}\n"; break; }
        return s;
    }
}
