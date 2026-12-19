using UnityEngine;

namespace CozyMowRanch
{
    /// <summary>
    /// Arcade-idle mower controller supporting WASD/Arrow keys (Editor)
    /// and floating touch/mouse drag joystick (Douyin / WeChat Mini-Game).
    /// </summary>
    public class MowerController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GrassFieldGrid grassField;
        [SerializeField] private Transform bladeVisual;
        [SerializeField] private ParticleSystem clippingBurst;
        [SerializeField] private Transform chassisVisual;
        [SerializeField] private Transform[] cargoBaleSlots;
        [SerializeField] private Transform guideArrow;
        [SerializeField] private Transform feedZoneTarget;

        [Header("Movement & Bounds")]
        [SerializeField] private float turnSpeed = 14f;
        [SerializeField] private Vector2 worldMin = new Vector2(-18f, -12f);
        [SerializeField] private Vector2 worldMax = new Vector2(18f, 12f);
        [SerializeField] private float joystickDeadZonePx = 12f;
        [SerializeField] private float joystickMaxRadiusPx = 90f;

        [Header("Grass Trampling (GPU Radial Bend)")]
        [SerializeField] private float trampleRadius = 1.65f;
        [SerializeField] private float fullCargoTrampleRadius = 1.95f;
        [SerializeField] private float trampleStrength = 0.85f;
        [SerializeField] private float fullCargoTrampleStrength = 1.15f;

        [Header("Flying Grass Bale FX")]
        [SerializeField] private float baleFlyDuration = 0.28f;
        [SerializeField] private float baleFlyArcHeight = 1.35f;

        private struct FlyingBale
        {
            public Transform Visual;
            public int TargetSlotIndex;
            public Vector3 StartWorldPos;
            public float Elapsed;
            public bool Active;
        }

        private static readonly int MowerPosId = Shader.PropertyToID("_MowerPos");
        private static readonly int MowerBendParamsId = Shader.PropertyToID("_MowerBendParams");

        public float MoveSpeed { get; set; } = 7.5f;
        public float BladeRadius { get; set; } = 1.45f;
        public float BladeAtk { get; set; } = 1.2f;
        public int CargoCapacity { get; set; } = 40;
        public int CurrentCargo { get; private set; }
        public bool IsCargoFull => CurrentCargo >= CargoCapacity;

        private float _mowTickTimer;
        private float _cutBounceTimer;
        private Vector3 _chassisBaseScale = Vector3.one;
        private bool _chassisScaleCached;
        private int _claimedBaleCount;
        private FlyingBale[] _flyingBales;
        private Vector3[] _baleBaseScales;
        private float[] _balePopTimers;
        private Mesh _flyingBladeMesh;
        private Material _runtimeParticleMat;
        private ParticleSystem.EmitParams _emitParams;
        private Vector3 _lastBladeWorldPos;
        private int _tickEmitCount;
        private bool _dragging;
        private Vector2 _dragOrigin;
        private Vector2 _dragDelta;

        public void BindReferences(
            GrassFieldGrid field,
            Transform blade,
            ParticleSystem burst,
            Transform chassis = null,
            Transform[] baleSlots = null,
            Transform arrow = null,
            Transform feedTarget = null)
        {
            grassField = field;
            bladeVisual = blade;
            clippingBurst = burst;
            chassisVisual = chassis;
            cargoBaleSlots = baleSlots;
            guideArrow = arrow;
            feedZoneTarget = feedTarget;
        }

        private void OnEnable()
        {
            SubscribeGrassEvents();
        }

        private void Start()
        {
            if (chassisVisual != null)
            {
                _chassisBaseScale = chassisVisual.localScale;
                _chassisScaleCached = true;
            }
            ConfigureFlyingGrassParticles();
            InitFlyingBalePool();
            ResetCargoVisualsImmediate();
            UpdateGuideArrow();
            PushTrampleUniforms();
            SubscribeGrassEvents();
        }

        private void OnDisable()
        {
            Shader.SetGlobalVector(MowerBendParamsId, Vector4.zero);
            if (grassField != null)
            {
                grassField.OnTuftDamaged -= HandleTuftDamaged;
            }
        }

