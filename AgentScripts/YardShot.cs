using System.Reflection;
using KW.Presentation;
using KW.Presentation.UI;
using UnityEngine;

public static class YardShot
{
    public static string Go(float x, float z, float yaw, float pitch)
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        UnityEditor.EditorUtility.audioMasterMute = true;
        if (g.Menu.IsOpen)
        {
            g.Menu.Show(MenuPanel.Page.None);
            typeof(GameRoot).GetMethod("CloseMenu", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(g, null);
        }
        g.Player.Teleport(new Vector3(x, g.Session.Field.SampleHeight(x, z) + 0.1f, z), yaw, pitch);
        return "ok";
    }
}
