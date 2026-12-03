using UnityEngine;

/// <summary>Blasting test: plants a charge on the mountain in front of the camera, or at a given spot.</summary>
public static class BlastTest
{
    public static string Plant(float x, float z)
    {
        var g = KW.Presentation.GameRoot.Instance;
        if (g.Blast == null) return "no blast";
        var s = g.Session;
        var p = new Vector3(x, s.Field.SampleHeight(x, z), z);
        bool ok = g.Blast.Plant(p, Vector3.forward);
        return (ok ? "planted " : "refused ") + p + " charges " + g.Blast.Charges + " unlocked " + g.Blast.Unlocked;
    }

    public static string Boulders()
    {
        var root = GameObject.Find("Blasting");
        var sb = new System.Text.StringBuilder();
        foreach (Transform t in root.transform) if (t.name == "Boulder") sb.Append(t.position.ToString("0.0") + " ");
        return sb.ToString();
    }
}
