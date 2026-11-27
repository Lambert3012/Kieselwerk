using UnityEngine;
using UnityEngine.Rendering;

namespace KW.Presentation.Player
{
    /// <summary>
    /// First-person view model: the current shovel in the right hand, the container in the left hand with a visible
    /// pebble fill. Built from simple shapes for now (Blender models follow with #64). Swing and sway are procedural.
    /// </summary>
    public sealed class ToolView : MonoBehaviour
    {
        public Material Steel, Wood, Plastic, Yellow, Gold, Glove, BucketMat, PebbleMat;
        Transform _right, _left, _toolRoot, _fill, _bucketRoot;
        float _swing, _sellPour;
        int _builtShovel = -1, _builtBin = -1;
        float _fillTarget, _fillShown;
        Vector3 _restR = new Vector3(0.3f, -0.34f, 0.5f), _restL = new Vector3(-0.3f, -0.36f, 0.48f);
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
        }

        public void Swing() => _swing = 1f;
        public void Pour() => _sellPour = 1f;
        public void SetFill(float frac) => _fillTarget = Mathf.Clamp01(frac);

        public void SetTools(int shovelLevel, int binLevel)
        {
            if (shovelLevel != _builtShovel) { BuildShovel(shovelLevel); _builtShovel = shovelLevel; }
            if (binLevel != _builtBin) { BuildBucket(binLevel); _builtBin = binLevel; }
        }

        public void Tick(float dt, float bobPhase, bool moving)
        {
            // sway: lag behind head rotation a little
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
            // dig swing: quick stab forward-down, slower return
            float s = _swing > 0.6f ? (1 - _swing) / 0.4f : _swing / 0.6f;
            s = Mathf.Sin(s * Mathf.PI * 0.5f);
            _right.localPosition = _restR + new Vector3(bobX + _sway.x - 0.06f * s, bob + _sway.y - 0.12f * s, 0.18f * s);
            _right.localRotation = Quaternion.Euler(-25 + 55 * s, -12, 8 - 6 * s);

            float p = Mathf.Sin(_sellPour * Mathf.PI);
            _left.localPosition = _restL + new Vector3(-bobX + _sway.x + 0.12f * p, bob * 1.2f + _sway.y + 0.1f * p, 0.08f * p);
            _left.localRotation = Quaternion.Euler(8 - 70 * p, 10, -6 + 20 * p);

            _fillShown = Mathf.MoveTowards(_fillShown, _fillTarget, dt * 1.8f);
            if (_fill != null)
            {
                _fill.gameObject.SetActive(_fillShown > 0.01f);
                _fill.localPosition = new Vector3(0, Mathf.Lerp(0.03f, 0.2f, _fillShown), 0);
                float r = Mathf.Lerp(0.85f, 1f, _fillShown);
                _fill.localScale = new Vector3(r, 1, r);
            }
        }

        // ------------------------------------------------------------------ building
        static readonly Color[] ShovelTint =
        {
            new Color(0.85f, 0.4f, 0.1f), new Color(0.9f, 0.2f, 0.15f), new Color(0.7f, 0.72f, 0.75f), new Color(0.6f, 0.62f, 0.66f),
            new Color(0.55f, 0.57f, 0.6f), new Color(0.95f, 0.7f, 0.05f), new Color(0.95f, 0.7f, 0.05f), new Color(1f, 0.8f, 0.3f),
        };

