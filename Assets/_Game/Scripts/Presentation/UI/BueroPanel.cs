using System;
using System.Collections.Generic;
using KW.Core;
using KW.Core.Economy;
using UnityEngine;
using UnityEngine.UIElements;

namespace KW.Presentation.UI
{
    /// <summary>
    /// "Büro" page of the site office (design: Figma "Kieselwerk – Art Direction", docs/art/ui-buero.jpg):
    /// reputation stars, selling the works (hold to confirm), lifetime statistics and the achievement grid.
    /// </summary>
    public sealed class BueroPanel
    {
        public const float HoldSeconds = 1.6f;

        public readonly VisualElement Root;
        readonly GameSession _s;
        readonly Label _stars, _bonus, _next, _pending, _pendingInfo, _sellLabel, _sellHint, _achCount;
        readonly VisualElement _nextFill, _sellBtn, _sellFill;
        readonly List<(AchievementDef def, VisualElement tile, VisualElement badge, VisualElement fill, Label value)> _tiles =
            new List<(AchievementDef, VisualElement, VisualElement, VisualElement, Label)>();
        readonly Dictionary<string, Label> _stats = new Dictionary<string, Label>();
        float _hold = -1;
        int _lastDoneMask = -1;

        /// <summary>The player held the sell button long enough.</summary>
        public event Action SellConfirmed;

        public BueroPanel(GameSession session)
        {
            _s = session;
            Root = new VisualElement();
            Root.AddToClassList("buero");

            // ---------------- left column
            var left = new VisualElement();
            left.AddToClassList("buero-left");
            Root.Add(left);

            var rep = Card(left, "rep-card");
            rep.Add(Caption(Texts.L("RUF DES KIESWERKS", "REPUTATION"), "accent"));
            var row = new VisualElement();
            row.AddToClassList("row-start");
            row.Add(new Icon(Icon.Kind.Star, 56));
            var col = new VisualElement();
            col.style.marginLeft = 14;
            _stars = new Label();
            _stars.AddToClassList("rep-stars");
            _bonus = new Label();
            _bonus.AddToClassList("rep-bonus");
            col.Add(_stars);
            col.Add(_bonus);
            row.Add(col);
            rep.Add(row);
            _next = new Label();
            _next.AddToClassList("rep-next");
            rep.Add(_next);
            rep.Add(Bar(out _nextFill, "rep-bar"));

            var sell = Card(left, "sell-card");
            sell.Add(Caption(Texts.L("WERK VERKAUFEN", "SELL THE WORKS"), null));
            var pr = new VisualElement();
            pr.AddToClassList("row-start");
            _pending = new Label();
            _pending.AddToClassList("sell-pending");
            pr.Add(_pending);
            var st = new Icon(Icon.Kind.Star, 30);
            st.style.marginLeft = 8; st.style.marginRight = 10;
            pr.Add(st);
            _pendingInfo = new Label();
            _pendingInfo.AddToClassList("sell-info");
            pr.Add(_pendingInfo);
            sell.Add(pr);
            var warn = new Label(Texts.L(
                "Du startest an einem neuen Berg. Geld, Fähigkeiten, Maschinen und Funde beginnen von vorn. Sterne, Statistik und Erfolge bleiben.",
                "You start over at a new mountain. Money, skills, machines and finds begin from scratch. Stars, statistics and achievements stay."));
            warn.AddToClassList("sell-warn");
            sell.Add(warn);
            _sellBtn = new VisualElement();
            _sellBtn.AddToClassList("sell-btn");
            _sellFill = new VisualElement();
            _sellFill.AddToClassList("sell-btn-fill");
            _sellBtn.Add(_sellFill);
            _sellLabel = new Label();
            _sellLabel.AddToClassList("sell-btn-label");
            _sellBtn.Add(_sellLabel);
            _sellBtn.RegisterCallback<PointerDownEvent>(e => { if (CanSell) _hold = 0; });
            _sellBtn.RegisterCallback<PointerUpEvent>(e => _hold = -1);
            _sellBtn.RegisterCallback<PointerLeaveEvent>(e => _hold = -1);
            sell.Add(_sellBtn);
            _sellHint = new Label();
            _sellHint.AddToClassList("sell-hint");
            sell.Add(_sellHint);

            var stats = Card(left, "stats-card");
            stats.AddToClassList("grow");
            stats.Add(Caption(Texts.L("STATISTIK", "STATISTICS"), null));
            foreach (var (id, de, en) in new[]
                     {
                         ("prestiges", "Werke verkauft", "Works sold"), ("earned", "Gesamtverdienst", "Lifetime earnings"),
                         ("best", "Bester Lauf", "Best run"), ("dug", "Steine gegraben", "Pebbles dug"), ("time", "Spielzeit", "Time played"),
                     })
            {
                var r = new VisualElement();
                r.AddToClassList("row");
                r.AddToClassList("stat-row");
                var k = new Label(Texts.L(de, en));
                k.AddToClassList("stat-key");
                var v = new Label();
                v.AddToClassList("stat-value");
                r.Add(k);
                r.Add(v);
                stats.Add(r);
                _stats[id] = v;
            }

            // ---------------- right column: achievements
            var right = new VisualElement();
            right.AddToClassList("buero-right");
            Root.Add(right);
            var head = new VisualElement();
            head.AddToClassList("row-start");
            var h = new Label(Texts.L("Erfolge", "Achievements"));
            h.AddToClassList("ach-title");
            head.Add(h);
            _achCount = new Label();
            _achCount.AddToClassList("ach-count");
            head.Add(_achCount);
            right.Add(head);
            var scroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            scroll.AddToClassList("ach-scroll");
            var grid = _grid = new VisualElement();
            grid.AddToClassList("ach-grid");
            scroll.Add(grid);
            right.Add(scroll);
            foreach (var a in Achievements.All) grid.Add(Tile(a));
        }

