using UnityEngine;

namespace CozyMowRanch
{
    /// <summary>
    /// Zero-GC locomotion animator driver for Meshy humanoid characters (player, helpers, shoppers).
    /// Drives Animator float "Speed" (Idle / Walk / Run) when an AnimatorController is bound,
    /// with a safe child-only procedural bounce fallback that NEVER overwrites root XZ position or yaw!
    /// </summary>
    public class CozyMeshyPlayerMotion : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");

        private Animator _animator;
        private Transform _animChild;
        private Vector3 _childBaseLocalPos;
        private Quaternion _childBaseLocalRot;
        private Vector3 _lastRootPos;
        private float _smoothedSpeed;
        private float _walkPhase;
        private bool _initialized;

        private void OnEnable()
        {
            _animator = GetComponentInChildren<Animator>(true);
            _animChild = transform.Find("Model");
            if (_animChild == null && transform.childCount > 0)
            {
                for (int i = 0; i < transform.childCount; i++)
                {
                    Transform ch = transform.GetChild(i);
                    if (!ch.name.Contains("BlobShadow")) { _animChild = ch; break; }
                }
            }
            if (_animChild != null)
            {
                _childBaseLocalPos = _animChild.localPosition;
                _childBaseLocalRot = _animChild.localRotation;
            }
            _lastRootPos = transform.position;
            _smoothedSpeed = 0f;
            _initialized = true;
            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                _animator.applyRootMotion = false;
                _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                _animator.SetFloat(SpeedHash, 0f);
            }
        }

        private void LateUpdate()
        {
            if (!_initialized) return;
            float dt = Time.deltaTime;
            if (dt <= 0.0001f) return;

            Vector3 curPos = transform.position;
            float dx = curPos.x - _lastRootPos.x;
            float dz = curPos.z - _lastRootPos.z;
            float rawSpeed = Mathf.Sqrt(dx * dx + dz * dz) / dt;
            _lastRootPos = curPos;

            // Clamp teleport spikes and smooth for crisp Idle/Walk/Run transitions
            if (rawSpeed > 25f) rawSpeed = 0f;
            _smoothedSpeed = Mathf.Lerp(_smoothedSpeed, rawSpeed, Mathf.Clamp01(dt * 14f));

            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                _animator.SetFloat(SpeedHash, _smoothedSpeed);
                return;
            }

            // Safe fallback procedural bounce strictly on child visual mesh (NEVER modifies root X/Z/Yaw!)
            if (_animChild == null) return;
            if (_smoothedSpeed > 0.25f)
            {
                _walkPhase += dt * Mathf.Clamp(_smoothedSpeed * 2.4f, 8f, 15f);
                float hop = Mathf.Abs(Mathf.Sin(_walkPhase)) * 0.09f;
                float roll = Mathf.Sin(_walkPhase) * 5.5f;
                _animChild.localPosition = new Vector3(_childBaseLocalPos.x, _childBaseLocalPos.y + hop, _childBaseLocalPos.z);
                _animChild.localRotation = _childBaseLocalRot * Quaternion.Euler(4f, 0f, roll);
            }
            else
            {
                _animChild.localPosition = Vector3.Lerp(_animChild.localPosition, _childBaseLocalPos, Mathf.Clamp01(dt * 10f));
                _animChild.localRotation = Quaternion.Slerp(_animChild.localRotation, _childBaseLocalRot, Mathf.Clamp01(dt * 12f));
            }
        }
    }
}
