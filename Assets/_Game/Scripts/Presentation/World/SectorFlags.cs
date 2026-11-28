using System.Collections.Generic;
using KW.Core;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// A survey flag on every cleared mountain field (model: tools/blender/build_yard.py build_field_flag).
    /// Flags stand on the field's lowest remaining point near its centre and wave gently; a new one pops up.
    /// </summary>
    public sealed class SectorFlags : MonoBehaviour
    {
        public GameObject Prefab;
        public Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        GameSession _s;
        readonly List<(Transform root, Transform cloth, float phase, float born)> _flags = new List<(Transform, Transform, float, float)>();

        public void Init(GameSession session)
        {
            _s = session;
            foreach (var s in session.State.sectorsDone) Plant(s, false);
        }

        public Vector3 Plant(int sector, bool fresh)
        {
            float x = _s.Sectors.CenterX(sector), z = _s.Sectors.CenterZ(sector);
            var p = new Vector3(x, _s.Field.SampleHeight(x, z), z);
            if (Prefab == null) return p;
            var go = Instantiate(Prefab, transform);
            go.name = "Flag_" + _s.Sectors.Name(sector);
            go.transform.position = p;
            go.transform.rotation = Quaternion.Euler(0, Hash(sector) * 360f, 0);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                var arr = r.sharedMaterials;
                for (int i = 0; i < arr.Length; i++)
                    if (arr[i] != null && Materials.TryGetValue(arr[i].name.Replace(" (Instance)", ""), out var m)) arr[i] = m;
                r.sharedMaterials = arr;
            }
            var cloth = go.transform.Find("Cloth");
            _flags.Add((go.transform, cloth, Hash(sector) * 10f, fresh ? Time.time : -10f));
            return p;
        }

        static float Hash(int i) => Mathf.Repeat(Mathf.Sin(i * 12.9898f) * 43758.547f, 1f);

        void Update()
        {
            float t = Time.time;
            foreach (var (root, cloth, phase, born) in _flags)
            {
                if (root == null) continue;
                // pop-up: grows out of the gravel with a little overshoot
                float age = t - born;
                float k = age < 0.6f ? Mathf.Clamp01(age / 0.6f) : 1f;
                float s = k < 1f ? Mathf.Sin(k * Mathf.PI * 0.5f) * (1f + 0.25f * Mathf.Sin(k * Mathf.PI)) : 1f;
                root.localScale = new Vector3(1f, s, 1f);
                if (cloth != null)
                    cloth.localRotation = Quaternion.Euler(0, Mathf.Sin(t * 2.1f + phase) * 9f + Mathf.Sin(t * 3.7f + phase * 2f) * 4f, 0);
            }
        }
    }
}
