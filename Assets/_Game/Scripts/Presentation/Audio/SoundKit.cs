using System.Collections.Generic;
using UnityEngine;

namespace KW.Presentation.Audio
{
    /// <summary>
    /// Procedurally synthesised sounds (no files, CC0 by construction) until real foley exists (#65), mixed so it stays smooth:
    /// - every one-shot gets a tiny fade in/out (no clicks), loops are seamless,
    /// - 32 voices; when all are busy the quietest, most decayed voice is reused (never a loud one cut mid-sound),
    /// - the same clip fired in quick succession gets softer (twenty coins sound like a shower, not a buzz saw),
    /// - world sounds go through the hall reverb and slow down with the slow motion, UI sounds stay dry,
    /// - sounds with a position are partly 3D (left/right + distance), the master bus has a soft limiter (<see cref="AudioMaster"/>),
    /// - footsteps per surface (gravel, concrete, metal), landing, room tone + distant roof creaks, ducking for big moments.
    /// </summary>
    public sealed class SoundKit : MonoBehaviour
    {
        const int Rate = 44100;

        sealed class Voice
        {
            public AudioSource Src;
            public float Ends, Vol, Pitch;
            public bool World;
        }

        Voice[] _voices;
        AudioSource _ambience, _slide, _room;
        public AudioClip[] Crunch, Pebble, Coin, StepGravel, StepHard, StepMetal, Creak;
        public AudioClip Pour, SiloRumble, Click, Buy, Denied, Wind, SlideLoop, Thud, Ring, Land, RoomTone, Whoosh;
        /// <summary>Machine engine loops (played by each machine from its own 3D source).</summary>
        public AudioClip DieselLoop, ServoLoop, VacuumLoop;
        /// <summary>Reward sounds (JuiceSounds): keyboard-switch "thock" picks up a pentatonic scale, pops, the till.</summary>
        public AudioClip[] JuicePick, JuicePop, JuiceTap;
        public AudioClip JuiceKaChing, JuiceUpgrade, JuiceChain;
        /// <summary>Slot machine "Steinreich" (SlotSounds).</summary>
        public AudioClip SlotLever, SlotSpinLoop, SlotRiser, SlotLose, SlotTick, SlotJackpot, SlotFanfare;
        public AudioClip[] SlotStop, SlotWin, SlotCoin;
        AudioSource _slotLoop;
        float _slideTarget, _duck = 1f, _duckHold, _creakT = 6f;
        public float Effects = 1f, Ambience = 0.7f;
        /// <summary>Pitch of world sounds (follows the slow motion: 1 = normal).</summary>
        public float WorldPitch = 1f;
        /// <summary>Music + ambience multiplier while a big moment is ducking them (read by the music).</summary>
        public float Duck => _duck;
        /// <summary>Where distant creaks of the hall roof come from (set by the game).</summary>
        public Bounds HallRoof = new Bounds(new Vector3(0, 18, 44), new Vector3(150, 2, 150));
        readonly Dictionary<AudioClip, (float t, int n)> _recent = new Dictionary<AudioClip, (float, int)>();
        readonly HashSet<AudioClip> _dry = new HashSet<AudioClip>();
        System.Random _rng = new System.Random(5);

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
            Click = MakeClick("click");
            Buy = MakeChord("buy", new[] { 523f, 659f, 784f, 1046f }, 0.6f);
            Denied = MakeDenied("denied");
            Ring = MakeRing("ring");
            Wind = MakeWind("wind", rng, 8f);
            SlideLoop = MakeNoiseLoop("slide", rng, 3f, 0.02f, 0.08f);
            RoomTone = MakeRoomTone("room", rng, 6f);
            Thud = MakeRumble("thud", rng, 0.5f);
            StepGravel = new AudioClip[6];
            for (int i = 0; i < StepGravel.Length; i++) StepGravel[i] = MakeStepGravel("stepg" + i, rng);
            StepHard = new AudioClip[5];
            for (int i = 0; i < StepHard.Length; i++) StepHard[i] = MakeStepHard("steph" + i, rng);
            StepMetal = new AudioClip[5];
            for (int i = 0; i < StepMetal.Length; i++) StepMetal[i] = MakeStepMetal("stepm" + i, rng, i);
            Land = MakeLand("land", rng);
            Creak = new AudioClip[4];
            for (int i = 0; i < Creak.Length; i++) Creak[i] = MakeCreak("creak" + i, rng, i);
            Whoosh = MakeWhoosh("whoosh", rng);
            DieselLoop = MakeDiesel("diesel", rng);
            ServoLoop = MakeServo("servo", rng);
            VacuumLoop = MakeNoiseLoop("vacuum", rng, 2.5f, 0.09f, 0.35f);
            _dry.Add(Click); _dry.Add(Denied); _dry.Add(Buy);
            JuicePick = new AudioClip[JuiceSounds.Steps.Length];
            for (int i = 0; i < JuicePick.Length; i++) JuicePick[i] = Clip("jpick" + i, JuiceSounds.Pick(i));
            JuicePop = new AudioClip[3];
            for (int i = 0; i < 3; i++) JuicePop[i] = Clip("jpop" + i, JuiceSounds.Pop(i));
            JuiceTap = new AudioClip[3];
            for (int i = 0; i < 3; i++) JuiceTap[i] = Clip("jtap" + i, JuiceSounds.Tap(i));
            JuiceKaChing = Clip("jkaching", JuiceSounds.KaChing());
            JuiceUpgrade = Clip("jupgrade", JuiceSounds.Upgrade());
            JuiceChain = Clip("jchain", JuiceSounds.ChainBonus());
            SlotLever = Clip("slever", SlotSounds.Lever());
            SlotSpinLoop = Clip("sspin", SlotSounds.SpinLoop(), true);
            SlotRiser = Clip("sriser", SlotSounds.Riser());
            SlotLose = Clip("slose", SlotSounds.Lose());
            SlotTick = Clip("stick", SlotSounds.Tick());
            SlotJackpot = Clip("sjackpot", SlotSounds.JackpotBell());
            SlotFanfare = Clip("sfanfare", SlotSounds.Fanfare());
            SlotStop = new AudioClip[3];
            SlotWin = new AudioClip[3];
            SlotCoin = new AudioClip[3];
            for (int i = 0; i < 3; i++)
            {
                SlotStop[i] = Clip("sstop" + i, SlotSounds.ReelStop(i));
                SlotWin[i] = Clip("swin" + i, SlotSounds.Win(i));
                SlotCoin[i] = Clip("scoin" + i, SlotSounds.Coin(i));
            }
            foreach (var c in JuicePick) _dry.Add(c);
            foreach (var c in new[] { JuiceKaChing, JuiceUpgrade, JuiceChain, SlotLever, SlotRiser, SlotLose, SlotTick, SlotJackpot, SlotFanfare }) _dry.Add(c);
            foreach (var c in SlotStop) _dry.Add(c);
            foreach (var c in SlotWin) _dry.Add(c);
            foreach (var c in SlotCoin) _dry.Add(c);