        private void OnDestroy()
        {
            if (_flyingBladeMesh != null)
            {
                Destroy(_flyingBladeMesh);
                _flyingBladeMesh = null;
            }
            if (_runtimeParticleMat != null)
            {
                Destroy(_runtimeParticleMat);
                _runtimeParticleMat = null;
            }
        }

        private void SubscribeGrassEvents()
        {
            if (grassField == null) return;
            grassField.OnTuftDamaged -= HandleTuftDamaged;
            grassField.OnTuftDamaged += HandleTuftDamaged;
        }

        public int UnloadAllCargo()
        {
            int amount = CurrentCargo;
            CurrentCargo = 0;
            ResetCargoVisualsImmediate();
            return amount;
        }

        private void Update()
        {
            Vector2 moveInput = ReadCombinedInput();
            bool isMoving = moveInput.sqrMagnitude > 0.001f;

            if (isMoving)
            {
                Vector3 moveDir = new Vector3(moveInput.x, 0f, moveInput.y);
                if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

                Vector3 nextPos = transform.position + moveDir * (MoveSpeed * Time.deltaTime);
                nextPos.x = Mathf.Clamp(nextPos.x, worldMin.x, worldMax.x);
                nextPos.z = Mathf.Clamp(nextPos.z, worldMin.y, worldMax.y);
                transform.position = nextPos;

                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
            }

            if (bladeVisual != null)
            {
                float spinRate = isMoving ? 780f : 220f;
                bladeVisual.Rotate(0f, spinRate * Time.deltaTime, 0f, Space.Self);
            }

            TickMowing(Time.deltaTime);
            UpdateCutBounce(Time.deltaTime);
            UpdateFlyingBales(Time.deltaTime);
            UpdateBaleLandingPops(Time.deltaTime);
            UpdateGuideArrow();
            PushTrampleUniforms();
        }

        private void PushTrampleUniforms()
        {
            Vector3 p = transform.position;
            bool full = IsCargoFull;
            Shader.SetGlobalVector(MowerPosId, new Vector4(p.x, p.y, p.z, full ? 1f : 0f));
            Shader.SetGlobalVector(MowerBendParamsId, new Vector4(
                full ? fullCargoTrampleRadius : trampleRadius,
                full ? fullCargoTrampleStrength : trampleStrength,
                0f,
                0f));
        }

        private void TickMowing(float dt)
        {
            if (grassField == null) return;
            float interval = grassField.Config != null ? grassField.Config.mowTickInterval : 0.12f;
            _mowTickTimer -= dt;
            if (_mowTickTimer > 0f) return;
            _mowTickTimer = interval;

            if (CurrentCargo >= CargoCapacity) return;

            Vector3 bladePos = transform.position + transform.forward * 0.55f;
            _lastBladeWorldPos = bladePos;
            _tickEmitCount = 0;

            int harvested = grassField.MowCircle(bladePos, BladeRadius, BladeAtk, out _, out int hitCount);
            if (hitCount > 0)
            {
                _cutBounceTimer = 0.12f;
            }

            if (harvested > 0)
            {
                CurrentCargo = Mathf.Min(CargoCapacity, CurrentCargo + harvested);
                SpawnFlyingBalesIfNeeded(bladePos + Vector3.up * 0.25f);
            }
        }

