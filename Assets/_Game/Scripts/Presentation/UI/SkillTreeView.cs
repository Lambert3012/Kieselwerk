using System;
using System.Collections.Generic;
using System.Linq;
using KW.Core.Config;
using KW.Core.Economy;
using UnityEngine;
using UnityEngine.UIElements;

namespace KW.Presentation.UI
{
    /// <summary>
    /// The skill tree as a star of seven coloured branches around the works (#27, look after Moon Sweepers and
    /// Find The Needle): drag to pan, wheel to zoom, round nodes with line icons and level rings, glowing links
    /// with flowing dots, fogged nodes further out, a pop + sparks when buying and an info card on hover.
    /// </summary>
    public sealed class SkillTreeView : VisualElement
    {
        // ------------------------------------------------------------------ look
        public static readonly Dictionary<string, Color> BranchColors = new Dictionary<string, Color>
        {
            ["tool"] = new Color(1f, 0.76f, 0.1f),
            ["body"] = new Color(1f, 0.49f, 0.36f),
            ["auto"] = new Color(0.2f, 0.83f, 0.76f),
            ["ops"] = new Color(0.36f, 0.68f, 1f),
            ["refine"] = new Color(0.66f, 0.54f, 1f),
            ["trade"] = new Color(0.5f, 0.86f, 0.45f),
            ["explore"] = new Color(1f, 0.42f, 0.7f),
        };
        static readonly Color Ink = new Color(0.07f, 0.075f, 0.09f);
        static readonly Color Disc = new Color(0.13f, 0.135f, 0.155f);
        static readonly Color Cream = new Color(0.97f, 0.95f, 0.9f);
        static readonly Color Fog = new Color(0.32f, 0.33f, 0.36f);
        static readonly Color Gold = new Color(1f, 0.82f, 0.3f);

        const float NodeSize = 78f, RootSize = 120f, FirstRing = 300f, RowStep = 168f, Lateral = 150f;

        enum State { Fog, Locked, Open, Affordable, Max }

        sealed class Node
        {
            public string Id, Branch;
            public SkillDef Def;
            public Vector2 Pos;
            public Color Color;
            public float Lat;               // lateral offset inside the branch (layout)
            public int Depth;
            public State State;
            public int Level;
            public float Pop, Hover;
            public NodeView View;
            public Label Name, LevelLabel, Cost;
            public VisualElement Box;
        }

        sealed class Spark
        {
            public VisualElement E;
            public Vector2 P, V;
            public float Age, Life;
        }

        readonly EconomyRules _eco;
        readonly VisualElement _canvas;
        readonly VisualElement _links;
        readonly VisualElement _tip;
        readonly Label _tipTitle, _tipBranch, _tipLevel, _tipNow, _tipNext, _tipCost, _tipHint;
        readonly Dictionary<string, Node> _nodes = new Dictionary<string, Node>();
        readonly List<(Node a, Node b)> _edges = new List<(Node, Node)>();
        readonly List<Spark> _sparks = new List<Spark>();
        readonly NodeView _root;
        readonly Label _rootLabel;
        readonly VisualElement _progressFill;
        Vector2 _pan;
        float _zoom = 0.8f, _time;
        bool _fitted, _down, _dragging;
        Vector2 _downPos, _lastPos;
        Node _hover;

        public event Action<string, BuyResult> Clicked;

