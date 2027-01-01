using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace CozyMowRanch
{
    public enum PlotUnlockStage
    {
        Wilderness = 0,
        ReadyToPay = 1,
        Constructing = 2,
        Completed = 3
    }

    [Serializable]
    public sealed class PlotMaterialRequirement
    {
        public RanchV10Resource resource;
        public int required;
        public int deposited;
        public int Remaining => Mathf.Max(0, required - deposited);
    }

    [Serializable]
    public sealed class EditablePlotZoneSnapshot
    {
        public string plotId;
        public int stage;
        public int cashDeposited;
        public int[] matDeposited;
        public float buildRemainingSeconds;
        public bool adHalved;
        public bool[] clearedObstacles;
    }

    /// <summary>
    /// Little Farm Story 标准三段式开荒建造统一状态机组件：
    /// 阶段1 Wilderness (手持工具清理 boundObstacles) ->
    /// 阶段2 ReadyToPay (白圈站入逐个抛物线扣绿钞与复合建材，离圈暂停保留进度) ->
    /// 阶段3 Constructing (升起低模木脚手架 + 可调建造 CD，支持靠近加速/RV减半/秒建) ->
    /// Completed (0.6s EaseOutBack 弹性升起 + 礼花烟尘启用建筑/托盘/桥梁)。
    /// 严禁在 Awake/Start 中覆盖手动摆放好的 Transform。
    /// </summary>
    public sealed class EditablePlotZone : MonoBehaviour
    {
        [Header("Level & Plot Editor Compatible SSOT Fields")]
        public string plotId = "";
        public string displayName = "";
        public int unlockDay = 1;
        public Vector2 footprintSize = new Vector2(6f, 5f);
        public PlotUnlockStage stage = PlotUnlockStage.Wilderness;
        public bool defaultUnlocked;
        public bool isLongTermTeaser;
        public string prereqPlotId = "";
        public string unlockNote = "";

        [Header("Stage 2: Cash (G) & Compound Material Costs")]
        public int cashCost;
        public int cashDeposited;
        public List<PlotMaterialRequirement> materialCosts = new List<PlotMaterialRequirement>();

        [Header("Stage 3: Configurable Build CD")]
        public float buildDurationSeconds = 15f;
        public float buildRemainingSeconds;
        public bool adHalved;
        public float payRadiusMeters = 2.15f;
        public float obstacleInteractRadius = 1.95f;

        [Header("Scene Object References (Manually / In-Place Wired)")]
        public List<GameObject> boundObstacles = new List<GameObject>();
        public Transform payRingAnchor;
        public GameObject scaffoldVisual;
        public List<GameObject> completedTargets = new List<GameObject>();
        public GameObject bridgeBlockCollider;

        // Runtime-only zero-GC state
        private float[] _obsHp;
        private float[] _obsMaxHp;
        private float[] _obsShake;
        private Vector3[] _obsBaseScale;
        private bool[] _obsCleared;
        private float _attackCooldown;
        private float _toolWarnCooldown;
        private float _payCooldown;
        private float _dustTimer;
        private float _popAnimT = -1f;
        private Vector3[] _targetBaseScales;
        private bool _runtimeReady;

        public event Action<EditablePlotZone> OnStageChanged;
        public event Action<EditablePlotZone> OnCompleted;

        public int RemainingCash => Mathf.Max(0, cashCost - cashDeposited);
        public int RemainingObstacles
        {
            get
            {
                if (_obsCleared == null) return CountActiveSceneObstacles();
                int count = 0;
                for (int i = 0; i < _obsCleared.Length; i++)
                    if (!_obsCleared[i] && i < boundObstacles.Count && boundObstacles[i] != null) count++;
                return count;
            }
        }

        public bool IsFullyPaid
        {
            get
            {
                if (cashDeposited < cashCost) return false;
                for (int i = 0; i < materialCosts.Count; i++)
                    if (materialCosts[i].deposited < materialCosts[i].required) return false;
                return true;
            }
        }

        public float PayProgress01
        {
            get
            {
                int totalUnits = Mathf.Max(0, cashCost / 10);
                int paidUnits = Mathf.Max(0, cashDeposited / 10);
                for (int i = 0; i < materialCosts.Count; i++)
                {
                    totalUnits += materialCosts[i].required;
                    paidUnits += materialCosts[i].deposited;
                }
                return totalUnits <= 0 ? 1f : Mathf.Clamp01((float)paidUnits / totalUnits);
            }
        }

        public float BuildProgress01
        {
            get
            {
                if (stage == PlotUnlockStage.Completed) return 1f;
                if (stage != PlotUnlockStage.Constructing) return 0f;
                float denom = Mathf.Max(0.05f, GetEffectiveBuildDuration());
                return 1f - Mathf.Clamp01(buildRemainingSeconds / denom);
            }
        }

        public Vector3 RingWorldPos => payRingAnchor != null ? payRingAnchor.position : transform.position;

        /// <summary>按开荒区域层级映射所需工具等级（Lv.1~4），所有挡路/覆蔽树木与巨石必须达到对应工具等级才能清理。</summary>
        public int RequiredClearToolLevel
        {
            get
            {
                switch (plotId)
                {
                    case "plot_starter_loop":
                    case "plot_chicken_pen":
                    case "plot_sawmill":
                    case "plot_canteen_lv1":
                    case "plot_blacksmith_food":
                        return 1;
                    case "plot_quarry_clay":
                    case "plot_kiln_smelter":
                    case "plot_bridge_left":
                    case "plot_fishing_cart":
                    case "plot_north_west_pasture":
                    case "plot_red_barn":
                        return 2;
                    case "plot_hardwood_bamboo":
                    case "plot_bridge_right":
                    case "plot_north_east_pasture":
                    case "plot_reed_rope":
                    case "plot_boat_pier":
                        return 3;
                    case "plot_highland_crops":
                    case "plot_jam_oil_mill":
                    case "plot_train_station":
                    case "plot_subway_station":
                        return 4;
                    default:
                        if (unlockDay <= 1) return 1;
                        if (unlockDay <= 2) return 2;
                        if (unlockDay <= 4) return 3;
                        return 4;
                }
            }
        }

        public float GetEffectiveBuildDuration()
        {
            float scale = RanchV103Config.Load().BuildTimeScale;
            return Mathf.Max(0.25f, buildDurationSeconds * scale);
        }

        public void ApplyCsvRecord(V103PlotRecord rec)
        {
            if (rec == null) return;
            plotId = rec.plotId;
            unlockDay = rec.day;
            displayName = rec.displayName;
            footprintSize = new Vector2(rec.width, rec.depth);
            cashCost = rec.cashCost;
            buildDurationSeconds = rec.buildDurationSec;
            defaultUnlocked = rec.defaultUnlocked;
            isLongTermTeaser = rec.isTeaser;
            prereqPlotId = rec.prereqPlotId;
            unlockNote = rec.unlockNote;
            materialCosts.Clear();
            for (int i = 0; i < rec.parsedMaterials.Count; i++)
            {
                materialCosts.Add(new PlotMaterialRequirement
                {
                    resource = rec.parsedMaterials[i].resource,
                    required = rec.parsedMaterials[i].required,
                    deposited = 0
                });
            }
        }

        public void InitializeRuntime(EditablePlotZoneSnapshot saved, bool applyCsvDefaults)
        {
            if (applyCsvDefaults && !string.IsNullOrEmpty(plotId))
            {
                var cfg = RanchV103Config.Load();
                if (cfg.PlotMap.TryGetValue(plotId, out var rec))
                    ApplyCsvRecord(rec);
            }

            CacheBaseTransforms();

            int obsCount = boundObstacles.Count;
            _obsHp = new float[obsCount];
            _obsMaxHp = new float[obsCount];
            _obsShake = new float[obsCount];
            _obsCleared = new bool[obsCount];
            for (int i = 0; i < obsCount; i++)
            {
                var obsGo = boundObstacles[i];
                bool isBig = obsGo != null &&
                    (obsGo.name.IndexOf("Boulder", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     obsGo.name.IndexOf("Pine", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     obsGo.name.IndexOf("Tree", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     obsGo.name.IndexOf("Stump", StringComparison.OrdinalIgnoreCase) >= 0);
                float maxHp = isBig ? 3f + (RequiredClearToolLevel - 1) * 0.6f : 2f;
                _obsMaxHp[i] = maxHp;
                _obsHp[i] = maxHp;
                _obsCleared[i] = false;

                // 确保每棵树/巨石障碍都带实体碰撞体，真正挡住未开荒建筑，必须清完才可进入解锁
                if (obsGo != null && obsGo.GetComponentInChildren<Collider>() == null)
                {
                    var tool = InferObstacleTool(obsGo.name);
                    if (tool == RanchV10Tool.Axe || tool == RanchV10Tool.Pick)
                    {
                        var sc = obsGo.AddComponent<SphereCollider>();
                        sc.center = new Vector3(0f, 0.55f, 0f);
                        sc.radius = isBig ? 0.68f : 0.48f;
                    }
                }
            }
            obstacleInteractRadius = Mathf.Max(obstacleInteractRadius, 2.35f);

            if (defaultUnlocked)
            {
                stage = PlotUnlockStage.Completed;
                cashDeposited = cashCost;
                for (int i = 0; i < materialCosts.Count; i++) materialCosts[i].deposited = materialCosts[i].required;
                for (int i = 0; i < obsCount; i++) _obsCleared[i] = true;
            }
            else if (saved != null)
            {
                stage = (PlotUnlockStage)Mathf.Clamp(saved.stage, 0, 3);
                cashDeposited = Mathf.Clamp(saved.cashDeposited, 0, cashCost);
                if (saved.matDeposited != null)
                {
                    for (int i = 0; i < materialCosts.Count && i < saved.matDeposited.Length; i++)
                        materialCosts[i].deposited = Mathf.Clamp(saved.matDeposited[i], 0, materialCosts[i].required);
                }
                buildRemainingSeconds = Mathf.Max(0f, saved.buildRemainingSeconds);
                adHalved = saved.adHalved;
                if (saved.clearedObstacles != null)
                {
                    for (int i = 0; i < obsCount && i < saved.clearedObstacles.Length; i++)
                    {
                        _obsCleared[i] = saved.clearedObstacles[i];
                        if (_obsCleared[i]) _obsHp[i] = 0f;
                    }
                }
            }
            else
            {
                cashDeposited = 0;
                for (int i = 0; i < materialCosts.Count; i++) materialCosts[i].deposited = 0;
                buildRemainingSeconds = GetEffectiveBuildDuration();
                adHalved = false;
                stage = obsCount > 0 ? PlotUnlockStage.Wilderness : PlotUnlockStage.ReadyToPay;
            }

            _runtimeReady = true;
            ApplyStageVisuals(immediate: true);
        }

        private void CacheBaseTransforms()
        {
            if (_obsBaseScale == null || _obsBaseScale.Length != boundObstacles.Count)
            {
                _obsBaseScale = new Vector3[boundObstacles.Count];
                for (int i = 0; i < boundObstacles.Count; i++)
                    _obsBaseScale[i] = boundObstacles[i] != null ? boundObstacles[i].transform.localScale : Vector3.one;
            }
            if (_targetBaseScales == null || _targetBaseScales.Length != completedTargets.Count)
            {
                _targetBaseScales = new Vector3[completedTargets.Count];
                for (int i = 0; i < completedTargets.Count; i++)
                    _targetBaseScales[i] = completedTargets[i] != null ? completedTargets[i].transform.localScale : Vector3.one;
            }
        }

        public EditablePlotZoneSnapshot CaptureSnapshot()
        {
            var snap = new EditablePlotZoneSnapshot
            {
                plotId = plotId,
                stage = (int)stage,
                cashDeposited = cashDeposited,
                buildRemainingSeconds = buildRemainingSeconds,
                adHalved = adHalved,
                matDeposited = new int[materialCosts.Count],
                clearedObstacles = _obsCleared != null ? (bool[])_obsCleared.Clone() : Array.Empty<bool>()
            };
            for (int i = 0; i < materialCosts.Count; i++) snap.matDeposited[i] = materialCosts[i].deposited;
            return snap;
        }

        public void ApplyStageVisuals(bool immediate)
        {
            bool showObstacles = stage == PlotUnlockStage.Wilderness;
            for (int i = 0; i < boundObstacles.Count; i++)
            {
                if (boundObstacles[i] == null) continue;
                bool active = showObstacles && (_obsCleared == null || i >= _obsCleared.Length || !_obsCleared[i]);
                boundObstacles[i].SetActive(active);
                if (active && _obsBaseScale != null && i < _obsBaseScale.Length)
                    boundObstacles[i].transform.localScale = _obsBaseScale[i];
            }

            if (payRingAnchor != null)
                payRingAnchor.gameObject.SetActive(stage == PlotUnlockStage.ReadyToPay);

            if (scaffoldVisual != null)
                scaffoldVisual.SetActive(stage == PlotUnlockStage.Constructing);

            if (bridgeBlockCollider != null)
                bridgeBlockCollider.SetActive(stage != PlotUnlockStage.Completed);

            bool showCompleted = stage == PlotUnlockStage.Completed;
            for (int i = 0; i < completedTargets.Count; i++)
            {
                if (completedTargets[i] == null) continue;
                completedTargets[i].SetActive(showCompleted);
                if (showCompleted && immediate && _targetBaseScales != null && i < _targetBaseScales.Length)
                    completedTargets[i].transform.localScale = _targetBaseScales[i];
            }
        }

        public void TickRuntime(float dt, Vector3 playerPos, RanchV10System v10, RanchGameManager gm, out RanchV10Tool? activeToolVisual)
        {
            activeToolVisual = null;
            if (!_runtimeReady) return;

            // 完工 0.6s EaseOutBack 弹性升起演出
            if (_popAnimT >= 0f)
            {
                _popAnimT += dt / 0.60f;
                float u = Mathf.Clamp01(_popAnimT);
                const float c1 = 1.70158f;
                const float c3 = c1 + 1f;
                float s = 1f + c3 * Mathf.Pow(u - 1f, 3f) + c1 * Mathf.Pow(u - 1f, 2f);
                s = Mathf.Clamp(s, 0.05f, 1.18f);
                for (int i = 0; i < completedTargets.Count; i++)
                {
                    if (completedTargets[i] == null || _targetBaseScales == null || i >= _targetBaseScales.Length) continue;
                    completedTargets[i].transform.localScale = _targetBaseScales[i] * (u >= 1f ? 1f : s);
                }
                if (_popAnimT >= 1f) _popAnimT = -1f;
            }

            // 障碍受击弹性反馈
            if (_obsShake != null)
            {
                for (int i = 0; i < _obsShake.Length; i++)
                {
                    if (_obsShake[i] <= 0f || i >= boundObstacles.Count || boundObstacles[i] == null) continue;
                    _obsShake[i] = Mathf.Max(0f, _obsShake[i] - dt * 4.5f);
                    float pulse = 1f + Mathf.Sin(_obsShake[i] * Mathf.PI) * 0.22f;
                    float inv = 1f / Mathf.Sqrt(pulse);
                    Vector3 bs = _obsBaseScale[i];
                    boundObstacles[i].transform.localScale = new Vector3(bs.x * pulse, bs.y * inv, bs.z * pulse);
                }
            }

            switch (stage)
            {
                case PlotUnlockStage.Wilderness:
                    TickWilderness(dt, playerPos, v10, gm, out activeToolVisual);
                    break;
                case PlotUnlockStage.ReadyToPay:
                    TickReadyToPay(dt, playerPos, v10, gm);
                    break;
                case PlotUnlockStage.Constructing:
                    TickConstructing(dt, playerPos, gm);
                    break;
            }
        }

        private void TickWilderness(float dt, Vector3 playerPos, RanchV10System v10, RanchGameManager gm, out RanchV10Tool? activeToolVisual)
        {
            activeToolVisual = null;
            if (_toolWarnCooldown > 0f) _toolWarnCooldown = Mathf.Max(0f, _toolWarnCooldown - dt);
            int nearest = -1;
            float bestDist = obstacleInteractRadius;
            for (int i = 0; i < boundObstacles.Count; i++)
            {
                if (_obsCleared[i] || boundObstacles[i] == null || !boundObstacles[i].activeSelf) continue;
                float d = FlatDist(playerPos, boundObstacles[i].transform.position);
                if (d <= bestDist)
                {
                    bestDist = d;
                    nearest = i;
                }
            }

            if (nearest < 0)
            {
                _attackCooldown = 0f;
                return;
            }

            GameObject obsGo = boundObstacles[nearest];
            RanchV10Tool tool = InferObstacleTool(obsGo.name);
            activeToolVisual = tool;

            // 工具等级门控：未达对应荒地工具等级时不可清荒，引导前往铁匠铺升级
            int reqLv = RequiredClearToolLevel;
            int toolLv = v10.GetToolLevel(tool);
            if (toolLv < reqLv)
            {
                if (_toolWarnCooldown <= 0f)
                {
                    _toolWarnCooldown = 2.6f;
                    _obsShake[nearest] = 0.45f;
                    gm.V10PlayObstacleHit(obsGo.transform.position + Vector3.up * 0.55f, false);
                    gm.AddPopup(obsGo.transform.position + Vector3.up * 1.45f,
                        $"🔒 需铁匠铺升级 {RanchV10System.GetToolName(tool)} Lv.{reqLv}", new Color(1f, 0.72f, 0.24f));
                }
                return;
            }

            _attackCooldown -= dt;
            if (_attackCooldown > 0f) return;
            _attackCooldown = Mathf.Max(0.20f, 0.42f - (toolLv - 1) * 0.05f);

            float dmg = 1f + (toolLv - 1) * 0.5f;
            _obsHp[nearest] = Mathf.Max(0f, _obsHp[nearest] - dmg);
            _obsShake[nearest] = 1f;

            Vector3 hitPos = obsGo.transform.position + Vector3.up * 0.55f;
            gm.V10PlayObstacleHit(hitPos, tool != RanchV10Tool.Pick);

            if (_obsHp[nearest] > 0f) return;

            // 清除完成：野草(进背包→打包机成捆卖钱) / 石头&木头(直存身上不占背包格)
            _obsCleared[nearest] = true;
            obsGo.SetActive(false);

            int cashDrop = tool == RanchV10Tool.Pick ? 5 : 3;
            gm.Gold += cashDrop;
            int matDrop;
            if (tool == RanchV10Tool.Pick) matDrop = (int)RanchV10Resource.Stone;
            else if (tool == RanchV10Tool.Axe) matDrop = unlockDay >= 3 ? (int)RanchV10Resource.Hardwood : (int)RanchV10Resource.Log;
            else matDrop = (int)RanchV10Resource.WildGrass;

            int dropQty = 2;
            v10.AddToBagOrOverflow(matDrop, dropQty);
            string slotTag = RanchV10Rules.IsSlotFreeCarryMaterial(matDrop) ? " (不占格)" : "";
            gm.AddPopup(hitPos + Vector3.up * 0.35f, $"+{cashDrop}G  +{dropQty}{RanchV10Rules.ResourceIcons[matDrop]}{RanchV10Rules.ResourceNames[matDrop]}{slotTag}", new Color(0.54f, 0.96f, 0.56f));
            gm.NotifyUiDirty();

            if (RemainingObstacles == 0)
            {
                TransitionToReadyToPay(gm);
            }
        }

        private void TransitionToReadyToPay(RanchGameManager gm)
        {
            stage = PlotUnlockStage.ReadyToPay;
            ApplyStageVisuals(immediate: true);
            gm.V10PlayProduceSparkle(RingWorldPos + Vector3.up * 0.35f, 8);
            gm.ShowToast($"✨ {displayName} 荒地已清空！站入白色圆环投入绿钞与建材立项");
            OnStageChanged?.Invoke(this);
            gm.SaveAutoNow();
            gm.NotifyUiDirty();
        }

        private void TickReadyToPay(float dt, Vector3 playerPos, RanchV10System v10, RanchGameManager gm)
        {
            bool inside = FlatDist(playerPos, RingWorldPos) <= payRadiusMeters;
            if (payRingAnchor != null)
            {
                var ez = payRingAnchor.GetComponent<EditableItemZone>();
                if (ez != null) ez.ApplyVisualState(inside, PayProgress01, PayProgress01 > 0.001f);
            }

            if (!inside)
            {
                // 离圈立即暂停并完整保留已投入进度（断点续付）
                _payCooldown = 0f;
                return;
            }

            if (isLongTermTeaser && cashCost >= 5000 && gm.Gold < 10 && RemainingCash > 0)
                return;

            var cfg = RanchV103Config.Load();
            _payCooldown -= dt;
            if (_payCooldown > 0f) return;
            _payCooldown = cfg.PayTickInterval;

            bool paidSomething = false;
            // 1) 优先逐份投入绿色钞票 (G)
            if (RemainingCash > 0 && gm.Gold > 0)
            {
                int chunk = Mathf.Min(RemainingCash, Mathf.Min(gm.Gold, Mathf.Max(cfg.CashPerPayTick, cashCost / 18)));
                if (chunk > 0)
                {
                    gm.Gold -= chunk;
                    cashDeposited += chunk;
                    v10.SpawnVisualCashArc(playerPos + Vector3.up * 0.9f, RingWorldPos + Vector3.up * 0.25f);
                    gm.V10PlayPop(Mathf.RoundToInt(PayProgress01 * 10f));
                    paidSomething = true;
                }
            }

            // 2) 同步逐个投入所需复合建材（支持从背包或红谷仓自动扣除）
            for (int i = 0; i < materialCosts.Count; i++)
            {
                var req = materialCosts[i];
                if (req.Remaining <= 0) continue;
                int resIdx = (int)req.resource;
                if (v10.TryConsumeForBuild(resIdx, 1))
                {
                    req.deposited++;
                    v10.SpawnVisualResourceArc(playerPos + Vector3.up * 0.9f, RingWorldPos + Vector3.up * 0.35f, resIdx);
                    gm.V10PlayPop(Mathf.RoundToInt(PayProgress01 * 10f));
                    paidSomething = true;
                    break;
                }
            }

            if (paidSomething) gm.NotifyUiDirty();

            if (IsFullyPaid)
            {
                StartConstruction(gm);
            }
        }

        private void StartConstruction(RanchGameManager gm)
        {
            stage = PlotUnlockStage.Constructing;
            buildRemainingSeconds = GetEffectiveBuildDuration();
            adHalved = false;
            ApplyStageVisuals(immediate: true);
            gm.V10PlayProduceSparkle(transform.position + Vector3.up * 0.9f, 10);
            gm.ShowToast($"🏗️ {displayName} 已立项施工！剩余 {RanchV10Rules.FormatTime(buildRemainingSeconds)}（靠近可加速）");
            OnStageChanged?.Invoke(this);
            gm.SaveAutoNow();
            gm.NotifyUiDirty();
        }

        private void TickConstructing(float dt, Vector3 playerPos, RanchGameManager gm)
        {
            var cfg = RanchV103Config.Load();
            bool nearby = FlatDist(playerPos, transform.position) <= Mathf.Max(2.8f, payRadiusMeters + 0.8f);
            float mult = nearby ? cfg.NearbyBuildSpeedMult : 1f;
            buildRemainingSeconds = Mathf.Max(0f, buildRemainingSeconds - dt * mult);

            _dustTimer -= dt;
            if (_dustTimer <= 0f)
            {
                _dustTimer = nearby ? 0.55f : 1.05f;
                gm.V10PlayProduceSparkle(transform.position + Vector3.up * 0.8f, 3);
            }

            if (buildRemainingSeconds <= 0f)
            {
                CompleteConstruction(gm);
            }
        }

        public bool TryAdHalveBuild(RanchGameManager gm)
        {
            if (stage != PlotUnlockStage.Constructing || adHalved) return false;
            adHalved = true;
            buildRemainingSeconds *= 0.5f;
            gm?.ShowToast($"🎬 {displayName} 施工剩余时间减半：{RanchV10Rules.FormatTime(buildRemainingSeconds)}");
            gm?.NotifyUiDirty();
            return true;
        }

        public void CompleteImmediately(RanchGameManager gm)
        {
            if (stage == PlotUnlockStage.Completed) return;
            if (_obsCleared != null)
                for (int i = 0; i < _obsCleared.Length; i++) _obsCleared[i] = true;
            cashDeposited = cashCost;
            for (int i = 0; i < materialCosts.Count; i++) materialCosts[i].deposited = materialCosts[i].required;
            buildRemainingSeconds = 0f;
            CompleteConstruction(gm);
        }

        private void CompleteConstruction(RanchGameManager gm)
        {
            stage = PlotUnlockStage.Completed;
            buildRemainingSeconds = 0f;
            ApplyStageVisuals(immediate: false);
            _popAnimT = 0f;
            for (int i = 0; i < completedTargets.Count; i++)
            {
                if (completedTargets[i] != null && _targetBaseScales != null && i < _targetBaseScales.Length)
                    completedTargets[i].transform.localScale = _targetBaseScales[i] * 0.05f;
            }
            if (gm != null)
            {
                gm.V10PlayUpgrade(transform.position + Vector3.up * 1.1f);
                gm.ShowToast($"🎉 {displayName} 建造完工！{unlockNote}");
                gm.SaveAutoNow();
                gm.NotifyUiDirty();
            }
            OnStageChanged?.Invoke(this);
            OnCompleted?.Invoke(this);
        }

        public string GetWorldBubbleText(RanchV10System v10 = null)
        {
            switch (stage)
            {
                case PlotUnlockStage.Wilderness:
                    int reqLv = RequiredClearToolLevel;
                    int totalObs = Mathf.Max(RemainingObstacles, boundObstacles.Count);
                    if (v10 != null && Mathf.Min(v10.MowerLevel, Mathf.Min(v10.PickLevel, v10.AxeLevel)) < reqLv)
                        return $"🔒 荒地封锁 · 需工具 Lv.{reqLv} (剩 {RemainingObstacles}/{totalObs})\n先去铁匠铺升级工具清理树木石块";
                    return $"🌲 清理障碍解锁 ({RemainingObstacles}/{totalObs}) · 需 Lv.{reqLv}\n全清树木石块后显现功能建筑";
                case PlotUnlockStage.ReadyToPay:
                    if (isLongTermTeaser)
                        return $"🚧 {displayName}\n建设中 · {RemainingCash}G";
                    string txt = $"💵 {RemainingCash}G";
                    for (int i = 0; i < materialCosts.Count; i++)
                    {
                        var m = materialCosts[i];
                        if (m.Remaining <= 0) continue;
                        int idx = (int)m.resource;
                        string name = idx >= 0 && idx < RanchV10Rules.ResourceNames.Length ? RanchV10Rules.ResourceNames[idx] : m.resource.ToString();
                        txt += $" · {name}{m.Remaining}";
                    }
                    return txt;
                case PlotUnlockStage.Constructing:
                    return $"🏗️ 施工中 {RanchV10Rules.FormatTime(buildRemainingSeconds)}";
                default:
                    return string.Empty;
            }
        }

        private static RanchV10Tool InferObstacleTool(string obsName)
        {
            if (string.IsNullOrEmpty(obsName)) return RanchV10Tool.Mower;
            if (obsName.IndexOf("Rock", StringComparison.OrdinalIgnoreCase) >= 0 ||
                obsName.IndexOf("Stone", StringComparison.OrdinalIgnoreCase) >= 0 ||
                obsName.IndexOf("Boulder", StringComparison.OrdinalIgnoreCase) >= 0 ||
                obsName.IndexOf("Ore", StringComparison.OrdinalIgnoreCase) >= 0 ||
                obsName.IndexOf("Crystal", StringComparison.OrdinalIgnoreCase) >= 0)
                return RanchV10Tool.Pick;
            if (obsName.IndexOf("Pine", StringComparison.OrdinalIgnoreCase) >= 0 ||
                obsName.IndexOf("Tree", StringComparison.OrdinalIgnoreCase) >= 0 ||
                obsName.IndexOf("Stump", StringComparison.OrdinalIgnoreCase) >= 0 ||
                obsName.IndexOf("Wood", StringComparison.OrdinalIgnoreCase) >= 0 ||
                obsName.IndexOf("Log", StringComparison.OrdinalIgnoreCase) >= 0 ||
                obsName.IndexOf("Trunk", StringComparison.OrdinalIgnoreCase) >= 0)
                return RanchV10Tool.Axe;
            return RanchV10Tool.Mower;
        }

        private int CountActiveSceneObstacles()
        {
            int c = 0;
            for (int i = 0; i < boundObstacles.Count; i++)
                if (boundObstacles[i] != null && boundObstacles[i].activeSelf) c++;
            return c;
        }

        private static float FlatDist(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Color c = stage == PlotUnlockStage.Completed ? new Color(0.3f, 0.9f, 0.4f, 0.30f)
                : (stage == PlotUnlockStage.ReadyToPay ? new Color(1f, 1f, 1f, 0.55f)
                : (stage == PlotUnlockStage.Constructing ? new Color(1f, 0.72f, 0.2f, 0.55f)
                : new Color(0.9f, 0.45f, 0.25f, 0.35f)));
            Gizmos.color = c;
            Gizmos.DrawWireCube(transform.position + Vector3.up * 0.1f, new Vector3(footprintSize.x, 0.2f, footprintSize.y));
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.95f, 0.35f, 0.95f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * 0.2f, new Vector3(footprintSize.x, 0.4f, footprintSize.y));
            Handles.Label(transform.position + Vector3.up * 1.2f, $"{plotId} [D{unlockDay}] {displayName} ({cashCost}G / {buildDurationSeconds}s)");
        }
#endif
    }
}
