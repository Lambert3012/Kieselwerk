using System.Reflection;
using KW.Presentation;
using KW.Presentation.UI;
using UnityEngine;

/// <summary>Block F shuttle runs: a hopper 20 m in front of the mountain foot (nothing in its feed circle), a grabber
/// arm at its post. The session is ticked directly until the arm is out at the gravel (or on its way back), then a
/// debug camera looks at it (capture with `capture game_view --camera DbgCam`).
/// Shot(x, phase, ...) – phase 1 = out digging, 2 = driving back.</summary>
public static class ShuttleShot
{
    public static string Shot(float x, int phase, float right, float up, float back, float fov)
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
        s.State.SetLevel("shov", 2);
        float foot = 5f;
        while (s.Field.SampleHeight(x, foot) < 0.3f && foot < 80f) foot += 0.25f;
        var rig = g.TestPlaceMachine("arm", x, foot - 18f, 0);
        if (rig == null) return "machine failed";
        var hop = g.TestPlaceHopper(x, foot - 20.5f);
        if (hop == null) return "hopper failed";
        var m = rig.Rec;
        int ticks = 0, sawOut = 0;
        while (ticks < 6000)
        {
            s.Tick(0.1f);
            ticks++;
            if (m.shuttle == 1) sawOut++;
            if (phase == 1 && m.shuttle == 1 && m.stock > s.Machines.Capacity(m) / 2) break;
            if (phase == 2 && m.shuttle == 2 && Vector2.Distance(new Vector2(m.x, m.z), new Vector2(m.hx, m.hz)) < 9f) break;
        }
        var go = GameObject.Find("DbgCam");
        if (go == null) go = new GameObject("DbgCam");
        var c = go.GetComponent<Camera>();
        if (c == null) c = go.AddComponent<Camera>();
        c.enabled = false;
        c.nearClipPlane = 0.05f;
        c.fieldOfView = fov;
        var mid = new Vector3(m.x, s.Field.SampleHeight(m.x, m.z) + 1.0f, m.z);
        go.transform.position = mid + new Vector3(right, up, -back);
        go.transform.LookAt(mid + new Vector3(0, 0, 2f));
        return $"after {ticks * 0.1f:0} s: shuttle {m.shuttle} at ({m.x:0.0},{m.z:0.0}) post ({m.hx:0.0},{m.hz:0.0}) stock {m.stock}/{s.Machines.Capacity(m)} dug {m.dug} out-ticks {sawOut} · hopper ({hop.Rec.x:0.0},{hop.Rec.z:0.0})";
    }
}
