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

        GameObject _transferPrefab;
        bool _transferLoaded;

        /// <summary>A transfer station (Blender model, tools/blender/build_machines.py build_transfer) at every corner:
        /// head unit at the corner point facing the outgoing section, tower scaled down to the ground.</summary>
        void Transfers(Line line)
        {
            if (line.Segs.Count < 2) return;
            if (!_transferLoaded) { _transferPrefab = Resources.Load<GameObject>("Models/BeltTransfer"); _transferLoaded = true; }
            if (_transferPrefab == null) return;
            for (int i = 0; i + 1 < line.Segs.Count; i++)
            {
                var corner = line.Segs[i].Head;
                var outF = line.Segs[i + 1].F;
                var dir = new Vector3(outF.x, 0, outF.z);
                if (dir.sqrMagnitude < 1e-4f) dir = Vector3.forward;
                var go = Instantiate(_transferPrefab, line.Root.transform);
                go.name = "Transfer";
                go.transform.SetPositionAndRotation(corner, Quaternion.LookRotation(dir.normalized, Vector3.up));
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                {
                    var mats = r.sharedMaterials;
                    for (int k = 0; k < mats.Length; k++)
                    {
                        if (mats[k] == null) continue;
                        var m = Mat(mats[k].name.Replace(" (Instance)", "").Split(' ')[0]);
                        if (m != null) mats[k] = m;
                    }
                    r.sharedMaterials = mats;
                }
                var tower = go.transform.Find("Tower");
                float ground = _s.Field.SampleHeight(corner.x, corner.z);
                float h = corner.y - Mathf.Max(0f, ground);
                if (tower != null)
                {
                    if (h < 0.4f) tower.gameObject.SetActive(false);
                    else tower.localScale = new Vector3(1f, h, 1f);   // its posts run from the head down to the ground
                }
                var col = go.AddComponent<BoxCollider>();   // solid like the rest of the belt
                col.center = new Vector3(0, 0.15f, 0);
                col.size = new Vector3(1.4f, 0.8f, 1.3f);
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
                body.AddComponent<BoxCollider>().size = new Vector3(1.3f, 0.5f, g.Len);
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

        void BuildHopper(Dictionary<Material, List<CombineInstance>> p, Vector3 at, Vector3 fh)
        {
            var rot = Quaternion.LookRotation(fh, Vector3.up);
            Vector3 W(float x, float y, float z) => at + rot * new Vector3(x, y, z);
            // legs + braces
            foreach (var (x, z) in new[] { (-0.85f, -0.85f), (0.85f, -0.85f), (-0.85f, 0.85f), (0.85f, 0.85f) })
            {
                Beam(p, "Paint_Yellow", W(x, 0, z), W(x * 0.9f, HopperTop - 0.25f, z * 0.9f), 0.14f);
                Box(p, "Concrete", W(x, 0.06f, z), rot, new Vector3(0.45f, 0.12f, 0.45f));
            }
            Beam(p, "Paint_Yellow", W(-0.85f, 0.4f, -0.85f), W(0.85f, 0.9f, -0.85f), 0.07f);
            Beam(p, "Paint_Yellow", W(-0.85f, 0.4f, 0.85f), W(0.85f, 0.9f, 0.85f), 0.07f);
            // funnel: four sloped plates
            float top = HopperTop, bot = 0.98f, a = 1.05f, b = 0.32f;
            for (int i = 0; i < 4; i++)
            {
                var q = rot * Quaternion.Euler(0, 90 * i, 0);
                var mid = at + q * new Vector3(0, (top + bot) * 0.5f, (a + b) * 0.5f);
                float slope = Mathf.Atan2(a - b, top - bot) * Mathf.Rad2Deg;
                Box(p, "Paint_Orange", mid, q * Quaternion.Euler(slope, 0, 0), new Vector3((a + b) * 1.02f, Mathf.Sqrt((a - b) * (a - b) + (top - bot) * (top - bot)), 0.06f));
                // rim
                Box(p, "Metal_Dark", at + q * new Vector3(0, top + 0.04f, a), q, new Vector3(a * 2 + 0.12f, 0.1f, 0.1f));
            }
            // grate on top
            for (int k = -2; k <= 2; k++) Box(p, "Metal_Dark", W(k * 0.38f, top + 0.06f, 0), rot, new Vector3(0.05f, 0.05f, 2.1f));
            // gravel already lying in the funnel
            Add(p, "Stone", _cyl, W(0, top - 0.32f, 0), rot, new Vector3(1.3f, 0.08f, 1.3f));
            // tail drum + skirt box under the funnel
            Roll(p, "Metal_Grey", W(0, TailHeight, 0.2f), rot * Vector3.right, 0.16f, 0.95f);
            Box(p, "Metal_Dark", W(0, bot - 0.08f, 0.2f), rot, new Vector3(0.5f, 0.16f, 0.5f));
        }

        void BuildBelt(Dictionary<Material, List<CombineInstance>> p, Line l, bool first = true, bool last = true)
        {
            var rot = Quaternion.LookRotation(l.F, l.N);
            Vector3 At(float s, float right, float up) => l.Tail + l.F * s + l.R * right + l.N * up;
            float L = l.Len;
            // stringers (yellow channel) + belt top/return + side skirts
            foreach (float side in new[] { -0.5f, 0.5f })
            {
                Box(p, "Paint_Yellow", At(L * 0.5f, side, 0), rot, new Vector3(0.09f, 0.24f, L));
                Box(p, "Paint_Yellow", At(L * 0.5f, side * 0.86f, 0.24f), rot, new Vector3(0.025f, 0.16f, L - 0.6f));
            }
            Box(p, "Rubber", At(L * 0.5f, 0, 0.13f), rot, new Vector3(0.82f, 0.025f, L));
            Box(p, "Rubber", At(L * 0.5f, 0, -0.1f), rot, new Vector3(0.78f, 0.02f, L));
            // troughing idlers every 1.2 m + return rollers every 3 m
            for (float s = 0.6f; s < L - 0.3f; s += 1.2f)
            {
                Roll(p, "Metal_Grey", At(s, 0, 0.07f), l.R, 0.055f, 0.36f);
                Roll(p, "Metal_Grey", At(s, -0.3f, 0.1f), Quaternion.AngleAxis(-25, l.F) * l.R, 0.055f, 0.26f);
                Roll(p, "Metal_Grey", At(s, 0.3f, 0.1f), Quaternion.AngleAxis(25, l.F) * l.R, 0.055f, 0.26f);
                Box(p, "Metal_Dark", At(s, 0, 0.0f), rot, new Vector3(1.0f, 0.05f, 0.08f));
            }
            for (float s = 1.5f; s < L - 0.5f; s += 3f) Roll(p, "Metal_Grey", At(s, 0, -0.14f), l.R, 0.045f, 0.84f);
            // walkway with handrail on the right side (only where it is high enough to need one)
            float walkFrom = first ? Mathf.Min(L * 0.35f, 6f) : 0f;
            l.WalkFrom = walkFrom;
            // walkway 0.95 m wide beside the belt (wide enough to walk), grating + kick plate + handrail
            Box(p, "Metal_Grey", At((walkFrom + L) * 0.5f, 1.05f, -0.06f), rot, new Vector3(0.95f, 0.05f, L - walkFrom));
            Box(p, "Metal_Dark", At((walkFrom + L) * 0.5f, 1.52f, 0.02f), rot, new Vector3(0.04f, 0.14f, L - walkFrom));
            for (float s = walkFrom; s < L; s += 2f)
            {
                var foot = At(s, 1.52f, -0.04f);
                Beam(p, "Paint_Yellow", foot, foot + Vector3.up * 1.05f, 0.045f);
                Beam(p, "Metal_Dark", At(s, 0.55f, -0.1f), At(s, 1.52f, -0.1f), 0.05f);   // outrigger
            }
            Beam(p, "Paint_Yellow", At(walkFrom, 1.52f, -0.04f) + Vector3.up * 1.05f, At(L, 1.52f, -0.04f) + Vector3.up * 1.05f, 0.045f);
            Beam(p, "Paint_Yellow", At(walkFrom, 1.52f, -0.04f) + Vector3.up * 0.55f, At(L, 1.52f, -0.04f) + Vector3.up * 0.55f, 0.035f);
            // access ladder at the low end of the walkway (first section only)
            if (first) {
            var top = At(walkFrom, 1.05f, -0.03f);
            var walkOut = new Vector3(-l.F.x, 0, -l.F.z).normalized;
            var ladderAt = top + walkOut * 0.45f;
            var ladderFoot = new Vector3(ladderAt.x, _s.Field.SampleHeight(ladderAt.x, ladderAt.z), ladderAt.z);
            foreach (float side in new[] { -0.25f, 0.25f })
                Beam(p, "Paint_Yellow", ladderFoot + l.R * side, ladderAt + l.R * side + Vector3.up * 1.0f, 0.05f);
            for (float y = ladderFoot.y + 0.3f; y < ladderAt.y; y += 0.3f)
                Beam(p, "Metal_Grey", new Vector3(ladderAt.x, y, ladderAt.z) - l.R * 0.25f, new Vector3(ladderAt.x, y, ladderAt.z) + l.R * 0.25f, 0.035f);
            l.Access = new KW.Presentation.Player.Ladder
            {
                Name = "Belt",
                Bottom = ladderFoot + walkOut * 0.6f,
                Top = ladderAt + walkOut * 0.35f,
                Exit = At(walkFrom + 1.0f, 1.05f, 0.05f) + Vector3.up * 0.05f,
                Out = walkOut,
            };
            }
            // corners get the transfer station model (Resources/Models/BeltTransfer, see Transfers)
            if (last) {
            // head: drum, hood and a chute down into the silo roof
            Roll(p, "Metal_Grey", At(L - 0.1f, 0, 0.05f), l.R, 0.24f, 0.95f);
            Box(p, "Metal_Grey", At(L + 0.15f, 0, 0.25f), rot, new Vector3(1.15f, 0.7f, 1.0f));
            Box(p, "Paint_Orange", At(L + 0.15f, 0, 0.62f), rot, new Vector3(1.2f, 0.06f, 1.05f));
            var chuteTop = At(L + 0.45f, 0, -0.1f);
            // short chute into the roof edge (outside the walkable middle of the roof)
            var outward = new Vector3(-l.F.x, 0, -l.F.z).normalized;
            var roof = new Vector3(_silo.position.x, 11.3f, _silo.position.z) + outward * 1.25f;
            Beam(p, "Metal_Grey", chuteTop, roof, 0.36f);
            }
            // tail guard
            if (first) Box(p, "Paint_Orange", At(-0.15f, 0, 0.2f), rot, new Vector3(1.05f, 0.45f, 0.12f));
            // trestles: A-frame towers every 6 m where the belt is high
            for (float s = first ? 5f : 1.5f; s < L - (last ? 2.5f : 0.5f); s += 6f)
            {
                var c = At(s, 0, -0.2f);
                float ground = _s.Field.SampleHeight(c.x, c.z);
                float h = c.y - ground;
                if (h < 1.2f) continue;
                var top1 = At(s, -0.55f, -0.2f);
                var top2 = At(s, 0.55f, -0.2f);
                float splay = 0.5f + h * 0.06f;
                var f1 = new Vector3(top1.x, ground, top1.z) - l.R * splay;
                var f2 = new Vector3(top2.x, ground, top2.z) + l.R * splay;
                Beam(p, "Paint_Yellow", f1, top1, 0.16f);
                Beam(p, "Paint_Yellow", f2, top2, 0.16f);
                Beam(p, "Paint_Yellow", top1, top2, 0.12f);
                int levels = Mathf.Max(1, Mathf.FloorToInt(h / 2.2f));
                for (int k = 0; k < levels; k++)
                {
                    float t0 = k / (float)levels, t1 = (k + 1) / (float)levels;
                    var a0 = Vector3.Lerp(f1, top1, t0); var a1 = Vector3.Lerp(f1, top1, t1);
                    var b0 = Vector3.Lerp(f2, top2, t0); var b1 = Vector3.Lerp(f2, top2, t1);
                    Beam(p, "Paint_Yellow", k % 2 == 0 ? a0 : b0, k % 2 == 0 ? b1 : a1, 0.07f);
                    Beam(p, "Paint_Yellow", a1, b1, 0.06f);
                }
                Box(p, "Concrete", f1 + Vector3.up * 0.08f, Quaternion.identity, new Vector3(0.55f, 0.16f, 0.55f));
                Box(p, "Concrete", f2 + Vector3.up * 0.08f, Quaternion.identity, new Vector3(0.55f, 0.16f, 0.55f));
            }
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
                body.AddComponent<BoxCollider>().size = new Vector3(1.3f, 0.5f, g.Len);
                body.AddComponent<BeltSurface>().Velocity = g.F * (_s != null ? _s.Network.Speed : 1.1f);   // the player rides on the running belt
                // walkway floor + handrail so the walkway can be walked up to the silo
                float from = i == 0 ? l.WalkFrom : 0f;
                float len = g.Len - from;
                if (len < 0.2f) continue;
                var rot = Quaternion.LookRotation(g.F, g.N);
                var mid = g.Tail + g.F * (from + len * 0.5f) + g.R * 1.05f;
                var walk = new GameObject("WalkwayCollider");
                walk.transform.SetParent(l.Root.transform, false);
                walk.transform.SetPositionAndRotation(mid - g.N * 0.06f, rot);
                walk.AddComponent<BoxCollider>().size = new Vector3(0.95f, 0.1f, len);
                var rail = new GameObject("RailCollider");
                rail.transform.SetParent(l.Root.transform, false);
                rail.transform.SetPositionAndRotation(g.Tail + g.F * (from + len * 0.5f) + g.R * 1.55f + Vector3.up * 0.55f, rot);
                rail.AddComponent<BoxCollider>().size = new Vector3(0.08f, 1.2f, len);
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
            foreach (var l in Lines) l.CleatOffset = (l.CleatOffset + l.Speed * dt) % 0.8f;
            SyncFromNetwork();
            DrawInstanced();
        }

        void DrawInstanced()
        {
            if (_cube == null) return;
            // cleats on the top run
            int n = 0;
            for (int stage = 0; stage < 4; stage++)
            {
                var rpC = new RenderParams(_cleatMats != null ? _cleatMats[stage] : _cleatMat) { shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off };
                n = 0;
                foreach (var l in Lines)
                {
                    if (l.Stage != stage) continue;
                    float w = 0.76f + 0.12f * stage;   // wider belts at higher stages
                    foreach (var g in l.Segs)
                    {
                        var rot = Quaternion.LookRotation(g.F, g.N);
                        for (float s = l.CleatOffset; s < g.Len - 0.2f; s += 0.8f)
                        {
                            _batch[n++] = Matrix4x4.TRS(g.Tail + g.F * s + g.N * 0.2f, rot, new Vector3(Mathf.Min(w, 1.1f), 0.035f, 0.05f));   // on top of the belt surface
                            if (n == _batch.Length) { Graphics.RenderMeshInstanced(rpC, _cube, 0, _batch, n); n = 0; }
                        }
                    }
                }
                if (n > 0) Graphics.RenderMeshInstanced(rpC, _cube, 0, _batch, n);
            }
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
                            float side = (((h >> 6) & 255) / 255f - 0.5f) * 0.46f;
                            int lanes = l.Lanes;
                            if (lanes > 1) side = ((int)((uint)l.Stones[i].y % (uint)lanes) - (lanes - 1) * 0.5f) * 0.34f + side * 0.25f;
                            var rot = Quaternion.Euler((h >> 8) % 360, (h >> 12) % 360, (h >> 16) % 360);
                            float size = 0.36f + ((h >> 20) & 15) / 15f * 0.22f;
                            // chippings are smaller and flatter, polished stones a bit smaller and rounder
                            // a bundle (one belt stone for k stones) is a bigger chunk: ×2 a little, ×1000 about twice as big
                            int k = i < l.Counts.Count ? l.Counts[i] : 1;
                            if (k > 1) size *= 1f + 0.33f * Mathf.Log10(k);
                            var scl = look == 1 ? new Vector3(0.8f, 0.5f, 0.68f) * size : look == 3 ? Vector3.one * size * 0.82f : Vector3.one * size;
                            var sg = l.SegAt(s);
                            _batch[n++] = Matrix4x4.TRS(sg.Tail + sg.F * (s - sg.S0) + sg.R * side + sg.N * 0.2f, rot, scl);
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
