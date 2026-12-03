using System;
using System.Collections.Generic;
using KW.Core.Config;
using KW.Core.Economy;
using KW.Core.World;

namespace KW.Core
{
    /// <summary>What a single scoop produced (for feedback in the presentation layer).</summary>
    public struct ScoopResult
    {
        public int Pebbles;
        public bool Lucky;          // lucky scoop doubled the load
        public int[] Junk;          // pieces per junk type found in this scoop (null = none)
        public int JunkTotal;
    }

    /// <summary>One running works: the pebble field, its slide simulation and the economy. No Unity types.</summary>
    public sealed class GameSession
    {
        public readonly EconomyConfig Config;
        public readonly PebbleField Field;
        public readonly SlideSimulation Slide;
        /// <summary>Single loose stones per cell: the hand picks exact stones, the rest keep their place.</summary>
        public readonly StoneSlots Slots;
        /// <summary>Slot machine "Steinreich" in the site office (null if economy.json has none).</summary>
        public readonly SlotMachine Automat;
        public readonly EconomyRules Economy;
        public readonly Machines Machines;
        public readonly Belts Belts;
        public readonly Stations Stations;
        public readonly BeltNetwork Network;   // belts carry, stations process, the silo pays (plan 16 step 1.1)
        public readonly Crane Crane;
        /// <summary>Machines' share of the income over the last 5 minutes (fleet page); fed by the game loop.</summary>
        public readonly IncomeWindow Income = new IncomeWindow();
        public readonly WheelLoader Loader;
        public readonly Sectors Sectors;
        public GameState State => Economy.S;
        public readonly long StartTotal;
        public readonly Random Rng;
        /// <summary>The slot machine's own dice, seeded from the clock: the main Rng starts from a fixed seed on every
        /// launch, so spins drawn from it could be predicted (and farmed) after a restart.</summary>
        public Random SlotRng = new Random(unchecked(Environment.TickCount * 397) ^ Guid.NewGuid().GetHashCode());
        readonly HashSet<long> _rareTaken = new HashSet<long>();
        List<long> _rareTakenOf;
        public ScoopResult LastScoop;

        /// <summary>A find (or the diamond, kind -1) came to the surface.</summary>
        public event Action<FindRecord> Revealed;
        /// <summary>An achievement was unlocked.</summary>
        public event Action<AchievementDef> AchievementUnlocked;
        /// <summary>A sale went through the screening plant: pebbles per grade (Grades.All order).</summary>
        public event Action<long[]> Graded;
        /// <summary>A delivery order finished: +1 done (reward paid), -1 ran out of time.</summary>
        public event Action<int, OrderRecord> OrderFinished;
        /// <summary>A mountain field was cleared: field index, reward.</summary>
        public event Action<int, double> SectorCleared;
        /// <summary>A mountain milestone was reached: index, reward.</summary>
        public event Action<int, double> MilestoneReached;

        readonly Dictionary<int, FindRecord> _hiddenByCell = new Dictionary<int, FindRecord>();
        float _magnetTimer;

        public GameSession(EconomyConfig config, WorldSettings world, GameState state = null, int seed = 1234)
        {
            Config = config;
            world.PebblesPerMeter = config.pebblesPerMeter;
            world.Repose = config.reposeHeight;
            Field = WorldGenerator.Generate(world, out Slide);
            StartTotal = Field.Total;
            Slots = new StoneSlots(Field, StoneSlots.LayerFor(config.pebblesPerMeter),
                config.sorts == null ? null : Array.ConvertAll(config.sorts, d => d.chance));
            Sectors = new Sectors(Field);   // before any save is applied: fields remember the fresh mountain
            config.GenerateTechSkills();
            Economy = new EconomyRules(config, state ?? new GameState());
            Machines = new Machines(config, Economy, Field, Slide);
            Belts = new Belts(config, Economy);
            Machines.Belts = Belts;
            Stations = new Stations(config, Economy);
            Machines.Stations = Stations;
            if (State.stations == null) State.stations = new System.Collections.Generic.List<StationRecord>();
            Network = new BeltNetwork(config, Economy, Stations);
            Machines.Network = Network;
            Network.ArrivedAtSilo += (hand, machine, v) => Economy.SellArrived(hand, machine, v);
            RestoreBeltContents();
            Crane = new Crane(config, Economy);
            Loader = new WheelLoader(config, Economy, Field, Slide);
            Rng = new Random(seed);
            if (config.slots != null && config.slots.symbols != null && config.slots.symbols.Length > 0) Automat = new SlotMachine(config.slots);
            Slots.Spent = RareTaken;
            Field.CellEmptied += OnCellEmptied;
            Economy.Sold += (n, v) =>
            {
                if (State.Level("sieb") <= 0 || n <= 0) return;
                Graded?.Invoke(Grades.Split(State, n));
            };
        }

