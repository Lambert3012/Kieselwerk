using System;
using KW.Core;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// "Krähe klaut Glänzendes" (plan 18): now and then a crow glides in, lands on the frame of a belt near the player,
    /// looks around, pecks – and snatches a stone off the belt and flies away with it. A thrown stone that hits it, or
    /// walking up close, scares it off; if it already had a stone, it drops it back onto the belt. Model: Blender
    /// tools/blender/build_crow.py → Resources/Models/Crow (Body, Head, WingL, WingR). The caw is synthesised.
    /// </summary>
    public sealed class Crow : MonoBehaviour
    {
        enum Phase { Away, FlyIn, Perched, FlyOff }

        GameSession _s;
        BeltView _belts;
        Transform _player, _head, _wingL, _wingR, _stone;
        Quaternion _headRest, _wingLRest, _wingRRest;
        AudioSource _voice;
        AudioClip _caw;
        Phase _phase = Phase.Away;
        float _t, _next = 75f, _perchT, _peckT;
        Vector3 _from, _to, _perch, _off;
        BeltView.Line _line;
        float _along;
        double _stolen;          // value of the stone in its beak (0 = none)
        bool _stolenMachine;
        bool _scared;

        /// <summary>It flew off with a stone (value) – or a stone was saved (value, true).</summary>
        public event Action<double, bool> Outcome;
        public bool Present => _phase != Phase.Away;
        public Vector3 Position => transform.position;

        public void Init(GameSession s, BeltView belts, Transform player, Material stoneMat, Mesh stoneMesh)
        {
            _s = s; _belts = belts; _player = player;
            var prefab = Resources.Load<GameObject>("Models/Crow");
            if (prefab == null) { enabled = false; return; }
            var go = Instantiate(prefab, transform, false);
            go.name = "CrowModel";
            go.transform.localScale = Vector3.one;
            _head = Find(go.transform, "Head"); _wingL = Find(go.transform, "WingL"); _wingR = Find(go.transform, "WingR");
            if (_head != null) _headRest = _head.localRotation;
            if (_wingL != null) _wingLRest = _wingL.localRotation;
            if (_wingR != null) _wingRRest = _wingR.localRotation;
            // the stone in its beak
            if (stoneMesh != null)
            {
                var st = new GameObject("Stolen");
                st.AddComponent<MeshFilter>().sharedMesh = stoneMesh;
                st.AddComponent<MeshRenderer>().sharedMaterial = stoneMat;
                st.transform.SetParent(_head != null ? _head : go.transform, false);
                st.transform.localPosition = new Vector3(0, 0.02f, 0.16f);
                st.transform.localScale = Vector3.one * 0.22f;
                st.SetActive(false);
                _stone = st.transform;
            }
            _voice = gameObject.AddComponent<AudioSource>();
            _voice.spatialBlend = 1f; _voice.minDistance = 3f; _voice.maxDistance = 45f; _voice.rolloffMode = AudioRolloffMode.Linear;
            _voice.playOnAwake = false;
            _caw = Caw();
            gameObject.SetActive(true);
            SetVisible(false);
        }

        static Transform Find(Transform root, string n)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
            return null;
        }

        void SetVisible(bool on) { foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = on; }

        /// <summary>Did a thrown stone at p hit the crow?</summary>
        public bool HitTest(Vector3 p) => HitTest(p, p);

        /// <summary>Did a stone moving from a to b (one physics step) pass within reach of the crow?</summary>
        public bool HitTest(Vector3 a, Vector3 b)
        {
            if (_phase == Phase.Away) return false;
            var c = transform.position + Vector3.up * 0.16f;
            var ab = b - a;
            float t = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector3.Dot(c - a, ab) / ab.sqrMagnitude) : 0f;
            return (a + ab * t - c).sqrMagnitude < 0.45f * 0.45f;
        }

        /// <summary>Hit by a stone or startled: off it goes; a stolen stone falls back onto the belt.</summary>
        public void Scare()
        {
            if (_phase == Phase.Away || _phase == Phase.FlyOff && _scared) return;
            _scared = true;
            if (_stolen > 0 && _line != null)
            {
                var net = _s.Network;
                var bl = _line.Rec != null ? net.Line(_line.Rec) : net.Line(_line.Station);
                if (bl != null) net.InsertAt(bl, _along * (bl.Length / Mathf.Max(0.1f, _line.Len)), 1, _stolen, _stolenMachine);
                Outcome?.Invoke(_stolen, true);
                _stolen = 0;
                if (_stone != null) _stone.gameObject.SetActive(false);
            }
            CawNow(1.15f);
            StartFlyOff(true);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            switch (_phase)
            {
                case Phase.Away:
                    _next -= dt;
                    if (_next <= 0f) { _next = UnityEngine.Random.Range(110f, 220f); TryCome(); }
                    break;
                case Phase.FlyIn:
                {
                    _t += dt / 3.2f;
                    float k = Mathf.SmoothStep(0, 1, _t);
                    var p = Vector3.Lerp(_from, _to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 2.5f;
                    Face(p - transform.position);
                    transform.position = p;
                    Flap(_t < 0.85f ? 9f : 4f, _t < 0.85f ? 1f : 0.6f);
                    if (_t >= 1f) { _phase = Phase.Perched; _perchT = 0; _peckT = 0.8f; FoldWings(); CawNow(1f); }
                    break;
                }
                case Phase.Perched:
                {
                    _perchT += dt;
                    transform.position = _perch;
                    // pecks now and then, turns its head
                    _peckT -= dt;
                    float peck = _peckT < 0.25f && _peckT > 0f ? Mathf.Sin(_peckT / 0.25f * Mathf.PI) : 0f;
                    if (_peckT <= 0f) _peckT = UnityEngine.Random.Range(0.9f, 1.8f);
                    if (_head != null) _head.localRotation = _headRest * Quaternion.Euler(peck * 45f, Mathf.Sin(_perchT * 1.7f) * 35f * (1 - peck), 0);
                    // the player walks up: it is off (with or without its prize)
                    if (_player != null && (_player.position - _perch).sqrMagnitude < 3.2f * 3.2f) { Scare(); break; }
                    if (_perchT > 6f && _stolen <= 0) StealStone();
                    if (_perchT > 9.5f) StartFlyOff(false);   // a few seconds with its prize: time to throw
                    break;
                }
                case Phase.FlyOff:
                {
                    _t += dt / (_scared ? 1.8f : 3.5f);
                    float k = _t * _t;
                    var p = Vector3.Lerp(_perch, _off, k) + Vector3.up * Mathf.Sin(Mathf.Min(1f, _t * 1.5f) * Mathf.PI * 0.5f) * 1.5f;
                    Face(p - transform.position);
                    transform.position = p;
                    Flap(10f, 1f);
                    if (_t >= 1f)
                    {
                        if (_stolen > 0) Outcome?.Invoke(_stolen, false);
                        _stolen = 0;
                        if (_stone != null) _stone.gameObject.SetActive(false);
                        _phase = Phase.Away;
                        SetVisible(false);
                    }
                    break;
                }
            }
        }

        /// <summary>Picks a belt point near the player (5–25 m away) with stones on it and glides in from far away.</summary>
        void TryCome()
        {
            if (_belts == null || _player == null || _belts.Lines.Count == 0) return;
            BeltView.Line best = null; float bestAlong = 0, bestD = float.MaxValue;
            foreach (var l in _belts.Lines)
            {
                if (l.Stones.Count == 0) continue;
                for (float a = 1f; a < l.Len - 1f; a += 2f)
                {
                    var p = _belts.PointOn(l, a);
                    float d = Vector3.Distance(p, _player.position);
                    if (d < 5f || d > 12f || p.y - _player.position.y > 3.5f) continue;   // within a stone's throw
                    if (d < bestD) { bestD = d; best = l; bestAlong = a; }
                }
            }
            if (best == null) return;
            _line = best; _along = bestAlong;
            var seg = best.SegAt(bestAlong);
            _perch = _belts.PointOn(best, bestAlong) + seg.R * 0.39f - seg.N * 0.06f + Vector3.up * 0.06f;   // on the right channel
            var away = new Vector3(UnityEngine.Random.Range(-1f, 1f), 0, UnityEngine.Random.Range(-1f, 1f)).normalized;
            _from = _perch + away * 28f + Vector3.up * 11f;
            _to = _perch;
            _off = _perch - away * 30f + Vector3.up * 14f;
            transform.position = _from;
            _t = 0; _stolen = 0; _scared = false;
            _phase = Phase.FlyIn;
            SetVisible(true);
            if (_stone != null) _stone.gameObject.SetActive(false);
        }

        void StealStone()
        {
            var net = _s.Network;
            var bl = _line.Rec != null ? net.Line(_line.Rec) : net.Line(_line.Station);
            if (bl == null) return;
            float pos = _along * (bl.Length / Mathf.Max(0.1f, _line.Len));
            if (!net.TakeAt(bl, pos, 1.6f, out var st)) return;
            _stolen = st.Value;
            _stolenMachine = st.Machine;
            if (_stone != null) _stone.gameObject.SetActive(true);
            CawNow(0.9f);
            _peckT = 0.3f;
        }

        void StartFlyOff(bool scared)
        {
            _phase = Phase.FlyOff;
            _scared = scared;
            _t = 0f;
            if (scared && _player != null)
            {
                var away = transform.position - _player.position; away.y = 0;
                _off = transform.position + away.normalized * 30f + Vector3.up * 14f;
            }
        }

        void Face(Vector3 dir)
        {
            dir.y *= 0.3f;
            if (dir.sqrMagnitude < 1e-5f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized, Vector3.up), 0.2f);
        }

        void Flap(float hz, float amp)
        {
            float a = Mathf.Sin(Time.time * hz * Mathf.PI * 2f) * 55f * amp + 20f * amp;
            if (_wingL != null) _wingL.localRotation = _wingLRest * Quaternion.Euler(0, 0, -a - 60f * amp);
            if (_wingR != null) _wingR.localRotation = _wingRRest * Quaternion.Euler(0, 0, a + 60f * amp);
        }

        void FoldWings()
        {
            if (_wingL != null) _wingL.localRotation = _wingLRest;
            if (_wingR != null) _wingR.localRotation = _wingRRest;
        }

        void CawNow(float pitch)
        {
            if (_voice == null || _caw == null) return;
            _voice.pitch = pitch * UnityEngine.Random.Range(0.94f, 1.06f);
            _voice.PlayOneShot(_caw, 0.6f);
        }

        /// <summary>A harsh "kraah": a buzzy saw tone with a falling pitch, noise for the rasp, two formant peaks.</summary>
        static AudioClip Caw()
        {
            const int rate = 44100;
            int n = (int)(rate * 0.42f);
            var d = new float[n];
            var rng = new System.Random(3);
            double ph = 0, lp1 = 0, lp2 = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Clamp01(t / 0.02f) * Mathf.Clamp01((0.42f - t) / 0.18f);
                double f = 520 - 140 * t / 0.42 + 25 * Math.Sin(t * 40);
                ph += f / rate;
                double saw = 2 * (ph - Math.Floor(ph)) - 1;
                double noise = rng.NextDouble() * 2 - 1;
                double src = saw * 0.7 + noise * 0.35 * (0.6 + 0.4 * Math.Sin(t * 210));
                lp1 += (src - lp1) * 0.35;           // body
                lp2 += (src - lp2) * 0.12;           // throat
                d[i] = (float)((lp1 * 0.7 + (src - lp2) * 0.5) * env * 0.55);
            }
            var clip = AudioClip.Create("Caw", n, 1, rate, false);
            clip.SetData(d, 0);
            return clip;
        }
    }
}
