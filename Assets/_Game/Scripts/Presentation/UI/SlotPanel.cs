using System;
using System.Collections.Generic;
using KW.Core;
using KW.Core.Economy;
using KW.Presentation.Audio;
using UnityEngine;
using UnityEngine.UIElements;

namespace KW.Presentation.UI
{
    /// <summary>
    /// "Automat" page of the site office: the slot machine "Steinreich" (plan 18 Pausenraum; user 02.12.: "a slot
    /// machine on pure chance, like in Schedule I" - "make it 1000× cooler, with animations when you win and great
    /// sound effects"). The core decides the spin at once (<see cref="GameSession.Spin"/>); this page only stages it:
    /// - real reel strips that wind up, run blurred and stop one after the other with an overshoot bounce,
    /// - a chase of marquee bulbs (slow when idle, racing while spinning, blinking on a win, rainbow on the jackpot),
    /// - tension: two matching symbols make the last reel run longer, its frame pulses and a riser plays,
    /// - wins count up with ticks, coins fountain out of the window, the cabinet shakes, the screen flashes,
    ///   big wins and the jackpot get a banner (rainbow for the jackpot), a fanfare and the alarm bell.
    /// Sounds: <see cref="SlotSounds"/> through <see cref="SoundKit"/> (set <see cref="Snd"/>).
    /// </summary>
    public sealed class SlotPanel
    {
        public readonly VisualElement Root;
        /// <summary>Plays the machine's sounds (null = silent).</summary>
        public SoundKit Snd;
        /// <summary>Whether the page is on screen (the reel rattle only plays then). Null = always.</summary>
        public Func<bool> InView;

        readonly GameSession _s;
        readonly SlotMachine _m;
        readonly Texture2D[] _icons;
        readonly VisualElement _cab, _window, _overlay, _flash, _leverKnob;
        readonly Label _bet, _result, _spinLabel, _winCount, _banner;
        readonly VisualElement _spinBtn;
        readonly Label _statSpins, _statStake, _statWon, _statNet, _statBest, _statJackpots;
        readonly List<VisualElement> _bulbs = new List<VisualElement>();
        int _betIndex;

        // ---- reels
        const int Cells = 5;
        const float CellH = 96f, ReelH = 186f;   // middle row whole, half a symbol above and below (USS .slot-cell)
        sealed class Reel
        {
            public VisualElement Frame;
            public readonly VisualElement[] Cell = new VisualElement[Cells];
            public readonly Image[] Img = new Image[Cells];
            public readonly Label[] Name = new Label[Cells];
            public int[] Strip;
            public double Pos;             // position on the strip in symbols
            public float Vel;              // symbols per second
            public bool Running, Stopping, Done;
            public double StopFrom, StopTo;
            public float StopT, StopAt, StartAt;
            public int Result;
        }
        readonly Reel[] _reels = new Reel[3];

        // ---- spin and show
        float _t = -1f;                    // time since the lever was pulled (-1 = idle)
        SlotSpin _cur;
        bool _tense;
        float _show = -1f, _showLen;       // win show (count-up, coins, banner)
        int _level;                        // 0 lose, 1 small, 2 big, 3 mega, 4 jackpot
        float _tickAcc, _coinAcc, _coinSoundAcc, _shake, _flashA, _bannerAge = -1f, _leverT = -1f;
        readonly System.Random _rng = new System.Random();

        sealed class Coin { public VisualElement E; public Vector2 P, V; public float Rot, Spin, Life; }
        readonly List<Coin> _coins = new List<Coin>();
        readonly Stack<VisualElement> _coinPool = new Stack<VisualElement>();

        /// <summary>A spin started (money already moved: save now, no reloading a lost bet).</summary>
        public event Action<SlotSpin> Started;
        /// <summary>Reel i came to rest.</summary>
        public event Action<int> ReelStopped;
        /// <summary>All reels stopped (the win show starts).</summary>
        public event Action<SlotSpin> Finished;
        /// <summary>A spin was refused (not enough money).</summary>
        public event Action Refused;