        // ------------------------------------------------------------------ cracking pebbles (plan 18 top 4)
        /// <summary>What was inside a cracked pebble.</summary>
        public enum CrackKind { Plain, Druse, Gold, Fossil }

        /// <summary>Chance and value factor (× the stone's bag price) of what can hide inside; the rest is plain grey.
        /// Expected value ~3.7 × a stone, but one stone per crack and a cooldown keep digging the better income.</summary>
        public static readonly (CrackKind kind, double chance, double mult)[] CrackTable =
        {
            (CrackKind.Druse, 0.06, 20), (CrackKind.Gold, 0.015, 60), (CrackKind.Fossil, 0.006, 120),
        };

        /// <summary>The hammer comes with the spade (the first real tool).</summary>
        public bool CanCrack => State.Level("shov") >= 2 && State.bag > 0;

        /// <summary>Cracks one stone out of the bag with the hammer: it is sold at once at its bag price, times the factor
        /// of what was inside. False if the bag is empty or the hammer is not there yet.</summary>
        public bool Crack(out CrackKind kind, out double value)
        {
            kind = CrackKind.Plain;
            value = 0;
            if (!CanCrack) return false;
            double each = Economy.BagValue / State.bag;
            bool machine = State.bagMachine >= State.bag;
            State.bag--;
            if (machine) State.bagMachine--;
            State.bagMachine = Math.Min(State.bagMachine, State.bag);
            double u = Rng.NextDouble(), mult = 1;
            foreach (var row in CrackTable)
            {
                if (u < row.chance) { kind = row.kind; mult = row.mult; break; }
                u -= row.chance;
            }
            value = each * mult;
            Economy.SellArrived(machine ? 0 : 1, machine ? 1 : 0, value);
            State.stats.cracked++;
            if (kind != CrackKind.Plain) State.stats.crackFinds++;
            return true;
        }

        // ------------------------------------------------------------------ throwing (plan 18, top 1)
        /// <summary>Where a thrown stone came down.</summary>
        public enum ThrowHit { Miss, Silo, Hopper, Belt }

        /// <summary>Hits in a row (silo, hopper or belt); a miss resets it. Feedback only, no money.</summary>
        public int ThrowCombo { get; private set; }

        /// <summary>One stone leaves the bag for a throw. value = its share of the bag's price, machine = it came out of
        /// a machine's skip. False if the bag is empty.</summary>
        public bool TakeThrow(out double value, out bool machine)
        {
            value = 0;
            machine = false;
            if (State.bag <= 0) return false;
            value = Economy.BagValue / State.bag;
            machine = State.bagMachine >= State.bag;   // hand stones fly first; the last ones of a skip are machine stones
            State.bag--;
            if (machine) State.bagMachine--;
            State.bagMachine = Math.Min(State.bagMachine, State.bag);
            return true;
        }

        /// <summary>A thrown stone came down. Silo: sold at once. Hopper: into its line (paid in the silo; a full hopper
        /// lets it bounce off = miss). Belt: lies on the line at pos. Miss: it rolls back into the bucket – nothing is lost.
        /// Returns what actually happened.</summary>
        public ThrowHit ThrowLanded(ThrowHit hit, double value, bool machine, HopperRecord hopper = null, BeltLine line = null, float pos = 0f)
        {
            if (hit == ThrowHit.Hopper && (hopper == null || Network.Room(hopper) < 1)) hit = ThrowHit.Miss;
            if (hit == ThrowHit.Belt && line == null) hit = ThrowHit.Miss;
            switch (hit)
            {
                case ThrowHit.Silo:
                    Economy.SellArrived(machine ? 0 : 1, machine ? 1 : 0, value);
                    break;
                case ThrowHit.Hopper:
                    Network.Feed(hopper, 1, value, machine);
                    break;
                case ThrowHit.Belt:
                    Network.InsertAt(line, pos, 1, value, machine);
                    break;
                default:
                    State.bag++;
                    if (machine) State.bagMachine++;
                    break;
            }
            ThrowCombo = hit == ThrowHit.Miss ? 0 : ThrowCombo + 1;
            if (hit != ThrowHit.Miss) State.stats.throwHits++;
            return hit;
        }

        /// <summary>The player tips the bag into a hopper: the stones ride its belt through the stations.</summary>
        public double SellBagInto(HopperRecord h) => SellBagInto(h, out _);

