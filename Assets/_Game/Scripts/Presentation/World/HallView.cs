using System.Collections.Generic;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// The gravel storage hall around yard and mountain (user 2026-11-28: "not so empty in the background,
    /// like a high-quality Steam game"). Steel portal frames every 8 m, purlins, a pitched sheet roof with
    /// skylight bands (sun falls in as stripes), concrete plinth, ribbed cladding, a window band, a big open
    /// roller door to the yard and hanging hall lights. Built from primitives, merged per material.
    /// </summary>
    public sealed class HallView : MonoBehaviour
    {
        public const float X0 = -78f, X1 = 78f, Z0 = -34f, Z1 = 122f;   // inside faces of the walls
        public const float Eave = 19f, Ridge = 41f, Bay = 8f;
        public const float RunwayY = Eave - 1.2f;   // crane runway on both long walls (CraneView runs on it)

        Dictionary<string, Material> _mats;
        Mesh _cube, _cyl;
        readonly Dictionary<Material, List<CombineInstance>> _parts = new Dictionary<Material, List<CombineInstance>>();
        readonly Dictionary<Material, List<CombineInstance>> _noShadow = new Dictionary<Material, List<CombineInstance>>();

        public void Init(Dictionary<string, Material> mats)
        {
            _mats = mats;
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _cube = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);
            tmp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _cyl = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);
            Build();
            Merge(_parts, true);
            Merge(_noShadow, false);
            Colliders();
            Graphics();
            Light();
        }

        Material M(string key) => _mats != null && _mats.TryGetValue(key, out var m) ? m : null;

        void Box(string mat, Vector3 c, Vector3 size, Quaternion rot, bool shadow = true)
        {
            var m = M(mat);
            if (m == null) return;
            var d = shadow ? _parts : _noShadow;
            if (!d.TryGetValue(m, out var list)) d[m] = list = new List<CombineInstance>();
            list.Add(new CombineInstance { mesh = _cube, transform = Matrix4x4.TRS(c, rot, size) });
        }

        void Box(string mat, Vector3 c, Vector3 size) => Box(mat, c, size, Quaternion.identity);

        void Beam(string mat, Vector3 a, Vector3 b, Vector2 section)
        {
            var d = b - a;
            if (d.sqrMagnitude < 1e-4f) return;
            var up = Mathf.Abs(Vector3.Dot(d.normalized, Vector3.up)) > 0.95f ? Vector3.forward : Vector3.up;
            Box(mat, (a + b) * 0.5f, new Vector3(section.x, section.y, d.magnitude), Quaternion.LookRotation(d, up));
        }

        /// <summary>Roof height at x (pitched roof, ridge along z at x = 0).</summary>
        /// <summary>Light-emitting faces of the high-bay lamps (same grid as Build), for the night floodlights (DayCycle).</summary>
        public static List<Vector3> LampSpots()
        {
            var l = new List<Vector3>();
            for (float z = Z0 + Bay; z < Z1; z += Bay * 2)
                for (float x = -60f; x <= 60f; x += 20f)
                    l.Add(new Vector3(x, RoofY(x) - 3.2f - 0.3f, z));
            return l;
        }

        static float RoofY(float x) => Mathf.Lerp(Ridge, Eave, Mathf.Abs(x) / X1);

        void Build()
        {
            const string steel = "Metal_Dark", concrete = "Concrete", accent = "Paint_Yellow";
            // galvanised corrugated sheet (Poly Haven scan) when the scene has it, plain white paint otherwise
            string clad = M("Hall_Sheet") != null ? "Hall_Sheet" : "Silo_White";
            string roofMat = M("Hall_Roof") != null ? "Hall_Roof" : clad;
            // design pass 03.12.: the lower cladding (plinth to window band) is a petrol band, framed by yellow
            string band = M("Hall_Accent") != null ? "Hall_Accent" : clad;
            // ---- portal frames: I-section columns (flanges + web) and rafters, every bay
            for (float z = Z0; z <= Z1 + 0.1f; z += Bay)
            {
                foreach (float sx in new[] { -1f, 1f })
                {
                    float x = sx * (X1 + 0.6f);
                    Box(steel, new Vector3(x, Eave * 0.5f, z), new Vector3(0.9f, Eave, 0.12f));
                    Box(steel, new Vector3(x - sx * 0.4f, Eave * 0.5f, z), new Vector3(0.1f, Eave, 0.55f));
                    Box(steel, new Vector3(x + sx * 0.4f, Eave * 0.5f, z), new Vector3(0.1f, Eave, 0.55f));
                    Box(concrete, new Vector3(x, 0.4f, z), new Vector3(1.6f, 0.8f, 1.2f));
                    // haunch + rafter up to the ridge
                    var top = new Vector3(x - sx * 0.4f, Eave, z);
                    Beam(steel, new Vector3(x - sx * 0.4f, Eave - 2.5f, z), new Vector3(x - sx * 3.5f, RoofY(x - sx * 3.5f) - 0.6f, z), new Vector2(0.4f, 0.4f));
                    Beam(steel, top, new Vector3(0, Ridge - 0.5f, z), new Vector2(0.45f, 0.9f));
                    // tie rod across the hall at eave height every second frame
                }
                if (Mathf.RoundToInt((z - Z0) / Bay) % 2 == 0)
                    Beam(steel, new Vector3(X0, Eave - 1f, z), new Vector3(X1, Eave - 1f, z), new Vector2(0.08f, 0.08f));
            }
            // ---- purlins along the hall
            for (int i = 1; i < 10; i++)
            {
                float t = i / 10f;
                foreach (float sx in new[] { -1f, 1f })
                {
                    float x = sx * X1 * t;
                    Beam(steel, new Vector3(x, RoofY(x) - 0.75f, Z0), new Vector3(x, RoofY(x) - 0.75f, Z1), new Vector2(0.18f, 0.32f));
                }
            }
            // ---- roof sheets with skylight bands (every third strip is open = light falls in)
            int strips = 12;
            for (int i = 0; i < strips; i++)
            {
                foreach (float sx in new[] { -1f, 1f })
                {
                    float xa = sx * X1 * i / strips, xb = sx * X1 * (i + 1) / strips;
                    var a = new Vector3(xa, RoofY(xa) + 0.15f, 0);
                    var b = new Vector3(xb, RoofY(xb) + 0.15f, 0);
                    var mid = (a + b) * 0.5f;
                    var d = b - a;
                    float len = d.magnitude + 0.05f;
                    bool sky = i % 3 == 1;
                    for (float z = Z0; z < Z1; z += Bay)
                    {
                        var c = new Vector3(mid.x, mid.y, z + Bay * 0.5f);
                        if (sky)
                        {
                            Box("Glass", c, new Vector3(len, 0.04f, Bay), Quaternion.FromToRotation(Vector3.right, d.normalized), false);
                        }
                        else
                        {
                            Box(roofMat, c, new Vector3(len, 0.08f, Bay + 0.02f), Quaternion.FromToRotation(Vector3.right, d.normalized));
                        }
                    }
                }
            }
            // ---- long walls: concrete plinth, ribbed cladding, window band
            foreach (float sx in new[] { -1f, 1f })
            {
                float x = sx * (X1 + 0.9f);
                float len = Z1 - Z0;
                Box(concrete, new Vector3(x, 1.6f, (Z0 + Z1) * 0.5f), new Vector3(0.5f, 3.2f, len));
                // cladding 0.8 m thick (inner face unchanged): thinner than the shadow bias of the far cascades and the
                // sun tunnels through it as streaks on the ribs
                float cx = x + sx * 0.31f;
                Box(band, new Vector3(cx, 7.6f, (Z0 + Z1) * 0.5f), new Vector3(0.8f, 8.8f, len));
                Box(accent, new Vector3(x - sx * 0.22f, 11.95f, (Z0 + Z1) * 0.5f), new Vector3(0.06f, 0.22f, len));
                Box("Glass", new Vector3(x, 13.5f, (Z0 + Z1) * 0.5f), new Vector3(0.1f, 3f, len), Quaternion.identity, false);
                Box(clad, new Vector3(cx, 17.3f, (Z0 + Z1) * 0.5f), new Vector3(0.8f, 4.6f, len));
                // eave closure: roof sheets end at the inner wall line, close the gap up to the cladding
                Box(clad, new Vector3(sx * (X1 + 0.45f), Eave + 0.35f, (Z0 + Z1) * 0.5f), new Vector3(1.0f, 0.12f, len));
                Box(accent, new Vector3(x - sx * 0.12f, 3.35f, (Z0 + Z1) * 0.5f), new Vector3(0.06f, 0.3f, len));
                // real ribs as geometry (strong shadow lines at distance); the scan adds the fine corrugation up close
                    for (float z = Z0; z < Z1; z += 0.9f)
                    {
                        Box(band, new Vector3(x - sx * 0.14f, 7.6f, z), new Vector3(0.12f, 8.8f, 0.16f));
                        Box(clad, new Vector3(x - sx * 0.14f, 17.0f, z), new Vector3(0.12f, 4f, 0.16f));
                    }
                for (float z = Z0; z < Z1; z += 2f)
                    Box(steel, new Vector3(x - sx * 0.1f, 13.5f, z), new Vector3(0.14f, 3f, 0.12f));   // window mullions
            }
            // ---- corner posts: the gable strips end at X1, the long walls stand further out - an open slit in all
            // four corners let the sky (red at dusk) show through; a clad corner column closes it
            foreach (float sx in new[] { -1f, 1f })
                foreach (float zc in new[] { Z0 - 0.6f, Z1 + 0.6f })
                {
                    float cx = sx * (X1 + 0.7f);
                    Box(band, new Vector3(cx, (3.2f + 12f) * 0.5f, zc), new Vector3(2.2f, 12f - 3.2f, 2.0f));
                    Box(clad, new Vector3(cx, (12f + Eave + 1f) * 0.5f, zc), new Vector3(2.2f, Eave + 1f - 12f, 2.0f));
                    Box(concrete, new Vector3(cx, 1.6f, zc), new Vector3(2.2f, 3.2f, 2.0f));
                }
            // ---- gable walls: vertical ribbed strips up to the roof line; big open roller door in the south
            foreach (float z in new[] { Z0 - 0.9f, Z1 + 0.9f })
            {
                bool south = z < 0;
                for (float x = X0; x < X1; x += 1.5f)
                {
                    float xm = x + 0.75f;
                    // up past the sloped roof line: flat strip tops under a pitched roof left tiny gaps, and the
                    // sun leaked through them as rain-like streaks on the wall
                    float h = Mathf.Max(RoofY(x), RoofY(x + 1.5f)) + 0.6f;
                    bool door = south && Mathf.Abs(xm) < 9f;   // 18 m wide, 13 m high opening
                    float y0 = door ? 13f : 0f;
                    if (y0 < 3.2f) Box(concrete, new Vector3(xm, 1.6f, z), new Vector3(1.5f, 3.2f, 0.5f));
                    float c0 = Mathf.Max(3.2f, y0);
                    // petrol band up to 12 m like the long walls, light sheet above (the door gap leaves no band)
                    float b1 = Mathf.Min(12f, h);
                    float zo = z + (south ? -0.31f : 0.31f), zr = z + (south ? 0.14f : -0.14f);
                    if (b1 > c0)
                    {
                        Box(band, new Vector3(xm, (c0 + b1) * 0.5f, zo), new Vector3(1.5f, b1 - c0, 0.8f));   // thick: no sun leaking (see long walls)
                        Box(band, new Vector3(xm, (c0 + b1) * 0.5f, zr), new Vector3(0.16f, b1 - c0, 0.12f));
                    }
                    float u0 = Mathf.Max(c0, b1);
                    Box(clad, new Vector3(xm, (u0 + h) * 0.5f, zo), new Vector3(1.5f, h - u0, 0.8f));
                    Box(clad, new Vector3(xm, (u0 + h) * 0.5f, zr), new Vector3(0.16f, h - u0, 0.12f));
                }
                if (south)
                {
                    // door frame + the rolled-up door drum + warning stripes
                    Box(accent, new Vector3(-9.3f, 6.5f, z), new Vector3(0.6f, 13f, 0.7f));
                    Box(accent, new Vector3(9.3f, 6.5f, z), new Vector3(0.6f, 13f, 0.7f));
                    Box(steel, new Vector3(0, 13.4f, z + 0.6f), new Vector3(19f, 1.1f, 1.1f));
                    for (int k = 0; k < 8; k++)
                    {
                        float y = 0.8f + k * 1.6f;
                        Box("Sign_Black", new Vector3(-9.3f, y, z - 0.37f), new Vector3(0.62f, 0.5f, 0.02f), Quaternion.Euler(0, 0, 35));
                        Box("Sign_Black", new Vector3(9.3f, y, z - 0.37f), new Vector3(0.62f, 0.5f, 0.02f), Quaternion.Euler(0, 0, -35));
                    }
                }
            }
            // ---- hall lights: rows of high-bay lamps under the roof
            for (float z = Z0 + Bay; z < Z1; z += Bay * 2)
                for (float x = -60f; x <= 60f; x += 20f)
                {
                    float y = RoofY(x) - 3.2f;
                    Box(steel, new Vector3(x, y + 1.6f, z), new Vector3(0.05f, 3.2f, 0.05f));
                    Add("Metal_Grey", _cyl, new Vector3(x, y, z), Quaternion.identity, new Vector3(1.1f, 0.25f, 1.1f));
                    Add("Light_Emissive", _cyl, new Vector3(x, y - 0.26f, z), Quaternion.identity, new Vector3(0.9f, 0.02f, 0.9f), false);
                }
            // ---- a crane runway along the long walls (detail at height)
            foreach (float sx in new[] { -1f, 1f })
                Box(accent, new Vector3(sx * (X1 - 0.4f), RunwayY, (Z0 + Z1) * 0.5f), new Vector3(0.6f, 0.8f, Z1 - Z0));
        }

        void Add(string mat, Mesh mesh, Vector3 pos, Quaternion rot, Vector3 scale, bool shadow = true)
        {
            var m = M(mat);
            if (m == null) return;
            var d = shadow ? _parts : _noShadow;
            if (!d.TryGetValue(m, out var list)) d[m] = list = new List<CombineInstance>();
            list.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(pos, rot, scale) });
        }

        void Merge(Dictionary<Material, List<CombineInstance>> parts, bool shadows)
        {
            foreach (var kv in parts)
            {
                // split into chunks so bounds stay tight (culling) and index counts stay small
                const int chunk = 600;
                for (int i = 0; i < kv.Value.Count; i += chunk)
                {
                    var go = new GameObject("Hall_" + kv.Key.name);
                    go.transform.SetParent(transform, false);
                    var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                    mesh.CombineMeshes(kv.Value.GetRange(i, Mathf.Min(chunk, kv.Value.Count - i)).ToArray(), true, true);
                    mesh.RecalculateBounds();
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = kv.Key;
                    mr.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
        }

        void Colliders()
        {
            void Wall(Vector3 c, Vector3 s)
            {
                var go = new GameObject("HallWall");
                go.transform.SetParent(transform, false);
                go.transform.position = c;
                go.AddComponent<BoxCollider>().size = s;
            }
            Wall(new Vector3(X0 - 1f, 20f, (Z0 + Z1) * 0.5f), new Vector3(1f, 40f, Z1 - Z0 + 4));
            Wall(new Vector3(X1 + 1f, 20f, (Z0 + Z1) * 0.5f), new Vector3(1f, 40f, Z1 - Z0 + 4));
            Wall(new Vector3(0, 20f, Z1 + 1f), new Vector3(X1 - X0 + 4, 40f, 1f));
            // south: both sides of the door; the opening itself is blocked a few metres outside (the world ends there)
            Wall(new Vector3((X0 - 9f) * 0.5f, 20f, Z0 - 1f), new Vector3(X0 * -1 - 9f, 40f, 1f));
            Wall(new Vector3((X1 + 9f) * 0.5f, 20f, Z0 - 1f), new Vector3(X1 - 9f, 40f, 1f));
            Wall(new Vector3(0, 20f, Z0 - 8f), new Vector3(22f, 40f, 1f));
        }

        /// <summary>
        /// Painted graphics (design pass 03.12., tools/textures/hall_graphics.py): the KIESELWERK wordmark across the
        /// north gable behind the mountain, zone letters A-H on the petrol band of both long walls (one per 3 bays) and a
        /// yellow/black hazard band on every column plinth.
        /// </summary>
        void Graphics()
        {
            // south gable above the roller door (the mountain hides the north gable from the yard); rib faces at
            // Z0 - 0.70 (see Build) -> just in front of them, below the roof line at its ends (RoofY(32) = 32 m)
            Decals.World("wordmark", new Vector3(0, 22.5f, Z0 - 0.6f), Vector3.forward, 64f);
            int zone = 0;
            for (float z = Z0 + Bay * 1.5f; z < Z1 - Bay; z += Bay * 3, zone++)
                foreach (float sx in new[] { -1f, 1f })
                    Decals.World("zones", new Vector3(sx * (X1 + 0.6f), 7.4f, z), new Vector3(-sx, 0, 0), 5.2f, zone % 8, 8);
            for (float z = Z0; z <= Z1 + 0.1f; z += Bay)
                foreach (float sx in new[] { -1f, 1f })
                {
                    // concrete plinth 1.6 x 0.8 x 1.2 at x = ±(X1 + 0.6): band on its inner face
                    var t = Decals.World("chevron", new Vector3(sx * (X1 + 0.6f) - sx * 0.81f, 0.4f, z), new Vector3(-sx, 0, 0), 1.2f, -1, 1, 0.6f, 0f);
                    if (t != null) t.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            Banners();
        }

        /// <summary>
        /// Four cloth banners (KIES / SAND / SPLITT / KW 1987) hanging from the roof over the yard, printed on both
        /// sides, on a steel rod with two hangers; they sway a little (BannerSway). Above the crane bridge (17.8 m).
        /// </summary>
        void Banners()
        {
            var steel = M("Metal_Dark");
            const float z = -6f, w = 3.7f, len = 10f, top = 32f;   // bottoms at 22 m: clear of the crane bridge (17.8 m)
            float[] xs = { -24f, -8f, 8f, 24f };   // where the roof is above 33 m
            for (int i = 0; i < xs.Length; i++)
            {
                float x = xs[i];
                var pivot = new GameObject("Banner_" + i).transform;
                pivot.SetParent(transform, false);
                pivot.position = new Vector3(x, top, z);
                foreach (var (n, off) in new[] { (Vector3.back, -0.02f), (Vector3.forward, 0.02f) })
                {
                    var d = Decals.World("banners", new Vector3(x, top - len * 0.5f, z + off), n, w, i, 4);
                    if (d == null) continue;
                    var holder = d.parent;
                    d.SetParent(pivot, true);
                    if (holder != null && holder.childCount == 0) Destroy(holder.gameObject);
                    if (n == Vector3.back) d.GetComponentInChildren<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }
                if (steel != null)
                {
                    var rod = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    Destroy(rod.GetComponent<Collider>());
                    rod.transform.SetParent(pivot, false);
                    rod.transform.localPosition = new Vector3(0, 0.05f, 0);
                    rod.transform.localRotation = Quaternion.Euler(0, 0, 90);
                    rod.transform.localScale = new Vector3(0.08f, w * 0.56f, 0.08f);
                    rod.GetComponent<MeshRenderer>().sharedMaterial = steel;
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        var hang = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        Destroy(hang.GetComponent<Collider>());
                        hang.transform.SetParent(transform, false);
                        float hx = x + sx * w * 0.45f, ry = RoofY(Mathf.Abs(hx)) - 0.3f;
                        hang.transform.position = new Vector3(hx, (top + ry) * 0.5f, z);
                        hang.transform.localScale = new Vector3(0.025f, Mathf.Max(0.05f, (ry - top) * 0.5f), 0.025f);
                        hang.GetComponent<MeshRenderer>().sharedMaterial = steel;
                    }
                }
                pivot.gameObject.AddComponent<BannerSway>().Phase = i * 1.7f;
            }
        }


        /// <summary>Indoor light: a higher sun shining through the skylights, brighter ambient, a little hall haze.</summary>
        void Light()
        {
            var sun = RenderSettings.sun;
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(52f, 64f, 0);
                // design pass 03.12.: stronger, slightly warmer sun against cool blue shade (was flat and milky)
                sun.intensity = 3.0f;
                sun.color = new Color(1f, 0.86f, 0.7f);
            }
            RenderSettings.ambientSkyColor = new Color(0.36f, 0.46f, 0.66f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.45f, 0.47f);
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.2f, 0.19f);
            RenderSettings.fogColor = new Color(0.66f, 0.72f, 0.8f);
            RenderSettings.fogStartDistance = 40f;
            RenderSettings.fogEndDistance = 420f;
        }
    }

    /// <summary>Slow cloth sway of a hanging banner around its top rod (a few degrees, no physics).</summary>
    public sealed class BannerSway : MonoBehaviour
    {
        public float Phase;
        Quaternion _rest;
        void Start() => _rest = transform.localRotation;
        void Update()
        {
            float t = Time.time * 0.45f + Phase;
            transform.localRotation = _rest * Quaternion.Euler(2.2f * Mathf.Sin(t) + 0.8f * Mathf.Sin(t * 2.3f), 0, 0.6f * Mathf.Sin(t * 0.7f));
        }
    }
}
