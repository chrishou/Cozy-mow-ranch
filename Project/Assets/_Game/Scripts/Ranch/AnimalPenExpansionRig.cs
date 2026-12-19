using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CozyMowRanch;

namespace CozyRanch
{
    /// <summary>
    /// Controls East-anchored Westward LV.1 -> LV.3 expansion for Chicken/Sheep/Cow pens,
    /// keeping East fence, primary feed trough, and road feed pad coordinates 100% locked.
    /// </summary>
    public class AnimalPenExpansionRig : MonoBehaviour
    {
        public AnimalPenType penType;
        public float eastFixedX = -0.45f;
        public float centerZ = 5.10f;
        [Range(1, 3)] public int currentLevel = 1;

        public PenGroundController groundController;
        public GameObject lv1FenceGroup;
        public GameObject lv2FenceGroup;
        public GameObject lv3FenceGroup;
        public GameObject lv2PropsGroup;
        public GameObject lv3PropsGroup;

        private struct MovingPart
        {
            public Transform transform;
            public Vector3 targetPosition;
        }

        private Coroutine _expandAnimation;
        private MovingPart[] _movingParts = new MovingPart[0];
        private Transform[] _popTransforms = new Transform[0];
        private Vector3[] _popScales = new Vector3[0];

        public void GetSafeWorldBounds(float margin, out float minX, out float maxX, out float minZ, out float maxZ)
        {
            GetLevelDimensions(currentLevel, out float w, out float h);
            minX = (eastFixedX - w) + margin;
            maxX = eastFixedX - margin;
            minZ = (centerZ - h * 0.5f) + margin;
            maxZ = (centerZ + h * 0.5f) - margin;
        }

        public static void GetLevelDimensions(int level, out float width, out float height)
        {
            RanchGameplayRules.GetExpandedPenDimensions(level, out width, out height);
        }

        public void ApplyLevel(int level, bool animateGround = false)
        {
            int previousLevel = currentLevel;
            currentLevel = Mathf.Clamp(level, 1, 3);
            bool animate = animateGround && Application.isPlaying && previousLevel != currentLevel;
            StopExpansionAnimation();

            if (lv1FenceGroup != null) lv1FenceGroup.SetActive(currentLevel == 1);
            if (lv2FenceGroup != null) lv2FenceGroup.SetActive(currentLevel == 2);
            if (lv3FenceGroup != null) lv3FenceGroup.SetActive(currentLevel == 3);
            if (lv2PropsGroup != null) lv2PropsGroup.SetActive(currentLevel >= 2);
            if (lv3PropsGroup != null) lv3PropsGroup.SetActive(currentLevel >= 3);

            GetLevelDimensions(currentLevel, out float w, out float h);
            if (groundController != null)
            {
                if (animate) groundController.AnimatePenExpand(penType, eastFixedX, centerZ, w, h);
                else groundController.SetPenBoundsImmediate(penType, eastFixedX, centerZ, w, h);
            }

            if (animate)
            {
                CaptureAnimationTargets();
                if (_movingParts.Length > 0 || _popTransforms.Length > 0)
                    _expandAnimation = StartCoroutine(CoAnimateExpansion());
            }
        }

        private void CaptureAnimationTargets()
        {
            GameObject fence = currentLevel == 2 ? lv2FenceGroup : currentLevel == 3 ? lv3FenceGroup : null;
            GameObject props = currentLevel == 2 ? lv2PropsGroup : currentLevel == 3 ? lv3PropsGroup : null;
            var moving = new List<MovingPart>(4);
            if (fence != null)
            {
                Transform[] nodes = fence.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < nodes.Length; i++)
                {
                    Transform node = nodes[i];
                    if (!node.name.StartsWith("FenceW_") && !node.name.StartsWith("SouthGate_")) continue;
                    moving.Add(new MovingPart { transform = node, targetPosition = node.localPosition });
                }
            }
            _movingParts = moving.ToArray();
            for (int i = 0; i < _movingParts.Length; i++)
            {
                Vector3 position = _movingParts[i].targetPosition;
                position.x += 4f; // Only the west fence/gate travel west; the fixed east anchor never moves.
                _movingParts[i].transform.localPosition = position;
            }

            int count = props != null ? props.transform.childCount : 0;
            _popTransforms = new Transform[count];
            _popScales = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                Transform child = props.transform.GetChild(i);
                _popTransforms[i] = child;
                _popScales[i] = child.localScale;
                child.localScale = _popScales[i] * 0.001f;
            }
        }

        private IEnumerator CoAnimateExpansion()
        {
            const float duration = 0.42f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 3f);
                float back = 1f + 2.70158f * Mathf.Pow(t - 1f, 3f) + 1.70158f * Mathf.Pow(t - 1f, 2f);
                for (int i = 0; i < _movingParts.Length; i++)
                {
                    MovingPart part = _movingParts[i];
                    if (part.transform == null) continue;
                    Vector3 start = part.targetPosition;
                    start.x += 4f;
                    part.transform.localPosition = Vector3.LerpUnclamped(start, part.targetPosition, ease);
                }
                for (int i = 0; i < _popTransforms.Length; i++)
                    if (_popTransforms[i] != null) _popTransforms[i].localScale = _popScales[i] * Mathf.Max(0.001f, back);
                yield return null;
            }
            RestoreAnimationTargets();
            _expandAnimation = null;
        }

        private void StopExpansionAnimation()
        {
            if (_expandAnimation != null)
            {
                StopCoroutine(_expandAnimation);
                _expandAnimation = null;
            }
            RestoreAnimationTargets();
        }

        private void RestoreAnimationTargets()
        {
            for (int i = 0; i < _movingParts.Length; i++)
                if (_movingParts[i].transform != null) _movingParts[i].transform.localPosition = _movingParts[i].targetPosition;
            for (int i = 0; i < _popTransforms.Length; i++)
                if (_popTransforms[i] != null) _popTransforms[i].localScale = _popScales[i];
            _movingParts = new MovingPart[0];
            _popTransforms = new Transform[0];
            _popScales = new Vector3[0];
        }
    }
}