        public bool Spinning => _t >= 0f;
        bool Showing => _show >= 0f;
        /// <summary>A spin or its win show is running: keep ticking even when the office is closed or another tab shows.</summary>
        public bool Busy => Spinning || Showing;
        int _lastTickFrame = -1;
        /// <summary>The win of the running spin/show: the till shows the money without it until it is counted up.</summary>
        public double PendingWin => Spinning ? _cur.Win : Showing ? _cur.Win * (1 - CountFrac()) : 0;

        public SlotPanel(GameSession session)
        {
            _s = session;
            _m = session.Automat;
            Root = new VisualElement();
            Root.AddToClassList("buero");
            if (_m == null)
            {
                Root.Add(new Label(Texts.L("Kein Automat aufgestellt.", "No slot machine set up.")));
                return;
            }
            _icons = new Texture2D[_m.SymbolCount];
            for (int i = 0; i < _icons.Length; i++) _icons[i] = Resources.Load<Texture2D>("Slots/" + _m.Symbol(i).id);

            // ---------------- left: the cabinet
            var left = new VisualElement();
            left.AddToClassList("buero-left");
            Root.Add(left);
            _cab = Card(left, "slot-cab");
            var bulbs = new VisualElement();
            bulbs.AddToClassList("slot-bulbs");
            for (int i = 0; i < 16; i++)
            {
                var b = new VisualElement();
                b.AddToClassList("slot-bulb");
                bulbs.Add(b);
                _bulbs.Add(b);
            }
            _cab.Add(bulbs);
            var title = new Label(Texts.L(_m.Config.nameDe, _m.Config.nameEn).ToUpperInvariant());
            title.AddToClassList("slot-title");
            _cab.Add(title);

            var winRow = new VisualElement();
            winRow.AddToClassList("slot-window-row");
            _window = new VisualElement();
            _window.AddToClassList("slot-window");
            for (int r = 0; r < 3; r++) _window.Add(BuildReel(r));
            var payline = new VisualElement();
            payline.AddToClassList("slot-payline");
            payline.pickingMode = PickingMode.Ignore;
            _window.Add(payline);
            winRow.Add(_window);
            // the lever: click it (or press Space) to spin
            var lever = new VisualElement();
            lever.AddToClassList("slot-lever");
            var rod = new VisualElement();
            rod.AddToClassList("slot-lever-rod");
            _leverKnob = new VisualElement();
            _leverKnob.AddToClassList("slot-lever-knob");
            lever.Add(rod);
            lever.Add(_leverKnob);
            lever.RegisterCallback<ClickEvent>(_ => TrySpin());
            winRow.Add(lever);
            _cab.Add(winRow);

            _winCount = new Label("");
            _winCount.AddToClassList("slot-wincount");
            _cab.Add(_winCount);
            _result = new Label(Texts.L("Viel Glück!", "Good luck!"));
            _result.AddToClassList("slot-result");
            _cab.Add(_result);

            var betRow = new VisualElement();
            betRow.AddToClassList("slot-bet-row");
            betRow.Add(SmallButton("−", () => StepBet(-1)));
            var betBox = new VisualElement();
            betBox.AddToClassList("slot-bet-box");
            var betCap = new Label(Texts.L("EINSATZ", "BET"));
            betCap.AddToClassList("b-caption");
            betCap.style.marginBottom = 0;
            _bet = new Label();
            _bet.AddToClassList("slot-bet");
            betBox.Add(betCap);
            betBox.Add(_bet);
            betRow.Add(betBox);
            betRow.Add(SmallButton("+", () => StepBet(1)));
            _cab.Add(betRow);

            _spinBtn = new VisualElement();
            _spinBtn.AddToClassList("sell-btn");
            _spinLabel = new Label(Texts.L("HEBEL ZIEHEN", "PULL THE LEVER"));
            _spinLabel.AddToClassList("sell-btn-label");
            _spinBtn.Add(_spinLabel);
            _spinBtn.RegisterCallback<ClickEvent>(_ => TrySpin());
            _cab.Add(_spinBtn);
            var keys = new Label(Texts.L("Leertaste drehen · ← → Einsatz", "Space to spin · ← → bet"));
            keys.AddToClassList("sell-hint");
            _cab.Add(keys);

            // ---------------- right: paytable, odds, statistics
            var right = new VisualElement();
            right.AddToClassList("buero-right");
            Root.Add(right);
            var pay = Card(right, "slot-pay");
            pay.Add(Caption(Texts.L("GEWINNPLAN (× EINSATZ)", "PAYTABLE (× BET)"), "accent"));
            for (int i = _m.SymbolCount - 1; i >= 0; i--)
            {
                var d = _m.Symbol(i);
                string two = d.pay2 > 0 ? Texts.L($"   ·   2 vorne ×{d.pay2:0}", $"   ·   first 2 ×{d.pay2:0}") : "";
                pay.Add(PayRow(i, 3, $"×{d.pay3:0}{two}"));
            }
            if (_m.WildIndex >= 0)
            {
                pay.Add(PayRow(_m.WildIndex, 2, Texts.L($"zwei irgendwo ×{_m.Config.twoWild:0}", $"any two ×{_m.Config.twoWild:0}")));
                pay.Add(PayRow(_m.WildIndex, 1, Texts.L($"einer irgendwo ×{_m.Config.oneWild:0} (Einsatz zurück)", $"any one ×{_m.Config.oneWild:0} (bet back)")));
            }
            var odds = new Label(Texts.L(
                $"Typenschild: Auszahlung {_m.ReturnToPlayer() * 100:0.0} % · jede {1 / _m.HitRate():0.0}. Drehung gewinnt · Jackpot 1 zu {1 / _m.JackpotChance():#,0}. Auf Dauer gewinnt der Automat.",
                $"Rating plate: pays back {_m.ReturnToPlayer() * 100:0.0}% · one in {1 / _m.HitRate():0.0} spins wins · jackpot 1 in {1 / _m.JackpotChance():#,0}. In the long run the machine wins."));
            odds.AddToClassList("sell-warn");
            pay.Add(odds);

            var st = Card(right, "slot-stats");
            st.Add(Caption(Texts.L("DEINE BILANZ AM AUTOMATEN", "YOUR RECORD AT THE MACHINE"), null));
            _statSpins = Stat(st, Texts.L("Drehungen", "Spins"));
            _statStake = Stat(st, Texts.L("Eingesetzt", "Staked"));
            _statWon = Stat(st, Texts.L("Ausgezahlt", "Paid out"));
            _statNet = Stat(st, Texts.L("Bilanz", "Net"));
            _statBest = Stat(st, Texts.L("Größter Gewinn", "Biggest win"));
            _statJackpots = Stat(st, Texts.L("Jackpots", "Jackpots"));

            // ---------------- overlay: coins, flash, banner (on top of everything, never catches clicks)
            _overlay = new VisualElement();
            _overlay.AddToClassList("slot-overlay");
            _overlay.pickingMode = PickingMode.Ignore;
            _flash = new VisualElement();
            _flash.AddToClassList("slot-flash");
            _flash.pickingMode = PickingMode.Ignore;
            _overlay.Add(_flash);
            _banner = new Label();
            _banner.AddToClassList("slot-banner");
            _banner.pickingMode = PickingMode.Ignore;
            _overlay.Add(_banner);
            Root.Add(_overlay);
            Refresh();
        }

