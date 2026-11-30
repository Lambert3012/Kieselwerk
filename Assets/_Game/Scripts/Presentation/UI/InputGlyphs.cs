using System.Collections.Generic;
using KW.Presentation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KW.Presentation.UI
{
    /// <summary>
    /// Which device the player is using right now (keyboard/mouse or gamepad) and how a key is shown:
    /// as a glyph texture (mouse buttons, gamepad buttons; Figma board "Eingabe-Symbole", rendered by
    /// tools/ui/build_input_glyphs.py into Resources/UI/Input) or as a key-cap letter.
    /// Keys are written in keyboard terms everywhere ("E", "B", "T", "LMB", "RMB", "Space"); the wheel-loader
    /// bucket uses the actions "Lift"/"Lower" (mouse right/left, gamepad RB/LB).
    /// </summary>
    public static class InputGlyphs
    {
        public static bool PadActive { get; private set; }

        static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        // keyboard key -> gamepad glyph (bindings in GameRoot / FirstPersonController)
        static readonly Dictionary<string, string> Pad = new Dictionary<string, string>
        {
            { "E", "pad-x" }, { "T", "pad-y" }, { "B", "dpad-up" }, { "Space", "pad-a" },
            { "LMB", "pad-rt" }, { "RMB", "pad-b" }, { "Lift", "pad-rb" }, { "Lower", "pad-lb" },
            { "R", "dpad-left" }, { "Q", "dpad-down" }, { "M", "pad-view" }, { "U", "dpad-right" }, { "G", "pad-lb" }, { "Done", "pad-a" },
        };

        static readonly Dictionary<string, string> Mouse = new Dictionary<string, string>
        {
            { "LMB", "mouse-left" }, { "RMB", "mouse-right" }, { "Lift", "mouse-right" }, { "Lower", "mouse-left" },
        };

        /// <summary>Call once per frame: the last device that was really used wins.</summary>
        public static void Track()
        {
            var pad = Gamepad.current;
            if (pad != null && pad.wasUpdatedThisFrame)
            {
                bool any = pad.leftStick.ReadValue().sqrMagnitude > 0.09f || pad.rightStick.ReadValue().sqrMagnitude > 0.09f
                           || pad.buttonSouth.isPressed || pad.buttonNorth.isPressed || pad.buttonEast.isPressed || pad.buttonWest.isPressed
                           || pad.rightTrigger.isPressed || pad.leftTrigger.isPressed || pad.dpad.ReadValue().sqrMagnitude > 0.1f
                           || pad.leftShoulder.isPressed || pad.rightShoulder.isPressed || pad.startButton.isPressed;
                if (any) PadActive = true;
            }
            if (PadActive)
            {
                var kb = Keyboard.current;
                var m = UnityEngine.InputSystem.Mouse.current;
                if ((kb != null && kb.anyKey.wasPressedThisFrame)
                    || (m != null && (m.delta.ReadValue().sqrMagnitude > 4f || m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame)))
                    PadActive = false;
            }
        }

        /// <summary>Glyph for a key on the active device, or null if the key is shown as a letter.</summary>
        public static Texture2D Glyph(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            string id = null;
            if (PadActive) Pad.TryGetValue(key, out id);
            else Mouse.TryGetValue(key, out id);
            if (id == null) return null;
            if (!Cache.TryGetValue(id, out var tex))
            {
                tex = Resources.Load<Texture2D>("UI/Input/" + id);
                Cache[id] = tex;
            }
            return tex;
        }

        /// <summary>Key-cap letter when there is no glyph (gamepad: stick for W/S, else the keyboard letter).</summary>
        public static string Letter(string key)
        {
            if (PadActive && (key == "W" || key == "W/S")) return "LS";
            return key == "Space" ? Texts.L("Leer", "Space") : key;
        }

        /// <summary>Key name inside a sentence ("B belt → …", "right click to lift").</summary>
        public static string Name(string key)
        {
            if (!PadActive)
                return key switch
                {
                    "LMB" => Texts.L("Linksklick", "left click"),
                    "RMB" or "Lift" => Texts.L("Rechtsklick", "right click"),
                    "Lower" => Texts.L("Linksklick", "left click"),
                    "Space" or "Done" => Texts.L("Leertaste", "Space"),
                    _ => key,
                };
            return key switch
            {
                "E" => "X", "T" => "Y", "Space" => "A", "LMB" => "RT", "RMB" => "B", "Lift" => "RB", "Lower" => "LB",
                "B" => Texts.L("Steuerkreuz ↑", "D-pad ↑"),
                "Q" => Texts.L("Steuerkreuz ↓", "D-pad ↓"),
                "R" => Texts.L("Steuerkreuz ←", "D-pad ←"),
                "U" => Texts.L("Steuerkreuz →", "D-pad →"),
                "G" => "LB",
                "Done" => "A",
                "M" => "View",
                _ => key,
            };
        }
    }
}
