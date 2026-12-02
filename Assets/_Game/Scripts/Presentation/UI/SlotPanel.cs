using System;
using KW.Core;
using KW.Core.Economy;
using UnityEngine;
using UnityEngine.UIElements;

namespace KW.Presentation.UI
{
    /// <summary>
    /// "Automat" page of the site office: the slot machine "Steinreich" (plan 18 Pausenraum; user 02.12.: "a slot
    /// machine on pure chance, like in Schedule I"). Played with the works' real money; the core decides the result
    /// at once (<see cref="GameSession.Spin"/>), the reels only show it: they whirl and stop one after the other.
    /// Symbols are rendered pebbles (Resources/Slots, tools/blender/build_slot_machine.py); names as fallback.
    /// </summary>
    public sealed class SlotPanel
    {
        public readonly VisualElement Root;
        readonly GameSession _s;
        readonly SlotMachine _m;
        readonly Texture2D[] _icons;
        readonly Image[] _reelImg = new Image[3];
        readonly Label[] _reelName = new Label[3];
        readonly VisualElement[] _reel = new VisualElement[3];
        readonly Label _bet, _result, _spinLabel, _odds;
        readonly VisualElement _spinBtn;
        readonly Label _statSpins, _statStake, _statWon, _statNet, _statBest, _statJackpots;
        int _betIndex;
        float _t = -1f, _flick;
        SlotSpin _cur;
        readonly bool[] _stopped = new bool[3];
        readonly System.Random _show = new System.Random();
        static readonly float[] StopAt = { 0.75f, 1.15f, 1.6f };

        /// <summary>A spin started (money already moved: save now, no reloading a lost bet).</summary>
        public event Action<SlotSpin> Started;
        /// <summary>Reel i came to rest.</summary>
        public event Action<int> ReelStopped;
        /// <summary>All reels stopped: show the win.</summary>
        public event Action<SlotSpin> Finished;
        /// <summary>A spin was refused (not enough money).</summary>
        public event Action Refused;

        public bool Spinning => _t >= 0f;
        /// <summary>The win of the running spin: the till shows the money without it until the reels stop.</summary>
        public double PendingWin => Spinning ? _cur.Win : 0;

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

            // ---------------- left: the machine
            var left = new VisualElement();
            left.AddToClassList("buero-left");
            Root.Add(left);
            var cab = Card(left, "slot-cab");
            var title = new Label(Texts.L(_m.Config.nameDe, _m.Config.nameEn).ToUpperInvariant());
            title.AddToClassList("slot-title");
            cab.Add(title);
            var window = new VisualElement();
            window.AddToClassList("slot-window");
            for (int i = 0; i < 3; i++)
            {
                var r = new VisualElement();
                r.AddToClassList("slot-reel");
                _reelImg[i] = new Image { scaleMode = ScaleMode.ScaleToFit };
                _reelImg[i].AddToClassList("slot-reel-img");
                _reelName[i] = new Label();
                _reelName[i].AddToClassList("slot-reel-name");
                r.Add(_reelImg[i]);
                r.Add(_reelName[i]);
                window.Add(r);
                _reel[i] = r;
                ShowSymbol(i, i);
            }
            cab.Add(window);
            _result = new Label(Texts.L("Viel Glück!", "Good luck!"));
            _result.AddToClassList("slot-result");
            cab.Add(_result);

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
            cab.Add(betRow);

            _spinBtn = new VisualElement();
            _spinBtn.AddToClassList("sell-btn");
            _spinLabel = new Label(Texts.L("HEBEL ZIEHEN", "PULL THE LEVER"));
            _spinLabel.AddToClassList("sell-btn-label");
            _spinBtn.Add(_spinLabel);
            _spinBtn.RegisterCallback<ClickEvent>(_ => TrySpin());
            cab.Add(_spinBtn);
            var keys = new Label(Texts.L("Leertaste drehen · ← → Einsatz", "Space to spin · ← → bet"));
            keys.AddToClassList("sell-hint");
            cab.Add(keys);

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
            _odds = new Label(Texts.L(
                $"Typenschild: Auszahlung {_m.ReturnToPlayer() * 100:0.0} % · jede {1 / _m.HitRate():0.0}. Drehung gewinnt · Jackpot 1 zu {1 / _m.JackpotChance():#,0}. Auf Dauer gewinnt der Automat.",
                $"Rating plate: pays back {_m.ReturnToPlayer() * 100:0.0}% · one in {1 / _m.HitRate():0.0} spins wins · jackpot 1 in {1 / _m.JackpotChance():#,0}. In the long run the machine wins."));
            _odds.AddToClassList("sell-warn");
            pay.Add(_odds);

