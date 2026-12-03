using System.Collections.Generic;
using KW.Core;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// Staff cars (design pass 03.12., "mehr Leben"): the works hires as it grows - one car per two machines in the
    /// painted parking bays right of the roller door (FloorPaint), up to two per bay. A new car drives in through the
    /// door, along the front wall and noses into its bay; saved games show them parked. The day has a shift: at
    /// knocking-off time (DayCycle, dusk) the workers walk to their cars and the cars back out of the bays and drive
    /// home through the door, last in first out; in the morning they come back one after another. Model:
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
        /// <summary>One parking place: its car (null while away), the worker it brought, whether it is at home.</summary>
        sealed class Slot { public int Index; public Transform Car; public Walker Worker; public bool Away; }
        readonly List<Slot> _slots = new List<Slot>();
        float _check;

        public static int CarsFor(int machines) => machines <= 0 ? 0 : 1 + (machines - 1) / 2;

        readonly List<Vector3> _anchors = new List<Vector3>();
        GameObject _workerPrefab;
        const int MaxWorkers = 3;
        public KW.Presentation.Feedback.Fx Fx;   // dust when a worker shovels

        /// <summary>Working hours: morning (DayCycle 0.02) to knocking-off (0.80); always on duty without a day cycle.</summary>
        static bool OnDuty { get { var d = DayCycle.Instance; return d == null || (d.T >= 0.02f && d.T < 0.8f); } }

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
            while (_slots.Count < want)
            {
                var sl = new Slot { Index = _slots.Count, Away = true };
                _slots.Add(sl);
                if (instant && OnDuty) { var car = NewCar(sl.Index); car.SetPositionAndRotation(_spots[sl.Index], ParkedRot); sl.Car = car; sl.Away = false; Solid(car.gameObject); Parked(sl); }
            }
            // one car on the move at a time
            foreach (var sl in _slots) if (sl.Car != null && sl.Car.GetComponent<Drive>() != null) return;
            // fewer machines (sold): the newest hire goes home for good - worker gets in, the car leaves, the bay is free
            if (_slots.Count > want)
            {
                var last = _slots[_slots.Count - 1];
                if (last.Away || last.Car == null)
                {
                    if (last.Worker != null) Destroy(last.Worker.gameObject);
                    _slots.RemoveAt(_slots.Count - 1);
                    return;
                }
                if (last.Worker != null) { if (!last.Worker.GoingHome) last.Worker.GoHome(Beside(last.Car)); return; }
                Leave(last);
                return;
            }
            if (OnDuty)
            {
                foreach (var sl in _slots)
                {
                    if (!sl.Away) continue;
                    if (sl.Worker != null) { Destroy(sl.Worker.gameObject); sl.Worker = null; }
                    var car = NewCar(sl.Index);
                    sl.Car = car; sl.Away = false;
                    var slot = sl;
                    car.gameObject.AddComponent<Drive>().Init(this, Path(_spots[sl.Index]), _modelFix, 0f, () => { slot.Car.SetPositionAndRotation(_spots[slot.Index], ParkedRot); Solid(slot.Car.gameObject); Parked(slot); });
                    return;   // only one arrival per check
                }
            }
            else
            {
                // knocking-off: everybody walks to his car; the last car in leaves first (the front row blocks the deep one)
                foreach (var sl in _slots)
                    if (sl.Worker != null && sl.Car != null && !sl.Worker.GoingHome) sl.Worker.GoHome(Beside(sl.Car));
                for (int i = _slots.Count - 1; i >= 0; i--)
                {
                    var sl = _slots[i];
                    if (sl.Away || sl.Car == null) continue;
                    if (sl.Worker != null) return;   // still on his way to this car
                    Leave(sl);
                    return;
                }
            }
        }

        /// <summary>Backs the slot's car out and drives it home through the door; the bay is free when it is gone.</summary>
        void Leave(Slot sl)
        {
            var col = sl.Car.GetComponent<BoxCollider>();
            if (col != null) Destroy(col);
            var path = LeavePath(_spots[sl.Index], out float rev);
            sl.Car.gameObject.AddComponent<Drive>().Init(this, path, _modelFix, rev, () =>
            {
                if (sl.Car != null) Destroy(sl.Car.gameObject);
                sl.Car = null;
                sl.Away = true;
            });
        }

        Quaternion ParkedRot => Quaternion.Euler(0, 90f, 0) * _modelFix;   // nose to the wall (+X)

        Transform NewCar(int i)
        {
            var go = Instantiate(_prefab, transform);
            go.name = "StaffCar";
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.materials;
                foreach (var m in mats)
                    if (m.name.StartsWith("Car_Paint")) { m.SetColor("_BaseColor", Paint[(i * 3 + 1) % Paint.Length]); m.SetFloat("_Smoothness", 0.62f); }
                r.materials = mats;
            }
            return go.transform;
        }

        /// <summary>Driver side of a parked car, on the ground.</summary>
        Vector3 Beside(Transform car)
        {
            var p = car.position - car.rotation * Quaternion.Inverse(_modelFix) * Vector3.right * 1.5f;
            p.y = _s.Field.SampleHeight(p.x, p.z);
            return p;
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
            return Spline(ctrl);
        }

        /// <summary>Catmull-Rom through the control points, sampled every ~0.5 m, on the ground.</summary>
        List<Vector3> Spline(List<Vector3> ctrl)
        {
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
            var last = ctrl[ctrl.Count - 1];
            last.y = _s.Field.SampleHeight(last.x, last.z);
            pts.Add(last);
            return pts;
        }

        /// <summary>A parked car brings a worker (the first three bays): they get out on the driver side and start their rounds.</summary>
        void Parked(Slot sl)
        {
            if (_workerPrefab == null || sl.Index >= MaxWorkers || sl.Worker != null || sl.Car == null) return;
            var go = Instantiate(_workerPrefab, transform);
            go.name = "Worker";
            var w = go.AddComponent<Walker>();
            w.Init(this, Beside(sl.Car), sl.Index);
            sl.Worker = w;
        }

        /// <summary>A worker reached his car at knocking-off time: he gets in (gone), the car can leave.</summary>
        internal void WorkerHome(Walker w)
        {
            foreach (var sl in _slots) if (sl.Worker == w) sl.Worker = null;
            Destroy(w.gameObject);
            _check = Mathf.Min(_check, 1.2f);   // the car pulls out soon after
        }

        /// <summary>Backing out of the bay (straight, then the tail swings towards the back of the hall so the nose
        /// ends up facing the front wall), then forward to the lane along the front wall and out of the door.</summary>
        List<Vector3> LeavePath(Vector3 spot, out float reverseLen)
        {
            float front = HallView.X1 - 4.6f - _half.z - 2f * _half.z - 0.5f;   // front-row centre
            var p1 = new Vector3(front - 1.2f, 0, spot.z);
            var back = new List<Vector3> { spot, p1, p1 + new Vector3(-2.4f, 0, 1.1f), p1 + new Vector3(-3.4f, 0, 3.6f) };
            var pts = Spline(back);
            reverseLen = 0f;
            for (int i = 1; i < pts.Count; i++) reverseLen += Vector3.Distance(pts[i - 1], pts[i]);
            var e = back[back.Count - 1];
            float lane = HallView.Z0 + 2.4f;
            var fwd = new List<Vector3>
            {
                e, e + new Vector3(-0.4f, 0, -3f), new Vector3(e.x - 6f, 0, lane), new Vector3(9f, 0, lane),
                new Vector3(3f, 0, HallView.Z0 - 6f), new Vector3(3f, 0, HallView.Z0 - 22f),
            };
            var f = Spline(fwd);
            f.RemoveAt(0);
            pts.AddRange(f);
            return pts;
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
            Transform _head, _armL, _armR, _legL, _legR, _torso, _clip, _shovel;
            enum Job { Foreman, Shoveller, Walker }
            Job _job;
            float _work;            // activity clock while standing
            bool _plunged;
            Quaternion _shR = Quaternion.identity;
            Quaternion _hR, _aLR, _aRR, _lLR, _lRR, _tR;
            Vector3 _target, _focus, _dir = Vector3.forward;
            float _wait, _phase, _speed, _look, _torsoY, _point;
            System.Random _rng;
            public bool GoingHome { get; private set; }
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
                        case "Clipboard": _clip = t; break;
                        case "Shovel": _shovel = t; break;
                    }
                }
                // head and arms ride on the torso (bob, lean); rest rotations re-read in the new parent
                if (_torso != null)
                {
                    if (_head != null) { _head.SetParent(_torso, true); _hR = _head.localRotation; }
                    if (_armL != null) { _armL.SetParent(_torso, true); _aLR = _armL.localRotation; }
                    if (_armR != null) { _armR.SetParent(_torso, true); _aRR = _armR.localRotation; }
                }
                // one job per worker: the foreman checks his clipboard, the next one shovels, the third just does rounds
                _job = (Job)(seed % 3);
                if (_clip != null) { if (_job == Job.Foreman && _armL != null) _clip.SetParent(_armL, true); else _clip.gameObject.SetActive(false); }
                if (_shovel != null) { if (_job == Job.Shoveller && _armR != null) { _shovel.SetParent(_armR, true); _shR = _shovel.localRotation; } else _shovel.gameObject.SetActive(false); }
                var col = gameObject.AddComponent<CapsuleCollider>();   // solid like everything physical
                col.center = Vector3.up * 0.9f; col.height = 1.8f; col.radius = 0.28f;
            }

            /// <summary>Knocking-off: straight to the car (cutting across is fine at that hour).</summary>
            public void GoHome(Vector3 car)
            {
                GoingHome = true;
                _target = car;
                _wait = 0f;
                _point = 0f;
            }

            void Update()
            {
                float dt = Time.deltaTime;
                var to = _target - transform.position; to.y = 0;
                if (GoingHome && to.magnitude < 0.4f) { _o.WorkerHome(this); return; }
                bool walking = to.magnitude > 0.15f && _wait <= 0f;
                float want = walking ? (GoingHome ? 1.75f : 1.35f) : 0f;   // knocking-off: a brisker step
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
                    if (to.magnitude < 0.3f && !GoingHome)
                    {
                        _wait = Mathf.Lerp(3f, 9f, (float)_rng.NextDouble());
                        _look = (float)_rng.NextDouble() * 120f - 60f;
                        _point = _job != Job.Shoveller && _rng.NextDouble() < 0.45 ? Mathf.Min(_wait - 0.5f, 2.2f) : 0f;   // sometimes points at what he came for
                        _work = 0f;
                        if (_job == Job.Shoveller) _wait += 4f;   // shovelling takes a while
                    }
                }
                else if (_wait > 0f)
                {
                    _wait -= dt;
                    _work += dt;
                    _point = Mathf.Max(0f, _point - dt);
                    // turn to face what he came for (silo, container, cars …)
                    var f = _focus - transform.position; f.y = 0;
                    if (f.sqrMagnitude > 0.5f) _dir = Vector3.Slerp(_dir, f.normalized, 1f - Mathf.Exp(-dt * 2.5f));
                    if (_wait <= 0f && !_o.NextSpot(transform.position, _rng, out _target, out _focus)) _wait = 2f;
                }
                transform.rotation = Quaternion.LookRotation(_dir) * Face;
                // walk cycle: stride with the speed, arms opposite the legs, a little bob; standing: look around
                _phase += dt * _speed * 4.6f;
                float k = Mathf.Clamp01(_speed / 1.35f), sw = Mathf.Sin(_phase);   // (k stays 1 at the brisker pace)
                if (_legL != null) _legL.localRotation = _lLR * Quaternion.Euler(sw * 30f * k, 0, 0);
                if (_legR != null) _legR.localRotation = _lRR * Quaternion.Euler(-sw * 30f * k, 0, 0);
                float still = 1f - k;
                // activity while standing (eases in after a moment): foreman reads and writes, shoveller digs
                float act = still * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_work - 0.6f) / 0.8f)) * (_wait > 0.6f ? 1f : Mathf.Clamp01(_wait / 0.6f));
                float armL = -sw * 22f * k, armR = sw * 22f * k, lean = 0f, nod = 0f, rollR = -4f, shovelTilt = 0f;
                if (_job == Job.Foreman)
                {
                    armL += 55f * act;                                                  // board up in front of the chest
                    float write = Mathf.PingPong(_work * 0.35f, 1f) > 0.55f ? 1f : 0f;   // now and then the pen hand comes over
                    armR += (48f + Mathf.Sin(_work * 9f) * 3f) * act * write;
                    rollR += 14f * act * write;
                    nod = 24f * act;
                }
                else if (_job == Job.Shoveller)
                {
                    // dig cycle (1.8 s): reach down + plunge, lift, toss to the side
                    float c = (_work * 0.55f) % 1f;
                    float down = c < 0.4f ? Mathf.SmoothStep(0f, 1f, c / 0.4f) : c < 0.6f ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (c - 0.6f) / 0.4f);
                    // the blade goes into the ground in front: lean in, arms forward, shaft tilted back in the hands
                    armR += (18f + 16f * down) * act;
                    armL += (45f + 20f * down) * act;
                    lean = (10f + 22f * down) * act;
                    nod = 14f * down * act;
                    shovelTilt = (-8f + 38f * down) * act;   // plunged: blade out in front in the ground; lifted: tipped back with its load
                    if (act > 0.5f && c > 0.38f && !_plunged)
                    {
                        _plunged = true;
                        var fx = _o.Fx;
                        if (fx != null)
                        {
                            var at = transform.position + transform.rotation * Face * Vector3.forward * 0.55f;
                            at.y = _o._s.Field.SampleHeight(at.x, at.z) + 0.08f;
                            fx.Dust(at, 0.35f, new Color(0.62f, 0.55f, 0.45f, 0.55f), 4);
                        }
                    }
                    if (c < 0.3f) _plunged = false;
                }
                // pointing: the right arm comes up to the front and holds (eased in and out)
                float pt = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_point / 0.4f)) * still;
                if (_armL != null) _armL.localRotation = _aLR * Quaternion.Euler(armL, 0, 4f - 14f * (_job == Job.Shoveller ? act : 0f));
                if (_shovel != null && _shovel.gameObject.activeSelf) _shovel.localRotation = _shR * Quaternion.Euler(shovelTilt, 0, 0);
                if (_armR != null) _armR.localRotation = _aRR * Quaternion.Euler(armR + 75f * pt, 0, rollR);
                if (_torso != null)
                {
                    var lp = _torso.localPosition; lp.y = _torsoY + Mathf.Abs(Mathf.Cos(_phase)) * 0.03f * k; _torso.localPosition = lp;
                    _torso.localRotation = _tR * Quaternion.Euler(-lean, sw * 4f * k, 0);   // +X tips an upright part backwards
                }
                if (_head != null)
                {
                    float look = still * (1f - act) * Mathf.Sin(Time.time * 0.6f + _look) * 35f;
                    _head.localRotation = _hR * Quaternion.Euler(-nod, look, 0);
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
            bool _snapDir;
            Quaternion _fix;
            Vector3 _lastDir;
            Light _beam;
            float _rev;               // the first metres are driven backwards (backing out of a bay)
            System.Action _done;

            public void Init(StaffCars owner, List<Vector3> pts, Quaternion fix, float reverseLen, System.Action done)
            {
                _owner = owner; _pts = pts; _fix = fix; _rev = reverseLen; _done = done;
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
                if (_s < _rev) target = Mathf.Min(2.2f, Mathf.Max(0.5f, (_rev - _s) * 0.8f));   // backing: slow, stops at the turn
                bool backing = _s < _rev;
                // stops for the player standing in front (and waits until the way is clear)
                var pl = _owner._player;
                if (pl != null)
                {
                    var to = pl.position - transform.position; to.y = 0;
                    if (to.magnitude < _owner._half.z + 2.6f + _speed * 0.6f && Vector3.Dot(to.normalized, _lastDir) > 0.45f) target = 0f;
                    if (backing && to.magnitude < _owner._half.z + 1.8f && Vector3.Dot(to.normalized, _lastDir) > 0.3f) target = 0f;
                }
                _speed = Mathf.MoveTowards(_speed, target, Time.deltaTime * (target < _speed ? 6f : 3f));
                float before = _s;
                _s += _speed * Time.deltaTime;
                if (before < _rev && _s >= _rev) _snapDir = true;   // gear change: the travel direction flips
                if (_s >= total)
                {
                    _s = total;
                    Place();
                    if (_beam != null) Destroy(_beam.gameObject);
                    Destroy(this);
                    _done?.Invoke();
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
                if (_snapDir) { _lastDir = d; _snapDir = false; }
                float turn = Vector3.SignedAngle(_lastDir, d, Vector3.up);
                _lastDir = Vector3.Slerp(_lastDir, d, 0.25f);
                float roll = Mathf.Clamp(-turn * _speed * 0.6f, -3f, 3f);
                var nose = _s < _rev ? -_lastDir : _lastDir;   // backing: the nose points against the travel direction
                transform.SetPositionAndRotation(p, Quaternion.LookRotation(nose) * Quaternion.Euler(0, 0, roll) * _fix);
                if (_beam != null) _beam.transform.SetPositionAndRotation(p + Vector3.up * 0.7f + nose * 2.2f, Quaternion.LookRotation(nose + Vector3.down * 0.12f));
            }
        }
    }
}
