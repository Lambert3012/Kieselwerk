using System;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// Loose stones that really roll: when you dig or the slope slides, single pebbles break free, tumble down the
    /// heap with physics (rigidbodies on the terrain collider), click when they hit something and sink back into the
    /// bed after a few seconds. Purely visual: the stones are already booked in KW.Core.
    /// </summary>
    public sealed class LooseStones : MonoBehaviour
    {
        const int Pool = 180;
        const float Life = 6f;

        sealed class Stone
        {
            public GameObject Go;
            public Rigidbody Body;
            public float Age, Scale;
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
            var pm = new PhysicsMaterial("Pebble") { dynamicFriction = 0.55f, staticFriction = 0.7f, bounciness = 0.18f, frictionCombine = PhysicsMaterialCombine.Average };
            var rng = new System.Random(11);
            for (int i = 0; i < Pool; i++)
            {
                var go = new GameObject("Loose");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = meshes[rng.Next(meshes.Length)];
                go.AddComponent<MeshRenderer>().sharedMaterial = mats[rng.Next(mats.Length)];
                var col = go.AddComponent<SphereCollider>();
                col.radius = 0.09f;
                col.center = new Vector3(0, 0.07f, 0);       // pebble meshes have their pivot near the bottom
                col.sharedMaterial = pm;
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 0.4f;
                rb.linearDamping = 0.05f;
                rb.angularDamping = 0.4f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                go.AddComponent<LooseStoneClack>().Owner = this;
                go.SetActive(false);
                _stones[i] = new Stone { Go = go, Body = rb };
            }
        }

        /// <summary>One stone breaks free at `at` with velocity `vel` (size 1 = ~0.25 m pebble).</summary>
        public void Spawn(Vector3 at, Vector3 vel, float size)
        {
            if (_stones[0] == null) return;
            if (_viewer != null && (at - _viewer.position).sqrMagnitude > 40f * 40f) return;   // nobody sees it
            var s = _stones[_next];
            _next = (_next + 1) % Pool;
            s.Active = true;
            s.Age = 0;
            s.Scale = size;
            var t = s.Go.transform;
            t.position = at;
            t.rotation = UnityEngine.Random.rotation;
            t.localScale = Vector3.one * size;
            s.Go.SetActive(true);
            s.Body.linearVelocity = vel;
            s.Body.angularVelocity = UnityEngine.Random.insideUnitSphere * 8f;
        }

        /// <summary>Several stones roll off a dig spot down the slope `downhill`.</summary>
        public void Burst(Vector3 at, Vector3 downhill, int n, float speed = 2.5f)
        {
            downhill.y = 0;
            if (downhill.sqrMagnitude < 1e-4f) downhill = UnityEngine.Random.insideUnitSphere;
            downhill.y = 0;
            downhill.Normalize();
            for (int i = 0; i < n; i++)
            {
                var side = Vector3.Cross(Vector3.up, downhill) * UnityEngine.Random.Range(-0.6f, 0.6f);
                var p = at + side + Vector3.up * (0.15f + UnityEngine.Random.value * 0.2f);
                var v = (downhill + side * 0.5f) * speed * UnityEngine.Random.Range(0.5f, 1.2f) + Vector3.up * UnityEngine.Random.Range(0.3f, 1.6f);
                Spawn(p, v, UnityEngine.Random.Range(0.45f, 1.05f));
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
                bool still = s.Age > 1.2f && s.Body.linearVelocity.sqrMagnitude < 0.02f;
                if (still && s.Age < Life - 0.5f) s.Age = Life - 0.5f;
                if (s.Age > Life - 0.5f)
                {
                    float k = Mathf.Clamp01((Life - s.Age) / 0.5f);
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

        internal void OnClack(Vector3 at, float speed)
        {
            if (speed > 1.2f) Clicked?.Invoke(at, speed);
        }
    }
}
