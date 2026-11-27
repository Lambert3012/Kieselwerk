using UnityEngine;

namespace KW.Presentation.Audio
{
    /// <summary>
    /// Automated runs (batch mode, tests, evidence captures) must never make noise on the user's speakers.
    /// Runs before the first scene loads; also honours the KW_MUTE=1 environment variable set by tools/unity.ps1.
    /// </summary>
    public static class BatchMute
    {
        public static bool Active { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            Active = Application.isBatchMode || System.Environment.GetEnvironmentVariable("KW_MUTE") == "1";
            if (!Active) return;
            AudioListener.volume = 0f;
            AudioListener.pause = true;
            Debug.Log("[KW] audio muted (batch/test run)");
        }

        /// <summary>Re-applies the mute (call after anything that might touch the listener volume).</summary>
        public static void Enforce()
        {
            if (!Active) return;
            AudioListener.volume = 0f;
            AudioListener.pause = true;
        }
    }
}
