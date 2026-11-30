using KW.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace KW.Presentation.UI
{
    /// <summary>
    /// Field map (key M): the mountain's fields seen from above. Cleared = gold with a flag dot, in progress = shaded
    /// by progress, untouched = dark. Shows the player and how far the diamond search has narrowed
    /// ("needle in a haystack": every cleared field rules one place out).
    /// </summary>
    public sealed class FieldMap
    {
        readonly VisualElement _layer, _canvas;
        readonly Label _title, _diamond, _legend;
        readonly GameSession _s;
        Vector2 _player;
        float _playerYaw;
        public bool IsOpen { get; private set; }

        public FieldMap(VisualElement root, GameSession session)
        {
            _s = session;
            _layer = new VisualElement();
            _layer.AddToClassList("map-layer");
            var card = new VisualElement();
            card.AddToClassList("map-card");
            _layer.Add(card);
            var head = new VisualElement();
            head.AddToClassList("row");
            _title = new Label();
            _title.AddToClassList("map-title");
            head.Add(_title);
            var close = new Label(Texts.L("M / Esc schließen", "M / Esc close"));
            close.AddToClassList("shop-close");
            head.Add(close);
            card.Add(head);
            _diamond = new Label();
            _diamond.AddToClassList("map-diamond");
            card.Add(_diamond);
            _canvas = new VisualElement();
            _canvas.AddToClassList("map-canvas");
            _canvas.generateVisualContent += Draw;
            card.Add(_canvas);
            _legend = new Label(Texts.L("<color=#F2B705>■</color> geräumt    <color=#A0D678>■</color> angefangen    <color=#5C5245>■</color> unberührt    <color=#C8C0B0>□</color> Hof    <color=#78C8FF>●</color> du",
                                        "<color=#F2B705>■</color> cleared    <color=#A0D678>■</color> started    <color=#5C5245>■</color> untouched    <color=#C8C0B0>□</color> yard    <color=#78C8FF>●</color> you"));
            _legend.enableRichText = true;
            _legend.AddToClassList("map-legend");
            card.Add(_legend);
            _layer.style.display = DisplayStyle.None;
            root.Add(_layer);
        }

        public void Toggle() { if (IsOpen) Close(); else Open(); }

        public void Open()
        {
            IsOpen = true;
            _layer.style.display = DisplayStyle.Flex;
            Refresh(_player, _playerYaw);
        }

        public void Close()
        {
            IsOpen = false;
            _layer.style.display = DisplayStyle.None;
        }

        public void Refresh(Vector2 playerXZ, float yaw)
        {
            _player = playerXZ;
            _playerYaw = yaw;
            if (!IsOpen) return;
            var st = _s.State;
            int done = st.sectorsDone.Count, total = _s.Sectors.Count;
            _title.text = Texts.L($"Felder: {done} von {total} geräumt", $"Fields: {done} of {total} cleared");
            if (st.diamondState == 2) _diamond.text = Texts.L("Der Diamant ist gefunden.", "The diamond has been found.");
            else if (st.diamondState == 1) _diamond.text = Texts.L("Der Diamant liegt frei – heb ihn auf!", "The diamond is lying in the open – pick it up!");
            else
            {
                int left = total - done;
                var area = _s.DowseArea();
                _diamond.text = area != null
                    ? Texts.L($"Die Wünschelrute schlägt aus: der Diamant liegt in einem der {area.Count} gold umrandeten Felder.",
                              $"The dowsing rod twitches: the diamond lies in one of the {area.Count} fields outlined in gold.")
                    : Texts.L($"Irgendwo in {Texts.Count(_s.Field.Total)} Steinen liegt ein Diamant – in einem von {left} Feldern.",
                              $"Somewhere in {Texts.Count(_s.Field.Total)} pebbles lies a diamond – in one of {left} fields.");
            }
            _canvas.MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            var r = _canvas.contentRect;
            const float S = KW.Core.World.Sectors.Size;
            // frame = all fields plus the yard (x/z -22..22), square, north (+z) up
            float minX = -24, maxX = 24, minZ = -24, maxZ = 24;
            for (int i = 0; i < _s.Sectors.Count; i++)
            {
                minX = Mathf.Min(minX, _s.Sectors.CenterX(i) - S); maxX = Mathf.Max(maxX, _s.Sectors.CenterX(i) + S);
                minZ = Mathf.Min(minZ, _s.Sectors.CenterZ(i) - S); maxZ = Mathf.Max(maxZ, _s.Sectors.CenterZ(i) + S);
            }
            float span = Mathf.Max(maxX - minX, maxZ - minZ), cxw = (minX + maxX) * 0.5f, czw = (minZ + maxZ) * 0.5f;
            float size = Mathf.Min(r.width, r.height), ox = (r.width - size) * 0.5f, cell = size * S / span;
            System.Func<float, float, Vector2> toMap = (x, z) =>
                new Vector2(ox + ((x - cxw) / span + 0.5f) * size, (0.5f - (z - czw) / span) * size);
            p.fillColor = new Color(0.16f, 0.15f, 0.13f);
            Rect(p, ox, 0, size, size);
            // the yard
            var ya = toMap(-21, 21); var yb = toMap(21, -21);
            p.strokeColor = new Color(0.78f, 0.75f, 0.69f, 0.8f); p.lineWidth = 2f;
            p.BeginPath(); p.MoveTo(ya); p.LineTo(new Vector2(yb.x, ya.y)); p.LineTo(yb); p.LineTo(new Vector2(ya.x, yb.y)); p.ClosePath(); p.Stroke();
            var done = _s.State.sectorsDone;
            for (int s = 0; s < _s.Sectors.Count; s++)
            {
                var c = toMap(_s.Sectors.CenterX(s), _s.Sectors.CenterZ(s));
                float x0 = c.x - cell * 0.46f, y0 = c.y - cell * 0.46f, w = cell * 0.92f;
                bool clear = done.Contains(s);
                float prog = (float)_s.Sectors.Progress(s);
                p.fillColor = clear ? new Color(0.95f, 0.72f, 0.02f)
                    : Color.Lerp(new Color(0.36f, 0.32f, 0.27f), new Color(0.63f, 0.84f, 0.47f), Mathf.Clamp01(prog * 1.4f));
                Rect(p, x0, y0, w, w);
                if (clear)
                {
                    p.fillColor = new Color(0.12f, 0.1f, 0.08f);
                    Rect(p, c.x - cell * 0.05f, c.y - cell * 0.28f, cell * 0.1f, cell * 0.5f);   // flag pole
                }
            }
            // dowsing rod: gold frame around every field of the search area
            var dowse = _s.DowseArea();
            if (dowse != null)
            {
                p.strokeColor = new Color(1f, 0.82f, 0.3f); p.lineWidth = Mathf.Max(2f, cell * 0.08f);
                foreach (var s in dowse)
                {
                    var c = toMap(_s.Sectors.CenterX(s), _s.Sectors.CenterZ(s));
                    float h = cell * 0.5f;
                    p.BeginPath(); p.MoveTo(new Vector2(c.x - h, c.y - h)); p.LineTo(new Vector2(c.x + h, c.y - h));
                    p.LineTo(new Vector2(c.x + h, c.y + h)); p.LineTo(new Vector2(c.x - h, c.y + h)); p.ClosePath(); p.Stroke();
                }
            }
            // the player: dot + view direction
            var pp = toMap(_player.x, _player.y);
            p.fillColor = new Color(0.47f, 0.78f, 1f);
            p.BeginPath(); p.Arc(pp, Mathf.Max(4f, cell * 0.28f), 0, 360); p.ClosePath(); p.Fill();
            float a = _playerYaw * Mathf.Deg2Rad;
            var dir = new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
            p.strokeColor = new Color(0.47f, 0.78f, 1f); p.lineWidth = 3f;
            p.BeginPath(); p.MoveTo(pp); p.LineTo(pp + dir * cell * 1.1f); p.Stroke();
        }

        static void Rect(Painter2D p, float x, float y, float w, float h)
        {
            p.BeginPath();
            p.MoveTo(new Vector2(x, y)); p.LineTo(new Vector2(x + w, y)); p.LineTo(new Vector2(x + w, y + h)); p.LineTo(new Vector2(x, y + h));
            p.ClosePath(); p.Fill();
        }
    }
}
