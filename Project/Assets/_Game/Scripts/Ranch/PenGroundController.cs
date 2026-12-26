using System.Collections;
using UnityEngine;

namespace CozyRanch
{
    public enum AnimalPenType { Chicken, Sheep, Cow }

    public class PenGroundController : MonoBehaviour
    {
        [SerializeField] private Renderer groundRenderer;

        private static readonly int ChickenRectId = Shader.PropertyToID("_ChickenRect");
        private static readonly int SheepRectId   = Shader.PropertyToID("_SheepRect");
        private static readonly int CowRectId     = Shader.PropertyToID("_CowRect");

        private Material _sharedMat;
        private readonly Coroutine[] _expandRoutines = new Coroutine[3];

        private void Awake()
        {
            EnsureSharedMat();
        }

        private void EnsureSharedMat()
        {
            if (groundRenderer == null)
                groundRenderer = GetComponent<Renderer>();
            if (groundRenderer != null)
                _sharedMat = groundRenderer.sharedMaterial;
        }

        /// <summary>
        /// 东侧边界 eastFixedX 锁死紧贴中央主路，随 width 增大自动向西（-X）扩建
        /// </summary>
        public void SetPenBoundsImmediate(AnimalPenType type, float eastFixedX, float centerZ, float width, float height)
        {
            StopExpansion(type);
            EnsureSharedMat();
            if (_sharedMat == null) return;
            Vector4 rect = new Vector4(eastFixedX - width * 0.5f, centerZ, width * 0.5f, height * 0.5f);
            _sharedMat.SetVector(GetPropertyId(type), rect);
#if UNITY_EDITOR
            if (!Application.isPlaying)
                UnityEditor.EditorUtility.SetDirty(_sharedMat);
#endif
        }

        /// <summary>
        /// V10 直接按世界坐标矩形 (centerX, centerZ, halfWidth, halfHeight) 同步围栏泥地区域；传 Vector4.zero 可清除旧泥地。
        /// </summary>
        public void SetPenRectImmediate(AnimalPenType type, Vector4 rect)
        {
            StopExpansion(type);
            EnsureSharedMat();
            if (_sharedMat == null) return;
            _sharedMat.SetVector(GetPropertyId(type), rect);
#if UNITY_EDITOR
            if (!Application.isPlaying)
                UnityEditor.EditorUtility.SetDirty(_sharedMat);
#endif
        }

        public void AnimatePenExpand(AnimalPenType type, float eastFixedX, float centerZ, float targetWidth, float targetHeight, float duration = 0.35f)
        {
            StopExpansion(type);
            EnsureSharedMat();
            if (_sharedMat == null || !isActiveAndEnabled) return;
            int index = (int)type;
            _expandRoutines[index] = StartCoroutine(CoExpand(type, eastFixedX, centerZ, targetWidth, targetHeight, duration));
        }

        private void StopExpansion(AnimalPenType type)
        {
            int index = (int)type;
            if (index < 0 || index >= _expandRoutines.Length || _expandRoutines[index] == null) return;
            StopCoroutine(_expandRoutines[index]);
            _expandRoutines[index] = null;
        }

        private IEnumerator CoExpand(AnimalPenType type, float eastFixedX, float centerZ, float targetW, float targetH, float duration)
        {
            int propId = GetPropertyId(type);
            Vector4 startRect = _sharedMat.GetVector(propId);
            Vector4 endRect = new Vector4(eastFixedX - targetW * 0.5f, centerZ, targetW * 0.5f, targetH * 0.5f);
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / duration), 3f); // EaseOutCubic
                _sharedMat.SetVector(propId, Vector4.Lerp(startRect, endRect, k));
                yield return null;
            }
            _sharedMat.SetVector(propId, endRect);
            _expandRoutines[(int)type] = null;
        }

        private static int GetPropertyId(AnimalPenType type) => type switch
        {
            AnimalPenType.Chicken => ChickenRectId,
            AnimalPenType.Sheep   => SheepRectId,
            _                     => CowRectId
        };
    }
}
