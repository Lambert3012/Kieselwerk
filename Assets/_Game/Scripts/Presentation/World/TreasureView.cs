using System;
using System.Collections.Generic;
using KW.Core;
using KW.Core.Economy;
using UnityEngine;
using UnityEngine.Rendering;

namespace KW.Presentation.World
{
    /// <summary>
    /// Shows revealed finds, the diamond and glitter pebbles in the world and picks them up when the player comes close.
    /// Rewards are booked in KW.Core (GameSession.PickUp / EconomyRules.Earn); this class only does visuals and timing.
    /// </summary>
    public sealed class TreasureView : MonoBehaviour
    {
        public Material Gold, Bronze, Silver, Crystal, Dark, Bone, Agate, Diamond, Sparkle;
        /// <summary>Modelled finds from tools/blender/build_finds.py (Find_Diamond, Find_Nugget …); primitives if missing.</summary>
        public Mesh[] FindMeshes;

        static readonly string[] FindNames = { "Nugget", "Ammonite", "Crystal", "Ring", "Coin", "Tooth", "Agate", "Meteorite" };

        Mesh FindMesh(int kind)
        {
            if (FindMeshes == null) return null;
            string n = "Find_" + (kind < 0 ? "Diamond" : FindNames[Mathf.Clamp(kind, 0, FindNames.Length - 1)]);
            foreach (var m in FindMeshes) if (m != null && m.name == n) return m;
            return null;
        }
        GameSession _s;
        Transform _player;
        readonly List<(FindRecord rec, Transform t, float phase)> _items = new List<(FindRecord, Transform, float)>();
        public event Action<FindRecord, double, Vector3> PickedUp;
        public event Action<bool, double, Vector3> GlitterCaught;   // rush?, money, where
        public event Action<Vector3> GlitterAppeared;

        Transform _glitter;
        float _glitterTimer = 45f, _glitterLife;
        Vector3 _glitterPos;
        public float RushLeft { get; private set; }
        public bool HasGlitter => _glitter != null;
        public Vector3 GlitterPosition => _glitterPos;
        System.Random _rng = new System.Random(77);

        public void Init(GameSession session, Transform player)
        {
            _s = session;
            _player = player;
            session.Revealed += Spawn;
            foreach (var f in session.State.revealed) Spawn(f);
            if (session.State.diamondState == 1) Spawn(new FindRecord { cell = session.State.diamondCell, kind = -1 });
        }

        Vector3 CellPos(int cell)
        {
            var f = _s.Field;
            float x = f.CellX(cell), z = f.CellZ(cell);
            return new Vector3(x, f.SampleHeight(x, z), z);
        }

        void Spawn(FindRecord f)
        {
            var root = new GameObject(f.kind < 0 ? "Diamond" : "Find_" + f.kind).transform;
            root.SetParent(transform, false);
            root.position = CellPos(f.cell) + Vector3.up * 0.25f;
            BuildShape(f.kind, root);
            var light = new GameObject("Glow").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.type = LightType.Point;
            light.range = f.kind < 0 ? 6 : 3;
            light.intensity = f.kind < 0 ? 3 : 1.2f;
            light.color = f.kind < 0 ? new Color(0.75f, 0.9f, 1f) : new Color(1f, 0.85f, 0.5f);
            light.shadows = LightShadows.None;
            if (f.kind < 0) AddBeam(root);
            _items.Add((f, root, UnityEngine.Random.value * 6f));
        }

