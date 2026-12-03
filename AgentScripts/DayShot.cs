using UnityEngine;
/// <summary>Design screenshots: freeze the day cycle at phase t (Go) or let it run again (Run).</summary>
public static class DayShot
{
    public static string Go(float t) { var d = KW.Presentation.World.DayCycle.Instance; if (d == null) return "no cycle"; d.T = t; d.Paused = true; return "t=" + t; }
    public static string Run() { var d = KW.Presentation.World.DayCycle.Instance; if (d == null) return "no cycle"; d.Paused = false; return "running"; }
}
