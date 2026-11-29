using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>Reports the hits of one loose stone to LooseStones (for the click sound). Own file: one MonoBehaviour per file.</summary>
    public sealed class LooseStoneClack : MonoBehaviour
    {
        public LooseStones Owner;
        float _last;

        void OnCollisionEnter(Collision c)
        {
            if (Owner == null || Time.time - _last < 0.15f) return;
            _last = Time.time;
            Owner.OnClack(transform.position, c.relativeVelocity.magnitude);
        }
    }
}