        /// <summary>The diamond sends a pale light beam into the sky: visible from anywhere on the site ("follow the light").</summary>
        void AddBeam(Transform root)
        {
            for (int i = 0; i < 2; i++)
            {
                // additive, see-through light: a wide soft veil and a bright core (HDR, blooms)
                var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "M_DiamondBeam" + i };
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 2f);
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = 3000;
                mat.SetColor("_BaseColor", i == 0 ? new Color(0.22f, 0.42f, 0.7f) * 1.1f : new Color(0.6f, 0.85f, 1f) * 1.8f);
                var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                beam.name = i == 0 ? "Beam" : "BeamCore";
                UnityEngine.Object.Destroy(beam.GetComponent<Collider>());
                beam.transform.SetParent(root, false);
                float w = i == 0 ? 5f : 0.7f;
                beam.transform.localScale = new Vector3(w, 75f, w);
                beam.transform.localPosition = new Vector3(0, 75f, 0);
                var r = beam.GetComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        void BuildShape(int kind, Transform root)
        {
            var mesh = FindMesh(kind);
            if (mesh != null)
            {
                // small finds a bit larger than life so they read from a few metres away
                float k = kind == 3 || kind == 4 || kind == 5 ? 1.5f : 1.1f;
                var mat = kind switch { -1 => Diamond, 0 => Gold, 1 => Bronze, 2 => Crystal, 3 => Gold, 4 => Bronze, 5 => Bone, 6 => Agate, _ => Dark };
                Mesh(root, mesh, mat, Vector3.one * k);
                if (kind == 4) root.GetChild(root.childCount - 1).localEulerAngles = new Vector3(60, 0, 0);   // coin on its edge, catches the light
                if (kind == 3) root.GetChild(root.childCount - 1).localEulerAngles = new Vector3(70, 0, 0);
                return;
            }
            switch (kind)
            {
                case -1: Mesh(root, Octahedron(), Diamond, new Vector3(0.45f, 0.6f, 0.45f)); break;
                case 0: Prim(root, PrimitiveType.Sphere, Gold, new Vector3(0.22f, 0.12f, 0.17f)); break;                 // nugget
                case 1: Prim(root, PrimitiveType.Cylinder, Bronze, new Vector3(0.28f, 0.04f, 0.28f), new Vector3(90, 0, 0)); break; // ammonite
                case 2: Mesh(root, Octahedron(), Crystal, new Vector3(0.12f, 0.32f, 0.12f)); break;                      // crystal
                case 3: Prim(root, PrimitiveType.Cylinder, Gold, new Vector3(0.12f, 0.015f, 0.12f), new Vector3(70, 0, 0)); break; // ring
                case 4: Prim(root, PrimitiveType.Cylinder, Bronze, new Vector3(0.14f, 0.012f, 0.14f), new Vector3(60, 0, 0)); break; // coin
                case 5: Prim(root, PrimitiveType.Capsule, Bone, new Vector3(0.07f, 0.12f, 0.05f), new Vector3(0, 0, 25)); break;    // tooth
                case 6: Prim(root, PrimitiveType.Sphere, Agate, new Vector3(0.18f, 0.14f, 0.16f)); break;                // agate
                default: Prim(root, PrimitiveType.Sphere, Dark, new Vector3(0.3f, 0.24f, 0.27f)); break;                 // meteorite
            }
        }

        static void Prim(Transform root, PrimitiveType t, Material m, Vector3 scale, Vector3? euler = null)
        {
            var g = GameObject.CreatePrimitive(t);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(root, false);
            g.transform.localScale = scale;
            if (euler.HasValue) g.transform.localEulerAngles = euler.Value;
            g.GetComponent<MeshRenderer>().sharedMaterial = m;
        }

        static void Mesh(Transform root, Mesh mesh, Material m, Vector3 scale)
        {
            var g = new GameObject("Shape");
            g.transform.SetParent(root, false);
            g.transform.localScale = scale;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = m;
        }

        static Mesh _octa;
        public static Mesh Octahedron()
        {
            if (_octa != null) return _octa;
            var v = new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
            var tris = new[] { 0, 4, 3, 0, 3, 5, 0, 5, 2, 0, 2, 4, 1, 3, 4, 1, 5, 3, 1, 2, 5, 1, 4, 2 };
            // flat shading: split vertices per face
            var fv = new Vector3[tris.Length];
            var ft = new int[tris.Length];
            for (int i = 0; i < tris.Length; i++) { fv[i] = v[tris[i]] * 0.5f; ft[i] = i; }
            _octa = new Mesh { name = "Octahedron", vertices = fv, triangles = ft };
            _octa.RecalculateNormals();
            _octa.RecalculateBounds();
            return _octa;
        }

        // ------------------------------------------------------------------ frame
        public void Tick(float dt, double ratePerSec)
        {
            var p = _player.position;
            float t = Time.time;
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                var (rec, tr, phase) = _items[i];
                var basePos = CellPos(rec.cell);
                tr.position = basePos + Vector3.up * (0.3f + Mathf.Sin(t * 2.2f + phase) * 0.06f);
                tr.Rotate(0, dt * 70f, 0, Space.World);
                if (new Vector2(p.x - basePos.x, p.z - basePos.z).magnitude < 1.6f && Mathf.Abs(p.y - basePos.y) < 2.5f)
                {
                    double v = _s.PickUp(rec);
                    var where = tr.position;
                    Destroy(tr.gameObject);
                    _items.RemoveAt(i);
                    if (v > 0) PickedUp?.Invoke(rec, v, where);
                }
            }
            TickGlitter(dt, ratePerSec);
            TickDrone(dt);
        }

