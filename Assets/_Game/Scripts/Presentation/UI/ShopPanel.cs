using System;
using System.Collections.Generic;
using KW.Core.Economy;
using UnityEngine;
using UnityEngine.UIElements;

namespace KW.Presentation.UI
{
    /// <summary>
    /// The site office: skill tree (star-shaped node tree, <see cref="SkillTreeView"/>), fleet (machines + belt
    /// hoppers, placed in the world after buying) and the office page (reputation, achievements).
    /// </summary>
    public sealed class ShopPanel
    {
        readonly VisualElement _backdrop;
        readonly Label _money;
        readonly EconomyRules _eco;
        readonly KW.Core.Economy.Stations _stations;
        readonly Machines _machines;
        readonly Belts _belts;
        readonly Crane _crane;
        readonly IncomeWindow _income;
        Label _fleetSummary;
        readonly Func<string, bool> _hasModel;
        readonly Dictionary<string, FleetCard> _fleet = new Dictionary<string, FleetCard>();
        public bool IsOpen { get; private set; }
        public event Action<string, BuyResult> Clicked;
        /// <summary>A fleet card was clicked: machine type (or <see cref="Belts.Type"/>), whether it can be bought now.</summary>
        public event Action<string, BuyResult> MachineClicked;

        public enum Tab { Skills, Fleet, Office, Slots, Album }
        public Tab Current { get; private set; }
        public readonly BueroPanel Office;
        public readonly AlbumPanel Album;
        /// <summary>The slot machine "Steinreich" (fourth tab; also opened by E at the machine in the yard).</summary>
        public readonly SlotPanel Slots;
        public readonly SkillTreeView Tree;
        readonly VisualElement _fleetPage;
        readonly Label _hint;
        readonly Dictionary<Tab, VisualElement> _tabs = new Dictionary<Tab, VisualElement>();

        sealed class FleetCard
        {
            public VisualElement Card;
            public GlyphView Glyph;
            public VisualElement Photo;   // rendered portrait (Resources/Fleet/<id>.png), when there is one
            public Label Count, Stats, Cost, Note;
        }

        public ShopPanel(VisualElement root, KW.Core.GameSession session, Func<string, bool> hasModel)
        {
            _eco = session.Economy;
            _stations = session.Stations;
            _machines = session.Machines;
            _belts = session.Belts;
            _crane = session.Crane;
            _income = session.Income;
            _hasModel = hasModel;
            _backdrop = new VisualElement();
            _backdrop.AddToClassList("shop-backdrop");
            var shop = new VisualElement();
            shop.AddToClassList("shop");
            _backdrop.Add(shop);

            var head = new VisualElement();
            head.AddToClassList("shop-head");
            var t = new Label(Texts.L("Baucontainer", "Site office"));
            t.AddToClassList("shop-title");
            head.Add(t);
            var tabs = new VisualElement();
            tabs.AddToClassList("tabs");
            foreach (var (tab, de, en, glyph) in new[]
                     {
                         (Tab.Skills, "Skilltree", "Skill tree", "root"), (Tab.Fleet, "Fuhrpark", "Fleet", "big"),
                         (Tab.Office, "Büro", "Office", "interest"), (Tab.Slots, "Automat", "Slots", "crit"),
                         (Tab.Album, "Kieselbuch", "Pebble book", "treasure"),
                     })
            {
                var b = new VisualElement();
                b.AddToClassList("tab");
                var g = new GlyphView(glyph, 18) { Tint = new Color(0.97f, 0.95f, 0.9f) };
                g.AddToClassList("tab-glyph");
                b.Add(g);
                var l = new Label(Texts.L(de, en));
                l.AddToClassList("tab-label");
                b.Add(l);
                b.RegisterCallback<ClickEvent>(_ => Show(tab));
                tabs.Add(b);
                _tabs[tab] = b;
            }
            head.Add(tabs);
            var spacer = new VisualElement();
            spacer.style.flexGrow = 1;
            head.Add(spacer);
            var moneyBox = new VisualElement();
            moneyBox.AddToClassList("shop-money-box");
            moneyBox.Add(new Icon(Icon.Kind.Coin, 28));
            _money = new Label();
            _money.AddToClassList("shop-money");
            moneyBox.Add(_money);
            head.Add(moneyBox);
            _hint = new Label();
            _hint.AddToClassList("shop-close");
            head.Add(_hint);
            shop.Add(head);

            Tree = new SkillTreeView(_eco);
            Tree.Clicked += (id, r) => Clicked?.Invoke(id, r);
            shop.Add(Tree);

            _fleetPage = BuildFleet();
            shop.Add(_fleetPage);

            Office = new BueroPanel(session);
            shop.Add(Office.Root);
            Slots = new SlotPanel(session);
            shop.Add(Slots.Root);
            Album = new AlbumPanel(session);
            shop.Add(Album.Root);
            Show(Tab.Skills);
            _backdrop.style.display = DisplayStyle.None;
            root.Add(_backdrop);
        }