        /// <summary>Tips as much of the bag as the hopper has room for (<see cref="BeltNetwork.Room"/>); the rest stays
        /// in the bucket (to the silo or later). tipped = stones that went in. Paid when they reach the silo.</summary>
        public double SellBagInto(HopperRecord h, out int tipped)
        {
            tipped = 0;
            int n = State.bag;
            if (n <= 0 || h == null) { tipped = n; return Economy.SellBag(); }
            if (State.Level("sorter") > 0) Economy.SortJunk();
            n = State.bag;
            if (n <= 0) return 0;
            int k = (int)Math.Min(n, Network.Room(h));
            if (k <= 0) return 0;                            // full hopper: the bucket stays full
            double each = Economy.BagValue / n;              // the price of the whole bag (bulk bonus) per stone
            int machineInBag = Math.Max(0, Math.Min(State.bagMachine, n));
            int fromMachines = k == n ? machineInBag : (int)Math.Round((double)machineInBag * k / n);   // they stay machine stones on the belt
            Network.Feed(h, k - fromMachines, each, false);
            Network.Feed(h, fromMachines, each, true);
            State.bag -= k;
            State.bagMachine = machineInBag - fromMachines;
            if (State.bag == 0) State.bagMachine = 0;
            State.stats.sales++;
            tipped = k;
            return 0;   // paid when the stones fall into the silo (Network.ArrivedAtSilo)
        }

        /// <summary>Before a save: what rides on belts and waits in bunkers is written into the state (count + value),
        /// so nothing is lost until spec 12 part A's full v4 format stores every belt (plan 16 step 1.4).</summary>
        public void FlushForSave()
        {
            State.beltLines ??= new System.Collections.Generic.List<BeltContent>();
            State.bunkers ??= new System.Collections.Generic.List<BeltContent>();
            Network.Export(State.beltLines, State.bunkers);
            State.beltPending = 0;
            State.beltPendingValue = 0;
        }

        /// <summary>Puts saved belt/bunker stones back into the network (constructor, and after a load into this session).</summary>
        public void RestoreBeltContents()
        {
            Network.Import(State.beltLines, State.bunkers, (hand, machine, v) => Economy.SellArrived(hand, machine, v));
            State.beltLines?.Clear();
            State.bunkers?.Clear();
            long n = State.beltPending;   // interim saves of 30.11. (v3 with one sum)
            double v = State.beltPendingValue;
            State.beltPending = 0;
            State.beltPendingValue = 0;
            if (n <= 0) return;
            if (State.hoppers.Count > 0)
            {
                var h = State.hoppers[0];
                long carried = h.carried;
                Network.Feed(h, n, v / n, false);
                h.carried = carried;   // not newly carried, only put back
            }
            else Economy.SellArrived(n, 0, v);
        }

        public long Tick(float dt)
        {
            long dug = Machines.Tick(dt);
            Network.Tick(dt);
            Crane.Tick(dt, Machines);
            if (dug > 0) CheckMilestones();
            return dug;
        }

        /// <summary>
        /// Night shift (skill "offl"): the machines keep digging while the game is closed, up to
        /// offlineHoursPerLevel hours per level. Simulated in 2 s steps with a little sliding in between.
        /// Returns the money earned (truck pickups and milestones).
        /// </summary>
        public double RunOffline(double seconds)
        {
            int lv = State.Level("offl");
            if (lv <= 0 || State.machines.Count == 0 || seconds < 10) return 0;
            double t = Math.Min(seconds, Config.offlineHoursPerLevel * 3600.0 * lv);
            double before = State.money;
            const float step = 2f;
            for (int i = 0, n = (int)(t / step); i < n; i++)
            {
                Tick(step);
                Slide.Step(300);
            }
            Slide.SettleAll(200);
            return State.money - before;
        }

        // ------------------------------------------------------------------ commands (co-op groundwork)
        /// <summary>A command ran (host side): who did what and what came of it. Co-op sends this to the guests later.</summary>
        public event Action<GameCommand, CommandResult> CommandDone;
        /// <summary>Commands run so far in this session (for tests and, later, network sync checks).</summary>
        public long CommandCount { get; private set; }

        /// <summary>
        /// The one door through which players change the works (plan 19/20: co-op for 1-6 players, the host runs
        /// GameSession, guests send <see cref="GameCommand"/>s). Single player goes through here too, so co-op later
        /// only has to ship commands, not rebuild every system. Invalid commands (bad index, missing data) fail
        /// cleanly instead of throwing.
        /// </summary>
        public CommandResult Do(GameCommand c)
        {
            if (c == null) return CommandResult.Fail(BuyResult.Unknown);
            var r = Run(c);
            CommandCount++;
            CommandDone?.Invoke(c, r);
            return r;
        }

