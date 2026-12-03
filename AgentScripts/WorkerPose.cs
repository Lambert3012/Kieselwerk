using UnityEngine;

/// <summary>Puts the camera in front of a worker (by index) to look at his activity.</summary>
public static class WorkerPose
{
    public static string Look(int index, float dist, float side)
    {
        var root = GameObject.Find("StaffCars");
        if (root == null) return "no StaffCars";
        int i = 0;
        foreach (Transform w in root.transform)
        {
            if (w.name != "Worker") continue;
            if (i++ != index) continue;
            var fwd = w.rotation * Quaternion.Euler(0, 180f, 0) * Vector3.forward;   // model faces -Z
            var right = Vector3.Cross(Vector3.up, fwd);
            var cam = w.position + fwd * dist + right * side;
            var dir = w.position + Vector3.up * 1.0f - (cam + Vector3.up * 1.6f);
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(dir.y, new Vector2(dir.x, dir.z).magnitude) * Mathf.Rad2Deg;
            return cam.x.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "," + cam.z.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "," + yaw.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + "," + pitch.ToString("0", System.Globalization.CultureInfo.InvariantCulture);
        }
        return "none";
    }

    /// <summary>Freezes every worker in place (long wait) so a shot can be lined up.</summary>
    public static string Hold()
    {
        var root = GameObject.Find("StaffCars");
        int n = 0;
        foreach (Transform w in root.transform)
            foreach (var m in w.GetComponents<MonoBehaviour>())
                if (m.GetType().Name == "Walker")
                {
                    var f = m.GetType().GetField("_wait", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    var t = m.GetType().GetField("_target", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    t.SetValue(m, w.position);
                    f.SetValue(m, 60f);
                    n++;
                }
        return "held " + n;
    }
}