        public SkillTreeView(EconomyRules eco)
        {
            _eco = eco;
            AddToClassList("tree");
            style.flexGrow = 1;
            style.overflow = Overflow.Hidden;

            _canvas = new VisualElement { pickingMode = PickingMode.Ignore };
            _canvas.AddToClassList("tree-canvas");
            _canvas.style.position = Position.Absolute;
            _canvas.style.left = 0;
            _canvas.style.top = 0;
            _canvas.style.width = 1;
            _canvas.style.height = 1;
            _canvas.style.transformOrigin = new TransformOrigin(0, 0);
            Add(_canvas);

            _links = new VisualElement { pickingMode = PickingMode.Ignore };
            _links.style.position = Position.Absolute;
            _links.generateVisualContent += DrawLinks;
            _canvas.Add(_links);

            Layout();

            // the works in the middle
            _root = new NodeView(this, null) { pickingMode = PickingMode.Ignore };
            _root.style.position = Position.Absolute;
            _root.style.left = -RootSize / 2;
            _root.style.top = -RootSize / 2;
            _root.style.width = RootSize;
            _root.style.height = RootSize;
            _canvas.Add(_root);
            // progress card in the corner (screen space): levels bought + bar
            var prog = new VisualElement { pickingMode = PickingMode.Ignore };
            prog.AddToClassList("tree-progress");
            _rootLabel = new Label { pickingMode = PickingMode.Ignore };
            _rootLabel.AddToClassList("tree-root-label");
            prog.Add(_rootLabel);
            var bar = new VisualElement { pickingMode = PickingMode.Ignore };
            bar.AddToClassList("tree-progress-bar");
            _progressFill = new VisualElement { pickingMode = PickingMode.Ignore };
            _progressFill.AddToClassList("tree-progress-fill");
            bar.Add(_progressFill);
            prog.Add(bar);
            Add(prog);

            foreach (var n in _nodes.Values) BuildNode(n);
            BranchLabels();

            // info card (screen space)
            _tip = new VisualElement { pickingMode = PickingMode.Ignore };
            _tip.AddToClassList("tree-tip");
            _tipBranch = TipLabel("tree-tip-branch");
            _tipTitle = TipLabel("tree-tip-title");
            _tipLevel = TipLabel("tree-tip-level");
            _tipNow = TipLabel("tree-tip-now");
            _tipNext = TipLabel("tree-tip-next");
            _tipCost = TipLabel("tree-tip-cost");
            _tipHint = TipLabel("tree-tip-hint");
            _tip.style.display = DisplayStyle.None;
            Add(_tip);

            var help = new Label(Texts.L("Ziehen: verschieben · Mausrad: zoomen · Klick: kaufen · Shift+Klick: 10 Stufen · F: alles zeigen",
                                         "Drag: pan · Wheel: zoom · Click: buy · Shift+click: 10 levels · F: show all"));
            help.AddToClassList("tree-help");
            help.pickingMode = PickingMode.Ignore;
            Add(help);

            RegisterCallback<WheelEvent>(OnWheel);
            RegisterCallback<PointerDownEvent>(OnDown);
            RegisterCallback<PointerMoveEvent>(OnMove);
            RegisterCallback<PointerUpEvent>(OnUp);
            RegisterCallback<GeometryChangedEvent>(_ => { if (!_fitted && contentRect.width > 10) { Fit(); _fitted = true; } ApplyTransform(); });
        }

        Label TipLabel(string cls)
        {
            var l = new Label { pickingMode = PickingMode.Ignore };
            l.AddToClassList(cls);
            _tip.Add(l);
            return l;
        }

        // ------------------------------------------------------------------ layout
        void Layout()
        {
            var cfg = _eco.Cfg;
            var branches = cfg.branches;
            for (int b = 0; b < branches.Length; b++)
            {
                var bid = branches[b].id;
                var color = BranchColors.TryGetValue(bid, out var c) ? c : Cream;
                float ang = (-90f + b * 360f / branches.Length) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                var perp = new Vector2(-dir.y, dir.x);
                var defs = cfg.skills.Where(s => s.branch == bid).ToList();
                var map = defs.ToDictionary(s => s.id, s => new Node { Id = s.id, Branch = bid, Def = s, Color = color });
                // depth = steps from the branch start along "requires" inside this branch
                int Depth(Node n)
                {
                    int d = 0;
                    foreach (var r in n.Def.requires)
                        if (map.TryGetValue(r, out var p)) d = Math.Max(d, Depth(p) + 1);
                    return d;
                }
                foreach (var n in map.Values) n.Depth = Depth(n);
                int maxDepth = map.Values.Count == 0 ? 0 : map.Values.Max(n => n.Depth);
                for (int d = 0; d <= maxDepth; d++)
                {
                    // children stay next to their parent: sort by parent lateral, then config column
                    var row = map.Values.Where(n => n.Depth == d)
                        .OrderBy(n => n.Def.requires.Where(map.ContainsKey).Select(r => map[r].Lat).DefaultIfEmpty(0).Average())
                        .ThenBy(n => n.Def.col).ThenBy(n => n.Def.row).ToList();
                    for (int i = 0; i < row.Count; i++)
                    {
                        float lat = (i - (row.Count - 1) * 0.5f) * Lateral;
                        // a single child continues straight on from its parent
                        if (row.Count == 1)
                        {
                            var ps = row[i].Def.requires.Where(map.ContainsKey).ToList();
                            if (ps.Count > 0) lat = ps.Average(r => map[r].Lat);
                        }
                        row[i].Lat = lat;
                        float rad = FirstRing + d * RowStep;
                        row[i].Pos = dir * rad + perp * lat * (1f + d * 0.08f);
                    }
                }
                foreach (var n in map.Values)
                {
                    _nodes[n.Id] = n;
                }
            }
            foreach (var n in _nodes.Values)
            {
                bool any = false;
                foreach (var r in n.Def.requires)
                    if (_nodes.TryGetValue(r, out var p)) { _edges.Add((p, n)); any = true; }
                if (!any) _edges.Add((null, n));   // from the works in the middle
            }
        }

