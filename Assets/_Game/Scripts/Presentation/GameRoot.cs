using System;
using System.Collections.Generic;
using System.IO;
using KW.Core;
using KW.Core.Config;
using KW.Core.Economy;
using KW.Core.Save;
using KW.Core.World;
using KW.Presentation.Audio;
using KW.Presentation.Feedback;
using KW.Presentation.Player;
using KW.Presentation.UI;
using KW.Presentation.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

namespace KW.Presentation
{
    /// <summary>
    /// Wires the pure-C# game (KW.Core) to Unity: world generation, terrain, player, tools, silo, shop, HUD, sound, saving.
    /// The scene only contains the static set dressing (built by KW.EditorTools.SliceBuilder) and this component.
    /// </summary>
    public sealed class GameRoot : MonoBehaviour
    {
        [Header("Data")] public TextAsset EconomyJson;
        [Header("Materials")] public Material GravelMat;
        public Material PebbleMat, CoinMat, DustMat;
        [Header("View model")] public GameObject ArmPrefab;
        public GameObject FillPrefab;
        public GameObject[] ShovelPrefabs, BucketPrefabs;
        public Material[] ViewMaterials;     // matched by name to the Blender material names (prefix "M_VM_" stripped)
        [Header("Meshes")] public Mesh[] PebbleMeshes;
        public Material[] ScatterMats;
        [Header("UI")] public UIDocument Ui;
        public StyleSheet HudSheet;
        [Header("Scene")] public Transform Silo;
        public Transform SiteContainer;
        public Transform SiloChute;

        public static bool SavesDisabled;
        public static GameRoot Instance { get; private set; }

        public GameSession Session { get; private set; }
        public FirstPersonController Player { get; private set; }
        public TerrainView Terrain { get; private set; }
        public Hud Hud { get; private set; }
        public ShopPanel Shop { get; private set; }
        public float WorldGenSeconds { get; private set; }
        public PebbleScatter Scatter { get; private set; }

        EconomyConfig _cfg;
        ToolView _tool;
        SoundKit _snd;
        Fx _fx;
        Camera _cam;
        float _digCd, _saveTimer, _slideFxBudget, _slideNear, _moneyHold;
        readonly Queue<(float t, double v)> _earnLog = new Queue<(float, double)>();
        string SavePath => Path.Combine(Application.persistentDataPath, "kieselwerk_save.json");

        void Awake()
        {
            Instance = this;
            if (Application.isBatchMode) { SavesDisabled = true; AudioListener.volume = 0f; }   // batch/test runs must never make noise
            _cfg = JsonUtility.FromJson<EconomyConfig>(EconomyJson.text);
            var problems = _cfg.Validate();
            if (problems.Count > 0) Debug.LogError("[KW] economy.json: " + string.Join("; ", problems));

            var sw = System.Diagnostics.Stopwatch.StartNew();
            Session = new GameSession(_cfg, new WorldSettings());
            WorldGenSeconds = (float)sw.Elapsed.TotalSeconds;
            Load();

            Terrain = new GameObject("Terrain").AddComponent<TerrainView>();
            Terrain.transform.SetParent(transform, false);
            Terrain.Init(Session.Field, GravelMat);

            BuildPlayer();
            if (ScatterMats != null && ScatterMats.Length > 0)
            {
                Scatter = new GameObject("PebbleScatter").AddComponent<PebbleScatter>();
                Scatter.transform.SetParent(transform, false);
                Scatter.Meshes = PebbleMeshes.Length > 6 ? new[] { PebbleMeshes[0], PebbleMeshes[2], PebbleMeshes[5], PebbleMeshes[9], PebbleMeshes[12], PebbleMeshes[15] } : PebbleMeshes;
                Scatter.Materials = ScatterMats;
                Scatter.Init(Session.Field, Player.transform);
            }
            _snd = SoundKit.Create(transform);
            _fx = Fx.Create(transform, PebbleMeshes, PebbleMat, CoinMat, DustMat);
            Hud = new Hud(Ui, HudSheet);
            Shop = new ShopPanel(Ui.rootVisualElement, Session.Economy);
            Shop.Clicked += OnShopClicked;
            Session.Slide.Slid += OnSlid;
            Session.Economy.SkillBought += (id, lv) => { _tool.SetTools(State.Level("shov"), State.Level("bin")); Save(); };
            Hud.SnapMoney();
            Debug.Log($"[KW] world generated in {WorldGenSeconds:0.00}s, {Session.Field.Total} pebbles, save={(SavesDisabled ? "off" : SavePath)}");
        }

