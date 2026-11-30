using System.Collections.Generic;
using KW.Presentation;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Plan 16 step 0.1 – stair prototype: the same slope (38°, with a dug pit) built three ways out of real stones
/// (Rocks.fbx + KW/Stone), side by side far away from the yard (x = 2000), for a picture comparison:
///   A = columns 1 × 1 m, 4 × 4 stones per layer (spec 12 part D as written: 0.72 m steps on 38°)
///   B = stones laid on the smoothed surface (no columns, 2 layers along the normal)
///   C = columns 0.5 × 0.5 m, 2 × 2 stones per layer
/// Edit mode only, nothing is saved: Build() → Cam(...) + capture → Clear().
/// </summary>
public static class StairProto
{
    const float Layer = 0.25f;          // 64 stones per m³ → 4 per metre in every direction
    const float Size = 9f;              // slope patch, metres
    static readonly Vector3 Origin = new Vector3(2000f, 0f, 0f);
    const float Gap = 13f;

    static float H(float x, float z)
    {
        float h = Mathf.Max(0f, z - 0.6f) * Mathf.Tan(38f * Mathf.Deg2Rad) + 0.25f * Mathf.Sin(x * 0.9f) + 0.15f * Mathf.Sin(z * 1.7f + x);
        float d = Vector2.Distance(new Vector2(x, z), new Vector2(4.5f, 3.4f));   // a pit dug by the player
        if (d < 1.7f) h -= 1.1f * (1f - Mathf.SmoothStep(0.9f, 1.7f, d));
        return Mathf.Max(0f, h);
    }

    static uint Hash(int a, int b, int c)
    {
        unchecked
        {
            uint h = (uint)a * 73856093u ^ (uint)b * 19349663u ^ (uint)c * 83492791u;
            h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
            return h;
        }
    }

    static float U(uint h, int k) => ((Hash((int)h, k, 7) & 0xffff) / 65535f);

    sealed class Batch
    {
        public readonly List<CombineInstance>[] PerMat;
        public Batch(int mats) { PerMat = new List<CombineInstance>[mats]; for (int i = 0; i < mats; i++) PerMat[i] = new List<CombineInstance>(); }
    }

    static Mesh[] _meshes;
    static Mesh _cube;
    static readonly List<CombineInstance> Fill = new List<CombineInstance>();
    static Material[] _mats;
    static float[] _meshScale;

    static void Add(Batch b, Vector3 pos, Vector3 up, uint h)
    {
        int mi = (int)(h % (uint)_meshes.Length);
        int ma = (int)((h >> 8) % (uint)_mats.Length);
        float s = _meshScale[mi] * Mathf.Lerp(0.85f, 1.2f, U(h, 1));
        var rot = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(U(h, 2) * 20f - 10f, U(h, 3) * 360f, U(h, 4) * 20f - 10f);
        var m = Matrix4x4.TRS(pos, rot, new Vector3(s, s * Mathf.Lerp(0.75f, 1f, U(h, 5)), s));
        b.PerMat[ma].Add(new CombineInstance { mesh = _meshes[mi], transform = m });
    }

