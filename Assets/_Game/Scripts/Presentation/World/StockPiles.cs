using KW.Core;
using KW.Core.Economy;
using KW.Presentation.Feedback;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// The four stockpiles under the screening plant's chutes (sand, fine, coarse, decorative pebbles).
    /// Each pile is a rough cone in the terrain's gravel shader; it grows with the stock (log scale, so the first sales
    /// already show) and eases towards its new size. Sales through the sieve make pebbles fly from the chutes.
    /// </summary>
    public sealed class StockPiles : MonoBehaviour
    {
        // chute outlets / pile centres in the plant's local space (tools/blender/build_yard.py build_screen_plant)
        static readonly float[] ChuteZ = { 2.4f, 0.8f, -0.8f, -2.4f };
        static readonly Color[] Tints =
        {
            new Color(1.12f, 1.02f, 0.84f),   // sand (sand texture, warm)
            new Color(0.92f, 0.9f, 0.88f),    // fine gravel: a bit darker
            new Color(1f, 0.96f, 0.9f),       // coarse gravel
            new Color(1.25f, 1.18f, 1.08f),   // decorative pebbles: bright
        };

        GameSession _s;
        Transform _plant;
        Fx _fx;
        readonly Transform[] _piles = new Transform[4];
        readonly float[] _shown = new float[4];
        float _shake;

        public void Init(GameSession session, Transform plant, Material gravel, Fx fx)
        {
            _s = session;
            _plant = plant;
            _fx = fx;
            if (plant == null) return;
            for (int g = 0; g < 4; g++)
            {
                var go = new GameObject("Pile_" + Grades.All[g].en);
                go.transform.SetParent(transform, false);
                go.transform.position = plant.TransformPoint(new Vector3(2.9f, 0f, ChuteZ[g]));
                go.AddComponent<MeshFilter>().sharedMesh = PileMesh((byte)(g == 0 ? 0 : 255), 17 + g * 7);
                var mat = new Material(gravel) { name = "M_Pile_" + g };
                mat.SetColor("_Tint", Tints[g]);
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                _piles[g] = go.transform;
                _shown[g] = Target(g);
                Apply(g);
            }
            session.Graded += OnGraded;
        }

        void OnDestroy() { if (_s != null) _s.Graded -= OnGraded; }

        float Target(int g)
        {
            long n = _s.State.gradeStock != null && g < _s.State.gradeStock.Length ? _s.State.gradeStock[g] : 0;
            return n <= 0 ? 0f : Mathf.Min(2.8f, 0.2f + 0.5f * Mathf.Log10(1f + n / 12f));
        }

        void Apply(int g)
        {
            float h = _shown[g];
            _piles[g].gameObject.SetActive(h > 0.01f);
            _piles[g].localScale = new Vector3(h, h, h);
        }

        void OnGraded(long[] parts)
        {
            if (_plant == null) return;
            _shake = 1.4f;
            for (int g = 0; g < 4 && g < parts.Length; g++)
            {
                if (parts[g] <= 0) continue;
                var from = _plant.TransformPoint(new Vector3(1.75f, 1.35f, ChuteZ[g]));
                var to = _piles[g].position + Vector3.up * Mathf.Max(0.2f, Target(g) * 0.9f);
                int k = Mathf.Clamp(1 + Mathf.RoundToInt(Mathf.Log(1 + parts[g], 2)), 1, 8);
                for (int i = 0; i < k; i++)
                    _fx.Fly(from + Random.insideUnitSphere * 0.15f, to + Random.insideUnitSphere * 0.3f, 0.45f + Random.value * 0.2f, 0.6f, 0.25f + i * 0.06f + g * 0.05f, 0.45f);
            }
        }

        void Update()
        {
            if (_plant == null) return;
            for (int g = 0; g < 4; g++)
            {
                float t = Target(g);
                if (Mathf.Abs(_shown[g] - t) < 0.001f) continue;
                _shown[g] = Mathf.MoveTowards(_shown[g], t, Time.deltaTime * 0.6f);
                Apply(g);
            }
            // the screen deck rattles while material runs through
            if (_shake > 0)
            {
                _shake -= Time.deltaTime;
                float a = Mathf.Min(1f, _shake) * 0.012f;
                _plant.localPosition = _plantRest + new Vector3(Mathf.Sin(Time.time * 71f) * a, Mathf.Sin(Time.time * 53f) * a * 0.6f, 0);
                if (_shake <= 0) _plant.localPosition = _plantRest;
            }
        }

        Vector3 _plantRest;
        void Start() { if (_plant != null) _plantRest = _plant.localPosition; }

        /// <summary>Unit pile: height 1, radius 1.7, lumpy outline; vertex colour R = gravel amount (0 = sand).</summary>
        static Mesh PileMesh(byte gravel, int seed)
        {
            const int seg = 28, rings = 7;
            var rng = new System.Random(seed);
            var lump = new float[seg];
            for (int i = 0; i < seg; i++) lump[i] = 0.88f + (float)rng.NextDouble() * 0.24f;
            var v = new Vector3[seg * rings + 1];
            var c = new Color32[v.Length];
            for (int r = 0; r < rings; r++)
            {
                float t = r / (float)(rings - 1);                // 0 = rim, 1 = near top
                float h = Mathf.Pow(t, 0.85f) * 0.97f;
                for (int i = 0; i < seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2f;
                    float rad = 1.7f * (1f - t) * Mathf.Lerp(lump[i], 1f, t) + 0.02f;
                    v[r * seg + i] = new Vector3(Mathf.Cos(a) * rad, h - (r == 0 ? 0.04f : 0f), Mathf.Sin(a) * rad);
                }
            }
            v[seg * rings] = new Vector3(0, 1f, 0);
            for (int i = 0; i < c.Length; i++) c[i] = new Color32(gravel, 0, 0, 255);
            var tris = new System.Collections.Generic.List<int>();
            for (int r = 0; r < rings - 1; r++)
                for (int i = 0; i < seg; i++)
                {
                    int a0 = r * seg + i, a1 = r * seg + (i + 1) % seg, b0 = a0 + seg, b1 = a1 + seg;
                    tris.Add(a0); tris.Add(b0); tris.Add(a1);
                    tris.Add(a1); tris.Add(b0); tris.Add(b1);
                }
            int top = seg * rings, last = (rings - 1) * seg;
            for (int i = 0; i < seg; i++) { tris.Add(last + i); tris.Add(top); tris.Add(last + (i + 1) % seg); }
            var m = new Mesh { name = "Pile", vertices = v, colors32 = c, triangles = tris.ToArray() };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
