using UnityEngine;
using UnityEngine.UIElements;

namespace KW.Presentation.UI
{
    /// <summary>Crisp vector icons drawn with Painter2D (no image assets): coin, bucket, mountain, shovel, cart.</summary>
    public sealed class Icon : VisualElement
    {
        public enum Kind { Coin, Bucket, Mountain, Shovel, Container, Silo, Star, Check, Lock }
        readonly Kind _kind;
        static readonly Color Gold = new Color(1f, 0.78f, 0.22f), GoldDark = new Color(0.72f, 0.5f, 0.08f);
        static readonly Color Cream = new Color(0.96f, 0.95f, 0.92f), Sand = new Color(0.84f, 0.77f, 0.63f);
        static readonly Color Yellow = new Color(0.95f, 0.72f, 0.02f), Grey = new Color(0.62f, 0.6f, 0.57f);

        public Icon(Kind kind, float size)
        {
            _kind = kind;
            style.width = size;
            style.height = size;
            style.flexShrink = 0;
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            float w = contentRect.width, h = contentRect.height;
            switch (_kind)
            {
                case Kind.Coin:
                    Circle(p, w * 0.5f, h * 0.5f, w * 0.46f, GoldDark);
                    Circle(p, w * 0.5f, h * 0.46f, w * 0.42f, Gold);
                    p.strokeColor = GoldDark; p.lineWidth = w * 0.06f;
                    p.BeginPath(); p.Arc(new Vector2(w * 0.5f, h * 0.46f), w * 0.28f, 0, 360); p.Stroke();
                    break;
                case Kind.Bucket:
                    p.fillColor = Grey;
                    p.BeginPath();
                    p.MoveTo(new Vector2(w * 0.12f, h * 0.3f)); p.LineTo(new Vector2(w * 0.88f, h * 0.3f));
                    p.LineTo(new Vector2(w * 0.76f, h * 0.92f)); p.LineTo(new Vector2(w * 0.24f, h * 0.92f)); p.ClosePath(); p.Fill();
                    p.fillColor = Sand;
                    p.BeginPath(); p.Arc(new Vector2(w * 0.5f, h * 0.32f), w * 0.36f, 180, 360); p.ClosePath(); p.Fill();
                    p.strokeColor = Cream; p.lineWidth = w * 0.06f;
                    p.BeginPath(); p.Arc(new Vector2(w * 0.5f, h * 0.3f), w * 0.36f, 180, 360); p.Stroke();
                    break;
                case Kind.Mountain:
                    p.fillColor = new Color(0.66f, 0.6f, 0.52f);
                    Tri(p, new Vector2(w * 0.02f, h * 0.92f), new Vector2(w * 0.34f, h * 0.38f), new Vector2(w * 0.62f, h * 0.92f));
                    p.fillColor = new Color(0.82f, 0.76f, 0.66f);
                    Tri(p, new Vector2(w * 0.24f, h * 0.92f), new Vector2(w * 0.6f, h * 0.1f), new Vector2(w * 0.98f, h * 0.92f));
                    p.fillColor = Cream;
                    Tri(p, new Vector2(w * 0.5f, h * 0.32f), new Vector2(w * 0.6f, h * 0.1f), new Vector2(w * 0.7f, h * 0.32f));
                    break;
                case Kind.Shovel:
                    p.strokeColor = new Color(0.7f, 0.5f, 0.3f); p.lineWidth = w * 0.09f; p.lineCap = LineCap.Round;
                    p.BeginPath(); p.MoveTo(new Vector2(w * 0.78f, h * 0.12f)); p.LineTo(new Vector2(w * 0.42f, h * 0.55f)); p.Stroke();
                    p.fillColor = Cream;
                    p.BeginPath();
                    p.MoveTo(new Vector2(w * 0.36f, h * 0.44f)); p.LineTo(new Vector2(w * 0.56f, h * 0.62f));
                    p.LineTo(new Vector2(w * 0.3f, h * 0.92f)); p.LineTo(new Vector2(w * 0.08f, h * 0.7f)); p.ClosePath(); p.Fill();
                    break;
                case Kind.Container:
                    p.fillColor = Yellow;
                    p.BeginPath(); p.MoveTo(new Vector2(w * 0.06f, h * 0.3f)); p.LineTo(new Vector2(w * 0.94f, h * 0.3f));
                    p.LineTo(new Vector2(w * 0.94f, h * 0.86f)); p.LineTo(new Vector2(w * 0.06f, h * 0.86f)); p.ClosePath(); p.Fill();
                    p.fillColor = new Color(0.25f, 0.24f, 0.22f);
                    p.BeginPath(); p.MoveTo(new Vector2(w * 0.62f, h * 0.44f)); p.LineTo(new Vector2(w * 0.8f, h * 0.44f));
                    p.LineTo(new Vector2(w * 0.8f, h * 0.86f)); p.LineTo(new Vector2(w * 0.62f, h * 0.86f)); p.ClosePath(); p.Fill();
                    break;
                case Kind.Silo:
                    p.fillColor = Cream;
                    p.BeginPath(); p.MoveTo(new Vector2(w * 0.28f, h * 0.12f)); p.LineTo(new Vector2(w * 0.72f, h * 0.12f));
                    p.LineTo(new Vector2(w * 0.72f, h * 0.56f)); p.LineTo(new Vector2(w * 0.5f, h * 0.72f)); p.LineTo(new Vector2(w * 0.28f, h * 0.56f)); p.ClosePath(); p.Fill();
                    p.strokeColor = Yellow; p.lineWidth = w * 0.07f;
                    p.BeginPath(); p.MoveTo(new Vector2(w * 0.32f, h * 0.6f)); p.LineTo(new Vector2(w * 0.26f, h * 0.94f)); p.Stroke();
                    p.BeginPath(); p.MoveTo(new Vector2(w * 0.68f, h * 0.6f)); p.LineTo(new Vector2(w * 0.74f, h * 0.94f)); p.Stroke();
                    break;
                case Kind.Star:
                    p.fillColor = Yellow;
                    p.BeginPath();
                    for (int i = 0; i < 10; i++)
                    {
                        float a = Mathf.PI * (-0.5f + i / 5f), r = (i % 2 == 0 ? 0.48f : 0.2f) * w;
                        var v = new Vector2(w * 0.5f + Mathf.Cos(a) * r, h * 0.54f + Mathf.Sin(a) * r);
                        if (i == 0) p.MoveTo(v); else p.LineTo(v);
                    }
                    p.ClosePath(); p.Fill();
                    break;
                case Kind.Check:
                    p.strokeColor = new Color(0.12f, 0.1f, 0.08f); p.lineWidth = w * 0.13f; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round;
                    p.BeginPath(); p.MoveTo(new Vector2(w * 0.2f, h * 0.52f)); p.LineTo(new Vector2(w * 0.4f, h * 0.72f)); p.LineTo(new Vector2(w * 0.8f, h * 0.3f)); p.Stroke();
                    break;
                case Kind.Lock:
                    var lc = new Color(0.55f, 0.5f, 0.42f);
                    p.strokeColor = lc; p.lineWidth = w * 0.1f;
                    p.BeginPath(); p.Arc(new Vector2(w * 0.5f, h * 0.42f), w * 0.17f, 180, 360); p.Stroke();
                    p.fillColor = lc;
                    p.BeginPath(); p.MoveTo(new Vector2(w * 0.22f, h * 0.46f)); p.LineTo(new Vector2(w * 0.78f, h * 0.46f));
                    p.LineTo(new Vector2(w * 0.78f, h * 0.88f)); p.LineTo(new Vector2(w * 0.22f, h * 0.88f)); p.ClosePath(); p.Fill();
                    break;
            }
        }

        static void Circle(Painter2D p, float x, float y, float r, Color c)
        {
            p.fillColor = c;
            p.BeginPath(); p.Arc(new Vector2(x, y), r, 0, 360); p.ClosePath(); p.Fill();
        }

        static void Tri(Painter2D p, Vector2 a, Vector2 b, Vector2 c)
        {
            p.BeginPath(); p.MoveTo(a); p.LineTo(b); p.LineTo(c); p.ClosePath(); p.Fill();
        }
    }
}
