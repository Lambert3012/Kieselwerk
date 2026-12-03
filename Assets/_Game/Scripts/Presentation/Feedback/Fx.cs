using System;
using System.Collections.Generic;
using UnityEngine;

namespace KW.Presentation.Feedback
{
    /// <summary>Particles and flying objects: pebble bursts, dust, coins, pebbles flying into the bucket / silo.</summary>
    public sealed class Fx : MonoBehaviour
    {
        ParticleSystem _pebbles, _dust, _coins, _sparkle, _sand, _sparks;
        Mesh[] _pebbleMeshes, _stoneMeshes;
        Material _pebbleMat, _coinMat;
        Material[] _stoneMats;
        readonly List<Flyer> _flyers = new List<Flyer>();
        readonly Stack<Transform> _pool = new Stack<Transform>();

        sealed class Flyer
        {
            public Transform T;
            public Vector3 From, To, Ctrl;
            public float Dur, Age, Delay, Spin;
            public float Loosen;          // seconds of wiggling in place before the flight (Pick)
            public Vector3 Axis;
            public Action Done;
        }

        public static Fx Create(Transform parent, Mesh[] pebbleMeshes, Material pebbleMat, Material coinMat, Material dustMat)
        {
            var go = new GameObject("Fx");
            go.transform.SetParent(parent, false);
            var fx = go.AddComponent<Fx>();
            fx._pebbleMeshes = pebbleMeshes;
            fx._pebbleMat = pebbleMat;
            fx._coinMat = coinMat;
            fx._pebbles = fx.MakeMeshSystem("Pebbles", pebbleMat, pebbleMeshes, 0.55f, 9.81f);
            fx._coins = fx.MakeMeshSystem("Coins", coinMat, new[] { MakeCoinMesh() }, 0.9f, 9.81f);
            fx._dust = fx.MakeDust(dustMat);
            fx._smoke = fx.MakeSmoke(dustMat);
            fx._cloud = fx.MakeCloud(dustMat);
            fx._sparkle = fx.MakeSparkle(coinMat);
            fx._sand = fx.MakeGrains("Sand", dustMat, false);
            fx._sparks = fx.MakeGrains("Sparks", dustMat, true);
            return fx;
        }

        /// <summary>Flying stones use the real stone shapes and the KW/Stone materials of the heap.</summary>
        public void UseStones(Mesh[] meshes, Material[] mats)
        {
            if (meshes != null && meshes.Length > 0) _stoneMeshes = meshes;
            if (mats != null && mats.Length > 0 && mats[0] != null) _stoneMats = mats;
        }

        void Dress(Transform t, float size)
        {
            var meshes = _stoneMeshes ?? _pebbleMeshes;
            t.GetComponent<MeshFilter>().sharedMesh = meshes[UnityEngine.Random.Range(0, meshes.Length)];
            // stones are never perfect: a little uneven per axis
            t.localScale = new Vector3(UnityEngine.Random.Range(0.85f, 1.15f), UnityEngine.Random.Range(0.75f, 1f), UnityEngine.Random.Range(0.85f, 1.15f))
                           * size * (_stoneMeshes != null ? StoneScale : 1f);
            if (_stoneMats != null)
            {
                var mr = t.GetComponent<MeshRenderer>();
                mr.sharedMaterial = _stoneMats[UnityEngine.Random.Range(0, _stoneMats.Length)];
                StoneSeed.Apply(mr);
            }
        }

        /// <summary>Rock meshes are modelled at a different size than the old pebbles: factor so a flyer keeps its size.</summary>
        public float StoneScale = 1f;

