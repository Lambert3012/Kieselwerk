using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace KW.Presentation.Player
{
    /// <summary>
    /// First-person view model built from the Blender models (tools/blender/build_viewmodel.py):
    /// right arm with the current shovel, left arm carrying the container with a visible pebble fill.
    /// The arm FBX is a left arm after the axis conversion (Unity X = -Blender X), so the right side is mirrored.
    ///
    /// Animation (all procedural, spring driven so nothing snaps):
    /// - digging plays a full cycle: wind-up, thrust into the gravel (impact kick), wrist roll with the load on the
    ///   blade, lift with weight, toss towards the bucket, back. Holding the button loops the cycle; every dig event
    ///   adds a kick on top, so fast cooldowns still feel punchy.
    /// - walking: figure-eight bob, stronger when sprinting; idle breathing; look sway with lag.
    /// - the bucket hangs heavier the fuller it is and swings like a pendulum when you turn.
    /// - selling: the bucket arcs up and tips out.
    /// </summary>
    public sealed class ToolView : MonoBehaviour
    {
        public GameObject ArmPrefab, FillPrefab;
        public GameObject[] ShovelPrefabs;     // index 0 = shovel level 1
        public GameObject[] BucketPrefabs;     // index 0..2
        public Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        /// <summary>Pebble meshes/materials of the heap: the bucket fill is topped with single stones.</summary>
        public Mesh[] StoneMeshes;
        public Material[] StoneMats;
        Transform _fillStones;

        Transform _right, _left, _shovel, _bucket, _fill, _bladeLoad;
        float _sellPour;
        int _builtShovel = -1, _builtBin = -1;
        float _fillTarget, _fillShown;
        float _fillBottom, _fillTop, _fillRadius, _fillTaper = 0.82f, _fillSquash = 1f;   // tub: narrower bottom, oval
        Vector3 _fillCenter;
        /// <summary>Rest pose of the shovel hand (tuned live; position in head space, euler degrees).</summary>
        public Vector3 RestPosR = new Vector3(0.22f, -0.26f, 0.36f), RestRotR = new Vector3(12, 5, 4);
        readonly Vector3 _restL = new Vector3(-0.4f, -0.17f, 0.56f);
        /// <summary>Live checks: hold the dig cycle at this phase (0..1), negative = normal.</summary>
        public float TestCycle = -1f;
        /// <summary>Slides the shovel in the fist (the hand grips mid-shaft, so the blade is close and in view).</summary>
        public Vector3 ShovelOffset = Vector3.zero;
        // how far the fist sits down the shaft per shovel level (the short sand shovel is held at its end)
        static readonly float[] GripSlide = { 0f, 0.24f, 0.32f, 0.36f, 0.36f, 0.38f, 0.38f };
        Quaternion _lastHead;
        Vector2 _sway;
        float _breath;

        // dig cycle
        /// <summary>Length of one dig cycle; the game sets it from the dig cooldown so every thrust is a dig.</summary>
        public float CyclePeriod = 0.52f;
        const float ThrustPhase = 0.27f;   // where the blade meets the gravel
        float _phaseFix;                   // phase still to be caught up (spread over a few frames)
        float _cycle = -1f;            // 0..1 while a cycle plays, -1 = resting
        float _digHold;                // > 0: the player is still digging, loop the cycle
        // springs (position offset + euler offset) for both hands
        Vector3 _pR, _vR, _aR, _avR, _pL, _vL, _aL, _avL;
        float _bucketSwing, _bucketSwingV;

        public void Init(Transform head)
        {
            transform.SetParent(head, false);
            _right = new GameObject("RightHand").transform;
            _right.SetParent(transform, false);
            _left = new GameObject("LeftHand").transform;
            _left.SetParent(transform, false);
            _lastHead = head.rotation;
            var armR = Spawn(ArmPrefab, _right);
            armR.localScale = new Vector3(-1, 1, 1);
            Spawn(ArmPrefab, _left);
        }

        /// <summary>Beats of the dig cycle for sound: 0 = wind-up (swing starts), 1 = toss towards the bucket.</summary>
        public event System.Action<int> Beat;
        /// <summary>Stones ride on the blade right now (between thrust and toss).</summary>
        public bool BladeLoaded => _bladeLoad != null && _bladeLoad.gameObject.activeSelf;
        /// <summary>Where the load on the blade is, in world space.</summary>
        public Vector3 BladeLoadPosition => _bladeLoad != null ? _bladeLoad.position : transform.position;
        /// <summary>How full the bucket looks (0..1, smoothed).</summary>
        public float FillShown => _fillShown;

        /// <summary>A dig happened: start / keep the dig cycle and kick the arm.</summary>
        public void Swing()
        {
            _digHold = Mathf.Max(0.42f, CyclePeriod * 1.2f);
            // the dig happens now, so the blade must hit now: a fresh cycle starts just before the thrust,
            // a running one is pulled softly into step (the pose springs hide the correction)
            if (_cycle < 0) { _cycle = ThrustPhase - 0.07f; _phaseFix = 0; }
            else
            {
                float err = ThrustPhase - _cycle;
                err -= Mathf.Round(err);           // shortest way round the cycle
                _phaseFix = err;
            }
            // impact: forward-down shove with a twist (adds to whatever the cycle does)
            _vR += new Vector3(-0.08f, -0.3f, 0.55f);
            _avR += new Vector3(55f, -14f, 10f);
        }

        public void Pour() => _sellPour = 1f;
        /// <summary>A stone lands in the bucket: it dips, tips a little and wobbles (weight 1 = one hand-sized stone).</summary>
        public void Catch(float weight)
        {
            weight = Mathf.Clamp(weight, 0.2f, 3f);
            _vL += new Vector3(Random.Range(-0.04f, 0.04f), -0.22f, 0.03f) * weight;
            _avL += new Vector3(-26f, 0, Random.Range(-14f, 14f)) * weight;
            _bucketSwingV += Random.Range(-0.5f, 0.5f) * weight;
        }
        public void SetFill(float frac) => _fillTarget = Mathf.Clamp01(frac);
        /// <summary>Stones carried without a bucket (hand / pockets): the first one sits in the left fist.</summary>
        public int Held;
        /// <summary>Container levels below this are carried by hand (Hand, trouser pockets) - no bucket in view.</summary>
        public const int FirstBucketLevel = 2;
        Transform[] _held;
        float[] _heldPop;

        public void SetTools(int shovelLevel, int binLevel)
        {
            if (shovelLevel != _builtShovel) { BuildShovel(shovelLevel); _builtShovel = shovelLevel; }
            if (binLevel != _builtBin) { BuildBucket(binLevel); _builtBin = binLevel; }
        }

        Transform Spawn(GameObject prefab, Transform parent)
        {
            var go = Instantiate(prefab, parent, false);
            go.layer = gameObject.layer;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var key = mats[i] != null ? mats[i].name.Replace(" (Instance)", "") : "";
                    if (Materials.TryGetValue(key, out var m)) mats[i] = m;
                }
                r.sharedMaterials = mats;
            }
            return go.transform;
        }

        void BuildShovel(int level)
        {
            if (_shovel != null) Destroy(_shovel.gameObject);
            _shovel = null;
            _bladeLoad = null;
            if (level <= 0 || ShovelPrefabs == null || ShovelPrefabs.Length == 0) return;
            _shovel = Spawn(ShovelPrefabs[Mathf.Clamp(level - 1, 0, ShovelPrefabs.Length - 1)], _right);
            _shovel.localScale = new Vector3(-1, 1, 1);
            ShovelOffset = new Vector3(0, 0, -GripSlide[Mathf.Clamp(level - 1, 0, GripSlide.Length - 1)]);   // checked from a side camera
            // a small heap of stones that rides on the blade between thrust and toss
            if (FillPrefab != null && BladeCentre(_shovel, out var centre, out float width))
            {
                _bladeLoad = Spawn(FillPrefab, _shovel);
                _bladeLoad.localPosition = centre + new Vector3(0, 0.012f, 0);
                _bladeLoad.localRotation = Quaternion.identity;
                _bladeLoad.localScale = new Vector3(width * 0.32f, width * 0.22f, width * 0.32f);
                _bladeLoad.gameObject.SetActive(false);
            }
        }

        /// <summary>Centre and width of the blade: the vertices farthest from the grip (the origin).</summary>
        static bool BladeCentre(Transform shovel, out Vector3 centre, out float width)
        {
            centre = Vector3.zero;
            width = 0.2f;
            var mf = shovel.GetComponentInChildren<MeshFilter>();
            if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) return false;
            var vs = mf.sharedMesh.vertices;
            float max = 0;
            foreach (var v in vs) max = Mathf.Max(max, v.sqrMagnitude);
            float lim = max * 0.78f * 0.78f;
            Vector3 sum = Vector3.zero, mn = Vector3.one * 1e9f, mx = -Vector3.one * 1e9f;
            int n = 0;
            foreach (var v in vs)
            {
                if (v.sqrMagnitude < lim) continue;
                sum += v; n++;
                mn = Vector3.Min(mn, v); mx = Vector3.Max(mx, v);
            }
            if (n == 0) return false;
            // the mesh can sit under a child transform: express it in the shovel root's space
            centre = shovel.InverseTransformPoint(mf.transform.TransformPoint(sum / n));
            var size = mx - mn;
            width = Mathf.Max(0.08f, Mathf.Min(size.x, size.z) > 0.02f ? Mathf.Max(size.x, size.z) : 0.2f);
            width = Mathf.Min(width, 0.5f);
            return true;
        }

        void BuildBucket(int level)
        {
            if (_bucket != null) Destroy(_bucket.gameObject);
            _bucket = null;
            if (level < FirstBucketLevel)
            {
                // no container yet: the stone is held in the left hand (pockets: the others are in the trousers)
                if (_fill != null) Destroy(_fill.gameObject);
                if (_fillStones != null) Destroy(_fillStones.gameObject);
                _fill = null; _fillStones = null;
                BuildHeldStones();
                return;
            }
            if (_held != null) { foreach (var h in _held) if (h != null) Destroy(h.gameObject); _held = null; }
            level -= FirstBucketLevel;
            int idx = Mathf.Clamp(level, 0, BucketPrefabs.Length - 1);
            _bucket = Spawn(BucketPrefabs[idx], _left);
            // bigger containers than the tub are not carried by hand yet: grow the tub a little per level (#64 follow-up)
            float grow = (idx == 2 ? 0.72f : 1f) * (1f + Mathf.Max(0, level - 2) * 0.04f);
            _bucket.localScale = Vector3.one * grow;
            // fill geometry matches build_viewmodel.py
            if (idx < 2)
            {
                float r = idx == 0 ? 0.11f : 0.14f, h = idx == 0 ? 0.24f : 0.3f;
                _fillCenter = Vector3.zero;
                _fillTop = -0.135f; _fillBottom = -0.12f - h + 0.02f; _fillRadius = r * 0.92f;
                _fillTaper = 0.82f; _fillSquash = 1f;
            }
            else
            {
                _fillCenter = new Vector3(0.23f, 0, 0);
                _fillTop = -0.045f; _fillBottom = -0.23f; _fillRadius = 0.185f;
                _fillTaper = 0.74f; _fillSquash = 0.78f;   // matches the tapered oval tub (build_viewmodel.py)
            }
            _fillCenter *= grow; _fillTop *= grow; _fillBottom *= grow; _fillRadius *= grow;
            if (_fill != null) Destroy(_fill.gameObject);
            _fill = Spawn(FillPrefab, _left);
            if (_fillStones != null) Destroy(_fillStones.gameObject);
            _fillStones = BuildFillStones(_left, _fillRadius);
        }

        /// <summary>A stone in the left fist (shown while Held > 0), springing in when it is picked up.</summary>
        void BuildHeldStones()
        {
            if (_held != null) return;
            if (StoneMeshes == null || StoneMeshes.Length == 0 || StoneMats == null || StoneMats.Length == 0) return;
            _held = new Transform[1];
            _heldPop = new float[1];
            var go = new GameObject("HeldStone");
            go.layer = gameObject.layer;
            go.AddComponent<MeshFilter>().sharedMesh = StoneMeshes[3 % StoneMeshes.Length];
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = StoneMats[0];
            KW.Presentation.Feedback.StoneSeed.Apply(r);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            go.transform.SetParent(_left, false);
            go.transform.localPosition = HeldPos;
            go.transform.localRotation = Quaternion.Euler(20, 40, 10);
            go.transform.localScale = Vector3.one * 0.3f;
            go.SetActive(false);
            _held[0] = go.transform;
        }

        /// <summary>Where the carried stone sits relative to the left fist (checked in the ego view).</summary>
        public Vector3 HeldPos = new Vector3(0.0f, 0.005f, 0.012f);
        int _heldShown;

        /// <summary>Single stones on top of the fill disc: the bucket looks filled with loose stones.</summary>
        Transform BuildFillStones(Transform parent, float radius)
        {
            if (StoneMeshes == null || StoneMeshes.Length == 0 || StoneMats == null || StoneMats.Length == 0) return null;
            var root = new GameObject("FillStones").transform;
            root.SetParent(parent, false);
            var rng = new System.Random(21);
            int n = 28;
            for (int i = 0; i < n; i++)
            {
                // sunflower spread over the disc, a little jitter, smaller towards the rim
                float a = i * 2.39996f, d = Mathf.Sqrt((i + 0.5f) / n) * radius * 0.82f;
                var go = new GameObject("S");
                go.layer = gameObject.layer;
                go.AddComponent<MeshFilter>().sharedMesh = StoneMeshes[rng.Next(StoneMeshes.Length)];
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = StoneMats[rng.Next(StoneMats.Length)];
                KW.Presentation.Feedback.StoneSeed.Apply(r);    // the bucket moves with the camera: fixed tint
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                go.transform.SetParent(root, false);
                go.transform.localPosition = new Vector3(Mathf.Cos(a) * d, (float)rng.NextDouble() * 0.012f, Mathf.Sin(a) * d);
                go.transform.localRotation = Quaternion.Euler(rng.Next(-40, 40), rng.Next(360), rng.Next(-40, 40));
                float s = radius * 1.8f * (1.3f - 0.5f * d / radius) * (0.7f + 0.5f * (float)rng.NextDouble());
                go.transform.localScale = new Vector3(s * (0.8f + 0.4f * (float)rng.NextDouble()), s, s * (0.8f + 0.4f * (float)rng.NextDouble()));
            }
            root.gameObject.SetActive(false);
            return root;
        }

        static float Ease(float t) => t * t * (3f - 2f * t);

        /// <summary>Pose offset of the right hand along the dig cycle: (position, euler).</summary>
        static void DigPose(float c, out Vector3 pos, out Vector3 rot, out bool loaded)
        {
            // key poses: rest, wind-up, thrust (in the gravel), scoop (roll + lift), toss (over the bucket), rest
            Vector3[] P =
            {
                Vector3.zero,
                new Vector3(0.02f, 0.06f, -0.07f),     // wind-up: back and up
                new Vector3(-0.03f, -0.11f, 0.2f),     // thrust: forward and down into the heap
                new Vector3(-0.05f, 0.01f, 0.12f),     // scoop: wrist rolls, lifts with the load
                new Vector3(-0.16f, 0.07f, 0.07f),     // toss: across to the bucket on the left
                Vector3.zero,
            };
            Vector3[] R =
            {
                Vector3.zero,
                new Vector3(-12f, 4f, 2f),
                new Vector3(9f, -3f, -3f),
                new Vector3(-13f, -4f, -8f),
                new Vector3(-12f, -15f, 22f),           // blade tipped towards the bucket
                Vector3.zero,
            };
            float[] T = { 0f, 0.16f, 0.3f, 0.52f, 0.76f, 1f };
            int i = 0;
            while (i < T.Length - 2 && c > T[i + 1]) i++;
            float k = Ease(Mathf.Clamp01((c - T[i]) / (T[i + 1] - T[i])));
            pos = Vector3.Lerp(P[i], P[i + 1], k);
            rot = Vector3.Lerp(R[i], R[i + 1], k);
            loaded = c > 0.31f && c < 0.8f;
        }

        static void Spring(ref Vector3 x, ref Vector3 v, Vector3 target, float freq, float damping, float dt)
        {
            // semi-implicit damped spring (frequency in Hz, damping ratio)
            float w = 2f * Mathf.PI * freq;
            v += (-(x - target) * w * w - v * 2f * damping * w) * dt;
            x += v * dt;
        }

        public void Tick(float dt, float bobPhase, bool moving)
        {
            dt = Mathf.Min(dt, 0.05f);
            var head = transform.parent;
            var delta = Quaternion.Inverse(_lastHead) * head.rotation;
            _lastHead = head.rotation;
            var e = delta.eulerAngles;
            float dx = Mathf.DeltaAngle(0, e.y), dy = Mathf.DeltaAngle(0, e.x);
            _sway = Vector2.Lerp(_sway, new Vector2(-dx, dy) * 0.004f, dt * 8f);
            _sway = Vector2.ClampMagnitude(_sway, 0.05f);
            _breath += dt * 1.6f;

            // walking: figure-eight, idle: breathing
            float bob = moving ? Mathf.Sin(bobPhase) * 0.014f : Mathf.Sin(_breath) * 0.003f;
            float bobX = moving ? Mathf.Cos(bobPhase * 0.5f) * 0.012f : 0;
            float bobRoll = moving ? Mathf.Cos(bobPhase * 0.5f) * 2.5f : 0;

            // dig cycle
            _digHold -= dt;
            if (_cycle >= 0)
            {
                float before = _cycle;
                float fix = _phaseFix * Mathf.Min(1f, dt * 14f);
                _phaseFix -= fix;
                _cycle += dt / CyclePeriod + fix;
                if (_cycle < 0) _cycle += 1f;
                if (before < 0.17f && _cycle >= 0.17f) Beat?.Invoke(0);
                if (before < 0.6f && _cycle >= 0.6f) Beat?.Invoke(1);
                if (_cycle >= 1f) _cycle = _digHold > 0 ? _cycle - 1f : -1f;
            }
            Vector3 digPos = Vector3.zero, digRot = Vector3.zero;
            bool loaded = false;
            if (TestCycle >= 0) DigPose(TestCycle, out digPos, out digRot, out loaded);
            else if (_cycle >= 0) DigPose(_cycle, out digPos, out digRot, out loaded);
            if (_bladeLoad != null && _bladeLoad.gameObject.activeSelf != loaded) _bladeLoad.gameObject.SetActive(loaded);

            // right hand: spring towards the cycle pose (soft, slightly bouncy), kicks add velocity
            Spring(ref _pR, ref _vR, digPos, 6.5f, 0.55f, dt);
            Spring(ref _aR, ref _avR, digRot, 6.5f, 0.5f, dt);
            if (_shovel != null && _shovel.localPosition != ShovelOffset) _shovel.localPosition = ShovelOffset;
            _right.localPosition = RestPosR + _pR + new Vector3(bobX + _sway.x, bob + _sway.y, 0);
            _right.localRotation = Quaternion.Euler(RestRotR.x + _aR.x, RestRotR.y + _aR.y + _sway.x * 60f, RestRotR.z + _aR.z + bobRoll);

            // left hand: weight of the load, pendulum swing from turning, pour arc when selling
            _sellPour = Mathf.MoveTowards(_sellPour, 0, dt * 1.4f);
            float p = Mathf.Sin(_sellPour * Mathf.PI);
            float weight = _fillShown * 0.035f;
            var targetL = new Vector3(0.14f * p, 0.08f * p - weight, 0.06f * p);
            Spring(ref _pL, ref _vL, targetL, 4.5f, 0.6f, dt);
            Spring(ref _aL, ref _avL, new Vector3(10 * p, 0, -75 * p), 4f, 0.65f, dt);
            float swingForce = -dx * 0.9f;
            _bucketSwingV += (swingForce - _bucketSwing * 40f - _bucketSwingV * 3.5f) * dt * (1.2f - _fillShown * 0.5f);
            _bucketSwing += _bucketSwingV * dt;
            _bucketSwing = Mathf.Clamp(_bucketSwing, -0.5f, 0.5f);
            _left.localPosition = _restL + _pL + new Vector3(-bobX + _sway.x, bob * 1.25f + _sway.y, 0);
            _left.localRotation = Quaternion.Euler(-14 + _aL.x - weight * 120f, 24 + _sway.x * 40f, -8 + _aL.z + _bucketSwing * 25f - bobRoll);

            if (_held != null && _held[0] != null)
            {
                bool show = Held > 0;
                if (show && _heldShown == 0) _heldPop[0] = 1f;      // just picked up: springs into the fist
                _heldShown = show ? 1 : 0;
                _held[0].gameObject.SetActive(show);
                _heldPop[0] = Mathf.MoveTowards(_heldPop[0], 0f, dt * 4f);
                float pop = 1f + Mathf.Sin(_heldPop[0] * Mathf.PI) * 0.25f;
                _held[0].localPosition = HeldPos;
                _held[0].localScale = Vector3.one * 0.3f * pop;
            }
            _fillShown = Mathf.MoveTowards(_fillShown, _fillTarget, dt * 1.8f);
            if (_fill != null)
            {
                _fill.gameObject.SetActive(_fillShown > 0.01f);
                float y = Mathf.Lerp(_fillBottom, _fillTop, _fillShown);
                float r = _fillRadius * Mathf.Lerp(_fillTaper, 1f, _fillShown);
                _fill.localPosition = _fillCenter + new Vector3(0, y, 0);
                _fill.localScale = new Vector3(r, r * 0.6f, r * _fillSquash);
                if (_fillStones != null)
                {
                    _fillStones.gameObject.SetActive(_fillShown > 0.01f);
                    _fillStones.localPosition = _fillCenter + new Vector3(0, y + r * 0.04f, 0);
                    float k = r / Mathf.Max(0.001f, _fillRadius);
                    _fillStones.localScale = new Vector3(k, k, k * _fillSquash);
                }
            }
        }
    }
}
