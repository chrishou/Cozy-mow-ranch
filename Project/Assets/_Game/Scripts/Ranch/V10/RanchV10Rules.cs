using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyMowRanch
{
    /// <summary>
    /// V10.3 全量资源模型：前 14 项严格兼容 V10.0 存档索引，14..35 扩展 6 大采集线与复合工坊成品。
    /// </summary>
    public enum RanchV10Resource
    {
        // --- V10.0 核心资源（索引严格保留向后兼容）---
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
        Barn = 13,

        // --- V10.3 宽采集新增原料（6大采集线）---
        Cotton = 14,
        Sunflower = 15,
        Reed = 16,
        Hardwood = 17,
        Bamboo = 18,
        Resin = 19,
        Berry = 20,
        Citrus = 21,
        CopperIron = 22,
        Coal = 23,
        RedClay = 24,
        Fish = 25,
        Honey = 26,
        Beeswax = 27,

        // --- V10.3 复合工坊成品 ---
        RedBrick = 28,
        ClayPot = 29,
        IronIngot = 30,
        GrilledFish = 31,
        Rope = 32,
        FineCloth = 33,
        BerryJam = 34,
        SunflowerOil = 35,

        // --- V10.4 开荒野草与干草捆 ---
        WildGrass = 36,
        HayBale = 37,

        // --- V10.5 番茄与番茄汁 ---
        Tomato = 38,
        TomatoJuice = 39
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
            if (items != null) Array.Copy(items, copy.items, Mathf.Min(items.Length, copy.items.Length));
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
        public const int ResourceCount = 40;
        public const int CropPlotCount = 9;
        public const int PlotGroupCount = 7;
        public const int PlotsPerGroup = 3;
        public const int PalletCount = 18;
        public const int ShelfCount = 3;
        public const int BarnCapacity = 480;

        /// <summary>木头（松木/硬木）与石头直接保留在主角身上，绝不占用背包格子。</summary>
        public static bool IsSlotFreeCarryMaterial(int resource)
        {
            return resource == (int)RanchV10Resource.Log
                || resource == (int)RanchV10Resource.Hardwood
                || resource == (int)RanchV10Resource.Stone;
        }

        public static readonly string[] ResourceNames =
        {
            "小麦", "木板", "鸡蛋", "蛋糕", "牧草", "羊毛", "毛衣", "苜蓿", "牛奶", "芝士", "苹果", "松木原木", "石块", "谷仓缓冲",
            "棉花", "向日葵", "芦苇", "硬木原木", "竹子", "松脂", "野生浆果", "柑橘", "铜铁矿", "煤矿", "红粘土", "淡水鱼", "蜂蜜", "蜂蜡",
            "红砖", "陶罐", "铁锭", "烤鱼", "船用缆绳", "高级布匹", "蜂蜜果酱", "黄金葵花油",
            "野草", "干草捆", "番茄", "番茄汁"
        };

        public static readonly string[] ResourceIcons =
        {
            "🌾", "🪵", "🥚", "🍰", "🌿", "☁️", "🧶", "🌱", "🥛", "🧀", "🍎", "🪵", "🪨", "🏚️",
            "☁️", "🌻", "🌾", "🪵", "🎋", "🟠", "🫐", "🍊", "⛏️", "⚫", "🧱", "🐟", "🍯", "🕯️",
            "🧱", "🏺", "🔩", "🐟", "🪢", "🧵", "🍓", "🌻",
            "🌿", "🟨", "🍅", "🧃"
        };

        public static readonly Color[] ResourceColors =
        {
            new Color(0.88f, 0.68f, 0.20f), new Color(0.62f, 0.36f, 0.16f),
            new Color(1.00f, 0.95f, 0.78f), new Color(0.95f, 0.62f, 0.42f),
            new Color(0.35f, 0.76f, 0.25f), new Color(0.94f, 0.94f, 0.88f),
            new Color(0.72f, 0.42f, 0.76f), new Color(0.52f, 0.32f, 0.72f),
            new Color(0.88f, 0.96f, 1.00f), new Color(1.00f, 0.78f, 0.20f),
            new Color(0.92f, 0.20f, 0.16f), new Color(0.46f, 0.25f, 0.11f),
            new Color(0.48f, 0.53f, 0.57f), new Color(0.76f, 0.22f, 0.16f),
            // 14..27 V10.3 Raw
            new Color(0.96f, 0.96f, 0.94f), new Color(0.98f, 0.82f, 0.14f),
            new Color(0.66f, 0.72f, 0.36f), new Color(0.38f, 0.22f, 0.12f),
            new Color(0.38f, 0.74f, 0.30f), new Color(0.90f, 0.58f, 0.16f),
            new Color(0.54f, 0.22f, 0.62f), new Color(0.96f, 0.56f, 0.14f),
            new Color(0.74f, 0.46f, 0.32f), new Color(0.22f, 0.22f, 0.25f),
            new Color(0.78f, 0.34f, 0.22f), new Color(0.34f, 0.70f, 0.88f),
            new Color(0.96f, 0.72f, 0.16f), new Color(0.94f, 0.86f, 0.46f),
            // 28..35 V10.3 Processed
            new Color(0.78f, 0.30f, 0.20f), new Color(0.80f, 0.48f, 0.30f),
            new Color(0.68f, 0.72f, 0.78f), new Color(0.86f, 0.52f, 0.24f),
            new Color(0.78f, 0.65f, 0.42f), new Color(0.86f, 0.72f, 0.90f),
            new Color(0.86f, 0.24f, 0.42f), new Color(0.98f, 0.78f, 0.18f),
            // 36..37 V10.4 Wilderness Grass & HayBale
            new Color(0.42f, 0.78f, 0.28f), new Color(0.94f, 0.78f, 0.26f),
            // 38..39 V10.5 Tomato & TomatoJuice
            new Color(0.94f, 0.22f, 0.16f), new Color(0.88f, 0.14f, 0.18f)
        };

        public static readonly string[] CropGroupNames = { "Wheat", "Clover", "Alfalfa", "Apple", "Chicken", "Sheep", "Cow" };

        /// <summary>18 处员工堆叠托盘（前 12 处保持 V10.0 命名，12..17 为 V10.3 新增采集/工坊托盘）。</summary>
        public static readonly string[] PalletNames =
        {
            "Wheat", "Plank", "Egg", "Cake", "Clover", "Wool", "Sweater", "Alfalfa", "Milk", "Cheese", "Apple", "Barn",
            "Quarry", "RedBrick", "IronIngot", "Hardwood", "Rope", "BerryJam"
        };

        private static readonly int[] PalletResources =
        {
            (int)RanchV10Resource.Wheat,
            (int)RanchV10Resource.Plank,
            (int)RanchV10Resource.Egg,
            (int)RanchV10Resource.Cake,
            (int)RanchV10Resource.Clover,
            (int)RanchV10Resource.Wool,
            (int)RanchV10Resource.Sweater,
            (int)RanchV10Resource.Alfalfa,
            (int)RanchV10Resource.Milk,
            (int)RanchV10Resource.Cheese,
            (int)RanchV10Resource.Apple,
            (int)RanchV10Resource.Barn,
            (int)RanchV10Resource.Stone,
            (int)RanchV10Resource.RedBrick,
            (int)RanchV10Resource.IronIngot,
            (int)RanchV10Resource.Hardwood,
            (int)RanchV10Resource.Rope,
            (int)RanchV10Resource.BerryJam
        };

        public static bool TryParseResource(string key, out RanchV10Resource res)
        {
            res = RanchV10Resource.Wheat;
            if (string.IsNullOrWhiteSpace(key)) return false;
            string k = key.Trim();
            if (Enum.TryParse(k, true, out res)) return true;
            if (k.Equals("PineLog", StringComparison.OrdinalIgnoreCase)) { res = RanchV10Resource.Log; return true; }
            if (k.Equals("HardwoodLog", StringComparison.OrdinalIgnoreCase) || k.Equals("HardwoodPlank", StringComparison.OrdinalIgnoreCase)) { res = RanchV10Resource.Hardwood; return true; }
            if (k.Equals("Iron", StringComparison.OrdinalIgnoreCase) || k.Equals("Nail", StringComparison.OrdinalIgnoreCase)) { res = RanchV10Resource.IronIngot; return true; }
            if (k.Equals("Brick", StringComparison.OrdinalIgnoreCase)) { res = RanchV10Resource.RedBrick; return true; }
            return false;
        }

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
            if (palletIndex < 0 || palletIndex >= PalletResources.Length) return -1;
            return PalletResources[palletIndex];
        }

        public static int FindPalletIndexForResource(int resource)
        {
            for (int i = 0; i < PalletResources.Length; i++)
                if (PalletResources[i] == resource) return i;
            // 二次映射到同类共享工坊/采集托盘
            switch ((RanchV10Resource)resource)
            {
                case RanchV10Resource.CopperIron:
                case RanchV10Resource.Coal:
                case RanchV10Resource.RedClay: return 12; // Quarry
                case RanchV10Resource.ClayPot: return 13; // RedBrick/Kiln
                case RanchV10Resource.Bamboo:
                case RanchV10Resource.Resin:
                case RanchV10Resource.Berry: return 15; // Hardwood
                case RanchV10Resource.Reed:
                case RanchV10Resource.Honey:
                case RanchV10Resource.Beeswax: return 16; // Rope/ReedHoney
                case RanchV10Resource.Cotton:
                case RanchV10Resource.FineCloth: return 6; // Sweater/Textile
                case RanchV10Resource.Sunflower:
                case RanchV10Resource.SunflowerOil: return 17; // BerryJam/Highland
                case RanchV10Resource.Citrus: return 10; // Apple/Orchard
                case RanchV10Resource.Fish:
                case RanchV10Resource.GrilledFish: return 3; // Cake/Food
                case RanchV10Resource.Log: return 1; // Plank/Sawmill
                default: return -1;
            }
        }

        public static int PalletCapacity(int resource)
        {
            switch ((RanchV10Resource)resource)
            {
                case RanchV10Resource.Wheat:
                case RanchV10Resource.Clover:
                case RanchV10Resource.Alfalfa: return 30;
                case RanchV10Resource.Cotton:
                case RanchV10Resource.Sunflower:
                case RanchV10Resource.Reed:
                case RanchV10Resource.Plank:
                case RanchV10Resource.Log:
                case RanchV10Resource.Hardwood:
                case RanchV10Resource.Bamboo:
                case RanchV10Resource.Stone:
                case RanchV10Resource.RedClay: return 24;
                case RanchV10Resource.Apple:
                case RanchV10Resource.Citrus:
                case RanchV10Resource.Berry:
                case RanchV10Resource.CopperIron:
                case RanchV10Resource.Coal:
                case RanchV10Resource.RedBrick:
                case RanchV10Resource.ClayPot:
                case RanchV10Resource.IronIngot: return 20;
                case RanchV10Resource.Egg:
                case RanchV10Resource.Wool:
                case RanchV10Resource.Milk:
                case RanchV10Resource.Resin:
                case RanchV10Resource.Fish:
                case RanchV10Resource.Honey:
                case RanchV10Resource.Beeswax:
                case RanchV10Resource.Rope: return 16;
                case RanchV10Resource.Cake:
                case RanchV10Resource.GrilledFish:
                case RanchV10Resource.Sweater:
                case RanchV10Resource.FineCloth:
                case RanchV10Resource.BerryJam:
                case RanchV10Resource.SunflowerOil: return 12;
                case RanchV10Resource.Cheese: return 10;
                case RanchV10Resource.Barn: return BarnCapacity;
                default: return 16;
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
                case RanchV10Resource.GrilledFish: return 95;
                case RanchV10Resource.Sweater: return 136;
                case RanchV10Resource.FineCloth: return 210;
                case RanchV10Resource.Cheese: return 280;
                case RanchV10Resource.BerryJam: return 240;
                case RanchV10Resource.SunflowerOil: return 235;
                case RanchV10Resource.Rope: return 78;
                case RanchV10Resource.ClayPot: return 35;
                case RanchV10Resource.RedBrick: return 35;
                case RanchV10Resource.IronIngot: return 55;
                case RanchV10Resource.Apple: return 35;
                case RanchV10Resource.Citrus: return 42;
                case RanchV10Resource.Berry: return 25;
                case RanchV10Resource.Fish: return 30;
                case RanchV10Resource.Honey: return 45;
                case RanchV10Resource.Beeswax: return 30;
                case RanchV10Resource.Cotton: return 18;
                case RanchV10Resource.Sunflower: return 22;
                case RanchV10Resource.Reed: return 12;
                case RanchV10Resource.Bamboo: return 15;
                case RanchV10Resource.Resin: return 20;
                case RanchV10Resource.Wheat: return 4;
                case RanchV10Resource.Clover: return 4;
                case RanchV10Resource.Alfalfa: return 5;
                case RanchV10Resource.Plank: return 8;
                case RanchV10Resource.Hardwood: return 12;
                case RanchV10Resource.Stone: return 6;
                case RanchV10Resource.CopperIron: return 15;
                case RanchV10Resource.Coal: return 15;
                case RanchV10Resource.RedClay: return 10;
                case RanchV10Resource.WildGrass: return 3;
                case RanchV10Resource.HayBale: return 18;
                case RanchV10Resource.Tomato: return 12;
                case RanchV10Resource.TomatoJuice: return 36;
                default: return 0;
            }
        }

        public static int ToolMaxLevel(RanchV10Tool tool) => 4;

        public static RanchV10Recipe GetToolUpgradeRecipe(RanchV10Tool tool, int currentLevel)
        {
            int next = Mathf.Clamp(currentLevel + 1, 2, ToolMaxLevel(tool));
            if (tool == RanchV10Tool.Mower)
            {
                if (next == 2) return new RanchV10Recipe().Set(80, (int)RanchV10Resource.TomatoJuice, 3);
                if (next == 3) return new RanchV10Recipe().Set(220, (int)RanchV10Resource.TomatoJuice, 6);
                return new RanchV10Recipe().Set(520, (int)RanchV10Resource.TomatoJuice, 12);
            }
            if (tool == RanchV10Tool.Pick)
            {
                if (next == 2) return new RanchV10Recipe().Set(70, (int)RanchV10Resource.Log, 4, (int)RanchV10Resource.Stone, 6);
                if (next == 3) return new RanchV10Recipe().Set(220, (int)RanchV10Resource.Plank, 8, (int)RanchV10Resource.IronIngot, 6);
                return new RanchV10Recipe().Set(540, (int)RanchV10Resource.Plank, 18, (int)RanchV10Resource.IronIngot, 14);
            }
            if (next == 2) return new RanchV10Recipe().Set(80, (int)RanchV10Resource.Log, 6, (int)RanchV10Resource.Stone, 6);
            if (next == 3) return new RanchV10Recipe().Set(320, (int)RanchV10Resource.Plank, 12, (int)RanchV10Resource.IronIngot, 8);
            return new RanchV10Recipe().Set(580, (int)RanchV10Resource.Plank, 18, (int)RanchV10Resource.IronIngot, 12);
        }

        public static int RequiredToolLevel(string groupName, int subplotIndex)
        {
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
                Def("bakery", "食品综合坊 (烘焙)", "Pad_Machine_Bakery", 15f,
                    new RanchV10Recipe().Set(180, (int)RanchV10Resource.Plank, 8, (int)RanchV10Resource.Wheat, 8, (int)RanchV10Resource.Egg, 6)),
                Def("loom", "露天纺织坊", "Pad_Machine_Loom", 45f,
                    new RanchV10Recipe().Set(380, (int)RanchV10Resource.Plank, 15, (int)RanchV10Resource.RedBrick, 8, (int)RanchV10Resource.GrilledFish, 4), "Step3"),
                Def("cheese", "露天芝士坊", "Pad_Machine_Cheese", 60f,
                    new RanchV10Recipe().Set(420, (int)RanchV10Resource.Plank, 18, (int)RanchV10Resource.RedBrick, 10, (int)RanchV10Resource.Sweater, 4), "Step3"),
                Def("canteen_1", "员工食堂 Lv.1", "Pad_Canteen", 10f,
                    new RanchV10Recipe().Set(120, (int)RanchV10Resource.Plank, 6, (int)RanchV10Resource.Egg, 4)),
                Def("canteen_2", "员工食堂 Lv.2", "Pad_Canteen", 60f,
                    new RanchV10Recipe().Set(380, (int)RanchV10Resource.Plank, 15, (int)RanchV10Resource.RedBrick, 8,
                        (int)RanchV10Resource.Cake, 6)),
                Def("canteen_3", "员工食堂 Lv.3", "Pad_Canteen", 180f,
                    new RanchV10Recipe().Set(1200, (int)RanchV10Resource.Plank, 28, (int)RanchV10Resource.RedBrick, 18,
                        (int)RanchV10Resource.Sweater, 10)),
                Def("canteen_4", "员工食堂 Lv.4", "Pad_Canteen", 480f,
                    new RanchV10Recipe().Set(3500, (int)RanchV10Resource.Hardwood, 45, (int)RanchV10Resource.RedBrick, 35,
                        (int)RanchV10Resource.Cheese, 12, (int)RanchV10Resource.Apple, 16)),
                Def("bridge_left", "1号左跨河木桥", "Pad_Bridge_Left", 60f,
                    new RanchV10Recipe().Set(350, (int)RanchV10Resource.Plank, 15, (int)RanchV10Resource.RedBrick, 8, (int)RanchV10Resource.Cake, 6)),
                Def("bridge_right", "2号右跨河木桥", "Pad_Bridge_Right", 180f,
                    new RanchV10Recipe().Set(800, (int)RanchV10Resource.Plank, 24, (int)RanchV10Resource.RedBrick, 18, (int)RanchV10Resource.IronIngot, 10, (int)RanchV10Resource.Sweater, 5)),
                Def("barn", "西北红谷仓", "Pad_Barn", 120f,
                    new RanchV10Recipe().Set(650, (int)RanchV10Resource.Plank, 22, (int)RanchV10Resource.RedBrick, 14, (int)RanchV10Resource.IronIngot, 8, (int)RanchV10Resource.Sweater, 4), "Step4B")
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
            if (level >= 3) return 12f;
            if (level == 2) return 15f;
            return 12f;
        }

        public static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.CeilToInt(seconds));
            if (total >= 3600) return $"{total / 3600}h{(total % 3600) / 60:00}m";
            return total >= 60 ? $"{total / 60}:{total % 60:00}" : $"{total}s";
        }
    }
}
