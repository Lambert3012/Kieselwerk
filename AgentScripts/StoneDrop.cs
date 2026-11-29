using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using KW.Presentation;
using UnityEngine;

/// <summary>Agent test for the loose stones: drops a burst on a slope of the heap, steps the physics itself
/// (CLI calls are slower than the stones' life) and reports how far they travel over time.</summary>
public static class StoneDrop
{
    /// <summary>Drop n stones on the steepest slope near the player, simulate `seconds`, leave them lying for a shot.</summary>
    public static string Drop(int n, float seconds)
    {
        var g = GameRoot.Instance;
        if (g == null || g.Loose == null) return "no game";
        var f = g.Session.Field;
        Vector3 best = Vector3.zero;
        float bestSlope = 0;
        float pz = g.Player.transform.position.z;
        for (float z = pz + 8; z < pz + 30; z += 0.5f)
            for (float x = -10; x <= 10; x += 2)
            {
                float gx = f.SampleHeight(x + 0.6f, z) - f.SampleHeight(x - 0.6f, z);
                float gz = f.SampleHeight(x, z + 0.6f) - f.SampleHeight(x, z - 0.6f);
                float s = Mathf.Sqrt(gx * gx + gz * gz) / 1.2f;
                if (s > bestSlope && s < 1.2f) { bestSlope = s; best = new Vector3(x, f.SampleHeight(x, z), z); }
            }
        var down = new Vector3(
            -(f.SampleHeight(best.x + 0.6f, best.z) - f.SampleHeight(best.x - 0.6f, best.z)), 0,
            -(f.SampleHeight(best.x, best.z + 0.6f) - f.SampleHeight(best.x, best.z - 0.6f))).normalized;

        var before = new HashSet<Transform>();
        foreach (Transform t in g.Loose.transform) if (t.gameObject.activeSelf) before.Add(t);
        g.Loose.Burst(best, down, n, 2.2f);
        var mine = new List<Transform>();
        foreach (Transform t in g.Loose.transform) if (t.gameObject.activeSelf && !before.Contains(t)) mine.Add(t);
        var start = mine.ToDictionary(t => t, t => t.position);

        // step physics + the stones' own FixedUpdate (extra gravity, rolling resistance) by hand
        var fixedUpdate = typeof(KW.Presentation.World.LooseStones).GetMethod("FixedUpdate", BindingFlags.NonPublic | BindingFlags.Instance);
        var mode = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;
        var trace = new List<string>();
        int steps = Mathf.RoundToInt(seconds / 0.02f);
        for (int i = 1; i <= steps; i++)
        {
            fixedUpdate.Invoke(g.Loose, null);
            Physics.Simulate(0.02f);
            if (i % 25 == 0)
            {
                var d = mine.Select(t => { var v = t.position - start[t]; v.y = 0; return v.magnitude; }).ToList();
                int moving = mine.Count(t => t.GetComponent<Rigidbody>().linearVelocity.magnitude > 0.2f);
                trace.Add($"t{i * 0.02f:0.0}s avg {d.Average():0.00} max {d.Max():0.00} moving {moving}");
            }
        }
        Physics.simulationMode = mode;

        // debug camera beside the spot, looking across the slope
        var cam = GameObject.Find("DbgCam") ?? new GameObject("DbgCam", typeof(Camera));
        var side = Vector3.Cross(Vector3.up, down);
        var mid = best + down * 1.0f;
        cam.transform.position = mid + side * 2.4f + Vector3.up * 1.3f;
        cam.transform.LookAt(mid);
        var c = cam.GetComponent<Camera>();
        c.enabled = false;
        c.nearClipPlane = 0.05f;
        c.fieldOfView = 55;
        Time.timeScale = 0f;      // freeze so the CLI shot still sees them (they sink back when still); Resume() undoes
        return $"spot {best} slope {bestSlope:0.00} stones {mine.Count} | " + string.Join(" | ", trace);
    }

    public static string Resume()
    {
        Time.timeScale = 1f;
        var g = GameRoot.Instance;
        if (g != null) g.Scatter.enabled = true;
        var cam = GameObject.Find("DbgCam");
        if (cam != null) cam.GetComponent<Camera>().enabled = false;
        return "resumed";
    }
}
