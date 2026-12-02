using System;
using KW.Core.Config;
using KW.Core.World;

namespace KW.Core.Economy
{
    /// <summary>
    /// The drivable wheel loader in the yard. Bought once with money (after the first machine), then the player
    /// lowers the bucket, pushes it into the gravel (the faster, the more it takes) and tips the full bucket into
    /// the silo or a hopper. The bucket is its own store, not the hand bucket.
    /// </summary>
    public sealed class WheelLoader
    {
        readonly EconomyConfig _cfg;
        readonly EconomyRules _eco;
        readonly PebbleField _field;
        readonly SlideSimulation _slide;
        float _carry;   // fractional stones between frames

        public WheelLoader(EconomyConfig cfg, EconomyRules eco, PebbleField field, SlideSimulation slide)
        {
            _cfg = cfg;
            _eco = eco;
            _field = field;
            _slide = slide;
        }

        GameState S => _eco.S;

        /// <summary>Owned: bought, or an old save that had the wheel loader tech (it used to unlock driving).</summary>
        public bool Owned => S.loaderOwned || S.Level("tech_loader") > 0;
        public double Cost => _cfg.loaderCost;
        /// <summary>Offered once the player runs a machine, or has earned a third of its price.</summary>
        public bool IsUnlocked => Owned || S.machines.Count > 0 || S.stats.earned >= Cost / 3;
        public int Capacity => Math.Max(_cfg.loaderBucket, _eco.Capacity * _cfg.loaderBucketPerBin);
        public int Load => S.loaderLoad;
        public bool Full => S.loaderLoad >= Capacity;
        public float Fill => Capacity <= 0 ? 0 : Math.Min(1f, S.loaderLoad / (float)Capacity);
        public double LoadValue => S.loaderLoad * _eco.PricePerPebble;

        public BuyResult CanBuy()
        {
            if (Owned) return BuyResult.Unknown;
            if (!IsUnlocked) return BuyResult.Locked;
            return S.money + 1e-9 < Cost ? BuyResult.TooExpensive : BuyResult.Ok;
        }

        public BuyResult Buy()
        {
            var r = CanBuy();
            if (r != BuyResult.Ok) return r;
            S.money = Math.Max(0, S.money - Cost);
            S.loaderOwned = true;
            return r;
        }

        /// <summary>
        /// The lowered bucket is pushed into the gravel at (x, z) with `push` 0..1 (speed share) for dt seconds.
        /// Returns the stones taken this frame.
        /// </summary>
        public int Dig(float x, float z, float radius, float push, float dt)
        {
            if (!Owned || Full || push <= 0 || dt <= 0) return 0;
            _carry += _cfg.loaderDigRate * Math.Min(1f, push) * dt;
            int want = Math.Min((int)_carry, Capacity - S.loaderLoad);
            if (want <= 0) return 0;
            _carry -= want;
            int got = Digging.Dig(_field, _slide, x, z, radius, want);
            if (got <= 0) { _carry = 0; return 0; }
            S.loaderLoad += got;
            S.stats.dugByHand += got;
            return got;
        }

        /// <summary>Tips the bucket into a hopper: the stones ride the belt and are paid in the silo (plan 16 step 1.1).
        /// Returns how many went in (the rest stays in the bucket when the hopper is full).</summary>
        public int TipInto(HopperRecord h, BeltNetwork net)
        {
            if (S.loaderLoad <= 0 || h == null || net == null) return 0;
            int n = (int)Math.Min(S.loaderLoad, net.Room(h));   // a hopper only takes what fits (block F)
            if (n <= 0) return 0;
            S.loaderLoad -= n;
            if (S.loaderLoad == 0) _carry = 0;
            net.Feed(h, n, _eco.PricePerPebble, false);
            return n;
        }

        /// <summary>Plan 18: too fast through a curve or over a bump – n stones fall out of the bucket at (x, z) and lie
        /// on the ground again (nothing is lost, they just have to be picked up again). Returns how many fell.</summary>
        public int Spill(float x, float z, int n)
        {
            n = Math.Min(n, S.loaderLoad);
            if (n <= 0) return 0;
            int q = _field.CellAt(x, z);
            if (q < 0) return 0;
            S.loaderLoad -= n;
            if (S.loaderLoad == 0) _carry = 0;
            _field.Add(q, n);
            _slide.Wake(q);
            S.stats.dugByHand -= n;   // they are back in the ground: counted again when dug
            return n;
        }

        /// <summary>Tips the bucket into the silo: sells everything at the silo price. Returns the money.</summary>
        public double Dump(out int stones)
        {
            stones = S.loaderLoad;
            if (stones <= 0) return 0;
            S.loaderLoad = 0;
            _carry = 0;
            return _eco.SellStones(stones);
        }
    }
}
