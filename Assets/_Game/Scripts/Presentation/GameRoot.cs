using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
        public Material VolumeMat, MoteMat;                          // hall air: sun shafts + dust motes (HallAtmosphere)
        public Material ArcMat;                                      // aim arc of a stone throw (plan 18)
        [Header("View model")] public GameObject ArmPrefab;
        public GameObject FillPrefab;
        public GameObject[] ShovelPrefabs, BucketPrefabs;
        public Material[] ViewMaterials;     // matched by name to the Blender material names (prefix "M_VM_" stripped)
        [Header("Meshes")] public Mesh[] PebbleMeshes;
        public Mesh[] PebbleMeshesLow;                               // same shapes, 80 triangles (PebblesLow.fbx)
        public Mesh[] SortMeshes, SortMeshesLow;                     // rare sorts in the loose bed (PebblesHero.fbx)
        public Material[] SortMats;
        public Mesh[] HeroMeshes, HeroMeshesLow;                     // ordinary gravel in the loose bed (7 hand-made pebbles)
        public Material[] HeroMats;
        public Mesh[] RockMeshes;                                    // loose stones: flat cobbles + split chunks (Rocks.fbx)
        public Material[] ScatterMats;
        [Header("UI")] public UIDocument Ui;
        public StyleSheet HudSheet;
        [Header("Scene")] public Transform Silo;
        public Transform SiteContainer;
        public Transform SlotMachine;      // "Steinreich" next to the site office (E: play)
        public Transform SiloChute;
        public Transform SortingTable;
        [Header("Treasures")] public Material[] TreasureMats;   // Gold, Bronze, Silver, Crystal, Dark, Bone, Agate, Diamond
        public Mesh[] FindMeshes;                                    // Models/Finds.fbx (Find_Diamond, Find_Nugget …)
        public TreasureView Treasures { get; private set; }
        public KW.Presentation.World.Blasting Blast { get; private set; }
        [Header("Machines")] public GameObject[] MachinePrefabs;   // Models/Machines/Machine_<id>.fbx
        public GameObject[] StationPrefabs;                          // Models/Machines/Station_<id>.fbx (processing chain)
        public StationViews Stations { get; private set; }
        public Material[] MachineMaterials;                          // M_<palette name>
        public Material GhostOk, GhostBad, LaserMat, RopeMat;
        public MachineViews Machines { get; private set; }
        public BeltView Belts { get; private set; }
        public HallView Hall { get; private set; }
        public HallAtmosphere Atmosphere { get; private set; }
        public CustomerTruckView Customers { get; private set; }
        public PropUse Props { get; private set; }
        public MusicPlayer Music { get; private set; }
        public CraneView CraneView { get; private set; }
        public SiloRing Silos { get; private set; }
        public VehicleDrive Drive { get; private set; }
        int _scoopMult = 1;
        float _scoopRadius = 1f;
        [Header("Customers")] public GameObject CustomerTruckPrefab;   // Blender: Models/Yard/Props/CustomerTruck.fbx
        [Header("Fields")] public GameObject FlagPrefab;               // Models/Yard/Props/FieldFlag.fbx
        [Header("Sieve")] public Transform ScreenPlant;
        public StockPiles Piles { get; private set; }
        public SectorFlags Flags { get; private set; }

        public static bool SavesDisabled;
        /// <summary>Tests and agent runs: no main menu on start (it pauses time), no saves.</summary>
        public static bool AutomatedRun;
        public static GameRoot Instance { get; private set; }

        public GameSession Session { get; private set; }
        public FirstPersonController Player { get; private set; }
        public TerrainView Terrain { get; private set; }
        public Hud Hud { get; private set; }
        public ShopPanel Shop { get; private set; }
        public MenuPanel Menu { get; private set; }
        public FieldMap Map { get; private set; }
        public GameSettings Settings { get; private set; }
        public float WorldGenSeconds { get; private set; }
        public PebbleScatter Scatter { get; private set; }
        public LooseStones Loose { get; private set; }

        EconomyConfig _cfg;
        ToolView _tool;
        SoundKit _snd;
        Fx _fx;
        Camera _cam;
        float _digCd, _saveTimer, _slideFxBudget, _slideNear, _moneyHold;
        // plan 18 top 2 "controlled rockslide": stones that came down near the player in the last ~1.5 s
        float _avalanche, _avalancheCd;
        Vector3 _avalancheSum;
        readonly Queue<(float t, double v)> _earnLog = new Queue<(float, double)>();
        // the editor never touches the player's save (tests and agent runs play in the editor)
        string SavePath => Path.Combine(Application.persistentDataPath, Application.isEditor ? "kieselwerk_save_editor.json" : "kieselwerk_save.json");

        void Awake()
        {
            Instance = this;
            if (Application.isBatchMode || Benchmark.Requested()) { SavesDisabled = true; AudioListener.volume = 0f; }   // batch/test/benchmark runs never save and never make noise
            Settings = GameSettings.Load();
            Texts.English = Settings.english;
            _cfg = JsonUtility.FromJson<EconomyConfig>(EconomyJson.text);
            var problems = _cfg.Validate();
            if (problems.Count > 0) Debug.LogError("[KW] economy.json: " + string.Join("; ", problems));

            var sw = System.Diagnostics.Stopwatch.StartNew();
            Session = new GameSession(_cfg, new WorldSettings());
            WorldGenSeconds = (float)sw.Elapsed.TotalSeconds;
            if (_carry != null) { CopyState(_carry, Session.State); _carry = null; }   // a sold works starts over here
            else Load();
            Session.EnsureTreasures();

            Terrain = new GameObject("Terrain").AddComponent<TerrainView>();
            Terrain.transform.SetParent(transform, false);
            Terrain.Init(Session.Field, GravelMat);

            BuildPlayer();
            if (ScatterMats != null && ScatterMats.Length > 0)
            {
                Scatter = new GameObject("PebbleScatter").AddComponent<PebbleScatter>();
                Scatter.transform.SetParent(transform, false);
                int[] pick = { 0, 2, 4, 5, 7, 9, 12, 15 };
                Scatter.Meshes = PebbleMeshes.Length >= 16 ? System.Array.ConvertAll(pick, i => PebbleMeshes[i]) : PebbleMeshes;
                Scatter.MeshesLow = PebbleMeshesLow != null && PebbleMeshesLow.Length >= 16 && PebbleMeshes.Length >= 16 ? System.Array.ConvertAll(pick, i => PebbleMeshesLow[i]) : null;
                Scatter.Materials = ScatterMats;
                Scatter.SortMeshes = SortMeshes;
                Scatter.SortMeshesLow = SortMeshesLow;
                Scatter.SortMats = SortMats;
                Scatter.HeroMeshes = HeroMeshes;
                Scatter.HeroMeshesLow = HeroMeshesLow;
                Scatter.HeroMats = HeroMats;
                Scatter.Init(Session.Field, Player.transform, Session.Slots);
                Terrain.CellsChanged += Scatter.CellsChanged;
                Loose = new GameObject("LooseStones").AddComponent<LooseStones>();
                Loose.transform.SetParent(transform, false);
                Loose.Init(RockMeshes != null && RockMeshes.Length > 0 ? RockMeshes : Scatter.Meshes, ScatterMats, Player.transform);
                Loose.Clicked += (at, v) =>
                {
                    float dd = Vector3.Distance(at, Player.transform.position);
                    if (dd < 22f) _snd.PlayAnyAt(_snd.Pebble, at, Mathf.Clamp01(v / 6f) * 0.32f, 0.25f, 22f);
                };
                // plan 18 top 1: throwing single stones (hold RMB / LT to aim, release to throw)
                _throw = new GameObject("StoneThrow").AddComponent<KW.Presentation.Player.StoneThrow>();
                _throw.transform.SetParent(transform, false);
                _throw.Init(RockMeshes != null && RockMeshes.Length > 0 ? RockMeshes : Scatter.Meshes, ScatterMats,
                            ArcMat != null ? ArcMat : (Machines != null ? Machines.GhostOk : null), Player.GetComponent<Collider>());
                _throw.Classify = ClassifyThrow;
                _throw.Landed += OnThrowLanded;
            }
            _snd = SoundKit.Create(transform);
            Music = MusicPlayer.Create(transform, _snd);   // calm generative music (ambience slider)
            AudioMaster.Attach(_cam.gameObject);           // master compressor/limiter + hall reverb
            _snd.HallRoof = new Bounds(new Vector3(0, HallView.Eave + 6f, (HallView.Z0 + HallView.Z1) * 0.5f),
                                       new Vector3(HallView.X1 - HallView.X0 - 10f, 2f, HallView.Z1 - HallView.Z0 - 10f));
            Player.Step += OnStep;
            _tool.Beat += b => _snd.Play(_snd.Whoosh, b == 0 ? 0.1f : 0.15f, (b == 0 ? 1.25f : 0.95f) + UnityEngine.Random.Range(-0.06f, 0.06f));
            Player.Landed += impact => { var f = Surface(); _snd.Play(f == 0 ? _snd.Land : f == 2 ? _snd.StepMetal[0] : _snd.StepHard[0], Mathf.Clamp01(impact / 9f) * 0.6f, f == 0 ? 1f : 0.8f); };
            Player.Jumped += () => _snd.PlayAny(_snd.StepGravel, 0.18f, 0.15f);
            _fx = Fx.Create(transform, PebbleMeshes, PebbleMat, CoinMat, DustMat);
            _fx.UseStones(RockMeshes, ScatterMats);   // flying stones = the same stones as the heap (KW/Stone, real shapes)
            _fx.StoneScale = 1.06f;
            BuildMachines();
            Decals.DressYard();   // signs and stickers from the Figma art direction file
            Flags = new GameObject("FieldFlags").AddComponent<SectorFlags>();
            Flags.transform.SetParent(transform, false);
            Flags.Prefab = FlagPrefab;
            foreach (var m in MachineMaterials ?? new Material[0]) if (m != null) Flags.Materials[m.name.Replace("M_", "")] = m;
            Flags.Init(Session);
            Piles = new GameObject("StockPiles").AddComponent<StockPiles>();
            Piles.transform.SetParent(transform, false);
            Piles.Init(Session, ScreenPlant, GravelMat, _fx);
            BuildUi();
            Session.Slide.Slid += OnSlid;
            Session.MilestoneReached += OnMilestone;
            Session.AchievementUnlocked += OnAchievement;
            Session.SectorCleared += OnSectorCleared;
            Session.OrderFinished += OnOrderFinished;
            if (State.order != null) _orderSeen = State.order.baseline * 31 + State.order.customer + State.order.amount * 7;   // a loaded order does not ring again
            BuildTreasures();
            ApplySettings();
            // the main menu greets the player over the live world (never in automated runs)
            if (!Application.isBatchMode && !AutomatedRun) OpenMenu(MenuPanel.Page.Main);
            Session.Economy.SkillBought += (id, lv) => { _tool.SetTools(State.Level("shov"), State.Level("bin")); Save(); };
            Hud.SnapMoney();
            if (_welcomeStars >= 0)
            {
                Hud.Toast(Texts.L($"Neuer Berg! {_welcomeStars} Ruf-Sterne: +{Mathf.RoundToInt(_welcomeStars * 100 * (float)_cfg.prestigeBonusPerStar)} % auf alle Einnahmen",
                                  $"A new mountain! {_welcomeStars} reputation stars: +{Mathf.RoundToInt(_welcomeStars * 100 * (float)_cfg.prestigeBonusPerStar)}% on all income"), true, 5f);
                _welcomeStars = -1;
            }
            Debug.Log($"[KW] world generated in {WorldGenSeconds:0.00}s, {Session.Field.Total} pebbles, save={(SavesDisabled ? "off" : SavePath)}");
        }

        GameState State => Session.State;

        void BuildUi()
        {
            Ui.rootVisualElement.Clear();
            Hud = new Hud(Ui, HudSheet);
            Shop = new ShopPanel(Ui.rootVisualElement, Session, t => Machines != null && Machines.HasModel(t));
            Shop.Office.SellConfirmed += SellWorks;
            HookSlots();
            Shop.Clicked += OnShopClicked;
            Shop.MachineClicked += OnMachineClicked;
            Map = new FieldMap(Ui.rootVisualElement, Session);
            Menu = new MenuPanel(Ui.rootVisualElement, Settings);
            Menu.Resume += CloseMenu;
            Menu.NewGame += NewGame;
            Menu.Quit += () => { Save(); Application.Quit(); };
            Menu.SettingsChanged += ApplySettings;
            Menu.LanguageChanged += () => { BuildUi(); Hud.SnapMoney(); OpenMenu(MenuPanel.Page.Settings); };
            Hud.SnapMoney();
        }

        public void OpenMenu(MenuPanel.Page page)
        {
            if (Shop.IsOpen) Shop.Close();
            Menu.Show(page);
            Hud.Visible = page != MenuPanel.Page.Main;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        /// <summary>Plan 16 step 0.3: performance prototype (also started by `-kwbench` on the command line).</summary>
        public Benchmark StartBenchmark()
        {
            if (Menu.IsOpen) { Menu.Show(MenuPanel.Page.None); CloseMenu(); }
            var b = GetComponent<Benchmark>();
            if (b != null) Destroy(b);
            return gameObject.AddComponent<Benchmark>();
        }

        void Start()
        {
            if (Benchmark.Requested()) StartBenchmark();
        }

        void CloseMenu()
        {
            Time.timeScale = 1f;
            Hud.Visible = true;
            Settings.Save();
            if (_offlineMoney > 0)
            {
                Hud.Toast(Texts.L("Nachtschicht: Die Maschinen haben +", "Night shift: your machines earned +") + Texts.Money(_offlineMoney)
                          + Texts.L(" verdient", " while you were away"), true, 4f);
                Hud.PulseMoney();
                _offlineMoney = 0;
            }
            if (!Application.isBatchMode) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        }

        void NewGame()
        {
            Time.timeScale = 1f;
            if (!SavesDisabled && File.Exists(SavePath)) File.Delete(SavePath);
            _skipSaveOnQuit = true;
            UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.buildIndex);
        }

        bool _skipSaveOnQuit;

        public void ApplySettings()
        {
            var s = Settings;
            Player.MouseSensitivity = s.mouseSensitivity;
            Player.InvertY = s.invertY;
            Player.ShakeEnabled = s.shake;
            _cam.fieldOfView = s.fov;
            if (!BatchMute.Active) AudioListener.volume = s.master;
            _snd.Effects = s.effects;
            _snd.Ambience = s.ambience;
            int q = Mathf.Clamp(s.quality, 0, 2);
            if (Scatter != null) { Scatter.Radius = new[] { 14f, 18f, 22f }[q]; Scatter.FarRadius = new[] { 26f, 38f, 48f }[q]; Atmosphere?.SetQuality(q); Scatter.NearRadius = new[] { 6f, 7.5f, 9f }[q]; Scatter.PerCell = new[] { 4, 6, 9 }[q]; Scatter.MarkDirty(); }
            // the URP asset is a project file: only change it in a player build, never in the editor
            if (!Application.isEditor && UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset urp)
            {
                urp.shadowDistance = new[] { 90f, 150f, 220f }[q];
                urp.renderScale = new[] { 0.8f, 1f, 1f }[q];
                urp.msaaSampleCount = new[] { 1, 2, 4 }[q];   // thin ribs, fences and stone edges stop sparkling (-4 % FPS at 4x)
            }
        }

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
            _tool.StoneMeshes = PebbleMeshes;
            _tool.StoneMats = ScatterMats != null && ScatterMats.Length > 0 ? ScatterMats : new[] { PebbleMat };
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
            InputGlyphs.Track();
            ShowSiloIncome();

            // menus / cursor
            bool toggleShop = (kb != null && kb.tKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame);
            bool esc = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);
            if (toggleShop && !Menu.IsOpen) { if (Map.IsOpen) Map.Close(); ToggleShop(); }
            if (kb != null && Shop.IsOpen)
            {
                if (kb.digit1Key.wasPressedThisFrame) Shop.Show(ShopPanel.Tab.Skills);
                if (kb.digit2Key.wasPressedThisFrame) Shop.Show(ShopPanel.Tab.Fleet);
                if (kb.digit3Key.wasPressedThisFrame) Shop.Show(ShopPanel.Tab.Office);
                if (kb.digit4Key.wasPressedThisFrame) Shop.Show(ShopPanel.Tab.Slots);
                if (kb.digit5Key.wasPressedThisFrame) Shop.Show(ShopPanel.Tab.Album);
                if (Shop.Current == ShopPanel.Tab.Slots)
                {
                    if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) Shop.Slots.TrySpin();
                    if (kb.leftArrowKey.wasPressedThisFrame) Shop.Slots.StepBet(-1);
                    if (kb.rightArrowKey.wasPressedThisFrame) Shop.Slots.StepBet(1);
                }
                if (kb.fKey.wasPressedThisFrame && Shop.Current == ShopPanel.Tab.Skills) Shop.Tree.Fit();
            }
            if (pad != null && Shop.IsOpen && Shop.Current == ShopPanel.Tab.Slots)
            {
                if (pad.buttonSouth.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame) Shop.Slots.TrySpin();
                if (pad.dpad.left.wasPressedThisFrame) Shop.Slots.StepBet(-1);
                if (pad.dpad.right.wasPressedThisFrame) Shop.Slots.StepBet(1);
            }
            if (((kb != null && kb.mKey.wasPressedThisFrame) || (pad != null && pad.selectButton.wasPressedThisFrame)) && !Menu.IsOpen && !Shop.IsOpen) { Map.Toggle(); _snd.Play(_snd.Click, 0.35f, Map.IsOpen ? 1.1f : 0.85f); }
            // photo mode (plan 18): P toggles, time stands still, a free camera flies around
            if (kb != null && kb.pKey.wasPressedThisFrame && !Menu.IsOpen && !Shop.IsOpen && !Map.IsOpen) TogglePhoto();
            if (_photo)
            {
                if (esc) TogglePhoto();
                else UpdatePhoto(kb, Mouse.current, pad);
                return;
            }
            if (esc)
            {
                if (Placing) EndPlacement(true);
                else if (Shop.IsOpen) ToggleShop();
                else if (Map.IsOpen) Map.Close();
                else if (Menu.IsOpen) { if (Menu.Current != MenuPanel.Page.Main) Menu.Back(); }
                else OpenMenu(MenuPanel.Page.Pause);
            }
            ShowPlayerBody(!Menu.IsOpen);   // the menu camera looks at the yard from outside: no floating arms in its view
            if (Menu.IsOpen) { Hud.Tick(Time.unscaledDeltaTime); return; }
            if (_slowmo > 0)
            {
                _slowmo -= Time.unscaledDeltaTime;
                Time.timeScale = _slowmo > 0 ? Mathf.Lerp(1f, 0.3f, Mathf.Clamp01(_slowmo / 0.6f)) : 1f;
            }
            // FOV punch: a spring kicked by digs and sales (negative = zoom in), settles back to the setting
            {
                float udt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                _fovVel += (-_fovKick * 260f - _fovVel * 22f) * udt;
                _fovKick += _fovVel * udt;
                _cam.fieldOfView = Settings.fov + _fovKick + Player.SprintAmount * 4f;
            }
            // hit-stop: a big scoop freezes the world for a few frames, then lets go
            if (_hitStop > 0)
            {
                _hitStop -= Time.unscaledDeltaTime;
                if (_slowmo <= 0) Time.timeScale = _hitStop > 0 ? 0.06f : 1f;
            }
            // world sounds slow down with the slow motion (smoothly), the interface does not
            _snd.WorldPitch = Mathf.MoveTowards(_snd.WorldPitch, Mathf.Lerp(0.62f, 1f, Mathf.InverseLerp(0.3f, 1f, Mathf.Max(Time.timeScale, _hitStop > 0 ? 1f : 0f))), Time.unscaledDeltaTime * 2.5f);
            // machines work on their own (also while the shop is open)
            Session.Tick(dt);
            Machines.Tick(dt);
            UpdateDoor(Time.unscaledDeltaTime);
            _machineLogTimer += dt;
            if (_machineLogTimer >= 1f)
            {
                double earned = State.stats.machineEarned - _machineEarnedSeen;
                _machineEarnedSeen = State.stats.machineEarned;
                if (earned > 0) _earnLog.Enqueue((Time.time, earned));
                _machineLogTimer = 0;
            }
            if (!Shop.IsOpen && Cursor.lockState != CursorLockMode.Locked && mouse != null && mouse.leftButton.wasPressedThisFrame && !Application.isBatchMode)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            bool playing = !Shop.IsOpen && !Map.IsOpen;
            Player.InputEnabled = playing;

            // aim
            var ray = new Ray(_cam.transform.position, _cam.transform.forward);
            bool aimHit = Terrain.Raycast(ray, Session.Economy.Reach, out var hit);
            bool driving = Drive != null && Drive.Driving;
            if (driving)
            {
                // in the wheel loader the big bucket digs in front of the machine
                hit = Drive.BucketPoint();
                aimHit = true;
            }
            if (_tool != null && _tool.gameObject.activeSelf == driving) _tool.gameObject.SetActive(!driving);   // no bucket in hand in the cab
            _scoopMult = 1;
            _scoopRadius = 1f;
            int aimCell = aimHit ? Session.Field.CellAt(hit.x, hit.z) : -1;
            bool onGravel = aimHit && HasGravelNear(hit);
            Hud.SetTargeting(onGravel && playing);

            // dig
            _digCd -= dt;
            if (Placing && playing) UpdatePlacement(kb, mouse, pad);
            if (driving && playing) DriveLoader(dt, mouse, pad);
            bool digHeld = playing && !Placing && !driving && ((mouse != null && mouse.leftButton.isPressed && Cursor.lockState == CursorLockMode.Locked)
                                       || (pad != null && pad.rightTrigger.isPressed));
            if (digHeld && _digCd <= 0)
            {
                _digCd = Session.Economy.DigCooldown * (driving ? 1.8f : 1f);
                _tool.CyclePeriod = Mathf.Clamp(_digCd, 0.34f, 0.6f);   // one arm cycle per dig while it is not too fast to read
                Dig(aimHit, hit, driving ? Session.Field.CellAt(hit.x, hit.z) : aimCell);
            }
            UpdateThrow(playing && !Placing && !driving, mouse, pad);
            if (playing && !Placing && !driving && ((kb != null && kb.hKey.wasPressedThisFrame) || (pad != null && pad.rightStickButton.wasPressedThisFrame)))
                CrackPebble();
            // blasting charge (G / LB; at a hopper G routes the belt instead)
            if (playing && !Placing && !driving && Blast != null && NearInteractable() != "hopper"
                && ((kb != null && kb.gKey.wasPressedThisFrame) || (pad != null && pad.leftShoulder.wasPressedThisFrame)))
                PlantCharge(aimHit, hit);

            // interact
            string near = NearInteractable();
            bool use = playing && ((kb != null && kb.eKey.wasPressedThisFrame) || (pad != null && pad.buttonWest.wasPressedThisFrame));
            _promptFree = false;
            if (Placing) Hud.SetPrompt(_placePrompt.text, _placePrompt.info, "LMB");   // placing = left click / RT
            else if (near == "driving")
            {
                var bucketPos = Drive.BucketCentre;
                var line = Belts?.Nearest(bucketPos, 7f);
                bool atSilo = Silo != null && Flat(bucketPos, Silo.position) < 10f;
                var ld = Session.Loader;
                string load = Texts.L("Schaufel ", "Bucket ") + Texts.Count(ld.Load) + " / " + Texts.Count(ld.Capacity);
                if ((line != null || atSilo) && ld.Load > 0)
                {
                    Hud.SetPrompt(line != null ? Texts.L("Schaufel in den Trichter kippen", "Tip the bucket into the hopper") : Texts.L("Schaufel ins Silo kippen", "Tip the bucket into the silo"),
                        "+" + Texts.Money(ld.LoadValue) + " · " + load, "E");
                    if (use) DumpLoader(line);
                }
                else
                {
                    Hud.SetPrompt(ld.Full ? Texts.L($"Schaufel voll · {InputGlyphs.Name("Lift")} heben, zum Silo fahren", $"Bucket full · {InputGlyphs.Name("Lift")} to lift, drive to the silo")
                                          : Texts.L($"Radlader · {InputGlyphs.Name("Lower")} Schaufel runter, {InputGlyphs.Name("Lift")} hoch · {InputGlyphs.Name("E")} aussteigen", $"Wheel loader · {InputGlyphs.Name("Lower")} bucket down, {InputGlyphs.Name("Lift")} up · {InputGlyphs.Name("E")} get out"),
                        load, ld.Full ? "Lift" : "E");
                    if (use) { Drive.Exit(); _snd.Play(_snd.Click, 0.4f, 0.7f); }
                }
            }
            else if (near == "loader")
            {
                var ld = Session.Loader;
                if (ld.Owned)
                {
                    Hud.SetPrompt(Texts.L("Radlader fahren", "Drive the wheel loader"), Texts.L("Schaufel fasst ", "Bucket holds ") + Texts.Count(ld.Capacity) + Texts.L(" Steine", " stones"));
                    if (use) { Drive.Enter(); _snd.Play(_snd.Thud, 0.5f, 0.6f); _snd.Play(_snd.SiloRumble, 0.3f, 1.4f, 0.1f); }
                }
                else if (!ld.IsUnlocked)
                {
                    Hud.SetPrompt(Texts.L("Radlader · zu kaufen ab der ersten Maschine", "Wheel loader · for sale once you run a machine"), Texts.Money(ld.Cost));
                    if (use) _snd.Play(_snd.Denied, 0.35f);
                }
                else
                {
                    bool afford = State.money + 1e-9 >= ld.Cost;
                    Hud.SetPrompt(Texts.L("Radlader kaufen", "Buy the wheel loader") + " · " + Texts.Money(ld.Cost),
                        afford ? Texts.L("Schaufel fasst ", "Bucket holds ") + Texts.Count(ld.Capacity) + Texts.L(" Steine", " stones") : Texts.L("noch zu teuer", "not enough money yet"));
                    if (use) BuyLoader();
                }
            }
            else if (near == "ladder")
            {
                Player.LadderNearby(out bool top);
                Hud.SetPrompt(top ? Texts.L("Leiter runter · nach unten schauen", "Down the ladder · look down") : Texts.L("Leiter hochklettern", "Climb the ladder"), "", "W");
            }
            else if (near == "climbing")
                Hud.SetPrompt(Texts.L($"klettern · {InputGlyphs.Name("Space")} loslassen", $"climb · {InputGlyphs.Name("Space")} to let go"), "", "W/S");
            else if (near == "belt")
            {
                // plan 16 step 1.6: tip the bucket onto the belt right here, or take a stone off it
                Belts.NearBelt(_cam.transform.position, 1.9f, out var bl, out var along);
                var net = Session.Network;
                var line = bl.Rec != null ? net.Line(bl.Rec) : net.Line(bl.Station);
                float pos = along * (line.Length / Mathf.Max(0.1f, bl.Len));
                if (State.bag > 0)
                {
                    Hud.SetPrompt(Texts.L("Eimer aufs Band kippen", "Tip the bucket onto the belt"), Texts.Money(Session.Economy.BagValue * Session.Stations.ChainFactor(line.Target)) + StageInfo(line));
                    if (use) TipOntoBelt(bl, line, along, pos);
                }
                else
                {
                    bool any = false;
                    foreach (var st in line.Stones) if (Mathf.Abs(st.Pos - pos) < 0.8f) { any = true; break; }
                    Hud.SetPrompt(any ? Texts.L("Stein vom Band nehmen", "Take a stone off the belt") : Texts.L("Förderband", "Conveyor belt"),
                        any ? Texts.L("Funde und Glitzer aussortieren", "pick out finds and glitter") + StageInfo(line) : StageInfo(line).Substring(5));
                    if (use && any) TakeFromBelt(bl, line, pos);
                }
                if (playing && ((kb != null && kb.uKey.wasPressedThisFrame) || (pad != null && pad.dpad.right.wasPressedThisFrame))) UpgradeBelt(line);
            }
            else if (near == "hopper")
            {
                var line = Belts.Nearest(Player.transform.position, 2.8f);
                if (playing && ((kb != null && kb.uKey.wasPressedThisFrame) || (pad != null && pad.dpad.right.wasPressedThisFrame))) UpgradeBelt(Session.Network.Line(line.Rec));
                if (playing && ((kb != null && kb.rKey.wasPressedThisFrame) || (pad != null && pad.dpad.left.wasPressedThisFrame))) { BeginHopperMove(line); return; }
                if (playing && ((kb != null && kb.gKey.wasPressedThisFrame) || (pad != null && pad.leftShoulder.wasPressedThisFrame))) { BeginRoute(line); return; }
                // hold E with an empty bucket: take the hopper and its belt down (spec 12 C)
                bool holdE = playing && State.bag <= 0 && ((kb != null && kb.eKey.isPressed) || (pad != null && pad.buttonWest.isPressed));
                _removeHold = holdE ? _removeHold + dt : 0f;
                if (_removeHold > 0.05f)
                {
                    Hud.SetPrompt(Texts.L($"Abbauen … {Mathf.Clamp01(_removeHold / 0.8f) * 100:0} %", $"Taking down … {Mathf.Clamp01(_removeHold / 0.8f) * 100:0}%"),
                        Texts.L($"+{Texts.Money(Session.Belts.RefundValue)} zurück", $"+{Texts.Money(Session.Belts.RefundValue)} back"));
                    if (_removeHold >= 0.8f) { _removeHold = 0; RemoveBelt(line); }
                    return;
                }
                long room = Session.Network.Room(line.Rec);
                string fill = Texts.L($"Trichter {Texts.Count(Session.Network.Backlog(line.Rec))} / {Texts.Count(Session.Network.CapacityOf(line.Rec))}",
                                      $"hopper {Texts.Count(Session.Network.Backlog(line.Rec))} / {Texts.Count(Session.Network.CapacityOf(line.Rec))}");
                bool routes = Stations != null && State.stations.Count > 0;
                string title, info;
                if (State.bag > 0)
                {
                    // block F: a hopper holds about a minute of its belt – a tipped bucket only fills it up
                    title = room <= 0 ? Texts.L("Trichter voll – Eimer zum Silo", "Hopper full – take the bucket to the silo")
                          : room < State.bag ? Texts.L($"{Texts.Count(room)} Steine passen noch hinein", $"{Texts.Count(room)} stones still fit")
                          : Texts.L("In den Trichter kippen", "Tip into the hopper");
                    info = (room <= 0 ? "" : Texts.Money(Session.Economy.BagValue * Session.Stations.ChainFactor(line.Rec.target) * Math.Min(1.0, (double)room / State.bag)) + "  ·  ")
                           + fill + StageInfo(Session.Network.Line(line.Rec));
                }
                else
                {
                    title = routes ? Texts.L("Förderband", "Conveyor belt")
                        : Texts.L($"Förderband · {InputGlyphs.Name("R")} umsetzen · {InputGlyphs.Name("G")} verlegen · {InputGlyphs.Name("E")} halten abbauen", $"Conveyor belt · {InputGlyphs.Name("R")} move · {InputGlyphs.Name("G")} route · hold {InputGlyphs.Name("E")} take down");
                    info = (Session.Network.Backlog(line.Rec) > 0 ? HopperInfo(line.Rec).Substring(5) : Texts.Count(line.Rec.carried) + Texts.L(" Steine von Maschinen", " stones from machines")) + StageInfo(Session.Network.Line(line.Rec));
                }
                if (routes && State.bag <= 0) info += Texts.L($"  ·  {InputGlyphs.Name("B")} Band → ", $"  ·  {InputGlyphs.Name("B")} belt → ") + Stations.TargetName(line.Rec.target);
                Hud.SetPrompt(title, info);
                if (use && State.bag > 0) Sell(line);
                // B turns the belt: silo, then the stations nearby (processing chain)
                if (routes)
                {
                    if (playing && ((kb != null && kb.bKey.wasPressedThisFrame) || (pad != null && pad.dpad.up.wasPressedThisFrame)))
                    {
                        int t = Stations.NextTarget(null, new Vector3(line.Rec.x, 0, line.Rec.z), line.Rec.target);
                        if (Stations.Relink(line.Rec, t)) { _snd.Play(_snd.Click, 0.5f, 1.1f); _snd.Play(_snd.Thud, 0.3f, 1.4f, 0.05f); Hud.Toast(Texts.L("Band läuft jetzt zu: ", "Belt now runs to: ") + Stations.TargetName(t)); Save(); }
                    }
                }
            }
            else if (near == "station")
            {
                var v = Stations.Nearest(Player.transform.position, 3.2f);
                var d = _cfg.Station(v.Rec.type);
                double cap = Session.Stations.Throughput(v.Rec), up = Session.Stations.UpgradeCost(v.Rec);
                long bun = Session.Network.Bunkered(v.Rec), bcap = Session.Network.BunkerCapacity(v.Rec);
                string name = Texts.English ? d.nameEn : d.nameDe;
                string jam = Session.Network.BunkerFull(v.Rec) ? Texts.L("  ·  voll – der Rest läuft unverarbeitet weiter (ausbauen lohnt sich)", "  ·  full – the rest runs on unprocessed (an upgrade pays)") : "";
                Hud.SetPrompt(double.IsInfinity(up) ? name + Texts.L(" · voll ausgebaut", " · fully upgraded") : Texts.L($"{name} ausbauen (+60 %)", $"Upgrade {name} (+60%)"),
                    (double.IsInfinity(up) ? "" : Texts.Money(up) + "  ·  ") + Texts.L($"×{d.factor:0.0#} wert · {Texts.Rate(cap)} Steine/s · Bunker {bun}/{bcap}", $"×{d.factor:0.0#} value · {Texts.Rate(cap)} stones/s · bunker {bun}/{bcap}")
                    + jam + Texts.L($"  ·  {InputGlyphs.Name("B")} Band → ", $"  ·  {InputGlyphs.Name("B")} belt → ") + Stations.TargetName(v.Rec.target));
                if (use)
                {
                    if (Session.Stations.Upgrade(v.Rec)) { _snd.Play(_snd.Buy, 0.6f); Hud.SetMoney(State.money, 0); Hud.SnapMoney(); _fx.Dust(v.Root.position + Vector3.up, 2f, new Color(0.88f, 0.8f, 0.66f, 0.5f), 6); Save(); }
                    else _snd.Play(_snd.Denied, 0.35f);
                }
                if (playing && ((kb != null && kb.bKey.wasPressedThisFrame) || (pad != null && pad.dpad.up.wasPressedThisFrame)))
                {
                    int t = Stations.NextTarget(v.Rec, v.Root.position, v.Rec.target);
                    if (Stations.Relink(v, t)) { _snd.Play(_snd.Click, 0.5f, 1.1f); Hud.Toast(Texts.L("Band läuft jetzt zu: ", "Belt now runs to: ") + Stations.TargetName(t)); Save(); }
                }
            }
            else if (near == "silo")
            {
                Hud.SetPrompt(State.bag > 0 ? Texts.L("Am Silo verkaufen", "Sell at the silo") : Texts.L("Eimer ist leer", "Bucket is empty"), State.bag > 0 ? Texts.Money(Session.Economy.BagValue) : "");
                if (use) Sell();
            }
            else if (near == "slots")
            {
                Hud.SetPrompt(Texts.L("Spielautomat „Steinreich“", "Slot machine “Stone Rich”"), Texts.L("Einsatz aus der Werkskasse", "Stakes from the works' till"));
                if (use) { if (!Shop.IsOpen) ToggleShop(); Shop.Show(ShopPanel.Tab.Slots); }
            }
            else if (near == "container")
            {
                Hud.SetPrompt(Texts.L("Baucontainer öffnen", "Open site office"), "");
                if (use) ToggleShop();
            }
            else if (near == "dog")
            {
                Hud.SetPrompt(Texts.L("Hund streicheln", "Pet the dog"), Texts.L("Er apportiert danebengeworfene Steine", "He fetches stones you miss with"));
                if (use) _dog.Pet();
            }
            else if (near == "machine")
            {
                var r = Machines.Nearest(Player.transform.position, 2.6f);
                var d = _cfg.Machine(r.Rec.type);
                bool onBelt = Session.Machines.OnBelt(r.Rec);
                long cap = Session.Machines.Capacity(r.Rec);
                if (!onBelt && r.Rec.stock > 0)
                {
                    // the machine's bin is emptied by hand into the bucket (sell it at the silo or a hopper)
                    Hud.SetPrompt(Texts.L("Mulde leeren", "Empty the skip") + $" · {Texts.Count(r.Rec.stock)} / {Texts.Count(cap)}",
                        Session.Economy.BagFull ? Texts.L("Eimer voll!", "Bucket full!")
                            : MachineName(r.Rec) + " · " + Texts.MachineStateShort(Session.Machines.StateOf(r.Rec)) + Texts.L($" · {InputGlyphs.Name("R")} umsetzen", $" · {InputGlyphs.Name("R")} to move") + MachineRoleInfo(r.Rec) + MachineUpgradeInfo(r.Rec));
                    if (use) UnloadMachine(r);
                }
                else
                {
                    Hud.SetPrompt(MachineName(r.Rec) + Texts.L(" umsetzen", " · move"),
                        Texts.MachineInfo(Session.Machines.StateOf(r.Rec), onBelt, r.Rec.stock, cap, r.Rec.dug) + MachineRoleInfo(r.Rec) + MachineUpgradeInfo(r.Rec));
                    if (use) BeginPlacement(r.Rec.type, r);
                }
                if (playing && ((kb != null && kb.rKey.wasPressedThisFrame) || (pad != null && pad.dpad.left.wasPressedThisFrame))) BeginPlacement(r.Rec.type, r);
                if (playing && ((kb != null && kb.uKey.wasPressedThisFrame) || (pad != null && pad.dpad.right.wasPressedThisFrame))) UpgradeMachine(r);
            }
            else if (near == "plant")
            {
                if (State.Level("sieb") <= 0)
                    Hud.SetPrompt(Texts.L("Siebanlage · steht still", "Screening plant · idle"), Texts.L($"„Sieb“ im Skilltree ({InputGlyphs.Name("T")}) kaufen", $"Buy \"Sieve\" in the skill tree ({InputGlyphs.Name("T")})"));
                else
                {
                    var st = State.gradeStock ?? new long[4];
                    Hud.SetPrompt(Texts.L("Siebanlage · trennt jeden Verkauf", "Screening plant · splits every sale"),
                        string.Join(" · ", System.Linq.Enumerable.Range(0, KW.Core.Economy.Grades.All.Length).Select(g =>
                            Texts.L(KW.Core.Economy.Grades.All[g].de, KW.Core.Economy.Grades.All[g].en) + " " + Texts.Count(g < st.Length ? st[g] : 0))));
                }
            }
            else if (near == "prop")
            {
                var u = Props.Nearest(Player.transform.position, Player.transform.forward, 2.0f);
                switch (u.Kind)
                {
                    case PropUse.Kind.Kick:
                        Hud.SetPrompt(Texts.L("Wegkicken", "Kick it"), "");
                        if (use)
                        {
                            Props.Kick(u, Player.transform.position);
                            _snd.Play(_snd.Thud, 0.5f, 1.2f + UnityEngine.Random.value * 0.3f);
                            _tool.Swing();
                            Player.Shake = Mathf.Max(Player.Shake, 0.02f);
                        }
                        break;
                    case PropUse.Kind.Toilet:
                        Hud.SetPrompt(Texts.L("Dixi-Klo · anklopfen", "Portable toilet · knock"), "");
                        if (use && u.Busy <= 0)
                        {
                            u.Busy = 1.5f;
                            for (int i = 0; i < 3; i++) _snd.Play(_snd.Thud, 0.35f, 1.6f, i * 0.16f);
                            var lines = new[]
                            {
                                Texts.L("Besetzt!", "Occupied!"), Texts.L("Moment noch …", "Just a moment …"),
                                Texts.L("Hier drin ist auch nur Kies.", "Nothing in here but gravel."), Texts.L("Pause zählt nicht als Arbeitszeit!", "Breaks don't count as work time!"),
                            };
                            Hud.Toast(lines[UnityEngine.Random.Range(0, lines.Length)], false, 2f);
                        }
                        break;
                    case PropUse.Kind.FloodLight:
                        Hud.SetPrompt(u.On ? Texts.L("Flutlicht ausschalten", "Switch the flood light off") : Texts.L("Flutlicht einschalten", "Switch the flood light on"), "");
                        if (use)
                        {
                            Props.Toggle(u);
                            _snd.Play(_snd.Click, 0.55f, u.On ? 1.1f : 0.7f);
                            _snd.Play(_snd.Thud, 0.2f, 2.2f, 0.05f);
                        }
                        break;
                    case PropUse.Kind.Compressor:
                        Hud.SetPrompt(u.On ? Texts.L("Kompressor ausschalten", "Switch the compressor off") : Texts.L("Kompressor einschalten", "Switch the compressor on"), "");
                        if (use)
                        {
                            u.On = !u.On;
                            _snd.Play(_snd.Click, 0.5f, u.On ? 0.8f : 0.6f);
                            if (u.On) _fx.Dust(u.T.position + Vector3.up * 0.8f, 0.6f, new Color(0.7f, 0.7f, 0.7f, 0.4f), 3);
                        }
                        break;
                }
            }
            else if (near == "sort")
            {
                int jn = Session.Economy.JunkCount;
                Hud.SetPrompt(jn > 0 ? Texts.L($"{jn}× Kram sortieren", $"Sort {jn} junk") : Texts.L("Sortiertisch · kein Kram dabei", "Sorting table · no junk"),
                    jn > 0 ? Texts.Money(Session.Economy.JunkValue) : "");
                if (use) SortJunk();
            }
            else { Hud.SetPrompt(null, null); _promptFree = true; }

            // radio: sell from anywhere
            if (playing && State.Level("radio") > 0 && ((kb != null && kb.qKey.wasPressedThisFrame) || (pad != null && pad.dpad.down.wasPressedThisFrame))) RadioSell();
            // pebble magnet
            var pp = Player.transform.position;
            int mag = Session.MagnetTick(dt, pp.x, pp.z);
            if (mag > 0)
            {
                var bucketPos = _cam.transform.TransformPoint(new Vector3(-0.36f, -0.5f, 0.62f));
                for (int i = 0; i < Mathf.Min(3, mag); i++)
                    _fx.Fly(pp + UnityEngine.Random.insideUnitSphere * 1.2f + Vector3.up * 0.1f, bucketPos, 0.4f, 0.3f, i * 0.05f, 0.5f);
                _snd.PlayAny(_snd.Pebble, 0.2f);
            }

            // slides: budget per frame keeps the frame time flat even during big avalanches
            _slideFxBudget = 30;
            _slideNear = 0;
            Session.Slide.Step(1500);
            _snd.SetSlide(_slideNear / 60f);
            UpdateAvalanche(dt);
            if (_slideNear > 150) Player.Shake = Mathf.Max(Player.Shake, Mathf.Min(0.08f, _slideNear / 6000f));

            // HUD
            float now = Time.time;
            while (_earnLog.Count > 0 && now - _earnLog.Peek().t > 60) _earnLog.Dequeue();
            double perMin = 0;
            foreach (var e in _earnLog) perMin += e.v;
            _moneyHold -= dt;
            if (_moneyHold <= 0) Hud.SetMoney(State.money - Shop.Slots.PendingWin, perMin / 60.0);   // a slot win shows when the reels stop
            Hud.ShowKeys(State.stats.sales < 3);   // key help only for new players
            int per = Session.Economy.Shovel.perScoop;
            if (Drive != null && Drive.Driving)
                Hud.SetBag(Texts.L("Radlader-Schaufel", "Loader bucket"), Session.Loader.Load, Session.Loader.Capacity,
                    Texts.L($"{InputGlyphs.Name("Lower")} runter · {InputGlyphs.Name("Lift")} hoch", $"{InputGlyphs.Name("Lower")} down · {InputGlyphs.Name("Lift")} up"));
            else
                Hud.SetBag(Texts.Name(Session.Economy.Container), State.bag, Session.Economy.Capacity,
                    Texts.Name(Session.Economy.Shovel) + " · " + (per == 1 ? Texts.L("1 Stein pro Griff", "1 stone per grab") : per + Texts.L(" Steine pro Griff", " stones per grab")));
            Hud.SetMountain(Session.Field.Total, Session.Removed);
            int sec = aimHit ? Session.Sectors.At(hit.x, hit.z) : -1;
            if (sec < 0) sec = Session.Sectors.At(pp.x, pp.z);
            if (sec < 0) sec = Session.Sectors.Nearest(pp.x, pp.z, 25f);
            Hud.SetSector(sec < 0 ? null : Session.Sectors.Name(sec), sec < 0 ? 0 : Session.Sectors.Progress(sec),
                sec >= 0 && State.sectorsDone.Contains(sec), State.sectorsDone.Count, Session.Sectors.Count);
            AnnounceFieldSteps(sec);
            Hud.SetJunk(Session.Economy.JunkCount, State.Level("pockets") > 0);
            float sig = Session.DetectorSignal(pp.x, pp.z);
            Hud.SetDetector(State.Level("det") > 0, sig);
            DetectorBeep(dt, sig);
            Treasures.Tick(dt, perMin / 60.0);
            // price boost: gravel rush x golden hour (DayCycle, design pass 03.12.)
            var day = KW.Presentation.World.DayCycle.Instance;
            Session.Economy.Boost = (Treasures.RushLeft > 0 ? Session.Config.rushMultiplier : 1)
                                    * (day != null && day.IsGoldenHour ? KW.Presentation.World.DayCycle.GoldenMultiplier : 1);
            Hud.SetGolden(day != null && day.IsGoldenHour);
            if (Blast != null) Hud.SetCharges(Blast.Unlocked, Blast.Charges, Blast.Regen);
            Hud.SetRush(Treasures.RushLeft);
            var nm = Session.NextMilestone;
            Hud.SetNextMilestone(nm == null ? null : Texts.L("Nächster Meilenstein: ", "Next milestone: ") + MilestoneText(nm.fraction) + " · " + Texts.Money(nm.reward));
            UpdateGoal();
            UpdateHint();
            Hud.Tick(dt);
            if (Shop.IsOpen) Shop.Tick(Time.unscaledDeltaTime);
            else if (Shop.Slots.Busy) Shop.Slots.Tick(Time.unscaledDeltaTime);   // a spin finishes even with the office closed
            if (Map.IsOpen) Map.Refresh(new Vector2(pp.x, pp.z), Player.Yaw);
            _achTimer += dt;
            if (_achTimer >= 1f) { _achTimer = 0; Session.CheckAchievements(); }
            AnimateSlotMachine(dt);
            _squash.Tick(Time.deltaTime);
            if (_chain > 0 && Time.time - _chainAt > ChainWindow) { _chain = 0; Hud.SetChain(0); }

            _tool.SetTools(State.Level("shov"), State.Level("bin"));
            _tool.SetFill(Session.Economy.Capacity > 0 ? State.bag / (float)Session.Economy.Capacity : 0);
            _tool.Held = State.bag;
            _tool.Tick(dt, Player.BobPhase, Player.IsMoving);
            HoverStone(aimHit, hit);
            // sand trickles off the blade while it carries a load (a little more from bigger shovels)
            if (_tool.BladeLoaded)
            {
                _sandAcc += dt * (60f + 15f * State.Level("shov"));
                int n = (int)_sandAcc;
                _sandAcc -= n;
                if (n > 0) _fx.SandTrickle(_tool.BladeLoadPosition - Vector3.up * 0.015f, 0.07f + 0.012f * State.Level("shov"), n);
            }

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

        /// <summary>Up to this many stones per scoop are shown one by one (hands, sand shovel, spade, shovel).</summary>
        const int SinglePickMax = 12;

        void PlantCharge(bool aimHit, Vector3 hit)
        {
            if (!Blast.Unlocked) { Hud.Toast(Texts.L("Sprengladungen gibt es ab der ersten Maschine", "Blasting charges come with your first machine")); _snd.Play(_snd.Denied, 0.35f); return; }
            var cam = Player.Cam.transform;
            if (!aimHit || Vector3.Distance(cam.position, hit) > 9f) { Hud.Toast(Texts.L("Ladung auf den Kies setzen · näher ran", "Put the charge on the gravel · get closer")); _snd.Play(_snd.Denied, 0.35f); return; }
            if (Blast.Charges <= 0) { Hud.Toast(Texts.L("Keine Ladung mehr · die nächste kommt gleich", "No charge left · the next one is on its way")); _snd.Play(_snd.Denied, 0.35f); return; }
            if (Blast.Plant(hit, cam.forward))
                Hud.Toast(Texts.L("Ladung gesetzt · ZURÜCK!", "Charge set · STAND BACK!"), true, 2.4f);
        }

        void Dig(bool aimHit, Vector3 hit, int cell)
        {
            if (!aimHit) return;
            if (Blast != null && Blast.HitBoulder(hit)) { _tool.Swing(); Player.Shake = Mathf.Max(Player.Shake, 0.025f); return; }
            var eco = Session.Economy;
            if (eco.BagFull)
            {
                // junk takes room until it is sorted (no "junk pouch" yet): say so, or players think the bucket is tiny
                if (State.Level("pockets") == 0 && eco.JunkCount * 3 >= eco.Capacity)
                    Hud.Toast(Texts.L($"Eimer voller Kram ({eco.JunkCount}) · erst zum Sortiertisch", $"Bucket full of junk ({eco.JunkCount}) · sort it at the table first"), true, 2.6f);
                else
                    Hud.Toast(Texts.Name(eco.Container) + Texts.L(" ist voll · ab zum Silo (E)", " is full · off to the silo (E)"));
                _snd.Play(_snd.Denied, 0.35f);
                return;
            }
            _tool.Swing();
            if (Treasures.TryCatchAt(hit, RatePerSec())) return;
            // loose bed: the shovel takes exactly the stones nearest to the crosshair, nothing else moves
            bool loose = Scatter != null && Scatter.LooseAt(hit);
            int got;
            if (loose)
            {
                int want = Session.ScoopWant(_scoopMult, out bool lucky);
                Scatter.FindNear(hit, Mathf.Max(0.3f, Session.Economy.DigRadius * _scoopRadius), want, _pickCells, _pickSlots);
                got = Session.ScoopPicked(_pickCells, _pickSlots, lucky);
            }
            else got = Session.Scoop(hit.x, hit.z, _scoopMult, _scoopRadius);
            if (got <= 0)
            {
                _snd.PlayAny(_snd.Pebble, 0.25f);
                _fx.Dust(hit + Vector3.up * 0.1f, 0.4f, new Color(0.9f, 0.85f, 0.75f, 0.5f), 2);
                return;
            }
            Terrain.MarkDug(cell);
            PickChain(got);
            // a few stones break loose at the dig spot and roll down the heap
            // few stones: these exact stones are lifted out of the bed (below); bigger scoops break a few loose
            if (!loose && (got > SinglePickMax || Scatter == null)) Loose?.Burst(hit, Downhill(hit), Mathf.Clamp(1 + got / 3, 1, 5), 1.6f);
            float big = Mathf.Log10(1 + got);
            _snd.PlayAny(_snd.Crunch, 0.55f + 0.15f * big);
            _snd.PlayAny(_snd.Pebble, 0.35f);
            // a steel blade (from the big shovel on) now and then strikes a spark off a stone
            if (State.Level("shov") >= 2 && UnityEngine.Random.value < 0.3f)
            {
                var away = hit - Player.transform.position; away.y = 0;
                _fx.Sparks(hit, Vector3.up, -away.normalized, 3 + UnityEngine.Random.Range(0, 4));
                _snd.Play(_snd.Coin[2], 0.07f, 2.3f + UnityEngine.Random.value * 0.3f);
            }
            var bucket = _cam.transform.TransformPoint(new Vector3(-0.36f, -0.5f, 0.62f));
            if (got <= SinglePickMax)
            {
                // few stones: exactly that many real stones come loose and go into the bucket - "+1" is one stone
                _fx.Dust(hit + Vector3.up * 0.05f, 0.3f, new Color(0.88f, 0.8f, 0.66f, 0.35f), 1 + got / 4);
                // the stone under the crosshair (and its nearest neighbours for a bigger scoop) leaves the bed itself
                int exact = loose ? Scatter.CommitPicked(_picked, Session.LastPickTaken) : Scatter != null ? Scatter.TakeNear(hit, Mathf.Max(0.3f, Session.Economy.DigRadius), got, _picked) : 0;
                if (loose) CollectAlbum(exact);
                for (int i = 0; i < exact; i++)
                {
                    var t = _picked[i];
                    var mat = t.Mat;
                    _fx.PickExact(t.M, t.Mesh, t.Mat, t.Seed, bucket + UnityEngine.Random.insideUnitSphere * 0.04f, i * 0.05f,
                        () => { PebbleClack(mat, 0.22f); _tool.Catch(1f); Hud.PulseBag(); });
                }
                // the stones around it lose their hold: one or two come loose and roll into the gap / down the slope
                // (not in the loose bed: there every stone stays exactly where it lies until you take it)
                if (!loose && Scatter != null && Loose != null)
                {
                    int n = Scatter.TakeNear(hit, 0.42f, UnityEngine.Random.value < 0.5f ? 1 : 2, _picked);
                    var down = Downhill(hit); down.y = 0;
                    for (int i = 0; i < n; i++)
                    {
                        var t = _picked[i];
                        var at = new Vector3(t.M.m03, t.M.m13, t.M.m23);
                        var toGap = hit - at; toGap.y = 0;
                        Loose.Release(t.M, t.Mesh, t.Mat, t.Seed, toGap * 1.6f + down.normalized * 0.5f + Vector3.up * 0.4f);
                    }
                }
                for (int i = exact; i < got; i++)
                {
                    var spot = hit + (i == 0 ? Vector3.zero : Vector3.ProjectOnPlane(UnityEngine.Random.insideUnitSphere, Vector3.up) * Mathf.Min(0.45f, Session.Economy.DigRadius));
                    spot.y = Session.Field.SampleHeight(spot.x, spot.z) + 0.04f;
                    _fx.Pick(spot, bucket + UnityEngine.Random.insideUnitSphere * 0.05f, i * 0.05f, 0.62f + UnityEngine.Random.value * 0.2f,
                        () => { _snd.PlayAny(_snd.Pebble, 0.22f, 0.2f); _tool.Catch(1f); Hud.PulseBag(); });   // each stone clacks into the bucket and weighs it down
                }
            }
            else if (loose)
            {
                // a big scoop: every taken stone leaves the bed; the first dozen fly into the bucket one by one
                int lifted = Scatter.CommitPicked(_picked, Session.LastPickTaken);
                CollectAlbum(lifted);
                _fx.Dust(hit + Vector3.up * 0.15f, 0.5f + Session.Economy.DigRadius * 0.4f, new Color(0.88f, 0.8f, 0.66f, 0.45f), 2 + Mathf.RoundToInt(big));
                for (int i = 0; i < Mathf.Min(lifted, SinglePickMax); i++)
                {
                    var t = _picked[i];
                    var mat = t.Mat;
                    _fx.PickExact(t.M, t.Mesh, t.Mat, t.Seed, bucket + UnityEngine.Random.insideUnitSphere * 0.06f, i * 0.03f,
                        () => { PebbleClack(mat, 0.18f); _tool.Catch(0.8f); Hud.PulseBag(0.7f); });
                }
            }
            else
            {
                _fx.PebbleBurst(hit, Mathf.Clamp(2 + Mathf.RoundToInt(big * 5), 2, 16), Session.Economy.DigRadius, new Color(0.78f, 0.72f, 0.64f));
                _fx.Dust(hit + Vector3.up * 0.2f, 0.7f + Session.Economy.DigRadius * 0.6f, new Color(0.88f, 0.8f, 0.66f, 0.55f), 3 + Mathf.RoundToInt(big * 2));
                // a few pebbles fly into the bucket
                for (int i = 0; i < Mathf.Min(8, got); i++)
                    _fx.Fly(hit + UnityEngine.Random.insideUnitSphere * 0.2f, bucket, 0.32f + i * 0.03f, 0.5f, i * 0.03f, 0.55f, () => { _tool.Catch(0.7f); Hud.PulseBag(0.6f); });
            }
            Player.Shake = Mathf.Max(Player.Shake, 0.015f + big * 0.012f);
            FovPunch(-0.9f - big * 0.6f);
            if (big >= 2f && Settings.shake) _hitStop = Mathf.Max(_hitStop, 0.03f + (big - 2f) * 0.012f);   // 100+ stones: 2-4 frames
            Hud.Popup("+" + Texts.Count(got), new Vector2(0.53f, 0.52f));
            var ls = Session.LastScoop;
            if (ls.Lucky) { Hud.Toast(Texts.L("Glücksgriff! Doppelte Ladung", "Lucky scoop! Double load"), true); _snd.Play(_snd.Coin[0], 0.4f, 1.4f); }
            if (ls.JunkTotal > 0)
            {
                var parts = new List<string>();
                for (int i = 0; i < ls.Junk.Length; i++)
                    if (ls.Junk[i] > 0) parts.Add(ls.Junk[i] + "× " + (Texts.English ? _cfg.junk[i].nameEn : _cfg.junk[i].nameDe));
                Hud.Popup(string.Join(" · ", parts), new Vector2(0.53f, 0.47f));
                _snd.Play(_snd.Click, 0.3f, 1.6f);
            }
            if (eco.BagFull)
            {
                Hud.Toast(Texts.Name(eco.Container) + Texts.L(" voll! Am Silo mit E verkaufen", " full! Sell at the silo with E"), true, 2.4f);
                // the last stone makes it heavy: a big dip and a deep clunk
                _tool.Catch(2.6f);
                Hud.PulseBag(1.5f);
                FovPunch(-1.6f);
                _snd.Play(_snd.Crunch[0], 0.5f, 0.7f, 0.25f);
            }
        }

        string NearInteractable()
        {
            var p = Player.transform.position;
            if (Drive != null && Drive.Driving) return "driving";
            if (_dog != null && _dog.LookedAt(_cam.transform.position, _cam.transform.forward)) return "dog";   // only when you look at it
            if (Player.Climbing) return "climbing";
            if (Player.LadderNearby(out _) != null) return "ladder";
            if (Belts != null && Belts.Nearest(p, 2.8f) != null) return "hopper";
            if (Belts != null && Belts.NearBelt(_cam.transform.position, 1.9f, out _, out _)) return "belt";
            if (!Placing && Stations != null && Stations.Nearest(p, 3.2f) != null) return "station";
            if (Silo != null && Flat(p, Silo.position) < 6f) return "silo";
            if (SlotMachine != null && Flat(p, SlotMachine.position) < 1.7f) return "slots";
            if (SiteContainer != null && Flat(p, SiteContainer.position) < 5.6f) return "container";
            if (SortingTable != null && Flat(p, SortingTable.position) < 3.2f) return "sort";
            if (ScreenPlant != null && Flat(p, ScreenPlant.position) < 5.2f) return "plant";
            if (!Placing && Machines.Nearest(p, 2.6f) != null) return "machine";
            if (Drive != null && Drive.Vehicle != null && Drive.Near(p, 1.6f)) return "loader";
            if (Props != null && Props.Nearest(p, Player.transform.forward, 2.0f) != null) return "prop";
            return null;
        }

        static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        /// <summary>E at a machine: its skip goes into the bucket, stone by stone in the air.</summary>
        void UnloadMachine(MachineViews.Rig r)
        {
            var eco = Session.Economy;
            if (eco.BagFull)
            {
                Hud.Toast(Texts.Name(eco.Container) + Texts.L(" ist voll · erst verkaufen", " is full · sell first"));
                _snd.Play(_snd.Denied, 0.35f);
                return;
            }
            int got = Session.Machines.Unload(r.Rec, eco.Room);
            int added = eco.AddMachineStones(got);         // they stay machine stones (machine income when sold)
            if (added < got) r.Rec.stock += got - added;   // never lose stones
            Session.RollSorts(added);                      // rare sorts turn up while unloading too
            var bucket = _cam.transform.TransformPoint(new Vector3(-0.36f, -0.5f, 0.62f));
            var from = r.Arm != null ? r.Arm.BinWorld : r.Root.position + Vector3.up * 1.2f;
            int k = Mathf.Clamp(3 + Mathf.CeilToInt(Mathf.Log(1 + added, 2) * 2f), 3, 22);
            for (int i = 0; i < k; i++)
                _fx.Fly(from + UnityEngine.Random.insideUnitSphere * 0.25f, bucket, 0.45f + UnityEngine.Random.value * 0.1f, 1.0f, i * 0.025f, 0.55f);
            _snd.Play(_snd.Pour, 0.55f, 1.1f);
            _snd.PlayUi(_snd.JuicePop[UnityEngine.Random.Range(0, _snd.JuicePop.Length)], 0.6f);
            _squash.Pop(r.Root, 0.12f);
            for (int i = 1; i < Mathf.Min(5, 1 + added / 20); i++) _snd.PlayUi(_snd.JuicePick[Mathf.Min(i * 2, _snd.JuicePick.Length - 1)], 0.3f, 1f, i * 0.07f);
            _tool.Swing();
            Hud.Popup("+" + Texts.Count(added), new Vector2(0.53f, 0.52f));
            if (eco.BagFull) Hud.Toast(Texts.Name(eco.Container) + Texts.L(" voll · zum Silo oder Trichter", " full · to the silo or a hopper"), true, 2.2f);
        }

        void Sell(BeltView.Line hopper = null)
        {
            var eco = Session.Economy;
            if (State.bag <= 0)
            {
                Hud.Toast(Texts.L("Der Eimer ist leer · erst Kies graben", "The bucket is empty · dig some gravel first"));
                _snd.Play(_snd.Denied, 0.35f);
                return;
            }
            int n = State.bag, tipped = n;
            double v = hopper != null && hopper.Rec != null ? Session.SellBagInto(hopper.Rec, out tipped) : eco.SellBag();
            if (tipped <= 0)
            {
                // a full hopper takes nothing (it holds about a minute of its belt): the bucket goes on to the silo
                Hud.Toast(Texts.L("Trichter voll – das Band schafft nicht mehr · Eimer zum Silo oder Band ausbauen (U)",
                                  "Hopper full – the belt cannot take more · bucket to the silo or upgrade the belt (U)"));
                _snd.Play(_snd.Denied, 0.35f);
                return;
            }
            if (State.bag > 0)
                Hud.Toast(Texts.L($"Trichter voll: {Texts.Count(tipped)} gekippt · Rest zum Silo", $"Hopper full: {Texts.Count(tipped)} tipped · the rest to the silo"));
            n = tipped;
            if (hopper == null) _earnLog.Enqueue((Time.time, v));   // belt stones are logged when they reach the silo
            _tool.Pour();
            var target = hopper != null ? hopper.Intake : SiloChute != null ? SiloChute.position : Silo.position + Vector3.up * 1.5f;
            var from = _cam.transform.TransformPoint(new Vector3(-0.3f, -0.4f, 0.7f));
            int k = Mathf.Clamp(5 + Mathf.CeilToInt(Mathf.Log(1 + n, 2) * 2.4f), 5, 34);
            _moneyHold = 0.5f + k * 0.03f;
            _snd.Play(_snd.Pour, 0.7f);
            for (int i = 0; i < k; i++)
            {
                bool last = i == k - 1;
                _fx.Fly(from + UnityEngine.Random.insideUnitSphere * 0.15f, target + UnityEngine.Random.insideUnitSphere * 0.3f,
                    0.55f + UnityEngine.Random.value * 0.15f, 1.6f, i * 0.03f, 0.6f, last ? (Action)(() =>
                    {
                        if (hopper == null) SellLanded(target, v);
                        else { Belts.Pour(hopper, Mathf.Clamp(n / 2, 3, 120)); _snd.PlayAt(_snd.Thud, target, 0.4f, 0.9f, 30f); }
                    }) : null);
            }
            Save();
        }

        /// <summary>Downhill direction of the heap at p (from the field's height gradient).</summary>
        Vector3 Downhill(Vector3 p)
        {
            var f = Session.Field;
            float gx = f.SampleHeight(p.x + 0.6f, p.z) - f.SampleHeight(p.x - 0.6f, p.z);
            float gz = f.SampleHeight(p.x, p.z + 0.6f) - f.SampleHeight(p.x, p.z - 0.6f);
            return new Vector3(-gx, 0, -gz);
        }

        void BuyLoader()
        {
            if (Session.Loader.Buy() != BuyResult.Ok) { _snd.Play(_snd.Denied, 0.35f); return; }
            _snd.Play(_snd.Buy, 0.6f, 0.9f);
            _snd.Play(_snd.SiloRumble, 0.5f, 1.2f, 0.15f);
            Hud.Toast(Texts.L("RADLADER gekauft! E einsteigen · Linksklick Schaufel runter, in den Berg fahren", "WHEEL LOADER bought! E to get in · left click bucket down, drive into the mountain"), true, 5f);
            Hud.SetMoney(State.money, 0);
            _fx.CoinBurst(Drive.Vehicle.position + Vector3.up * 2.5f, 30);
            Save();
        }

        float _loaderCrunch, _loaderDust;
        bool _loaderFullToast;

        /// <summary>In the cab: mouse moves the bucket; lowered + driving forward into gravel fills it.</summary>
        void DriveLoader(float dt, Mouse mouse, Gamepad pad)
        {
            bool locked = Cursor.lockState == CursorLockMode.Locked || Application.isBatchMode;
            float dir = 0;
            if (mouse != null && locked) dir = (mouse.rightButton.isPressed ? 1 : 0) - (mouse.leftButton.isPressed ? 1 : 0);
            if (pad != null) dir += (pad.rightShoulder.isPressed ? 1 : 0) - (pad.leftShoulder.isPressed ? 1 : 0);
            if (dir != 0) Drive.MoveBucket(dir, dt);
            SpillFromBucket(dt);
            var ld = Session.Loader;
            Drive.SetLoad(ld.Fill, PebbleMeshes, ScatterMats != null && ScatterMats.Length > 0 ? ScatterMats : new[] { PebbleMat });
            if (!Drive.BucketDown || (Drive.Speed < 0.4f && !Drive.Pushing)) return;
            var bp = Drive.BucketPoint();
            if (!HasGravelNear(bp)) return;
            if (ld.Full)
            {
                Drive.Resist(3f);
                if (!_loaderFullToast) { _loaderFullToast = true; Hud.Toast(Texts.L("Schaufel voll! Rechtsklick heben und zum Silo oder Trichter fahren", "Bucket full! Right click to lift, then drive to the silo or a hopper")); _snd.Play(_snd.Denied, 0.3f, 0.8f); }
                return;
            }
            float push = Drive.Pushing ? 1f : Drive.Speed / VehicleDrive.MaxSpeed;
            int got = ld.Dig(bp.x, bp.z, 2.2f, 0.35f + push, dt);
            if (got <= 0) return;
            _loaderFullToast = false;
            Drive.Resist(0.9f + push * 1.6f);                                    // gravel pushes back
            Player.Shake = Mathf.Max(Player.Shake, 0.02f + push * 0.03f);
            _loaderCrunch -= dt;
            if (_loaderCrunch <= 0)
            {
                _loaderCrunch = 0.11f;
                _snd.PlayAny(_snd.Crunch, 0.45f + push * 0.3f, 0.15f);
                var side = Vector3.Cross(Vector3.up, Drive.Forward) * (UnityEngine.Random.value < 0.5f ? -1.3f : 1.3f);
                Loose?.Burst(bp + side + Vector3.up * 0.5f, side - Drive.Forward * 0.3f, 2, 1.8f);
            }
            _loaderDust -= dt;
            if (_loaderDust <= 0) { _loaderDust = 0.18f; _fx.Dust(bp + Vector3.up * 0.4f, 1.4f, new Color(0.85f, 0.78f, 0.66f, 0.55f), 4); }
            Session.CheckMilestones();
            Session.CheckSectors();
        }

        /// <summary>Tips the loader bucket into the silo or a hopper: a stream of stones, then the money.</summary>
        void DumpLoader(BeltView.Line hopper)
        {
            int n;
            double v = 0;
            if (hopper != null && hopper.Rec != null) n = Session.Loader.TipInto(hopper.Rec, Session.Network);   // paid in the silo
            else v = Session.Loader.Dump(out n);
            if (n <= 0)
            {
                if (hopper != null && Session.Loader.Load > 0) { Hud.Toast(Texts.L("Trichter voll – zum Silo fahren oder Band ausbauen (U)", "Hopper full – drive to the silo or upgrade the belt (U)")); _snd.Play(_snd.Denied, 0.35f); }
                return;
            }
            if (hopper == null) _earnLog.Enqueue((Time.time, v));
            if (Session.Loader.Load > 0) Hud.Toast(Texts.L($"Trichter voll: {Texts.Count(n)} gekippt · Rest zum Silo", $"Hopper full: {Texts.Count(n)} tipped · the rest to the silo"));
            Drive.Tip();
            Drive.SetLoad(Session.Loader.Fill, PebbleMeshes, ScatterMats != null && ScatterMats.Length > 0 ? ScatterMats : new[] { PebbleMat });
            var target = hopper != null ? hopper.Intake : SiloChute != null ? SiloChute.position : Silo.position + Vector3.up * 1.5f;
            var from = Drive.BucketCentre + Vector3.up * 1.2f;
            int k = Mathf.Clamp(14 + Mathf.CeilToInt(Mathf.Log(1 + n, 2) * 3f), 14, 60);
            _moneyHold = 0.9f + k * 0.02f;
            _snd.Play(_snd.Pour, 0.9f, 0.8f);
            _snd.Play(_snd.SiloRumble, 0.6f, 0.9f, 0.3f);
            for (int i = 0; i < k; i++)
            {
                bool last = i == k - 1;
                _fx.Fly(from + UnityEngine.Random.insideUnitSphere * 0.6f, target + UnityEngine.Random.insideUnitSphere * 0.5f,
                    0.7f + UnityEngine.Random.value * 0.2f, 2.4f, 0.35f + i * 0.02f, 1.0f, last ? (Action)(() =>
                    {
                        if (hopper == null) SellLanded(target, v);
                        else _snd.PlayAt(_snd.Thud, target, 0.6f, 0.8f, 35f);
                    }) : null);
            }
            Player.Shake = Mathf.Max(Player.Shake, 0.06f);
            Save();
        }

        // stones arriving in the silo over belts: summed up and shown every 1.2 s (big effect only for hand stones)
        double _siloAcc;
        long _siloHand;
        float _siloShowAt;

        void OnArrivedAtSilo(long hand, long machine, double v)
        {
            _siloAcc += v;
            _siloHand += hand;
            _earnLog.Enqueue((Time.time, v));
        }

        // plan 16 step 1.7: stones visibly fall off the belt head (into the silo or a station's hopper)
        float _dropFxBudget;

        void OnBeltDropped(BeltView.Line l)
        {
            if (_dropFxBudget < 1f) return;
            if ((l.Head - _cam.transform.position).sqrMagnitude > 45f * 45f) return;
            _dropFxBudget -= 1f;
            var hs = l.Last;
            var from = l.Head + hs.N * 0.25f;
            var to = from + hs.F * 0.5f + Vector3.down * (l.Station == null && l.Rec != null && l.Rec.target == 0 ? 2.2f : 1.3f);
            _fx.Fly(from, to, 0.42f, 0.25f, 0f, 0.55f);
        }

        // ------------------------------------------------------------------ loose stones in the bucket (plan 18 top 5)
        float _spillAcc, _spillHintAt;

        /// <summary>Too fast through a curve or over a bump with a full bucket: stones tumble out and lie on the ground
        /// again. A lifted bucket (top-heavy) spills more, a nearly empty one nothing. Driving becomes a skill.</summary>
        void SpillFromBucket(float dt)
        {
            var ld = Session.Loader;
            if (Drive == null || ld.Load <= 0 || ld.Fill < 0.25f) { _spillAcc = 0; return; }
            float curve = Mathf.Max(0f, Drive.LateralAccel - 3.2f);
            float bump = Mathf.Max(0f, Drive.Jolt - 12f) * 0.25f;
            float rate = (curve + bump) * ld.Fill * (Drive.BucketHigh ? 1.6f : 1f) * 6f;   // stones per second
            _spillAcc += rate * dt;
            int n = Mathf.FloorToInt(_spillAcc);
            if (n <= 0) return;
            _spillAcc -= n;
            var at = Drive.LoadPoint;
            var side = Vector3.Cross(Vector3.up, Drive.Forward) * (Mathf.Sign(Drive.Speed) >= 0 ? 1f : -1f);
            var drop = at + side * UnityEngine.Random.Range(-0.8f, 0.8f);
            int fell = ld.Spill(drop.x, drop.z, n);
            if (fell <= 0) return;
            if (Loose != null) Loose.Burst(at, side * UnityEngine.Random.Range(-1f, 1f) + Drive.Forward * 0.3f, Mathf.Min(4, fell), 2.4f);
            _snd.PlayAnyAt(_snd.Pebble, at, 0.35f, 0.2f, 25f);
            if (Time.time >= _spillHintAt)
            {
                Hud.Toast(Texts.L("Steine verschüttet – langsamer in die Kurve, Schaufel tief halten", "Stones spilled – slower into the curve, keep the bucket low"));
                _spillHintAt = Time.time + 25f;
            }
        }

        // ------------------------------------------------------------------ the works dog (plan 18)
        KW.Presentation.World.Dog _dog;

        void OnDogFetched(bool find)
        {
            var at = new Vector2(0.5f, 0.6f);
            if (find)
            {
                double v = Session.Economy.HandStonePrice * 25;
                Session.Economy.Earn(v);
                Hud.Toast(Texts.L($"Der Hund bringt etwas Glänzendes mit! +{Texts.Money(v)}", $"The dog brings something shiny! +{Texts.Money(v)}"), true, 2.6f);
                Hud.Confetti(12, at);
                Hud.SetMoney(State.money, 0);
            }
            else Hud.Popup(Texts.L("Braver Hund!", "Good boy!"), at);
        }

        // ------------------------------------------------------------------ the crow (plan 18)
        KW.Presentation.World.Crow _crow;

        void OnCrowOutcome(double value, bool saved)
        {
            if (saved)
            {
                Hud.Toast(Texts.L("Stein gerettet! Die Krähe lässt ihn fallen und haut ab", "Stone saved! The crow drops it and flees"), true, 2.4f);
                Hud.Confetti(14, new Vector2(0.5f, 0.6f));
            }
            else Hud.Toast(Texts.L($"Eine Krähe hat einen Stein vom Band geklaut ({Texts.Money(value)}) – wirf das nächste Mal (RMB)!",
                                   $"A crow stole a stone off the belt ({Texts.Money(value)}) – throw at it next time (RMB)!"), false, 3f);
        }

        // ------------------------------------------------------------------ cracking pebbles (plan 18 top 4)
        KW.Presentation.Feedback.CrackView _crack;
        double _crackValue;

        /// <summary>H / right stick: crack one pebble from the bucket with the hammer – a little surprise each time.</summary>
        void CrackPebble()
        {
            if (_crack == null)
            {
                _crack = new GameObject("Crack").AddComponent<KW.Presentation.Feedback.CrackView>();
                _crack.transform.SetParent(transform, false);
                _crack.Init(_cam.transform);
                _crack.Tapped += i => { _snd.Play(_snd.Thud, 0.35f, 1.5f + i * 0.12f); _snd.Play(_snd.Click, 0.4f, 0.8f + i * 0.1f); Player.Shake = Mathf.Max(Player.Shake, 0.02f); };
                _crack.Opened += OnCrackOpened;
            }
            if (_crack.Busy) return;
            if (State.Level("shov") < 2) { Hud.Toast(Texts.L("Den Hammer gibt es mit dem Spaten", "The hammer comes with the spade")); _snd.Play(_snd.Denied, 0.3f); return; }
            if (State.bag <= 0) { Hud.Toast(Texts.L("Erst einen Kiesel aufheben", "Pick up a pebble first")); _snd.Play(_snd.Denied, 0.3f); return; }
            if (!Session.Crack(out var kind, out _crackValue)) return;
            _crack.Play(kind);
        }

        void OnCrackOpened(KW.Core.GameSession.CrackKind kind)
        {
            _snd.Play(_snd.Crunch != null && _snd.Crunch.Length > 0 ? _snd.Crunch[0] : _snd.Click, 0.5f, 1.25f);
            var at = new Vector2(0.5f, 0.66f);
            string money = "+" + Texts.Money(_crackValue);
            switch (kind)
            {
                case KW.Core.GameSession.CrackKind.Druse:
                    Hud.Toast(Texts.L($"Eine Kristall-Druse! {money}", $"A crystal druse! {money}"), true, 2.6f);
                    Hud.Confetti(26, at);
                    if (_snd.JuiceUpgrade != null) _snd.PlayUi(_snd.JuiceUpgrade, 0.45f, 1.2f);
                    break;
                case KW.Core.GameSession.CrackKind.Gold:
                    Hud.Toast(Texts.L($"Eine Goldader! {money}", $"A gold vein! {money}"), true, 2.8f);
                    Hud.Confetti(40, at);
                    if (_snd.JuiceKaChing != null) _snd.PlayUi(_snd.JuiceKaChing, 0.5f);
                    break;
                case KW.Core.GameSession.CrackKind.Fossil:
                    Hud.Toast(Texts.L($"Ein Ammonit im Stein! {money}", $"An ammonite inside! {money}"), true, 3f);
                    Hud.Confetti(50, at);
                    if (_snd.JuiceChain != null) _snd.PlayUi(_snd.JuiceChain, 0.5f);
                    _snd.DuckFor(0.6f, 0.3f);
                    break;
                default:
                    Hud.Popup(Texts.L("innen grau · ", "plain grey · ") + money, at, true);
                    break;
            }
            if (kind != KW.Core.GameSession.CrackKind.Plain) { FovPunch(1f); _snd.Play(_snd.Ring, 0.35f, 1.3f, 0.05f); }
            _earnLog.Enqueue((Time.time, _crackValue));
            Hud.SetMoney(State.money, 0);
        }

        // ------------------------------------------------------------------ every sort sounds different (plan 18, top 3)
        /// <summary>Pitch, loudness and an extra "ring" per sort: slate clinks like porcelain, flint and quartz are glassy,
        /// basalt is a dull knock, limestone and sandstone soft. You hear what you picked without looking.</summary>
        static readonly Dictionary<string, (float pitch, float vol, float ring)> SortSound = new Dictionary<string, (float, float, float)>
        {
            ["granit"] = (1.0f, 1f, 0f), ["kalk"] = (0.86f, 0.8f, 0f), ["sandstein"] = (0.8f, 0.85f, 0f), ["basalt"] = (0.68f, 1.15f, 0f),
            ["gneis"] = (1.05f, 1f, 0f), ["flint"] = (1.32f, 0.9f, 0.35f), ["schiefer"] = (1.45f, 0.85f, 0.5f),
            ["quarz"] = (1.25f, 1f, 0.7f), ["achat"] = (1.18f, 1f, 0.9f), ["ammonit"] = (0.9f, 1.05f, 0.25f),
        };

        void PebbleClack(Material m, float vol)
        {
            string id = null;
            if (m != null) { int at = m.name.IndexOf("M_Hero_", StringComparison.Ordinal); if (at >= 0) id = m.name.Substring(at + 7).Replace(" (Instance)", ""); }
            if (id == null || !SortSound.TryGetValue(id, out var ss)) { _snd.PlayAny(_snd.Pebble, vol, 0.2f); return; }
            var clip = _snd.Pebble[UnityEngine.Random.Range(0, _snd.Pebble.Length)];
            _snd.Play(clip, vol * ss.vol, ss.pitch * (0.95f + UnityEngine.Random.value * 0.1f));
            if (ss.ring > 0f) _snd.Play(_snd.Click, vol * 0.5f * ss.ring, 2.1f * ss.pitch, 0.012f);   // a short glassy ring on top
        }

        // ------------------------------------------------------------------ pebble book (plan 18, top 4)
        readonly Dictionary<string, int> _albumBuf = new Dictionary<string, int>();

        /// <summary>The first n stones of _picked were taken by hand from the loose bed: each counts for its sort
        /// (the hero material says which, M_Hero_&lt;id&gt;); the first of a sort is a moment.</summary>
        void CollectAlbum(int n)
        {
            _albumBuf.Clear();
            for (int i = 0; i < n && i < _picked.Count; i++)
            {
                var m = _picked[i].Mat;
                if (m == null) continue;
                int at = m.name.IndexOf("M_Hero_", StringComparison.Ordinal);
                if (at < 0) continue;
                string id = m.name.Substring(at + 7).Replace(" (Instance)", "");
                _albumBuf[id] = _albumBuf.TryGetValue(id, out var k) ? k + 1 : 1;
            }
            foreach (var kv in _albumBuf)
            {
                bool commonBefore = Album.CommonComplete(State), allBefore = Album.AllComplete(State);
                if (!Album.Collect(State, kv.Key, kv.Value)) continue;
                int found = Album.Found(State);
                string name = Album.Name(kv.Key, Texts.English);
                string extra = !allBefore && Album.AllComplete(State) ? Texts.L(" · Buch komplett! +10 % Handwert", " · book complete! +10% hand value")
                             : !commonBefore && Album.CommonComplete(State) ? Texts.L(" · Seite komplett! +10 % Handwert", " · page complete! +10% hand value") : "";
                Hud.Toast(Texts.L($"Neu im Kieselbuch: {name} ({found}/{Album.Ids.Length}){extra}", $"New in the pebble book: {name} ({found}/{Album.Ids.Length}){extra}"), true, 3.5f);
                Hud.Confetti(Album.IsRare(kv.Key) || extra.Length > 0 ? 40 : 16, new Vector2(0.5f, 0.55f));
                if (_snd.JuiceUpgrade != null) _snd.PlayUi(_snd.JuiceUpgrade, 0.45f, Album.IsRare(kv.Key) ? 1.15f : 1f);
            }
        }

        // ------------------------------------------------------------------ photo mode (plan 18 "Stimmung")
        bool _photo;
        Transform _camParent;
        Vector3 _camLocalPos;
        Quaternion _camLocalRot;
        float _photoYaw, _photoPitch, _photoTimeScale = 1f;

        void TogglePhoto()
        {
            _photo = !_photo;
            if (_photo)
            {
                _camParent = _cam.transform.parent;
                _camLocalPos = _cam.transform.localPosition;
                _camLocalRot = _cam.transform.localRotation;
                _cam.transform.SetParent(null, true);
                var e = _cam.transform.eulerAngles;
                _photoYaw = e.y; _photoPitch = e.x > 180f ? e.x - 360f : e.x;
                _photoTimeScale = Time.timeScale;
                Time.timeScale = 0f;
                Hud.Visible = false;
                ShowPlayerBody(false);
                if (_tool != null) _tool.gameObject.SetActive(false);
                Player.InputEnabled = false;
            }
            else
            {
                _cam.transform.SetParent(_camParent, false);
                _cam.transform.localPosition = _camLocalPos;
                _cam.transform.localRotation = _camLocalRot;
                Time.timeScale = _photoTimeScale <= 0f ? 1f : _photoTimeScale;
                Hud.Visible = true;
                ShowPlayerBody(true);
                if (_tool != null) _tool.gameObject.SetActive(Drive == null || !Drive.Driving);
                Player.InputEnabled = true;
            }
        }

        /// <summary>Free fly camera with real time while the game time stands still: WASD, mouse, Q/E down/up, Shift fast.</summary>
        void UpdatePhoto(Keyboard kb, Mouse mouse, Gamepad pad)
        {
            float dt = Time.unscaledDeltaTime;
            var look = mouse != null ? mouse.delta.ReadValue() * 0.12f : Vector2.zero;
            if (pad != null) look += pad.rightStick.ReadValue() * 120f * dt;
            _photoYaw += look.x;
            _photoPitch = Mathf.Clamp(_photoPitch - look.y, -85f, 85f);
            _cam.transform.rotation = Quaternion.Euler(_photoPitch, _photoYaw, 0);
            var move = Vector3.zero;
            if (kb != null)
            {
                if (kb.wKey.isPressed) move += Vector3.forward;
                if (kb.sKey.isPressed) move += Vector3.back;
                if (kb.aKey.isPressed) move += Vector3.left;
                if (kb.dKey.isPressed) move += Vector3.right;
                if (kb.eKey.isPressed) move += Vector3.up;
                if (kb.qKey.isPressed) move += Vector3.down;
            }
            if (pad != null) { var st = pad.leftStick.ReadValue(); move += new Vector3(st.x, 0, st.y); }
            float speed = kb != null && kb.shiftKey.isPressed ? 14f : 4f;
            _cam.transform.position += _cam.transform.rotation * move * speed * dt;
        }

        Renderer[] _playerBody;
        bool _playerBodyShown = true;

        /// <summary>The first-person arms hang at the player's head; seen from the menu camera they were a big brown X.</summary>
        void ShowPlayerBody(bool on)
        {
            if (on == _playerBodyShown || Player == null) return;
            _playerBody ??= Player.GetComponentsInChildren<Renderer>(true);
            foreach (var r in _playerBody) if (r != null) r.enabled = on;
            _playerBodyShown = on;
        }

        // ------------------------------------------------------------------ throwing (plan 18, top 1)
        KW.Presentation.Player.StoneThrow _throw;
        /// <summary>Agent runs: behave as if the throw button were held (aim arc on screen); false = released.</summary>
        public static bool AgentAim;

        Vector3 ThrowFrom => _cam.transform.TransformPoint(new Vector3(0.18f, -0.12f, 0.35f));
        /// <summary>A little above the crosshair: a natural lob lands where you look at a few metres.</summary>
        Vector3 ThrowDir => Quaternion.AngleAxis(-7f, _cam.transform.right) * _cam.transform.forward;

        void UpdateThrow(bool can, Mouse mouse, Gamepad pad)
        {
            if (_throw == null) return;
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            bool held = can && State.bag > 0 && (AgentAim || (mouse != null && locked && mouse.rightButton.isPressed) || (pad != null && pad.leftTrigger.isPressed));
            if (held) { _throw.Aim(ThrowFrom, ThrowDir); return; }
            if (!_throw.Aiming) return;
            bool released = (mouse != null && mouse.rightButton.wasReleasedThisFrame) || (pad != null && pad.leftTrigger.wasReleasedThisFrame);
            _throw.StopAim();
            if (!released || !can || !Session.TakeThrow(out double value, out bool machine)) return;
            _throw.Throw(ThrowFrom, ThrowDir, value, machine);
            _snd.Play(_snd.Whoosh, 0.3f, 1.35f + UnityEngine.Random.value * 0.1f);
        }

        /// <summary>What a thrown stone moving from a to b is over: the silo intake, a hopper's mouth or a belt.</summary>
        KW.Presentation.Player.StoneThrow.Target ClassifyThrow(Vector3 a, Vector3 b)
        {
            var t = new KW.Presentation.Player.StoneThrow.Target();
            if (_crow != null && _crow.HitTest(a, b)) { t.Crow = true; return t; }   // the crow first: it sits right by the belt
            if (TouchesSilo(b)) { t.Hit = KW.Core.GameSession.ThrowHit.Silo; return t; }   // also on the way up
            if (b.y > a.y + 0.001f) return t;   // hopper and belt only on the way down
            var silo = SiloChute != null ? SiloChute.position : Silo != null ? Silo.position + Vector3.up * 1.5f : new Vector3(1e6f, 0, 0);
            if ((new Vector2(b.x - silo.x, b.z - silo.z).sqrMagnitude < 1.3f * 1.3f && Mathf.Abs(b.y - silo.y) < 1.2f))
            {
                t.Hit = KW.Core.GameSession.ThrowHit.Silo;
                return t;
            }
            if (Belts == null) return t;
            foreach (var l in Belts.Lines)
            {
                if (l.Rec == null) continue;
                var mouth = l.Intake;
                if (new Vector2(b.x - mouth.x, b.z - mouth.z).sqrMagnitude < 1.2f * 1.2f && b.y < mouth.y + 0.35f && b.y > mouth.y - 1.4f)
                {
                    t.Hit = KW.Core.GameSession.ThrowHit.Hopper;
                    t.Line = l;
                    return t;
                }
            }
            if (Belts.NearBelt(b, 0.35f, out var bl, out var along) || (TouchesBelt(b) && Belts.NearBelt(b, 1.2f, out bl, out along)))
            {
                t.Hit = KW.Core.GameSession.ThrowHit.Belt;
                t.Line = bl;
                t.Along = along;
            }
            return t;
        }

        readonly Collider[] _throwProbe = new Collider[8];

        /// <summary>Does a stone at p touch the silo (cone, legs, intake)? The whole silo is the "basket".</summary>
        bool TouchesSilo(Vector3 p)
        {
            if (Silo == null) return false;
            int n = Physics.OverlapSphereNonAlloc(p, 0.16f, _throwProbe, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (_throwProbe[i] != null && _throwProbe[i].transform.IsChildOf(Silo)) return true;
            return false;
        }

        /// <summary>Does a stone at p touch a belt's moving surface (any gurt collider)?</summary>
        bool TouchesBelt(Vector3 p)
        {
            int n = Physics.OverlapSphereNonAlloc(p, 0.18f, _throwProbe, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (_throwProbe[i] != null && _throwProbe[i].GetComponentInParent<KW.Presentation.World.BeltSurface>() != null) return true;
            return false;
        }

        void OnThrowLanded(KW.Presentation.Player.StoneThrow.Flight f, KW.Presentation.Player.StoneThrow.Target t, Vector3 at)
        {
            HopperRecord hopper = null;
            KW.Core.Economy.BeltLine line = null;
            float pos = 0f;
            if (t.Line is BeltView.Line bl)
            {
                if (t.Hit == KW.Core.GameSession.ThrowHit.Hopper) hopper = bl.Rec;
                else
                {
                    line = bl.Rec != null ? Session.Network.Line(bl.Rec) : Session.Network.Line(bl.Station);
                    if (line != null) pos = t.Along * (line.Length / Mathf.Max(0.1f, bl.Len));
                }
            }
            if (t.Crow && _crow != null)
            {
                _crow.Scare();
                var cvp = _cam.WorldToViewportPoint(at);
                Hud.Popup(Texts.L("Volltreffer! Krähe verscheucht", "Bullseye! Crow scared off"), cvp.z > 0 ? new Vector2(cvp.x, cvp.y) : new Vector2(0.5f, 0.6f), true);
                _snd.PlayUi(_snd.JuiceChain != null ? _snd.JuiceChain : _snd.Ring, 0.45f);
            }
            var r = Session.ThrowLanded(t.Hit, f.Value, f.Machine, hopper, line, pos);
            var hand = _cam.transform.TransformPoint(new Vector3(-0.3f, -0.4f, 0.7f));
            if (r == KW.Core.GameSession.ThrowHit.Miss)
            {
                // nothing is lost: the dog fetches it, or the stone hops back into the bucket
                if (_dog == null || !_dog.Fetch(at)) _fx.Fly(at, hand, 0.45f, 0.6f, 0.05f, 0.55f);
                if (t.Hit == KW.Core.GameSession.ThrowHit.Hopper)
                    Hud.Toast(Texts.L("Trichter voll – der Stein springt zurück in den Eimer", "Hopper full – the stone bounces back into the bucket"));
                return;
            }
            int c = Session.ThrowCombo;
            var vp = _cam.WorldToViewportPoint(at + Vector3.up * 0.4f);
            bool onScreen = vp.z > 0 && vp.x > 0.05f && vp.x < 0.95f && vp.y > 0.1f && vp.y < 0.9f;
            var where = onScreen ? new Vector2(vp.x, vp.y) : new Vector2(0.5f, 0.6f);
            string what = r == KW.Core.GameSession.ThrowHit.Silo ? "+" + Texts.Money(f.Value) : Texts.L("Treffer!", "Nice shot!");
            Hud.Popup(c > 1 ? $"{what}  ×{c}" : what, where, r == KW.Core.GameSession.ThrowHit.Silo);
            // the combo climbs the same pentatonic ladder as picking stones; every 10th hit a little fanfare
            if (_snd.JuicePick != null && _snd.JuicePick.Length > 0) _snd.PlayUi(_snd.JuicePick[Mathf.Clamp(c - 1, 0, _snd.JuicePick.Length - 1)], 0.5f);
            _snd.PlayAt(_snd.Click, at, 0.4f, 1.3f, 30f);
            _fx.Dust(at, 0.4f, new Color(0.85f, 0.8f, 0.7f, 0.4f), 3);
            if (c > 0 && c % 10 == 0)
            {
                if (_snd.JuiceChain != null) _snd.PlayUi(_snd.JuiceChain, 0.5f);
                Hud.Confetti(18, where);
            }
            if (r == KW.Core.GameSession.ThrowHit.Silo)
            {
                _earnLog.Enqueue((Time.time, f.Value));
                Hud.SetMoney(State.money, 0);
            }
        }

        // rare stone sorts (plan 16 step 3.1): a popup at the crosshair, more fuss the rarer it is
        float _rareCd;

        void OnRareStones(KW.Core.Config.StoneSortDef d, int k, double v)
        {
            string name = Texts.English ? d.nameEn : d.nameDe;
            string txt = (k > 1 ? $"{k}× " : "") + name + "! +" + Texts.Money(v);
            if (d.mult >= 10) Hud.Confetti(d.mult >= 50 ? 50 : 14, new Vector2(0.5f, 0.52f), d.mult >= 50 ? 1f : 0.6f);
            if (d.mult >= 50)
            {
                Hud.Toast(Texts.L($"FOSSIL! Ein Ammonit im Kies · +{Texts.Money(v)}", $"FOSSIL! An ammonite in the gravel · +{Texts.Money(v)}"), true, 3.5f);
                _snd.Play(_snd.Ring, 0.6f, 1.2f);
                _snd.Play(_snd.Buy, 0.6f, 0.8f);
                FovPunch(1.5f);
            }
            else if (Time.time >= _rareCd)
            {
                Hud.Popup(txt, new Vector2(0.5f, d.mult >= 10 ? 0.6f : 0.56f), true);
                _snd.PlayUi(_snd.Coin[0], d.mult >= 10 ? 0.45f : 0.25f, d.mult >= 10 ? 1.6f : 1.35f);
                if (d.mult >= 10) _snd.PlayUi(_snd.Coin[1 % _snd.Coin.Length], 0.35f, 1.9f, 0.08f);
                _rareCd = Time.time + 0.35f;
            }
            Hud.SetMoney(State.money, 0);
        }

        // a station's bunker runs full: tell the player once in a while what jams and how to get out of it
        float _jamHintAt = 20f;

        void CheckJams()
        {
            if (Time.time < _jamHintAt || Stations == null) return;
            foreach (var st in State.stations)
            {
                if (!Session.Network.BunkerFull(st)) continue;
                var d = _cfg.Station(st.type);
                string name = Texts.English ? d.nameEn : d.nameDe;
                // belts never jam any more (03.12.): a full station lets the rest pass – a hint, no alarm
                Hud.Toast(Texts.L($"{name} schafft nur {Texts.Rate(Session.Stations.Throughput(st))} Steine/s – der Rest läuft unverarbeitet weiter · ausbauen (E) bringt mehr Wert",
                                  $"{name} handles only {Texts.Rate(Session.Stations.Throughput(st))} stones/s – the rest runs on unprocessed · upgrade it (E) for more value"), false, 5f);
                _jamHintAt = Time.time + 300f;
                return;
            }
            _jamHintAt = Time.time + 5f;
        }

        void ShowSiloIncome()
        {
            CheckJams();
            _dropFxBudget = Mathf.Min(_dropFxBudget + Time.deltaTime * 10f, 10f);
            if (_siloAcc <= 0 || Time.time < _siloShowAt) return;
            var at = SiloChute != null ? SiloChute.position : Silo.position + Vector3.up * 1.5f;
            if (_siloHand > 0) SellLanded(at, _siloAcc);
            else
            {
                var sp = _cam.WorldToViewportPoint(at + Vector3.up * 1.5f);
                bool onScreen = sp.z > 0 && sp.x > 0.05f && sp.x < 0.95f && sp.y > 0.1f && sp.y < 0.9f;
                var from = onScreen ? new Vector2(sp.x, sp.y) : new Vector2(0.5f, 0.62f);
                if (onScreen) Hud.Popup("+" + Texts.Money(_siloAcc), from);
                // a few coins fly into the counter, quieter than a hand sale
                int fly = Mathf.Clamp(2 + Mathf.RoundToInt(Mathf.Log(1 + (float)_siloAcc * 10, 2) * 0.8f), 2, 8);
                Hud.CoinsToCounter(from, fly, i =>
                {
                    _snd.PlayUi(_snd.Coin[i % _snd.Coin.Length], 0.09f, 1.1f + i * 0.04f);
                    _snd.PlayUi(_snd.JuicePick[Mathf.Min(i + 2, _snd.JuicePick.Length - 1)], 0.16f);
                });
                Hud.PulseMoney();
                Hud.SetMoney(State.money, 0);
            }
            _siloAcc = 0;
            _siloHand = 0;
            _siloShowAt = Time.time + 1.2f;
        }

        void TipOntoBelt(BeltView.Line bl, KW.Core.Economy.BeltLine line, float along, float pos)
        {
            var eco = Session.Economy;
            if (State.Level("sorter") > 0) eco.SortJunk();
            int n = State.bag;
            if (n <= 0) return;
            double each = eco.BagValue / n;
            int fromMachines = eco.TakeBagMachine();
            if (n - fromMachines > 0) Session.Network.InsertAt(line, pos, n - fromMachines, each, false);
            if (fromMachines > 0) Session.Network.InsertAt(line, pos, fromMachines, each, true);
            State.bag = 0;
            State.stats.sales++;
            _tool.Pour();
            var target = Belts.PointOn(bl, along);
            var from = _cam.transform.TransformPoint(new Vector3(-0.3f, -0.4f, 0.7f));
            int k = Mathf.Clamp(4 + Mathf.CeilToInt(Mathf.Log(1 + n, 2) * 1.6f), 4, 18);
            for (int i = 0; i < k; i++)
                _fx.Fly(from + UnityEngine.Random.insideUnitSphere * 0.12f, target + bl.F * UnityEngine.Random.Range(-0.6f, 0.2f), 0.4f + UnityEngine.Random.value * 0.1f, 0.6f, i * 0.025f, 0.5f);
            _snd.Play(_snd.Pour, 0.6f, 1.05f);
            Save();
        }

        void TakeFromBelt(BeltView.Line bl, KW.Core.Economy.BeltLine line, float pos)
        {
            var eco = Session.Economy;
            if (eco.BagFull) { Hud.Toast(Texts.Name(eco.Container) + Texts.L(" ist voll", " is full")); _snd.Play(_snd.Denied, 0.35f); return; }
            if (!Session.Network.TakeAt(line, pos, 0.8f, out var st)) return;
            int fit = Mathf.Min(st.Count, eco.Room);
            State.bag += fit;
            if (st.Count > fit) Session.Network.InsertAt(line, st.Pos, st.Count - fit, st.Value / st.Count, st.Machine);   // the rest stays on
            var at = Belts.PointOn(bl, st.Pos * (bl.Len / Mathf.Max(0.1f, line.Length)));
            _fx.Fly(at, _cam.transform.TransformPoint(new Vector3(-0.3f, -0.4f, 0.7f)), 0.35f, 0.3f, 0f, 0.6f);
            _snd.Play(_snd.Click, 0.4f, 1.2f);
        }

        /// <summary>" · Stufe II · U → III: 120 €" – the belt's stage and what the next one costs (or what unlocks it).</summary>
        string StageInfo(KW.Core.Economy.BeltLine line)
        {
            var net = Session.Network;
            // belt scale: what runs now and how fast (belts carry everything since 03.12.; a stage only adds speed)
            string st = Texts.L($"  ·  Stufe {KW.Core.Economy.BeltNetwork.StageName(line.Stage)} · {Texts.Rate(line.Flow)} Steine/s · {net.SpeedOf(line):0.0} m/s",
                                $"  ·  stage {KW.Core.Economy.BeltNetwork.StageName(line.Stage)} · {Texts.Rate(line.Flow)} stones/s · {net.SpeedOf(line):0.0} m/s");
            if (line.Stage >= KW.Core.Economy.BeltNetwork.StageCount - 1) return st;
            string next = KW.Core.Economy.BeltNetwork.StageName(line.Stage + 1);
            var r = net.CanUpgrade(line);
            if (r == KW.Core.Economy.BuyResult.Locked)
                return st + Texts.L($" · {next} braucht „Bandmotoren“", $" · {next} needs \"Belt motors\"");
            return st + Texts.L($" · {InputGlyphs.Name("U")} → {next}: {Texts.Money(net.UpgradeCost(line))}", $" · {InputGlyphs.Name("U")} → {next}: {Texts.Money(net.UpgradeCost(line))}");
        }

        void UpgradeBelt(KW.Core.Economy.BeltLine line)
        {
            var net = Session.Network;
            var r = net.CanUpgrade(line);
            if (r != KW.Core.Economy.BuyResult.Ok)
            {
                Hud.Toast(r == KW.Core.Economy.BuyResult.Locked ? Texts.L("Nächste Band-Stufe: erst „Bandmotoren“ im Skilltree", "Next belt stage: buy \"Belt motors\" in the skill tree first")
                         : r == KW.Core.Economy.BuyResult.TooExpensive ? Texts.L("Noch zu teuer", "Not enough money yet") : Texts.L("Band ist voll ausgebaut", "Belt is fully upgraded"));
                _snd.Play(_snd.Denied, 0.35f);
                return;
            }
            double c = net.UpgradeCost(line);
            net.Upgrade(line);
            _snd.Play(_snd.Buy, 0.6f);
            Hud.SetMoney(State.money, 0); Hud.SnapMoney();
            Hud.Toast(Texts.L($"Band Stufe {KW.Core.Economy.BeltNetwork.StageName(line.Stage)} · {Texts.Rate(net.Capacity(line))} Steine/s", $"Belt stage {KW.Core.Economy.BeltNetwork.StageName(line.Stage)} · {Texts.Rate(net.Capacity(line))} stones/s"), true);
            Save();
        }

        /// <summary>Hopper display: stones waiting for the belt, and whether machines have to wait.</summary>
        string HopperInfo(KW.Core.Economy.HopperRecord h)
        {
            long w = Session.Network.Backlog(h);
            if (w <= 0) return "";
            return Texts.L($"  ·  im Trichter {Texts.Count(w)}", $"  ·  {Texts.Count(w)} in the hopper")
                   + (Session.Network.CanAccept(h) ? "" : Texts.L(" – voll, Maschinen warten", " – full, machines wait"));
        }

        void SellLanded(Vector3 at, double v)
        {
            _snd.PlayAt(_snd.SiloRumble, at, 0.6f, 1f, 45f);
            _squash.Pop(Silo, Mathf.Clamp(0.04f + 0.012f * Mathf.Log10(1f + (float)v), 0.04f, 0.1f));   // the silo swallows it
            int coins = Mathf.Clamp(6 + Mathf.RoundToInt(Mathf.Log(1 + (float)v * 20, 2) * 3), 6, 60);
            _fx.CoinBurst(at + Vector3.up * 0.4f, coins);
            _fx.Dust(at, 1.6f, new Color(0.85f, 0.8f, 0.7f, 0.6f), 6);
            for (int i = 0; i < 6; i++) _snd.PlayAt(_snd.Coin[i % _snd.Coin.Length], at, 0.5f, 1f + i * 0.04f, 45f, i * 0.05f);
            _snd.PlayUi(_snd.JuiceKaChing, 0.55f);
            var sp = _cam.WorldToViewportPoint(at + Vector3.up * 1.5f);
            var from = sp.z > 0 ? new Vector2(sp.x, sp.y) : new Vector2(0.5f, 0.6f);
            Hud.Popup("+" + Texts.Money(v), from, true);
            Hud.SetMoney(State.money, 0);
            Hud.PulseMoney();
            // coins fly into the cash counter, each one clinks a little higher
            int fly = Mathf.Clamp(4 + Mathf.RoundToInt(Mathf.Log(1 + (float)v * 10, 2) * 1.6f), 4, 22);
            // each coin landing in the counter is a key press one step higher: the sale "plays" a little run
            Hud.CoinsToCounter(from, fly, i =>
            {
                _snd.PlayUi(_snd.Coin[i % _snd.Coin.Length], 0.16f, 1.05f + i * 0.035f);
                _snd.PlayUi(_snd.JuicePick[Mathf.Min(i, _snd.JuicePick.Length - 1)], 0.32f);
            });
            Player.Shake = Mathf.Max(Player.Shake, 0.03f);
            FovPunch(1.2f);
            _moneyHold = 0;
        }

        readonly KW.Presentation.Feedback.Squash _squash = new KW.Presentation.Feedback.Squash();

        // ------------------------------------------------------------------ pick chain (reward feel, user 02.12.)
        int _chain;
        float _chainAt = -99f;
        float ChainWindow => Mathf.Max(0.9f, Session.Economy.DigCooldown * 2.4f);

        /// <summary>
        /// Every grab is a satisfying key-press "thock"; grabs in quick succession climb a pentatonic scale (it always
        /// sounds like a melody), the HUD shows the chain and every 25th grab plays a little run and pops.
        /// </summary>
        void PickChain(int got)
        {
            float now = Time.time;
            _chain = now - _chainAt <= ChainWindow ? _chain + 1 : 1;
            _chainAt = now;
            int n = _snd.JuicePick.Length;
            int i = _chain - 1;
            int step = i < n ? i : n - 5 + (i - (n - 5)) % 5;     // climb, then keep circling the top of the scale
            _snd.PlayUi(_snd.JuicePick[step], 0.5f + 0.1f * Mathf.Log10(1 + got), 1f);
            Hud.SetChain(_chain);
            if (_chain % 25 == 0)
            {
                _snd.PlayUi(_snd.JuiceChain, 0.6f);
                Hud.Popup(Texts.L($"KETTE ×{_chain}!", $"CHAIN ×{_chain}!"), new Vector2(0.56f, 0.6f), true);
                Hud.Confetti(_chain >= 100 ? 45 : 18, new Vector2(0.5f, 0.5f), 0.8f);
                FovPunch(-1.6f);
                Player.Shake = Mathf.Max(Player.Shake, 0.03f);
            }
        }

        // ------------------------------------------------------------------ slot machine "Steinreich"
        Transform _lever;
        Quaternion _leverRest = Quaternion.identity;
        readonly Transform[] _reels = new Transform[3];
        readonly bool[] _reelRunning = new bool[3];
        readonly float[] _reelAngle = new float[3];        // degrees turned since the rest pose (cabinet drums)
        readonly Quaternion[] _reelRest = new Quaternion[3];
        readonly Vector3[] _reelAxis = new Vector3[3];        // the drum axis (cabinet left-right) in the reel's own space
        const float ReelStep = 60f;                          // six symbols per drum (build_slot_machine.py)
        readonly float[] _reelTarget = { -1f, -1f, -1f };   // angle the drum runs on to (the page's result), -1 = none
        readonly int[] _reelSym = new int[3];
        /// <summary>Symbol on drum slot k of reel 0 (build_slot_machine.py: reel i starts 2 slots further).</summary>
        static readonly string[] DrumSyms = { "diamant", "ammonit", "achat", "schaufel", "quarz", "kiesel" };

        /// <summary>Drum angle that shows this result symbol on the pay line (turning +60° brings slot k+1 to the front).</summary>
        float DrumAngle(int reel, int symbol)
        {
            var syms = _cfg.slots?.symbols;
            if (syms == null || symbol < 0 || symbol >= syms.Length) return -1f;
            for (int k = 0; k < 6; k++) if (DrumSyms[(k + 2 * reel) % 6] == syms[symbol].id) return k * ReelStep;
            return -1f;
        }
        float _leverT = -1f;

        Light _slotLight;
        float _slotParty;          // > 0: the cabinet's lights party after a win (seconds left)
        int _slotPartyLevel;

        void HookSlots()
        {
            var sp = Shop.Slots;
            sp.Snd = _snd;             // the page plays lever, reels, riser, bells, coins and fanfare itself
            sp.InView = () => Shop.IsOpen && Shop.Current == ShopPanel.Tab.Slots;
            // BuildUi (language change) calls this again with a new panel: the old spin is gone, the yard parts stay
            for (int i = 0; i < 3; i++) _reelRunning[i] = false;
            if (_lever != null) { _lever.localRotation = _leverRest; _leverT = -1f; }
            if (SlotMachine != null && _slotLight == null)
            {
                _lever = Deep(SlotMachine, "Lever");
                if (_lever != null) _leverRest = _lever.localRotation;
                for (int i = 0; i < 3; i++) {
                    _reels[i] = Deep(SlotMachine, "Reel_" + i);
                    if (_reels[i] == null) continue;
                    _reelRest[i] = _reels[i].localRotation;
                    // the FBX keeps Blender's object rotation, so the reel's local X is not its axle: use the cabinet's X
                    _reelAxis[i] = Quaternion.Inverse(_reels[i].localRotation) * Vector3.right;
                }
                // a warm light in the marquee: chases while spinning, goes wild after a win
                var lg = new GameObject("SlotLight");
                lg.transform.SetParent(SlotMachine, false);
                lg.transform.localPosition = new Vector3(0, 1.6f, -0.6f);
                _slotLight = lg.AddComponent<Light>();
                _slotLight.type = LightType.Point;
                _slotLight.range = 4.5f;
                _slotLight.intensity = 0.6f;
                _slotLight.color = new Color(1f, 0.85f, 0.55f);
                _slotLight.shadows = LightShadows.None;
            }
            sp.Started += s =>
            {
                Save();                                    // the bet is gone: no reloading a lost spin
                _leverT = 0f;
                for (int i = 0; i < 3; i++) { _reelRunning[i] = true; _reelTarget[i] = -1f; }
                _reelSym[0] = s.A; _reelSym[1] = s.B; _reelSym[2] = s.C;
                Hud.SetMoney(State.money - s.Win, 0);
            };
            sp.ReelStopped += i => { _reelRunning[i] = false; _reelTarget[i] = DrumAngle(i, _reelSym[i]); };
            sp.Finished += s =>
            {
                Hud.SetMoney(State.money, 0);
                if (s.Win <= 0) return;
                int level = s.Jackpot ? 4 : s.Multiplier >= 50 ? 3 : s.Multiplier >= 10 ? 2 : 1;
                _slotParty = level == 1 ? 1.2f : level == 2 ? 2.5f : level == 3 ? 3.5f : 6f;
                _slotPartyLevel = level;
                if (SlotMachine != null)
                {
                    // coins spill out of the tray in the yard
                    var tray = SlotMachine.TransformPoint(new Vector3(0, 0.35f, -0.4f));
                    _fx.CoinBurst(tray, level == 1 ? 6 : level == 2 ? 20 : level == 3 ? 35 : 60);
                }
                if (level >= 3) { Player.Shake = Mathf.Max(Player.Shake, 0.05f); FovPunch(1.5f); }
            };
        }

        /// <summary>The cabinet in the yard: the lever swings down and back, the drums turn until their reel stops,
        /// the marquee light chases while spinning and goes wild (rainbow for the jackpot) after a win.</summary>
        void AnimateSlotMachine(float dt)
        {
            if (!Shop.IsOpen || Shop.Current != ShopPanel.Tab.Slots) _snd.SlotSpin(false);   // the rattle only with the reels in view
            if (_leverT >= 0f && _lever != null)
            {
                _leverT += dt;
                float k = _leverT < 0.18f ? _leverT / 0.18f : Mathf.Clamp01(1f - (_leverT - 0.18f) / 0.45f);
                _lever.localRotation = _leverRest * Quaternion.Euler(-65f * Mathf.SmoothStep(0, 1, k), 0, 0);
                if (_leverT > 0.65f) { _leverT = -1f; _lever.localRotation = _leverRest; }
            }
            bool spinning = false;
            for (int i = 0; i < 3; i++)
            {
                if (_reels[i] == null) continue;
                float rest = Mathf.Repeat(_reelAngle[i], ReelStep);
                if (_reelRunning[i]) { _reelAngle[i] += 900f * dt; spinning = true; }
                else if (_reelTarget[i] >= 0f)
                {
                    // the drum runs on (forwards) to the symbol the page shows and clicks in
                    float left = Mathf.Repeat(_reelTarget[i] - _reelAngle[i], 360f);
                    float step = Mathf.Min(left, Mathf.Max(90f, left * 6f) * dt);
                    if (left - step < 0.05f) { _reelAngle[i] = _reelTarget[i]; _reelTarget[i] = -1f; }
                    else _reelAngle[i] += step;
                }
                else if (rest > 0.01f)
                {
                    // the drum runs on to the next symbol and clicks in (eases out), so a symbol sits on the pay line
                    float left = ReelStep - rest;
                    float step = Mathf.Min(left, Mathf.Max(90f, left * 9f) * dt);
                    _reelAngle[i] = step >= left - 0.01f ? Mathf.Round(_reelAngle[i] / ReelStep + 0.5f) * ReelStep : _reelAngle[i] + step;
                }
                else continue;
                _reelAngle[i] = Mathf.Repeat(_reelAngle[i], 360f);
                _reels[i].localRotation = _reelRest[i] * Quaternion.AngleAxis(_reelAngle[i], _reelAxis[i]);
            }
            if (_slotLight == null) return;
            float t = Time.time;
            if (_slotParty > 0f)
            {
                _slotParty -= dt;
                _slotLight.color = _slotPartyLevel == 4 ? Color.HSVToRGB(Mathf.Repeat(t * 1.3f, 1f), 0.8f, 1f)
                    : ((int)(t * 10f) % 2 == 0 ? new Color(1f, 0.8f, 0.3f) : new Color(1f, 0.95f, 0.8f));
                _slotLight.intensity = (_slotPartyLevel >= 3 ? 3.5f : 2.2f) * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(t * 14f)));
                _slotLight.range = _slotPartyLevel >= 3 ? 9f : 6f;
            }
            else
            {
                _slotLight.color = new Color(1f, 0.85f, 0.55f);
                _slotLight.intensity = spinning ? 1.2f + 0.6f * Mathf.Sin(t * 25f) : 0.55f + 0.1f * Mathf.Sin(t * 2f);
                _slotLight.range = 4.5f;
            }
        }

        void ToggleShop()
        {
            if (Shop.IsOpen)
            {
                Shop.Close();
                Hud.Visible = true;
                if (!Application.isBatchMode) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
                _snd.Play(_snd.Click, 0.4f, 0.8f);
            }
            else
            {
                Shop.Open();
                Hud.Visible = false;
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
                Hud.Toast($"{Texts.Name(_cfg.Skill(id))} · {Texts.L("Stufe", "Level")} {State.Level(id)}", true);
                if (id == "silo") Silos?.Sync(true);   // the works grows: one more silo per level
            }
            else
            {
                _snd.Play(_snd.Denied, 0.4f);
                Hud.Toast(r == BuyResult.TooExpensive ? Texts.L("Noch zu teuer", "Not enough cash yet") : r == BuyResult.Locked ? Texts.L("Erst die Fähigkeit darüber kaufen", "Buy the skill above first") : Texts.L("Schon ausgebaut", "Already maxed"));
            }
        }

        /// <summary>A big slide near the player is a moment (plan 18 top 2): a deep rumble, a dust cloud rolling down,
        /// a hard shake, extra stones tumbling and a headline. Smaller slides keep their normal pebble patter.</summary>
        void UpdateAvalanche(float dt)
        {
            _avalancheCd -= dt;
            if (_avalanche > 600f && _avalancheCd <= 0f)
            {
                var at = _avalancheSum / Mathf.Max(1f, _avalanche);
                int n = Mathf.RoundToInt(_avalanche);
                _avalancheCd = 9f;
                float d = Vector3.Distance(at, Player.transform.position);
                float k = Mathf.Clamp01(1.2f - d / 35f);
                Player.Shake = Mathf.Max(Player.Shake, 0.05f + 0.1f * k);
                _snd.Play(_snd.Thud, 0.55f + 0.35f * k, 0.55f);
                _snd.Play(_snd.SiloRumble, 0.35f + 0.3f * k, 0.6f, 0.05f);
                _snd.PlayAny(_snd.Pebble, 0.4f * k, 0.3f);
                _snd.DuckFor(0.8f, 0.3f);
                var down = Downhill(at);
                for (int i = 0; i < 7; i++)
                    _fx.Dust(at + down * (i * 0.9f) + UnityEngine.Random.insideUnitSphere * 1.2f + Vector3.up * 0.4f, 1.4f + i * 0.15f, new Color(0.88f, 0.8f, 0.66f, 0.5f), 2);
                if (Loose != null && d < 30f) for (int i = 0; i < 4; i++) Loose.Burst(at + UnityEngine.Random.insideUnitSphere * 1.5f, down, 2, 3.2f);
                Hud.Toast(Texts.L($"STEINRUTSCH! {Texts.Count(n)} Steine in Bewegung – unten liegen sie griffbereit",
                                  $"ROCKSLIDE! {Texts.Count(n)} stones on the move – they lie ready at the bottom"), true, 3f);
                FovPunch(1.2f);
            }
            float decay = Mathf.Exp(-dt / 1.5f);
            _avalanche *= decay;
            _avalancheSum *= decay;
        }

        void OnSlid(int from, int to, int n)
        {
            var f = Session.Field;
            var a = new Vector3(f.CellX(from), f.CellHeight(from), f.CellZ(from));
            float d = Vector3.Distance(a, Player.transform.position);
            if (d > 45) return;
            _slideNear += n * Mathf.Clamp01(1.3f - d / 40f);
            if (d < 35f) { _avalanche += n; _avalancheSum += a * n; }
            if (_slideFxBudget <= 0) return;
            _slideFxBudget -= 1;
            var b = new Vector3(f.CellX(to), f.CellHeight(to), f.CellZ(to));
            // rolling stones: real ones close by, particles further away
            if (Loose != null && d < 30)
            {
                var dir = (b - a);
                dir.y = 0;
                Loose.Burst(a, dir, Mathf.Min(2, 1 + n / 12), 2.2f);
            }
            else _fx.PebbleBurst(a + Vector3.up * 0.1f, Mathf.Min(3, 1 + n / 8), 0.6f, new Color(0.78f, 0.72f, 0.64f));
            if (UnityEngine.Random.value < 0.25f) _fx.Dust((a + b) * 0.5f + Vector3.up * 0.2f, 0.9f, new Color(0.88f, 0.8f, 0.66f, 0.45f), 1);
        }

        void UpdateGoal()
        {
            if (State.goal >= Goals.All.Length) { UpdateOrder(); return; }
            var g = Goals.All[State.goal];
            float p = Mathf.Clamp01(g.Progress(State));
            Hud.SetGoal(Texts.L($"Auftrag {State.goal + 1} von {Goals.All.Length} · Belohnung {Texts.Money(g.Reward)}", $"Job {State.goal + 1} of {Goals.All.Length} · Reward {Texts.Money(g.Reward)}"), Texts.L(g.Title, g.TitleEn), Texts.L(g.Hint, g.HintEn), p, p >= 1);
            if (p >= 1)
            {
                State.money += g.Reward;
                State.stats.earned += g.Reward;
                State.goal++;
                Hud.Toast(Texts.L("Auftrag erledigt · +", "Job done · +") + Texts.Money(g.Reward), true, 2.4f);
                _snd.Play(_snd.Buy, 0.5f, 1.12f);
                Hud.PulseMoney();
            }
        }

        /// <summary>After the tutorial: delivery orders keep a short-term goal on screen at all times.</summary>
        void UpdateOrder()
        {
            Session.TickOrders(Time.deltaTime);
            var o = State.order;
            if (o == null || !o.active)
            {
                Hud.SetGoal(Texts.L("Lieferaufträge", "Delivery orders"), Texts.L("Das Telefon klingelt gleich …", "The phone is about to ring …"),
                    Texts.L("Neue Kunden melden sich in wenigen Sekunden.", "New customers call in a few seconds."), 0, false);
                return;
            }
            var c = KW.Core.Economy.Orders.Customers[o.customer];
            long key = o.baseline * 31 + o.customer + o.amount * 7;
            if (key != _orderSeen)
            {
                {
                    _snd.Play(_snd.Ring, 0.55f);
                    string what = o.grade >= 0 ? KW.Core.Economy.Grades.All[o.grade].de : "Steine";
                    string whatEn = o.grade >= 0 ? KW.Core.Economy.Grades.All[o.grade].en.ToLowerInvariant() : "pebbles";
                    Hud.Toast(Texts.L($"Neuer Auftrag: {c.de} braucht {Texts.Count(o.amount)} {what}", $"New order: {c.en} needs {Texts.Count(o.amount)} {whatEn}"), true, 3f);
                }
                _orderSeen = key;
            }
            long done = KW.Core.Economy.Orders.Progress(State);
            int sec = Mathf.CeilToInt(o.timeLeft);
            string clock = $"{sec / 60}:{sec % 60:00}";
            Hud.SetGoal(Texts.L($"Lieferauftrag · Bonus {Texts.Money(o.reward)} · noch {clock}", $"Delivery order · bonus {Texts.Money(o.reward)} · {clock} left"),
                Texts.L(c.de, c.en),
                o.grade >= 0
                    ? Texts.L($"{Texts.Count(done)} / {Texts.Count(o.amount)} {KW.Core.Economy.Grades.All[o.grade].de} {c.what} – aus der Halde an der Siebanlage",
                              $"{Texts.Count(done)} / {Texts.Count(o.amount)} {KW.Core.Economy.Grades.All[o.grade].en.ToLowerInvariant()} {c.whatEn} – from the stockpile at the screening plant")
                    : Texts.L($"{Texts.Count(done)} / {Texts.Count(o.amount)} Steine {c.what} – am Silo, Trichter oder übers Band verkaufen",
                              $"{Texts.Count(done)} / {Texts.Count(o.amount)} pebbles {c.whatEn} – sell or ship by truck"),
                o.amount > 0 ? done / (float)o.amount : 0, false);
        }

        long _orderSeen;
        float _slowmo;   // seconds of slow motion left (diamond moment)
        float _hitStop;  // seconds of hit-stop left (big scoop)
        float _sandAcc;  // sand grains still to emit from the blade
        Material _hoverMat;
        float _hoverPulse;

        /// <summary>
        /// Bare hands: the stone you would pick glows softly (a slightly bigger additive copy of it), so it is clear
        /// that you take this one stone. Gone once a tool takes several stones per scoop.
        /// </summary>
        void HoverStone(bool aimHit, Vector3 hit)
        {
            if (!aimHit || Scatter == null || Session.Economy.BagFull || Menu.IsOpen || Shop.IsOpen) return;
            if (!Scatter.Peek(hit, 0.3f, out var m, out var mesh, out int sort)) return;
            // a rare stone lying in the loose bed always shows itself (name + worth), with any tool
            bool rare = sort >= 0 && _cfg.sorts != null && sort < _cfg.sorts.Length;
            if (!rare && Session.Economy.Shovel.perScoop > 1) return;
            if (rare && _promptFree)
            {
                var d = _cfg.sorts[sort];
                Hud.SetPrompt(Texts.L(d.nameDe + " aufheben", "Pick up the " + d.nameEn.ToLowerInvariant()), Texts.L($"{d.mult:0}-facher Wert", $"{d.mult:0}× value"), "LMB");
            }
            if (_hoverMat == null)
            {
                _hoverMat = new Material(DustMat) { name = "M_StoneHover" };
                _hoverMat.SetFloat("_Blend", 2f);
                _hoverMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _hoverMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                _hoverMat.SetFloat("_ZWrite", 0f);
                _hoverMat.SetTexture("_BaseMap", Texture2D.whiteTexture);
            }
            _hoverPulse += Time.unscaledDeltaTime * 4f;
            float a = (rare ? 0.3f : 0.16f) + (rare ? 0.12f : 0.07f) * Mathf.Sin(_hoverPulse * (rare ? 1.6f : 1f));
            _hoverMat.SetColor("_BaseColor", rare ? new Color(1f, 0.78f, 0.3f, a) : new Color(1f, 0.85f, 0.55f, a));
            var grown = m * Matrix4x4.Scale(Vector3.one * 1.07f);
            Graphics.RenderMesh(new RenderParams(_hoverMat) { shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off }, mesh, 0, grown);
        }
        readonly List<PebbleScatter.Taken> _picked = new List<PebbleScatter.Taken>();
        readonly List<int> _pickCells = new List<int>(), _pickSlots = new List<int>();
        bool _promptFree;   // nothing else uses the action line this frame (the rare-stone hint may)

        /// <summary>What the player stands on: 0 gravel/sand (terrain), 1 concrete/wood, 2 steel.</summary>
        int Surface()
        {
            var p = Player.transform.position;
            if (!Physics.Raycast(p + Vector3.up * 0.4f, Vector3.down, out var hit, 1.2f, ~0, QueryTriggerInteraction.Ignore)) return 0;
            var t = hit.collider.transform;
            if (t.name.StartsWith("Chunk_")) return 0;
            for (int i = 0; i < 3 && t != null; i++, t = t.parent)
            {
                var n = t.name;
                if (n.Contains("Walkway") || n.Contains("Silo") || n.Contains("Screen") || n.Contains("Ladder") || n.Contains("Belt")
                    || n.Contains("Hopper") || n.Contains("Crane") || n.Contains("Loader") || n.Contains("Truck") || n.Contains("Steel")) return 2;
            }
            return 1;
        }

        void OnStep(float speed)
        {
            int f = Surface();
            float v = Mathf.Lerp(0.16f, 0.34f, Mathf.InverseLerp(2f, 8f, speed));
            if (f == 0)
            {
                // thin sand in the yard is quieter and brighter than deep gravel on the heap
                var p = Player.transform.position;
                float depth = Mathf.Clamp01(Session.Field.SampleHeight(p.x, p.z) / 0.6f);
                _snd.PlayAny(_snd.StepGravel, v * Mathf.Lerp(0.7f, 1.1f, depth), 0.12f);
                if (depth > 0.5f && UnityEngine.Random.value < 0.25f) _snd.PlayAny(_snd.Pebble, v * 0.35f, 0.3f);   // a stone rolls away
            }
            else if (f == 2) _snd.PlayAny(_snd.StepMetal, v * 0.8f, 0.06f);
            else _snd.PlayAny(_snd.StepHard, v * 0.9f, 0.1f);
            // a full bucket rattles with every step: the stones in it shift
            if (_tool.FillShown > 0.25f && UnityEngine.Random.value < 0.55f)
                _snd.PlayAny(_snd.Pebble, 0.05f + 0.07f * _tool.FillShown, 0.3f);
        }
        float _fovKick, _fovVel;   // FOV punch spring (degrees)
        /// <summary>Kicks the camera FOV: negative zooms in for a moment (impact), positive opens up (release).</summary>
        public void FovPunch(float deg) { if (Settings.shake) _fovVel += deg * 28f; }

        void OnOrderFinished(int result, KW.Core.Economy.OrderRecord o)
        {
            var c = KW.Core.Economy.Orders.Customers[o.customer];
            if (result > 0)
            {
                Hud.Toast(Texts.L($"Auftrag für {c.de} erfüllt · Bonus +", $"Order for {c.en} delivered · bonus +") + Texts.Money(o.reward), true, 3f);
                for (int i = 0; i < 4; i++) _snd.Play(_snd.Coin[i % _snd.Coin.Length], 0.45f, 1.05f + i * 0.08f, i * 0.07f);
                _snd.Play(_snd.Buy, 0.5f, 1.2f, 0.3f);
                if (Silo != null) { _fx.CoinBurst(Silo.position + Vector3.up * 3f, 22); _squash.Pop(Silo, 0.08f); }
                Hud.PulseMoney();
                Hud.Confetti(45, new Vector2(0.5f, 0.4f));
            }
            else
            {
                Hud.Toast(Texts.L($"{c.de}: Lieferzeit abgelaufen – der nächste Kunde ruft gleich an", $"{c.en}: time is up – the next customer calls soon"), false, 2.6f);
                _snd.Play(_snd.Denied, 0.3f, 0.8f);
            }
            Save();
        }

        /// <summary>"Greifarm" / "Greifarm II" / "Greifarm III".</summary>
        string MachineName(KW.Core.Economy.MachineRecord m) =>
            Texts.Name(_cfg.Machine(m.type)) + (m.level > 0 ? " " + KW.Core.Economy.Machines.LevelName(m.level) : "");

        /// <summary>Prompt tail at a machine: "· U → II: 355 € (×2 Tempo)" or what the next stage needs.</summary>
        /// <summary>Block F roles in the machine info: the suction pipe likes flat gravel, the diggers loosen slopes – with the factor of the spot it digs at now.</summary>
        string MachineRoleInfo(KW.Core.Economy.MachineRecord m)
        {
            if (!KW.Core.Economy.Machines.HasGroundRole(m.type)) return "";
            var ms = Session.Machines;
            var g = ms.GroundAt(ms.Target(m));
            float f = KW.Core.Economy.Machines.GroundFactor(m.type, g);
            string where = g == KW.Core.Economy.Machines.Ground.Flat ? Texts.L("flacher Kies", "flat gravel")
                : g == KW.Core.Economy.Machines.Ground.Steep ? Texts.L("Hang", "slope") : Texts.L("normaler Grund", "normal ground");
            string like = m.type == "vac" ? Texts.L("stark auf flachem Kies", "strong on flat gravel") : Texts.L("löst Hänge", "loosens slopes");
            return $"  ·  {like} · {where} ×{f:0.##}";
        }

        string MachineUpgradeInfo(KW.Core.Economy.MachineRecord m)
        {
            var ms = Session.Machines;
            if (m.level >= KW.Core.Economy.Machines.MaxLevel) return "";
            string next = KW.Core.Economy.Machines.LevelName(m.level + 1);
            double gain = KW.Core.Economy.Machines.LevelRate[m.level + 1] / KW.Core.Economy.Machines.LevelRate[m.level];
            if (ms.CanUpgrade(m) == BuyResult.Locked)
            {
                var tech = _cfg.Skill("tech_" + m.type);
                return Texts.L($"  ·  Stufe {next} ab {Texts.Name(tech)} {KW.Core.Economy.Machines.LevelTech[m.level + 1]}",
                               $"  ·  stage {next} needs {Texts.Name(tech)} {KW.Core.Economy.Machines.LevelTech[m.level + 1]}");
            }
            return Texts.L($"  ·  {InputGlyphs.Name("U")} → {next}: {Texts.Money(ms.UpgradeCost(m))} (×{gain:0.#} Tempo)",
                           $"  ·  {InputGlyphs.Name("U")} → {next}: {Texts.Money(ms.UpgradeCost(m))} (×{gain:0.#} speed)");
        }

        void UpgradeMachine(MachineViews.Rig r)
        {
            var res = Session.Machines.CanUpgrade(r.Rec);
            if (res != BuyResult.Ok || !Session.Machines.Upgrade(r.Rec))
            {
                _snd.Play(_snd.Denied, 0.35f);
                if (res == BuyResult.TooExpensive) Hud.Toast(Texts.L("Zu wenig Geld für den Ausbau", "Not enough money for the upgrade"));
                return;
            }
            Machines.ApplyLevel(r);
            _snd.Play(_snd.Buy, 0.6f, 0.95f);
            _snd.Play(_snd.Thud, 0.45f, 0.8f, 0.08f);
            _fx.Dust(r.Root.position + Vector3.up, 2.2f, new Color(0.88f, 0.8f, 0.66f, 0.5f), 8);
            _fx.CoinBurst(r.Root.position + Vector3.up * 1.8f, 10);
            _squash.Pop(r.Root, 0.28f);
            Hud.Confetti(r.Rec.level >= 2 ? 50 : 30, new Vector2(0.5f, 0.55f));
            Hud.Toast(Texts.L($"{MachineName(r.Rec)}! Gräbt jetzt ×{KW.Core.Economy.Machines.LevelRate[r.Rec.level]:0} so schnell",
                              $"{MachineName(r.Rec)}! Now digs ×{KW.Core.Economy.Machines.LevelRate[r.Rec.level]:0} as fast"), true, 2.6f);
            Hud.SetMoney(State.money, 0);
            Hud.SnapMoney();
            Save();
        }

        int[] _fleetStates;
        float _fleetStatesAge = 99f, _skipFullToastAt = -999f;
        int _skipsFullSeen;

        /// <summary>Machine states, recounted twice a second (HUD hint, fleet page).</summary>
        public int[] FleetStates
        {
            get
            {
                if (_fleetStates == null || _fleetStatesAge > 0.5f) { _fleetStates = Session.Machines.CountStates(); _fleetStatesAge = 0; }
                return _fleetStates;
            }
        }

        void UpdateHint()
        {
            _fleetStatesAge += Time.unscaledDeltaTime;
            Session.Income.Sample(State.stats.playSeconds, State.stats.earned, State.stats.machineEarned);
            int full = FleetStates[(int)KW.Core.Economy.MachineState.SkipFull];
            if (full > _skipsFullSeen && Time.unscaledTime - _skipFullToastAt > 90f)
            {
                // block F "less babysitting": a machine that stops because its skip is full is news, once in a while
                _skipFullToastAt = Time.unscaledTime;
                Hud.Toast(Texts.L("Eine Mulde ist voll – die Maschine steht. Leeren (E) oder an einen Trichter stellen",
                                  "A skip is full – the machine has stopped. Empty it (E) or set it next to a hopper"), false, 3f);
                _snd.Play(_snd.Denied, 0.18f, 1.25f);
            }
            _skipsFullSeen = full;
            string id = Session.Economy.CheapestAvailable();
            if (full > 0 && !Shop.IsOpen)
                Hud.SetHint(Texts.L(full == 1 ? "1 Mulde voll – Maschine steht · E leeren oder Band bauen" : $"{full} Mulden voll – Maschinen stehen · E leeren oder Band bauen",
                                    full == 1 ? "1 skip full – machine stopped · E to empty or build a belt" : $"{full} skips full – machines stopped · E to empty or build a belt"));
            else if (FleetStates[(int)KW.Core.Economy.MachineState.BeltJammed] >= 3 && !Shop.IsOpen)
            {
                // the belt is the bottleneck: machines dig, but their hopper is full (block F, seen in a real save: 14 of 16)
                int j = FleetStates[(int)KW.Core.Economy.MachineState.BeltJammed];
                Hud.SetHint(Texts.L($"{j} Maschinen warten an vollen Trichtern · Band ausbauen ({InputGlyphs.Name("U")}) oder zweites Band",
                                    $"{j} machines wait at full hoppers · upgrade the belt ({InputGlyphs.Name("U")}) or add a second one"));
            }
            else if (id != null && Session.Economy.CanBuy(id) == BuyResult.Ok && !Shop.IsOpen)
                Hud.SetHint($"{Texts.L("Genug Geld für", "You can afford")}: {Texts.Name(_cfg.Skill(id))} ({Texts.Money(Session.Economy.NextCost(id))}) · T");
            else Hud.SetHint(null);
        }

        // ------------------------------------------------------------------ treasures, junk, milestones
        double RatePerSec()
        {
            double perMin = 0;
            foreach (var e in _earnLog) perMin += e.v;
            return perMin / 60.0;
        }

        static string MilestoneText(double fraction) =>
            Texts.Percent(fraction, fraction < 0.0001 ? 3 : fraction < 0.001 ? 2 : fraction < 0.01 ? 1 : 0);

        void BuildTreasures()
        {
            Treasures = new GameObject("Treasures").AddComponent<TreasureView>();
            Treasures.transform.SetParent(transform, false);
            var m = TreasureMats ?? new Material[0];
            Material M(int i) => i < m.Length && m[i] != null ? m[i] : PebbleMat;
            Treasures.Gold = M(0); Treasures.Bronze = M(1); Treasures.Silver = M(2); Treasures.Crystal = M(3);
            Treasures.Dark = M(4); Treasures.Bone = M(5); Treasures.Agate = M(6); Treasures.Diamond = M(7);
            Treasures.FindMeshes = FindMeshes;
            Treasures.Init(Session, Player.transform);
            Session.Revealed += f =>
            {
                if (f.kind < 0)
                {
                    // the needle in the haystack: slow motion, a shake, a long high chord and a light beam to follow
                    Hud.Toast(Texts.L("DER DIAMANT liegt frei! Folge dem Lichtstrahl", "THE DIAMOND is uncovered! Follow the beam of light"), true, 5f);
                    _snd.Play(_snd.Buy, 0.8f, 1.5f);
                    _snd.Play(_snd.Buy, 0.6f, 2.0f, 0.35f);
                    _snd.Play(_snd.Ring, 0.25f, 1.6f, 0.7f);
                    _slowmo = 1.8f;
                    _snd.DuckFor(4f, 0.3f);
                    Player.Shake = Mathf.Max(Player.Shake, 0.06f);
                }
                else { Hud.Toast(Texts.L("Da glänzt etwas im Kies!", "Something is glinting in the gravel!"), true); _snd.Play(_snd.Coin[1], 0.5f, 1.2f); }
            };
            Treasures.PickedUp += (f, v, where) =>
            {
                string name = f.kind < 0 ? Texts.L("DER DIAMANT", "THE DIAMOND") : (Texts.English ? _cfg.finds[f.kind].nameEn : _cfg.finds[f.kind].nameDe);
                Hud.Toast(name + " · +" + Texts.Money(v), true, f.kind < 0 ? 5f : 2.6f);
                _fx.CoinBurst(where, f.kind < 0 ? 60 : 20);
                if (f.kind < 0) { _slowmo = 1.4f; Player.Shake = Mathf.Max(Player.Shake, 0.05f); _snd.Play(_snd.Buy, 0.7f, 1.25f, 0.2f); }
                _snd.Play(_snd.Buy, 0.6f);
                for (int i = 0; i < 4; i++) _snd.Play(_snd.Coin[i % _snd.Coin.Length], 0.4f, 1f + i * 0.05f, i * 0.06f);
                Hud.SetMoney(State.money, 0);
                Hud.PulseMoney();
                Save();
            };
            Treasures.GlitterAppeared += where =>
            {
                Hud.Toast(Texts.L("Ein Glitzerkiesel ist aufgetaucht!", "A glitter pebble appeared!"), true);
                _snd.Play(_snd.Coin[2], 0.5f, 1.5f);
            };
            Treasures.GlitterCaught += (rush, v, where) =>
            {
                _fx.CoinBurst(where, 40);
                _snd.Play(_snd.Buy, 0.6f, 1.1f);
                if (rush) Hud.Toast(Texts.L("Kiesrausch: 30 Sekunden dreifacher Preis!", "Gravel rush: triple price for 30 seconds!"), true, 3f);
                else { Hud.Toast(Texts.L("Glitzerkiesel: Geldregen! +", "Glitter pebble: money shower! +") + Texts.Money(v), true, 3f); Hud.PulseMoney(); }
            };
        }

        void OnMilestone(int index, double reward)
        {
            var m = _cfg.milestones[index];
            Hud.Toast(Texts.L("Meilenstein: ", "Milestone: ") + MilestoneText(m.fraction)
                      + Texts.L(" des Bergs abgetragen · +", " of the mountain removed · +") + Texts.Money(reward), true, 3.5f);
            _snd.Play(_snd.Buy, 0.7f, 0.9f);
            _fx.CoinBurst(Player.transform.position + Player.transform.forward * 2f + Vector3.up * 1.5f, 30);
            Hud.PulseMoney();
            Hud.Confetti(90, new Vector2(0.5f, 0.35f), 1.2f);
            FovPunch(2f);
        }

        void SortJunk()
        {
            double v = Session.Economy.SortJunk();
            if (v <= 0) { Hud.Toast(Texts.L("Kein Kram im Behälter", "No junk in the container")); _snd.Play(_snd.Denied, 0.35f); return; }
            Hud.Toast(Texts.L("Sortiert · +", "Sorted · +") + Texts.Money(v), true);
            _squash.Pop(SortingTable, 0.1f);
            _snd.Play(_snd.Click, 0.5f);
            _snd.Play(_snd.Coin[0], 0.4f, 1f, 0.08f);
            _earnLog.Enqueue((Time.time, v));
            Hud.SetMoney(State.money, 0);
            Hud.PulseMoney();
        }

        void RadioSell()
        {
            if (State.bag <= 0) { Hud.Toast(Texts.L("Behälter ist leer", "Container is empty")); return; }
            double v = Session.Economy.SellBag();
            _earnLog.Enqueue((Time.time, v));
            _snd.Play(_snd.Click, 0.5f, 0.7f);
            _snd.Play(_snd.Buy, 0.5f, 1f, 0.4f);
            Hud.Toast(Texts.L("Per Funk verkauft · +", "Sold by radio · +") + Texts.Money(v), true);
            Hud.SetMoney(State.money, 0);
            Hud.PulseMoney();
        }

        float _beepTimer;
        void DetectorBeep(float dt, float signal)
        {
            if (signal <= 0) return;
            _beepTimer -= dt;
            if (_beepTimer > 0) return;
            _beepTimer = Mathf.Lerp(1.2f, 0.12f, signal);
            _snd.Play(_snd.Click, 0.15f + 0.2f * signal, 1.4f + signal);
        }

        /// <summary>Test hook: sort junk as if standing at the table.</summary>
        public void TestSortJunk() => SortJunk();

        // ------------------------------------------------------------------ machines
        double _offlineSeconds, _offlineMoney, _machineEarnedSeen;
        float _machineLogTimer, _popupCd;
        string _placeType;
        MachineViews.Rig _moving;
        BeltView.Line _movingHopper;   // R at a hopper: the ghost moves it, its belt is rebuilt from the new spot

        // ------------------------------------------------------------------ route tool (plan 17 step 3)
        const string RouteType = "belt-route";
        const float RoutePricePerMetre = 0.5f, RouteMaxSection = 30f, RouteMinSection = 1.5f, RouteMaxSlope = 40f;
        BeltView.Line _routing;
        readonly List<Vector3> _routePts = new List<Vector3>();
        float _routeLift;
        LineRenderer _routeLr;

        void BeginRoute(BeltView.Line line)
        {
            if (line == null || line.Rec == null) return;
            _routing = line;
            _routePts.Clear();
            _routeLift = 0;
            BeginPlacement(RouteType, null);
        }

        static float RouteLength(Vector3 start, List<Vector3> pts, Vector3 end)
        {
            float len = 0; var a = start;
            foreach (var p in pts) { len += Vector3.Distance(a, p); a = p; }
            return len + Vector3.Distance(a, end);
        }

        static bool SectionOk(Vector3 a, Vector3 b)
        {
            float d = Vector3.Distance(a, b);
            float horiz = new Vector2(b.x - a.x, b.z - a.z).magnitude;
            return d >= RouteMinSection && d <= RouteMaxSection && Mathf.Abs(b.y - a.y) <= horiz * Mathf.Tan(RouteMaxSlope * Mathf.Deg2Rad) + 0.01f;
        }

        void UpdateRoute(Keyboard kb, Mouse mouse, Gamepad pad)
        {
            var line = _routing;
            var rec = line.Rec;
            var start = line.Tail;
            var last = _routePts.Count > 0 ? _routePts[_routePts.Count - 1] : start;
            var ray = new Ray(_cam.transform.position, _cam.transform.forward);
            bool hit = Terrain.Raycast(ray, 40f, out var p);
            // height: Ctrl + wheel (or LB/RB) in 0.5 m steps, relative to the last point
            float wheel = mouse != null ? mouse.scroll.ReadValue().y : 0;
            if (kb != null && kb.ctrlKey.isPressed && Mathf.Abs(wheel) > 0.01f) _routeLift += Mathf.Sign(wheel) * 0.5f;
            if (pad != null && pad.rightShoulder.wasPressedThisFrame) _routeLift += 0.5f;
            if (pad != null && pad.leftShoulder.wasPressedThisFrame) _routeLift -= 0.5f;
            var head = Belts.HeadPoint(rec.target, last.x, last.z);
            bool snapHead = hit && Flat(p, head) < 6f;
            var cand = snapHead ? head : new Vector3(p.x, Mathf.Max(p.y + 0.9f, last.y + _routeLift), p.z);
            bool valid = hit && SectionOk(last, cand);
            bool canFinish = snapHead ? valid : SectionOk(last, head);
            float total = RouteLength(start, _routePts, snapHead ? head : cand) + (snapHead ? 0 : Vector3.Distance(cand, head));
            double cost = total * RoutePricePerMetre;
            // ghost: the route so far (white) + the next section (green/red)
            if (_routeLr == null)
            {
                _routeLr = new GameObject("RouteGhost").AddComponent<LineRenderer>();
                _routeLr.widthMultiplier = 0.9f;
                _routeLr.numCornerVertices = 2;
                _routeLr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            _routeLr.enabled = hit;
            _routeLr.sharedMaterial = valid ? GhostOk : GhostBad;
            _routeLr.positionCount = _routePts.Count + 2 + (snapHead ? 0 : 1);
            int k = 0;
            _routeLr.SetPosition(k++, start + Vector3.up * 0.25f);
            foreach (var q in _routePts) _routeLr.SetPosition(k++, q + Vector3.up * 0.25f);
            _routeLr.SetPosition(k++, cand + Vector3.up * 0.25f);
            if (!snapHead) _routeLr.SetPosition(k++, head + Vector3.up * 0.25f);
            string why = !hit ? Texts.L("Auf den Boden zielen", "Aim at the ground")
                : !valid ? Texts.L($"Abschnitt {Vector3.Distance(last, cand):0.0} m · erlaubt {RouteMinSection:0.#}–{RouteMaxSection:0} m, höchstens {RouteMaxSlope:0}° steil",
                                   $"Section {Vector3.Distance(last, cand):0.0} m · allowed {RouteMinSection:0.#}–{RouteMaxSection:0} m, at most {RouteMaxSlope:0}° steep")
                : snapHead ? Texts.L("Rastet am Ziel ein", "Snaps to the target")
                : Texts.L($"Höhe {cand.y - p.y:0.0} m (Strg+Mausrad)", $"Height {cand.y - p.y:0.0} m (Ctrl+wheel)");
            _placePrompt = (Texts.L($"Band verlegen · {total:0.0} m · {Texts.Money(cost)}", $"Route the belt · {total:0.0} m · {Texts.Money(cost)}")
                            + Texts.L($" · Linksklick Ecke · {InputGlyphs.Name("Done")} fertig · Rechtsklick zurück", $" · Left click corner · {InputGlyphs.Name("Done")} done · Right click back"), why);
            bool place = (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked)
                         || (pad != null && pad.rightTrigger.wasPressedThisFrame);
            bool back = (mouse != null && mouse.rightButton.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);
            bool done = (kb != null && kb.spaceKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (back)
            {
                if (_routePts.Count > 0) { _routePts.RemoveAt(_routePts.Count - 1); _routeLift = 0; _snd.Play(_snd.Click, 0.3f, 0.9f); }
                else EndPlacement(true);
                return;
            }
            if (place)
            {
                if (!valid) { _snd.Play(_snd.Denied, 0.35f); return; }
                if (snapHead) { FinishRoute(); return; }
                if (_routePts.Count >= 8) { Hud.Toast(Texts.L("Höchstens 8 Ecken", "At most 8 corners")); return; }
                _routePts.Add(cand);
                _routeLift = 0;
                _snd.Play(_snd.Click, 0.45f, 1.15f);
                return;
            }
            if (done)
            {
                if (!canFinish) { _snd.Play(_snd.Denied, 0.35f); Hud.Toast(Texts.L("Letztes Stück zum Ziel zu lang oder zu steil", "Last piece to the target too long or too steep")); return; }
                FinishRoute();
            }
        }

        void FinishRoute()
        {
            var line = _routing;
            var rec = line.Rec;
            float total = RouteLength(line.Tail, _routePts, Belts.HeadPoint(rec.target, (_routePts.Count > 0 ? _routePts[_routePts.Count - 1] : line.Tail).x, (_routePts.Count > 0 ? _routePts[_routePts.Count - 1] : line.Tail).z));
            double cost = total * RoutePricePerMetre;
            if (State.money + 1e-9 < cost) { _snd.Play(_snd.Denied, 0.35f); Hud.Toast(Texts.L("Noch zu teuer", "Not enough money yet")); return; }
            State.money -= cost;
            var path = new float[_routePts.Count * 3];
            for (int i = 0; i < _routePts.Count; i++) { path[i * 3] = _routePts[i].x; path[i * 3 + 1] = _routePts[i].y; path[i * 3 + 2] = _routePts[i].z; }
            rec.path = path.Length > 0 ? path : null;
            Belts.Rebuild(line);
            CollectLadders();
            EndPlacement(false);
            Hud.SetMoney(State.money, 0); Hud.SnapMoney();
            _snd.Play(_snd.Buy, 0.55f);
            _snd.Play(_snd.Thud, 0.5f, 0.9f);
            Hud.Toast(Texts.L($"Band verlegt · {total:0} m", $"Belt routed · {total:0} m"), true);
            Save();
        }

        float _removeHold;

        void RemoveBelt(BeltView.Line line)
        {
            if (line == null || line.Rec == null) return;
            var at = line.Intake;
            Session.Network.Flush(Session.Network.Line(line.Rec));   // stones on it run off into its target
            double refund = Session.Belts.Remove(line.Rec);
            Belts.Remove(line);
            CollectLadders();
            Hud.SetMoney(State.money, 0); Hud.SnapMoney();
            _snd.Play(_snd.Thud, 0.6f, 0.8f);
            _snd.Play(_snd.Buy, 0.4f, 0.8f);
            _fx.Dust(at, 2.4f, new Color(0.88f, 0.8f, 0.66f, 0.55f), 12);
            Hud.Toast(Texts.L($"Band abgebaut · +{Texts.Money(refund)}", $"Belt taken down · +{Texts.Money(refund)}"), true);
            Save();
        }

        void BeginHopperMove(BeltView.Line line)
        {
            if (line == null || line.Rec == null) return;
            _movingHopper = line;
            BeginPlacement(KW.Core.Economy.Belts.Type, null);
        }
        bool Placing => _placeType != null;

        void BuildMachines()
        {
            Machines = new GameObject("Machines").AddComponent<MachineViews>();
            Machines.transform.SetParent(transform, false);
            Machines.Prefabs = MachinePrefabs;
            Machines.Materials = MachineMaterials;
            Machines.GhostOk = GhostOk;
            Machines.GhostBad = GhostBad;
            Machines.PebbleMeshes = PebbleMeshes;
            Machines.PebbleMat = PebbleMat;
            Machines.PileMats = ScatterMats != null && ScatterMats.Length > 0 ? ScatterMats : new[] { PebbleMat };
            Machines.LaserMat = LaserMat;
            Machines.RopeMat = RopeMat;
            // night shift first, so the machines stand on the terrain they left behind
            _offlineMoney = Session.RunOffline(_offlineSeconds);
            _machineEarnedSeen = State.stats.machineEarned;
            Machines.Init(Session, _fx, _snd, Terrain, Scatter, Player.transform);
            Machines.Delivered += OnMachineDelivered;
            Session.Network.ArrivedAtSilo += OnArrivedAtSilo;
            Session.RareStones += OnRareStones;
            if (Silo != null) KW.Presentation.World.SiloBoard.Create(Silo, State);   // LED board: euros and stones per minute
            if (Silo != null)
            {
                var intake = SiloChute != null ? SiloChute.position : Silo.position;
                Session.Network.SiloX = intake.x;
                Session.Network.SiloZ = intake.z;
                Session.Network.Remeasure();
            }
            Machines.Explosion += (p, k) => { if (k > 0) Player.Shake = Mathf.Max(Player.Shake, 0.09f * k); };
            Belts = new GameObject("Belts").AddComponent<BeltView>();
            Belts.transform.SetParent(transform, false);
            var beltMats = new Dictionary<string, Material>();
            foreach (var m in MachineMaterials ?? new Material[0]) if (m != null) beltMats[m.name.Replace("M_", "")] = m;
            CollectLadders();
            Hall = new GameObject("Hall").AddComponent<HallView>();
            Hall.transform.SetParent(transform, false);
            Hall.Init(beltMats);
            KW.Presentation.World.FloorPaint.Build(Hall.transform, Session.Field);   // design pass 03.12.: tyre tracks, walkway lines
            KW.Presentation.World.Surroundings.Build(transform, Session.Field, beltMats, GravelMat);   // road, stockpiles, masts, trees outside
            Atmosphere = new GameObject("HallAir").AddComponent<HallAtmosphere>();
            Atmosphere.transform.SetParent(transform, false);
            Atmosphere.Init(_cam, Player.transform, VolumeMat, MoteMat);
            // design pass 03.12.: time of day (golden hour, dusk with lamps, blue hour)
            var day = new GameObject("DayCycle").AddComponent<KW.Presentation.World.DayCycle>();
            day.transform.SetParent(transform, false);
            day.Init(Atmosphere.Volume);
            Atmosphere.SetQuality(Mathf.Clamp(Settings.quality, 0, 2));
            Customers = new GameObject("Customers").AddComponent<CustomerTruckView>();
            Customers.transform.SetParent(transform, false);
            Customers.Init(Session, _snd, Player.transform, CustomerTruckPrefab, beltMats);
            Props = new GameObject("PropUse").AddComponent<PropUse>();
            Props.transform.SetParent(transform, false);
            var propRoot = GameObject.Find("Props");
            Props.Init(propRoot != null ? propRoot.transform : null, _snd, Player.transform);
            CraneView = new GameObject("Crane").AddComponent<CraneView>();
            CraneView.transform.SetParent(transform, false);
            CraneView.Init(Session, _snd, Player.transform, Silo, beltMats);
            Silos = new GameObject("SiloRing").AddComponent<SiloRing>();
            Silos.transform.SetParent(transform, false);
            Silos.Init(Session, Silo, _fx, _snd, Player.transform, beltMats);
            Drive = new GameObject("Drive").AddComponent<VehicleDrive>();
            Drive.transform.SetParent(transform, false);
            var loaderProp = GameObject.Find("Props/WheelLoader");
            Drive.Init(loaderProp != null ? loaderProp.transform : null, Session, Player);
            Drive.Park(2f, -15.5f, 90f);   // free spot in the yard, bucket to the east (the original spot pinned it to the fence)
            if (State.loaderParked) Drive.Park(State.loaderX, State.loaderZ, State.loaderYaw);   // where the player left it
            Belts.SetAudio(_snd, Player.transform);
            Belts.Init(Session, Silo, beltMats, PebbleMeshes, ScatterMats != null && ScatterMats.Length > 0 ? ScatterMats : new[] { PebbleMat }, GhostOk, GhostBad);
            Session.Network.LengthOf = Belts.LengthFor;   // the core measures along the real belts
            Belts.Dropped += OnBeltDropped;
            Session.Network.Remeasure();
            // plan 18: a crow comes now and then to steal a stone off a belt
            _crow = new GameObject("Crow").AddComponent<KW.Presentation.World.Crow>();
            _crow.transform.SetParent(transform, false);
            _crow.Init(Session, Belts, Player.transform, ScatterMats != null && ScatterMats.Length > 0 ? ScatterMats[0] : PebbleMat,
                       RockMeshes != null && RockMeshes.Length > 0 ? RockMeshes[0] : null);
            _crow.Outcome += OnCrowOutcome;
            // plan 18: the works dog, at home in front of the site office
            _dog = new GameObject("Dog").AddComponent<KW.Presentation.World.Dog>();
            _dog.transform.SetParent(transform, false);
            var dogHome = SiteContainer != null ? SiteContainer.position + new Vector3(3.5f, 0, 3.2f) : new Vector3(-10.5f, 0, -11.5f);
            _dog.Init(Session, Player.transform, dogHome, RockMeshes != null && RockMeshes.Length > 0 ? RockMeshes[0] : null,
                      ScatterMats != null && ScatterMats.Length > 0 ? ScatterMats[0] : PebbleMat);
            _dog.Fetched += OnDogFetched;
            // plan 18 "Hof-Stufen": big bags pile up with the stones sold, flags at the door with the first milestone
            var yard = new GameObject("YardGrowth").AddComponent<KW.Presentation.World.YardGrowth>();
            yard.transform.SetParent(transform, false);
            yard.Init(Session, Silo != null ? Silo.position : new Vector3(14f, 0, -15f));
            // staff cars: one per two machines, they drive in and park in the painted bays (design pass 03.12.)
            var cars = new GameObject("StaffCars").AddComponent<KW.Presentation.World.StaffCars>();
            cars.transform.SetParent(transform, false);
            var anchorList = new List<Vector3>();
            if (SiteContainer != null) anchorList.Add(SiteContainer.position);
            if (Silo != null) anchorList.Add(Silo.position);
            anchorList.Add(Silo != null ? Silo.position + new Vector3(13f, 0, -10f) : new Vector3(27f, 0, -25f));   // big bag yard
            anchorList.Add(new Vector3(HallView.X1 - 15f, 0, -20f));                                          // car park
            anchorList.Add(new Vector3(0f, 0, HallView.Z0 + 6f));                                              // roller door
            cars.Fx = _fx;
            cars.Init(Session, Player.transform, anchorList.ToArray());
            // blasting charges (design pass 03.12., the big moment)
            Blast = new GameObject("Blasting").AddComponent<KW.Presentation.World.Blasting>();
            Blast.transform.SetParent(transform, false);
            Blast.Init(Session, _fx, _snd, Player.transform, k => { Player.Shake = Mathf.Max(Player.Shake, k); FovPunch(k * 18f); }, HeroMeshes != null && HeroMeshes.Length > 0 ? HeroMeshes : PebbleMeshes, HeroMats != null && HeroMats.Length > 0 ? HeroMats : new[] { PebbleMat });
            Blast.Blasted += (stones, money, at) =>
            {
                if (stones <= 0) return;
                var sp = Player.Cam.WorldToViewportPoint(at + Vector3.up * 2f);
                var pos = sp.z > 0 ? new Vector2(Mathf.Clamp(sp.x, 0.15f, 0.85f), Mathf.Clamp(sp.y, 0.2f, 0.8f)) : new Vector2(0.5f, 0.6f);
                Hud.Popup("+" + Texts.Count(stones) + Texts.L(" Steine", " stones") + " · " + Texts.Money(money), pos, true);
            };
            Stations = new GameObject("Stations").AddComponent<StationViews>();
            Stations.transform.SetParent(transform, false);
            Stations.GhostOk = GhostOk; Stations.GhostBad = GhostBad;
            Stations.Init(Session, StationPrefabs, beltMats, _fx, _snd, Belts, Player.transform);
            Belts.Rebuilt += CollectLadders;
            CollectLadders();   // walkway ladders of saved belts
        }

        // ------------------------------------------------------------------ site office door
        Transform _door;
        Quaternion _doorRest;
        float _doorAngle;
        bool _doorInit, _doorWasOpen;
        const float DoorOpen = -105f;

        /// <summary>The office door (own object in the Blender model) swings open when you step up to it or the shop is open.</summary>
        void UpdateDoor(float dt)
        {
            if (!_doorInit)
            {
                _doorInit = true;
                _door = SiteContainer != null ? Deep(SiteContainer, "Door") : null;
                if (_door != null) _doorRest = _door.localRotation;
            }
            if (_door == null) return;
            bool want = Shop.IsOpen || Flat(Player.transform.position, _door.position) < 2.4f;
            if (want != _doorWasOpen)
            {
                _doorWasOpen = want;
                _snd.Play(_snd.Click, 0.35f, want ? 0.75f : 0.55f);
                if (!want) _snd.Play(_snd.Thud, 0.25f, 1.6f, 0.45f);   // falls shut
            }
            _doorAngle = Mathf.MoveTowards(_doorAngle, want ? DoorOpen : 0f, dt * (want ? 260f : 200f));
            _door.localRotation = _doorRest * Quaternion.Euler(0, _doorAngle, 0);
        }

        /// <summary>Ladders come from empties in the yard models (Ladder_Bottom / _Top / _Exit, set in Blender).</summary>
        void CollectLadders()
        {
            Player.Ladders.Clear();
            foreach (var host in new[] { Silo, ScreenPlant, SiteContainer })
            {
                if (host == null) continue;
                Transform b = Deep(host, "Ladder_Bottom"), t = Deep(host, "Ladder_Top"), e = Deep(host, "Ladder_Exit");
                if (b == null || t == null || e == null) continue;
                var o = b.position - e.position;
                o.y = 0;
                Player.Ladders.Add(new KW.Presentation.Player.Ladder { Name = host.name, Bottom = b.position, Top = t.position, Exit = e.position, Out = o.normalized });
            }
            if (Belts != null) foreach (var line in Belts.Lines) if (line.Access != null) Player.Ladders.Add(line.Access);
            Player.Rung -= OnRung;
            Player.Rung += OnRung;
            Debug.Log("[KW] ladders " + Player.Ladders.Count);
        }

        void OnRung() => _snd.Play(_snd.Click, 0.22f, 0.55f + UnityEngine.Random.value * 0.15f);

        static Transform Deep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var r = Deep(t.GetChild(i), name);
                if (r != null) return r;
            }
            return null;
        }

        void OnMachineDelivered(MachineViews.Rig rig, double v)
        {
            if (v <= 0 || _popupCd > Time.time) return;
            var at = rig.Root.position + Vector3.up * 2f;
            if (Vector3.Distance(at, _cam.transform.position) > 24f) return;
            var vp = _cam.WorldToViewportPoint(at);
            if (vp.z <= 0 || vp.x < 0.05f || vp.x > 0.95f || vp.y < 0.1f || vp.y > 0.9f) return;
            Hud.Popup("+" + Texts.Money(v), new Vector2(vp.x, vp.y));
            _popupCd = Time.time + 0.25f;
        }

        void OnMachineClicked(string type, BuyResult r)
        {
            if (type == "crane")
            {
                if (r == BuyResult.Ok)
                {
                    _snd.Play(_snd.Buy, 0.6f);
                    _snd.Play(_snd.SiloRumble, 0.4f, 0.7f);
                    Hud.Toast(Texts.L($"Hallenkran Stufe {Session.Crane.Level} · holt volle Mulden ohne Band", $"Overhead crane level {Session.Crane.Level} · fetches full skips without a belt"), true, 3f);
                    Hud.SetMoney(State.money, 0);
                    Hud.SnapMoney();
                    Save();
                }
                else
                {
                    _snd.Play(_snd.Denied, 0.4f);
                    Hud.Toast(r == BuyResult.TooExpensive ? Texts.L("Noch zu teuer", "Not enough cash yet")
                        : r == BuyResult.Locked ? Texts.L("Erst 3 Maschinen aufstellen", "Place 3 machines first") : Texts.L("Voll ausgebaut", "Fully upgraded"));
                }
                return;
            }
            if (type.StartsWith(StationPrefix))
            {
                if (r == BuyResult.Ok) { ToggleShop(); BeginPlacement(type, null); return; }
                _snd.Play(_snd.Denied, 0.4f);
                var sd = _cfg.Station(type.Substring(StationPrefix.Length));
                Hud.Toast(r == BuyResult.TooExpensive ? Texts.L("Noch zu teuer", "Not enough cash yet")
                    : sd != null && sd.requires == "belt" ? Texts.L("Erst ein Förderband bauen", "Build a conveyor belt first")
                    : Texts.L("Erst die vorige Station aufstellen", "Place the previous station first"));
                return;
            }
            if (type == KW.Core.Economy.Belts.Type)
            {
                if (r == BuyResult.Ok) { ToggleShop(); BeginPlacement(type, null); return; }
                _snd.Play(_snd.Denied, 0.4f);
                Hud.Toast(r == BuyResult.TooExpensive ? Texts.L("Noch zu teuer", "Not enough cash yet")
                    : r == BuyResult.Locked ? Texts.L("Erst eine Maschine aufstellen", "Place a machine first")
                    : Texts.L("Alle Förderbänder gebaut", "All belts built"));
                return;
            }
            var d = _cfg.Machine(type);
            if (r == BuyResult.Ok)
            {
                ToggleShop();
                BeginPlacement(type, null);
                return;
            }
            _snd.Play(_snd.Denied, 0.4f);
            Hud.Toast(r == BuyResult.TooExpensive ? Texts.L("Noch zu teuer", "Not enough cash yet")
                : r == BuyResult.Locked ? Texts.L("Erst ", "First buy ") + Texts.Name(_cfg.Skill("tech_" + d.techRequires)) + Texts.L(" kaufen", "")
                : Texts.L("Diese Maschine kommt bald", "This machine is coming soon"));
        }

        void BeginPlacement(string type, MachineViews.Rig moving)
        {
            _placeType = type;
            _moving = moving;
            if (moving != null) moving.Root.gameObject.SetActive(false);
            _snd.Play(_snd.Click, 0.4f, 1.2f);
        }

        void EndPlacement(bool cancelled)
        {
            if (_moving != null) _moving.Root.gameObject.SetActive(true);
            _placeType = null;
            _moving = null;
            _movingHopper = null;
            _routing = null;
            if (_routeLr != null) _routeLr.enabled = false;
            Machines.HideGhost();
            Belts?.HideGhost();
            Stations?.HideGhost();
            Hud.SetPrompt(null, null);
            if (cancelled) _snd.Play(_snd.Click, 0.3f, 0.8f);
        }

        /// <summary>Ghost follows the aim point; LMB places (Shift keeps placing), RMB / Esc cancels.</summary>
        void UpdatePlacement(Keyboard kb, Mouse mouse, Gamepad pad)
        {
            var type = _placeType;
            if (type == KW.Core.Economy.Belts.Type) { UpdateHopperPlacement(mouse, pad); return; }
            if (type == RouteType) { UpdateRoute(kb, mouse, pad); return; }
            if (type.StartsWith(StationPrefix)) { UpdateStationPlacement(type.Substring(StationPrefix.Length), mouse, pad); return; }
            var d = _cfg.Machine(type);
            var ray = new Ray(_cam.transform.position, _cam.transform.forward);
            bool hit = Terrain.Raycast(ray, 16f, out var p);
            float reach = Session.Machines.Reach(type);
            bool valid = hit && PlacementOk(type, p, _moving);
            if (hit) Machines.ShowGhost(type, p, Player.Yaw, valid, reach);
            else Machines.HideGhost();
            int cells = hit ? Machines.GravelCellsInReach(p.x, p.z, reach) : 0;
            string info = !hit ? Texts.L("Auf den Boden zielen", "Aim at the ground")
                : !valid ? Texts.L("Hier ist kein Platz", "No room here")
                : cells > 0 ? Texts.L("Kies in Reichweite", "Gravel in reach") : Texts.L("Kein Kies in Reichweite!", "No gravel in reach!");
            string cost = _moving != null ? "" : " · " + Texts.Money(Session.Machines.NextCost(type));
            _placePrompt = (Texts.Name(d) + cost + Texts.L(" · Linksklick setzen · Rechtsklick abbrechen", " · Left click place · Right click cancel"), info);

            bool place = (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked)
                         || (pad != null && pad.rightTrigger.wasPressedThisFrame);
            bool cancel = (mouse != null && mouse.rightButton.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);
            if (cancel) { EndPlacement(true); return; }
            if (!place) return;
            if (!valid) { _snd.Play(_snd.Denied, 0.35f); return; }
            ConfirmPlacement(p, kb != null && kb.shiftKey.isPressed);
        }

        (string text, string info) _placePrompt;
        public const string StationPrefix = "st_";

        /// <summary>Station placement: ghost model facing the player's view; flat ground, away from the silo and the rest.</summary>
        void UpdateStationPlacement(string type, Mouse mouse, Gamepad pad)
        {
            var ray = new Ray(_cam.transform.position, _cam.transform.forward);
            bool hit = Terrain.Raycast(ray, 20f, out var p);
            bool valid = hit && StationSpotOk(p);
            float yaw = Player.Yaw + 180f;   // the discharge chute (front) faces the player
            if (hit) Stations.ShowGhost(type, p, yaw, valid);
            else Stations.HideGhost();
            var d = _cfg.Station(type);
            string info = !hit ? Texts.L("Auf den Boden zielen", "Aim at the ground")
                : !valid ? Texts.L("Hier ist kein Platz (flach, Abstand zu Silo und Anlagen)", "No room here (flat ground, away from the silo and other plants)")
                : Texts.L($"×{d.factor:0.0#} Wert · {Texts.Rate(d.rate)} Steine/s · Band zum Silo, mit B umlenken", $"×{d.factor:0.0#} value · {Texts.Rate(d.rate)} stones/s · belt to the silo, turn it with B");
            _placePrompt = ((Texts.English ? d.nameEn : d.nameDe) + " · " + Texts.Money(Session.Stations.NextCost(type))
                            + Texts.L(" · Linksklick setzen · Rechtsklick abbrechen", " · Left click place · Right click cancel"), info);
            bool place = (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked)
                         || (pad != null && pad.rightTrigger.wasPressedThisFrame);
            bool cancel = (mouse != null && mouse.rightButton.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);
            if (cancel) { EndPlacement(true); return; }
            if (!place) return;
            if (!valid) { _snd.Play(_snd.Denied, 0.35f); return; }
            PlaceStation(type, p, yaw);
        }

        public bool StationSpotOk(Vector3 p) =>
            Silo != null && Flat(p, Silo.position) > 14f && Flat(p, Silo.position) < 70f
            && (SiteContainer == null || Flat(p, SiteContainer.position) > 6f)
            && (ScreenPlant == null || Flat(p, ScreenPlant.position) > 6f)
            && !Machines.TooClose(p, "arm", null)
            && (Belts == null || (Belts.Nearest(p, 4f) == null && Belts.DistanceToBelts(p) > 2.6f))
            && (Stations == null || Stations.Nearest(p, 5f) == null)
            && Flat(p, Player.transform.position) > 2.5f
            && SlopeAt(p.x, p.z, 1.6f) < 0.5f;

        public StationViews.View PlaceStation(string type, Vector3 p, float yaw)
        {
            var rec = Session.Stations.Buy(type, p.x, p.z, yaw);
            if (rec == null) { _snd.Play(_snd.Denied, 0.4f); EndPlacement(false); return null; }
            var v = Stations.Spawn(rec);
            CollectLadders();
            Hud.SetMoney(State.money, 0);
            Hud.SnapMoney();
            var d = _cfg.Station(type);
            Hud.Toast(Texts.L($"{d.nameDe} steht · am Trichter B drücken, um das Band hierher umzulenken", $"{d.nameEn} placed · press B at a hopper to turn its belt here"), true, 4f);
            EndPlacement(false);
            _snd.Play(_snd.Buy, 0.6f);
            _snd.Play(_snd.Thud, 0.7f, 0.8f);
            _fx.Dust(p + Vector3.up * 0.3f, 3f, new Color(0.88f, 0.8f, 0.66f, 0.55f), 12);
            Player.Shake = Mathf.Max(Player.Shake, 0.05f);
            Save();
            return v;
        }

        /// <summary>Hopper placement: ghost hopper, a line up to the silo roof and the feed circle.</summary>
        void UpdateHopperPlacement(Mouse mouse, Gamepad pad)
        {
            var ray = new Ray(_cam.transform.position, _cam.transform.forward);
            bool hit = Terrain.Raycast(ray, 18f, out var p);
            bool valid = hit && HopperSpotOk(p, _movingHopper?.Rec);
            if (hit) Belts.ShowGhost(p, valid);
            else Belts.HideGhost();
            int feeding = 0;
            if (hit) foreach (var m in State.machines) if (Flat(new Vector3(m.x, 0, m.z), p) <= _cfg.beltFeedRadius) feeding++;
            float len = hit ? Vector3.Distance(Belts.TailFor(p.x, p.z, p.y), Belts.HeadFor(p.x, p.z)) : 0;
            string info = !hit ? Texts.L("Auf den Boden zielen", "Aim at the ground")
                : !valid ? Texts.L("Hier geht kein Trichter hin (flach, nicht zu nah am Silo)", "No hopper here (flat ground, not too close to the silo)")
                : Texts.L($"Band {len:0} m · {feeding} Maschinen im Umkreis", $"Belt {len:0} m · {feeding} machines in range");
            _placePrompt = ((_movingHopper != null ? Texts.L("Trichter umsetzen · kostenlos", "Move the hopper · free") : Texts.L("Förderband", "Conveyor belt") + " · " + Texts.Money(Session.Belts.NextCost))
                            + Texts.L(" · Linksklick setzen · Rechtsklick abbrechen", " · Left click place · Right click cancel"), info);
            bool place = (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked)
                         || (pad != null && pad.rightTrigger.wasPressedThisFrame);
            bool cancel = (mouse != null && mouse.rightButton.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);
            if (cancel) { EndPlacement(true); return; }
            if (!place) return;
            if (!valid) { _snd.Play(_snd.Denied, 0.35f); return; }
            PlaceHopper(p);
        }

        public bool HopperSpotOk(Vector3 p, KW.Core.Economy.HopperRecord ignore = null) =>
            Silo != null && Session.Belts.SpotOk(p.x, p.z, Silo.position.x, Silo.position.z, ignore)
            && (SiteContainer == null || Flat(p, SiteContainer.position) > 5f)
            && (SortingTable == null || Flat(p, SortingTable.position) > 3f)
            && (ScreenPlant == null || Flat(p, ScreenPlant.position) > 4.5f)
            && !Machines.TooClose(p, "arm", null)
            && Flat(p, Player.transform.position) > 1.6f
            && SlopeAt(p.x, p.z, 1.1f) < 0.6f;

        void PlaceHopper(Vector3 p)
        {
            if (_movingHopper != null)
            {
                // move: same record, same belt contents, new spot; the belt is rebuilt to its target
                var old = _movingHopper;
                int crew = Session.MoveHopper(old.Rec, p.x, p.z);   // its machines drive along as a convoy
                Belts.Rebuild(old);
                CollectLadders();
                EndPlacement(false);
                _snd.Play(_snd.Thud, 0.6f, 0.9f);
                _fx.Dust(p + Vector3.up * 0.2f, 2.2f, new Color(0.88f, 0.8f, 0.66f, 0.55f), 10);
                Hud.Toast(crew > 0
                    ? Texts.L($"Trichter umgesetzt · {crew} Maschinen fahren mit", $"Hopper moved · {crew} machines follow")
                    : Texts.L("Trichter umgesetzt · das Band läuft von hier", "Hopper moved · the belt runs from here"), true);
                Save();
                return;
            }
            var rec = Session.Belts.Buy(p.x, p.z);
            if (rec == null) { _snd.Play(_snd.Denied, 0.4f); EndPlacement(false); return; }
            Belts.Build(rec);
            CollectLadders();   // the new belt's walkway ladder
            Hud.SetMoney(State.money, 0);
            Hud.SnapMoney();
            Hud.Toast(Texts.L("Förderband gebaut · E am Trichter kippt den Eimer aufs Band", "Belt built · E at the hopper tips your bucket onto it"), true, 3f);
            EndPlacement(false);
            _snd.Play(_snd.Buy, 0.55f);
            _snd.Play(_snd.Thud, 0.6f, 0.9f);
            _fx.Dust(p + Vector3.up * 0.2f, 2.2f, new Color(0.88f, 0.8f, 0.66f, 0.55f), 10);
            Player.Shake = Mathf.Max(Player.Shake, 0.04f);
            Save();
        }

        /// <summary>Test hook: buy and build a belt hopper at (x, z).</summary>
        public BeltView.Line TestPlaceHopper(float x, float z)
        {
            var rec = Session.Belts.Buy(x, z);
            if (rec == null) return null;
            var line = Belts.Build(rec);
            CollectLadders();
            return line;
        }

        public bool PlacementOk(string type, Vector3 p, MachineViews.Rig moving) =>
            Mathf.Abs(p.x) < 150 && Mathf.Abs(p.z) < 150
            && (Silo == null || Flat(p, Silo.position) > 4.5f)
            && (SiteContainer == null || Flat(p, SiteContainer.position) > 4.5f)
            && (SortingTable == null || Flat(p, SortingTable.position) > 2.5f)
            && !Machines.TooClose(p, type, moving)
            && Flat(p, Player.transform.position) > MachineViews.Footprint(type) + 0.3f
            && SlopeAt(p.x, p.z, MachineViews.Footprint(type)) < 0.55f;

        /// <summary>Height difference across a machine footprint (machines need level ground).</summary>
        public float SlopeAt(float x, float z, float radius = 0.9f)
        {
            var f = Session.Field;
            float lo = float.MaxValue, hi = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4, h = f.SampleHeight(x + Mathf.Cos(a) * radius, z + Mathf.Sin(a) * radius);
                lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h);
            }
            return hi - lo;
        }

        void ConfirmPlacement(Vector3 p, bool keepPlacing)
        {
            var type = _placeType;
            float yaw = Player.Yaw;
            if (_moving != null)
            {
                Machines.Move(_moving, p.x, p.z, yaw);
                Hud.Toast(Texts.Name(_cfg.Machine(type)) + Texts.L(" umgesetzt", " moved"));
                EndPlacement(false);
            }
            else
            {
                var rec = Session.Machines.Buy(type, p.x, p.z, yaw);
                if (rec == null) { _snd.Play(_snd.Denied, 0.4f); EndPlacement(false); return; }
                var rig = Machines.Spawn(rec);
                if (rig != null) _squash.Pop(rig.Root, 0.25f);   // lands with a bounce
                Hud.SetMoney(State.money, 0);
                Hud.SnapMoney();
                Hud.Toast(Texts.Name(_cfg.Machine(type)) + Texts.L(" aufgestellt · gräbt jetzt von allein", " placed · now digs on its own"), true);
                if (!keepPlacing || Session.Machines.CanBuy(type) != BuyResult.Ok) EndPlacement(false);
            }
            _snd.Play(_snd.Buy, 0.55f);
            _snd.Play(_snd.Thud, 0.5f, 1.1f);
            _fx.Dust(p + Vector3.up * 0.2f, 1.4f, new Color(0.88f, 0.8f, 0.66f, 0.55f), 6);
            Player.Shake = Mathf.Max(Player.Shake, 0.02f);
            Save();
        }

        /// <summary>Test hook: buy and place a machine at (x, z) without the ghost.</summary>
        public MachineViews.Rig TestPlaceMachine(string type, float x, float z, float yaw)
        {
            var rec = Session.Machines.Buy(type, x, z, yaw);
            return rec == null ? null : Machines.Spawn(rec);
        }

        /// <summary>Test hook: show the placement ghost for `type` at (x, z).</summary>
        public void TestShowGhost(string type, float x, float z, float yaw)
        {
            var p = new Vector3(x, Session.Field.SampleHeight(x, z), z);
            Machines.ShowGhost(type, p, yaw, PlacementOk(type, p, null), Session.Machines.Reach(type));
        }

        // ------------------------------------------------------------------ fields
        readonly Dictionary<int, int> _fieldStep = new Dictionary<int, int>();
        static readonly float[] FieldSteps = { 0.5f, 0.75f, 0.9f };

        /// <summary>Small milestones on the way to a field's flag: half, three quarters, 90 %.</summary>
        void AnnounceFieldSteps(int sec)
        {
            if (sec < 0 || State.sectorsDone.Contains(sec)) return;
            double p = Session.Sectors.Progress(sec);
            _fieldStep.TryGetValue(sec, out int step);
            if (step == 0) { while (step < FieldSteps.Length && p >= FieldSteps[step]) step++; _fieldStep[sec] = step + 100; return; }   // first look: no spam for old progress
            int k = step - 100;
            if (k >= FieldSteps.Length || p < FieldSteps[k]) return;
            _fieldStep[sec] = step + 1;
            string n = Session.Sectors.Name(sec);
            Hud.Toast(k == 0 ? Texts.L($"Feld {n} zur Hälfte geräumt", $"Field {n} half cleared")
                    : k == 1 ? Texts.L($"Feld {n}: drei Viertel geschafft", $"Field {n}: three quarters done")
                    : Texts.L($"Feld {n}: fast geschafft – noch 10 %", $"Field {n}: almost there – 10% to go"), true, 2.2f);
            _snd.Play(_snd.Coin[k % _snd.Coin.Length], 0.4f, 1.2f + k * 0.1f);
        }

        void OnSectorCleared(int s, double reward)
        {
            var p = Flags.Plant(s, true);
            _fx.PebbleBurst(p + Vector3.up * 0.3f, 24, 1.6f, new Color(0.82f, 0.74f, 0.6f));
            _fx.CoinBurst(p + Vector3.up * 1.2f, 18);
            _fx.Dust(p, 2.2f, new Color(0.88f, 0.8f, 0.66f, 0.55f), 8);
            Hud.Toast(Texts.L($"Feld {Session.Sectors.Name(s)} geräumt! +", $"Field {Session.Sectors.Name(s)} cleared! +") + Texts.Money(reward), true, 3.5f);
            // needle in a haystack: every cleared field rules one hiding place out
            if (State.diamondState == 0 && Session.DiamondSector != s)
                Hud.Toast(Texts.L($"Kein Diamant in {Session.Sectors.Name(s)} · noch {Session.Sectors.Count - State.sectorsDone.Count} Felder (M)",
                                  $"No diamond in {Session.Sectors.Name(s)} · {Session.Sectors.Count - State.sectorsDone.Count} fields left (M)"), true, 3f);
            Hud.PulseMoney();
            // a small fanfare: three rising coin notes + the purchase chime
            for (int i = 0; i < 3; i++) _snd.Play(_snd.Coin[i % _snd.Coin.Length], 0.5f, 1.0f + i * 0.12f, i * 0.11f);
            _snd.Play(_snd.Buy, 0.55f, 1.18f, 0.36f);
            _snd.DuckFor(2.5f, 0.55f);
            Hud.Confetti(60, new Vector2(0.5f, 0.35f));
            if (Vector3.Distance(p, Player.transform.position) < 30f) Player.Shake = Mathf.Max(Player.Shake, 0.03f);
            Debug.Log($"[KW] field {Session.Sectors.Name(s)} cleared, +{reward}");
            Save();
        }

        // ------------------------------------------------------------------ prestige + achievements
        static GameState _carry;
        static int _welcomeStars = -1;
        float _achTimer;

        void OnAchievement(AchievementDef a)
        {
            Hud.Toast(Texts.L("Erfolg: ", "Achievement: ") + Texts.L(a.De, a.En), true, 3f);
            _snd.Play(_snd.Buy, 0.45f, 1.25f);
            Hud.Confetti(40, new Vector2(0.5f, 0.75f), 0.7f);
            Debug.Log("[KW] achievement " + a.Id);
            Save();
        }

        /// <summary>Sells the works: the run starts over at a fresh mountain, stars stay and raise all income.</summary>
        public void SellWorks()
        {
            if (Prestige.Pending(_cfg, State) <= 0) return;
            var next = Prestige.Reset(_cfg, State);
            next.playerX = 0; next.playerY = 2f; next.playerZ = -6f;
            Debug.Log($"[KW] works sold: {next.meta.stars} stars, prestige #{next.meta.prestiges}");
            if (!SavesDisabled)
            {
                // a save without pebble counts = a freshly generated mountain
                var file = new SaveFile { savedAtUtc = DateTime.UtcNow.ToString("o"), state = next };
                File.WriteAllText(SavePath, JsonUtility.ToJson(file));
            }
            _carry = next;
            _welcomeStars = next.meta.stars;
            _skipSaveOnQuit = true;
            Time.timeScale = 1f;
            UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.buildIndex);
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
                Session.RestoreBeltContents();   // save v4: stones on belts and in bunkers ride on
                Session.Slide.SettleAll(50);
                if (DateTime.TryParse(file.savedAtUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out var at))
                    _offlineSeconds = Math.Max(0, (DateTime.UtcNow - at.ToUniversalTime()).TotalSeconds);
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
            if (Drive != null && Drive.Vehicle != null)
            {
                State.loaderParked = true;
                State.loaderX = Drive.Vehicle.position.x; State.loaderZ = Drive.Vehicle.position.z; State.loaderYaw = Drive.Yaw;
            }
            Session.FlushForSave();
            var json = JsonUtility.ToJson(SaveSystem.Capture(State, Session.Field, DateTime.UtcNow));
            var tmp = SavePath + ".tmp";
            File.WriteAllText(tmp, json);
            if (File.Exists(SavePath)) File.Replace(tmp, SavePath, SavePath + ".bak");
            else File.Move(tmp, SavePath);
        }

        void OnApplicationQuit() { if (!_skipSaveOnQuit) Save(); }

        // ------------------------------------------------------------------ test hooks
        public void TestScoopAt(Vector3 p) => Dig(true, p, Session.Field.CellAt(p.x, p.z));
        public void TestSell() => Sell();
        public void SetLanguage(bool english) { Settings.english = english; Texts.English = english; BuildUi(); Hud.SnapMoney(); }
    }
}
