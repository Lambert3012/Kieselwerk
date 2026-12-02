using System;
using System.Collections.Generic;
using KW.Core.Config;

namespace KW.Core.Economy
{
    /// <summary>One stone riding on a belt: distance from the belt start, its money value at the silo (already
    /// multiplied by the stations it went through) and whether a machine dug it. Count &gt; 1 = one visible stone
    /// stands for several (spec 12 part B, "×10" when more arrives than the belt can carry).</summary>
    public struct BeltStone
    {
        public float Pos;
        public double Value;   // of the whole bundle
        public bool Machine;
        public int Count;
        public uint Id;        // stable per stone: the presentation picks colour and shape from it
    }

    /// <summary>The belt that leaves one source (a hopper or a station) towards its target (silo or station).</summary>
    public sealed class BeltLine
    {
        public HopperRecord Hopper;     // source is a hopper …
        public StationRecord Station;   // … or a station's outlet
        public float Length = 10f;
        public readonly List<BeltStone> Stones = new List<BeltStone>();   // [0] = front, nearest to the target
        public long Waiting;            // in the hopper / station outlet, not on the belt yet
        public double WaitingValue;     // money value of all waiting stones
        public long WaitingMachine;     // how many of them a machine dug
        public bool Jammed;             // never set since 03.12. (belts do not jam any more); kept for old callers
        public long Bypassed;           // stones that passed a full station unprocessed (station display)
        public double Inflow;           // stones per second fed recently (smoothed), sets the bundle size
        public long FedThisTick;
        public double OfferedThisTick;  // what machines at a full hopper would have tipped (their demand, sets the bundle size)
        public double Flow;             // belt scale (plan 16 step 2.5): stones per second leaving its head, smoothed
        long _outThisTick;
        internal void Out(long n) => _outThisTick += n;
        internal void Weigh(float dt) { Flow += (_outThisTick / dt - Flow) * Math.Min(1.0, dt / 5.0); _outThisTick = 0; }
        public int Target => Hopper != null ? Hopper.target : Station.target;
        public int Stage => System.Math.Max(0, System.Math.Min(BeltNetwork.StageCount - 1, Hopper != null ? Hopper.stage : Station.stage));
    }

    /// <summary>
    /// Plan 16 step 1.1 / spec 12 part A+B: belts only carry and process; money comes when a stone falls into the
    /// silo. Stones keep a minimum gap and the belt speed, so a belt carries about speed / gap stones per second.
    /// A station takes stones into its feed bunker (stationBufferSeconds of work); when the bunker is full the rest
    /// passes unprocessed onto its outgoing belt. Belts never jam (user 03.12.: "unlimited, smoother"): a belt stone
    /// stands for as many stones as the inflow needs. Pure C#, no Unity.
    /// </summary>
    public sealed class BeltNetwork
    {
        sealed class Bunker { public long N, Machine; public double Value, Work; }

        readonly EconomyConfig _cfg;
        readonly EconomyRules _eco;
        readonly Stations _stations;
        readonly Dictionary<object, BeltLine> _lines = new Dictionary<object, BeltLine>();
        readonly Dictionary<StationRecord, Bunker> _bunkers = new Dictionary<StationRecord, Bunker>();
        readonly List<object> _gone = new List<object>();
        uint _nextId = 1;

        public float Speed = 1.4f;      // m/s of stage I (bot-balanced 01.12.; tests may change it; the stages scale from here)
        public float Gap = 0.22f;       // m between stone centres at stage I (a dense chain of ~20 cm stones)

        // ------------------------------------------------------------------ belt stages I–IV (spec 12 part B)
        public const int StageCount = 4;
        static readonly float[] StageSpeed = { 1f, 1.6f / 1.1f, 2.2f / 1.1f, 3.0f / 1.1f };   // × Speed
        static readonly float[] StageGap = { 1f, 0.25f / 0.3f, 0.25f / 0.3f, 0.25f / 0.3f };  // × Gap
        static readonly int[] StageLanes = { 1, 1, 2, 3 };
        static readonly double[] StageCostPerMetre = { 0, 0.5, 2, 8 };                        // € per metre for the step up (03.12.: belts never jam, a stage is only speed -> cheap)
        public static readonly int[] StageSkill = { 0, 1, 2, 3 };                              // "Bandmotoren" level needed (level 4: +15 % speed on every belt)

