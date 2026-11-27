using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>Far sand plain and a ring of low, hazy hills so the works sits in a landscape (generated at start).</summary>
    public sealed class Horizon : MonoBehaviour
    {
        public Material HillMat;
        public Material CloudMat;
        public int Seed = 11;

        void Start()
        {
            var rng = new System.Random(Seed);
            var mesh = new Mesh { name = "Hills", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            const int seg = 256, rings = 24;
            var v = new Vector3[seg * rings];
            var tris = new int[seg * (rings - 1) * 6];
            var peaks = new float[seg];
            // smooth random skyline: sum of a few sines with random phases
            var ph = new float[6];
            for (int k = 0; k < ph.Length; k++) ph[k] = (float)rng.NextDouble() * 6.283f;
            for (int i = 0; i < seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2;
                float h = 0;
                for (int k = 0; k < ph.Length; k++) h += Mathf.Sin(a * (k * 2 + 3) + ph[k]) / (k + 1.5f);
                peaks[i] = Mathf.Max(0, 10 + h * 14);
            }
            for (int r = 0; r < rings; r++)
            {
                float u = r / (float)(rings - 1);
                float rad = Mathf.Lerp(380, 1400, u);
                float prof = Mathf.Sin(Mathf.Clamp01((u - 0.05f) / 0.8f) * Mathf.PI) * (u < 0.05f ? 0 : 1);
                for (int i = 0; i < seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2;
                    v[r * seg + i] = new Vector3(Mathf.Cos(a) * rad, -0.3f + peaks[i] * prof * Mathf.Lerp(1, 2.2f, u), Mathf.Sin(a) * rad);
                }
            }
            int t = 0;
            for (int r = 0; r < rings - 1; r++)
                for (int i = 0; i < seg; i++)
                {
                    int a = r * seg + i, b = r * seg + (i + 1) % seg, c = a + seg, d = b + seg;
                    tris[t++] = a; tris[t++] = c; tris[t++] = b;
                    tris[t++] = b; tris[t++] = c; tris[t++] = d;
                }
            mesh.vertices = v;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject("Hills");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = HillMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (CloudMat != null)
            {
                var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                dome.name = "CloudDome";
                Destroy(dome.GetComponent<Collider>());
                dome.transform.SetParent(transform, false);
                dome.transform.localScale = Vector3.one * 3600f;
                var dr = dome.GetComponent<MeshRenderer>();
                dr.sharedMaterial = CloudMat;
                dr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                dr.receiveShadows = false;
            }
        }
    }
}
