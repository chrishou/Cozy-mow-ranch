using System;
using UnityEngine;

namespace CozyMowRanch
{
    public enum TalentUpgradeState
    {
        StageLocked,         // 高阶关卡尚未解锁（HighestUnlockedStage < def.unlockStage）
        StageCapReached,     // 已达当前关卡上限（level >= currentCap 且 < maxLevel）
        Maxed,               // 已满级（Lv.10）
        InsufficientDiamonds,// 可升但蓝钻不足
        Upgradeable          // 蓝钻足够且未达本关上限
    }

    /// <summary>
    /// 全局天赋核心管理器（蓝钻 + 关卡上限双锁）：
    /// - 独立读写 GlobalSaveData，跨 Stage 1–5 永久继承，单关重置绝不清空；
    /// - 提供零 GC 的 GetMultiplier / GetBonusRate / GetFlatBonus 实时只读查询；
    /// - 事件驱动红点（OnTalentRedDotChanged），严禁 Update 轮询或每帧 GC。
    /// </summary>
    public sealed class TalentManager
    {
        private static TalentManager _instance;
        public static TalentManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new TalentManager();
                    _instance.Initialize();
                }
                return _instance;
            }
        }

        public TalentConfigSO Config { get; private set; }
        private GlobalSaveData _globalSave;
        private bool _lastRedDotState;
        private bool _redDotInitialized;

        public event Action OnTalentDataChanged;
        public event Action<bool> OnTalentRedDotChanged;

        public int HighestUnlockedStage => _globalSave != null ? Mathf.Clamp(_globalSave.HighestUnlockedStage, 1, 5) : 1;
        public int MaxLevel => Config != null ? Config.maxLevel : 10;
        public int CurrentLevelCap => Mathf.Min(MaxLevel, HighestUnlockedStage * (Config != null ? Config.levelsPerStage : 2));
        public bool CurrentRedDotState => _lastRedDotState;

        private void Initialize()
        {
            Config = Resources.Load<TalentConfigSO>("GlobalTalentConfig");
            if (Config == null || Config.talents == null || Config.talents.Length < TalentConfigSO.TalentCount)
            {
                Config = TalentConfigSO.CreateDefaultRuntimeInstance();
            }

            _globalSave = RanchSaveSystem.LoadGlobal();
            EnsureSaveShape();
        }

        private void EnsureSaveShape()
        {
            if (_globalSave == null) _globalSave = new GlobalSaveData();
            if (_globalSave.HighestUnlockedStage < 1) _globalSave.HighestUnlockedStage = 1;
            if (_globalSave.HighestUnlockedStage > 5) _globalSave.HighestUnlockedStage = 5;
            if (_globalSave.TalentLevels == null || _globalSave.TalentLevels.Length != TalentConfigSO.TalentCount)
            {
                var fixedArr = new int[TalentConfigSO.TalentCount];
                if (_globalSave.TalentLevels != null)
                {
                    int n = Mathf.Min(fixedArr.Length, _globalSave.TalentLevels.Length);
                    for (int i = 0; i < n; i++) fixedArr[i] = Mathf.Clamp(_globalSave.TalentLevels[i], 0, MaxLevel);
                }
                _globalSave.TalentLevels = fixedArr;
            }
        }

        public TalentDefinition GetDefinition(TalentType type) => Config != null ? Config.GetDefinition(type) : null;

        public int GetLevel(TalentType type)
        {
            int idx = (int)type;
            if (_globalSave == null || _globalSave.TalentLevels == null || idx < 0 || idx >= _globalSave.TalentLevels.Length)
                return 0;
            return Mathf.Clamp(_globalSave.TalentLevels[idx], 0, MaxLevel);
        }

        public int GetUpgradeCost(TalentType type)
        {
            int lv = GetLevel(type);
            return Config != null ? Config.GetDiamondCostForNextLevel(type, lv) : 0;
        }

        /// <summary>百分比增益统一倍率接口（如 +6%/级、Lv.2 → 1.12f；固定值天赋返回 1f）。</summary>
        public float GetMultiplier(TalentType type)
        {
            var def = GetDefinition(type);
            if (def == null || def.isFlatBonus) return 1f;
            int lv = GetLevel(type);
            if (lv <= 0) return 1f;
            return 1f + lv * def.bonusPerLevel;
        }

        /// <summary>概率/增量比例只读接口（如锋利刀锋暴击率 +10%/级、Lv.2 → 0.20f）。</summary>
        public float GetBonusRate(TalentType type)
        {
            var def = GetDefinition(type);
            if (def == null || def.isFlatBonus) return 0f;
            int lv = GetLevel(type);
            return lv > 0 ? lv * def.bonusPerLevel : 0f;
        }

        /// <summary>固定数值加成只读接口（如启动资金 +250G/级、Lv.2 → 500f）。</summary>
        public float GetFlatBonus(TalentType type)
        {
            var def = GetDefinition(type);
            if (def == null || !def.isFlatBonus) return 0f;
            int lv = GetLevel(type);
            return lv > 0 ? lv * def.bonusPerLevel : 0f;
        }

        public TalentUpgradeState GetState(TalentType type, int currentDiamonds)
        {
            var def = GetDefinition(type);
            if (def == null) return TalentUpgradeState.StageLocked;
            if (HighestUnlockedStage < def.unlockStage) return TalentUpgradeState.StageLocked;

            int lv = GetLevel(type);
            if (lv >= MaxLevel) return TalentUpgradeState.Maxed;
            if (lv >= CurrentLevelCap) return TalentUpgradeState.StageCapReached;

            int cost = GetUpgradeCost(type);
            return currentDiamonds >= cost ? TalentUpgradeState.Upgradeable : TalentUpgradeState.InsufficientDiamonds;
        }

        /// <summary>零 GC 检测当前是否存在至少 1 项「已解锁且未达本关上限且蓝钻足够」的天赋。</summary>
        public bool HasAnyUpgradeableTalent(int currentDiamonds)
        {
            if (Config == null || Config.talents == null) return false;
            int stage = HighestUnlockedStage;
            int cap = CurrentLevelCap;
            int maxLv = MaxLevel;

            for (int i = 0; i < Config.talents.Length; i++)
            {
                var def = Config.talents[i];
                if (def == null || stage < def.unlockStage) continue;
                int lv = GetLevel(def.type);
                if (lv >= cap || lv >= maxLv) continue;
                int cost = Config.GetDiamondCostForNextLevel(def.type, lv);
                if (cost > 0 && currentDiamonds >= cost) return true;
            }
            return false;
        }

        /// <summary>双锁校验升级：仅消耗蓝钻；同时校验 HighestUnlockedStage >= unlockStage 与 level < CurrentLevelCap。</summary>
        public bool TryUpgrade(TalentType type, RanchGameManager gm)
        {
            if (gm == null || Config == null) return false;
            var def = GetDefinition(type);
            if (def == null) return false;

            if (HighestUnlockedStage < def.unlockStage)
            {
                gm.ShowToast($"🔒 通关第 {def.unlockStage - 1} 关解锁「{def.displayName}」");
                return false;
            }

            int lv = GetLevel(type);
            if (lv >= MaxLevel)
            {
                gm.ShowToast($"✨「{def.displayName}」已达满级 Lv.{MaxLevel}");
                return false;
            }

            if (lv >= CurrentLevelCap)
            {
                int nextStage = Mathf.Min(5, HighestUnlockedStage + 1);
                gm.ShowToast($"🔒 已达第 {HighestUnlockedStage} 关上限 Lv.{CurrentLevelCap}，通关解锁第 {nextStage} 关提升上限！");
                return false;
            }

            int cost = GetUpgradeCost(type);
            if (gm.Diamonds < cost)
            {
                gm.ShowToast($"💎 蓝钻不足（需 {cost} 钻），可点击下方免费领 25 钻！");
                return false;
            }

            _globalSave.TalentLevels[(int)type] = lv + 1;
            SaveGlobal();

            // 扣钻自动触发 NotifyDiamondsChanged（事件驱动刷新红点与 UI）
            gm.Diamonds -= cost;
            gm.SaveAutoNow();

            OnTalentDataChanged?.Invoke();
            NotifyRedDot(gm.Diamonds, force: true);
            gm.NotifyUiDirty();
            gm.ShowToast($"🌱「{def.displayName}」升至 Lv.{lv + 1}！");
            return true;
        }

        /// <summary>推进全局最高已解锁关卡（只增不减），永久保存并刷新上限与红点。</summary>
        public void SetHighestUnlockedStage(int stage, int currentDiamonds)
        {
            int clamped = Mathf.Clamp(stage, 1, 5);
            if (clamped <= HighestUnlockedStage) return;
            _globalSave.HighestUnlockedStage = clamped;
            SaveGlobal();
            OnTalentDataChanged?.Invoke();
            NotifyRedDot(currentDiamonds, force: true);
        }

        /// <summary>由蓝钻变更事件触发：仅当红点布尔值变化（或首次强制同步）时广播，严禁 Update 轮询。</summary>
        public void NotifyDiamondsChanged(int currentDiamonds)
        {
            NotifyRedDot(currentDiamonds, force: false);
        }

        public void ForceRefreshRedDot(int currentDiamonds)
        {
            NotifyRedDot(currentDiamonds, force: true);
        }

        /// <summary>全局蓝钻镜像同步（跨关/单关重置时保护蓝钻不丢失）。</summary>
        public void SyncGlobalDiamonds(int diamonds)
        {
            if (_globalSave == null) return;
            int clamped = Mathf.Max(0, diamonds);
            if (_globalSave.GlobalDiamonds == clamped) return;
            _globalSave.GlobalDiamonds = clamped;
            SaveGlobal();
        }

        public int GetSavedGlobalDiamonds() => _globalSave != null ? Mathf.Max(0, _globalSave.GlobalDiamonds) : 0;

        /// <summary>仅用于单元测试/自动化验证；正式玩法中禁止随单关重置清空天赋。</summary>
        public void SetDebugStageForTesting(int stage, int currentDiamonds)
        {
            _globalSave.HighestUnlockedStage = Mathf.Clamp(stage, 1, 5);
            SaveGlobal();
            OnTalentDataChanged?.Invoke();
            NotifyRedDot(currentDiamonds, force: true);
        }

        private void NotifyRedDot(int currentDiamonds, bool force)
        {
            bool next = HasAnyUpgradeableTalent(currentDiamonds);
            if (!force && _redDotInitialized && next == _lastRedDotState) return;
            _redDotInitialized = true;
            _lastRedDotState = next;
            OnTalentRedDotChanged?.Invoke(next);
        }

        private void SaveGlobal()
        {
            RanchSaveSystem.SaveGlobal(_globalSave);
        }
    }
}
