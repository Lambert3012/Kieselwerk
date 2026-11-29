using KW.Core;
using KW.Presentation.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KW.Presentation.World
{
    /// <summary>
    /// The yard's wheel loader can be driven (user: "everything you see can be used"): E gets in, W/S throttle,
    /// A/D steer, the camera sits in the cab, the big bucket scoops in front of the machine. Kinematic: follows the
    /// terrain height and slope, stops at obstacles and at the hall walls.
    /// </summary>
    public sealed class VehicleDrive : MonoBehaviour
    {
        public const float MaxSpeed = 8.5f, ReverseSpeed = 3.5f, TurnRate = 55f;

        Transform _veh;
        GameSession _s;
        FirstPersonController _player;
        Vector3 _fwdLocal;
        float _speed, _yaw, _halfLen, _halfWidth, _height;
        Transform _seat, _arms;
        Quaternion _armsRest;
        float _armAngle, _scoopT = -1;
        Collider[] _own;
        /// <summary>Arm angle that lifts the bucket (sign checked live against the model).</summary>
        public float LiftSign = -1f;
        /// <summary>Live check: hold the arms at this angle (NaN = normal).</summary>
        public float TestArmAngle = float.NaN;
        public bool Driving { get; private set; }
        /// <summary>Test/agent input added to the keyboard (live checks without key presses).</summary>
        public float TestThrottle, TestSteer;
        public string LastBlock = "";
        public Transform Vehicle => _veh;
        public float Speed => _speed;
        public float Yaw => _yaw;

        public void Init(Transform vehicle, GameSession s, FirstPersonController player)
        {
            _veh = vehicle;
            _s = s;
            _player = player;
            if (_veh == null) return;
            // the long axis of the model; the bucket end is the lower-heavy end, but we simply drive along the long axis
            var b = Bounds();
            var local = _veh.InverseTransformVector(b.size);
            _fwdLocal = Mathf.Abs(local.z) >= Mathf.Abs(local.x) ? Vector3.forward : Vector3.right;
            _halfLen = Mathf.Max(Mathf.Abs(local.x), Mathf.Abs(local.z)) * 0.5f;
            _halfWidth = Mathf.Min(Mathf.Abs(local.x), Mathf.Abs(local.z)) * 0.5f;
            _height = b.size.y;
            _own = _veh.GetComponentsInChildren<Collider>();
            foreach (var t in _veh.GetComponentsInChildren<Transform>()) if (t.name == "Arms") _arms = t;
            if (_arms != null) _armsRest = _arms.localRotation;
            _seat = new GameObject("Seat").transform;
            _seat.SetParent(_veh, false);
            PlaceSeat();
        }

        Bounds Bounds()
        {
            var rs = _veh.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>World forward of the machine (towards the bucket, set by FlipForward if the model faces the other way).</summary>
        public Vector3 Forward { get { var f = _veh.TransformDirection(_fwdLocal * _sign); f.y = 0; return f.normalized; } }
        float _sign = 1f;

        /// <summary>The model's bucket is on the other end: drive the other way round.</summary>
        public void FlipForward()
        {
            _sign = -_sign;
            PlaceSeat();
        }

        /// <summary>Driver's eye in the cab: near the middle of the machine, 2.85 m above its base.</summary>
        void PlaceSeat()
        {
            if (_seat == null) return;
            var b = Bounds();
            // eye in the middle of the cab (behind the articulation joint), high enough to see the bucket over the arms
            var p = new Vector3(b.center.x, b.min.y + Mathf.Min(2.8f, _height * 0.8f), b.center.z) - Forward * (_halfLen * 0.22f);
            _seat.position = p;
        }

        public bool Near(Vector3 p, float dist) => _veh != null && new Vector2(p.x - _veh.position.x, p.z - _veh.position.z).magnitude < dist + _halfLen * 0.6f;

        /// <summary>Ground point in front of the bucket (where the big scoop digs).</summary>
        public Vector3 BucketPoint()
        {
            var p = _veh.position + Forward * (_halfLen + 1.2f);
            p.y = _s.Field.SampleHeight(p.x, p.z);
            return p;
        }

        public void Enter()
        {
            if (_veh == null) return;
            Driving = true;
            _speed = 0;
            var f = Forward;
            _yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            _player.Seat = _seat;
            _player.Yaw = _yaw;
            ClearCabGlass(true);
        }

        Material _clearGlass;
        readonly System.Collections.Generic.List<(Renderer r, Material[] mats)> _glassSwap = new System.Collections.Generic.List<(Renderer, Material[])>();

        /// <summary>From inside the cab the (opaque) glass is swapped for a nearly clear one, so you can see out.</summary>
        void ClearCabGlass(bool clear)
        {
            if (clear)
            {
                _glassSwap.Clear();
                foreach (var r in _veh.GetComponentsInChildren<Renderer>())
                {
                    var mats = r.sharedMaterials;
                    bool any = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] == null || !mats[i].name.Contains("Glass")) continue;
                        if (_clearGlass == null) _clearGlass = MakeClear(mats[i]);
                        any = true;
                    }
                    if (!any) continue;
                    _glassSwap.Add((r, mats));
                    var swapped = (Material[])mats.Clone();
                    for (int i = 0; i < swapped.Length; i++) if (swapped[i] != null && swapped[i].name.Contains("Glass")) swapped[i] = _clearGlass;
                    r.sharedMaterials = swapped;
                }
            }
            else
            {
                foreach (var (r, mats) in _glassSwap) if (r != null) r.sharedMaterials = mats;
                _glassSwap.Clear();
            }
        }

        /// <summary>A copy of the glass that discards every pixel (alpha clip): from the cab you simply look out.</summary>
        static Material MakeClear(Material from)
        {
            var m = new Material(from) { name = "M_CabGlass_Clear" };
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 1f);
            m.EnableKeyword("_ALPHATEST_ON");
            var c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
            c.a = 0f;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            return m;
        }

        public void Exit()
        {
            ClearCabGlass(false);
            Driving = false;
            _speed = 0;
            _player.Seat = null;
            // step out to the left of the cab
            var side = Vector3.Cross(Vector3.up, Forward).normalized;
            var p = _veh.position - side * 2.6f;
            p.y = _s.Field.SampleHeight(p.x, p.z) + 0.05f;
            _player.Teleport(p, _player.Yaw, _player.Pitch);
        }

        /// <summary>A scoop: the bucket dips, fills and lifts back to the carry position.</summary>
        public void ScoopAnim() => _scoopT = 0f;

        void AnimateArms(float dt)
        {
            if (_arms == null) return;
            float target = Driving ? 12f : 0f;                     // carry position while driving, down when parked
            if (_scoopT >= 0)
            {
                _scoopT += dt / 0.7f;
                target = _scoopT < 0.35f ? -4f : 22f;              // down into the gravel, then a lift
                if (_scoopT >= 1f) _scoopT = -1f;
            }
            if (!float.IsNaN(TestArmAngle)) target = TestArmAngle;
            _armAngle = Mathf.MoveTowards(_armAngle, target, dt * 90f);
            // lateral axis of the machine expressed in the arms' parent space (the FBX import reorders axes)
            var axis = _arms.parent.InverseTransformDirection(Vector3.Cross(Vector3.up, Forward)).normalized;
            _arms.localRotation = Quaternion.AngleAxis(_armAngle * LiftSign, axis) * _armsRest;
        }

        void Update()
        {
            AnimateArms(Time.deltaTime);
            if (!Driving || _veh == null) return;
            float dt = Time.deltaTime;
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            float throttle = 0, steer = 0;
            if (_player.InputEnabled)
            {
                if (kb != null)
                {
                    throttle = (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0);
                    steer = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
                }
                if (pad != null) { throttle += pad.leftStick.ReadValue().y; steer += pad.leftStick.ReadValue().x; }
            }
            throttle += TestThrottle;
            steer += TestSteer;
            throttle = Mathf.Clamp(throttle, -1, 1);
            float target = throttle > 0 ? throttle * MaxSpeed : throttle * ReverseSpeed;
            _speed = Mathf.MoveTowards(_speed, target, (Mathf.Abs(target) > Mathf.Abs(_speed) ? 4f : 7f) * dt);
            float dYaw = Mathf.Clamp(steer, -1, 1) * TurnRate * dt * Mathf.Clamp(_speed / 2.5f, -1f, 1f);
            _yaw += dYaw;
            _player.Yaw += dYaw;   // the view turns with the machine
            var fwd = Quaternion.Euler(0, _yaw, 0) * Vector3.forward;
            var next = _veh.position + fwd * _speed * dt;
            // stop at obstacles (anything solid that is not the loader itself) and inside the hall
            if (Mathf.Abs(_speed) > 0.05f && Blocked(next, fwd)) { _speed = 0; next = _veh.position; }
            next.x = Mathf.Clamp(next.x, HallView.X0 + 4, HallView.X1 - 4);
            next.z = Mathf.Clamp(next.z, HallView.Z0 + 4, HallView.Z1 - 4);
            // follow the ground: height in the middle, pitch from the front and back wheels
            Pose(next, fwd);
            _player.Shake = Mathf.Max(_player.Shake, Mathf.Abs(_speed) * 0.0015f);   // engine rumble
        }

        /// <summary>Puts the machine at `pos` heading `fwd`, on the ground and tilted with the slope.</summary>
        void Pose(Vector3 pos, Vector3 fwd)
        {
            var front = pos + fwd * _halfLen * 0.7f;
            var back = pos - fwd * _halfLen * 0.7f;
            float hf = _s.Field.SampleHeight(front.x, front.z), hb = _s.Field.SampleHeight(back.x, back.z);
            pos.y = (hf + hb) * 0.5f;
            float pitch = -Mathf.Atan2(hf - hb, _halfLen * 1.4f) * Mathf.Rad2Deg;
            _veh.position = pos;
            var modelYaw = _yaw - Mathf.Atan2((_fwdLocal * _sign).x, (_fwdLocal * _sign).z) * Mathf.Rad2Deg;
            var right = Vector3.Cross(Vector3.up, fwd).normalized;
            _veh.rotation = Quaternion.AngleAxis(pitch, right) * Quaternion.Euler(0, modelYaw, 0);
        }

        /// <summary>Parks the machine at (x, z) facing `yawDeg` (bucket direction): a free start spot away from the fence.</summary>
        public void Park(float x, float z, float yawDeg)
        {
            if (_veh == null) return;
            if (Driving) _player.Yaw += Mathf.DeltaAngle(_yaw, yawDeg);
            _yaw = yawDeg;
            Pose(new Vector3(x, 0, z), Quaternion.Euler(0, yawDeg, 0) * Vector3.forward);
            PlaceSeat();
        }

        /// <summary>Would the machine's footprint at `pos` (heading `fwd`) overlap anything solid?</summary>
        bool Blocked(Vector3 pos, Vector3 fwd)
        {
            var half = new Vector3(_halfWidth * 0.9f, 0.9f, _halfLen * 0.95f);
            var centre = pos + Vector3.up * 1.4f;
            var hits = Physics.OverlapBox(centre, half, Quaternion.LookRotation(fwd), ~0, QueryTriggerInteraction.Ignore);
            // things the machine already overlaps where it stands (e.g. parked against the fence) do not trap it
            var now = Physics.OverlapBox(_veh.position + Vector3.up * 1.4f, half * 0.8f, Quaternion.LookRotation(Forward), ~0, QueryTriggerInteraction.Ignore);   // smaller: touching still blocks, being stuck deep inside does not
            foreach (var c in hits)
            {
                if (System.Array.IndexOf(now, c) >= 0) continue;
                bool own = false;
                foreach (var o in _own) if (o == c) { own = true; break; }
                if (own || c is CharacterController) continue;
                if (c.GetComponentInParent<TerrainView>() != null) continue;   // gravel is driven into, not a wall
                if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic)
                {
                    c.attachedRigidbody.AddForce(fwd * 40f, ForceMode.Impulse);   // barrels and cones get shoved away
                    continue;
                }
                LastBlock = c.name + (c.transform.parent != null ? " in " + c.transform.parent.name : "");
                return true;
            }
            return false;
        }
    }
}