        GameState State => Session.State;

        void BuildPlayer()
        {
            var p = new GameObject("Player");
            p.transform.SetParent(transform, false);
            var cc = p.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0, 0.9f, 0);
            cc.stepOffset = 0.45f;
            cc.slopeLimit = 50f;
            var head = new GameObject("Head").transform;
            head.SetParent(p.transform, false);
            head.localPosition = new Vector3(0, 1.62f, 0);
            _cam = Camera.main;
            if (_cam == null) _cam = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            _cam.transform.SetParent(head, false);
            _cam.transform.localPosition = Vector3.zero;
            _cam.transform.localRotation = Quaternion.identity;
            _cam.nearClipPlane = 0.05f;
            _cam.farClipPlane = 2500f;
            Player = p.AddComponent<FirstPersonController>();
            Player.Cam = _cam;
            Player.Head = head;
            var eco = Session.Economy;
            Player.WalkSpeed = () => eco.WalkSpeed;
            Player.SprintSpeed = () => eco.SprintSpeed;
            Player.JumpVelocity = () => eco.JumpVelocity;
            float y = Session.Field.SampleHeight(State.playerX, State.playerZ) + 0.2f;
            Player.Teleport(new Vector3(State.playerX, Mathf.Max(y, State.playerY), State.playerZ), State.playerYaw, State.playerPitch);

            _tool = new GameObject("ToolView").AddComponent<ToolView>();
            _tool.ArmPrefab = ArmPrefab; _tool.FillPrefab = FillPrefab;
            _tool.ShovelPrefabs = ShovelPrefabs; _tool.BucketPrefabs = BucketPrefabs;
            foreach (var m in ViewMaterials) if (m != null) _tool.Materials[m.name.Replace("M_VM_", "")] = m;
            _tool.Init(_cam.transform);
            _tool.SetTools(State.Level("shov"), State.Level("bin"));
        }

