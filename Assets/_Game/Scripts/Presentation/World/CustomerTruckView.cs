using System.Collections.Generic;
using KW.Core;
using KW.Core.Economy;
using KW.Presentation.Audio;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// The customer of the current delivery order comes in person (Moon Sweepers-like life in the works):
    /// a tipper truck (Blender: CustomerTruck.fbx) drives in through the roller door, parks in the yard, its load
    /// grows with the delivery progress, it honks when the order is done and backs out beeping.
    /// Purely visual: it follows <see cref="GameState.order"/>, the economy does not depend on it.
    /// </summary>
    public sealed class CustomerTruckView : MonoBehaviour
    {
        static readonly Vector3 Outside = new Vector3(0, 0, -62f), Park = new Vector3(0, 0, -24.5f);
        static readonly Color[] CabColors =
        {
            new Color(0.14f, 0.36f, 0.66f), new Color(0.72f, 0.12f, 0.1f), new Color(0.13f, 0.45f, 0.24f), new Color(0.92f, 0.92f, 0.9f),
            new Color(0.95f, 0.55f, 0.08f), new Color(0.35f, 0.2f, 0.45f), new Color(0.2f, 0.22f, 0.25f), new Color(0.0f, 0.5f, 0.55f),
        };

        enum Phase { Away, Arriving, Parked, Leaving }

        GameSession _s;
        SoundKit _snd;
        Transform _player;
        GameObject _prefab;
        Dictionary<string, Material> _mats;
        Transform _truck, _tipper, _load;
        readonly List<Transform> _wheels = new List<Transform>();
        Phase _phase = Phase.Away;
        float _t, _beep, _loadShown, _tip;
        OrderRecord _serving;
        bool _honked;

        public void Init(GameSession s, SoundKit snd, Transform player, GameObject prefab, Dictionary<string, Material> mats)
        {
            _s = s;
            _snd = snd;
            _player = player;
            _prefab = prefab;
            _mats = mats;
        }

        void Spawn(int customer)
        {
            if (_truck != null) Destroy(_truck.gameObject);
            _wheels.Clear();
            var go = Instantiate(_prefab, transform);
            go.name = "CustomerTruck";
            _truck = go.transform;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var shared = r.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                {
                    if (shared[i] == null) continue;
                    var key = shared[i].name.Split('.')[0].Replace(" (Instance)", "");
                    if (_mats.TryGetValue(key, out var m)) shared[i] = m;
                    if (key == "Barrel_Blue" && m != null)
                    {
                        // the cab in the customer's colour
                        var cab = new Material(m);
                        cab.SetColor("_BaseColor", CabColors[Mathf.Abs(customer) % CabColors.Length]);
                        shared[i] = cab;
                    }
                }
                r.sharedMaterials = shared;
            }
            foreach (var t in go.GetComponentsInChildren<Transform>())
            {
                if (t.name.StartsWith("Wheel_")) _wheels.Add(t);
                else if (t.name == "Tipper") _tipper = t;
                else if (t.name == "Load") _load = t;
            }
            // which way is forward in the imported model: towards the "Front" marker
            var front = go.transform.Find("Front");
            _forwardYaw = front != null ? Mathf.Atan2(front.localPosition.x, front.localPosition.z) * Mathf.Rad2Deg : 0f;
            _loadShown = 0;
            SetLoad(0);
            // solid like everything else in the works
            var b = new Bounds(go.transform.position, Vector3.zero);
            bool any = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            var col = go.AddComponent<BoxCollider>();
            col.center = go.transform.InverseTransformPoint(b.center);
            col.size = go.transform.InverseTransformVector(b.size);
            col.size = new Vector3(Mathf.Abs(col.size.x), Mathf.Abs(col.size.y), Mathf.Abs(col.size.z));
        }

        float _forwardYaw;

        void SetLoad(float f)
        {
            if (_load == null) return;
            _load.gameObject.SetActive(f > 0.02f);
            _load.localScale = new Vector3(1, Mathf.Lerp(0.15f, 1f, f), 1);   // y = up after import
        }

        void Place(Vector3 p, float yawDeg)
        {
            p.y = _s.Field.SampleHeight(p.x, p.z);
            _truck.position = p;
            _truck.rotation = Quaternion.Euler(0, yawDeg - _forwardYaw, 0);
        }

        void Update()
        {
            if (_s == null || _prefab == null) return;
            float dt = Time.deltaTime;
            var o = _s.State.order;
            bool wanted = o != null && o.active;
            switch (_phase)
            {
                case Phase.Away:
                    if (wanted)
                    {
                        _serving = o;
                        Spawn(o.customer);
                        _phase = Phase.Arriving;
                        _t = 0;
                        _honked = false;
                    }
                    break;
                case Phase.Arriving:
                {
                    _t += dt / 9f;
                    float e = 1f - (1f - Mathf.Clamp01(_t)) * (1f - Mathf.Clamp01(_t));   // brake into the spot
                    Place(Vector3.Lerp(Outside, Park, e), 0);
                    Spin(dt * (1f - e) * 9f);
                    if (_t >= 1f) { _phase = Phase.Parked; _snd?.Play(_snd.Thud, Near() * 0.3f, 0.6f); }
                    break;
                }
                case Phase.Parked:
                {
                    float progress = 0;
                    if (o == _serving && o != null && o.amount > 0)
                        progress = Mathf.Clamp01((float)(Orders.Delivered(_s.State) - o.baseline) / o.amount);
                    _loadShown = Mathf.MoveTowards(_loadShown, progress, dt * 0.5f);
                    SetLoad(_loadShown);
                    bool over = o != _serving || o == null || !o.active;
                    if (over)
                    {
                        if (!_honked && _loadShown > 0.9f) { _snd?.Play(_snd.Buy, Near() * 0.5f, 0.55f); _honked = true; }
                        _phase = Phase.Leaving;
                        _t = 0;
                    }
                    break;
                }
                case Phase.Leaving:
                {
                    _t += dt / 8f;
                    float e = Mathf.Clamp01(_t) * Mathf.Clamp01(_t);
                    Place(Vector3.Lerp(Park, Outside, e), 0);
                    Spin(-dt * e * 9f);
                    _beep -= dt;
                    if (_beep <= 0) { _beep = 0.6f; _snd?.Play(_snd.Click, Near() * 0.35f, 2.4f); }   // reverse beeper
                    if (_t >= 1f)
                    {
                        Destroy(_truck.gameObject);
                        _truck = null;
                        _phase = Phase.Away;
                    }
                    break;
                }
            }
        }

        void Spin(float metres)
        {
            float deg = metres / (2 * Mathf.PI * 0.53f) * 360f;
            foreach (var w in _wheels) w.Rotate(Vector3.right, deg, Space.Self);
        }

        float Near() => _player == null || _truck == null ? 0.5f : Mathf.Clamp01(1.3f - Vector3.Distance(_player.position, _truck.position) / 40f);
    }
}
