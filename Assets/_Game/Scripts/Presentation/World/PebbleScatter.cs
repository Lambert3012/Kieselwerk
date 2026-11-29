using System.Collections.Generic;
using KW.Core.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace KW.Presentation.World
{
    /// <summary>
    /// The gravel surface as single stones (user: "the mountain is made of loose single stones"): a dense bed of
    /// instanced pebbles around the player, sunk to different depths so they lie on top of each other.
    /// Near ring: full-detail stones with shadows; outer ring: the same shapes with fewer triangles and no shadows;
    /// beyond that the gravel texture takes over. Built in 4 m chunks; digging only rebuilds the touched chunks.
    /// Positions are a hash of the cell, so stones do not flicker when chunks are rebuilt.
    /// </summary>
    public sealed class PebbleScatter : MonoBehaviour
    {
        public Mesh[] Meshes;             // detailed pebbles (320 triangles)
        public Mesh[] MeshesLow;          // the same shapes, 80 triangles (outer ring); null = use Meshes
        public Material[] Materials;      // colour variants
        /// <summary>Outer radius of the stone bed (metres).</summary>
        public float Radius = 20f;
        /// <summary>Density scale from the graphics setting (9 = full).</summary>
        public int PerCell = 9;
        public float NearRadius = 8f;
        public float NearDensity = 70f;   // stones per square metre close up (covers the ground)
        public float FarDensity = 16f;

        const int Chunk = 4;
        PebbleField _field;
        Transform _viewer;
        bool _allDirty = true;

        sealed class ChunkData
        {
            public int X, Z;          // chunk coordinates
            public bool Near;
            public readonly List<Matrix4x4>[] Lists;
            public ChunkData(int n) { Lists = new List<Matrix4x4>[n]; for (int i = 0; i < n; i++) Lists[i] = new List<Matrix4x4>(); }
        }

        readonly Dictionary<long, ChunkData> _chunks = new Dictionary<long, ChunkData>();
        readonly HashSet<long> _dirtyChunks = new HashSet<long>();
        readonly List<long> _tmpKeys = new List<long>();
        int _nm, _nc;
        List<Matrix4x4>[] _drawNear, _drawFar;
        RenderParams[] _rpNear, _rpFar;
        bool _drawDirty = true;

        public void Init(PebbleField field, Transform viewer)
        {
            _field = field;
            _viewer = viewer;
            _nm = Meshes.Length;
            _nc = Materials.Length;
            int n = _nm * _nc;
            _drawNear = new List<Matrix4x4>[n];
            _drawFar = new List<Matrix4x4>[n];
            _rpNear = new RenderParams[n];
            _rpFar = new RenderParams[n];
            for (int i = 0; i < n; i++)
            {
                _drawNear[i] = new List<Matrix4x4>(4096);
                _drawFar[i] = new List<Matrix4x4>(4096);
                var m = Materials[i % _nc];
                _rpNear[i] = new RenderParams(m) { shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, worldBounds = new Bounds(Vector3.zero, Vector3.one * 2000) };
                _rpFar[i] = new RenderParams(m) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, worldBounds = new Bounds(Vector3.zero, Vector3.one * 2000) };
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
            UpdateChunks(_viewer.position, 10);
            Draw();
        }

        /// <summary>Adds/removes chunks around the viewer and rebuilds dirty ones (at most `budget` per call).</summary>
        void UpdateChunks(Vector3 p, int budget)
        {
            int r = Mathf.CeilToInt(Radius / Chunk) + 1;
            int pcx = Mathf.FloorToInt(p.x / Chunk), pcz = Mathf.FloorToInt(p.z / Chunk);
            if (_allDirty)
            {
                foreach (var c in _chunks.Values) _dirtyChunks.Add(Key(c.X, c.Z));
                _allDirty = false;
            }
            // drop chunks that left the radius
            _tmpKeys.Clear();
            foreach (var kv in _chunks)
                if (ChunkDist(kv.Value.X, kv.Value.Z, p) > Radius + Chunk) _tmpKeys.Add(kv.Key);
            foreach (var k in _tmpKeys) { _chunks.Remove(k); _dirtyChunks.Remove(k); _drawDirty = true; }
            // add / refresh chunks inside the radius, nearest ring first
            for (int ring = 0; ring <= r && budget > 0; ring++)
                for (int dz = -ring; dz <= ring && budget > 0; dz++)
                    for (int dx = -ring; dx <= ring && budget > 0; dx++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) != ring) continue;
                        int cx = pcx + dx, cz = pcz + dz;
                        float d = ChunkDist(cx, cz, p);
                        if (d > Radius) continue;
                        long key = Key(cx, cz);
                        bool near = d < NearRadius;
                        if (!_chunks.TryGetValue(key, out var c))
                        {
                            c = new ChunkData(_nm * _nc) { X = cx, Z = cz };
                            _chunks[key] = c;
                        }
                        else if (c.Near == near && !_dirtyChunks.Contains(key)) continue;
                        Build(c, near);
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

        void Build(ChunkData c, bool near)
        {
            c.Near = near;
            foreach (var l in c.Lists) l.Clear();
            float per = _field.PerMeter;
            float quality = Mathf.Clamp01(PerCell / 9f);
            float density = (near ? NearDensity : FarDensity) * Mathf.Lerp(0.35f, 1f, quality);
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
                        float px = x - 0.5f + U(h, 0), pz = z - 0.5f + U(h, 10);
                        float py = _field.SampleHeight(px, pz);
                        // mostly small stones, a few big ones; the pebble meshes are ~0.25 m across
                        float t = U(h, 20);
                        float s = Mathf.Lerp(0.32f, 1.0f, t * t * t) * (near ? 1f : 1.15f);
                        // sunk to different depths: the bed looks stacked, not glued on top
                        float sink = Mathf.Lerp(0.15f, 0.6f, U(h2, 0)) * 0.12f * s;
                        // tilt with the slope plus a random lie
                        float gx = _field.SampleHeight(px + 0.3f, pz) - _field.SampleHeight(px - 0.3f, pz);
                        float gz = _field.SampleHeight(px, pz + 0.3f) - _field.SampleHeight(px, pz - 0.3f);
                        var normal = new Vector3(-gx / 0.6f, 1f, -gz / 0.6f).normalized;
                        var rot = Quaternion.FromToRotation(Vector3.up, normal)
                                  * Quaternion.Euler(U(h2, 10) * 50 - 25, U(h, 13) * 360, U(h2, 20) * 50 - 25);
                        var m = Matrix4x4.TRS(new Vector3(px, py - sink, pz), rot, Vector3.one * s);
                        int idx = (int)(h % (uint)_nm) * _nc + (int)((h2 >> 3) % (uint)_nc);
                        c.Lists[idx].Add(m);
                    }
                }
        }

        void Collect()
        {
            foreach (var l in _drawNear) l.Clear();
            foreach (var l in _drawFar) l.Clear();
            foreach (var c in _chunks.Values)
            {
                var into = c.Near ? _drawNear : _drawFar;
                for (int i = 0; i < c.Lists.Length; i++) if (c.Lists[i].Count > 0) into[i].AddRange(c.Lists[i]);
            }
            _drawDirty = false;
        }

        /// <summary>Queues the instanced draws for this frame (also used by the evidence capture).</summary>
        public void Draw()
        {
            if (_drawNear == null) return;
            if (_drawDirty) Collect();
            var low = MeshesLow != null && MeshesLow.Length == _nm ? MeshesLow : Meshes;
            for (int i = 0; i < _drawNear.Length; i++)
            {
                if (_drawNear[i].Count > 0) Graphics.RenderMeshInstanced(_rpNear[i], Meshes[i / _nc], 0, _drawNear[i]);
                if (_drawFar[i].Count > 0) Graphics.RenderMeshInstanced(_rpFar[i], low[i / _nc], 0, _drawFar[i]);
            }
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
                if (_drawDirty && _drawNear != null) Collect();
                int c = 0;
                if (_drawNear != null) { foreach (var b in _drawNear) c += b.Count; foreach (var b in _drawFar) c += b.Count; }
                return c;
            }
        }
    }
}
