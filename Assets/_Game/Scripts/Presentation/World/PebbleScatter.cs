using System.Collections.Generic;
using KW.Core.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace KW.Presentation.World
{
    /// <summary>
    /// Real 3D pebbles scattered on the gravel surface around the player (GPU instancing, no GameObjects).
    /// Positions are a deterministic hash of the cell, so they don't flicker; they follow the surface when it changes.
    /// Density fades out with distance where the texture takes over.
    /// </summary>
    public sealed class PebbleScatter : MonoBehaviour
    {
        public Mesh[] Meshes;
        public Material[] Materials;      // colour variants
        public float Radius = 20f;
        public int PerCell = 9;
        PebbleField _field;
        Transform _viewer;
        Vector2Int _lastCell = new Vector2Int(int.MinValue, 0);
        float _rebuildTimer;
        bool _dirty = true;
        List<Matrix4x4>[] _batches;
        RenderParams[] _rp;

        public void Init(PebbleField field, Transform viewer)
        {
            _field = field;
            _viewer = viewer;
            int n = Meshes.Length * Materials.Length;
            _batches = new List<Matrix4x4>[n];
            _rp = new RenderParams[n];
            for (int i = 0; i < n; i++)
            {
                _batches[i] = new List<Matrix4x4>(1024);
                _rp[i] = new RenderParams(Materials[i % Materials.Length])
                {
                    shadowCastingMode = ShadowCastingMode.On,
                    receiveShadows = true,
                    worldBounds = new Bounds(Vector3.zero, Vector3.one * 2000),
                };
            }
            field.CellEmptied += _ => _dirty = true;
        }

        /// <summary>Call when the terrain near the player changed (digging, slides).</summary>
        public void MarkDirty() => _dirty = true;

        void LateUpdate()
        {
            if (_field == null) return;
            var p = _viewer.position;
            var cell = new Vector2Int(Mathf.RoundToInt(p.x / 2), Mathf.RoundToInt(p.z / 2));
            _rebuildTimer -= Time.deltaTime;
            if (cell != _lastCell || (_dirty && _rebuildTimer <= 0))
            {
                Rebuild(p);
                _lastCell = cell;
                _dirty = false;
                _rebuildTimer = 0.2f;
            }
            Draw();
        }

        /// <summary>Queues the instanced draws for this frame (also used by the evidence capture).</summary>
        public void Draw()
        {
            for (int i = 0; i < _batches.Length; i++)
                if (_batches[i].Count > 0)
                    Graphics.RenderMeshInstanced(_rp[i], Meshes[i / Materials.Length], 0, _batches[i]);
        }

        public void ForceRebuild() { if (_viewer != null) Rebuild(_viewer.position); }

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

        void Rebuild(Vector3 center)
        {
            foreach (var b in _batches) b.Clear();
            int r = Mathf.CeilToInt(Radius);
            int cx = Mathf.RoundToInt(center.x), cz = Mathf.RoundToInt(center.z);
            float per = _field.PerMeter;
            int nm = Meshes.Length, nc = Materials.Length;
            for (int z = cz - r; z <= cz + r; z++)
                for (int x = cx - r; x <= cx + r; x++)
                {
                    float dx = x - center.x, dz = z - center.z;
                    float d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d > Radius) continue;
                    int q = _field.CellAt(x, z);
                    if (q < 0) continue;
                    int count = _field.Count(q);
                    if (count <= 0) continue;
                    // thin gravel (yard piles edge) gets fewer stones; far cells fade out
                    float amount = Mathf.Clamp01(count / (per * 0.12f));
                    float fade = 1f - Mathf.Clamp01((d - Radius * 0.55f) / (Radius * 0.45f));
                    int n = Mathf.RoundToInt(PerCell * amount * fade);
                    for (int k = 0; k < n; k++)
                    {
                        uint h = Hash(x, z, k);
                        float px = x - 0.5f + U(h, 0), pz = z - 0.5f + U(h, 10);
                        float py = _field.SampleHeight(px, pz);
                        float s = Mathf.Lerp(0.45f, 1.05f, U(h, 20) * U(h, 20)) * Mathf.Lerp(0.6f, 1f, fade);
                        var rot = Quaternion.Euler(U(h, 3) * 30 - 15, U(h, 13) * 360, U(h, 7) * 30 - 15);
                        var m = Matrix4x4.TRS(new Vector3(px, py - 0.035f * s, pz), rot, Vector3.one * s);
                        int idx = (int)(h % (uint)nm) * nc + (int)((h >> 8) % (uint)nc);
                        if (_batches[idx].Count < 1023 * 8) _batches[idx].Add(m);
                    }
                }
        }

        public int InstanceCount
        {
            get { int c = 0; foreach (var b in _batches) c += b.Count; return c; }
        }
    }
}