        // ------------------------------------------------------------------ fleet
        VisualElement BuildFleet()
        {
            var page = new ScrollView(ScrollViewMode.Vertical);
            page.AddToClassList("fleet");
            var intro = new Label(Texts.L("Kaufen, dann in der Welt aufstellen. Maschinen graben von allein – stehen sie an einem Förderband-Trichter, bringt ihr Kies den vollen Preis.",
                                          "Buy, then set it down in the world. Machines dig on their own – next to a belt hopper their gravel earns the full price."));
            intro.AddToClassList("fleet-intro");
            page.Add(intro);
            _fleetSummary = new Label();
            _fleetSummary.AddToClassList("fleet-intro");
            _fleetSummary.AddToClassList("fleet-summary");
            page.Add(_fleetSummary);
            var grid = new VisualElement();
            grid.AddToClassList("fleet-grid");
            page.Add(grid);
            grid.Add(FleetCardFor(Belts.Type, Texts.L("Förderband", "Conveyor belt"), "hopper", true));
            grid.Add(FleetCardFor("crane", Texts.L("Hallenkran", "Overhead crane"), "mR", false));
            if (_eco.Cfg.stations != null)
                foreach (var st in _eco.Cfg.stations)
                    grid.Add(FleetCardFor(GameRoot.StationPrefix + st.id, Texts.English ? st.nameEn : st.nameDe,
                                          st.id == "crusher" ? "press" : st.id == "washer" ? "wash" : "polish", true));
            if (_eco.Cfg.machines != null)
                foreach (var m in _eco.Cfg.machines) grid.Add(FleetCardFor(m.id, Texts.Name(m), m.id, false));
            return page;
        }

        VisualElement FleetCardFor(string id, string title, string glyph, bool belt)
        {
            var c = new FleetCard();
            c.Card = new VisualElement();
            c.Card.AddToClassList("fleet-card");
            if (belt) c.Card.AddToClassList("belt");
            var art = new VisualElement();
            art.AddToClassList("fleet-art");
            c.Glyph = new GlyphView(glyph, 64);
            // design pass 03.12.: a rendered 3/4 portrait of the real model (AgentScripts/FleetPortraits.cs +
            // tools/textures/fleet_crop.py) instead of the line glyph; belt and crane keep their glyph
            var photo = Resources.Load<Texture2D>("Fleet/" + id);
            if (photo != null)
            {
                c.Photo = new VisualElement();
                c.Photo.AddToClassList("fleet-photo");
                c.Photo.style.backgroundImage = new StyleBackground(photo);
                c.Photo.pickingMode = PickingMode.Ignore;
                art.Add(c.Photo);
                art.AddToClassList("has-photo");
            }
            else art.Add(c.Glyph);
            c.Count = new Label();
            c.Count.AddToClassList("fleet-count");
            art.Add(c.Count);
            c.Card.Add(art);
            var name = new Label(title);
            name.AddToClassList("fleet-name");
            c.Card.Add(name);
            c.Stats = new Label();
            c.Stats.AddToClassList("fleet-stats");
            c.Card.Add(c.Stats);
            c.Note = new Label();
            c.Note.AddToClassList("fleet-note");
            c.Card.Add(c.Note);
            c.Cost = new Label();
            c.Cost.AddToClassList("fleet-cost");
            c.Card.Add(c.Cost);
            c.Card.RegisterCallback<ClickEvent>(_ =>
            {
                BuyResult r;
                if (id == "crane") r = _crane.Buy();   // bought on the spot, it runs on the hall's runways
                else if (id.StartsWith(GameRoot.StationPrefix)) r = _stations.CanBuy(id.Substring(GameRoot.StationPrefix.Length));
                else if (belt) r = _belts.CanBuy();
                else r = _hasModel(id) ? _machines.CanBuy(id) : BuyResult.Unknown;
                MachineClicked?.Invoke(id, r);
            });
            _fleet[id] = c;
            return c.Card;
        }

