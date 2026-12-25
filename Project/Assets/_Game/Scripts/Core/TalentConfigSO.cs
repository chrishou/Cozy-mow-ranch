using System;
using UnityEngine;

namespace CozyMowRanch
{
    /// <summary>9 大全局天赋枚举（跨 Stage 1–5 永久继承，索引固定对齐 GlobalSaveData.TalentLevels[0..8]）。</summary>
    public enum TalentType
    {
        SwiftStep = 0,        // 疾风脚步：主角与全员移速 +6%/级 (Stage 1)
        SharpBlade = 1,       // 锋利刀锋：手动割草双倍草/幸运币暴击率 +10%/级 (Stage 1)
        BottomlessBag = 2,    // 无底行囊：草箱与产物背包容量 +15%/级 (Stage 1)
        BountifulPasture = 3, // 丰饶牧草：动物产出与工坊产速 +8%/级 (Stage 1)
        GoldenTeam = 4,       // 金牌团队：全体雇员移动与搬运效率 +10%/级 (Stage 2)
        NightDewBlessing = 5, // 夜露祝福：夜露草倍率与浣熊/粪便/垃圾福利爆金 +15%/级 (Stage 2)
        GoldenBrand = 6,      // 金字招牌：商店零售与批发卡车售价 +10%/级 (Stage 1)
        StartupCapital = 7,   // 启动资金：新关/重置初始绿钞 +250G/级 (Stage 1)
        VipSurge = 8          // 贵宾络绎：顾客小费与批发/大巴爆钻概率 +12%/级 (Stage 3)
    }

    public enum TalentCategory
    {
        EfficiencyAndMovement = 0, // 效率与移动
        RanchAndProduction = 1,    // 牧场与产线
        CommerceAndEconomy = 2     // 商业与经济
    }

    [Serializable]
    public class TalentDefinition
    {
        public TalentType type;
        public string id;
        public string displayName;
        public string effectLabel;
        public TalentCategory category;
        public int unlockStage = 1;
        public float bonusPerLevel = 0.10f;
        public bool isFlatBonus;
        public string iconName = "Icon_Sprout";
        public int[] diamondCosts = { 15, 30, 50, 75, 110, 150, 200, 260, 330, 420 };
    }

    /// <summary>
    /// 全局天赋数据驱动配置（ScriptableObject）：配置 9 项天赋、分组、解锁关卡、每级系数与 Lv.1–10 蓝钻消耗曲线。
    /// 放置于 Assets/_Game/Resources/GlobalTalentConfig.asset 供运行时自动加载，缺失时由代码生成默认配置兜底。
    /// </summary>
    [CreateAssetMenu(fileName = "GlobalTalentConfig", menuName = "CozyMowRanch/Global Talent Config")]
    public class TalentConfigSO : ScriptableObject
    {
        public const int TalentCount = 9;

        public int maxLevel = 10;
        public int levelsPerStage = 2;
        public int[] defaultDiamondCosts = { 15, 30, 50, 75, 110, 150, 200, 260, 330, 420 };
        public TalentDefinition[] talents;

        public TalentDefinition GetDefinition(TalentType type)
        {
            if (talents == null) return null;
            for (int i = 0; i < talents.Length; i++)
            {
                if (talents[i] != null && talents[i].type == type)
                    return talents[i];
            }
            return null;
        }

        public int GetDiamondCostForNextLevel(TalentType type, int currentLevel)
        {
            if (currentLevel < 0 || currentLevel >= maxLevel) return 0;
            var def = GetDefinition(type);
            int[] curve = (def != null && def.diamondCosts != null && def.diamondCosts.Length > currentLevel)
                ? def.diamondCosts
                : defaultDiamondCosts;
            if (curve == null || curve.Length == 0) return 15;
            return curve[Mathf.Clamp(currentLevel, 0, curve.Length - 1)];
        }

        public static string GetCategoryTitle(TalentCategory cat)
        {
            switch (cat)
            {
                case TalentCategory.EfficiencyAndMovement: return "效率与移动";
                case TalentCategory.RanchAndProduction: return "牧场与产线";
                default: return "商业与经济";
            }
        }