        VisualElement _grid;
        float _sortIn;
        readonly Dictionary<VisualElement, float> _order = new Dictionary<VisualElement, float>();

        bool CanSell => Prestige.Pending(_s.Config, _s.State) > 0;

        VisualElement Tile(AchievementDef a)
        {
            var tile = new VisualElement();
            tile.AddToClassList("ach-tile");
            var badge = new VisualElement();
            badge.AddToClassList("ach-badge");
            tile.Add(badge);
            var col = new VisualElement();
            col.AddToClassList("ach-text");
            var n = new Label(Texts.L(a.De, a.En));
            n.AddToClassList("ach-name");
            var d = new Label(Texts.L(a.DescDe, a.DescEn));
            d.AddToClassList("ach-desc");
            col.Add(n);
            col.Add(d);
            col.Add(Bar(out var fill, "ach-bar"));
            var v = new Label();
            v.AddToClassList("ach-value");
            col.Add(v);
            tile.Add(col);
            _tiles.Add((a, tile, badge, fill, v));
            return tile;
        }

        static VisualElement Card(VisualElement parent, string cls)
        {
            var c = new VisualElement();
            c.AddToClassList("b-card");
            c.AddToClassList(cls);
            parent.Add(c);
            return c;
        }

        static Label Caption(string text, string extra)
        {
            var l = new Label(text);
            l.AddToClassList("b-caption");
            if (extra != null) l.AddToClassList(extra);
            return l;
        }

        static VisualElement Bar(out VisualElement fill, string cls)
        {
            var b = new VisualElement();
            b.AddToClassList("b-bar");
            b.AddToClassList(cls);
            fill = new VisualElement();
            fill.AddToClassList("b-bar-fill");
            b.Add(fill);
            return b;
        }

