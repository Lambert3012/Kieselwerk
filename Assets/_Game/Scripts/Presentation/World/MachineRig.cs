using System;
using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>
    /// Common base of all machine animations. A rig asks for dig points (NextTarget), raises Grabbed at the gravel
    /// and Dropped at its bin; MachineViews turns these into effects, sounds and money popups.
    /// Parts are found by name (tools/blender/build_machines.py); rest values are read relative to the root,
    /// so FBX axis conversions never matter.
    /// </summary>
    public abstract class MachineRig
    {
        protected readonly Transform Root;
        protected readonly Vector3 Bin;     // root space
        protected Vector3 Tip;              // root space, current working point

        /// <summary>Asks for the next dig point (world space); null = nothing in reach.</summary>
        public Func<Vector3?> NextTarget;
        public event Action<Vector3> Grabbed;   // world point
        public event Action<Vector3> Dropped;   // world point (bin)
        public float Speed = 1f;
        /// <summary>Terrain height at a world (x, z) - for rigs that drive around.</summary>
        public Func<float, float, float> Ground;
        /// <summary>Drilling noise/dust at a world point (blast site).</summary>
        public event Action<Vector3> Drilling;
        /// <summary>Grab = explosion (big dust, thud, camera shake).</summary>
        public virtual bool Explosive => false;

        /// <summary>Suction pipe: pebbles fly from the gravel straight into the bin.</summary>
        public virtual bool Vacuum => false;
        /// <summary>Heavy digging (bucket): bigger dust and crunch.</summary>
        public virtual bool Curl => false;
        /// <summary>Effect size for grab/drop (1 = small arm).</summary>
        public virtual float FxScale => 1f;
        /// <summary>Show flying pebbles from the tip to the bin on Dropped.</summary>
        public virtual bool DropFlyers => !Vacuum;

        public Vector3 TipWorld => Root.TransformPoint(Tip);
        public Vector3 BinWorld => Root.TransformPoint(Bin);

        protected MachineRig(Transform root)
        {
            Root = root;
            var bin = Find(root, "BinPoint");
            Bin = bin != null ? P(bin) : new Vector3(0, 1, -1);
        }

        public abstract void Tick(float dt);

        protected void RaiseGrabbed(Vector3 world) => Grabbed?.Invoke(world);
        protected void RaiseDropped(Vector3 world) => Dropped?.Invoke(world);
        protected void RaiseDrilling(Vector3 world) => Drilling?.Invoke(world);
        /// <summary>The core dug `got` pebbles at a world point for this machine.</summary>
        public virtual void OnCoreDig(Vector3 world, int got) { }

        protected Vector3 P(Transform t) => Root.InverseTransformPoint(t.position);
        protected Quaternion R(Transform t) => Quaternion.Inverse(Root.rotation) * t.rotation;
        protected void Set(Transform t, Vector3 p, Quaternion q)
        {
            if (t == null) return;
            t.position = Root.TransformPoint(p);
            t.rotation = Root.rotation * q;
        }

        protected static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        protected static float Smooth(float x) => x * x * (3 - 2 * x);

        public static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
            {
                var r = Find(c, name);
                if (r != null) return r;
            }
            return null;
        }

        /// <summary>Picks the rig that matches the parts of a machine model.</summary>
        public static MachineRig Create(Transform root, Mesh[] pebbleMeshes, Material pebbleMat, Material laserMat, Material ropeMat)
        {
            if (Find(root, "Loader") != null) return new LoaderRig(root);
            if (Find(root, "Dragline") != null) return new DragRig(root, ropeMat);
            if (Find(root, "WheelDig") != null) return new WheelRig(root);
            if (Find(root, "Blast") != null) return new BlastRig(root);
            if (Find(root, "Laser") != null) return new LaserRig(root, laserMat);
            if (Find(root, "Boom") != null && Find(root, "Stick") != null) return new ArmRig(root, pebbleMeshes, pebbleMat);
            return null;
        }
    }
}