        void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject);
        }

        GameObject Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Vector3 euler, Material m)
        {
            var g = GameObject.CreatePrimitive(type);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            g.transform.localEulerAngles = euler;
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            g.layer = gameObject.layer;
            return g;
        }

        void BuildShovel(int level)
        {
            Clear(_right);
            // glove
            Part(_right, PrimitiveType.Sphere, new Vector3(0, 0, 0), new Vector3(0.075f, 0.065f, 0.095f), Vector3.zero, Glove);
            Part(_right, PrimitiveType.Capsule, new Vector3(0, -0.02f, -0.13f), new Vector3(0.06f, 0.1f, 0.06f), new Vector3(90, 0, 0), Glove);
            if (level <= 0) return;
            var bladeMat = level == 1 ? Plastic : level >= 7 ? Gold : level >= 5 ? Yellow : Steel;
            var block = new MaterialPropertyBlock();
            float size = Mathf.Lerp(0.12f, 0.34f, (level - 1) / 6f);
            float len = Mathf.Lerp(0.45f, 0.95f, (level - 1) / 6f);
            // handle runs from the glove forward-down to the blade
            Part(_right, PrimitiveType.Cylinder, new Vector3(0, -0.02f, len * 0.5f - 0.05f), new Vector3(0.035f, len * 0.5f, 0.035f), new Vector3(90, 0, 0), level == 1 ? Plastic : Wood);
            var blade = Part(_right, PrimitiveType.Cube, new Vector3(0, -0.05f, len + size * 0.45f), new Vector3(size, 0.02f, size * 1.15f), new Vector3(-12, 0, 0), bladeMat);
            var lipL = Part(_right, PrimitiveType.Cube, new Vector3(-size * 0.5f, -0.02f, len + size * 0.42f), new Vector3(0.015f, 0.06f, size * 1.05f), new Vector3(-12, 0, 0), bladeMat);
            var lipR = Part(_right, PrimitiveType.Cube, new Vector3(size * 0.5f, -0.02f, len + size * 0.42f), new Vector3(0.015f, 0.06f, size * 1.05f), new Vector3(-12, 0, 0), bladeMat);
            if (level >= 6)
            {   // motor shovel: little engine block on the handle
                Part(_right, PrimitiveType.Cube, new Vector3(0, 0.05f, len * 0.6f), new Vector3(0.12f, 0.09f, 0.16f), Vector3.zero, Steel);
            }
            if (level == 1)
            {
                block.SetColor("_BaseColor", ShovelTint[1]);
                foreach (var g in new[] { blade, lipL, lipR }) g.GetComponent<MeshRenderer>().SetPropertyBlock(block);
            }
        }

        void BuildBucket(int level)
        {
            Clear(_left);
            Part(_left, PrimitiveType.Sphere, new Vector3(0, 0.02f, -0.02f), new Vector3(0.075f, 0.065f, 0.095f), Vector3.zero, Glove);
            Part(_left, PrimitiveType.Capsule, new Vector3(0, 0, -0.13f), new Vector3(0.06f, 0.1f, 0.06f), new Vector3(90, 0, 0), Glove);
            _bucketRoot = new GameObject("Bucket").transform;
            _bucketRoot.SetParent(_left, false);
            float r = Mathf.Lerp(0.1f, 0.2f, Mathf.Min(level, 6) / 6f);
            _bucketRoot.localPosition = new Vector3(0.02f, -0.2f, 0.06f);
            // bucket body: tapered look from two cylinders, rim, handle
            Part(_bucketRoot, PrimitiveType.Cylinder, new Vector3(0, 0.11f, 0), new Vector3(r * 2, 0.11f, r * 2), Vector3.zero, BucketMat);
            Part(_bucketRoot, PrimitiveType.Cylinder, new Vector3(0, 0.225f, 0), new Vector3(r * 2.08f, 0.008f, r * 2.08f), Vector3.zero, Steel);
            Part(_bucketRoot, PrimitiveType.Cylinder, new Vector3(0, 0.26f, 0), new Vector3(0.012f, r * 1.0f, 0.012f), new Vector3(0, 0, 90), Steel);
            var fill = Part(_bucketRoot, PrimitiveType.Sphere, new Vector3(0, 0.1f, 0), new Vector3(r * 1.85f, 0.07f, r * 1.85f), Vector3.zero, PebbleMat);
            _fill = fill.transform;
            _fill.localScale = new Vector3(r * 1.85f, 0.08f, r * 1.85f);
            var holder = new GameObject("FillScale").transform;
            holder.SetParent(_bucketRoot, false);
            _fill.SetParent(holder, true);
            _fill = holder;
        }
    }
}
