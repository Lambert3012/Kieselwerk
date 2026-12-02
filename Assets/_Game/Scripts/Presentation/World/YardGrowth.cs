using System.Collections.Generic;
using KW.Core;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// "Hof-Stufen" (plan 18): the yard shows how far the works has come without a number. Filled big bags on pallets
    /// pile up in a stock yard next to the silo – their count grows with the stones sold (logarithmic: the first ones
    /// come quickly, later every bag stands for many) – and three flag poles go up at the roller door with the first
    /// mountain milestone. Models: tools/blender/build_bigbag.py → Resources/Models/BigBag, FlagPole.
    /// </summary>
    public sealed class YardGrowth : MonoBehaviour
    {
        const int MaxBags = 48;
        GameSession _s;
        GameObject _bagPrefab, _flagPrefab;
        readonly List<Vector3> _spots = new List<Vector3>();
        readonly List<Transform> _bags = new List<Transform>();
        readonly List<Transform> _flags = new List<Transform>();
        readonly List<Quaternion> _flagRest = new List<Quaternion>();
        float _check;

        public void Init(GameSession s, Vector3 silo)
        {
            _s = s;
            _bagPrefab = Resources.Load<GameObject>("Models/BigBag");
            _flagPrefab = Resources.Load<GameObject>("Models/FlagPole");
            // stock yard: rows beside the silo towards the front wall, only where nothing stands yet
            var origin = silo + new Vector3(8f, 0, -6f);
            for (int row = 0; row < 6; row++)
                for (int col = 0; col < 8; col++)
                {
                    var p = origin + new Vector3(col * 1.45f, 0, -row * 1.5f);
                    if (p.z < HallView.Z0 + 2.5f || p.x > HallView.X1 - 3f) continue;
                    p.y = s.Field.SampleHeight(p.x, p.z);
                    if (Physics.CheckBox(p + Vector3.up * 0.75f, new Vector3(0.65f, 0.55f, 0.65f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) continue;
                    _spots.Add(p);
                }
            Sync(true);
        }

        /// <summary>How many bags stand for the stones sold so far (3 per doubling, from 500 stones on).</summary>
        public static int BagsFor(double sold) => Mathf.Clamp(Mathf.FloorToInt(Mathf.Log(1f + (float)(sold / 500.0), 2f) * 3f), 0, MaxBags);

        void Update()
        {
            if (_s == null) return;
            _check -= Time.deltaTime;
            if (_check <= 0f) { _check = 2f; Sync(false); }
            // flags flutter
            float t = Time.time;
            for (int i = 0; i < _flags.Count; i++)
                if (_flags[i] != null) _flags[i].localRotation = _flagRest[i] * Quaternion.Euler(Mathf.Sin(t * 2.1f + i) * 4f, 0, Mathf.Sin(t * 1.3f + i * 1.7f) * 16f);
        }

        void Sync(bool instant)
        {
            if (_bagPrefab != null)
            {
                int want = Mathf.Min(BagsFor(_s.State.stats.sold + _s.State.stats.machineSold), _spots.Count);
                while (_bags.Count < want)
                {
                    var p = _spots[_bags.Count];
                    var go = Instantiate(_bagPrefab, transform);
                    go.name = "BigBag";
                    var rng = new System.Random(_bags.Count * 7919);
                    go.transform.SetPositionAndRotation(p, Quaternion.Euler(0, (float)(rng.NextDouble() - 0.5) * 10f, 0));
                    var col = go.AddComponent<BoxCollider>();   // solid like everything physical
                    col.center = new Vector3(0, 0.6f, 0);
                    col.size = new Vector3(1.2f, 1.2f, 1.2f);
                    if (!instant) go.AddComponent<PopIn>();
                    _bags.Add(go.transform);
                }
            }
            if (_flagPrefab != null && _flags.Count == 0 && _s.State.milestone >= 1)
            {
                foreach (float x in new[] { -9f, -6.5f, 6.5f })
                {
                    var p = new Vector3(x, 0, HallView.Z0 + 2.2f);
                    p.y = _s.Field.SampleHeight(p.x, p.z);
                    var go = Instantiate(_flagPrefab, transform);
                    go.name = "FlagPole";
                    go.transform.SetPositionAndRotation(p, Quaternion.Euler(0, 180f, 0));
                    foreach (var tr in go.GetComponentsInChildren<Transform>())
                    {
                        if (tr.name != "Flag") continue;
                        _flags.Add(tr);
                        _flagRest.Add(tr.localRotation);   // the FBX import pose: the flutter adds to it
                        var r = tr.GetComponent<Renderer>();
                        if (r != null) { var mats = r.materials; foreach (var m in mats) if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f); r.materials = mats; }   // cloth: both sides
                    }
                    go.AddComponent<CapsuleCollider>().radius = 0.15f;
                    if (!instant) go.AddComponent<PopIn>();
                }
            }
        }

        /// <summary>A new prop grows in (scale 0 → 1 with a little overshoot) instead of popping up.</summary>
        sealed class PopIn : MonoBehaviour
        {
            float _t;
            void Update()
            {
                _t += Time.deltaTime / 0.6f;
                float k = _t >= 1f ? 1f : 1f + Mathf.Sin(_t * Mathf.PI * 1.5f) * (1f - _t) * 0.25f;
                transform.localScale = Vector3.one * Mathf.Clamp01(_t * 1.8f) * k;
                if (_t >= 1f) { transform.localScale = Vector3.one; Destroy(this); }
            }
        }
    }
}
