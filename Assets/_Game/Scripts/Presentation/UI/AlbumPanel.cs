using System.Collections.Generic;
using KW.Core;
using KW.Core.Economy;
using UnityEngine;
using UnityEngine.UIElements;

namespace KW.Presentation.UI
{
    /// <summary>
    /// "Kieselbuch" page of the site office (plan 18 top 4): the ten pebble sorts as a collection album – a render of
    /// each sort (Resources/Kiesel, from tools/blender/build_hero_pebbles.py), its name, how many you picked by hand and
    /// a line about the stone. Unknown sorts are dark silhouettes with "?". The header shows the completion bonuses.
    /// </summary>
    public sealed class AlbumPanel
    {
        public readonly VisualElement Root;
        readonly GameSession _s;
        readonly Label _head, _bonus;
        readonly List<(string id, Image img, Label name, Label count, Label info, VisualElement card)> _cards =
            new List<(string, Image, Label, Label, Label, VisualElement)>();
        int _shownMask = -1;
        long _shownTotal = -1;

        static readonly Color Paper = new Color(0.93f, 0.9f, 0.82f), Ink = new Color(0.22f, 0.19f, 0.15f), Faded = new Color(0.5f, 0.46f, 0.4f);

        public AlbumPanel(GameSession session)
        {
            _s = session;
            Root = new VisualElement();
            Root.style.flexGrow = 1;
            Root.style.flexDirection = FlexDirection.Column;
            Root.style.paddingLeft = Root.style.paddingRight = 18;
            Root.style.paddingTop = 8;

            var top = new VisualElement();
            top.style.flexDirection = FlexDirection.Row;
            top.style.justifyContent = Justify.SpaceBetween;
            top.style.alignItems = Align.FlexEnd;
            top.style.marginBottom = 12;
            _head = new Label();
            _head.style.fontSize = 22;
            _head.style.unityFontStyleAndWeight = FontStyle.Bold;
            _head.style.color = new Color(0.97f, 0.8f, 0.3f);
            _bonus = new Label();
            _bonus.style.fontSize = 14;
            _bonus.style.color = new Color(0.85f, 0.82f, 0.75f);
            top.Add(_head);
            top.Add(_bonus);
            Root.Add(top);

            var grid = new VisualElement();
            grid.style.flexDirection = FlexDirection.Row;
            grid.style.flexWrap = Wrap.Wrap;
            grid.style.justifyContent = Justify.FlexStart;
            Root.Add(grid);
            foreach (var id in Album.Ids)
            {
                // a page of an old field guide: paper card, the stone, its name in ink, a pencilled count
                var card = new VisualElement();
                card.style.width = Length.Percent(18.6f);   // five per row: everyday sorts above, the rest below
                card.style.height = 238;
                card.style.marginRight = Length.Percent(1.2f);
                card.style.marginBottom = 12;
                card.style.paddingLeft = card.style.paddingRight = 10;
                card.style.paddingTop = 8;
                card.style.backgroundColor = Paper;
                card.style.borderTopLeftRadius = card.style.borderTopRightRadius = card.style.borderBottomLeftRadius = card.style.borderBottomRightRadius = 4;
                card.style.borderBottomWidth = 3;
                card.style.borderBottomColor = new Color(0.72f, 0.66f, 0.55f);
                card.style.alignItems = Align.Center;
                var img = new Image { scaleMode = ScaleMode.ScaleToFit, image = Resources.Load<Texture2D>("Kiesel/" + id) };
                img.style.width = 120;
                img.style.height = 120;
                var name = new Label();
                name.style.fontSize = 16;
                name.style.unityFontStyleAndWeight = FontStyle.Bold;
                name.style.color = Ink;
                name.style.marginTop = 2;
                var count = new Label();
                count.style.fontSize = 13;
                count.style.color = Faded;
                var info = new Label();
                info.style.fontSize = 11;
                info.style.color = Ink;
                info.style.whiteSpace = WhiteSpace.Normal;
                info.style.unityTextAlign = TextAnchor.UpperCenter;
                info.style.marginTop = 4;
                card.Add(img);
                card.Add(name);
                card.Add(count);
                card.Add(info);
                if (Album.IsRare(id))
                {
                    // rare pages get a gold corner tab
                    var tab = new Label("★");
                    tab.style.position = Position.Absolute;
                    tab.style.right = 6;
                    tab.style.top = 4;
                    tab.style.fontSize = 16;
                    tab.style.color = new Color(0.85f, 0.6f, 0.1f);
                    card.Add(tab);
                }
                grid.Add(card);
                _cards.Add((id, img, name, count, info, card));
            }
            Refresh();
        }

        public void Refresh()
        {
            var st = _s.State;
            int mask = 0; long total = 0;
            for (int i = 0; i < Album.Ids.Length; i++) { int c = Album.Count(st, Album.Ids[i]); if (c > 0) mask |= 1 << i; total += c; }
            if (mask == _shownMask && total == _shownTotal) return;
            _shownMask = mask; _shownTotal = total;
            int found = Album.Found(st);
            _head.text = Texts.L($"KIESELBUCH  ·  {found} von {Album.Ids.Length} Sorten", $"PEBBLE BOOK  ·  {found} of {Album.Ids.Length} sorts");
            string a = Album.CommonComplete(st) ? Texts.L("✓ Alltagssorten komplett: +10 % Handwert", "✓ everyday sorts complete: +10% hand value")
                                                : Texts.L($"Alle 7 Alltagssorten: +10 % Handwert", "All 7 everyday sorts: +10% hand value");
            string b = Album.AllComplete(st) ? Texts.L("✓ Buch komplett: +10 %", "✓ book complete: +10%") : Texts.L("Alle 10: noch einmal +10 %", "All 10: another +10%");
            _bonus.text = a + "     " + b;
            foreach (var (id, img, name, count, info, card) in _cards)
            {
                int c = Album.Count(st, id);
                bool known = c > 0;
                img.tintColor = known ? Color.white : new Color(0.16f, 0.14f, 0.12f, 1f);   // silhouette until found
                name.text = known ? Album.Name(id, Texts.English) : "?";
                count.text = known ? Texts.L($"{Texts.Count(c)} gesammelt", $"{Texts.Count(c)} collected")
                                   : Album.IsRare(id) ? Texts.L("selten – halte die Augen offen", "rare – keep your eyes open") : Texts.L("noch nicht gefunden", "not found yet");
                info.text = known ? Album.Info(id, Texts.English) : "";
                card.style.opacity = known ? 1f : 0.82f;
            }
        }
    }
}