        private void HandleTuftDamaged(Vector3 cellPos, GrassPatchType patchType, bool wasCut)
        {
            if (clippingBurst == null || _tickEmitCount >= 18) return;

            GameConfigSO cfg = grassField != null ? grassField.Config : null;
            Color tuftColor;
            if (patchType == GrassPatchType.Lavender)
            {
                tuftColor = cfg != null
                    ? Color.Lerp(cfg.lavenderBaseColor, cfg.lavenderTipColor, Random.Range(0.82f, 1.0f))
                    : new Color(0.72f, 0.42f, 0.96f, 1f);
            }
            else if (patchType == GrassPatchType.GoldenTall)
            {
                tuftColor = new Color(0.95f, 0.80f, 0.25f, 1f);
            }
            else
            {
                tuftColor = cfg != null
                    ? Color.Lerp(cfg.meadowBaseColor, cfg.meadowTipColor, Random.Range(0.82f, 1.0f))
                    : new Color(0.36f, 0.78f, 0.20f, 1f);
            }

            Vector3 outward = cellPos - _lastBladeWorldPos;
            outward.y = 0f;
            if (outward.sqrMagnitude < 0.001f)
            {
                outward = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
            }
            outward.Normalize();

            int count = wasCut ? 2 : 1;
            for (int i = 0; i < count; i++)
            {
                if (_tickEmitCount >= 18) break;
                _tickEmitCount++;

                Vector3 jitter = new Vector3(Random.Range(-0.35f, 0.35f), 0f, Random.Range(-0.35f, 0.35f));
                _emitParams.position = cellPos + new Vector3(Random.Range(-0.10f, 0.10f), 0.26f, Random.Range(-0.10f, 0.10f));
                _emitParams.velocity = (outward + jitter) * Random.Range(1.8f, 3.6f) + Vector3.up * Random.Range(3.4f, 5.2f);
                _emitParams.startSize = wasCut ? Random.Range(0.62f, 0.92f) : Random.Range(0.46f, 0.72f);
                _emitParams.startColor = tuftColor;
                _emitParams.startLifetime = Random.Range(0.42f, 0.65f);
                clippingBurst.Emit(_emitParams, 1);
            }
        }

        private void ConfigureFlyingGrassParticles()
        {
            if (clippingBurst == null) return;

            var main = clippingBurst.main;
            main.playOnAwake = false;
            main.maxParticles = 256;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.42f, 0.65f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 5.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.55f, 0.85f);
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(-0.55f, 0.55f);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationZ = new ParticleSystem.MinMaxCurve(-0.55f, 0.55f);
            main.startColor = Color.white;
            main.gravityModifier = 1.9f;

            var colorOverLifetime = clippingBurst.colorOverLifetime;
            colorOverLifetime.enabled = false;

            var rotOverLife = clippingBurst.rotationOverLifetime;
            rotOverLife.enabled = true;
            rotOverLife.separateAxes = true;
            rotOverLife.x = new ParticleSystem.MinMaxCurve(-6f, 6f);
            rotOverLife.y = new ParticleSystem.MinMaxCurve(-9f, 9f);
            rotOverLife.z = new ParticleSystem.MinMaxCurve(-6f, 6f);