        CommandResult Run(GameCommand c)
        {
            switch (c.kind)
            {
                case CommandKind.Scoop:
                {
                    int n = Scoop(c.x, c.z, Math.Max(1, c.a), c.amount > 0 ? (float)c.amount : 1f);
                    return new CommandResult { Ok = n > 0, Count = n };
                }
                case CommandKind.Pick:
                {
                    if (c.cells == null || c.slots == null || c.cells.Length != c.slots.Length) return CommandResult.Fail(BuyResult.Unknown);
                    // the host decides how many the shovel may take (bucket room, lucky grab) and keeps the nearest
                    int want = ScoopWant(Math.Max(1, c.a), out bool lucky);
                    int k = Math.Min(want, c.cells.Length);
                    var cells = k == c.cells.Length ? c.cells : Slice(c.cells, k);
                    var slots = k == c.slots.Length ? c.slots : Slice(c.slots, k);
                    int n = ScoopPicked(cells, slots, lucky);
                    return new CommandResult { Ok = n > 0, Count = n };
                }
                case CommandKind.SellBag:
                {
                    if (State.bag <= 0) return CommandResult.Fail(BuyResult.Unknown);
                    int n = State.bag;
                    double v = Economy.SellBag();
                    return new CommandResult { Ok = true, Count = n, Value = v };
                }
                case CommandKind.SellIntoHopper:
                {
                    var h = At(State.hoppers, c.a);
                    if (h == null || State.bag <= 0) return CommandResult.Fail(BuyResult.Unknown);
                    double v = SellBagInto(h, out int tipped);
                    return new CommandResult { Ok = tipped > 0, Count = tipped, Value = v };
                }
                case CommandKind.SortJunk:
                {
                    double v = Economy.SortJunk();
                    return new CommandResult { Ok = v > 0, Value = v };
                }
                case CommandKind.BuySkill:
                {
                    if (string.IsNullOrEmpty(c.id)) return CommandResult.Fail(BuyResult.Unknown);
                    var b = Economy.Buy(c.id);
                    return new CommandResult { Ok = b == BuyResult.Ok, Buy = b };
                }
                case CommandKind.BuyMachine:
                {
                    if (string.IsNullOrEmpty(c.id)) return CommandResult.Fail(BuyResult.Unknown);
                    var b = Machines.CanBuy(c.id);
                    if (b != BuyResult.Ok) return CommandResult.Fail(b);
                    var rec = Machines.Buy(c.id, c.x, c.z, c.yaw);
                    return rec == null ? CommandResult.Fail(BuyResult.TooExpensive) : new CommandResult { Ok = true, Buy = BuyResult.Ok, Machine = rec };
                }
                case CommandKind.MoveMachine:
                {
                    var m = At(State.machines, c.a);
                    if (m == null) return CommandResult.Fail(BuyResult.Unknown);
                    Machines.Move(m, c.x, c.z, c.yaw);
                    return new CommandResult { Ok = true, Machine = m };
                }
                case CommandKind.UpgradeMachine:
                {
                    var m = At(State.machines, c.a);
                    if (m == null) return CommandResult.Fail(BuyResult.Unknown);
                    var b = Machines.CanUpgrade(m);
                    if (b != BuyResult.Ok || !Machines.Upgrade(m)) return CommandResult.Fail(b == BuyResult.Ok ? BuyResult.TooExpensive : b);
                    return new CommandResult { Ok = true, Buy = BuyResult.Ok, Machine = m };
                }
                case CommandKind.UnloadMachine:
                {
                    var m = At(State.machines, c.a);
                    if (m == null) return CommandResult.Fail(BuyResult.Unknown);
                    int n = UnloadMachine(m);
                    return new CommandResult { Ok = n > 0, Count = n, Machine = m };
                }
                case CommandKind.Spin:
                {
                    var sp = Spin(c.amount);
                    return new CommandResult { Ok = sp.Played, Spin = sp, Value = sp.Win };
                }
            }
            return CommandResult.Fail(BuyResult.Unknown);
        }

        /// <summary>A machine's skip into the bucket (as much as fits; the rest stays in the skip). Stones stay machine
        /// stones (machine income when sold); rare sorts turn up while unloading too. Returns stones moved.</summary>
        public int UnloadMachine(MachineRecord m)
        {
            int got = Machines.Unload(m, Economy.Room);
            int added = Economy.AddMachineStones(got);
            if (added < got) m.stock += got - added;   // never lose stones
            RollSorts(added);
            return added;
        }

        static T At<T>(List<T> list, int i) where T : class => list != null && i >= 0 && i < list.Count ? list[i] : null;

        static int[] Slice(int[] a, int n)
        {
            var r = new int[n];
            Array.Copy(a, r, n);
            return r;
        }

        // ------------------------------------------------------------------ slot machine
        /// <summary>A spin finished (money already moved). The view saves at once: no reloading a lost bet.</summary>
        public event Action<SlotSpin> SlotSpun;