        VisualElement BuildReel(int r)
        {
            var reel = new Reel { Frame = new VisualElement() };
            reel.Frame.AddToClassList("slot-reel");
            for (int k = 0; k < Cells; k++)
            {
                var c = new VisualElement();
                c.AddToClassList("slot-cell");
                c.pickingMode = PickingMode.Ignore;
                reel.Img[k] = new Image { scaleMode = ScaleMode.ScaleToFit };
                reel.Img[k].AddToClassList("slot-reel-img");
                reel.Name[k] = new Label();
                reel.Name[k].AddToClassList("slot-reel-name");
                c.Add(reel.Img[k]);
                c.Add(reel.Name[k]);
                reel.Frame.Add(c);
                reel.Cell[k] = c;
            }
            // a strip like a real reel: every symbol as often as its weight says, shuffled (fixed per reel)
            var strip = new List<int>();
            for (int i = 0; i < _m.SymbolCount; i++)
                for (int w = 0; w < _m.Symbol(i).weight; w++) strip.Add(i);
            var rng = new System.Random(17 + r * 31);
            for (int i = strip.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (strip[i], strip[j]) = (strip[j], strip[i]); }
            reel.Strip = strip.ToArray();
            reel.Pos = rng.Next(strip.Count);
            _reels[r] = reel;
            Layout(reel);
            return reel.Frame;
        }