        // ------------------------------------------------------------------ frame
        void Update()
        {
            float dt = Time.deltaTime;
            State.stats.playSeconds += dt;
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;

            // menus / cursor
            bool toggleShop = (kb != null && kb.tKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame);
            bool esc = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);
            if (toggleShop) ToggleShop();
            if (esc)
            {
                if (Shop.IsOpen) ToggleShop();
                else { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            }
            if (!Shop.IsOpen && Cursor.lockState != CursorLockMode.Locked && mouse != null && mouse.leftButton.wasPressedThisFrame && !Application.isBatchMode)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            bool playing = !Shop.IsOpen;
            Player.InputEnabled = playing;

            // aim
            var ray = new Ray(_cam.transform.position, _cam.transform.forward);
            bool aimHit = Terrain.Raycast(ray, Session.Economy.Reach, out var hit);
            int aimCell = aimHit ? Session.Field.CellAt(hit.x, hit.z) : -1;
            bool onGravel = aimHit && HasGravelNear(hit);
            Hud.SetTargeting(onGravel && playing);

            // dig
            _digCd -= dt;
            bool digHeld = playing && ((mouse != null && mouse.leftButton.isPressed && Cursor.lockState == CursorLockMode.Locked)
                                       || (pad != null && pad.rightTrigger.isPressed));
            if (digHeld && _digCd <= 0)
            {
                _digCd = Session.Economy.DigCooldown;
                Dig(aimHit, hit, aimCell);
            }

            // interact
            string near = NearInteractable();
            bool use = playing && ((kb != null && kb.eKey.wasPressedThisFrame) || (pad != null && pad.buttonWest.wasPressedThisFrame));
            if (near == "silo")
            {
                Hud.SetPrompt(State.bag > 0 ? "Am Silo verkaufen" : "Eimer ist leer", State.bag > 0 ? Texts.Money(Session.Economy.BagValue) : "");
                if (use) Sell();
            }
            else if (near == "container")
            {
                Hud.SetPrompt("Baucontainer öffnen", "");
                if (use) ToggleShop();
            }
            else Hud.SetPrompt(null, null);

            // slides: budget per frame keeps the frame time flat even during big avalanches
            _slideFxBudget = 30;
            _slideNear = 0;
            Session.Slide.Step(1500);
            _snd.SetSlide(_slideNear / 60f);
            if (_slideNear > 150) Player.Shake = Mathf.Max(Player.Shake, Mathf.Min(0.08f, _slideNear / 6000f));

            // HUD
            float now = Time.time;
            while (_earnLog.Count > 0 && now - _earnLog.Peek().t > 60) _earnLog.Dequeue();
            double perMin = 0;
            foreach (var e in _earnLog) perMin += e.v;
            _moneyHold -= dt;
            if (_moneyHold <= 0) Hud.SetMoney(State.money, perMin / 60.0);
            Hud.SetBag(Texts.Name(Session.Economy.Container), State.bag, Session.Economy.Capacity, Texts.Name(Session.Economy.Shovel));
            Hud.SetMountain(Session.Field.Total, Session.Removed);
            UpdateGoal();
            UpdateHint();
            Hud.Tick(dt);
            if (Shop.IsOpen) Shop.Refresh();

            _tool.SetTools(State.Level("shov"), State.Level("bin"));
            _tool.SetFill(Session.Economy.Capacity > 0 ? State.bag / (float)Session.Economy.Capacity : 0);
            _tool.Tick(dt, Player.BobPhase, Player.IsMoving);

            _saveTimer += dt;
            if (_saveTimer > 30) Save();
        }

