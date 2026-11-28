using UnityEngine;

namespace KW.Presentation.Audio
{
    /// <summary>
    /// Procedurally synthesised placeholder sounds (no files, CC0 by construction) until real foley exists (#65).
    /// Every action has a sound: scoop crunch, pour into the bucket, silo rumble, coins, UI clicks, slides, ambience.
    /// </summary>
    public sealed class SoundKit : MonoBehaviour
    {
        const int Rate = 44100;
        AudioSource[] _pool;
        int _next;
        AudioSource _ambience, _slide;
        public AudioClip[] Crunch, Pebble, Coin;
        public AudioClip Pour, SiloRumble, Click, Buy, Denied, Wind, SlideLoop, Thud, Ring;
        float _slideTarget;
        public float Effects = 1f, Ambience = 0.7f;

        public static SoundKit Create(Transform parent)
        {
            var go = new GameObject("SoundKit");
            go.transform.SetParent(parent, false);
            var k = go.AddComponent<SoundKit>();
            k.Build();
            return k;
        }

        void Build()
        {
            var rng = new System.Random(3);
            Crunch = new AudioClip[5];
            for (int i = 0; i < Crunch.Length; i++) Crunch[i] = MakeCrunch("crunch" + i, rng, 0.22f + i * 0.02f, 18 + i * 4);
            Pebble = new AudioClip[4];
            for (int i = 0; i < Pebble.Length; i++) Pebble[i] = MakeClicks("pebble" + i, rng, 0.25f, 3 + i, 2600 + i * 400);
            Coin = new AudioClip[3];
            for (int i = 0; i < Coin.Length; i++) Coin[i] = MakeCoin("coin" + i, 1900 + i * 230);
            Pour = MakeCrunch("pour", rng, 0.6f, 80);
            SiloRumble = MakeRumble("silo", rng, 1.4f);
            Click = MakeTone("click", 900, 0.05f, 0.4f);
            Buy = MakeChord("buy", new[] { 523f, 659f, 784f, 1046f }, 0.6f);
            Denied = MakeTone("denied", 180, 0.18f, 0.5f);
            Ring = MakeRing("ring");
            Wind = MakeWind("wind", rng, 8f);
            SlideLoop = MakeRumble("slide", rng, 3f);
            Thud = MakeRumble("thud", rng, 0.5f);

            _pool = new AudioSource[16];
            for (int i = 0; i < _pool.Length; i++)
            {
                _pool[i] = gameObject.AddComponent<AudioSource>();
                _pool[i].playOnAwake = false;
            }
            _ambience = gameObject.AddComponent<AudioSource>();
            _ambience.clip = Wind;
            _ambience.loop = true;
            _ambience.volume = 0.22f;
            if (!BatchMute.Active) _ambience.Play();
            _slide = gameObject.AddComponent<AudioSource>();
            _slide.clip = SlideLoop;
            _slide.loop = true;
            _slide.volume = 0;
            if (!BatchMute.Active) _slide.Play();
        }

        public void Play(AudioClip clip, float volume = 1f, float pitch = 1f, float delay = 0f)
        {
            if (clip == null || BatchMute.Active) return;   // automated runs stay silent
            var s = _pool[_next++ % _pool.Length];
            s.clip = clip;
            s.volume = volume * Effects;
            s.pitch = pitch;
            s.spatialBlend = 0;
            if (delay > 0) s.PlayDelayed(delay); else s.Play();
        }

        public void PlayAny(AudioClip[] clips, float volume = 1f, float pitchJitter = 0.08f)
        {
            Play(clips[Random.Range(0, clips.Length)], volume, 1f + Random.Range(-pitchJitter, pitchJitter));
        }

        /// <summary>Continuous slide rumble, 0..1 (driven by pebbles sliding per second near the player).</summary>
        public void SetSlide(float amount) => _slideTarget = Mathf.Clamp01(amount);

        void Update()
        {
            BatchMute.Enforce();
            if (_slide == null) return;
            _slide.volume = Mathf.MoveTowards(_slide.volume, _slideTarget * 0.6f * Effects, Time.unscaledDeltaTime * 1.5f);
            if (_ambience != null) _ambience.volume = 0.22f * Ambience;
            _slide.pitch = 0.8f + _slideTarget * 0.4f;
        }

        // ------------------------------------------------------------------ synthesis
        static AudioClip Clip(string name, float[] data)
        {
            var c = AudioClip.Create(name, data.Length, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        /// <summary>Gravel crunch: many short filtered noise grains (pebbles rubbing) under a soft envelope.</summary>
        static AudioClip MakeCrunch(string name, System.Random rng, float len, int grains)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            for (int g = 0; g < grains; g++)
            {
                int start = (int)(Mathf.Pow((float)rng.NextDouble(), 1.6f) * n * 0.8f);
                int glen = 300 + rng.Next(1500);
                float amp = 0.25f + (float)rng.NextDouble() * 0.5f;
                float lp = 0.15f + (float)rng.NextDouble() * 0.35f;   // brightness of the grain
                float y = 0;
                for (int i = 0; i < glen && start + i < n; i++)
                {
                    float x = (float)(rng.NextDouble() * 2 - 1);
                    y += lp * (x - y);
                    float env = Mathf.Exp(-i / (glen * 0.25f));
                    d[start + i] += y * amp * env;
                }
            }
            Normalize(d, 0.8f);
            return Clip(name, d);
        }

        static AudioClip MakeClicks(string name, System.Random rng, float len, int clicks, float freq)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            for (int c = 0; c < clicks; c++)
            {
                int start = rng.Next(n / 2);
                float f = freq * (0.8f + (float)rng.NextDouble() * 0.5f);
                for (int i = 0; i < 2000 && start + i < n; i++)
                    d[start + i] += Mathf.Sin(2 * Mathf.PI * f * i / Rate) * Mathf.Exp(-i / 180f) * 0.6f;
            }
            Normalize(d, 0.7f);
            return Clip(name, d);
        }

