using System.Reflection;
using KW.Presentation;
using KW.Presentation.UI;
using UnityEngine;

/// <summary>Agent check for machine models: place one machine at the mountain foot and aim a debug camera at it
/// (capture with `capture game_view --camera DbgCam`).</summary>
public static class MachineShot
{
    static Transform _last;

    /// <summary>Place + aim in one run (each script run is its own assembly, statics do not survive).</summary>
    public static string Shot(string type, float right, float up, float back, float fov)
    {
        var r = Place(type);
        return r + " / " + Cam(right, up, back, fov);
    }

    public static string Place(string type)
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        UnityEditor.EditorUtility.audioMasterMute = true;
        if (g.Menu.IsOpen)
        {
            g.Menu.Show(MenuPanel.Page.None);
            typeof(GameRoot).GetMethod("CloseMenu", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(g, null);
        }
        Time.timeScale = 1f;
        var s = g.Session;
        s.State.money = 1e7;
        foreach (var id in new[] { "tech_arm", "tech_vac", "tech_mini", "tech_bag", "tech_big", "tech_loader", "tech_drag" }) s.Economy.Buy(id);
        float foot = 12f;
        while (s.Field.SampleHeight(0.5f, foot) < 0.3f && foot < 80f) foot += 0.25f;
        var rig = g.TestPlaceMachine(type, -2f, foot - 1.6f, 0);
        if (rig == null) return "place failed";
        _last = rig.Root;
        return $"{type} at {rig.Root.position}";
    }

    /// <summary>Camera at (right, up, back) metres from the machine in its own frame, looking at its middle.</summary>
    public static string Cam(float right, float up, float back, float fov)
    {
        if (_last == null) return "no machine";
        var go = GameObject.Find("DbgCam");
        if (go == null) go = new GameObject("DbgCam");
        var c = go.GetComponent<Camera>();
        if (c == null) c = go.AddComponent<Camera>();   // GetComponent returns a fake null in the editor: no ??
        c.enabled = false;
        c.nearClipPlane = 0.05f;
        c.fieldOfView = fov;
        var mid = _last.position + Vector3.up * 1.2f + _last.forward * 0.6f;
        go.transform.position = mid + _last.right * right + Vector3.up * up - _last.forward * back;
        go.transform.LookAt(mid);
        return "cam";
    }
}