            _voices = new Voice[32];
            for (int i = 0; i < _voices.Length; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.dopplerLevel = 0;
                s.rolloffMode = AudioRolloffMode.Custom;
                s.SetCustomCurve(AudioSourceCurveType.CustomRolloff, Rolloff);
                _voices[i] = new Voice { Src = s };
            }
            _ambience = Loop(Wind, 0.22f);
            _room = Loop(RoomTone, 0.16f);
            _slide = Loop(SlideLoop, 0f);
            _slotLoop = gameObject.AddComponent<AudioSource>();
            _slotLoop.clip = SlotSpinLoop;
            _slotLoop.loop = true;
            _slotLoop.spatialBlend = 0;
            _slotLoop.playOnAwake = false;
        }

        /// <summary>The reels' rattle while any reel runs; pitch rises a little with the reels still turning.</summary>
        public void SlotSpin(bool on, int reelsRunning = 3)
        {
            if (_slotLoop == null || BatchMute.Active) return;
            if (!on) { if (_slotLoop.isPlaying) _slotLoop.Stop(); return; }
            _slotLoop.volume = 0.32f * Effects;
            _slotLoop.pitch = 0.9f + 0.08f * reelsRunning;
            if (!_slotLoop.isPlaying) _slotLoop.Play();
        }

