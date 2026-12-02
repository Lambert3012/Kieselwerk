using System;

namespace KW.Presentation.Audio
{
    /// <summary>
    /// Reward sounds for the whole game (user 02.12.: "a satisfying sound when you pick up stones, when machines
    /// collect, when you sell … like walking over keyboard keys in that Roblox game - that satisfying press sound").
    /// The core is a mechanical-keyboard "thock": a hard little click on top, a round, deep case body below and a
    /// soft bottom-out a few milliseconds later. Pitched along a pentatonic scale so a run of picks climbs like a
    /// melody (it never sounds wrong, whatever note comes next). Plain C#, no Unity: rendered and checked outside
    /// the editor (tools/audio/RenderSounds); <see cref="SoundKit"/> turns them into AudioClips.
    /// </summary>
    public static class JuiceSounds
    {
        public const int Rate = 44100;
        const double Tau = Math.PI * 2;

        /// <summary>Pentatonic steps (semitones) for chains: 0 2 4 7 9 12 14 16 19 21 24.</summary>
        public static readonly int[] Steps = { 0, 2, 4, 7, 9, 12, 14, 16, 19, 21, 24 };

        static float[] Buf(double s) => new float[(int)(s * Rate)];

        static void Normalize(float[] d, float peak)
        {
            float m = 1e-6f;
            foreach (var v in d) m = Math.Max(m, Math.Abs(v));
            for (int i = 0; i < d.Length; i++) d[i] *= peak / m;
        }

        static void Fade(float[] d, double inS = 0.0005, double outS = 0.015)
        {
            int a = Math.Min(d.Length, (int)(inS * Rate)), b = Math.Min(d.Length, (int)(outS * Rate));
            for (int i = 0; i < a; i++) d[i] *= i / (float)Math.Max(1, a);
            for (int i = 0; i < b; i++) d[d.Length - 1 - i] *= i / (float)b;
        }

        /// <summary>
        /// One key press "thock" at `start`: click (filtered noise, 3 ms), case body (two damped partials with a tiny
        /// pitch drop), plate ring, and the bottom-out knock 9 ms later. `pitch` scales every partial.
        /// </summary>
        static void Thock(float[] d, double start, double pitch, double amp, Random rng, double depth = 1.0)
        {
            int s0 = (int)(start * Rate);
            double ph1 = 0, ph2 = 0, hp = 0, prev = 0, lp = 0;
            double f1 = 330 * pitch, f2 = 760 * pitch, f3 = 2150 * pitch;
            for (int i = 0; s0 + i < d.Length; i++)
            {
                double t = i / (double)Rate;
                if (t > 0.25) break;
                double drop = 1 + 0.18 * Math.Exp(-t * 120);
                ph1 += Tau * f1 * drop / Rate;
                ph2 += Tau * f2 * drop / Rate;
                double body = Math.Sin(ph1) * Math.Exp(-t * 30) * depth * 1.2 + 0.45 * Math.Sin(ph2) * Math.Exp(-t * 55);
                double ring = 0.12 * Math.Sin(Tau * f3 * t) * Math.Exp(-t * 85);
                // click: white noise, high-passed (one-pole) and very short
                double n = rng.NextDouble() * 2 - 1;
                hp = 0.82 * (hp + n - prev);
                prev = n;
                double click = hp * Math.Exp(-t * 1400) * 0.4;   // a crisp but small click: the body carries the "thock"
                // bottom-out: a dull low knock a moment after the click
                double tb = t - 0.009;
                double bottom = 0;
                if (tb > 0)
                {
                    lp += (n - lp) * 0.08;
                    bottom = (lp * 1.6 + Math.Sin(Tau * 180 * pitch * tb) * 0.6) * Math.Exp(-tb * 70) * 0.55;
                }
                double atk = Math.Min(1, t / 0.0004);
                d[s0 + i] += (float)((body * 0.8 + ring + click + bottom) * amp * atk);
            }
        }

        /// <summary>The plain press: one thock at a pitch (semitones from the base).</summary>
        public static float[] Press(int semitones, int seed = 1)
        {
            var d = Buf(0.26);
            Thock(d, 0, Math.Pow(2, semitones / 12.0), 1.0, new Random(seed));
            Normalize(d, 0.7f);
            Fade(d);
            return d;
        }

        /// <summary>Picking up a stone: a thock plus a tiny stone tap on top; one clip per chain step.</summary>
        public static float[] Pick(int step)
        {
            var d = Buf(0.3);
            var rng = new Random(100 + step);
            double p = Math.Pow(2, Steps[Math.Min(step, Steps.Length - 1)] / 12.0);
            Thock(d, 0, p, 1.0, rng);
            // stone tap: two short inharmonic partials (pebble on pebble)
            for (int i = 0; i < d.Length; i++)
            {
                double t = i / (double)Rate;
                d[i] += (float)((Math.Sin(Tau * 3400 * p * t) + 0.6 * Math.Sin(Tau * 5100 * p * t)) * Math.Exp(-t * 160) * 0.12);
            }
            // from the middle of the scale on a soft sparkle joins (the chain feels like it is "charging")
            if (step >= 5)
                for (int i = (int)(0.02 * Rate); i < d.Length; i++)
                {
                    double t = i / (double)Rate - 0.02;
                    d[i] += (float)(Math.Sin(Tau * 2 * 1046.5 * p * t) * Math.Exp(-t * 18) * 0.08 * Math.Min(1, (step - 4) / 4.0));
                }
            Normalize(d, 0.72f);
            Fade(d);
            return d;
        }