        void BuildNode(Node n)
        {
            var box = new VisualElement();
            box.AddToClassList("tree-node");
            box.style.position = Position.Absolute;
            box.style.left = n.Pos.x - NodeSize / 2;
            box.style.top = n.Pos.y - NodeSize / 2;
            box.style.width = NodeSize;
            box.style.height = NodeSize;
            n.View = new NodeView(this, n) { pickingMode = PickingMode.Ignore };
            n.View.style.position = Position.Absolute;
            n.View.style.left = 0; n.View.style.top = 0; n.View.style.right = 0; n.View.style.bottom = 0;
            box.Add(n.View);
            n.LevelLabel = new Label { pickingMode = PickingMode.Ignore };
            n.LevelLabel.AddToClassList("tree-node-level");
            box.Add(n.LevelLabel);
            n.Name = new Label(Texts.Name(n.Def)) { pickingMode = PickingMode.Ignore };
            n.Name.AddToClassList("tree-node-name");
            box.Add(n.Name);
            n.Cost = new Label { pickingMode = PickingMode.Ignore };
            n.Cost.AddToClassList("tree-node-cost");
            box.Add(n.Cost);
            box.RegisterCallback<PointerEnterEvent>(_ => { _hover = n; ShowTip(n); });
            box.RegisterCallback<PointerLeaveEvent>(_ => { if (_hover == n) { _hover = null; _tip.style.display = DisplayStyle.None; } });
            n.Box = box;
            _canvas.Add(box);
        }

        void BranchLabels()
        {
            var branches = _eco.Cfg.branches;
            for (int b = 0; b < branches.Length; b++)
            {
                float ang = (-90f + b * 360f / branches.Length) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                // along the spoke between the works and the first node, on a dark pill that covers the link
                var p = dir * (RootSize * 0.5f + (FirstRing - NodeSize * 0.5f - RootSize * 0.5f) * 0.5f);
                var l = new Label(Texts.Name(branches[b]).ToUpperInvariant()) { pickingMode = PickingMode.Ignore };
                l.AddToClassList("tree-branch-label");
                l.style.position = Position.Absolute;
                l.style.left = p.x;
                l.style.top = p.y;
                l.style.translate = new Translate(Length.Percent(-50), Length.Percent(-50));
                float deg = ang * Mathf.Rad2Deg;
                if (dir.x < -0.01f || (Mathf.Abs(dir.x) <= 0.01f && dir.y > 0)) deg += 180f;
                l.style.rotate = new Rotate(new Angle(deg, AngleUnit.Degree));
                var col = BranchColors.TryGetValue(branches[b].id, out var c) ? c : Cream;
                l.style.color = col;
                var edge = new Color(col.r, col.g, col.b, 0.45f);
                l.style.borderTopColor = edge; l.style.borderBottomColor = edge; l.style.borderLeftColor = edge; l.style.borderRightColor = edge;
                _canvas.Add(l);
            }
        }

        // ------------------------------------------------------------------ state + per-frame
        State StateOf(Node n)
        {
            int lv = _eco.S.Level(n.Id);
            if (lv >= n.Def.max) return State.Max;
            if (_eco.IsUnlocked(n.Id)) return _eco.CanBuy(n.Id) == BuyResult.Ok ? State.Affordable : State.Open;
            // locked: show it plainly if every requirement is at least visible, else fog
            foreach (var r in n.Def.requires)
                if (_nodes.TryGetValue(r, out var p) && !_eco.IsUnlocked(r) && _eco.S.Level(r) == 0) return State.Fog;
            return State.Locked;
        }

