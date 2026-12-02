using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using KW.Core.Economy;
using KW.Core.World;
using NUnit.Framework;

namespace KW.Core.Tests
{
    /// <summary>
    /// Balance bot (#5/#35): plays the real economy for two hours like an eager player – digs at the mountain foot,
    /// walks to the silo and back, sells, and buys the cheapest affordable upgrade or machine as soon as it can.
    /// Writes Logs/balance.txt and checks the quality goal from docs/plan/10_VORBILDER.md:
    /// "never more than 3-5 minutes without a new purchase" (checked for the first hour).
    /// Explicit: takes ~20 s, run with  dotnet test dotnet/KW.Core.Tests --filter Category=Balance
    /// </summary>
    [Category("Balance"), Explicit]
    public class BalanceSim
    {
        const float SiloDistance = 34f;    // silo (14,-15) to the mountain foot (~z 20)
        const float HopperDistance = 9f;   // a belt hopper placed at the mountain foot
        // KW_BOT_HOURS=8 plays a whole works (the 5-million mountain runs out after a few hours)
        static readonly double Hours = double.TryParse(Environment.GetEnvironmentVariable("KW_BOT_HOURS"),
            System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var h) ? h : 2;

        // KW_BOT_RUNS=3 plays several works in a row: sell the works (prestige) when the mountain is done
        static readonly int Runs = int.TryParse(Environment.GetEnvironmentVariable("KW_BOT_RUNS"), out var r) ? Math.Max(1, r) : 1;

