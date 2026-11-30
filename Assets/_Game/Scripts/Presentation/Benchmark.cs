using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace KW.Presentation
{
    /// <summary>
    /// Plan 16 step 0.3 – performance prototype: a crowded late-game view (bed stones ×1.5 ≈ 70k near the viewer,
    /// 3,000 belt stones, 50 machines at work) measured at every graphics level from a fixed spot.
    /// Start: player with `-kwbench` (Windows build) or AgentScripts/Bench.cs in the editor. Never saves; muted.
    /// Result: Debug.Log + &lt;persistentDataPath&gt;/benchmark.txt.
    /// </summary>
    public sealed class Benchmark : MonoBehaviour
    {
        public static string Result;
        public static bool Done;
        public float SettleSeconds = 3f, MeasureSeconds = 8f, BedBoost = 1.5f;
        public int BeltStones = 3000, MachineCount = 50;

        readonly List<Matrix4x4> _belt = new List<Matrix4x4>();
        RenderParams _beltRp;
        Mesh _beltMesh;

        public static bool Requested()
        {
            foreach (var a in System.Environment.GetCommandLineArgs()) if (a == "-kwbench") return true;
            return false;
        }

        IEnumerator Start()
        {
            Done = false;
            var g = GameRoot.Instance;
            GameRoot.SavesDisabled = true;
            AudioListener.volume = 0f;
            yield return null;
            var s = g.Session;
            s.State.money = 1e12;
            s.State.SetLevel("shov", 2);
            foreach (var id in new[] { "tech_arm", "tech_vac", "tech_mini", "tech_bag", "tech_big", "tech_loader", "tech_drag" }) s.Economy.Buy(id);
            s.State.milestone = 99;

            // 50 machines in two rows along the mountain foot, around the viewpoint
            string[] types = { "arm", "vac", "mini", "bag" };
            float viewZ = 0f;
            int placed = 0;
            for (int i = 0; i < MachineCount * 3 && placed < MachineCount; i++)
            {
                float x = -36f + (i % 25) * 3f, row = (i / 25) % 2;
                float foot = 6f;
                while (s.Field.SampleHeight(x, foot) < 0.3f && foot < 90f) foot += 0.5f;
                if (Mathf.Abs(x) < 3f) viewZ = foot;
                var rig = g.TestPlaceMachine(types[placed % types.Length], x, foot - 1.6f - row * 4.5f, 0);
                if (rig != null) placed++;
            }
            if (viewZ <= 0) viewZ = 20f;

            // 3,000 stones riding on belts (stand-in for phase-1 belt stones): 6 lines of 500 at 0.3 m spacing
            _beltMesh = g.RockMeshes != null && g.RockMeshes.Length > 0 ? g.RockMeshes[0] : null;
            var mat = g.ScatterMats != null && g.ScatterMats.Length > 0 ? g.ScatterMats[0] : g.PebbleMat;
            if (_beltMesh != null && mat != null)
            {
                mat.enableInstancing = true;
                _beltRp = new RenderParams(mat) { shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On, receiveShadows = true, worldBounds = new Bounds(Vector3.zero, Vector3.one * 2000) };
                float sc = 0.22f / Mathf.Max(0.001f, _beltMesh.bounds.size.magnitude * 0.6f);
                for (int i = 0; i < BeltStones; i++)
                {
                    int line = i / 500, k = i % 500;
                    var p = new Vector3(-30f + line * 12f, 1.2f + line * 0.2f, viewZ - 14f + k * 0.3f * 0.2f);
                    p.x += (k % 5) * 0.06f;
                    _belt.Add(Matrix4x4.TRS(p, Quaternion.Euler(k * 37 % 360, k * 53 % 360, 0), Vector3.one * sc));
                }
            }

            // fixed viewpoint: on the lower slope, looking up the heap (the near stone bed fills the view),
            // machines working to both sides
            float vz = viewZ + 2.5f;
            float vy = s.Field.SampleHeight(0.5f, vz) + 0.1f;
            g.Player.Teleport(new Vector3(0.5f, vy, vz), 0f, -4f);

            var sb = new StringBuilder();
            sb.AppendLine($"Kieselwerk benchmark {System.DateTime.Now:yyyy-MM-dd HH:mm} · {SystemInfo.graphicsDeviceName} · {SystemInfo.processorType} · {Screen.width}x{Screen.height} · editor {Application.isEditor}");
            sb.AppendLine($"machines {placed}, belt stones {_belt.Count}, bed boost ×{BedBoost}");
            float baseNear = g.Scatter != null ? g.Scatter.NearDensity : 0;
            for (int q = 0; q <= 2; q++)
            {
                g.Settings.quality = q;
                g.ApplySettings();
                if (g.Scatter != null) { g.Scatter.NearDensity = baseNear * BedBoost; g.Scatter.ForceRebuild(); }
                yield return new WaitForSecondsRealtime(SettleSeconds);
                var dts = new List<float>();
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < MeasureSeconds)
                {
                    yield return null;
                    dts.Add(Time.unscaledDeltaTime);
                }
                dts.Sort();
                float sum = 0; foreach (var d in dts) sum += d;
                float avg = sum / Mathf.Max(1, dts.Count);
                float p99 = dts.Count > 0 ? dts[Mathf.Min(dts.Count - 1, (int)(dts.Count * 0.99f))] : 0;
                int inst = g.Scatter != null ? g.Scatter.InstanceCount : 0;
                string name = GameSettings.QualityEn[q];
                sb.AppendLine($"{name,-6}: {1f / avg,6:0.0} fps avg · {avg * 1000f:0.00} ms · 1% low {1f / Mathf.Max(1e-4f, p99):0.0} fps ({p99 * 1000f:0.0} ms) · bed instances {inst}");
            }
            if (g.Scatter != null) g.Scatter.NearDensity = baseNear;
            Result = sb.ToString();
            Debug.Log("[KW] " + Result);
            try { File.WriteAllText(Path.Combine(Application.persistentDataPath, "benchmark.txt"), Result); } catch { }
            Done = true;
            if (!Application.isEditor && Requested()) Application.Quit();
        }

        void Update()
        {
            if (_beltMesh == null || _belt.Count == 0) return;
            // belt stones move like on a running belt
            float v = 1.1f * Time.deltaTime;
            for (int i = 0; i < _belt.Count; i++)
            {
                var m = _belt[i];
                m.m23 += v;
                if (m.m23 > 60f) m.m23 -= 30f;
                _belt[i] = m;
            }
            Graphics.RenderMeshInstanced(_beltRp, _beltMesh, 0, _belt);
        }
    }
}
