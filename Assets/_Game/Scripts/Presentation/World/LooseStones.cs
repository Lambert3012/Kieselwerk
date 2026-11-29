using System;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// Loose stones that break free when you dig or the slope slides: flat cobbles and split chunks (Rocks.fbx) with
    /// convex colliders of their real shape, so they slide, tip over and stop instead of rolling like balls.
    /// Heavier than real gravity (snappy fall, short hops), grippy friction and rolling resistance while they touch
    /// the ground. They click on impact and sink back into the bed when still. Purely visual: the stones are already
    /// booked in KW.Core.
    /// </summary>
    public sealed class LooseStones : MonoBehaviour
    {
        const int Pool = 180;
        const float Life = 6f;
        /// <summary>Gravity multiplier: stones drop fast and land hard instead of floating down the heap.</summary>
        public const float GravityScale = 1.9f;
        const float AirAngularDamping = 0.8f, GroundAngularDamping = 7f;
        const float AirLinearDamping = 0.05f, GroundLinearDamping = 1.4f;

        sealed class Stone
        {
            public GameObject Go;
            public Rigidbody Body;
            public float Age, Scale, Grounded;
            public bool Active;
        }

        readonly Stone[] _stones = new Stone[Pool];
        int _next;
        Transform _viewer;
        /// <summary>A stone hit something: position, impact speed (the view plays a click).</summary>
        public event Action<Vector3, float> Clicked;
        public int ActiveCount { get; private set; }

        public void Init(Mesh[] meshes, Material[] mats, Transform viewer)
        {
            _viewer = viewer;
            var pm = new PhysicsMaterial("LooseStone")
            {
                dynamicFriction = 0.95f, staticFriction = 1.2f, bounciness = 0.06f,
                frictionCombine = PhysicsMaterialCombine.Maximum, bounceCombine = PhysicsMaterialCombine.Minimum,
            };
            var rng = new System.Random(11);
            for (int i = 0; i < Pool; i++)
            {
                var go = new GameObject("Loose");
                go.transform.SetParent(transform, false);
                var mesh = meshes[rng.Next(meshes.Length)];
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mats[rng.Next(mats.Length)];
                KW.Presentation.Feedback.StoneSeed.Apply(mr);   // keeps its tint while it rolls
                // the stone's own shape as a convex collider: flat sides lie still, edges stop the roll
                var col = go.AddComponent<MeshCollider>();
                col.sharedMesh = mesh;
                col.convex = true;
                col.sharedMaterial = pm;
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 0.6f;
                rb.linearDamping = AirLinearDamping;
                rb.angularDamping = AirAngularDamping;
                rb.maxAngularVelocity = 14f;
                rb.sleepThreshold = 0.08f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                var clack = go.AddComponent<LooseStoneClack>();
                clack.Owner = this;
                clack.Index = i;
                go.SetActive(false);
                _stones[i] = new Stone { Go = go, Body = rb };
            }
        }

        /// <summary>One stone breaks free at `at` with velocity `vel` (size 1 = ~0.3 m stone).</summary>
        public void Spawn(Vector3 at, Vector3 vel, float size)
        {
            if (_stones[0] == null) return;
            if (_viewer != null && (at - _viewer.position).sqrMagnitude > 40f * 40f) return;   // nobody sees it
            var s = _stones[_next];
            _next = (_next + 1) % Pool;
            s.Active = true;
            s.Age = 0;
            s.Grounded = 0;
            s.Scale = size;
            var t = s.Go.transform;
            t.position = at;
            // mostly flat side down, a little tilted: they tumble over an edge rather than spin like dice
            t.rotation = Quaternion.Euler(UnityEngine.Random.Range(-25f, 25f), UnityEngine.Random.Range(0f, 360f), UnityEngine.Random.Range(-25f, 25f));
            t.localScale = Vector3.one * size;
            s.Go.SetActive(true);
            s.Body.linearDamping = AirLinearDamping;
            s.Body.angularDamping = AirAngularDamping;
            s.Body.linearVelocity = vel;
            // tip forward along the throw, a little random spin
            var tip = Vector3.Cross(Vector3.up, new Vector3(vel.x, 0, vel.z));
            s.Body.angularVelocity = tip * 1.5f + UnityEngine.Random.insideUnitSphere * 2f;
        }

        /// <summary>A stone of the bed comes loose where it lay (same pose, size, tint) and starts to roll.</summary>
        public void Release(Matrix4x4 m, Mesh mesh, Material mat, Vector3 seed, Vector3 push)
        {
            if (_stones[0] == null) return;
            var s = _stones[_next];
            _next = (_next + 1) % Pool;
            s.Active = true;
            s.Age = 0;
            s.Grounded = 0;
            var scale = m.lossyScale;
            s.Scale = (scale.x + scale.y + scale.z) / 3f;
            var t = s.Go.transform;
            t.SetPositionAndRotation(new Vector3(m.m03, m.m13, m.m23) + Vector3.up * 0.02f, m.rotation);
            t.localScale = scale;
            if (mesh != null) s.Go.GetComponent<MeshFilter>().sharedMesh = mesh;   // the collider keeps its rock shape
            var mr = s.Go.GetComponent<MeshRenderer>();
            if (mat != null) mr.sharedMaterial = mat;
            KW.Presentation.Feedback.StoneSeed.Apply(mr, seed);
            s.Go.SetActive(true);
            s.Body.linearDamping = AirLinearDamping;
            s.Body.angularDamping = AirAngularDamping;
            s.Body.linearVelocity = push;
            s.Body.angularVelocity = Vector3.Cross(Vector3.up, push) * 2f + UnityEngine.Random.insideUnitSphere;
            s.Body.WakeUp();
        }

        /// <summary>Several stones break off a dig spot and slide down the slope `downhill`.</summary>
        public void Burst(Vector3 at, Vector3 downhill, int n, float speed = 2.5f)
        {
            downhill.y = 0;
            if (downhill.sqrMagnitude < 1e-4f) downhill = UnityEngine.Random.insideUnitSphere;
            downhill.y = 0;
            downhill.Normalize();
            speed *= 0.7f;
            for (int i = 0; i < n; i++)
            {
                var side = Vector3.Cross(Vector3.up, downhill) * UnityEngine.Random.Range(-0.6f, 0.6f);
                var p = at + side + Vector3.up * (0.15f + UnityEngine.Random.value * 0.2f);
                var v = (downhill + side * 0.4f) * speed * UnityEngine.Random.Range(0.5f, 1.1f) + Vector3.up * UnityEngine.Random.Range(0.4f, 1.4f);
                Spawn(p, v, UnityEngine.Random.Range(0.5f, 1.05f));
            }
        }

        void FixedUpdate()
        {
            var extra = Physics.gravity * (GravityScale - 1f);
            float dt = Time.fixedDeltaTime;
            foreach (var s in _stones)
            {
                if (s == null || !s.Active || s.Body.IsSleeping()) continue;
                s.Body.AddForce(extra, ForceMode.Acceleration);
                // rolling resistance: on the ground the spin dies quickly and the stone grinds to a halt
                bool ground = s.Grounded > 0f;
                s.Grounded -= dt;
                s.Body.angularDamping = ground ? GroundAngularDamping : AirAngularDamping;
                s.Body.linearDamping = ground ? GroundLinearDamping : AirLinearDamping;
            }
        }

        void Update()
        {
            int n = 0;
            float dt = Time.deltaTime;
            foreach (var s in _stones)
            {
                if (s == null || !s.Active) continue;
                s.Age += dt;
                // settle into the bed: once still (or old) it shrinks away
                bool still = s.Age > 0.8f && (s.Body.IsSleeping() || s.Body.linearVelocity.sqrMagnitude < 0.03f);
                if (still && s.Age < Life - 0.6f) s.Age = Life - 0.6f;
                if (s.Age > Life - 0.6f)
                {
                    float k = Mathf.Clamp01((Life - s.Age) / 0.6f);
                    s.Go.transform.localScale = Vector3.one * s.Scale * k;
                }
                if (s.Age >= Life || s.Go.transform.position.y < -5f)
                {
                    s.Active = false;
                    s.Go.SetActive(false);
                    continue;
                }
                n++;
            }
            ActiveCount = n;
        }

        /// <summary>Contact with the ground or another stone (from LooseStoneClack): rolling resistance for a moment.</summary>
        internal void OnTouch(int index)
        {
            if (index >= 0 && index < Pool && _stones[index] != null) _stones[index].Grounded = 0.1f;
        }

        internal void OnClack(Vector3 at, float speed)
        {
            if (speed > 1.2f) Clicked?.Invoke(at, speed);
        }
    }
}