        [Test]
        public void TwoHours_EagerPlayer()
        {
            var all = new StringBuilder();
            GameState start = null;
            double firstGap = 0;
            for (int run = 1; run <= Runs; run++)
            {
                all.AppendLine($"===== works {run} (stars {(start?.meta?.stars ?? 0)})");
                all.Append(PlayRun(start, out var s, out double gap));
                if (run == 1) firstGap = gap;
                int pending = Prestige.Pending(s.Config, s.State);
                all.AppendLine($"Prestige: {pending} new stars (multiplier then x{Prestige.Multiplier(s.Config, s.State.meta.stars + pending):0.00})");
                if (run < Runs) start = Prestige.Reset(s.Config, s.State);
            }
            var dir = Path.Combine(TestData.RepoRoot(), "Logs");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "balance.txt"), all.ToString());
            TestContext.WriteLine(all.ToString());
            Assert.That(firstGap, Is.LessThanOrEqualTo(300), "a new purchase at least every 5 minutes in the first hour");
        }

        /// <summary>Plays one works (until the mountain is gone or the hours are up) and returns the report.</summary>
        static string PlayRun(GameState start, out GameSession sOut, out double maxGapOut)
        {
            _cellsBySector = null;
            var s = new GameSession(TestData.Config(), new WorldSettings(), start);
            sOut = s;
            var eco = s.Economy;
            var st = s.State;
            var purchases = new List<(double t, string what, double cost)>();
            double t = 0, nextSlide = 0;
            int machineSlot = 0;
            var log = new StringBuilder();
            long trips = 0, failed = 0, scoops = 0;
            var fieldTimes = new List<double>();
            double bonus = 0;   // field and milestone rewards: not from selling, left out of the machine share
            s.SectorCleared += (f, r) => { fieldTimes.Add(t); bonus += r; };
            s.MilestoneReached += (i, r) => bonus += r;
            double junkV = 0, rareV = 0;   // hand-only extras: sorted junk, rare-sort bonus while digging
            s.Economy.JunkSorted += (n, v) => junkV += v;
            s.RareStones += (d, k, v) => rareV += v;
            double walkTime = 0, digTime = 0;
            // income samples every 10 min: machine share of what was earned in the last 10 minutes (block F goal)
            var tenMin = new StringBuilder();
            int hopperMoves = 0, machineMoves = 0, siloDetours = 0, upgrades = 0;
            s.Network.SiloX = 14; s.Network.SiloZ = -15;   // where the yard puts the silo intake
            var samples = new List<(double t, double earned, double machine, double junk, double rare)> { (0, 0, 0, 0, 0) };
            double nextSample = 600;

            while (t < Hours * 3600 && s.Field.Total > 50000)
            {
                while (t >= nextSample)
                {
                    samples.Add((nextSample, st.stats.earned - bonus, st.stats.machineEarned, junkV, rareV));
                    int idle = st.machines.Count(m => m.shuttle == 0 && s.Machines.Target(m) < 0);
                    int full = st.machines.Count(m => m.stock >= s.Machines.Capacity(m));
                    int onBelt = st.machines.Count(m => s.Machines.OnBelt(m));
                    int jammed = st.machines.Count(m => s.Machines.StateOf(m) == MachineState.BeltJammed);
                    int k = samples.Count - 1;
                    tenMin.AppendLine($"  {nextSample / 60,4:0} min: machines {st.machines.Count,3} (on belt {onBelt,3}, at full hopper {jammed,3}, idle {idle,3}, skip full {full,3}, shuttling {st.machines.Count(m => m.shuttle != 0),3}), " +
                                      $"machine {samples[k].machine - samples[k - 1].machine,9:0} €, other {samples[k].earned - samples[k - 1].earned - (samples[k].machine - samples[k - 1].machine),9:0} €, belts {s.Belts.Count}, mountain {s.Removed:P0} gone, stage II/III {st.machines.Count(m => m.level == 1)}/{st.machines.Count(m => m.level >= 2)}");
                    if (nextSample <= 2400)   // early game: what each belt line does (the early bottleneck)
                        foreach (var l in s.Network.Lines.Where(x => x.Hopper != null))
                            tenMin.AppendLine($"           line {BeltNetwork.StageName(l.Stage),-3} len {l.Length,5:0.0} m, carries {s.Network.Capacity(l),5:0.0}/s, flow {l.Flow,6:0.0}/s, waiting {l.Waiting,5}, on belt {l.Stones.Sum(b => (long)b.Count),5}, target {(l.Hopper.target < 0 ? "silo" : "station " + l.Hopper.target)}");
                    nextSample += 600;
                }
                // ---- one trip: dig until the container is full, walk to the silo (unless radio), sell, walk back
                // focus like a player who watches the field HUD: the open field with the fewest pebbles near the yard
                int target = -1;
                for (int f = 0; f < s.Sectors.Count; f++)
                    if (!st.sectorsDone.Contains(f) && s.Sectors.CenterZ(f) < 70 && (target < 0 || s.Sectors.Left(f) < s.Sectors.Left(target))) target = f;
                // the near fields are done: walk on to the closest open field further up the mountain
                if (target < 0)
                    for (int f = 0; f < s.Sectors.Count; f++)
                        if (!st.sectorsDone.Contains(f) && s.Sectors.Left(f) > 0 && (target < 0 || s.Sectors.CenterZ(f) < s.Sectors.CenterZ(target))) target = f;
                if (target < 0) break;   // nothing left to dig
                // machines without a belt: walk past them and empty their skips into the bucket first
                float unloadWalk = 0;
                foreach (var m in st.machines)
                {
                    if (eco.BagFull || unloadWalk > 20f) break;
                    if (m.stock <= 0 || s.Machines.OnBelt(m)) continue;
                    eco.AddMachineStones(s.Machines.Unload(m, eco.Room));
                    unloadWalk += 2.5f;
                }
                t += unloadWalk;
                walkTime += unloadWalk;
                Advance(s, unloadWalk, ref nextSlide, t);
                int guard = 0, cell = -1;
                while (!eco.BagFull && guard++ < 2000)
                {
                    if (cell < 0 || s.Field.Count(cell) == 0) cell = FullestCell(s, target);
                    if (cell < 0) break;
                    scoops++;
                    if (s.Scoop(s.Field.CellX(cell), s.Field.CellZ(cell)) <= 0)
                    {
                        failed++;
                        cell = -1;
                    }
                    t += eco.DigCooldown;
                    digTime += eco.DigCooldown;
                    Advance(s, eco.DigCooldown, ref nextSlide, t);
                }
                float sellDistance = s.Belts.Count > 0 ? HopperDistance : SiloDistance;   // a hopper at the foot saves the walk
                float walk = st.Level("radio") > 0 ? 0 : 2 * sellDistance / (eco.WalkSpeed * 1.3f);   // some sprinting
                t += walk;
                walkTime += walk;
                trips++;
                Advance(s, walk, ref nextSlide, t);
                eco.SortJunk();   // the sorting table is on the way to the silo
                if (st.hoppers.Count > 0)
                {
                    // tipped into the hopper with the most room: through the chain; a full hopper only takes what fits
                    var hop = st.hoppers.OrderByDescending(h => s.Network.Room(h)).First();
                    s.SellBagInto(hop, out int tipped);
                    if (st.bag > 0)
                    {
                        // the rest goes on to the silo (like a player who reads "hopper full · rest to the silo")
                        float extra = st.Level("radio") > 0 ? 0 : 2 * Math.Max(0, SiloDistance - HopperDistance) / (eco.WalkSpeed * 1.3f);
                        t += extra; walkTime += extra; siloDetours++;
                        Advance(s, extra, ref nextSlide, t);
                        eco.SellBag();
                    }
                }
                else eco.SellBag();
                s.CheckSectors();
                // like a player who sees the red jam lamp: re-route the hoppers to what the lanes can take now
                if (st.stations.Any(x => s.Network.BunkerFull(x))) LinkChain(s);
                // like a player who sees a crew standing idle: R at its hopper, put it down at the gravel, the machines follow
                if (MoveIdleHopper(s)) { hopperMoves++; t += 30; walkTime += 30; Advance(s, 30, ref nextSlide, t); }
                // ... and picks up machines that have nothing to dig anywhere near (R) and puts them at a hopper with gravel
                int moved = 0;
                foreach (var m in st.machines.Where(m => m.shuttle == 0 && s.Machines.Target(m) < 0 && m.stock == 0
                                                         && !s.Machines.GravelWithin(m.x, m.z)).Take(3).ToList())
                    if (FreeSpotAtHopper(s, m, out float mx, out float mz)) { s.Machines.Move(m, mx, mz, 0); moved++; }
                if (moved > 0) { machineMoves += moved; t += 5 * moved; walkTime += 5 * moved; Advance(s, 5 * moved, ref nextSlide, t); }

                // ---- shopping: cheapest affordable skill or machine, as often as money allows
                bool lineBought = false;   // at most one new processing line per visit (the load needs time to spread)
                for (int k = 0; k < 20; k++)
                {
                    var skill = s.Config.skills.Where(d => eco.CanBuy(d.id) == BuyResult.Ok)
                        .Select(d => (id: d.id, cost: eco.NextCost(d.id))).OrderBy(x => x.cost).FirstOrDefault();
                    // a brand-new machine type is bought as soon as it is affordable (players want the new toy), else the cheapest
                    var machine = s.Config.machines.Where(m => s.Machines.CanBuy(m.id) == BuyResult.Ok)
                        .Select(m => (id: m.id, cost: s.Machines.NextCost(m.id))).OrderBy(x => s.Machines.Count(x.id) == 0 ? 0 : 1).ThenBy(x => x.cost).FirstOrDefault();
                    bool newType = machine.id != null && s.Machines.Count(machine.id) == 0;
                    // a belt hopper for every few machines that still need unloading by hand
                    var unbelted = st.machines.FirstOrDefault(m => !s.Machines.OnBelt(m));
                    // a full skip ("!") makes a player buy the belt right away, otherwise when it is not much dearer than a skill
                    bool fullSkip = unbelted != null && st.machines.Any(m => !s.Machines.OnBelt(m) && s.Machines.IsFull(m));
                    if (unbelted != null && s.Belts.CanBuy() == BuyResult.Ok && (fullSkip || skill.id == null || s.Belts.NextCost <= skill.cost * 3))
                    {
                        double cost = s.Belts.NextCost;
                        if (s.Belts.Buy(unbelted.x, unbelted.z - 3.5f) != null) { purchases.Add((t, "BELT", cost)); continue; }
                    }
                    // belt stages (spec 12 B): a hopper that backs up or a station outlet slower than its station gets
                    // the next stage – like a player who sees "hopper full, machines wait" or the red jam lamp
                    var tight = s.Network.Lines.Where(l =>
                            (l.Hopper != null && st.hoppers.Contains(l.Hopper) && (!s.Network.CanAccept(l.Hopper) || l.Waiting > 120 || FeedRate(s, l.Hopper) >= 0.8 * s.Network.Capacity(l)))
                            || (l.Station != null && st.stations.Contains(l.Station) && s.Network.BunkerFull(l.Station) && s.Network.Capacity(l) < s.Stations.Throughput(l.Station)))
                        .Where(l => s.Network.CanUpgrade(l) == BuyResult.Ok)
                        .OrderBy(l => s.Network.UpgradeCost(l)).FirstOrDefault();
                    if (tight != null && (skill.id == null || s.Network.UpgradeCost(tight) <= skill.cost * 3))
                    {
                        double bc = s.Network.UpgradeCost(tight);
                        if (s.Network.Upgrade(tight)) { purchases.Add((t, "B+" + BeltNetwork.StageName(tight.Stage), bc)); continue; }
                    }
                    // processing chain: each new station type as soon as it is sensible, then upgrades where it jams
                    var station = s.Config.stations.Where(d => s.Stations.CanBuy(d.id) == BuyResult.Ok && s.Stations.Count(d.id) == 0)
                        .Select(d => (id: d.id, cost: s.Stations.NextCost(d.id))).FirstOrDefault();
                    if (station.id != null && (skill.id == null || station.cost <= skill.cost * 4))
                    {
                        var rec2 = s.Stations.Buy(station.id, 6 + st.stations.Count * 6, -8, 0);
                        if (rec2 != null) { purchases.Add((t, "S:" + station.id, station.cost)); LinkChain(s); continue; }
                    }
                    var jam = st.stations.Where(x => s.Network.BunkerFull(x))
                        .OrderBy(x => s.Stations.UpgradeCost(x)).FirstOrDefault();
                    var maxed = st.stations.FirstOrDefault(x => s.Network.BunkerFull(x) && double.IsInfinity(s.Stations.UpgradeCost(x)));
                    if (maxed != null && !lineBought && s.Stations.Count(maxed.type) < st.hoppers.Count && s.Stations.CanBuy(maxed.type) == BuyResult.Ok
                        && (skill.id == null || s.Stations.NextCost(maxed.type) <= skill.cost * 3))
                    {
                        lineBought = true;
                        double nc = s.Stations.NextCost(maxed.type);
                        if (s.Stations.Buy(maxed.type, 6 + st.stations.Count * 6, -8, 0) != null) { purchases.Add((t, "S:" + maxed.type, nc)); LinkChain(s); continue; }
                    }
                    if (jam != null && (skill.id == null || s.Stations.UpgradeCost(jam) <= skill.cost * 2))
                    {
                        double uc = s.Stations.UpgradeCost(jam);
                        if (s.Stations.Upgrade(jam)) { purchases.Add((t, "S+" + jam.type, uc)); continue; }
                    }
                    // machine stages II/III (block F): like a player who compares "+80 % for X €" with a new machine –
                    // only machines on a belt with room for the extra stones, best gain per euro first
                    // (a stage IV belt bundles stones beyond its capacity, so there an upgrade still pays)
                    var up = st.machines.Where(m => s.Machines.CanUpgrade(m) == BuyResult.Ok && s.Machines.OnBelt(m)
                                                    && (FeedRate(s, s.Machines.HopperOf(m)) + s.Machines.Rate(m) * 0.8 < s.Network.Capacity(s.Network.Line(s.Machines.HopperOf(m)))
                                                        || s.Network.CanUpgrade(s.Network.Line(s.Machines.HopperOf(m))) == BuyResult.Unknown))
                        .Select(m => (m, gain: s.Machines.Rate(m) * (Machines.LevelRate[m.level + 1] / Machines.LevelRate[m.level] - 1) / s.Machines.UpgradeCost(m)))
                        .OrderByDescending(x => x.gain).FirstOrDefault();
                    double newGain = machine.id == null ? 0 : s.Machines.Rate(machine.id) / machine.cost;
                    if (up.m != null && !newType && up.gain >= newGain * 0.8 && (skill.id == null || s.Machines.UpgradeCost(up.m) <= skill.cost * 2))
                    {
                        double uc = s.Machines.UpgradeCost(up.m);
                        if (s.Machines.Upgrade(up.m)) { purchases.Add((t, "M+" + up.m.type + Machines.LevelName(up.m.level), uc)); upgrades++; continue; }
                    }
                    if (skill.id == null && machine.id == null) break;
                    if (machine.id != null && (skill.id == null || newType || machine.cost <= skill.cost * 1.5))
                    {
                        // like the placement ghost: only where gravel is in reach (walk the foot line until a spot digs)
                        MachineRecord rec = null;
                        // like a player who saw the feed circle: next to a hopper first, then along the foot
                        // (next to a hopper it may stand on dug-out ground: it shuttles to gravel within 28 m)
                        if (FreeSpotAtHopper(s, null, out float hx, out float hz)) rec = s.Machines.Buy(machine.id, hx, hz, 0);
                        for (int tries = 0; tries < 40 && rec == null; tries++)
                        {
                            float mx = -60 + (machineSlot % 25) * 5, mz = 17.5f + (machineSlot / 25) * 3;
                            machineSlot++;
                            rec = s.Machines.Buy(machine.id, mx, mz, 0);
                            if (rec != null && s.Machines.Target(rec) < 0) { s.State.machines.Remove(rec); st.money += machine.cost; rec = null; }
                        }
                        if (rec != null) purchases.Add((t, "M:" + machine.id, machine.cost));
                    }
                    else if (eco.Buy(skill.id) == BuyResult.Ok) purchases.Add((t, skill.id, skill.cost));
                }
            }

            // ---- report
            if (t >= nextSample - 1) samples.Add((nextSample, st.stats.earned - bonus, st.stats.machineEarned, junkV, rareV));   // the last one (120 min)
            if (st.stations.Count > 0)
                log.AppendLine("Stations: " + string.Join(", ", st.stations.Select(x => $"{x.type} L{x.level} processed {x.processed} passed {x.passed}")));
            var gaps = new List<(double from, double gap)>();
            double prev = 0;
            foreach (var p in purchases) { gaps.Add((prev, p.t - prev)); prev = p.t; }
            var firstHour = gaps.Where(g => g.from < 3600).ToList();
            double maxGap = firstHour.Count == 0 ? double.MaxValue : firstHour.Max(g => g.gap);
            log.AppendLine($"Balance bot, {Hours} h, eager buyer. Purchases: {purchases.Count}, money {st.money:0.00}, earned {st.stats.earned:0.00}");
            log.AppendLine($"Mountain removed: {s.Removed:P3}, fields cleared {st.sectorsDone.Count}/{s.Sectors.Count}, machines {st.machines.Count}");
            log.AppendLine("Fleet: " + string.Join(", ", st.machines.GroupBy(m => m.type).Select(g =>
                $"{g.Key} {g.Count()} ({s.Machines.Rate(g.First().type) * g.Count():0}/s base, payback {s.Config.Machine(g.Key).cost / (s.Machines.Rate(g.Key) * s.Economy.PricePerPebble):0} s)")));
            log.AppendLine($"Trips {trips}, scoops {scoops} ({failed} empty), dig {digTime / 60:0} min, walk {walkTime / 60:0} min, capacity {eco.Capacity}, per scoop {eco.Shovel.perScoop}, price/pebble {eco.PricePerPebble:0.0000}, truck {s.Machines.TruckPrice:0.0000}");
            log.AppendLine($"By hand {st.stats.dugByHand}, by machines {st.stats.dugByMachines} (belt sold {st.stats.machineSold}, earned {st.stats.machineEarned:0.00}), machine rate {s.Machines.RatePerSecond:0.00}/s, belts {s.Belts.Count}, skips waiting {st.machines.Sum(m => m.stock)}");
            {
                var lv2 = st.machines.Where(m => m.level == 1).ToList();
                log.AppendLine($"Stage III check: {lv2.Count} at II, tech ok {lv2.Count(m => s.Machines.CanUpgrade(m) != BuyResult.Locked)}, " +
                               $"on belt {lv2.Count(m => s.Machines.OnBelt(m))}, belt room {lv2.Count(m => s.Machines.OnBelt(m) && FeedRate(s, s.Machines.HopperOf(m)) + s.Machines.Rate(m) * 0.8 < s.Network.Capacity(s.Network.Line(s.Machines.HopperOf(m))))}, " +
                               $"types {string.Join("/", lv2.Select(m => m.type).Distinct())}");
            }
            log.AppendLine("Skills: " + string.Join(", ", st.skills.Where(k => k.level > 0).Select(k => k.id + " " + k.level)));
            log.AppendLine("Hopper lines at the end (stage, carries/s, flow/s, waiting, machines feeding: rate/s, stock in skips):");
            foreach (var l in s.Network.Lines.Where(x => x.Hopper != null))
            {
                var feeding = st.machines.Where(m => s.Machines.HopperOf(m) == l.Hopper).ToList();
                log.AppendLine($"  {BeltNetwork.StageName(l.Stage),-3} {s.Network.Capacity(l),6:0.0} {l.Flow,7:0.0} {l.Waiting,6} " +
                               $"{feeding.Count,3} machines {feeding.Sum(m => s.Machines.Rate(m)),7:0.0}/s stock {feeding.Sum(m => m.stock)}, shuttling {feeding.Count(m => m.shuttle != 0)}, inflow {l.Inflow:0.0}, max bundle {(l.Stones.Count > 0 ? l.Stones.Max(b => b.Count) : 0)}");
            }
            var firstField = st.sectorsDone.Count > 0 ? "yes" : "none";
            log.AppendLine($"Fields cleared over time: " + string.Join(", ", fieldTimes.Select(x => $"{x / 60:0.0} min")));
            log.AppendLine($"Longest wait in the first hour: {maxGap:0} s (goal <= 300 s)");
            foreach (var minute in new[] { 1, 5, 10, 20, 30, 45, 60, 90, 120 })
            {
                int n = purchases.Count(p => p.t <= minute * 60);
                log.AppendLine($"  after {minute,3} min: {n,3} purchases");
            }
            log.AppendLine("Machine share of sales in the 30 min before, without field/milestone rewards (goal: >= 50 % at 30 min, 75 % at 60, 90 % at 120):");
            for (int i = 3; i < samples.Count; i += 3)
            {
                double de = samples[i].earned - samples[i - 3].earned, dm = samples[i].machine - samples[i - 3].machine;
                double dj = samples[i].junk - samples[i - 3].junk, dr = samples[i].rare - samples[i - 3].rare;
                log.AppendLine($"  at {(int)(samples[i].t / 60),3} min: {(de > 0 ? dm / de : 0):P0} of {de:0} €  (junk {(de > 0 ? dj / de : 0):P0}, rare sorts {(de > 0 ? dr / de : 0):P0}, hand bucket+finds {(de > 0 ? (de - dm - dj - dr) / de : 0):P0})");
            }
            log.AppendLine($"Hoppers moved to the gravel: {hopperMoves}, idle machines moved to a hopper: {machineMoves}, full hopper -> rest to the silo: {siloDetours} trips, machine upgrades {upgrades} (II {st.machines.Count(m => m.level == 1)}, III {st.machines.Count(m => m.level == 2)} at the end)");
            log.AppendLine("Every 10 min:");
            log.Append(tenMin);
            log.AppendLine("Long waits (> 180 s):");
            foreach (var g in gaps.Where(g => g.gap > 180)) log.AppendLine($"  at {g.from / 60:0.0} min: {g.gap:0} s");
            log.AppendLine("Purchases:");
            foreach (var p in purchases) log.AppendLine($"  {p.t / 60,6:0.0} min  {p.what,-12} {p.cost,14:0.00}");
            maxGapOut = maxGap;
            return log.ToString();
        }

        static Dictionary<int, List<int>> _cellsBySector;

        /// <summary>The fullest cell of a field (cells per field are indexed once: 81 instead of 103,000 per call).</summary>
        /// <summary>A free spot inside a hopper's feed circle (2.5 m from other machines) with gravel within a shuttle run;
        /// hoppers whose surroundings still hold gravel first, nearest gravel wins.</summary>
        const int CrewPerHopper = 10;   // a player spreads machines over belts instead of crowding one hopper

        /// <summary>Stones per second the machines at this hopper can dig (what its belt has to carry).</summary>
        static double FeedRate(GameSession s, HopperRecord h, MachineRecord ignore = null) =>
            s.State.machines.Where(m => m != ignore && s.Machines.HopperOf(m) == h).Sum(m => s.Machines.Rate(m));

        static bool FreeSpotAtHopper(GameSession s, MachineRecord ignore, out float bx, out float bz)
        {
            var st = s.State;
            bx = bz = float.NaN;
            if (st.hoppers == null) return false;
            float r = s.Config.beltFeedRadius * 0.9f;
            // like a player who reads the belt scale ("6.2 / 6.4 stones/s"): only where the belt still has room
            foreach (var h in st.hoppers.Where(h => s.Machines.GravelWithin(h.x, h.z) && st.machines.Count(m => m != ignore && s.Machines.HopperOf(m) == h) < CrewPerHopper
                                                    && FeedRate(s, h, ignore) < 0.9 * s.Network.Capacity(s.Network.Line(h))))
                for (float dz = -r; dz <= r; dz += 2.5f)
                    for (float dx = -r; dx <= r; dx += 2.5f)
                    {
                        float d2 = dx * dx + dz * dz;
                        if (d2 > r * r || d2 < 4f) continue;
                        float mx = h.x + dx, mz = h.z + dz;
                        if (st.machines.Any(m => m != ignore && (m.x - mx) * (m.x - mx) + (m.z - mz) * (m.z - mz) < 6.25f)) continue;
                        if (s.Belts.Feeding(mx, mz) != h || !s.Machines.GravelWithin(mx, mz)) continue;
                        bx = mx; bz = mz;
                        return true;
                    }
            return false;
        }

        /// <summary>One hopper whose machines all stand without gravel (even for a shuttle run) moves to the nearest
        /// free spot next to gravel, away from other hoppers. Returns true if one moved.</summary>
        static bool MoveIdleHopper(GameSession s)
        {
            var st = s.State;
            for (int i = 1; i < st.hoppers.Count; i++)   // hopper 0 is where the bot tips its bucket
            {
                var h = st.hoppers[i];
                var crew = st.machines.Where(m => s.Machines.HopperOf(m) == h).ToList();
                if (crew.Count == 0 || crew.Any(m => s.Machines.Target(m) >= 0 || s.Machines.GravelWithin(m.shuttle != 0 ? m.hx : m.x, m.shuttle != 0 ? m.hz : m.z))) continue;
                float bx = float.NaN, bz = float.NaN, bd = float.MaxValue;
                for (float z = h.z - 60; z <= h.z + 60; z += 3)
                    for (float x = h.x - 60; x <= h.x + 60; x += 3)
                    {
                        float d = (x - h.x) * (x - h.x) + (z - h.z) * (z - h.z);
                        if (d >= bd || !s.Belts.SpotOk(x, z, s.Network.SiloX, s.Network.SiloZ, h)) continue;
                        int q = s.Field.CellAt(x, z);
                        if (q >= 0 && s.Field.Count(q) >= 2) continue;                 // on free ground
                        if (!s.Machines.GravelWithin(x, z, 8)) continue;                 // the gravel starts close by
                        if (st.hoppers.Any(o => o != h && (o.x - x) * (o.x - x) + (o.z - z) * (o.z - z) < 15 * 15)) continue;
                        bd = d; bx = x; bz = z;
                    }
                if (float.IsNaN(bx)) continue;
                s.MoveHopper(h, bx, bz);
                return true;
            }
            return false;
        }

        static int FullestCell(GameSession s, int sector)
        {
            if (_cellsBySector == null)
            {
                _cellsBySector = new Dictionary<int, List<int>>();
                for (int q = 0; q < s.Field.CellCount; q++)
                {
                    int sec = s.Sectors.At(s.Field.CellX(q), s.Field.CellZ(q));
                    if (!_cellsBySector.TryGetValue(sec, out var list)) _cellsBySector[sec] = list = new List<int>();
                    list.Add(q);
                }
            }
            int best = -1;
            if (!_cellsBySector.TryGetValue(sector, out var cells)) return -1;
            foreach (int q in cells)
            {
                if (s.Field.Count(q) <= 0) continue;
                if (best < 0 || s.Field.Count(q) > s.Field.Count(best)) best = q;
            }
            return best;
        }

        static void Advance(GameSession s, float dt, ref double nextSlide, double t)
        {
            s.Tick(dt);
            if (t >= nextSlide) { s.Slide.Step(1500); nextSlide = t + 1; }
        }

        /// <summary>Like a player who read the hints: every hopper into the chain crusher -> washer -> polisher -> silo.</summary>
        static void LinkChain(GameSession s)
        {
            var order = s.Config.stations.Select(d => d.id).ToList();
            var byType = order.Select(id => s.State.stations.Where(x => x.type == id).ToList()).Where(l => l.Count > 0).ToList();
            if (byType.Count == 0) return;
            int lanes = byType.Max(l => l.Count);
            // lane i uses the i-th station of every type (or the last one there is)
            for (int lane = 0; lane < lanes; lane++)
                for (int k = 0; k < byType.Count; k++)
                {
                    var cur = byType[k][Math.Min(lane, byType[k].Count - 1)];
                    int next = k + 1 < byType.Count ? s.Stations.IndexOf(byType[k + 1][Math.Min(lane, byType[k + 1].Count - 1)]) + 1 : 0;
                    s.Stations.Link(cur, next);
                }
            // with real jams (plan 16 step 1.2) a chain carries only what its slowest station manages: hoppers go into
            // a lane while that lane has room for their machines' flow, all others straight to the silo
            var laneRoom = new double[lanes];
            for (int lane = 0; lane < lanes; lane++)
            {
                double room = double.MaxValue;
                for (int k = 0; k < byType.Count; k++) room = Math.Min(room, s.Stations.Throughput(byType[k][Math.Min(lane, byType[k].Count - 1)]));
                laneRoom[lane] = room;
            }
            for (int i = 0; i < s.State.hoppers.Count; i++)
            {
                var h = s.State.hoppers[i];
                double flow = s.Network.Line(h).Inflow;
                if (flow <= 0) flow = s.State.machines.Where(m => s.Machines.HopperOf(m) == h).Sum(m => s.Machines.Rate(m));
                int best = -1;
                for (int lane = 0; lane < lanes; lane++)
                    if (laneRoom[lane] >= flow && (best < 0 || laneRoom[lane] > laneRoom[best])) best = lane;
                if (best < 0) { s.Stations.Link(h, 0); continue; }
                laneRoom[best] -= flow;
                s.Stations.Link(h, s.Stations.IndexOf(byType[0][Math.Min(best, byType[0].Count - 1)]) + 1);
            }
        }
    }
}
