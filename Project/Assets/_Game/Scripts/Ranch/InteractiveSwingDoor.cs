using System.Collections.Generic;
using UnityEngine;

namespace CozyMowRanch
{
    /// <summary>
    /// 全场通用互动摆动门（Stage 1 任务三）：
    /// 玩家 / 员工 / 顾客 / 载具（红皮卡、拖拉机）进入触发半径时，把门朝来人一侧推开 ±~90°
    /// （来人从哪一面来，门就往哪一面倒，形成"顺行进方向朝前推开"的手感）；
    /// 离开后弹簧阻尼自然回摆（约 8°~12° 过冲）回正到 0° 关闭。
    /// 硬性约束：零每帧 GC —— 纯 Update 弹簧积分，不启停 Coroutine，不分配临时对象。
    /// 门轴识别：优先子节点 Pivot_Door_L / Pivot_Door_R（双开门两片反向）；
    /// 没有枢轴节点时退化为整门绕估算铰链边旋转（兼容现有 SouthGate_LV* 静态门）。
    /// 动物不会触发门（门 bus 只收录玩家/员工/顾客/载具），围栏动物误触一直敞开的问题由该过滤根治。
    /// 防来回摇摆 hysteresis：进入用 triggerRadius，退出用 triggerRadius+0.7m；开门角超过 25° 后锁定方向，
    /// 来人从门的一侧穿到另一侧不会把门瞬间掰反。
    /// </summary>
    public class InteractiveSwingDoor : MonoBehaviour
    {
        [Tooltip("触发半径（米）；车库双开门建议 2.15")] public float triggerRadius = 1.45f;
        [Tooltip("最大开门角度（度）")] public float openAngleDeg = 90f;
        [Tooltip("弹簧刚度：越大开门越快")] public float springK = 95f;
        [Tooltip("阻尼：越小关门过冲越明显")] public float damping = 13.0f;
        [Tooltip("过门自动滑入导向半宽（米）")] public float doorwayGuideHalfWidth = 1.25f;
        [Tooltip("过门自动滑入导向深度（米）")] public float doorwayGuideDepth = 1.45f;
        [Tooltip("开门方向取反（某扇门装反时在 Inspector 勾选即可，无需改代码）")] public bool reverseOpen = true;
        [Tooltip("铰链侧：-1=局部 -X 边，+1=局部 +X 边（整门回退模式生效）")] public int hingeSide = -1;

        private Transform _pivotL;
        private Transform _pivotR;
        private int _resolveRetries = 10; // 反重力后续补 Pivot_Door 子节点时的重试预算（每秒 1 次）
        private float _resolveRetryTimer;
        private bool _hingeFallback;
        private Vector3 _hingeLocal;
        private Quaternion _originalRot; // 整门回退期间累计旋转，切到枢轴模式时恢复
        private float _angle;       // 弹簧当前角（双开门共享，两片取反）
        private float _angularVel;
        private float _appliedAngle; // 已施加角，用于增量 RotateAround
        private bool _engaged;
        private float _openSign = 1f;

        private static readonly List<InteractiveSwingDoor> _registry = new List<InteractiveSwingDoor>(16);
        public static IReadOnlyList<InteractiveSwingDoor> Registry => _registry;

        private void OnEnable()
        {
            if (!_registry.Contains(this)) _registry.Add(this);
            _originalRot = transform.rotation;
            ResolvePivots();
        }

        private void OnDisable() => _registry.Remove(this);

        /// <summary>运行时挂载后由 RanchGameManager 调用，按门类型配置参数。</summary>
        public void Configure(float radius, float angle)
        {
            triggerRadius = Mathf.Max(0.9f, radius);
            openAngleDeg = angle;
        }

        /// <summary>已按需求关闭过门中心自动吸附导向，始终返回 false。</summary>
        public static bool ComputeDoorwayAssist(Vector3 playerPos, Vector3 moveDir, float dt, out Vector3 assistDelta)
        {
            assistDelta = Vector3.zero;
            return false;
        }

