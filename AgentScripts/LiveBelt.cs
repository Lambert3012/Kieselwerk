using System.Reflection;
using KW.Presentation;
using KW.Presentation.UI;
using UnityEngine;

/// <summary>Live checks in the open editor (Play Mode): belts, HUD v2, skill tree. Never saves, never plays sound.</summary>
public static class LiveBelt
{
    /// <summary>Drops the player onto the belt walkway s metres up and checks that they stay standing on it.</summary>
    public static async System.Threading.Tasks.Task<string> Walkway(float s, float yaw)
    {
        var g = Prepare();
        if (g.Belts.Lines.Count == 0) return "no belt";
        var l = g.Belts.Lines[0];
        var p = l.Tail + l.F * s + l.R * 1.05f + Vector3.up * 0.3f;
        g.Player.Teleport(p, yaw, 5f);
        await System.Threading.Tasks.Task.Delay(1500);
        var now = g.Player.transform.position;
        return $"ladders {g.Player.Ladders.Count}; dropped at y {p.y:0.0}, after 1.5 s y {now.y:0.0} (fell {p.y - now.y:0.0} m)";
    }

    /// <summary>What the player is doing right now (to avoid disturbing a human who plays).</summary>
    public static string Activity()
    {
        var g = GameRoot.Instance;
        if (g == null) return "no game";
        var p = g.Player.transform.position;
        return $"money {g.Session.State.money:0.00} bag {g.Session.State.bag} shop {g.Shop.IsOpen} menu {g.Menu.IsOpen} pos {p.x:0.0},{p.z:0.0} skills {g.Session.State.skills.Count}";
    }

    public static string Info() =>
        UnityEngine.SceneManagement.SceneManager.GetActiveScene().path + " | playing " + Application.isPlaying + " | root " + (GameRoot.Instance != null);

