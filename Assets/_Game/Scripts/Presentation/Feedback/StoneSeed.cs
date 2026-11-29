using UnityEngine;

namespace KW.Presentation.Feedback
{
    /// <summary>
    /// KW/Stone tints every stone from a hash of where it is. Stones that move (loose, flying, in the bucket) get a
    /// fixed random seed instead, so they keep their look while they roll and do not flicker.
    /// </summary>
    public static class StoneSeed
    {
        static readonly int Id = Shader.PropertyToID("_SeedOverride");
        static MaterialPropertyBlock _mpb;

        public static void Apply(Renderer r)
        {
            if (r == null) return;
            _mpb ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(_mpb);
            _mpb.SetVector(Id, new Vector4(Random.value, Random.value, Random.value, 1f));
            r.SetPropertyBlock(_mpb);
        }
    }
}