        /// <summary>A machine empties into your bucket / collects: a round "pop" (bubble sweep) on a deep thock.</summary>
        public static float[] Pop(int variant)
        {
            var d = Buf(0.3);
            var rng = new Random(200 + variant);
            double p = Math.Pow(2, (variant * 3) / 12.0);
            Thock(d, 0, p * 0.8, 0.8, rng, 1.3);
            double ph = 0;
            for (int i = 0; i < d.Length; i++)
            {
                double t = i / (double)Rate;
                double f = (380 + 900 * (1 - Math.Exp(-t * 60))) * p;
                ph += Tau * f / Rate;
                d[i] += (float)(Math.Sin(ph) * Math.Exp(-t * 28) * Math.Min(1, t / 0.003) * 0.55);
            }
            Normalize(d, 0.7f);
            Fade(d);
            return d;
        }

        /// <summary>Selling: the cash register - a key press, the drawer thunk, a bright "ching" bell and coins.</summary>
        public static float[] KaChing()
        {
            var d = Buf(1.1);
            var rng = new Random(300);
            Thock(d, 0, 0.9, 0.8, rng, 1.4);
            Thock(d, 0.07, 0.6, 0.7, rng, 1.6);             // drawer slams open
            Bell(d, 0.09, 2093, 0.55, 4.0, 2.5, 2.0);         // "ching"
            Bell(d, 0.09, 3136, 0.30, 5.0, 1.5, 2.0);
            for (int k = 0; k < 5; k++) Clink(d, 0.14 + k * 0.045 + rng.NextDouble() * 0.02, 2700 + rng.Next(800), 0.18, rng);
            Normalize(d, 0.75f);
            Fade(d, 0.0005, 0.15);
            return d;
        }

        /// <summary>Buying / upgrading: two firm presses (a chord, like Shift+Enter) and a rising sparkle.</summary>
        public static float[] Upgrade()
        {
            var d = Buf(0.9);
            var rng = new Random(400);
            Thock(d, 0, 1.0, 0.9, rng, 1.2);
            Thock(d, 0.0, 1.5, 0.5, rng);
            Thock(d, 0.09, 1.335, 0.9, rng, 1.2);
            Thock(d, 0.09, 2.0, 0.5, rng);
            double[] up = { 1046.5, 1318.5, 1568, 2093 };
            for (int k = 0; k < up.Length; k++) Bell(d, 0.16 + k * 0.05, up[k], 0.18, 6, 1.2, 3.0);
            Normalize(d, 0.75f);
            Fade(d, 0.0005, 0.12);
            return d;
        }

        /// <summary>A chain ends big (e.g. 25 picks in a row): a short, happy run of presses up the scale.</summary>
        public static float[] ChainBonus()
        {
            var d = Buf(0.8);
            var rng = new Random(500);
            for (int k = 0; k < 6; k++) Thock(d, k * 0.045, Math.Pow(2, Steps[k + 4] / 12.0), 0.8, rng);
            Bell(d, 6 * 0.045, 2093, 0.3, 4, 1.5, 2.0);
            Normalize(d, 0.75f);
            Fade(d, 0.0005, 0.12);
            return d;
        }

        /// <summary>Stone lands on a belt / in a hopper: a light, low key tap (lots of them in a row stay pleasant).</summary>
        public static float[] Tap(int variant)
        {
            var d = Buf(0.18);
            Thock(d, 0, 0.7 + 0.06 * variant, 0.6, new Random(600 + variant), 0.8);
            Normalize(d, 0.5f);
            Fade(d);
            return d;
        }

        static void Bell(float[] d, double start, double f, double amp, double decay, double index, double ratio)
        {
            int s0 = (int)(start * Rate);
            for (int i = 0; s0 + i < d.Length; i++)
            {
                double t = i / (double)Rate;
                double env = Math.Exp(-t * decay) * Math.Min(1, t / 0.001);
                if (env < 1e-4 && t > 0.05) break;
                double idx = index * Math.Exp(-t * 7);
                d[s0 + i] += (float)(Math.Sin(Tau * f * t + idx * Math.Sin(Tau * f * ratio * t)) * env * amp);
            }
        }

        static void Clink(float[] d, double start, double f, double amp, Random rng)
        {
            int s0 = (int)(start * Rate);
            double[] r = { 1, 2.32, 4.25, 6.63 };
            double[] dc = { 10, 16, 26, 38 };
            for (int i = 0; s0 + i < d.Length; i++)
            {
                double t = i / (double)Rate;
                if (t > 0.4) break;
                double v = 0;
                for (int k = 0; k < r.Length; k++) v += Math.Sin(Tau * f * r[k] * t + k) * Math.Exp(-t * dc[k]) / (1 + k * 0.6);
                d[s0 + i] += (float)(v * amp * Math.Min(1, t / 0.0005));
            }
        }

        /// <summary>Every clip by name (for rendering to WAV outside Unity).</summary>
        public static (string name, float[] data)[] All()
        {
            var l = new System.Collections.Generic.List<(string, float[])>();
            for (int s = 0; s < Steps.Length; s++) l.Add(($"pick_{s:00}", Pick(s)));
            l.Add(("press", Press(0)));
            for (int v = 0; v < 3; v++) l.Add(($"pop_{v}", Pop(v)));
            l.Add(("kaching", KaChing()));
            l.Add(("upgrade", Upgrade()));
            l.Add(("chain_bonus", ChainBonus()));
            for (int v = 0; v < 3; v++) l.Add(($"tap_{v}", Tap(v)));
            return l.ToArray();
        }
    }
}