        // ------------------------------------------------------------------ actions
        public void StepBet(int dir)
        {
            if (_m == null || Spinning) return;
            int was = _betIndex;
            int next = Mathf.Clamp(_betIndex + dir, 0, _m.Config.bets.Length - 1);
            if (dir > 0 && _m.Config.bets[next] > _s.State.money) next = was;   // the till cannot pay more
            _betIndex = next;
            if (_betIndex != was) Snd?.PlayUi(Snd.JuicePick[Mathf.Clamp(_betIndex, 0, Snd.JuicePick.Length - 1)], 0.35f);
            else if (dir > 0) Snd?.PlayUi(Snd.Denied, 0.3f);
            Refresh();
        }

        public void TrySpin()
        {
            if (_m == null || Spinning) return;
            if (Showing) EndShow();
            double bet = _m.Config.bets[_betIndex];
            if (!_s.CanSpin(bet))
            {
                Refused?.Invoke();
                Snd?.PlayUi(Snd.Denied, 0.4f);
                _result.text = Texts.L("Nicht genug Geld in der Kasse.", "Not enough money in the till.");
                _shake = Mathf.Max(_shake, 0.25f);
                return;
            }
            _cur = _s.Do(GameCommand.Spin(bet)).Spin;
            if (!_cur.Played) { Refused?.Invoke(); return; }
            _t = 0f;
            _leverT = 0f;
            _tense = false;
            int[] res = { _cur.A, _cur.B, _cur.C };
            for (int i = 0; i < 3; i++)
            {
                var r = _reels[i];
                r.Result = res[i];
                r.Running = true; r.Stopping = false; r.Done = false;
                r.Vel = 0f;
                r.StartAt = 0.12f + i * 0.07f;
                r.StopAt = 0.95f + i * 0.65f;   // each reel lands before the next one starts braking
                r.Frame.RemoveFromClassList("win");
                r.Frame.RemoveFromClassList("tense");
            }
            _result.text = "";
            _winCount.text = "";
            _result.RemoveFromClassList("win");
            _result.RemoveFromClassList("jackpot");
            Snd?.PlayUi(Snd.SlotLever, 0.65f);
            Snd?.PlayUi(Snd.Coin[0], 0.35f, 0.8f);
            Started?.Invoke(_cur);
        }

        // ------------------------------------------------------------------ per frame
        /// <summary>Per frame while the page is shown (and while a spin or show runs).</summary>
        public void Tick(float dt)
        {
            if (_m == null) return;
            // ticked from the shop and (while busy) from the game loop: once per frame only
            if (_lastTickFrame == Time.frameCount) return;
            _lastTickFrame = Time.frameCount;
            dt = Mathf.Min(dt, 0.05f);
            if (Spinning) TickSpin(dt);
            if (Showing) TickShow(dt);
            TickBulbs();
            TickFx(dt);
            Refresh();
        }

        void TickSpin(float dt)
        {
            _t += dt;
            int running = 0;
            for (int i = 0; i < 3; i++)
            {
                var r = _reels[i];
                if (r.Done) continue;
                running++;
                if (_t < r.StartAt)
                {
                    // wind-up: the reel jerks back a little before it runs
                    r.Pos -= dt * 2.2;
                }
                else if (!r.Stopping)
                {
                    float top = i == 2 && _tense ? 11f : 19f;
                    r.Vel = Mathf.MoveTowards(r.Vel, top, dt * 70f);
                    r.Pos += r.Vel * dt;
                    if (_t >= r.StopAt) BeginStop(r);
                }
                else
                {
                    r.StopT += dt / 0.55f;
                    float e = EaseOutBack(Mathf.Clamp01(r.StopT));
                    r.Pos = r.StopFrom + (r.StopTo - r.StopFrom) * e;
                    if (r.StopT >= 1f)
                    {
                        r.Pos = r.StopTo;
                        r.Done = true;
                        r.Vel = 0;
                        ReelLanded(i);
                    }
                }
                Layout(r);
            }
            Snd?.SlotSpin(running > 0 && _t > 0.1f && (InView == null || InView()), running);
            if (running == 0)
            {
                _t = -1f;
                Snd?.SlotSpin(false);
                StartShow();
                Finished?.Invoke(_cur);
            }
        }