        public static string StageName(int stage) => new[] { "I", "II", "III", "IV" }[Math.Max(0, Math.Min(3, stage))];
        public float SpeedOf(BeltLine l) => Speed * StageSpeed[l.Stage] * (S.Level("bspd") >= 4 ? 1.15f : 1f);
        /// <summary>Gap between stones along the belt (lanes side by side share it).</summary>
        public float GapOf(BeltLine l) => Gap * StageGap[l.Stage] / StageLanes[l.Stage];
        public static int LanesOf(BeltLine l) => StageLanes[l.Stage];
        /// <summary>Stones per second the line carries without bundling.</summary>
        public double Capacity(BeltLine l) => SpeedOf(l) / GapOf(l);
        double MaxCapacity => Speed * StageSpeed[StageCount - 1] / (Gap * StageGap[StageCount - 1] / StageLanes[StageCount - 1]);

        public double UpgradeCost(BeltLine l) =>
            l.Stage >= StageCount - 1 ? double.PositiveInfinity : Math.Max(5, l.Length * StageCostPerMetre[l.Stage + 1]);

        public BuyResult CanUpgrade(BeltLine l)
        {
            if (l == null || l.Stage >= StageCount - 1) return BuyResult.Unknown;
            if (S.Level("bspd") < StageSkill[l.Stage + 1]) return BuyResult.Locked;
            return S.money + 1e-9 < UpgradeCost(l) ? BuyResult.TooExpensive : BuyResult.Ok;
        }

        public bool Upgrade(BeltLine l)
        {
            if (CanUpgrade(l) != BuyResult.Ok) return false;
            S.money = Math.Max(0, S.money - UpgradeCost(l));
            if (l.Hopper != null) l.Hopper.stage++; else l.Station.stage++;
            return true;
        }
        public int StationOutlet = 2;   // stones a station may hold ready for its outgoing belt before it stops
        static readonly int[] Bundles = { 1, 2, 5, 10, 20, 50, 100, 200, 500, 1000 };

        /// <summary>How many stones one belt stone carries: 1 while the belt keeps up, more when the hopper backs up
        /// beyond two belt lengths (spec 12 part B; band stages I–IV come in phase 2 and raise the threshold).</summary>
        public static int BundleFor(long waiting, float length, float gap)
        {
            double slots = Math.Max(1.0, length / gap);
            foreach (var k in Bundles)
                if (waiting / (double)k <= slots * 2) return k;
            return Bundles[Bundles.Length - 1];
        }

        /// <summary>Bundle size so that a belt carries at least `inflow` stones/s (until band stages exist, the belt
        /// itself is never the bottleneck – stations are).</summary>
        public static int BundleForFlow(double inflow, float speed, float gap)
        {
            double perSlot = inflow * gap / Math.Max(0.01f, speed);   // stones that must share one slot
            foreach (var k in Bundles)
                if (k >= perSlot * 1.15) return k;
            return Bundles[Bundles.Length - 1];
        }
        public float SiloX, SiloZ;      // where target 0 is (the presentation sets it from the yard)

        /// <summary>Belt length of a source; set by the presentation (real belt path). Default: straight line.</summary>
        public Func<BeltLine, float> LengthOf;

        /// <summary>Stones that fell into the silo this tick: hand stones, machine stones, their money.</summary>
        public event Action<long, long, double> ArrivedAtSilo;

        public BeltNetwork(EconomyConfig cfg, EconomyRules eco, Stations stations)
        {
            _cfg = cfg;
            _eco = eco;
            _stations = stations;
        }

        GameState S => _eco.S;

        public IEnumerable<BeltLine> Lines => _lines.Values;

        /// <summary>The line leaving a hopper, if it exists yet (no creation).</summary>
        public BeltLine Find(object source) => source != null && _lines.TryGetValue(source, out var l) ? l : null;

        /// <summary>The line leaving a hopper (created on demand).</summary>
        public BeltLine Line(HopperRecord h) => GetLine(h, h, null);

        /// <summary>The line leaving a station's outlet (created on demand).</summary>
        public BeltLine Line(StationRecord st) => GetLine(st, null, st);

        BeltLine GetLine(object key, HopperRecord h, StationRecord st)
        {
            if (!_lines.TryGetValue(key, out var l))
            {
                l = new BeltLine { Hopper = h, Station = st };
                l.Length = Measure(l);
                _lines[key] = l;
            }
            return l;
        }

