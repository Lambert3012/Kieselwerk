using System.Collections.Generic;
using KW.Core;
using KW.Core.Economy;
using KW.Presentation.Audio;
using KW.Presentation.Feedback;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// The processing stations in the yard (docs/plan/11_VERARBEITUNG.md): crusher, washing drum and polishing drum
    /// from tools/blender/build_machines.py. Moving parts run with the work load (flywheels spin up, the jaw chews,
    /// drums turn, the screen deck shakes), each station hums at its place, dust / spray show the work, and every
    /// station has its outgoing belt (BeltView) to the next station or the silo.
    /// </summary>
    public sealed class StationViews : MonoBehaviour
    {
        public sealed class View
        {
            public StationRecord Rec;
            public Transform Root, FlyL, FlyR, Jaw, Drum, Deck, In, Out, Spray;
            public Quaternion FlyLRest, FlyRRest, JawRest, DrumRest;
            public Vector3 DeckRest;
            public AudioSource Engine;
            public float Activity, Spin, Fx;
            public long Seen;
            public BeltView.Line Belt;
            public Transform Pile, Lamp;   // feed bunker heap (fill) and red jam lamp (spec 12 part B)
        }

        Material _lampMat;

        /// <summary>The feed bunker shows how full it is; a red lamp blinks while the station jams its belt.</summary>
        void BunkerAndLamp(View v)
        {
            if (v.In == null) return;
            long n = _s.Network.Bunkered(v.Rec), cap = _s.Network.BunkerCapacity(v.Rec);
            float f = Mathf.Clamp01(n / (float)Mathf.Max(1, cap));
            if (v.Pile == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(go.GetComponent<Collider>());
                go.name = "BunkerPile";
                go.transform.SetParent(v.Root, true);
                if (_mats.TryGetValue("Stone", out var stone)) go.GetComponent<Renderer>().sharedMaterial = stone;
                v.Pile = go.transform;
            }
            v.Pile.gameObject.SetActive(f > 0.01f);
            float s = Mathf.Lerp(0.3f, 1.0f, f);
            v.Pile.localScale = new Vector3(s, s * Mathf.Lerp(0.25f, 0.6f, f), s);
            v.Pile.position = v.In.position + Vector3.down * (0.55f - 0.35f * f);
            bool jam = _s.Network.BunkerFull(v.Rec);
            if (v.Lamp == null)
            {
                if (_lampMat == null && _mats.TryGetValue("Light_Emissive", out var em))
                {
                    _lampMat = new Material(em) { name = "M_JamLamp" };
                    _lampMat.SetColor("_BaseColor", new Color(1f, 0.12f, 0.08f));
                    _lampMat.SetColor("_EmissionColor", new Color(1f, 0.08f, 0.04f) * 5f);
                }
                // a beacon on a short mast at the hopper rim (always there, glows only while jammed)
                var side = Vector3.ProjectOnPlane(v.Root.right, Vector3.up).normalized;
                var foot = v.In.position + side * 0.75f + Vector3.down * 0.2f;
                var mast = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(mast.GetComponent<Collider>());
                mast.name = "JamLampMast";
                mast.transform.SetParent(v.Root, true);
                mast.transform.position = foot + Vector3.up * 0.45f;
                mast.transform.localScale = new Vector3(0.05f, 0.45f, 0.05f);
                if (_mats.TryGetValue("Metal_Dark", out var dark)) mast.GetComponent<Renderer>().sharedMaterial = dark;
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(go.GetComponent<Collider>());
                go.name = "JamLamp";
                go.transform.SetParent(v.Root, true);
                go.transform.position = foot + Vector3.up * 1.0f;
                go.transform.localScale = new Vector3(0.2f, 0.24f, 0.2f);
                v.Lamp = go.transform;
            }
            bool lit = jam && Mathf.Repeat(Time.time, 0.8f) < 0.5f;
            var lr = v.Lamp.GetComponent<Renderer>();
            var want = lit && _lampMat != null ? _lampMat : (_mats.TryGetValue("Metal_Dark", out var off) ? off : lr.sharedMaterial);
            if (lr.sharedMaterial != want) lr.sharedMaterial = want;
        }

        readonly List<View> _views = new List<View>();
        readonly Dictionary<string, GameObject> _prefabs = new Dictionary<string, GameObject>();
        readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>();
        readonly Dictionary<string, GameObject> _ghosts = new Dictionary<string, GameObject>();
        GameSession _s;
        Fx _fx;
        SoundKit _snd;
        BeltView _belts;
        Transform _player;
        public Material GhostOk, GhostBad;
        public IReadOnlyList<View> Views => _views;

        public void Init(GameSession s, GameObject[] prefabs, Dictionary<string, Material> mats, Fx fx, SoundKit snd, BeltView belts, Transform player)
        {
            _s = s; _fx = fx; _snd = snd; _belts = belts; _player = player;
            foreach (var p in prefabs ?? new GameObject[0]) if (p != null) _prefabs[p.name.Replace("Station_", "")] = p;
            foreach (var kv in mats) _mats[kv.Key] = kv.Value;
            belts.TargetIntake = t =>
            {
                var v = ViewOf(_s.Stations.TargetStation(t));
                return v != null && v.In != null ? v.In.position : (Vector3?)null;
            };
            foreach (var st in s.State.stations) Spawn(st, false);
            foreach (var v in _views) v.Belt = _belts.BuildStation(v.Rec, v.Out.position);
            // hopper belts were built before the stations stood: point the redirected ones at their station
            foreach (var h in s.State.hoppers) if (h.target > 0) _belts.Rebuild(_belts.LineOf(h));
        }

        public bool HasModel(string type) => _prefabs.ContainsKey(type);

        public View ViewOf(StationRecord st)
        {
            if (st == null) return null;
            foreach (var v in _views) if (v.Rec == st) return v;
            return null;
        }

        public View Nearest(Vector3 p, float maxDist)
        {
            View best = null;
            float bd = maxDist * maxDist;
            foreach (var v in _views)
            {
                var c = v.Root.position;
                float d = (c.x - p.x) * (c.x - p.x) + (c.z - p.z) * (c.z - p.z);
                if (d < bd) { bd = d; best = v; }
            }
            return best;
        }

        GameObject Build(string type, bool ghost)
        {
            var go = Instantiate(_prefabs[type], transform);
            go.name = (ghost ? "Ghost_" : "Station_") + type;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                var arr = r.sharedMaterials;
                for (int i = 0; i < arr.Length; i++)
                {
                    if (ghost) { arr[i] = GhostOk; continue; }
                    var key = arr[i] == null ? "" : arr[i].name.Replace(" (Instance)", "");
                    arr[i] = _mats.TryGetValue(key, out var mm) ? mm : (_mats.TryGetValue("Metal_Grey", out var g) ? g : arr[i]);
                }
                r.sharedMaterials = arr;
                r.shadowCastingMode = ghost ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            }
            return go;
        }

        /// <summary>Places the model of a bought station (and its belt unless the caller builds belts later).</summary>
        public View Spawn(StationRecord st, bool withBelt = true)
        {
            if (!HasModel(st.type)) return null;
            var go = Build(st.type, false);
            float y = _s.Field.SampleHeight(st.x, st.z);
            go.transform.SetPositionAndRotation(new Vector3(st.x, y, st.z), Quaternion.Euler(0, st.yaw, 0));
            var v = new View { Rec = st, Root = go.transform, Seen = st.processed };
            v.FlyL = MachineRig.Find(go.transform, "FlywheelL");
            v.FlyR = MachineRig.Find(go.transform, "FlywheelR");
            v.Jaw = MachineRig.Find(go.transform, "Jaw");
            v.Drum = MachineRig.Find(go.transform, "Drum");
            v.Deck = MachineRig.Find(go.transform, "Deck");
            v.In = MachineRig.Find(go.transform, "In");
            v.Out = MachineRig.Find(go.transform, "Out");
            v.Spray = MachineRig.Find(go.transform, "Spray");
            if (v.FlyL != null) v.FlyLRest = v.FlyL.localRotation;
            if (v.FlyR != null) v.FlyRRest = v.FlyR.localRotation;
            if (v.Jaw != null) v.JawRest = v.Jaw.localRotation;
            if (v.Drum != null) v.DrumRest = v.Drum.localRotation;
            if (v.Deck != null) v.DeckRest = v.Deck.localPosition;
            var b = MachineRig.Find(go.transform, "Base");
            if (b != null && b.GetComponent<MeshFilter>() is MeshFilter mf && mf.sharedMesh != null)
            {
                var bc = b.gameObject.AddComponent<BoxCollider>();   // all physical things collide
                bc.center = mf.sharedMesh.bounds.center;
                bc.size = mf.sharedMesh.bounds.size;
            }
            v.Engine = MakeEngine(go, st.type);
            _views.Add(v);
            if (withBelt) v.Belt = _belts.BuildStation(st, v.Out.position);
            return v;
        }

        AudioSource MakeEngine(GameObject go, string type)
        {
            if (_snd == null || BatchMute.Active) return null;
            var src = go.AddComponent<AudioSource>();
            src.clip = type == "crusher" ? _snd.DieselLoop : type == "washer" ? _snd.VacuumLoop : _snd.ServoLoop;
            src.loop = true;
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = 3f;
            src.maxDistance = 60f;
            src.dopplerLevel = 0f;
            src.volume = 0f;
            src.pitch = type == "crusher" ? 0.7f : type == "washer" ? 0.55f : 0.65f;
            src.time = Random.value * src.clip.length * 0.9f;
            src.Play();
            return src;
        }

        /// <summary>Turns the belt of a hopper or station to `target` (0 = silo) and rebuilds it.</summary>
        public bool Relink(HopperRecord h, int target)
        {
            if (!_s.Stations.Link(h, target)) return false;
            _belts.Rebuild(_belts.LineOf(h));
            return true;
        }

        public bool Relink(View v, int target)
        {
            if (!_s.Stations.Link(v.Rec, target)) return false;
            v.Belt = _belts.Rebuild(v.Belt, v.Out.position);
            return true;
        }

        /// <summary>The next sensible belt target after `current` for a source at `from` (silo, then stations by distance).</summary>
        public int NextTarget(StationRecord self, Vector3 from, int current, float maxDist = 45f)
        {
            var options = new List<(float d, int t)> { (-1f, 0) };
            for (int i = 0; i < _s.State.stations.Count; i++)
            {
                var st = _s.State.stations[i];
                if (st == self) continue;
                float d = new Vector2(st.x - from.x, st.z - from.z).magnitude;
                if (d > maxDist || !_s.Stations.CanLink(self, i + 1)) continue;
                options.Add((d, i + 1));
            }
            options.Sort((a, b) => a.d.CompareTo(b.d));
            int at = options.FindIndex(o => o.t == current);
            return options[(at + 1) % options.Count].t;
        }

        public string TargetName(int target)
        {
            var st = _s.Stations.TargetStation(target);
            if (st == null) return Texts.L("Silo", "silo");
            var d = _s.Config.Station(st.type);
            return d == null ? "?" : (Texts.English ? d.nameEn : d.nameDe);
        }

        // ------------------------------------------------------------------ placement ghost
        public void ShowGhost(string type, Vector3 p, float yaw, bool valid)
        {
            if (!HasModel(type)) return;
            foreach (var kv in _ghosts) kv.Value.SetActive(kv.Key == type);
            if (!_ghosts.TryGetValue(type, out var g)) { g = Build(type, true); _ghosts[type] = g; }
            g.SetActive(true);
            g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>())
            {
                var arr = r.sharedMaterials;
                for (int i = 0; i < arr.Length; i++) arr[i] = valid ? GhostOk : GhostBad;
                r.sharedMaterials = arr;
            }
        }

        public void HideGhost()
        {
            foreach (var g in _ghosts.Values) g.SetActive(false);
        }

        // ------------------------------------------------------------------ animation, sound, effects
        void Update()
        {
            if (_s == null) return;
            float dt = Time.deltaTime;
            foreach (var v in _views)
            {
                BunkerAndLamp(v);
                long done = v.Rec.processed;
                long delta = done - v.Seen;
                v.Seen = done;
                double cap = _s.Stations.Throughput(v.Rec);
                float target = cap > 0 ? Mathf.Clamp01((float)(delta / Mathf.Max(dt, 1e-3f) / cap)) : 0f;
                // the plant runs as long as stones come in; it winds down slowly (heavy flywheels)
                v.Activity = Mathf.MoveTowards(v.Activity, Mathf.Max(target, _s.Network.Bunkered(v.Rec) > 0 ? 0.35f : 0f), dt * (target > v.Activity ? 1.5f : 0.25f));
                float a = v.Activity;
                v.Spin += dt * (40f + 520f * a);
                if (v.FlyL != null) v.FlyL.localRotation = v.FlyLRest * Quaternion.AngleAxis(v.Spin, Vector3.right);
                if (v.FlyR != null) v.FlyR.localRotation = v.FlyRRest * Quaternion.AngleAxis(-v.Spin, Vector3.right);
                if (v.Jaw != null) v.Jaw.localRotation = v.JawRest * Quaternion.AngleAxis(Mathf.Sin(v.Spin * Mathf.Deg2Rad * 2f) * 4f * a, Vector3.right);
                if (v.Drum != null)
                {
                    var axis = v.Rec.type == "washer" ? Vector3.forward : Vector3.right;
                    v.Drum.localRotation = v.DrumRest * Quaternion.AngleAxis(v.Spin * 0.25f, axis);
                }
                if (v.Deck != null) v.Deck.localPosition = v.DeckRest + new Vector3(0, Mathf.Sin(Time.time * 47f) * 0.012f, Mathf.Sin(Time.time * 31f) * 0.01f) * a;
                if (v.Engine != null)
                {
                    float near = _player == null ? 1f : Mathf.Clamp01(1.3f - Vector3.Distance(_player.position, v.Root.position) / 60f);
                    v.Engine.volume = Mathf.MoveTowards(v.Engine.volume, (0.08f + 0.4f * a) * _snd.Effects * (near > 0 ? 1f : 0f), dt * 0.6f);
                    float basePitch = v.Rec.type == "crusher" ? 0.7f : v.Rec.type == "washer" ? 0.55f : 0.65f;
                    v.Engine.pitch = Mathf.Lerp(v.Engine.pitch, (basePitch + 0.35f * a) * _snd.WorldPitch, dt * 3f);
                }
                // effects while it works, only near the player
                v.Fx -= dt;
                if (a > 0.25f && v.Fx <= 0 && _player != null && Vector3.Distance(_player.position, v.Root.position) < 40f)
                {
                    v.Fx = 0.35f - 0.2f * a;
                    switch (v.Rec.type)
                    {
                        case "crusher":
                            _fx.Dust(v.In.position + Vector3.down * 0.4f, 0.8f, new Color(0.86f, 0.8f, 0.7f, 0.5f), 1);
                            if (Random.value < 0.4f) _snd.PlayAt(_snd.Crunch[Random.Range(0, _snd.Crunch.Length)], v.In.position, 0.35f * a, 0.6f, 35f);
                            break;
                        case "washer":
                            if (v.Spray != null)
                                _fx.Dust(v.Spray.position + v.Root.forward * Random.Range(-1.3f, 1.3f), 0.6f, new Color(0.85f, 0.92f, 1f, 0.35f), 1);   // spray mist
                            break;
                        default:
                            if (Random.value < 0.5f) _snd.PlayAt(_snd.Pebble[Random.Range(0, _snd.Pebble.Length)], v.Root.position + Vector3.up * 2.4f, 0.25f * a, 1f, 30f);
                            break;
                    }
                }
            }
        }
    }
}