        void BeginStop(Reel r)
        {
            int n = r.Strip.Length;
            // the nearest strip position at least three symbols ahead that shows the result
            double from = r.Pos;
            int baseIdx = (int)Math.Ceiling(from) + 3;
            int target = baseIdx;
            for (int k = 0; k < n; k++)
                if (r.Strip[Mod(baseIdx + k, n)] == r.Result) { target = baseIdx + k; break; }
            r.Stopping = true;
            r.StopT = 0;
            r.StopFrom = from;
            r.StopTo = target;
        }

        void ReelLanded(int i)
        {
            ReelStopped?.Invoke(i);
            Snd?.PlayUi(Snd.SlotStop[i], 0.75f);
            _shake = Mathf.Max(_shake, 0.12f);
            _reels[i].Frame.AddToClassList("landed");
            _reels[i].Frame.schedule.Execute(() => _reels[i].Frame.RemoveFromClassList("landed")).StartingIn(120);
            // tension: after the second reel, two of a kind that would pay well (or two diamonds) - hold your breath
            if (i == 1 && !_reels[2].Done && !_reels[2].Stopping)
            {
                int a = _cur.A, b = _cur.B, w = _m.WildIndex;
                bool tense = (a == b && _m.Symbol(a).pay3 >= 25) || (a == w && b == w);
                if (tense)
                {
                    _tense = true;
                    _reels[2].StopAt = _t + 1.6f;
                    _reels[2].Frame.AddToClassList("tense");
                    Snd?.PlayUi(Snd.SlotRiser, 0.55f);
                }
            }
            if (i == 2) _reels[2].Frame.RemoveFromClassList("tense");
        }

        // ------------------------------------------------------------------ the show after the reels stopped
        void StartShow()
        {
            double m = _cur.Multiplier;
            _level = _cur.Win <= 0 ? 0 : _cur.Jackpot ? 4 : m >= 50 ? 3 : m >= 10 ? 2 : 1;
            if (_level == 0)
            {
                _result.text = Texts.L("Nichts. Noch mal?", "Nothing. Again?");
                Snd?.PlayUi(Snd.SlotLose, 0.3f);
                return;
            }
            _show = 0f;
            _showLen = _level == 1 ? 0.9f : _level == 2 ? 2.2f : _level == 3 ? 3.2f : 5.5f;
            _tickAcc = 0;
            MarkWinners();
            _result.AddToClassList(_cur.Jackpot ? "jackpot" : "win");
            _result.text = Texts.L($"×{m:0.#}", $"×{m:0.#}");
            Snd?.PlayUi(Snd.SlotWin[Mathf.Clamp(_level - 1, 0, 2)], 0.7f);
            if (_level >= 2) { Snd?.PlayUi(Snd.SlotFanfare, _level >= 3 ? 0.65f : 0.45f, 1f, 0.25f); _flashA = _level >= 3 ? 0.75f : 0.45f; }
            if (_level == 4) { Snd?.PlayUi(Snd.SlotJackpot, 0.8f); Snd?.PlayUi(Snd.JuiceChain, 0.6f, 1f, 0.6f); }
            if (_level >= 2)
            {
                _banner.text = _level == 4 ? "JACKPOT!" : _level == 3 ? Texts.L("MEGA-GEWINN!", "MEGA WIN!") : Texts.L("GROSSER GEWINN!", "BIG WIN!");
                _bannerAge = 0f;
            }
            _shake = Mathf.Max(_shake, _level >= 3 ? 0.6f : _level == 2 ? 0.35f : 0.15f);
            Burst(_level == 1 ? 8 : _level == 2 ? 24 : _level == 3 ? 40 : 60);
        }

