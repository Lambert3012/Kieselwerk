using UnityEngine;

namespace KW.Presentation.World
{
    /// <summary>Reports the contacts of one loose stone to LooseStones: hits (click sound) and ground contact
    /// (rolling resistance). Own file: one MonoBehaviour per file.</summary>
    public sealed class LooseStoneClack : MonoBehaviour
    {
        public LooseStones Owner;
        public int Index;
        float _last;

        void OnCollisionEnter(Collision c)
        {
            if (Owner == null) return;
            Owner.OnTouch(Index);
            if (Time.time - _last < 0.15f) return;
            _last = Time.time;
            Owner.OnClack(transform.position, c.relativeVelocity.magnitude);
        }

        void OnCollisionStay(Collision c)
        {
            if (Owner != null) Owner.OnTouch(Index);
        }
    }
}
