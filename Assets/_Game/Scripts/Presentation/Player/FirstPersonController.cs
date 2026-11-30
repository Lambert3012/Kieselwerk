using UnityEngine;
using UnityEngine.InputSystem;

namespace KW.Presentation.Player
{
    /// <summary>A climbable ladder: feet positions at the foot and the top, where you step off, and the side you climb from.</summary>
    public sealed class Ladder
    {
        public Vector3 Bottom, Top, Exit, Out;
        public string Name;
    }

    /// <summary>
    /// Ego controller with a bit of weight: acceleration, head bob, landing dip, jump, sprint. Keyboard/mouse and gamepad.
    /// Speeds come from the economy (boots, stamina, spring soles) through the delegates.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        public Camera Cam;
        public Transform Head;
        public System.Func<float> WalkSpeed = () => 4.6f;
        public System.Func<float> SprintSpeed = () => 7.4f;
        public System.Func<float> JumpVelocity = () => 5.2f;
        public float MouseSensitivity = 0.11f;
        public float PadSensitivity = 160f;
        public bool InputEnabled = true;
        public bool InvertY;
        public bool ShakeEnabled = true;
        public float Yaw, Pitch;
        public float Shake;              // camera shake amount, decays

        CharacterController _cc;
        Vector3 _vel;
        float _bobT, _landDip, _dipVel, _prevVy, _bobAmpS, _lean, _smoothY, _sprintS;
        int _stepIdx;
        bool _wasGrounded;
        public bool IsMoving { get; private set; }
        public float BobPhase => _bobT;
        /// <summary>0..1, smoothed: how much the player is sprinting (FOV widens a little).</summary>
        public float SprintAmount => _sprintS;
        /// <summary>A foot touched the ground (horizontal speed in m/s) – footstep sound.</summary>
        public event System.Action<float> Step;
        /// <summary>Landed after a jump or fall (downward speed in m/s).</summary>
        public event System.Action<float> Landed;
        public event System.Action Jumped;

        // ---------------------------------------------------------------- ladders
        public readonly System.Collections.Generic.List<Ladder> Ladders = new System.Collections.Generic.List<Ladder>();
        public bool Climbing => _ladder != null;
        /// <summary>Seated in a vehicle: the body follows this point, the mouse still looks around.</summary>
        public Transform Seat;
        /// <summary>A rung passed (sound).</summary>
        public event System.Action Rung;
        Ladder _ladder;
        float _climbT, _rungAcc, _exitT = -1;
        Vector3 _exitFrom;