        // ------------------------------------------------------------------ finder drone (skill "drone")
        // flies from the player to the nearest find lying in the open, picks it up and brings it back
        enum DroneState { Idle, Out, Back }
        DroneState _droneState;
        Transform _drone, _carried;
        Transform[] _rotors;
        FindRecord _droneRec;
        Vector3 _droneFrom;
        float _droneT, _droneDur, _droneWait = 4f;

        void TickDrone(float dt)
        {
            if (_s.State.Level("drone") <= 0) return;
            var p = _player.position;
            if (_drone != null && _rotors != null) foreach (var r in _rotors) r.Rotate(0, dt * 1800f, 0, Space.Self);
            switch (_droneState)
            {
                case DroneState.Idle:
                    _droneWait -= dt;
                    if (_droneWait > 0 || _items.Count == 0) return;
                    int best = -1; float bd = float.MaxValue;
                    for (int i = 0; i < _items.Count; i++)
                    {
                        float d = (CellPos(_items[i].rec.cell) - p).sqrMagnitude;
                        if (d < bd) { bd = d; best = i; }
                    }
                    if (best < 0 || bd > 120f * 120f) { _droneWait = 3f; return; }
                    _droneRec = _items[best].rec;
                    EnsureDrone();
                    _droneFrom = p + Vector3.up * 3f;
                    _drone.position = _droneFrom;
                    _drone.gameObject.SetActive(true);
                    _droneDur = Mathf.Clamp(Mathf.Sqrt(bd) / 9f, 1.2f, 8f);
                    _droneT = 0;
                    _droneState = DroneState.Out;
                    return;
                case DroneState.Out:
                {
                    int idx = _items.FindIndex(x => x.rec == _droneRec);
                    if (idx < 0) { _drone.gameObject.SetActive(false); _droneState = DroneState.Idle; _droneWait = 2f; return; }   // picked up meanwhile
                    var target = CellPos(_droneRec.cell) + Vector3.up * 0.9f;
                    _droneT += dt / _droneDur;
                    _drone.position = Fly(_droneFrom, target, _droneT);
                    if (_droneT < 1f) return;
                    _carried = _items[idx].t;
                    _items.RemoveAt(idx);
                    _droneFrom = _drone.position;
                    _droneDur = Mathf.Clamp(Vector3.Distance(_droneFrom, p) / 9f, 1.2f, 8f);
                    _droneT = 0;
                    _droneState = DroneState.Back;
                    return;
                }
                case DroneState.Back:
                {
                    var target = p + Vector3.up * 2.4f + _player.forward * 1.2f;
                    _droneT += dt / _droneDur;
                    _drone.position = Fly(_droneFrom, target, _droneT);
                    if (_carried != null) _carried.position = _drone.position + Vector3.down * 0.35f;
                    if (_droneT < 1f) return;
                    double v = _s.PickUp(_droneRec);
                    var where = _drone.position;
                    if (_carried != null) Destroy(_carried.gameObject);
                    _carried = null;
                    _drone.gameObject.SetActive(false);
                    _droneState = DroneState.Idle;
                    _droneWait = 8f;
                    if (v > 0) PickedUp?.Invoke(_droneRec, v, where);
                    return;
                }
            }
        }

        static Vector3 Fly(Vector3 a, Vector3 b, float t)
        {
            t = Mathf.Clamp01(t);
            float e = t * t * (3f - 2f * t);
            return Vector3.Lerp(a, b, e) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 2.5f;
        }

