using UnityEngine;
using UnityEngine.UIElements;

namespace KW.Presentation.UI
{
    /// <summary>
    /// One line icon per skill / machine, drawn with Painter2D in a unit square (y down).
    /// All glyphs share one style: round caps, stroke = 7.5 % of the size, few filled accents.
    /// </summary>
    public static class SkillGlyphs
    {
        sealed class G
        {
            public Painter2D P;
            public float X, Y, S;
            public Color C;
            public Vector2 V(float x, float y) => new Vector2(X + x * S, Y + y * S);

            public void Line(params float[] xy)
            {
                P.BeginPath();
                P.MoveTo(V(xy[0], xy[1]));
                for (int i = 2; i + 1 < xy.Length; i += 2) P.LineTo(V(xy[i], xy[i + 1]));
                P.Stroke();
            }

            public void Closed(params float[] xy)
            {
                P.BeginPath();
                P.MoveTo(V(xy[0], xy[1]));
                for (int i = 2; i + 1 < xy.Length; i += 2) P.LineTo(V(xy[i], xy[i + 1]));
                P.ClosePath();
                P.Stroke();
            }

            public void Fill(params float[] xy)
            {
                P.BeginPath();
                P.MoveTo(V(xy[0], xy[1]));
                for (int i = 2; i + 1 < xy.Length; i += 2) P.LineTo(V(xy[i], xy[i + 1]));
                P.ClosePath();
                P.Fill();
            }

            public void Ring(float x, float y, float r)
            {
                P.BeginPath(); P.Arc(V(x, y), r * S, 0, 360); P.ClosePath(); P.Stroke();
            }

            public void Dot(float x, float y, float r)
            {
                P.BeginPath(); P.Arc(V(x, y), r * S, 0, 360); P.ClosePath(); P.Fill();
            }

            public void Arc(float x, float y, float r, float a0, float a1)
            {
                P.BeginPath(); P.Arc(V(x, y), r * S, a0, a1); P.Stroke();
            }

            public void Box(float x0, float y0, float x1, float y1) => Closed(x0, y0, x1, y0, x1, y1, x0, y1);
        }

        static readonly G _g = new G();

