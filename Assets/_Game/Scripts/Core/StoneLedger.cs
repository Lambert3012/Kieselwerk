using System.Collections.Generic;

namespace KW.Core
{
    /// <summary>Every place a stone of the mountain can be ("Der Weg des Steins", plan 16 step 0.4).</summary>
    public struct StoneCount
    {
        public long Mountain;      // still in the pebble field
        public long Hand;          // in hand / pockets / bucket (GameState.bag)
        public long MachineBins;   // machine skips waiting to be unloaded
        public long LoaderBucket;  // wheel loader bucket
        public long Belts;         // riding on belts (phase 1: BeltNetwork)
        public long Stations;      // inside station feed bunkers (phase 1: stau)
        public long InTransit;     // owned by the presentation for a moment: flying into the bucket, loose physics stones
        public long Sold;          // fell into the silo since the ledger was based

        /// <summary>Stones out of the mountain but not sold yet.</summary>
        public long Held => Hand + MachineBins + LoaderBucket + Belts + Stations + InTransit;
        public long Total => Mountain + Held + Sold;

        public override string ToString() =>
            $"mountain {Mountain} · hand {Hand} · bins {MachineBins} · loader {LoaderBucket} · belts {Belts} · stations {Stations} · transit {InTransit} · sold {Sold} = {Total}";
    }

    /// <summary>
    /// Stone bookkeeping: the sum over all places must stay what it was when the ledger was based (no stone is
    /// created or lost on its way from the mountain to the silo). Places that do not exist yet (belt contents,
    /// station bunkers) report through <see cref="External"/> until the core owns them (plan 16, step 1.3).
    /// The presentation registers stones it holds for a moment (flying pebbles) in <see cref="InTransit"/>.
    /// </summary>
    public sealed class StoneLedger
    {
        readonly GameSession _s;
        long _soldBase, _expected;

        /// <summary>Stones the presentation holds right now (they are already out of the field, not yet in the bag).</summary>
        public long InTransit;

        /// <summary>Extra counters for places owned elsewhere, e.g. ("belts", n). Summed into Belts/Stations by key.</summary>
        public readonly Dictionary<string, long> External = new Dictionary<string, long>();

        public StoneLedger(GameSession session)
        {
            _s = session;
            Rebase();
        }

        long SoldTotal => _s.State.stats.sold + _s.State.stats.machineSold;

        /// <summary>Takes the current state as the reference (new game, loaded save, new run after prestige).</summary>
        public void Rebase()
        {
            _soldBase = SoldTotal;
            var c = Count();
            _expected = c.Total;
        }

        public long Expected => _expected;

        public StoneCount Count()
        {
            var st = _s.State;
            var c = new StoneCount
            {
                Mountain = _s.Field.Total,
                Hand = st.bag,
                LoaderBucket = st.loaderLoad,
                InTransit = InTransit,
                Sold = SoldTotal - _soldBase,
            };
            foreach (var m in st.machines) c.MachineBins += m.stock;
            if (_s.Network != null) { c.Belts += _s.Network.StonesOnBelts; c.Stations += _s.Network.StonesInStations; }
            foreach (var kv in External)
            {
                if (kv.Key.StartsWith("station")) c.Stations += kv.Value;
                else c.Belts += kv.Value;
            }
            return c;
        }

        /// <summary>Stones created (positive) or lost (negative) since the base. 0 = the books balance.</summary>
        public long Drift => Count().Total - _expected;
    }
}
