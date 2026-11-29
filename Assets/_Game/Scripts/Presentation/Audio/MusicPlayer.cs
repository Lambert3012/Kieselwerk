using UnityEngine;

namespace KW.Presentation.Audio
{
    /// <summary>
    /// Calm generative background music, synthesised at start (no audio files, no licences): warm pads over the
    /// progression Cmaj7 - Am7 - Fmaj7 - G6 (8 s each, overlapping) and soft marimba notes from the C major
    /// pentatonic scale, mostly chord tones. Players of the reference games praise "calm sound, good music".
    /// Volume follows the ambience slider; automated runs stay silent.
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        const int Rate = 44100;
        const float ChordSeconds = 8f;
        static readonly float[][] Chords =
        {
            new[] { 130.81f, 164.81f, 196.00f, 246.94f },   // Cmaj7
            new[] { 110.00f, 130.81f, 164.81f, 196.00f },   // Am7
            new[] { 87.31f, 130.81f, 174.61f, 220.00f, 329.63f }, // Fmaj7
            new[] { 98.00f, 146.83f, 196.00f, 246.94f, 329.63f }, // G6
        };
        static readonly float[] Pentatonic = { 261.63f, 293.66f, 329.63f, 392.00f, 440.00f, 523.25f, 587.33f, 659.25f, 783.99f, 880.00f };

        AudioClip[] _pads;
        AudioClip[] _notes;
        AudioSource[] _padSources, _noteSources;
        int _chord, _padNext, _noteNext;
        float _chordT, _noteT;
        System.Random _rng = new System.Random(11);
        public float Volume = 0.55f;
        SoundKit _kit;

        public static MusicPlayer Create(Transform parent, SoundKit kit)
        {
            var go = new GameObject("Music");
            go.transform.SetParent(parent, false);
            var m = go.AddComponent<MusicPlayer>();
            m._kit = kit;
            m.Build();
            return m;
        }

        void Build()
        {
            _pads = new AudioClip[Chords.Length];
            for (int i = 0; i < Chords.Length; i++) _pads[i] = Pad("pad" + i, Chords[i], ChordSeconds + 4f);
            _notes = new AudioClip[Pentatonic.Length];
            for (int i = 0; i < Pentatonic.Length; i++) _notes[i] = Marimba("mar" + i, Pentatonic[i]);
            _padSources = new AudioSource[3];
            for (int i = 0; i < _padSources.Length; i++) _padSources[i] = Source();
            _noteSources = new AudioSource[6];
            for (int i = 0; i < _noteSources.Length; i++) _noteSources[i] = Source();
            _chordT = 0.01f;
        }

        AudioSource Source()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0;
            s.reverbZoneMix = 0.12f;   // a breath of the hall, the music stays in front
            return s;
        }

        float Level => Volume * (_kit != null ? _kit.Ambience * Mathf.Lerp(0.55f, 1f, _kit.Duck) : 0.7f);

        void Update()
        {
            if (BatchMute.Active) return;
            float dt = Time.unscaledDeltaTime;
            _chordT -= dt;
            if (_chordT <= 0)
            {
                _chordT = ChordSeconds;
                var s = _padSources[_padNext++ % _padSources.Length];
                s.clip = _pads[_chord];
                s.volume = 0.32f * Level;
                s.Play();
                _chord = (_chord + 1) % Chords.Length;
            }
            _noteT -= dt;
            if (_noteT <= 0)
            {
                // gentle, irregular rhythm; sometimes a little two-note figure
                _noteT = 0.6f + (float)_rng.NextDouble() * 1.8f;
                PlayNote(0f);
                if (_rng.NextDouble() < 0.25) PlayNote(0.3f);
            }
            foreach (var s in _padSources) if (s.isPlaying) s.volume = Mathf.Lerp(s.volume, 0.32f * Level, dt * 2f);
        }

        void PlayNote(float delay)
        {
            int chordIdx = (_chord + Chords.Length - 1) % Chords.Length;   // the chord that is sounding now
            int idx;
            int tries = 0;
            do
            {
                idx = _rng.Next(_notes.Length);
                if (IsChordTone(Pentatonic[idx], Chords[chordIdx]) || _rng.NextDouble() < 0.25) break;
            } while (++tries < 6);
            var s = _noteSources[_noteNext++ % _noteSources.Length];
            s.clip = _notes[idx];
            s.volume = (0.12f + (float)_rng.NextDouble() * 0.08f) * Level;
            if (delay > 0) s.PlayDelayed(delay); else s.Play();
        }

        static bool IsChordTone(float f, float[] chord)
        {
            foreach (var c in chord)
            {
                float r = f / c;
                while (r > 1.99f) r *= 0.5f;
                if (Mathf.Abs(r - 1f) < 0.02f) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ synthesis
        /// <summary>Warm pad: per chord tone three slightly detuned sines + a soft octave, slow attack and release.</summary>
        static AudioClip Pad(string name, float[] freqs, float len)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            float attack = 2.2f, release = 3.5f;
            foreach (var f in freqs)
            {
                double p1 = 0, p2 = 0, p3 = 0, p4 = 0;
                double w1 = 2 * Mathf.PI * f / Rate, w2 = 2 * Mathf.PI * f * 1.004 / Rate, w3 = 2 * Mathf.PI * f * 0.996 / Rate, w4 = 2 * Mathf.PI * f * 2.001 / Rate;
                for (int i = 0; i < n; i++)
                {
                    p1 += w1; p2 += w2; p3 += w3; p4 += w4;
                    d[i] += (float)(System.Math.Sin(p1) + 0.7 * System.Math.Sin(p2) + 0.7 * System.Math.Sin(p3) + 0.18 * System.Math.Sin(p4));
                }
            }
            float norm = 0.11f / freqs.Length;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t / attack) * Mathf.Clamp01((len - t) / release);
                float slow = 0.85f + 0.15f * Mathf.Sin(t * 0.7f);   // a slow swell
                d[i] *= norm * env * env * slow;
            }
            var c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        /// <summary>Soft marimba: fundamental + 4th partial with a fast decay, rounded attack.</summary>
        static AudioClip Marimba(string name, float f)
        {
            float len = 1.6f;
            int n = (int)(len * Rate);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float att = Mathf.Clamp01(t / 0.004f);
                float body = Mathf.Exp(-t * 3.2f), click = Mathf.Exp(-t * 18f);
                d[i] = att * (0.6f * body * Mathf.Sin(2 * Mathf.PI * f * t) + 0.22f * click * Mathf.Sin(2 * Mathf.PI * f * 3.98f * t)
                              + 0.12f * body * Mathf.Sin(2 * Mathf.PI * f * 2f * t));
            }
            var c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }
    }
}