        void TickShow(float dt)
        {
            _show += dt;
            float f = CountFrac();
            _winCount.text = "+" + Texts.Money(_cur.Win * f);
            float pop = 1f + 0.12f * Mathf.Sin(_show * 18f) * (1 - f) + (_level >= 3 ? 0.08f * Mathf.Sin(_show * 9f) : 0f);
            _winCount.style.scale = new Scale(new Vector3(pop, pop, 1));
            // counting ticks climb in pitch
            if (f < 1f)
            {
                _tickAcc += dt;
                if (_tickAcc >= 0.055f) { _tickAcc = 0; Snd?.PlayUi(Snd.SlotTick, 0.3f, 1f + f * 1.1f); }
            }
            // keep the coins coming for big wins
            if (_level >= 2 && _show < _showLen * 0.85f)
            {
                _coinAcc += dt * (_level == 4 ? 26f : _level == 3 ? 14f : 7f);
                while (_coinAcc >= 1f) { _coinAcc -= 1f; Burst(1); }
            }
            // winning reels breathe
            float s = 1f + 0.05f * Mathf.Sin(_show * 12f);
            for (int i = 0; i < 3; i++)
                if (_reels[i].Frame.ClassListContains("win")) _reels[i].Frame.style.scale = new Scale(new Vector3(s, s, 1));
            if (_show >= _showLen + 0.6f) EndShow();
        }

        void EndShow()
        {
            _show = -1f;
            _winCount.text = _cur.Win > 0 ? "+" + Texts.Money(_cur.Win) : "";
            _winCount.style.scale = new Scale(Vector3.one);
            for (int i = 0; i < 3; i++) _reels[i].Frame.style.scale = new Scale(Vector3.one);
            _bannerAge = -1f;
            _banner.style.display = DisplayStyle.None;
        }

        float CountFrac() => _show < 0 ? 1f : Mathf.Clamp01(_show / Mathf.Max(0.1f, _showLen * 0.8f));

        void MarkWinners()
        {
            bool three = _cur.A == _cur.B && _cur.B == _cur.C;
            int w = _m.WildIndex;
            int[] res = { _cur.A, _cur.B, _cur.C };
            bool firstTwo = !three && _cur.A == _cur.B && Math.Abs(_cur.Multiplier - _m.Symbol(_cur.A).pay2) < 1e-9;
            for (int i = 0; i < 3; i++)
                if (three || (res[i] == w && !firstTwo) || (firstTwo && i < 2)) _reels[i].Frame.AddToClassList("win");
        }

        // ------------------------------------------------------------------ bulbs, coins, flash, shake, banner
        void TickBulbs()
        {
            float t = Time.unscaledTime;
            int n = _bulbs.Count;
            for (int i = 0; i < n; i++)
            {
                Color c;
                bool on;
                if (Showing && _level == 4)
                {
                    on = true;
                    c = Color.HSVToRGB(Mathf.Repeat(t * 0.8f + i / (float)n, 1f), 0.75f, 1f);
                }
                else if (Showing)
                {
                    on = ((int)(t * 8f) + i) % 2 == 0;
                    c = new Color(1f, 0.85f, 0.35f);
                }
                else if (Spinning)
                {
                    int head = (int)(t * 18f) % n;
                    on = Mod(i - head, n) < 3;
                    c = new Color(1f, 0.9f, 0.6f);
                }
                else
                {
                    int head = (int)(t * 4f) % n;
                    on = Mod(i - head, n) < 2 || i % 4 == 0;
                    c = new Color(1f, 0.92f, 0.7f);
                }
                _bulbs[i].style.backgroundColor = on ? c : new Color(0.35f, 0.28f, 0.18f);
                _bulbs[i].EnableInClassList("on", on);
            }
        }

