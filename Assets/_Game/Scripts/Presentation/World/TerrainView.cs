using System.Collections.Generic;
using KW.Core.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace KW.Presentation.World
{
    /// <summary>
    /// Renders the pebble field as 32 x 32 cell chunks (one mesh + one MeshCollider each).
    /// Only chunks whose cells changed are rebuilt; colliders are refreshed at most every 0.25 s per chunk.
    /// Vertex colour R = gravel amount, G = freshly dug.
    /// </summary>
    public sealed class TerrainView : MonoBehaviour
    {
        public const int ChunkCells = 32;
        PebbleField _field;
        Material _material;
        Chunk[,] _chunks;
        int _chunksPerSide;
        readonly List<int> _dirty = new List<int>();
        readonly HashSet<Chunk> _toRebuild = new HashSet<Chunk>();
        float[] _dug;     // 0..1 fresh-dig marker per cell, fades out

        sealed class Chunk
        {
            public int Cx, Cz;
            public Mesh Mesh;
            public MeshCollider Collider;
            public Vector3[] Verts;
            public Vector3[] Normals;
            public Color32[] Colors;
            public float ColliderDueAt = -1;
        }

        public void Init(PebbleField field, Material material)
        {
            _field = field;
            _material = material;
            _dug = new float[field.CellCount];
            _chunksPerSide = Mathf.CeilToInt((field.N - 1) / (float)ChunkCells);
            _chunks = new Chunk[_chunksPerSide, _chunksPerSide];
            for (int cz = 0; cz < _chunksPerSide; cz++)
                for (int cx = 0; cx < _chunksPerSide; cx++)
                {
                    var c = CreateChunk(cx, cz);
                    _chunks[cx, cz] = c;
                    Rebuild(c, true);
                }
            field.ClearDirty();
        }

        public void MarkDug(int q) { if (q >= 0) _dug[q] = 1f; }

        Chunk CreateChunk(int cx, int cz)
        {
            var go = new GameObject($"Chunk_{cx}_{cz}");
            go.transform.SetParent(transform, false);
            go.layer = gameObject.layer;
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _material;
            mr.shadowCastingMode = ShadowCastingMode.On;
            int vx = Mathf.Min(ChunkCells, _field.N - 1 - cx * ChunkCells) + 1;
            int vz = Mathf.Min(ChunkCells, _field.N - 1 - cz * ChunkCells) + 1;
            var c = new Chunk
            {
                Cx = cx, Cz = cz,
                Mesh = new Mesh { name = go.name },
                Verts = new Vector3[vx * vz],
                Normals = new Vector3[vx * vz],
                Colors = new Color32[vx * vz],
            };
            c.Mesh.MarkDynamic();
            var tris = new int[(vx - 1) * (vz - 1) * 6];
            int t = 0;
            for (int z = 0; z < vz - 1; z++)
                for (int x = 0; x < vx - 1; x++)
                {
                    int a = z * vx + x, b = a + 1, d = a + vx, e = d + 1;
                    // alternate the diagonal so slopes don't show a uniform grain
                    if (((x + z) & 1) == 0) { tris[t++] = a; tris[t++] = d; tris[t++] = e; tris[t++] = a; tris[t++] = e; tris[t++] = b; }
                    else { tris[t++] = a; tris[t++] = d; tris[t++] = b; tris[t++] = b; tris[t++] = d; tris[t++] = e; }
                }
            FillVerts(c, vx, vz);
            c.Mesh.vertices = c.Verts;
            c.Mesh.triangles = tris;
            mf.sharedMesh = c.Mesh;
            c.Collider = go.AddComponent<MeshCollider>();
            return c;
        }

        void FillVerts(Chunk c, int vx, int vz)
        {
            int i0 = c.Cx * ChunkCells, j0 = c.Cz * ChunkCells;
            float per = _field.PerMeter;
            for (int z = 0; z < vz; z++)
                for (int x = 0; x < vx; x++)
                {
                    int i = i0 + x, j = j0 + z, q = _field.Index(i, j), k = z * vx + x;
                    c.Verts[k] = new Vector3(i - _field.Half, _field.CellHeight(q), j - _field.Half);
                    // gravel amount: ~6 cm of pebbles already reads as "gravel"
                    float amount = Mathf.Clamp01(_field.Count(q) / (per * 0.12f));
                    c.Colors[k] = new Color32((byte)(amount * 255), (byte)(_dug[q] * 255), 0, 255);
                    // normal from central differences on the field (seamless across chunks)
                    float hl = _field.CellHeight(_field.Index(Mathf.Max(i - 1, 0), j));
                    float hr = _field.CellHeight(_field.Index(Mathf.Min(i + 1, _field.N - 1), j));
                    float hd = _field.CellHeight(_field.Index(i, Mathf.Max(j - 1, 0)));
                    float hu = _field.CellHeight(_field.Index(i, Mathf.Min(j + 1, _field.N - 1)));
                    c.Normals[k] = new Vector3(hl - hr, 2f, hd - hu).normalized;
                }
        }

        void Rebuild(Chunk c, bool colliderNow)
        {
            int vx = Mathf.Min(ChunkCells, _field.N - 1 - c.Cx * ChunkCells) + 1;
            int vz = Mathf.Min(ChunkCells, _field.N - 1 - c.Cz * ChunkCells) + 1;
            FillVerts(c, vx, vz);
            c.Mesh.vertices = c.Verts;
            c.Mesh.normals = c.Normals;
            c.Mesh.colors32 = c.Colors;
            c.Mesh.RecalculateBounds();
            if (colliderNow) { c.Collider.sharedMesh = null; c.Collider.sharedMesh = c.Mesh; c.ColliderDueAt = -1; }
            else if (c.ColliderDueAt < 0) c.ColliderDueAt = Time.time + 0.25f;
        }

        /// <summary>Field cells whose height changed this frame (the stone bed rebuilds their chunks).</summary>
        public event System.Action<List<int>> CellsChanged;

        void LateUpdate()
        {
            if (_field == null) return;
            _dirty.Clear();
            _field.DrainDirty(_dirty);
            if (_dirty.Count > 0) CellsChanged?.Invoke(_dirty);
            foreach (var q in _dirty)
            {
                int i = q % _field.N, j = q / _field.N;
                // a cell is a vertex shared by up to 4 chunks; neighbours' normals change too
                AddChunksFor(i - 1, j - 1); AddChunksFor(i + 1, j + 1);
                AddChunksFor(i - 1, j + 1); AddChunksFor(i + 1, j - 1);
            }
            foreach (var c in _toRebuild) Rebuild(c, false);
            _toRebuild.Clear();
            // fade the fresh-dig marker (cheap: only chunks with markers are touched when they get dirty anyway)
            FadeDug();
            foreach (var c in _chunks)
                if (c.ColliderDueAt >= 0 && Time.time >= c.ColliderDueAt)
                {
                    c.Collider.sharedMesh = null;
                    c.Collider.sharedMesh = c.Mesh;
                    c.ColliderDueAt = -1;
                }
        }

        readonly List<int> _dugCells = new List<int>();
        float _fadeTimer;

        void FadeDug()
        {
            _fadeTimer += Time.deltaTime;
            if (_fadeTimer < 0.5f) return;
            float dt = _fadeTimer;
            _fadeTimer = 0;
            _dugCells.Clear();
            for (int q = 0; q < _dug.Length; q++)
                if (_dug[q] > 0)
                {
                    _dug[q] = Mathf.Max(0, _dug[q] - dt / 40f);
                    _dugCells.Add(q);
                }
            foreach (var q in _dugCells) AddChunksFor(q % _field.N, q / _field.N);
        }

        void AddChunksFor(int i, int j)
        {
            int last = _field.N - 1;
            i = Mathf.Clamp(i, 0, last);
            j = Mathf.Clamp(j, 0, last);
            int cx = Mathf.Min(i / ChunkCells, _chunksPerSide - 1), cz = Mathf.Min(j / ChunkCells, _chunksPerSide - 1);
            _toRebuild.Add(_chunks[cx, cz]);
            // vertices on a chunk border belong to the neighbour as well
            if (i % ChunkCells == 0 && cx > 0 && i / ChunkCells == cx) _toRebuild.Add(_chunks[cx - 1, cz]);
            if (j % ChunkCells == 0 && cz > 0 && j / ChunkCells == cz) _toRebuild.Add(_chunks[cx, cz - 1]);
            if (i % ChunkCells == 0 && j % ChunkCells == 0 && cx > 0 && cz > 0) _toRebuild.Add(_chunks[cx - 1, cz - 1]);
        }

        /// <summary>Ray against the height field (exact, no collider needed). Returns false if nothing within maxDist.</summary>
        public bool Raycast(Ray ray, float maxDist, out Vector3 hit)
        {
            const float step = 0.05f;
            Vector3 p = ray.origin;
            float prevD = p.y - _field.SampleHeight(p.x, p.z);
            for (float t = step; t <= maxDist; t += step)
            {
                p = ray.origin + ray.direction * t;
                float d = p.y - _field.SampleHeight(p.x, p.z);
                if (d <= 0)
                {
                    float f = prevD / (prevD - d);
                    hit = ray.origin + ray.direction * (t - step + step * f);
                    return true;
                }
                prevD = d;
            }
            hit = default;
            return false;
        }
    }
}
