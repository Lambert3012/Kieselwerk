using UnityEngine;
using UnityEngine.Rendering;

namespace KW.Presentation.World
{
    /// <summary>
    /// Air in the hall: volumetric sun shafts through the skylights (KW/Volumetric, a full-screen quad on the
    /// camera that marches the shadow map) and floating dust motes around the player that only sparkle inside the
    /// shafts (KW/Motes). Quality: 0 = off, 1 = 14 steps, 2 = 24 steps.
    /// </summary>
    public sealed class HallAtmosphere : MonoBehaviour
    {
        MeshRenderer _volume;
        ParticleSystem _motes;
        Transform _follow;
        Material _volumeMat;
        public Material Volume => _volumeMat;   // DayCycle tints the shafts

        public void Init(Camera cam, Transform follow, Material volumeMat, Material moteMat)
        {
            _follow = follow;
            if (volumeMat != null && cam != null)
            {
                _volumeMat = new Material(volumeMat);
                var go = new GameObject("VolumetricLight");
                go.transform.SetParent(cam.transform, false);
                go.layer = cam.gameObject.layer;
                var mesh = new Mesh { name = "FullScreenQuad" };
                mesh.vertices = new[] { new Vector3(-1, -1, 0), new Vector3(1, -1, 0), new Vector3(1, 1, 0), new Vector3(-1, 1, 0) };
                mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);   // never culled
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                _volume = go.AddComponent<MeshRenderer>();
                _volume.sharedMaterial = _volumeMat;
                _volume.shadowCastingMode = ShadowCastingMode.Off;
                _volume.receiveShadows = false;
                _volume.lightProbeUsage = LightProbeUsage.Off;
                _volume.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            if (moteMat != null) _motes = BuildMotes(moteMat);
        }

        ParticleSystem BuildMotes(Material mat)
        {
            var go = new GameObject("DustMotes");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.duration = 10f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 12f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.032f);
            main.startColor = new Color(1, 1, 1, 1);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1400;
            main.gravityModifier = -0.002f;
            var em = ps.emission;
            em.rateOverTime = 130f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(26f, 9f, 26f);
            sh.position = new Vector3(0, 3.5f, 0);
            // lazy drift
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.12f;
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.05f;
            noise.quality = ParticleSystemNoiseQuality.Medium;
            // fade in and out
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(1, 0.75f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.minParticleSize = 0.0006f;
            ps.Play();
            return ps;
        }

        /// <summary>Graphics setting: 0 off, 1 medium, 2 high.</summary>
        public void SetQuality(int q)
        {
            if (_volume != null)
            {
                _volume.enabled = q > 0;
                _volumeMat.SetFloat("_Steps", q >= 2 ? 24f : 14f);
            }
            if (_motes != null)
            {
                var em = _motes.emission;
                em.rateOverTime = q == 0 ? 40f : q == 1 ? 90f : 130f;
            }
        }

        void LateUpdate()
        {
            // the dust box travels with the player (the specks themselves stay put in the world)
            if (_motes != null && _follow != null) _motes.transform.position = _follow.position;
        }
    }
}
