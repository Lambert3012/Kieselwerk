using System;
using System.Collections.Generic;
using UnityEngine;

namespace KW.Presentation.Player
{
    /// <summary>
    /// Throwing single stones (plan 18, top 1): hold the right mouse button / left trigger to aim – a dotted arc shows
    /// the flight – and release to throw the stone from the bucket. The stone flies as a physics body with the same
    /// heavy gravity as the loose stones. Each physics step the host classifies where it is (silo intake, hopper,
    /// belt); the first hit ends the flight. A stone that comes to rest elsewhere is a miss – the host sends it back
    /// into the bucket (KW.Core: GameSession.TakeThrow / ThrowLanded, nothing is lost).
    /// </summary>
    public sealed class StoneThrow : MonoBehaviour
    {
        /// <summary>What a point of the flight is over (filled in by the host).</summary>
        public struct Target
        {
            public KW.Core.GameSession.ThrowHit Hit;
            public object Line;     // the host's belt line (hopper or belt hit)
            public float Along;     // metres along that belt (belt hit)
            public bool Crow;       // it hit the crow (plan 18): the stone bounces back into the bucket, the crow flees
        }

        public sealed class Flight
        {
            public GameObject Go;
            public Rigidbody Body;
            public double Value;
            public bool Machine;
            public float Age, Still;
            public Vector3 Last;
        }

        public const float Speed = 14f;   // ~10 m range with the heavy stone gravity
        const float MaxAge = 6f;

        /// <summary>Where is a stone that moved from a to b? (host: silo/hopper/belt geometry)</summary>
        public Func<Vector3, Vector3, Target> Classify;
        /// <summary>A flight ended: flight, target (Miss = came to rest elsewhere), where.</summary>
        public event Action<Flight, Target, Vector3> Landed;

        Mesh[] _meshes;
        Material[] _mats;
        Collider _ignore;
        LineRenderer _arc;
        PhysicsMaterial _pm;
        readonly List<Flight> _flying = new List<Flight>();
        readonly Vector3[] _pts = new Vector3[90];
        int _seed;

        public bool Aiming { get; private set; }
        /// <summary>The arc of the current aim ends over this (host shows "into the hopper" etc.).</summary>
        public Target AimTarget { get; private set; }
        public int Flying => _flying.Count;

        public void Init(Mesh[] meshes, Material[] mats, Material arcMat, Collider ignore)
        {
            _meshes = meshes;
            _mats = mats;
            _ignore = ignore;
            _pm = new PhysicsMaterial("Thrown") { dynamicFriction = 0.9f, staticFriction = 1.1f, bounciness = 0.12f };
            var go = new GameObject("ThrowArc");
            go.transform.SetParent(transform, false);
            _arc = go.AddComponent<LineRenderer>();
            _arc.sharedMaterial = arcMat;
            _arc.widthMultiplier = 0.03f;
            _arc.numCapVertices = 2;
            _arc.textureMode = LineTextureMode.Tile;
            _arc.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _arc.receiveShadows = false;
            _arc.enabled = false;
        }

        static Vector3 Gravity => Physics.gravity * KW.Presentation.World.LooseStones.GravityScale;

