using System.Collections.Generic;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// Time of day (design pass 03.12.): one cycle every <see cref="Period"/> seconds of real time - morning, bright
    /// noon, afternoon, a long golden hour (low orange sun raking through the skylights, thick shafts), dusk with the
    /// hall lamps coming on, a short blue hour, sunrise. Drives the sun, ambient trilight, fog, the procedural sky,
    /// the volumetric shafts and the lamp emission. Purely visual. Overrides HallView.Light() every frame.
    /// </summary>
    public sealed class DayCycle : MonoBehaviour
    {
        public static DayCycle Instance { get; private set; }
        public float Period = 960f;
        /// <summary>Phase 0..1 (0 = sunrise, 0.25 noon, 0.66 golden hour, 0.8 dusk, 0.9 night). Settable for screenshots.</summary>
        public float T = 0.3f;
        public bool Paused;
        /// <summary>Price boost during the golden hour (Economy.Boost, set in GameRoot together with the gravel rush).</summary>
        public const double GoldenMultiplier = 1.25;
        public float FloodIntensity = 420f;

        struct Key
        {
            public float t, pitch, yaw, sun, shafts, lamps, skyExp, thick;
            public Color sunCol, sky, eq, ground, fog;
        }

        static readonly Key[] Keys =
        {
            K(0.00f, 8, 110, 1.2f, new Color(1f, 0.6f, 0.42f), new Color(0.3f, 0.34f, 0.48f), new Color(0.36f, 0.33f, 0.34f), new Color(0.16f, 0.14f, 0.14f), new Color(0.72f, 0.62f, 0.6f), 1.5f, 0.6f, 0.9f, 1.6f),
            K(0.10f, 30, 96, 2.5f, new Color(1f, 0.8f, 0.62f), new Color(0.34f, 0.43f, 0.62f), new Color(0.44f, 0.42f, 0.44f), new Color(0.2f, 0.18f, 0.17f), new Color(0.68f, 0.72f, 0.78f), 1.15f, 0f, 1.15f, 1.15f),
            K(0.25f, 52, 64, 3.0f, new Color(1f, 0.86f, 0.7f), new Color(0.36f, 0.46f, 0.66f), new Color(0.46f, 0.45f, 0.47f), new Color(0.22f, 0.2f, 0.19f), new Color(0.66f, 0.72f, 0.8f), 1f, 0f, 1.3f, 1f),
            K(0.45f, 40, 30, 2.9f, new Color(1f, 0.83f, 0.64f), new Color(0.35f, 0.44f, 0.62f), new Color(0.46f, 0.43f, 0.42f), new Color(0.22f, 0.19f, 0.17f), new Color(0.7f, 0.71f, 0.74f), 1.1f, 0f, 1.25f, 1.05f),
            K(0.62f, 17, 6, 2.7f, new Color(1f, 0.64f, 0.34f), new Color(0.34f, 0.36f, 0.5f), new Color(0.5f, 0.4f, 0.34f), new Color(0.22f, 0.16f, 0.12f), new Color(0.86f, 0.64f, 0.46f), 1.9f, 0f, 1.15f, 1.9f),
            K(0.72f, 7, -8, 1.8f, new Color(1f, 0.5f, 0.26f), new Color(0.28f, 0.28f, 0.42f), new Color(0.44f, 0.32f, 0.28f), new Color(0.18f, 0.13f, 0.11f), new Color(0.8f, 0.52f, 0.4f), 2.2f, 0.35f, 0.95f, 2.6f),
            K(0.80f, 1, -18, 0.25f, new Color(0.9f, 0.42f, 0.32f), new Color(0.2f, 0.22f, 0.36f), new Color(0.3f, 0.26f, 0.28f), new Color(0.12f, 0.1f, 0.1f), new Color(0.42f, 0.38f, 0.48f), 0.4f, 0.9f, 0.55f, 3f),
            K(0.90f, -4, -30, 0f, new Color(0.5f, 0.55f, 0.8f), new Color(0.13f, 0.16f, 0.28f), new Color(0.2f, 0.2f, 0.26f), new Color(0.08f, 0.08f, 0.1f), new Color(0.16f, 0.2f, 0.3f), 0f, 1f, 0.22f, 1f),
            K(0.96f, -4, 120, 0f, new Color(0.6f, 0.5f, 0.6f), new Color(0.18f, 0.2f, 0.32f), new Color(0.26f, 0.24f, 0.28f), new Color(0.1f, 0.09f, 0.1f), new Color(0.3f, 0.3f, 0.38f), 0.2f, 1f, 0.4f, 2f),
        };

        static Key K(float t, float pitch, float yaw, float sun, Color sunCol, Color sky, Color eq, Color ground, Color fog, float shafts, float lamps, float skyExp, float thick) =>
            new Key { t = t, pitch = pitch, yaw = yaw, sun = sun, sunCol = sunCol, sky = sky, eq = eq, ground = ground, fog = fog, shafts = shafts, lamps = lamps, skyExp = skyExp, thick = thick };

        Light _sun;
        Material _sky, _shafts, _lamp;
        Color _lampBase;
        readonly List<Light> _flood = new List<Light>();
        // per floodlight: switch-on threshold (a wave from the gate to the back) and when it last came on (flicker)
        readonly List<float> _floodAt = new List<float>();
        readonly List<float> _floodOnSince = new List<float>();
        readonly List<float> _floodGain = new List<float>();   // low road masts (10 m) need far less than the high bays
        float _shaftDensity;
        Material _stars;

        /// <summary>Star sky for the night (KW/Stars, no fog, follows the camera): seen through the door and skylights.</summary>
        void BuildStars()
        {
            var m = Resources.Load<Material>("M_Stars");
            if (m == null) { var sh = Shader.Find("KW/Stars"); if (sh == null) return; m = new Material(sh); }
            _stars = new Material(m);
            const int N = 1600;
            const float R = 1500f;
            var rng = new System.Random(1987);
            var v = new List<Vector3>(N * 4); var c = new List<Color>(N * 4); var uv = new List<Vector2>(N * 4); var uv2 = new List<Vector2>(N * 4);
            var idx = new List<int>(N * 6);
            for (int i = 0; i < N; i++)
            {
                // even on the sphere, upper half only (a little below the horizon is hidden by the hills anyway)
                float y = Mathf.Lerp(-0.05f, 1f, (float)rng.NextDouble());
                float a = (float)(rng.NextDouble() * Mathf.PI * 2);
                float r = Mathf.Sqrt(1 - y * y);
                var dir = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                float k = (float)rng.NextDouble();
                float size = R * Mathf.Lerp(0.0022f, 0.0055f, k * k * k);
                float bright = Mathf.Lerp(0.45f, 1.6f, k) * Mathf.Clamp01(0.35f + y * 1.4f);   // fainter near the horizon haze
                var col = Color.Lerp(new Color(0.75f, 0.85f, 1f), new Color(1f, 0.86f, 0.7f), (float)rng.NextDouble() * 0.6f);
                col.a = bright;
                var right = Vector3.Cross(Vector3.up, dir).normalized;
                if (right.sqrMagnitude < 0.01f) right = Vector3.right;
                var up = Vector3.Cross(dir, right);
                var ctr = dir * R;
                int b = v.Count;
                v.Add(ctr + (-right - up) * size); v.Add(ctr + (right - up) * size); v.Add(ctr + (right + up) * size); v.Add(ctr + (-right + up) * size);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
                var tw = new Vector2((float)rng.NextDouble() * 6.28f, Mathf.Lerp(1.5f, 5f, (float)rng.NextDouble()));
                for (int q = 0; q < 4; q++) { c.Add(col); uv2.Add(tw); }
                idx.Add(b); idx.Add(b + 2); idx.Add(b + 1); idx.Add(b); idx.Add(b + 3); idx.Add(b + 2);
            }
            var mesh = new Mesh { name = "Stars", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetColors(c); mesh.SetUVs(0, uv); mesh.SetUVs(1, uv2); mesh.SetTriangles(idx, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);   // drawn around the camera: never cull
            var go = new GameObject("Stars");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _stars;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        public void Init(Material shafts)
        {
            Instance = this;
            _sun = RenderSettings.sun;
            // runtime copies, so play mode never writes the assets
            if (RenderSettings.skybox != null) RenderSettings.skybox = _sky = new Material(RenderSettings.skybox);
            _shafts = shafts;
            if (_shafts != null) _shaftDensity = _shafts.GetFloat("_Density");
            var swap = new Dictionary<Material, Material>();
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                var ms = r.sharedMaterials;
                bool hit = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i] == null || !ms[i].name.StartsWith("M_Light_Emissive")) continue;
                    if (!swap.TryGetValue(ms[i], out var copy))
                    {
                        copy = new Material(ms[i]) { name = "M_Light_Emissive (day cycle)" };
                        swap[ms[i]] = copy;
                        if (_lamp == null) { _lamp = copy; _lampBase = copy.GetColor("_EmissionColor"); }
                    }
                    ms[i] = copy;
                    hit = true;
                }
                if (hit) r.sharedMaterials = ms;
            }
            BuildStars();
            // night floodlights under every high-bay lamp (Forward+ on PC: many lights are fine), off by day;
            // the road masts outside come first (their z is before the gate: the wave starts with them)
            var spots = new List<Vector3>(HallView.LampSpots());
            spots.AddRange(Surroundings.MastLamps);
            foreach (var p in spots)
            {
                var go = new GameObject("Flood");
                go.transform.SetParent(transform, false);
                go.transform.position = p;
                go.transform.rotation = Quaternion.Euler(90, 0, 0);
                var l = go.AddComponent<Light>();
                l.type = LightType.Spot;
                l.spotAngle = 120f;
                l.innerSpotAngle = 60f;
                l.range = 48f;
                l.color = new Color(1f, 0.8f, 0.58f);
                l.shadows = LightShadows.None;
                l.enabled = false;
                _flood.Add(l);
                _floodAt.Add(0.05f + 0.4f * Mathf.InverseLerp(-34f, 122f, p.z) + 0.04f * Mathf.Repeat(p.x * 0.37f, 1f));
                _floodOnSince.Add(-1f);
                _floodGain.Add(p.y < 15f ? 0.22f : 1f);
            }
            Apply();
        }

        void Update()
        {
            if (!Paused)
            {
                float before = T;
                T = Mathf.Repeat(T + Time.deltaTime / Mathf.Max(1f, Period), 1f);
                // a short note when the light turns (crossing a mark, also across the wrap at 1 -> 0)
                foreach (var (mark, de, en) in Notes)
                    if (Crossed(before, T, mark))
                    {
                        var hud = GameRoot.Instance != null ? GameRoot.Instance.Hud : null;
                        if (hud != null) hud.Toast(Texts.L(de, en), true, 3f);
                    }
            }
            Apply();
        }

        static readonly (float mark, string de, string en)[] Notes =
        {
            (0.02f, "☀ Ein neuer Morgen im Kieselwerk", "☀ A new morning at the gravel works"),
            (0.58f, "Goldene Stunde – jeder Stein ×1,25 wert", "Golden hour – every stone worth ×1.25"),
            (0.765f, "Die goldene Stunde ist vorbei", "Golden hour is over"),
            (0.79f, "Feierabendlicht – die Hallenlampen gehen an", "Evening – the hall lamps come on"),
        };

        static bool Crossed(float a, float b, float m) => a <= b ? a < m && b >= m : a < m || b >= m;

        /// <summary>Golden hour (for hooks such as a bonus or a toast).</summary>
        public bool IsGoldenHour => T > 0.58f && T < 0.76f;

        void Apply()
        {
            // find the keys around T (the list wraps from the last key to the first)
            int n = Keys.Length, i = n - 1;
            for (int k = 0; k < n; k++) if (Keys[k].t <= T) i = k;
            var a = Keys[i];
            var b = Keys[(i + 1) % n];
            float span = Mathf.Repeat(b.t - a.t, 1f);
            float f = span <= 0f ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.Repeat(T - a.t, 1f) / span);

            if (_sun != null)
            {
                float pitch = Mathf.Lerp(a.pitch, b.pitch, f), yaw = Mathf.LerpAngle(a.yaw, b.yaw, f);
                _sun.transform.rotation = Quaternion.Euler(Mathf.Max(2f, pitch), yaw, 0);
                float inten = Mathf.Lerp(a.sun, b.sun, f) * Mathf.Clamp01((pitch + 1f) / 4f);
                _sun.intensity = inten;
                _sun.color = Color.Lerp(a.sunCol, b.sunCol, f);
                _sun.shadows = inten > 0.05f ? LightShadows.Soft : LightShadows.None;
            }
            RenderSettings.ambientSkyColor = Color.Lerp(a.sky, b.sky, f);
            RenderSettings.ambientEquatorColor = Color.Lerp(a.eq, b.eq, f);
            RenderSettings.ambientGroundColor = Color.Lerp(a.ground, b.ground, f);
            RenderSettings.fogColor = Color.Lerp(a.fog, b.fog, f);
            if (_sky != null)
            {
                _sky.SetFloat("_Exposure", Mathf.Lerp(a.skyExp, b.skyExp, f));
                _sky.SetFloat("_AtmosphereThickness", Mathf.Lerp(a.thick, b.thick, f));
            }
            if (_stars != null)
            {
                float night = 1f - Mathf.InverseLerp(0.25f, 0.7f, Mathf.Lerp(a.skyExp, b.skyExp, f));
                _stars.SetFloat("_Night", night);
            }
            if (_shafts != null)
            {
                _shafts.SetFloat("_Density", _shaftDensity * Mathf.Lerp(a.shafts, b.shafts, f));
                _shafts.SetColor("_Tint", Color.Lerp(Color.Lerp(a.sunCol, b.sunCol, f), Color.white, 0.25f));
            }
            if (_lamp != null)
            {
                float l = Mathf.Lerp(a.lamps, b.lamps, f);
                _lamp.SetColor("_EmissionColor", _lampBase * Mathf.Lerp(0.6f, 3.2f, l));
            }
            float lit = Mathf.Lerp(a.lamps, b.lamps, f);
            // floodlights come on row by row from the gate, each with a short fluorescent stutter
            for (int k = 0; k < _flood.Count; k++)
            {
                var fl = _flood[k];
                bool on = lit > _floodAt[k];
                if (!on) { fl.enabled = false; _floodOnSince[k] = -1f; continue; }
                if (_floodOnSince[k] < 0f) _floodOnSince[k] = Time.time;
                float age = Time.time - _floodOnSince[k];
                float flick = 1f;
                if (age < 0.8f)
                    flick = Mathf.PerlinNoise(k * 3.1f, Time.time * 22f) < age / 0.8f + 0.15f ? 1f : 0.06f;
                fl.enabled = true;
                fl.intensity = lit * FloodIntensity * flick * _floodGain[k];
            }
        }
    }
}
