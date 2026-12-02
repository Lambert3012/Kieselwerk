using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace KW.Presentation.UI
{
    /// <summary>Main menu (over the live world), pause menu and settings. Built in code, styled by Hud.uss.</summary>
    public sealed class MenuPanel
    {
        public enum Page { None, Main, Pause, Settings, ConfirmNew }
        public Page Current { get; private set; } = Page.None;
        public bool IsOpen => Current != Page.None;

        public event Action Resume, Quit, SettingsChanged, LanguageChanged;
        /// <summary>Start over in this mode (normal / hard / contract).</summary>
        public event Action<KW.Core.GameMode> NewGame;
        /// <summary>Switch to save slot 1..5 (the game saves and reloads).</summary>
        public event Action<int> SlotChosen;
        /// <summary>Short description of a slot ("leer" / date and mode), filled by GameRoot.</summary>
        public Func<int, string> SlotInfo;
        public const int Slots = 5;

        readonly VisualElement _root, _layer;
        readonly GameSettings _s;
        Page _back = Page.Pause;
        static string L(string de, string en) => Texts.L(de, en);

        public MenuPanel(VisualElement root, GameSettings settings)
        {
            _root = root;
            _s = settings;
            _layer = new VisualElement();
            _layer.AddToClassList("menu-layer");
            _layer.style.display = DisplayStyle.None;
            root.Add(_layer);
        }

        public void Show(Page page)
        {
            if (page == Page.Main || page == Page.Pause) _back = page;
            Current = page;
            _layer.Clear();
            _layer.style.display = page == Page.None ? DisplayStyle.None : DisplayStyle.Flex;
            _layer.EnableInClassList("main", page == Page.Main);
            switch (page)
            {
                case Page.Main: BuildMain(); break;
                case Page.Pause: BuildPause(); break;
                case Page.Settings: BuildSettings(); break;
                case Page.ConfirmNew: BuildConfirm(); break;
            }
        }

        public void Back()
        {
            if (Current == Page.Settings || Current == Page.ConfirmNew) Show(_back);
            else if (Current == Page.Pause) { Show(Page.None); Resume?.Invoke(); }
        }

        VisualElement Card(string title, string subtitle = null)
        {
            var card = new VisualElement();
            card.AddToClassList("menu-card");
            var t = new Label(title);
            t.AddToClassList(Current == Page.Main ? "menu-logo" : "menu-title");
            card.Add(t);
            if (!string.IsNullOrEmpty(subtitle))
            {
                var st = new Label(subtitle);
                st.AddToClassList("menu-sub");
                card.Add(st);
            }
            _layer.Add(card);
            return card;
        }

        static Button Btn(VisualElement parent, string text, Action click, bool primary = false)
        {
            var b = new Button(click) { text = text };
            b.AddToClassList("menu-btn");
            if (primary) b.AddToClassList("primary");
            parent.Add(b);
            return b;
        }

        void BuildMain()
        {
            var c = Card("KIESELWERK", L("5 Millionen Steine. Einer nach dem anderen. Ein Diamant.", "5 million stones. One at a time. One diamond."));
            Btn(c, L("Weiter graben", "Keep digging"), () => { Show(Page.None); Resume?.Invoke(); }, true);
            Btn(c, L("Neues Spiel", "New game"), () => Show(Page.ConfirmNew));
            SlotRow(c);
            Btn(c, L("Einstellungen", "Settings"), () => Show(Page.Settings));
            Btn(c, L("Beenden", "Quit"), () => Quit?.Invoke());
            var v = new Label("Vertical Slice · " + Application.version);
            v.AddToClassList("menu-foot");
            c.Add(v);
        }

        void BuildPause()
        {
            var c = Card(L("Pause", "Paused"));
            Btn(c, L("Weiter", "Resume"), () => { Show(Page.None); Resume?.Invoke(); }, true);
            Btn(c, L("Einstellungen", "Settings"), () => Show(Page.Settings));
            Btn(c, L("Neues Spiel", "New game"), () => Show(Page.ConfirmNew));
            Btn(c, L("Speichern und beenden", "Save and quit"), () => Quit?.Invoke());
            var keys = new Label(L("Maus graben · E benutzen · T Skilltree · Shift rennen · Leertaste springen",
                                   "Mouse dig · E use · T skill tree · Shift run · Space jump"));
            keys.AddToClassList("menu-foot");
            c.Add(keys);
        }

        void BuildConfirm()
        {
            var c = Card(L("Neues Spiel?", "New game?"), L($"Spielstand {_s.saveSlot}: der Berg, deine Kasse und alle Fähigkeiten fangen von vorn an. Wie willst du spielen?",
                                                            $"Save slot {_s.saveSlot}: the mountain, your cash and all skills start over. How do you want to play?"));
            Btn(c, L("Normal", "Normal"), () => { Show(Page.None); NewGame?.Invoke(KW.Core.GameMode.Normal); }, true);
            Btn(c, L("Schwer · alles bringt 70 %", "Hard · everything pays 70%"), () => { Show(Page.None); NewGame?.Invoke(KW.Core.GameMode.Hard); });
            Btn(c, L("Vertrag · 95 % des Bergs in 3 Stunden", "Contract · 95% of the mountain in 3 hours"), () => { Show(Page.None); NewGame?.Invoke(KW.Core.GameMode.Contract); });
            Btn(c, L("Abbrechen", "Cancel"), () => Show(_back));
        }

        /// <summary>Five save slots: the current one highlighted, a click switches (saves and reloads).</summary>
        void SlotRow(VisualElement parent)
        {
            var cap = new Label(L("Spielstand", "Save slot") + (SlotInfo != null ? " " + _s.saveSlot + " · " + SlotInfo(_s.saveSlot) : ""));
            cap.AddToClassList("menu-sub");
            parent.Add(cap);
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.justifyContent = Justify.Center;
            for (int i = 1; i <= Slots; i++)
            {
                int slot = i;
                var b = new Button(() => { if (slot != _s.saveSlot) SlotChosen?.Invoke(slot); }) { text = slot.ToString() };
                b.AddToClassList("menu-btn");
                b.style.width = 56;
                b.style.marginLeft = b.style.marginRight = 4;
                if (slot == _s.saveSlot) b.AddToClassList("primary");
                if (SlotInfo != null) b.tooltip = SlotInfo(slot);
                row.Add(b);
            }
            parent.Add(row);
        }

        void BuildSettings()
        {
            var c = Card(L("Einstellungen", "Settings"));
            c.AddToClassList("wide");
            Slider(c, L("Mausempfindlichkeit", "Mouse sensitivity"), 0.03f, 0.3f, _s.mouseSensitivity, v => _s.mouseSensitivity = v);
            Slider(c, L("Sichtfeld", "Field of view"), 60, 100, _s.fov, v => _s.fov = Mathf.Round(v));
            Slider(c, L("Lautstärke gesamt", "Master volume"), 0, 1, _s.master, v => _s.master = v);
            Slider(c, L("Effekte", "Effects"), 0, 1, _s.effects, v => _s.effects = v);
            Slider(c, L("Umgebung", "Ambience"), 0, 1, _s.ambience, v => _s.ambience = v);
            var q = new DropdownField(L("Grafik", "Graphics"),
                new List<string>(Texts.English ? GameSettings.QualityEn : GameSettings.QualityDe), _s.quality);
            q.AddToClassList("menu-field");
            q.RegisterValueChangedCallback(e => { _s.quality = q.index; Changed(); });
            c.Add(q);
            Toggle(c, L("Maus Y umkehren", "Invert mouse Y"), _s.invertY, v => _s.invertY = v);
            Toggle(c, L("Kamerawackeln", "Camera shake"), _s.shake, v => _s.shake = v);
            var lang = new DropdownField(L("Sprache", "Language"), new List<string> { "Deutsch", "English" }, _s.english ? 1 : 0);
            lang.AddToClassList("menu-field");
            lang.RegisterValueChangedCallback(e =>
            {
                _s.english = lang.index == 1;
                Texts.English = _s.english;
                Changed();
                LanguageChanged?.Invoke();
                Show(Page.Settings);
            });
            c.Add(lang);
            Btn(c, L("Zurück", "Back"), () => { _s.Save(); Show(_back); }, true);
        }

        void Slider(VisualElement parent, string label, float min, float max, float value, Action<float> set)
        {
            var s = new Slider(label, min, max) { value = value };
            s.AddToClassList("menu-field");
            s.RegisterValueChangedCallback(e => { set(e.newValue); Changed(); });
            parent.Add(s);
        }

        void Toggle(VisualElement parent, string label, bool value, Action<bool> set)
        {
            var t = new Toggle(label) { value = value };
            t.AddToClassList("menu-field");
            t.RegisterValueChangedCallback(e => { set(e.newValue); Changed(); });
            parent.Add(t);
        }

        void Changed() => SettingsChanged?.Invoke();
    }
}