        public static TalentConfigSO CreateDefaultRuntimeInstance()
        {
            var so = CreateInstance<TalentConfigSO>();
            so.name = "GlobalTalentConfig_RuntimeDefault";
            so.maxLevel = 10;
            so.levelsPerStage = 2;
            so.defaultDiamondCosts = new[] { 15, 30, 50, 75, 110, 150, 200, 260, 330, 420 };
            so.talents = CreateDefaultDefinitions();
            return so;
        }

        public static TalentDefinition[] CreateDefaultDefinitions()
        {
            int[] costs = { 15, 30, 50, 75, 110, 150, 200, 260, 330, 420 };
            return new[]
            {
                new TalentDefinition
                {
                    type = TalentType.SwiftStep, id = "swift_step", displayName = "疾风脚步",
                    effectLabel = "全员移速", category = TalentCategory.EfficiencyAndMovement,
                    unlockStage = 1, bonusPerLevel = 0.06f, isFlatBonus = false,
                    iconName = "UI_Talent_Boot", diamondCosts = (int[])costs.Clone()
                },
                new TalentDefinition
                {
                    type = TalentType.SharpBlade, id = "sharp_blade", displayName = "锋利刀锋",
                    effectLabel = "割草暴击", category = TalentCategory.EfficiencyAndMovement,
                    unlockStage = 1, bonusPerLevel = 0.10f, isFlatBonus = false,
                    iconName = "UI_Talent_Blade", diamondCosts = (int[])costs.Clone()
                },
                new TalentDefinition
                {
                    type = TalentType.BottomlessBag, id = "bottomless_bag", displayName = "无底行囊",
                    effectLabel = "全局容量", category = TalentCategory.EfficiencyAndMovement,
                    unlockStage = 1, bonusPerLevel = 0.15f, isFlatBonus = false,
                    iconName = "UI_Talent_Bag", diamondCosts = (int[])costs.Clone()
                },
                new TalentDefinition
                {
                    type = TalentType.BountifulPasture, id = "bountiful_pasture", displayName = "丰饶牧草",
                    effectLabel = "产出与加工", category = TalentCategory.RanchAndProduction,
                    unlockStage = 1, bonusPerLevel = 0.08f, isFlatBonus = false,
                    iconName = "UI_Talent_MilkHay", diamondCosts = (int[])costs.Clone()
                },
                new TalentDefinition
                {
                    type = TalentType.GoldenTeam, id = "golden_team", displayName = "金牌团队",
                    effectLabel = "全体雇员效率", category = TalentCategory.RanchAndProduction,
                    unlockStage = 2, bonusPerLevel = 0.10f, isFlatBonus = false,
                    iconName = "UI_Talent_Team", diamondCosts = (int[])costs.Clone()
                },
                new TalentDefinition
                {
                    type = TalentType.NightDewBlessing, id = "night_dew_blessing", displayName = "夜露祝福",
                    effectLabel = "夜露与福利爆金", category = TalentCategory.RanchAndProduction,
                    unlockStage = 2, bonusPerLevel = 0.15f, isFlatBonus = false,
                    iconName = "UI_Talent_Dew", diamondCosts = (int[])costs.Clone()
                },
                new TalentDefinition
                {
                    type = TalentType.GoldenBrand, id = "golden_brand", displayName = "金字招牌",
                    effectLabel = "全部售价", category = TalentCategory.CommerceAndEconomy,
                    unlockStage = 1, bonusPerLevel = 0.10f, isFlatBonus = false,
                    iconName = "UI_Talent_Sign", diamondCosts = (int[])costs.Clone()
                },
                new TalentDefinition
                {
                    type = TalentType.StartupCapital, id = "startup_capital", displayName = "启动资金",
                    effectLabel = "开局初始绿钞", category = TalentCategory.CommerceAndEconomy,
                    unlockStage = 1, bonusPerLevel = 250f, isFlatBonus = true,
                    iconName = "UI_Talent_Fund", diamondCosts = (int[])costs.Clone()
                },
                new TalentDefinition
                {
                    type = TalentType.VipSurge, id = "vip_surge", displayName = "贵宾络绎",
                    effectLabel = "小费与爆钻率", category = TalentCategory.CommerceAndEconomy,
                    unlockStage = 3, bonusPerLevel = 0.12f, isFlatBonus = false,
                    iconName = "UI_Talent_VIP", diamondCosts = (int[])costs.Clone()
                }
            };
        }
    }
}