        void Burst(int n)
        {
            var wb = _window.worldBound;
            var rb = Root.worldBound;
            if (wb.width <= 0) return;
            var from = new Vector2(wb.center.x - rb.xMin, wb.yMax - rb.yMin - 20);
            for (int i = 0; i < n; i++)
            {
                if (_coins.Count >= 140) break;
                var e = _coinPool.Count > 0 ? _coinPool.Pop() : MakeCoin();
                e.style.display = DisplayStyle.Flex;
                float ang = Mathf.Lerp(-1.1f, 1.1f, (float)_rng.NextDouble());
                float sp = 420f + 520f * (float)_rng.NextDouble() * (_level >= 3 ? 1.3f : 1f);
                _coins.Add(new Coin
                {
                    E = e,
                    P = from + new Vector2(((float)_rng.NextDouble() - 0.5f) * wb.width * 0.6f, 0),
                    V = new Vector2(Mathf.Sin(ang) * sp * 0.6f, -Mathf.Cos(ang) * sp),
                    Rot = (float)_rng.NextDouble() * 360f,
                    Spin = ((float)_rng.NextDouble() - 0.5f) * 900f,
                    Life = 0f,
                });
            }
        }

        VisualElement MakeCoin()
        {
            var c = new Icon(Icon.Kind.Coin, 26);
            c.AddToClassList("slot-coin");
            c.pickingMode = PickingMode.Ignore;
            _overlay.Add(c);
            return c;
        }

        void TickFx(float dt)
        {
            // coins: thrown up, fall with gravity, spin, fade at the end
            float floor = Root.worldBound.height + 60f;
            for (int i = _coins.Count - 1; i >= 0; i--)
            {
                var c = _coins[i];
                c.Life += dt;
                c.V.y += 1500f * dt;
                c.P += c.V * dt;
                c.Rot += c.Spin * dt;
                c.E.style.left = c.P.x - 13;
                c.E.style.top = c.P.y - 13;
                c.E.style.rotate = new Rotate(new Angle(c.Rot));
                float squash = Mathf.Abs(Mathf.Cos(c.Rot * Mathf.Deg2Rad * 2f)) * 0.7f + 0.3f;   // the coin flips
                c.E.style.scale = new Scale(new Vector3(squash, 1, 1));
                c.E.style.opacity = Mathf.Clamp01(2.2f - c.Life);
                if (c.P.y > floor || c.Life > 2.2f)
                {
                    c.E.style.display = DisplayStyle.None;
                    _coinPool.Push(c.E);
                    _coins.RemoveAt(i);
                }
            }
            if (_coins.Count > 0)
            {
                _coinSoundAcc += dt;
                if (_coinSoundAcc > 0.06f) { _coinSoundAcc = 0; Snd?.PlayUi(Snd.SlotCoin[_rng.Next(Snd.SlotCoin.Length)], 0.22f, 0.95f + (float)_rng.NextDouble() * 0.15f); }
            }
            // cabinet shake
            _shake = Mathf.Max(0, _shake - dt * 1.6f);
            float k = _shake * _shake * 10f;
            _cab.style.translate = new Translate(((float)_rng.NextDouble() - 0.5f) * k, ((float)_rng.NextDouble() - 0.5f) * k);
            // flash
            _flashA = Mathf.Max(0, _flashA - dt * 2.2f);
            _flash.style.opacity = _flashA;
            _flash.style.display = _flashA > 0.01f ? DisplayStyle.Flex : DisplayStyle.None;
            // banner: elastic zoom in, then pulse; rainbow for the jackpot
            if (_bannerAge >= 0f)
            {
                _bannerAge += dt;
                _banner.style.display = DisplayStyle.Flex;
                float a = _bannerAge;
                float s = a < 0.5f ? EaseOutBack(a / 0.5f) * 1.0f : 1f + 0.06f * Mathf.Sin(a * 7f);
                _banner.style.scale = new Scale(new Vector3(s, s, 1));
                _banner.style.rotate = new Rotate(new Angle(-6f + 3f * Mathf.Sin(a * 3f)));
                _banner.style.color = _level == 4 ? Color.HSVToRGB(Mathf.Repeat(a * 0.9f, 1f), 0.8f, 1f) : new Color(1f, 0.84f, 0.3f);
            }
            // lever on the cabinet: down fast, back slowly
            if (_leverT >= 0f)
            {
                _leverT += dt;
                float d = _leverT < 0.15f ? _leverT / 0.15f : Mathf.Clamp01(1f - (_leverT - 0.15f) / 0.4f);
                _leverKnob.style.translate = new Translate(0, 120f * Mathf.SmoothStep(0, 1, d));
                if (_leverT > 0.6f) { _leverT = -1f; _leverKnob.style.translate = new Translate(0, 0); }
            }
        }