        // soft distance curve: full up to 1/8 of max, then a gentle slope (no hard silence at the edge)
        static readonly AnimationCurve Rolloff = new AnimationCurve(
            new Keyframe(0f, 1f), new Keyframe(0.12f, 0.95f), new Keyframe(0.35f, 0.45f), new Keyframe(0.7f, 0.14f), new Keyframe(1f, 0f));

        AudioSource Loop(AudioClip clip, float vol)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = true;
            s.volume = vol;
            s.spatialBlend = 0;
            s.reverbZoneMix = 0.4f;
            if (!BatchMute.Active) { s.time = (float)(_rng.NextDouble() * clip.length * 0.9); s.Play(); }
            return s;
        }

        public void Play(AudioClip clip, float volume = 1f, float pitch = 1f, float delay = 0f)
        {
            StartVoice(clip, volume, pitch, delay, null, 0, false);
            LayerReward(clip, volume, delay);
        }

        /// <summary>Every reward chime (Buy: purchases, finds, milestones) gets the satisfying double key press under it.</summary>
        void LayerReward(AudioClip clip, float volume, float delay)
        {
            if (clip != null && clip == Buy && JuiceUpgrade != null) StartVoice(JuiceUpgrade, volume * 0.75f, 1f, delay, null, 0, true);
        }

        /// <summary>An interface sound: dry (no hall), not slowed by the slow motion.</summary>
        public void PlayUi(AudioClip clip, float volume = 1f, float pitch = 1f, float delay = 0f)
        {
            StartVoice(clip, volume, pitch, delay, null, 0, true);
            LayerReward(clip, volume, delay);
        }

        /// <summary>A sound at a place in the world: heard from its side and softer with distance (maxDistance metres).</summary>
        public void PlayAt(AudioClip clip, Vector3 at, float volume = 1f, float pitch = 1f, float maxDistance = 40f, float delay = 0f) =>
            StartVoice(clip, volume, pitch, delay, at, maxDistance, false);

        public void PlayAny(AudioClip[] clips, float volume = 1f, float pitchJitter = 0.08f)
        {
            Play(clips[Random.Range(0, clips.Length)], volume * Random.Range(0.9f, 1.05f), 1f + Random.Range(-pitchJitter, pitchJitter));
        }

        public void PlayAnyAt(AudioClip[] clips, Vector3 at, float volume = 1f, float pitchJitter = 0.08f, float maxDistance = 40f)
        {
            PlayAt(clips[Random.Range(0, clips.Length)], at, volume * Random.Range(0.9f, 1.05f), 1f + Random.Range(-pitchJitter, pitchJitter), maxDistance);
        }

        void StartVoice(AudioClip clip, float volume, float pitch, float delay, Vector3? at, float maxDist, bool dry)
        {
            if (clip == null || BatchMute.Active || volume <= 0.001f) return;   // automated runs stay silent
            float now = Time.unscaledTime;
            // the same clip again within 70 ms: each repeat a little softer, a burst is capped
            if (_recent.TryGetValue(clip, out var r) && now - r.t < 0.07f)
            {
                if (r.n >= 7) return;
                _recent[clip] = (now, r.n + 1);
                volume /= 1f + 0.28f * (r.n + 1);
            }
            else _recent[clip] = (now, 0);

            var v = PickVoice(now);
            var s = v.Src;
            bool world = !dry && !_dry.Contains(clip);
            s.Stop();
            s.clip = clip;
            v.Vol = volume;
            v.Pitch = pitch;
            v.World = world;
            s.volume = volume * Effects;
            s.pitch = pitch * (world ? WorldPitch : 1f);
            s.reverbZoneMix = world ? 1f : 0f;
            if (at.HasValue)
            {
                s.spatialBlend = 0f;
                Spatialise(v, at.Value, maxDist);
            }
            else { s.spatialBlend = 0f; s.panStereo = 0f; }
            v.Ends = now + delay + clip.length / Mathf.Max(0.05f, s.pitch);
            if (delay > 0) s.PlayDelayed(delay); else s.Play();
        }

        // Voices live on one GameObject, so a 3D position cannot be set per AudioSource. Instead: stereo pan from the
        // direction to the listener and a volume from the distance curve, which is all a 2D game mix needs.
        void Spatialise(Voice v, Vector3 at, float maxDist)
        {
            var cam = Camera.main;
            if (cam == null) return;
            var rel = at - cam.transform.position;
            float d = rel.magnitude;
            float k = Rolloff.Evaluate(Mathf.Clamp01(d / Mathf.Max(1f, maxDist)));
            float pan = d > 0.5f ? Vector3.Dot(rel / d, cam.transform.right) * Mathf.Clamp01(d / 4f) : 0f;
            v.Src.panStereo = pan * 0.75f;
            v.Vol *= k;
            v.Src.volume = v.Vol * Effects;
            v.Src.reverbZoneMix = Mathf.Lerp(1f, 1.1f, d / Mathf.Max(1f, maxDist));   // far sounds are mostly hall
        }

        Voice PickVoice(float now)
        {
            Voice best = null;
            float bestScore = float.MaxValue;
            foreach (var v in _voices)
            {
                if (now >= v.Ends) return v;                                   // free
                float left = Mathf.Clamp01((v.Ends - now) / Mathf.Max(0.05f, v.Src.clip != null ? v.Src.clip.length : 1f));
                float score = v.Vol * left;                                    // what is still to be heard of it
                if (score < bestScore) { bestScore = score; best = v; }
            }
            return best;
        }

        /// <summary>Continuous slide rumble, 0..1 (driven by pebbles sliding per second near the player).</summary>
        public void SetSlide(float amount) => _slideTarget = Mathf.Clamp01(amount);

        /// <summary>Lowers music and ambience for a big moment (diamond, field cleared), then lets them swell back.</summary>
        public void DuckFor(float seconds, float depth = 0.45f)
        {
            _duck = Mathf.Min(_duck, depth);
            _duckHold = Mathf.Max(_duckHold, seconds);
        }

        void Update()
        {
            BatchMute.Enforce();
            if (_slide == null) return;
            float dt = Time.unscaledDeltaTime;
            if (_duckHold > 0) _duckHold -= dt;
            else _duck = Mathf.MoveTowards(_duck, 1f, dt * 0.35f);
            _slide.volume = Mathf.MoveTowards(_slide.volume, _slideTarget * 0.6f * Effects, dt * 1.5f);
            _slide.pitch = Mathf.Lerp(_slide.pitch, (0.8f + _slideTarget * 0.4f) * WorldPitch, dt * 4f);
            if (_ambience != null) _ambience.volume = Mathf.Lerp(_ambience.volume, 0.2f * Ambience * _duck, dt * 3f);
            if (_room != null) _room.volume = Mathf.Lerp(_room.volume, 0.15f * Ambience * _duck, dt * 3f);
            // world voices follow the slow motion smoothly
            foreach (var v in _voices)
                if (v.World && v.Src.isPlaying) v.Src.pitch = v.Pitch * WorldPitch;
            // the hall is never quite silent: a creak or tick of the roof now and then, somewhere overhead
            _creakT -= dt;
            if (_creakT <= 0)
            {
                _creakT = 7f + (float)_rng.NextDouble() * 16f;
                var b = HallRoof;
                var at = new Vector3(Mathf.Lerp(b.min.x, b.max.x, (float)_rng.NextDouble()), b.center.y, Mathf.Lerp(b.min.z, b.max.z, (float)_rng.NextDouble()));
                PlayAt(Creak[_rng.Next(Creak.Length)], at, 0.22f * Ambience / Mathf.Max(0.01f, Effects), 0.85f + (float)_rng.NextDouble() * 0.3f, 120f);
            }
        }

        // ------------------------------------------------------------------ synthesis
        static AudioClip Clip(string name, float[] data, bool loop = false)
        {
            if (!loop) Edges(data);
            var c = AudioClip.Create(name, data.Length, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        /// <summary>1.5 ms fade in, 6 ms fade out: a one-shot never starts or ends with a step (= click).</summary>
        static void Edges(float[] d)
        {
            int a = Mathf.Min(66, d.Length / 4), b = Mathf.Min(265, d.Length / 4);
            for (int i = 0; i < a; i++) d[i] *= i / (float)a;
            for (int i = 0; i < b; i++) d[d.Length - 1 - i] *= i / (float)b;
        }

        /// <summary>Gravel crunch: many short filtered noise grains (pebbles rubbing) under a soft envelope.</summary>
        static AudioClip MakeCrunch(string name, System.Random rng, float len, int grains)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            for (int g = 0; g < grains; g++)
            {
                int start = (int)(Mathf.Pow((float)rng.NextDouble(), 1.6f) * n * 0.8f);
                Grain(d, rng, start, 300 + rng.Next(1500), 0.25f + (float)rng.NextDouble() * 0.5f, 0.12f + (float)rng.NextDouble() * 0.3f);
            }
            Smooth(d, 0.55f);
            Normalize(d, 0.8f);
            return Clip(name, d);
        }

        /// <summary>One noise grain with a 2 ms attack (no click) and an exponential tail.</summary>
        static void Grain(float[] d, System.Random rng, int start, int glen, float amp, float lp)
        {
            float y = 0;
            int att = 90;
            for (int i = 0; i < glen && start + i < d.Length; i++)
            {
                float x = (float)(rng.NextDouble() * 2 - 1);
                y += lp * (x - y);
                float env = Mathf.Exp(-i / (glen * 0.25f)) * Mathf.Min(1f, i / (float)att);
                d[start + i] += y * amp * env;
            }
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
                    d[start + i] += Mathf.Sin(2 * Mathf.PI * f * i / Rate) * Mathf.Exp(-i / 180f) * Mathf.Min(1f, i / 20f) * 0.6f;
                // a little body under the tick: stone on stone, not a beep
                for (int i = 0; i < 900 && start + i < n; i++)
                    d[start + i] += Mathf.Sin(2 * Mathf.PI * f * 0.31f * i / Rate) * Mathf.Exp(-i / 260f) * Mathf.Min(1f, i / 30f) * 0.25f;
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
                float e = Mathf.Exp(-t * 7f) * Mathf.Min(1f, t / 0.0015f);
                d[i] = (Mathf.Sin(2 * Mathf.PI * f * t) * 0.6f + Mathf.Sin(2 * Mathf.PI * f * 2.76f * t) * 0.25f
                        + Mathf.Sin(2 * Mathf.PI * f * 5.4f * t) * 0.12f * Mathf.Exp(-t * 20)) * e;
            }
            Normalize(d, 0.5f);
            return Clip(name, d);
        }

        /// <summary>UI click: a soft wooden tick (two damped partials) instead of a bare sine.</summary>
        static AudioClip MakeClick(string name)
        {
            int n = (int)(0.06f * Rate);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float e = Mathf.Exp(-t * 90f) * Mathf.Min(1f, t / 0.001f);
                d[i] = (Mathf.Sin(2 * Mathf.PI * 1250f * t) * 0.6f + Mathf.Sin(2 * Mathf.PI * 2900f * t) * 0.25f * Mathf.Exp(-t * 160f)) * e;
            }
            Normalize(d, 0.42f);
            return Clip(name, d);
        }

        /// <summary>"Not possible": two soft low notes going down, rounded (no harsh buzz).</summary>
        static AudioClip MakeDenied(string name)
        {
            int n = (int)(0.28f * Rate);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float f = t < 0.11f ? 330f : 247f;
                float local = t < 0.11f ? t : t - 0.11f;
                float e = Mathf.Min(1f, local / 0.006f) * Mathf.Exp(-local * 14f);
                d[i] = (Mathf.Sin(2 * Mathf.PI * f * t) + 0.25f * Mathf.Sin(2 * Mathf.PI * f * 2f * t)) * e;
            }
            Smooth(d, 0.4f);
            Normalize(d, 0.45f);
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
            Smooth(d, 0.6f);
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
                    d[start + i] += (Mathf.Sin(2 * Mathf.PI * fs[k] * t) + 0.3f * Mathf.Sin(4 * Mathf.PI * fs[k] * t)) * Mathf.Exp(-t * 4f) * Mathf.Min(1f, t / 0.003f) * 0.25f;
                }
            }
            Normalize(d, 0.55f);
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

        /// <summary>Seamless noise loop (two low-pass layers), crossfaded end into start.</summary>
        static AudioClip MakeNoiseLoop(string name, System.Random rng, float len, float lp1, float lp2)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            float y = 0, y2 = 0;
            for (int i = 0; i < n; i++)
            {
                float x = (float)(rng.NextDouble() * 2 - 1);
                y += lp1 * (x - y);
                y2 += lp2 * (x - y2);
                d[i] = y * 6f + y2 * 0.5f;
            }
            Normalize(d, 0.75f);
            return LoopClip(name, d);
        }

        /// <summary>Hall room tone: deep air, a faint 50/100 Hz mains hum from the lights, slow breathing.</summary>
        static AudioClip MakeRoomTone(string name, System.Random rng, float len)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            float y = 0, y2 = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float x = (float)(rng.NextDouble() * 2 - 1);
                y += 0.006f * (x - y);
                y2 += 0.04f * (y - y2);
                float breathe = 0.8f + 0.2f * Mathf.Sin(2 * Mathf.PI * t / len * 2f);
                d[i] = y2 * 14f * breathe + Mathf.Sin(2 * Mathf.PI * 50f * t) * 0.025f + Mathf.Sin(2 * Mathf.PI * 100f * t) * 0.012f;
            }
            Normalize(d, 0.6f);
            return LoopClip(name, d);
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
            Normalize(d, 0.6f);
            return LoopClip(name, d);
        }

        /// <summary>Makes a loop seamless: the last half second is crossfaded into the start and then cut off.</summary>
        static AudioClip LoopClip(string name, float[] d)
        {
            int n = d.Length, fade = Mathf.Min(Rate / 2, n / 3);
            var cut = new float[n - fade];
            System.Array.Copy(d, 0, cut, 0, n - fade);
            for (int i = 0; i < fade; i++)
            {
                float a = i / (float)fade;
                float ea = Mathf.Sqrt(a), eb = Mathf.Sqrt(1 - a);                 // equal power
                cut[i] = d[i] * ea + d[n - fade + i] * eb;
            }
            return Clip(name, cut, true);
        }

        /// <summary>Footstep on gravel: heel then toe, each a cluster of stone grains, a soft thump below.</summary>
        static AudioClip MakeStepGravel(string name, System.Random rng)
        {
            int n = (int)(0.34f * Rate);
            var d = new float[n];
            int toe = (int)((0.06f + rng.NextDouble() * 0.03f) * Rate);
            foreach (var (at, cnt, amp) in new[] { (0, 12, 1f), (toe, 9, 0.7f) })
                for (int g = 0; g < cnt; g++)
                {
                    int s = at + (int)(Mathf.Pow((float)rng.NextDouble(), 1.8f) * 0.12f * Rate);
                    Grain(d, rng, s, 250 + rng.Next(900), (0.3f + (float)rng.NextDouble() * 0.5f) * amp, 0.1f + (float)rng.NextDouble() * 0.28f);
                }
            Thump(d, 0, 72f + (float)rng.NextDouble() * 20f, 0.035f, 0.35f);
            Smooth(d, 0.6f);
            Normalize(d, 0.75f);
            return Clip(name, d);
        }

        /// <summary>Footstep on concrete: a dull heel thump and a short rubber scuff.</summary>
        static AudioClip MakeStepHard(string name, System.Random rng)
        {
            int n = (int)(0.22f * Rate);
            var d = new float[n];
            Thump(d, 0, 95f + (float)rng.NextDouble() * 25f, 0.03f, 0.9f);
            int toe = (int)((0.05f + rng.NextDouble() * 0.02f) * Rate);
            Thump(d, toe, 140f, 0.02f, 0.35f);
            float y = 0, prev = 0;
            for (int i = 0; i < (int)(0.05f * Rate) && i < n; i++)
            {
                float x = (float)(rng.NextDouble() * 2 - 1);
                y += 0.35f * (x - y);
                float hp = y - prev; prev = y;                                 // scuff: brighter noise
                d[i] += hp * 0.5f * Mathf.Exp(-i / (0.012f * Rate)) * Mathf.Min(1f, i / 60f);
            }
            Smooth(d, 0.5f);
            Normalize(d, 0.6f);
            return Clip(name, d);
        }

        /// <summary>Footstep on steel grating: thump plus a few inharmonic plate modes ringing out.</summary>
        static AudioClip MakeStepMetal(string name, System.Random rng, int v)
        {
            int n = (int)(0.5f * Rate);
            var d = new float[n];
            Thump(d, 0, 110f + v * 9f, 0.025f, 0.6f);
            float[] modes = { 410f, 1130f, 1720f, 2650f };
            for (int m = 0; m < modes.Length; m++)
            {
                float f = modes[m] * (0.94f + (float)rng.NextDouble() * 0.12f);
                float decay = 6f + m * 5f;
                float amp = 0.22f / (1 + m * 0.6f);
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    d[i] += Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-t * decay) * Mathf.Min(1f, t / 0.002f) * amp;
                }
            }
            Grain(d, rng, 0, 400, 0.3f, 0.4f);
            Normalize(d, 0.55f);
            return Clip(name, d);
        }

        /// <summary>Landing after a jump/fall: heavy gravel crunch with a deep thump.</summary>
        static AudioClip MakeLand(string name, System.Random rng)
        {
            int n = (int)(0.45f * Rate);
            var d = new float[n];
            for (int g = 0; g < 30; g++)
                Grain(d, rng, (int)(Mathf.Pow((float)rng.NextDouble(), 2.2f) * 0.2f * Rate), 300 + rng.Next(1400), 0.3f + (float)rng.NextDouble() * 0.5f, 0.1f + (float)rng.NextDouble() * 0.25f);
            Thump(d, 0, 58f, 0.07f, 1.2f);
            Smooth(d, 0.6f);
            Normalize(d, 0.85f);
            return Clip(name, d);
        }

        /// <summary>Distant roof creak / thermal tick: a slow, pitch-wandering resonance or a short metallic tick.</summary>
        static AudioClip MakeCreak(string name, System.Random rng, int v)
        {
            float len = v < 2 ? 0.9f : 0.35f;
            int n = (int)(len * Rate);
            var d = new float[n];
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                if (v < 2)
                {
                    float f = 180f + v * 70f + Mathf.Sin(t * 9f) * 25f + t * 60f;      // groaning sheet
                    ph += 2 * System.Math.PI * f / Rate;
                    float env = Mathf.Sin(Mathf.PI * t / len);
                    float rough = 0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * 31f * t);
                    d[i] = (float)(System.Math.Sin(ph) + 0.4 * System.Math.Sin(ph * 2.03)) * env * env * rough;
                }
                else
                {
                    float f = 2400f + v * 600f;
                    d[i] = Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-t * 30f) * Mathf.Min(1f, t / 0.001f)
                         + Mathf.Sin(2 * Mathf.PI * f * 0.37f * t) * Mathf.Exp(-t * 14f) * 0.5f * Mathf.Min(1f, t / 0.001f);
                }
            }
            Smooth(d, 0.35f);
            Normalize(d, 0.5f);
            return Clip(name, d);
        }

        /// <summary>Soft air whoosh (shovel swing, coins flying): band-limited noise swelling up and away.</summary>
        static AudioClip MakeWhoosh(string name, System.Random rng)
        {
            int n = (int)(0.32f * Rate);
            var d = new float[n];
            float y = 0, y2 = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float x = (float)(rng.NextDouble() * 2 - 1);
                float lp = Mathf.Lerp(0.03f, 0.18f, Mathf.Sin(Mathf.PI * t));
                y += lp * (x - y);
                y2 += lp * (y - y2);
                d[i] = (y - y2) * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.7f)), 2f);
            }
            Normalize(d, 0.5f);
            return Clip(name, d);
        }

        /// <summary>Diesel engine: 28 firing pulses per second (a low knock with a rough exhaust breath), a whine above.
        /// The length is a whole number of pulses, so the loop seam falls between two strokes.</summary>
        static AudioClip MakeDiesel(string name, System.Random rng)
        {
            const int per = Rate / 28;                     // 1575 samples per stroke
            int n = per * 56;
            var d = new float[n];
            for (int k = 0; k < 56; k++)
            {
                float amp = (k % 4 == 0 ? 1f : 0.75f) * (0.85f + 0.3f * (float)rng.NextDouble());   // uneven cylinders
                int s0 = k * per + rng.Next(40);
                Thump(d, s0, 70f + (float)rng.NextDouble() * 8f, 0.018f, amp);
                Grain(d, rng, s0, 700, 0.35f * amp, 0.08f);
            }
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                d[i] += Mathf.Sin(2 * Mathf.PI * 112f * t) * 0.05f + Mathf.Sin(2 * Mathf.PI * 840f * t) * 0.012f;   // turbo whine
            }
            Smooth(d, 0.35f);
            Normalize(d, 0.7f);
            return LoopClip(name, d);
        }

        /// <summary>Electric servo + gearbox: a hum with harmonics, a faint gear whine and a little air.</summary>
        static AudioClip MakeServo(string name, System.Random rng)
        {
            int n = Rate * 2;
            var d = new float[n];
            float y = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float x = (float)(rng.NextDouble() * 2 - 1);
                y += 0.05f * (x - y);
                float wob = 1f + 0.04f * Mathf.Sin(2 * Mathf.PI * 3f * t);
                d[i] = (Mathf.Sin(2 * Mathf.PI * 150f * t) * 0.5f + Mathf.Sin(2 * Mathf.PI * 300f * t) * 0.22f
                        + Mathf.Sin(2 * Mathf.PI * 450f * t) * 0.08f + Mathf.Sin(2 * Mathf.PI * 1350f * t) * 0.035f) * wob + y * 1.5f;
            }
            Normalize(d, 0.6f);
            return LoopClip(name, d);
        }

        static void Thump(float[] d, int start, float f, float decay, float amp)
        {
            for (int i = 0; start + i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float e = Mathf.Exp(-t / decay);
                if (e < 0.001f) break;
                float pitchDrop = f * (1f + 0.6f * Mathf.Exp(-t / 0.01f));
                d[start + i] += Mathf.Sin(2 * Mathf.PI * pitchDrop * t) * e * Mathf.Min(1f, t / 0.002f) * amp;
            }
        }

        /// <summary>One-pole low-pass over the whole clip: takes the digital fizz off synthetic noise.</summary>
        static void Smooth(float[] d, float k)
        {
            float y = 0;
            for (int i = 0; i < d.Length; i++) { y += k * (d[i] - y); d[i] = y; }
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
