using System.Reflection;
using UnityEngine;
public static class PhotoCheck
{
    public static string On(float x, float y, float z, float pitch, float yaw)
    {
        var g = KW.Presentation.GameRoot.Instance;
        typeof(KW.Presentation.GameRoot).GetMethod("TogglePhoto", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(g, null);
        var cam = Camera.main.transform;
        cam.position = new Vector3(x, y, z);
        typeof(KW.Presentation.GameRoot).GetField("_photoYaw", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(g, yaw);
        typeof(KW.Presentation.GameRoot).GetField("_photoPitch", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(g, pitch);
        return $"photo on, timeScale {Time.timeScale}";
    }
    public static string Off()
    {
        var g = KW.Presentation.GameRoot.Instance;
        typeof(KW.Presentation.GameRoot).GetMethod("TogglePhoto", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(g, null);
        return $"photo off, timeScale {Time.timeScale}, cam parent {Camera.main.transform.parent?.name}";
    }
}