        /// <summary>Draws the glyph for `id` into the square (x, y, size) in colour c.</summary>
        public static void Draw(Painter2D p, string id, float x, float y, float size, Color c)
        {
            var g = _g;
            g.P = p; g.X = x; g.Y = y; g.S = size; g.C = c;
            p.strokeColor = c;
            p.fillColor = c;
            p.lineWidth = size * 0.075f;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            switch (id)
            {
                // ---------------------------------------------------------------- root + tools
                case "root": // gravel works: mountain with a flag
                    g.Closed(0.08f, 0.86f, 0.4f, 0.3f, 0.56f, 0.56f, 0.66f, 0.42f, 0.92f, 0.86f);
                    g.Line(0.4f, 0.3f, 0.4f, 0.1f);
                    g.Fill(0.4f, 0.1f, 0.6f, 0.16f, 0.4f, 0.22f);
                    g.Dot(0.3f, 0.74f, 0.04f); g.Dot(0.5f, 0.76f, 0.04f); g.Dot(0.7f, 0.74f, 0.04f);
                    break;
                case "shov":
                    g.Line(0.78f, 0.14f, 0.46f, 0.5f);
                    g.Line(0.7f, 0.1f, 0.88f, 0.26f);
                    g.Fill(0.42f, 0.42f, 0.58f, 0.58f, 0.32f, 0.9f, 0.1f, 0.68f);
                    break;
                case "pow": // dumbbell
                    g.Line(0.24f, 0.5f, 0.76f, 0.5f);
                    g.Fill(0.12f, 0.3f, 0.24f, 0.3f, 0.24f, 0.7f, 0.12f, 0.7f);
                    g.Fill(0.76f, 0.3f, 0.88f, 0.3f, 0.88f, 0.7f, 0.76f, 0.7f);
                    g.Line(0.06f, 0.4f, 0.06f, 0.6f); g.Line(0.94f, 0.4f, 0.94f, 0.6f);
                    break;
                case "hand": // open glove
                    g.Closed(0.3f, 0.88f, 0.26f, 0.5f, 0.3f, 0.22f, 0.38f, 0.22f, 0.42f, 0.46f, 0.46f, 0.12f, 0.54f, 0.12f, 0.56f, 0.44f,
                             0.62f, 0.16f, 0.7f, 0.18f, 0.68f, 0.5f, 0.8f, 0.36f, 0.88f, 0.42f, 0.7f, 0.88f);
                    break;
                case "reach": // arrows apart
                    g.Line(0.1f, 0.5f, 0.9f, 0.5f);
                    g.Line(0.24f, 0.36f, 0.1f, 0.5f, 0.24f, 0.64f);
                    g.Line(0.76f, 0.36f, 0.9f, 0.5f, 0.76f, 0.64f);
                    g.Line(0.5f, 0.3f, 0.5f, 0.7f);
                    break;
                case "wide": // broad blade
                    g.Line(0.5f, 0.08f, 0.5f, 0.42f);
                    g.Line(0.4f, 0.08f, 0.6f, 0.08f);
                    g.Fill(0.12f, 0.42f, 0.88f, 0.42f, 0.78f, 0.9f, 0.22f, 0.9f);
                    break;
                case "crit": // clover
                    g.Dot(0.5f, 0.28f, 0.16f); g.Dot(0.28f, 0.5f, 0.16f); g.Dot(0.72f, 0.5f, 0.16f); g.Dot(0.5f, 0.72f, 0.16f);
                    g.Line(0.5f, 0.5f, 0.74f, 0.92f);
                    break;

                // ---------------------------------------------------------------- body
                case "bin": // bucket
                    g.Closed(0.16f, 0.36f, 0.84f, 0.36f, 0.74f, 0.9f, 0.26f, 0.9f);
                    g.Arc(0.5f, 0.38f, 0.3f, 180, 360);
                    g.Line(0.22f, 0.54f, 0.78f, 0.54f);
                    break;
                case "shoes": // boot
                    g.Closed(0.26f, 0.1f, 0.54f, 0.1f, 0.54f, 0.54f, 0.84f, 0.64f, 0.9f, 0.8f, 0.9f, 0.88f, 0.14f, 0.88f, 0.18f, 0.6f);
                    g.Line(0.14f, 0.76f, 0.9f, 0.76f);
                    break;
                case "magnet":
                    g.P.lineWidth = g.S * 0.14f;
                    g.Arc(0.5f, 0.5f, 0.26f, 0, 180);
                    g.Line(0.24f, 0.5f, 0.24f, 0.18f); g.Line(0.76f, 0.5f, 0.76f, 0.18f);
                    g.P.lineWidth = g.S * 0.075f;
                    g.Line(0.16f, 0.24f, 0.32f, 0.24f); g.Line(0.68f, 0.24f, 0.84f, 0.24f);
                    g.Line(0.08f, 0.1f, 0.14f, 0.04f); g.Line(0.92f, 0.1f, 0.86f, 0.04f);
                    break;
                case "jump": // spring + arrow
                    g.Line(0.2f, 0.9f, 0.8f, 0.9f);
                    g.Line(0.3f, 0.84f, 0.7f, 0.76f, 0.3f, 0.68f, 0.7f, 0.6f, 0.3f, 0.52f);
                    g.Line(0.5f, 0.42f, 0.5f, 0.08f);
                    g.Line(0.34f, 0.24f, 0.5f, 0.08f, 0.66f, 0.24f);
                    break;
                case "pockets": // pouch
                    g.Closed(0.2f, 0.4f, 0.8f, 0.4f, 0.86f, 0.88f, 0.14f, 0.88f);
                    g.Line(0.2f, 0.4f, 0.32f, 0.2f, 0.68f, 0.2f, 0.8f, 0.4f);
                    g.Line(0.4f, 0.56f, 0.6f, 0.56f);
                    break;
                case "sprint": // lightning
                    g.Fill(0.58f, 0.06f, 0.2f, 0.54f, 0.46f, 0.54f, 0.38f, 0.94f, 0.8f, 0.42f, 0.54f, 0.42f);
                    break;
                case "radio": // walkie-talkie
                    g.Box(0.3f, 0.32f, 0.7f, 0.92f);
                    g.Line(0.38f, 0.32f, 0.38f, 0.08f);
                    g.Box(0.4f, 0.44f, 0.6f, 0.6f);
                    g.Arc(0.38f, 0.1f, 0.14f, 300, 360); g.Arc(0.38f, 0.1f, 0.26f, 300, 360);
                    break;

                // ---------------------------------------------------------------- operations
                case "bspd": // gear
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4f;
                        g.Line(0.5f + Mathf.Cos(a) * 0.28f, 0.5f + Mathf.Sin(a) * 0.28f, 0.5f + Mathf.Cos(a) * 0.42f, 0.5f + Mathf.Sin(a) * 0.42f);
                    }
                    g.Ring(0.5f, 0.5f, 0.27f);
                    g.Ring(0.5f, 0.5f, 0.1f);
                    break;
                case "truck":
                    g.Closed(0.06f, 0.3f, 0.6f, 0.3f, 0.6f, 0.72f, 0.06f, 0.72f);
                    g.Closed(0.6f, 0.44f, 0.8f, 0.44f, 0.94f, 0.6f, 0.94f, 0.72f, 0.6f, 0.72f);
                    g.Dot(0.24f, 0.78f, 0.09f); g.Dot(0.76f, 0.78f, 0.09f);
                    break;
                case "disp": // dispatcher: a route from a dot to a hopper
                    g.Dot(0.18f, 0.8f, 0.09f);
                    g.Line(0.18f, 0.8f, 0.18f, 0.56f, 0.64f, 0.56f, 0.64f, 0.44f);
                    g.Fill(0.54f, 0.46f, 0.74f, 0.46f, 0.64f, 0.34f);   // arrow head into the hopper
                    g.Closed(0.4f, 0.06f, 0.88f, 0.06f, 0.72f, 0.3f, 0.56f, 0.3f);
                    break;
                case "hopper":
                    g.Ring(0.2f, 0.62f, 0.12f); g.Ring(0.8f, 0.62f, 0.12f);
                    g.Line(0.2f, 0.5f, 0.8f, 0.5f); g.Line(0.2f, 0.74f, 0.8f, 0.74f);
                    g.Dot(0.32f, 0.38f, 0.07f); g.Dot(0.52f, 0.36f, 0.08f); g.Dot(0.7f, 0.39f, 0.06f);
                    if (id == "hopper") g.Closed(0.3f, 0.06f, 0.7f, 0.06f, 0.56f, 0.24f, 0.44f, 0.24f);
                    break;
                case "crew": // wrench
                    g.P.lineWidth = g.S * 0.12f;
                    g.Line(0.24f, 0.78f, 0.6f, 0.42f);
                    g.P.lineWidth = g.S * 0.075f;
                    g.Arc(0.68f, 0.32f, 0.18f, 100, 350);
                    g.Dot(0.22f, 0.8f, 0.08f);
                    break;
                case "mR": // crane boom
                    g.Line(0.12f, 0.9f, 0.12f, 0.2f, 0.9f, 0.2f);
                    g.Line(0.12f, 0.36f, 0.3f, 0.2f);
                    g.Line(0.12f, 0.2f, 0.12f, 0.08f, 0.5f, 0.2f);
                    g.Line(0.78f, 0.2f, 0.78f, 0.56f);
                    g.Closed(0.7f, 0.56f, 0.86f, 0.56f, 0.82f, 0.68f, 0.74f, 0.68f);
                    break;
                case "offl": // moon + star
                    g.Fill(0.56f, 0.1f, 0.3f, 0.2f, 0.2f, 0.5f, 0.3f, 0.78f, 0.6f, 0.9f, 0.86f, 0.74f, 0.58f, 0.7f, 0.44f, 0.5f, 0.46f, 0.26f);
                    g.Dot(0.78f, 0.24f, 0.05f); g.Dot(0.86f, 0.46f, 0.035f);
                    break;

                // ---------------------------------------------------------------- refining
                case "sieb": // sieve
                    g.Ring(0.5f, 0.48f, 0.34f);
                    g.Line(0.28f, 0.22f, 0.28f, 0.74f); g.Line(0.5f, 0.14f, 0.5f, 0.82f); g.Line(0.72f, 0.22f, 0.72f, 0.74f);
                    g.Line(0.18f, 0.36f, 0.82f, 0.36f); g.Line(0.16f, 0.6f, 0.84f, 0.6f);
                    break;
                case "silo":
                    g.Closed(0.3f, 0.1f, 0.7f, 0.1f, 0.7f, 0.56f, 0.5f, 0.72f, 0.3f, 0.56f);
                    g.Line(0.32f, 0.6f, 0.24f, 0.92f); g.Line(0.68f, 0.6f, 0.76f, 0.92f);
                    g.Line(0.3f, 0.3f, 0.7f, 0.3f);
                    break;
                case "shake": // vibrating block
                    g.Box(0.3f, 0.3f, 0.7f, 0.7f);
                    g.Line(0.14f, 0.32f, 0.08f, 0.5f, 0.14f, 0.68f); g.Line(0.86f, 0.32f, 0.92f, 0.5f, 0.86f, 0.68f);
                    g.Line(0.3f, 0.84f, 0.4f, 0.9f, 0.5f, 0.84f, 0.6f, 0.9f, 0.7f, 0.84f);
                    break;
                case "sorter": // funnel
                    g.Closed(0.1f, 0.14f, 0.9f, 0.14f, 0.58f, 0.52f, 0.58f, 0.86f, 0.42f, 0.92f, 0.42f, 0.52f);
                    g.Dot(0.36f, 0.28f, 0.05f); g.Dot(0.56f, 0.28f, 0.05f);
                    break;
                case "wash": // droplet
                    g.Closed(0.5f, 0.08f, 0.76f, 0.5f, 0.76f, 0.62f, 0.68f, 0.82f, 0.5f, 0.9f, 0.32f, 0.82f, 0.24f, 0.62f, 0.24f, 0.5f);
                    g.Arc(0.5f, 0.62f, 0.14f, 100, 170);
                    break;
                case "press": // press
                    g.Line(0.5f, 0.06f, 0.5f, 0.34f);
                    g.Fill(0.24f, 0.34f, 0.76f, 0.34f, 0.76f, 0.46f, 0.24f, 0.46f);
                    g.Box(0.3f, 0.66f, 0.7f, 0.82f);
                    g.Line(0.12f, 0.92f, 0.88f, 0.92f);
                    g.Line(0.18f, 0.56f, 0.26f, 0.56f); g.Line(0.74f, 0.56f, 0.82f, 0.56f);
                    break;
                case "polish": // sparkle
                    g.Fill(0.44f, 0.12f, 0.52f, 0.42f, 0.82f, 0.5f, 0.52f, 0.58f, 0.44f, 0.88f, 0.36f, 0.58f, 0.06f, 0.5f, 0.36f, 0.42f);
                    g.Fill(0.8f, 0.08f, 0.83f, 0.2f, 0.94f, 0.23f, 0.83f, 0.26f, 0.8f, 0.38f, 0.77f, 0.26f, 0.66f, 0.23f, 0.77f, 0.2f);
                    break;

                // ---------------------------------------------------------------- trade
                case "trade": // coin + up arrow
                    g.Ring(0.42f, 0.58f, 0.3f);
                    g.Line(0.42f, 0.44f, 0.42f, 0.72f);
                    g.Line(0.78f, 0.36f, 0.78f, 0.06f); g.Line(0.66f, 0.18f, 0.78f, 0.06f, 0.9f, 0.18f);
                    break;
                case "junkV": // bottle
                    g.Closed(0.42f, 0.08f, 0.58f, 0.08f, 0.58f, 0.3f, 0.72f, 0.44f, 0.72f, 0.9f, 0.28f, 0.9f, 0.28f, 0.44f, 0.42f, 0.3f);
                    g.Line(0.28f, 0.6f, 0.72f, 0.6f);
                    break;
                case "bulk": // stacked crates
                    g.Box(0.08f, 0.56f, 0.46f, 0.9f); g.Box(0.54f, 0.56f, 0.92f, 0.9f); g.Box(0.3f, 0.18f, 0.7f, 0.52f);
                    break;
                case "market": // megaphone
                    g.Closed(0.12f, 0.4f, 0.3f, 0.4f, 0.74f, 0.16f, 0.74f, 0.84f, 0.3f, 0.6f, 0.12f, 0.6f);
                    g.Line(0.24f, 0.6f, 0.3f, 0.86f);
                    g.Arc(0.74f, 0.5f, 0.16f, 300, 420);
                    break;
                case "interest": // bank
                    g.Closed(0.08f, 0.32f, 0.5f, 0.08f, 0.92f, 0.32f);
                    g.Line(0.24f, 0.4f, 0.24f, 0.78f); g.Line(0.42f, 0.4f, 0.42f, 0.78f); g.Line(0.58f, 0.4f, 0.58f, 0.78f); g.Line(0.76f, 0.4f, 0.76f, 0.78f);
                    g.Line(0.08f, 0.9f, 0.92f, 0.9f);
                    break;

                // ---------------------------------------------------------------- explorer
                case "det": // metal detector
                    g.Line(0.76f, 0.1f, 0.4f, 0.66f);
                    g.Line(0.7f, 0.2f, 0.84f, 0.26f);
                    g.Closed(0.12f, 0.72f, 0.44f, 0.6f, 0.6f, 0.76f, 0.3f, 0.9f);
                    g.Arc(0.36f, 0.76f, 0.38f, 200, 250);
                    break;
                case "treasure": // chest
                    g.Box(0.12f, 0.46f, 0.88f, 0.88f);
                    g.Closed(0.12f, 0.46f, 0.18f, 0.22f, 0.82f, 0.22f, 0.88f, 0.46f);
                    g.Fill(0.44f, 0.4f, 0.56f, 0.4f, 0.56f, 0.6f, 0.44f, 0.6f);
                    break;
                case "glitter": // gem
                case "diamond":
                    g.Closed(0.2f, 0.36f, 0.34f, 0.16f, 0.66f, 0.16f, 0.8f, 0.36f, 0.5f, 0.9f);
                    g.Line(0.2f, 0.36f, 0.8f, 0.36f);
                    g.Line(0.34f, 0.16f, 0.42f, 0.36f, 0.5f, 0.9f, 0.58f, 0.36f, 0.66f, 0.16f);
                    break;
                case "dowse": // Y rod
                    g.Line(0.5f, 0.92f, 0.5f, 0.5f, 0.2f, 0.1f);
                    g.Line(0.5f, 0.5f, 0.8f, 0.1f);
                    g.Arc(0.5f, 0.92f, 0.16f, 200, 340);
                    break;
                case "drone":
                    g.Box(0.36f, 0.42f, 0.64f, 0.6f);
                    g.Line(0.36f, 0.46f, 0.2f, 0.32f); g.Line(0.64f, 0.46f, 0.8f, 0.32f);
                    g.Line(0.08f, 0.3f, 0.32f, 0.3f); g.Line(0.68f, 0.3f, 0.92f, 0.3f);
                    g.Line(0.44f, 0.6f, 0.4f, 0.76f); g.Line(0.56f, 0.6f, 0.6f, 0.76f);
                    g.Dot(0.5f, 0.86f, 0.05f);
                    break;

                // ---------------------------------------------------------------- machines (tech_*)
                case "arm": // claw arm
                    g.Line(0.2f, 0.92f, 0.8f, 0.92f);
                    g.Line(0.32f, 0.92f, 0.32f, 0.6f, 0.56f, 0.24f, 0.78f, 0.42f);
                    g.Dot(0.32f, 0.6f, 0.06f); g.Dot(0.56f, 0.24f, 0.06f);
                    g.Line(0.78f, 0.42f, 0.7f, 0.6f); g.Line(0.78f, 0.42f, 0.9f, 0.58f);
                    break;
                case "vac": // vacuum hose + cyclone
                    g.Closed(0.56f, 0.12f, 0.88f, 0.12f, 0.8f, 0.5f, 0.64f, 0.5f);
                    g.Line(0.56f, 0.2f, 0.36f, 0.2f, 0.22f, 0.4f, 0.22f, 0.8f);
                    g.Line(0.12f, 0.86f, 0.32f, 0.86f);
                    g.Dot(0.72f, 0.66f, 0.05f); g.Dot(0.66f, 0.8f, 0.04f);
                    break;
                case "mini":
                case "bag":
                case "big": // excavator
                    g.Closed(0.08f, 0.66f, 0.56f, 0.66f, 0.56f, 0.88f, 0.08f, 0.88f);
                    g.Closed(0.14f, 0.36f, 0.4f, 0.36f, 0.44f, 0.66f, 0.14f, 0.66f);
                    g.Line(0.4f, 0.46f, 0.7f, 0.16f, 0.86f, 0.5f);
                    g.Closed(0.78f, 0.5f, 0.94f, 0.5f, 0.92f, 0.66f, 0.78f, 0.62f);
                    if (id == "big") g.Dot(0.27f, 0.5f, 0.05f);
                    break;
                case "loader": // wheel loader
                    g.Closed(0.08f, 0.44f, 0.6f, 0.44f, 0.6f, 0.72f, 0.08f, 0.72f);
                    g.Box(0.18f, 0.2f, 0.42f, 0.44f);
                    g.Dot(0.2f, 0.78f, 0.1f); g.Dot(0.5f, 0.78f, 0.1f);
                    g.Line(0.6f, 0.5f, 0.78f, 0.5f);
                    g.Closed(0.76f, 0.36f, 0.94f, 0.4f, 0.94f, 0.62f, 0.76f, 0.62f);
                    break;
                case "drag": // dragline
                    g.Box(0.08f, 0.64f, 0.4f, 0.88f);
                    g.Line(0.24f, 0.64f, 0.84f, 0.1f);
                    g.Line(0.84f, 0.1f, 0.84f, 0.6f);
                    g.Closed(0.72f, 0.6f, 0.94f, 0.6f, 0.9f, 0.78f, 0.76f, 0.78f);
                    break;
                case "wheel": // bucket wheel
                    g.Ring(0.66f, 0.38f, 0.26f);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI / 3f;
                        g.Dot(0.66f + Mathf.Cos(a) * 0.26f, 0.38f + Mathf.Sin(a) * 0.26f, 0.06f);
                    }
                    g.Line(0.66f, 0.38f, 0.2f, 0.78f);
                    g.Box(0.06f, 0.78f, 0.44f, 0.92f);
                    break;
                case "blast": // dynamite
                    g.Box(0.16f, 0.4f, 0.36f, 0.92f); g.Box(0.4f, 0.4f, 0.6f, 0.92f);
                    g.Line(0.5f, 0.4f, 0.6f, 0.22f, 0.72f, 0.26f);
                    g.Fill(0.82f, 0.06f, 0.86f, 0.16f, 0.96f, 0.2f, 0.86f, 0.24f, 0.82f, 0.34f, 0.78f, 0.24f, 0.68f, 0.2f, 0.78f, 0.16f);
                    break;
                case "laser":
                    g.Closed(0.08f, 0.3f, 0.42f, 0.3f, 0.42f, 0.56f, 0.08f, 0.56f);
                    g.Line(0.42f, 0.43f, 0.92f, 0.43f);
                    g.Line(0.2f, 0.56f, 0.2f, 0.88f); g.Line(0.08f, 0.88f, 0.34f, 0.88f);
                    g.Dot(0.92f, 0.43f, 0.07f);
                    break;

