using System.Collections.Generic;
using KW.Core;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// Staff cars (design pass 03.12., "mehr Leben"): the works hires as it grows - one car per two machines in the
    /// painted parking bays right of the roller door (FloorPaint), up to two per bay. A new car drives in through the
    /// door, along the front wall and noses into its bay; saved games show them parked. Model:
    /// tools/blender/build_car.py → Resources/Models/Car (material "Car_Paint" tinted per car).
    /// </summary>
    public sealed class StaffCars : MonoBehaviour
    {
        static readonly Color[] Paint =
        {
            new Color(0.72f, 0.1f, 0.08f), new Color(0.88f, 0.88f, 0.86f), new Color(0.1f, 0.24f, 0.45f), new Color(0.55f, 0.57f, 0.6f),
            new Color(0.06f, 0.34f, 0.36f), new Color(0.12f, 0.12f, 0.13f), new Color(0.9f, 0.62f, 0.1f), new Color(0.22f, 0.36f, 0.18f),
        };

        GameSession _s;
        Transform _player;
        GameObject _prefab;
        Quaternion _modelFix = Quaternion.identity;   // turns the model so its nose points along +Z
        Vector3 _half = new Vector3(0.9f, 0.75f, 2.1f);
        readonly List<Vector3> _spots = new List<Vector3>();
        readonly List<Transform> _cars = new List<Transform>();
        float _check;

        public static int CarsFor(int machines) => machines <= 0 ? 0 : 1 + (machines - 1) / 2;

        readonly List<Vector3> _anchors = new List<Vector3>();
        GameObject _workerPrefab;
        readonly List<Walker> _workers = new List<Walker>();
        const int MaxWorkers = 3;

        /// <summary>anchors: places the workers wander between (container, silo, stock yard …).</summary>
        public void Init(GameSession s, Transform player, params Vector3[] anchors)
        {
            _s = s;
            _player = player;
            _anchors.AddRange(anchors);
            _workerPrefab = Resources.Load<GameObject>("Models/Worker");
            _prefab = Resources.Load<GameObject>("Models/Car");
            if (_prefab == null) return;
            Measure();
            // painted bays: x from X1-13 to X1-4.2, centres every 5 m from z -27.5; deep spots first, then the front row
            float deep = HallView.X1 - 4.6f - _half.z, front = deep - 2f * _half.z - 0.5f;
            foreach (float x in new[] { deep, front })
                for (float z = -27.5f; z <= -12.4f; z += 5f)
                {
                    var p = new Vector3(x, s.Field.SampleHeight(x, z), z);
                    if (Physics.CheckBox(p + Vector3.up * 0.8f, new Vector3(_half.z, 0.6f, _half.x), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) continue;
                    _spots.Add(p);
                }
            Sync(true);
        }

        /// <summary>Finds the model's nose (the headlight material) and its size, so any export axis works.</summary>
        void Measure()
        {
            var probe = Instantiate(_prefab);
            probe.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var b = new Bounds(Vector3.zero, Vector3.zero);
            bool any = false;
            Vector3 nose = Vector3.zero;
            foreach (var r in probe.GetComponentsInChildren<MeshRenderer>())
            {
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                var mf = r.GetComponent<MeshFilter>();
                var mats = r.sharedMaterials;
                if (mf == null || mf.sharedMesh == null) continue;
                for (int i = 0; i < mats.Length && i < mf.sharedMesh.subMeshCount; i++)
                    if (mats[i] != null && mats[i].name.StartsWith("Car_Light"))
                        nose = r.transform.TransformPoint(mf.sharedMesh.GetSubMesh(i).bounds.center);
            }
            var dir = nose - b.center; dir.y = 0;
            if (dir.sqrMagnitude > 0.01f) _modelFix = Quaternion.FromToRotation(dir.normalized, Vector3.forward);
            var e = _modelFix * b.extents;
            _half = new Vector3(Mathf.Abs(e.x), b.extents.y, Mathf.Abs(e.z));
            DestroyImmediate(probe);
        }

        void Update()
        {
            if (_s == null || _prefab == null) return;
            _check -= Time.deltaTime;
            if (_check <= 0f) { _check = 3f; Sync(false); }
        }

        void Sync(bool instant)
        {
            int want = Mathf.Min(CarsFor(_s.State.machines.Count), _spots.Count);
            // one arrival at a time: the next car waits until the previous one has parked
            if (!instant && _cars.Count > 0 && _cars[_cars.Count - 1].GetComponent<Drive>() != null) return;
            while (_cars.Count < want)
            {
                int i = _cars.Count;
                var spot = _spots[i];
                var go = Instantiate(_prefab, transform);
                go.name = "StaffCar";
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                {
                    var mats = r.materials;
                    foreach (var m in mats)
                        if (m.name.StartsWith("Car_Paint")) { m.SetColor("_BaseColor", Paint[(i * 3 + 1) % Paint.Length]); m.SetFloat("_Smoothness", 0.62f); }
                    r.materials = mats;
                }
                var parked = Quaternion.Euler(0, 90f, 0) * _modelFix;   // nose to the wall (+X)
                _cars.Add(go.transform);
                if (instant) { go.transform.SetPositionAndRotation(spot, parked); Solid(go); Parked(go.transform); continue; }
                var drive = go.AddComponent<Drive>();
                drive.Init(this, Path(spot), _modelFix);
                break;   // only one new car per check
            }
        }

        void Solid(GameObject go)
        {
            var col = go.AddComponent<BoxCollider>();   // solid like everything physical (local axes of the root)
            var e = Quaternion.Inverse(_modelFix) * new Vector3(_half.x, _half.y, _half.z);
            col.size = new Vector3(Mathf.Abs(e.x), Mathf.Abs(e.y), Mathf.Abs(e.z)) * 2f;
            col.center = Vector3.up * _half.y;
        }

        /// <summary>From outside the door, in, along the front wall, then a sweep into the bay nose first.</summary>
        List<Vector3> Path(Vector3 spot)
        {
            float lane = HallView.Z0 + 2.4f;
            float approach = spot.x - 6f - (spot.z - lane) * 0.9f;
            var ctrl = new List<Vector3>
            {
                new Vector3(3f, 0, HallView.Z0 - 22f), new Vector3(3f, 0, HallView.Z0 - 6f), new Vector3(9f, 0, lane),
                new Vector3(Mathf.Max(14f, approach), 0, lane), new Vector3(spot.x - 2f * _half.z - 2f, 0, spot.z), spot,
            };
            // Catmull-Rom through the control points, sampled every ~0.5 m, on the ground
            var pts = new List<Vector3>();
            for (int k = 0; k < ctrl.Count - 1; k++)
            {
                var p0 = ctrl[Mathf.Max(0, k - 1)]; var p1 = ctrl[k]; var p2 = ctrl[k + 1]; var p3 = ctrl[Mathf.Min(ctrl.Count - 1, k + 2)];
                int n = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(p1, p2) / 0.5f));
                for (int j = 0; j < n; j++)
                {
                    float t = j / (float)n, t2 = t * t, t3 = t2 * t;
                    var q = 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
                    q.y = _s.Field.SampleHeight(q.x, q.z);
                    pts.Add(q);
                }
            }
            pts.Add(spot);
            return pts;
        }

        /// <summary>A parked car brings a worker (up to three): they get out on the driver side and start their rounds.</summary>
        void Parked(Transform car)
        {
            if (_workerPrefab == null || _workers.Count >= MaxWorkers) return;
            var go = Instantiate(_workerPrefab, transform);
            go.name = "Worker";
            var start = car.position - car.rotation * Quaternion.Inverse(_modelFix) * Vector3.right * 1.5f;   // beside the car
            start.y = _s.Field.SampleHeight(start.x, start.z);
            var w = go.AddComponent<Walker>();
            w.Init(this, start, _workers.Count);
            _workers.Add(w);
        }

        /// <summary>Picks the next spot for a worker: near one of the anchors, on flat open ground, with a clear
        /// straight walk from `from` (no prop in the way, no gravel heap to climb).</summary>
        internal bool NextSpot(Vector3 from, System.Random rng, out Vector3 to, out Vector3 focus)
        {
            to = from;
            focus = from;
            if (_anchors.Count == 0) return false;
            for (int tries = 0; tries < 14; tries++)
            {
                var a = _anchors[rng.Next(_anchors.Count)];
                float ang = (float)(rng.NextDouble() * Mathf.PI * 2), r = Mathf.Lerp(3f, 7f, (float)rng.NextDouble());
                var p = a + new Vector3(Mathf.Cos(ang) * r, 0, Mathf.Sin(ang) * r);
                if (p.x < HallView.X0 + 2f || p.x > HallView.X1 - 2f || p.z < HallView.Z0 + 1.5f) continue;
                p.y = _s.Field.SampleHeight(p.x, p.z);
                if ((p - from).sqrMagnitude < 9f) continue;
                if (!Flat(from, p)) continue;
                var up = Vector3.up;
                if (Physics.CheckCapsule(p + up * 0.4f, p + up * 1.5f, 0.35f, ~0, QueryTriggerInteraction.Ignore)) continue;
                var d = p - from; d.y = 0;
                if (Physics.CapsuleCast(from + up * 0.5f, from + up * 1.5f, 0.35f, d.normalized, d.magnitude, ~0, QueryTriggerInteraction.Ignore)) continue;
                to = p;
                focus = a;
                return true;
            }
            return false;
        }

        bool Flat(Vector3 a, Vector3 b)
        {
            float g0 = _s.Field.SampleHeight(a.x, a.z);
            int n = Mathf.CeilToInt(Vector3.Distance(a, b));
            for (int i = 0; i <= n; i++)
            {
                var q = Vector3.Lerp(a, b, i / (float)Mathf.Max(1, n));
                if (Mathf.Abs(_s.Field.SampleHeight(q.x, q.z) - g0) > 0.35f) return false;   // no climbing heaps
            }
            return true;
        }

        /// <summary>A worker on his rounds: walks (procedural swing of legs/arms, a little bob), stops for the
        /// player, stands a while at each spot and looks around. Parts: Torso, Head, ArmL/R, LegL/R (build_worker.py).</summary>
        internal sealed class Walker : MonoBehaviour
        {
            StaffCars _o;
            Transform _head, _armL, _armR, _legL, _legR, _torso;
            Quaternion _hR, _aLR, _aRR, _lLR, _lRR, _tR;
            Vector3 _target, _focus, _dir = Vector3.forward;
            float _wait, _phase, _speed, _look, _torsoY, _point;
            System.Random _rng;
            static readonly Quaternion Face = Quaternion.Euler(0, 180f, 0);   // the model looks along -Z after export

            public void Init(StaffCars o, Vector3 start, int seed)
            {
                _o = o;
                _rng = new System.Random(4711 + seed * 31);
                transform.position = start;
                _target = start;
                _focus = start + Vector3.forward;
                _wait = 1f + seed;
                foreach (var t in GetComponentsInChildren<Transform>())
                {
                    switch (t.name)
                    {
                        case "Head": _head = t; _hR = t.localRotation; break;
                        case "ArmL": _armL = t; _aLR = t.localRotation; break;
                        case "ArmR": _armR = t; _aRR = t.localRotation; break;
                        case "LegL": _legL = t; _lLR = t.localRotation; break;
                        case "LegR": _legR = t; _lRR = t.localRotation; break;
                        case "Torso": _torso = t; _tR = t.localRotation; _torsoY = t.localPosition.y; break;
                    }
                }
                var col = gameObject.AddComponent<CapsuleCollider>();   // solid like everything physical
                col.center = Vector3.up * 0.9f; col.height = 1.8f; col.radius = 0.28f;
            }

            void Update()
            {
                float dt = Time.deltaTime;
                var to = _target - transform.position; to.y = 0;
                bool walking = to.magnitude > 0.15f && _wait <= 0f;
                float want = walking ? 1.35f : 0f;
                var pl = _o._player;
                if (walking && pl != null)
                {
                    var tp = pl.position - transform.position; tp.y = 0;
                    if (tp.magnitude < 1.8f && Vector3.Dot(tp.normalized, to.normalized) > 0.3f) want = 0f;   // lets you pass
                }
                _speed = Mathf.MoveTowards(_speed, want, dt * 3f);
                if (walking)
                {
                    _dir = Vector3.Slerp(_dir, to.normalized, 1f - Mathf.Exp(-dt * 6f));
                    var p = transform.position + _dir * _speed * dt;
                    p.y = _o._s.Field.SampleHeight(p.x, p.z);
                    transform.position = p;
                    if (to.magnitude < 0.3f)
                    {
                        _wait = Mathf.Lerp(3f, 9f, (float)_rng.NextDouble());
                        _look = (float)_rng.NextDouble() * 120f - 60f;
                        _point = _rng.NextDouble() < 0.45 ? Mathf.Min(_wait - 0.5f, 2.2f) : 0f;   // sometimes points at what he came for
                    }
                }
                else if (_wait > 0f)
                {
                    _wait -= dt;
                    _point = Mathf.Max(0f, _point - dt);
                    // turn to face what he came for (silo, container, cars …)
                    var f = _focus - transform.position; f.y = 0;
                    if (f.sqrMagnitude > 0.5f) _dir = Vector3.Slerp(_dir, f.normalized, 1f - Mathf.Exp(-dt * 2.5f));
                    if (_wait <= 0f && !_o.NextSpot(transform.position, _rng, out _target, out _focus)) _wait = 2f;
                }
                transform.rotation = Quaternion.LookRotation(_dir) * Face;
                // walk cycle: stride with the speed, arms opposite the legs, a little bob; standing: look around
                _phase += dt * _speed * 4.6f;
                float k = Mathf.Clamp01(_speed / 1.35f), sw = Mathf.Sin(_phase);
                if (_legL != null) _legL.localRotation = _lLR * Quaternion.Euler(sw * 30f * k, 0, 0);
                if (_legR != null) _legR.localRotation = _lRR * Quaternion.Euler(-sw * 30f * k, 0, 0);
                if (_armL != null) _armL.localRotation = _aLR * Quaternion.Euler(-sw * 22f * k, 0, 4f);
                // pointing: the right arm comes up to the front and holds (eased in and out)
                float pt = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_point / 0.4f)) * (1f - k);
                if (_armR != null) _armR.localRotation = _aRR * Quaternion.Euler(sw * 22f * k + 75f * pt, 0, -4f);
                if (_torso != null)
                {
                    var lp = _torso.localPosition; lp.y = _torsoY + Mathf.Abs(Mathf.Cos(_phase)) * 0.03f * k; _torso.localPosition = lp;
                    _torso.localRotation = _tR * Quaternion.Euler(0, sw * 4f * k, 0);
                }
                if (_head != null)
                {
                    float look = (1f - k) * Mathf.Sin(Time.time * 0.6f + _look) * 35f;
                    _head.localRotation = _hR * Quaternion.Euler(0, look, 0);
                }
            }
        }

        /// <summary>Drives a car along a sampled path: smooth speed (slow in the bay), heading from the path,
        /// a little body roll in the turns; becomes solid when parked.</summary>
        sealed class Drive : MonoBehaviour
        {
            StaffCars _owner;
            List<Vector3> _pts;
            float[] _len;
            float _s, _speed;
            Quaternion _fix;
            Vector3 _lastDir;
            Light _beam;

            public void Init(StaffCars owner, List<Vector3> pts, Quaternion fix)
            {
                _owner = owner; _pts = pts; _fix = fix;
                _len = new float[pts.Count];
                for (int i = 1; i < pts.Count; i++) _len[i] = _len[i - 1] + Vector3.Distance(pts[i - 1], pts[i]);
                _lastDir = (pts[1] - pts[0]).normalized;
                // headlights for the drive (only at dusk/night): one wide spot at the nose
                var day = DayCycle.Instance;
                if (day != null && (day.T > 0.74f || day.T < 0.06f))
                {
                    _beam = new GameObject("Headlights").AddComponent<Light>();
                    _beam.type = LightType.Spot; _beam.spotAngle = 70f; _beam.innerSpotAngle = 35f; _beam.range = 26f;
                    _beam.intensity = 60f; _beam.color = new Color(1f, 0.93f, 0.8f); _beam.shadows = LightShadows.None;
                }
                Place();
            }

            void Update()
            {
                float total = _len[_len.Length - 1];
                float left = total - _s;
                float target = Mathf.Min(7f, Mathf.Max(0.8f, left * 0.6f));   // ~25 km/h, creeps into the bay
                // stops for the player standing in front (and waits until the way is clear)
                var pl = _owner._player;
                if (pl != null)
                {
                    var to = pl.position - transform.position; to.y = 0;
                    if (to.magnitude < _owner._half.z + 2.6f + _speed * 0.6f && Vector3.Dot(to.normalized, _lastDir) > 0.45f) target = 0f;
                }
                _speed = Mathf.MoveTowards(_speed, target, Time.deltaTime * (target < _speed ? 6f : 3f));
                _s += _speed * Time.deltaTime;
                if (_s >= total)
                {
                    _s = total;
                    Place();
                    _owner.Solid(gameObject);
                    _owner.Parked(transform);
                    if (_beam != null) Destroy(_beam.gameObject);
                    Destroy(this);
                    return;
                }
                Place();
            }

            void Place()
            {
                int i = 1;
                while (i < _len.Length - 1 && _len[i] < _s) i++;
                float seg = Mathf.Max(1e-4f, _len[i] - _len[i - 1]);
                var p = Vector3.Lerp(_pts[i - 1], _pts[i], Mathf.Clamp01((_s - _len[i - 1]) / seg));
                var d = _pts[i] - _pts[i - 1]; d.y = 0;
                if (d.sqrMagnitude > 1e-4f) d.Normalize(); else d = _lastDir;
                float turn = Vector3.SignedAngle(_lastDir, d, Vector3.up);
                _lastDir = Vector3.Slerp(_lastDir, d, 0.25f);
                float roll = Mathf.Clamp(-turn * _speed * 0.6f, -3f, 3f);
                transform.SetPositionAndRotation(p, Quaternion.LookRotation(_lastDir) * Quaternion.Euler(0, 0, roll) * _fix);
                if (_beam != null) _beam.transform.SetPositionAndRotation(p + Vector3.up * 0.7f + _lastDir * 2.2f, Quaternion.LookRotation(_lastDir + Vector3.down * 0.12f));
            }
        }
    }
}