        public void Refresh()
        {
            int bought = 0, total = 0;
            foreach (var n in _nodes.Values)
            {
                n.Level = _eco.S.Level(n.Id);
                n.State = StateOf(n);
                total += n.Def.max;
                bought += n.Level;
                bool fog = n.State == State.Fog;
                bool soon = !Texts.IsActiveInSlice(n.Id);
                n.Name.text = fog ? "???" : Texts.Name(n.Def);
                n.LevelLabel.text = fog ? "" : $"{n.Level}/{n.Def.max}";
                n.LevelLabel.style.display = fog ? DisplayStyle.None : DisplayStyle.Flex;
                n.Cost.text = n.State switch
                {
                    State.Affordable => Texts.Money(_eco.NextCost(n.Id)),
                    State.Open => Texts.Money(_eco.NextCost(n.Id)),
                    _ => "",
                };
                n.Cost.style.display = n.Cost.text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                n.Box.EnableInClassList("affordable", n.State == State.Affordable);
                n.Box.EnableInClassList("open", n.State == State.Open);
                n.Box.EnableInClassList("max", n.State == State.Max);
                n.Box.EnableInClassList("locked", n.State == State.Locked);
                n.Box.EnableInClassList("fog", fog);
                n.Box.EnableInClassList("soon", soon);
                n.Cost.style.color = n.State == State.Affordable ? Gold : n.State == State.Max ? n.Color : new Color(0.95f, 0.55f, 0.45f);
            }
            _rootLabel.text = Texts.L($"AUSBAU  {bought} / {total} Stufen", $"UPGRADES  {bought} / {total} levels");
            _progressFill.style.width = Length.Percent(total > 0 ? 100f * bought / total : 0);
            if (_hover != null) ShowTip(_hover);
        }

        public void Tick(float dt)
        {
            _time += dt;
            foreach (var n in _nodes.Values)
            {
                float target = n == _hover ? 1f : 0f;
                n.Hover = Mathf.MoveTowards(n.Hover, target, dt * 8f);
                n.Pop = Mathf.Max(0, n.Pop - dt * 2.6f);
                float s = 1f + n.Hover * 0.08f + EaseOutBack(n.Pop) * 0.28f;
                n.Box.style.scale = new Scale(new Vector3(s, s, 1));
                n.View.MarkDirtyRepaint();   // pulse + ring
            }
            _root.MarkDirtyRepaint();
            _links.MarkDirtyRepaint();       // flowing dots
            for (int i = _sparks.Count - 1; i >= 0; i--)
            {
                var sp = _sparks[i];
                sp.Age += dt;
                sp.V *= 1f - dt * 2.2f;
                sp.P += sp.V * dt;
                float k = 1f - sp.Age / sp.Life;
                sp.E.style.left = sp.P.x - 4;
                sp.E.style.top = sp.P.y - 4;
                sp.E.style.opacity = k;
                sp.E.style.scale = new Scale(new Vector3(k, k, 1));
                if (sp.Age >= sp.Life) { sp.E.RemoveFromHierarchy(); _sparks.RemoveAt(i); }
            }
        }

        static float EaseOutBack(float t) => t <= 0 ? 0 : Mathf.Sin(t * Mathf.PI) * (1f + 0.4f * t);

        // ------------------------------------------------------------------ buying
        /// <summary>How a skill is bought (GameRoot: a BuySkill command through GameSession.Do). Null = directly.</summary>
        public Func<string, BuyResult> BuyAction;

        void Buy(Node n, bool many)
        {
            int count = many ? 10 : 1, bought = 0;
            BuyResult r = BuyResult.Ok;
            for (int i = 0; i < count; i++)
            {
                r = BuyAction != null ? BuyAction(n.Id) : _eco.Buy(n.Id);
                if (r != BuyResult.Ok) break;
                bought++;
            }
            if (bought > 0)
            {
                n.Pop = 1f;
                Burst(n.Pos, n.Color, 14 + bought * 2);
                // children that just opened up pop too
                foreach (var (a, b) in _edges)
                    if (a == n && b.Level == 0 && _eco.IsUnlocked(b.Id)) b.Pop = 0.7f;
            }
            else n.Pop = 0.25f;
            Clicked?.Invoke(n.Id, bought > 0 ? BuyResult.Ok : r);
            Refresh();
        }

