using UnityEngine;

namespace CozyMowRanch
{
    /// <summary>
    /// Smooth 3-tier (Low/Med/High, saved in PlayerPrefs) horizontal-width-adaptive 9:16 isometric camera:
    /// - Low: 11.5m width @ 46 deg pitch
    /// - Med (Default): 14.5m width @ 49 deg pitch
    /// - High: 18.0m width @ 52 deg pitch
    /// Riding mower adds +2.0m visible width smoothly.
    /// Zero X-axis wobble: removes X velocity look-ahead, applies 0.6m X deadzone, fixed +0.8m north bias,
    /// and SmoothDamp (0.22s) in LateUpdate.
    /// </summary>
    public class CozyCameraFollow : MonoBehaviour
    {
        private const string PrefKeyZoomTier = "CozyMow_CamZoomTier";

        private static readonly float[] TierWidths = { 11.5f, 14.5f, 18.0f };
        private static readonly float[] TierPitches = { 48f, 50f, 52f };
        private static readonly string[] TierLabels = { "低", "中", "高" };

        [SerializeField] private Transform target;
        [SerializeField] private float fixedFov = 36f;
        [SerializeField] private float mowerExtraWidth = 2.0f;
        [SerializeField] private float northStaticBiasZ = 0.8f;
        [SerializeField] private float xDeadzone = 0.6f;
        [SerializeField] private float smoothTime = 0.22f;
        [SerializeField] private float minFocusX = -13.0f;
        [SerializeField] private float maxFocusX = 13.0f;
        [Tooltip("Scheme B south camera bound (-32.0m gives full sidewalk & street visibility above the 4-card bottom bar).")]
        [SerializeField] private float minFocusZ = -32.0f;
        [SerializeField] private float maxFocusZ = 26.5f;

        private Camera _cam;
        private int _zoomTier = 1; // Default: Medium (14.5m @ 49 deg)
        private float _curVisibleWidth = 14.5f;
        private float _curPitchDeg = 49f;
        private float _trackedX;
        private bool _hasTrackedX;
        private Vector3 _camVel;
        private Vector3 _lookFocus;
        private Vector3 _lookVel;

        private bool _hasPeek;
        private Vector3 _peekWorldPos;
        private float _peekRemaining;

        private bool _bottomSheetOpen;
        private bool _hasSheetFocus;
        private Vector3 _sheetFocusPos;

        // Micro-shake trauma (0..1) + mowing flow gentle zoom breath (0 GC)
        private float _trauma;
        private float _shakeClock;
        private float _flowIntensity;

        public int ZoomTier => _zoomTier;
        public bool IsWideMode => _zoomTier == 2;
        public string GetZoomTierLabel() => TierLabels[Mathf.Clamp(_zoomTier, 0, TierLabels.Length - 1)];

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam != null) _cam.fieldOfView = fixedFov;

