using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>Radlader: drives from the bunker to the gravel, scoops, reverses, drives back and dumps.</summary>
    public sealed class LoaderRig : MachineRig
    {
        readonly Transform _body, _arm, _bucket;
        readonly Transform[] _wheels;
        readonly Vector3 _home, _oArm, _oBucketFromArm, _fwd, _right, _dump;
        readonly Vector3[] _oW;
        readonly Quaternion _rBody, _rArm, _rBucket;
        readonly Quaternion[] _rW;
        readonly float _sgn, _reach;

        enum Ph { Idle, ToTarget, Scoop, BackOut, ToBin, Dump, BackOff }
        Ph _ph = Ph.Idle;
        Vector3 _pos, _goal;            // root space, ground level
        float _heading, _lift, _curl, _spin, _t, _wait;

        public override bool Curl => true;
        public override float FxScale => 2.2f;

        public LoaderRig(Transform root) : base(root)
        {
            _body = Find(root, "Body");
            _arm = Find(root, "LiftArm");
            _bucket = Find(root, "Bucket");
            _wheels = new Transform[4];
            _oW = new Vector3[4];
            _rW = new Quaternion[4];
            _home = P(_body); _home.y = 0;
            _rBody = R(_body); _rArm = R(_arm); _rBucket = R(_bucket);
            _oArm = P(_arm) - P(_body);
            _oBucketFromArm = P(_bucket) - P(_arm);
            _fwd = Flat(P(_bucket) - P(_body)).normalized;
            _right = Vector3.Cross(Vector3.up, _fwd);
            _sgn = Vector3.Dot(Quaternion.AngleAxis(10, _right) * _fwd, Vector3.up) > 0 ? 1f : -1f;
            _reach = Flat(P(_bucket) - P(_body)).magnitude + 0.9f;
            for (int i = 0; i < 4; i++)
            {
                _wheels[i] = Find(root, "Wheel" + i);
                _oW[i] = P(_wheels[i]) - P(_body);
                _rW[i] = R(_wheels[i]);
            }
            // dump spot: in front of the bunker, facing it
            var toHome = Flat(_home - Bin).normalized;
            _dump = Flat(Bin) + toHome * (_reach + 0.6f);
            _pos = _dump;
            _heading = Heading(-toHome);
            Pose();
        }

        float Heading(Vector3 dir) => Vector3.SignedAngle(_fwd, Flat(dir), Vector3.up);
        Vector3 Facing => Quaternion.AngleAxis(_heading, Vector3.up) * _fwd;

        /// <summary>Drives towards _goal (forward or reverse). Returns true when arrived.</summary>
        bool Drive(float dt, bool reverse, float speed = 3.2f)
        {
            var d = Flat(_goal - _pos);
            float dist = d.magnitude;
            if (dist < 0.05f) return true;
            float step = Mathf.Min(dist, speed * dt);
            var dir = d / dist;
            float want = Heading(reverse ? -dir : dir);
            _heading = Mathf.MoveTowardsAngle(_heading, want, 110f * dt);
            _pos += dir * step;
            _spin += (reverse ? -step : step) / 0.62f * Mathf.Rad2Deg;
            return dist - step < 0.05f;
        }

        public override void Tick(float dt)
        {
            dt *= Speed;
            _t += dt;
            switch (_ph)
            {
                case Ph.Idle:
                    _lift = Mathf.MoveTowards(_lift, 0, 30 * dt);
                    _wait -= dt;
                    if (_wait <= 0) Begin();
                    break;
                case Ph.ToTarget:
                    _lift = Mathf.MoveTowards(_lift, -8f, 25 * dt);
                    _curl = Mathf.MoveTowards(_curl, -5f, 40 * dt);
                    if (Drive(dt, false)) { _ph = Ph.Scoop; _t = 0; _goal = _pos + Facing * 0.6f; RaiseGrabbed(Root.TransformPoint(Tip)); }
                    break;
                case Ph.Scoop:
                    Drive(dt, false, 0.8f);
                    _curl = Mathf.MoveTowards(_curl, 45f, 70 * dt);
                    _lift = Mathf.MoveTowards(_lift, 8f, 20 * dt);
                    if (_t > 0.9f) { _ph = Ph.BackOut; _goal = _pos - Facing * 3f; }
                    break;
                case Ph.BackOut:
                    _lift = Mathf.MoveTowards(_lift, 12f, 20 * dt);
                    if (Drive(dt, true)) { _ph = Ph.ToBin; _goal = _dump; }
                    break;
                case Ph.ToBin:
                    _lift = Mathf.MoveTowards(_lift, 42f, 22 * dt);
                    if (Drive(dt, false))
                    {
                        _heading = Mathf.MoveTowardsAngle(_heading, Heading(Bin - _pos), 90 * dt);
                        if (Mathf.Abs(Mathf.DeltaAngle(_heading, Heading(Bin - _pos))) < 2f && _lift > 40f) { _ph = Ph.Dump; _t = 0; }
                    }
                    break;
                case Ph.Dump:
                    _curl = Mathf.MoveTowards(_curl, -55f, 110 * dt);
                    if (_t > 0.45f && _t - dt <= 0.45f) RaiseDropped(BinWorld);
                    if (_t > 1.1f) { _ph = Ph.BackOff; _goal = _pos - Facing * 1.2f; }
                    break;
                case Ph.BackOff:
                    _curl = Mathf.MoveTowards(_curl, 0, 60 * dt);
                    if (Drive(dt, true, 2f)) Begin();
                    break;
            }
            Pose();
        }

        void Begin()
        {
            var w = NextTarget?.Invoke();
            if (w == null) { _ph = Ph.Idle; _wait = 1.5f; return; }
            var t = Flat(Root.InverseTransformPoint(w.Value));
            var from = Flat(_pos);
            var dir = (t - from).sqrMagnitude > 0.01f ? (t - from).normalized : Facing;
            _goal = t - dir * _reach;
            _ph = Ph.ToTarget;
        }

        void Pose()
        {
            var w = Root.TransformPoint(_pos);
            float y = Ground != null ? Ground(w.x, w.z) - Root.position.y : 0;
            var p = new Vector3(_pos.x, y, _pos.z);
            var hq = Quaternion.AngleAxis(_heading, Vector3.up);
            Set(_body, p + hq * Vector3.zero, hq * _rBody);
            var lq = Quaternion.AngleAxis(_sgn * _lift, _right);
            var armPos = p + hq * _oArm;
            Set(_arm, armPos, hq * lq * _rArm);
            var bucketPos = armPos + hq * lq * _oBucketFromArm;
            Set(_bucket, bucketPos, hq * lq * Quaternion.AngleAxis(_sgn * _curl, _right) * _rBucket);
            for (int i = 0; i < 4; i++)
                Set(_wheels[i], p + hq * _oW[i], hq * Quaternion.AngleAxis(_spin, _right) * _rW[i]);
            Tip = bucketPos + hq * _fwd * 0.6f;
        }
    }

    /// <summary>Seilbagger: swings, casts the bucket out, drags it through the gravel, hoists, swings to the bunker, dumps.</summary>
    public sealed class DragRig : MachineRig
    {
        readonly Transform _turret, _bucket;
        readonly Vector3 _pT, _pTip, _pFair, _fwd, _right;
        readonly Quaternion _rT, _rB;
        readonly LineRenderer _hoist, _drag;
        enum Ph { Idle, SwingOut, Cast, Drag, Hoist, SwingBack, Dump }
        Ph _ph = Ph.Idle;
        Vector3 _b, _from, _to;          // bucket, root space
        float _yaw, _yawGoal, _t, _tilt, _wait;

        public override bool Curl => true;
        public override float FxScale => 3f;

        public DragRig(Transform root, Material ropeMat) : base(root)
        {
            _turret = Find(root, "Turret");
            _bucket = Find(root, "Bucket");
            _pT = P(_turret); _rT = R(_turret); _rB = R(_bucket);
            _pTip = P(Find(root, "BoomTip"));
            _pFair = P(Find(root, "Fairlead"));
            _fwd = Flat(_pTip - _pT).normalized;
            _right = Vector3.Cross(Vector3.up, _fwd);
            _hoist = Rope(root, ropeMat);
            _drag = Rope(root, ropeMat);
            _b = Bin + Vector3.up * 1.8f;
            _yaw = _yawGoal = Vector3.SignedAngle(_fwd, Flat(Bin - _pT), Vector3.up);
            Pose();
        }

        static LineRenderer Rope(Transform root, Material m)
        {
            var go = new GameObject("Rope");
            go.transform.SetParent(root, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.widthMultiplier = 0.05f;
            lr.sharedMaterial = m;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return lr;
        }

        Vector3 Rot(Vector3 p) => _pT + Quaternion.AngleAxis(_yaw, Vector3.up) * (p - _pT);
        Vector3 UnderTip => Rot(_pTip) + Vector3.down * 3.2f;

        public override void Tick(float dt)
        {
            dt *= Speed;
            _t += dt;
            float k(float dur) => Mathf.Clamp01(_t / dur);
            switch (_ph)
            {
                case Ph.Idle:
                    _wait -= dt;
                    _b = Vector3.Lerp(_b, UnderTip, dt * 2);
                    if (_wait <= 0) Begin();
                    break;
                case Ph.SwingOut:
                    _yaw = Mathf.MoveTowardsAngle(_yaw, _yawGoal, 28 * dt);
                    _b = Vector3.Lerp(_b, UnderTip, dt * 3);
                    if (Mathf.Abs(Mathf.DeltaAngle(_yaw, _yawGoal)) < 0.5f) { _ph = Ph.Cast; _t = 0; _from = _b; }
                    break;
                case Ph.Cast:
                    _b = Vector3.Lerp(_from, _to + Flat(_to - _pT).normalized * 1.5f, Smooth(k(1.4f))) + Vector3.up * Mathf.Sin(k(1.4f) * Mathf.PI) * 1.5f;
                    _tilt = Mathf.Lerp(0, 15, k(1.4f));
                    if (k(1.4f) >= 1) { _ph = Ph.Drag; _t = 0; _from = _b; RaiseGrabbed(Root.TransformPoint(_to)); }
                    break;
                case Ph.Drag:
                    _b = Vector3.Lerp(_from, _to - Flat(_to - _pT).normalized * 2f, Smooth(k(2.0f)));
                    if (_t % 0.5f < dt) RaiseGrabbed(Root.TransformPoint(_b));
                    if (k(2.0f) >= 1) { _ph = Ph.Hoist; _t = 0; _from = _b; }
                    break;
                case Ph.Hoist:
                    _b = Vector3.Lerp(_from, UnderTip + Vector3.up * 1.2f, Smooth(k(1.2f)));
                    _tilt = Mathf.Lerp(15, 0, k(1.2f));
                    if (k(1.2f) >= 1) { _ph = Ph.SwingBack; _yawGoal = Vector3.SignedAngle(_fwd, Flat(Bin - _pT), Vector3.up); _t = 0; _from = _b; }
                    break;
                case Ph.SwingBack:
                    _yaw = Mathf.MoveTowardsAngle(_yaw, _yawGoal, 28 * dt);
                    _b = Vector3.Lerp(_b, Bin + Vector3.up * 1.6f, dt * 2.5f);
                    if (Mathf.Abs(Mathf.DeltaAngle(_yaw, _yawGoal)) < 0.5f && (_b - (Bin + Vector3.up * 1.6f)).magnitude < 0.2f) { _ph = Ph.Dump; _t = 0; }
                    break;
                case Ph.Dump:
                    _tilt = Mathf.Lerp(0, -95, Smooth(k(0.6f)));
                    if (_t >= 0.4f && _t - dt < 0.4f) RaiseDropped(BinWorld);
                    if (_t > 1.3f) { _tilt = 0; Begin(); }
                    break;
            }
            Pose();
        }

        void Begin()
        {
            var w = NextTarget?.Invoke();
            if (w == null) { _ph = Ph.Idle; _wait = 1.5f; return; }
            _to = Root.InverseTransformPoint(w.Value);
            _yawGoal = Vector3.SignedAngle(_fwd, Flat(_to - _pT), Vector3.up);
            _ph = Ph.SwingOut;
            _t = 0;
        }

        void Pose()
        {
            var yq = Quaternion.AngleAxis(_yaw, Vector3.up);
            Set(_turret, _pT, yq * _rT);
            var dir = Flat(_b - _pT);
            float by = dir.sqrMagnitude > 0.01f ? Vector3.SignedAngle(_fwd, dir, Vector3.up) : _yaw;
            var bq = Quaternion.AngleAxis(by, Vector3.up);
            Set(_bucket, _b, bq * Quaternion.AngleAxis(_tilt, bq * _right) * _rB);
            Tip = _b;
            _hoist.SetPosition(0, Root.TransformPoint(Rot(_pTip)));
            _hoist.SetPosition(1, Root.TransformPoint(_b + Vector3.up * 0.4f));
            _drag.SetPosition(0, Root.TransformPoint(Rot(_pFair)));
            _drag.SetPosition(1, Root.TransformPoint(_b + Vector3.down * 0.3f));
        }
    }

    /// <summary>Schaufelradbagger: slews towards the gravel, lowers the boom until the wheel touches it, wheel spins.</summary>
    public sealed class WheelRig : MachineRig
    {
        readonly Transform _turret, _boom, _wheel;
        readonly Vector3 _pT, _pB, _pW, _fwd, _right;
        readonly Quaternion _rT, _rB, _rW;
        readonly float _len, _radius, _sgn;
        Vector3 _target;
        bool _has;
        float _yaw, _pitch, _spin, _t, _sweep, _grabT, _dropT, _retarget;

        public override bool Curl => true;
        public override float FxScale => 2.5f;

        public WheelRig(Transform root) : base(root)
        {
            _turret = Find(root, "Turret");
            _boom = Find(root, "Boom");
            _wheel = Find(root, "Wheel");
            _pT = P(_turret); _pB = P(_boom); _pW = P(_wheel);
            _rT = R(_turret); _rB = R(_boom); _rW = R(_wheel);
            _fwd = Flat(_pW - _pB).normalized;
            _right = Vector3.Cross(Vector3.up, _fwd);
            _len = (_pW - _pB).magnitude;
            var r = _wheel.GetComponentInChildren<Renderer>();
            _radius = r != null ? r.bounds.extents.y : 2f;
            _sgn = Vector3.Dot(Quaternion.AngleAxis(10, _right) * _fwd, Vector3.up) > 0 ? 1f : -1f;
            Pose();
        }

        public override void Tick(float dt)
        {
            dt *= Speed;
            _t += dt;
            _retarget -= dt;
            if (_retarget <= 0)
            {
                _retarget = 2.5f;
                var w = NextTarget?.Invoke();
                _has = w != null;
                if (_has) _target = Root.InverseTransformPoint(w.Value);
            }
            float goalYaw = _yaw, goalPitch = 12f;
            if (_has)
            {
                _sweep += dt;
                goalYaw = Vector3.SignedAngle(_fwd, Flat(_target - _pT), Vector3.up) + Mathf.Sin(_sweep * 0.6f) * 7f;
                float h = (_target.y + _radius * 0.8f - _pB.y) / _len;
                goalPitch = Mathf.Asin(Mathf.Clamp(h, -0.9f, 0.9f)) * Mathf.Rad2Deg;
                _spin += 70f * dt;
                _grabT -= dt; _dropT -= dt;
                if (_grabT <= 0) { _grabT = 0.45f; RaiseGrabbed(Root.TransformPoint(Tip)); }
                if (_dropT <= 0) { _dropT = 2.2f; RaiseDropped(BinWorld); }
            }
            _yaw = Mathf.MoveTowardsAngle(_yaw, goalYaw, 12f * dt);
            _pitch = Mathf.MoveTowards(_pitch, goalPitch, 8f * dt);
            Pose();
        }

        void Pose()
        {
            var yq = Quaternion.AngleAxis(_yaw, Vector3.up);
            Set(_turret, _pT, yq * _rT);
            var pq = Quaternion.AngleAxis(_sgn * _pitch, _right);
            var boomPos = _pT + yq * (_pB - _pT);
            Set(_boom, boomPos, yq * pq * _rB);
            var hub = boomPos + yq * pq * (_pW - _pB);
            Set(_wheel, hub, yq * pq * Quaternion.AngleAxis(_spin, _right) * _rW);
            Tip = hub + Vector3.down * _radius * 0.9f + yq * _fwd * 0.5f;
        }
    }

    /// <summary>Sprengstelle: the rig drills (mast shakes), counts down and blasts the gravel at the target.</summary>
    public sealed class BlastRig : MachineRig
    {
        readonly Transform _mast;
        readonly Vector3 _pM;
        readonly Quaternion _rM;
        float _t, _phaseT;
        int _ph;
        Vector3 _target;

        public override bool Curl => true;
        public override bool Explosive => true;
        public override float FxScale => 4f;
        public override bool DropFlyers => false;

        public BlastRig(Transform root) : base(root)
        {
            _mast = Find(root, "Mast");
            _pM = P(_mast);
            _rM = R(_mast);
            Tip = _pM;
        }

        public override void Tick(float dt)
        {
            dt *= Speed;
            _t += dt;
            _phaseT += dt;
            float shake = 0;
            switch (_ph)
            {
                case 0:   // wait for gravel
                    if (_phaseT > 1f)
                    {
                        var w = NextTarget?.Invoke();
                        _phaseT = 0;
                        if (w != null) { _target = Root.InverseTransformPoint(w.Value); _ph = 1; }
                    }
                    break;
                case 1:   // drilling
                    shake = 0.6f;
                    if (_phaseT % 0.4f < dt) RaiseGrabbedSmall();
                    if (_phaseT > 3.2f) { _ph = 2; _phaseT = 0; }
                    break;
                case 2:   // countdown
                    if (_phaseT > 1.2f) { Tip = _target; RaiseGrabbed(Root.TransformPoint(_target)); RaiseDropped(BinWorld); _ph = 0; _phaseT = 0; }
                    break;
            }
            float j = shake * Mathf.Sin(_t * 47f);
            Set(_mast, _pM + Vector3.up * 0.03f * j, Quaternion.Euler(j * 0.6f, 0, j * 0.4f) * _rM);
        }

        void RaiseGrabbedSmall() => RaiseDrilling(Root.TransformPoint(_pM + Vector3.down * 1.2f));
    }

    /// <summary>Abbau-Laser: aims turret and barrel at the gravel and burns it away with a flickering beam.</summary>
    public sealed class LaserRig : MachineRig
    {
        readonly Transform _turret, _barrel;
        readonly Vector3 _pT, _pB, _pMuzzle, _fwd, _right;
        readonly Quaternion _rT, _rB;
        readonly float _sgn;
        readonly LineRenderer _beam;
        Vector3 _target;
        bool _has;
        float _yaw, _pitch, _t, _grabT, _dropT, _retarget, _on;

        public override bool Vacuum => true;      // pebbles fly straight into the collector
        public override float FxScale => 1.6f;

        public LaserRig(Transform root, Material laserMat) : base(root)
        {
            _turret = Find(root, "Turret");
            _barrel = Find(root, "Barrel");
            _pT = P(_turret); _pB = P(_barrel); _rT = R(_turret); _rB = R(_barrel);
            _pMuzzle = P(Find(root, "Muzzle"));
            _fwd = Flat(_pMuzzle - _pB).normalized;
            _right = Vector3.Cross(Vector3.up, _fwd);
            _sgn = Vector3.Dot(Quaternion.AngleAxis(10, _right) * _fwd, Vector3.up) > 0 ? 1f : -1f;
            var go = new GameObject("Beam");
            go.transform.SetParent(root, false);
            _beam = go.AddComponent<LineRenderer>();
            _beam.useWorldSpace = true;
            _beam.positionCount = 2;
            _beam.sharedMaterial = laserMat;
            _beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _beam.enabled = false;
            Pose();
        }

        public override void Tick(float dt)
        {
            dt *= Speed;
            _t += dt;
            _retarget -= dt;
            if (_retarget <= 0)
            {
                _retarget = 1.5f;
                var w = NextTarget?.Invoke();
                _has = w != null;
                if (_has) _target = Root.InverseTransformPoint(w.Value);
            }
            var aim = _target + new Vector3(Mathf.Sin(_t * 3.1f), 0, Mathf.Cos(_t * 2.3f)) * 0.35f;
            if (_has)
            {
                var muz = _pT + Quaternion.AngleAxis(_yaw, Vector3.up) * (_pB - _pT);
                var d = aim - muz;
                float goalYaw = Vector3.SignedAngle(_fwd, Flat(d), Vector3.up);
                float goalPitch = Mathf.Atan2(d.y, Flat(d).magnitude) * Mathf.Rad2Deg;
                _yaw = Mathf.MoveTowardsAngle(_yaw, goalYaw, 90 * dt);
                _pitch = Mathf.MoveTowards(_pitch, goalPitch, 60 * dt);
                bool aimed = Mathf.Abs(Mathf.DeltaAngle(_yaw, goalYaw)) < 3f;
                _on = Mathf.MoveTowards(_on, aimed ? 1 : 0, dt * 4);
                if (_on > 0.9f)
                {
                    _grabT -= dt; _dropT -= dt;
                    if (_grabT <= 0) { _grabT = 0.22f; RaiseGrabbed(Root.TransformPoint(aim)); }
                    if (_dropT <= 0) { _dropT = 1.6f; RaiseDropped(BinWorld); }
                }
            }
            else _on = Mathf.MoveTowards(_on, 0, dt * 4);
            Pose();
            _beam.enabled = _on > 0.05f;
            if (_beam.enabled)
            {
                _beam.SetPosition(0, Root.TransformPoint(Tip));
                _beam.SetPosition(1, Root.TransformPoint(aim));
                _beam.widthMultiplier = _on * (0.2f + 0.06f * Mathf.Sin(_t * 40f));
            }
        }

        void Pose()
        {
            var yq = Quaternion.AngleAxis(_yaw, Vector3.up);
            Set(_turret, _pT, yq * _rT);
            var pq = Quaternion.AngleAxis(_sgn * _pitch, _right);
            var bp = _pT + yq * (_pB - _pT);
            Set(_barrel, bp, yq * pq * _rB);
            Tip = bp + yq * pq * (_pMuzzle - _pB);
        }
    }
}
