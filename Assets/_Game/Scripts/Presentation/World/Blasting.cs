using System;
using System.Collections.Generic;
using KW.Core;
using KW.Presentation.Audio;
using KW.Presentation.Feedback;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// Blasting charges ("Sprengladung", design pass 03.12. - the big moment of the yard): the player plants a charge
    /// on the mountain (G / Y), the fuse burns with sparks while the detonator beeps faster, then it goes off: a white
    /// flash, a fireball, a dust column and a ring of dust along the ground, the stones of a whole crater are blown out
    /// (sold on the spot, the slope runs in after it), loose pebbles rain down and a handful of boulders tumble down the
    /// slope - they stay lying until the player breaks them up with the shovel (extra money at the hand price).
    /// Charges come back on their own (one every <see cref="RegenTime"/> s, at most <see cref="MaxCharges"/>); they are
    /// unlocked with the first machine. Model: tools/blender/build_dynamite.py → Resources/Models/Dynamite.
    /// </summary>
    public sealed class Blasting : MonoBehaviour
    {
        public const int MaxCharges = 3;
        public const float RegenTime = 75f, Fuse = 3.2f, Radius = 4.2f;

        GameSession _s;
        internal Fx _fx;
        internal SoundKit _snd;
        Transform _player;
        Action<float> _shake;
        GameObject _prefab;
        Mesh[] _rockMeshes;
        Material _rockMat, _fireMat;
        Material[] _rockMats;
        ParticleSystem _fire;
        AudioClip _boom, _beep;
        readonly List<Boulder> _boulders = new List<Boulder>();
        int _live;   // charges burning right now

        public int Charges { get; private set; } = MaxCharges;
        public float Regen { get; private set; }   // 0..1 progress to the next charge
        public bool Unlocked => _s != null && _s.State.machines.Count > 0;
        public event Action<int, double, Vector3> Blasted;   // stones, money, where

        /// <summary>rocks/rockMats: the hand-made hero pebbles and their textured materials (paired by index).</summary>
        public void Init(GameSession s, Fx fx, SoundKit snd, Transform player, Action<float> shake, Mesh[] rocks, Material[] rockMats)
        {
            _s = s; _fx = fx; _snd = snd; _player = player; _shake = shake;
            _rockMeshes = rocks; _rockMats = rockMats;
            _rockMat = rockMats != null && rockMats.Length > 0 ? rockMats[0] : null;
            _prefab = Resources.Load<GameObject>("Models/Dynamite");
            var fm = Resources.Load<Material>("M_Fire");
            _fireMat = fm != null ? new Material(fm) : null;
            _fire = MakeFire();
            _boom = MakeBoom();
            _beep = MakeBeep();
        }

        void Update()
        {
            if (_s == null) return;
            if (Charges < MaxCharges)
            {
                Regen += Time.deltaTime / RegenTime;
                if (Regen >= 1f) { Regen = 0f; Charges++; }
            }
            else Regen = 0f;
        }

        /// <summary>Plants a charge at a point of the gravel (the crosshair). False when none is left or locked.</summary>
        public bool Plant(Vector3 at, Vector3 lookDir)
        {
            if (!Unlocked || Charges <= 0 || _prefab == null || _live >= 2) return false;
            Charges--;
            _live++;
            at.y = _s.Field.SampleHeight(at.x, at.z);
            var go = Instantiate(_prefab, transform);
            go.name = "Charge";
            var flat = lookDir; flat.y = 0;
            if (flat.sqrMagnitude < 0.01f) flat = Vector3.forward;
            // lies on the slope, long side across the view, slightly dug in
            var n = Normal(at.x, at.z);
            go.transform.SetPositionAndRotation(at - n * 0.03f, Quaternion.LookRotation(Vector3.ProjectOnPlane(flat, n), n) * Quaternion.Euler(0, 90f, 0));
            go.transform.localScale = Vector3.one * 1.6f;   // readable from a few metres
            go.AddComponent<Charge>().Init(this, at);
            _snd.PlayAt(_snd.Thud, at, 0.5f, 1.5f, 25f);
            _snd.PlayAnyAt(_snd.Pebble, at, 0.4f, 0.1f, 25f);
            _fx.Dust(at + Vector3.up * 0.1f, 0.4f, new Color(0.85f, 0.78f, 0.66f, 0.5f), 3);
            return true;
        }

        Vector3 Normal(float x, float z)
        {
            const float e = 0.6f;
            float hx = _s.Field.SampleHeight(x + e, z) - _s.Field.SampleHeight(x - e, z);
            float hz = _s.Field.SampleHeight(x, z + e) - _s.Field.SampleHeight(x, z - e);
            return new Vector3(-hx, 2f * e, -hz).normalized;
        }

        /// <summary>The shovel hits a boulder near the dig point: it breaks up (true = the dig is used up).</summary>
        public bool HitBoulder(Vector3 at)
        {
            for (int i = 0; i < _boulders.Count; i++)
            {
                var b = _boulders[i];
                if (b == null) { _boulders.RemoveAt(i--); continue; }
                if ((b.transform.position - at).sqrMagnitude > (b.Size * 0.75f + 0.9f) * (b.Size * 0.75f + 0.9f)) continue;
                if (!b.Hit()) return true;   // took a hit, not broken yet
                Break(b, true);
                return true;
            }
            return false;
        }

        /// <summary>Nearest boulder lying still that no drone has taken yet (claims it), or null.</summary>
        internal Boulder Claim(Vector3 from)
        {
            Boulder best = null;
            float bd = float.MaxValue;
            foreach (var b in _boulders)
            {
                if (b == null || b.Claimed || !b.Resting) continue;
                float d = (b.transform.position - from).sqrMagnitude;
                if (d < bd) { bd = d; best = b; }
            }
            if (best != null) best.Claimed = true;
            return best;
        }

        /// <summary>Breaks a boulder up: stones paid, burst of pebbles, dust, sound (by hand: coins + shake).</summary>
        internal int Break(Boulder b, bool byHand)
        {
            if (b == null) return 0;
            int stones = Mathf.RoundToInt(80f * b.Size * b.Size * b.Size) + 20;
            {
                double v = _s.BreakBoulder(stones);
                var p = b.transform.position;
                _fx.PebbleBurst(p + Vector3.up * 0.3f, 26, 0.9f * b.Size, new Color(0.74f, 0.68f, 0.6f));
                _fx.Dust(p + Vector3.up * 0.4f, 1.4f * b.Size, new Color(0.84f, 0.78f, 0.68f, 0.6f), 8);
                if (byHand) _fx.CoinBurst(p + Vector3.up * 0.6f, 6);
                _snd.PlayAt(_snd.Thud, p, 0.7f, 0.8f, 30f);
                _snd.PlayAnyAt(_snd.Crunch, p, 0.8f, 0.1f, 30f);
                if (byHand) { _snd.Play(_snd.JuiceKaChing, 0.35f, 1.1f, 0.08f); _shake?.Invoke(0.05f); }
                Blasted?.Invoke(stones, v, p);
                _boulders.Remove(b);
                Destroy(b.gameObject);
            }
            return stones;
        }

        // ------------------------------------------------------------ the blast

        void Explode(Vector3 at)
        {
            _live = Mathf.Max(0, _live - 1);
            float d = _player == null ? 0f : Vector3.Distance(_player.position, at);
            float k = Mathf.Clamp01(1.25f - d / 60f);
            // the crater: as many stones as the shovel would take in ~70 grabs, at least a proper hole
            int want = Mathf.Max(5000, 120 * _s.Economy.Shovel.perScoop);   // ~63 stones per metre of a cell: a 1.5 m crater
            int got = _s.Blast(at.x, at.z, Radius, want, out double money);
            Blasted?.Invoke(got, money, at);

            // flash + fireball + smoke
            var flash = new GameObject("BlastFlash").AddComponent<Light>();
            flash.type = LightType.Point; flash.range = 45f; flash.color = new Color(1f, 0.78f, 0.45f); flash.intensity = 0f;
            flash.shadows = LightShadows.None;
            flash.transform.position = at + Vector3.up * 1.6f;
            flash.gameObject.AddComponent<FlashFade>();
            if (_fire != null)
            {
                var ep = new ParticleSystem.EmitParams();
                for (int i = 0; i < 80; i++)
                {
                    var dir = UnityEngine.Random.onUnitSphere; dir.y = Mathf.Abs(dir.y) * 1.3f + 0.15f;
                    ep.position = at + Vector3.up * 0.6f + dir * 0.5f;
                    ep.velocity = dir.normalized * UnityEngine.Random.Range(3f, 13f);
                    ep.startSize = UnityEngine.Random.Range(3.5f, 8f);
                    ep.startLifetime = UnityEngine.Random.Range(0.6f, 1.4f);
                    ep.startColor = Color.white;
                    _fire.Emit(ep, 1);
                }
            }
            // dust: a fast ring rolling out along the ground, a thick column, a slow mushroom on top (lingers ~8 s)
            var dustCol = new Color(0.82f, 0.74f, 0.62f, 0.9f);
            for (int i = 0; i < 28; i++)
            {
                float a = (i + UnityEngine.Random.value * 0.5f) / 28f * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var q = at + dir * 1.5f;
                q.y = _s.Field.SampleHeight(q.x, q.z) + 0.8f;
                _fx.Cloud(q, dir * UnityEngine.Random.Range(9f, 16f) + Vector3.up * 1.2f, UnityEngine.Random.Range(2.5f, 4f), dustCol, UnityEngine.Random.Range(3f, 5f));
            }
            for (int i = 0; i < 40; i++)
            {
                var dir = UnityEngine.Random.insideUnitSphere; dir.y = 0;
                var c = Color.Lerp(dustCol, new Color(0.45f, 0.41f, 0.37f, 0.95f), UnityEngine.Random.value * 0.7f);
                _fx.Cloud(at + Vector3.up * UnityEngine.Random.Range(0.5f, 3f) + dir, dir * 2f + Vector3.up * UnityEngine.Random.Range(6f, 16f), UnityEngine.Random.Range(3f, 5.5f), c, UnityEngine.Random.Range(5f, 8.5f));
            }
            _fx.PebbleBurst(at + Vector3.up * 0.5f, 140, 5.5f, new Color(0.78f, 0.72f, 0.64f));
            // boulders tumbling down the slope
            int n = UnityEngine.Random.Range(4, 7);
            for (int i = 0; i < n; i++) SpawnBoulder(at);
            // sound + feel
            float v = Mathf.Clamp01(1.3f - d / 120f);
            if (_boom != null) _snd.Play(_boom, 1.0f * v, UnityEngine.Random.Range(0.92f, 1.04f), d / 340f);
            _snd.Play(_snd.SiloRumble, 0.8f * v, 0.55f, 0.1f + d / 340f);
            _snd.PlayAny(_snd.Crunch, 0.7f * v);
            _shake?.Invoke(0.16f * k + 0.02f);
        }

        System.Collections.IEnumerator Mushroom(Vector3 at)
        {
            for (int i = 0; i < 16; i++)
            {
                yield return new WaitForSeconds(0.08f);
                var dir = UnityEngine.Random.insideUnitSphere; dir.y = 0;
                _fx.Cloud(at + Vector3.up * (4f + i * 0.9f) + dir * 1.5f, dir * 3f + Vector3.up * 3.5f, 5f + i * 0.4f, new Color(0.62f, 0.57f, 0.5f, 0.85f), 7f + UnityEngine.Random.value * 2f);
            }
        }

        void SpawnBoulder(Vector3 at)
        {
            if (_rockMeshes == null || _rockMeshes.Length == 0 || _rockMat == null) return;
            var go = new GameObject("Boulder");
            go.transform.SetParent(transform, false);
            int pick = UnityEngine.Random.Range(0, _rockMeshes.Length);
            go.AddComponent<MeshFilter>().sharedMesh = _rockMeshes[pick];
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _rockMats != null && _rockMats.Length > 0 ? _rockMats[pick % _rockMats.Length] : _rockMat;
            float size = UnityEngine.Random.Range(0.55f, 1.15f);
            var mb = go.GetComponent<MeshFilter>().sharedMesh.bounds;
            float scale = size / Mathf.Max(0.01f, mb.size.magnitude * 0.6f);
            go.transform.localScale = Vector3.one * scale;
            var b = go.AddComponent<Boulder>();
            float a = UnityEngine.Random.value * Mathf.PI * 2f;
            var outDir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            b.Init(this, at + Vector3.up * 0.8f + outDir * 0.6f, outDir * UnityEngine.Random.Range(3f, 8f) + Vector3.up * UnityEngine.Random.Range(6f, 12f), size);
            _boulders.Add(b);
            // never more than 24 boulders lying around: the oldest crumbles
            while (_boulders.Count > 24)
            {
                if (_boulders[0] != null) Destroy(_boulders[0].gameObject);
                _boulders.RemoveAt(0);
            }
        }

        internal float Ground(float x, float z) => _s.Field.SampleHeight(x, z);
        internal Vector3 GroundNormal(float x, float z) => Normal(x, z);
        internal void Bounce(Vector3 p, float speed)
        {
            if (speed < 2.5f) return;
            float d = _player == null ? 0f : Vector3.Distance(_player.position, p);
            if (d > 50f) return;
            _snd.PlayAt(_snd.Thud, p, Mathf.Clamp01(speed / 14f) * 0.7f, UnityEngine.Random.Range(0.85f, 1.2f), 40f);
            _fx.Dust(p, 0.6f, new Color(0.84f, 0.78f, 0.68f, 0.5f), 2);
        }

        // ------------------------------------------------------------ parts

        ParticleSystem MakeFire()
        {
            if (_fireMat == null) return null;
            var go = new GameObject("BlastFire");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false; main.playOnAwake = false; main.maxParticles = 200;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.25f;   // hot gas rises
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var drag = ps.limitVelocityOverLifetime; drag.enabled = true; drag.dampen = 0.18f; drag.limit = 0.5f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.95f, 0.75f), 0f), new GradientColorKey(new Color(1f, 0.55f, 0.15f), 0.25f), new GradientColorKey(new Color(0.6f, 0.15f, 0.04f), 0.6f), new GradientColorKey(new Color(0.15f, 0.05f, 0.02f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.3f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.3f, 1f), new Keyframe(1f, 1.5f)));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = _fireMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        /// <summary>The bang: a sharp crack into a deep, rolling boom with crackling debris (synthesised, no asset).</summary>
        static AudioClip MakeBoom()
        {
            const int rate = 44100;
            int n = (int)(rate * 3.2f);
            var data = new float[n];
            var rng = new System.Random(77);
            float lp1 = 0, lp2 = 0, lp3 = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float white = (float)(rng.NextDouble() * 2 - 1);
                lp1 += (white - lp1) * 0.02f;         // rumble
                lp2 += (lp1 - lp2) * 0.05f;
                lp3 += (white - lp3) * 0.25f;         // crack body
                float boom = lp2 * 9f * Mathf.Exp(-t * 1.4f) * Mathf.Clamp01(t * 200f);
                float thump = Mathf.Sin(2f * Mathf.PI * (48f - 18f * t) * t) * Mathf.Exp(-t * 4.5f) * 0.9f;
                float crack = lp3 * Mathf.Exp(-t * 28f) * 1.2f;
                float debris = (t > 0.35f && rng.NextDouble() < 0.0016 * Mathf.Exp(-(t - 0.35f) * 1.2f)) ? (float)(rng.NextDouble() * 0.5) : 0f;
                data[i] = Mathf.Clamp(boom + thump + crack + debris, -1f, 1f) * 0.9f;
            }
            var c = AudioClip.Create("Blast", n, 1, rate, false);
            c.SetData(data, 0);
            return c;
        }

        static AudioClip MakeBeep()
        {
            const int rate = 44100;
            int n = rate / 14;
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                data[i] = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 1850f * t)) * 0.25f * Mathf.Clamp01(1f - t * 14f) * Mathf.Clamp01(t * 400f);
            }
            var c = AudioClip.Create("Beep", n, 1, rate, false);
            c.SetData(data, 0);
            return c;
        }

        /// <summary>A planted charge: the fuse sparks, the LED blinks faster and faster, the box beeps, then boom.</summary>
        sealed class Charge : MonoBehaviour
        {
            Blasting _o;
            Vector3 _at;
            float _t, _spark, _beepT;
            Transform _fuse;
            Material _led;
            Color _ledOn;
            Light _glow;

            public void Init(Blasting o, Vector3 at)
            {
                _o = o; _at = at;
                foreach (var t in GetComponentsInChildren<Transform>()) if (t.name == "Fuse") _fuse = t;
                foreach (var r in GetComponentsInChildren<Renderer>())
                {
                    var mats = r.materials;
                    foreach (var m in mats) if (m.name.StartsWith("Dyn_Led")) { _led = m; _ledOn = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.red; }
                    r.materials = mats;
                }
                _glow = new GameObject("FuseGlow").AddComponent<Light>();
                _glow.type = LightType.Point; _glow.range = 3.5f; _glow.intensity = 2.5f; _glow.color = new Color(1f, 0.6f, 0.25f);
                _glow.shadows = LightShadows.None;
                _glow.transform.SetParent(transform, false);
            }

            void Update()
            {
                _t += Time.deltaTime;
                float left = Fuse - _t;
                var tip = _fuse != null ? _fuse.position : transform.position;
                if (_glow != null) { _glow.transform.position = tip + Vector3.up * 0.1f; _glow.intensity = 2f + Mathf.PerlinNoise(_t * 20f, 0f) * 3f; }
                _spark -= Time.deltaTime;
                if (_spark <= 0f)
                {
                    _spark = 0.05f;
                    _o._fx.Sparks(tip, Vector3.up, UnityEngine.Random.onUnitSphere, 2);
                }
                // beeps: once a second at first, then faster (the last second a rattle)
                float interval = Mathf.Lerp(0.09f, 0.8f, Mathf.Clamp01(left / Fuse));
                _beepT -= Time.deltaTime;
                bool on = _beepT > interval * 0.5f;
                if (_beepT <= 0f)
                {
                    _beepT = interval;
                    if (_o._beep != null) _o._snd.PlayAt(_o._beep, transform.position, 0.45f, 1f + (1f - left / Fuse) * 0.3f, 30f);
                }
                if (_led != null && _led.HasProperty("_EmissionColor")) _led.SetColor("_EmissionColor", on ? _ledOn * 3f : Color.black);
                if (left <= 0f)
                {
                    _o.Explode(_at);
                    Destroy(gameObject);
                }
            }
        }

        /// <summary>The flash: very bright for a few frames, gone after half a second.</summary>
        sealed class FlashFade : MonoBehaviour
        {
            float _t;
            Light _l;
            void Awake() => _l = GetComponent<Light>();
            void Update()
            {
                _t += Time.deltaTime;
                _l.intensity = _t < 0.05f ? 900f : 900f * Mathf.Exp(-(_t - 0.05f) * 9f);
                if (_t > 0.7f) Destroy(gameObject);
            }
        }

        /// <summary>A boulder from the blast: flies, bounces and rolls down the gravel (own little physics against the
        /// height field - the terrain has no collider), then lies still until the shovel breaks it (3 hits).</summary>
        internal sealed class Boulder : MonoBehaviour
        {
            Blasting _o;
            Vector3 _v, _w;
            float _rest, _age;
            int _hits;
            public float Size { get; private set; }
            public bool Claimed;   // a drone is on its way / cutting it
            public bool Resting => _rest > 1f;

            public void Init(Blasting o, Vector3 p, Vector3 v, float size)
            {
                _o = o; _v = v; Size = size;
                transform.position = p;
                transform.rotation = UnityEngine.Random.rotation;
                _w = UnityEngine.Random.insideUnitSphere * 8f;
                var col = gameObject.AddComponent<SphereCollider>();   // solid for the player once it lies
                col.radius = 0.5f * size / Mathf.Max(0.01f, transform.localScale.x);
                col.enabled = false;
            }

            /// <summary>One shovel hit: wobbles; the third breaks it (true).</summary>
            public bool Hit()
            {
                _hits++;
                _o._fx.Dust(transform.position + Vector3.up * 0.3f, 0.5f * Size, new Color(0.84f, 0.78f, 0.68f, 0.5f), 2);
                _o._snd.PlayAnyAt(_o._snd.Crunch, transform.position, 0.5f, 0.1f, 25f);
                _o._fx.Sparks(transform.position + Vector3.up * Size * 0.4f, Vector3.up, UnityEngine.Random.onUnitSphere, 4);
                transform.rotation = Quaternion.Euler(UnityEngine.Random.Range(-6f, 6f), 0, UnityEngine.Random.Range(-6f, 6f)) * transform.rotation;
                return _hits >= 3;
            }

            void Update()
            {
                float dt = Mathf.Min(Time.deltaTime, 0.05f);
                if (_rest > 1f) return;
                var p = transform.position;
                float r = Size * 0.45f;
                _v += Physics.gravity * dt;
                p += _v * dt;
                float g = _o.Ground(p.x, p.z) + r;
                if (p.y < g)
                {
                    p.y = g;
                    var n = _o.GroundNormal(p.x, p.z);
                    float vn = Vector3.Dot(_v, n);
                    if (vn < 0f)
                    {
                        if (vn < -2.5f) _o.Bounce(p, -vn);
                        _v -= (1f + 0.25f) * vn * n;            // bounce, little restitution
                    }
                    // rolling: slope pulls along, gravel brakes it
                    var tangent = _v - Vector3.Dot(_v, n) * n;
                    _v -= tangent * Mathf.Clamp01(dt * 1.6f);
                    _w = Vector3.Cross(n, tangent) / Mathf.Max(0.1f, r) * Mathf.Rad2Deg;
                    _age += dt;
                    if ((_v.magnitude < 0.35f && n.y > 0.8f) || _age > 14f) _rest += dt; else _rest = 0f;   // never rolls forever
                    if (_rest > 1f)
                    {
                        var c = GetComponent<SphereCollider>();
                        if (c != null) c.enabled = true;
                    }
                }
                transform.position = p;
                transform.rotation = Quaternion.Euler(_w * dt) * transform.rotation;
            }
        }
    }
}
