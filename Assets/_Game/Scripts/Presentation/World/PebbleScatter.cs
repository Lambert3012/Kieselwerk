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
        /// <summary>Rare sorts in the loose bed (index = economy.json "sorts": quartz, agate, fossil): their own
        /// hand-made pebble (PebblesHero.fbx) and baked material, so you can spot them and aim at them.</summary>
        public Mesh[] SortMeshes, SortMeshesLow;
        public Material[] SortMats;
        /// <summary>Ordinary gravel in the loose bed as the hand-made pebbles (user 02.12.: "better designed, single
        /// stones"): granite, limestone, red sandstone, basalt, gneiss, flint, slate - full mesh close by, ~200
        /// triangles a few metres away (PebblesHeroLow.fbx), mixed by <see cref="HeroWeights"/>. Null = old pebbles.</summary>
        public Mesh[] HeroMeshes, HeroMeshesLow;
        public Material[] HeroMats;
        public float[] HeroWeights = { 30, 20, 15, 10, 10, 8, 7 };
        int _ns, _nh;                     // usable rare sorts / hero pebbles (mesh + material)
        float _heroTotal;
        // lists: 0..Plain-1 old pebbles (mesh × colour), then one per rare sort, then one per hero pebble
        int Plain => _nm * _nc;
        int HeroBase => Plain + _ns;
        int ListCount => Plain + _ns + _nh;
        static Mesh LowOr(Mesh[] low, Mesh[] full, int i, bool useLow) =>
            useLow && low != null && i < low.Length && low[i] != null ? low[i] : full[i];
        Mesh MeshOf(int list, bool low = false) =>
            list >= HeroBase ? LowOr(HeroMeshesLow, HeroMeshes, list - HeroBase, low)
            : list >= Plain ? LowOr(SortMeshesLow, SortMeshes, list - Plain, low)
            : (low && MeshesLow != null && MeshesLow.Length == _nm ? MeshesLow : Meshes)[list / _nc];
        Material MatOf(int list) => list >= HeroBase ? HeroMats[list - HeroBase] : list >= Plain ? SortMats[list - Plain] : Materials[list % _nc];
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

        /// <summary>
        /// Loose single stones in the close bed (rings 0 and 1, user 02.12.: "stones are loose, I pick them up one by
        /// one"). Every stone there is one slot of <see cref="StoneSlots"/>: picking it takes exactly that stone, the
        /// others keep their place, and the ground (KW/Gravel, _KW_BedSink) sits one layer lower so you see the stones
        /// or the gap below. Off (or no slots) = the older look where the surface sinks with every stone.
        /// </summary>
        public static bool LooseBed = true;
        public StoneSlots Slots { get; private set; }
        /// <summary>Visible layers per cell in the loose bed: the top layer and two below it, which show through its gaps
        /// (one layer is only 13 stones per m², so a single layer looks like stones on a black floor).</summary>
        const int SlotLayers = 3;
        /// <summary>Lower layers sit this many layer heights apart (visually packed closer than the bookkeeping says).</summary>
        const float LayerPack = 0.45f;
        /// <summary>How far the ground is drawn below the surface in the loose bed (in layers, KW/Gravel _KW_BedSink).</summary>
        const float GroundSink = 1.5f;
        /// <summary>Ring 2: cells with at most this many layers (yard spill) are drawn like the loose bed.</summary>
        const int ThinLayers = 3;
        float _layerT = 0.2f;            // metres per stone layer
        readonly List<int> _slotBuf = new List<int>();
        bool LooseOn => Slots != null && LooseBed;
        bool SlotRing(int ring) => LooseOn && ring < 2;

        const int Chunk = 4;
        const int Rings = 4;              // 0 close, 1 middle, 2 outer, 3 distant
        static readonly int BedCenterId = Shader.PropertyToID("_KW_BedCenter"), BedStrengthId = Shader.PropertyToID("_KW_BedStrength");
        static readonly int BedSinkId = Shader.PropertyToID("_KW_BedSink");
        PebbleField _field;
        Transform _viewer;
        bool _allDirty = true;

        sealed class ChunkData
        {
            public int X, Z;          // chunk coordinates
            public int Ring;
            public float AnimT = -1f;  // 0..1 while stones settle after a rebuild (plan 16 step 0.2: no visible jump)
            public readonly List<(int list, int i, Vector3 from, Vector3 to)> Anim = new List<(int, int, Vector3, Vector3)>();
            public readonly List<Matrix4x4>[] Lists;
            public readonly List<long>[] Keys;        // which stone (cell x, z, index) each matrix is
            public ChunkData(int n)
            {
                Lists = new List<Matrix4x4>[n]; Keys = new List<long>[n];
                for (int i = 0; i < n; i++) { Lists[i] = new List<Matrix4x4>(); Keys[i] = new List<long>(); }
            }
        }

        readonly Dictionary<long, ChunkData> _chunks = new Dictionary<long, ChunkData>();
        /// <summary>Stones picked out of the bed (key -> cell count when taken). They stay gone until the cell has
        /// sunk by a few stones; then the stones below have taken their place.</summary>
        readonly Dictionary<long, int> _taken = new Dictionary<long, int>();
        const int RefillAfter = 6;

        /// <summary>One stone lifted out of the bed: exactly where and how it lay, which shape and colour.</summary>
        public struct Taken
        {
            public Matrix4x4 M;
            public Mesh Mesh;
            public Material Mat;
            public Vector3 Seed;     // the tint KW/Stone gave it in the bed (so it does not change colour when lifted)
        }

        static long StoneKey(int x, int z, int k) => ((long)(x + 4096) << 40) | ((long)(z + 4096) << 20) | (uint)k;

        /// <summary>
        /// Lifts the `max` stones nearest to `p` (within `radius`) out of the close stone bed. Each is removed from
        /// the bed for good and returned with its exact pose, so it can fly off (or roll away) as the same stone.
        /// </summary>
        public int TakeNear(Vector3 p, float radius, int max, List<Taken> into)
        {
            into.Clear();
            if (_field == null || max <= 0) return 0;
            var best = new List<(float d, ChunkData c, int list, int i)>();
            int cx0 = Mathf.FloorToInt((p.x - radius) / Chunk), cx1 = Mathf.FloorToInt((p.x + radius) / Chunk);
            int cz0 = Mathf.FloorToInt((p.z - radius) / Chunk), cz1 = Mathf.FloorToInt((p.z + radius) / Chunk);
            for (int cz = cz0; cz <= cz1; cz++)
                for (int cx = cx0; cx <= cx1; cx++)
                {
                    // the loose bed is off limits here: its stones only leave through FindNear + the core (StoneSlots)
                    if (!_chunks.TryGetValue(Key(cx, cz), out var c) || c.Ring > 1 || SlotRing(c.Ring)) continue;
                    for (int l = 0; l < c.Lists.Length; l++)
                    {
                        var list = c.Lists[l];
                        for (int i = 0; i < list.Count; i++)
                        {
                            var m = list[i];
                            var pos = new Vector3(m.m03, m.m13, m.m23);
                            // the top of the stone counts, buried ones are hard to grab
                            float d = Vector3.Distance(pos + Vector3.up * 0.03f, p);
                            if (d <= radius) best.Add((d, c, l, i));
                        }
                    }
                }
            best.Sort((a, b) => a.d.CompareTo(b.d));
            var removed = new List<(ChunkData c, int list, int i)>();
            foreach (var b in best)
            {
                if (into.Count >= max) break;
                var m = b.c.Lists[b.list][b.i];
                long key = b.c.Keys[b.list][b.i];
                var origin = new Vector3(m.m03, m.m13, m.m23);
                into.Add(new Taken { M = m, Mesh = MeshOf(b.list), Mat = MatOf(b.list), Seed = StoneSeedOf(origin) });
                int q = _field.CellAt(Mathf.RoundToInt((float)(key >> 40) - 4096), Mathf.RoundToInt((float)((key >> 20) & 0xFFFFF) - 4096));
                _taken[key] = q >= 0 ? _field.Count(q) : 0;
                removed.Add((b.c, b.list, b.i));
            }
            // remove from the lists back to front so the indices stay valid
            removed.Sort((a, b) => b.i.CompareTo(a.i));
            foreach (var r in removed) { r.c.Lists[r.list].RemoveAt(r.i); r.c.Keys[r.list].RemoveAt(r.i); }
            if (removed.Count > 0) _drawDirty = true;
            return into.Count;
        }

        /// <summary>The stone that a pick at `p` would take (nothing is removed). False if none is near.</summary>
        public bool Peek(Vector3 p, float radius, out Matrix4x4 m, out Mesh mesh) => Peek(p, radius, out m, out mesh, out _);

        /// <summary>As <see cref="Peek(Vector3, float, out Matrix4x4, out Mesh)"/>; sort = rare sort of that stone
        /// (index into economy.json "sorts"), -1 for ordinary gravel.</summary>
        public bool Peek(Vector3 p, float radius, out Matrix4x4 m, out Mesh mesh, out int sort)
        {
            m = default; mesh = null; sort = -1;
            if (_field == null) return false;
            float best = radius;
            int cx0 = Mathf.FloorToInt((p.x - radius) / Chunk), cx1 = Mathf.FloorToInt((p.x + radius) / Chunk);
            int cz0 = Mathf.FloorToInt((p.z - radius) / Chunk), cz1 = Mathf.FloorToInt((p.z + radius) / Chunk);
            for (int cz = cz0; cz <= cz1; cz++)
                for (int cx = cx0; cx <= cx1; cx++)
                {
                    if (!_chunks.TryGetValue(Key(cx, cz), out var c) || c.Ring > 1) continue;
                    for (int l = 0; l < c.Lists.Length; l++)
                    {
                        var list = c.Lists[l];
                        for (int i = 0; i < list.Count; i++)
                        {
                            var mm = list[i];
                            float d = AimDistance(mm, p);
                            if (d < best) { best = d; m = mm; mesh = MeshOf(l); sort = l >= Plain && l < HeroBase ? l - Plain : -1; }
                        }
                    }
                }
            return mesh != null;
        }

        /// <summary>How far a stone is from the aim point: mostly sideways, height counts less (the loose bed lies
        /// up to a layer below the terrain collider the crosshair hits).</summary>
        static float AimDistance(Matrix4x4 m, Vector3 p)
        {
            float dx = m.m03 - p.x, dz = m.m23 - p.z, dy = (m.m13 + 0.03f - p.y) * 0.35f;
            return Mathf.Sqrt(dx * dx + dz * dz + dy * dy);
        }

        // ---- loose stones: find exact stones, let the core take them, then lift them out of the bed ----
        readonly List<(float d, ChunkData c, int list, int i)> _cand = new List<(float, ChunkData, int, int)>();
        readonly List<(ChunkData c, int list, int i, int cell, int slot)> _found = new List<(ChunkData, int, int, int, int)>();
        readonly List<(ChunkData c, int list, int i)> _removed = new List<(ChunkData, int, int)>();

        /// <summary>True when the loose bed is built at this spot (picking works stone by stone there).</summary>
        public bool LooseAt(Vector3 p)
        {
            if (!LooseOn) return false;
            return _chunks.TryGetValue(Key(Mathf.FloorToInt(p.x / Chunk), Mathf.FloorToInt(p.z / Chunk)), out var c) && SlotRing(c.Ring);
        }

        /// <summary>
        /// The `max` loose stones nearest to `p` (within `radius`), nearest first, as cell + slot for
        /// <see cref="KW.Core.GameSession.ScoopPicked"/>. Nothing is removed yet: call <see cref="CommitPicked"/> after the core took them.
        /// </summary>
        public int FindNear(Vector3 p, float radius, int max, List<int> cells, List<int> slots)
        {
            cells.Clear(); slots.Clear(); _cand.Clear(); _found.Clear();
            if (!LooseOn || max <= 0) return 0;
            int cx0 = Mathf.FloorToInt((p.x - radius) / Chunk), cx1 = Mathf.FloorToInt((p.x + radius) / Chunk);
            int cz0 = Mathf.FloorToInt((p.z - radius) / Chunk), cz1 = Mathf.FloorToInt((p.z + radius) / Chunk);
            for (int cz = cz0; cz <= cz1; cz++)
                for (int cx = cx0; cx <= cx1; cx++)
                {
                    if (!_chunks.TryGetValue(Key(cx, cz), out var c) || !SlotRing(c.Ring)) continue;
                    for (int l = 0; l < c.Lists.Length; l++)
                    {
                        var list = c.Lists[l];
                        for (int i = 0; i < list.Count; i++)
                        {
                            float d = AimDistance(list[i], p);
                            if (d <= radius) _cand.Add((d, c, l, i));
                        }
                    }
                }
            _cand.Sort((a, b) => a.d.CompareTo(b.d));
            foreach (var cand in _cand)
            {
                if (cells.Count >= max) break;
                long key = cand.c.Keys[cand.list][cand.i];
                int x = (int)((key >> 40) - 4096), z = (int)(((key >> 20) & 0xFFFFF) - 4096), slot = (int)(key & 0xFFFFF);
                int q = _field.CellAt(x, z);
                if (q < 0) continue;
                cells.Add(q); slots.Add(slot);
                _found.Add((cand.c, cand.list, cand.i, q, slot));
            }
            return cells.Count;
        }

        /// <summary>
        /// Lifts the stones of the last <see cref="FindNear"/> that the core really took out of the bed (same frame)
        /// and returns them with their exact pose, so the very stone you aimed at flies into the bucket.
        /// </summary>
        public int CommitPicked(List<Taken> into, IReadOnlyList<bool> taken = null)
        {
            into.Clear();
            var removed = _removed;
            removed.Clear();
            for (int n = 0; n < _found.Count; n++)
            {
                var f = _found[n];
                // only what the core really took (GameSession.LastPickTaken); without it: whatever is gone now
                bool took = taken != null && n < taken.Count ? taken[n] : !Slots.IsPresent(f.cell, f.slot);
                if (!took) continue;
                if (f.i >= f.c.Lists[f.list].Count) continue;
                var m = f.c.Lists[f.list][f.i];
                var origin = new Vector3(m.m03, m.m13, m.m23);
                into.Add(new Taken { M = m, Mesh = MeshOf(f.list), Mat = MatOf(f.list), Seed = StoneSeedOf(origin) });
                removed.Add((f.c, f.list, f.i));
            }
            _found.Clear();
            removed.Sort((a, b) => b.i.CompareTo(a.i));
            foreach (var r in removed)
            {
                r.c.Lists[r.list].RemoveAt(r.i); r.c.Keys[r.list].RemoveAt(r.i);
                // a stone still settling after a rebuild: its animation entry points at a shifted index now
                if (r.c.Anim.Count > 0) { r.c.Anim.Clear(); r.c.AnimT = -1f; _animating.Remove(r.c); }
            }
            if (removed.Count > 0) _drawDirty = true;
            return into.Count;
        }

        /// <summary>Top of the top stone layer, blended between cell centres like <see cref="PebbleField.SampleHeight"/>.
        /// Changes only when a cell's top layer is used up or a new one starts, not with every stone.</summary>
        float LayerSurface(float x, float z)
        {
            var f = _field;
            float fx = x + f.Half, fz = z + f.Half;
            int i = (int)Mathf.Floor(fx), j = (int)Mathf.Floor(fz);
            if (i < 0) { i = 0; fx = 0; }
            if (j < 0) { j = 0; fz = 0; }
            if (i >= f.N - 1) { i = f.N - 2; fx = f.N - 1; }
            if (j >= f.N - 1) { j = f.N - 2; fz = f.N - 1; }
            float tx = fx - i, tz = fz - j;
            float a = LayerTop(f.Index(i, j)), b = LayerTop(f.Index(i + 1, j));
            float c = LayerTop(f.Index(i, j + 1)), d = LayerTop(f.Index(i + 1, j + 1));
            return a + (b - a) * tx + (c - a) * tz + (a - b - c + d) * tx * tz;
        }

        float LayerTop(int q) => _field.Ground(q) + (Slots.TopLayer(q) + 1) * _layerT;

        /// <summary>The per-stone tint seed of KW/Stone (same hash as the shader's vertex stage).</summary>
        public static Vector3 StoneSeedOf(Vector3 o)
        {
            static float Frac(float v) => v - Mathf.Floor(v);
            static float Hash13(Vector3 q)
            {
                q = new Vector3(Frac(q.x * 0.1031f), Frac(q.y * 0.1031f), Frac(q.z * 0.1031f));
                float d = Vector3.Dot(q, new Vector3(q.z, q.y, q.x) + Vector3.one * 31.32f);
                q += Vector3.one * d;
                return Frac((q.x + q.y) * q.z);
            }
            return new Vector3(Hash13(o * 7.13f), Hash13(o * 3.71f + Vector3.one * 11.3f), Hash13(o * 5.37f + Vector3.one * 4.1f));
        }
        readonly HashSet<long> _dirtyChunks = new HashSet<long>();
        readonly List<long> _tmpKeys = new List<long>();
        int _nm, _nc;
        List<Matrix4x4>[][] _draw;        // [ring][mesh * materials]
        RenderParams[][] _rp;
        bool _drawDirty = true;

        public void Init(PebbleField field, Transform viewer, StoneSlots slots = null)
        {
            _field = field;
            _viewer = viewer;
            Slots = slots;
            if (slots != null) _layerT = slots.PerLayer / (float)field.PerMeter;
            _nm = Meshes.Length;
            _nc = Materials.Length;
            _ns = SortMeshes != null && SortMats != null ? Mathf.Min(SortMeshes.Length, SortMats.Length) : 0;
            for (int i = 0; i < _ns; i++) if (SortMeshes[i] == null || SortMats[i] == null) { _ns = i; break; }
            _nh = HeroMeshes != null && HeroMats != null ? Mathf.Min(HeroMeshes.Length, HeroMats.Length) : 0;
            for (int i = 0; i < _nh; i++) if (HeroMeshes[i] == null || HeroMats[i] == null) { _nh = i; break; }
            _heroTotal = 0;
            for (int i = 0; i < _nh; i++) _heroTotal += HeroWeights != null && i < HeroWeights.Length ? Mathf.Max(0, HeroWeights[i]) : 1f;
            int n = ListCount;
            _draw = new List<Matrix4x4>[Rings][];
            _rp = new RenderParams[Rings][];
            for (int r = 0; r < Rings; r++)
            {
                _draw[r] = new List<Matrix4x4>[n];
                _rp[r] = new RenderParams[n];
                for (int i = 0; i < n; i++)
                {
                    _draw[r][i] = new List<Matrix4x4>(4096);
                    _rp[r][i] = new RenderParams(MatOf(i))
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
                Slots?.Sync(q);   // machines, slides, loaders: stones leave from the top / land on top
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
            Shader.SetGlobalFloat(BedSinkId, LooseOn ? _layerT * GroundSink : 0f);
            UpdateChunks(p, 8);
            Settle(Time.deltaTime);
            Draw();
        }

        void OnDisable() { Shader.SetGlobalFloat(BedStrengthId, 0f); Shader.SetGlobalFloat(BedSinkId, 0f); }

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
            foreach (var k in _tmpKeys) { _animating.Remove(_chunks[k]); _chunks.Remove(k); _dirtyChunks.Remove(k); _drawDirty = true; }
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
                            c = new ChunkData(ListCount) { X = cx, Z = cz };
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

        /// <summary>How long stones take to settle into their new place after the heap below them changed.</summary>
        public float SettleSeconds = 0.22f;

        /// <summary>Last rebuild of a visible chunk: largest/mean jump of stones that kept their place in the bed, and
        /// stones that appeared (filled in from below). Read by the agent test (AgentScripts/JumpProbe.cs).</summary>
        public static float LastMaxShift, LastMeanShift;
        public static int LastMoved, LastBorn;
        public static float PeakShift;           // since the last ResetStats()
        public static int TotalMoved, TotalBorn, Rebuilds;
        public static void ResetStats() { PeakShift = 0; TotalMoved = TotalBorn = Rebuilds = 0; }

        readonly Dictionary<long, Vector3> _oldPos = new Dictionary<long, Vector3>();
        readonly HashSet<ChunkData> _animating = new HashSet<ChunkData>();

        void Build(ChunkData c, int ring)
        {
            // a rebuild of a chunk that is already on screen at the same detail: remember where every stone was
            bool settle = SettleSeconds > 0 && c.Ring == ring && ring < 2;
            _oldPos.Clear();
            if (settle)
                for (int l = 0; l < c.Lists.Length; l++)
                    for (int i = 0; i < c.Lists[l].Count; i++)
                        _oldPos[c.Keys[l][i]] = c.Lists[l][i].GetColumn(3);
            settle &= _oldPos.Count > 0;
            c.Anim.Clear();
            float maxShift = 0, sumShift = 0;
            int moved = 0, born = 0;
            c.Ring = ring;
            foreach (var l in c.Lists) l.Clear();
            foreach (var l in c.Keys) l.Clear();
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
                    if (SlotRing(ring)) { BuildLoose(c, x, z, q, settle, ref maxShift, ref sumShift, ref moved, ref born); continue; }
                    // thin spill on the yard (a few layers): drawn like the loose bed out here too, so the full stone
                    // carpet near the player does not end in a ring of bare sand that walks along with him
                    if (LooseOn && ring == 2 && count <= Slots.PerLayer * ThinLayers)
                    {
                        BuildLoose(c, x, z, q, false, ref maxShift, ref sumShift, ref moved, ref born);
                        continue;
                    }
                    // thin gravel (spill at the edge of the heaps) gets fewer stones
                    float amount = Mathf.Clamp01(count / (per * 0.15f));
                    int n = Mathf.RoundToInt(density * amount);
                    for (int k = 0; k < n; k++)
                    {
                        long skey = StoneKey(x, z, k);
                        if (_taken.TryGetValue(skey, out int takenAt))
                        {
                            if (count > takenAt - RefillAfter) continue;   // still a gap where it was picked
                            _taken.Remove(skey);                            // the heap sank: stones from below fill in
                        }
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
                        c.Keys[idx].Add(skey);
                        if (settle)
                        {
                            Vector3 to = m.GetColumn(3);
                            if (_oldPos.TryGetValue(skey, out var from))
                            {
                                float d = (to - from).magnitude;
                                if (d > 0.002f && d < 0.8f)
                                {
                                    c.Anim.Add((idx, c.Lists[idx].Count - 1, from, to));
                                    maxShift = Mathf.Max(maxShift, d); sumShift += d; moved++;
                                }
                            }
                            else
                            {
                                // filled in from below: rises out of the heap instead of popping in
                                c.Anim.Add((idx, c.Lists[idx].Count - 1, to - normal * (hgt * 1.6f + 0.04f), to));
                                born++;
                            }
                        }
                    }
                }
            if (settle)
            {
                LastMaxShift = maxShift; LastMeanShift = moved > 0 ? sumShift / moved : 0; LastMoved = moved; LastBorn = born;
                PeakShift = Mathf.Max(PeakShift, maxShift); TotalMoved += moved; TotalBorn += born; Rebuilds++;
                if (c.Anim.Count > 0) { c.AnimT = 0f; _animating.Add(c); ApplyAnim(c, 0f); }
            }
        }

        /// <summary>
        /// One cell of the loose bed: every visible slot is one real stone at a fixed spot of its layer (a 4 × 4 grid
        /// per square metre, jittered, each layer shuffled differently so the next layer shows through the gaps).
        /// Its height only depends on its layer, so picking a stone moves no other stone.
        /// </summary>
        void BuildLoose(ChunkData c, int x, int z, int q, bool settle, ref float maxShift, ref float sumShift, ref int moved, ref int born)
        {
            Slots.Sync(q);
            Slots.Visible(q, SlotLayers, _slotBuf);
            if (_slotBuf.Count == 0) return;
            int per = Slots.PerLayer;
            int topLayer = Slots.TopLayer(q);
            uint cellH = Hash(x, z, 977);
            foreach (int slot in _slotBuf)
            {
                int layer = slot / per, k = slot % per;
                long skey = StoneKey(x, z, slot);
                uint h = Hash(x * 131 + layer, z, k);
                uint h2 = Hash(z, x * 7 + layer, k + 7919);
                uint h3 = Hash(x + 31, z - 17, slot * 3 + 1);
                // spot in the 4 x 4 grid: (k * 5 + offset) mod 16 hits every spot once per layer
                int g = (int)(((uint)k * 5u + (uint)layer * 7u + cellH) & 15u);
                float px = x - 0.5f + ((g & 3) + 0.5f + (U(h, 0) - 0.5f) * 0.6f) * 0.25f;
                float pz = z - 0.5f + ((g >> 2) + 0.5f + (U(h, 10) - 0.5f) * 0.6f) * 0.25f;
                // top layer: its bottom one layer below the layer surface; the ones below packed closer underneath it
                float baseY = LayerSurface(px, pz) - _layerT - (topLayer - layer) * _layerT * LayerPack;
                // ~25 cm stones (one stone is 1/64 m³ in the bookkeeping), each its own proportions
                float s = Mathf.Lerp(0.85f, 1.2f, U(h, 20));
                var scale = new Vector3(s * Mathf.Lerp(0.85f, 1.2f, U(h3, 10)), s * Mathf.Lerp(0.8f, 1.25f, U(h3, 20)), s * Mathf.Lerp(0.85f, 1.15f, U(h3, 15)));
                float gx = LayerSurface(px + 0.3f, pz) - LayerSurface(px - 0.3f, pz);
                float gz = LayerSurface(px, pz + 0.3f) - LayerSurface(px, pz - 0.3f);
                var normal = new Vector3(-gx / 0.6f, 1f, -gz / 0.6f).normalized;
                float tiltMax = U(h3, 5) < 0.2f ? 40f : 18f;
                var rot = Quaternion.FromToRotation(Vector3.up, normal)
                          * Quaternion.Euler((U(h2, 10) * 2 - 1) * tiltMax, U(h, 13) * 360, (U(h2, 20) * 2 - 1) * tiltMax);
                var m = Matrix4x4.TRS(new Vector3(px, baseY + 0.01f, pz), rot, scale);
                int idx = (int)(h % (uint)_nm) * _nc + (int)((h2 >> 3) % (uint)_nc);
                if (_nh > 0 && _heroTotal > 0)
                {
                    // ordinary gravel: one of the hand-made pebbles, at its true size, each a little different
                    float pickU = U(Hash(x * 17 + layer, z * 13, k + 333), 4) * _heroTotal;
                    int type = 0;
                    for (; type < _nh - 1; type++)
                    {
                        pickU -= HeroWeights != null && type < HeroWeights.Length ? Mathf.Max(0, HeroWeights[type]) : 1f;
                        if (pickU < 0) break;
                    }
                    idx = HeroBase + type;
                    float hs = Mathf.Lerp(1.0f, 1.3f, U(h, 20));   // a bit bigger than true size: the bed must look full
                    m = Matrix4x4.TRS(new Vector3(px, baseY + 0.01f, pz), rot,
                        new Vector3(hs * Mathf.Lerp(0.92f, 1.08f, U(h3, 10)), hs * Mathf.Lerp(0.9f, 1.1f, U(h3, 20)), hs * Mathf.Lerp(0.92f, 1.08f, U(h3, 15))));
                }
                int sort = Slots.SortAt(q, slot);
                if (sort >= 0 && sort < _ns)
                {
                    // a rare stone: its own pebble at true size, lying flat-ish so its face shows
                    idx = Plain + sort;
                    float hs = Mathf.Lerp(0.95f, 1.1f, U(h, 20));
                    m = Matrix4x4.TRS(new Vector3(px, baseY + 0.01f, pz),
                        Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler((U(h2, 10) * 2 - 1) * 12f, U(h, 13) * 360, (U(h2, 20) * 2 - 1) * 12f),
                        Vector3.one * hs);
                }
                c.Lists[idx].Add(m);
                c.Keys[idx].Add(skey);
                if (!settle) continue;
                Vector3 to = m.GetColumn(3);
                if (_oldPos.TryGetValue(skey, out var from))
                {
                    float d = (to - from).magnitude;
                    if (d > 0.002f && d < 0.8f)
                    {
                        c.Anim.Add((idx, c.Lists[idx].Count - 1, from, to));
                        maxShift = Mathf.Max(maxShift, d); sumShift += d; moved++;
                    }
                }
                else
                {
                    // the layer below came into view: it rises out of the heap instead of popping in
                    c.Anim.Add((idx, c.Lists[idx].Count - 1, to - normal * 0.08f, to));
                    born++;
                }
            }
        }

        static float Ease(float t) { t = Mathf.Clamp01(t); float u = 1f - t; return 1f - u * u * u; }

        static void ApplyAnim(ChunkData c, float t)
        {
            float e = Ease(t);
            foreach (var (l, i, from, to) in c.Anim)
            {
                if (i >= c.Lists[l].Count) continue;
                var m = c.Lists[l][i];
                var p = Vector3.LerpUnclamped(from, to, e);
                m.m03 = p.x; m.m13 = p.y; m.m23 = p.z;
                c.Lists[l][i] = m;
            }
        }

        readonly List<ChunkData> _doneAnim = new List<ChunkData>();

        void Settle(float dt)
        {
            if (_animating.Count == 0) return;
            _doneAnim.Clear();
            foreach (var c in _animating)
            {
                c.AnimT += dt / Mathf.Max(0.01f, SettleSeconds);
                ApplyAnim(c, c.AnimT);
                if (c.AnimT >= 1f) { c.Anim.Clear(); c.AnimT = -1f; _doneAnim.Add(c); }
            }
            foreach (var c in _doneAnim) _animating.Remove(c);
            _drawDirty = true;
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
            for (int r = 0; r < Rings; r++)
                for (int i = 0; i < _draw[r].Length; i++)
                    if (_draw[r][i].Count > 0)
                        Graphics.RenderMeshInstanced(_rp[r][i], MeshOf(i, r > 0), 0, _draw[r][i]);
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
