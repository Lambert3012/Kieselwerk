using System;

namespace KW.Presentation.Audio
{
    /// <summary>
    /// Synthesised sounds of the slot machine "Steinreich" (user 02.12.: "make it 1000× cooler, with great sound
    /// effects"). Plain C# without Unity, so the clips can be rendered and checked outside the editor
    /// (tools/audio/render_slot_sounds). Mono, 44.1 kHz, peak-normalised; <see cref="SoundKit"/> turns them into
    /// AudioClips. Built like a real electro-mechanical one-armed bandit: ratchet lever, rattling reels with a
    /// motor hum, heavy reel stops, bells, coins into a steel tray, a jackpot alarm bell and a little fanfare.
    /// </summary>
    public static class SlotSounds
    {
        public const int Rate = 44100;
        const double Tau = Math.PI * 2;

        static float[] Buf(double seconds) => new float[(int)(seconds * Rate)];

        static void Normalize(float[] d, float peak)
        {
            float m = 1e-6f;
            foreach (var v in d) m = Math.Max(m, Math.Abs(v));
            float k = peak / m;
            for (int i = 0; i < d.Length; i++) d[i] *= k;
        }

        /// <summary>Short fades at both ends (no clicks); loops keep their ends.</summary>
        static void Fade(float[] d, double inSec = 0.002, double outSec = 0.02)
        {
            int a = Math.Min(d.Length, (int)(inSec * Rate)), b = Math.Min(d.Length, (int)(outSec * Rate));
            for (int i = 0; i < a; i++) d[i] *= i / (float)a;
            for (int i = 0; i < b; i++) d[d.Length - 1 - i] *= i / (float)b;
        }

        /// <summary>Adds a struck metal bell (FM: inharmonic, bright attack, long ring) at `start` seconds.</summary>
        static void Bell(float[] d, double start, double f, double amp, double decay = 3.2, double index = 3.0, double ratio = 3.5)
        {
            int s0 = (int)(start * Rate);
            for (int i = 0; s0 + i < d.Length; i++)
            {
                double t = i / (double)Rate;
                double env = Math.Exp(-t * decay) * Math.Min(1, t / 0.0015);
                if (env < 1e-4 && t > 0.05) break;
                double idx = index * Math.Exp(-t * 6);
                double v = Math.Sin(Tau * f * t + idx * Math.Sin(Tau * f * ratio * t)) + 0.25 * Math.Sin(Tau * f * 2.01 * t) * Math.Exp(-t * 5);
                d[s0 + i] += (float)(v * env * amp);
            }
        }

        /// <summary>A coin hitting a steel tray: a few inharmonic partials, very short attack.</summary>
        static void Clink(float[] d, double start, double f, double amp, Random rng)
        {
            int s0 = (int)(start * Rate);
            double[] ratio = { 1, 2.32, 4.25, 6.63, 9.38 };
            double[] dec = { 9, 14, 22, 30, 45 };
            for (int i = 0; s0 + i < d.Length; i++)
            {
                double t = i / (double)Rate;
                if (t > 0.6) break;
                double v = 0;
                for (int k = 0; k < ratio.Length; k++) v += Math.Sin(Tau * f * ratio[k] * t + k) * Math.Exp(-t * dec[k]) / (1 + k * 0.6);
                double hit = t < 0.004 ? (rng.NextDouble() * 2 - 1) * (1 - t / 0.004) * 0.6 : 0;
                d[s0 + i] += (float)((v + hit) * amp * Math.Min(1, t / 0.0005));
            }
        }

        /// <summary>A dull mechanical thud (low sine with a falling pitch plus a noise knock).</summary>
        static void Thunk(float[] d, double start, double f, double amp, Random rng)
        {
            int s0 = (int)(start * Rate);
            double ph = 0, lp = 0;
            for (int i = 0; s0 + i < d.Length; i++)
            {
                double t = i / (double)Rate;
                if (t > 0.3) break;
                ph += Tau * f * (1 + 0.8 * Math.Exp(-t * 40)) / Rate;
                double body = Math.Sin(ph) * Math.Exp(-t * 22);
                lp += ((rng.NextDouble() * 2 - 1) - lp) * 0.25;
                double knock = lp * Math.Exp(-t * 90) * 1.4;
                d[s0 + i] += (float)((body + knock) * amp * Math.Min(1, t / 0.0008));
            }
        }

        // ------------------------------------------------------------------ the machine
        /// <summary>Pulling the lever: a ratchet that clicks faster and faster, then the spring snaps back.</summary>
        public static float[] Lever()
        {
            var d = Buf(0.75);
            var rng = new Random(11);
            double t = 0;
            for (int k = 0; k < 9; k++)
            {
                t += 0.055 - k * 0.0045;
                Thunk(d, t, 900 + k * 40, 0.18, rng);
                Clink(d, t, 2400 + k * 60, 0.12, rng);
            }
            // spring release: a twangy sine with vibrato, plus the arm hitting the stop
            double s0 = t + 0.06;
            Thunk(d, s0, 130, 0.9, rng);
            int a = (int)(s0 * Rate);
            for (int i = 0; a + i < d.Length; i++)
            {
                double tt = i / (double)Rate;
                double f = 210 * (1 + 0.04 * Math.Sin(Tau * 9 * tt));
                d[a + i] += (float)(Math.Sin(Tau * f * tt) * Math.Exp(-tt * 9) * 0.35);
            }
            Normalize(d, 0.8f);
            Fade(d);
            return d;
        }