        /// <summary>Called every frame while the page is visible.</summary>
        public void Tick(float unscaledDt)
        {
            var c = _s.Config;
            var st = _s.State;
            int stars = st.meta.stars, pending = Prestige.Pending(c, st);
            _stars.text = stars == 1 ? Texts.L("1 Stern", "1 star") : Texts.L($"{stars} Sterne", $"{stars} stars");
            _bonus.text = Texts.L($"+{Bonus(stars)} % auf alle Einnahmen", $"+{Bonus(stars)}% on all income");
            double at = Prestige.NextStarAt(c, st), prev = c.prestigeBase * Math.Pow(Prestige.TotalStars(c, st), 2);
            _next.text = Texts.L("Nächster Stern bei ", "Next star at ") + Texts.Money(at) + Texts.L(" Gesamtverdienst", " lifetime earnings");
            _nextFill.style.width = Length.Percent((float)Math.Clamp((st.stats.earned - prev) / Math.Max(1, at - prev), 0, 1) * 100f);

            _pending.text = "+" + pending;
            _pendingInfo.text = pending > 0
                ? Texts.L($"neue Sterne · danach +{Bonus(stars + pending)} %", $"new stars · then +{Bonus(stars + pending)}%")
                : Texts.L("noch keine neuen Sterne", "no new stars yet");
            _sellBtn.EnableInClassList("disabled", pending <= 0);
            _sellLabel.text = Texts.L("Werk verkaufen · +", "Sell the works · +") + pending;
            _sellHint.text = pending > 0
                ? Texts.L("Zum Bestätigen gedrückt halten", "Hold to confirm")
                : Texts.L("Der erste Stern kommt bei ", "The first new star comes at ") + Texts.Money(at);

            if (_hold >= 0)
            {
                _hold += unscaledDt;
                if (_hold >= HoldSeconds) { _hold = -1; SellConfirmed?.Invoke(); }
            }
            _sellFill.style.width = Length.Percent(_hold < 0 ? 0 : Mathf.Clamp01(_hold / HoldSeconds) * 100f);

            _stats["prestiges"].text = st.meta.prestiges.ToString();
            _stats["earned"].text = Texts.Money(st.stats.earned);
            _stats["best"].text = Texts.Money(Math.Max(st.meta.bestRunEarned, st.stats.runEarned));
            _stats["dug"].text = Texts.Count(st.stats.dugByHand + st.stats.dugByMachines);
            var t = TimeSpan.FromSeconds(st.stats.playSeconds);
            _stats["time"].text = t.TotalHours >= 1 ? $"{(int)t.TotalHours} h {t.Minutes} min" : $"{t.Minutes} min";

            int done = 0;
            double removed = _s.Removed;
            foreach (var (def, tile, badge, fill, value) in _tiles)
            {
                bool has = Achievements.Has(st, def.Id);
                if (has) done++;
                double v = def.Value(st, removed);
                float frac = has ? 1f : (float)Math.Clamp(v / def.Goal, 0, 1);
                fill.style.width = Length.Percent(frac * 100f);
                value.text = has ? Texts.L("Geschafft", "Done") : Progress(def, v);
                tile.EnableInClassList("done", has);
                tile.EnableInClassList("near", !has && frac >= 0.5f);   // design pass 03.12.: "almost there" stands out
                _order[tile] = has ? -1f : frac;
            }
            _achCount.text = Texts.L($"{done} von {_tiles.Count}", $"{done} of {_tiles.Count}");
            // badges only change when an achievement does: rebuild the icons then
            // closest to done first, finished ones at the end (every few seconds while open, stable for equal progress)
            _sortIn -= unscaledDt;
            if (_sortIn <= 0f && _grid != null)
            {
                _sortIn = 4f;
                var kids = new List<VisualElement>(_grid.Children());
                var rank = new Dictionary<VisualElement, int>();
                for (int i = 0; i < _tiles.Count; i++) rank[_tiles[i].tile] = i;
                kids.Sort((x, y) =>
                {
                    int c = (_order.TryGetValue(y, out var b) ? b : 0f).CompareTo(_order.TryGetValue(x, out var a) ? a : 0f);
                    return c != 0 ? c : rank[x].CompareTo(rank[y]);
                });
                bool same = true;
                int k = 0;
                foreach (var ch in _grid.Children()) { if (ch != kids[k]) { same = false; break; } k++; }
                if (!same) { _grid.Clear(); foreach (var ch in kids) _grid.Add(ch); }
            }
            int mask = done;
            if (mask != _lastDoneMask)
            {
                _lastDoneMask = mask;
                foreach (var (def, _, badge, _, _) in _tiles)
                {
                    badge.Clear();
                    badge.Add(new Icon(Achievements.Has(st, def.Id) ? Icon.Kind.Check : Icon.Kind.Lock, 20));
                }
            }
        }

        int Bonus(int stars) => (int)Math.Round(stars * 100 * _s.Config.prestigeBonusPerStar);

        static string Progress(AchievementDef a, double v)
        {
            if (a.Id.StartsWith("mountain_")) return Texts.Percent(v, 2) + " / " + Texts.Percent(a.Goal, 0);
            if (a.Id.StartsWith("earn_")) return Texts.Money(v) + " / " + Texts.Money(a.Goal);
            if (a.Id.StartsWith("hour_")) return $"{v / 3600:0.0} / {a.Goal / 3600:0} h";
            if (a.Id == "diamond") return v >= 1 ? Texts.L("freigelegt", "uncovered") : "–";
            return Texts.Count(Math.Min(v, a.Goal)) + " / " + Texts.Count(a.Goal);
        }
    }
}
