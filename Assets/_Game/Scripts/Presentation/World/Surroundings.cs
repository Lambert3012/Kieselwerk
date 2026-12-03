using System.Collections.Generic;
using KW.Core.World;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// The works outside the roller door (design pass 03.12.; before: an empty sand plain up to the world edge):
    /// a packed gravel road the customer trucks use, product stockpiles (sand / gravel / chippings) on both sides,
    /// light masts along the road and a belt of conifers beyond the world bounds for depth. Pure dressing, built once
    /// at start; meshes are merged per material.
    /// </summary>
    public static class Surroundings
    {
        /// <summary>Lamp heads of the road masts (DayCycle lights them at night).</summary>
        public static readonly List<Vector3> MastLamps = new List<Vector3>();

        public static void Build(Transform parent, PebbleField field, Dictionary<string, Material> mats, Material gravel)
        {
            var root = new GameObject("Surroundings").transform;
            root.SetParent(parent, false);
            var rnd = new System.Random(1987);

            // ---- road: straight out of the door (trucks come from z = -62 on x = 0), then a gentle bend to the edge
            var roadPts = FloorPaint.P(0, HallView.Z0 + 1f, 0, -70, 4, -100, 12, -130, 18, -170);
            var road = Resources.Load<Material>("Decals/M_Decal_road");
            var tracks = Resources.Load<Material>("Decals/M_Decal_tracks");
            if (road != null) FloorPaint.Ribbon(root, field, road, 8f, 16f, 0.03f, roadPts);
            if (tracks != null)
            {
                FloorPaint.Ribbon(root, field, tracks, 2.8f, 5.6f, 0.036f, Offset(roadPts, -1.7f));
                FloorPaint.Ribbon(root, field, tracks, 2.8f, 5.6f, 0.037f, Offset(roadPts, 1.7f));
            }

            // ---- stockpiles: (x, z, radius, height, kind 0 = gravel, 1 = sand, 2 = chippings)
            var piles = new (float x, float z, float r, float h, int k)[]
            {
                (32, -60, 10, 6, 0), (54, -74, 12, 7, 1), (36, -96, 9, 5.5f, 2), (64, -106, 13, 8, 0), (40, -134, 11, 6.5f, 1),
                (-30, -64, 11, 6.5f, 2), (-54, -84, 14, 8.5f, 0), (-30, -104, 9, 5, 1), (-58, -126, 12, 7, 2), (-90, -70, 10, 6, 1),
            };
            var pileParts = new Dictionary<int, List<CombineInstance>>();
            foreach (var p in piles)
            {
                if (!pileParts.TryGetValue(p.k, out var l)) pileParts[p.k] = l = new List<CombineInstance>();
                l.Add(new CombineInstance { mesh = Pile(field, p.x, p.z, p.r, p.h, rnd), transform = Matrix4x4.identity });
            }
            var tints = new[] { new Color(1f, 1f, 1f), new Color(1.15f, 1.05f, 0.9f), new Color(0.72f, 0.78f, 0.86f) };
            foreach (var kv in pileParts)
            {
                var r = Merge(root, "Stockpiles_" + kv.Key, gravel, kv.Value, true);
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor("_Tint", tints[kv.Key]);
                r.SetPropertyBlock(mpb);
            }

            // ---- light masts along the road (both sides, staggered)
            var metal = Mat(mats, "Metal_Grey");
            var paint = Mat(mats, "Paint_Yellow");
            var lamp = Mat(mats, "Light_Emissive");
            if (lamp == null) lamp = metal;   // no ?? with Unity objects (fake null)
            var cube = Prim(PrimitiveType.Cube);
            var cyl = Prim(PrimitiveType.Cylinder);
            var poles = new List<CombineInstance>();
            var bases = new List<CombineInstance>();
            var heads = new List<CombineInstance>();
            var path = Sample(roadPts, 1f);
            MastLamps.Clear();
            for (int i = 14, side = 1; i < path.Count - 4; i += 28, side = -side)
            {
                var a = path[i]; var dir = (path[i + 1] - a).normalized;
                var n = new Vector2(dir.y, -dir.x) * side;
                var q = a + n * 6.2f;
                float y = FloorPaint.Ground(field, q.x, q.y);
                var basePos = new Vector3(q.x, y, q.y);
                bases.Add(Inst(cyl, basePos + Vector3.up * 0.3f, Quaternion.identity, new Vector3(0.7f, 0.3f, 0.7f)));
                poles.Add(Inst(cyl, basePos + Vector3.up * 5.5f, Quaternion.identity, new Vector3(0.22f, 5.2f, 0.22f)));
                var toRoad = new Vector3(-n.x, 0, -n.y);
                var arm = basePos + Vector3.up * 10.4f + toRoad * 1.1f;
                poles.Add(Inst(cube, arm, Quaternion.LookRotation(toRoad), new Vector3(0.14f, 0.14f, 2.4f)));
                heads.Add(Inst(cube, arm + toRoad * 1.2f - Vector3.up * 0.12f, Quaternion.LookRotation(toRoad), new Vector3(0.5f, 0.12f, 0.8f)));
                MastLamps.Add(arm + toRoad * 1.2f - Vector3.up * 0.3f);
            }
            Merge(root, "MastPoles", metal, poles, true);
            Merge(root, "MastBases", paint, bases, true);
            Merge(root, "MastLamps", lamp, heads, false);

            // ---- conifer belt outside the world bounds (±161): two staggered rows on all four sides
            var far = GameObject.Find("FarGround");
            var farMat = far != null ? far.GetComponent<MeshRenderer>().sharedMaterial : null;
            if (farMat != null)
            {
                var leaf = new Material(farMat) { name = "M_Conifer (runtime)" };
                leaf.SetTexture("_BaseMap", null);
                leaf.SetColor("_BaseColor", new Color(0.13f, 0.21f, 0.14f));
                leaf.SetFloat("_Smoothness", 0.05f);
                var bark = new Material(leaf) { name = "M_Bark (runtime)" };
                bark.SetColor("_BaseColor", new Color(0.24f, 0.17f, 0.12f));
                var cone = ConeMesh(10);
                var crowns = new List<CombineInstance>();
                var trunks = new List<CombineInstance>();
                for (int side = 0; side < 4; side++)
                    for (float t = -205f; t <= 205f; t += 6.5f)
                        for (int row = 0; row < 3; row++)
                        {
                            float d = 176f + row * 9f + (float)rnd.NextDouble() * 6f;
                            float u = t + (row % 2) * 3.2f + (float)(rnd.NextDouble() - 0.5) * 3f;
                            var pos = side switch { 0 => new Vector3(u, 0, -d), 1 => new Vector3(u, 0, d), 2 => new Vector3(d, 0, u), _ => new Vector3(-d, 0, u) };
                            if (side == 1 && Mathf.Abs(u) < 95f && row == 0) continue;   // behind the hall nobody sees the first row
                            float hgt = 9f + (float)rnd.NextDouble() * 9f, rad = hgt * (0.2f + (float)rnd.NextDouble() * 0.05f);
                            pos.y = -0.3f;
                            trunks.Add(Inst(cyl, pos + Vector3.up * 1.2f, Quaternion.identity, new Vector3(rad * 0.18f, 1.2f, rad * 0.18f)));
                            for (int k = 0; k < 3; k++)   // three stacked cones = a fir silhouette
                            {
                                float s = 1f - k * 0.27f;
                                crowns.Add(Inst(cone, pos + Vector3.up * (1.6f + k * hgt * 0.26f), Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0),
                                                new Vector3(rad * s * 2f, hgt * 0.5f * s, rad * s * 2f)));
                            }
                        }
                Merge(root, "Conifers", leaf, crowns, false);
                Merge(root, "ConiferTrunks", bark, trunks, false);
            }
        }

        static Material Mat(Dictionary<string, Material> mats, string key) => mats != null && mats.TryGetValue(key, out var m) ? m : null;

        static Mesh Prim(PrimitiveType t)
        {
            var go = GameObject.CreatePrimitive(t);
            var m = go.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(go);
            return m;
        }

        static CombineInstance Inst(Mesh m, Vector3 p, Quaternion r, Vector3 s) =>
            new CombineInstance { mesh = m, transform = Matrix4x4.TRS(p, r, s) };

        static MeshRenderer Merge(Transform root, string name, Material mat, List<CombineInstance> parts, bool shadows)
        {
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        static List<Vector2> Offset(List<Vector2> pts, float d)
        {
            var o = new List<Vector2>();
            for (int i = 0; i < pts.Count; i++)
            {
                var dir = (pts[Mathf.Min(pts.Count - 1, i + 1)] - pts[Mathf.Max(0, i - 1)]).normalized;
                o.Add(pts[i] + new Vector2(dir.y, -dir.x) * d);
            }
            return o;
        }

        /// <summary>Straight-line resampling every `step` metres (enough for mast spacing).</summary>
        static List<Vector2> Sample(List<Vector2> pts, float step)
        {
            var l = new List<Vector2> { pts[0] };
            for (int k = 0; k < pts.Count - 1; k++)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(pts[k], pts[k + 1]) / step));
                for (int s = 1; s <= n; s++) l.Add(Vector2.Lerp(pts[k], pts[k + 1], s / (float)n));
            }
            return l;
        }

        /// <summary>Unit cone (radius 0.5, height 1, base at y = 0) with `seg` sides.</summary>
        static Mesh ConeMesh(int seg)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                int b = v.Count;
                v.Add(new Vector3(Mathf.Cos(a0) * 0.5f, 0, Mathf.Sin(a0) * 0.5f));
                v.Add(new Vector3(0, 1, 0));
                v.Add(new Vector3(Mathf.Cos(a1) * 0.5f, 0, Mathf.Sin(a1) * 0.5f));
                t.AddRange(new[] { b, b + 1, b + 2 });
            }
            var m = new Mesh();
            m.SetVertices(v); m.SetTriangles(t, 0);
            m.RecalculateNormals();
            return m;
        }

        /// <summary>A stockpile: a noisy cone with a rounded top, sunk 0.3 m into the ground; vertex colour r = 1 (gravel cover).</summary>
        static Mesh Pile(PebbleField field, float cx, float cz, float r, float h, System.Random rnd)
        {
            const int seg = 56, rings = 14;
            var phase = new float[4];
            for (int i = 0; i < 4; i++) phase[i] = (float)rnd.NextDouble() * 6.283f;
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            float y0 = FloorPaint.Ground(field, cx, cz) - 0.3f;
            v.Add(new Vector3(cx, y0 + h, cz)); c.Add(new Color(1, 0, 0, 1));
            for (int ring = 1; ring <= rings; ring++)
            {
                float f = ring / (float)rings;
                for (int s = 0; s < seg; s++)
                {
                    float a = s * Mathf.PI * 2f / seg;
                    float wob = 1f + 0.12f * Mathf.Sin(a * 2f + phase[0]) + 0.07f * Mathf.Sin(a * 3f + phase[1]) + 0.035f * Mathf.Sin(a * 7f + phase[2]);
                    float rr = r * f * wob;
                    // repose slope with a rounded top and a soft toe
                    float hh = h * (1f - Mathf.Pow(f, 1.15f)) * (1f - 0.25f * Mathf.Exp(-f * 9f)) + 0.05f * Mathf.Sin(a * 11f + phase[3]) * f;
                    v.Add(new Vector3(cx + Mathf.Cos(a) * rr, y0 + Mathf.Max(0f, hh) + (ring == rings ? 0f : 0.3f * f), cz + Mathf.Sin(a) * rr));
                    c.Add(new Color(1, 0, 0, 1));
                }
            }
            for (int s = 0; s < seg; s++) t.AddRange(new[] { 0, 1 + (s + 1) % seg, 1 + s });
            for (int ring = 1; ring < rings; ring++)
                for (int s = 0; s < seg; s++)
                {
                    int a = 1 + (ring - 1) * seg + s, b = 1 + (ring - 1) * seg + (s + 1) % seg;
                    int a2 = a + seg, b2 = b + seg;
                    t.AddRange(new[] { a, b, a2, b, b2, a2 });
                }
            var m = new Mesh();
            m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0);
            m.RecalculateNormals();
            return m;
        }
    }
}
