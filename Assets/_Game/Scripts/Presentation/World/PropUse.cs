using System.Collections.Generic;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// "Everything you can see can be used" (user 2026-11-28): small yard props become physics objects you push by
    /// walking into them and kick with E (barrels roll, cones tip over); the portable toilet and the compressor get
    /// their own little actions. Set up at runtime from the "Props" objects of the scene.
    /// </summary>
    public sealed class PropUse : MonoBehaviour
    {
        public enum Kind { Kick, Toilet, Compressor, FloodLight }

        public sealed class Usable
        {
            public Transform T;
            public Kind Kind;
            public Rigidbody Body;
            public float Busy;
            public bool On;
            public Light Lamp;
        }

        static readonly Dictionary<string, float> Masses = new Dictionary<string, float>
        {
            ["Cone"] = 3f, ["Barrel"] = 18f, ["Pallet"] = 22f, ["Wheelbarrow"] = 25f, ["HandTruck"] = 14f, ["Ladder"] = 9f,
            ["SandBags"] = 70f, ["TyreStack"] = 90f, ["MetalDetector"] = 2f,
        };

        public readonly List<Usable> Items = new List<Usable>();
        KW.Presentation.Audio.SoundKit _snd;
        Transform _player;
        float _engine;

        public void Init(Transform props, KW.Presentation.Audio.SoundKit snd, Transform player)
        {
            _snd = snd;
            _player = player;
            if (props == null) return;
            foreach (Transform t in props)
            {
                if (Masses.TryGetValue(t.name, out float mass)) MakePhysical(t, mass);
                else if (t.name == "Toilet") Items.Add(new Usable { T = t, Kind = Kind.Toilet });
                else if (t.name == "Compressor") Items.Add(new Usable { T = t, Kind = Kind.Compressor });
            }
            // flood light masts of the yard: a switch at the foot turns a real spot light on and off
            var yard = GameObject.Find("Yard");
            if (yard != null)
                foreach (Transform t in yard.transform)
                    if (t.name == "FloodMast") Items.Add(new Usable { T = t, Kind = Kind.FloodLight });
            Debug.Log("[KW] usable props " + Items.Count);
        }

        void MakePhysical(Transform t, float mass)
        {
            // a dynamic body needs a convex collider: one box around the visible mesh is stable and cheap
            var rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            foreach (var c in t.GetComponentsInChildren<Collider>()) DestroyImmediate(c);   // now: a concave mesh collider must be gone before the body is added
            var box = t.gameObject.AddComponent<BoxCollider>();
            box.center = t.InverseTransformPoint(b.center);
            var size = t.InverseTransformVector(b.size);
            box.size = new Vector3(Mathf.Max(0.05f, Mathf.Abs(size.x)), Mathf.Max(0.05f, Mathf.Abs(size.y)), Mathf.Max(0.05f, Mathf.Abs(size.z)));
            var body = t.gameObject.AddComponent<Rigidbody>();
            body.mass = mass;
            body.linearDamping = 0.2f;
            body.angularDamping = 0.4f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            Items.Add(new Usable { T = t, Kind = Kind.Kick, Body = body });
        }

        public Usable Nearest(Vector3 p, Vector3 forward, float maxDist)
        {
            Usable best = null;
            float bd = maxDist;
            foreach (var u in Items)
            {
                var d = u.T.position - p;
                d.y = 0;
                float dist = d.magnitude;
                if (u.Kind == Kind.Kick && dist > 0.3f && Vector3.Dot(d / dist, new Vector3(forward.x, 0, forward.z).normalized) < 0.3f) continue;
                if (dist < bd) { bd = dist; best = u; }
            }
            return best;
        }

        /// <summary>Flood light on/off: a warm spot light from the top of the mast towards the yard centre.</summary>
        public void Toggle(Usable u)
        {
            u.On = !u.On;
            if (u.Lamp == null)
            {
                var go = new GameObject("FloodLight");
                go.transform.SetParent(u.T, false);
                var top = u.T.position + Vector3.up * 8.6f;
                go.transform.position = top;
                var aim = new Vector3(0, 0, -6) - top;
                go.transform.rotation = Quaternion.LookRotation(aim.normalized);
                u.Lamp = go.AddComponent<Light>();
                u.Lamp.type = LightType.Spot;
                u.Lamp.spotAngle = 70f;
                u.Lamp.range = 45f;
                u.Lamp.intensity = 60f;
                u.Lamp.color = new Color(1f, 0.92f, 0.78f);
                u.Lamp.shadows = LightShadows.None;
            }
            u.Lamp.enabled = u.On;
        }

        /// <summary>E at a physics prop: a good kick away from the player (heavier = shorter).</summary>
        public void Kick(Usable u, Vector3 from)
        {
            if (u.Body == null) return;
            var dir = u.T.position - from;
            dir.y = 0;
            dir = dir.sqrMagnitude < 0.01f ? Vector3.forward : dir.normalized;
            float strength = Mathf.Clamp(260f / Mathf.Sqrt(u.Body.mass), 20f, 140f);
            u.Body.AddForce((dir + Vector3.up * 0.45f) * strength, ForceMode.Impulse);
            u.Body.AddTorque(Random.insideUnitSphere * strength * 0.3f, ForceMode.Impulse);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            foreach (var u in Items)
            {
                if (u.Busy > 0) u.Busy -= dt;
                if (u.Kind == Kind.Compressor && u.On)
                {
                    u.T.localPosition += new Vector3(Mathf.Sin(Time.time * 90f), 0, Mathf.Cos(Time.time * 77f)) * 0.0015f;   // rattles
                    _engine -= dt;
                    if (_engine <= 0 && _snd != null && _player != null)
                    {
                        _engine = 0.16f;   // a little engine: low thuds in quick succession
                        float near = Mathf.Clamp01(1.2f - Vector3.Distance(_player.position, u.T.position) / 18f);
                        if (near > 0) _snd.Play(_snd.Thud, 0.12f * near, 1.9f + Random.value * 0.15f);
                    }
                }
            }
        }

        /// <summary>Pushing by walking into a body (called by the controller).</summary>
        public static void Push(ControllerColliderHit hit, float speed)
        {
            var body = hit.collider.attachedRigidbody;
            if (body == null || body.isKinematic || hit.moveDirection.y < -0.3f) return;
            var dir = new Vector3(hit.moveDirection.x, 0, hit.moveDirection.z);
            body.AddForceAtPosition(dir * Mathf.Clamp(speed, 1f, 8f) * 12f, hit.point, ForceMode.Force);
        }
    }
}
