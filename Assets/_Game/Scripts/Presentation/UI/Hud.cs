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
        sealed class FlyCoin { public VisualElement E; public float T, Delay, Dur; public Vector2 A, C, B; public int Index; public System.Action<int> Arrive; }
        readonly List<FlyCoin> _flyCoins = new List<FlyCoin>();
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
            var coin = new Icon(Icon.Kind.Coin, 42);
            coin.AddToClassList("money-coin");   // dark disc behind the gold coin on the yellow plate
            money.Add(coin);
            var mt = new VisualElement();
            mt.AddToClassList("money-text");
            mt.Add(_money = L("money-value", "0 ct"));
            mt.Add(_rate = L("money-rate", ""));
            money.Add(mt);
            _rush = Panel("rush");
            _rush.Add(_rushText = L("rush-text", ""));
            _rush.style.display = DisplayStyle.None;
            _golden = Panel("golden");
            _golden.Add(L("golden-text", T("☀ GOLDENE STUNDE · ×1,25", "☀ GOLDEN HOUR · ×1.25")));
            _golden.style.display = DisplayStyle.None;
            // blasting charges: three sticks that fill up again
            _blast = Panel("blast");
            var sticks = new VisualElement();
            sticks.AddToClassList("blast-sticks");
            for (int i = 0; i < 3; i++)
            {
                var st = new VisualElement();
                st.AddToClassList("blast-stick");
                var fill = new VisualElement();
                fill.AddToClassList("blast-fill");
                st.Add(fill);
                sticks.Add(st);
                _blastFill[i] = fill;
            }
            _blast.Add(sticks);
            var blastCol = new VisualElement();
            blastCol.Add(L("blast-title", T("SPRENGLADUNG", "BLASTING CHARGE")));
            blastCol.Add(_blastInfo = L("blast-info", ""));
            _blast.Add(blastCol);
            _blast.style.display = DisplayStyle.None;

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
            keys.Add(Key(T("RMB", "RMB"), T("werfen", "throw")));
            keys.Add(Key("H", T("aufschlagen", "crack")));
            keys.Add(_blastKey = Key("G", T("sprengen", "blast")));
            _blastKey.style.display = DisplayStyle.None;
            keys.Add(Key("T", T("Skilltree", "Skill tree")));
            keys.Add(Key("M", T("Karte", "Map")));
            keys.Add(Key("P", T("Foto", "Photo")));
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
            // design pass 03.12.: 10 % notches over the fill, and a second thin bar for the whole mountain
            for (int i = 1; i < 10; i++)
            {
                var tick = new VisualElement { pickingMode = PickingMode.Ignore };
                tick.AddToClassList("field-tick");
                tick.style.left = Length.Percent(i * 10);
                sb.Add(tick);
            }
            sr.Add(sb);
            sr.Add(_sectorPct = L("sector-pct", ""));
            _sector.Add(sr);
            var dr = new VisualElement();
            dr.AddToClassList("field-row2");
            dr.Add(_sectorsDone = L("sector-done", ""));
            var mini = new VisualElement();
            mini.AddToClassList("field-mini");
            mini.Add(_doneFill = new VisualElement());
            _doneFill.AddToClassList("field-mini-fill");
            dr.Add(mini);
            _sector.Add(dr);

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
            _chain = new Label();
            _chain.AddToClassList("chain");
            _chain.pickingMode = PickingMode.Ignore;
            Root.Add(_chain);
            _prompt = new VisualElement();
            _prompt.AddToClassList("prompt");
            var pb = new VisualElement();
            pb.AddToClassList("panel");
            pb.AddToClassList("prompt-box");
            _promptKey = L("key-cap", "E");
            pb.Add(_promptKey);
            _promptGlyph = new Image { scaleMode = ScaleMode.ScaleToFit };
            _promptGlyph.AddToClassList("key-glyph");
            _promptGlyph.style.display = DisplayStyle.None;
            pb.Insert(1, _promptGlyph);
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

        // ---- confetti for the big moments (milestone, field cleared, achievement, order, chain ×25, rare finds)
        sealed class Bit { public VisualElement E; public Vector2 P, V; public float Rot, Spin, Life, Max, Phase; }
        readonly List<Bit> _bits = new List<Bit>();
        readonly Stack<VisualElement> _bitPool = new Stack<VisualElement>();
        static readonly Color[] ConfettiColors =
        {
            new Color(1f, 0.82f, 0.2f), new Color(0.95f, 0.36f, 0.16f), new Color(0.35f, 0.75f, 0.95f),
            new Color(0.55f, 0.85f, 0.4f), new Color(0.95f, 0.95f, 0.9f), new Color(0.9f, 0.4f, 0.75f),
        };
        readonly System.Random _confettiRng = new System.Random();

        /// <summary>
        /// Paper confetti bursting from a screen point (0..1, y up): shoots up, then flutters down swaying and turning.
        /// n ~15 small (rare find), ~40 normal, ~90 big (milestone). Never catches clicks.
        /// </summary>
        public void Confetti(int n, Vector2 from01, float spread = 1f)
        {
            var size = Root.layout.size;
            if (size.x <= 0) return;
            var from = new Vector2(from01.x * size.x, (1 - from01.y) * size.y);
            var r = _confettiRng;
            for (int i = 0; i < n && _bits.Count < 260; i++)
            {
                var e = _bitPool.Count > 0 ? _bitPool.Pop() : NewBit();
                e.style.display = DisplayStyle.Flex;
                var c = ConfettiColors[r.Next(ConfettiColors.Length)];
                e.style.backgroundColor = c;
                bool strip = r.NextDouble() < 0.35;
                e.style.width = strip ? 5 : 9;
                e.style.height = strip ? 16 : 7;
                float ang = ((float)r.NextDouble() - 0.5f) * 2.4f * spread;
                float sp = 500f + 700f * (float)r.NextDouble();
                _bits.Add(new Bit
                {
                    E = e, P = from,
                    V = new Vector2(Mathf.Sin(ang) * sp, -Mathf.Cos(ang) * sp),
                    Rot = (float)r.NextDouble() * 360f, Spin = ((float)r.NextDouble() - 0.5f) * 720f,
                    Max = 2.4f + (float)r.NextDouble() * 1.4f, Phase = (float)r.NextDouble() * 6.28f,
                });
            }
        }

        VisualElement NewBit()
        {
            var e = new VisualElement();
            e.pickingMode = PickingMode.Ignore;
            e.style.position = Position.Absolute;
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = 1;
            Root.Add(e);
            return e;
        }

        void TickConfetti(float dt)
        {
            for (int i = _bits.Count - 1; i >= 0; i--)
            {
                var b = _bits[i];
                b.Life += dt;
                // paper: strong air drag, light gravity, sways sideways as it falls
                b.V *= Mathf.Exp(-dt * 2.6f);
                b.V.y += 520f * dt;
                b.P += b.V * dt + new Vector2(Mathf.Sin(b.Life * 5f + b.Phase) * 60f * dt, 0);
                b.Rot += b.Spin * dt;
                b.E.style.left = b.P.x;
                b.E.style.top = b.P.y;
                b.E.style.rotate = new Rotate(new Angle(b.Rot));
                // the flip: a paper bit turns its edge to you now and then
                float flip = Mathf.Abs(Mathf.Sin(b.Life * 7f + b.Phase));
                b.E.style.scale = new Scale(new Vector3(0.25f + 0.75f * flip, 1, 1));
                b.E.style.opacity = Mathf.Clamp01((b.Max - b.Life) / 0.5f);
                if (b.Life >= b.Max)
                {
                    b.E.style.display = DisplayStyle.None;
                    _bitPool.Push(b.E);
                    _bits.RemoveAt(i);
                }
            }
        }

        // ---- pick chain ("×12" next to the crosshair): pops on every stone, warms up from white to gold to orange
        Label _chain;
        float _chainAge = 99f, _chainHold;
        int _chainN;

        /// <summary>The pick chain grew to n (0 = broken). Shown from 3 on; a milestone (every 25) pops extra big.</summary>
        public void SetChain(int n)
        {
            if (n <= 0) { _chainHold = Mathf.Min(_chainHold, 0.25f); return; }
            _chainN = n;
            _chainAge = n % 25 == 0 ? -0.15f : 0f;   // milestone: a longer, bigger pop
            _chainHold = 1.3f;
            _chain.text = "×" + n;
        }

        void TickChain(float dt)
        {
            _chainAge += dt;
            _chainHold -= dt;
            bool show = _chainN >= 3 && _chainHold > 0;
            _chain.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (!show) return;
            float heat = Mathf.Clamp01(_chainN / 40f);
            var cold = new Color(1f, 1f, 1f);
            var gold = new Color(1f, 0.84f, 0.3f);
            var hot = new Color(1f, 0.45f, 0.12f);
            _chain.style.color = heat < 0.5f ? Color.Lerp(cold, gold, heat * 2f) : Color.Lerp(gold, hot, heat * 2f - 1f);
            // elastic pop, bigger for longer chains; wobble a little when hot
            float a = Mathf.Max(0f, _chainAge);
            float pop = (0.55f + 0.5f * heat + (_chainAge < 0 ? 0.6f : 0f)) * Mathf.Exp(-a * 11f) * Mathf.Cos(a * 24f);
            float s = 1f + pop + heat * 0.25f;
            _chain.style.scale = new Scale(new Vector3(s, s, 1));
            _chain.style.rotate = new Rotate(new Angle(Mathf.Sin(Time.unscaledTime * 31f) * 4f * heat * Mathf.Exp(-a * 3f)));
            _chain.style.opacity = Mathf.Clamp01(_chainHold / 0.35f);
        }
        float _bagPulse;
        /// <summary>A stone landed in the bucket: the bucket ring and count pump once.</summary>
        public void PulseBag(float k = 1f) => _bagPulse = Mathf.Max(_bagPulse, 0.22f * Mathf.Clamp(k, 0.3f, 1.5f));

        /// <summary>Gold coins fly in an arc from a screen point (0..1, y up) into the cash counter; each one that
        /// lands pulses the counter and calls `arrive(index)` (the view plays a rising clink).</summary>
        public void CoinsToCounter(Vector2 fromScreen01, int n, System.Action<int> arrive)
        {
            var size = Root.layout.size;
            if (size.x <= 0) return;
            var mb = _money.worldBound;
            var rb = Root.worldBound;
            var b = new Vector2(mb.xMin - rb.xMin - 4, mb.center.y - rb.yMin - 9);
            var a = new Vector2(fromScreen01.x * size.x, (1 - fromScreen01.y) * size.y);
            for (int i = 0; i < n; i++)
            {
                var e = new VisualElement();
                e.AddToClassList("fly-coin");
                e.pickingMode = PickingMode.Ignore;
                e.style.position = Position.Absolute;
                e.style.width = 18; e.style.height = 18;
                e.style.borderTopLeftRadius = 9; e.style.borderTopRightRadius = 9;
                e.style.borderBottomLeftRadius = 9; e.style.borderBottomRightRadius = 9;
                e.style.backgroundColor = new Color(1f, 0.8f, 0.22f);
                var rim = new Color(0.78f, 0.52f, 0.08f);
                e.style.borderTopColor = rim; e.style.borderBottomColor = rim; e.style.borderLeftColor = rim; e.style.borderRightColor = rim;
                e.style.borderTopWidth = 2; e.style.borderBottomWidth = 2; e.style.borderLeftWidth = 2; e.style.borderRightWidth = 2;
                e.style.opacity = 0;
                // inner ring + glint: reads as a minted coin, not a dot
                var inner = new VisualElement { pickingMode = PickingMode.Ignore };
                inner.style.position = Position.Absolute;
                inner.style.left = 2; inner.style.top = 2; inner.style.width = 10; inner.style.height = 10;
                inner.style.borderTopLeftRadius = 5; inner.style.borderTopRightRadius = 5;
                inner.style.borderBottomLeftRadius = 5; inner.style.borderBottomRightRadius = 5;
                var ring = new Color(0.9f, 0.62f, 0.12f);
                inner.style.borderTopColor = ring; inner.style.borderBottomColor = ring; inner.style.borderLeftColor = ring; inner.style.borderRightColor = ring;
                inner.style.borderTopWidth = 1; inner.style.borderBottomWidth = 1; inner.style.borderLeftWidth = 1; inner.style.borderRightWidth = 1;
                e.Add(inner);
                var glint = new VisualElement { pickingMode = PickingMode.Ignore };
                glint.style.position = Position.Absolute;
                glint.style.left = 3; glint.style.top = 2; glint.style.width = 5; glint.style.height = 3;
                glint.style.borderTopLeftRadius = 2; glint.style.borderTopRightRadius = 2;
                glint.style.borderBottomLeftRadius = 2; glint.style.borderBottomRightRadius = 2;
                glint.style.backgroundColor = new Color(1f, 0.97f, 0.8f, 0.9f);
                e.Add(glint);
                Root.Add(e);
                var start = a + Random.insideUnitCircle * 26f;
                // arc: up and out first, then a fast swoop into the counter
                var ctrl = new Vector2(Mathf.Lerp(start.x, b.x, 0.25f) + Random.Range(-140f, 140f), Mathf.Min(start.y, b.y) - Random.Range(60f, 200f));
                _flyCoins.Add(new FlyCoin { E = e, A = start, C = ctrl, B = b, Delay = i * 0.045f, Dur = Random.Range(0.55f, 0.75f), Index = i, Arrive = arrive });
            }
        }

        void TickCoins(float dt)
        {
            for (int i = _flyCoins.Count - 1; i >= 0; i--)
            {
                var c = _flyCoins[i];
                if (c.Delay > 0) { c.Delay -= dt; continue; }
                c.T += dt / c.Dur;
                float t = Mathf.Clamp01(c.T);
                float e = t * t * (2.2f - 1.2f * t);                 // slow start, fast arrival
                var p = (1 - e) * (1 - e) * c.A + 2 * (1 - e) * e * c.C + e * e * c.B;
                float sc = t < 0.15f ? Mathf.Lerp(0.3f, 1.25f, t / 0.15f) : Mathf.Lerp(1.25f, 0.7f, (t - 0.15f) / 0.85f);
                c.E.style.left = p.x - 9;
                c.E.style.top = p.y - 9;
                c.E.style.opacity = Mathf.Clamp01(t * 8f);
                c.E.style.scale = new Scale(new Vector3(sc * (0.55f + 0.45f * Mathf.Abs(Mathf.Cos(c.T * 14f))), sc, 1));   // spinning coin
                if (c.T >= 1f)
                {
                    c.E.RemoveFromHierarchy();
                    _flyCoins.RemoveAt(i);
                    _pulseTimer = Mathf.Max(_pulseTimer, 0.3f);
                    c.Arrive?.Invoke(c.Index);
                }
            }
        }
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
        Image _promptGlyph;

        /// <summary>Action line above the bottom panels; key = the key cap shown in front (E by default), in keyboard
        /// terms – on a gamepad or for mouse buttons it turns into a glyph (InputGlyphs).</summary>
        public void SetPrompt(string text, string value, string key = "E")
        {
            if (_promptKey != null)
            {
                key ??= "E";
                var g = InputGlyphs.Glyph(key);
                if (_promptGlyph != null)
                {
                    if (_promptGlyph.image != g) _promptGlyph.image = g;
                    _promptGlyph.style.display = g != null ? DisplayStyle.Flex : DisplayStyle.None;
                }
                _promptKey.style.display = g != null ? DisplayStyle.None : DisplayStyle.Flex;
                _promptKey.text = InputGlyphs.Letter(key);
            }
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

        VisualElement _golden;
        bool _goldenOn;
        VisualElement _blast;
        readonly VisualElement[] _blastFill = new VisualElement[3];
        Label _blastInfo;
        VisualElement _blastKey;
        int _blastLast = -1;

        /// <summary>Blasting charges left (sticks), the one coming back fills up; hidden until unlocked.</summary>
        public void SetCharges(bool unlocked, int charges, float regen)
        {
            var show = unlocked ? DisplayStyle.Flex : DisplayStyle.None;
            _blast.style.display = show;
            _blastKey.style.display = show;
            if (!unlocked) return;
            for (int i = 0; i < 3; i++)
            {
                float f = i < charges ? 1f : i == charges ? regen : 0f;
                _blastFill[i].style.height = Length.Percent(f * 100f);
                _blastFill[i].EnableInClassList("ready", i < charges);
            }
            if (charges != _blastLast)
            {
                _blastLast = charges;
                _blastInfo.text = charges > 0 ? T($"G setzen · {charges} bereit", $"G to plant · {charges} ready") : T("lädt nach …", "recharging …");
            }
        }

        /// <summary>Badge while the golden hour (DayCycle) raises every price.</summary>
        public void SetGolden(bool on)
        {
            if (on == _goldenOn) return;
            _goldenOn = on;
            _golden.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void SetNextMilestone(string text) => _mNext.text = text ?? "";

        VisualElement _sector, _sectorFill, _doneFill;
        Label _sectorName, _sectorPct, _sectorsDone;

        /// <summary>The mountain field the player works on (name null = not on a field).</summary>
        public void SetSector(string name, double progress, bool clear, int done, int total)
        {
            _sector.style.display = name == null && done == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            _sectorName.text = name == null ? T("KEIN FELD", "NO FIELD") : T("FELD ", "FIELD ") + name;
            _sectorPct.text = name == null ? "" : clear ? T("geräumt ✓", "cleared ✓") : Texts.Percent(progress, 0);
            _sectorFill.style.width = Length.Percent(name == null ? 0 : (float)progress * 100f);
            _sector.EnableInClassList("clear", clear);
            _sectorsDone.text = T($"FELDER {done} / {total}", $"FIELDS {done} / {total}");
            _doneFill.style.width = Length.Percent(total > 0 ? Mathf.Max(done > 0 ? 1.5f : 0f, done * 100f / total) : 0f);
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
            TickCoins(dt);
            TickChain(dt);
            TickConfetti(dt);
            _bagPulse = Mathf.Max(0, _bagPulse - dt);
            float bp = 1f + _bagPulse * 0.9f;
            _bagRing.style.scale = new Scale(new Vector3(bp, bp, 1));
            _bagCount.style.scale = new Scale(new Vector3(1f + _bagPulse * 0.7f, 1f + _bagPulse * 0.7f, 1));
            // cash counter swells while money comes in
            float mk = Mathf.Clamp01(_pulseTimer / 0.5f);
            float ms = 1f + 0.22f * mk * mk;
            _money.style.scale = new Scale(new Vector3(ms, ms, 1));

            var size = Root.layout.size;
            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                var (l, age, pos, rise) = _popups[i];
                age += dt;
                float u = age / 1.1f;
                l.style.left = pos.x * size.x - 30;
                l.style.top = (1 - pos.y) * size.y - 20 - rise * Mathf.Sqrt(u);
                l.style.opacity = 1 - Mathf.Clamp01((u - 0.6f) / 0.4f);
                // elastic pop: starts small, overshoots, settles (every merged "+N" pops again)
                float s = 1f - 0.7f * Mathf.Exp(-age * 10f) * Mathf.Cos(age * 21f);
                l.style.scale = new Scale(new Vector3(s, s, 1));
                l.style.rotate = new Rotate(new Angle((Mathf.Repeat(pos.x * 997f, 1f) - 0.5f) * 10f * Mathf.Exp(-age * 4f)));
                if (u >= 1) { l.RemoveFromHierarchy(); _popups.RemoveAt(i); }
                else _popups[i] = (l, age, pos, rise);
            }
        }
    }
}
