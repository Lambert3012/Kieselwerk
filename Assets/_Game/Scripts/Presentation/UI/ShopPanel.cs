using System;
using System.Collections.Generic;
using System.Linq;
using KW.Core.Economy;
using UnityEngine;
using UnityEngine.UIElements;

namespace KW.Presentation.UI
{
    /// <summary>
    /// Skill tree as seven columns of cards (the zoomable tree view follows in M4, #27).
    /// Click (or Shift+click for up to 10 levels) buys. Cards refresh every frame while open.
    /// </summary>
    public sealed class ShopPanel
    {
        readonly VisualElement _backdrop;
        readonly Label _money;
        readonly EconomyRules _eco;
        readonly Machines _machines;
        readonly Func<string, bool> _hasModel;
        readonly Dictionary<string, (VisualElement card, Label level, Label effect, Label cost)> _cards = new Dictionary<string, (VisualElement, Label, Label, Label)>();
        readonly Dictionary<string, (VisualElement card, Label level, Label effect, Label cost)> _machineCards = new Dictionary<string, (VisualElement, Label, Label, Label)>();
        public bool IsOpen { get; private set; }
        public event Action<string, BuyResult> Clicked;
        /// <summary>A machine card was clicked: type, whether it can be bought now.</summary>
        public event Action<string, BuyResult> MachineClicked;

        public enum Tab { Skills, Office }
        public Tab Current { get; private set; }
        public readonly BueroPanel Office;
        readonly VisualElement _branches;
        readonly Label _hint;
        readonly Dictionary<Tab, VisualElement> _tabs = new Dictionary<Tab, VisualElement>();

        public ShopPanel(VisualElement root, KW.Core.GameSession session, Func<string, bool> hasModel)
        {
            _eco = session.Economy;
            _machines = session.Machines;
            var eco = _eco;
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
            foreach (var (tab, de, en) in new[] { (Tab.Skills, "Skilltree", "Skill tree"), (Tab.Office, "Büro", "Office") })
            {
                var b = new Label(Texts.L(de, en));
                b.AddToClassList("tab");
                b.RegisterCallback<ClickEvent>(_ => Show(tab));
                tabs.Add(b);
                _tabs[tab] = b;
            }
            head.Add(tabs);
            var spacer = new VisualElement();
            spacer.style.flexGrow = 1;
            head.Add(spacer);
            _money = new Label();
            _money.AddToClassList("shop-money");
            head.Add(_money);
            _hint = new Label();
            _hint.AddToClassList("shop-close");
            head.Add(_hint);
            shop.Add(head);
            var branches = new VisualElement();
            branches.AddToClassList("branches");
            shop.Add(branches);
            _branches = branches;
            Office = new BueroPanel(session);
            shop.Add(Office.Root);
            Show(Tab.Skills);
            foreach (var b in eco.Cfg.branches)
            {
                var col = new ScrollView(ScrollViewMode.Vertical);
                col.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
                col.AddToClassList("branch");
                var bt = new Label(Texts.Name(b).ToUpperInvariant());
                bt.AddToClassList("branch-title");
                col.Add(bt);
                if (b.id == "auto" && eco.Cfg.machines != null)
                {
                    foreach (var m in eco.Cfg.machines) col.Add(MachineCard(m.id));
                    var sub = new Label(Texts.L("TECHNIK", "TECH"));
                    sub.AddToClassList("branch-title");
                    col.Add(sub);
                }
                var skills = eco.Cfg.skills.Where(s => s.branch == b.id).OrderBy(s => s.row).ThenBy(s => s.col);
                foreach (var s in skills) col.Add(Card(s.id));
                branches.Add(col);
            }
            _backdrop.style.display = DisplayStyle.None;
            root.Add(_backdrop);
        }

        VisualElement Card(string id)
        {
            var d = _eco.Cfg.Skill(id);
            var card = new VisualElement();
            card.AddToClassList("card");
            var top = new VisualElement();
            top.AddToClassList("row");
            var name = new Label(Texts.Name(d));
            name.AddToClassList("card-name");
            top.Add(name);
            var level = new Label();
            level.AddToClassList("card-level");
            top.Add(level);
            card.Add(top);
            var effect = new Label();
            effect.AddToClassList("card-effect");
            card.Add(effect);
            var cost = new Label();
            cost.AddToClassList("card-cost");
            card.Add(cost);
            card.RegisterCallback<ClickEvent>(e =>
            {
                int n = e.shiftKey ? 10 : 1;
                BuyResult r = BuyResult.Ok;
                int bought = 0;
                for (int i = 0; i < n; i++)
                {
                    r = _eco.Buy(id);
                    if (r != BuyResult.Ok) break;
                    bought++;
                }
                Clicked?.Invoke(id, bought > 0 ? BuyResult.Ok : r);
                Refresh();
            });
            _cards[id] = (card, level, effect, cost);
            return card;
        }