        bool HasGravelNear(Vector3 p)
        {
            var f = Session.Field;
            int r = Mathf.CeilToInt(Session.Economy.DigRadius);
            for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int q = f.CellAt(p.x + dx, p.z + dz);
                    if (q >= 0 && f.Count(q) > 0) return true;
                }
            return false;
        }

        void Dig(bool aimHit, Vector3 hit, int cell)
        {
            if (!aimHit) return;
            var eco = Session.Economy;
            if (eco.BagFull)
            {
                Hud.Toast($"{Texts.Name(eco.Container)} ist voll · ab zum Silo (E)");
                _snd.Play(_snd.Denied, 0.35f);
                return;
            }
            _tool.Swing();
            int got = Session.Scoop(hit.x, hit.z);
            if (got <= 0)
            {
                _snd.PlayAny(_snd.Pebble, 0.25f);
                _fx.Dust(hit + Vector3.up * 0.1f, 0.4f, new Color(0.9f, 0.85f, 0.75f, 0.5f), 2);
                return;
            }
            Terrain.MarkDug(cell);
            Scatter?.MarkDirty();
            float big = Mathf.Log10(1 + got);
            _snd.PlayAny(_snd.Crunch, 0.55f + 0.15f * big);
            _snd.PlayAny(_snd.Pebble, 0.35f);
            _fx.PebbleBurst(hit, Mathf.Clamp(2 + Mathf.RoundToInt(big * 5), 2, 16), Session.Economy.DigRadius, new Color(0.78f, 0.72f, 0.64f));
            _fx.Dust(hit + Vector3.up * 0.2f, 0.7f + Session.Economy.DigRadius * 0.6f, new Color(0.88f, 0.8f, 0.66f, 0.55f), 3 + Mathf.RoundToInt(big * 2));
            // a few pebbles fly into the bucket
            var bucket = _cam.transform.TransformPoint(new Vector3(-0.36f, -0.5f, 0.62f));
            for (int i = 0; i < Mathf.Min(5, got); i++)
                _fx.Fly(hit + UnityEngine.Random.insideUnitSphere * 0.2f, bucket, 0.32f + i * 0.03f, 0.5f, i * 0.03f, 0.55f);
            Player.Shake = Mathf.Max(Player.Shake, 0.015f + big * 0.012f);
            Hud.Popup("+" + Texts.Count(got), new Vector2(0.53f, 0.52f));
            if (eco.BagFull) Hud.Toast($"{Texts.Name(eco.Container)} voll! Am Silo mit E verkaufen", true, 2.4f);
        }

        string NearInteractable()
        {
            var p = Player.transform.position;
            if (Silo != null && Flat(p, Silo.position) < 6f) return "silo";
            if (SiteContainer != null && Flat(p, SiteContainer.position) < 5.6f) return "container";
            return null;
        }

        static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        void Sell()
        {
            var eco = Session.Economy;
            if (State.bag <= 0)
            {
                Hud.Toast("Der Eimer ist leer · erst Kies graben");
                _snd.Play(_snd.Denied, 0.35f);
                return;
            }
            int n = State.bag;
            double v = eco.SellBag();
            _earnLog.Enqueue((Time.time, v));
            _tool.Pour();
            var target = SiloChute != null ? SiloChute.position : Silo.position + Vector3.up * 1.5f;
            var from = _cam.transform.TransformPoint(new Vector3(-0.3f, -0.4f, 0.7f));
            int k = Mathf.Clamp(5 + Mathf.CeilToInt(Mathf.Log(1 + n, 2) * 2.4f), 5, 34);
            _moneyHold = 0.5f + k * 0.03f;
            _snd.Play(_snd.Pour, 0.7f);
            for (int i = 0; i < k; i++)
            {
                bool last = i == k - 1;
                _fx.Fly(from + UnityEngine.Random.insideUnitSphere * 0.15f, target + UnityEngine.Random.insideUnitSphere * 0.3f,
                    0.55f + UnityEngine.Random.value * 0.15f, 1.6f, i * 0.03f, 0.6f, last ? (Action)(() => SellLanded(target, v)) : null);
            }
            Save();
        }

        void SellLanded(Vector3 at, double v)
        {
            _snd.Play(_snd.SiloRumble, 0.5f);
            int coins = Mathf.Clamp(6 + Mathf.RoundToInt(Mathf.Log(1 + (float)v * 20, 2) * 3), 6, 60);
            _fx.CoinBurst(at + Vector3.up * 0.4f, coins);
            _fx.Dust(at, 1.6f, new Color(0.85f, 0.8f, 0.7f, 0.6f), 6);
            for (int i = 0; i < 6; i++) _snd.Play(_snd.Coin[i % _snd.Coin.Length], 0.45f, 1f + i * 0.04f, i * 0.05f);
            _snd.Play(_snd.Buy, 0.25f, 1f, 0.12f);
            var sp = _cam.WorldToViewportPoint(at + Vector3.up * 1.5f);
            Hud.Popup("+" + Texts.Money(v), sp.z > 0 ? new Vector2(sp.x, sp.y) : new Vector2(0.5f, 0.6f), true);
            Hud.SetMoney(State.money, 0);
            Hud.PulseMoney();
            Player.Shake = Mathf.Max(Player.Shake, 0.03f);
            _moneyHold = 0;
        }

        void ToggleShop()
        {
            if (Shop.IsOpen)
            {
                Shop.Close();
                if (!Application.isBatchMode) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
                _snd.Play(_snd.Click, 0.4f, 0.8f);
            }
            else
            {
                Shop.Open();
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                _snd.Play(_snd.Click, 0.4f);
            }
        }

        void OnShopClicked(string id, BuyResult r)
        {
            if (r == BuyResult.Ok)
            {
                _snd.Play(_snd.Buy, 0.6f);
                Hud.SetMoney(State.money, 0);
                Hud.SnapMoney();
                Hud.Toast($"{Texts.Name(_cfg.Skill(id))} · Stufe {State.Level(id)}", true);
            }
            else
            {
                _snd.Play(_snd.Denied, 0.4f);
                Hud.Toast(r == BuyResult.TooExpensive ? "Noch zu teuer" : r == BuyResult.Locked ? "Erst die Fähigkeit darüber kaufen" : "Schon ausgebaut");
            }
        }

        void OnSlid(int from, int to, int n)
        {
            var f = Session.Field;
            var a = new Vector3(f.CellX(from), f.CellHeight(from), f.CellZ(from));
            float d = Vector3.Distance(a, Player.transform.position);
            if (d > 45) return;
            _slideNear += n * Mathf.Clamp01(1.3f - d / 40f);
            if (_slideFxBudget <= 0) return;
            _slideFxBudget -= 1;
            if (d < 22) Scatter?.MarkDirty();
            var b = new Vector3(f.CellX(to), f.CellHeight(to), f.CellZ(to));
            // rolling pebbles: emitted with velocity down the slope
            _fx.PebbleBurst(a + Vector3.up * 0.1f, Mathf.Min(3, 1 + n / 8), 0.6f, new Color(0.78f, 0.72f, 0.64f));
            if (UnityEngine.Random.value < 0.25f) _fx.Dust((a + b) * 0.5f + Vector3.up * 0.2f, 0.9f, new Color(0.88f, 0.8f, 0.66f, 0.45f), 1);
        }

        void UpdateGoal()
        {
            if (State.goal >= Goals.All.Length) { Hud.SetGoal(null, null, null, 0, false); return; }
            var g = Goals.All[State.goal];
            float p = Mathf.Clamp01(g.Progress(State));
            Hud.SetGoal($"Auftrag {State.goal + 1} von {Goals.All.Length} · Belohnung {Texts.Money(g.Reward)}", g.Title, g.Hint, p, p >= 1);
            if (p >= 1)
            {
                State.money += g.Reward;
                State.stats.earned += g.Reward;
                State.goal++;
                Hud.Toast($"Auftrag erledigt · +{Texts.Money(g.Reward)}", true, 2.4f);
                _snd.Play(_snd.Buy, 0.5f, 1.12f);
                Hud.PulseMoney();
            }
        }

        void UpdateHint()
        {
            string id = Session.Economy.CheapestAvailable();
            if (id != null && Session.Economy.CanBuy(id) == BuyResult.Ok && !Shop.IsOpen)
                Hud.SetHint($"Genug Geld für: {Texts.Name(_cfg.Skill(id))} ({Texts.Money(Session.Economy.NextCost(id))}) · T");
            else Hud.SetHint(null);
        }

        // ------------------------------------------------------------------ saving
        void Load()
        {
            if (SavesDisabled || !File.Exists(SavePath)) return;
            try
            {
                var file = JsonUtility.FromJson<SaveFile>(File.ReadAllText(SavePath));
                var state = SaveSystem.Restore(file, Session.Field);
                CopyState(state, Session.State);
                Session.Slide.SettleAll(50);
                Debug.Log("[KW] save loaded " + file.savedAtUtc);
            }
            catch (Exception e)
            {
                var bad = SavePath + ".damaged-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                File.Move(SavePath, bad);
                Debug.LogWarning("[KW] save damaged, moved to " + bad + ": " + e.Message);
            }
        }

        static void CopyState(GameState from, GameState to)
        {
            // keep the same instance (EconomyRules holds a reference to it)
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(from), to);
        }

        public void Save()
        {
            _saveTimer = 0;
            if (SavesDisabled || Session == null) return;
            var p = Player.transform.position;
            State.playerX = p.x; State.playerY = p.y; State.playerZ = p.z;
            State.playerYaw = Player.Yaw; State.playerPitch = Player.Pitch;
            var json = JsonUtility.ToJson(SaveSystem.Capture(State, Session.Field, DateTime.UtcNow));
            var tmp = SavePath + ".tmp";
            File.WriteAllText(tmp, json);
            if (File.Exists(SavePath)) File.Replace(tmp, SavePath, SavePath + ".bak");
            else File.Move(tmp, SavePath);
        }

        void OnApplicationQuit() => Save();

        // ------------------------------------------------------------------ test hooks
        public void TestScoopAt(Vector3 p) => Dig(true, p, Session.Field.CellAt(p.x, p.z));
        public void TestSell() => Sell();
    }
}