        public bool CanSpin(double bet) => Automat != null && bet > 0 && !double.IsNaN(bet) && bet <= State.money;

        /// <summary>
        /// One spin with the works' real money (user, 30.11.: "you can lose everything or get ahead fast").
        /// The bet leaves the till, the reels stop at random, the win (bet × multiplier) is paid at once.
        /// Only cash is at stake: machines, belts and skills are never touched.
        /// </summary>
        public SlotSpin Spin(double bet)
        {
            var r = new SlotSpin { Bet = bet };
            if (!CanSpin(bet)) return r;
            State.money -= bet;
            r.A = Automat.Draw(SlotRng);
            r.B = Automat.Draw(SlotRng);
            r.C = Automat.Draw(SlotRng);
            r.Multiplier = Automat.Multiplier(r.A, r.B, r.C);
            r.Jackpot = Automat.IsJackpot(r.A, r.B, r.C);
            r.Win = bet * r.Multiplier;
            r.Played = true;
            State.money += r.Win;
            var st = State.stats;
            st.slotSpins++;
            st.slotStaked += bet;
            st.slotWon += r.Win;
            if (r.Jackpot) st.slotJackpots++;
            if (r.Win > st.slotBiggestWin) st.slotBiggestWin = r.Win;
            SlotSpun?.Invoke(r);
            return r;
        }

        // ------------------------------------------------------------------ digging
        /// <summary>One scoop at (x, z) with the current shovel (mult/radiusMul: the wheel loader's big bucket). Returns pebbles put into the bag.</summary>
        /// <summary>A rare sort turned up among hand-dug stones: sort, how many, bonus money paid at once.</summary>
        public event Action<StoneSortDef, int, double> RareStones;

        /// <summary>Rolls the rare sorts among n hand-dug stones and pays their extra value at once (the stones go into
        /// the bucket as ordinary stones). Returns the bonus paid.</summary>
        public double RollSorts(int n)
        {
            if (n <= 0 || Config.sorts == null) return 0;
            double total = 0;
            foreach (var d in Config.sorts)
            {
                int k = 0;
                if (n <= 400) { for (int i = 0; i < n; i++) if (Rng.NextDouble() < d.chance) k++; }
                else
                {
                    double mean = n * d.chance, sd = Math.Sqrt(n * d.chance * (1 - d.chance));
                    double u1 = 1.0 - Rng.NextDouble(), u2 = Rng.NextDouble();
                    k = Math.Max(0, (int)Math.Round(mean + sd * Math.Sqrt(-2 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2)));
                }
                total += PaySort(d, k);
            }
            return total;
        }

        /// <summary>Pays the extra value of k stones of a rare sort at once and announces them.</summary>
        double PaySort(StoneSortDef d, int k)
        {
            if (k <= 0) return 0;
            double v = k * (d.mult - 1) * Economy.HandStonePrice;
            Economy.Earn(v);
            RareStones?.Invoke(d, k, v);
            return v;
        }

        public int Scoop(float x, float z, int mult = 1, float radiusMul = 1f)
        {
            var r = new ScoopResult();
            int room = Economy.Room;
            if (room <= 0) { LastScoop = r; return 0; }
            int want = Math.Min(room, Economy.Shovel.perScoop * Math.Max(1, mult));
            int got = Digging.Dig(Field, Slide, x, z, Economy.DigRadius * radiusMul, want);
            int crit = State.Level("crit");
            if (got > 0 && crit > 0 && Rng.NextDouble() < Config.critChancePerLevel * crit)
            {
                int extra = Digging.Dig(Field, Slide, x, z, Economy.DigRadius, Math.Min(Economy.Room - got, got));
                if (extra > 0) { got += extra; r.Lucky = true; }
            }
            return FinishScoop(got, r);
        }

        /// <summary>
        /// How many single stones one grab may take (shovel size × mult, bucket room), and whether the lucky
        /// grab ("crit") doubles it. The view then picks exactly that many stones and calls <see cref="ScoopPicked"/>.
        /// </summary>
        public int ScoopWant(int mult, out bool lucky)
        {
            lucky = false;
            int room = Economy.Room;
            if (room <= 0) return 0;
            int want = Math.Min(room, Economy.Shovel.perScoop * Math.Max(1, mult));
            int crit = State.Level("crit");
            if (crit > 0 && Rng.NextDouble() < Config.critChancePerLevel * crit)
            {
                int more = Math.Min(room, want * 2);
                lucky = more > want;
                want = more;
            }
            return want;
        }