        void Burst(Vector2 at, Color c, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float a = UnityEngine.Random.value * Mathf.PI * 2;
                var e = new VisualElement { pickingMode = PickingMode.Ignore };
                e.AddToClassList("tree-spark");
                e.style.backgroundColor = i % 3 == 0 ? Gold : c;
                _canvas.Add(e);
                _sparks.Add(new Spark
                {
                    E = e, P = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * NodeSize * 0.4f,
                    V = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * UnityEngine.Random.Range(120f, 340f),
                    Life = UnityEngine.Random.Range(0.45f, 0.8f),
                });
            }
        }

        // ------------------------------------------------------------------ info card
        void ShowTip(Node n)
        {
            if (n.State == State.Fog)
            {
                _tip.style.display = DisplayStyle.Flex;
                _tipBranch.text = BranchName(n.Branch);
                _tipTitle.text = Texts.L("Unbekannt", "Unknown");
                _tipLevel.text = "";
                _tipNow.text = Texts.L("Erst die Fähigkeiten davor freischalten.", "Unlock the skills before it first.");
                _tipNext.text = _tipCost.text = _tipHint.text = "";
            }
            else
            {
                _tip.style.display = DisplayStyle.Flex;
                _tipBranch.text = BranchName(n.Branch);
                _tipTitle.text = Texts.Name(n.Def);
                _tipLevel.text = Texts.L($"Stufe {n.Level} von {n.Def.max}", $"Level {n.Level} of {n.Def.max}");
                _tipNow.text = n.Level > 0 ? Texts.L("Jetzt: ", "Now: ") + Texts.Effect(_eco.Cfg, n.Id, n.Level) : "";
                _tipNext.text = n.State == State.Max ? Texts.L("Voll ausgebaut", "Fully upgraded")
                    : (n.Level > 0 ? Texts.L("Nächste: ", "Next: ") : "") + Texts.Effect(_eco.Cfg, n.Id, n.Level + 1);
                if (n.State == State.Locked && n.Def.planned)
                    _tipCost.text = Texts.L("In Arbeit · noch nicht kaufbar", "In the works · not for sale yet");
                else if (n.State == State.Locked)
                    _tipCost.text = Texts.L("Braucht ", "Needs ") + string.Join(", ", n.Def.requires.Select(r => Texts.Name(_eco.Cfg.Skill(r))));
                else if (n.State == State.Max) _tipCost.text = "";
                else _tipCost.text = Texts.Money(_eco.NextCost(n.Id)) + (n.State == State.Affordable ? "" : Texts.L("  · noch zu teuer", "  · not enough cash"));
                _tipHint.text = !Texts.IsActiveInSlice(n.Id) ? Texts.L("Wirkt erst in einem späteren Ausbau", "Takes effect in a later update")
                    : n.State == State.Affordable ? Texts.L("Klick: kaufen · Shift+Klick: bis zu 10", "Click: buy · Shift+click: up to 10") : "";
            }
            _tipBranch.style.color = n.Color;
            _tip.style.borderLeftColor = n.Color;
            // beside the node, kept on screen
            var wb = n.Box.worldBound;
            var local = this.WorldToLocal(new Vector2(wb.xMax + 14, wb.yMin - 6));
            float w = 320, h = 190;
            if (local.x + w > contentRect.width - 10) local.x = this.WorldToLocal(new Vector2(wb.xMin - 14 - w, 0)).x;
            local.y = Mathf.Clamp(local.y, 10, Mathf.Max(10, contentRect.height - h - 10));
            _tip.style.left = local.x;
            _tip.style.top = local.y;
        }

        string BranchName(string id)
        {
            foreach (var b in _eco.Cfg.branches) if (b.id == id) return Texts.Name(b).ToUpperInvariant();
            return id;
        }

        // ------------------------------------------------------------------ pan + zoom
        public void Fit()
        {
            if (_nodes.Count == 0 || contentRect.width < 10) return;
            Vector2 mn = new Vector2(-RootSize, -RootSize), mx = -mn;
            foreach (var n in _nodes.Values) { mn = Vector2.Min(mn, n.Pos); mx = Vector2.Max(mx, n.Pos); }
            mn -= new Vector2(110, 70); mx += new Vector2(110, 110);   // names under the nodes
            var size = mx - mn;
            _zoom = Mathf.Clamp(Mathf.Min(contentRect.width / size.x, contentRect.height / size.y), 0.25f, 1f);
            _pan = -(mn + mx) * 0.5f * _zoom;
            ApplyTransform();
        }

