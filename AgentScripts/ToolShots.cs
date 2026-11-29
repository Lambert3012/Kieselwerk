using System.Threading.Tasks;
using KW.Presentation;
using UnityEngine;

/// <summary>Live checks of the first-person tools: stand at the heap, set a shovel, dig and capture phases.</summary>
public static class ToolShots
{
    public static async Task<string> Setup(int shovel, int bin)
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        UnityEditor.EditorUtility.audioMasterMute = true;
        var s = g.Session;
        s.State.SetLevel("shov", shovel);
        s.State.SetLevel("bin", bin);
        typeof(GameRoot).GetMethod("ApplySettings", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(g, null);
        var tool = typeof(GameRoot).GetField("_tool", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(g) as KW.Presentation.Player.ToolView;
        tool.SetTools(shovel, bin);
        var f = s.Field;
        float z = 20.5f;
        g.Player.Teleport(new Vector3(0.5f, f.SampleHeight(0.5f, z) + 0.05f, z), 0f, 22f);
        s.State.bag = 0;
        await Task.Delay(600);
        return "ok";
    }

    /// <summary>One dig, then wait `ms` (to capture a phase of the cycle).</summary>
    public static async Task<string> DigWait(int ms)
    {
        var g = GameRoot.Instance;
        var p = g.Player.transform.position + g.Player.transform.forward * 1.6f;
        p.y = g.Session.Field.SampleHeight(p.x, p.z);
        g.TestScoopAt(p);
        await Task.Delay(ms);
        return "bag " + g.Session.State.bag;
    }
}
