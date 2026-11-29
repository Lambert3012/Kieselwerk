using KW.Presentation;
using KW.Presentation.Player;
using UnityEngine;

/// <summary>Live tuning of the first-person shovel pose.</summary>
public static class ToolPose
{
    static ToolView Tool() => (ToolView)typeof(GameRoot).GetField("_tool", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(GameRoot.Instance);

    public static string Offset(float x, float y, float z) { Tool().ShovelOffset = new Vector3(x, y, z); return "ok"; }

    public static async System.Threading.Tasks.Task<string> Set(float px, float py, float pz, float rx, float ry, float rz, float cycle)
    {
        var t = Tool();
        t.RestPosR = new Vector3(px, py, pz);
        t.RestRotR = new Vector3(rx, ry, rz);
        t.TestCycle = cycle;
        await System.Threading.Tasks.Task.Delay(900);
        return "ok";
    }
}
