using System;
using KW.Core.Config;

namespace KW.Core.Economy
{
    /// <summary>One spin of the slot machine: the three stopped symbols and what came out.</summary>
    public struct SlotSpin
    {
        public int A, B, C;          // symbol index per reel (economy.json slots.symbols)
        public double Bet;
        public double Multiplier;    // win = bet × multiplier (0 = lost)
        public double Win;
        public bool Jackpot;         // three wilds (diamonds)
        public bool Played;          // false: not enough money / no machine
    }

    /// <summary>
    /// Slot machine "Steinreich" (plan 18, Pausenraum; user 02.12.: "a slot machine on pure chance, like in
    /// Schedule I"). Three identical reels with weighted stops; honest, fixed odds that can be computed exactly
    /// (<see cref="ReturnToPlayer"/>), around 94 %: you lose a little in the long run, but a lucky spin can win big.
    /// Pure rules, no money handling (that is <see cref="KW.Core.GameSession.Spin"/>).
    /// </summary>
    public sealed class SlotMachine
    {
        public readonly SlotConfig Config;
        readonly int _total;
        readonly int _wild;

        public SlotMachine(SlotConfig config)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
            if (config.symbols == null || config.symbols.Length == 0) throw new ArgumentException("slot machine without symbols");
            _wild = -1;
            for (int i = 0; i < config.symbols.Length; i++)
            {
                _total += config.symbols[i].weight;
                if (config.symbols[i].id == config.wildId) _wild = i;
            }
        }

        public int SymbolCount => Config.symbols.Length;
        public SlotSymbolDef Symbol(int i) => Config.symbols[i];
        public int WildIndex => _wild;

        /// <summary>Where one reel stops (weighted by the symbol's stops).</summary>
        public int Draw(Random rng)
        {
            int r = rng.Next(_total);
            for (int i = 0; i < Config.symbols.Length; i++)
            {
                r -= Config.symbols[i].weight;
                if (r < 0) return i;
            }
            return Config.symbols.Length - 1;
        }

        /// <summary>Payout as a multiple of the bet for these three symbols.</summary>
        public double Multiplier(int a, int b, int c)
        {
            if (a == b && b == c) return Config.symbols[a].pay3;
            double wild = 0;
            if (_wild >= 0)
            {
                int w = (a == _wild ? 1 : 0) + (b == _wild ? 1 : 0) + (c == _wild ? 1 : 0);
                wild = w == 2 ? Config.twoWild : w == 1 ? Config.oneWild : 0;
            }
            double pair = a == b ? Config.symbols[a].pay2 : 0;
            return Math.Max(wild, pair);   // the better of the two, as the paytable reads
        }

        public bool IsJackpot(int a, int b, int c) => a == _wild && b == _wild && c == _wild;

        /// <summary>Exact expected payout per 1 € bet (all reel combinations weighted).</summary>
        public double ReturnToPlayer() => Expect(true);

        /// <summary>Share of spins that pay anything.</summary>
        public double HitRate() => Expect(false);

        double Expect(bool money)
        {
            int n = Config.symbols.Length;
            double t3 = (double)_total * _total * _total, sum = 0;
            for (int a = 0; a < n; a++)
                for (int b = 0; b < n; b++)
                    for (int c = 0; c < n; c++)
                    {
                        double m = Multiplier(a, b, c);
                        double p = (double)Config.symbols[a].weight * Config.symbols[b].weight * Config.symbols[c].weight / t3;
                        sum += p * (money ? m : (m > 0 ? 1 : 0));
                    }
            return sum;
        }

        /// <summary>The chance of the jackpot per spin.</summary>
        public double JackpotChance()
        {
            if (_wild < 0) return 0;
            double p = Config.symbols[_wild].weight / (double)_total;
            return p * p * p;
        }
    }
}
