using System;
using UnityEngine;

namespace KW.Presentation.Feedback
{
    /// <summary>
    /// Cracking a pebble (plan 18): the stone comes up in front of the camera, two hammer taps shake it, it splits and
    /// opens like a book – plain grey inside, or a druse, a gold vein, an ammonite (Blender: tools/blender/build_crack.py
    /// → Resources/Models/CrackHalves). Half A stays, half B swings 180° to the side so both faces look at you.
    /// </summary>
    public sealed class CrackView : MonoBehaviour
    {
        public const float TapAt = 0.25f, SplitAt = 0.5f, Length = 2.6f;

        Transform _root, _halfB, _druse, _gold, _fossil;
        float _t = -1f;
        bool _split;
        KW.Core.GameSession.CrackKind _kind;

        /// <summary>The hammer hits (1st, 2nd tap) – the host plays the knock.</summary>
        public event Action<int> Tapped;
        /// <summary>The stone splits open and shows what was inside.</summary>
        public event Action<KW.Core.GameSession.CrackKind> Opened;

        public bool Busy => _t >= 0f;

        public void Init(Transform cam)
        {
            var prefab = Resources.Load<GameObject>("Models/CrackHalves");
            if (prefab == null) return;
            var go = Instantiate(prefab, cam, false);
            go.name = "CrackView";
            _root = go.transform;
            _root.localPosition = new Vector3(0.02f, -0.06f, 0.42f);
            _root.localRotation = Quaternion.identity;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // the halves are open shells seen from both sides (the FBX axis flip turns some faces away): no culling
                var mats = r.materials;
                foreach (var m in mats) if (m != null && m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
                r.materials = mats;
            }
            // half B (shell + face) under its own pivot so it can swing open
            _halfB = new GameObject("HalfB").transform;
            _halfB.SetParent(_root, false);
            foreach (var n in new[] { "ShellB", "FaceB" })
            {
                var c = Find(n);
                if (c != null) c.SetParent(_halfB, true);
            }
            _druse = Find("In_Druse"); _gold = Find("In_Gold"); _fossil = Find("In_Fossil");
            go.SetActive(false);
        }

        Transform Find(string n)
        {
            foreach (var t in _root.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
            return null;
        }

        public void Play(KW.Core.GameSession.CrackKind kind)
        {
            if (_root == null) { Opened?.Invoke(kind); return; }
            _kind = kind;
            _t = 0f;
            _split = false;
            _tapped = 0;
            _root.gameObject.SetActive(true);
            if (_druse != null) _druse.gameObject.SetActive(kind == KW.Core.GameSession.CrackKind.Druse);
            if (_gold != null) _gold.gameObject.SetActive(kind == KW.Core.GameSession.CrackKind.Gold);
            if (_fossil != null) _fossil.gameObject.SetActive(kind == KW.Core.GameSession.CrackKind.Fossil);
            _halfB.localRotation = Quaternion.identity;
            _halfB.localPosition = Vector3.zero;
            Apply();
        }

        int _tapped;

        void Update()
        {
            if (_t < 0f || _root == null) return;
            _t += Time.unscaledDeltaTime;
            if (_tapped == 0 && _t >= TapAt) { _tapped = 1; Tapped?.Invoke(1); }
            if (_tapped == 1 && _t >= TapAt + 0.14f) { _tapped = 2; Tapped?.Invoke(2); }
            if (!_split && _t >= SplitAt) { _split = true; Opened?.Invoke(_kind); }
            if (_t >= Length) { _t = -1f; _root.gameObject.SetActive(false); return; }
            Apply();
        }

        static float EaseOut(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x) * (1f - x); }

        void Apply()
        {
            float t = _t;
            // rise in, tap shakes, split + swing, hold, drop away into the bucket
            float scale = 2.3f * EaseOut(t / 0.2f);
            var pos = new Vector3(0.02f, -0.06f, 0.42f);
            if (t > TapAt && t < SplitAt) pos += UnityEngine.Random.insideUnitSphere * 0.004f;
            float open = EaseOut((t - SplitAt) / 0.32f);
            if (t > Length - 0.3f)
            {
                float k = (t - (Length - 0.3f)) / 0.3f;
                pos += new Vector3(-0.28f, -0.25f, 0.05f) * k * k;
                scale *= 1f - k * 0.7f;
            }
            _root.localPosition = pos - new Vector3(0.075f, 0, 0) * open;   // both halves stay centred while B moves out
            _root.localScale = Vector3.one * scale;
            _root.localRotation = Quaternion.Euler(-8f * open, -6f * open, 0);
            _halfB.localRotation = Quaternion.Euler(0, 180f * open, 0);
            _halfB.localPosition = new Vector3(0.15f * open, 0, 0.02f * Mathf.Sin(open * Mathf.PI));
        }
    }
}
