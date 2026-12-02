using System.Threading.Tasks;
using KW.Presentation;
using UnityEngine;
/// <summary>Plan 18 loose stones in the loader bucket: full bucket, then a sharp fast curve vs. slow straight driving.</summary>
public static class SpillCheck
{
    public static async Task<string> Run(float throttle, float steer, float seconds)
    {
        var g = GameRoot.Instance;
        var s = g.Session;
        s.State.loaderOwned = true;
        if (!g.Drive.Driving) g.Drive.Enter();
        s.State.loaderLoad = s.Loader.Capacity;
        if (throttle > 0.9f)
        {
            // open yard, away from silo and fences
            var v = g.Drive.Vehicle;
            v.position = new Vector3(-2f, s.Field.SampleHeight(-2f, -6f), -6f);
            await Task.Delay(200);
        }
        int before = s.Loader.Load;
        g.Drive.TestThrottle = throttle; g.Drive.TestSteer = steer;
        float maxLat = 0, maxJolt = 0, t0 = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - t0 < seconds)
        {
            maxLat = Mathf.Max(maxLat, g.Drive.LateralAccel); maxJolt = Mathf.Max(maxJolt, g.Drive.Jolt);
            await Task.Delay(50);
        }
        g.Drive.TestThrottle = 0; g.Drive.TestSteer = 0;
        return $"load {before} -> {s.Loader.Load} (spilled {before - s.Loader.Load}), max lateral {maxLat:0.0} m/s², max jolt {maxJolt:0.0}, speed {g.Drive.Speed:0.0}";
    }
}