        /// <summary>Shows the flight arc from `from` along `dir` until it hits something (or 3 s).</summary>
        public void Aim(Vector3 from, Vector3 dir)
        {
            Aiming = true;
            var v = dir.normalized * Speed;
            var p = from;
            int n = 0;
            const float dt = 0.03f;
            var target = new Target();
            _pts[n++] = p;
            for (int i = 0; i < _pts.Length - 1; i++)
            {
                var q = p + v * dt + Gravity * (0.5f * dt * dt);
                v += Gravity * dt;
                if (Classify != null && target.Hit == KW.Core.GameSession.ThrowHit.Miss)
                {
                    var t = Classify(p, q);
                    if (t.Hit != KW.Core.GameSession.ThrowHit.Miss || t.Crow) { target = t; _pts[n++] = q; break; }
                }
                if (Physics.Linecast(p, q, out var hit, ~0, QueryTriggerInteraction.Ignore) && hit.collider != _ignore)
                {
                    _pts[n++] = hit.point;
                    break;
                }
                _pts[n++] = q;
                p = q;
            }
            AimTarget = target;
            // the first 0.7 m stay hidden: right in front of the eye the line would be a broad white band
            int first = 0;
            while (first < n - 2 && (_pts[first] - from).sqrMagnitude < 0.49f) first++;
            _arc.positionCount = n - first;
            for (int i = first; i < n; i++) _arc.SetPosition(i - first, _pts[i]);
            _arc.enabled = true;
            // gold when it will land in something, white otherwise; fades in near the hand
            bool onTarget = target.Hit != KW.Core.GameSession.ThrowHit.Miss || target.Crow;
            var c = onTarget ? new Color(1f, 0.8f, 0.2f) : new Color(1f, 1f, 1f);
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(onTarget ? 0.95f : 0.6f, 0.25f), new GradientAlphaKey(0.35f, 1f) });
            _arc.colorGradient = grad;
        }

        public void StopAim()
        {
            Aiming = false;
            if (_arc != null) _arc.enabled = false;
        }

        /// <summary>The stone leaves the hand.</summary>
        public Flight Throw(Vector3 from, Vector3 dir, double value, bool machine)
        {
            StopAim();
            var go = new GameObject("Thrown");
            go.transform.position = from;
            go.transform.rotation = UnityEngine.Random.rotation;
            var rng = new System.Random(++_seed * 7919);
            var mesh = _meshes[rng.Next(_meshes.Length)];
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _mats[rng.Next(_mats.Length)];
            KW.Presentation.Feedback.StoneSeed.Apply(mr);
            go.transform.localScale = Vector3.one * 0.85f;
            // its own shape as a convex collider (like the loose stones): flat sides stop it, it does not roll like a ball
            var col = go.AddComponent<MeshCollider>();
            col.sharedMesh = mesh;
            col.convex = true;
            col.sharedMaterial = _pm;
            if (_ignore != null) Physics.IgnoreCollision(col, _ignore);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.6f;
            rb.angularDamping = 2.5f;
            rb.useGravity = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearVelocity = dir.normalized * Speed;
            rb.angularVelocity = UnityEngine.Random.insideUnitSphere * 9f;
            var f = new Flight { Go = go, Body = rb, Value = value, Machine = machine, Last = from };
            _flying.Add(f);
            return f;
        }

        void FixedUpdate()
        {
            var extra = Physics.gravity * (KW.Presentation.World.LooseStones.GravityScale - 1f);
            for (int i = _flying.Count - 1; i >= 0; i--)
            {
                var f = _flying[i];
                if (f.Go == null) { _flying.RemoveAt(i); continue; }
                f.Body.AddForce(extra, ForceMode.Acceleration);
                f.Age += Time.fixedDeltaTime;
                var p = f.Body.position;
                var t = Classify != null ? Classify(f.Last, p) : new Target();
                f.Last = p;
                bool slow = f.Body.linearVelocity.sqrMagnitude < 0.09f;
                f.Still = slow ? f.Still + Time.fixedDeltaTime : 0f;
                bool miss = t.Hit == KW.Core.GameSession.ThrowHit.Miss && (t.Crow || f.Still > 0.35f || f.Age > MaxAge || p.y < -5f);
                if (t.Hit == KW.Core.GameSession.ThrowHit.Miss && !miss) continue;
                _flying.RemoveAt(i);
                Destroy(f.Go);
                Landed?.Invoke(f, t, p);
            }
        }

        void OnDestroy()
        {
            foreach (var f in _flying) if (f.Go != null) Destroy(f.Go);
            _flying.Clear();
        }
    }
}