        void EnsureDrone()
        {
            if (_drone != null) return;
            _drone = new GameObject("FinderDrone").transform;
            _drone.SetParent(transform, false);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(_drone, false);
            body.transform.localScale = new Vector3(0.42f, 0.12f, 0.42f);
            if (Dark != null) body.GetComponent<Renderer>().sharedMaterial = Dark;
            _rotors = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(arm.GetComponent<Collider>());
                arm.transform.SetParent(_drone, false);
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                arm.transform.localPosition = dir * 0.3f;
                arm.transform.localRotation = Quaternion.LookRotation(dir);
                arm.transform.localScale = new Vector3(0.05f, 0.04f, 0.36f);
                if (Dark != null) arm.GetComponent<Renderer>().sharedMaterial = Dark;
                var rotor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(rotor.GetComponent<Collider>());
                rotor.transform.SetParent(_drone, false);
                rotor.transform.localPosition = dir * 0.5f + Vector3.up * 0.07f;
                rotor.transform.localScale = new Vector3(0.3f, 0.005f, 0.3f);
                if (Silver != null) rotor.GetComponent<Renderer>().sharedMaterial = Silver;
                _rotors[i] = rotor.transform;
            }
            var l = new GameObject("DroneLight").AddComponent<Light>();
            l.transform.SetParent(_drone, false);
            l.transform.localPosition = Vector3.down * 0.15f;
            l.type = LightType.Point; l.range = 3; l.intensity = 1.5f; l.color = new Color(0.5f, 0.85f, 1f);
            _drone.gameObject.SetActive(false);
        }

        void TickGlitter(float dt, double ratePerSec)
        {
            var st = _s.State;
            if (RushLeft > 0)
            {
                RushLeft -= dt;
                _s.Economy.Boost = RushLeft > 0 ? _s.Config.rushMultiplier : 1;
            }
            if (_glitter == null)
            {
                _glitterTimer -= dt;
                if (_glitterTimer > 0) return;
                int lv = st.Level("glitter");
                _glitterTimer = Mathf.Lerp(_s.Config.glitterMinSeconds, _s.Config.glitterMaxSeconds, (float)_rng.NextDouble()) * Mathf.Pow(0.8f, lv);
                var p = _player.position;
                for (int k = 0; k < 30; k++)
                {
                    float a = (float)_rng.NextDouble() * Mathf.PI * 2, d = 8 + (float)_rng.NextDouble() * 22;
                    float x = p.x + Mathf.Cos(a) * d, z = p.z + Mathf.Sin(a) * d;
                    int q = _s.Field.CellAt(x, z);
                    if (q < 0 || _s.Field.Count(q) <= 0 || Mathf.Abs(x) > 155 || Mathf.Abs(z) > 155) continue;
                    _glitterPos = new Vector3(x, _s.Field.SampleHeight(x, z) + 0.35f, z);
                    _glitter = new GameObject("GlitterPebble").transform;
                    _glitter.SetParent(transform, false);
                    _glitter.position = _glitterPos;
                    Mesh(_glitter, Octahedron(), Gold, Vector3.one * 0.32f);
                    var l = new GameObject("Glow").AddComponent<Light>();
                    l.transform.SetParent(_glitter, false);
                    l.type = LightType.Point; l.range = 4; l.intensity = 2.5f; l.color = new Color(1f, 0.82f, 0.3f);
                    _glitterLife = _s.Config.glitterLifetime;
                    GlitterAppeared?.Invoke(_glitterPos);
                    break;
                }
                return;
            }
            _glitterLife -= dt;
            _glitterPos.y = _s.Field.SampleHeight(_glitterPos.x, _glitterPos.z) + 0.35f;
            _glitter.position = _glitterPos + Vector3.up * Mathf.Sin(Time.time * 4) * 0.08f;
            _glitter.Rotate(0, dt * 200f, 0, Space.World);
            var pp = _player.position;
            if (new Vector2(pp.x - _glitterPos.x, pp.z - _glitterPos.z).magnitude < 1.4f) CatchGlitter(ratePerSec);
            else if (_glitterLife <= 0) { Destroy(_glitter.gameObject); _glitter = null; }
        }

        /// <summary>Dig at the glitter pebble also catches it. Returns true if caught.</summary>
        public bool TryCatchAt(Vector3 hit, double ratePerSec)
        {
            if (_glitter == null) return false;
            if (new Vector2(hit.x - _glitterPos.x, hit.z - _glitterPos.z).magnitude > 1.3f) return false;
            CatchGlitter(ratePerSec);
            return true;
        }

        void CatchGlitter(double ratePerSec)
        {
            var where = _glitter.position;
            Destroy(_glitter.gameObject);
            _glitter = null;
            var st = _s.State;
            st.stats.glitterCaught++;
            float bonus = 1f + 0.25f * st.Level("glitter");
            if (_rng.NextDouble() < 0.5)
            {
                double v = Math.Max(1, ratePerSec * 90 + st.money * 0.02) * bonus;
                _s.Economy.Earn(v);
                GlitterCaught?.Invoke(false, v, where);
            }
            else
            {
                RushLeft = _s.Config.rushSeconds * bonus;
                _s.Economy.Boost = _s.Config.rushMultiplier;
                GlitterCaught?.Invoke(true, 0, where);
            }
        }

        /// <summary>Test hook: make a glitter pebble appear right now.</summary>
        public void ForceGlitter() => _glitterTimer = 0;
    }
}
