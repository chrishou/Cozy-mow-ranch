using UnityEngine;

namespace CozyMowRanch
{
    /// <summary>
    /// Lightweight atmosphere & hearth-fire controller (zero GC, zero Point Lights, zero [MenuItem]).
    /// Drives:
    /// 1) Camera-following ambient particles (<= 40 total active particles!):
    ///    - Day: warm-gold dust motes (max 15) + occasional cream/amber butterflies (max 3)
    ///    - Dusk/Night: warm-yellow flickering fireflies (max 28)
    /// 2) Workshop breathing orange hearth fire quads (Blacksmith, Bakery, BrickKiln, IronSmelter).
    /// </summary>
    public class RanchAtmosphereFx : MonoBehaviour
    {
        public static RanchAtmosphereFx Instance { get; private set; }

        [Header("Camera-following Ambient Pool (Total Active <= 40)")]
        public ParticleSystem dayDustPs;
        public ParticleSystem dayButterflyPs;
        public ParticleSystem nightFireflyPs;

        [Header("Breathing Hearth Fire Quads")]
        public Transform[] hearthGlows;
        private Vector3[] _hearthBaseScales;

        [Header("Workshops Smoke & Water Splash Systems")]
        public ParticleSystem[] workshopSmokeSystems;
        public ParticleSystem[] waterSplashSystems;

        private Transform _followCam;
        private float _curHour = 12f;
        private float _duskAlpha;
        private float _nightAlpha;

        private void Awake()
        {
            Instance = this;
            CacheHearthScales();
        }

        private void OnEnable()
        {
            Instance = this;
        }

        private void CacheHearthScales()
        {
            if (hearthGlows == null) return;
            _hearthBaseScales = new Vector3[hearthGlows.Length];
            for (int i = 0; i < hearthGlows.Length; i++)
                _hearthBaseScales[i] = hearthGlows[i] != null ? hearthGlows[i].localScale : Vector3.one;
        }

        public static void SyncGlobalTimeOfDay(float hour, float duskAlpha, float nightAlpha)
        {
            if (Instance != null)
                Instance.ApplyTimeOfDay(hour, duskAlpha, nightAlpha);
        }

        public void ApplyTimeOfDay(float hour, float duskAlpha, float nightAlpha)
        {
            _curHour = hour;
            _duskAlpha = Mathf.Clamp01(duskAlpha);
            _nightAlpha = Mathf.Clamp01(nightAlpha);

            float fireflyWeight = Mathf.Clamp01(Mathf.Max((_duskAlpha - 0.35f) * 1.4f, _nightAlpha));
            float dayWeight = 1f - fireflyWeight;

            if (dayDustPs != null)
            {
                var em = dayDustPs.emission;
                em.rateOverTime = 4.2f * dayWeight;
            }
            if (dayButterflyPs != null)
            {
                var em = dayButterflyPs.emission;
                em.rateOverTime = 0.65f * dayWeight;
            }
            if (nightFireflyPs != null)
            {
                var em = nightFireflyPs.emission;
                em.rateOverTime = 6.2f * fireflyWeight;
            }

            if (hearthGlows != null)
            {
                float hearthVis = Mathf.Clamp01(0.28f + 0.72f * Mathf.Max(_duskAlpha, _nightAlpha));
                for (int i = 0; i < hearthGlows.Length; i++)
                {
                    if (hearthGlows[i] == null) continue;
                    hearthGlows[i].gameObject.SetActive(hearthVis > 0.05f);
                }
            }
        }

        /// <summary>Deterministic preview helper used by batchmode verification captures.</summary>
        public void SyncPreviewTime(float hour, float duskAlpha, float nightAlpha, Vector3 focusCenter)
        {
            CacheHearthScales();
            transform.position = focusCenter + new Vector3(0f, 1.5f, 0f);
            ApplyTimeOfDay(hour, duskAlpha, nightAlpha);

            if (dayDustPs != null) { dayDustPs.Clear(true); if (nightAlpha < 0.35f && duskAlpha < 0.75f) dayDustPs.Simulate(3.5f, true, true); }
            if (dayButterflyPs != null) { dayButterflyPs.Clear(true); if (nightAlpha < 0.35f && duskAlpha < 0.75f) dayButterflyPs.Simulate(4.0f, true, true); }
            if (nightFireflyPs != null) { nightFireflyPs.Clear(true); if (nightAlpha >= 0.25f || duskAlpha >= 0.55f) nightFireflyPs.Simulate(4.0f, true, true); }

            if (workshopSmokeSystems != null)
                for (int i = 0; i < workshopSmokeSystems.Length; i++)
                    if (workshopSmokeSystems[i] != null) { workshopSmokeSystems[i].Clear(true); workshopSmokeSystems[i].Simulate(2.8f, true, true); }
            if (waterSplashSystems != null)
                for (int i = 0; i < waterSplashSystems.Length; i++)
                    if (waterSplashSystems[i] != null) { waterSplashSystems[i].Clear(true); waterSplashSystems[i].Simulate(1.6f, true, true); }

            UpdateHearthBreathing(1.35f);
        }

        private void LateUpdate()
        {
            if (_followCam == null && Camera.main != null)
                _followCam = Camera.main.transform;

            if (_followCam != null)
            {
                Vector3 p = _followCam.position + _followCam.forward * 14f;
                p.y = Mathf.Clamp(p.y * 0.22f + 1.2f, 1.2f, 3.8f);
                transform.position = p;
            }

            UpdateHearthBreathing(Time.time);
        }

        private void UpdateHearthBreathing(float t)
        {
            if (hearthGlows == null || _hearthBaseScales == null) return;
            float amp = 0.85f + 0.35f * Mathf.Max(_duskAlpha, _nightAlpha);
            for (int i = 0; i < hearthGlows.Length; i++)
            {
                var tr = hearthGlows[i];
                if (tr == null || !tr.gameObject.activeSelf) continue;
                float pulse = 1f + (Mathf.Sin(t * 5.2f + i * 1.9f) * 0.12f + Mathf.Sin(t * 8.7f + i * 3.1f) * 0.05f) * amp;
                tr.localScale = _hearthBaseScales[i] * pulse;
            }
        }
    }
}