        /// <summary>
        /// The hand took exactly these stones (cell + slot, see <see cref="StoneSlots"/>): each leaves its cell, the
        /// rest of the heap stays where it is. Same bucket, junk and sort rolls as <see cref="Scoop"/>.
        /// Stones that are gone already (a machine was faster) are skipped. Returns stones put in the bucket.
        /// </summary>
        public int ScoopPicked(IReadOnlyList<int> cells, IReadOnlyList<int> slots, bool lucky = false)
        {
            var r = new ScoopResult { Lucky = lucky };
            int room = Economy.Room;
            int got = 0;
            var sorts = Config.sorts;
            int[] found = sorts == null || sorts.Length == 0 ? null : new int[sorts.Length];
            LastPickTaken.Clear();
            for (int i = 0; i < cells.Count; i++)
            {
                bool took = false;
                if (got < room)
                {
                    int sort = Slots.SortAt(cells[i], slots[i]);
                    if (Slots.Pick(cells[i], slots[i]))
                    {
                        took = true;
                        got++;
                        if (sort >= 0 && found != null)
                        {
                            found[sort]++;
                            // this place never pays a rare sort again (reload, refill by slides)
                            long key = StoneSlots.Key(cells[i], slots[i]);
                            SyncRareTaken();
                            if (_rareTaken.Add(key)) State.rareTaken.Add(key);
                        }
                        Slide.Wake(cells[i]);
                    }
                }
                LastPickTaken.Add(took);
            }
            if (got == 0) r.Lucky = false;
            int n = FinishScoop(got, r, false);
            // the rare stones you saw lying there, not a dice roll
            if (found != null && n > 0)
                for (int i = 0; i < found.Length; i++) PaySort(sorts[i], found[i]);
            return n;
        }

        /// <summary>For each stone of the last <see cref="ScoopPicked"/> call: was it really taken?</summary>
        public readonly List<bool> LastPickTaken = new List<bool>();

        bool RareTaken(int q, int slot)
        {
            SyncRareTaken();
            return _rareTaken.Count > 0 && _rareTaken.Contains(StoneSlots.Key(q, slot));
        }

        // the state can be swapped (load, prestige): rebuild the lookup when it is a different list
        void SyncRareTaken()
        {
            if (State.rareTaken == null) State.rareTaken = new List<long>();
            if (ReferenceEquals(_rareTakenOf, State.rareTaken)) return;
            _rareTakenOf = State.rareTaken;
            _rareTaken.Clear();
            foreach (var k in State.rareTaken) _rareTaken.Add(k);
        }

        int FinishScoop(int got, ScoopResult r, bool rollSorts = true)
        {
            r.Pebbles = Economy.AddToBag(got);
            if (r.Pebbles > 0) RollJunk(r.Pebbles, ref r);
            if (r.Pebbles > 0 && rollSorts) RollSorts(r.Pebbles);
            LastScoop = r;
            CheckMilestones();
            return r.Pebbles;
        }

        void RollJunk(int pebbles, ref ScoopResult r)
        {
            if (Config.junk == null || Config.junk.Length == 0 || Config.junkChance <= 0) return;
            int k;
            if (pebbles < 20) { k = 0; for (int i = 0; i < pebbles; i++) if (Rng.NextDouble() < Config.junkChance) k++; }
            else k = (int)Math.Round(pebbles * Config.junkChance * (0.5 + Rng.NextDouble()));
            if (State.Level("pockets") == 0) k = Math.Min(k, Economy.Room);
            if (k <= 0) return;
            if (State.junk == null || State.junk.Length != Config.junk.Length) State.junk = new int[Config.junk.Length];
            r.Junk = new int[Config.junk.Length];
            double wsum = 0;
            foreach (var j in Config.junk) wsum += j.weight;
            for (int i = 0; i < k; i++)
            {
                double u = Rng.NextDouble() * wsum;
                int t = 0;
                while (t < Config.junk.Length - 1 && (u -= Config.junk[t].weight) > 0) t++;
                State.junk[t]++;
                r.Junk[t]++;
            }
            r.JunkTotal = k;
        }

        /// <summary>Pebble magnet: every interval pulls pebbles from around (x, z) into the bag. Returns pebbles taken.</summary>
        public int MagnetTick(float dt, float x, float z)
        {
            int lv = State.Level("magnet");
            if (lv <= 0) return 0;
            _magnetTimer -= dt;
            if (_magnetTimer > 0) return 0;
            _magnetTimer = Config.magnetBaseInterval / (1f + 0.3f * lv);
            int room = Economy.Room;
            if (room <= 0) return 0;
            int want = Math.Min(room, 1 << (lv - 1));
            int got = Digging.Dig(Field, Slide, x, z, Config.magnetRadiusBase + Config.magnetRadiusPerLevel * lv, want);
            got = Economy.AddToBag(got);
            if (got > 0) CheckMilestones();
            return got;
        }

