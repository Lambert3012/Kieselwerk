using UnityEngine;

namespace KW.Presentation.Audio
{
    /// <summary>
    /// Master bus on the AudioListener: a gentle compressor that glues the mix (many coins + crunch + music never
    /// jump out) followed by a soft limiter, so the sum never clips or crackles. Runs on the audio thread.
    /// Also owns the hall reverb (a reverb zone around the listener: big steel hall, darkened highs, ~2.4 s).
    /// </summary>
    [RequireComponent(typeof(AudioListener))]
    public sealed class AudioMaster : MonoBehaviour
    {
        const float Threshold = 0.5f;     // compressor starts here (linear)
        const float Ratio = 3f;
        const float Ceiling = 0.92f;      // soft limiter ceiling
        float _env, _gain = 1f, _atk, _rel;
        int _rate;

        public static AudioMaster Attach(GameObject listener)
        {
            var m = listener.GetComponent<AudioMaster>();
            if (m == null) m = listener.AddComponent<AudioMaster>();
            return m;
        }

        void Awake()
        {
            _rate = AudioSettings.outputSampleRate;
            _atk = 1f - Mathf.Exp(-1f / (0.004f * _rate));    // 4 ms attack
            _rel = 1f - Mathf.Exp(-1f / (0.18f * _rate));     // 180 ms release
            BuildReverb();
        }

        void BuildReverb()
        {
            var go = new GameObject("HallReverb");
            go.transform.SetParent(transform, false);              // follows the listener: always inside
            var z = go.AddComponent<AudioReverbZone>();
            z.minDistance = 500f;
            z.maxDistance = 600f;
            z.reverbPreset = AudioReverbPreset.User;
            z.room = -1300;            // mB: overall wet level
            z.roomHF = -1100;          // steel + gravel soak up the highs
            z.roomLF = 0;
            z.decayTime = 2.4f;
            z.decayHFRatio = 0.5f;
            z.reflections = -1500;
            z.reflectionsDelay = 0.035f;
            z.reverb = -650;
            z.reverbDelay = 0.045f;
            z.HFReference = 5000f;
            z.LFReference = 250f;
            z.diffusion = 100f;
            z.density = 100f;
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            for (int i = 0; i < data.Length; i += channels)
            {
                float peak = 0f;
                for (int c = 0; c < channels; c++) peak = Mathf.Max(peak, Mathf.Abs(data[i + c]));
                _env += (peak > _env ? _atk : _rel) * (peak - _env);
                float target = 1f;
                if (_env > Threshold) target = (Threshold + (_env - Threshold) / Ratio) / _env;
                _gain += (target < _gain ? _atk : _rel) * (target - _gain);
                for (int c = 0; c < channels; c++)
                {
                    float x = data[i + c] * _gain;
                    float a = Mathf.Abs(x);
                    // soft knee above 0.7: rounds peaks smoothly towards the ceiling instead of clipping
                    if (a > 0.7f) x = Mathf.Sign(x) * (0.7f + (Ceiling - 0.7f) * (float)System.Math.Tanh((a - 0.7f) / (Ceiling - 0.7f)));
                    data[i + c] = x;
                }
            }
        }
    }
}
