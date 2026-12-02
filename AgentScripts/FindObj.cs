using UnityEngine;
public static class FindObj
{
    public static string Run(string part)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name.ToLower().Contains(part.ToLower()) && (t.parent == null || !t.parent.name.ToLower().Contains(part.ToLower())))
            {
                var r = t.GetComponentsInChildren<Renderer>();
                Bounds b = r.Length > 0 ? r[0].bounds : new Bounds(t.position, Vector3.zero);
                foreach (var x in r) b.Encapsulate(x.bounds);
                sb.AppendLine($"{t.name} pos {t.position} rot {t.eulerAngles.y:0} bounds {b.center} size {b.size}");
            }
        return sb.ToString();
    }
}