    /// <summary>Columns of `cell` metres, `per` × `per` stones per layer; top two layers + exposed sides.</summary>
    static void Columns(Batch b, Vector3 o, float cell, int variant)
    {
        int n = Mathf.RoundToInt(Size / cell);
        int per = Mathf.RoundToInt(cell / Layer);
        var top = new int[n, n];
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                top[i, j] = Mathf.FloorToInt(H((i + 0.5f) * cell, (j + 0.5f) * cell) / Layer);
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                if (top[i, j] > 1)
                {
                    float fh = (top[i, j] - 1.1f) * Layer;   // the top two layers are stones; walls inset so side stones cover them
                    Fill.Add(new CombineInstance { mesh = _cube, transform = Matrix4x4.TRS(o + new Vector3((i + 0.5f) * cell, fh * 0.5f, (j + 0.5f) * cell), Quaternion.identity, new Vector3(cell - 0.2f, fh, cell - 0.2f)) });
                }
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                int t = top[i, j];
                int low = t;   // lowest neighbour: the side face shows stones down to there
                if (i > 0) low = Mathf.Min(low, top[i - 1, j]); if (i < n - 1) low = Mathf.Min(low, top[i + 1, j]);
                if (j > 0) low = Mathf.Min(low, top[i, j - 1]); if (j < n - 1) low = Mathf.Min(low, top[i, j + 1]);
                int from = Mathf.Max(0, Mathf.Min(t - 1, low));
                for (int k = from; k <= t; k++)
                {
                    bool full = k >= t - 1;
                    float stag = (k & 1) * 0.5f * Layer;
                    for (int a = 0; a < per; a++)
                        for (int c = 0; c < per; c++)
                        {
                            bool edge = a == 0 || c == 0 || a == per - 1 || c == per - 1;
                            if (!full && !edge) continue;
                            uint h = Hash(i * 64 + a + variant * 100000, j * 64 + c, k);
                            float x = i * cell + (a + 0.5f) * Layer + stag + (U(h, 6) - 0.5f) * 0.06f;
                            float z = j * cell + (c + 0.5f) * Layer + stag * 0.5f + (U(h, 7) - 0.5f) * 0.06f;
                            if (x > (i + 1) * cell) x -= cell;
                            if (z > (j + 1) * cell) z -= cell;
                            Add(b, o + new Vector3(x, (k + 0.5f) * Layer, z), Vector3.up, h);
                        }
                }
            }
    }

    /// <summary>Stones on the smoothed surface: jittered 0.25 m grid, two layers along the normal.</summary>
    static void Smooth(Batch b, Vector3 o)
    {
        int n = Mathf.RoundToInt(Size / Layer);
        // continuous fill surface 0.15 m under the stones (what the terrain shader gives in the game)
        int g = n + 1;
        var v = new Vector3[g * g];
        var tri = new List<int>();
        for (int i = 0; i < g; i++)
            for (int j = 0; j < g; j++)
                v[i * g + j] = o + new Vector3(i * Layer, Mathf.Max(0f, H(i * Layer, j * Layer) - 0.15f), j * Layer);
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                int a = i * g + j;
                tri.AddRange(new[] { a, a + 1, a + g, a + 1, a + g + 1, a + g });
            }
        var hm = new Mesh { indexFormat = IndexFormat.UInt32, vertices = v, triangles = tri.ToArray() };
        hm.RecalculateNormals();
        Fill.Add(new CombineInstance { mesh = hm, transform = Matrix4x4.identity });
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                for (int k = 0; k < 2; k++)
                {
                    // as many stones as the surface area of the cell needs: steep walls get more (1 / cos slope)
                    float cx = (i + 0.5f) * Layer, cz = (j + 0.5f) * Layer;
                    var cn = new Vector3(H(cx - 0.12f, cz) - H(cx + 0.12f, cz), 0.24f, H(cx, cz - 0.12f) - H(cx, cz + 0.12f)).normalized;
                    int cnt = Mathf.Clamp(Mathf.RoundToInt(1f / Mathf.Max(0.25f, cn.y)), 1, 4);
                  for (int q = 0; q < cnt; q++)
                  {
                    uint h = Hash(i + 300000, j * 8 + q, k);
                    float jit = cnt > 1 ? 1f : 0.5f;
                    float x = (i + 0.5f + (U(h, 6) - 0.5f) * jit + k * 0.5f) * Layer;
                    float z = (j + 0.5f + (U(h, 7) - 0.5f) * jit + k * 0.5f) * Layer;
                    float y = H(x, z);
                    const float e = 0.15f;
                    var nrm = new Vector3(H(x - e, z) - H(x + e, z), 2f * e, H(x, z - e) - H(x, z + e)).normalized;
                    Add(b, o + new Vector3(x, y, z) - nrm * (0.06f + k * 0.17f), Vector3.Slerp(Vector3.up, nrm, 0.7f), h);
                  }
                }
    }

    public static string Build()
    {
        Clear();
        var g = Object.FindFirstObjectByType<GameRoot>();
        if (g == null || g.RockMeshes == null || g.RockMeshes.Length == 0) return "no GameRoot/RockMeshes";
        _meshes = g.RockMeshes;
        _mats = g.ScatterMats != null && g.ScatterMats.Length > 0 ? g.ScatterMats : new[] { g.PebbleMat };
        _meshScale = new float[_meshes.Length];
        for (int i = 0; i < _meshes.Length; i++) { var e = _meshes[i].bounds.size; _meshScale[i] = 0.31f / Mathf.Max(0.001f, Mathf.Max(e.x, Mathf.Max(e.y, e.z))); }

        var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        _cube = tmp.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(tmp);
        var dark = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.16f, 0.13f, 0.1f) };
        var root = new GameObject("PROTO_Treppen");
        string r = "";
        for (int v = 0; v < 3; v++)
        {
            var o = Origin + new Vector3(v * Gap, 0, 0);
            var b = new Batch(_mats.Length);
            Fill.Clear();
            if (v == 0) Columns(b, o, 1f, 0);
            else if (v == 1) Smooth(b, o);
            else Columns(b, o, 0.5f, 2);
            int count = 0;
            for (int m = 0; m < _mats.Length; m++)
            {
                var list = b.PerMat[m];
                count += list.Count;
                for (int start = 0; start < list.Count; start += 6000)
                {
                    var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
                    mesh.CombineMeshes(list.GetRange(start, Mathf.Min(6000, list.Count - start)).ToArray(), true, true);
                    var go = new GameObject($"V{v}_m{m}_{start}");
                    go.transform.SetParent(root.transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial = _mats[m];
                }
            }
            if (Fill.Count > 0)
            {
                var fm = new Mesh { indexFormat = IndexFormat.UInt32 };
                fm.CombineMeshes(Fill.ToArray(), true, true);
                var fgo = new GameObject($"V{v}_fill");
                fgo.transform.SetParent(root.transform, false);
                fgo.AddComponent<MeshFilter>().sharedMesh = fm;
                fgo.AddComponent<MeshRenderer>().sharedMaterial = dark;
            }
            // ground under the patch: dark fill so gaps read as shadowed joints
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "V" + v + "_floor";
            floor.transform.SetParent(root.transform, false);
            floor.transform.position = o + new Vector3(Size / 2, -0.05f, Size / 2 - 3f);
            floor.transform.localScale = new Vector3(Size + 4, 0.1f, Size + 8);
            floor.GetComponent<Renderer>().sharedMaterial = g.PebbleMat;
            r += $"{"ABC"[v]}: {count} stones  ";
        }
        return r;
    }

    /// <summary>Debug camera for variant v (0..2) or -1 = all three: eye height 1.7 m in front of the pit.</summary>
    public static string Cam(int v, float back, float up, float side)
    {
        var go = GameObject.Find("PROTO_Cam");
        if (go == null) { go = new GameObject("PROTO_Cam"); go.transform.SetParent(GameObject.Find("PROTO_Treppen")?.transform, true); }
        var c = go.GetComponent<Camera>();
        if (c == null) c = go.AddComponent<Camera>();
        c.enabled = false;
        c.fieldOfView = 60;
        c.nearClipPlane = 0.05f;
        Vector3 look = v < 0 ? Origin + new Vector3(Gap + Size / 2, 1.5f, 4f) : Origin + new Vector3(v * Gap + 4.5f, 1.2f, 3.6f);
        go.transform.position = look + new Vector3(side, up, -back);
        go.transform.LookAt(look);
        return "cam " + go.transform.position;
    }

    public static string Clear()
    {
        var r = GameObject.Find("PROTO_Treppen");
        if (r != null) Object.DestroyImmediate(r);
        return "cleared";
    }
}
