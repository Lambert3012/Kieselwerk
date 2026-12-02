using System.Collections.Generic;
using KW.Core;
using KW.Core.Economy;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// Conveyor belts (#24): for every hopper a funnel on legs at the mountain foot and an inclined belt on steel
    /// trestles up to the silo roof. Built from primitive parts and merged into one mesh per material.
    /// Cleats and stones on the belt are drawn instanced and move with the belt; stones come from sales at the
    /// hopper and from machines that feed it.
    /// </summary>
    public sealed class BeltView : MonoBehaviour
    {
        public const float TailHeight = 0.75f, HopperTop = 1.55f, FeedRadiusShown = 9f;

        public sealed class Line
        {
            public HopperRecord Rec;           // hopper belt (null for a station's outgoing belt)
            public StationRecord Station;      // station belt: from its discharge chute to the next station / silo
            public int Look;                   // 0 raw gravel, 1 crushed (chippings), 2 washed, 3 polished
            public GameObject Root;
            public Vector3 Tail, Head, F, R, N;
            public float Len;
            public readonly List<Vector2> Stones = new List<Vector2>();   // x = metres along the belt, y = stable id (colour/shape)
            public readonly List<int> Counts = new List<int>();            // stones one visible stone stands for (spec 12 B "×k")
            public int Lanes = 1;                                          // belt stage III/IV: stones side by side
            public int Stage;                                              // 0..3 = I..IV: cleat colour
            public float Speed = 1.1f, CleatOffset;                        // this belt's speed (stage) and cleat phase
            public Material GurtMat;                                       // own copy: its texture runs with this belt's speed
            public float GurtPhase;
            public int GurtStage = -1;
            public uint NextId;
            public float VisualAcc;
            public long CarriedSeen;
            public uint Seed;
            public float WalkFrom;
            // plan 17: a belt with corners is a chain of straight sections (each a Line with its own frame);
            // a straight belt has itself as its only section. S0 = belt length up to the start of a section.
            public readonly List<Line> Segs = new List<Line>();
            public float S0;
            public Line Last => Segs.Count > 0 ? Segs[Segs.Count - 1] : this;
            public Line SegAt(float s)
            {
                if (Segs.Count == 0) return this;
                for (int i = 0; i < Segs.Count - 1; i++) if (s < Segs[i].S0 + Segs[i].Len) return Segs[i];
                return Segs[Segs.Count - 1];
            }
            public KW.Presentation.Player.Ladder Access;   // ladder up to the walkway (walkable, user: "everything usable")
            public Vector3 Intake => Rec != null ? new Vector3(Rec.x, Root.transform.position.y + HopperTop + 0.1f, Rec.z) : Tail;
        }

        public readonly List<Line> Lines = new List<Line>();
        GameSession _s;
        Transform _silo;
        Dictionary<string, Material> _mats;
        Mesh[] _pebbles;
        Material[][] _lookMats;
        Material[] _stoneMats;
        Material _cleatMat;
        Material[] _cleatMats;
        Material _gurtBase;
        readonly Texture2D[] _gurtTex = new Texture2D[4];
        /// <summary>Belt redesign 03.12. (user: "new, slimmer, smoother"): gurt half width, flat middle, texture tile, height.</summary>
        public const float GurtHalf = 0.32f, GurtFlat = 0.13f, GurtTile = 0.5f, GurtY = 0.13f;
        static readonly float WingRise = Mathf.Tan(24f * Mathf.Deg2Rad);
        Mesh _cube, _cyl;
        float _beltOffset;
        GameObject _ghost;
        LineRenderer _ghostLine, _ghostRing;
        Material _ghostOk, _ghostBad;
        readonly Matrix4x4[] _batch = new Matrix4x4[1023];
        KW.Presentation.Audio.SoundKit _snd;
        Transform _listener;
        float _rollerT, _dropBudget;

        /// <summary>Optional: belts rattle near the player and stones patter into the silo at the head.</summary>
        public void SetAudio(KW.Presentation.Audio.SoundKit snd, Transform listener)
        {
            _snd = snd;
            _listener = listener;
        }

        /// <summary>0..1 loudness of a point for the player (fades out over ~30 m).</summary>
        float Near(Vector3 p) => _listener == null ? 0 : Mathf.Clamp01(1.15f - Vector3.Distance(p, _listener.position) / 30f);

        /// <summary>Closest point on a belt to the listener.</summary>
        Vector3 ClosestOnBelt(Line l)
        {
            Vector3 best = l.Tail; float bd = float.MaxValue;
            foreach (var g in l.Segs)
            {
                float s = Mathf.Clamp(Vector3.Dot(_listener.position - g.Tail, g.F), 0, g.Len);
                var c = g.Tail + g.F * s;
                float d = (c - _listener.position).sqrMagnitude;
                if (d < bd) { bd = d; best = c; }
            }
            return best;
        }

        public float Speed => _s.Config.beltSpeed;
        /// <summary>World intake of a belt target (k + 1 = station k); null = the silo (set by StationViews).</summary>
        public System.Func<int, Vector3?> TargetIntake;
        /// <summary>A belt was rebuilt (ladders must be collected again).</summary>
        public event System.Action Rebuilt;

        public void Init(GameSession s, Transform silo, Dictionary<string, Material> mats, Mesh[] pebbles, Material[] stoneMats,
                         Material ghostOk, Material ghostBad)
        {
            _s = s;
            _silo = silo;
            _mats = mats;
            _pebbles = pebbles;
            _ghostOk = ghostOk;
            _ghostBad = ghostBad;
            // the scatter colours (same stones as on the mountain), instanced copies
            _stoneMats = new Material[stoneMats.Length];
            for (int i = 0; i < stoneMats.Length; i++) _stoneMats[i] = new Material(stoneMats[i]) { enableInstancing = true, name = "M_BeltStones" + i };
            // the same stones after each processing step: crushed = pale fresh fractures, washed = dark and wet,
            // polished = warm and glossy
            _lookMats = new Material[4][];
            for (int k = 0; k < 4; k++)
            {
                _lookMats[k] = new Material[_stoneMats.Length];
                for (int i = 0; i < _stoneMats.Length; i++)
                {
                    var m = new Material(_stoneMats[i]) { enableInstancing = true, name = "M_BeltStones" + i + "_" + k };
                    m.SetFloat("_SeedFromRotation", 1f);
                    var c = m.GetColor("_BaseColor");
                    if (k == 1) { m.SetColor("_BaseColor", Color.Lerp(c, new Color(0.8f, 0.79f, 0.76f), 0.55f)); m.SetFloat("_Variation", 0.08f); m.SetFloat("_DustStrength", 0.7f); }
                    if (k == 2) { m.SetColor("_BaseColor", c * 0.72f); m.SetFloat("_Smoothness", 0.78f); m.SetFloat("_DustStrength", 0f); m.SetFloat("_Underside", 0.2f); }
                    if (k == 3) { m.SetColor("_BaseColor", Color.Lerp(c, new Color(0.86f, 0.66f, 0.45f), 0.35f)); m.SetFloat("_Smoothness", 0.92f); m.SetFloat("_DustStrength", 0f); m.SetFloat("_Variation", 0.32f); }
                    _lookMats[k][i] = m;
                }
            }
            _cleatMat = new Material(Mat("Rubber")) { enableInstancing = true, name = "M_BeltCleats" };
            // belt stages I–IV show in the cleats: black rubber, orange, blue, red. KW/Prop has no GPU instancing (the
            // cleats were never drawn): use a URP Lit copy (Light_Emissive is URP Lit and in the build) with emission off
            var stageCol = new[] { new Color(0.09f, 0.09f, 0.1f), new Color(0.95f, 0.5f, 0.08f), new Color(0.15f, 0.45f, 0.95f), new Color(0.9f, 0.16f, 0.12f) };
            var lit = Mat("Light_Emissive");
            _cleatMats = new Material[4];
            for (int i = 0; i < 4; i++)
            {
                _cleatMats[i] = new Material(lit != null ? lit : _cleatMat) { enableInstancing = true, name = "M_BeltCleats_" + i };
                _cleatMats[i].SetColor("_BaseColor", stageCol[i]);
                _cleatMats[i].SetColor("_EmissionColor", Color.black);
                _cleatMats[i].SetFloat("_Smoothness", 0.3f);
            }
            _gurtBase = new Material(lit != null ? lit : _cleatMat) { name = "M_BeltGurt" };
            _gurtBase.SetColor("_BaseColor", Color.white);
            _gurtBase.SetColor("_EmissionColor", Color.black);
            _gurtBase.SetFloat("_Smoothness", 0.22f);
            for (int i = 0; i < 4; i++) _gurtTex[i] = GurtTexture(i == 0 ? new Color(0.55f, 0.53f, 0.5f) : stageCol[i]);
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _cube = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);
            tmp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _cyl = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);
            foreach (var h in s.State.hoppers) Build(h);
        }

        Material Mat(string key) => _mats != null && _mats.TryGetValue(key, out var m) ? m : null;

        // ------------------------------------------------------------------ geometry
        /// <summary>Where the belt for a hopper at (x, z) ends: above the silo roof, on the hopper's side.</summary>
        public Vector3 HeadFor(float x, float z)
        {
            var c = _silo.position;
            var d = new Vector3(x - c.x, 0, z - c.z);
            d = d.sqrMagnitude < 0.01f ? Vector3.forward : d.normalized;
            return c + d * 2.0f + Vector3.up * 13.6f;   // at the roof edge: the roof stays free to stand on (ladder)
        }

        public Vector3 TailFor(float x, float z, float ground) => TailFor(x, z, ground, HeadFor(x, z));

        public Vector3 TailFor(float x, float z, float ground, Vector3 head)
        {
            var d = new Vector3(head.x - x, 0, head.z - z).normalized;
            return new Vector3(x, ground + TailHeight, z) + d * 0.2f;
        }

        /// <summary>Fills line.Segs from the points tail → corners → head; sets the line's own frame to the first section.</summary>
        static void MakeSegs(Line line, List<Vector3> pts)
        {
            line.Segs.Clear();
            float acc = 0;
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                var g = pts.Count == 2 ? line : new Line { Root = line.Root };
                g.Tail = pts[i];
                g.Head = pts[i + 1];
                var v = g.Head - g.Tail;
                g.Len = Mathf.Max(0.05f, v.magnitude);
                g.F = v / g.Len;
                var fh = new Vector3(g.F.x, 0, g.F.z);
                fh = fh.sqrMagnitude < 1e-6f ? Vector3.forward : fh.normalized;
                g.R = Vector3.Cross(Vector3.up, fh).normalized;
                g.N = Vector3.Cross(g.F, g.R).normalized;
                g.S0 = acc;
                acc += g.Len;
                line.Segs.Add(g);
            }
            var first = line.Segs[0];
            line.Tail = first.Tail; line.F = first.F; line.R = first.R; line.N = first.N;
            line.Head = pts[pts.Count - 1];
            line.Len = acc;
        }

        static List<Vector3> Corners(float[] path)
        {
            var l = new List<Vector3>();
            if (path != null) for (int i = 0; i + 2 < path.Length; i += 3) l.Add(new Vector3(path[i], path[i + 1], path[i + 2]));
            return l;
        }


        /// <summary>A transfer station (Blender model, tools/blender/build_machines.py build_transfer) at every corner:
        /// head unit at the corner point facing the outgoing section, tower scaled down to the ground.</summary>
        /// <summary>Corner transfers (plan 17), slim since 03.12.: a rounded hood over the incoming belt's head drum,
        /// a short chute down onto the next belt, four round tube legs with cross bracing down to the ground.</summary>
        void Transfers(Line line)
        {
            if (line.Segs.Count < 2) return;
            for (int i = 0; i + 1 < line.Segs.Count; i++)
            {
                var inc = line.Segs[i];
                var outS = line.Segs[i + 1];
                var corner = inc.Head;
                var parts = new Dictionary<Material, List<CombineInstance>>();
                var dir = new Vector3(outS.F.x, 0, outS.F.z);
                if (dir.sqrMagnitude < 1e-4f) dir = Vector3.forward;
                var rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                // head drum + hood of the incoming section
                Roll(parts, "Metal_Grey", corner + inc.N * (GurtY - 0.1f), inc.R, 0.13f, GurtHalf * 2f + 0.02f);
                Roll(parts, "Metal_Grey", corner + inc.N * (GurtY + 0.05f) + inc.F * 0.05f, inc.R, 0.22f, GurtHalf * 2f + 0.12f);
                // chute down onto the outgoing belt
                var chuteTop = corner + inc.F * 0.15f - inc.N * 0.1f;
                var chuteBot = outS.Tail + outS.F * 0.35f + outS.N * (GurtY + 0.12f);
                if ((chuteBot - chuteTop).sqrMagnitude > 0.01f) Tube(parts, "Metal_Grey", chuteTop, chuteBot, 0.15f);
                // tower: four tube legs around the corner, bracing on two sides
                float ground = _s.Field.SampleHeight(corner.x, corner.z);
                float top = corner.y - 0.25f;
                if (top - ground > 0.4f)
                {
                    var legs = new Vector3[4];
                    int k = 0;
                    foreach (var (x, z) in new[] { (-0.42f, -0.42f), (0.42f, -0.42f), (0.42f, 0.42f), (-0.42f, 0.42f) })
                    {
                        var foot = corner + rot * new Vector3(x * 1.15f, 0, z * 1.15f);
                        foot.y = _s.Field.SampleHeight(foot.x, foot.z);
                        var head = corner + rot * new Vector3(x, 0, z);
                        head.y = top;
                        Tube(parts, "Paint_Yellow", foot, head, 0.04f);
                        Add(parts, "Concrete", _cyl, foot + Vector3.up * 0.05f, Quaternion.identity, new Vector3(0.24f, 0.05f, 0.24f));
                        legs[k++] = head;
                    }
                    for (int a = 0; a < 4; a++)
                    {
                        var h0 = legs[a]; var h1 = legs[(a + 1) % 4];
                        Tube(parts, "Metal_Dark", h0, h1, 0.025f);                                  // ring under the head
                        var f0 = new Vector3(h0.x, ground + 0.3f, h0.z); var f1 = new Vector3(h1.x, ground + 0.3f, h1.z);
                        Tube(parts, "Metal_Grey", f0, h1 - Vector3.up * 0.1f, 0.012f);               // diagonal brace
                    }
                }
                var go = new GameObject("Transfer");
                go.transform.SetParent(line.Root.transform, false);
                Merge(go, parts);
                var colGo = new GameObject("TransferCollider");
                colGo.transform.SetParent(go.transform, false);
                colGo.transform.SetPositionAndRotation(corner, rot);
                var col = colGo.AddComponent<BoxCollider>();   // solid like the rest of the belt
                col.center = new Vector3(0, 0.05f, 0);
                col.size = new Vector3(0.9f, 0.6f, 0.9f);
            }
        }

        /// <summary>Belt geometry for every section: ladder and tail guard on the first, head on the last, transfer drums between.</summary>
        void BuildSections(Dictionary<Material, List<CombineInstance>> parts, Line line)
        {
            for (int i = 0; i < line.Segs.Count; i++)
            {
                var g = line.Segs[i];
                BuildBelt(parts, g, i == 0, i == line.Segs.Count - 1);
                if (i == 0 && g != line) { line.Access = g.Access; line.WalkFrom = g.WalkFrom; }
            }
            BuildGurt(line);
        }

        /// <summary>Height of the gurt surface `right` metres from the middle (flat middle, wings rise at 24 degrees).</summary>
        public static float TroughY(float right) => GurtY + Mathf.Max(0f, Mathf.Abs(right) - GurtFlat) * WingRise;

        /// <summary>The running belt: a troughed strip over every section (top run, both faces) and a flat return run
        /// underneath, one mesh with its own material copy whose chevron texture scrolls with the belt (Update).</summary>
        void BuildGurt(Line line)
        {
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            float[] xs = { -GurtHalf, -GurtFlat, GurtFlat, GurtHalf };
            float[] us = { 0f, 0.29f, 0.71f, 1f };
            var origin = line.Root.transform.position;
            void Strip(Line g, float y0, bool trough, bool up, float s0)
            {
                int b = verts.Count;
                int rows = Mathf.Max(2, Mathf.CeilToInt(g.Len / 2f) + 1);
                for (int r = 0; r < rows; r++)
                {
                    float sl = g.Len * r / (rows - 1);
                    for (int k = 0; k < 4; k++)
                    {
                        float y = trough ? TroughY(xs[k]) : y0;
                        verts.Add(g.Tail + g.F * sl + g.R * xs[k] * (trough ? 1f : 0.92f) + g.N * y - origin);
                        uvs.Add(new Vector2(us[k], (s0 + sl) / GurtTile));
                    }
                }
                for (int r = 0; r < rows - 1; r++)
                    for (int k = 0; k < 3; k++)
                    {
                        int a = b + r * 4 + k, c = a + 4;
                        if (up) { tris.Add(a); tris.Add(c); tris.Add(a + 1); tris.Add(a + 1); tris.Add(c); tris.Add(c + 1); }
                        else { tris.Add(a); tris.Add(a + 1); tris.Add(c); tris.Add(a + 1); tris.Add(c + 1); tris.Add(c); }
                    }
            }
            foreach (var g in line.Segs.Count > 0 ? line.Segs : new List<Line> { line })
            {
                Strip(g, 0f, true, true, g.S0);        // top run, seen from above
                Strip(g, 0f, true, false, g.S0);       // its underside
                Strip(g, -0.07f, false, false, -g.S0); // return run, seen from below
            }
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, name = "Gurt" };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("Gurt");
            go.transform.SetParent(line.Root.transform, false);
            go.transform.position = origin;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            line.GurtMat = new Material(_gurtBase) { name = "M_BeltGurt_line" };
            line.GurtStage = -1;
            mr.sharedMaterial = line.GurtMat;
        }

        /// <summary>Rubber belt texture (u across, v along, tiles every GurtTile m): dark rubber with grain, a raised
        /// chevron pattern in the middle and a coloured edge stripe for the belt stage.</summary>
        static Texture2D GurtTexture(Color edge)
        {
            const int W = 64, H = 64;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "T_Gurt", anisoLevel = 4 };
            var px = new Color32[W * H];
            var rng = new System.Random(7);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W, v = (y + 0.5f) / H;
                    float d = Mathf.Abs(u - 0.5f);
                    float c = 0.085f + (float)rng.NextDouble() * 0.025f;
                    float chev = Mathf.Repeat(v * 2f + d * 1.4f, 1f);
                    if (d < 0.36f && chev < 0.14f) c += 0.12f * (1f - chev / 0.14f);
                    if (d < 0.36f && chev >= 0.14f && chev < 0.2f) c -= 0.025f;
                    Color col = new Color(c, c, c * 1.04f);
                    if (d > 0.43f && d < 0.47f) col = Color.Lerp(col, edge, 0.85f);
                    if (d >= 0.47f) col *= 0.8f;
                    px[y * W + x] = col;
                }
            t.SetPixels32(px);
            t.Apply(true);
            return t;
        }

        public Line Build(HopperRecord h)
        {
            float g = _s.Field.SampleHeight(h.x, h.z);
            var line = new Line { Rec = h, CarriedSeen = h.carried, Seed = (uint)(Lines.Count * 7919 + 13) };
            line.Root = new GameObject("Belt");
            line.Root.transform.SetParent(transform, false);
            line.Root.transform.position = new Vector3(0, 0, 0);
            var corners = Corners(h.path);
            var lastXZ = corners.Count > 0 ? corners[corners.Count - 1] : new Vector3(h.x, 0, h.z);
            var head = HeadOf(h.target, lastXZ.x, lastXZ.z);
            var tail = TailFor(h.x, h.z, g, corners.Count > 0 ? corners[0] : head);
            var pts = new List<Vector3> { tail };
            pts.AddRange(corners);
            pts.Add(head);
            MakeSegs(line, pts);
            var fh = new Vector3(line.F.x, 0, line.F.z).normalized;

            var parts = new Dictionary<Material, List<CombineInstance>>();
            BuildHopper(parts, new Vector3(h.x, g, h.z), fh);
            BuildSections(parts, line);
            Merge(line.Root, parts);
            Transfers(line);
            Colliders(line, new Vector3(h.x, g, h.z));
            Lines.Add(line);
            _s?.Network?.Remeasure();
            return line;
        }

        /// <summary>Where a belt with this target ends (public for the route tool).</summary>
        public Vector3 HeadPoint(int target, float x, float z) => HeadOf(target, x, z);

        /// <summary>Where a belt with this target ends: a station's feed funnel, else above the silo roof.</summary>
        Vector3 HeadOf(int target, float x, float z)
        {
            if (target > 0 && TargetIntake != null && TargetIntake(target) is Vector3 v) return v;
            return HeadFor(x, z);
        }

        /// <summary>A station's outgoing belt: from its discharge chute up into the next station (or the silo).</summary>
        public Line BuildStation(StationRecord st, Vector3 outlet)
        {
            var line = new Line { Station = st, Seed = (uint)(Lines.Count * 7919 + 101), CarriedSeen = st.processed + st.passed,
                                  Look = st.type == "crusher" ? 1 : st.type == "washer" ? 2 : st.type == "polisher" ? 3 : 0 };
            line.Root = new GameObject("StationBelt");
            line.Root.transform.SetParent(transform, false);
            var corners = Corners(st.path);
            var lastXZ = corners.Count > 0 ? corners[corners.Count - 1] : outlet;
            var head = HeadOf(st.target, lastXZ.x, lastXZ.z);
            var dir = (corners.Count > 0 ? corners[0] : head) - outlet; dir.y = 0;
            var pts = new List<Vector3> { outlet + dir.normalized * 0.3f + Vector3.up * 0.05f };
            pts.AddRange(corners);
            pts.Add(head);
            MakeSegs(line, pts);
            var parts = new Dictionary<Material, List<CombineInstance>>();
            BuildSections(parts, line);
            Merge(line.Root, parts);
            Transfers(line);
            foreach (var g in line.Segs)
            {
                var body = new GameObject("BeltCollider");
                body.transform.SetParent(line.Root.transform, false);
                body.transform.SetPositionAndRotation(g.Tail + g.F * (g.Len * 0.5f), Quaternion.LookRotation(g.F, g.N));
                body.AddComponent<BoxCollider>().size = new Vector3(0.84f, 0.4f, g.Len);
                body.AddComponent<BeltSurface>().Velocity = g.F * (_s != null ? _s.Network.Speed : 1.1f);   // rides like a hopper belt
            }
            Lines.Add(line);
            _s?.Network?.Remeasure();
            return line;
        }

        /// <summary>Takes a belt's view down (the core record is removed by the caller).</summary>
        public void Remove(Line l)
        {
            if (l == null) return;
            Lines.Remove(l);
            if (l.Root != null) Destroy(l.Root);
            Rebuilt?.Invoke();
        }

        /// <summary>The belt of a hopper or station was turned to another target: rebuild it in place.</summary>
        public Line Rebuild(Line l, Vector3 outlet = default)
        {
            if (l == null) return null;
            Lines.Remove(l);
            if (l.Root != null) Destroy(l.Root);
            var n = l.Rec != null ? Build(l.Rec) : BuildStation(l.Station, outlet);
            n.Stones.AddRange(l.Stones.FindAll(st => st.x < n.Len));
            Rebuilt?.Invoke();
            _s?.Network?.Remeasure();
            return n;
        }

        /// <summary>Flat distance from p to the nearest belt (for placement: nothing stands across a belt).</summary>
        /// <summary>The belt surface nearest to `eye` within `reach` (3D): its line and metres along it.</summary>
        public bool NearBelt(Vector3 eye, float reach, out Line line, out float along)
        {
            line = null; along = 0;
            float best = reach;
            foreach (var l in Lines)
            {
                foreach (var g in l.Segs)
                {
                    var top = g.Tail + g.N * 0.2f;
                    float s = Mathf.Clamp(Vector3.Dot(eye - top, g.F), 0.3f, g.Len - 0.3f);
                    float d = Vector3.Distance(eye, top + g.F * s);
                    if (d < best) { best = d; line = l; along = g.S0 + s; }
                }
            }
            return line != null;
        }

        /// <summary>World point on the belt surface `along` metres from the start.</summary>
        public Vector3 PointOn(Line l, float along)
        {
            var g = l.SegAt(along);
            return g.Tail + g.N * 0.2f + g.F * (along - g.S0);
        }

        public float DistanceToBelts(Vector3 p)
        {
            float best = float.MaxValue;
            foreach (var l in Lines)
            {
                foreach (var sg in l.Segs) {
                var a = new Vector2(sg.Tail.x, sg.Tail.z); var b = new Vector2(sg.Head.x, sg.Head.z); var q = new Vector2(p.x, p.z);
                var ab = b - a;
                float t = ab.sqrMagnitude > 1e-4f ? Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude) : 0f;
                best = Mathf.Min(best, Vector2.Distance(q, a + ab * t));
                }
            }
            return best;
        }

        public Line LineOf(StationRecord st)
        {
            foreach (var l in Lines) if (l.Station == st) return l;
            return null;
        }

        void Add(Dictionary<Material, List<CombineInstance>> parts, string mat, Mesh mesh, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            var m = Mat(mat);
            if (m == null) return;
            if (!parts.TryGetValue(m, out var list)) parts[m] = list = new List<CombineInstance>();
            list.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(pos, rot, scale) });
        }

        void Box(Dictionary<Material, List<CombineInstance>> p, string mat, Vector3 pos, Quaternion rot, Vector3 size) => Add(p, mat, _cube, pos, rot, size);

        /// <summary>Square beam from a to b.</summary>
        void Beam(Dictionary<Material, List<CombineInstance>> p, string mat, Vector3 a, Vector3 b, float thick)
        {
            var d = b - a;
            if (d.sqrMagnitude < 1e-4f) return;
            var up = Mathf.Abs(Vector3.Dot(d.normalized, Vector3.up)) > 0.95f ? Vector3.forward : Vector3.up;
            Box(p, mat, (a + b) * 0.5f, Quaternion.LookRotation(d, up), new Vector3(thick, thick, d.magnitude));
        }

        /// <summary>Cylinder with its axis along `axis` (Unity's cylinder is 2 units tall).</summary>
        void Roll(Dictionary<Material, List<CombineInstance>> p, string mat, Vector3 c, Vector3 axis, float r, float len)
        {
            Add(p, mat, _cyl, c, Quaternion.FromToRotation(Vector3.up, axis), new Vector3(r * 2, len * 0.5f, r * 2));
        }

        Mesh _funnel;

        /// <summary>Square frustum: half size `top` at height h, `bottom` at 0, faces on both sides.</summary>
        static Mesh FunnelMesh(float top, float bottom, float h)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0, 90 * i, 0);
                int k = v.Count;
                v.Add(q * new Vector3(-top, h, top)); v.Add(q * new Vector3(top, h, top));
                v.Add(q * new Vector3(bottom, 0, bottom)); v.Add(q * new Vector3(-bottom, 0, bottom));
                t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });          // outside
                t.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });          // inside
            }
            var m = new Mesh { name = "HopperFunnel" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>The feed hopper (redesign 03.12., slim like the belt): four round tube legs with cross bracing on
        /// small footings, a funnel of thin plates with a round rim tube, a fine grate on top, the tail drum below.</summary>
        void BuildHopper(Dictionary<Material, List<CombineInstance>> p, Vector3 at, Vector3 fh)
        {
            var rot = Quaternion.LookRotation(fh, Vector3.up);
            Vector3 W(float x, float y, float z) => at + rot * new Vector3(x, y, z);
            float top = HopperTop, bot = 0.98f, a = 1.0f, b = 0.3f;
            // legs: round tubes up to the rim, footing plates, a ring of thin braces
            foreach (var (x, z) in new[] { (-0.82f, -0.82f), (0.82f, -0.82f), (-0.82f, 0.82f), (0.82f, 0.82f) })
            {
                Tube(p, "Paint_Yellow", W(x, 0.1f, z), W(x * 0.95f, top - 0.05f, z * 0.95f), 0.04f);
                Add(p, "Concrete", _cyl, W(x, 0.05f, z), rot, new Vector3(0.26f, 0.05f, 0.26f));
                Box(p, "Metal_Dark", W(x, 0.105f, z), rot, new Vector3(0.14f, 0.012f, 0.14f));
            }
            foreach (var (x0, z0, x1, z1) in new[] { (-0.82f, -0.82f, 0.82f, -0.82f), (-0.82f, 0.82f, 0.82f, 0.82f), (-0.82f, -0.82f, -0.82f, 0.82f), (0.82f, -0.82f, 0.82f, 0.82f) })
            {
                Tube(p, "Metal_Grey", W(x0, 0.35f, z0), W(x1, 0.8f, z1), 0.014f);
                Tube(p, "Metal_Grey", W(x1, 0.35f, z1), W(x0, 0.8f, z0), 0.014f);
            }
            // funnel: a closed square frustum (inside and outside faces), a round rim tube around the top
            _funnel ??= FunnelMesh(a, b, top - bot);
            Add(p, "Paint_Orange", _funnel, W(0, bot, 0), rot, Vector3.one);
            for (int i = 0; i < 4; i++)
            {
                var q = rot * Quaternion.Euler(0, 90 * i, 0);
                Tube(p, "Metal_Grey", at + q * new Vector3(-a - 0.03f, top + 0.02f, a + 0.02f), at + q * new Vector3(a + 0.03f, top + 0.02f, a + 0.02f), 0.03f);
            }
            // fine grate on top
            for (int k = -4; k <= 4; k++) Tube(p, "Metal_Dark", W(k * 0.22f, top + 0.03f, -a), W(k * 0.22f, top + 0.03f, a), 0.012f);
            // gravel already lying in the funnel
            Add(p, "Stone", _cyl, W(0, top - 0.3f, 0), rot, new Vector3(1.05f, 0.05f, 1.05f));   // inside the funnel walls
            // outlet skirt down onto the belt
            Box(p, "Metal_Dark", W(0, bot - 0.06f, 0.2f), rot, new Vector3(0.42f, 0.12f, 0.42f));
        }

        /// <summary>
        /// One straight section, redesigned 03.12. (user: "new, more sensible, not so fat, smoother"): a slim
        /// galvanised frame of two light channels, three-roll troughing idlers every 1.2 m on a thin cross member,
        /// return rollers under the return run, round tube trestles with cross bracing where the belt is high, a compact
        /// head with drive motor, gearbox and hood, and a slim tail drum. No walkway: the belt is only as wide as its gurt.
        /// The gurt itself is a separate running mesh (BuildGurt).
        /// </summary>
        void BuildBelt(Dictionary<Material, List<CombineInstance>> p, Line l, bool first = true, bool last = true)
        {
            var rot = Quaternion.LookRotation(l.F, l.N);
            Vector3 At(float s, float right, float up) => l.Tail + l.F * s + l.R * right + l.N * up;
            float L = l.Len;
            l.WalkFrom = L;      // no walkway any more
            l.Access = null;
            const float rail = 0.39f;   // the channels sit just outside the gurt edge
            // stringers: slim channel (web + two flanges) on each side
            foreach (float side in new[] { -rail, rail })
            {
                Box(p, "Metal_Grey", At(L * 0.5f, side, 0.04f), rot, new Vector3(0.012f, 0.11f, L));
                Box(p, "Metal_Grey", At(L * 0.5f, side - Mathf.Sign(side) * 0.022f, 0.093f), rot, new Vector3(0.045f, 0.01f, L));
                Box(p, "Metal_Grey", At(L * 0.5f, side - Mathf.Sign(side) * 0.022f, -0.013f), rot, new Vector3(0.045f, 0.01f, L));
            }
            // troughing idler sets every 1.2 m: flat middle roll + two wing rolls at 24 degrees on a thin cross member
            float wing = (GurtHalf - GurtFlat) / Mathf.Cos(24f * Mathf.Deg2Rad);
            for (float s = 0.6f; s < L - 0.3f; s += 1.2f)
            {
                Roll(p, "Metal_Grey", At(s, 0, GurtY - 0.04f), l.R, 0.035f, GurtFlat * 2f - 0.01f);
                foreach (float side in new[] { -1f, 1f })
                {
                    float mid = side * (GurtFlat + (GurtHalf - GurtFlat) * 0.5f);
                    var axis = Quaternion.AngleAxis(side * 24f, l.F) * l.R;   // wing rises outwards
                    Roll(p, "Metal_Grey", At(s, mid, TroughY(mid) - 0.04f), axis, 0.035f, wing - 0.01f);
                    Box(p, "Metal_Dark", At(s, side * (GurtHalf + 0.01f), TroughY(GurtHalf) - 0.06f), rot, new Vector3(0.012f, 0.12f, 0.05f));   // wing bracket
                }
                Box(p, "Metal_Dark", At(s, 0, GurtY - 0.1f), rot, new Vector3(rail * 2f + 0.03f, 0.03f, 0.05f));                             // cross member
                Box(p, "Metal_Dark", At(s, 0, GurtY - 0.07f), rot, new Vector3(0.012f, 0.05f, 0.04f));                                       // middle bracket
            }
            // return rollers every 3 m under the return run
            for (float s = 1.5f; s < L - 0.5f; s += 3f)
            {
                Roll(p, "Metal_Grey", At(s, 0, -0.11f), l.R, 0.03f, GurtHalf * 1.9f);
                foreach (float side in new[] { -rail, rail }) Box(p, "Metal_Dark", At(s, side, -0.07f), rot, new Vector3(0.012f, 0.09f, 0.04f));
            }
            if (first)
            {
                // tail: slim drum between two bearing blocks, a light guard over it
                Roll(p, "Metal_Grey", At(0.05f, 0, GurtY - 0.08f), l.R, 0.11f, GurtHalf * 2f + 0.02f);
                foreach (float side in new[] { -rail, rail }) Box(p, "Metal_Dark", At(0.05f, side, GurtY - 0.08f), rot, new Vector3(0.05f, 0.09f, 0.12f));
                Box(p, "Paint_Orange", At(-0.1f, 0, GurtY + 0.02f), rot, new Vector3(rail * 2f, 0.16f, 0.01f));
            }
            if (last)
            {
                // head: drive drum, motor + gearbox on the right, a rounded hood and a chute down into the silo roof
                Roll(p, "Metal_Grey", At(L - 0.12f, 0, GurtY - 0.1f), l.R, 0.15f, GurtHalf * 2f + 0.02f);
                Roll(p, "Metal_Dark", At(L - 0.12f, rail + 0.09f, GurtY - 0.1f), l.R, 0.05f, 0.14f);          // shaft
                Box(p, "Paint_Orange", At(L - 0.12f, rail + 0.2f, GurtY - 0.1f), rot, new Vector3(0.14f, 0.2f, 0.22f));   // gearbox
                Roll(p, "Paint_Yellow", At(L - 0.12f, rail + 0.2f, GurtY - 0.28f), l.F, 0.075f, 0.34f);      // motor
                Roll(p, "Metal_Dark", At(L - 0.3f, rail + 0.2f, GurtY - 0.28f), l.F, 0.08f, 0.03f);          // fan cover
                Roll(p, "Metal_Grey", At(L - 0.05f, 0, GurtY + 0.05f), l.R, 0.24f, GurtHalf * 2f + 0.1f);    // rounded hood
                // chute into the silo roof – only if this belt ends at the silo (a station takes it into its own funnel)
                var headPt = At(L, 0, 0);
                if (new Vector2(headPt.x - _silo.position.x, headPt.z - _silo.position.z).sqrMagnitude < 4f * 4f)
                {
                    var chuteTop = At(L + 0.2f, 0, -0.12f);
                    var outward = new Vector3(-l.F.x, 0, -l.F.z).normalized;
                    var roof = new Vector3(_silo.position.x, 11.3f, _silo.position.z) + outward * 1.25f;
                    Roll(p, "Metal_Grey", (chuteTop + roof) * 0.5f, (roof - chuteTop).normalized, 0.14f, Vector3.Distance(chuteTop, roof));
                }
            }
            // trestles every 6 m where the belt is high: two round tube legs, a cross tube, X bracing per storey
            for (float s = first ? 4f : 1.5f; s < L - (last ? 2.5f : 0.5f); s += 6f)
            {
                var c = At(s, 0, -0.14f);
                float ground = _s.Field.SampleHeight(c.x, c.z);
                if (c.y - ground < 0.6f) continue;
                var t1 = At(s, -rail, -0.02f);
                var t2 = At(s, rail, -0.02f);
                float h = c.y - ground;
                float splay = 0.1f + h * 0.035f;
                var f1 = new Vector3(t1.x, ground, t1.z) - l.R * splay;
                var f2 = new Vector3(t2.x, ground, t2.z) + l.R * splay;
                Tube(p, "Paint_Yellow", f1, t1, 0.045f);
                Tube(p, "Paint_Yellow", f2, t2, 0.045f);
                Tube(p, "Metal_Dark", t1 - l.N * 0.04f, t2 - l.N * 0.04f, 0.03f);
                int levels = Mathf.Max(1, Mathf.FloorToInt(h / 2.4f));
                for (int k = 0; k < levels; k++)
                {
                    float a0 = k / (float)levels, a1 = (k + 1) / (float)levels;
                    var p0 = Vector3.Lerp(f1, t1, a0); var p1 = Vector3.Lerp(f1, t1, a1);
                    var q0 = Vector3.Lerp(f2, t2, a0); var q1 = Vector3.Lerp(f2, t2, a1);
                    Tube(p, "Metal_Grey", p0, q1, 0.014f);
                    Tube(p, "Metal_Grey", q0, p1, 0.014f);
                    if (k > 0) Tube(p, "Metal_Dark", p0, q0, 0.02f);
                }
                foreach (var f in new[] { f1, f2 })
                {
                    Add(p, "Concrete", _cyl, f + Vector3.up * 0.05f, Quaternion.identity, new Vector3(0.3f, 0.05f, 0.3f));
                    Box(p, "Metal_Dark", f + Vector3.up * 0.105f, Quaternion.identity, new Vector3(0.16f, 0.012f, 0.16f));   // base plate
                }
            }
        }

        /// <summary>Round tube from a to b (smoother than a square beam).</summary>
        void Tube(Dictionary<Material, List<CombineInstance>> p, string mat, Vector3 a, Vector3 b, float r)
        {
            var d = b - a;
            if (d.sqrMagnitude < 1e-4f) return;
            Roll(p, mat, (a + b) * 0.5f, d.normalized, r, d.magnitude);
        }

        static void Merge(GameObject root, Dictionary<Material, List<CombineInstance>> parts)
        {
            foreach (var kv in parts)
            {
                var go = new GameObject(kv.Key.name);
                go.transform.SetParent(root.transform, false);
                var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, name = "Belt_" + kv.Key.name };
                mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                mesh.RecalculateBounds();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = kv.Key;
            }
        }

        void Colliders(Line l, Vector3 hopperAt)
        {
            // the belt body (solid where the player can reach it) and the hopper
            var hop = new GameObject("HopperCollider");
            hop.transform.SetParent(l.Root.transform, false);
            hop.transform.position = hopperAt + Vector3.up * (HopperTop * 0.5f);
            var hc = hop.AddComponent<BoxCollider>();
            hc.size = new Vector3(2.0f, HopperTop, 2.0f);
            for (int i = 0; i < l.Segs.Count; i++)
            {
                var g = l.Segs[i];
                var body = new GameObject("BeltCollider");
                body.transform.SetParent(l.Root.transform, false);
                body.transform.position = g.Tail + g.F * (g.Len * 0.5f);
                body.transform.rotation = Quaternion.LookRotation(g.F, g.N);
                body.AddComponent<BoxCollider>().size = new Vector3(0.84f, 0.4f, g.Len);   // as slim as the new frame
                body.AddComponent<BeltSurface>().Velocity = g.F * (_s != null ? _s.Network.Speed : 1.1f);   // the player rides on the running belt
            }
        }

        // ------------------------------------------------------------------ runtime
        public Line Nearest(Vector3 p, float maxDist)
        {
            Line best = null;
            float bd = maxDist * maxDist;
            foreach (var l in Lines)
            {
                if (l.Rec == null) continue;
                float dx = l.Rec.x - p.x, dz = l.Rec.z - p.z, d = dx * dx + dz * dz;
                if (d < bd) { bd = d; best = l; }
            }
            return best;
        }

        public Line LineOf(HopperRecord h)
        {
            foreach (var l in Lines) if (l.Rec == h) return l;
            return null;
        }

        /// <summary>Kept for callers: the stones on the belt now come from the core BeltNetwork (plan 16 step 1.6).</summary>
        public void Pour(Line l, int n) { }

        /// <summary>Belt length the core uses for a source: the real belt from tail to head.</summary>
        public float LengthFor(KW.Core.Economy.BeltLine bl)
        {
            foreach (var l in Lines)
                if ((bl.Hopper != null && l.Rec == bl.Hopper) || (bl.Station != null && l.Station == bl.Station)) return l.Len;
            return 0f;
        }

        /// <summary>A stone left the head of a belt (into the silo or a station): the presentation shows it falling.</summary>
        public event System.Action<Line> Dropped;

        /// <summary>Copies the core's belt stones (position, stable id) into the visible lists, every frame.</summary>
        void SyncFromNetwork()
        {
            var net = _s.Network;
            foreach (var l in Lines)
            {
                var bl = net.Find(l.Rec != null ? (object)l.Rec : l.Station);
                int before = l.Stones.Count;
                uint frontBefore = before > 0 ? (uint)l.Stones[0].y : 0;
                l.Stones.Clear();
                l.Counts.Clear();
                if (bl == null) continue;
                float scale = bl.Length > 0.01f ? l.Len / bl.Length : 1f;
                l.Lanes = KW.Core.Economy.BeltNetwork.LanesOf(bl);
                l.Stage = bl.Stage;
                l.Speed = net.SpeedOf(bl);
                foreach (var st in bl.Stones) { l.Stones.Add(new Vector2(st.Pos * scale, st.Id)); l.Counts.Add(st.Count); }
                // the front stone left the head: it drops into the silo / station
                bool dropped = before > 0 && (l.Stones.Count == 0 || (uint)l.Stones[0].y != frontBefore);
                if (dropped) Dropped?.Invoke(l);
                if (dropped && _snd != null && _dropBudget >= 1f)
                {
                    float n = Near(l.Head);
                    if (n > 0.02f) { _snd.PlayAny(_snd.Pebble, 0.16f * n, 0.25f); _dropBudget -= 1f; }
                }
            }
        }

        void Update()
        {
            if (_s == null) return;
            float dt = Time.deltaTime, v = Speed;
            _dropBudget = Mathf.Min(_dropBudget + dt * 6f, 6f);
            if (_snd != null && _listener != null && Lines.Count > 0)
            {
                // idler rollers: a soft, quick rattle from the nearest belt
                _rollerT -= dt;
                if (_rollerT <= 0)
                {
                    float best = 0;
                    Line nearest = null;
                    foreach (var l in Lines) { float nb = Near(ClosestOnBelt(l)); if (nb > best) { best = nb; nearest = l; } }
                    // faster stages rattle quicker, higher and a bit louder (the motor works harder)
                    int st = nearest != null ? nearest.Stage : 0;
                    _rollerT = (0.11f + Random.value * 0.05f) / (1f + 0.35f * st);
                    if (best > 0.05f) _snd.Play(_snd.Click, 0.05f * best * (1f + 0.25f * st), 0.42f + 0.1f * st + Random.value * 0.12f);
                }
            }
            _beltOffset = (_beltOffset + _s.Network.Speed * dt) % 0.8f;
            foreach (var l in Lines)
            {
                l.CleatOffset = (l.CleatOffset + l.Speed * dt) % 0.8f;
                if (l.GurtMat == null) continue;
                l.GurtPhase = Mathf.Repeat(l.GurtPhase + l.Speed * dt / GurtTile, 1f);
                l.GurtMat.SetTextureOffset("_BaseMap", new Vector2(0f, -l.GurtPhase));
                if (l.GurtStage != l.Stage)
                {
                    l.GurtStage = l.Stage;
                    l.GurtMat.SetTexture("_BaseMap", _gurtTex[Mathf.Clamp(l.Stage, 0, 3)]);
                }
            }
            SyncFromNetwork();
            DrawInstanced();
        }

        void DrawInstanced()
        {
            if (_cube == null) return;
            // no cleats any more (belt redesign 03.12.): the chevron gurt shows motion and stage
            int n = 0;
            if (_pebbles == null || _pebbles.Length == 0 || _stoneMats == null || _stoneMats.Length == 0) return;
            // one batch per (colour, shape) pair: every stone keeps its colour and shape while it rides up
            int C = _stoneMats.Length, S = Mathf.Min(4, _pebbles.Length);
            for (int look = 0; look < 4; look++)
            for (int c = 0; c < C; c++)
                for (int sh = 0; sh < S; sh++)
                {
                    var rpS = new RenderParams(_lookMats[look][c]) { shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On };
                    n = 0;
                    foreach (var l in Lines)
                    {
                        if (l.Look != look) continue;
                        for (int i = 0; i < l.Stones.Count; i++)
                        {
                            float s = l.Stones[i].x;
                            if (s < 0) continue;
                            uint h = Hash((uint)l.Stones[i].y + l.Seed);
                            if ((int)(h % (uint)C) != c || (int)((h >> 3) % (uint)S) != sh) continue;
                            float side = (((h >> 6) & 255) / 255f - 0.5f) * 0.3f;
                            int lanes = l.Lanes;
                            if (lanes > 1) side = ((int)((uint)l.Stones[i].y % (uint)lanes) - (lanes - 1) * 0.5f) * 0.17f + side * 0.25f;
                            var rot = Quaternion.Euler((h >> 8) % 360, (h >> 12) % 360, (h >> 16) % 360);
                            float size = 0.36f + ((h >> 20) & 15) / 15f * 0.22f;
                            // chippings are smaller and flatter, polished stones a bit smaller and rounder
                            // a bundle (one belt stone for k stones) is a bigger chunk: ×2 a little, ×1000 about twice as big
                            int k = i < l.Counts.Count ? l.Counts[i] : 1;
                            if (k > 1) size *= 1f + 0.33f * Mathf.Log10(k);
                            var scl = look == 1 ? new Vector3(0.8f, 0.5f, 0.68f) * size : look == 3 ? Vector3.one * size * 0.82f : Vector3.one * size;
                            var sg = l.SegAt(s);
                            // lying in the trough (pebble pivot at the bottom): higher on the wings
                            _batch[n++] = Matrix4x4.TRS(sg.Tail + sg.F * (s - sg.S0) + sg.R * side + sg.N * (TroughY(side) - 0.01f), rot, scl);
                            if (n == _batch.Length) { Graphics.RenderMeshInstanced(rpS, _pebbles[sh], 0, _batch, n); n = 0; }
                        }
                    }
                    if (n > 0) Graphics.RenderMeshInstanced(rpS, _pebbles[sh], 0, _batch, n);
                }
        }

        static uint Hash(uint x)
        {
            x ^= x >> 16; x *= 0x7feb352dU; x ^= x >> 15; x *= 0x846ca68bU; x ^= x >> 16;
            return x;
        }

        // ------------------------------------------------------------------ placement ghost
        public void ShowGhost(Vector3 p, bool valid)
        {
            if (_ghost == null)
            {
                _ghost = new GameObject("HopperGhost");
                _ghost.transform.SetParent(transform, false);
                var funnel = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(funnel.GetComponent<Collider>());
                funnel.transform.SetParent(_ghost.transform, false);
                funnel.transform.localPosition = new Vector3(0, HopperTop * 0.5f, 0);
                funnel.transform.localScale = new Vector3(2.1f, HopperTop, 2.1f);
                _ghostLine = NewLine("GhostBelt", 0.9f);
                _ghostRing = NewLine("GhostRing", 0.12f);
                _ghostRing.loop = true;
                _ghostRing.positionCount = 48;
            }
            _ghost.SetActive(true);
            _ghost.transform.position = p;
            var mat = valid ? _ghostOk : _ghostBad;
            foreach (var r in _ghost.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
            var tail = TailFor(p.x, p.z, p.y);
            _ghostLine.positionCount = 2;
            _ghostLine.SetPosition(0, tail);
            _ghostLine.SetPosition(1, HeadFor(p.x, p.z));
            for (int i = 0; i < 48; i++)
            {
                float a = i / 48f * Mathf.PI * 2f;
                float rr = _s.Config.beltFeedRadius, x = p.x + Mathf.Cos(a) * rr, z = p.z + Mathf.Sin(a) * rr;
                _ghostRing.SetPosition(i, new Vector3(x, _s.Field.SampleHeight(x, z) + 0.15f, z));
            }
        }

        LineRenderer NewLine(string name, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_ghost.transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.widthMultiplier = width;
            lr.sharedMaterial = _ghostOk;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return lr;
        }

        public void HideGhost()
        {
            if (_ghost != null) _ghost.SetActive(false);
        }
    }
}