            _zoomTier = Mathf.Clamp(PlayerPrefs.GetInt(PrefKeyZoomTier, 1), 0, 2);
            _curVisibleWidth = TierWidths[_zoomTier];
            _curPitchDeg = TierPitches[_zoomTier];
        }

        public void SetTarget(Transform followTarget)
        {
            target = followTarget;
            if (target != null)
            {
                _trackedX = target.position.x;
                _hasTrackedX = true;
                _lookFocus = target.position + new Vector3(0f, 0f, northStaticBiasZ);
            }
        }

        public void SetZoomTier(int tier)
        {
            _zoomTier = Mathf.Clamp(tier, 0, 2);
            PlayerPrefs.SetInt(PrefKeyZoomTier, _zoomTier);
            PlayerPrefs.Save();
        }

        public int CycleZoom()
        {
            SetZoomTier((_zoomTier + 1) % 3);
            return _zoomTier;
        }

        public void PeekAt(Vector3 worldPos, float durationSec = 2.0f)
        {
            _hasPeek = true;
            _peekWorldPos = worldPos;
            _peekRemaining = durationSec;
        }

        public void CancelPeek()
        {
            _hasPeek = false;
            _peekRemaining = 0f;
        }

        public void SetBottomSheetFocus(bool open, Vector3 focusWorldPos, bool useCustomFocus)
        {
            _bottomSheetOpen = open;
            _hasSheetFocus = open && useCustomFocus;
            _sheetFocusPos = focusWorldPos;
        }

        /// <summary>Adds punchy damped screen micro-shake (0..1) without disrupting portrait readability.</summary>
        public void AddTrauma(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + Mathf.Max(0f, amount));
        }

        /// <summary>Smoothly widens camera slightly (+0.55m max) during high-flow continuous mowing streaks.</summary>
        public void SetMowFlowIntensity(float flow01)
        {
            _flowIntensity = Mathf.Clamp01(flow01);
        }

        private void LateUpdate()
        {
            if (target == null) return;
            if (_cam == null) _cam = GetComponent<Camera>();
            if (_cam != null && Mathf.Abs(_cam.fieldOfView - fixedFov) > 0.05f)
                _cam.fieldOfView = fixedFov;

            float dt = Time.deltaTime;
            var gm = RanchGameManager.Instance;
            bool inMower = gm != null && gm.PlayerInMower;
            bool inShop = gm != null && gm.IsPlayerInShopZone;

            // Plan D Dynamic Camera:
            // - Entering grass meadow (mowing): smoothly zoom OUT +12% (~+1.8m..+2.2m) for sweeping mowing satisfaction
            // - Entering retail shop (stocking/cashier): smoothly zoom IN -10% for intimate cozy shelf/customer detail
            float zoneMult = inMower ? 1.13f : (inShop ? 0.90f : 1.0f);
            float flowExtra = inMower ? (_flowIntensity * 0.55f) : 0f;
            float desiredWidth = TierWidths[_zoomTier] * zoneMult + flowExtra;
            float desiredPitch = TierPitches[_zoomTier] + (inMower ? 1.5f : (inShop ? -1.5f : 0f));
            _curVisibleWidth = Mathf.Lerp(_curVisibleWidth, desiredWidth, Mathf.Clamp01(4.5f * dt));
            _curPitchDeg = Mathf.Lerp(_curPitchDeg, desiredPitch, Mathf.Clamp01(4.5f * dt));

            // Soft 0.6m X-axis deadzone eliminates side-to-side wobble when turning around while mowing!
            Vector3 curPos = target.position;
            if (!_hasTrackedX)
            {
                _trackedX = curPos.x;
                _hasTrackedX = true;
            }
            float dx = curPos.x - _trackedX;
            if (Mathf.Abs(dx) > xDeadzone)
            {
                _trackedX = curPos.x - Mathf.Sign(dx) * xDeadzone;
            }

            Vector3 desiredFocus = new Vector3(_trackedX, 0f, curPos.z + northStaticBiasZ);
            if (_hasPeek)
            {
                _peekRemaining -= dt;
                if (_peekRemaining <= 0f) _hasPeek = false;
                else desiredFocus = new Vector3(_peekWorldPos.x, 0f, _peekWorldPos.z);
            }
            else if (_bottomSheetOpen)
            {
                Vector3 basePos = _hasSheetFocus ? _sheetFocusPos : curPos;
                desiredFocus = new Vector3(basePos.x, 0f, basePos.z - 3.2f);
            }

            desiredFocus.x = Mathf.Clamp(desiredFocus.x, minFocusX, maxFocusX);
            desiredFocus.z = Mathf.Clamp(desiredFocus.z, minFocusZ, maxFocusZ);

            // SmoothDamp both focus and camera position (0.22s smoothTime) for silky wobble-free motion
            _lookFocus = Vector3.SmoothDamp(_lookFocus, desiredFocus, ref _lookVel, smoothTime);

            float fovRad = (_cam != null ? _cam.fieldOfView : fixedFov) * 0.5f * Mathf.Deg2Rad;
            float aspect = _cam != null ? Mathf.Max(0.35f, _cam.aspect) : (9f / 16f);
            float dist = (_curVisibleWidth * 0.5f) / (Mathf.Tan(fovRad) * aspect);
            dist = Mathf.Clamp(dist, 12f, 60f);

            float pitchRad = _curPitchDeg * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(0f, dist * Mathf.Sin(pitchRad), -dist * Mathf.Cos(pitchRad));
            Vector3 desiredCamPos = _lookFocus + offset;

            transform.position = Vector3.SmoothDamp(transform.position, desiredCamPos, ref _camVel, smoothTime);
            transform.LookAt(_lookFocus + new Vector3(0f, 0.4f, 0f));

            // Apply high-frequency damped micro-shake purely as a post-LookAt screen-plane nudge
            if (_trauma > 0.001f)
            {
                _shakeClock += dt * 42f;
                float shake = _trauma * _trauma;
                float amp = shake * 0.22f;
                float ox = Mathf.Sin(_shakeClock * 1.17f) * amp;
                float oy = Mathf.Cos(_shakeClock * 1.63f) * amp * 0.85f;
                transform.position += transform.right * ox + transform.up * oy;
                _trauma = Mathf.Max(0f, _trauma - dt * 3.8f);
            }
        }
    }
}
