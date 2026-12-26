using UnityEngine;

namespace CozyMowRanch
{
    public enum WorkshopMachineAnimKind
    {
        BakeryOven = 0,
        LoomMachine = 1,
        CheeseMachine = 2
    }

    /// <summary>
    /// Zero-Animator / zero-rig lightweight procedural working animation driver for the 3 workshop machines
    /// (D01 BakeryOven, D02 LoomMachine, D03 CheeseMachine). Loops when isWorking==true, smoothly resets when idle.
    /// Zero GC in Update().
    /// </summary>
    public class WorkshopMachineAnimator : MonoBehaviour
    {
        [SerializeField] private WorkshopMachineAnimKind kind = WorkshopMachineAnimKind.BakeryOven;
        [SerializeField] private Transform animTarget;
        [SerializeField] private ParticleSystem steamParticles;
        [SerializeField] private Renderer ovenGlowRenderer;
        [SerializeField] private Transform rotatingSubPart; // D02 wheel/roller or D03 crank

        private bool _isWorking;
        private float _phase;
        private float _fxTimer;
        private Vector3 _basePos;
        private Vector3 _baseScale = Vector3.one;
        private Quaternion _baseRot = Quaternion.identity;
        private bool _captured;
        private MaterialPropertyBlock _glowBlock;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly Color GlowDim = new Color(0.35f, 0.16f, 0.08f, 1f);
        private static readonly Color GlowBright = new Color(1.00f, 0.56f, 0.18f, 1f);

        public void Configure(WorkshopMachineAnimKind machineKind, Transform target, ParticleSystem fx = null, Renderer glowRend = null)
        {
            kind = machineKind;
            animTarget = target != null ? target : transform;
            steamParticles = fx;
            ovenGlowRenderer = glowRend;
            CaptureBase();
        }

        private void Awake()
        {
            CaptureBase();
        }

        private void CaptureBase()
        {
            if (_captured) return;
            if (animTarget == null) animTarget = transform;
            _basePos = animTarget.localPosition;
            _baseScale = animTarget.localScale;
            _baseRot = animTarget.localRotation;
            _captured = true;
            if (steamParticles != null)
            {
                var em = steamParticles.emission;
                em.enabled = false;
            }
        }

        public void SetWorking(bool working)
        {
            if (_isWorking == working) return;
            _isWorking = working;
            if (steamParticles != null)
            {
                var em = steamParticles.emission;
                em.enabled = working;
                if (working && !steamParticles.isPlaying) steamParticles.Play();
            }
        }

        private void Update()
        {
            if (!_captured || animTarget == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0.0001f) return;

            if (!_isWorking)
            {
                float t = Mathf.Clamp01(dt * 10f);
                animTarget.localPosition = Vector3.Lerp(animTarget.localPosition, _basePos, t);
                animTarget.localScale = Vector3.Lerp(animTarget.localScale, _baseScale, t);
                animTarget.localRotation = Quaternion.Slerp(animTarget.localRotation, _baseRot, t);
                if (ovenGlowRenderer != null)
                {
                    if (_glowBlock == null) _glowBlock = new MaterialPropertyBlock();
                    _glowBlock.SetColor(BaseColorId, GlowDim);
                    ovenGlowRenderer.SetPropertyBlock(_glowBlock);
                }
                return;
            }

            if (kind == WorkshopMachineAnimKind.BakeryOven)
            {
                // D01: Q-elastic breathing squash & stretch (±18% Y, period 0.45s) + warm orange glow flicker + smoke puffs
                _phase += dt * (Mathf.PI * 2f / 0.45f);
                float s01 = 0.5f + 0.5f * Mathf.Sin(_phase);
                float sy = Mathf.Lerp(1.0f, 1.18f, s01);
                float sxz = Mathf.Lerp(1.0f, 0.91f, s01);
                animTarget.localScale = new Vector3(_baseScale.x * sxz, _baseScale.y * sy, _baseScale.z * sxz);
                if (ovenGlowRenderer != null)
                {
                    if (_glowBlock == null) _glowBlock = new MaterialPropertyBlock();
                    float flicker = 0.5f + 0.5f * Mathf.Sin(_phase * 1.7f);
                    _glowBlock.SetColor(BaseColorId, Color.Lerp(GlowDim, GlowBright, 0.45f + 0.55f * flicker));
                    ovenGlowRenderer.SetPropertyBlock(_glowBlock);
                }
                _fxTimer -= dt;
                if (_fxTimer <= 0f)
                {
                    _fxTimer = 0.55f;
                    RanchVfxController.Instance.PlayOvenSmokePuff(animTarget.position);
                }
            }
            else if (kind == WorkshopMachineAnimKind.LoomMachine)
            {
                // D02: Rhythmic tilt (±3.5 deg) + spool bounce + optional roller/wheel spin
                _phase += dt * (Mathf.PI * 2f / 0.35f);
                float s = Mathf.Sin(_phase);
                float bounce = Mathf.Abs(s) * 0.065f;
                animTarget.localPosition = new Vector3(_basePos.x, _basePos.y + bounce, _basePos.z);
                animTarget.localRotation = _baseRot * Quaternion.Euler(0f, 0f, s * 3.5f);
                if (rotatingSubPart != null) rotatingSubPart.Rotate(240f * dt, 0f, 0f, Space.Self);
            }
            else
            {
                // D03: Cheese vat rhythmic squash-and-bounce (+12% Y, period 0.40s) + optional crank spin + golden bubbles
                _phase += dt * (Mathf.PI * 2f / 0.40f);
                float s01 = 0.5f + 0.5f * Mathf.Sin(_phase);
                float sy = Mathf.Lerp(1.0f, 1.12f, s01);
                float sxz = Mathf.Lerp(1.0f, 0.94f, s01);
                animTarget.localPosition = new Vector3(_basePos.x, _basePos.y + s01 * 0.05f, _basePos.z);
                animTarget.localScale = new Vector3(_baseScale.x * sxz, _baseScale.y * sy, _baseScale.z * sxz);
                if (rotatingSubPart != null) rotatingSubPart.Rotate(0f, 200f * dt, 0f, Space.Self);
                _fxTimer -= dt;
                if (_fxTimer <= 0f)
                {
                    _fxTimer = 0.48f;
                    RanchVfxController.Instance.PlayCheeseBubble(animTarget.position);
                }
            }
        }
    }
}