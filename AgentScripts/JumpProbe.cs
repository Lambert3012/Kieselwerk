using System.Reflection;
using System.Threading.Tasks;
using KW.Presentation;
using KW.Presentation.UI;
using KW.Presentation.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>Plan 16 step 0.2: digs at the heap (simulated left mouse) and reports how far stones of the bed jump when
/// the heap below them changes, and how many fill in from below. With PebbleScatter.SettleSeconds > 0 the jump is
/// played as a short ease-out instead of a one-frame pop.</summary>
public static class JumpProbe
{
    public static async Task<string> Dig(float x, float z, float yaw, float pitch, float seconds, float settle)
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
        g.Session.State.bag = 0;
        var bed = Object.FindFirstObjectByType<PebbleScatter>();
        bed.SettleSeconds = settle;
        float y = g.Session.Field.SampleHeight(x, z) + 0.3f;
        g.Player.Teleport(new Vector3(x, y, z), yaw, pitch);
        await Task.Delay(500);
        PebbleScatter.ResetStats();
        Cursor.lockState = CursorLockMode.Locked;
        var mouse = Mouse.current;
        int bag0 = g.Session.State.bag;
        float t0 = Time.realtimeSinceStartup;
        int frames = 0; float worst = 0; int f0 = Time.frameCount;
        while (Time.realtimeSinceStartup - t0 < seconds)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left, true));
            await Task.Yield();
            worst = Mathf.Max(worst, Time.unscaledDeltaTime);
        }
        frames = Time.frameCount - f0;
        InputSystem.QueueStateEvent(mouse, new MouseState());
        await Task.Delay(400);
        return $"settle {settle:0.00}s · stones +{g.Session.State.bag - bag0} · rebuilds {PebbleScatter.Rebuilds} · " +
               $"moved {PebbleScatter.TotalMoved} (peak jump {PebbleScatter.PeakShift * 100f:0.0} cm, last mean {PebbleScatter.LastMeanShift * 100f:0.0} cm) · " +
               $"filled in from below {PebbleScatter.TotalBorn} · {frames / seconds:0} fps avg, worst frame {worst * 1000f:0.0} ms";
    }
}