        static AudioClip MakeCoin(string name, float f)
        {
            int n = (int)(0.5f * Rate);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float e = Mathf.Exp(-t * 7f);
                d[i] = (Mathf.Sin(2 * Mathf.PI * f * t) * 0.6f + Mathf.Sin(2 * Mathf.PI * f * 2.76f * t) * 0.25f
                        + Mathf.Sin(2 * Mathf.PI * f * 5.4f * t) * 0.12f * Mathf.Exp(-t * 20)) * e;
            }
            Normalize(d, 0.55f);
            return Clip(name, d);
        }

        static AudioClip MakeTone(string name, float f, float len, float vol)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                d[i] = Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-t * 30f / Mathf.Max(len * 10, 0.5f)) * vol;
            }
            return Clip(name, d);
        }

        /// <summary>Site-office phone: two short trills of a two-tone bell (new delivery order).</summary>
        static AudioClip MakeRing(string name)
        {
            const float len = 1.25f;
            int n = (int)(len * Rate);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                bool on = t < 0.45f || (t > 0.7f && t < 1.15f);
                if (!on) continue;
                float local = t < 0.6f ? t : t - 0.7f;
                float env = Mathf.Min(1f, local * 60f) * Mathf.Min(1f, (0.45f - local) * 40f);
                float trill = Mathf.Sign(Mathf.Sin(2 * Mathf.PI * 22f * t)) * 0.5f + 0.5f;   // hammer between two bells
                float f = Mathf.Lerp(1180f, 1420f, trill);
                d[i] = (Mathf.Sin(2 * Mathf.PI * f * t) * 0.7f + Mathf.Sin(2 * Mathf.PI * f * 2.01f * t) * 0.2f) * env * 0.32f;
            }
            return Clip(name, d);
        }

        static AudioClip MakeChord(string name, float[] fs, float len)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            for (int k = 0; k < fs.Length; k++)
            {
                int start = k * Rate / 18;
                for (int i = 0; start + i < n; i++)
                {
                    float t = i / (float)Rate;
                    d[start + i] += (Mathf.Sin(2 * Mathf.PI * fs[k] * t) + 0.3f * Mathf.Sin(4 * Mathf.PI * fs[k] * t)) * Mathf.Exp(-t * 4f) * 0.25f;
                }
            }
            Normalize(d, 0.6f);
            return Clip(name, d);
        }

        static AudioClip MakeRumble(string name, System.Random rng, float len)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            float y = 0, y2 = 0;
            for (int i = 0; i < n; i++)
            {
                float x = (float)(rng.NextDouble() * 2 - 1);
                y += 0.02f * (x - y);
                y2 += 0.08f * (x - y2);
                float t = i / (float)n;
                float env = Mathf.Sin(Mathf.PI * Mathf.Min(1, t * 1.2f + 0.0001f));
                d[i] = (y * 6f + y2 * 0.4f) * env;
            }
            Normalize(d, 0.8f);
            return Clip(name, d);
        }

        static AudioClip MakeWind(string name, System.Random rng, float len)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            float y = 0;
            for (int i = 0; i < n; i++)
            {
                float x = (float)(rng.NextDouble() * 2 - 1);
                float t = i / (float)n;
                float gust = 0.55f + 0.45f * Mathf.Sin(2 * Mathf.PI * (t * 2 + 0.3f * Mathf.Sin(2 * Mathf.PI * t * 3)));
                y += (0.01f + 0.02f * gust) * (x - y);
                d[i] = y * gust;
            }
            // seamless loop: crossfade the ends
            int fade = Rate / 2;
            for (int i = 0; i < fade; i++)
            {
                float a = i / (float)fade;
                d[n - fade + i] = d[n - fade + i] * (1 - a) + d[i] * a;
            }
            Normalize(d, 0.6f);
            var c = AudioClip.Create(name, n - fade, 1, Rate, false);
            var cut = new float[n - fade];
            System.Array.Copy(d, fade, cut, 0, n - fade - fade);
            System.Array.Copy(d, n - fade, cut, n - fade - fade, fade);
            c.SetData(cut, 0);
            return c;
        }

        static void Normalize(float[] d, float peak)
        {
            float m = 1e-6f;
            foreach (var v in d) m = Mathf.Max(m, Mathf.Abs(v));
            float k = peak / m;
            for (int i = 0; i < d.Length; i++) d[i] *= k;
        }
    }
}