        float Measure(BeltLine l)
        {
            if (LengthOf != null) { float m = LengthOf(l); if (m > 0.5f) return m; }   // 0 = unknown: straight line
            float x = l.Hopper != null ? l.Hopper.x : l.Station.x, z = l.Hopper != null ? l.Hopper.z : l.Station.z;
            var t = _stations.TargetStation(l.Target);
            float tx = t != null ? t.x : SiloX, tz = t != null ? t.z : SiloZ;
            // along the corner points (plan 17), else straight
            var path = l.Hopper != null ? l.Hopper.path : l.Station.path;
            double len = 0;
            float px = x, pz = z;
            if (path != null)
                for (int i = 0; i + 2 < path.Length; i += 3)
                {
                    len += Math.Sqrt((path[i] - px) * (path[i] - px) + (path[i + 2] - pz) * (path[i + 2] - pz));
                    px = path[i]; pz = path[i + 2];
                }
            len += Math.Sqrt((tx - px) * (tx - px) + (tz - pz) * (tz - pz));
            return Math.Max(1f, (float)len);
        }

        /// <summary>Re-measures every line (a belt was turned to another target or a hopper moved).</summary>
        public void Remeasure()
        {
            foreach (var l in _lines.Values) l.Length = Measure(l);
        }

        /// <summary>Smallest hopper: this many stones at least (stage I carries less than this in a minute).</summary>
        public long HopperCapacity = 400;
        /// <summary>A hopper holds about this many seconds of its belt's throughput (bigger belt = bigger hopper).</summary>
        public float HopperSeconds = 60f;

        /// <summary>How many stones a hopper holds: machines stop feeding it when full, a tipped bucket only fills it up
        /// (block F: tipped buckets used to pile up thousands of stones and starve the player's own machines).</summary>
        public long CapacityOf(HopperRecord h) =>
            Math.Max(HopperCapacity, (long)(HopperSeconds * (h != null && _lines.TryGetValue(h, out var l) ? Capacity(l) : Speed / Gap)));

        /// <summary>Free room in a hopper right now.</summary>
        public long Room(HopperRecord h) => Math.Max(0, CapacityOf(h) - Backlog(h));

        /// <summary>Does the hopper take machine stones right now? (Not while its backlog is full.)</summary>
        public bool CanAccept(HopperRecord h) => !_lines.TryGetValue(h, out var l) || l.Waiting < CapacityOf(h);

        /// <summary>A machine at a full hopper would like to tip n stones (it fills its own skip instead).</summary>
        public void Offer(HopperRecord h, double n)
        {
            if (h != null && n > 0) Line(h).OfferedThisTick += n;
        }

        /// <summary>Stones waiting in a hopper (for its display).</summary>
        public long Backlog(HopperRecord h) => _lines.TryGetValue(h, out var l) ? l.Waiting : 0;

        /// <summary>n stones go into a hopper (tipped bucket, machine chute). valuePerStone = money at the silo.</summary>
        public void Feed(HopperRecord h, long n, double valuePerStone, bool machine)
        {
            if (n <= 0 || h == null) return;
            var l = Line(h);
            l.Waiting += n;
            l.WaitingValue += n * valuePerStone;
            if (machine) l.WaitingMachine += n;
            l.FedThisTick += n;
            h.carried += n;
        }

        /// <summary>A belt is taken down: everything on it and in its hopper runs off into its target at once – sold
        /// into the silo or put into the station's bunker – so no stone is lost.</summary>
        public void Flush(BeltLine l)
        {
            if (l == null) return;
            var target = _stations.TargetStation(l.Target);
            long hand = 0, mach = 0; double money = 0;
            void Put(long n, double v, long m)
            {
                if (n <= 0) return;
                if (target == null) { mach += m; hand += n - m; money += v; return; }
                var b = BunkerOf(target);
                b.N += n; b.Value += v; b.Machine += m;
            }
            foreach (var st in l.Stones) Put(st.Count, st.Value, st.Machine ? st.Count : 0);
            Put(l.Waiting, l.WaitingValue, l.WaitingMachine);
            l.Stones.Clear();
            l.Waiting = 0; l.WaitingValue = 0; l.WaitingMachine = 0;
            if (hand + mach > 0) ArrivedAtSilo?.Invoke(hand, mach, money);
        }

