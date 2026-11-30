using System.Threading.Tasks;
using KW.Presentation;
using UnityEngine;

/// <summary>Runs the performance prototype (plan 16 step 0.3) in the editor's play mode and returns the table.</summary>
public static class Bench
{
    public static async Task<string> Run()
    {
        UnityEditor.EditorUtility.audioMasterMute = true;
        GameRoot.SavesDisabled = true;
        Benchmark.Done = false;
        GameRoot.Instance.StartBenchmark();
        float t0 = Time.realtimeSinceStartup;
        while (!Benchmark.Done && Time.realtimeSinceStartup - t0 < 90f) await Task.Delay(250);
        return Benchmark.Done ? Benchmark.Result : "timeout";
    }
}
