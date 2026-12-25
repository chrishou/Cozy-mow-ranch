using UnityEngine;

namespace CozyMowRanch
{
    /// <summary>
    /// Lightweight zero-GC throttled haptics dispatcher for Mini-Games (WeChat / Douyin) and Mobile.
    /// Compiles cleanly across Editor, Windows Standalone, WebGL, Android, and iOS without hard SDK dependencies.
    /// </summary>
    public static class RanchHaptics
    {
        private static float _lastLightTime = -10f;
        private static float _lastMediumTime = -10f;
        private static float _lastHeavyTime = -10f;

        public static bool Enabled { get; set; } = true;

        public static void TriggerLight(float minIntervalSec = 0.16f)
        {
            if (!Enabled) return;
            float now = Time.unscaledTime;
            if (now - _lastLightTime < minIntervalSec) return;
            _lastLightTime = now;
            Dispatch("light");
        }

        public static void TriggerMedium(float minIntervalSec = 0.24f)
        {
            if (!Enabled) return;
            float now = Time.unscaledTime;
            if (now - _lastMediumTime < minIntervalSec) return;
            _lastMediumTime = now;
            _lastLightTime = now;
            Dispatch("medium");
        }

        public static void TriggerHeavy(float minIntervalSec = 0.35f)
        {
            if (!Enabled) return;
            float now = Time.unscaledTime;
            if (now - _lastHeavyTime < minIntervalSec) return;
            _lastHeavyTime = now;
            _lastMediumTime = now;
            _lastLightTime = now;
            Dispatch("heavy");
        }

        private static void Dispatch(string intensity)
        {
#if WEIXINMINIGAME && !UNITY_EDITOR
            WeChatWASM.WX.VibrateShort(new WeChatWASM.VibrateShortOption { type = intensity });
#elif DOUYINMINIGAME && !UNITY_EDITOR
            TTSDK.TT.VibrateShort(intensity);
#elif (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (intensity != "light")
            {
                Handheld.Vibrate();
            }
#endif
        }
    }
}