        VisualElement MachineCard(string id)
        {
            var d = _eco.Cfg.Machine(id);
            var card = new VisualElement();
            card.AddToClassList("card");
            card.AddToClassList("machine");
            var top = new VisualElement();
            top.AddToClassList("row");
            var name = new Label(Texts.Name(d));
            name.AddToClassList("card-name");
            top.Add(name);
            var level = new Label();
            level.AddToClassList("card-level");
            top.Add(level);
            card.Add(top);
            var effect = new Label();
            effect.AddToClassList("card-effect");
            card.Add(effect);
            var cost = new Label();
            cost.AddToClassList("card-cost");
            card.Add(cost);
            card.RegisterCallback<ClickEvent>(e =>
            {
                var r = _hasModel(id) ? _machines.CanBuy(id) : BuyResult.Unknown;
                MachineClicked?.Invoke(id, r);
            });
            _machineCards[id] = (card, level, effect, cost);
            return card;
        }

        public void Show(Tab tab)
        {
            Current = tab;
            foreach (var kv in _tabs) kv.Value.EnableInClassList("active", kv.Key == tab);
            _branches.style.display = tab == Tab.Skills ? DisplayStyle.Flex : DisplayStyle.None;
            Office.Root.style.display = tab == Tab.Office ? DisplayStyle.Flex : DisplayStyle.None;
            _hint.text = tab == Tab.Skills
                ? Texts.L("Esc / T schließen · Shift+Klick kauft bis zu 10 Stufen", "Esc / T close · Shift+click buys up to 10 levels")
                : Texts.L("Esc / T schließen", "Esc / T close");
        }

        /// <summary>Per-frame update while open (the office page has a hold-to-confirm button).</summary>
        public void Tick(float unscaledDt)
        {
            Refresh();
            if (Current == Tab.Office) Office.Tick(unscaledDt);
        }

        public void Open()
        {
            IsOpen = true;
            _backdrop.style.display = DisplayStyle.Flex;
            Refresh();
            if (Current == Tab.Office) Office.Tick(0);
        }

        public void Close()
        {
            IsOpen = false;
            _backdrop.style.display = DisplayStyle.None;
        }

        public void Refresh()
        {
            _money.text = Texts.Money(_eco.S.money);
            foreach (var kv in _cards)
            {
                var d = _eco.Cfg.Skill(kv.Key);
                int lv = _eco.S.Level(kv.Key);
                var (card, level, effect, cost) = kv.Value;
                level.text = $"{lv} / {d.max}";
                bool max = lv >= d.max;
                bool locked = !_eco.IsUnlocked(kv.Key);
                effect.text = max ? Texts.Effect(_eco.Cfg, kv.Key, lv) : Texts.Effect(_eco.Cfg, kv.Key, lv + 1);
                if (locked)
                {
                    var req = string.Join(", ", d.requires.Select(r => Texts.Name(_eco.Cfg.Skill(r))));
                    cost.text = Texts.L("braucht ", "needs ") + req;
                }
                else cost.text = max ? Texts.L("ausgebaut", "maxed") : Texts.Money(_eco.NextCost(kv.Key));
                card.EnableInClassList("max", max);
                card.EnableInClassList("locked", locked);
                card.EnableInClassList("affordable", !max && _eco.CanBuy(kv.Key) == BuyResult.Ok);
                card.EnableInClassList("inactive", !Texts.IsActiveInSlice(kv.Key));
            }
            foreach (var kv in _machineCards)
            {
                var d = _eco.Cfg.Machine(kv.Key);
                var (card, level, effect, cost) = kv.Value;
                int n = _machines.Count(kv.Key);
                bool model = _hasModel(kv.Key);
                bool locked = !_machines.IsUnlocked(kv.Key);
                level.text = n > 0 ? "× " + n : "";
                effect.text = Texts.L($"{Texts.Rate(_machines.Rate(kv.Key))} Kiesel/s · {Texts.Meters(_machines.Reach(kv.Key))}",
                                      $"{Texts.Rate(_machines.Rate(kv.Key))} pebbles/s · {Texts.Meters(_machines.Reach(kv.Key))}");
                if (!model) cost.text = Texts.L("kommt bald", "coming soon");
                else if (locked) cost.text = Texts.L("braucht ", "needs ") + Texts.Name(_eco.Cfg.Skill("tech_" + d.techRequires));
                else cost.text = Texts.Money(_machines.NextCost(kv.Key));
                card.EnableInClassList("locked", locked || !model);
                card.EnableInClassList("affordable", model && _machines.CanBuy(kv.Key) == BuyResult.Ok);
            }
        }
    }
}
