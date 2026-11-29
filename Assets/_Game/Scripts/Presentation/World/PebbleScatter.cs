using System.Collections.Generic;
using KW.Core.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace KW.Presentation.World
{
    /// <summary>
    /// The heap as completely loose, single stones (user: "no fixed structure, every stone on its own").
    /// Around the player the gravel surface is a pile of instanced pebbles in three layers: big ones sunk deep,
    /// a middle layer, and small ones resting on top. Every stone has its own shape (non-uniform scale) and lie
    /// (many tilted or on edge). Inside the bed radius the terrain shader turns the ground into the dark gaps
    /// between stones (_KW_BedCenter), so no textured surface shows through.
    /// Rings: close (full-detail mesh, shadows), middle (80-triangle mesh, shadows), outer (80 triangles, fewer,
    /// no shadows), distant (bigger, sparse stones up to FarRadius, so the whole visible heap reads as stones). Built in 4 m chunks; digging rebuilds only the touched chunks.
    /// Positions are a hash of the cell, so stones do not flicker when chunks are rebuilt.
    /// </summary>
    public sealed class PebbleScatter : MonoBehaviour
    {
        public Mesh[] Meshes;             // detailed pebbles (320 triangles)
        public Mesh[] MeshesLow;          // the same shapes, 80 triangles; null = use Meshes
        public Material[] Materials;      // colour variants
        /// <summary>Outer radius of the stone bed (metres).</summary>
        public float Radius = 20f;
        /// <summary>Density scale from the graphics setting (9 = full).</summary>
        public int PerCell = 9;
        /// <summary>Radius of the dense, fully covering pile (the shader shows gaps inside it).</summary>
        public float NearRadius = 9f;
        public float CloseRadius = 4.5f;
        public float NearDensity = 125f;  // stones per square metre in the dense pile (three layers)
        public float FarDensity = 24f;
        /// <summary>Distant ring: bigger, sparse stones without shadows, so the whole visible heap is single stones.</summary>
        public float FarRadius = 48f;
        public float DistantDensity = 7f;

        const int Chunk = 4;
        const int Rings = 4;              // 0 close, 1 middle, 2 outer, 3 distant
        static readonly int BedCenterId = Shader.PropertyToID("_KW_BedCenter"), BedStrengthId = Shader.PropertyToID("_KW_BedStrength");
        PebbleField _field;
        Transform _viewer;
        bool _allDirty = true;

        sealed class ChunkData
        {
            public int X, Z;          // chunk coordinates
            public int Ring;
            public readonly List<Matrix4x4>[] Lists;
            public ChunkData(int n) { Lists = new List<Matrix4x4>[n]; for (int i = 0; i < n; i++) Lists[i] = new List<Matrix4x4>(); }
        }

        readonly Dictionary<long, ChunkData> _chunks = new Dictionary<long, ChunkData>();
        readonly HashSet<long> _dirtyChunks = new HashSet<long>();
        readonly List<long> _tmpKeys = new List<long>();
        int _nm, _nc;
        List<Matrix4x4>[][] _draw;        // [ring][mesh * materials]
        RenderParams[][] _rp;
        bool _drawDirty = true;

        public void Init(PebbleField field, Transform viewer)
        {
            _field = field;
            _viewer = viewer;
            _nm = Meshes.Length;
            _nc = Materials.Length;
            int n = _nm * _nc;
            _draw = new List<Matrix4x4>[Rings][];
            _rp = new RenderParams[Rings][];
            for (int r = 0; r < Rings; r++)
            {
                _draw[r] = new List<Matrix4x4>[n];
                _rp[r] = new RenderParams[n];
                for (int i = 0; i < n; i++)
                {
                    _draw[r][i] = new List<Matrix4x4>(4096);
                    _rp[r][i] = new RenderParams(Materials[i % _nc])
                    {
                        shadowCastingMode = r < 2 ? ShadowCastingMode.On : ShadowCastingMode.Off,
                        receiveShadows = r < 3,
                        worldBounds = new Bounds(Vector3.zero, Vector3.one * 2000),
                    };
                }
            }
        }

        /// <summary>Everything changed (graphics setting, new save): rebuild all chunks.</summary>
        public void MarkDirty() => _allDirty = true;

        /// <summary>These field cells changed height (digging, slides): their chunks are rebuilt.</summary>
        public void CellsChanged(List<int> cells)
        {
            if (_field == null) return;
            foreach (var q in cells)
            {
                float x = _field.CellX(q), z = _field.CellZ(q);
                int cx = Mathf.FloorToInt(x / Chunk), cz = Mathf.FloorToInt(z / Chunk);
                _dirtyChunks.Add(Key(cx, cz));
                // stones near the chunk edge sample the neighbour's height
                float fx = x - cx * Chunk, fz = z - cz * Chunk;
                if (fx < 1.1f) _dirtyChunks.Add(Key(cx - 1, cz));
                if (fx > Chunk - 1.1f) _dirtyChunks.Add(Key(cx + 1, cz));
                if (fz < 1.1f) _dirtyChunks.Add(Key(cx, cz - 1));
                if (fz > Chunk - 1.1f) _dirtyChunks.Add(Key(cx, cz + 1));
            }
        }

        static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;

        void LateUpdate()
        {
            if (_field == null) return;
            var p = _viewer.position;
            Shader.SetGlobalVector(BedCenterId, new Vector4(p.x, p.y, p.z, NearRadius));
            Shader.SetGlobalFloat(BedStrengthId, 1f);
            UpdateChunks(p, 8);
            Draw();
        }

        void OnDisable() => Shader.SetGlobalFloat(BedStrengthId, 0f);

        int RingAt(float d) => d < CloseRadius ? 0 : d < NearRadius ? 1 : d < Radius ? 2 : 3;
        float Outer => Mathf.Max(Radius, FarRadius);

        /// <summary>Adds/removes chunks around the viewer and rebuilds dirty ones (at most `budget` per call).</summary>
        void UpdateChunks(Vector3 p, int budget)
        {
            int r = Mathf.CeilToInt(Outer / Chunk) + 1;
            int pcx = Mathf.FloorToInt(p.x / Chunk), pcz = Mathf.FloorToInt(p.z / Chunk);
            if (_allDirty)
            {
                foreach (var c in _chunks.Values) _dirtyChunks.Add(Key(c.X, c.Z));
                _allDirty = false;
            }
            // drop chunks that left the radius
            _tmpKeys.Clear();
            foreach (var kv in _chunks)
                if (ChunkDist(kv.Value.X, kv.Value.Z, p) > Outer + Chunk) _tmpKeys.Add(kv.Key);
            foreach (var k in _tmpKeys) { _chunks.Remove(k); _dirtyChunks.Remove(k); _drawDirty = true; }
            // add / refresh chunks inside the radius, nearest ring first
            for (int ring = 0; ring <= r && budget > 0; ring++)
                for (int dz = -ring; dz <= ring && budget > 0; dz++)
                    for (int dx = -ring; dx <= ring && budget > 0; dx++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) != ring) continue;
                        int cx = pcx + dx, cz = pcz + dz;
                        float d = ChunkDist(cx, cz, p);
                        if (d > Outer) continue;
                        long key = Key(cx, cz);
                        int lod = RingAt(d);
                        if (!_chunks.TryGetValue(key, out var c))
                        {
                            c = new ChunkData(_nm * _nc) { X = cx, Z = cz };
                            _chunks[key] = c;
                        }
                        else if (c.Ring == lod && !_dirtyChunks.Contains(key)) continue;
                        Build(c, lod);
                        budget--;
                        _dirtyChunks.Remove(key);
                        _drawDirty = true;
                    }
        }

        float ChunkDist(int cx, int cz, Vector3 p)
        {
            // distance from the viewer to the nearest point of the chunk
            float x0 = cx * Chunk, z0 = cz * Chunk;
            float dx = Mathf.Max(0, Mathf.Max(x0 - p.x, p.x - (x0 + Chunk)));
            float dz = Mathf.Max(0, Mathf.Max(z0 - p.z, p.z - (z0 + Chunk)));
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        static uint Hash(int x, int z, int k)
        {
            unchecked
            {
                uint h = (uint)(x * 73856093) ^ (uint)(z * 19349663) ^ (uint)(k * 83492791);
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return h;
            }
        }

        static float U(uint h, int shift) => ((h >> shift) & 1023) / 1023f;

        void Build(ChunkData c, int ring)
        {
            c.Ring = ring;
            foreach (var l in c.Lists) l.Clear();
            float per = _field.PerMeter;
            float quality = Mathf.Clamp01(PerCell / 9f);
            float density = (ring < 2 ? NearDensity : ring == 2 ? FarDensity : DistantDensity) * Mathf.Lerp(0.35f, 1f, quality);
            for (int z = c.Z * Chunk; z < (c.Z + 1) * Chunk; z++)
                for (int x = c.X * Chunk; x < (c.X + 1) * Chunk; x++)
                {
                    int q = _field.CellAt(x, z);   // cell centres sit on whole metres
                    if (q < 0) continue;
                    int count = _field.Count(q);
                    if (count <= 0) continue;
                    // thin gravel (spill at the edge of the heaps) gets fewer stones
                    float amount = Mathf.Clamp01(count / (per * 0.15f));
                    int n = Mathf.RoundToInt(density * amount);
                    for (int k = 0; k < n; k++)
                    {
                        uint h = Hash(x, z, k);
                        uint h2 = Hash(z, x, k + 7919);
                        uint h3 = Hash(x + 31, z - 17, k * 3 + 1);
                        float px = x - 0.5f + U(h, 0), pz = z - 0.5f + U(h, 10);
                        float py = _field.SampleHeight(px, pz);
                        // layer: 0 deep big stones, 1 the bulk, 2 small stones resting on top
                        float lv = U(h3, 0);
                        int layer = lv < 0.22f ? 0 : lv < 0.75f ? 1 : 2;
                        float t = U(h, 20);
                        float s = layer == 0 ? Mathf.Lerp(0.75f, 1.35f, t) : layer == 1 ? Mathf.Lerp(0.4f, 0.95f, t * t) : Mathf.Lerp(0.25f, 0.55f, t);
                        if (ring == 2) s *= 1.2f;
                        if (ring == 3) { s *= 1.9f; if (layer == 0) layer = 1; }
                        // every stone its own shape: long, round, flat, chunky
                        var scale = new Vector3(s * Mathf.Lerp(0.75f, 1.35f, U(h3, 10)), s * Mathf.Lerp(0.7f, 1.5f, U(h3, 20)), s * Mathf.Lerp(0.75f, 1.3f, U(h3, 15)));
                        // how deep it sits (pebble meshes are ~0.12 m high at scale 1, pivot at the bottom)
                        float hgt = 0.12f * scale.y;
                        float sink = layer == 0 ? Mathf.Lerp(0.45f, 0.8f, U(h2, 0)) : layer == 1 ? Mathf.Lerp(0.2f, 0.55f, U(h2, 0)) : Mathf.Lerp(-0.25f, 0.1f, U(h2, 0));
                        // lie: mostly tilted with the slope, a third tipped on edge
                        float gx = _field.SampleHeight(px + 0.3f, pz) - _field.SampleHeight(px - 0.3f, pz);
                        float gz = _field.SampleHeight(px, pz + 0.3f) - _field.SampleHeight(px, pz - 0.3f);
                        var normal = new Vector3(-gx / 0.6f, 1f, -gz / 0.6f).normalized;
                        float tiltMax = U(h3, 5) < 0.33f ? 75f : 28f;
                        var rot = Quaternion.FromToRotation(Vector3.up, normal)
                                  * Quaternion.Euler((U(h2, 10) * 2 - 1) * tiltMax, U(h, 13) * 360, (U(h2, 20) * 2 - 1) * tiltMax);
                        var m = Matrix4x4.TRS(new Vector3(px, py - sink * hgt, pz), rot, scale);
                        int idx = (int)(h % (uint)_nm) * _nc + (int)((h2 >> 3) % (uint)_nc);
                        c.Lists[idx].Add(m);
                    }
                }
        }

        void Collect()
        {
            foreach (var ring in _draw) foreach (var l in ring) l.Clear();
            foreach (var c in _chunks.Values)
            {
                var into = _draw[c.Ring];
                for (int i = 0; i < c.Lists.Length; i++) if (c.Lists[i].Count > 0) into[i].AddRange(c.Lists[i]);
            }
            _drawDirty = false;
        }

        /// <summary>Queues the instanced draws for this frame (also used by the evidence capture).</summary>
        public void Draw()
        {
            if (_draw == null) return;
            if (_drawDirty) Collect();
            var low = MeshesLow != null && MeshesLow.Length == _nm ? MeshesLow : Meshes;
            for (int r = 0; r < Rings; r++)
                for (int i = 0; i < _draw[r].Length; i++)
                    if (_draw[r][i].Count > 0)
                        Graphics.RenderMeshInstanced(_rp[r][i], (r == 0 ? Meshes : low)[i / _nc], 0, _draw[r][i]);
        }

        public void ForceRebuild()
        {
            if (_viewer == null) return;
            _allDirty = true;
            UpdateChunks(_viewer.position, 100000);
            Collect();
        }

        public int InstanceCount
        {
            get
            {
                if (_drawDirty && _draw != null) Collect();
                int c = 0;
                if (_draw != null) foreach (var ring in _draw) foreach (var b in ring) c += b.Count;
                return c;
            }
        }
    }
}