        // ------------------------------------------------------------------ by hand on the belt (spec 12 B)
        /// <summary>The player tips n stones onto the belt at `pos` (metres from its start): they fill free gaps
        /// around that spot, what does not fit joins the stone at the spot as a bundle. Nothing is paid here.</summary>
        public void InsertAt(BeltLine l, float pos, long n, double valuePerStone, bool machine)
        {
            if (l == null || n <= 0) return;
            pos = Math.Max(0f, Math.Min(pos, l.Length - 0.01f));
            l.FedThisTick += n;
            // stones trickle out around the spot: behind, ahead, further behind … (spread over at most 4 m)
            float gap = GapOf(l);
            for (int j = 0; n > 0 && j <= (int)(8f / gap); j++)
            {
                float p = pos + ((j & 1) == 0 ? -(j / 2) : (j / 2 + 1)) * gap;
                if (p < 0 || p > l.Length - 0.01f || Math.Abs(p - pos) > 4f || !Free(l, p)) continue;
                Put(l, new BeltStone { Pos = p, Value = valuePerStone, Machine = machine, Count = 1, Id = _nextId++ });
                n--;
            }
            if (n <= 0) return;
            // no gap left behind the spot: the rest joins the stone nearest to it as a bundle
            int at = 0;
            for (int i = 1; i < l.Stones.Count; i++)
                if (Math.Abs(l.Stones[i].Pos - pos) < Math.Abs(l.Stones[at].Pos - pos)) at = i;
            var b = l.Stones[at];
            b.Count = (int)Math.Min((long)b.Count + n, int.MaxValue);
            b.Value += valuePerStone * n;
            b.Machine &= machine;
            l.Stones[at] = b;
        }

        bool Free(BeltLine l, float p)
        {
            float gap = GapOf(l);
            foreach (var s in l.Stones) if (Math.Abs(s.Pos - p) < gap * 0.9f) return false;
            return true;
        }

        static void Put(BeltLine l, BeltStone s)
        {
            int i = 0;
            while (i < l.Stones.Count && l.Stones[i].Pos >= s.Pos) i++;   // [0] = front (largest Pos)
            l.Stones.Insert(i, s);
        }

        /// <summary>The player takes one stone nearest to `pos` off the belt (within `reach` metres along it; from a
        /// bundle only one). Returns false if there is none.</summary>
        public bool TakeAt(BeltLine l, float pos, float reach, out BeltStone taken)
        {
            taken = default;
            if (l == null) return false;
            int best = -1;
            float bd = reach;
            for (int i = 0; i < l.Stones.Count; i++)
            {
                float d = Math.Abs(l.Stones[i].Pos - pos);
                if (d <= bd) { bd = d; best = i; }
            }
            if (best < 0) return false;
            var st = l.Stones[best];
            if (st.Count > 1)
            {
                // one stone off a bundle; the bundle rides on with the rest
                double each = st.Value / st.Count;
                taken = new BeltStone { Pos = st.Pos, Value = each, Machine = st.Machine, Count = 1, Id = st.Id };
                st.Count--; st.Value -= each;
                l.Stones[best] = st;
                return true;
            }
            taken = st;
            l.Stones.RemoveAt(best);
            return true;
        }

        // ------------------------------------------------------------------ counts (StoneLedger, displays)
        public long StonesOnBelts
        {
            get { long n = 0; foreach (var l in _lines.Values) { n += l.Waiting; foreach (var s in l.Stones) n += s.Count; } return n; }
        }

        public long StonesInStations
        {
            get { long n = 0; foreach (var b in _bunkers.Values) n += b.N; return n; }
        }

        public long Bunkered(StationRecord st) => _bunkers.TryGetValue(st, out var b) ? b.N : 0;
        public long BunkerCapacity(StationRecord st) => Math.Max(1, (long)Math.Floor(_stations.Throughput(st) * _cfg.stationBufferSeconds));
        public bool BunkerFull(StationRecord st) => Bunkered(st) >= BunkerCapacity(st);

        /// <summary>Money of everything still on its way (bunkers and belts), e.g. for a save or a display.</summary>
        public double ValueInTransit
        {
            get
            {
                double v = 0;
                foreach (var l in _lines.Values) { v += l.WaitingValue; foreach (var s in l.Stones) v += s.Value; }
                foreach (var b in _bunkers.Values) v += b.Value;
                return v;
            }
        }

