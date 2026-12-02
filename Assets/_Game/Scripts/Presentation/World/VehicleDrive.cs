using KW.Core;
using KW.Presentation.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KW.Presentation.World
{
    /// <summary>
    /// The yard's wheel loader (bought with money, KW.Core.Economy.WheelLoader): E gets in, W/S throttle, A/D steer,
    /// left mouse lowers the bucket, right mouse lifts it. Lowered + driving into the gravel fills the bucket (GameRoot),
    /// the load shows as a heap in the bucket. Kinematic: follows the terrain height and slope, stops at obstacles
    /// and at the hall walls.
    /// </summary>
    public sealed class VehicleDrive : MonoBehaviour
    {
        public const float MaxSpeed = 15f, ReverseSpeed = 7.5f, TurnRate = 72f, Accel = 9f, Brake = 14f;
        public const float ArmMin = -5f, ArmCarry = 12f, ArmMax = 46f, ArmSpeed = 55f;

        Transform _veh;
        GameSession _s;
        FirstPersonController _player;
        Vector3 _fwdLocal;
        float _speed, _yaw, _halfLen, _halfWidth, _height;
        Transform _seat, _arms;
        Quaternion _armsRest;
        float _armAngle, _armCmd = ArmCarry, _tipT = -1, _resist;
        Vector3 _bucketLocal;     // centre of the bucket in the local space of the arms
        Transform _pile;
        float _pileFill, _pileShown;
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
        /// <summary>Plan 18 "loose stones in the bucket": sideways acceleration in curves (m/s²) and vertical jolts
        /// over bumps (m/s², smoothed) – too much of either spills stones.</summary>
        public float LateralAccel { get; private set; }
        public float Jolt { get; private set; }
        float _lastY, _lastVy;
        /// <summary>Where the load sits (top of the heap in the bucket).</summary>
        public Vector3 LoadPoint => _pile != null ? _pile.position + Vector3.up * 0.45f : BucketPoint() + Vector3.up * 1.2f;
        public float Yaw => _yaw;
        /// <summary>Driving forward against a gravel face too steep to climb: the bucket pushes in instead.</summary>
        public bool Pushing { get; private set; }
        public const float MaxRise = 1.1f;   // metres between front and rear axle the loader still climbs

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
            if (_arms != null)
            {
                _armsRest = _arms.localRotation;
                _bucketLocal = FindBucket(_arms);
            }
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

        /// <summary>The bucket is the part of the arms farthest from their hinge: centre of those vertices.</summary>
        static Vector3 FindBucket(Transform arms)
        {
            var mf = arms.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) return Vector3.zero;
            var vs = mf.sharedMesh.vertices;
            float max = 0;
            foreach (var v in vs) max = Mathf.Max(max, v.sqrMagnitude);
            Vector3 sum = Vector3.zero;
            int n = 0;
            float lim = max * 0.8f * 0.8f;
            foreach (var v in vs) if (v.sqrMagnitude >= lim) { sum += v; n++; }
            return n > 0 ? sum / n : Vector3.zero;
        }

        /// <summary>World centre of the bucket (where stones fly out when it is tipped).</summary>
        public Vector3 BucketCentre => _arms != null ? _arms.TransformPoint(_bucketLocal) : _veh.position + Forward * _halfLen;
        public float ArmAngle => _armAngle;
        /// <summary>The cutting edge of the bucket is down on the ground.</summary>
        public bool BucketDown => _armAngle <= ArmMin + 1.5f;
        public bool BucketHigh => _armAngle >= 30f;

        /// <summary>Left mouse (-1) lowers, right mouse (+1) lifts the bucket.</summary>
        public void MoveBucket(float dir, float dt) => _armCmd = Mathf.Clamp(_armCmd + dir * ArmSpeed * dt, ArmMin, ArmMax);

        /// <summary>Gravel pushes back while the bucket digs in (share of the speed lost per second).</summary>
        public void Resist(float k) => _resist = Mathf.Max(_resist, k);

        /// <summary>Tipping: the bucket swings up to the top and back to where it was.</summary>
        public void Tip() => _tipT = 0f;

        /// <summary>The load in the bucket: single stones that pile up as it fills (0..1).</summary>
        public void SetLoad(float fill, Mesh[] meshes, Material[] mats)
        {
            _pileFill = Mathf.Clamp01(fill);
            if (_pile != null || meshes == null || meshes.Length == 0 || mats == null || mats.Length == 0) return;
            // world-space root (not under the FBX hierarchy, so its scale is 1 m), placed on the bucket every frame
            _pile = new GameObject("BucketLoad").transform;
            var rng = new System.Random(5);
            var list = new System.Collections.Generic.List<(float h, Transform t)>();
            for (int i = 0; i < PileStones; i++)
            {
                // a mound across the bucket: low and wide at the bottom, narrow on top
                float u = (float)rng.NextDouble(), v = (float)rng.NextDouble();
                float x = (u - 0.5f) * 2.2f, z = (v - 0.5f) * 0.9f;
                float edge = Mathf.Max(Mathf.Abs(x) / 1.1f, Mathf.Abs(z) / 0.45f);
                float h = (1f - edge * edge) * 0.75f * (0.4f + 0.6f * (float)rng.NextDouble());
                var go = new GameObject("Stone");
                go.AddComponent<MeshFilter>().sharedMesh = meshes[rng.Next(meshes.Length)];
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mats[rng.Next(mats.Length)];
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.transform.SetParent(_pile, false);
                go.transform.localPosition = new Vector3(x, h, z);
                go.transform.localRotation = Quaternion.Euler(rng.Next(360), rng.Next(360), rng.Next(360));
                go.transform.localScale = Vector3.one * (0.9f + 0.9f * (float)rng.NextDouble());   // pebble meshes are ~0.25 m
                go.SetActive(false);
                list.Add((h, go.transform));
            }
            list.Sort((p, q) => p.h.CompareTo(q.h));   // fills from the bottom up
            _pileStones = list.ConvertAll(e => e.t).ToArray();
        }

        const int PileStones = 70;
        Transform[] _pileStones;

        void UpdatePile(float dt)
        {
            if (_pile == null || _veh == null || _arms == null) return;
            _pileShown = Mathf.MoveTowards(_pileShown, _pileFill, dt * (_pileFill < _pileShown ? 3f : 1.5f));
            int n = Mathf.RoundToInt(_pileShown * _pileStones.Length);
            for (int i = 0; i < _pileStones.Length; i++)
            {
                bool on = i < n;
                if (_pileStones[i].gameObject.activeSelf != on) _pileStones[i].gameObject.SetActive(on);
            }
            _pile.position = _arms.TransformPoint(_bucketLocal) - Forward * 0.4f - Vector3.up * 0.1f;
            _pile.rotation = Quaternion.LookRotation(Forward, Vector3.up);   // x across the bucket, z along the machine
        }

        /// <summary>Ground point at the cutting edge of the bucket (where it digs in).</summary>
        public Vector3 BucketPoint()
        {
            var p = _veh.position + Forward * (_halfLen + 0.5f);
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
            _armCmd = ArmCarry;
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

        void AnimateArms(float dt)
        {
            if (_arms == null) return;
            float target = Driving ? _armCmd : 0f;                 // the driver sets the height, parked = resting
            if (_tipT >= 0)
            {
                _tipT += dt / 1.1f;
                target = _tipT < 0.6f ? ArmMax : _armCmd;          // swing up, tip, back down
                if (_tipT >= 1f) _tipT = -1f;
            }
            if (!float.IsNaN(TestArmAngle)) target = TestArmAngle;
            _armAngle = Mathf.MoveTowards(_armAngle, target, dt * (_tipT >= 0 ? 120f : 70f));
            // lateral axis of the machine expressed in the arms' parent space (the FBX import reorders axes)
            var axis = _arms.parent.InverseTransformDirection(Vector3.Cross(Vector3.up, Forward)).normalized;
            _arms.localRotation = Quaternion.AngleAxis(_armAngle * LiftSign, axis) * _armsRest;
        }

        void Update()
        {
            AnimateArms(Time.deltaTime);
            UpdatePile(Time.deltaTime);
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
            _speed = Mathf.MoveTowards(_speed, target, (Mathf.Abs(target) > Mathf.Abs(_speed) ? Accel : Brake) * dt);
            if (_resist > 0) { _speed *= Mathf.Max(0f, 1f - _resist * dt); _resist = Mathf.MoveTowards(_resist, 0, dt * 6f); }
            float dYaw = Mathf.Clamp(steer, -1, 1) * TurnRate * dt * Mathf.Clamp(_speed / 2.5f, -1f, 1f);
            LateralAccel = dt > 0 ? Mathf.Abs(_speed * dYaw * Mathf.Deg2Rad / dt) : 0f;
            _yaw += dYaw;
            _player.Yaw += dYaw;   // the view turns with the machine
            var fwd = Quaternion.Euler(0, _yaw, 0) * Vector3.forward;
            var next = _veh.position + fwd * _speed * dt;
            // a gravel face too steep to drive up: the machine stays put and the bucket digs into it
            Pushing = false;
            if (_speed > 0.05f)
            {
                var fr = next + fwd * _halfLen * 0.7f;
                var bk = next - fwd * _halfLen * 0.7f;
                if (_s.Field.SampleHeight(fr.x, fr.z) - _s.Field.SampleHeight(bk.x, bk.z) > MaxRise)
                {
                    Pushing = true;
                    _speed = Mathf.Min(_speed, 2.5f);
                    next = _veh.position;
                }
            }
            // stop at obstacles (anything solid that is not the loader itself) and inside the hall
            if (Mathf.Abs(_speed) > 0.05f && Blocked(next, fwd)) { _speed = 0; next = _veh.position; }
            next.x = Mathf.Clamp(next.x, HallView.X0 + 4, HallView.X1 - 4);
            next.z = Mathf.Clamp(next.z, HallView.Z0 + 4, HallView.Z1 - 4);
            // follow the ground: height in the middle, pitch from the front and back wheels
            Pose(next, fwd);
            if (dt > 1e-5f)
            {
                // vertical speed smoothed over ~0.1 s (frame-rate independent), its change = the jolt of a bump
                float vy = (_veh.position.y - _lastY) / dt;
                float vyS = Mathf.Lerp(_lastVy, Mathf.Clamp(vy, -8f, 8f), 1f - Mathf.Exp(-dt * 12f));
                float jolt = Mathf.Abs(vyS - _lastVy) / dt;
                Jolt = Mathf.Lerp(Jolt, Mathf.Min(jolt, 80f), 1f - Mathf.Exp(-dt * 8f));
                _lastY = _veh.position.y; _lastVy = vyS;
            }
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
