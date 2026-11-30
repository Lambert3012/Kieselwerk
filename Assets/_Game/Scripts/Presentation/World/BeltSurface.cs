using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>Marks a belt's collider: whoever stands on it is carried with <see cref="Velocity"/> (spec 12 part B).</summary>
    public sealed class BeltSurface : MonoBehaviour
    {
        public Vector3 Velocity;
    }
}