        /// <summary>将左右门扇各绕 Y 轴调换 180° 并重新钉死铰链边（仅在左门扇尚未处于 180° 态时执行，避免重复翻转）。</summary>
        public void EnsureLeavesSwappedForCenterHandle()
        {
            if (_pivotL == null && _pivotR == null) ResolvePivots();
            if (_pivotL != null && _pivotL.childCount > 0)
            {
                Transform leafL = _pivotL.GetChild(0);
                // 已经处于 180°（已对调烘焙进场景）则跳过，防止二次翻转
                if (Mathf.Abs(Mathf.DeltaAngle(leafL.localEulerAngles.y, 180f)) < 5f) return;
                _pivotL.localRotation = Quaternion.identity;
                leafL.localRotation = Quaternion.Euler(0f, 180f, 0f) * leafL.localRotation;
                PinLeafToHingeEdge(_pivotL, isRight: false);
            }
            if (_pivotR != null && _pivotR.childCount > 0)
            {
                Transform leafR = _pivotR.GetChild(0);
                if (Mathf.Abs(Mathf.DeltaAngle(leafR.localEulerAngles.y, 0f)) < 5f) return;
                _pivotR.localRotation = Quaternion.identity;
                leafR.localRotation = Quaternion.Euler(0f, 180f, 0f) * leafR.localRotation;
                PinLeafToHingeEdge(_pivotR, isRight: true);
            }
        }

        private void ResolvePivots()
        {
            Transform l = null, r = null;
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform c = transform.GetChild(i);
                if (c.name == "Pivot_Door_L") l = c;
                else if (c.name == "Pivot_Door_R") r = c;
            }
            if (l != null || r != null)
            {
                // 从整门回退切到枢轴模式：先恢复门的累计旋转，再交给枢轴叶片
                if (_hingeFallback && Mathf.Abs(_appliedAngle) > 0.001f)
                    transform.rotation = _originalRot;
                _pivotL = l;
                _pivotR = r;
                _hingeFallback = false;
                _appliedAngle = 0f;
                _angle = 0f;
                _angularVel = 0f;
                _engaged = false;
                if (_pivotL != null)
                {
                    _pivotL.localRotation = Quaternion.identity;
                    PinLeafToHingeEdge(_pivotL, isRight: false);
                }
                if (_pivotR != null)
                {
                    _pivotR.localRotation = Quaternion.identity;
                    PinLeafToHingeEdge(_pivotR, isRight: true);
                }
            }
            else
            {
                _hingeFallback = true;
                EstimateHingeFromBounds();
                Debug.LogWarning($"[InteractiveSwingDoor] FALLBACK_HINGE on '{name}' (children={transform.childCount}) pos={transform.position} hingeLocal={_hingeLocal}");
            }
        }

        /// <summary>
        /// 在枢轴局部空间（闭合态 localRotation = identity）精确测量门扇 MeshFilter 包围盒，
        /// 强制把左门扇 X 最小边钉死在 X=0（左门柱），右门扇 X 最大边钉死在 X=0（右门柱），Z 居中在 0。
        /// 杜绝任何门扇脱轴、飞出、绕门扇中线旋转或穿柱。
        /// </summary>
        private void PinLeafToHingeEdge(Transform pivot, bool isRight)
        {
            if (pivot == null || pivot.childCount == 0) return;
            var mfs = pivot.GetComponentsInChildren<MeshFilter>(true);
            if (mfs == null || mfs.Length == 0) return;

            bool has = false;
            Bounds b = default;
            for (int i = 0; i < mfs.Length; i++)
            {
                var mf = mfs[i];
                if (mf == null || mf.sharedMesh == null) continue;
                Bounds mb = mf.sharedMesh.bounds;
                Vector3 mn = mb.min;
                Vector3 mx = mb.max;
                EncapsulatePivotCorner(pivot, mf.transform, new Vector3(mn.x, mn.y, mn.z), ref b, ref has);
                EncapsulatePivotCorner(pivot, mf.transform, new Vector3(mx.x, mn.y, mn.z), ref b, ref has);
                EncapsulatePivotCorner(pivot, mf.transform, new Vector3(mn.x, mx.y, mn.z), ref b, ref has);
                EncapsulatePivotCorner(pivot, mf.transform, new Vector3(mx.x, mx.y, mn.z), ref b, ref has);
                EncapsulatePivotCorner(pivot, mf.transform, new Vector3(mn.x, mn.y, mx.z), ref b, ref has);
                EncapsulatePivotCorner(pivot, mf.transform, new Vector3(mx.x, mn.y, mx.z), ref b, ref has);
                EncapsulatePivotCorner(pivot, mf.transform, new Vector3(mn.x, mx.y, mx.z), ref b, ref has);
                EncapsulatePivotCorner(pivot, mf.transform, new Vector3(mx.x, mx.y, mx.z), ref b, ref has);
            }
            if (!has) return;

            float beforeMinX = b.min.x;
            float beforeMaxX = b.max.x;
            float beforeCenterZ = b.center.z;
            float shiftX = isRight ? (0f - beforeMaxX) : (0f - beforeMinX);
            float shiftZ = 0f - beforeCenterZ;
            bool adjusted = Mathf.Abs(shiftX) > 0.01f || Mathf.Abs(shiftZ) > 0.01f;
            if (adjusted)
            {
                Vector3 worldDelta = pivot.TransformVector(new Vector3(shiftX, 0f, shiftZ));
                for (int i = 0; i < pivot.childCount; i++)
                    pivot.GetChild(i).position += worldDelta;
                Debug.Log($"[InteractiveSwingDoor] Pinned '{name}'/{pivot.name} (right={isRight}) shift=({shiftX:F3},{shiftZ:F3})");
            }
        }

