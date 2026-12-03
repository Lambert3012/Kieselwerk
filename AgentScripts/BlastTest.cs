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

public static class BoulderTest
{
    /// <summary>Camera to the nearest resting boulder (2.5 m away, looking at it).</summary>
    public static string Look()
    {
        var root = GameObject.Find("Blasting");
        Transform best = null;
        foreach (Transform t in root.transform) if (t.name == "Boulder" && (best == null || t.position.z < best.position.z)) best = t;
        if (best == null) return "none";
        var p = best.position;
        return p.x.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "," + (p.z - 2.6f).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + ",0,25";
    }

    /// <summary>Digs at the nearest boulder through the game's own Dig (as the player would).</summary>
    public static string Hit()
    {
        var g = KW.Presentation.GameRoot.Instance;
        var root = GameObject.Find("Blasting");
        Transform best = null;
        foreach (Transform t in root.transform) if (t.name == "Boulder" && (best == null || t.position.z < best.position.z)) best = t;
        if (best == null) return "none";
        double before = g.Session.State.money;
        var m = typeof(KW.Presentation.GameRoot).GetMethod("Dig", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        m.Invoke(g, new object[] { true, best.position, -1 });
        return "money +" + (g.Session.State.money - before).ToString("0.00") + " boulder " + (best == null ? "gone" : "still");
    }
}
