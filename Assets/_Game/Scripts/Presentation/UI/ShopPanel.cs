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
        readonly Dictionary<string, (VisualElement card, Label level, Label effect, Label cost)> _cards = new Dictionary<string, (VisualElement, Label, Label, Label)>();
        public bool IsOpen { get; private set; }
        public event Action<string, BuyResult> Clicked;

        public ShopPanel(VisualElement root, EconomyRules eco)
        {
            _eco = eco;
            _backdrop = new VisualElement();
            _backdrop.AddToClassList("shop-backdrop");
            var shop = new VisualElement();
            shop.AddToClassList("shop");
            _backdrop.Add(shop);
            var head = new VisualElement();
            head.AddToClassList("shop-head");
            var t = new Label(Texts.L("Baucontainer · Skilltree", "Site office · Skill tree"));
            t.AddToClassList("shop-title");
            head.Add(t);
            _money = new Label();
            _money.AddToClassList("shop-money");
            head.Add(_money);
            var c = new Label(Texts.L("Esc / T schließen · Shift+Klick kauft bis zu 10 Stufen", "Esc / T close · Shift+click buys up to 10 levels"));
            c.AddToClassList("shop-close");
            head.Add(c);
            shop.Add(head);
            var branches = new VisualElement();
            branches.AddToClassList("branches");
            shop.Add(branches);
            foreach (var b in eco.Cfg.branches)
            {
                var col = new ScrollView(ScrollViewMode.Vertical);
                col.AddToClassList("branch");
                var bt = new Label(Texts.Name(b).ToUpperInvariant());
                bt.AddToClassList("branch-title");
                col.Add(bt);
                var skills = eco.Cfg.skills.Where(s => s.branch == b.id).OrderBy(s => s.row).ThenBy(s => s.col);
                foreach (var s in skills) col.Add(Card(s.id));
                if (b.id == "auto")
                {
                    var soon = new Label(Texts.L("Technik-Stufen für jede Maschine kommen mit den Maschinen (Meilenstein M3).", "Tech levels for every machine arrive with the machines (milestone M3)."));
                    soon.AddToClassList("card-effect");
                    col.Add(soon);
                }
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

        public void Open()
        {
            IsOpen = true;
            _backdrop.style.display = DisplayStyle.Flex;
            Refresh();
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
        }
    }
}
