using System.Collections.Generic;
using UnityEngine;

namespace KW.Presentation.Feedback
{
    /// <summary>
    /// Squash and stretch for things the player acts on (user 02.12.: "animations for the whole game, satisfying"):
    /// the object dips (wider, lower), springs up (taller, thinner) and wobbles out - like a rubber stamp. Only for
    /// direct actions (selling at the silo, emptying or upgrading a machine, setting one down, sorting junk), never
    /// for things that happen all the time on their own, so the world does not jitter.
    /// Scales around the pivot (all yard models have it at the bottom centre). The rest scale is restored exactly.
    /// </summary>
    public sealed class Squash
    {
        sealed class Item { public Transform T; public Vector3 Rest; public float Age, Amount; }
        readonly List<Item> _items = new List<Item>();

        /// <summary>Starts (or restarts, stronger) the wobble. amount ~0.05 subtle … 0.25 big.</summary>
        public void Pop(Transform t, float amount)
        {
            if (t == null) return;
            foreach (var it in _items)
                if (it.T == t) { it.Age = 0; it.Amount = Mathf.Min(0.35f, Mathf.Max(it.Amount * 0.6f, 0) + amount); return; }
            _items.Add(new Item { T = t, Rest = t.localScale, Amount = Mathf.Min(0.35f, amount) });
        }

        public void Tick(float dt)
        {
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                var it = _items[i];
                if (it.T == null) { _items.RemoveAt(i); continue; }
                it.Age += dt;
                // a damped spring that starts squashed: -cos so the first move is down/wide
                float s = -it.Amount * Mathf.Exp(-it.Age * 7f) * Mathf.Cos(it.Age * 23f);
                if (it.Age > 0.9f)
                {
                    it.T.localScale = it.Rest;
                    _items.RemoveAt(i);
                    continue;
                }
                float y = 1f + s, xz = 1f - s * 0.5f;   // keeps the volume roughly the same
                it.T.localScale = Vector3.Scale(it.Rest, new Vector3(xz, y, xz));
            }
        }
    }
}