        /// <summary>The ladder whose foot or top the player stands at (for the prompt), or null.</summary>
        public Ladder LadderNearby(out bool atTop)
        {
            atTop = false;
            var p = transform.position;
            foreach (var l in Ladders)
            {
                if (Flat(p - l.Bottom) < 1.1f && Mathf.Abs(p.y - l.Bottom.y) < 0.9f) return l;
                if (Flat(p - l.Exit) < 1.1f && Mathf.Abs(p.y - l.Exit.y) < 0.9f) { atTop = true; return l; }
            }
            return null;
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        /// <summary>W at the foot of a ladder (facing it) starts the climb; at the top, looking down at it.</summary>
        bool TryStartClimb(Vector2 move)
        {
            if (move.y < 0.5f) return false;
            var l = LadderNearby(out bool atTop);
            if (l == null) return false;
            var fwd = new Vector3(transform.forward.x, 0, transform.forward.z).normalized;
            if (!atTop && Vector3.Dot(fwd, -l.Out) < 0.35f) return false;
            if (atTop && (Vector3.Dot(fwd, l.Out) < 0.35f || Pitch < 25f)) return false;
            _ladder = l;
            _climbT = atTop ? 1f : 0f;
            _cc.enabled = false;
            _vel = Vector3.zero;
            return true;
        }

        void Climb(Vector2 move, bool sprint, bool jump, float dt)
        {
            var l = _ladder;
            if (_exitT >= 0)
            {
                // stepping off at the top
                _exitT += dt / 0.35f;
                transform.position = Vector3.Lerp(_exitFrom, l.Exit, Mathf.SmoothStep(0, 1, _exitT));
                if (_exitT >= 1) { _exitT = -1; StopClimb(Vector3.zero); }
                return;
            }
            if (jump) { StopClimb(l.Out * 3f + Vector3.up * 2f); return; }
            float len = Mathf.Max(0.5f, Vector3.Distance(l.Bottom, l.Top));
            float dir = Pitch > 35f ? -1f : 1f;                     // looking down: W climbs down
            float v = move.y * dir * (sprint ? 3.4f : 2.4f);
            _climbT += v * dt / len;
            _rungAcc += Mathf.Abs(v) * dt;
            if (_rungAcc > 0.35f) { _rungAcc = 0; Rung?.Invoke(); }
            if (Mathf.Abs(v) > 0.1f) _bobT += dt * 7f;
            if (_climbT >= 1f && v > 0) { _climbT = 1f; _exitFrom = l.Top; _exitT = 0; }
            if (_climbT <= 0f && v < 0) { _climbT = 0; transform.position = l.Bottom; StopClimb(Vector3.zero); return; }
            _climbT = Mathf.Clamp01(_climbT);
            transform.position = Vector3.Lerp(l.Bottom, l.Top, _climbT);
        }

        void StopClimb(Vector3 push)
        {
            _ladder = null;
            _cc.enabled = true;
            _vel = push;
        }

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Vector2 move = Vector2.zero, look = Vector2.zero;
            bool sprint = false, jump = false;
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;
            if (InputEnabled)
            {
                if (kb != null)
                {
                    move.x = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
                    move.y = (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0);
                    sprint = kb.leftShiftKey.isPressed;
                    jump = kb.spaceKey.wasPressedThisFrame;
                }
                if (mouse != null && Cursor.lockState == CursorLockMode.Locked) look += mouse.delta.ReadValue() * MouseSensitivity;
                if (pad != null)
                {
                    move += pad.leftStick.ReadValue();
                    look += pad.rightStick.ReadValue() * PadSensitivity * dt;
                    sprint |= pad.leftStickButton.isPressed;
                    jump |= pad.buttonSouth.wasPressedThisFrame;
                }
            }
            move = Vector2.ClampMagnitude(move, 1);
            Yaw += look.x;
            Pitch = Mathf.Clamp(Pitch - (InvertY ? -look.y : look.y), -85f, 85f);
            transform.rotation = Quaternion.Euler(0, Yaw, 0);

            if (Seat != null)
            {
                if (_cc.enabled) _cc.enabled = false;
                transform.position = Seat.position - Vector3.up * 1.0f;
                _vel = Vector3.zero;
                float rumble = Shake > 0 ? (Mathf.PerlinNoise(Time.time * 20, 0) - 0.5f) * Shake : 0;
                Head.localPosition = new Vector3(0, 1.0f + rumble, 0);
                Head.localRotation = Quaternion.Euler(Pitch, 0, 0);
                Shake = Mathf.MoveTowards(Shake, 0, dt * 0.6f);
                IsMoving = false;
                return;
            }
            if (Climbing || TryStartClimb(move))
            {
                Climb(move, sprint, jump, dt);
                float sway = Climbing ? Mathf.Sin(_bobT) * 0.02f : 0;
                Head.localPosition = new Vector3(sway, 1.62f, 0);
                Head.localRotation = Quaternion.Euler(Pitch, 0, sway * 40f);
                IsMoving = false;
                return;
            }

            float speed = sprint ? SprintSpeed() : WalkSpeed();
            Vector3 wish = (transform.right * move.x + transform.forward * move.y) * speed;
            bool grounded = _cc.isGrounded;
            float accel = grounded ? 14f : 3f;
            _vel.x = Mathf.MoveTowards(_vel.x, wish.x, accel * speed * dt * 0.35f + accel * dt);
            _vel.z = Mathf.MoveTowards(_vel.z, wish.z, accel * speed * dt * 0.35f + accel * dt);
            if (grounded)
            {
                if (_vel.y < 0) _vel.y = -2f;
                if (jump) { _vel.y = JumpVelocity(); Jumped?.Invoke(); }
            }
            _vel.y += Physics.gravity.y * 1.25f * dt;
            // standing on a running belt carries you along (spec 12 part B)
            var carry = Time.time - _onBeltAt < 0.15f && _belt != null ? _belt.Velocity : Vector3.zero;
            _cc.Move((_vel + carry) * dt);

            if (!_wasGrounded && _cc.isGrounded && _prevVy < -2.5f)
            {
                // landing: the knees give, then spring back (a damped spring, not a linear slide)
                _dipVel += Mathf.Clamp(-_prevVy, 0, 16f) * 0.16f;
                Landed?.Invoke(-_prevVy);
            }
            _wasGrounded = _cc.isGrounded;
            _prevVy = _vel.y;

            float horiz = new Vector2(_vel.x, _vel.z).magnitude;
            IsMoving = horiz > 0.5f && _cc.isGrounded;
            if (IsMoving)
            {
                _bobT += dt * (6.5f + horiz * 0.9f);
                int idx = Mathf.FloorToInt((_bobT + Mathf.PI * 0.5f) / Mathf.PI);   // one footfall at each low point of the bob
                if (idx != _stepIdx) { _stepIdx = idx; Step?.Invoke(horiz); }
            }
            // bob fades in and out instead of snapping to zero when you stop
            _bobAmpS = Mathf.MoveTowards(_bobAmpS, IsMoving ? Mathf.Clamp01(horiz / 6f) * 0.045f : 0f, dt * 0.25f);
            float bobAmp = _bobAmpS;
            _dipVel += (-_landDip * 170f - _dipVel * 17f) * dt;
            _landDip = Mathf.Clamp(_landDip + _dipVel * dt, -0.04f, 0.16f);
            // strafing leans the view a touch, sprinting widens it (smoothed)
            _lean = Mathf.Lerp(_lean, -move.x * (_cc.isGrounded ? 1.1f : 0.4f), 1f - Mathf.Exp(-dt * 7f));
            _sprintS = Mathf.Lerp(_sprintS, sprint && horiz > WalkSpeed() * 0.9f ? 1f : 0f, 1f - Mathf.Exp(-dt * 5f));
            // the character controller pops up kerbs/stones in one frame: the eyes follow smoothly
            float y = transform.position.y;
            if (_cc.isGrounded && y > _smoothY) _smoothY = Mathf.Lerp(_smoothY, y, 1f - Mathf.Exp(-dt * 14f));
            else _smoothY = y;
            _smoothY = Mathf.Clamp(_smoothY, y - 0.45f, y);
            Shake = Mathf.MoveTowards(Shake, 0, dt * 0.6f);
            if (!ShakeEnabled) Shake = 0;
            var shakeOff = Shake > 0 ? new Vector3(Mathf.PerlinNoise(Time.time * 25, 0) - 0.5f, Mathf.PerlinNoise(0, Time.time * 25) - 0.5f, 0) * Shake : Vector3.zero;
            Head.localPosition = new Vector3(Mathf.Cos(_bobT * 0.5f) * bobAmp * 0.6f, 1.62f + Mathf.Sin(_bobT) * bobAmp - _landDip + (_smoothY - y), 0) + shakeOff;
            Head.localRotation = Quaternion.Euler(Pitch + shakeOff.y * 20f + _landDip * 18f, 0, Mathf.Cos(_bobT * 0.5f) * bobAmp * 12f + _lean);
        }

        KW.Presentation.World.BeltSurface _belt;
        float _onBeltAt = -1f;

        /// <summary>Walking into a loose prop pushes it (barrels roll, cones tip over); a belt underfoot carries.</summary>
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.normal.y > 0.6f && hit.collider.TryGetComponent<KW.Presentation.World.BeltSurface>(out var b)) { _belt = b; _onBeltAt = Time.time; }
            KW.Presentation.World.PropUse.Push(hit, new Vector2(_vel.x, _vel.z).magnitude);
        }

        public void Teleport(Vector3 pos, float yaw, float pitch)
        {
            _ladder = null;
            _exitT = -1;
            _cc.enabled = false;
            transform.position = pos;
            _cc.enabled = true;
            Yaw = yaw;
            Pitch = pitch;
            _vel = Vector3.zero;
            _smoothY = pos.y;
        }
    }
}