                case "lock":
                    g.Box(0.26f, 0.46f, 0.74f, 0.86f);
                    g.Arc(0.5f, 0.46f, 0.17f, 180, 360);
                    g.Dot(0.5f, 0.64f, 0.05f);
                    break;
                case "unknown":
                    g.Arc(0.5f, 0.36f, 0.18f, 180, 405);
                    g.Line(0.5f, 0.54f, 0.5f, 0.64f);
                    g.Dot(0.5f, 0.82f, 0.05f);
                    break;
                default:
                    g.Ring(0.5f, 0.5f, 0.3f);
                    break;
            }
        }

        /// <summary>The glyph key for a skill id (machine techs map to their machine).</summary>
        public static string For(string skillId) => skillId != null && skillId.StartsWith("tech_") ? skillId.Substring(5) : skillId;
    }

    /// <summary>A plain element that shows one glyph.</summary>
    public sealed class GlyphView : VisualElement
    {
        public string Id;
        public Color Tint = Color.white;

        public GlyphView(string id, float size)
        {
            Id = id;
            style.width = size;
            style.height = size;
            style.flexShrink = 0;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += ctx =>
            {
                float s = Mathf.Min(contentRect.width, contentRect.height);
                SkillGlyphs.Draw(ctx.painter2D, Id, (contentRect.width - s) * 0.5f, (contentRect.height - s) * 0.5f, s, Tint);
            };
        }

        public void Set(string id, Color tint)
        {
            if (id == Id && tint == Tint) return;
            Id = id;
            Tint = tint;
            MarkDirtyRepaint();
        }
    }
}