        void RefreshFleet()
        {
            var accent = SkillTreeView.BranchColors["auto"];
            RefreshFleetSummary();
            foreach (var kv in _fleet)
            {
                var c = kv.Value;
                bool locked, can, soon = false;
                if (kv.Key.StartsWith(GameRoot.StationPrefix))
                {
                    var sd = _eco.Cfg.Station(kv.Key.Substring(GameRoot.StationPrefix.Length));
                    int n = _stations.Count(sd.id);
                    locked = !_stations.IsUnlocked(sd.id);
                    can = _stations.CanBuy(sd.id) == BuyResult.Ok;
                    c.Count.text = n > 0 ? "× " + n : "";
                    c.Stats.text = Texts.L($"Verarbeitung: jeder Stein ×{sd.factor:0.0#} wert · {Texts.Rate(sd.rate)} Steine/s",
                                           $"Processing: every stone ×{sd.factor:0.0#} value · {Texts.Rate(sd.rate)} stones/s");
                    c.Note.text = Texts.L("B am Trichter: Band hierher", "B at a hopper: belt to here");
                    c.Cost.text = locked ? (sd.requires == "belt" ? Texts.L("erst ein Förderband", "build a belt first")
                                                                  : Texts.L("braucht ", "needs ") + (Texts.English ? _eco.Cfg.Station(sd.requires)?.nameEn : _eco.Cfg.Station(sd.requires)?.nameDe))
                                         : Texts.Money(_stations.NextCost(sd.id));
                }
                else if (kv.Key == Belts.Type)
                {
                    int n = _belts.Count;
                    locked = !_belts.IsUnlocked;
                    can = _belts.CanBuy() == BuyResult.Ok;
                    c.Count.text = n > 0 ? "× " + n : "";
                    c.Stats.text = Texts.L($"Trichter + Band zum Silo · Maschinen im Umkreis {_eco.Cfg.beltFeedRadius:0} m liefern zum vollen Preis",
                                           $"Hopper + belt to the silo · machines within {_eco.Cfg.beltFeedRadius:0} m earn the full price");
                    c.Note.text = Texts.L("E am Trichter: Eimer auskippen", "E at the hopper: tip the bucket");
                    c.Cost.text = locked ? Texts.L("erst eine Maschine aufstellen", "place a machine first")
                        : n >= _eco.Cfg.beltMax ? Texts.L("alle Bänder gebaut", "all belts built") : Texts.Money(_belts.NextCost);
                }
                else if (kv.Key == "crane")
                {
                    int lv = _crane.Level;
                    locked = !_crane.IsUnlocked;
                    can = _crane.CanBuy() == BuyResult.Ok;
                    c.Count.text = lv > 0 ? Texts.L($"Stufe {lv}", $"Level {lv}") : "";
                    c.Stats.text = Texts.L($"Holt alle {_crane.Cycle:0} s bis {Texts.Count(lv > 0 ? _crane.Load : _eco.Cfg.craneLoad)} Steine aus der vollsten Mulde ohne Band und kippt sie ins Silo",
                                           $"Every {_crane.Cycle:0} s grabs up to {Texts.Count(lv > 0 ? _crane.Load : _eco.Cfg.craneLoad)} stones from the fullest skip without a belt into the silo");
                    c.Note.text = Texts.L("fährt über Hof und Bergfuß", "works over the yard and the mountain foot");
                    c.Cost.text = locked ? Texts.L("ab 3 Maschinen", "from 3 machines") : lv >= _crane.MaxLevel ? Texts.L("voll ausgebaut", "fully upgraded") : Texts.Money(_crane.NextCost);
                }
                else
                {
                    var d = _eco.Cfg.Machine(kv.Key);
                    int n = _machines.Count(kv.Key);
                    bool model = _hasModel(kv.Key);
                    soon = !model;
                    locked = !_machines.IsUnlocked(kv.Key);
                    can = model && _machines.CanBuy(kv.Key) == BuyResult.Ok;
                    c.Count.text = n > 0 ? "× " + n : "";
                    c.Stats.text = Texts.L($"{Texts.Rate(_machines.Rate(kv.Key))} Steine/s · Reichweite {Texts.Meters(_machines.Reach(kv.Key))}",
                                           $"{Texts.Rate(_machines.Rate(kv.Key))} stones/s · reach {Texts.Meters(_machines.Reach(kv.Key))}");
                    c.Note.text = n > 0 ? Texts.FleetStates(_machines.CountStates(kv.Key)) + StageCounts(kv.Key) : Texts.MachineRole(kv.Key);
                    if (soon) c.Cost.text = Texts.L("kommt bald", "coming soon");
                    else if (locked && _eco.S.Level("shov") < d.shovelRequires)
                        c.Cost.text = Texts.L("braucht ", "needs ") + Texts.Name(_eco.Cfg.shovels[System.Math.Min(d.shovelRequires, _eco.Cfg.shovels.Length - 1)]);
                    else if (locked) c.Cost.text = Texts.L("braucht ", "needs ") + Texts.Name(_eco.Cfg.Skill("tech_" + d.techRequires));
                    else c.Cost.text = Texts.Money(_machines.NextCost(kv.Key));
                }
                c.Card.EnableInClassList("locked", locked || soon);
                c.Card.EnableInClassList("affordable", can);
                c.Glyph.Set(c.Glyph.Id, locked || soon ? new Color(0.45f, 0.45f, 0.48f) : can ? accent : new Color(0.93f, 0.91f, 0.86f));
                if (c.Photo != null) c.Photo.style.unityBackgroundImageTintColor = locked || soon ? new Color(0.02f, 0.09f, 0.11f, 0.95f) : Color.white;   // locked = a dark silhouette: you see what is coming, not what it looks like
            }
        }