            var sizeOverLife = clippingBurst.sizeOverLifetime;
            sizeOverLife.enabled = true;
            var curve = new AnimationCurve(
                new Keyframe(0f, 0.85f),
                new Keyframe(0.15f, 1.0f),
                new Keyframe(0.75f, 0.92f),
                new Keyframe(1f, 0f));
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, curve);

            var psRenderer = clippingBurst.GetComponent<ParticleSystemRenderer>();
            if (psRenderer != null)
            {
                _flyingBladeMesh = GrassInstancedRenderer.BuildFlyingBladeMesh();
                psRenderer.renderMode = ParticleSystemRenderMode.Mesh;
                psRenderer.mesh = _flyingBladeMesh;
                psRenderer.alignment = ParticleSystemRenderSpace.Local;

                Shader particleShader = Shader.Find("CozyMow/GrassParticleURP");
                if (particleShader != null &&
                    (psRenderer.sharedMaterial == null || psRenderer.sharedMaterial.shader != particleShader))
                {
                    _runtimeParticleMat = new Material(particleShader);
                    psRenderer.sharedMaterial = _runtimeParticleMat;
                }
            }
        }

        private void InitFlyingBalePool()
        {
            if (cargoBaleSlots == null || cargoBaleSlots.Length == 0) return;
            int count = cargoBaleSlots.Length;
            _flyingBales = new FlyingBale[count];
            _baleBaseScales = new Vector3[count];
            _balePopTimers = new float[count];

            Material sharedBaleMat = null;
            for (int i = 0; i < count; i++)
            {
                if (cargoBaleSlots[i] == null) continue;
                _baleBaseScales[i] = cargoBaleSlots[i].localScale;
                if (sharedBaleMat == null)
                {
                    var mr = cargoBaleSlots[i].GetComponent<MeshRenderer>();
                    if (mr != null) sharedBaleMat = mr.sharedMaterial;
                }
            }

            Vector3 baleScale = _baleBaseScales[0].sqrMagnitude > 0.0001f
                ? _baleBaseScales[0]
                : new Vector3(0.30f, 0.18f, 0.38f);

            for (int i = 0; i < count; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = $"FlyingCargoBale_{i}";
                go.transform.localScale = baleScale;
                var col = go.GetComponent<Collider>();
                if (col != null) Destroy(col);
                var mr = go.GetComponent<MeshRenderer>();
                if (mr != null && sharedBaleMat != null)
                {
                    mr.sharedMaterial = sharedBaleMat;
                }
                go.SetActive(false);

                _flyingBales[i] = new FlyingBale
                {
                    Visual = go.transform,
                    TargetSlotIndex = -1,
                    Active = false
                };
            }
        }

        private void ResetCargoVisualsImmediate()
        {
            _claimedBaleCount = 0;
            if (cargoBaleSlots != null)
            {
                for (int i = 0; i < cargoBaleSlots.Length; i++)
                {
                    if (cargoBaleSlots[i] != null)
                    {
                        cargoBaleSlots[i].gameObject.SetActive(false);
                        if (_baleBaseScales != null && i < _baleBaseScales.Length)
                        {
                            cargoBaleSlots[i].localScale = _baleBaseScales[i];
                        }
                    }
                    if (_balePopTimers != null && i < _balePopTimers.Length)
                    {
                        _balePopTimers[i] = 0f;
                    }
                }
            }

            if (_flyingBales != null)
            {
                for (int i = 0; i < _flyingBales.Length; i++)
                {
                    _flyingBales[i].Active = false;
                    if (_flyingBales[i].Visual != null)
                    {
                        _flyingBales[i].Visual.gameObject.SetActive(false);
                    }
                }
            }
        }

        private void SpawnFlyingBalesIfNeeded(Vector3 startWorldPos)
        {
            if (cargoBaleSlots == null || cargoBaleSlots.Length == 0) return;
            int totalSlots = cargoBaleSlots.Length;
            int targetCount = CurrentCargo <= 0
                ? 0
                : Mathf.Clamp(Mathf.CeilToInt(((float)CurrentCargo / Mathf.Max(1, CargoCapacity)) * totalSlots), 1, totalSlots);

            while (_claimedBaleCount < targetCount)
            {
                int slotIdx = _claimedBaleCount;
                _claimedBaleCount++;

                if (_flyingBales == null || slotIdx >= _flyingBales.Length || _flyingBales[slotIdx].Visual == null)
                {
                    if (cargoBaleSlots[slotIdx] != null)
                    {
                        cargoBaleSlots[slotIdx].gameObject.SetActive(true);
                    }
                    continue;
                }

                ref FlyingBale fb = ref _flyingBales[slotIdx];
                fb.Active = true;
                fb.TargetSlotIndex = slotIdx;
                fb.StartWorldPos = startWorldPos;
                fb.Elapsed = 0f;
                fb.Visual.position = startWorldPos;
                fb.Visual.gameObject.SetActive(true);
            }
        }

        private void UpdateFlyingBales(float dt)
        {
            if (_flyingBales == null || cargoBaleSlots == null) return;
            float duration = Mathf.Max(0.08f, baleFlyDuration);

            for (int i = 0; i < _flyingBales.Length; i++)
            {
                if (!_flyingBales[i].Active) continue;

                ref FlyingBale fb = ref _flyingBales[i];
                fb.Elapsed += dt;
                float t = Mathf.Clamp01(fb.Elapsed / duration);

                Transform targetSlot = fb.TargetSlotIndex >= 0 && fb.TargetSlotIndex < cargoBaleSlots.Length
                    ? cargoBaleSlots[fb.TargetSlotIndex]
                    : null;

                if (targetSlot == null)
                {
                    fb.Active = false;
                    if (fb.Visual != null) fb.Visual.gameObject.SetActive(false);
                    continue;
                }

                // Parabolic arc tracking the moving mower's rear cargo rack
                Vector3 endPos = targetSlot.position;
                Vector3 pos = Vector3.Lerp(fb.StartWorldPos, endPos, t);
                pos.y += Mathf.Sin(t * Mathf.PI) * baleFlyArcHeight;
                fb.Visual.position = pos;
                fb.Visual.rotation = Quaternion.Slerp(
                    Quaternion.Euler(t * 360f, t * 240f, 0f),
                    targetSlot.rotation,
                    t * t);

                if (t >= 1f)
                {
                    fb.Active = false;
                    fb.Visual.gameObject.SetActive(false);
                    targetSlot.gameObject.SetActive(true);
                    if (_balePopTimers != null && fb.TargetSlotIndex < _balePopTimers.Length)
                    {
                        _balePopTimers[fb.TargetSlotIndex] = 0.18f;
                    }
                }
            }
        }

        private void UpdateBaleLandingPops(float dt)
        {
            if (_balePopTimers == null || cargoBaleSlots == null || _baleBaseScales == null) return;
            for (int i = 0; i < _balePopTimers.Length; i++)
            {
                if (_balePopTimers[i] <= 0f) continue;
                _balePopTimers[i] -= dt;
                Transform slot = cargoBaleSlots[i];
                if (slot == null) continue;

                if (_balePopTimers[i] <= 0f)
                {
                    slot.localScale = _baleBaseScales[i];
                }
                else
                {
                    float u = 1f - (_balePopTimers[i] / 0.18f);
                    float bump = Mathf.Sin(u * Mathf.PI) * 0.35f;
                    Vector3 b = _baleBaseScales[i];
                    slot.localScale = new Vector3(b.x * (1f + bump), b.y * (1f - bump * 0.4f), b.z * (1f + bump));
                }
            }
        }

        private void UpdateCutBounce(float dt)
        {
            if (chassisVisual == null || !_chassisScaleCached) return;
            if (_cutBounceTimer > 0f)
            {
                _cutBounceTimer -= dt;
                float pulse = Mathf.Sin((_cutBounceTimer / 0.12f) * Mathf.PI) * 0.08f;
                chassisVisual.localScale = new Vector3(
                    _chassisBaseScale.x * (1f + pulse),
                    _chassisBaseScale.y * (1f - pulse * 0.7f),
                    _chassisBaseScale.z * (1f + pulse));
            }
            else if (chassisVisual.localScale != _chassisBaseScale)
            {
                chassisVisual.localScale = _chassisBaseScale;
            }
        }

        private void UpdateGuideArrow()
        {
            if (guideArrow == null || feedZoneTarget == null) return;
            bool shouldShow = CurrentCargo > 0 && (IsCargoFull || CurrentCargo >= CargoCapacity * 0.75f);
            if (guideArrow.gameObject.activeSelf != shouldShow)
            {
                guideArrow.gameObject.SetActive(shouldShow);
            }
            if (!shouldShow) return;

            Vector3 toFeed = feedZoneTarget.position - transform.position;
            toFeed.y = 0f;
            if (toFeed.sqrMagnitude > 0.25f)
            {
                guideArrow.rotation = Quaternion.LookRotation(toFeed.normalized, Vector3.up);
            }
        }

        private Vector2 ReadCombinedInput()
        {
            // 1. Keyboard input (Editor / PC)
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(h) > 0.01f || Mathf.Abs(v) > 0.01f)
            {
                return new Vector2(h, v);
            }

            // 2. Touch / Mouse floating joystick (Mobile & Mini-Game)
            if (Input.GetMouseButtonDown(0))
            {
                _dragging = true;
                _dragOrigin = Input.mousePosition;
                _dragDelta = Vector2.zero;
            }
            else if (Input.GetMouseButton(0) && _dragging)
            {
                Vector2 cur = Input.mousePosition;
                Vector2 delta = cur - _dragOrigin;
                if (delta.magnitude < joystickDeadZonePx)
                {
                    _dragDelta = Vector2.zero;
                }
                else
                {
                    _dragDelta = Vector2.ClampMagnitude(delta, joystickMaxRadiusPx) / joystickMaxRadiusPx;
                }
            }
            else if (Input.GetMouseButtonUp(0))
            {
                _dragging = false;
                _dragDelta = Vector2.zero;
            }

            return _dragDelta;
        }
    }
}