        /// <summary>Zooms in on the area the player can buy in now (opening view).</summary>
        public void FocusFrontier()
        {
            if (contentRect.width < 10) return;
            var pts = _nodes.Values.Where(n => n.State == State.Affordable || n.State == State.Open).Select(n => n.Pos).ToList();
            if (pts.Count == 0) { Fit(); return; }
            var c = new Vector2(pts.Average(p => p.x), pts.Average(p => p.y)) * 0.5f;   // halfway to the works: keeps the middle in view
            _zoom = 0.62f;
            _pan = -c * _zoom;
            ApplyTransform();
        }

        void ApplyTransform()
        {
            var origin = new Vector2(contentRect.width * 0.5f, contentRect.height * 0.5f) + _pan;
            _canvas.style.translate = new Translate(origin.x, origin.y);
            _canvas.style.scale = new Scale(new Vector3(_zoom, _zoom, 1));
            float nameOpacity = Mathf.Clamp01((_zoom - 0.38f) / 0.18f);
            foreach (var n in _nodes.Values) n.Name.style.opacity = nameOpacity;
        }

        void OnWheel(WheelEvent e)
        {
            var mouse = e.localMousePosition;
            var origin = new Vector2(contentRect.width * 0.5f, contentRect.height * 0.5f) + _pan;
            var canvasPt = (mouse - origin) / _zoom;
            _zoom = Mathf.Clamp(_zoom * Mathf.Exp(-e.delta.y * 0.06f), 0.3f, 1.8f);
            origin = mouse - canvasPt * _zoom;
            _pan = origin - new Vector2(contentRect.width * 0.5f, contentRect.height * 0.5f);
            ApplyTransform();
            if (_hover != null) ShowTip(_hover);
            e.StopPropagation();
        }

        void OnDown(PointerDownEvent e)
        {
            if (e.button != 0 && e.button != 1) return;
            _down = true;
            _dragging = false;
            _downPos = _lastPos = e.position;
        }

        void OnMove(PointerMoveEvent e)
        {
            if (!_down) return;
            Vector2 p = e.position;
            if (!_dragging && (p - _downPos).sqrMagnitude > 36f)
            {
                _dragging = true;
                this.CapturePointer(e.pointerId);
                _tip.style.display = DisplayStyle.None;
            }
            if (_dragging)
            {
                _pan += p - _lastPos;
                ApplyTransform();
            }
            _lastPos = p;
        }

        void OnUp(PointerUpEvent e)
        {
            if (!_down) return;
            _down = false;
            if (_dragging)
            {
                _dragging = false;
                if (this.HasPointerCapture(e.pointerId)) this.ReleasePointer(e.pointerId);
                return;
            }
            if (_hover != null && e.button == 0 && _hover.State != State.Fog) Buy(_hover, e.shiftKey);
        }

        /// <summary>Test hook: show the info card of a node as if the mouse were over it.</summary>
        public void TestHover(string id)
        {
            if (!_nodes.TryGetValue(id, out var n)) return;
            _hover = n;
            Refresh();
            ShowTip(n);
        }

        /// <summary>Keyboard: F fits the whole tree.</summary>
        public void Key(KeyCode k)
        {
            if (k == KeyCode.F) Fit();
        }