        /// <summary>" · II ×3 · III ×1" for the fleet card (machine stages, block F).</summary>
        string StageCounts(string type)
        {
            int two = 0, three = 0;
            foreach (var m in _eco.S.machines) if (m.type == type) { if (m.level == 1) two++; else if (m.level >= 2) three++; }
            return (two > 0 ? $" · II ×{two}" : "") + (three > 0 ? $" · III ×{three}" : "");
        }

        /// <summary>Block F: how much the machines earn (share of the last 5 minutes) and what they are doing.</summary>
        void RefreshFleetSummary()
        {
            if (_fleetSummary == null) return;
            int total = 0;
            var n = _machines.CountStates();
            foreach (var k in n) total += k;
            if (total == 0) { _fleetSummary.style.display = DisplayStyle.None; return; }
            _fleetSummary.style.display = DisplayStyle.Flex;
            double share = _income.MachineShare;
            int mins = Math.Max(1, (int)Math.Round(_income.Span / 60.0));
            string head = double.IsNaN(share) || _income.Span < 30
                ? Texts.L("Maschinen-Anteil: wird gemessen …", "Machine share: measuring …")
                : Texts.L($"Maschinen bringen {share * 100:0} % deiner Einnahmen (letzte {mins} min)", $"Machines earn {share * 100:0}% of your income (last {mins} min)");
            _fleetSummary.text = head + "  ·  " + Texts.FleetStates(n);
        }

        // ------------------------------------------------------------------ tabs
        public void Show(Tab tab)
        {
            Current = tab;
            foreach (var kv in _tabs) kv.Value.EnableInClassList("active", kv.Key == tab);
            Tree.style.display = tab == Tab.Skills ? DisplayStyle.Flex : DisplayStyle.None;
            _fleetPage.style.display = tab == Tab.Fleet ? DisplayStyle.Flex : DisplayStyle.None;
            Office.Root.style.display = tab == Tab.Office ? DisplayStyle.Flex : DisplayStyle.None;
            Slots.Root.style.display = tab == Tab.Slots ? DisplayStyle.Flex : DisplayStyle.None;
            Album.Root.style.display = tab == Tab.Album ? DisplayStyle.Flex : DisplayStyle.None;
            _hint.text = Texts.L("Esc / T schließen · 1–5 Reiter", "Esc / T close · 1–5 tabs");
            if (tab == Tab.Skills) Tree.Refresh();
            if (tab == Tab.Fleet) RefreshFleet();
        }

        /// <summary>Per-frame update while open.</summary>
        public void Tick(float unscaledDt)
        {
            Refresh();
            if (Current == Tab.Skills) Tree.Tick(unscaledDt);
            if (Current == Tab.Office) Office.Tick(unscaledDt);
            if (Current == Tab.Album) Album.Refresh();
            if (Current == Tab.Slots || Slots.Busy) Slots.Tick(unscaledDt);
        }

        public void Open()
        {
            IsOpen = true;
            _backdrop.style.display = DisplayStyle.Flex;
            Refresh();
            if (Current == Tab.Skills) Tree.FocusFrontier();
            if (Current == Tab.Office) Office.Tick(0);
        }

        public void Close()
        {
            IsOpen = false;
            _backdrop.style.display = DisplayStyle.None;
        }

        public void Refresh()
        {
            _money.text = Texts.Money(_eco.S.money - Slots.PendingWin);   // a win shows once the reels stop
            if (Current == Tab.Skills) Tree.Refresh();
            if (Current == Tab.Fleet) RefreshFleet();
        }
    }
}
