using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CozyMowRanch
{
    /// <summary>
    /// 通用果冻按压反馈：按下立即缩至 pressScale(0.92x)，松手 0.12s 弹性回弹。
    /// 挂到任意可点 UGUI 元素根节点（与 Button 共存，只负责视觉缩放）。
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class JellyButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public float pressScale = 0.92f;
        public float reboundSec = 0.12f;

        RectTransform _rt;
        Vector3 _baseScale;
        Coroutine _rebound;

        void Awake()
        {
            _rt = (RectTransform)transform;
            _baseScale = _rt.localScale;
        }

        void OnEnable()
        {
            _rt.localScale = _baseScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_rebound != null) { StopCoroutine(_rebound); _rebound = null; }
            _rt.localScale = _baseScale * pressScale;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _rebound = StartCoroutine(CoRebound());
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_rebound == null) _rebound = StartCoroutine(CoRebound());
        }

        IEnumerator CoRebound()
        {
            float t = 0f;
            Vector3 from = _rt.localScale;
            while (t < reboundSec)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / reboundSec);
                // 轻微过冲回弹
                float ease = 1f + 2.2f * (k - 1f) * (k - 1f) * (k - 1f) + 1.2f * (k - 1f) * (k - 1f);
                _rt.localScale = Vector3.LerpUnclamped(from, _baseScale, ease);
                yield return null;
            }
            _rt.localScale = _baseScale;
            _rebound = null;
        }
    }
}