        // ------------------------------------------------------------------ finds + diamond
        /// <summary>Hides the finds and the diamond once per works (also for saves from before finds existed).</summary>
        public void EnsureTreasures()
        {
            var s = State;
            if (!s.treasuresSeeded)
            {
                s.hidden.Clear();
                s.revealed.Clear();
                var rng = new Random(4242 + (int)(StartTotal % 1000));
                PlaceFinds(rng, true, Config.yardFinds, Config.yardFindValue);
                PlaceFinds(rng, false, Config.mountainFinds, Config.mountainFindValue);
                // the diamond: any pebble is equally likely to be the one next to it
                long pick = (long)(rng.NextDouble() * Field.Total);
                for (int q = 0; q < Field.CellCount; q++)
                {
                    pick -= Field.Count(q);
                    if (pick < 0 && Field.Count(q) > 0) { s.diamondCell = q; break; }
                }
                s.diamondState = 0;
                s.treasuresSeeded = true;
            }
            _hiddenByCell.Clear();
            foreach (var f in s.hidden) _hiddenByCell[f.cell] = f;
        }

        void PlaceFinds(Random rng, bool yard, int count, double baseValue)
        {
            if (Config.finds == null || Config.finds.Length == 0) return;
            int placed = 0, guard = 0;
            while (placed < count && guard++ < 200000)
            {
                int q = rng.Next(Field.CellCount);
                int x = Field.CellX(q), z = Field.CellZ(q);
                bool inYard = Math.Abs(x) <= 20 && Math.Abs(z) <= 20;
                if (inYard != yard || Field.Count(q) < 1) continue;
                bool taken = false;
                foreach (var f in State.hidden) if (f.cell == q) { taken = true; break; }
                if (taken) continue;
                int kind = rng.Next(Config.finds.Length);
                State.hidden.Add(new FindRecord { cell = q, kind = kind, value = Math.Round(baseValue * Config.finds[kind].mult, 2) });
                placed++;
            }
        }

        void OnCellEmptied(int q)
        {
            if (_hiddenByCell.TryGetValue(q, out var f))
            {
                _hiddenByCell.Remove(q);
                State.hidden.Remove(f);
                State.revealed.Add(f);
                Revealed?.Invoke(f);
            }
            if (q == State.diamondCell && State.diamondState == 0)
            {
                State.diamondState = 1;
                Revealed?.Invoke(new FindRecord { cell = q, kind = -1, value = Config.diamondValue });
            }
        }

        /// <summary>Picks up a revealed find (or the diamond). Returns the money earned.</summary>
        public double PickUp(FindRecord f)
        {
            double v;
            if (f.kind < 0)
            {
                if (State.diamondState != 1) return 0;
                State.diamondState = 2;
                v = Config.diamondValue;
            }
            else
            {
                if (!State.revealed.Remove(f)) return 0;
                v = Economy.FindValue(f.value);
            }
            Economy.Earn(v);
            State.stats.findsFound++;
            return v;
        }

        /// <summary>Detector signal 0..1 for the nearest buried find within range (0 = nothing / no detector).</summary>
        public float DetectorSignal(float x, float z)
        {
            int lv = State.Level("det");
            if (lv <= 0) return 0;
            float range = Config.detectorRangeBase + Config.detectorRangePerLevel * lv;
            float best = 0;
            foreach (var f in State.hidden)
            {
                float dx = Field.CellX(f.cell) - x, dz = Field.CellZ(f.cell) - z;
                float d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (d < range) best = Math.Max(best, 1 - d / range);
            }
            return best;
        }

        /// <summary>Unlocks reached achievements (cheap enough to call once a second).</summary>
        public void CheckAchievements()
        {
            foreach (var a in Achievements.Check(State, Removed)) AchievementUnlocked?.Invoke(a);
        }

        // ------------------------------------------------------------------ milestones
        public MilestoneDef NextMilestone =>
            Config.milestones != null && State.milestone < Config.milestones.Length ? Config.milestones[State.milestone] : null;

        // ------------------------------------------------------------------ game modes
        /// <summary>The contract ended: true = met in time, false = time is up. Fires once per works.</summary>
        public event Action<bool> ContractEnded;

        public GameMode Mode => (GameMode)State.mode;

        /// <summary>Starts a fresh works in this mode (new game). Contract: the clock starts now.</summary>
        public void StartMode(GameMode m)
        {
            State.mode = (int)m;
            State.contractResult = 0;
            State.contractStart = State.stats.playSeconds;
            State.contractLimit = m == GameMode.Contract && Config.modes != null ? Config.modes.contractSeconds : 0;
        }

        public double ContractGoal => Config.modes != null ? Config.modes.contractGoal : 0.95;

