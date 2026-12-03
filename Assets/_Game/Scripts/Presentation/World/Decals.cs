using System.Collections.Generic;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// Stickers and signs from the Figma art direction file (weathered in tools, Resources/Decals): company logo,
    /// swing-area warning, type plate, no-entry sign. Thin cut-out quads stuck onto surfaces, no collision.
    /// </summary>
    public static class Decals
    {
        static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();

        static Material Mat(string key)
        {
            if (!Mats.TryGetValue(key, out var m))
            {
                m = Resources.Load<Material>("Decals/M_Decal_" + key);
                Mats[key] = m;
            }
            return m;
        }

        /// <summary>Sticks decal `key` onto `parent`: centre at localPos, facing along localNormal, width w (height from the texture).</summary>
        public static Transform Stick(Transform parent, string key, Vector3 localPos, Vector3 localNormal, float width)
        {
            var m = Mat(key);
            if (m == null || parent == null) return null;
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(go.GetComponent<Collider>());
            go.name = "Decal_" + key;
            go.layer = parent.gameObject.layer;
            var t = go.transform;
            t.SetParent(parent, false);
            var tex = m.GetTexture("_BaseMap");
            float aspect = tex != null ? tex.height / (float)tex.width : 1f;
            t.localPosition = localPos + localNormal.normalized * 0.006f;   // just off the surface, no z-fighting
            t.localRotation = Quaternion.LookRotation(-localNormal.normalized, Vector3.up);   // a quad shows its face towards -Z
            var ps = parent.lossyScale;
            t.localScale = new Vector3(width / Mathf.Max(0.001f, ps.x), width * aspect / Mathf.Max(0.001f, ps.y), 1f);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }

        /// <summary>
        /// A decal in world space (no parent). For an atlas of `cells` equal columns, `cell` picks one (-1 = whole
        /// texture, tiled `repeat` times across the width; height then follows the given `height`).
        /// </summary>
        public static Transform World(string key, Vector3 pos, Vector3 normal, float width, int cell = -1, int cells = 1, float height = 0f, float repeat = 1f)
        {
            var m = Mat(key);
            if (m == null) return null;
            var holder = new GameObject("Paint_" + key).transform;
            holder.position = pos;
            var t = Stick(holder, key, Vector3.zero, normal, width);
            if (t == null) return null;
            var tex = m.GetTexture("_BaseMap");
            float aspect = tex != null ? tex.height / (float)tex.width : 1f;
            var st = new Vector4(1, 1, 0, 0);
            if (cell >= 0 && cells > 1)
            {
                st = new Vector4(1f / cells, 1, cell / (float)cells, 0);
                aspect *= cells;
            }
            if (height > 0f) { aspect = height / width; st.x = repeat <= 0 ? width / height * (tex != null ? tex.height / (float)tex.width : 1f) : st.x * repeat; }
            var s = t.localScale;
            t.localScale = new Vector3(s.x, width * aspect, 1f);
            if (st != new Vector4(1, 1, 0, 0))
            {
                var mpb = new MaterialPropertyBlock();
                mpb.SetVector("_BaseMap_ST", st);
                t.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);
            }
            return t;
        }

        /// <summary>Signs around the yard: logo on the site container, no-entry signs on the back fence.</summary>
        public static void DressYard()
        {
            var container = GameObject.Find("Yard/SiteContainer");
            if (container != null)
            {
                var b = Bounds(container.transform);
                // on the blank gable end that faces the yard (windows and door are on the long side)
                var p = new Vector3(b.max.x, b.min.y + 1.75f, b.center.z);
                StickWorld("logo", p, Vector3.right, 2.1f);
            }
            foreach (var x in new[] { -10.5f, 13.5f })
                StickWorld("zutritt", new Vector3(x, 1.35f, -20.7f), Vector3.forward, 0.6f);
        }

        static void StickWorld(string key, Vector3 pos, Vector3 normal, float width)
        {
            var holder = new GameObject("Sign_" + key).transform;
            holder.position = pos;
            Stick(holder, key, Vector3.zero, normal, width);
        }

        static Bounds Bounds(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            var b = rs.Length > 0 ? rs[0].bounds : new Bounds(t.position, Vector3.one);
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Type plate on the back of the turret's counterweight and a swing-area warning on the skip.</summary>
        public static void DressMachine(Transform root, string type)
        {
            var turret = MachineRig.Find(root, "Turret");
            var bas = MachineRig.Find(root, "Base");
            if (type == "mini")
            {
                // warning on both sides of the engine hood (turns with the upper structure), type plate on the trailer
                if (turret != null) foreach (var s in new[] { -1f, 1f }) Stick(turret, "schwenk", new Vector3(s * 0.6f, 0.45f, -0.5f), new Vector3(s, 0, 0), 0.22f);
                if (bas != null) Stick(bas, "typ", new Vector3(0.578f, 0.7f, -1.75f), Vector3.right, 0.3f);
                return;
            }
            if (type != "arm") return;
            // positions from tools/blender/build_machines.py (Blender (x, y, z) -> Unity (x, z, -y)), relative to each part's pivot
            if (turret != null) Stick(turret, "typ", new Vector3(0f, 0.8f - 0.62f, -0.48f), Vector3.back, 0.3f);
            if (bas != null) foreach (var s in new[] { -1f, 1f }) Stick(bas, "schwenk", new Vector3(s * 0.41f, 0.38f, -0.9f), new Vector3(s, 0, 0), 0.2f);
        }
    }
}
