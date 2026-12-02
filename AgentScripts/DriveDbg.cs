using System.Threading.Tasks;
using UnityEngine;
public static class DriveDbg
{
    public static async Task<string> Run()
    {
        var g = KW.Presentation.GameRoot.Instance;
        var d = g.Drive;
        var p0 = d.Vehicle != null ? d.Vehicle.position : Vector3.zero;
        d.TestThrottle = -1f;
        await Task.Delay(1500);
        var p1 = d.Vehicle.position;
        d.TestThrottle = 0;
        return $"driving {d.Driving} ts {Time.timeScale} dt {Time.deltaTime:0.000} inputEnabled {g.Player.InputEnabled} speed {d.Speed:0.00} moved {Vector3.Distance(p0, p1):0.00}";
    }
}
