using System.Collections.Generic;
using KW.Core;
using KW.Core.Economy;
using KW.Presentation.Audio;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// The overhead crane on the hall's runways (core: <see cref="Crane"/>): a twin box-girder bridge over the whole
    /// width, end carriages, a trolley, the hoist rope and a clamshell grab. One core cycle = drive to the full
    /// machine, lower, close, lift, drive to the silo, lower, open, lift. Only visible once bought.
    /// </summary>
    public sealed class CraneView : MonoBehaviour
    {
        const float Span = HallView.X1 - 0.8f, ParkZ = -26f, TopY = HallView.RunwayY - 1.6f;
        const float BridgeSpeed = 9f, TrolleySpeed = 9f, HoistSpeed = 5f;

        GameSession _s;
        SoundKit _snd;
        Transform _player, _silo;
        Dictionary<string, Material> _mats;
        Transform _bridge, _trolley, _grab, _jawL, _jawR, _load;
        LineRenderer _rope;
        float _x, _z = ParkZ, _y = TopY, _close;
        int _built;
        float _whir;

        public void Init(GameSession s, SoundKit snd, Transform player, Transform silo, Dictionary<string, Material> mats)
        {
            _s = s;
            _snd = snd;
            _player = player;
            _silo = silo;
            _mats = mats;
        }

        Material M(string k) => _mats != null && _mats.TryGetValue(k, out var m) ? m : null;

        Transform Part(Transform parent, string mat, Vector3 pos, Vector3 size, PrimitiveType type = PrimitiveType.Cube)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            var m = M(mat);
            if (m != null) go.GetComponent<Renderer>().sharedMaterial = m;
            return go.transform;
        }

        void Build()
        {
            _bridge = new GameObject("CraneBridge").transform;
            _bridge.SetParent(transform, false);
            float y = HallView.RunwayY + 0.4f;
            foreach (float dz in new[] { -1.1f, 1.1f })
            {
                Part(_bridge, "Paint_Yellow", new Vector3(0, y + 0.7f, dz), new Vector3(Span * 2, 1.3f, 0.55f));              // box girder
                Part(_bridge, "Metal_Dark", new Vector3(0, y + 1.42f, dz), new Vector3(Span * 2, 0.12f, 0.2f));                // rail for the trolley
                for (float x = -Span + 4; x < Span; x += 8) Part(_bridge, "Paint_Yellow", new Vector3(x, y + 0.7f, dz * 1.27f), new Vector3(0.08f, 1.2f, 0.06f));   // stiffeners
            }
            foreach (float sx in new[] { -1f, 1f })
            {
                Part(_bridge, "Paint_Yellow", new Vector3(sx * Span, y + 0.5f, 0), new Vector3(1.1f, 1.0f, 4.6f));               // end carriage
                Part(_bridge, "Metal_Dark", new Vector3(sx * Span, y - 0.05f, -1.8f), new Vector3(0.7f, 0.7f, 0.7f), PrimitiveType.Cylinder);
                Part(_bridge, "Metal_Dark", new Vector3(sx * Span, y - 0.05f, 1.8f), new Vector3(0.7f, 0.7f, 0.7f), PrimitiveType.Cylinder);
                Part(_bridge, "Sign_Black", new Vector3(sx * (Span - 0.6f), y + 0.7f, 0), new Vector3(0.05f, 0.9f, 2.0f));          // warning panel
            }
            Part(_bridge, "Paint_Orange", new Vector3(-Span + 6f, y + 1.9f, 0), new Vector3(3.5f, 1.4f, 1.8f));                  // drive cabinet
            _trolley = new GameObject("Trolley").transform;
            _trolley.SetParent(_bridge, false);
            Part(_trolley, "Metal_Dark", new Vector3(0, y + 1.9f, 0), new Vector3(3.2f, 0.9f, 3.0f));
            Part(_trolley, "Paint_Orange", new Vector3(0, y + 2.45f, 0), new Vector3(2.6f, 0.25f, 2.4f));
            Part(_trolley, "Metal_Grey", new Vector3(0.6f, y + 2.0f, 0), new Vector3(1.2f, 1.6f, 1.2f), PrimitiveType.Cylinder);   // rope drum
            _grab = new GameObject("Grab").transform;
            _grab.SetParent(transform, false);
            Part(_grab, "Paint_Yellow", new Vector3(0, 0.6f, 0), new Vector3(1.6f, 0.5f, 1.2f));
            Part(_grab, "Metal_Grey", new Vector3(0, 1.05f, 0), new Vector3(0.5f, 0.4f, 0.5f), PrimitiveType.Cylinder);
            _jawL = new GameObject("JawL").transform; _jawL.SetParent(_grab, false); _jawL.localPosition = new Vector3(-0.2f, 0.4f, 0);
            _jawR = new GameObject("JawR").transform; _jawR.SetParent(_grab, false); _jawR.localPosition = new Vector3(0.2f, 0.4f, 0);
            Part(_jawL, "Metal_Grey", new Vector3(-0.45f, -0.55f, 0), new Vector3(0.9f, 0.12f, 1.4f));
            Part(_jawL, "Metal_Grey", new Vector3(-0.85f, -0.2f, 0), new Vector3(0.12f, 0.8f, 1.4f));
            Part(_jawR, "Metal_Grey", new Vector3(0.45f, -0.55f, 0), new Vector3(0.9f, 0.12f, 1.4f));
            Part(_jawR, "Metal_Grey", new Vector3(0.85f, -0.2f, 0), new Vector3(0.12f, 0.8f, 1.4f));
            _load = Part(_grab, "Stone", new Vector3(0, -0.15f, 0), new Vector3(1.5f, 0.7f, 1.2f), PrimitiveType.Sphere);
            var ropeGo = new GameObject("Rope");
            ropeGo.transform.SetParent(transform, false);
            _rope = ropeGo.AddComponent<LineRenderer>();
            _rope.useWorldSpace = true;
            _rope.positionCount = 2;
            _rope.widthMultiplier = 0.06f;
            _rope.sharedMaterial = M("Metal_Dark");
        }

        void Update()
        {
            if (_s == null) return;
            var crane = _s.Crane;
            if (crane.Level <= 0) return;
            if (_built == 0) { Build(); _built = 1; }
            float dt = Time.deltaTime, ph = crane.Phase;
            var t = crane.Target;
            Vector3 goal;
            bool carry = false;
            float close = 0;
            var siloTop = _silo != null ? _silo.position + Vector3.up * 14.5f : new Vector3(14, 14.5f, -15);
            if (t == null) goal = new Vector3(0, TopY, ParkZ);
            else
            {
                var at = new Vector3(t.x, _s.Field.SampleHeight(t.x, t.z) + 3.2f, t.z);
                if (ph < 0.30f) goal = new Vector3(at.x, TopY, at.z);
                else if (ph < 0.42f) goal = at;
                else if (ph < 0.50f) { goal = at; close = (ph - 0.42f) / 0.08f; }
                else if (ph < 0.60f) { goal = new Vector3(at.x, TopY, at.z); close = 1; carry = true; }
                else if (ph < 0.86f) { goal = new Vector3(siloTop.x, TopY, siloTop.z); close = 1; carry = true; }
                else if (ph < 0.94f) { goal = siloTop; close = 1; carry = true; }
                else { goal = new Vector3(siloTop.x, TopY, siloTop.z); close = 0; }
            }
            float ox = _x, oz = _z;
            _x = Mathf.MoveTowards(_x, Mathf.Clamp(goal.x, -Span + 3, Span - 3), TrolleySpeed * dt);
            _z = Mathf.MoveTowards(_z, goal.z, BridgeSpeed * dt);
            _y = Mathf.MoveTowards(_y, Mathf.Min(goal.y, TopY), HoistSpeed * dt);
            _close = Mathf.MoveTowards(_close, close, dt * 3f);
            _bridge.position = new Vector3(0, 0, _z);
            _trolley.localPosition = new Vector3(_x, 0, 0);
            _grab.position = new Vector3(_x, _y, _z);
            _jawL.localRotation = Quaternion.Euler(0, 0, -35f * (1 - _close));
            _jawR.localRotation = Quaternion.Euler(0, 0, 35f * (1 - _close));
            _load.gameObject.SetActive(carry);
            _rope.SetPosition(0, new Vector3(_x, HallView.RunwayY + 2.1f, _z));
            _rope.SetPosition(1, _grab.position + Vector3.up * 1.2f);
            // motors whine while it moves (soft, from where the crane is)
            float moved = Mathf.Abs(_x - ox) + Mathf.Abs(_z - oz);
            _whir -= dt;
            if (moved > 0.01f && _whir <= 0 && _snd != null && _player != null)
            {
                _whir = 0.14f;
                float near = Mathf.Clamp01(1.2f - Vector3.Distance(_player.position, _grab.position) / 45f);
                if (near > 0) _snd.Play(_snd.Click, 0.06f * near, 0.32f);
            }
        }
    }
}
