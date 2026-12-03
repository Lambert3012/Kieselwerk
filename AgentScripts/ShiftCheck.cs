using System.Text;
using UnityEngine;

/// <summary>Staff cars + workers (StaffCars): list what stands/moves where; jump the day cycle to knocking-off/morning.</summary>
public static class ShiftCheck
{
    public static string List()
    {
        var root = GameObject.Find("StaffCars");
        if (root == null) return "no StaffCars";
        var sb = new StringBuilder("T=" + (KW.Presentation.World.DayCycle.Instance != null ? KW.Presentation.World.DayCycle.Instance.T.ToString("0.000") : "-") + "\n");
        foreach (Transform c in root.transform)
        {
            bool moving = false;
            foreach (var m in c.GetComponents<MonoBehaviour>()) if (m.GetType().Name == "Drive") moving = true;
            sb.Append(c.name + (moving ? " (moving)" : "") + " " + c.position.ToString("0.0") + " yaw " + c.eulerAngles.y.ToString("0") + "\n");
        }
        return sb.ToString();
    }

    /// <summary>Sets the day phase and lets it run (time scale for fast checks).</summary>
    public static string Jump(float t, float timeScale)
    {
        var d = KW.Presentation.World.DayCycle.Instance;
        if (d == null) return "no day cycle";
        d.T = t; d.Paused = false;
        Time.timeScale = timeScale;
        return "t=" + t;
    }
}
