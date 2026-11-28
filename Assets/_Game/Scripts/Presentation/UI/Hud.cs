using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace KW.Presentation.UI
{
    /// <summary>Circular fill gauge (HUD v2 bucket): track + gold arc, orange when full.</summary>
    public sealed class FillRing : VisualElement
    {
        float _f, _shown;
        bool _full;

        public FillRing(float size)
        {
            style.width = size;
            style.height = size;
            style.flexShrink = 0;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            schedule.Execute(() =>
            {
                if (Mathf.Abs(_shown - _f) < 0.001f) return;
                _shown = Mathf.MoveTowards(_shown, _f, 0.05f);
                MarkDirtyRepaint();
            }).Every(16);
        }

        public void Set(float f, bool full)
        {
            if (Mathf.Abs(f - _f) < 0.0001f && full == _full) return;
            _f = f;
            _full = full;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            float w = contentRect.width;
            var c = new Vector2(w * 0.5f, contentRect.height * 0.5f);
            float r = w * 0.5f - 7f;
            p.lineWidth = 11f;
            p.lineCap = LineCap.Butt;
            p.strokeColor = new Color(1, 1, 1, 0.12f);
            p.BeginPath(); p.Arc(c, r, 0, 360); p.ClosePath(); p.Stroke();
            if (_shown > 0.002f)
            {
                p.lineCap = LineCap.Round;
                p.strokeColor = _full ? new Color(1f, 0.55f, 0.16f) : new Color(1f, 0.82f, 0.3f);
                p.BeginPath(); p.Arc(c, r, -90, -90 + 360 * Mathf.Min(_shown, 0.999f)); p.Stroke();
            }
        }
    }

    /// <summary>In-game HUD built in code (UI Toolkit). Everything the player needs at a glance, nothing more.</summary>
    public sealed class Hud
    {
        public readonly VisualElement Root;
        readonly Label _money, _rate, _goalHead, _goalTitle, _goalHint, _bagName, _bagCount, _toolName, _mCount, _mPct, _toast, _promptText, _promptValue, _hintText;
        readonly VisualElement _goal, _goalFill, _bagFill, _cross, _prompt, _toastBox, _hint, _detRow, _detFill, _rush;
        readonly Label _junk, _mNext, _rushText;
        readonly FillRing _bagRing;
        readonly VisualElement _keysPanel, _mFill;
        readonly List<(Label l, float age, Vector2 pos, float rise)> _popups = new List<(Label, float, Vector2, float)>();
        float _toastTimer, _pulseTimer;
        int _lastPopupCount;
        double _shownMoney, _targetMoney;

        public Hud(UIDocument doc, StyleSheet sheet)
        {
            var root = doc.rootVisualElement;
            root.styleSheets.Add(sheet);
            Root = new VisualElement();
            Root.AddToClassList("hud-root");
            Root.pickingMode = PickingMode.Ignore;
            root.Add(Root);

            // money
            var money = Panel("money");
            money.Add(new Icon(Icon.Kind.Coin, 42));
            var mt = new VisualElement();
            mt.AddToClassList("money-text");
            mt.Add(_money = L("money-value", "0 ct"));
            mt.Add(_rate = L("money-rate", ""));
            money.Add(mt);
            _rush = Panel("rush");
            _rush.Add(_rushText = L("rush-text", ""));
            _rush.style.display = DisplayStyle.None;

            // purchase hint
            _hint = Panel("hint");
            _hint.Add(new Icon(Icon.Kind.Container, 20));
            _hint.Add(_hintText = L("hint-text", ""));
            _hint.style.display = DisplayStyle.None;

            // goal
            _goal = Panel("goal");
            _goal.Add(_goalHead = L("goal-head", ""));
            _goal.Add(_goalTitle = L("goal-title", ""));
            _goal.Add(_goalHint = L("goal-hint", ""));
            var gb = new VisualElement();
            gb.AddToClassList("goal-bar");
            gb.Add(_goalFill = new VisualElement());
            _goalFill.AddToClassList("goal-fill");
            _goal.Add(gb);

            // container + tool
            // HUD v2 (Figma "HUD v2 – Spielansicht", docs/art/ui-hud-v2.jpg): bucket as a fill ring
            var bag = Panel("bag");
            _bagRing = new FillRing(112);
            _bagRing.AddToClassList("bag-ring");
            var bi = new Icon(Icon.Kind.Bucket, 52);
            bi.AddToClassList("bag-ring-icon");
            _bagRing.Add(bi);
            bag.Add(_bagRing);
            var bcol = new VisualElement();
            bcol.AddToClassList("bag-col");
            bcol.Add(_bagName = L("bag-name", T("Eimer", "Bucket")));
            bcol.Add(_bagCount = L("bag-count", "0 / 10"));
            var chip = new VisualElement();
            chip.AddToClassList("tool-chip");
            chip.Add(new Icon(Icon.Kind.Shovel, 18));
            chip.Add(_toolName = L("tool-name", T("Hände", "Bare hands")));
            bcol.Add(chip);
            bag.Add(bcol);
            _bagFill = new VisualElement();   // kept for the "full" state only
            _keysPanel = Panel("keys-panel");
            var keys = new VisualElement();
            keys.AddToClassList("keys");
            keys.Add(Key(T("Maus", "Mouse"), T("graben", "dig")));
            keys.Add(Key("E", T("benutzen", "use")));
            keys.Add(Key("T", T("Skilltree", "Skill tree")));
            keys.Add(Key("M", T("Karte", "Map")));
            keys.Add(Key("Esc", T("Menü", "Menu")));
            _junk = L("junk", "");
            _junk.style.display = DisplayStyle.None;
            bcol.Add(_junk);
            _detRow = Row();
            _detRow.AddToClassList("det-row");
            _detRow.Add(L("det-label", T("Detektor", "Detector")));
            var db = new VisualElement();
            db.AddToClassList("det-bar");
            db.Add(_detFill = new VisualElement());
            _detFill.AddToClassList("det-fill");
            _detRow.Add(db);
            _detRow.style.display = DisplayStyle.None;
            bcol.Add(_detRow);
            _keysPanel.Add(keys);

            // mountain
            _sector = Panel("field");
            var sr = new VisualElement();
            sr.AddToClassList("field-row");
            sr.Add(_sectorName = L("sector-name", ""));
            var sb = new VisualElement();
            sb.AddToClassList("field-bar");
            _sectorFill = new VisualElement();
            _sectorFill.AddToClassList("field-fill");
            sb.Add(_sectorFill);
            sr.Add(sb);
            sr.Add(_sectorPct = L("sector-pct", ""));
            _sector.Add(sr);
            _sector.Add(_sectorsDone = L("sector-done", ""));

            var mountain = Panel("mountain");
            mountain.Add(new Icon(Icon.Kind.Mountain, 46));
            var mc = new VisualElement();
            mc.AddToClassList("m-col");
            var r3 = new VisualElement();
            r3.AddToClassList("m-row");
            r3.Add(_mCount = L("m-value", ""));
            r3.Add(L("m-label", T("Steine im Berg", "stones left")));
            mc.Add(r3);
            var mb = new VisualElement();
            mb.AddToClassList("m-bar");
            _mFill = new VisualElement();
            _mFill.AddToClassList("m-fill");
            mb.Add(_mFill);
            mc.Add(mb);
            var r4 = new VisualElement();
            r4.AddToClassList("m-row");
            r4.Add(_mPct = L("m-pct", "0,0000 %"));
            r4.Add(L("m-label", T("abgetragen", "removed")));
            mc.Add(r4);
            mc.Add(_mNext = L("m-next", ""));
            mountain.Add(mc);

            // centre
            _cross = new VisualElement();
            _cross.AddToClassList("crosshair");
            Root.Add(_cross);
            _prompt = new VisualElement();
            _prompt.AddToClassList("prompt");
            var pb = new VisualElement();
            pb.AddToClassList("panel");
            pb.AddToClassList("prompt-box");
            _promptKey = L("key-cap", "E");
            pb.Add(_promptKey);
            pb.Add(_promptText = L("prompt-text", ""));
            pb.Add(_promptValue = L("prompt-value", ""));
            _prompt.Add(pb);
            _prompt.style.display = DisplayStyle.None;
            Root.Add(_prompt);

            _toastBox = new VisualElement();
            _toastBox.AddToClassList("toast");
            _toast = L("toast-text", "");
            _toast.AddToClassList("panel");
            _toastBox.Add(_toast);
            Root.Add(_toastBox);
        }

        VisualElement Panel(string cls)
        {
            var v = new VisualElement();
            v.AddToClassList("panel");
            v.AddToClassList(cls);
            v.pickingMode = PickingMode.Ignore;
            Root.Add(v);
            return v;
        }

        static VisualElement Row()
        {
            var v = new VisualElement();
            v.AddToClassList("row");
            return v;
        }

        static string T(string de, string en) => Texts.L(de, en);

        static Label L(string cls, string text)
        {
            var l = new Label(text);
            l.AddToClassList(cls);
            l.pickingMode = PickingMode.Ignore;
            return l;
        }

        static VisualElement Key(string cap, string text)
        {
            var k = new VisualElement();
            k.AddToClassList("key");
            k.Add(L("key-cap", cap));
            k.Add(L("key-text", text));
            return k;
        }

        public bool Visible { set => Root.style.display = value ? DisplayStyle.Flex : DisplayStyle.None; }

        public void SetMoney(double money, double ratePerSec)
        {
            _targetMoney = money;
            _rate.text = ratePerSec > 0.0001 ? "+" + Texts.Money(ratePerSec) + T(" pro Sek.", " per sec") : "";
        }

        public void PulseMoney() => _pulseTimer = 0.35f;
        public void SnapMoney() => _shownMoney = _targetMoney;

        public void SetBag(string containerName, int bag, int cap, string tool)
        {
            _bagName.text = containerName.ToUpperInvariant();
            _bagCount.text = $"{Texts.Count(bag)} / {Texts.Count(cap)}";
            float f = cap > 0 ? Mathf.Clamp01(bag / (float)cap) : 0;
            _bagRing.Set(f, bag >= cap);
            _bagCount.EnableInClassList("full", bag >= cap);
            _toolName.text = tool;
        }

        /// <summary>Key help only while the player is new (HUD v2: as little screen as possible).</summary>
        public void ShowKeys(bool show) => _keysPanel.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;

        public void SetMountain(long left, double removed)
        {
            _mCount.text = Texts.Count(left);
            _mPct.text = Texts.Percent(removed, removed < 0.001 ? 4 : removed < 0.1 ? 3 : 2);
            _mFill.style.width = Length.Percent(Mathf.Max(1.5f, (float)removed * 100f));
        }

        public void SetGoal(string head, string title, string hint, float progress, bool done)
        {
            _goal.style.display = string.IsNullOrEmpty(title) ? DisplayStyle.None : DisplayStyle.Flex;
            _goalHead.text = head;
            _goalTitle.text = title;
            _goalHint.text = hint;
            _goalFill.style.width = Length.Percent(Mathf.Clamp01(progress) * 100);
            _goal.EnableInClassList("done", done);
        }

        Label _promptKey;

        /// <summary>Action line above the bottom panels; key = the key cap shown in front (E by default).</summary>
        public void SetPrompt(string text, string value, string key = "E")
        {
            if (_promptKey != null) _promptKey.text = key ?? "E";
            _prompt.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
            _promptText.text = text ?? "";
            _promptValue.text = value ?? "";
        }

        public void SetHint(string text)
        {
            _hint.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
            _hintText.text = text ?? "";
        }

        public void SetJunk(int count, bool free)
        {
            _junk.style.display = count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _junk.text = T($"Kram: {count} Stück", $"Junk: {count} pieces") + (free ? "" : T(" · belegt Platz · am Sortiertisch abgeben", " · takes space · drop it at the sorting table"));
        }

        public void SetDetector(bool has, float signal)
        {
            _detRow.style.display = has ? DisplayStyle.Flex : DisplayStyle.None;
            _detFill.style.width = Length.Percent(Mathf.Clamp01(signal) * 100);
            _detFill.EnableInClassList("hot", signal > 0.7f);
        }

        public void SetRush(float secondsLeft)
        {
            _rush.style.display = secondsLeft > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (secondsLeft > 0) _rushText.text = T($"KIESRAUSCH ×3 · {Mathf.CeilToInt(secondsLeft)} s", $"GRAVEL RUSH ×3 · {Mathf.CeilToInt(secondsLeft)} s");
        }

        public void SetNextMilestone(string text) => _mNext.text = text ?? "";

        VisualElement _sector, _sectorFill;
        Label _sectorName, _sectorPct, _sectorsDone;

        /// <summary>The mountain field the player works on (name null = not on a field).</summary>
        public void SetSector(string name, double progress, bool clear, int done, int total)
        {
            _sector.style.display = name == null && done == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            _sectorName.text = name == null ? T("KEIN FELD", "NO FIELD") : T("FELD ", "FIELD ") + name;
            _sectorPct.text = name == null ? "" : clear ? T("geräumt ✓", "cleared ✓") : Texts.Percent(progress, 0);
            _sectorFill.style.width = Length.Percent(name == null ? 0 : (float)progress * 100f);
            _sector.EnableInClassList("clear", clear);
            _sectorsDone.text = T($"Felder geräumt: {done} von {total}", $"Fields cleared: {done} of {total}");
        }

        public void SetTargeting(bool onGravel) => _cross.EnableInClassList("target", onGravel);

        readonly Queue<(string text, float seconds)> _goldQueue = new Queue<(string, float)>();
        bool _toastGold;

        /// <summary>
        /// Short message under the crosshair. Gold (important) messages are never cut off: while one shows,
        /// further gold messages wait in line and ordinary ones are dropped.
        /// </summary>
        public void Toast(string text, bool gold = false, float seconds = 1.8f)
        {
            if (_toastGold && _toastTimer > 0.4f)
            {
                if (gold && _goldQueue.Count < 4) _goldQueue.Enqueue((text, seconds));
                return;
            }
            ShowToast(text, gold, seconds);
        }

        void ShowToast(string text, bool gold, float seconds)
        {
            _toastGold = gold;
            _toast.text = text;
            _toastBox.EnableInClassList("gold", gold);
            _toastBox.AddToClassList("show");
            _toastTimer = seconds;
        }

        /// <summary>Floating "+3" near the crosshair (or a money popup at the screen position of the silo).</summary>
        public void Popup(string text, Vector2 screenPos01, bool money = false)
        {
            // fast digging: merge "+N" popups instead of stacking them on top of each other
            if (!money && text.StartsWith("+") && int.TryParse(text.Substring(1).Replace(".", "").Replace(",", ""), out int n)
                && _popups.Count > 0 && _popups[_popups.Count - 1].age < 0.35f && _lastPopupCount > 0
                && !_popups[_popups.Count - 1].l.ClassListContains("money"))
            {
                var last = _popups[_popups.Count - 1];
                _lastPopupCount += n;
                last.l.text = "+" + Texts.Count(_lastPopupCount);
                _popups[_popups.Count - 1] = (last.l, 0.05f, last.pos, last.rise);
                return;
            }
            _lastPopupCount = 0;
            if (!money && text.StartsWith("+")) int.TryParse(text.Substring(1).Replace(".", "").Replace(",", ""), out _lastPopupCount);
            var l = L("popup", text);
            if (money) l.AddToClassList("money");
            Root.Add(l);
            var jitter = money ? Vector2.zero : new Vector2(Random.Range(-0.02f, 0.02f), Random.Range(-0.01f, 0.01f));
            _popups.Add((l, 0, screenPos01 + jitter, money ? 90 : 60));
        }

        public void Tick(float dt)
        {
            if (_toastTimer > 0)
            {
                _toastTimer -= dt;
                if (_toastTimer <= 0)
                {
                    _toastBox.RemoveFromClassList("show");
                    _toastGold = false;
                    if (_goldQueue.Count > 0) { var (t, s) = _goldQueue.Dequeue(); ShowToast(t, true, s); }
                }
            }
            // rolling cash counter
            if (_shownMoney != _targetMoney)
            {
                double diff = _targetMoney - _shownMoney;
                double step = System.Math.Max(System.Math.Abs(diff) * dt * 6, 0.01);
                _shownMoney = System.Math.Abs(diff) <= step ? _targetMoney : _shownMoney + System.Math.Sign(diff) * step;
            }
            _money.text = Texts.Money(_shownMoney);
            _pulseTimer -= dt;
            _money.EnableInClassList("pulse", _pulseTimer > 0);

            var size = Root.layout.size;
            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                var (l, age, pos, rise) = _popups[i];
                age += dt;
                float u = age / 1.1f;
                l.style.left = pos.x * size.x - 30;
                l.style.top = (1 - pos.y) * size.y - 20 - rise * Mathf.Sqrt(u);
                l.style.opacity = 1 - Mathf.Clamp01((u - 0.6f) / 0.4f);
                if (u >= 1) { l.RemoveFromHierarchy(); _popups.RemoveAt(i); }
                else _popups[i] = (l, age, pos, rise);
            }
        }
    }
}