    /// <summary>Edit Mode only: open the game scene (the editor may start with another scene).</summary>
    public static string OpenGameScene()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Game/Scenes/Kieselwerk.unity");
        return Info();
    }

    static GameRoot Prepare()
    {
        var g = GameRoot.Instance;
        GameRoot.SavesDisabled = true;
        UnityEditor.EditorUtility.audioMasterMute = true;
        if (g.Menu.IsOpen)
        {
            g.Menu.Show(MenuPanel.Page.None);
            typeof(GameRoot).GetMethod("CloseMenu", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(g, null);
        }
        Time.timeScale = 1f;
        return g;
    }

    /// <summary>A mid-game yard: machines at the mountain foot, one belt, stones on it.</summary>
    public static string Setup()
    {
        var g = Prepare();
        var s = g.Session;
        s.State.money = 1e6;
        foreach (var id in new[] { "shov", "shov", "bin", "bin", "bin", "tech_arm", "tech_vac", "tech_mini", "det" }) s.Economy.Buy(id);
        float foot = 12f;
        while (s.Field.SampleHeight(0.5f, foot) < 0.3f && foot < 80f) foot += 0.25f;
        g.TestPlaceMachine("arm", -3.5f, foot - 1.2f, 0);
        g.TestPlaceMachine("mini", 4.5f, foot - 2f, 0);
        var line = g.TestPlaceHopper(0.5f, foot - 7f);
        g.Belts.Pour(line, 60);
        s.State.money = 1850;
        s.State.bag = 40;
        return $"foot z {foot:0.0}, belt {line?.Len:0.0} m, machines {s.State.machines.Count}";
    }

    public static string Look(float x, float z, float lx, float ly, float lz)
    {
        var g = Prepare();
        var f = g.Session.Field;
        var feet = new Vector3(x, f.SampleHeight(x, z) + 0.05f, z);
        var d = new Vector3(lx, ly, lz) - (feet + Vector3.up * 1.62f);
        g.Player.Teleport(feet, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
        return "ok";
    }

    /// <summary>Ladder check: how many ladders, and stand on top of ladder i looking over the works.</summary>
    public static string Ladders(int i, float yaw, float pitch)
    {
        var g = Prepare();
        var ls = g.Player.Ladders;
        if (ls.Count == 0) return "no ladders";
        var l = ls[Mathf.Clamp(i, 0, ls.Count - 1)];
        g.Player.Teleport(l.Exit, yaw, pitch);
        return $"{ls.Count} ladders; {l.Name}: bottom {l.Bottom:F2} top {l.Top:F2} exit {l.Exit:F2} out {l.Out:F2}";
    }

    /// <summary>Starts a delivery order now (the customer truck comes); fill = share already delivered.</summary>
    public static string Order(float fill)
    {
        var g = Prepare();
        var st = g.Session.State;
        if (st.order == null || !st.order.active)
            st.order = new KW.Core.Economy.OrderRecord { customer = 1, amount = 400, baseline = KW.Core.Economy.Orders.Delivered(st), reward = 8, timeLeft = 300, duration = 300, active = true };
        st.stats.sold = st.order.baseline + (long)(st.order.amount * fill) - st.stats.machineSold;
        return $"order active, delivered {KW.Core.Economy.Orders.Delivered(st) - st.order.baseline}/{st.order.amount}";
    }

    public static string TruckInfo()
    {
        var t = GameObject.Find("CustomerTruck");
        var g = GameRoot.Instance;
        if (t == null) return "no truck; prefab " + (g.CustomerTruckPrefab != null);
        var r = t.GetComponentsInChildren<Renderer>();
        var b = r[0].bounds; foreach (var x in r) b.Encapsulate(x.bounds);
        return $"truck at {t.transform.position:F1} rot {t.transform.eulerAngles:F0} bounds {b.size:F1} renderers {r.Length}";
    }

    /// <summary>Kicks the first barrel from 1.5 m and reports how far it went after a moment (async).</summary>
    public static async System.Threading.Tasks.Task<string> KickTest()
    {
        var g = Prepare();
        var u = g.Props.Items.Find(i => i.Kind == KW.Presentation.World.PropUse.Kind.Kick && i.T.name == "Barrel");
        if (u == null) return "no barrel; usable " + g.Props.Items.Count;
        var p0 = u.T.position;
        var from = p0 + new Vector3(-1.5f, 0, 0);
        Look(from.x, from.z, p0.x, 0.5f, p0.z);
        g.Props.Kick(u, from);
        await System.Threading.Tasks.Task.Delay(2500);
        return $"usable {g.Props.Items.Count}; barrel moved {Vector3.Distance(p0, u.T.position):0.0} m, now {u.T.position:F1}";
    }

    /// <summary>A machine without a belt, its skip filled to `fill`: the heap and the "!" should show.</summary>
    public static string PileTest(float fill)
    {
        var g = Prepare();
        var s = g.Session;
        s.State.money = 1e6;
        float foot = 12f;
        while (s.Field.SampleHeight(-22f, foot) < 0.3f && foot < 80f) foot += 0.25f;
        s.Economy.Buy("tech_arm");
        var rig = g.TestPlaceMachine("mini", -22f, foot - 2.2f, 180);
        if (rig == null) return "no machine";
        rig.Rec.stock = (long)(s.Machines.Capacity(rig.Rec) * fill);
        Look(-19f, foot - 7.5f, -22f, 1.5f, foot - 2.2f);
        return $"mini at z {foot - 2.2f:0.0}, stock {rig.Rec.stock}/{s.Machines.Capacity(rig.Rec)}";
    }

    /// <summary>Places a Bagger and a Grossbagger at the mountain foot (west) and looks at them.</summary>
    public static string Excavators()
    {
        var g = Prepare();
        var s = g.Session;
        s.State.money = 1e8;
        foreach (var id in new[] { "tech_arm", "tech_vac", "tech_mini", "tech_bag" }) s.Economy.Buy(id);
        float foot = 12f;
        while (s.Field.SampleHeight(-30f, foot) < 0.3f && foot < 80f) foot += 0.25f;
        var a = g.TestPlaceMachine("bag", -33f, foot - 3f, 0);
        var b = g.TestPlaceMachine("big", -24f, foot - 5f, 0);
        Look(-29f, foot - 15f, -28f, 2.5f, foot - 3f);
        return $"bag {(a != null)}, big {(b != null)}, foot {foot:0.0}";
    }

    public static string DoorInfo()
    {
        var c = GameRoot.Instance.SiteContainer;
        Transform d = null;
        foreach (var t in c.GetComponentsInChildren<Transform>()) if (t.name == "Door") d = t;
        if (d == null) return "no door";
        // stand 2 m in front of it (away from the container centre) and look at it
        var out_ = d.position - c.position; out_.y = 0; out_ = out_.normalized;
        var stand = d.position + out_ * 2.0f;
        Look(stand.x, stand.z, d.position.x, 1.3f, d.position.z);
        return $"door at {d.position:F2} rot {d.localEulerAngles:F0}";
    }

    /// <summary>Buys "silo" levels up to n and lets the ring grow (animated), then looks at it.</summary>
    public static string SiloLevels(int n)
    {
        var g = Prepare();
        var s = g.Session;
        s.State.money = 1e9;
        while (s.State.Level("silo") < n && s.Economy.Buy("silo") == KW.Core.Economy.BuyResult.Ok) { }
        g.Silos.Sync(true);
        Look(4f, -30f, 38f, 6f, -16f);
        return "silo level " + s.State.Level("silo");
    }

    /// <summary>Gets into the wheel loader and drives it (throttle/steer) for `seconds`; reports the distance.</summary>
    public static async System.Threading.Tasks.Task<string> DriveTest(float throttle, float steer, float seconds)
    {
        var g = Prepare();
        if (g.Session.State.Level("tech_loader") == 0) g.Session.State.SetLevel("tech_loader", 1);
        if (g.Drive.Vehicle == null) return "no loader prop";
        if (!g.Drive.Driving) g.Drive.Enter();
        var p0 = g.Drive.Vehicle.position;
        g.Drive.TestThrottle = throttle;
        g.Drive.TestSteer = steer;
        await System.Threading.Tasks.Task.Delay((int)(seconds * 1000));
        g.Drive.TestThrottle = 0;
        g.Drive.TestSteer = 0;
        var p1 = g.Drive.Vehicle.position;
        return $"drove {Vector3.Distance(p0, p1):0.0} m from {p0:F1} to {p1:F1}, speed {g.Drive.Speed:0.0}, forward {g.Drive.Forward:F2}, last block {g.Drive.LastBlock}";
    }

    /// <summary>Gets out and looks at the loader from its left side, with the forward arrow end on the right of the picture.</summary>
    public static string LookAtLoader()
    {
        var g = Prepare();
        if (g.Drive.Driving) g.Drive.Exit();
        var v = g.Drive.Vehicle.position;
        var f = g.Drive.Forward;
        var side = Vector3.Cross(Vector3.up, f).normalized;
        var stand = v - side * 9f;
        Look(stand.x, stand.z, v.x, 1.5f, v.z);
        return $"loader at {v:F1}, forward {f:F2}, bucket point {g.Drive.BucketPoint():F1}";
    }

    /// <summary>Drive to the mountain foot, scoop a few times, report the arm rotation and the bag.</summary>
    public static async System.Threading.Tasks.Task<string> LoaderScoop()
    {
        var g = Prepare();
        var s = g.Session;
        var log = new System.Text.StringBuilder();
        s.State.loaderOwned = false;
        s.State.stats.earned = 1e6;
        s.State.money = 10000;
        log.Append($"buy {s.Loader.Buy()} money {s.State.money:0}; ");
        if (!g.Drive.Driving) g.Drive.Enter();
        float foot = 8f;
        while (s.Field.SampleHeight(-14f, foot) < 0.4f && foot < 80f) foot += 0.25f;
        g.Drive.Park(-14f, foot - 9f, 0f);                // facing the mountain, a few metres before the foot
        g.Drive.TestArmAngle = float.NaN;
        for (int i = 0; i < 40; i++) { g.Drive.MoveBucket(-1, 0.05f); }
        await System.Threading.Tasks.Task.Delay(800);
        log.Append($"arm {g.Drive.ArmAngle:0} down {g.Drive.BucketDown}; ");
        g.Drive.TestThrottle = 1f;
        await System.Threading.Tasks.Task.Delay(3500);
        g.Drive.TestThrottle = 0f;
        log.Append($"load {s.Loader.Load}/{s.Loader.Capacity} speed {g.Drive.Speed:0.0} at z {g.Drive.Vehicle.position.z:0.0} (foot {foot:0.0}); ");
        return log.ToString();
    }

    /// <summary>Lift the bucket, park in front of the silo and tip it.</summary>
    public static async System.Threading.Tasks.Task<string> LoaderDump()
    {
        var g = Prepare();
        var s = g.Session;
        for (int i = 0; i < 60; i++) g.Drive.MoveBucket(1, 0.05f);
        var silo = g.Silo.position;
        var d = new Vector3(-silo.x, 0, -silo.z).normalized;   // approach from the yard side
        var at = silo + d * 9f;
        float yaw = Mathf.Atan2(-d.x, -d.z) * Mathf.Rad2Deg;
        g.Drive.Park(at.x, at.z, yaw);
        await System.Threading.Tasks.Task.Delay(900);
        int load = s.Loader.Load;
        double money = s.State.money;
        typeof(KW.Presentation.GameRoot).GetMethod("DumpLoader", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(g, new object[] { null });
        await System.Threading.Tasks.Task.Delay(600);
        return $"dumped {load} stones, money {money:0.00} -> {s.State.money:0.00}, load now {s.Loader.Load}, arm {g.Drive.ArmAngle:0}";
    }

    /// <summary>Side view of the parked loader with the arms held at `angle` degrees.</summary>
    public static async System.Threading.Tasks.Task<string> ArmsAt(float angle)
    {
        var g = Prepare();
        if (g.Drive.Driving) g.Drive.Exit();
        g.Drive.TestArmAngle = angle;
        var v = g.Drive.Vehicle.position;
        var right = Vector3.Cross(Vector3.up, g.Drive.Forward).normalized;
        var stand = v + right * 10f;
        Look(stand.x, stand.z, v.x, 1.8f, v.z);
        await System.Threading.Tasks.Task.Delay(900);
        return "arms held at " + angle;
    }

    public static string Floods()
    {
        var g = Prepare();
        int n = 0;
        foreach (var u in g.Props.Items)
            if (u.Kind == KW.Presentation.World.PropUse.Kind.FloodLight && !u.On) { g.Props.Toggle(u); n++; }
        return "flood lights on: " + n;
    }

    public static string CraneBuy()
    {
        var g = Prepare();
        g.Session.State.money = 1e6;
        var r = g.Session.Crane.Buy();
        return $"crane {r}, level {g.Session.Crane.Level}, target {(g.Session.Crane.Target != null ? g.Session.Crane.Target.type : "-")}";
    }

    public static string CraneState()
    {
        var c = GameRoot.Instance.Session.Crane;
        var grab = GameObject.Find("Grab");
        return $"phase {c.Phase:0.00} target {(c.Target != null ? c.Target.type + " stock " + c.Target.stock : "-")} grab {(grab != null ? grab.transform.position.ToString("F1") : "-")}";
    }

    public static string Shop(int tab)
    {
        var g = Prepare();
        if (tab < 0) { if (g.Shop.IsOpen) g.Shop.Close(); g.Hud.Visible = true; return "closed"; }
        if (!g.Shop.IsOpen) g.Shop.Open();
        g.Hud.Visible = false;
        g.Shop.Show((ShopPanel.Tab)tab);
        return "tab " + tab;
    }
}
