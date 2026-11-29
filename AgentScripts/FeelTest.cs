using System.Reflection;
using System.Threading.Tasks;
using KW.Presentation;
using KW.Presentation.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>Agent check for the movement feel: walks forward (simulated W, optionally sprint) for a few seconds and
/// reports footsteps, the surface under the feet and how smooth the eye height is (biggest jump per frame).</summary>
public static class FeelTest
{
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

    /// <summary>Holds the left mouse button at the heap: counts digs and how far the arm was out of step at each dig.</summary>
    public static async Task<string> DigHold(float x, float z, float yaw, float pitch, float seconds)
    {
        var g = Prepare();
        float y = g.Session.Field.SampleHeight(x, z) + 0.3f;
        g.Player.Teleport(new Vector3(x, y, z), yaw, pitch);
        await Task.Delay(300);
        Cursor.lockState = CursorLockMode.Locked;
        var tool = Object.FindFirstObjectByType<KW.Presentation.Player.ToolView>();
        var fixF = typeof(KW.Presentation.Player.ToolView).GetField("_phaseFix", BindingFlags.NonPublic | BindingFlags.Instance);
        int digs = 0, bag0 = g.Session.State.bag, lastBag = bag0;
        float errSum = 0, errMax = 0, t0 = Time.realtimeSinceStartup;
        var mouse = Mouse.current;
        while (Time.realtimeSinceStartup - t0 < seconds)
        {
            var ms = new MouseState();
            ms = ms.WithButton(MouseButton.Left, true);
            InputSystem.QueueStateEvent(mouse, ms);
            await Task.Yield();
            int bag = g.Session.State.bag;
            if (bag != lastBag)
            {
                lastBag = bag;
                digs++;
                float e = Mathf.Abs((float)fixF.GetValue(tool));
                if (digs > 1) { errSum += e; errMax = Mathf.Max(errMax, e); }
            }
        }
        InputSystem.QueueStateEvent(mouse, new MouseState());
        return $"digs {digs} in {seconds:0.0}s, stones +{g.Session.State.bag - bag0}, period {tool.CyclePeriod:0.00}s, " +
               $"phase error at dig avg {(digs > 1 ? errSum / (digs - 1) : 0):0.00} max {errMax:0.00} (cycle units)";
    }

    public static async Task<string> Walk(float x, float z, float yaw, float seconds, bool sprint)
    {
        var g = Prepare();
        float y = g.Session.Field.SampleHeight(x, z) + 0.3f;
        g.Player.Teleport(new Vector3(x, y, z), yaw, 10f);
        await Task.Delay(300);
        int steps = 0, land = 0;
        var surf = new int[3];
        var sm = typeof(GameRoot).GetMethod("Surface", BindingFlags.NonPublic | BindingFlags.Instance);
        System.Action<float> onStep = v => { steps++; surf[(int)sm.Invoke(g, null)]++; };
        System.Action<float> onLand = v => land++;
        g.Player.Step += onStep;
        g.Player.Landed += onLand;
        var kb = Keyboard.current;
        var keys = sprint ? new KeyboardState(Key.W, Key.LeftShift) : new KeyboardState(Key.W);
        float maxJump = 0, lastY = Camera.main.transform.position.y, t0 = Time.realtimeSinceStartup;
        int frames = 0;
        float startZ = g.Player.transform.position.z, startX = g.Player.transform.position.x;
        while (Time.realtimeSinceStartup - t0 < seconds)
        {
            InputSystem.QueueStateEvent(kb, keys);
            await Task.Yield();
            float cy = Camera.main.transform.position.y;
            maxJump = Mathf.Max(maxJump, Mathf.Abs(cy - lastY));
            lastY = cy;
            frames++;
        }
        InputSystem.QueueStateEvent(kb, new KeyboardState());
        g.Player.Step -= onStep;
        g.Player.Landed -= onLand;
        var p = g.Player.transform.position;
        float dist = new Vector2(p.x - startX, p.z - startZ).magnitude;
        return $"walked {dist:0.0} m in {seconds:0.0}s, steps {steps} (gravel {surf[0]} hard {surf[1]} metal {surf[2]}), lands {land}, " +
               $"max eye jump/frame {maxJump * 100:0.0} cm, fps {frames / seconds:0}, sprintFov {g.Player.SprintAmount:0.00}";
    }
}
