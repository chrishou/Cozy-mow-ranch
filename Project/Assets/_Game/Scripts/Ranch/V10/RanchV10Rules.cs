using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyMowRanch
{
    /// <summary>V10 独立资源模型。顺序与十二类场景托盘保持一致，后三项为清障材料与谷仓缓冲标记。</summary>
    public enum RanchV10Resource
    {
        Wheat = 0,
        Plank = 1,
        Egg = 2,
        Cake = 3,
        Clover = 4,
        Wool = 5,
        Sweater = 6,
        Alfalfa = 7,
        Milk = 8,
        Cheese = 9,
        Apple = 10,
        Log = 11,
        Stone = 12,
        Barn = 13
    }

    public enum RanchV10Tool
    {
        Mower = 0,
        Pick = 1,
        Axe = 2
    }

    [Serializable]
    public sealed class RanchV10Recipe
    {
        public int gold;
        public int[] items = new int[RanchV10Rules.ResourceCount];

        public RanchV10Recipe Set(int goldCost, params int[] resourceAndAmount)
        {
            gold = Mathf.Max(0, goldCost);
            for (int i = 0; i + 1 < resourceAndAmount.Length; i += 2)
            {
                int resource = resourceAndAmount[i];
                if (resource >= 0 && resource < items.Length)
                    items[resource] = Mathf.Max(0, resourceAndAmount[i + 1]);
            }
            return this;
        }

        public RanchV10Recipe Clone()
        {
            var copy = new RanchV10Recipe { gold = gold };
            if (items != null) Array.Copy(items, copy.items, copy.items.Length);
            return copy;
        }
    }

    public sealed class RanchV10ConstructionDefinition
    {
        public string id;
        public string title;
        public string padKey;
        public float duration;
        public RanchV10Recipe recipe;
        public string requiredStep;
    }

    public static class RanchV10Rules
    {
        public const int ResourceCount = 14;
        public const int CropPlotCount = 9;
        public const int PlotGroupCount = 7;
        public const int PlotsPerGroup = 3;
        public const int PalletCount = 12;
        public const int ShelfCount = 6;
        public const int BarnCapacity = 240;

        public static readonly string[] ResourceNames =
        {
            "小麦", "木板", "鸡蛋", "蛋糕", "牧草", "羊毛", "毛衣", "苜蓿", "牛奶", "芝士", "苹果", "原木", "石头", "谷仓缓冲"
        };

        public static readonly string[] ResourceIcons =
        {
            "🌾", "🪵", "🥚", "🍰", "🌿", "☁️", "🧶", "🌱", "🥛", "🧀", "🍎", "🪵", "🪨", "🏚️"
        };

        public static readonly Color[] ResourceColors =
        {
            new Color(0.88f, 0.68f, 0.20f), new Color(0.62f, 0.36f, 0.16f),
            new Color(1.00f, 0.95f, 0.78f), new Color(0.95f, 0.62f, 0.42f),
            new Color(0.35f, 0.76f, 0.25f), new Color(0.94f, 0.94f, 0.88f),
            new Color(0.72f, 0.42f, 0.76f), new Color(0.52f, 0.32f, 0.72f),
            new Color(0.88f, 0.96f, 1.00f), new Color(1.00f, 0.78f, 0.20f),
            new Color(0.92f, 0.20f, 0.16f), new Color(0.46f, 0.25f, 0.11f),
            new Color(0.48f, 0.53f, 0.57f), new Color(0.76f, 0.22f, 0.16f)
        };

        public static readonly string[] CropGroupNames = { "Wheat", "Clover", "Alfalfa", "Apple", "Chicken", "Sheep", "Cow" };
        public static readonly string[] PalletNames =
        {
            "Wheat", "Plank", "Egg", "Cake", "Clover", "Wool", "Sweater", "Alfalfa", "Milk", "Cheese", "Apple", "Barn"
        };

        public static int CropResourceForGroup(int group)
        {
            switch (group)
            {
                case 0: return (int)RanchV10Resource.Wheat;
                case 1: return (int)RanchV10Resource.Clover;
                case 2: return (int)RanchV10Resource.Alfalfa;
                default: return -1;
            }
        }

        public static int ResourceForPallet(int palletIndex)
        {
            if (palletIndex < 0 || palletIndex >= PalletCount) return -1;
            return palletIndex < 11 ? palletIndex : (int)RanchV10Resource.Barn;
        }

        public static int PalletCapacity(int resource)
        {
            switch ((RanchV10Resource)resource)
            {
                case RanchV10Resource.Wheat:
                case RanchV10Resource.Clover:
                case RanchV10Resource.Alfalfa: return 30;
                case RanchV10Resource.Plank:
                case RanchV10Resource.Log: return 24;
                case RanchV10Resource.Apple: return 20;
                case RanchV10Resource.Egg:
                case RanchV10Resource.Wool:
                case RanchV10Resource.Milk: return 16;
                case RanchV10Resource.Cake:
                case RanchV10Resource.Sweater: return 12;
                case RanchV10Resource.Cheese: return 10;
                case RanchV10Resource.Barn: return BarnCapacity;
                default: return 0;
            }
        }

        public static int SellPrice(int resource)
        {
            switch ((RanchV10Resource)resource)
            {
                case RanchV10Resource.Egg: return 20;
                case RanchV10Resource.Wool: return 45;
                case RanchV10Resource.Milk: return 95;
                case RanchV10Resource.Cake: return 60;
                case RanchV10Resource.Sweater: return 136;
                case RanchV10Resource.Cheese: return 280;
                case RanchV10Resource.Apple: return 12;
                case RanchV10Resource.Wheat: return 4;
                case RanchV10Resource.Clover: return 4;
                case RanchV10Resource.Alfalfa: return 5;
                case RanchV10Resource.Plank: return 8;
                default: return 0;
            }
        }

        public static int ToolMaxLevel(RanchV10Tool tool) => tool == RanchV10Tool.Axe ? 3 : 4;

        public static RanchV10Recipe GetToolUpgradeRecipe(RanchV10Tool tool, int currentLevel)
        {
            int next = Mathf.Clamp(currentLevel + 1, 2, ToolMaxLevel(tool));
            if (tool == RanchV10Tool.Mower)
            {
                if (next == 2) return new RanchV10Recipe().Set(90, (int)RanchV10Resource.Plank, 4);
                if (next == 3) return new RanchV10Recipe().Set(260, (int)RanchV10Resource.Plank, 10, (int)RanchV10Resource.Stone, 6);
                return new RanchV10Recipe().Set(650, (int)RanchV10Resource.Plank, 20, (int)RanchV10Resource.Stone, 16);
            }
            if (tool == RanchV10Tool.Pick)
            {
                if (next == 2) return new RanchV10Recipe().Set(70, (int)RanchV10Resource.Stone, 2);
                if (next == 3) return new RanchV10Recipe().Set(220, (int)RanchV10Resource.Plank, 8, (int)RanchV10Resource.Stone, 10);
                return new RanchV10Recipe().Set(540, (int)RanchV10Resource.Plank, 18, (int)RanchV10Resource.Stone, 22);
            }
            if (next == 2) return new RanchV10Recipe().Set(80, (int)RanchV10Resource.Plank, 3, (int)RanchV10Resource.Stone, 4);
            return new RanchV10Recipe().Set(320, (int)RanchV10Resource.Plank, 12, (int)RanchV10Resource.Stone, 12);
        }

        public static int RequiredToolLevel(string groupName, int subplotIndex)
        {
            // 每组第二块允许 Lv.1 清理，保证新档可获得首批原木/石头；第三块要求 Lv.2，桥头另要求 Lv.2。
            return Mathf.Clamp(subplotIndex, 1, 3);
        }

        public static float ObstacleMaxHp(string groupName, int subplotIndex)
        {
            return 2f + Mathf.Max(0, subplotIndex) * 2f;
        }

        public static RanchV10ConstructionDefinition[] CreateConstructions()
        {
            var list = new List<RanchV10ConstructionDefinition>(16)
            {
                Def("bakery", "烘焙炉 · Step 2", "Pad_Machine_Bakery", 15f,
                    new RanchV10Recipe().Set(120, (int)RanchV10Resource.Plank, 6, (int)RanchV10Resource.Stone, 4,
                        (int)RanchV10Resource.Wheat, 8, (int)RanchV10Resource.Egg, 4)),
                Def("loom", "织布机 · Step 3", "Pad_Machine_Loom", 45f,
                    new RanchV10Recipe().Set(380, (int)RanchV10Resource.Plank, 15, (int)RanchV10Resource.Stone, 12,
                        (int)RanchV10Resource.Clover, 12, (int)RanchV10Resource.Wool, 8), "Step3"),
                Def("cheese", "芝士机 · Step 3", "Pad_Machine_Cheese", 45f,
                    new RanchV10Recipe().Set(420, (int)RanchV10Resource.Plank, 18, (int)RanchV10Resource.Stone, 15,
                        (int)RanchV10Resource.Alfalfa, 12, (int)RanchV10Resource.Milk, 8), "Step3"),
                Def("canteen_1", "员工食堂 Lv.1", "Pad_Canteen", 30f,
                    new RanchV10Recipe().Set(120, (int)RanchV10Resource.Plank, 6, (int)RanchV10Resource.Stone, 4)),
                Def("canteen_2", "员工食堂 Lv.2", "Pad_Canteen", 180f,
                    new RanchV10Recipe().Set(380, (int)RanchV10Resource.Plank, 15, (int)RanchV10Resource.Stone, 12,
                        (int)RanchV10Resource.Cake, 8)),
                Def("canteen_3", "员工食堂 Lv.3", "Pad_Canteen", 360f,
                    new RanchV10Recipe().Set(1200, (int)RanchV10Resource.Plank, 30, (int)RanchV10Resource.Stone, 25,
                        (int)RanchV10Resource.Sweater, 12)),
                Def("canteen_4", "员工食堂 Lv.4", "Pad_Canteen", 720f,
                    new RanchV10Recipe().Set(3500, (int)RanchV10Resource.Plank, 55, (int)RanchV10Resource.Stone, 45,
                        (int)RanchV10Resource.Cheese, 15, (int)RanchV10Resource.Apple, 20)),
                Def("bridge_left", "修复左桥", "Pad_Bridge_Left", 180f,
                    new RanchV10Recipe().Set(160, (int)RanchV10Resource.Plank, 8, (int)RanchV10Resource.Stone, 8)),
                Def("bridge_right", "修复右桥", "Pad_Bridge_Right", 240f,
                    new RanchV10Recipe().Set(220, (int)RanchV10Resource.Plank, 10, (int)RanchV10Resource.Stone, 10)),
                Def("shelf_5", "水果货架", "Pad_Shelf_5", 120f,
                    new RanchV10Recipe().Set(600, (int)RanchV10Resource.Plank, 16, (int)RanchV10Resource.Apple, 10), "Step3"),
                Def("shelf_6", "牧场特产货架", "Pad_Shelf_6", 180f,
                    new RanchV10Recipe().Set(900, (int)RanchV10Resource.Plank, 22, (int)RanchV10Resource.Cheese, 6), "Step4A"),
                Def("barn", "西北红谷仓 · Step 4B", "Pad_Barn", 300f,
                    new RanchV10Recipe().Set(900, (int)RanchV10Resource.Plank, 30, (int)RanchV10Resource.Stone, 25,
                        (int)RanchV10Resource.Apple, 10, (int)RanchV10Resource.Cheese, 8), "Step4B")
            };
            return list.ToArray();
        }

        private static RanchV10ConstructionDefinition Def(string id, string title, string padKey, float duration, RanchV10Recipe recipe, string requiredStep = null)
        {
            return new RanchV10ConstructionDefinition { id = id, title = title, padKey = padKey, duration = duration, recipe = recipe, requiredStep = requiredStep };
        }

        public static int CanteenStaffCap(int level)
        {
            switch (Mathf.Clamp(level, 0, 4))
            {
                case 1: return 2;
                case 2: return 4;
                case 3: return 6;
                case 4: return 8;
                default: return 0;
            }
        }

        public static float CanteenRecoveryPerSecond(int level)
        {
            if (level >= 3) return 12f; // 有苹果加餐时才翻倍至 24/s，无苹果回退基础恢复。
            if (level == 2) return 15f; // +25%。
            return 12f;
        }

        public static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return total >= 60 ? $"{total / 60}:{total % 60:00}" : $"{total}s";
        }
    }
}
