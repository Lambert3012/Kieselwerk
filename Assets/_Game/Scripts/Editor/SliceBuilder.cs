using System.Collections.Generic;
using System.IO;
using System.Linq;
using KW.Presentation;
using KW.Presentation.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace KW.EditorTools
{
    /// <summary>
    /// Builds Assets/_Game/Scenes/Kieselwerk.unity from code: import settings, materials, light, sky, post-processing,
    /// yard set dressing and the GameRoot. Never edit the scene by hand - change this file and rebuild.
    /// Batch: Unity -batchmode -executeMethod KW.EditorTools.SliceBuilder.BuildBatch
    /// </summary>
    public static class SliceBuilder
    {
        const string ScenePath = "Assets/_Game/Scenes/Kieselwerk.unity";
        const string MatDir = "Assets/_Game/Materials";
        const string TexDir = "Assets/_Game/Textures/Generated";
        const string PhDir = "Assets/_Game/Textures/PolyHaven";
        const string ScanTexDir = "Assets/_Game/Models/Yard/Scan/Textures";   // textures of the scanned props   // CC0 scans from polyhaven.com (imported via the Blender MCP)
        const string ModelDir = "Assets/_Game/Models";

        // Material contract with tools/blender/build_yard.py: name -> (colour, smoothness, metallic)
        static readonly Dictionary<string, (Color c, float s, float m)> Palette = new Dictionary<string, (Color, float, float)>
        {
            ["Paint_Yellow"] = (new Color(0.96f, 0.68f, 0.04f), 0.45f, 0f),
            ["Paint_Orange"] = (new Color(0.92f, 0.38f, 0.1f), 0.4f, 0f),
            ["Metal_Grey"] = (new Color(0.62f, 0.62f, 0.6f), 0.5f, 0.6f),
            ["Metal_Dark"] = (new Color(0.2f, 0.2f, 0.21f), 0.35f, 0.4f),
            ["Concrete"] = (new Color(0.72f, 0.69f, 0.64f), 0.1f, 0f),
            ["Wood"] = (new Color(0.56f, 0.38f, 0.22f), 0.2f, 0f),
            ["Glass"] = (new Color(0.42f, 0.56f, 0.62f), 0.92f, 0.1f),
            ["Rust"] = (new Color(0.58f, 0.3f, 0.15f), 0.2f, 0.2f),
            ["Rubber"] = (new Color(0.07f, 0.07f, 0.07f), 0.15f, 0f),
            ["Light_Emissive"] = (new Color(1f, 0.95f, 0.82f), 0.8f, 0f),
            ["Container_Wall"] = (new Color(0.95f, 0.74f, 0.16f), 0.4f, 0f),
            ["Sign_Yellow"] = (new Color(1f, 0.78f, 0.06f), 0.4f, 0f),
            ["Sign_Black"] = (new Color(0.06f, 0.06f, 0.06f), 0.3f, 0f),
            ["Stone"] = (new Color(0.66f, 0.62f, 0.56f), 0.18f, 0f),
            ["Paint_Red"] = (new Color(0.72f, 0.08f, 0.06f), 0.5f, 0f),   // slot machine belly + lever ball
            ["Paper"] = (new Color(0.93f, 0.9f, 0.82f), 0.1f, 0f),         // slot machine reels + paytable card
            ["Silo_White"] = (new Color(0.9f, 0.89f, 0.86f), 0.55f, 0.2f),
            ["Barrel_Blue"] = (new Color(0.12f, 0.33f, 0.6f), 0.45f, 0.1f),
            ["Barrel_Green"] = (new Color(0.2f, 0.42f, 0.25f), 0.45f, 0.1f),
            ["Toilet_Blue"] = (new Color(0.16f, 0.4f, 0.7f), 0.4f, 0f),
            ["Toilet_White"] = (new Color(0.88f, 0.88f, 0.86f), 0.4f, 0f),
            ["Burlap"] = (new Color(0.66f, 0.56f, 0.4f), 0.05f, 0f),
            // the storage hall (HallView): galvanised corrugated sheet, Poly Haven "Corrugated Iron 02" (CC0)
            ["Hall_Sheet"] = (new Color(0.8f, 0.81f, 0.8f), 0.45f, 0.55f),
            ["Hall_Roof"] = (new Color(0.62f, 0.64f, 0.65f), 0.4f, 0.6f),
            // design pass 03.12.: petrol wall band (lower cladding) - a cool brand colour against sand and yellow machines
            ["Hall_Accent"] = (new Color(0.07f, 0.4f, 0.47f), 0.42f, 0.45f),
        };

        [MenuItem("Kieselwerk/Build Slice Scene")]
        public static void Build()
        {
            ConfigureImports();
            Directory.CreateDirectory(MatDir);
            var mats = Palette.ToDictionary(kv => kv.Key, kv => kv.Key == "Glass" || kv.Key == "Light_Emissive"
                ? LitMat("M_" + kv.Key, kv.Value.c, kv.Value.s, kv.Value.m)
                : PropMat("M_" + kv.Key, kv.Key, kv.Value.c, kv.Value.s, kv.Value.m));
            var emissive = mats["Light_Emissive"];
            emissive.EnableKeyword("_EMISSION");
            emissive.SetColor("_EmissionColor", new Color(1f, 0.92f, 0.75f) * 2.5f);
            // slot machine reel symbols (Blender planes "Sym_<id>" on the drums): the same icons as the reels on the page
            foreach (var sym in new[] { "kiesel", "quarz", "schaufel", "achat", "ammonit", "diamant" })
                mats["Sym_" + sym] = SymbolMat(sym);
            // painted hall graphics (tools/textures/hall_graphics.py): wordmark, zone letters, hazard band
            foreach (var key in new[] { "wordmark", "zones", "chevron", "tracks", "line", "road", "banners" }) DecalMat(key);

            var gravel = ShaderMat("M_Gravel", "KW/Gravel");
            gravel.SetTexture("_GravelMap", PhTex("T_Pebbles_Albedo"));
            gravel.SetTexture("_GravelNormal", PhTex("T_Pebbles_Normal"));
            gravel.SetTexture("_GravelRough", PhTex("T_Pebbles_Rough"));
            gravel.SetFloat("_GravelTile", 2.6f);
            gravel.SetFloat("_FarTile", 9.1f);
            gravel.SetFloat("_AlbedoBoost", 1.25f);
            // yard floor: Poly Haven "gravelly_sand" (CC0) lifted from its red-brown towards light sand, with big
            // damp/dusty patches (design pass 03.12.; the old generated texture read as dots on a flat colour)
            gravel.SetTexture("_SandMap", PhTex("T_YardSand_Albedo"));
            gravel.SetTexture("_SandNormal", PhTex("T_YardSand_Normal"));
            gravel.SetFloat("_SandTile", 2.5f);
            gravel.SetColor("_SandTint", new Color(1.2f, 1.33f, 1.5f));
            gravel.SetFloat("_SandPatches", 0.9f);
            gravel.SetColor("_Tint", new Color(1.0f, 0.96f, 0.9f));
            var ground = LitMat("M_FarGround", new Color(0.86f, 0.84f, 0.8f), 0.08f, 0);
            ground.SetColor("_BaseColor", new Color(1.12f, 1.24f, 1.4f));
            ground.SetTexture("_BaseMap", PhTex("T_YardSand_Albedo"));
            ground.SetTextureScale("_BaseMap", new Vector2(1600, 1600));
            ground.SetTexture("_BumpMap", PhTex("T_YardSand_Normal"));
            ground.SetTextureScale("_BumpMap", new Vector2(1600, 1600));
            ground.SetFloat("_BumpScale", 0.5f);
            ground.EnableKeyword("_NORMALMAP");
            var hills = LitMat("M_Hills", new Color(0.82f, 0.76f, 0.66f), 0.05f, 0);
            hills.SetFloat("_Cull", 0);
            hills.SetTexture("_BaseMap", Tex("T_Yard_Albedo"));
            hills.SetTextureScale("_BaseMap", new Vector2(400, 40));
            var clouds = ShaderMat("M_Clouds", "KW/Clouds");
            var scatter = new[]
            {
                StoneMat("M_Stone_Light", new Color(0.7f, 0.66f, 0.59f), 0.22f),
                StoneMat("M_Stone_Mid", new Color(0.62f, 0.59f, 0.55f), 0.22f),
                StoneMat("M_Stone_Warm", new Color(0.72f, 0.6f, 0.46f), 0.2f),
                StoneMat("M_Stone_Dark", new Color(0.46f, 0.44f, 0.42f), 0.2f),
            };
            var pebble = LitMat("M_Pebble", new Color(0.7f, 0.66f, 0.6f), 0.22f, 0);
            pebble.enableInstancing = true;
            var coin = LitMat("M_Coin", new Color(1f, 0.78f, 0.25f), 0.82f, 1f);
            coin.enableInstancing = true;
            var dust = DustMat();
            // view model materials (names = tools/blender/build_viewmodel.py)
            var vm = new[]
            {
                VmMat("M_VM_Glove_Leather", "Leather", new Color(0.6f, 0.4f, 0.2f), 0.3f, 0, 0.16f, 2.0f),
                VmMat("M_VM_Glove_Cuff", "Leather", new Color(0.32f, 0.24f, 0.16f), 0.25f, 0, 0.14f, 1.8f),
                VmMat("M_VM_Sleeve_HiVis", "Fabric", new Color(0.98f, 0.46f, 0.06f), 0.22f, 0, 0.2f, 2.0f),
                VmMat("M_VM_Sleeve_Stripe", "Fabric", new Color(0.86f, 0.86f, 0.82f), 0.6f, 0, 0.2f, 0.8f),
                VmMat("M_VM_Steel", "Paint", new Color(0.72f, 0.73f, 0.75f), 0.7f, 0.85f, 0.35f, 1.4f),
                VmMat("M_VM_ToolWood", "Wood", new Color(0.66f, 0.47f, 0.28f), 0.35f, 0, 0.3f, 1.2f),
                LitMat("M_VM_Plastic_Red", new Color(0.88f, 0.18f, 0.12f), 0.55f, 0),
                LitMat("M_VM_Plastic_Black", new Color(0.06f, 0.06f, 0.06f), 0.4f, 0),
                LitMat("M_VM_Paint_Yellow", new Color(0.96f, 0.68f, 0.04f), 0.5f, 0),
                LitMat("M_VM_Gold", new Color(1f, 0.78f, 0.32f), 0.88f, 1f),
                VmMat("M_VM_Bucket_Blue", "Paint", new Color(0.16f, 0.4f, 0.72f), 0.45f, 0, 0.3f, 0.8f),
                LitMat("M_VM_Bucket_Grey", new Color(0.46f, 0.47f, 0.5f), 0.5f, 0.3f),
                LitMat("M_VM_Metal_Dark", new Color(0.16f, 0.16f, 0.17f), 0.4f, 0.5f),
                RubberMat(VmMat("M_VM_Rubber", "Paint", new Color(0.085f, 0.085f, 0.09f), 0.12f, 0, 0.45f, 0.75f)),
                LitMat("M_VM_Stone", new Color(0.66f, 0.62f, 0.56f), 0.2f, 0),
            };

            ConfigureUrp();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---- light, sky, fog: warm late afternoon (target image 1)
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.83f, 0.64f);
            sun.intensity = 2.7f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sunGo.transform.rotation = Quaternion.Euler(17f, 78f, 0);
            sunGo.AddComponent<UniversalAdditionalLightData>();
            RenderSettings.sun = sun;
            var sky = new Material(Shader.Find("Skybox/Procedural")) { name = "M_Sky" };
            sky.SetFloat("_SunSize", 0.035f);
            sky.SetFloat("_SunSizeConvergence", 4f);
            sky.SetFloat("_AtmosphereThickness", 1.25f);
            sky.SetColor("_SkyTint", new Color(0.5f, 0.52f, 0.56f));
            sky.SetColor("_GroundColor", new Color(0.78f, 0.7f, 0.58f));
            sky.SetFloat("_Exposure", 1.05f);
            AssetDatabase.CreateAsset(sky, MatDir + "/M_Sky.mat");
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.42f, 0.48f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.5f, 0.46f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.25f, 0.21f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.8f, 0.76f, 0.74f);
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = 1300f;

            // ---- camera + post
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 70;
            cam.clearFlags = CameraClearFlags.Skybox;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camData.antialiasingQuality = AntialiasingQuality.High;
            camGo.AddComponent<AudioListener>();
            var volGo = new GameObject("PostVolume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = PostProfile();

            // ---- far ground + horizon
            var far = GameObject.CreatePrimitive(PrimitiveType.Plane);
            far.name = "FarGround";
            Object.DestroyImmediate(far.GetComponent<Collider>());
            far.transform.position = new Vector3(0, -0.35f, 0);   // well below bare terrain (-0.05), else it pokes through as dark bands
            far.transform.localScale = new Vector3(600, 1, 600);
            far.GetComponent<MeshRenderer>().sharedMaterial = ground;
            var walls = new GameObject("WorldBounds");   // invisible walls at the field edge
            foreach (var (p, s) in new[] { (new Vector3(0, 5, 161), new Vector3(330, 20, 1)), (new Vector3(0, 5, -161), new Vector3(330, 20, 1)),
                                           (new Vector3(161, 5, 0), new Vector3(1, 20, 330)), (new Vector3(-161, 5, 0), new Vector3(1, 20, 330)) })
            {
                var w = new GameObject("Wall");
                w.transform.SetParent(walls.transform);
                w.transform.position = p;
                w.AddComponent<BoxCollider>().size = s;
            }
            var hor = new GameObject("Horizon").AddComponent<Horizon>();
            hor.HillMat = hills;
            hor.CloudMat = clouds;

            // ---- yard set dressing
            var yard = new GameObject("Yard").transform;
            var silo = Place("Silo", yard, new Vector3(14, 0, -15), 90, mats);
            var chute = new GameObject("SiloChute").transform;
            chute.SetParent(silo, false);
            chute.localPosition = new Vector3(2.1f, 1.5f, 0f);   // Blender -X side -> Unity +X (see FBX axis note)
            var container = Place("SiteContainer", yard, new Vector3(-14, 0, -15), 0, mats);
            var sortingTable = Place("SortingTable", yard, new Vector3(-7, 0, -11.5f), 0, mats);
            // slot machine "Steinreich" (plan 18 Pausenraum) at the office's end wall next to the door corner, facing
            // away from the wall (length along X; the door sits at local x -2.05). The FBX export (axis_forward -Z) turns
            // Blender's -Y front into Unity +Z, so 270° faces the yard (-X); 90° showed its back (checked in game 02.12.)
            var slotMachine = Place("SlotMachine", yard, new Vector3(-17.4f, 0, -15.75f), 270, mats);
            // lever and reels move every frame (GameRoot.AnimateSlotMachine): no static colliders on them
            foreach (var mc in slotMachine.GetComponentsInChildren<MeshCollider>())
                if (mc.transform != slotMachine && (mc.name == "Lever" || mc.name.StartsWith("Reel_"))) Object.DestroyImmediate(mc);
            var screenPlant = Place("ScreenPlant", yard, new Vector3(13, 0, -4), 180, mats);   // skill "sieb": grades + stockpiles
            foreach (var (x, z) in new[] { (-19f, -19f), (19f, -19f), (-19f, 19f), (19f, 19f) })
                Place("FloodMast", yard, new Vector3(x, 0, z), x < 0 ? 45 : -45, mats);
            // fence on three sides, open towards the mountain (+z)
            for (float x = -19.5f; x <= 19.6f; x += 3f)
            {
                if (Mathf.Abs(x) > 1.5f) Place("Fence", yard, new Vector3(x, 0, -21f), 0, mats);
            }
            for (float z = -19.5f; z <= 13f; z += 3f)
            {
                Place("Fence", yard, new Vector3(-21f, 0, z), 90, mats);
                Place("Fence", yard, new Vector3(21f, 0, z), 90, mats);
            }
            // scale references at the mountain foot (target: half-buried vehicles, signs)
            var foot = new GameObject("MountainFoot").transform;
            Place("RustyTruck", foot, new Vector3(-27, -0.6f, 33), 160, mats).localRotation *= Quaternion.Euler(4, 0, -7);
            Place("RustyTruck", foot, new Vector3(36, -0.8f, 42), 215, mats).localRotation *= Quaternion.Euler(-5, 0, 9);
            Place("SiteContainer", foot, new Vector3(-58, -0.5f, 48), 30, mats).localRotation *= Quaternion.Euler(0, 0, 6);
            Place("WarnSign", foot, new Vector3(-6, 0, 24), 180, mats).localRotation *= Quaternion.Euler(8, 0, -12);
            Place("WarnSign", foot, new Vector3(9, 0, 25.5f), 175, mats).localRotation *= Quaternion.Euler(-6, 0, 10);
            Place("WarnSign", foot, new Vector3(24, 0, 27), 200, mats).localRotation *= Quaternion.Euler(14, 0, 4);

            // ---- props: dense, lived-in yard
            var props = new GameObject("Props").transform;
            Place("WheelLoader", props, new Vector3(-6, 0, -17.5f), 200, mats);
            // real CC0 scans from Poly Haven (fetched + exported with embedded textures via the Blender MCP)
            PlaceScan("Compressor", props, new Vector3(-10.0f, 0, -13.1f), 75, 0);
            PlaceScan("HandTruck", props, new Vector3(-16.9f, 0, -13.05f), 165, -8);
            PlaceScan("Ladder", props, new Vector3(-17.9f, 0, -14.4f), 90, 0);   // beside the slot machine, not in front of it
            PlaceScan("Sledgehammer", props, new Vector3(-5.55f, 0, -11.15f), 20, 14);
            PlaceScan("MetalDetector", props, new Vector3(-8.6f, 0, -10.2f), 35, 0);
            Place("GateSign", props, new Vector3(0, 0, -21.6f), 180, mats);
            Place("Toilet", props, new Vector3(-19.2f, 0, -9f), 90, mats);
            Place("Toilet", props, new Vector3(-19.2f, 0, -7.6f), 95, mats);
            Place("Wheelbarrow", props, new Vector3(3.5f, 0, -4.5f), 140, mats);
            Place("SandBags", props, new Vector3(9.5f, 0, -19.5f), 10, mats);
            Place("SandBags", props, new Vector3(10.6f, 0.25f, -19.6f), -5, mats);
            Place("TyreStack", props, new Vector3(-17.8f, 0, -19f), 0, mats);
            Place("TyreStack", props, new Vector3(-16.7f, 0, -19.3f), 30, mats);
            Place("TyreStack", props, new Vector3(18.5f, 0, 8f), 10, mats);
            foreach (var (x, z, a) in new[] { (17.5f, -9f, 0f), (18.3f, -8.2f, 40f), (17.4f, -7.5f, 75f), (-10.5f, -19.2f, 12f) })
                Place("Barrel", props, new Vector3(x, 0, z), a, mats);
            foreach (var (x, z, a, y) in new[] { (-9f, -19.4f, 5f, 0f), (-9f, -19.4f, 8f, 0.14f), (-9.1f, -19.3f, -4f, 0.28f), (6.5f, -19.5f, 80f, 0f) })
                Place("Pallet", props, new Vector3(x, y, z), a, mats);
            foreach (var (x, z) in new[] { (-2.2f, -20f), (2.2f, -20f), (-12f, 18f), (12f, 19f), (0f, 20.5f), (6f, 20f), (-6f, 20f) })
                Place("Cone", props, new Vector3(x, 0, z), x * 13, mats);

            // ---- UI document
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Game/UI/KWPanelSettings.asset");
            var uiGo = new GameObject("UI");
            var doc = uiGo.AddComponent<UIDocument>();
            doc.panelSettings = panel;

            // ---- game root
            var rootGo = new GameObject("GameRoot");
            var root = rootGo.AddComponent<GameRoot>();
            root.EconomyJson = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Game/Config/economy.json");
            root.GravelMat = gravel;
            root.PebbleMat = pebble;
            root.CoinMat = coin;
            root.DustMat = dust;
            const string vmDir = ModelDir + "/ViewModel";
            root.ArmPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(vmDir + "/Arm.fbx");
            root.FillPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(vmDir + "/BucketFill.fbx");
            root.ShovelPrefabs = Enumerable.Range(1, 7).Select(i => AssetDatabase.LoadAssetAtPath<GameObject>($"{vmDir}/Shovel_{i}.fbx")).ToArray();
            root.BucketPrefabs = Enumerable.Range(0, 3).Select(i => AssetDatabase.LoadAssetAtPath<GameObject>($"{vmDir}/Bucket_{i}.fbx")).ToArray();
            root.ViewMaterials = vm;
            root.ScatterMats = scatter;
            root.PebbleMeshes = AssetDatabase.LoadAllAssetsAtPath(ModelDir + "/Pebbles.fbx").OfType<Mesh>().OrderBy(m => m.name).ToArray();
            root.PebbleMeshesLow = AssetDatabase.LoadAllAssetsAtPath(ModelDir + "/PebblesLow.fbx").OfType<Mesh>().OrderBy(m => m.name).ToArray();
            // hand-made pebbles (tools/blender/build_hero_pebbles.py): Hero_00..09 = granite, limestone, sandstone,
            // basalt, milk quartz, gneiss, flint, slate, agate, ammonite; HeroLow_xx the same with ~200 triangles.
            // The rare sorts (economy.json "sorts": quartz, agate, fossil) are 4/8/9, ordinary gravel the other seven.
            string[] heroIds = { "granit", "kalk", "sandstein", "basalt", "quarz", "gneis", "flint", "schiefer", "achat", "ammonit" };
            float[] heroSmooth = { 0.3f, 0.15f, 0.12f, 0.3f, 0.6f, 0.4f, 0.6f, 0.35f, 0.78f, 0.25f };
            var hero = AssetDatabase.LoadAllAssetsAtPath(ModelDir + "/PebblesHero.fbx").OfType<Mesh>().OrderBy(m => m.name).ToArray();
            var heroLow = AssetDatabase.LoadAllAssetsAtPath(ModelDir + "/PebblesHeroLow.fbx").OfType<Mesh>().OrderBy(m => m.name).ToArray();
            Mesh HeroMesh(Mesh[] all, string prefix, int i) =>
                all.FirstOrDefault(m => m.name == $"{prefix}_{i:00}") ?? (all.Length == heroIds.Length ? all[i] : null);
            bool heroOk = hero.Length == heroIds.Length;
            var heroMats = heroOk ? heroIds.Select((id, i) => HeroMat(id, heroSmooth[i])).ToArray() : new Material[0];
            int[] sortHero = { 4, 8, 9 };
            int[] plainHero = { 0, 1, 2, 3, 5, 6, 7 };
            root.SortMeshes = heroOk ? sortHero.Select(i => HeroMesh(hero, "Hero", i)).ToArray() : new Mesh[0];
            root.SortMeshesLow = heroOk ? sortHero.Select(i => HeroMesh(heroLow, "HeroLow", i)).ToArray() : new Mesh[0];
            root.SortMats = heroOk ? sortHero.Select(i => heroMats[i]).ToArray() : new Material[0];
            root.HeroMeshes = heroOk ? plainHero.Select(i => HeroMesh(hero, "Hero", i)).ToArray() : new Mesh[0];
            root.HeroMeshesLow = heroOk ? plainHero.Select(i => HeroMesh(heroLow, "HeroLow", i)).ToArray() : new Mesh[0];
            root.HeroMats = heroOk ? plainHero.Select(i => heroMats[i]).ToArray() : new Material[0];
            root.VolumeMat = ShaderMat("M_Volumetric", "KW/Volumetric");
            root.VolumeMat.SetFloat("_Density", 0.0018f);   // design pass 03.12.: clearer air (was milky), shafts stay
            root.VolumeMat.SetFloat("_FloorBoost", 1.0f);
            root.VolumeMat.SetFloat("_FloorHeight", 6f);
            root.MoteMat = ShaderMat("M_Motes", "KW/Motes");
            root.ArcMat = ShaderMat("M_ThrowArc", "Sprites/Default");   // throw arc (LineRenderer, vertex colours + alpha)
            root.RockMeshes = AssetDatabase.LoadAllAssetsAtPath(ModelDir + "/Rocks.fbx").OfType<Mesh>().OrderBy(m => m.name).ToArray();   // build_yard.py --only rocks
            root.FindMeshes = AssetDatabase.LoadAllAssetsAtPath(ModelDir + "/Finds.fbx").OfType<Mesh>().ToArray();   // tools/blender/build_finds.py
            root.Ui = doc;
            root.HudSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/_Game/UI/Hud.uss");
            root.Silo = silo;
            root.SiteContainer = container;
            root.SlotMachine = slotMachine;
            root.SiloChute = chute;
            root.CustomerTruckPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "/Yard/Props/CustomerTruck.fbx");
            root.SortingTable = sortingTable;
            Material Glow(string name, Color c, float smooth, float metal, float emit)
            {
                var m = LitMat(name, c, smooth, metal);
                if (emit > 0) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * emit); }
                return m;
            }
            root.TreasureMats = new[]
            {
                Glow("M_T_Gold", new Color(1f, 0.76f, 0.22f), 0.85f, 1f, 0.6f),
                Glow("M_T_Bronze", new Color(0.72f, 0.45f, 0.22f), 0.6f, 0.9f, 0.2f),
                Glow("M_T_Silver", new Color(0.85f, 0.86f, 0.9f), 0.85f, 1f, 0.2f),
                Glow("M_T_Crystal", new Color(0.75f, 0.9f, 1f), 0.95f, 0.1f, 0.8f),
                Glow("M_T_Meteorite", new Color(0.2f, 0.19f, 0.2f), 0.55f, 0.8f, 0f),
                Glow("M_T_Bone", new Color(0.92f, 0.88f, 0.78f), 0.3f, 0f, 0.1f),
                Glow("M_T_Agate", new Color(0.55f, 0.3f, 0.6f), 0.8f, 0f, 0.35f),
                Glow("M_T_Diamond", new Color(0.85f, 0.95f, 1f), 0.98f, 0.2f, 2.5f),
            };

            // machines (tools/blender/build_machines.py): rigs of separate parts, coloured by the same palette
            root.MachinePrefabs = AssetDatabase.FindAssets("Machine_ t:Model", new[] { ModelDir + "/Machines" })
                .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g))).Where(g => g != null).ToArray();
            root.StationPrefabs = AssetDatabase.FindAssets("Station_ t:Model", new[] { ModelDir + "/Machines" })
                .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g))).Where(g => g != null).ToArray();
            root.MachineMaterials = mats.Values.ToArray();
            root.FlagPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "/Yard/Props/FieldFlag.fbx");
            root.ScreenPlant = screenPlant;
            root.GhostOk = GhostMat("M_Ghost_Ok", new Color(0.45f, 0.95f, 0.55f, 0.38f));
            root.GhostBad = GhostMat("M_Ghost_Bad", new Color(1f, 0.32f, 0.22f, 0.38f));
            root.RopeMat = mats["Metal_Dark"];
            var laser = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/M_Laser.mat");
            if (laser == null) { laser = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(laser, $"{MatDir}/M_Laser.mat"); }
            laser.SetColor("_BaseColor", new Color(4f, 0.9f, 0.35f));   // HDR: blooms
            EditorUtility.SetDirty(laser);
            root.LaserMat = laser;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.productName = "Kieselwerk";
            PlayerSettings.companyName = "Kieselwerk";
            AssetDatabase.SaveAssets();
            Debug.Log($"[KW Build] scene saved: {ScenePath}, pebble meshes {root.PebbleMeshes.Length}");
        }

        public static void BuildBatch()
        {
            try { Build(); EditorApplication.Exit(0); }
            catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        // ------------------------------------------------------------------ helpers
        /// <summary>Places a scanned prop with its own (embedded) materials, stands it on the ground, gives it a box collider.</summary>
        static Transform PlaceScan(string model, Transform parent, Vector3 pos, float yaw, float lean)
        {
            var path = $"{ModelDir}/Yard/Scan/{model}.fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) throw new FileNotFoundException(path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = model;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(lean, 0, 0);
            var rs = go.GetComponentsInChildren<Renderer>();
            foreach (var r in rs)
                r.sharedMaterials = r.sharedMaterials.Select(m => m == null ? m : ScanMat(m.name.Replace(" (Instance)", ""))).ToArray();
            if (rs.Length > 0)
            {
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                go.transform.position += Vector3.up * (pos.y - b.min.y);   // lowest point on the ground
                b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                var col = go.AddComponent<BoxCollider>();
                col.center = go.transform.InverseTransformPoint(b.center);
                col.size = Vector3.Scale(b.size, new Vector3(0.9f, 1f, 0.9f));
            }
            return go.transform;
        }

        static Transform Place(string model, Transform parent, Vector3 pos, float yaw, Dictionary<string, Material> mats)
        {
            var path = File.Exists($"{ModelDir}/Yard/{model}.fbx") ? $"{ModelDir}/Yard/{model}.fbx" : $"{ModelDir}/Yard/Props/{model}.fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) throw new FileNotFoundException(path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                r.sharedMaterials = r.sharedMaterials.Select(m =>
                {
                    if (m == null) return mats["Concrete"];
                    var key = m.name.Replace(" (Instance)", "");
                    return mats.TryGetValue(key, out var mm) ? mm : mats["Concrete"];
                }).ToArray();
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null && model != "Fence")
                    r.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
            if (model == "Fence")
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = new Vector3(0, 1.1f, 0);
                bc.size = new Vector3(3f, 2.2f, 0.15f);
            }
            return go.transform;
        }

        static void ConfigureImports()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexDir, PhDir, ScanTexDir }))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                var ti = (TextureImporter)AssetImporter.GetAtPath(p);
                bool normal = p.Contains("_Normal");
                bool data = normal || p.Contains("_Rough") || p.Contains("_MetalGloss");
                ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                ti.sRGBTexture = !data;
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.anisoLevel = 8;
                ti.mipmapEnabled = true;
                ti.maxTextureSize = 2048;
                ti.SaveAndReimport();
            }
            // slot machine reel symbols (Resources/Slots, rendered on transparent background): UI sprites without fringes
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Game/Resources/Slots" }))
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                ti.textureType = TextureImporterType.Default;
                ti.alphaIsTransparency = true;
                ti.sRGBTexture = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ModelDir }))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                var mi = (ModelImporter)AssetImporter.GetAtPath(p);
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                mi.importAnimation = false;
                mi.isReadable = true;
                mi.SaveAndReimport();
            }
        }

        static void ConfigureUrp()
        {
            foreach (var asset in new[] { GraphicsSettings.defaultRenderPipeline, QualitySettings.renderPipeline })
            {
                if (asset is UniversalRenderPipelineAsset urp)
                {
                    urp.shadowDistance = 220f;
                    urp.shadowCascadeCount = 4;
                    urp.mainLightShadowmapResolution = 4096;   // sharper shadows, no sun leaking through thin walls
                    urp.cascade4Split = new Vector3(0.04f, 0.13f, 0.38f);
                    urp.supportsHDR = true;
                    EditorUtility.SetDirty(urp);
                }
            }
        }

        /// <summary>URP Lit material of a hero pebble: baked albedo + tangent normal (Textures/Generated/Pebbles).</summary>
        static Material HeroMat(string id, float smooth)
        {
            var m = LitMat("M_Hero_" + id, Color.white, smooth, 0f);
            var a = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/Pebbles/T_Hero_{id}_Albedo.png");
            var n = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/Pebbles/T_Hero_{id}_Normal.png");
            if (a != null) m.SetTexture("_BaseMap", a);
            if (n != null) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>A reel symbol decal on the cabinet's drums: the page's icon (Resources/Slots, transparent PNG),
        /// alpha-clipped so the drum's paper shows around it.</summary>
        static Material SymbolMat(string id)
        {
            var m = LitMat("M_Sym_" + id, Color.white, 0.25f, 0f);
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Game/Resources/Slots/{id}.png");
            if (t != null) m.SetTexture("_BaseMap", t);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.45f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Cut-out decal material in Resources/Decals (World/Decals loads it by key at run time).</summary>
        static Material DecalMat(string key)
        {
            const string dir = "Assets/_Game/Resources/Decals";
            var texPath = $"{dir}/T_Decal_{key}.png";
            var ti = (TextureImporter)AssetImporter.GetAtPath(texPath);
            if (ti == null) throw new FileNotFoundException(texPath);
            ti.textureType = TextureImporterType.Default;
            ti.alphaIsTransparency = true;
            ti.sRGBTexture = true;
            ti.mipmapEnabled = true;
            ti.anisoLevel = 8;
            ti.maxTextureSize = 4096;
            ti.wrapMode = key == "chevron" || key == "tracks" || key == "line" || key == "road" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.SaveAndReimport();
            var path = $"{dir}/M_Decal_{key}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.3f);
            m.SetFloat("_Metallic", 0f);
            if (key == "tracks" || key == "road")
            {
                // soft floor overlay (tyre tracks): alpha-blended, drawn first among the transparents
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_AlphaClip", 0f);
                m.DisableKeyword("_ALPHATEST_ON");
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_ReceiveShadows", 1f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetShaderPassEnabled("DepthOnly", false);
                m.SetShaderPassEnabled("ShadowCaster", false);
                m.SetFloat("_Smoothness", 0.15f);
                m.renderQueue = (int)RenderQueue.Transparent - 50;
            }
            else
            {
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.5f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)RenderQueue.AlphaTest;
            }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material LitMat(string name, Color c, float smooth, float metal)
        {
            var path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>
        /// Palette material on KW/Prop: a CC0 scan (painted steel, concrete or wood) projected triplanar and tinted by
        /// the palette colour, plus a sandy dust rim near the ground.
        /// </summary>
        static Material PropMat(string name, string key, Color c, float smooth, float metal)
        {
            var m = ShaderMat(name, "KW/Prop");
            string set = key == "Wood" || key == "Burlap" ? "Wood" : key == "Concrete" || key == "Stone" ? "Concrete" : key.StartsWith("Hall_") ? "Sheet" : "Paint";
            m.SetTexture("_DetailMap", PhTex($"T_{set}_Albedo"));
            m.SetTexture("_DetailNormal", PhTex($"T_{set}_Normal"));
            m.SetTexture("_DetailRough", PhTex($"T_{set}_Rough"));
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Tile", set == "Wood" ? 1.2f : set == "Concrete" ? 2.4f : set == "Sheet" ? 2.7f : 1.6f);
            // the petrol wall band is painted sheet: little of the galvanised scan's colour, or the petrol turns grey
            m.SetFloat("_AlbedoMix", set == "Paint" ? 0f : set == "Wood" ? 0.85f : key == "Hall_Accent" ? 0.15f : set == "Sheet" ? 0.7f : 0.6f);
            m.SetFloat("_DetailContrast", key == "Rubber" ? 0.4f : key.StartsWith("Metal") ? 1.3f : 1f);
            m.SetFloat("_NormalStrength", set == "Paint" ? 0.8f : 1f);
            m.SetFloat("_DustStrength", key == "Silo_White" ? 0.45f : 0.6f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>First-person arm/tool material: KW/Prop with a close-up scan (leather grain, fabric weave, wood, scuffed
        /// paint) over the palette colour; a touch of dust on top faces.</summary>
        static Material VmMat(string name, string set, Color c, float smooth, float metal, float tile, float contrast)
        {
            var m = ShaderMat(name, "KW/Prop");
            m.SetTexture("_DetailMap", PhTex($"T_{set}_Albedo"));
            m.SetTexture("_DetailNormal", PhTex($"T_{set}_Normal"));
            m.SetTexture("_DetailRough", PhTex($"T_{set}_Rough"));
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Tile", tile);
            m.SetFloat("_AlbedoMix", set == "Wood" ? 0.7f : 0f);
            m.SetFloat("_DetailContrast", contrast);
            m.SetFloat("_NormalStrength", 1.5f);
            m.SetFloat("_DustHeight", 0f);
            m.SetFloat("_DustStrength", 0.15f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Moulded rubber (tub, grips): scuffed, a sandy film of dust on everything that faces up.</summary>
        static Material RubberMat(Material m)
        {
            m.SetFloat("_DustStrength", 0.4f);
            m.SetFloat("_NormalStrength", 1.1f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Single stones (KW/Stone, instanced): granite grain, per-stone tint, veins, pores from the concrete scan.</summary>
        static Material StoneMat(string name, Color c, float smooth)
        {
            var m = ShaderMat(name, "KW/Stone");
            m.SetTexture("_DetailMap", PhTex("T_Concrete_Albedo"));
            m.SetTexture("_DetailNormal", PhTex("T_Concrete_Normal"));
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Grain", 0.55f);
            m.SetFloat("_VeinChance", 0.16f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>URP Lit material for a scanned prop: albedo, normal and metallic/gloss map (made from the Poly Haven maps).</summary>
        static Material ScanMat(string blenderName)
        {
            var safe = blenderName.Replace(" ", "_").Replace(".", "_");
            var m = LitMat("M_Scan_" + safe, Color.white, 0.5f, 0f);
            var a = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ScanTexDir}/{safe}_Albedo.jpg");
            var n = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ScanTexDir}/{safe}_Normal.png");
            var mg = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ScanTexDir}/{safe}_MetalGloss.png");
            if (a != null) m.SetTexture("_BaseMap", a);
            if (n != null) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
            if (mg != null)
            {
                m.SetTexture("_MetallicGlossMap", mg);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.SetFloat("_Smoothness", 1f);
            }
            if (safe.EndsWith("_glass")) m.SetFloat("_Smoothness", 0.9f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material ShaderMat(string name, string shader)
        {
            var path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find(shader);
            if (sh == null) throw new System.Exception("shader not found: " + shader);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Texture2D PhTex(string name)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PhDir}/{name}.jpg");
            if (t == null) throw new FileNotFoundException(name);
            return t;
        }

        static Texture2D Tex(string name)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{name}.png");
            if (t == null) throw new FileNotFoundException(name);
            return t;
        }

        static Material DustMat()
        {
            // soft round puff texture, generated once
            var texPath = $"{TexDir}/T_SoftPuff.png";
            if (!File.Exists(texPath))
            {
                const int s = 128;
                var t = new Texture2D(s, s, TextureFormat.RGBA32, false);
                for (int y = 0; y < s; y++)
                    for (int x = 0; x < s; x++)
                    {
                        float dx = (x + 0.5f) / s * 2 - 1, dy = (y + 0.5f) / s * 2 - 1;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float n = Mathf.PerlinNoise(x * 0.08f, y * 0.08f) * 0.35f;
                        float a = Mathf.Clamp01(1 - d) ;
                        a = a * a * (3 - 2 * a) * (0.75f + n);
                        t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(a)));
                    }
                File.WriteAllBytes(texPath, t.EncodeToPNG());
                AssetDatabase.ImportAsset(texPath);
                var ti = (TextureImporter)AssetImporter.GetAtPath(texPath);
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.SaveAndReimport();
            }
            var path = $"{MatDir}/M_Dust.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            m.SetColor("_BaseColor", new Color(0.92f, 0.86f, 0.74f, 1f));
            m.SetFloat("_Surface", 1);   // transparent
            m.SetFloat("_Blend", 0);     // alpha
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Transparent unlit material for the placement ghost and its reach ring (an asset, so the shader variant is in the build).</summary>
        static Material GhostMat(string name, Color c)
        {
            var path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Surface", 1);
            m.SetFloat("_Blend", 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        static VolumeProfile PostProfile()
        {
            var path = "Assets/_Game/Settings/KW_PostProfile.asset";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var old = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (old != null) AssetDatabase.DeleteAsset(path);
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, path);
            var tone = p.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);
            var bloom = p.Add<Bloom>(true);
            bloom.intensity.Override(0.5f);
            bloom.threshold.Override(1.05f);
            bloom.scatter.Override(0.65f);
            bloom.tint.Override(new Color(1f, 0.9f, 0.78f));
            var ca = p.Add<ColorAdjustments>(true);
            // design pass 03.12.: crisper and cleaner (was milky beige): more contrast, a little colour, cool shadows
            ca.postExposure.Override(0.08f);
            ca.contrast.Override(22f);
            ca.saturation.Override(6f);
            var wb = p.Add<WhiteBalance>(true);
            wb.temperature.Override(-3f);
            wb.tint.Override(0f);
            var smh = p.Add<ShadowsMidtonesHighlights>(true);
            smh.shadows.Override(new Vector4(0.9f, 0.98f, 1.14f, 0f));       // blue shadows
            smh.highlights.Override(new Vector4(1.04f, 1.0f, 0.95f, 0f));    // warm highlights
            var vig = p.Add<Vignette>(true);
            vig.intensity.Override(0.18f);
            vig.smoothness.Override(0.5f);
            foreach (var c in p.components) AssetDatabase.AddObjectToAsset(c, p);
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();
            return p;
        }
    }
}
