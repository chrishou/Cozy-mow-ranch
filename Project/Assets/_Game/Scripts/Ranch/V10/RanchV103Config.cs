using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CozyMowRanch
{
    [Serializable]
    public sealed class V103PlotRecord
    {
        public string plotId;
        public int day;
        public string displayName;
        public float worldX;
        public float worldZ;
        public float width;
        public float depth;
        public string obstaclesSpec;
        public int cashCost;
        public string materialCostsSpec;
        public float buildDurationSec;
        public bool defaultUnlocked;
        public bool isTeaser;
        public string prereqPlotId;
        public string unlockNote;
        public readonly List<PlotMaterialRequirement> parsedMaterials = new List<PlotMaterialRequirement>(4);
    }

    [Serializable]
    public sealed class V103ResourceRecord
    {
        public RanchV10Resource resource;
        public string displayName;
        public string icon;
        public string category;
        public RanchV10Tool toolType;
        public int toolMinLv;
        public int yieldPerAction;
        public float regrowSeconds;
        public int sellPriceG;
        public int palletCap;
        public int unlockDay;
        public float worldX;
        public float worldZ;
        public bool hasSecondary;
        public RanchV10Resource secondaryResource;
        public int secondaryYield;
    }

    [Serializable]
    public sealed class V103RecipeRecord
    {
        public string recipeId;
        public string machineKey;
        public string machineTitle;
        public string plotId;
        public float worldX;
        public float worldZ;
        public int inputA = -1;
        public int amountA;
        public int inputB = -1;
        public int amountB;
        public int inputC = -1;
        public int amountC;
        public int outputResource;
        public int outputAmount;
        public float processSec;
        public int sellPriceG;
        public string palletKey;
        public int unlockDay;
    }

    /// <summary>
    /// V10.3 数据驱动 CSV 配置加载器（Resources/V10_3/*.csv，热更友好、零魔法数字）。
    /// </summary>
    public sealed class RanchV103Config
    {
        private static RanchV103Config _cached;
        public static RanchV103Config Load()
        {
            if (_cached != null) return _cached;
            _cached = new RanchV103Config();
            _cached.ReloadFromResources();
            return _cached;
        }

        public readonly List<V103PlotRecord> Plots = new List<V103PlotRecord>(24);
        public readonly Dictionary<string, V103PlotRecord> PlotMap = new Dictionary<string, V103PlotRecord>(24, StringComparer.OrdinalIgnoreCase);
        public readonly List<V103ResourceRecord> ResourcesList = new List<V103ResourceRecord>(40);
        public readonly List<V103RecipeRecord> Recipes = new List<V103RecipeRecord>(16);
        public GameConfigSO GameConfig { get; private set; }

        public float BuildTimeScale => GameConfig != null ? Mathf.Max(0.001f, GameConfig.buildTimeScale) : 1.0f;
        public float NearbyBuildSpeedMult => GameConfig != null ? Mathf.Max(1.0f, GameConfig.nearbyBuildSpeedMult) : 2.0f;
        public float PayTickInterval => GameConfig != null ? Mathf.Clamp(GameConfig.payTickInterval, 0.04f, 0.20f) : 0.075f;
        public int CashPerPayTick => GameConfig != null ? Mathf.Max(1, GameConfig.cashPerPayTick) : 10;
        public int MaxShopQueueLength => GameConfig != null ? Mathf.Clamp(GameConfig.maxShopQueueLength, 1, 8) : 5;
        public float ShopQueueSpacing => GameConfig != null ? Mathf.Clamp(GameConfig.shopQueueSpacingMeters, 1.0f, 2.2f) : 1.4f;

        public void ReloadFromResources()
        {
            GameConfig = Resources.Load<GameConfigSO>("Stage1_GameConfig");
            Plots.Clear();
            PlotMap.Clear();
            ResourcesList.Clear();
            Recipes.Clear();

            var plotCsv = Resources.Load<TextAsset>("V10_3/v10_3_plots");
            if (plotCsv != null) ParsePlots(plotCsv.text);

            var resCsv = Resources.Load<TextAsset>("V10_3/v10_3_resources");
            if (resCsv != null) ParseResources(resCsv.text);

            var recCsv = Resources.Load<TextAsset>("V10_3/v10_3_recipes");
            if (recCsv != null) ParseRecipes(recCsv.text);
        }

        public static void ParseMaterialSpec(string spec, List<PlotMaterialRequirement> dest)
        {
            dest.Clear();
            if (string.IsNullOrWhiteSpace(spec)) return;
            string[] parts = spec.Split(';');
            for (int i = 0; i < parts.Length; i++)
            {
                string p = parts[i].Trim();
                if (string.IsNullOrEmpty(p)) continue;
                int colon = p.IndexOf(':');
                if (colon <= 0) continue;
                string key = p.Substring(0, colon).Trim();
                string numStr = p.Substring(colon + 1).Trim();
                if (RanchV10Rules.TryParseResource(key, out RanchV10Resource res) && int.TryParse(numStr, out int qty) && qty > 0)
                {
                    dest.Add(new PlotMaterialRequirement { resource = res, required = qty, deposited = 0 });
                }
            }
        }

        private void ParsePlots(string csv)
        {
            var rows = SplitLines(csv);
            for (int i = 1; i < rows.Count; i++)
            {
                var c = rows[i].Split(',');
                if (c.Length < 14) continue;
                var rec = new V103PlotRecord
                {
                    plotId = c[0].Trim(),
                    day = ParseInt(c[1], 1),
                    displayName = c[2].Trim(),
                    worldX = ParseFloat(c[3], 0f),
                    worldZ = ParseFloat(c[4], 0f),
                    width = ParseFloat(c[5], 6f),
                    depth = ParseFloat(c[6], 5f),
                    obstaclesSpec = c[7].Trim(),
                    cashCost = ParseInt(c[8], 0),
                    materialCostsSpec = c[9].Trim(),
                    buildDurationSec = ParseFloat(c[10], 15f),
                    defaultUnlocked = ParseInt(c[11], 0) != 0,
                    isTeaser = ParseInt(c[12], 0) != 0,
                    prereqPlotId = c[13].Trim(),
                    unlockNote = c.Length > 14 ? c[14].Trim() : string.Empty
                };
                ParseMaterialSpec(rec.materialCostsSpec, rec.parsedMaterials);
                if (!string.IsNullOrEmpty(rec.plotId))
                {
                    Plots.Add(rec);
                    PlotMap[rec.plotId] = rec;
                }
            }
        }

        private void ParseResources(string csv)
        {
            var rows = SplitLines(csv);
            for (int i = 1; i < rows.Count; i++)
            {
                var c = rows[i].Split(',');
                if (c.Length < 13) continue;
                if (!RanchV10Rules.TryParseResource(c[0], out RanchV10Resource res)) continue;
                var rec = new V103ResourceRecord
                {
                    resource = res,
                    displayName = c[1].Trim(),
                    icon = c[2].Trim(),
                    category = c[3].Trim(),
                    toolType = ParseTool(c[4]),
                    toolMinLv = ParseInt(c[5], 1),
                    yieldPerAction = ParseInt(c[6], 1),
                    regrowSeconds = ParseFloat(c[7], 20f),
                    sellPriceG = ParseInt(c[8], 0),
                    palletCap = ParseInt(c[9], 20),
                    unlockDay = ParseInt(c[10], 1),
                    worldX = ParseFloat(c[11], 0f),
                    worldZ = ParseFloat(c[12], 0f)
                };
                if (c.Length >= 15 && RanchV10Rules.TryParseResource(c[13], out RanchV10Resource sec))
                {
                    rec.hasSecondary = true;
                    rec.secondaryResource = sec;
                    rec.secondaryYield = ParseInt(c[14], 1);
                }
                ResourcesList.Add(rec);
            }
        }

        private void ParseRecipes(string csv)
        {
            var rows = SplitLines(csv);
            for (int i = 1; i < rows.Count; i++)
            {
                var c = rows[i].Split(',');
                if (c.Length < 18) continue;
                if (!RanchV10Rules.TryParseResource(c[12], out RanchV10Resource outRes)) continue;
                var rec = new V103RecipeRecord
                {
                    recipeId = c[0].Trim(),
                    machineKey = c[1].Trim(),
                    machineTitle = c[2].Trim(),
                    plotId = c[3].Trim(),
                    worldX = ParseFloat(c[4], 0f),
                    worldZ = ParseFloat(c[5], 0f),
                    inputA = RanchV10Rules.TryParseResource(c[6], out var rA) ? (int)rA : -1,
                    amountA = ParseInt(c[7], 0),
                    inputB = RanchV10Rules.TryParseResource(c[8], out var rB) ? (int)rB : -1,
                    amountB = ParseInt(c[9], 0),
                    inputC = RanchV10Rules.TryParseResource(c[10], out var rC) ? (int)rC : -1,
                    amountC = ParseInt(c[11], 0),
                    outputResource = (int)outRes,
                    outputAmount = ParseInt(c[13], 1),
                    processSec = ParseFloat(c[14], 8f),
                    sellPriceG = ParseInt(c[15], 0),
                    palletKey = c[16].Trim(),
                    unlockDay = ParseInt(c[17], 1)
                };
                Recipes.Add(rec);
            }
        }

        private static List<string> SplitLines(string text)
        {
            var list = new List<string>(32);
            if (string.IsNullOrEmpty(text)) return list;
            string[] raw = text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < raw.Length; i++)
            {
                string line = raw[i].Trim();
                if (!string.IsNullOrEmpty(line) && !line.StartsWith("#")) list.Add(line);
            }
            return list;
        }

        private static int ParseInt(string s, int fallback)
            => int.TryParse(s?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : fallback;

        private static float ParseFloat(string s, float fallback)
            => float.TryParse(s?.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : fallback;

        private static RanchV10Tool ParseTool(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return RanchV10Tool.Mower;
            if (s.IndexOf("Axe", StringComparison.OrdinalIgnoreCase) >= 0) return RanchV10Tool.Axe;
            if (s.IndexOf("Pick", StringComparison.OrdinalIgnoreCase) >= 0) return RanchV10Tool.Pick;
            return RanchV10Tool.Mower;
        }
    }
}
