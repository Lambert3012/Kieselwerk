using System.Collections;
using System.Collections.Generic;
using KW.Core;
using KW.Presentation.Audio;
using KW.Presentation.Feedback;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// The works grows visibly (#25): every level of the skill "Silo-Ausbau" puts another silo next to the main one,
    /// two rows east of the yard, joined by a pipe bridge. A new silo rises out of the ground with dust and a rumble.
    /// </summary>
    public sealed class SiloRing : MonoBehaviour
    {
        static readonly Vector2[] Spots =
        {
            new Vector2(28, -12), new Vector2(34, -12), new Vector2(40, -12), new Vector2(46, -12), new Vector2(52, -12),
            new Vector2(28, -21), new Vector2(34, -21), new Vector2(40, -21), new Vector2(46, -21), new Vector2(52, -21),
        };

        GameSession _s;
        Transform _silo;
        Fx _fx;
        SoundKit _snd;
        Transform _player;
        Dictionary<string, Material> _mats;
        readonly List<Transform> _built = new List<Transform>();
        Transform _pipe;

        public void Init(GameSession s, Transform mainSilo, Fx fx, SoundKit snd, Transform player, Dictionary<string, Material> mats)
        {
            _s = s;
            _silo = mainSilo;
            _fx = fx;
            _snd = snd;
            _player = player;
            _mats = mats;
            Sync(false);
        }

        /// <summary>Builds the silos the current skill level asks for (animated when bought just now).</summary>
        public void Sync(bool animate)
        {
            if (_silo == null || _s == null) return;
            int want = Mathf.Min(Spots.Length, _s.State.Level("silo"));
            while (_built.Count < want)
            {
                var spot = Spots[_built.Count];
                var go = Instantiate(_silo.gameObject, transform);
                go.name = "Silo_" + (_built.Count + 2);
                foreach (var t in go.GetComponentsInChildren<Transform>())
                    if (t.name.StartsWith("Ladder_") || t.name == "SiloChute") Destroy(t.gameObject);   // only the main silo is climbable / sells
                var p = new Vector3(spot.x, _s.Field.SampleHeight(spot.x, spot.y), spot.y);
                go.transform.SetPositionAndRotation(p, _silo.rotation);
                go.transform.localScale = Vector3.one * 0.85f;
                _built.Add(go.transform);
                if (animate) StartCoroutine(Rise(go.transform, p));
            }
            UpdatePipe();
        }

        IEnumerator Rise(Transform t, Vector3 p)
        {
            float d = 2.2f, a = 0;
            float near = _player == null ? 1f : Mathf.Clamp01(1.3f - Vector3.Distance(_player.position, p) / 60f);
            _snd?.Play(_snd.SiloRumble, 0.7f * near, 0.6f);
            while (a < d)
            {
                a += Time.deltaTime;
                float k = Mathf.SmoothStep(0, 1, a / d);
                t.position = p + Vector3.down * (11f * (1 - k));
                if (Random.value < 0.4f) _fx?.Dust(p + new Vector3(Random.Range(-2f, 2f), 0.3f, Random.Range(-2f, 2f)), 2.2f, new Color(0.86f, 0.8f, 0.68f, 0.6f), 2);
                yield return null;
            }
            t.position = p;
            _snd?.Play(_snd.Thud, 0.6f * near, 0.7f);
        }

        /// <summary>A pipe bridge at 9.5 m from the main silo along the silo rows.</summary>
        void UpdatePipe()
        {
            if (_built.Count == 0) return;
            if (_pipe != null) Destroy(_pipe.gameObject);
            _pipe = new GameObject("SiloPipes").transform;
            _pipe.SetParent(transform, false);
            _mats.TryGetValue("Metal_Grey", out var grey);
            _mats.TryGetValue("Paint_Yellow", out var yellow);
            var from = _silo.position + Vector3.up * 9.5f;
            foreach (var t in _built)
            {
                var to = t.position + Vector3.up * 9.5f;
                Pipe(from, to, 0.35f, grey);
                // trestle under the middle of each span
                var mid = (from + to) * 0.5f;
                var ground = new Vector3(mid.x, _s.Field.SampleHeight(mid.x, mid.z), mid.z);
                Pipe(ground, mid, 0.2f, yellow);
                from = to;
            }
        }

        void Pipe(Vector3 a, Vector3 b, float thick, Material m)
        {
            var d = b - a;
            if (d.sqrMagnitude < 0.01f) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(_pipe, false);
            go.transform.position = (a + b) * 0.5f;
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
            go.transform.localScale = new Vector3(thick, d.magnitude * 0.5f, thick);
            if (m != null) go.GetComponent<Renderer>().sharedMaterial = m;
        }
    }
}
