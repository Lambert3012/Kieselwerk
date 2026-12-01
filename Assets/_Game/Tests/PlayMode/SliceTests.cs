using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace KW.Presentation.Tests
{
    public static class SliceScene
    {
        public static IEnumerator Load()
        {
            GameRoot.SavesDisabled = true;
            GameRoot.AutomatedRun = true;   // in the editor the main menu would pause time
            UnityEngine.Time.timeScale = 1f;
            SceneManager.LoadScene("Assets/_Game/Scenes/Kieselwerk.unity");
            yield return null;
            yield return null;
            Assert.That(GameRoot.Instance, Is.Not.Null, "GameRoot missing in scene");
        }
    }

    public class SliceTests
    {
        [UnityTest]
        public IEnumerator Scene_StartsWithFullMountainAndEmptyBag()
        {
            yield return SliceScene.Load();
            var g = GameRoot.Instance;
            Assert.That(g.Session.Field.Total, Is.EqualTo(5_000_000L));
            Assert.That(g.Session.State.bag, Is.EqualTo(0));
            Assert.That(g.WorldGenSeconds, Is.LessThan(10f));
        }

        [UnityTest]
        public IEnumerator Digging_FillsTheBag_AndSellingPays()
        {
            yield return SliceScene.Load();
            var g = GameRoot.Instance;
            var foot = new Vector3(0, g.Session.Field.SampleHeight(0, 30), 30);
            g.TestScoopAt(foot);
            yield return null;
            Assert.That(g.Session.State.bag, Is.EqualTo(1), "bare hands hold exactly one stone");
            g.TestScoopAt(foot);
            Assert.That(g.Session.State.bag, Is.EqualTo(1), "a second stone does not fit - off to the silo");
            g.Session.State.SetLevel("bin", 2);   // with a bucket: ten stones
            for (int i = 0; i < 12; i++) { g.TestScoopAt(foot); yield return null; }
            Assert.That(g.Session.State.bag, Is.EqualTo(10), "bucket holds 10 with bare hands");
            Assert.That(g.Session.Field.Total, Is.EqualTo(5_000_000L - 10));
            g.Player.Teleport(g.Silo.position + new Vector3(-3, 0.3f, 0), 90, 0);
            yield return null;
            double before = g.Session.State.money;   // may already contain a goal reward
            g.TestSell();
            // common stones: silo price / sort average (phase 3.1 – the rare sorts paid their bonus while digging)
            Assert.That(g.Session.State.money - before, Is.EqualTo(10 * g.Session.Economy.HandStonePrice).Within(1e-9));
            Assert.That(10 * g.Session.Economy.HandStonePrice, Is.LessThan(0.5).And.GreaterThan(0.3));
            Assert.That(g.Session.State.bag, Is.EqualTo(0));
            yield return new WaitForSeconds(1.5f);  // flyers land, coins burst - must not throw
        }

        [UnityTest]
        public IEnumerator BuyingTheSandShovel_ChangesTheTool()
        {
            yield return SliceScene.Load();
            var g = GameRoot.Instance;
            g.Session.State.money = 3;
            Assert.That(g.Session.Economy.Buy("shov"), Is.EqualTo(KW.Core.Economy.BuyResult.Ok));
            yield return null;
            Assert.That(g.Session.Economy.Shovel.perScoop, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator UndercuttingTheMountain_StartsASlide()
        {
            yield return SliceScene.Load();
            var g = GameRoot.Instance;
            g.Session.State.SetLevel("bin", 11);
            g.Session.State.SetLevel("shov", 7);
            long moved = 0;
            g.Session.Slide.Slid += (a, b, n) => moved += n;
            for (int i = 0; i < 40; i++)
            {
                float z = 26 + i * 0.25f;
                g.TestScoopAt(new Vector3(0, g.Session.Field.SampleHeight(0, z), z));
                yield return null;
            }
            for (int i = 0; i < 30; i++) yield return null;
            Assert.That(moved, Is.GreaterThan(0), "digging into the foot must make gravel slide down");
        }
    }

    public class SystemsPlayTests
    {
        [UnityTest]
        public IEnumerator RevealedFind_IsPickedUpWhenWalkingOverIt()
        {
            yield return SliceScene.Load();
            var g = GameRoot.Instance;
            var f = g.Session.State.hidden[0];
            g.Session.Field.Take(f.cell, g.Session.Field.Count(f.cell));
            Assert.That(g.Session.State.revealed.Contains(f), Is.True);
            double before = g.Session.State.money;
            var fld = g.Session.Field;
            g.Player.Teleport(new Vector3(fld.CellX(f.cell), fld.CellHeight(f.cell) + 0.2f, fld.CellZ(f.cell)), 0, 0);
            for (int i = 0; i < 5; i++) yield return null;
            Assert.That(g.Session.State.revealed.Contains(f), Is.False);
            Assert.That(g.Session.State.money, Is.GreaterThan(before));
        }

        [UnityTest]
        public IEnumerator GlitterPebble_AppearsAndCanBeCaught()
        {
            yield return SliceScene.Load();
            var g = GameRoot.Instance;
            g.Player.Teleport(new Vector3(0, g.Session.Field.SampleHeight(0, 20) + 0.2f, 20), 0, 0);
            g.Treasures.ForceGlitter();
            yield return null;
            yield return null;
            Assert.That(g.Treasures.HasGlitter, Is.True);
            var p = g.Treasures.GlitterPosition;
            g.Player.Teleport(new Vector3(p.x, p.y, p.z), 0, 0);
            for (int i = 0; i < 5; i++) yield return null;
            Assert.That(g.Treasures.HasGlitter, Is.False);
            Assert.That(g.Session.State.stats.glitterCaught, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator SortingJunk_PaysAndFreesTheBucket()
        {
            yield return SliceScene.Load();
            var g = GameRoot.Instance;
            g.Session.State.junk[3] = 3;
            g.TestSortJunk();
            Assert.That(g.Session.Economy.JunkCount, Is.EqualTo(0));
            Assert.That(g.Session.State.money, Is.EqualTo(3.0).Within(1e-9));
        }
    }

    public class MachinePlayTests
    {
        [UnityTest]
        public IEnumerator PlacedGrabberArm_DigsAnimatesAndPays()
        {
            yield return SliceScene.Load();
            var g = GameRoot.Instance;
            g.Session.State.money = 16;
            g.Session.State.milestone = 99;
            g.Session.State.SetLevel("shov", 2);   // the first machine comes after the spade
            // stand just in front of the mountain foot (found, not hard-coded: the mountain size is a design value)
            float footZ = 12f;
            while (g.Session.Field.SampleHeight(0.5f, footZ) < 0.3f && footZ < 80f) footZ += 0.25f;
            var rig = g.TestPlaceMachine("arm", 0.5f, footZ - 1.0f, 0);
            Assert.That(rig, Is.Not.Null, "arm model missing (Models/Machines/Machine_arm.fbx)");
            Assert.That(rig.Arm, Is.Not.Null, "arm rig parts not found");
            Assert.That(g.Session.State.money, Is.EqualTo(6).Within(1e-9));
            var tip0 = rig.Arm.TipWorld;
            float t = Time.realtimeSinceStartup;
            bool moved = false;
            while (Time.realtimeSinceStartup - t < 6f)
            {
                if ((rig.Arm.TipWorld - tip0).magnitude > 0.3f) moved = true;
                yield return null;
            }
            Assert.That(moved, Is.True, "the claw must move towards the gravel");
            Assert.That(g.Session.State.stats.dugByMachines, Is.GreaterThanOrEqualTo(2));
            Assert.That(rig.Rec.stock, Is.GreaterThanOrEqualTo(2), "machines fill their skip, nothing is sold by itself");
            Assert.That(g.Session.State.money, Is.EqualTo(6).Within(1e-9));
            Assert.That(rig.Root.GetComponentInChildren<BoxCollider>(), Is.Not.Null, "machines must block the player");
        }
    }

    /// <summary>Renders evidence screenshots into docs/screenshots/unity-*.png (category Evidence, run with a GPU).</summary>
    public class EvidenceCapture
    {
        const int W = 1920, H = 1080;

        static string OutDir()
        {
            var d = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs", "screenshots"));
            Directory.CreateDirectory(d);
            return d;
        }

        [UnityTest, Category("Evidence")]
        public IEnumerator CaptureSlice()
        {
            yield return SliceScene.Load();
            var g = GameRoot.Instance;
            yield return Wait(1.0f);
            // 1: spawn view towards the mountain with HUD
            Face(g, new Vector3(0, 0, -8), new Vector3(0, 22, 60));
            yield return Wait(0.6f);
            yield return ShotFp(g, Path.Combine(OutDir(), "unity-01-hof-berg.jpg"));
            // 2: close to the mountain foot, looking down at the gravel (texture + tool)
            Face(g, new Vector3(2, 0, 22), new Vector3(2, 0, 27));
            yield return Wait(0.6f);
            yield return ShotFp(g, Path.Combine(OutDir(), "unity-02-graben.jpg"));
            // 3: dig a few times, capture mid-action
            g.Session.State.SetLevel("shov", 3);
            g.Session.State.SetLevel("bin", 4);
            yield return null;
            for (int i = 0; i < 6; i++)
            {
                g.TestScoopAt(new Vector3(2, g.Session.Field.SampleHeight(2, 26.5f), 26.5f));
                yield return Wait(0.12f);
            }
            yield return ShotFp(g, Path.Combine(OutDir(), "unity-03-graben-aktion.jpg"));
            // 3b: tool at rest, looking at the mountain foot (view model check)
            Face(g, new Vector3(4, 0, 14), new Vector3(4, 1.5f, 30));
            yield return Wait(1.2f);
            yield return ShotFp(g, Path.Combine(OutDir(), "unity-08-werkzeug.jpg"));
            g.Session.State.SetLevel("shov", 7);
            g.Session.State.SetLevel("bin", 2);
            yield return Wait(0.6f);
            yield return ShotFp(g, Path.Combine(OutDir(), "unity-09-goldschaufel.jpg"));
            // 3c: a revealed find and a glitter pebble near the mountain foot
            {
                var fld = g.Session.Field;
                int best = -1;
                float bestD = 1e9f;
                foreach (var h in g.Session.State.hidden)
                {
                    float d = Mathf.Abs(fld.CellX(h.cell)) + Mathf.Abs(fld.CellZ(h.cell) - 4);
                    if (d < bestD) { bestD = d; best = h.cell; }
                }
                fld.Take(best, fld.Count(best));
                float fx = fld.CellX(best), fz = fld.CellZ(best);
                Face(g, new Vector3(fx - 1.5f, 0, fz - 3.5f), new Vector3(fx, fld.CellHeight(best) + 0.2f, fz));
                g.Session.State.SetLevel("det", 3);
                yield return Wait(0.8f);
                yield return ShotFp(g, Path.Combine(OutDir(), "unity-13-fund.jpg"));
                g.Session.State.SetLevel("det", 0);
            }
            // 4: silo with prompt
            Face(g, new Vector3(6.5f, 0, -11), new Vector3(14, 4, -15));
            yield return Wait(0.6f);
            yield return ShotFp(g, Path.Combine(OutDir(), "unity-04-silo.jpg"));
            // 5: yard overview (no HUD)
            Shot(Path.Combine(OutDir(), "unity-05-uebersicht.jpg"), new Vector3(-30, 18, -42), new Vector3(10, 8, 30));
            // 6: mountain from the side, scale check
            Shot(Path.Combine(OutDir(), "unity-06-berg-seite.jpg"), new Vector3(120, 12, -30), new Vector3(0, 25, 90));
            // 7: shop open
            g.Session.State.money = 42.5;
            g.Shop.Open();
            yield return Wait(0.3f);
            yield return ShotFp(g, Path.Combine(OutDir(), "unity-07-shop.jpg"));
            g.Shop.Close();
            // 8: menus (main over the live world, settings in English, pause)
            Face(g, new Vector3(-4, 0, -12), new Vector3(6, 14, 40));
            g.OpenMenu(UI.MenuPanel.Page.Main);
            yield return Wait(0.3f);
            yield return ShotFp(g, Path.Combine(OutDir(), "unity-10-hauptmenue.jpg"));
            g.SetLanguage(true);
            g.OpenMenu(UI.MenuPanel.Page.Settings);
            yield return Wait(0.3f);
            yield return ShotFp(g, Path.Combine(OutDir(), "unity-11-einstellungen-en.jpg"));
            g.Menu.Show(UI.MenuPanel.Page.None);
            Time.timeScale = 1f;
            g.Hud.Visible = true;
            g.Shop.Open();
            yield return Wait(0.3f);
            yield return ShotFp(g, Path.Combine(OutDir(), "unity-12-shop-en.jpg"));
            g.Shop.Close();
            g.SetLanguage(false);
        }

        [UnityTest, Category("Evidence")]
        public IEnumerator CaptureMachines()
        {
            yield return SliceScene.Load();
            var g = GameRoot.Instance;
            g.Session.State.money = 1000;
            g.Session.State.SetLevel("shov", 2);
            g.Session.State.SetLevel("tech_arm", 3);
            foreach (var (type, x, z, yaw) in new[] { ("arm", -3.5f, 19.0f, 10f), ("arm", 0.5f, 19.2f, -5f), ("arm", 4.5f, 18.9f, 20f),
                                                     ("vac", -8.5f, 18.6f, 0f), ("mini", 10.5f, 18.6f, -10f) })
            {
                Debug.Log($"[KW Evidence] {type} slope at {x},{z}: {g.SlopeAt(x, z):0.00}, gravel cells {g.Machines.GravelCellsInReach(x, z, g.Session.Machines.Reach(type))}");
                Assert.That(g.TestPlaceMachine(type, x, z, yaw), Is.Not.Null, type);
            }
            yield return Wait(3.0f);
            // 14: grabber arms at work at the mountain foot (free camera, low and close)
            Shot(Path.Combine(OutDir(), "unity-14-greifarme.jpg"), new Vector3(-6.5f, 2.6f, 12.5f), new Vector3(0.5f, 1.0f, 19.5f));
            yield return Wait(0.7f);
            Shot(Path.Combine(OutDir(), "unity-15-greifarm-nah.jpg"), new Vector3(2.8f, 1.6f, 16.4f), new Vector3(0.5f, 0.9f, 19.6f));
            // 16: first person with prompt next to a machine
            Face(g, new Vector3(-1.4f, 0, 16.9f), new Vector3(0.5f, 0.7f, 19.5f));
            yield return Wait(0.8f);
            yield return ShotFp(g, Path.Combine(OutDir(), "unity-16-maschine-ego.jpg"));
            // 17: placement ghost with reach ring
            Face(g, new Vector3(9f, 0, 14.5f), new Vector3(9f, 0.2f, 19f));
            g.TestShowGhost("arm", 9f, 19f, 0);
            yield return Wait(0.3f);
            yield return ShotFp(g, Path.Combine(OutDir(), "unity-17-platzieren.jpg"));
            g.Machines.HideGhost();
            // 18: shop with the machine cards
            g.Shop.Open();
            yield return Wait(0.3f);
            yield return ShotFp(g, Path.Combine(OutDir(), "unity-18-shop-maschinen.jpg"));
            g.Shop.Close();
            // 19/20: suction pipe and mini digger
            Shot(Path.Combine(OutDir(), "unity-19-saugrohr.jpg"), new Vector3(-13.5f, 2.6f, 13.8f), new Vector3(-8.5f, 1.2f, 19.5f));
            yield return Wait(0.9f);
            Shot(Path.Combine(OutDir(), "unity-20-minibagger.jpg"), new Vector3(15.5f, 3.0f, 12.5f), new Vector3(10.5f, 1.2f, 19f));
            yield return Wait(0.6f);
            Shot(Path.Combine(OutDir(), "unity-21-minibagger-2.jpg"), new Vector3(15.5f, 3.0f, 12.5f), new Vector3(10.5f, 1.2f, 19f));
            // 22-28: the big machines, each on a free level spot found automatically
            foreach (var t in new[] { "bag", "big", "loader", "drag", "wheel", "blast", "laser" }) g.Session.State.SetLevel("tech_" + t, 1);
            g.Session.State.SetLevel("tech_vac", 1); g.Session.State.SetLevel("tech_mini", 1);
            g.Session.State.money = 1e12;
            g.Player.Teleport(new Vector3(0, g.Session.Field.SampleHeight(0, -18) + 0.2f, -18), 0, 0);
            int shot = 22;
            foreach (var (type, cx, cz, cam) in new[] { ("bag", 16f, 14f, 9f), ("big", -15f, 13f, 14f), ("loader", 2f, 8f, 13f), ("drag", 32f, 6f, 22f),
                                                       ("wheel", -34f, 6f, 20f), ("blast", 22f, 34f, 13f), ("laser", -24f, 34f, 14f) })
            {
                var spot = FindSpot(g, type, new Vector2(cx, cz), 30f);
                if (spot == null) { Debug.Log("[KW Evidence] no spot for " + type); continue; }
                var s = spot.Value;
                var rig = g.TestPlaceMachine(type, s.x, s.z, 0);
                Assert.That(rig, Is.Not.Null, type);
                Assert.That(rig.Arm, Is.Not.Null, type + " rig");
                Debug.Log($"[KW Evidence] {type} at {s.x:0.0},{s.z:0.0}");
                yield return Wait(type == "drag" || type == "loader" ? 6f : type == "blast" ? 4.6f : 3f);
                Shot(Path.Combine(OutDir(), $"unity-{shot++}-{type}.jpg"), s + new Vector3(-0.55f * cam, 0.45f * cam, -0.8f * cam), s + Vector3.up * (cam * 0.12f) + Vector3.forward * cam * 0.15f);
            }
        }

        /// <summary>Nearest level, free spot to `center` from which `type` reaches gravel.</summary>
        static Vector3? FindSpot(GameRoot g, string type, Vector2 center, float radius)
        {
            Vector3? best = null;
            float bestD = float.MaxValue;
            float reach = g.Session.Machines.Reach(type);
            for (float z = center.y - radius; z <= center.y + radius; z += 1f)
                for (float x = center.x - radius; x <= center.x + radius; x += 1f)
                {
                    float d = (new Vector2(x, z) - center).sqrMagnitude;
                    if (d > radius * radius || d >= bestD) continue;
                    var p = new Vector3(x, g.Session.Field.SampleHeight(x, z), z);
                    if (!g.PlacementOk(type, p, null)) continue;
                    if (g.Machines.GravelCellsInReach(x, z, reach * 0.8f) < 4) continue;
                    bestD = d;
                    best = p;
                }
            return best;
        }

        static IEnumerator Wait(float seconds)
        {
            float t = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t < seconds) yield return null;
        }

        static void Face(GameRoot g, Vector3 feetXZ, Vector3 lookAt)
        {
            var f = g.Session.Field;
            var feet = new Vector3(feetXZ.x, f.SampleHeight(feetXZ.x, feetXZ.z) + 0.05f, feetXZ.z);
            Vector3 eye = feet + Vector3.up * 1.62f;
            Vector3 d = lookAt - eye;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            g.Player.Teleport(feet, yaw, pitch);
        }

        /// <summary>5-million mountain, single stones, the node skill tree, the fleet page and conveyor belts.</summary>
        [UnityTest, Category("Evidence")]
        public IEnumerator CaptureTreeAndBelts()
        {
            yield return SliceScene.Load();
            var g = GameRoot.Instance;
            var st = g.Session.State;
            yield return Wait(1.0f);
            // the smaller mountain from the yard
            Shot(Path.Combine(OutDir(), "unity-42-berg-5mio.jpg"), new Vector3(-34, 16, -38), new Vector3(0, 12, 55));
            // hands: single stones lift out of the gravel
            Face(g, new Vector3(2, 0, 16.5f), new Vector3(2, 0, 21));
            yield return Wait(0.6f);
            for (int i = 0; i < 3; i++)
            {
                g.TestScoopAt(new Vector3(2 + i * 0.3f, g.Session.Field.SampleHeight(2, 20.5f), 20.5f));
                yield return Wait(0.1f);
            }
            yield return ShotFp(g, Path.Combine(OutDir(), "unity-43-einzelner-stein.jpg"));

            // a mid-game skill state
            st.money = 1e7;
            foreach (var id in new[] { "shov", "shov", "shov", "pow", "pow", "pow", "reach", "wide", "bin", "bin", "bin", "bin", "shoes", "shoes", "jump", "magnet",
                                       "trade", "trade", "trade", "junkV", "det", "treasure", "tech_arm", "tech_arm", "tech_vac", "tech_mini", "sieb", "shake", "silo", "truck", "crew", "bspd" })
                g.Session.Economy.Buy(id);
            st.money = 1850;
            g.Shop.Open();
            g.Hud.Visible = false;   // as in the game (ToggleShop hides the HUD)
            g.Shop.Show(UI.ShopPanel.Tab.Skills);
            yield return Wait(0.4f);
            g.Shop.Tree.FocusFrontier();
            yield return Wait(0.6f);
            yield return ShotFp(g, Path.Combine(OutDir(), "unity-44-skilltree.jpg"));
            g.Shop.Tree.Fit();
            g.Shop.Tree.TestHover("pow");
            yield return Wait(0.5f);
            yield return ShotFp(g, Path.Combine(OutDir(), "unity-45-skilltree-ganz.jpg"));
            g.Shop.Show(UI.ShopPanel.Tab.Fleet);
            yield return Wait(0.4f);
            yield return ShotFp(g, Path.Combine(OutDir(), "unity-46-fuhrpark.jpg"));
            g.Shop.Close();
            g.Hud.Visible = true;

            // belts: a hopper at the mountain foot with two machines next to it, a sale on the belt
            st.money = 1e6;
            g.TestPlaceMachine("arm", -3.5f, 17.5f, 0);
            g.TestPlaceMachine("mini", 4.5f, 17f, 0);
            var line = g.TestPlaceHopper(0.5f, 12.5f);
            Debug.Log("[KW Evidence] belt length " + (line != null ? line.Len.ToString("0.0") : "none"));
            g.Belts.Pour(line, 80);
            yield return Wait(4f);
            Shot(Path.Combine(OutDir(), "unity-47-band-weit.jpg"), new Vector3(-16, 7, -6), new Vector3(7, 6, -4));
            Shot(Path.Combine(OutDir(), "unity-48-band-silo.jpg"), new Vector3(1, 15, -30), new Vector3(13, 9, -12));
            var mid = line.Tail + line.F * 7f;
            Shot(Path.Combine(OutDir(), "unity-49-band-nah.jpg"), mid + line.R * 3.2f + Vector3.up * 1.4f - line.F * 2f, mid + line.F * 1.5f);
            Face(g, new Vector3(0.5f, 0, 9.3f), new Vector3(0.5f, 1.2f, 12.5f));
            st.bag = 40;
            yield return Wait(0.5f);
            yield return ShotFp(g, Path.Combine(OutDir(), "unity-50-trichter.jpg"));
        }

        static IEnumerator ShotFp(GameRoot g, string path)
        {
            var ps = g.Ui.panelSettings;
            var hudRt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            ps.targetTexture = hudRt;
            ps.clearColor = true;
            ps.colorClearValue = new Color(0, 0, 0, 0);
            yield return null;
            yield return null;
            var head = Camera.main.transform;
            if (g.Scatter != null) { g.Scatter.ForceRebuild(); g.Scatter.Draw(); Debug.Log("[KW Evidence] scatter instances " + g.Scatter.InstanceCount); }
            var world = Render(head.position, head.position + head.forward, head.up);
            var ui = Read(hudRt);
            Color[] a = world.GetPixels(), b = ui.GetPixels();
            for (int i = 0; i < a.Length; i++) a[i] = a[i] * (1f - b[i].a) + b[i];
            world.SetPixels(a);
            world.Apply();
            File.WriteAllBytes(path, world.EncodeToJPG(88));
            Object.Destroy(world);
            Object.Destroy(ui);
            ps.targetTexture = null;
            ps.clearColor = false;
            hudRt.Release();
            Object.Destroy(hudRt);
            Debug.Log("[KW Evidence] " + path);
        }

        static void Shot(string path, Vector3 from, Vector3 lookAt)
        {
            var t = Render(from, lookAt, Vector3.up);
            File.WriteAllBytes(path, t.EncodeToJPG(88));
            Object.Destroy(t);
            Debug.Log("[KW Evidence] " + path);
        }

        static Texture2D Render(Vector3 from, Vector3 lookAt, Vector3 up)
        {
            var main = Camera.main;
            var go = new GameObject("EvidenceCamera");
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(main);
            cam.enabled = false;
            go.transform.SetPositionAndRotation(from, Quaternion.LookRotation(lookAt - from, up));
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            var req = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req);
            else { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; }
            var tex = Read(rt);
            rt.Release();
            Object.Destroy(rt);
            Object.Destroy(go);
            return tex;
        }

        static Texture2D Read(RenderTexture rt)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            return tex;
        }
    }
}