        // ------------------------------------------------------------------ save v4
        /// <summary>Writes every line's and bunker's stones (count, value, machine share) into the lists.</summary>
        public void Export(List<BeltContent> lines, List<BeltContent> bunkers)
        {
            lines.Clear();
            bunkers.Clear();
            foreach (var l in _lines.Values)
            {
                var c = new BeltContent { n = l.Waiting, value = l.WaitingValue, machine = l.WaitingMachine };
                foreach (var st in l.Stones) { c.n += st.Count; c.value += st.Value; if (st.Machine) c.machine += st.Count; }
                if (c.n <= 0) continue;
                if (l.Hopper != null) c.hopper = S.hoppers.IndexOf(l.Hopper); else c.station = S.stations.IndexOf(l.Station);
                lines.Add(c);
            }
            foreach (var kv in _bunkers)
            {
                if (kv.Value.N <= 0) continue;
                bunkers.Add(new BeltContent { station = S.stations.IndexOf(kv.Key), n = kv.Value.N, value = kv.Value.Value, machine = kv.Value.Machine });
            }
        }

        /// <summary>Puts saved stones back: into their line (they wait at its start and ride again) or bunker.
        /// Anything whose source no longer exists goes to the first hopper, or is sold if there is none.
        /// Returns stones it could not place anywhere (sold directly through `sellRest`).</summary>
        public void Import(List<BeltContent> lines, List<BeltContent> bunkers, Action<long, long, double> sellRest)
        {
            void Rest(BeltContent c)
            {
                if (S.hoppers.Count > 0)
                {
                    var l = Line(S.hoppers[0]);
                    l.Waiting += c.n; l.WaitingValue += c.value; l.WaitingMachine += c.machine;
                }
                else sellRest?.Invoke(c.n - c.machine, c.machine, c.value);
            }
            if (lines != null)
                foreach (var c in lines)
                {
                    if (c == null || c.n <= 0) continue;
                    BeltLine l = c.hopper >= 0 && c.hopper < S.hoppers.Count ? Line(S.hoppers[c.hopper])
                               : c.station >= 0 && c.station < S.stations.Count ? Line(S.stations[c.station]) : null;
                    if (l == null) { Rest(c); continue; }
                    l.Waiting += c.n; l.WaitingValue += c.value; l.WaitingMachine += c.machine;
                }
            if (bunkers != null)
                foreach (var c in bunkers)
                {
                    if (c == null || c.n <= 0) continue;
                    if (c.station < 0 || c.station >= S.stations.Count) { Rest(c); continue; }
                    var b = BunkerOf(S.stations[c.station]);
                    b.N += c.n; b.Value += c.value; b.Machine += c.machine;
                }
        }

        // ------------------------------------------------------------------ simulation
        public void Tick(float dt)
        {
            if (dt <= 0) return;
            DropStaleLines();
            long hand = 0, mach = 0;
            double money = 0;
            // stations work first: they free room in their bunker for the arriving stones
            foreach (var st in S.stations) WorkStation(st, dt);
            foreach (var l in _lines.Values) MoveLine(l, dt, ref hand, ref mach, ref money);
            if (hand + mach > 0) ArrivedAtSilo?.Invoke(hand, mach, money);
        }

        void DropStaleLines()
        {
            _gone.Clear();
            foreach (var kv in _lines)
            {
                bool alive = kv.Value.Hopper != null ? S.hoppers.Contains(kv.Value.Hopper) : S.stations.Contains(kv.Value.Station);
                if (!alive && kv.Value.Stones.Count == 0 && kv.Value.Waiting == 0) _gone.Add(kv.Key);
            }
            foreach (var k in _gone) _lines.Remove(k);
        }

        Bunker BunkerOf(StationRecord st)
        {
            if (!_bunkers.TryGetValue(st, out var b)) { b = new Bunker(); _bunkers[st] = b; }
            return b;
        }