        // ------------------------------------------------------------------ drawing
        void DrawLinks(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            // blueprint grid + rings around the works
            p.lineWidth = 1.2f;
            p.strokeColor = new Color(1f, 1f, 1f, 0.035f);
            for (int i = -40; i <= 40; i++)
            {
                p.BeginPath(); p.MoveTo(new Vector2(i * 100, -4000)); p.LineTo(new Vector2(i * 100, 4000)); p.Stroke();
                p.BeginPath(); p.MoveTo(new Vector2(-4000, i * 100)); p.LineTo(new Vector2(4000, i * 100)); p.Stroke();
            }
            p.strokeColor = new Color(1f, 0.85f, 0.5f, 0.05f);
            p.lineWidth = 2f;
            for (int r = 0; r < 8; r++)
            {
                p.BeginPath(); p.Arc(Vector2.zero, FirstRing + r * RowStep, 0, 360); p.ClosePath(); p.Stroke();
            }

            foreach (var (a, b) in _edges)
            {
                var from = a == null ? Vector2.zero : a.Pos;
                var to = b.Pos;
                var d = (to - from).normalized;
                float r0 = a == null ? RootSize * 0.5f : NodeSize * 0.5f;
                var s = from + d * r0;
                var t = to - d * NodeSize * 0.5f;
                bool lit = a == null ? b.Level > 0 : a.Level > 0 && b.Level > 0;
                bool ready = a == null || a.Level > 0;       // b can be bought (or soon)
                if (b.State == State.Fog)
                {
                    Dashed(p, s, t, new Color(1, 1, 1, 0.12f), 3f);
                    continue;
                }
                if (lit)
                {
                    p.lineCap = LineCap.Round;
                    p.strokeColor = new Color(b.Color.r, b.Color.g, b.Color.b, 0.18f);
                    p.lineWidth = 16f;
                    p.BeginPath(); p.MoveTo(s); p.LineTo(t); p.Stroke();
                    p.strokeColor = b.Color;
                    p.lineWidth = 5f;
                    p.BeginPath(); p.MoveTo(s); p.LineTo(t); p.Stroke();
                    // energy flowing outwards
                    float len = (t - s).magnitude;
                    p.fillColor = new Color(1f, 0.97f, 0.85f, 0.9f);
                    for (float u = (_time * 70f) % 46f; u < len; u += 46f)
                    {
                        p.BeginPath(); p.Arc(s + d * u, 3.2f, 0, 360); p.ClosePath(); p.Fill();
                    }
                }
                else if (ready)
                {
                    p.lineCap = LineCap.Round;
                    float pulse = b.State == State.Affordable ? 0.55f + 0.35f * Mathf.Sin(_time * 4f) : 0.35f;
                    p.strokeColor = new Color(b.Color.r, b.Color.g, b.Color.b, pulse);
                    p.lineWidth = 4f;
                    p.BeginPath(); p.MoveTo(s); p.LineTo(t); p.Stroke();
                }
                else Dashed(p, s, t, new Color(1, 1, 1, 0.22f), 3f);
            }
        }

        static void Dashed(Painter2D p, Vector2 a, Vector2 b, Color c, float w)
        {
            p.strokeColor = c;
            p.lineWidth = w;
            p.lineCap = LineCap.Round;
            float len = (b - a).magnitude;
            var d = (b - a) / Mathf.Max(0.001f, len);
            for (float u = 0; u < len; u += 16f)
            {
                p.BeginPath(); p.MoveTo(a + d * u); p.LineTo(a + d * Mathf.Min(len, u + 7f)); p.Stroke();
            }
        }

        /// <summary>Draws one node: glow, disc, level ring, glyph (or the works in the middle when Node is null).</summary>
        sealed class NodeView : VisualElement
        {
            readonly SkillTreeView _tree;
            readonly Node _n;

            public NodeView(SkillTreeView tree, Node n)
            {
                _tree = tree;
                _n = n;
                generateVisualContent += Draw;
            }

