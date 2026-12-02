using System;
using KW.Core;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// "Werkshund apportiert" (plan 18): the works dog lies by the site office, trots after the player when they walk
    /// away, fetches stones that were thrown and missed (sometimes it brings something shiny instead) and can be
    /// petted (E). Model: Blender tools/blender/build_dog.py → Resources/Models/Dog (Body, Head, Tail, four legs).
    /// Moves on the ground height of the field; purely presentation, the stone is already back in the bucket.
    /// </summary>
    public sealed class Dog : MonoBehaviour
    {
        enum Phase { Rest, Follow, Fetch, Return, Petted }

        GameSession _s;
        Transform _player, _model, _head, _tail, _carry;
        readonly Transform[] _legs = new Transform[4];
        readonly Quaternion[] _legRest = new Quaternion[4];
        Quaternion _headRest, _tailRest;
        AudioSource _voice;
        AudioClip _woof;
        Phase _phase = Phase.Rest;
        Vector3 _home, _target;
        float _speed, _gait, _wag, _phaseT, _yaw;
        bool _bringsFind;

        /// <summary>The dog came back with a fetched stone (true = it found something shiny on the way).</summary>
        public event Action<bool> Fetched;
        public event Action Petted;
        public Vector3 Position => transform.position;
        public bool Busy => _phase == Phase.Fetch || _phase == Phase.Return;

        public void Init(GameSession s, Transform player, Vector3 home, Mesh stoneMesh, Material stoneMat)
        {
            _s = s; _player = player; _home = home;
            var prefab = Resources.Load<GameObject>("Models/Dog");
            if (prefab == null) { enabled = false; return; }
            var go = Instantiate(prefab, transform, false);
            go.name = "DogModel";
            _model = go.transform;
            _head = Find("Head"); _tail = Find("Tail");
            string[] legs = { "LegFL", "LegFR", "LegBL", "LegBR" };
            for (int i = 0; i < 4; i++) { _legs[i] = Find(legs[i]); if (_legs[i] != null) _legRest[i] = _legs[i].localRotation; }
            if (_head != null) _headRest = _head.localRotation;
            if (_tail != null) _tailRest = _tail.localRotation;
            if (stoneMesh != null && _head != null)
            {
                var st = new GameObject("Carry");
                st.AddComponent<MeshFilter>().sharedMesh = stoneMesh;
                st.AddComponent<MeshRenderer>().sharedMaterial = stoneMat;
                st.transform.SetParent(_head, false);
                st.transform.localPosition = new Vector3(0, -0.07f, 0.24f);
                st.transform.localScale = Vector3.one * 0.3f;
                st.SetActive(false);
                _carry = st.transform;
            }
            foreach (var r in GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            _voice = gameObject.AddComponent<AudioSource>();
            _voice.spatialBlend = 1f; _voice.minDistance = 2f; _voice.maxDistance = 35f; _voice.rolloffMode = AudioRolloffMode.Linear; _voice.playOnAwake = false;
            _woof = Woof();
            transform.position = Ground(home);
        }

        Transform Find(string n)
        {
            foreach (var t in _model.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
            return null;
        }

        Vector3 Ground(Vector3 p) { p.y = _s.Field.SampleHeight(p.x, p.z); return p; }

        /// <summary>A thrown stone came to rest at `at` (a miss): the dog runs for it if it is not too far.</summary>
        public bool Fetch(Vector3 at)
        {
            if (!enabled || Busy || (at - transform.position).sqrMagnitude > 30f * 30f) return false;
            _target = at;
            _phase = Phase.Fetch;
            _bringsFind = UnityEngine.Random.value < 0.12f;
            Bark(1.1f);
            return true;
        }

        public bool CanPet(Vector3 eye) => enabled && !Busy && (eye - (transform.position + Vector3.up * 0.4f)).sqrMagnitude < 2.2f * 2.2f;

        /// <summary>Close and looked at (within ~25°): only then the dog takes the E prompt from the silo, hopper …</summary>
        public bool LookedAt(Vector3 eye, Vector3 forward)
        {
            if (!CanPet(eye)) return false;
            var to = (transform.position + Vector3.up * 0.4f - eye).normalized;
            return Vector3.Dot(to, forward) > 0.9f;
        }

        public void Pet()
        {
            if (Busy) return;
            _phase = Phase.Petted;
            _phaseT = 0;
            Bark(1.25f);
            Petted?.Invoke();
        }

        void Update()
        {
            if (_s == null) return;
            float dt = Time.deltaTime;
            _phaseT += dt;
            var pos = transform.position;
            var flatToPlayer = _player.position - pos; flatToPlayer.y = 0;
            float want = 0f;
            Vector3 goal = pos;
            switch (_phase)
            {
                case Phase.Rest:
                    if (flatToPlayer.magnitude > 9f && (_player.position - _home).magnitude > 6f) _phase = Phase.Follow;
                    else if ((pos - _home).magnitude > 1.5f && flatToPlayer.magnitude > 6f) { goal = _home; want = 1.8f; }
                    break;
                case Phase.Follow:
                    goal = _player.position - flatToPlayer.normalized * 2.5f;
                    want = flatToPlayer.magnitude > 12f ? 5.5f : 3.2f;
                    if (flatToPlayer.magnitude < 3.2f) _phase = Phase.Rest;
                    break;
                case Phase.Fetch:
                    goal = _target; want = 6f;
                    if ((new Vector2(pos.x - _target.x, pos.z - _target.z)).magnitude < 0.5f)
                    {
                        _phase = Phase.Return;
                        if (_carry != null) _carry.gameObject.SetActive(true);
                    }
                    break;
                case Phase.Return:
                    goal = _player.position - flatToPlayer.normalized * 1.2f; want = 5f;
                    if (flatToPlayer.magnitude < 1.8f)
                    {
                        if (_carry != null) _carry.gameObject.SetActive(false);
                        _phase = Phase.Petted; _phaseT = 0;
                        Bark(1f);
                        Fetched?.Invoke(_bringsFind);
                    }
                    break;
                case Phase.Petted:
                    if (_phaseT > 2.2f) _phase = Phase.Rest;
                    break;
            }
            // move: accelerate towards the goal, turn smoothly, stand on the ground
            var to = goal - pos; to.y = 0;
            float dist = to.magnitude;
            if (dist < 0.3f) want = 0f;
            _speed = Mathf.MoveTowards(_speed, want, (want > _speed ? 7f : 10f) * dt);
            if (dist > 0.05f && _speed > 0.05f)
            {
                float yawTo = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                _yaw = Mathf.MoveTowardsAngle(_yaw, yawTo, 360f * dt);
            }
            else if (_phase == Phase.Petted || _phase == Phase.Rest && flatToPlayer.magnitude < 6f)
                _yaw = Mathf.MoveTowardsAngle(_yaw, Mathf.Atan2(flatToPlayer.x, flatToPlayer.z) * Mathf.Rad2Deg, 120f * dt);   // looks at you
            var fwd = Quaternion.Euler(0, _yaw, 0) * Vector3.forward;
            pos += fwd * _speed * dt;
            transform.position = Ground(pos);
            transform.rotation = Quaternion.Euler(0, _yaw, 0);
            Animate(dt);
        }

        void Animate(float dt)
        {
            // trot: diagonal legs together; faster = bigger, quicker strides
            float k = Mathf.Clamp01(_speed / 6f);
            _gait += dt * (2f + _speed * 1.6f);
            float swing = Mathf.Lerp(0f, 38f, Mathf.Clamp01(_speed / 2f)) * (0.6f + 0.4f * k);
            for (int i = 0; i < 4; i++)
            {
                if (_legs[i] == null) continue;
                bool diagA = i == 0 || i == 3;
                float a = Mathf.Sin(_gait * Mathf.PI * 2f + (diagA ? 0f : Mathf.PI)) * swing;
                _legs[i].localRotation = _legRest[i] * Quaternion.Euler(a, 0, 0);
            }
            if (_model != null) _model.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(_gait * Mathf.PI * 2f)) * 0.03f * k, 0);
            // head: bobs while trotting, tilts up when petted, sniffs at rest
            if (_head != null)
            {
                float bob = Mathf.Sin(_gait * Mathf.PI * 4f) * 4f * k;
                float tilt = _phase == Phase.Petted ? -18f : _phase == Phase.Fetch ? 8f : Mathf.Sin(Time.time * 0.7f) * 6f;
                _head.localRotation = _headRest * Quaternion.Euler(bob + tilt, Mathf.Sin(Time.time * 0.45f) * (_speed < 0.2f ? 15f : 0f), 0);
            }
            // tail: wags, wildly when happy
            _wag += dt * (_phase == Phase.Petted || _phase == Phase.Return ? 14f : 5f);
            if (_tail != null) _tail.localRotation = _tailRest * Quaternion.Euler(0, 0, Mathf.Sin(_wag) * (_phase == Phase.Petted ? 40f : 18f));
        }

        void Bark(float pitch)
        {
            if (_voice == null || _woof == null) return;
            _voice.pitch = pitch * UnityEngine.Random.Range(0.95f, 1.05f);
            _voice.PlayOneShot(_woof, 0.55f);
        }

        /// <summary>A short "wuff": a low voiced burst with a quick pitch drop and a breathy onset.</summary>
        static AudioClip Woof()
        {
            const int rate = 44100;
            int n = (int)(rate * 0.22f);
            var d = new float[n];
            var rng = new System.Random(9);
            double ph = 0, lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Clamp01(t / 0.008f) * Mathf.Exp(-t * 14f);
                double f = 260 - 120 * t / 0.22;
                ph += f / rate;
                double voice = Math.Sin(ph * 2 * Math.PI) + 0.5 * Math.Sin(ph * 4 * Math.PI) + 0.25 * Math.Sin(ph * 6 * Math.PI);
                double breath = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 40);
                double src = voice * 0.6 + breath * 0.5;
                lp += (src - lp) * 0.25;
                d[i] = (float)(lp * env * 0.7);
            }
            var clip = AudioClip.Create("Woof", n, 1, rate, false);
            clip.SetData(d, 0);
            return clip;
        }
    }
}