        void WorkStation(StationRecord st, float dt)
        {
            var b = BunkerOf(st);
            double rate = _stations.Throughput(st);
            b.Work = Math.Min(b.Work + rate * dt, Math.Max(1, rate * dt * 2));   // no banking of idle time
            var outLine = Line(st);
            long k = Math.Min((long)Math.Floor(b.Work), b.N);   // its outgoing belt takes everything (no jams)
            if (k <= 0) return;
            double factor = _stations.Def(st.type)?.factor ?? 1;
            double vEach = b.Value / b.N;
            long m = (long)Math.Round((double)b.Machine * k / b.N);
            b.N -= k; b.Value -= vEach * k; b.Machine -= m; b.Work -= k;
            if (b.N == 0) { b.Value = 0; b.Machine = 0; }
            st.processed += k;
            outLine.Waiting += k;
            outLine.FedThisTick += k;
            outLine.WaitingValue += vEach * k * factor;
            outLine.WaitingMachine += m;
        }

        void MoveLine(BeltLine l, float dt, ref long hand, ref long mach, ref double money)
        {
            float step = SpeedOf(l) * dt;
            float gap = GapOf(l);
            float limit = l.Length;
            // ~8 s smoothing; the demand of machines waiting at a full hopper counts too, otherwise the bundle size
            // would only follow what the full hopper lets in and never grow past it
            l.Inflow += ((l.FedThisTick + l.OfferedThisTick) / dt - l.Inflow) * Math.Min(1.0, dt / 8.0);
            l.FedThisTick = 0;
            l.OfferedThisTick = 0;
            var target = _stations.TargetStation(l.Target);
            l.Jammed = false;
            int w = 0;
            for (int i = 0; i < l.Stones.Count; i++)
            {
                var s = l.Stones[i];
                float p = s.Pos + step;
                if (p >= l.Length && w == 0)
                {
                    // the front stone reaches the end: silo always takes it, a station only if its bunker has room
                    if (target == null)
                    {
                        if (s.Machine) mach += s.Count; else hand += s.Count;
                        money += s.Value;
                        l.Out(s.Count);
                        continue;
                    }
                    var b = BunkerOf(target);
                    if (b.N == 0 || b.N + s.Count <= BunkerCapacity(target))
                    {
                        b.N += s.Count; b.Value += s.Value; if (s.Machine) b.Machine += s.Count;
                        l.Out(s.Count);
                        continue;
                    }
                    // user 03.12. ("unlimited belts, nothing jams"): a full station lets the rest pass unprocessed
                    // onto its outgoing belt – the line behind keeps running, only the processing share drops
                    var pass = Line(target);
                    pass.Waiting += s.Count; pass.WaitingValue += s.Value; if (s.Machine) pass.WaitingMachine += s.Count;
                    pass.FedThisTick += s.Count;
                    target.passed += s.Count;
                    l.Bypassed += s.Count;
                    l.Out(s.Count);
                    continue;
                }
                s.Pos = Math.Min(p, limit);
                limit = s.Pos - gap;
                l.Stones[w++] = s;
            }
            if (w < l.Stones.Count) l.Stones.RemoveRange(w, l.Stones.Count - w);
            l.Weigh(dt);
            // stones leave the hopper / outlet onto the belt start as soon as there is a gap
            while (l.Waiting > 0)
            {
                // a new stone starts at the belt start (moved at most one tick's way), never ahead behind the last one
                float pos = Math.Min(step, l.Length);
                if (l.Stones.Count > 0) pos = Math.Min(pos, l.Stones[l.Stones.Count - 1].Pos - gap);
                if (l.Stones.Count > 0 && pos < 0) break;
                pos = Math.Max(0, pos);
                // a belt carries everything (user 03.12.): one belt stone stands for as many as the inflow and the
                // backlog need, so the hopper never fills up – stages only make it faster (fewer, smaller bundles)
                int k = (int)Math.Min(l.Waiting, Math.Max(BundleForFlow(l.Inflow, SpeedOf(l), GapOf(l)), BundleFor(l.Waiting, l.Length, GapOf(l))));
                double v = l.WaitingValue / l.Waiting * k;
                bool machine = l.WaitingMachine >= k;
                l.Stones.Add(new BeltStone { Pos = pos, Value = v, Machine = machine, Count = k, Id = _nextId++ });
                l.Waiting -= k; l.WaitingValue -= v; if (machine) l.WaitingMachine -= k;
                if (l.Waiting == 0) { l.WaitingValue = 0; l.WaitingMachine = 0; }
                if (l.Stones.Count > 1 && pos <= 0) break;   // one stone per gap at the start
            }
        }
    }
}