        /// <summary>Play seconds left in a contract (infinity in the other modes).</summary>
        public double ContractLeft => Mode != GameMode.Contract ? double.PositiveInfinity
            : Math.Max(0, State.contractLimit - (State.stats.playSeconds - State.contractStart));

        /// <summary>Call now and then (and after digging): ends the contract when the goal is met or the time is up.</summary>
        public void CheckContract()
        {
            if (Mode != GameMode.Contract || State.contractResult != 0) return;
            if (Removed >= ContractGoal - 1e-12) { State.contractResult = 1; ContractEnded?.Invoke(true); }
            else if (ContractLeft <= 0) { State.contractResult = -1; ContractEnded?.Invoke(false); }
        }

        public void CheckMilestones()
        {
            CheckSectors();
            CheckContract();
            var m = NextMilestone;
            while (m != null && Removed >= m.fraction - 1e-12)
            {
                int idx = State.milestone;
                State.milestone++;
                Economy.Earn(m.reward);
                MilestoneReached?.Invoke(idx, m.reward);
                m = NextMilestone;
            }
        }

        // ------------------------------------------------------------------ delivery orders
        /// <summary>Runs the delivery orders (call every frame once the tutorial jobs are done).</summary>
        public void TickOrders(float dt)
        {
            int r = Orders.Tick(State, Economy, Machines, Rng, dt);
            if (r != 0) OrderFinished?.Invoke(r, State.order);
        }

        // ------------------------------------------------------------------ fields (sectors)
        /// <summary>Reward for clearing a field: a share of what its pebbles were worth at the base price.</summary>
        public double SectorReward(int s) =>
            Math.Round(Sectors.Initial(s) * Config.basePrice * Config.sectorRewardShare * Economy.PrestigeMult, 2);

        /// <summary>The field the diamond is buried in (-1 = none / outside every field).</summary>
        /// <summary>Dowsing rod (skill "dowse"): the fields of a square search area that surely holds the diamond –
        /// 7×7 / 5×5 / 3×3 fields at level 1/2/3, shifted at random so the diamond is not simply its middle.
        /// Null without the skill or once the diamond lies open.</summary>
        public System.Collections.Generic.List<int> DowseArea()
        {
            int lvl = State.Level("dowse");
            int ds = DiamondSector;
            if (lvl <= 0 || State.diamondState != 0 || ds < 0) return null;
            int r = Math.Max(1, 4 - lvl);
            uint h = unchecked((uint)State.diamondCell * 2654435761u ^ (uint)lvl * 40503u);
            int ox = (int)(h % (uint)(2 * r + 1)) - r, oz = (int)((h >> 11) % (uint)(2 * r + 1)) - r;
            float size = KW.Core.World.Sectors.Size;
            float ax = Sectors.CenterX(ds) + ox * size, az = Sectors.CenterZ(ds) + oz * size, lim = r * size + 0.1f;
            var area = new System.Collections.Generic.List<int>();
            for (int s = 0; s < Sectors.Count; s++)
                if (Math.Abs(Sectors.CenterX(s) - ax) <= lim && Math.Abs(Sectors.CenterZ(s) - az) <= lim && !State.sectorsDone.Contains(s))
                    area.Add(s);
            if (!area.Contains(ds)) area.Add(ds);   // safety: the diamond's field is always in it
            return area;
        }

        public int DiamondSector => State.diamondCell < 0 ? -1 : Sectors.At(Field.CellX(State.diamondCell), Field.CellZ(State.diamondCell));

        /// <summary>Moves a hopper (free, R in the game). The machines that deliver to it drive along as a convoy and
        /// keep their places around it (block F: less babysitting). Returns how many machines follow.</summary>
        public int MoveHopper(HopperRecord h, float x, float z)
        {
            var crew = new System.Collections.Generic.List<MachineRecord>();
            foreach (var m in State.machines) if (Machines.HopperOf(m) == h) crew.Add(m);
            float dx = x - h.x, dz = z - h.z;
            h.x = x; h.z = z;
            foreach (var m in crew)
                Machines.Relocate(m, (m.shuttle != 0 ? m.hx : m.x) + dx, (m.shuttle != 0 ? m.hz : m.z) + dz);
            return crew.Count;
        }

        public void CheckSectors()
        {
            var done = State.sectorsDone;
            for (int s = 0; s < Sectors.Count; s++)
            {
                if (!Sectors.IsClear(s) || done.Contains(s)) continue;
                done.Add(s);
                double r = SectorReward(s);
                Economy.Earn(r);
                SectorCleared?.Invoke(s, r);
            }
        }

        /// <summary>Share of the mountain that has been carried away, 0..1.</summary>
        public double Removed => StartTotal <= 0 ? 0 : 1.0 - Field.Total / (double)StartTotal;
    }
}