            void Draw(MeshGenerationContext ctx)
            {
                var p = ctx.painter2D;
                float w = contentRect.width;
                var c = new Vector2(w * 0.5f, contentRect.height * 0.5f);
                float R = w * 0.5f;
                float t = _tree._time;
                if (_n == null)
                {
                    // the works: gold medallion with slow rotating ticks
                    p.fillColor = new Color(1f, 0.8f, 0.3f, 0.12f + 0.05f * Mathf.Sin(t * 2f));
                    p.BeginPath(); p.Arc(c, R + 10, 0, 360); p.ClosePath(); p.Fill();
                    p.fillColor = Ink;
                    p.BeginPath(); p.Arc(c, R - 2, 0, 360); p.ClosePath(); p.Fill();
                    p.strokeColor = Gold; p.lineWidth = 5;
                    p.BeginPath(); p.Arc(c, R - 4, 0, 360); p.ClosePath(); p.Stroke();
                    p.lineWidth = 3; p.lineCap = LineCap.Round;
                    for (int i = 0; i < 24; i++)
                    {
                        float a = i * Mathf.PI / 12f + t * 0.15f;
                        var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        p.strokeColor = new Color(1f, 0.82f, 0.3f, i % 2 == 0 ? 0.9f : 0.35f);
                        p.BeginPath(); p.MoveTo(c + dir * (R - 16)); p.LineTo(c + dir * (R - 10)); p.Stroke();
                    }
                    SkillGlyphs.Draw(p, "root", c.x - R * 0.45f, c.y - R * 0.5f, R * 0.9f, Gold);
                    return;
                }

                var col = _n.Color;
                var st = _n.State;
                if (st == State.Fog)
                {
                    float rf = R * 0.62f;
                    p.fillColor = new Color(0.1f, 0.1f, 0.12f, 0.9f);
                    p.BeginPath(); p.Arc(c, rf, 0, 360); p.ClosePath(); p.Fill();
                    p.strokeColor = new Color(1, 1, 1, 0.16f); p.lineWidth = 2;
                    p.BeginPath(); p.Arc(c, rf, 0, 360); p.ClosePath(); p.Stroke();
                    SkillGlyphs.Draw(p, "unknown", c.x - rf * 0.6f, c.y - rf * 0.6f, rf * 1.2f, Fog);
                    return;
                }

                // glow
                if (st == State.Affordable)
                {
                    float k = 0.5f + 0.5f * Mathf.Sin(t * 4f);
                    p.fillColor = new Color(col.r, col.g, col.b, 0.14f + 0.16f * k);
                    p.BeginPath(); p.Arc(c, R + 8 + 6 * k, 0, 360); p.ClosePath(); p.Fill();
                }
                else if (st == State.Max)
                {
                    p.fillColor = new Color(col.r, col.g, col.b, 0.16f);
                    p.BeginPath(); p.Arc(c, R + 7, 0, 360); p.ClosePath(); p.Fill();
                }
                // disc
                p.fillColor = st == State.Max ? Color.Lerp(Ink, col, 0.35f) : st == State.Locked ? new Color(0.1f, 0.1f, 0.115f) : Disc;
                p.BeginPath(); p.Arc(c, R - 3, 0, 360); p.ClosePath(); p.Fill();
                // level ring: track + progress
                p.lineCap = LineCap.Butt;
                p.lineWidth = 6;
                p.strokeColor = new Color(1, 1, 1, st == State.Locked ? 0.06f : 0.12f);
                p.BeginPath(); p.Arc(c, R - 4, 0, 360); p.ClosePath(); p.Stroke();
                float frac = _n.Def.max > 0 ? _n.Level / (float)_n.Def.max : 0;
                if (frac > 0)
                {
                    p.strokeColor = col;
                    p.BeginPath(); p.Arc(c, R - 4, -90, -90 + 360 * frac); p.Stroke();
                }
                // level ticks for small max values
                if (_n.Def.max > 1 && _n.Def.max <= 12)
                {
                    p.strokeColor = Ink; p.lineWidth = 2;
                    for (int i = 0; i < _n.Def.max; i++)
                    {
                        float a = (-90 + 360f * i / _n.Def.max) * Mathf.Deg2Rad;
                        var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        p.BeginPath(); p.MoveTo(c + dir * (R - 8)); p.LineTo(c + dir * (R)); p.Stroke();
                    }
                }
                // glyph
                var gc = st == State.Locked ? new Color(0.45f, 0.45f, 0.48f) : st == State.Max ? Cream : st == State.Affordable ? Color.Lerp(Cream, col, 0.25f) : new Color(0.8f, 0.79f, 0.75f);
                float gs = R * 0.95f;
                SkillGlyphs.Draw(p, SkillGlyphs.For(_n.Id), c.x - gs * 0.5f, c.y - gs * 0.5f, gs, gc);
                if (st == State.Locked)
                {
                    // small lock badge
                    var lb = c + new Vector2(R * 0.62f, R * 0.62f);
                    p.fillColor = Ink;
                    p.BeginPath(); p.Arc(lb, 13, 0, 360); p.ClosePath(); p.Fill();
                    SkillGlyphs.Draw(p, "lock", lb.x - 10, lb.y - 10, 20, new Color(0.75f, 0.73f, 0.7f));
                }
                if (st == State.Max)
                {
                    var mb = c + new Vector2(R * 0.62f, -R * 0.62f);
                    p.fillColor = Gold;
                    p.BeginPath(); p.Arc(mb, 12, 0, 360); p.ClosePath(); p.Fill();
                    p.strokeColor = Ink; p.lineWidth = 3; p.lineCap = LineCap.Round;
                    p.BeginPath(); p.MoveTo(mb + new Vector2(-5, 0)); p.LineTo(mb + new Vector2(-1, 4)); p.LineTo(mb + new Vector2(6, -4)); p.Stroke();
                }
            }
        }
    }
}