        ParticleSystem MakeMeshSystem(string name, Material mat, Mesh[] meshes, float size, float gravity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.4f);
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.1f);
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            main.startRotationZ = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            main.gravityModifier = gravity / 9.81f;
            main.maxParticles = 600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var col = ps.collision;
            col.enabled = true;
            col.type = ParticleSystemCollisionType.World;
            col.mode = ParticleSystemCollisionMode.Collision3D;
            col.dampen = 0.45f;
            col.bounce = 0.25f;
            col.lifetimeLoss = 0.05f;
            col.quality = ParticleSystemCollisionQuality.Medium;
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.separateAxes = true;
            rot.x = new ParticleSystem.MinMaxCurve(-6, 6);
            rot.y = new ParticleSystem.MinMaxCurve(-6, 6);
            rot.z = new ParticleSystem.MinMaxCurve(-6, 6);
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 1), new Keyframe(0.8f, 1), new Keyframe(1, 0)));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.SetMeshes(meshes.Length > 4 ? new[] { meshes[0], meshes[3], meshes[7], meshes[11] } : meshes);   // max 4 per renderer
            r.sharedMaterial = mat;
            r.alignment = ParticleSystemRenderSpace.World;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            r.enableGPUInstancing = true;
            return ps;
        }

        /// <summary>Tiny falling grains (sand trickling off the blade) or additive streaks (sparks off a steel blade).</summary>
        ParticleSystem MakeGrains(string name, Material baseMat, bool sparks)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = sparks ? new ParticleSystem.MinMaxCurve(0.12f, 0.32f) : new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
            main.startSpeed = 0;
            main.startSize = sparks ? new ParticleSystem.MinMaxCurve(0.012f, 0.022f) : new ParticleSystem.MinMaxCurve(0.014f, 0.03f);
            main.gravityModifier = sparks ? 0.7f : 1f;
            main.maxParticles = sparks ? 200 : 900;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            if (sparks)
                g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.95f, 0.8f), 0), new GradientColorKey(new Color(1f, 0.55f, 0.15f), 0.4f), new GradientColorKey(new Color(0.8f, 0.2f, 0.05f), 1) },
                    new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.9f, 0.5f), new GradientAlphaKey(0, 1) });
            else
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                    new[] { new GradientAlphaKey(0.95f, 0), new GradientAlphaKey(0.8f, 0.7f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            var m = new Material(baseMat) { name = "M_" + name };
            if (sparks)
            {
                // additive + over-bright colour: the bloom turns each streak into a glowing spark
                m.SetFloat("_Blend", 2f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                m.SetFloat("_ZWrite", 0f);
                m.SetColor("_BaseColor", new Color(4f, 2.6f, 1.2f, 1f));
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.035f;
                r.lengthScale = 1.5f;
            }
            else
            {
                m.SetColor("_BaseColor", new Color(0.86f, 0.76f, 0.6f, 1f));
                r.renderMode = ParticleSystemRenderMode.Billboard;
            }
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        /// <summary>Sand and fine grit trickling off a lifted blade (call every frame while it carries a load).</summary>
        public void SandTrickle(Vector3 at, float spread, int count)
        {
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                // grains slip off the rim of the blade, not out of its middle (that is hidden under the blade)
                var rim = UnityEngine.Random.insideUnitCircle.normalized * spread * UnityEngine.Random.Range(0.75f, 1.1f);
                ep.position = at + new Vector3(rim.x, 0, rim.y);
                ep.velocity = new Vector3(UnityEngine.Random.Range(-0.08f, 0.08f), UnityEngine.Random.Range(-0.3f, 0.05f), UnityEngine.Random.Range(-0.08f, 0.08f));
                ep.startColor = Color.Lerp(new Color(0.95f, 0.88f, 0.74f), new Color(0.62f, 0.55f, 0.46f), UnityEngine.Random.value);
                _sand.Emit(ep, 1);
            }
        }

        /// <summary>A steel blade strikes stone: a few short sparks fly off along the surface.</summary>
        public void Sparks(Vector3 at, Vector3 normal, Vector3 away, int count)
        {
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                var dir = (normal * UnityEngine.Random.Range(0.4f, 1f) + away * UnityEngine.Random.Range(0.2f, 1f) + UnityEngine.Random.insideUnitSphere * 0.6f).normalized;
                ep.position = at + normal * 0.03f;
                ep.velocity = dir * UnityEngine.Random.Range(2.5f, 6f);
                _sparks.Emit(ep, 1);
            }
        }

        ParticleSystem MakeDust(Material mat)
        {
            var go = new GameObject("Dust");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            main.gravityModifier = -0.02f;
            main.maxParticles = 400;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.3f, 0.5f);
            vel.y = new ParticleSystem.MinMaxCurve(0.05f, 0.35f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.dampen = 0.12f;
            limit.limit = 0.2f;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 0.4f), new Keyframe(1, 2.2f)));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(0.55f, 0.1f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var rol = ps.rotationOverLifetime;
            rol.enabled = true;
            rol.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sortMode = ParticleSystemSortMode.Distance;
            return ps;
        }

        ParticleSystem MakeSparkle(Material mat)
        {
            var go = new GameObject("Sparkle");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
            main.gravityModifier = 0.4f;
            main.maxParticles = 200;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.enabled = false;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.3f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.SetMeshes(new[] { MakeCoinMesh() });
            return ps;
        }

        /// <summary>Pebbles thrown up from a dig spot.</summary>
        public void PebbleBurst(Vector3 at, int count, float spread, Color tint)
        {
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                var dir = new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(1.2f, 2.4f), UnityEngine.Random.Range(-1f, 1f));
                ep.position = at + new Vector3(UnityEngine.Random.Range(-spread, spread) * 0.4f, 0.05f, UnityEngine.Random.Range(-spread, spread) * 0.4f);
                ep.velocity = dir * UnityEngine.Random.Range(1.2f, 2.6f);
                ep.startColor = tint * UnityEngine.Random.Range(0.85f, 1.15f);
                ep.startSize = UnityEngine.Random.Range(0.55f, 1.05f);   // pebble meshes are ~25 cm
                _pebbles.Emit(ep, 1);
            }
        }

        public void Dust(Vector3 at, float size, Color color, int count = 6)
        {
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                ep.position = at + UnityEngine.Random.insideUnitSphere * size * 0.4f;
                ep.startColor = color;
                ep.startSize = size * UnityEngine.Random.Range(0.6f, 1.2f);
                _dust.Emit(ep, 1);
            }
        }

        ParticleSystem _smoke, _cloud;

        /// <summary>Big slow clouds (blasting): own lifetime and velocity per puff, they grow, slow down and fade.</summary>
        ParticleSystem MakeCloud(Material mat)
        {
            var cm = Resources.Load<Material>("M_Cloud");   // own billow shader (KW/Cloud), dust material as fallback
            var ps = MakeDust(cm != null ? cm : mat);
            ps.gameObject.name = "Cloud";
            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Billboard;   // the dust system stretches with speed: clouds must not
            rend.maxParticleSize = 3f;
            var main = ps.main;
            main.maxParticles = 420;
            main.gravityModifier = -0.015f;
            var vel = ps.velocityOverLifetime;
            vel.enabled = false;
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 0.6f;
            limit.dampen = 0.06f;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.45f), new Keyframe(0.25f, 1f), new Keyframe(1, 1.9f)));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                       new[] { new GradientAlphaKey(0f, 0), new GradientAlphaKey(1f, 0.06f), new GradientAlphaKey(0.7f, 0.5f), new GradientAlphaKey(0f, 1) });
            col.color = gr;
            return ps;
        }

        /// <summary>One big puff of a blast cloud.</summary>
        public void Cloud(Vector3 at, Vector3 velocity, float size, Color color, float life)
        {
            if (_cloud == null) return;
            var ep = new ParticleSystem.EmitParams();
            ep.position = at;
            ep.velocity = velocity;
            ep.startSize = size;
            ep.startColor = color;
            ep.startLifetime = life;
            ep.rotation = UnityEngine.Random.Range(0f, 360f);
            _cloud.Emit(ep, 1);
        }

        /// <summary>Diesel exhaust (design pass 03.12.): own system so machine smoke never starves the dig dust.</summary>
        ParticleSystem MakeSmoke(Material mat)
        {
            var ps = MakeDust(mat);
            ps.gameObject.name = "Smoke";
            var main = ps.main;
            main.maxParticles = 260;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 3.0f);
            main.gravityModifier = -0.06f;
            var vel = ps.velocityOverLifetime;
            vel.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.25f);
            vel.y = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            var limit = ps.limitVelocityOverLifetime;
            limit.limit = 0.9f;
            limit.dampen = 0.05f;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.35f), new Keyframe(0.3f, 1f), new Keyframe(1, 2.2f)));
            // a slower fade than dust: a puff stays visible while it rises and spreads
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                       new[] { new GradientAlphaKey(0f, 0), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.55f, 0.6f), new GradientAlphaKey(0f, 1) });
            col.color = gr;
            return ps;
        }

        /// <summary>One puff of exhaust at a stack: dark when the engine pulls hard, a pale haze at idle.</summary>
        public void Smoke(Vector3 at, float effort)
        {
            if (_smoke == null) return;
            var ep = new ParticleSystem.EmitParams
            {
                position = at + UnityEngine.Random.insideUnitSphere * 0.05f,
                startColor = Color.Lerp(new Color(0.5f, 0.5f, 0.52f, 0.5f), new Color(0.12f, 0.12f, 0.13f, 0.85f), effort),
                startSize = Mathf.Lerp(0.6f, 1.0f, effort) * UnityEngine.Random.Range(0.8f, 1.2f),
            };
            _smoke.Emit(ep, 1);
        }

        public void CoinBurst(Vector3 at, int count)
        {
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                ep.position = at;
                ep.velocity = new Vector3(UnityEngine.Random.Range(-2.2f, 2.2f), UnityEngine.Random.Range(3f, 6f), UnityEngine.Random.Range(-2.2f, 2.2f));
                ep.startSize = UnityEngine.Random.Range(0.16f, 0.22f);
                ep.startColor = Color.white;
                _coins.Emit(ep, 1);
            }
            _sparkle.transform.position = at;
            _sparkle.Emit(Mathf.Min(60, count * 2));
        }

        /// <summary>Arcs a pebble from a to b (screen-space feedback that the pebbles went somewhere).</summary>
        public void Fly(Vector3 a, Vector3 b, float dur, float arc, float delay, float size, Action done = null)
        {
            var t = _pool.Count > 0 ? _pool.Pop() : NewFlyer();
            t.gameObject.SetActive(false);
            t.position = a;
            Dress(t, size);
            _flyers.Add(new Flyer
            {
                T = t, From = a, To = b, Ctrl = (a + b) * 0.5f + Vector3.up * arc,
                Dur = dur, Delay = delay, Spin = UnityEngine.Random.Range(200f, 700f), Axis = UnityEngine.Random.onUnitSphere, Done = done
            });
        }

        /// <summary>
        /// One real stone: it sits in the surface, wiggles loose, lifts straight up and then drops into the bucket.
        /// Used when the player takes only a few stones, so "1" on the counter is one stone on screen.
        /// </summary>
        public void Pick(Vector3 surface, Vector3 bucket, float delay, float size, Action landed = null)
        {
            var t = _pool.Count > 0 ? _pool.Pop() : NewFlyer();
            t.gameObject.SetActive(false);
            var from = surface - Vector3.up * size * 0.08f;   // half sunk into the gravel at first
            t.position = from;
            Dress(t, size);
            t.rotation = UnityEngine.Random.rotation;
            _flyers.Add(new Flyer
            {
                T = t, From = from, To = bucket, Ctrl = from + Vector3.up * 1.1f + (bucket - from) * 0.15f,
                Dur = 0.42f, Delay = delay, Spin = UnityEngine.Random.Range(90f, 220f), Axis = UnityEngine.Random.onUnitSphere,
                Done = landed, Loosen = 0.14f,
            });
        }

        /// <summary>
        /// Exactly this stone (lifted from the bed): same shape, size, pose and tint; it wiggles loose, lifts and
        /// flies into the hand or bucket.
        /// </summary>
        public void PickExact(Matrix4x4 m, Mesh mesh, Material mat, Vector3 seed, Vector3 bucket, float delay, Action landed = null)
        {
            var t = _pool.Count > 0 ? _pool.Pop() : NewFlyer();
            t.gameObject.SetActive(false);
            var from = new Vector3(m.m03, m.m13, m.m23);
            t.position = from;
            t.rotation = m.rotation;
            t.localScale = m.lossyScale;
            t.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = t.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            StoneSeed.Apply(mr, seed);
            _flyers.Add(new Flyer
            {
                T = t, From = from, To = bucket, Ctrl = from + Vector3.up * 0.9f + (bucket - from) * 0.2f,
                Dur = 0.38f, Delay = delay, Spin = UnityEngine.Random.Range(60f, 160f), Axis = UnityEngine.Random.onUnitSphere,
                Done = landed, Loosen = 0.1f,
            });
        }

        Transform NewFlyer()
        {
            var go = new GameObject("Flyer");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _pebbleMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = _flyers.Count - 1; i >= 0; i--)
            {
                var f = _flyers[i];
                if (f.Delay > 0) { f.Delay -= dt; continue; }
                if (!f.T.gameObject.activeSelf) f.T.gameObject.SetActive(true);
                if (f.Loosen > 0)
                {
                    // the stone wiggles loose from the gravel before it lifts
                    f.Loosen -= dt;
                    f.T.position = f.From + new Vector3(Mathf.Sin(Time.time * 90f), 0, Mathf.Cos(Time.time * 77f)) * 0.012f;
                    f.T.Rotate(f.Axis, Mathf.Sin(Time.time * 60f) * 40f * dt, Space.World);
                    continue;
                }
                f.Age += dt;
                float u = Mathf.Clamp01(f.Age / f.Dur);
                float e = u * u * (3 - 2 * u) * 0.35f + u * 0.65f;
                var p = Vector3.Lerp(Vector3.Lerp(f.From, f.Ctrl, e), Vector3.Lerp(f.Ctrl, f.To, e), e);
                f.T.position = p;
                f.T.Rotate(f.Axis, f.Spin * dt, Space.World);
                if (u >= 1)
                {
                    f.T.gameObject.SetActive(false);
                    _pool.Push(f.T);
                    _flyers.RemoveAt(i);
                    f.Done?.Invoke();
                }
            }
        }

        static Mesh _coinMesh;

        static Mesh MakeCoinMesh()
        {
            if (_coinMesh != null) return _coinMesh;
            const int seg = 16;
            var v = new List<Vector3>();
            var tr = new List<int>();
            float r = 0.5f, h = 0.08f;
            for (int side = 0; side < 2; side++)
            {
                float y = side == 0 ? h : -h;
                int c = v.Count;
                v.Add(new Vector3(0, y, 0));
                for (int i = 0; i < seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2;
                    v.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r));
                }
                for (int i = 0; i < seg; i++)
                {
                    int a = c + 1 + i, b = c + 1 + (i + 1) % seg;
                    if (side == 0) { tr.Add(c); tr.Add(b); tr.Add(a); }
                    else { tr.Add(c); tr.Add(a); tr.Add(b); }
                }
            }
            int rim = v.Count;
            for (int i = 0; i < seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2;
                v.Add(new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r));
                v.Add(new Vector3(Mathf.Cos(a) * r, -h, Mathf.Sin(a) * r));
            }
            for (int i = 0; i < seg; i++)
            {
                int a = rim + i * 2, b = rim + ((i + 1) % seg) * 2;
                tr.Add(a); tr.Add(b); tr.Add(a + 1);
                tr.Add(b); tr.Add(b + 1); tr.Add(a + 1);
            }
            _coinMesh = new Mesh { name = "Coin" };
            _coinMesh.SetVertices(v);
            _coinMesh.SetTriangles(tr, 0);
            _coinMesh.RecalculateNormals();
            _coinMesh.RecalculateBounds();
            return _coinMesh;
        }
    }
}
