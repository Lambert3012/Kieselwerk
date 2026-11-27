using UnityEngine;
using UnityEngine.InputSystem;

namespace KW.Presentation.Player
{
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
        float _bobT, _landDip, _prevVy;
        bool _wasGrounded;
        public bool IsMoving { get; private set; }
        public float BobPhase => _bobT;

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

            float speed = sprint ? SprintSpeed() : WalkSpeed();
            Vector3 wish = (transform.right * move.x + transform.forward * move.y) * speed;
            bool grounded = _cc.isGrounded;
            float accel = grounded ? 14f : 3f;
            _vel.x = Mathf.MoveTowards(_vel.x, wish.x, accel * speed * dt * 0.35f + accel * dt);
            _vel.z = Mathf.MoveTowards(_vel.z, wish.z, accel * speed * dt * 0.35f + accel * dt);
            if (grounded)
            {
                if (_vel.y < 0) _vel.y = -2f;
                if (jump) _vel.y = JumpVelocity();
            }
            _vel.y += Physics.gravity.y * 1.25f * dt;
            _cc.Move(_vel * dt);

            if (!_wasGrounded && _cc.isGrounded && _prevVy < -4f) _landDip = Mathf.Clamp(-_prevVy * 0.012f, 0, 0.12f);
            _wasGrounded = _cc.isGrounded;
            _prevVy = _vel.y;

            float horiz = new Vector2(_vel.x, _vel.z).magnitude;
            IsMoving = horiz > 0.5f && _cc.isGrounded;
            if (IsMoving) _bobT += dt * (6.5f + horiz * 0.9f);
            float bobAmp = IsMoving ? Mathf.Clamp01(horiz / 6f) * 0.045f : 0;
            _landDip = Mathf.MoveTowards(_landDip, 0, dt * 0.5f);
            Shake = Mathf.MoveTowards(Shake, 0, dt * 0.6f);
            if (!ShakeEnabled) Shake = 0;
            var shakeOff = Shake > 0 ? new Vector3(Mathf.PerlinNoise(Time.time * 25, 0) - 0.5f, Mathf.PerlinNoise(0, Time.time * 25) - 0.5f, 0) * Shake : Vector3.zero;
            Head.localPosition = new Vector3(Mathf.Cos(_bobT * 0.5f) * bobAmp * 0.6f, 1.62f + Mathf.Sin(_bobT) * bobAmp - _landDip, 0) + shakeOff;
            Head.localRotation = Quaternion.Euler(Pitch + shakeOff.y * 20f, 0, Mathf.Cos(_bobT * 0.5f) * bobAmp * 12f);
        }

        public void Teleport(Vector3 pos, float yaw, float pitch)
        {
            _cc.enabled = false;
            transform.position = pos;
            _cc.enabled = true;
            Yaw = yaw;
            Pitch = pitch;
            _vel = Vector3.zero;
        }
    }
}