        private static void EncapsulatePivotCorner(Transform pivot, Transform meshTf, Vector3 localCorner, ref Bounds b, ref bool has)
        {
            Vector3 p = pivot.InverseTransformPoint(meshTf.TransformPoint(localCorner));
            if (!has) { b = new Bounds(p, Vector3.zero); has = true; }
            else b.Encapsulate(p);
        }

        /// <summary>无枢轴节点：把整门当单叶门，铰链估算在局部 ±X 边（hingeSide 可选边）。</summary>
        private void EstimateHingeFromBounds()
        {
            var rends = GetComponentsInChildren<Renderer>(false);
            if (rends == null || rends.Length == 0)
            {
                _hingeLocal = new Vector3(-0.8f, 0f, 0f);
                return;
            }
            Bounds world = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) world.Encapsulate(rends[i].bounds);
            Vector3 localMin = transform.InverseTransformPoint(world.min);
            Vector3 localMax = transform.InverseTransformPoint(world.max);
            float hx = hingeSide < 0 ? localMin.x : localMax.x;
            _hingeLocal = new Vector3(hx, 0f, (localMin.z + localMax.z) * 0.5f);
        }

        private void Update()
        {
            // 枢轴节点缺席时按预算低频重试（反重力后补 Pivot_Door 的场景兼容）
            if (_hingeFallback && _resolveRetries > 0)
            {
                _resolveRetryTimer -= Time.deltaTime;
                if (_resolveRetryTimer <= 0f)
                {
                    _resolveRetryTimer = 1f;
                    _resolveRetries--;
                    ResolvePivots();
                }
            }

            Vector3 center = transform.position;

            // Hysteresis：进入用 triggerRadius，保持用 +0.25m，人一过门立即顺畅关闭不拖泥带水
            Vector3 hitPos;
            bool engaged = RanchGameManager.DoorBusNearest(center, _engaged ? triggerRadius + 0.25f : triggerRadius, out hitPos);
            if (engaged)
            {
                // 主要按门平面（forward 轴）判断来人位于哪一侧：人在 +forward 侧 → 门往 +forward 倒
                float fwdOff = Vector3.Dot(hitPos - center, transform.forward);
                float latOff = Vector3.Dot(hitPos - center, transform.right);
                float s = Mathf.Abs(fwdOff) > 0.05f ? (fwdOff > 0f ? 1f : -1f) : (latOff >= 0f ? 1f : -1f);
                if (reverseOpen) s = -s;
                // 摆幅超过 25° 后锁定方向：来人从一侧穿到另一侧不把门瞬间掰反
                if (!_engaged || Mathf.Abs(_angle) < 25f) _openSign = s;
            }
            _engaged = engaged;

            float target = engaged ? _openSign * openAngleDeg : 0f;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            // 半隐式欧拉弹簧：钳制 dt 与最大摆幅，防止卡顿帧数值发散甩飞门扇
            _angularVel += ((target - _angle) * springK - _angularVel * damping) * dt;
            _angle = Mathf.Clamp(_angle + _angularVel * dt, -openAngleDeg - 15f, openAngleDeg + 15f);
            if (!engaged && Mathf.Abs(_angle) < 0.25f && Mathf.Abs(_angularVel) < 1.5f)
            {
                _angle = 0f;
                _angularVel = 0f;
            }

            float delta = _angle - _appliedAngle;
            if (delta > 0.001f || delta < -0.001f)
            {
                _appliedAngle = _angle;
                ApplyDelta(delta);
            }
        }

        private void ApplyDelta(float delta)
        {
            if (_pivotL != null)
                _pivotL.localRotation = Quaternion.Euler(0f, _pivotR != null ? -_angle : _angle, 0f);
            if (_pivotR != null)
                _pivotR.localRotation = Quaternion.Euler(0f, _angle, 0f);
            if (_hingeFallback)
                transform.RotateAround(transform.TransformPoint(_hingeLocal), Vector3.up, delta);
        }
    }
}