        /// <summary>Reels running (seamless 1 s loop): 24 detent clicks per second over a motor hum.</summary>
        public static float[] SpinLoop()
        {
            // render clicks into a longer buffer and fold the overhang back to the start: the loop has no seam
            int n = Rate;
            var w = new float[n + (int)(0.7 * Rate)];
            var rng = new Random(5);
            for (int k = 0; k < 24; k++)
            {
                double at = k / 24.0 + 0.003 + rng.NextDouble() * 0.004;
                Clink(w, at, 3000 + rng.Next(400), 0.10, rng);
                Thunk(w, at, 600, 0.08, rng);
            }
            var d = new float[n];
            for (int i = 0; i < w.Length; i++) d[i % n] += w[i];
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate;
                // motor: 90 Hz with harmonics, slightly wobbling (whole cycles per loop)
                double hum = Math.Sin(Tau * 90 * t) * 0.10 + Math.Sin(Tau * 180 * t) * 0.05 + Math.Sin(Tau * 270 * t) * 0.025;
                hum *= 0.8 + 0.2 * Math.Sin(Tau * 3 * t);
                d[i] += (float)hum;
            }
            Normalize(d, 0.55f);
            return d;
        }

        /// <summary>One reel stops: a heavy clunk, the detent snapping in, a short ring of the drum.</summary>
        public static float[] ReelStop(int variant)
        {
            var d = Buf(0.45);
            var rng = new Random(20 + variant);
            Thunk(d, 0, 95 + variant * 12, 1.0, rng);
            Clink(d, 0.004, 1700 + variant * 150, 0.35, rng);
            Clink(d, 0.07, 2600 + variant * 120, 0.12, rng);   // the detent settling
            Normalize(d, 0.85f);
            Fade(d);
            return d;
        }

        /// <summary>Tension before the last reel (two matching symbols): a rising, trembling tone over a drum roll.</summary>
        public static float[] Riser()
        {
            var d = Buf(1.5);
            var rng = new Random(9);
            double ph = 0, ph2 = 0;
            for (int i = 0; i < d.Length; i++)
            {
                double t = i / (double)Rate, u = t / 1.5;
                double f = 260 * Math.Pow(3.2, u);
                ph += Tau * f / Rate;
                ph2 += Tau * f * 1.006 / Rate;
                // bright saw-ish tone from a few harmonics, tremolo speeding up
                double tone = 0;
                for (int h = 1; h <= 6; h++) tone += (Math.Sin(ph * h) + Math.Sin(ph2 * h)) / (h * 2.0);
                double trem = 0.55 + 0.45 * Math.Sin(Tau * (8 + 14 * u) * t);
                double roll = (rng.NextDouble() * 2 - 1) * (0.5 + 0.5 * Math.Sin(Tau * 28 * t)) * 0.25;
                d[i] = (float)((tone * 0.35 * trem + roll) * (0.25 + 0.75 * u));
            }
            Normalize(d, 0.6f);
            Fade(d, 0.03, 0.06);
            return d;
        }

        /// <summary>No win: a soft, slightly comic two-step "wah-wah" (not annoying after the 50th spin).</summary>
        public static float[] Lose()
        {
            var d = Buf(0.7);
            double[] f = { 311, 233 };
            for (int k = 0; k < 2; k++)
            {
                int s0 = (int)(k * 0.22 * Rate);
                double ph = 0;
                for (int i = 0; s0 + i < d.Length; i++)
                {
                    double t = i / (double)Rate;
                    double ff = f[k] * (1 - 0.06 * Math.Min(1, t / 0.4)) * (1 + 0.01 * Math.Sin(Tau * 6 * t));
                    ph += Tau * ff / Rate;
                    double tri = 2 / Math.PI * Math.Asin(Math.Sin(ph));
                    double env = Math.Min(1, t / 0.02) * Math.Exp(-t * (k == 0 ? 7 : 4));
                    d[s0 + i] += (float)(tri * env * 0.4);
                }
            }
            Normalize(d, 0.42f);
            Fade(d, 0.005, 0.08);
            return d;
        }

