using System;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// Animates the grabber arm (tools/blender/build_machines.py): turret yaw + two-bone IK (boom, stick) so the claw
    /// tip reaches a point, head stays level, three fingers open/close. Cycle: reach -> grab -> lift to bin -> drop.
    /// All rest values are read from the imported parts, so FBX axis conversions do not matter.
    /// </summary>
    public sealed class ArmRig
    {
        readonly Transform _root, _turret, _boom, _stick, _head;
        readonly Transform[] _fingers;
        readonly Vector3 _pT, _pB, _pS, _pH, _tipOff, _bin, _fwd, _f1, _f2;
        readonly Quaternion _rT, _rB, _rS, _rH;
        readonly Vector3[] _pF, _tanF;
        readonly Quaternion[] _rF;
        readonly float _l1, _l2, _openSign;
        readonly int _fingerCount;
        readonly Vector3 _right;
        /// <summary>Suction pipe: stays at the gravel and sucks (no lift/drop trip).</summary>
        public readonly bool Vacuum;
        /// <summary>Excavator bucket: the head curls instead of hanging level.</summary>
        public readonly bool Curl;
        readonly GameObject _load;

        enum Phase { Idle, Reach, Grab, Lift, Drop }
        Phase _phase = Phase.Idle;
        Vector3 _tip, _from, _to;     // claw tip, root space
        float _t, _dur, _arc, _open = 1f, _yaw, _idleT, _suckT;

        /// <summary>Asks for the next dig point (world space); null = nothing in reach.</summary>
        public Func<Vector3?> NextTarget;
        public event Action<Vector3> Grabbed;   // world point
        public event Action<Vector3> Dropped;   // world point (bin)
        public float Speed = 1f;

        public static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
            {
                var r = Find(c, name);
                if (r != null) return r;
            }
            return null;
        }

        public static bool IsArm(Transform root) => Find(root, "Boom") != null && Find(root, "Stick") != null;

        public ArmRig(Transform root, Mesh[] pebbleMeshes, Material pebbleMat)
        {
            _root = root;
            _turret = Find(root, "Turret");
            _boom = Find(root, "Boom");
            _stick = Find(root, "Stick");
            _head = Find(root, "Head");
            Vacuum = Find(root, "Vacuum") != null;
            Curl = Find(root, "Curl") != null;
            var fl = new System.Collections.Generic.List<Transform>();
            for (int i = 0; i < 6; i++) { var fi = Find(root, "Finger" + i); if (fi != null) fl.Add(fi); }
            _fingers = fl.ToArray();
            _fingerCount = _fingers.Length;
            Vector3 P(Transform t) => root.InverseTransformPoint(t.position);
            Quaternion R(Transform t) => Quaternion.Inverse(root.rotation) * t.rotation;
            _pT = P(_turret); _pB = P(_boom); _pS = P(_stick); _pH = P(_head);
            _rT = R(_turret); _rB = R(_boom); _rS = R(_stick); _rH = R(_head);
            var tip = Find(root, "ClawTip");
            var bin = Find(root, "BinPoint");
            _tipOff = (tip != null ? P(tip) : _pH + Vector3.down * 0.52f) - _pH;
            _bin = bin != null ? P(bin) : _pT + Vector3.back * 0.9f;
            _l1 = (_pS - _pB).magnitude;
            _l2 = (_pH - _pS).magnitude;
            _f1 = (_pS - _pB).normalized;
            _f2 = (_pH - _pS).normalized;
            var f = _pH - _pT; f.y = 0;
            _fwd = f.sqrMagnitude > 1e-4f ? f.normalized : Vector3.forward;
            _right = Vector3.Cross(Vector3.up, _fwd);
            _pF = new Vector3[_fingerCount]; _rF = new Quaternion[_fingerCount]; _tanF = new Vector3[_fingerCount];
            for (int i = 0; i < _fingerCount; i++)
            {
                _pF[i] = P(_fingers[i]);
                _rF[i] = R(_fingers[i]);
                var radial = _pF[i] - _pH; radial.y = 0;
                _tanF[i] = Vector3.Cross(Vector3.up, radial.normalized);
            }
            // which rotation sign swings a hanging finger outwards / tips the bucket mouth up
            if (_fingerCount > 0)
            {
                var rad0 = _pF[0] - _pH; rad0.y = 0;
                _openSign = Vector3.Dot(Quaternion.AngleAxis(10, _tanF[0]) * Vector3.down, rad0) > 0 ? 1f : -1f;
            }
            else _openSign = Vector3.Dot(Quaternion.AngleAxis(10, _right) * _fwd, Vector3.up) > 0 ? 1f : -1f;

            // a few pebbles held in the claw between grab and drop
            _load = new GameObject("Load");
            _load.transform.SetParent(_head, false);
            for (int i = 0; i < 3 && pebbleMeshes != null && pebbleMeshes.Length > 0 && !Vacuum; i++)
            {
                var p = new GameObject("P", typeof(MeshFilter), typeof(MeshRenderer));
                p.transform.SetParent(_load.transform, false);
                p.GetComponent<MeshFilter>().sharedMesh = pebbleMeshes[(i * 5) % pebbleMeshes.Length];
                p.GetComponent<MeshRenderer>().sharedMaterial = pebbleMat;
                p.transform.localScale = Vector3.one * 0.55f;
                p.transform.localRotation = Quaternion.Euler(i * 70, i * 40, 0);
                p.transform.position = _head.position + root.rotation * (_tipOff * 0.82f + new Vector3((i - 1) * 0.05f, 0.02f * i, 0.03f * (i % 2)));
            }
            _load.SetActive(false);

            _tip = _bin + Vector3.up * 0.25f;
            _yaw = Vector3.SignedAngle(_fwd, Flat(_bin - _pT), Vector3.up);
            Pose(_tip, 1f);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        static float Smooth(float x) => x * x * (3 - 2 * x);

        public void Tick(float dt)
        {
            dt *= Speed;
            _t += dt;
            float k = _dur > 0 ? Mathf.Clamp01(_t / _dur) : 1f;
            switch (_phase)
            {
                case Phase.Idle:
                    _idleT += dt;
                    _open = Mathf.MoveTowards(_open, 1f, dt * 4);
                    _tip = Vector3.Lerp(_tip, _bin + Vector3.up * (0.28f + 0.03f * Mathf.Sin(_idleT * 1.7f)), dt * 3f);
                    if (_t > 0.8f) TryStart();
                    break;
                case Phase.Reach:
                case Phase.Lift:
                    _tip = Vector3.Lerp(_from, _to, Smooth(k)) + Vector3.up * (_arc * Mathf.Sin(k * Mathf.PI));
                    if (k >= 1) Next(_phase == Phase.Reach ? Phase.Grab : Phase.Drop, _phase == Phase.Reach ? (Vacuum ? 1.6f : Curl ? 0.45f : 0.28f) : (Curl ? 0.45f : 0.22f));
                    break;
                case Phase.Grab:
                    if (Vacuum)
                    {
                        _tip = _to + new Vector3(Mathf.Sin(_t * 9f), 0, Mathf.Cos(_t * 7f)) * 0.04f;
                        _suckT -= dt;
                        if (_suckT <= 0) { _suckT = 0.3f; Grabbed?.Invoke(_root.TransformPoint(_to)); }
                        if (k >= 1) { Dropped?.Invoke(_root.TransformPoint(_bin)); TryStart(); }
                        break;
                    }
                    _open = 1f - Smooth(k);
                    _tip = _to + Vector3.down * 0.06f * Mathf.Sin(k * Mathf.PI);
                    if (k >= 1)
                    {
                        _load.SetActive(true);
                        Grabbed?.Invoke(_root.TransformPoint(_to));
                        _from = _tip;
                        _to = _bin + Vector3.up * 0.18f;
                        Next(Phase.Lift, 0.9f, 0.55f);
                    }
                    break;
                case Phase.Drop:
                    _open = Smooth(k);
                    if (k >= 0.4f && _load.activeSelf)
                    {
                        _load.SetActive(false);
                        Dropped?.Invoke(_root.TransformPoint(_bin));
                    }
                    if (k >= 1) TryStart();
                    break;
            }
            Pose(_tip, _open);
        }

        void Next(Phase p, float dur, float arc = 0f)
        {
            _phase = p;
            _t = 0;
            _dur = dur;
            _arc = arc;
        }

        void TryStart()
        {
            var w = NextTarget?.Invoke();
            if (w == null) { if (_phase != Phase.Idle) Next(Phase.Idle, 0); _t = 0; return; }
            _from = _tip;
            _to = _root.InverseTransformPoint(w.Value) + Vector3.up * 0.04f;
            float d = (Flat(_to - _from)).magnitude;
            Next(Phase.Reach, 0.6f + 0.25f * d, 0.35f);
        }

        /// <summary>Places all parts so the claw tip is at `tip` (root space), fingers open 0..1.</summary>
        void Pose(Vector3 tip, float open)
        {
            var wrist = tip - _tipOff;
            var h = Flat(wrist - _pT);
            if (h.sqrMagnitude > 0.0025f) _yaw = Mathf.LerpAngle(_yaw, Vector3.SignedAngle(_fwd, h, Vector3.up), 0.5f);
            var yq = Quaternion.AngleAxis(_yaw, Vector3.up);
            var w0 = _pT + Quaternion.Inverse(yq) * (wrist - _pT);
            var d = w0 - _pB;
            float dr = Vector3.Dot(d, _fwd), dh = d.y;
            float dist = Mathf.Clamp(Mathf.Sqrt(dr * dr + dh * dh), Mathf.Abs(_l1 - _l2) + 0.02f, _l1 + _l2 - 0.002f);
            float phi = Mathf.Atan2(dh, dr);
            float cosA = Mathf.Clamp((_l1 * _l1 + dist * dist - _l2 * _l2) / (2 * _l1 * dist), -1f, 1f);
            float t1 = phi + Mathf.Acos(cosA);   // elbow up
            var e = new Vector2(_l1 * Mathf.Cos(t1), _l1 * Mathf.Sin(t1));
            var wv = new Vector2(dist * Mathf.Cos(phi), dist * Mathf.Sin(phi)) - e;
            float t2 = Mathf.Atan2(wv.y, wv.x);
            var dir1 = _fwd * Mathf.Cos(t1) + Vector3.up * Mathf.Sin(t1);
            var dir2 = _fwd * Mathf.Cos(t2) + Vector3.up * Mathf.Sin(t2);
            var q1 = Quaternion.FromToRotation(_f1, dir1);
            var q2 = Quaternion.FromToRotation(_f2, dir2);

            var rr = _root.rotation;
            Set(_turret, _pT, yq * _rT);
            var boomPos = _pT + yq * (_pB - _pT);
            Set(_boom, boomPos, yq * q1 * _rB);
            var elbow = boomPos + yq * q1 * (_pS - _pB);
            Set(_stick, elbow, yq * q2 * _rS);
            var wr = elbow + yq * q2 * (_pH - _pS);
            // bucket: open = mouth tipped forward/down for digging and dumping, closed = curled up holding the load
            Set(_head, wr, Curl ? yq * Quaternion.AngleAxis(_openSign * Mathf.Lerp(55f, -25f, open), _right) * _rH : yq * _rH);
            for (int i = 0; i < _fingerCount; i++)
                Set(_fingers[i], wr + yq * (_pF[i] - _pH), yq * Quaternion.AngleAxis(_openSign * (open * 32f - 6f), _tanF[i]) * _rF[i]);

            void Set(Transform t, Vector3 p, Quaternion q)
            {
                t.position = _root.TransformPoint(p);
                t.rotation = rr * q;
            }
        }

        /// <summary>World position of the claw tip (for effects and tests).</summary>
        public Vector3 TipWorld => _root.TransformPoint(_tip);
        public Vector3 BinWorld => _root.TransformPoint(_bin);
        public bool Busy => _phase != Phase.Idle;
    }
}
