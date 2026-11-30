using System.Collections.Generic;
using KW.Core.Economy;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// Plan 16 step 1.7 / spec 12 part H (diegetic display): a steel board on the silo with two rows of 7-segment
    /// LED digits – euros and stones that reached the silo in the last minute. Background texture from
    /// tools/ui/build_silo_board.py, materials in Resources/UI (M_SiloBoard, M_SiloLed_On/Off).
    /// </summary>
    public sealed class SiloBoard : MonoBehaviour
    {
        const float W = 3.2f, H = 1.6f;           // board size in metres (texture 1024 x 512)
        const int Digits = 6;
        // LED windows in texture pixels (same numbers as build_silo_board.py: right 46 px, 560 x 120, rows at 0.40 / 0.74)
        static readonly float[] RowCentre = { 0.40f * 512f, 0.74f * 512f };
        const float WinLeft = 1024f - 46f - 560f, WinRight = 1024f - 46f, WinH = 120f;

        // segments a b c d e f g + decimal point, per digit 0-9
        static readonly byte[] Glyph = { 0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F };

        GameState _s;
        Material _on, _off;
        readonly Renderer[][,] _seg = new Renderer[2][,];   // [row][digit, segment 0..7]
        readonly Queue<(float t, double earned, long sold)> _hist = new Queue<(float, double, long)>();
        float _next;

        public static SiloBoard Create(Transform silo, GameState state)
        {
            var mat = Resources.Load<Material>("UI/M_SiloBoard");
            var on = Resources.Load<Material>("UI/M_SiloLed_On");
            var off = Resources.Load<Material>("UI/M_SiloLed_Off");
            if (silo == null || mat == null || on == null || off == null) return null;
            // stand on the silo's face towards the yard centre, at eye-catching height
            var b = new Bounds(silo.position, Vector3.zero);
            foreach (var r in silo.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            var dir = -new Vector3(b.center.x, 0, b.center.z + 6f);
            if (dir.sqrMagnitude < 1e-3f) dir = -silo.forward;
            dir.Normalize();
            // on the cylinder above the legs: find its surface with a ray from outside (fallback: bounds)
            const float height = 6.2f;
            var centre = new Vector3(b.center.x, height, b.center.z);
            float radius = Mathf.Min(b.extents.x, b.extents.z);
            var hits = Physics.RaycastAll(centre + dir * 30f, -dir, 30f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            foreach (var h in hits)
                if (h.transform.IsChildOf(silo) && h.distance < best) { best = h.distance; radius = Vector3.Distance(new Vector3(h.point.x, height, h.point.z), centre); }
            var go = new GameObject("SiloBoard");
            go.transform.position = centre + dir * (radius + 0.14f);
            go.transform.rotation = Quaternion.LookRotation(-dir, Vector3.up);   // +Z into the silo: the quad's front (-Z) looks outwards
            var board = go.AddComponent<SiloBoard>();
            board.Build(mat, on, off, state);
            return board;
        }

        void Build(Material mat, Material on, Material off, GameState s)
        {
            _s = s; _on = on; _off = off;
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(transform, false);
            q.transform.localScale = new Vector3(W, H, 1);
            q.GetComponent<Renderer>().sharedMaterial = mat;
            var back = GameObject.CreatePrimitive(PrimitiveType.Cube);      // steel box behind the plate
            Destroy(back.GetComponent<Collider>());
            back.transform.SetParent(transform, false);
            back.transform.localScale = new Vector3(W - 0.05f, H - 0.05f, 0.12f);
            back.transform.localPosition = new Vector3(0, 0, 0.07f);
            back.GetComponent<Renderer>().sharedMaterial = off;
            for (int row = 0; row < 2; row++)
            {
                _seg[row] = new Renderer[Digits, 8];
                float winW = (WinRight - WinLeft) / 1024f * W, winH = WinH / 512f * H;
                float cellW = winW / (Digits + 0.4f), dh = winH * 0.72f, dw = cellW * 0.62f, t = dh * 0.11f;
                float x0 = (WinLeft / 1024f - 0.5f) * W + cellW * 0.7f, y = (0.5f - RowCentre[row] / 512f) * H;
                for (int d = 0; d < Digits; d++)
                {
                    float cx = x0 + d * cellW;
                    // a, b, c, d, e, f, g, dp  (local positions on the board plane, z slightly in front)
                    var segs = new (Vector2 p, Vector2 s)[]
                    {
                        (new Vector2(cx, y + dh / 2), new Vector2(dw, t)), (new Vector2(cx + dw / 2, y + dh / 4), new Vector2(t, dh / 2)),
                        (new Vector2(cx + dw / 2, y - dh / 4), new Vector2(t, dh / 2)), (new Vector2(cx, y - dh / 2), new Vector2(dw, t)),
                        (new Vector2(cx - dw / 2, y - dh / 4), new Vector2(t, dh / 2)), (new Vector2(cx - dw / 2, y + dh / 4), new Vector2(t, dh / 2)),
                        (new Vector2(cx, y), new Vector2(dw, t)), (new Vector2(cx + dw / 2 + t * 1.6f, y - dh / 2), new Vector2(t * 1.2f, t * 1.2f)),
                    };
                    for (int k = 0; k < 8; k++)
                    {
                        var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        Destroy(c.GetComponent<Collider>());
                        c.transform.SetParent(transform, false);
                        c.transform.localPosition = new Vector3(segs[k].p.x, segs[k].p.y, -0.012f);   // just in front of the plate
                        c.transform.localScale = new Vector3(segs[k].s.x, segs[k].s.y, 0.01f);
                        var r = c.GetComponent<Renderer>();
                        r.sharedMaterial = off;
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        _seg[row][d, k] = r;
                    }
                }
            }
        }

        void Update()
        {
            if (_s == null || Time.time < _next) return;
            _next = Time.time + 1f;
            long sold = _s.stats.sold + _s.stats.machineSold;
            _hist.Enqueue((Time.time, _s.stats.earned, sold));
            while (_hist.Count > 2 && Time.time - _hist.Peek().t > 60f) _hist.Dequeue();
            var o = _hist.Peek();
            float span = Mathf.Max(1f, Time.time - o.t);
            double eur = (_s.stats.earned - o.earned) / span * 60.0, stones = (sold - o.sold) / span * 60.0;
            Show(0, eur, eur < 1000);
            Show(1, stones, false);
        }

        /// <summary>Right-aligned number on a row; one decimal below 1000 if asked, clipped at 999999.</summary>
        void Show(int row, double v, bool oneDecimal)
        {
            v = System.Math.Max(0, System.Math.Min(v, 999999));
            string txt = oneDecimal ? v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) : ((long)v).ToString();
            var digits = new int[Digits];
            var dots = new bool[Digits];
            for (int i = 0; i < Digits; i++) digits[i] = -1;
            int pos = Digits - 1;
            for (int i = txt.Length - 1; i >= 0 && pos >= 0; i--)
            {
                if (txt[i] == '.') { dots[pos] = true; continue; }
                digits[pos--] = txt[i] - '0';
            }
            for (int d = 0; d < Digits; d++)
            {
                int m = digits[d] >= 0 ? Glyph[digits[d]] : 0;
                for (int k = 0; k < 7; k++) Set(_seg[row][d, k], (m >> k & 1) != 0);
                Set(_seg[row][d, 7], dots[d]);
            }
        }

        void Set(Renderer r, bool on)
        {
            var m = on ? _on : _off;
            if (r.sharedMaterial != m) r.sharedMaterial = m;
        }
    }
}
