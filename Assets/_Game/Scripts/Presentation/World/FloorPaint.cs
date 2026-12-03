using System.Collections.Generic;
using KW.Core.World;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// Floor markings in the hall (design pass 03.12.): wheel-loader tyre tracks from the roller door round both
    /// flanks of the mountain, sprayed yellow walkway lines along the long walls, parking bays and a keep-clear hatch
    /// at the door. Ribbon meshes that follow the ground (PebbleField.Ground, not the pebbles on it), textures from
    /// tools/textures/hall_graphics.py, materials Resources/Decals/M_Decal_{tracks,line} (SliceBuilder).
    /// </summary>
    public static class FloorPaint
    {
        const float Step = 0.5f;

        public static void Build(Transform parent, PebbleField field)
        {
            var root = new GameObject("FloorPaint").transform;
            root.SetParent(parent, false);
            var tracks = Resources.Load<Material>("Decals/M_Decal_tracks");
            var line = Resources.Load<Material>("Decals/M_Decal_line");
            float x1 = HallView.X1, z0 = HallView.Z0, z1 = HallView.Z1;

            if (tracks != null)
            {
                // main runs: door -> right flank -> behind, door -> left flank -> behind (ends hide at the walls)
                Ribbon(root, field, tracks, 2.8f, 5.6f, 0.03f, P(3, z0 - 2, 4, -24, 9, -12, 22, 0, 42, 10, 60, 22, 68, 42, 69, 70, 66, 100, 58, z1 + 2));
                Ribbon(root, field, tracks, 2.8f, 5.6f, 0.031f, P(-2, z0 - 2, -3, -24, -10, -10, -26, 2, -48, 12, -66, 28, -71, 55, -70, 85, -64, z1 + 2));
                // a second, younger pass beside each, and the short turns to the mountain foot
                Ribbon(root, field, tracks, 2.8f, 5.6f, 0.032f, P(6, z0 - 2, 7.5f, -24, 14, -12, 30, -2, 50, 8, 63, 19, 70, 38));
                Ribbon(root, field, tracks, 2.8f, 5.6f, 0.033f, P(-5, z0 - 2, -7, -22, -16, -9, -34, 3, -52, 16, -58, 30));
            }
            if (line != null)
            {
                // walkways along both long walls, 3 m in front of the column plinths
                foreach (float sx in new[] { -1f, 1f })
                    foreach (float off in new[] { 2.2f, 3.8f })   // a 1.6 m walkway lane between two lines
                        Ribbon(root, field, line, 0.22f, 1.2f, 0.045f, P(sx * (x1 - off), z0 + 4f, sx * (x1 - off), z1 - 3f));
                // parking bays for machines in the free corner right of the door (4 m wide, 9 m deep)
                float bx0 = x1 - 4.2f, bx1 = x1 - 13f;   // bays end at the walkway
                Ribbon(root, field, line, 0.22f, 1.2f, 0.046f, P(bx1, -30f, bx1, -10f));
                for (float z = -30f; z <= -9.9f; z += 5f)
                    Ribbon(root, field, line, 0.22f, 1.2f, 0.047f, P(bx1, z, bx0, z));
            }
            // keep-clear hatch inside the roller door
            var hatch = Decals.World("chevron", new Vector3(0, Ground(field, 0, z0 + 2.2f) + 0.05f, z0 + 2.2f), Vector3.up, 16f, -1, 1, 1.4f, 0f);
            if (hatch != null) hatch.SetParent(root, true);
        }

        internal static List<Vector2> P(params float[] xz)
        {
            var l = new List<Vector2>();
            for (int i = 0; i + 1 < xz.Length; i += 2) l.Add(new Vector2(xz[i], xz[i + 1]));
            return l;
        }

        /// <summary>Base ground height (bilinear between cell centres), ignoring pebbles lying on it.</summary>
        internal static float Ground(PebbleField f, float x, float z)
        {
            if (f == null) return 0f;
            float fx = x + f.Half, fz = z + f.Half;
            int i = Mathf.Clamp(Mathf.FloorToInt(fx), 0, f.N - 2), j = Mathf.Clamp(Mathf.FloorToInt(fz), 0, f.N - 2);
            float tx = Mathf.Clamp01(fx - i), tz = Mathf.Clamp01(fz - j);
            float a = f.Ground(f.Index(i, j)), b = f.Ground(f.Index(i + 1, j));
            float c = f.Ground(f.Index(i, j + 1)), d = f.Ground(f.Index(i + 1, j + 1));
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), tz);
        }

        static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        /// <summary>A flat strip of `width` along a Catmull-Rom path through `pts`, lifted `lift` above the ground; v tiles every `tile` metres.</summary>
        internal static void Ribbon(Transform root, PebbleField field, Material mat, float width, float tile, float lift, List<Vector2> pts)
        {
            // resample the spline evenly
            var path = new List<Vector2> { pts[0] };
            for (int k = 0; k < pts.Count - 1; k++)
            {
                var p0 = pts[Mathf.Max(0, k - 1)]; var p1 = pts[k]; var p2 = pts[k + 1]; var p3 = pts[Mathf.Min(pts.Count - 1, k + 2)];
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(p1, p2) / Step));
                for (int s = 1; s <= n; s++) path.Add(CatmullRom(p0, p1, p2, p3, s / (float)n));
            }
            var verts = new List<Vector3>(path.Count * 2);
            var uvs = new List<Vector2>(path.Count * 2);
            var tris = new List<int>(path.Count * 6);
            float dist = 0f;
            for (int k = 0; k < path.Count; k++)
            {
                var dir = (path[Mathf.Min(path.Count - 1, k + 1)] - path[Mathf.Max(0, k - 1)]).normalized;
                var side = new Vector2(dir.y, -dir.x) * (width * 0.5f);
                if (k > 0) dist += Vector2.Distance(path[k], path[k - 1]);
                foreach (var (o, u) in new[] { (-side, 0f), (side, 1f) })
                {
                    var q = path[k] + o;
                    verts.Add(new Vector3(q.x, Ground(field, q.x, q.y) + lift, q.y));
                    uvs.Add(new Vector2(u, dist / tile));
                }
                if (k > 0)
                {
                    int b = verts.Count - 4;
                    tris.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 });
                }
            }
            var mesh = new Mesh { name = "FloorPaint_" + mat.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            var go = new GameObject(mesh.name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