            var st = Card(right, "slot-stats");
            st.Add(Caption(Texts.L("DEINE BILANZ AM AUTOMATEN", "YOUR RECORD AT THE MACHINE"), null));
            _statSpins = Stat(st, Texts.L("Drehungen", "Spins"));
            _statStake = Stat(st, Texts.L("Eingesetzt", "Staked"));
            _statWon = Stat(st, Texts.L("Ausgezahlt", "Paid out"));
            _statNet = Stat(st, Texts.L("Bilanz", "Net"));
            _statBest = Stat(st, Texts.L("Größter Gewinn", "Biggest win"));
            _statJackpots = Stat(st, Texts.L("Jackpots", "Jackpots"));
            Refresh();
        }

        // ------------------------------------------------------------------ actions
        public void StepBet(int dir)
        {
            if (_m == null || Spinning) return;
            _betIndex = Mathf.Clamp(_betIndex + dir, 0, _m.Config.bets.Length - 1);
            Refresh();
        }

        public void TrySpin()
        {
            if (_m == null || Spinning) return;
            double bet = _m.Config.bets[_betIndex];
            if (!_s.CanSpin(bet)) { Refused?.Invoke(); _result.text = Texts.L("Nicht genug Geld in der Kasse.", "Not enough money in the till."); return; }
            _cur = _s.Spin(bet);
            if (!_cur.Played) { Refused?.Invoke(); return; }
            _t = 0f;
            _flick = 0f;
            for (int i = 0; i < 3; i++) { _stopped[i] = false; _reel[i].RemoveFromClassList("win"); }
            _result.text = Texts.L("…", "…");
            _result.RemoveFromClassList("win");
            _result.RemoveFromClassList("jackpot");
            Started?.Invoke(_cur);
        }

        /// <summary>Per frame while the page is shown: reels whirl, stop one by one.</summary>
        public void Tick(float dt)
        {
            if (_m == null) return;
            if (Spinning)
            {
                _t += dt;
                _flick -= dt;
                bool flick = _flick <= 0f;
                if (flick) _flick = 0.055f;
                int[] res = { _cur.A, _cur.B, _cur.C };
                for (int i = 0; i < 3; i++)
                {
                    if (_stopped[i]) continue;
                    if (_t >= StopAt[i])
                    {
                        _stopped[i] = true;
                        ShowSymbol(i, res[i]);
                        ReelStopped?.Invoke(i);
                    }
                    else if (flick) ShowSymbol(i, _show.Next(_m.SymbolCount));
                }
                if (_stopped[2])
                {
                    _t = -1f;
                    ShowResult();
                    Finished?.Invoke(_cur);
                }
            }
            Refresh();
        }

        void ShowResult()
        {
            if (_cur.Win <= 0)
            {
                _result.text = Texts.L("Nichts. Noch mal?", "Nothing. Again?");
                return;
            }
            _result.AddToClassList(_cur.Jackpot ? "jackpot" : "win");
            _result.text = _cur.Jackpot
                ? Texts.L($"JACKPOT! +{Texts.Money(_cur.Win)}", $"JACKPOT! +{Texts.Money(_cur.Win)}")
                : Texts.L($"Gewonnen: +{Texts.Money(_cur.Win)} (×{_cur.Multiplier:0.#})", $"You win +{Texts.Money(_cur.Win)} (×{_cur.Multiplier:0.#})");
            // mark the reels that made the win
            bool three = _cur.A == _cur.B && _cur.B == _cur.C;
            int w = _m.WildIndex;
            int[] res = { _cur.A, _cur.B, _cur.C };
            for (int i = 0; i < 3; i++)
                if (three || res[i] == w || (i < 2 && _cur.A == _cur.B && _cur.Multiplier == _m.Symbol(_cur.A).pay2))
                    _reel[i].AddToClassList("win");
        }

        public void Refresh()
        {
            if (_m == null) return;
            // never offer a bet the till cannot pay (unless a spin is running)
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

        // ------------------------------------------------------------------ building blocks
        void ShowSymbol(int reel, int sym)
        {
            var tex = _icons[sym];
            _reelImg[reel].image = tex;
            _reelImg[reel].style.display = tex != null ? DisplayStyle.Flex : DisplayStyle.None;
            _reelName[reel].text = Texts.L(_m.Symbol(sym).nameDe, _m.Symbol(sym).nameEn);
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