        /// <summary>A win: bells running up a major chord. level 0 small, 1 good, 2 big (longer run, octave higher).</summary>
        public static float[] Win(int level)
        {
            double[] scale = { 523.25, 659.25, 783.99, 1046.5, 1318.5, 1568, 2093 };
            int notes = level == 0 ? 3 : level == 1 ? 5 : 7;
            double step = level == 2 ? 0.075 : 0.09;
            var d = Buf(notes * step + 1.4);
            for (int k = 0; k < notes; k++) Bell(d, k * step, scale[k], 0.5, 3.5);
            // final chord rings out
            double end = notes * step;
            Bell(d, end, scale[Math.Min(3, notes - 1)], 0.35, 2.2);
            Bell(d, end, scale[Math.Min(4, notes - 1)] , 0.25, 2.2);
            if (level >= 1) Bell(d, end, scale[notes - 1] * 2, 0.15, 3.0, 1.5);
            Normalize(d, 0.75f);
            Fade(d, 0.002, 0.2);
            return d;
        }

        /// <summary>Single coins into the steel tray (play several, staggered, for a payout shower).</summary>
        public static float[] Coin(int variant)
        {
            var d = Buf(0.55);
            var rng = new Random(40 + variant);
            double f = 2600 + variant * 330;
            Clink(d, 0, f, 1.0, rng);
            Clink(d, 0.045 + variant * 0.01, f * 1.07, 0.45, rng);   // a little bounce
            Normalize(d, 0.6f);
            Fade(d);
            return d;
        }

        /// <summary>Counter tick while the win counts up.</summary>
        public static float[] Tick()
        {
            var d = Buf(0.05);
            for (int i = 0; i < d.Length; i++)
            {
                double t = i / (double)Rate;
                d[i] = (float)(Math.Sin(Tau * 1600 * t) * Math.Exp(-t * 90) + 0.4 * Math.Sin(Tau * 3200 * t) * Math.Exp(-t * 150));
            }
            Normalize(d, 0.4f);
            Fade(d, 0.0005, 0.01);
            return d;
        }

        /// <summary>Jackpot: the alarm bell on top of the cabinet hammering away (a real slot machine bell, ~18 strikes/s).</summary>
        public static float[] JackpotBell()
        {
            var d = Buf(3.2);
            double t = 0;
            int k = 0;
            while (t < 2.6)
            {
                double amp = 0.35 * (t < 2.0 ? 1 : 1 - (t - 2.0) / 0.6);
                Bell(d, t, 1180 + (k % 2) * 6, amp, 6, 2.2, 2.76);
                t += 1 / 18.0;
                k++;
            }
            Normalize(d, 0.7f);
            Fade(d, 0.002, 0.3);
            return d;
        }

        /// <summary>Fanfare for big wins and the jackpot: a brassy rising arpeggio and a held major chord.</summary>
        public static float[] Fanfare()
        {
            var d = Buf(2.4);
            double[] run = { 392, 523.25, 659.25, 783.99 };
            for (int k = 0; k < run.Length; k++) Brass(d, k * 0.12, 0.11, run[k], 0.5);
            double[] chord = { 523.25, 659.25, 783.99, 1046.5 };
            foreach (var f in chord) Brass(d, run.Length * 0.12, 1.6, f, 0.35);
            Normalize(d, 0.75f);
            Fade(d, 0.002, 0.3);
            return d;
        }

        static void Brass(float[] d, double start, double len, double f, double amp)
        {
            int s0 = (int)(start * Rate);
            double ph1 = 0, ph2 = 0;
            for (int i = 0; s0 + i < d.Length; i++)
            {
                double t = i / (double)Rate;
                if (t > len + 0.4) break;
                double vib = 1 + 0.006 * Math.Sin(Tau * 5.5 * t) * Math.Min(1, t / 0.3);
                ph1 += Tau * f * vib / Rate;
                ph2 += Tau * f * 1.004 * vib / Rate;
                // brightness opens with the attack (brass "blat")
                double bright = 0.35 + 0.65 * Math.Min(1, t / 0.05);
                double v = 0;
                for (int h = 1; h <= 8; h++) v += (Math.Sin(ph1 * h) + Math.Sin(ph2 * h)) * Math.Pow(bright, h - 1) / h;
                double env = Math.Min(1, t / 0.02) * (t < len ? 1 - 0.25 * t / Math.Max(len, 0.01) : Math.Exp(-(t - len) * 9) * 0.75);
                d[s0 + i] += (float)(v * env * amp * 0.25);
            }
        }

        /// <summary>Every clip by name (for rendering them to WAV outside Unity).</summary>
        public static (string name, float[] data)[] All() => new[]
        {
            ("lever", Lever()), ("spin_loop", SpinLoop()), ("reel_stop_0", ReelStop(0)), ("reel_stop_1", ReelStop(1)),
            ("reel_stop_2", ReelStop(2)), ("riser", Riser()), ("lose", Lose()), ("win_small", Win(0)), ("win_good", Win(1)),
            ("win_big", Win(2)), ("coin_0", Coin(0)), ("coin_1", Coin(1)), ("coin_2", Coin(2)), ("tick", Tick()),
            ("jackpot_bell", JackpotBell()), ("fanfare", Fanfare()),
        };
    }
}