        // ------------------------------------------------------------------ reels drawing
        void Layout(Reel r)
        {
            int n = r.Strip.Length;
            double p = r.Pos;
            int baseIdx = (int)Math.Floor(p);
            float frac = (float)(p - baseIdx);
            bool blur = r.Running && !r.Done && r.Vel > 9f && !r.Stopping;
            for (int k = 0; k < Cells; k++)
            {
                // cell k shows the symbol k-2 places from the current one; the strip runs downwards. Two cells above
                // the payline: with a symbol shorter than half the reel the top never shows a gap while it rolls
                int idx = Mod(baseIdx - (k - 2), n);
                float y = (ReelH - CellH) * 0.5f + (k - 2 + frac) * CellH;
                var c = r.Cell[k];
                c.style.top = y;
                int sym = r.Strip[idx];
                if (r.Img[k].image != _icons[sym]) r.Img[k].image = _icons[sym];
                r.Img[k].style.display = _icons[sym] != null ? DisplayStyle.Flex : DisplayStyle.None;
                r.Name[k].text = Texts.L(_m.Symbol(sym).nameDe, _m.Symbol(sym).nameEn);
                c.EnableInClassList("blur", blur);
            }
        }

        public void Refresh()
        {
            if (_m == null) return;
            if (!Spinning)
                while (_betIndex > 0 && _m.Config.bets[_betIndex] > _s.State.money) _betIndex--;
            double bet = _m.Config.bets[_betIndex];
            _bet.text = Texts.Money(bet);
            bool can = !Spinning && _s.CanSpin(bet);
            _spinBtn.EnableInClassList("disabled", !can);
            _spinLabel.text = Spinning ? Texts.L("DREHT …", "SPINNING …") : Texts.L("HEBEL ZIEHEN", "PULL THE LEVER");
            var s = _s.State.stats;
            _statSpins.text = Texts.Count(s.slotSpins);
            _statStake.text = Texts.Money(s.slotStaked);
            double shownWon = s.slotWon - PendingWin;
            _statWon.text = Texts.Money(shownWon);
            double net = shownWon - s.slotStaked;
            _statNet.text = (net >= 0 ? "+" : "−") + Texts.Money(Math.Abs(net));
            _statNet.style.color = net >= 0 ? new Color(0.63f, 0.84f, 0.47f) : new Color(0.93f, 0.45f, 0.36f);
            _statBest.text = Texts.Money(s.slotBiggestWin);
            _statJackpots.text = Texts.Count(s.slotJackpots);
        }

        // ------------------------------------------------------------------ helpers
        static int Mod(int a, int n) => ((a % n) + n) % n;

        static float EaseOutBack(float x)
        {
            const float c1 = 1.9f, c3 = c1 + 1f;
            float u = x - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        VisualElement PayRow(int sym, int count, string text)
        {
            var row = new VisualElement();
            row.AddToClassList("slot-pay-row");
            for (int k = 0; k < count; k++)
            {
                var img = new Image { image = _icons[sym], scaleMode = ScaleMode.ScaleToFit };
                img.AddToClassList("slot-pay-icon");
                row.Add(img);
            }
            var name = new Label(Texts.L(_m.Symbol(sym).nameDe, _m.Symbol(sym).nameEn));
            name.AddToClassList("stat-key");
            name.style.width = 90;
            name.style.marginLeft = 8;
            row.Add(name);
            var l = new Label(text);
            l.AddToClassList("stat-value");
            row.Add(l);
            return row;
        }

        static Label Stat(VisualElement parent, string key)
        {
            var row = new VisualElement();
            row.AddToClassList("row-start");
            row.AddToClassList("stat-row");
            var k = new Label(key);
            k.AddToClassList("stat-key");
            k.style.flexGrow = 1;
            var v = new Label();
            v.AddToClassList("stat-value");
            row.Add(k);
            row.Add(v);
            parent.Add(row);
            return v;
        }

        static VisualElement SmallButton(string text, Action click)
        {
            var b = new Label(text);
            b.AddToClassList("slot-step");
            b.RegisterCallback<ClickEvent>(_ => click());
            return b;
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
    }
}
