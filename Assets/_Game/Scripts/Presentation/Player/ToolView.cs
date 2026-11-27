using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace KW.Presentation.Player
{
    /// <summary>
    /// First-person view model built from the Blender models (tools/blender/build_viewmodel.py):
    /// right arm with the current shovel, left arm carrying the container with a visible pebble fill.
    /// The arm FBX is a left arm after the axis conversion (Unity X = -Blender X), so the right side is mirrored.
    /// Swing, pour and sway are procedural.
    /// </summary>
    public sealed class ToolView : MonoBehaviour
    {
        public GameObject ArmPrefab, FillPrefab;
        public GameObject[] ShovelPrefabs;     // index 0 = shovel level 1
        public GameObject[] BucketPrefabs;     // index 0..2
        public Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        Transform _right, _left, _shovel, _bucket, _fill;
        float _swing, _sellPour;
        int _builtShovel = -1, _builtBin = -1;
        float _fillTarget, _fillShown;
        float _fillBottom, _fillTop, _fillRadius;
        Vector3 _fillCenter;
        readonly Vector3 _restR = new Vector3(0.24f, -0.25f, 0.4f), _restL = new Vector3(-0.4f, -0.17f, 0.56f);
        Quaternion _lastHead;
        Vector2 _sway;

        public void Init(Transform head)
        {
            transform.SetParent(head, false);
            _right = new GameObject("RightHand").transform;
            _right.SetParent(transform, false);
            _left = new GameObject("LeftHand").transform;
            _left.SetParent(transform, false);
            _lastHead = head.rotation;
            var armR = Spawn(ArmPrefab, _right);
            armR.localScale = new Vector3(-1, 1, 1);
            Spawn(ArmPrefab, _left);
        }

        public void Swing() => _swing = 1f;
        public void Pour() => _sellPour = 1f;
        public void SetFill(float frac) => _fillTarget = Mathf.Clamp01(frac);

        public void SetTools(int shovelLevel, int binLevel)
        {
            if (shovelLevel != _builtShovel) { BuildShovel(shovelLevel); _builtShovel = shovelLevel; }
            if (binLevel != _builtBin) { BuildBucket(binLevel); _builtBin = binLevel; }
        }

        Transform Spawn(GameObject prefab, Transform parent)
        {
            var go = Instantiate(prefab, parent, false);
            go.layer = gameObject.layer;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var key = mats[i] != null ? mats[i].name.Replace(" (Instance)", "") : "";
                    if (Materials.TryGetValue(key, out var m)) mats[i] = m;
                }
                r.sharedMaterials = mats;
            }
            return go.transform;
        }

        void BuildShovel(int level)
        {
            if (_shovel != null) Destroy(_shovel.gameObject);
            _shovel = null;
            if (level <= 0 || ShovelPrefabs == null || ShovelPrefabs.Length == 0) return;
            _shovel = Spawn(ShovelPrefabs[Mathf.Clamp(level - 1, 0, ShovelPrefabs.Length - 1)], _right);
            _shovel.localScale = new Vector3(-1, 1, 1);
        }

        void BuildBucket(int level)
        {
            if (_bucket != null) Destroy(_bucket.gameObject);
            int idx = Mathf.Clamp(level, 0, BucketPrefabs.Length - 1);
            _bucket = Spawn(BucketPrefabs[idx], _left);
            // bigger containers than the tub are not carried by hand yet: grow the tub a little per level (#64 follow-up)
            float grow = (idx == 2 ? 0.72f : 1f) * (1f + Mathf.Max(0, level - 2) * 0.04f);
            _bucket.localScale = Vector3.one * grow;
            // fill geometry matches build_viewmodel.py
            if (idx < 2)
            {
                float r = idx == 0 ? 0.11f : 0.14f, h = idx == 0 ? 0.24f : 0.3f;
                _fillCenter = Vector3.zero;
                _fillTop = -0.135f; _fillBottom = -0.12f - h + 0.02f; _fillRadius = r * 0.92f;
            }
            else
            {
                _fillCenter = new Vector3(0.23f, 0, 0);
                _fillTop = -0.045f; _fillBottom = -0.23f; _fillRadius = 0.19f;
            }
            _fillCenter *= grow; _fillTop *= grow; _fillBottom *= grow; _fillRadius *= grow;
            if (_fill != null) Destroy(_fill.gameObject);
            _fill = Spawn(FillPrefab, _left);
        }

        public void Tick(float dt, float bobPhase, bool moving)
        {
            var head = transform.parent;
            var delta = Quaternion.Inverse(_lastHead) * head.rotation;
            _lastHead = head.rotation;
            var e = delta.eulerAngles;
            float dx = Mathf.DeltaAngle(0, e.y), dy = Mathf.DeltaAngle(0, e.x);
            _sway = Vector2.Lerp(_sway, new Vector2(-dx, dy) * 0.004f, dt * 8f);
            _sway = Vector2.ClampMagnitude(_sway, 0.05f);

            float bob = moving ? Mathf.Sin(bobPhase) * 0.012f : 0;
            float bobX = moving ? Mathf.Cos(bobPhase * 0.5f) * 0.01f : 0;
            _swing = Mathf.MoveTowards(_swing, 0, dt * 3.2f);
            _sellPour = Mathf.MoveTowards(_sellPour, 0, dt * 1.4f);
            // dig: quick stab forward-down, slower lift back
            float s = _swing > 0.6f ? (1 - _swing) / 0.4f : _swing / 0.6f;
            s = Mathf.Sin(s * Mathf.PI * 0.5f);
            _right.localPosition = _restR + new Vector3(bobX + _sway.x - 0.06f * s, bob + _sway.y - 0.08f * s, 0.22f * s);
            _right.localRotation = Quaternion.Euler(17 + 22 * s, 7 - 4 * s, 6 - 4 * s);

            float p = Mathf.Sin(_sellPour * Mathf.PI);
            _left.localPosition = _restL + new Vector3(-bobX + _sway.x + 0.14f * p, bob * 1.2f + _sway.y + 0.08f * p, 0.06f * p);
            _left.localRotation = Quaternion.Euler(-14 + 10 * p, 24, -8 - 75 * p);

            _fillShown = Mathf.MoveTowards(_fillShown, _fillTarget, dt * 1.8f);
            if (_fill != null)
            {
                _fill.gameObject.SetActive(_fillShown > 0.01f);
                float y = Mathf.Lerp(_fillBottom, _fillTop, _fillShown);
                float r = _fillRadius * Mathf.Lerp(0.82f, 1f, _fillShown);
                _fill.localPosition = _fillCenter + new Vector3(0, y, 0);
                _fill.localScale = new Vector3(r, r * 0.6f, r);
            }
        }
    }
}
