using System;
using System.Collections.Generic;
using KW.Core;
using KW.Core.Economy;
using KW.Presentation.Audio;
using KW.Presentation.Feedback;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// Shows the placed machines (GameState.machines): one model per record, animated rigs, dig/drop effects,
    /// money popups, the placement ghost and its reach ring. The digging itself happens in KW.Core.Economy.Machines.
    /// </summary>
    public sealed class MachineViews : MonoBehaviour
    {
        public sealed class Rig
        {
            public MachineRecord Rec;
            public Transform Root;
            public MachineRig Arm;
            public double PendingMoney;
            public int PendingPebbles;
            public float TapAt;          // last "collect" key tap (throttled)
            public Transform FullMark;   // bouncing "!" while the bin is full
            public Transform Pile;       // gravel heap in the machine's skip, grows with the stock
            public Transform[] PileStones;   // single stones of the heap, lowest first
            public int PileShown = -1;
            public Renderer Beacon;          // stage III: amber beacon that flashes while the machine works
            public float Top = -1;
            public AudioSource Engine;   // motor loop at the machine (3D)
            public Vector3 LastTip;
            public float Effort;         // 0..1 smoothed: how hard it works right now
            public Vector3 Stack = new Vector3(float.NaN, 0, 0);   // exhaust outlet (local to StackParent), found on first puff
            public Transform StackParent;
            public float SmokeT;
        }

        public GameObject[] Prefabs;            // Machine_<id>, name decides the type
        public Material[] Materials;            // M_<palette name>
        public Material GhostOk, GhostBad;
        public Mesh[] PebbleMeshes;
        public Material PebbleMat;
        public Material[] PileMats;             // coloured pebble materials of the mountain (skip heaps)
        public Material LaserMat, RopeMat;

        readonly List<Rig> _rigs = new List<Rig>();
        readonly Dictionary<MachineRecord, Rig> _byRec = new Dictionary<MachineRecord, Rig>();
        readonly Dictionary<string, GameObject> _prefab = new Dictionary<string, GameObject>();
        readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>();
        GameSession _s;
        Fx _fx;
        SoundKit _snd;
        TerrainView _terrain;
        PebbleScatter _scatter;
        Transform _player;
        Transform _ghost;
        string _ghostType;
        LineRenderer _ring;
        Renderer[] _ghostRenderers;
        bool _ghostValid = true;

        /// <summary>A rig dropped its load: rig, money earned since the last drop.</summary>
        public event Action<Rig, double> Delivered;
        public IReadOnlyList<Rig> Rigs => _rigs;

        public void Init(GameSession s, Fx fx, SoundKit snd, TerrainView terrain, PebbleScatter scatter, Transform player)
        {
            _s = s; _fx = fx; _snd = snd; _terrain = terrain; _scatter = scatter; _player = player;
            foreach (var p in Prefabs ?? new GameObject[0]) if (p != null) _prefab[p.name.Replace("Machine_", "")] = p;
            foreach (var m in Materials ?? new Material[0]) if (m != null) _mats[m.name.Replace("M_", "")] = m;
            foreach (var r in s.State.machines) Spawn(r);
            s.Machines.Dug += OnDug;
        }

        public bool HasModel(string type) => _prefab.ContainsKey(type);

        GameObject Build(string type, bool ghost)
        {
            var go = Instantiate(_prefab[type], transform);
            go.name = (ghost ? "Ghost_" : "Machine_") + type;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                var arr = r.sharedMaterials;
                for (int i = 0; i < arr.Length; i++)
                {
                    if (ghost) { arr[i] = GhostOk; continue; }
                    var key = arr[i] == null ? "" : arr[i].name.Replace(" (Instance)", "");
                    arr[i] = _mats.TryGetValue(key, out var mm) ? mm : (_mats.TryGetValue("Metal_Grey", out var g) ? g : arr[i]);
                }
                r.sharedMaterials = arr;
                r.shadowCastingMode = ghost ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            }
            return go;
        }

        public Rig Spawn(MachineRecord rec)
        {
            if (!HasModel(rec.type)) return null;
            var go = Build(rec.type, false);
            var rig = new Rig { Rec = rec, Root = go.transform };
            Decals.DressMachine(go.transform, rec.type);
            Place(rig.Root, rec.x, rec.z, rec.yaw, true);
            // the base blocks the player (all physical things collide)
            var b = MachineRig.Find(go.transform, "Base");
            if (b != null && b.GetComponent<MeshFilter>() is MeshFilter mf && mf.sharedMesh != null)
            {
                var bc = b.gameObject.AddComponent<BoxCollider>();
                bc.center = mf.sharedMesh.bounds.center;
                bc.size = mf.sharedMesh.bounds.size + new Vector3(0, 0.4f, 0);
            }
            rig.Arm = MachineRig.Create(go.transform, PebbleMeshes, PebbleMat, LaserMat, RopeMat);
            if (rig.Arm != null)
            {
                rig.Arm.NextTarget = () => TargetOf(rig);
                rig.Arm.Ground = (x, z) => _s.Field.SampleHeight(x, z);
                rig.Arm.Drilling += p => OnDrill(rig, p);
                rig.Arm.Grabbed += p => OnGrab(rig, p);
                rig.Arm.Dropped += p => OnDrop(rig, p);
                rig.Engine = MakeEngine(rig, rec.type);
                rig.LastTip = rig.Arm.TipWorld;
            }
            _rigs.Add(rig);
            _byRec[rec] = rig;
            ApplyLevel(rig);
            return rig;
        }

        // ------------------------------------------------------------------ upgrade stages (block F)
        GameObject _kitPrefab;
        bool _kitLoaded;
        readonly Dictionary<string, Material> _levelPaint = new Dictionary<string, Material>();
        static readonly Color[] LevelPaint = { default, new Color(0.93f, 0.36f, 0.07f), new Color(0.58f, 0.07f, 0.06f) };

        /// <summary>Shows a machine's stage: II = signal orange paint + a mast with a work light and a two-chevron
        /// plate (Blender kit, tools/blender/build_machines.py build_kit), III = deep red + three chevrons, beacon and
        /// a chrome exhaust stack. Call after <see cref="KW.Core.Economy.Machines.Upgrade"/>.</summary>
        public void ApplyLevel(Rig rig)
        {
            if (rig == null || rig.Root == null) return;
            int lvl = Mathf.Clamp(rig.Rec.level, 0, 2);
            var old = rig.Root.Find("StageKit");
            if (old != null) Destroy(old.gameObject);
            // paint: every yellow/orange body panel gets the stage colour
            foreach (var r in rig.Root.GetComponentsInChildren<MeshRenderer>())
            {
                var arr = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < arr.Length; i++)
                {
                    if (arr[i] == null) continue;
                    string key = arr[i].name.Replace("M_", "").Replace(" (Instance)", "");
                    int at = key.IndexOf("#L", StringComparison.Ordinal);
                    string basis = at >= 0 ? key.Substring(0, at) : key;
                    if (basis != "Paint_Yellow" && basis != "Paint_Orange") continue;
                    arr[i] = lvl == 0 ? (_mats.TryGetValue(basis, out var orig) ? orig : arr[i]) : LevelMaterial(basis, lvl);
                    changed = true;
                }
                if (changed) r.sharedMaterials = arr;
            }
            if (lvl == 0) return;
            if (!_kitLoaded) { _kitPrefab = Resources.Load<GameObject>("Models/MachineKit"); _kitLoaded = true; }
            if (_kitPrefab == null) return;
            var kit = Instantiate(_kitPrefab, rig.Root, false);
            kit.name = "StageKit";
            foreach (var r in kit.GetComponentsInChildren<MeshRenderer>())
            {
                var arr = r.sharedMaterials;
                for (int i = 0; i < arr.Length; i++)
                {
                    var key = arr[i] == null ? "" : arr[i].name.Replace(" (Instance)", "");
                    arr[i] = _mats.TryGetValue(key, out var mm) ? mm : (_mats.TryGetValue("Metal_Grey", out var g) ? g : arr[i]);
                }
                r.sharedMaterials = arr;
            }
            void Show(string part, bool on) { var t = kit.transform.Find(part); if (t != null) t.gameObject.SetActive(on); }
            Show("Plate2", lvl == 1);
            Show("Plate3", lvl == 2);
            Show("Beacon", lvl == 2);
            Show("Exhaust", lvl == 2);
            rig.Beacon = null;
            if (lvl == 2 && kit.transform.Find("Beacon") is Transform bt && bt.GetComponent<MeshRenderer>() is MeshRenderer br)
            {
                // the dome gets its own amber paint (KW/Prop reads _EmissionColor without a keyword) – flashed per rig
                var arr = br.sharedMaterials;
                for (int i = 0; i < arr.Length; i++) if (arr[i] != null && arr[i].name.Contains("Light")) arr[i] = BeaconMaterial();
                br.sharedMaterials = arr;
                rig.Beacon = br;
            }
            // on the machine's base, rear left corner, scaled with the machine
            var bb = BaseBounds(rig);
            float sc = Mathf.Clamp(Mathf.Min(bb.size.x, bb.size.z) / 1.1f, 0.9f, 2.2f);
            kit.transform.localScale = Vector3.one * sc;
            kit.transform.localPosition = new Vector3(bb.min.x + 0.14f * sc, bb.max.y, bb.min.z + 0.14f * sc);
            kit.transform.localRotation = Quaternion.identity;
        }

        /// <summary>The machine's base in the rig's local space (where kit parts and the sorting crate sit).</summary>
        public static Bounds BaseBounds(Rig rig)
        {
            var b = MachineRig.Find(rig.Root, "Base");
            Bounds bb = new Bounds(Vector3.zero, Vector3.one);
            if (b != null && b.GetComponent<MeshFilter>() is MeshFilter mf && mf.sharedMesh != null)
            {
                var mb = mf.sharedMesh.bounds;
                bb = new Bounds(rig.Root.InverseTransformPoint(b.TransformPoint(mb.center)), Vector3.zero);
                for (int c = 0; c < 8; c++)
                    bb.Encapsulate(rig.Root.InverseTransformPoint(b.TransformPoint(mb.center + Vector3.Scale(mb.extents,
                        new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1)))));
            }
            return bb;
        }

        Material _beaconMat;
        MaterialPropertyBlock _beaconBlock;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        Material BeaconMaterial()
        {
            if (_beaconMat != null) return _beaconMat;
            _mats.TryGetValue("Paint_Yellow", out var src);
            _beaconMat = src != null ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            _beaconMat.name = "M_Beacon_Amber";
            if (_beaconMat.HasProperty("_BaseColor")) _beaconMat.SetColor("_BaseColor", new Color(1f, 0.5f, 0.05f));
            if (_beaconMat.HasProperty(EmissionId)) _beaconMat.SetColor(EmissionId, Color.black);
            return _beaconMat;
        }

        /// <summary>Stage III beacon: a rotating-beacon flash (sharp pulse ~1.4 Hz, own phase per machine), dark when
        /// the machine stands still with a full skip.</summary>
        void BeaconTick(Rig r, bool full)
        {
            if (r.Beacon == null) return;
            _beaconBlock ??= new MaterialPropertyBlock();
            float phase = (r.Rec.GetHashCode() & 1023) / 1023f;
            float k = full ? 0f : Mathf.Pow(Mathf.Max(0f, Mathf.Sin((Time.time * 1.4f + phase) * Mathf.PI * 2f)), 8f);
            r.Beacon.GetPropertyBlock(_beaconBlock);
            _beaconBlock.SetColor(EmissionId, new Color(1f, 0.45f, 0.05f) * (0.3f + 7f * k));
            r.Beacon.SetPropertyBlock(_beaconBlock);
        }

        Material LevelMaterial(string basis, int lvl)
        {
            string key = basis + "#L" + lvl;
            if (_levelPaint.TryGetValue(key, out var m) && m != null) return m;
            if (!_mats.TryGetValue(basis, out var src)) _mats.TryGetValue("Paint_Yellow", out src);
            m = src != null ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.name = "M_" + key;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", LevelPaint[lvl]);
            if (m.HasProperty("_Color")) m.SetColor("_Color", LevelPaint[lvl]);
            _levelPaint[key] = m;
            return m;
        }

        public Rig RigOf(MachineRecord rec) => rec != null && _byRec.TryGetValue(rec, out var r) ? r : null;

        /// <summary>Each machine hums at its own place: diesel for the excavators and big diggers, an electric servo
        /// for the grabber arm, a fan roar for the suction pipe. Loudness and pitch follow how fast it moves.</summary>
        AudioSource MakeEngine(Rig rig, string type)
        {
            if (_snd == null || BatchMute.Active) return null;
            var clip = type == "arm" ? _snd.ServoLoop : type == "vac" ? _snd.VacuumLoop : type == "laser" || type == "blast" ? null : _snd.DieselLoop;
            if (clip == null) return null;
            var src = rig.Root.gameObject.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = 2.5f * Mathf.Sqrt(Mathf.Max(1f, rig.Arm.FxScale));
            src.maxDistance = 60f;
            src.dopplerLevel = 0f;
            src.reverbZoneMix = 1f;
            src.spread = 60f;
            src.volume = 0f;
            src.time = UnityEngine.Random.value * clip.length * 0.9f;   // two machines never pulse in step
            src.Play();
            return src;
        }

        /// <summary>Diesel machines puff exhaust from the top of the body (design pass 03.12.); electric (servo)
        /// machines stay clean. Only near the player: a hundred stacks across the hall would just eat particles.</summary>
        void Exhaust(Rig r, float dt)
        {
            if (r.Engine == null || r.Arm == null || r.Engine.clip == _snd.ServoLoop || _fx == null) return;
            var p = r.Root.position;
            if (_player != null && (p - _player.position).sqrMagnitude > 55f * 55f) return;
            if (float.IsNaN(r.Stack.x))
            {
                // the exhaust sits on the turret (cab + engine house), rear right, just above its roof - it turns with it
                var t = r.Root.Find("Turret");
                if (t == null) t = r.Root.Find("Base");
                if (t == null) t = r.Root;
                r.StackParent = t;
                var ex = FindActive(r.Root, "Exhaust");   // stage-III chrome stack, when the machine shows one
                if (ex != null && ex.GetComponent<MeshFilter>() != null && ex.GetComponent<MeshFilter>().sharedMesh != null)
                {
                    var b = ex.GetComponent<MeshFilter>().sharedMesh.bounds;
                    r.StackParent = ex;
                    r.Stack = new Vector3(b.center.x, b.max.y + 0.05f, b.center.z);
                }
                else if (PipeTop(t, out var top)) r.Stack = top;
                else
                {
                    var mf = t.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                    {
                        var b = mf.sharedMesh.bounds;
                        r.Stack = new Vector3(b.center.x + b.extents.x * 0.55f, b.max.y + 0.12f, b.min.z + b.extents.z * 0.3f);
                    }
                    else r.Stack = t.InverseTransformPoint(r.Root.position + Vector3.up * 2.2f);
                }
            }
            r.SmokeT -= dt * (0.8f + 3.2f * r.Effort);
            if (r.SmokeT > 0f) return;
            r.SmokeT = 0.35f;
            _fx.Smoke(r.StackParent.TransformPoint(r.Stack), r.Effort);
        }

        static Transform FindActive(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(false)) if (t.name == name) return t;
            return null;
        }

        /// <summary>The exhaust pipe in the machine kit is a thin dark-metal cylinder standing on the engine hood: the
        /// highest "Metal_Dark" vertex of the turret mesh, centred over the ring of vertices at that height (local space).</summary>
        static bool PipeTop(Transform t, out Vector3 top)
        {
            top = Vector3.zero;
            var mf = t.GetComponent<MeshFilter>();
            var mr = t.GetComponent<MeshRenderer>();
            if (mf == null || mr == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) return false;
            var mesh = mf.sharedMesh;
            var mats = mr.sharedMaterials;
            var verts = mesh.vertices;
            float best = float.NegativeInfinity;
            var tris = new System.Collections.Generic.List<int>();
            for (int i = 0; i < mats.Length && i < mesh.subMeshCount; i++)
            {
                if (mats[i] == null || !mats[i].name.StartsWith("Metal_Dark")) continue;
                mesh.GetTriangles(tris, i);
                foreach (int v in tris) if (verts[v].y > best) best = verts[v].y;
            }
            if (float.IsNegativeInfinity(best)) return false;
            // centre of the top cap: vertices within 2 cm of the top, close to the first one found (one pipe)
            Vector3 sum = Vector3.zero, first = Vector3.zero;
            int n = 0;
            for (int i = 0; i < mats.Length && i < mesh.subMeshCount; i++)
            {
                if (mats[i] == null || !mats[i].name.StartsWith("Metal_Dark")) continue;
                mesh.GetTriangles(tris, i);
                foreach (int v in tris)
                {
                    var p = verts[v];
                    if (p.y < best - 0.02f) continue;
                    if (n == 0) first = p;
                    else if (new Vector2(p.x - first.x, p.z - first.z).sqrMagnitude > 0.04f) continue;
                    sum += p; n++;
                }
            }
            if (n == 0) return false;
            top = sum / n + Vector3.up * 0.06f;
            return true;
        }

        void EngineSound(Rig r, bool full, float dt)
        {
            if (r.Engine == null || r.Arm == null) return;
            var tip = r.Arm.TipWorld;
            float speed = dt > 0 ? Vector3.Distance(tip, r.LastTip) / dt : 0f;
            r.LastTip = tip;
            float target = full ? 0f : Mathf.Clamp01(speed / (1.2f * Mathf.Max(1f, r.Arm.FxScale)));
            r.Effort = Mathf.Lerp(r.Effort, target, 1f - Mathf.Exp(-dt * 4f));
            bool servo = r.Engine.clip == _snd.ServoLoop;
            // diesel idles when the bin is full, the servo goes quiet; both rise in pitch with the effort
            float idle = servo ? (full ? 0f : 0.05f) : 0.22f;
            float vol = (idle + (servo ? 0.3f : 0.38f) * r.Effort) * _snd.Effects;
            float pitch = (servo ? 0.8f + 0.55f * r.Effort : 0.82f + 0.3f * r.Effort) * _snd.WorldPitch;
            r.Engine.volume = Mathf.MoveTowards(r.Engine.volume, vol, dt * 0.8f);
            r.Engine.pitch = Mathf.Lerp(r.Engine.pitch, pitch, 1f - Mathf.Exp(-dt * 5f));
        }

        void Place(Transform t, float x, float z, float yaw, bool snap, float dt = 0f)
        {
            float y = _s.Field.SampleHeight(x, z);
            var p = new Vector3(x, snap ? y : Mathf.Lerp(t.position.y, y, 0.1f), z);
            var rot = Quaternion.Euler(0, yaw, 0);
            // a shuttling machine turns round on the spot instead of snapping 180° (block F shuttle runs)
            if (!snap) rot = Quaternion.RotateTowards(t.rotation, rot, 150f * dt);
            t.SetPositionAndRotation(p, rot);
        }

        public void Move(Rig rig, float x, float z, float yaw)
        {
            _s.Machines.Move(rig.Rec, x, z, yaw);
            Place(rig.Root, x, z, yaw, true);
        }

        Vector3? TargetOf(Rig rig)
        {
            int q = _s.Machines.Target(rig.Rec);
            if (q < 0) return null;
            var f = _s.Field;
            return new Vector3(f.CellX(q) + UnityEngine.Random.Range(-0.3f, 0.3f), f.CellHeight(q), f.CellZ(q) + UnityEngine.Random.Range(-0.3f, 0.3f));
        }

        void OnDug(MachineRecord m, int got, float tx, float tz)
        {
            if (!_byRec.TryGetValue(m, out var rig)) return;
            rig.PendingPebbles += got;
            rig.PendingMoney += got * _s.Machines.PriceFor(m);   // 0 unless a belt takes it
            _terrain.MarkDug(_s.Field.CellAt(tx, tz));
            if (_player != null && (new Vector2(tx - _player.position.x, tz - _player.position.z)).sqrMagnitude < 22 * 22) _scatter?.MarkDirty();
            rig.Arm?.OnCoreDig(new Vector3(tx, _s.Field.CellHeight(_s.Field.CellAt(tx, tz)), tz), got);
            // collecting: a soft key tap at the machine (nearby only, at most ~3 per second per machine)
            var at = rig.Root.position + Vector3.up;
            float near = Near(at);
            if (_snd != null && near > 0 && Time.time >= rig.TapAt)
            {
                rig.TapAt = Time.time + 0.32f + UnityEngine.Random.value * 0.15f;
                _snd.PlayAt(_snd.JuiceTap[UnityEngine.Random.Range(0, _snd.JuiceTap.Length)], at, 0.35f * near, 0.95f + UnityEngine.Random.value * 0.15f, 28f);
            }
        }

        float Near(Vector3 p) => _player == null ? 1f : Mathf.Clamp01(1.2f - Vector3.Distance(p, _player.position) / 22f);

        /// <summary>A blast went off at p with strength 0..1 for the camera (GameRoot shakes the player).</summary>
        public event Action<Vector3, float> Explosion;

        void OnDrill(Rig rig, Vector3 p)
        {
            float n = Near(p);
            if (n <= 0) return;
            _fx.Dust(p, 0.6f, new Color(0.85f, 0.8f, 0.7f, 0.45f), 1);
            _snd.PlayAt(_snd.Click, p, 0.14f, 0.6f + UnityEngine.Random.value * 0.2f, 30f);
        }

        void OnGrab(Rig rig, Vector3 p)
        {
            if (rig.Arm.Explosive)
            {
                float d = _player == null ? 0 : Vector3.Distance(p, _player.position);
                Explosion?.Invoke(p, Mathf.Clamp01(1.3f - d / 45f));
                if (d > 90) return;
                float v = Mathf.Clamp01(1.4f - d / 60f);
                _fx.Dust(p + Vector3.up * 0.5f, 3.5f, new Color(0.86f, 0.8f, 0.68f, 0.75f), 14);
                _fx.Dust(p + Vector3.up * 2.0f, 5f, new Color(0.7f, 0.66f, 0.6f, 0.6f), 8);
                _fx.PebbleBurst(p + Vector3.up * 0.3f, 40, 3.5f, new Color(0.78f, 0.72f, 0.64f));
                _snd.Play(_snd.Thud, 0.9f * v, 0.55f);
                _snd.Play(_snd.SiloRumble, 0.7f * v, 0.7f, 0.05f);
                _snd.PlayAny(_snd.Crunch, 0.6f * v);
                return;
            }
            float n = Near(p);
            if (n <= 0) return;
            if (rig.Arm.Vacuum)
            {
                // sucked pebbles rattle up the pipe into the cyclone
                var bin = rig.Arm.BinWorld;
                for (int i = 0; i < 2; i++)
                    _fx.Fly(p + UnityEngine.Random.insideUnitSphere * 0.15f, bin, 0.35f, 0.6f, i * 0.08f, 0.4f);
                _fx.Dust(p + Vector3.up * 0.05f, 0.35f, new Color(0.88f, 0.8f, 0.66f, 0.45f), 1);
                _snd.PlayAnyAt(_snd.Pebble, p, 0.2f, 0.1f, 28f);
                return;
            }
            float fs = rig.Arm.FxScale;
            _fx.Dust(p + Vector3.up * 0.1f, (rig.Arm.Curl ? 0.9f : 0.5f) * Mathf.Sqrt(fs), new Color(0.88f, 0.8f, 0.66f, 0.5f), Mathf.RoundToInt((rig.Arm.Curl ? 4 : 2) * fs));
            _fx.PebbleBurst(p, Mathf.RoundToInt((rig.Arm.Curl ? 6 : 3) * fs), (rig.Arm.Curl ? 0.5f : 0.25f) * fs, new Color(0.78f, 0.72f, 0.64f));
            _snd.PlayAnyAt(_snd.Crunch, p, Mathf.Min(0.8f, (rig.Arm.Curl ? 0.45f : 0.3f) * Mathf.Sqrt(fs)), 0.1f, 30f * Mathf.Sqrt(fs));
        }

        void OnDrop(Rig rig, Vector3 p)
        {
            float n = Near(p);
            if (n > 0 && rig.Arm.DropFlyers)
            {
                var tip = rig.Arm.TipWorld;
                for (int i = 0; i < 3; i++)
                    _fx.Fly(tip + UnityEngine.Random.insideUnitSphere * 0.06f, p + UnityEngine.Random.insideUnitSphere * 0.15f, 0.28f, 0.05f, i * 0.04f, 0.45f);
                _snd.PlayAnyAt(_snd.Pebble, p, 0.32f, 0.1f, 28f);
            }
            double v = rig.PendingMoney;
            rig.PendingMoney = 0;
            rig.PendingPebbles = 0;
            Delivered?.Invoke(rig, v);
        }

        public void Tick(float dt)
        {
            foreach (var r in _rigs)
            {
                Place(r.Root, r.Rec.x, r.Rec.z, r.Rec.yaw, false, dt);
                bool full = _s.Machines.IsFull(r.Rec);
                if (r.Arm != null && !full)
                {
                    // more tech = a busier arm (the real digging rate lives in the core); a full bin freezes it
                    var def = _s.Config.Machine(r.Rec.type);
                    r.Arm.Speed = Mathf.Clamp((float)(_s.Machines.Rate(r.Rec) / def.rate), 1f, 3f);
                    r.Arm.Tick(dt);
                }
                FullMarker(r, full);
                SkipPile(r);
                BeaconTick(r, full);
                EngineSound(r, full, dt);
                Exhaust(r, dt);
            }
        }

        const int SkipStones = 38;

        /// <summary>A heap of single stones in the machine's skip (lowest first, like the wheel loader's bucket): you
        /// can see from afar which machine needs emptying. Built on first use; only skips with stones show it.</summary>
        void SkipPile(Rig r)
        {
            if (r.Arm == null) return;
            float f = Mathf.Clamp01(r.Rec.stock / (float)Mathf.Max(1, _s.Machines.Capacity(r.Rec)));
            int n = f <= 0.005f ? 0 : Mathf.Clamp(Mathf.CeilToInt(f * SkipStones), 1, SkipStones);
            if (n == 0) { if (r.Pile != null && r.Pile.gameObject.activeSelf) r.Pile.gameObject.SetActive(false); r.PileShown = 0; return; }
            if (r.Pile == null)
            {
                if (PebbleMeshes == null || PebbleMeshes.Length == 0) return;
                r.Pile = new GameObject("SkipPile").transform;   // own root: world scale 1, follows the skip
                r.Pile.SetParent(r.Root, true);
                var rng = new System.Random(r.Rec.GetHashCode());
                var list = new List<(float h, Transform t)>();
                for (int i = 0; i < SkipStones; i++)
                {
                    float a = (float)(rng.NextDouble() * Math.PI * 2), d = Mathf.Sqrt((float)rng.NextDouble());
                    float x = Mathf.Cos(a) * d * 0.3f, z = Mathf.Sin(a) * d * 0.2f;   // inside the skip walls
                    float h = (1f - d * d) * 0.3f * (0.45f + 0.55f * (float)rng.NextDouble());
                    var go = new GameObject("Stone");
                    go.AddComponent<MeshFilter>().sharedMesh = PebbleMeshes[rng.Next(PebbleMeshes.Length)];
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = PileMats != null && PileMats.Length > 0 ? PileMats[rng.Next(PileMats.Length)] : PebbleMat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    go.transform.SetParent(r.Pile, false);
                    go.transform.localPosition = new Vector3(x, h, z);
                    go.transform.localRotation = Quaternion.Euler(rng.Next(360), rng.Next(360), rng.Next(360));
                    go.transform.localScale = Vector3.one * (0.5f + 0.35f * (float)rng.NextDouble());   // pebble meshes are ~0.25 m
                    go.SetActive(false);
                    list.Add((h, go.transform));
                }
                list.Sort((p, q) => p.h.CompareTo(q.h));
                r.PileStones = list.ConvertAll(e => e.t).ToArray();
                r.PileShown = 0;
            }
            if (!r.Pile.gameObject.activeSelf) r.Pile.gameObject.SetActive(true);
            float sc = Mathf.Clamp(r.Arm.FxScale, 0.8f, 2.2f);
            r.Pile.localScale = Vector3.one * sc / Mathf.Max(0.001f, r.Root.lossyScale.x);
            r.Pile.position = r.Arm.BinWorld + Vector3.up * (-0.22f * sc);
            r.Pile.rotation = r.Root.rotation;
            if (n != r.PileShown)
            {
                for (int i = 0; i < r.PileStones.Length; i++)
                {
                    bool on = i < n;
                    if (r.PileStones[i].gameObject.activeSelf != on) r.PileStones[i].gameObject.SetActive(on);
                }
                r.PileShown = n;
            }
        }

        /// <summary>Orange "!" that bobs above a machine whose bin is full: go and unload it (or build a belt).</summary>
        void FullMarker(Rig r, bool full)
        {
            if (!full) { if (r.FullMark != null) r.FullMark.gameObject.SetActive(false); return; }
            if (r.Top < 0)
            {
                float top = r.Root.position.y + 2f;
                foreach (var rend in r.Root.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, rend.bounds.max.y);
                r.Top = top - r.Root.position.y;
            }
            if (r.FullMark == null)
            {
                var go = new GameObject("FullMark");
                go.transform.SetParent(r.Root, false);
                _mats.TryGetValue("Paint_Orange", out var orange);
                _mats.TryGetValue("Light_Emissive", out var glow);
                foreach (var (pos, scale, m) in new[] { (new Vector3(0, 0.42f, 0), new Vector3(0.22f, 0.62f, 0.22f), orange), (new Vector3(0, -0.12f, 0), new Vector3(0.22f, 0.22f, 0.22f), orange), (new Vector3(0, 0.15f, 0), new Vector3(0.5f, 1.25f, 0.06f), glow) })
                {
                    var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Destroy(part.GetComponent<Collider>());
                    part.transform.SetParent(go.transform, false);
                    part.transform.localPosition = pos;
                    part.transform.localScale = scale;
                    if (m != null) part.GetComponent<Renderer>().sharedMaterial = m;
                    part.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                r.FullMark = go.transform;
            }
            r.FullMark.gameObject.SetActive(true);
            float t = Time.time * 3f;
            r.FullMark.position = r.Root.position + Vector3.up * (r.Top + 0.9f + Mathf.Abs(Mathf.Sin(t)) * 0.35f);
            if (_player != null)
            {
                var d = _player.position - r.FullMark.position;
                d.y = 0;
                if (d.sqrMagnitude > 0.01f) r.FullMark.rotation = Quaternion.LookRotation(d);
            }
        }

        public Rig Nearest(Vector3 p, float maxDist)
        {
            Rig best = null;
            float bd = maxDist * maxDist;
            foreach (var r in _rigs)
            {
                var d = r.Root.position - p; d.y = 0;
                if (d.sqrMagnitude < bd) { bd = d.sqrMagnitude; best = r; }
            }
            return best;
        }

        /// <summary>Radius a machine needs on the ground.</summary>
        public static float Footprint(string type) => type switch
        {
            "arm" => 1.0f, "vac" => 1.25f, "mini" => 1.75f, "bag" => 2.3f, "big" => 3.4f,
            "loader" => 2.4f, "drag" => 3.2f, "wheel" => 3.6f, "blast" => 2.2f, "laser" => 2.2f, _ => 2.5f,
        };

        public bool TooClose(Vector3 p, string type, Rig except)
        {
            foreach (var r in _rigs)
            {
                if (r == except) continue;
                var d = r.Root.position - p; d.y = 0;
                float min = Footprint(type) + Footprint(r.Rec.type) - 0.1f;
                if (d.sqrMagnitude < min * min) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ placement ghost
        public void ShowGhost(string type, Vector3 at, float yaw, bool valid, float reach)
        {
            if (_ghost == null || _ghostType != type)
            {
                HideGhost();
                _ghost = Build(type, true).transform;
                _ghostType = type;
                foreach (var c in _ghost.GetComponentsInChildren<Collider>()) Destroy(c);
                _ghostRenderers = _ghost.GetComponentsInChildren<Renderer>();
                _ghostValid = true;
                var ringGo = new GameObject("ReachRing");
                ringGo.transform.SetParent(_ghost, false);
                _ring = ringGo.AddComponent<LineRenderer>();
                _ring.useWorldSpace = true;
                _ring.loop = true;
                _ring.positionCount = 48;
                _ring.widthMultiplier = 0.06f;
                _ring.sharedMaterial = GhostOk;
                _ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            _ghost.gameObject.SetActive(true);
            _ghost.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            if (valid != _ghostValid)
            {
                _ghostValid = valid;
                foreach (var r in _ghostRenderers)
                {
                    var arr = r.sharedMaterials;
                    for (int i = 0; i < arr.Length; i++) arr[i] = valid ? GhostOk : GhostBad;
                    r.sharedMaterials = arr;
                }
            }
            for (int i = 0; i < _ring.positionCount; i++)
            {
                float a = i / (float)_ring.positionCount * Mathf.PI * 2;
                float x = at.x + Mathf.Cos(a) * reach, z = at.z + Mathf.Sin(a) * reach;
                _ring.SetPosition(i, new Vector3(x, _s.Field.SampleHeight(x, z) + 0.08f, z));
            }
        }

        public void HideGhost()
        {
            if (_ghost != null) Destroy(_ghost.gameObject);
            _ghost = null;
            _ghostType = null;
        }

        /// <summary>Number of cells with gravel within `reach` of (x, z).</summary>
        public int GravelCellsInReach(float x, float z, float reach)
        {
            int r = Mathf.CeilToInt(reach), n = 0;
            var f = _s.Field;
            for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (dx * dx + dz * dz > reach * reach) continue;
                    int q = f.CellAt(x + dx, z + dz);
                    if (q >= 0 && f.Count(q) > 0) n++;
                }
            return n;
        }
    }
}
