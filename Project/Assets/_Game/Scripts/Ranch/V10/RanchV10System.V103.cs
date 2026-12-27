using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyMowRanch
{
    public sealed class V103GatherNodeRuntime
    {
        public Transform visual;
        public Vector3 baseScale;
        public string requiredPlotId;
        public int resource;
        public int secondaryResource = -1;
        public int secondaryYield;
        public int yieldPerAction = 2;
        public float regrowSeconds = 30f;
        public float cooldown;
        public float shakeTimer;
        public RanchV10Tool toolType;
        public int toolMinLv = 1;
        public Vector3 Position => visual != null ? visual.position : Vector3.zero;
    }

    public sealed class V103WorkshopRuntime
    {
        public string machineKey;
        public string title;
        public string plotId;
        public Transform pad;
        public bool built;
        public readonly List<V103RecipeRecord> recipes = new List<V103RecipeRecord>(2);
        public readonly int[] inputs = new int[RanchV10Rules.ResourceCount];
        public readonly int[] inbound = new int[RanchV10Rules.ResourceCount];
        public int activeRecipeIdx = -1;
        public float timer;
        public float inputTimer;
        public bool IsWorking => activeRecipeIdx >= 0;
        public Vector3 Position => pad != null ? pad.position : Vector3.zero;
    }

    public sealed class V103SupplyOrderRuntime
    {
        public string id;
        public string title;
        public string padKey;
        public string requiredPlotId;
        public int rewardCashG;
        public int rewardDiamonds;
        public int rewardGoldParts;
        public float voyageDuration;
        public float voyageRemaining;
        public int completedCount;
        public readonly List<PlotMaterialRequirement> items = new List<PlotMaterialRequirement>(4);
        public float depositCooldown;

        public bool IsInVoyage => voyageRemaining > 0f;
        public bool IsFull
        {
            get
            {
                for (int i = 0; i < items.Count; i++)
                    if (items[i].Remaining > 0) return false;
                return items.Count > 0;
            }
        }
    }

    /// <summary>
    /// V10.3 扩展运行模块：
    /// 1. 19 处 EditablePlotZone 三段式开荒状态机协调与存档同步；
    /// 2. 6 大采集线（23 资源）可再生采集节点与手持同量级工具切换表现；
    /// 3. 2→1 / 3→1 复合工坊矩阵（锯木/砖窑/熔炉/食品/绳索/纺织/芝士/果酱榨油）；
    /// 4. 90s 黄金割草车 RV 暴走试用、镇区货运马车大单与 3 大永久交通枢纽补给发车闭环。
    /// </summary>
    public sealed partial class RanchV10System
    {
        private readonly Dictionary<string, EditablePlotZone> _plotZoneMap = new Dictionary<string, EditablePlotZone>(24, StringComparer.OrdinalIgnoreCase);
        private readonly List<V103GatherNodeRuntime> _gatherNodes = new List<V103GatherNodeRuntime>(96);
        private readonly List<V103WorkshopRuntime> _v103Workshops = new List<V103WorkshopRuntime>(8);

        private V103SupplyOrderRuntime _cargoOrder;
        private V103SupplyOrderRuntime _boatSupply;
        private V103SupplyOrderRuntime _trainSupply;

        private float _rvGoldenMowerLeft;
        private float _rvPadHoldTimer;
        private int _goldMowerParts;
        private int _cargoOrdersCompleted;
        private int _boatVoyagesCompleted;
        private int _trainVoyagesCompleted;

        // 手持工具挂点缓存（绝不修改 PlayerFootVisual 根 Transform）
        private Transform _handToolMount;
        private GameObject _handToolSickle;
        private GameObject _handToolAxe;
        private GameObject _handToolPick;
        private float _handToolHideTimer;

        // 枢纽动画初始位姿
        private Vector3 _boatBasePos;
        private bool _hasBoatBase;
        private Vector3 _trainBasePos;
        private bool _hasTrainBase;

        public IReadOnlyList<EditablePlotZone> PlotZones => _nodes.PlotZones;
        public IReadOnlyList<V103WorkshopRuntime> V103Workshops => _v103Workshops;
        public V103SupplyOrderRuntime CargoOrder => _cargoOrder;
        public V103SupplyOrderRuntime BoatSupply => _boatSupply;
        public V103SupplyOrderRuntime TrainSupply => _trainSupply;
        public bool IsRvGoldenMowerActive => _rvGoldenMowerLeft > 0f;
        public float RvGoldenMowerLeft => _rvGoldenMowerLeft;
        public int GoldMowerParts => _goldMowerParts;
        public int CompletedPlotZoneCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < _nodes.PlotZones.Count; i++)
                    if (_nodes.PlotZones[i].stage == PlotUnlockStage.Completed) c++;
                return c;
            }
        }

        public EditablePlotZone GetPlotZone(string plotId)
        {
            if (string.IsNullOrEmpty(plotId)) return null;
            _plotZoneMap.TryGetValue(plotId, out var zone);
            return zone;
        }

        public bool IsPlotZoneCompleted(string plotId)
        {
            if (string.IsNullOrEmpty(plotId)) return true;
            return _plotZoneMap.TryGetValue(plotId, out var zone) ? zone.stage == PlotUnlockStage.Completed : true;
        }

        private void InitializeV103(RanchV10SaveData save)
        {
            var cfg = RanchV103Config.Load();
            _plotZoneMap.Clear();
            _gatherNodes.Clear();
            _v103Workshops.Clear();
            _rvGoldenMowerLeft = 0f;
            _rvPadHoldTimer = 0f;
            _cargoOrdersCompleted = save != null ? Mathf.Max(0, save.cargoOrdersCompleted) : 0;
            _boatVoyagesCompleted = save != null ? Mathf.Max(0, save.boatVoyagesCompleted) : 0;
            _trainVoyagesCompleted = save != null ? Mathf.Max(0, save.trainVoyagesCompleted) : 0;
            _goldMowerParts = save != null ? Mathf.Max(0, save.goldMowerParts) : 0;

            var snapMap = new Dictionary<string, EditablePlotZoneSnapshot>(24, StringComparer.OrdinalIgnoreCase);
            if (save?.plotZones != null)
            {
                for (int i = 0; i < save.plotZones.Length; i++)
                    if (save.plotZones[i] != null && !string.IsNullOrEmpty(save.plotZones[i].plotId))
                        snapMap[save.plotZones[i].plotId] = save.plotZones[i];
            }

            for (int i = 0; i < _nodes.PlotZones.Count; i++)
            {
                var zone = _nodes.PlotZones[i];
                _plotZoneMap[zone.plotId] = zone;
                snapMap.TryGetValue(zone.plotId, out var snap);
                zone.OnCompleted -= HandlePlotZoneCompleted;
                zone.OnCompleted += HandlePlotZoneCompleted;
                zone.InitializeRuntime(snap, applyCsvDefaults: true);
            }

            BuildV103Workshops(cfg);
            BuildV103GatherNodes(cfg);
            BuildV103SupplySinks();

            // 同步已完工 PlotZone 状态至传统 V10 建筑/机台/桥梁标志
            for (int i = 0; i < _nodes.PlotZones.Count; i++)
                if (_nodes.PlotZones[i].stage == PlotUnlockStage.Completed)
                    SyncPlotCompletionEffects(_nodes.PlotZones[i], fromInit: true);
            // 同步传统 Construction 已完成状态至对应 PlotZone（向后兼容旧存档及 V10 测试）
            if (CanteenLevel >= 1 && _plotZoneMap.TryGetValue("plot_canteen_lv1", out var cantZone) && cantZone.stage != PlotUnlockStage.Completed)
                cantZone.CompleteImmediately(null);

            if (_nodes.HubBoatVisual != null)
            {
                _boatBasePos = _nodes.HubBoatVisual.position;
                _hasBoatBase = true;
            }
            if (_nodes.HubTrainVisual != null)
            {
                _trainBasePos = _nodes.HubTrainVisual.position;
                _hasTrainBase = true;
            }
            EnsureHandheldToolRig();
            CombineStaticDecorForWebGL();
        }

        private bool _staticDecorCombined;
        private void CombineStaticDecorForWebGL()
        {
            if (_staticDecorCombined) return;
            _staticDecorCombined = true;
            string[] staticRoots =
            {
                "Perimeter_Forest_And_Decor",
                "NorthCurvedRailway_Landscape",
                "Creek_Banks",
                "Shop_Pavilion",
                "SubPlot_Wheat_1",
                "SubPlot_Clover_1",
                "SubPlot_Alfalfa_1"
            };
            for (int i = 0; i < staticRoots.Length; i++)
            {
                var go = GameObject.Find(staticRoots[i]);
                if (go != null) StaticBatchingUtility.Combine(go);
            }
        }

        private void BuildV103Workshops(RanchV103Config cfg)
        {
            var map = new Dictionary<string, V103WorkshopRuntime>(8, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < cfg.Recipes.Count; i++)
            {
                var r = cfg.Recipes[i];
                if (!map.TryGetValue(r.machineKey, out var ws))
                {
                    string padKey = MapMachineKeyToPadKey(r.machineKey);
                    _nodes.Pads.TryGetValue(padKey, out Transform pad);
                    ws = new V103WorkshopRuntime
                    {
                        machineKey = r.machineKey,
                        title = r.machineTitle,
                        plotId = r.plotId,
                        pad = pad,
                        built = IsPlotZoneCompleted(r.plotId)
                    };
                    map[r.machineKey] = ws;
                    _v103Workshops.Add(ws);
                }
                ws.recipes.Add(r);
            }
        }

        private static string MapMachineKeyToPadKey(string machineKey)
        {
            switch (machineKey)
            {
                case "sawmill": return "Pad_Machine_Sawmill";
                case "kiln": return "Pad_Machine_Kiln";
                case "smelter": return "Pad_Machine_Smelter";
                case "bakery": return "Pad_Machine_Bakery";
                case "rope": return "Pad_Machine_Rope";
                case "loom": return "Pad_Machine_Loom";
                case "cheese": return "Pad_Machine_Cheese";
                case "jamoil": return "Pad_Machine_JamOil";
                default: return "Pad_Machine_" + machineKey;
            }
        }

        private void BuildV103GatherNodes(RanchV103Config cfg)
        {
            if (_nodes.GatherNodesRoot == null) return;
            var resMap = new Dictionary<RanchV10Resource, V103ResourceRecord>(32);
            for (int i = 0; i < cfg.ResourcesList.Count; i++) resMap[cfg.ResourcesList[i].resource] = cfg.ResourcesList[i];

            for (int i = 0; i < _nodes.GatherNodesRoot.childCount; i++)
            {
                Transform child = _nodes.GatherNodesRoot.GetChild(i);
                if (child == null) continue;
                if (!TryClassifyGatherNode(child.name, out RanchV10Resource res, out string reqPlot)) continue;
                resMap.TryGetValue(res, out var rec);
                _gatherNodes.Add(new V103GatherNodeRuntime
                {
                    visual = child,
                    baseScale = child.localScale,
                    requiredPlotId = reqPlot,
                    resource = (int)res,
                    secondaryResource = rec != null && rec.hasSecondary ? (int)rec.secondaryResource : -1,
                    secondaryYield = rec != null ? rec.secondaryYield : 0,
                    yieldPerAction = rec != null ? Mathf.Max(1, rec.yieldPerAction) : 2,
                    regrowSeconds = rec != null ? Mathf.Max(8f, rec.regrowSeconds) : 30f,
                    toolType = rec != null ? rec.toolType : RanchV10Tool.Mower,
                    toolMinLv = rec != null ? Mathf.Max(1, rec.toolMinLv) : 1
                });
            }
        }

        private static bool TryClassifyGatherNode(string nodeName, out RanchV10Resource res, out string plotId)
        {
            res = RanchV10Resource.Wheat;
            plotId = "";
            if (string.IsNullOrEmpty(nodeName)) return false;
            if (nodeName.StartsWith("Gather_PineLog")) { res = RanchV10Resource.Log; plotId = "plot_sawmill"; return true; }
            if (nodeName.StartsWith("Gather_Stone")) { res = RanchV10Resource.Stone; plotId = "plot_quarry_clay"; return true; }
            if (nodeName.StartsWith("Gather_CopperIron")) { res = RanchV10Resource.CopperIron; plotId = "plot_quarry_clay"; return true; }
            if (nodeName.StartsWith("Gather_Coal")) { res = RanchV10Resource.Coal; plotId = "plot_quarry_clay"; return true; }
            if (nodeName.StartsWith("Gather_RedClay")) { res = RanchV10Resource.RedClay; plotId = "plot_quarry_clay"; return true; }
            if (nodeName.StartsWith("Gather_Fish")) { res = RanchV10Resource.Fish; plotId = "plot_fishing_cart"; return true; }
            if (nodeName.StartsWith("Gather_Hardwood")) { res = RanchV10Resource.Hardwood; plotId = "plot_hardwood_bamboo"; return true; }
            if (nodeName.StartsWith("Gather_Bamboo")) { res = RanchV10Resource.Bamboo; plotId = "plot_hardwood_bamboo"; return true; }
            if (nodeName.StartsWith("Gather_Berry")) { res = RanchV10Resource.Berry; plotId = "plot_hardwood_bamboo"; return true; }
            if (nodeName.StartsWith("Gather_Reed")) { res = RanchV10Resource.Reed; plotId = "plot_reed_rope"; return true; }
            if (nodeName.StartsWith("Gather_Honey")) { res = RanchV10Resource.Honey; plotId = "plot_reed_rope"; return true; }
            if (nodeName.StartsWith("Gather_Citrus")) { res = RanchV10Resource.Citrus; plotId = "plot_north_east_pasture"; return true; }
            if (nodeName.StartsWith("Gather_Cotton")) { res = RanchV10Resource.Cotton; plotId = "plot_highland_crops"; return true; }
            if (nodeName.StartsWith("Gather_Sunflower")) { res = RanchV10Resource.Sunflower; plotId = "plot_highland_crops"; return true; }
            return false;
        }

        private void BuildV103SupplySinks()
        {
            _cargoOrder = new V103SupplyOrderRuntime
            {
                id = "cargo_cart",
                title = "镇区货运大单",
                padKey = "Pad_CargoCart",
                requiredPlotId = "plot_fishing_cart",
                voyageDuration = 12f,
                completedCount = _cargoOrdersCompleted
            };
            RollNextCargoOrder();

            _boatSupply = new V103SupplyOrderRuntime
            {
                id = "boat_pier",
                title = "阳光海岛出海补给",
                padKey = "Pad_Hub_BoatSupply",
                requiredPlotId = "plot_boat_pier",
                rewardCashG = 680,
                rewardGoldParts = 1,
                voyageDuration = 45f,
                completedCount = _boatVoyagesCompleted
            };
            ResetBoatSupplyItems();

            _trainSupply = new V103SupplyOrderRuntime
            {
                id = "train_station",
                title = "晶石矿谷燃煤专列",
                padKey = "Pad_Hub_TrainCoal",
                requiredPlotId = "plot_train_station",
                rewardCashG = 1250,
                rewardDiamonds = 3,
                voyageDuration = 60f,
                completedCount = _trainVoyagesCompleted
            };
            ResetTrainSupplyItems();
        }

        private void RollNextCargoOrder()
        {
            _cargoOrder.items.Clear();
            int tier = _cargoOrder.completedCount % 3;
            if (tier == 0)
            {
                _cargoOrder.items.Add(new PlotMaterialRequirement { resource = RanchV10Resource.Plank, required = 8 });
                _cargoOrder.items.Add(new PlotMaterialRequirement { resource = RanchV10Resource.Cake, required = 3 });
                _cargoOrder.items.Add(new PlotMaterialRequirement { resource = RanchV10Resource.Stone, required = 6 });
                _cargoOrder.rewardCashG = 420;
            }
            else if (tier == 1)
            {
                _cargoOrder.items.Add(new PlotMaterialRequirement { resource = RanchV10Resource.RedBrick, required = 6 });
                _cargoOrder.items.Add(new PlotMaterialRequirement { resource = RanchV10Resource.GrilledFish, required = 3 });
                _cargoOrder.items.Add(new PlotMaterialRequirement { resource = RanchV10Resource.Sweater, required = 2 });
                _cargoOrder.rewardCashG = 860;
            }
            else
            {
                _cargoOrder.items.Add(new PlotMaterialRequirement { resource = RanchV10Resource.IronIngot, required = 6 });
                _cargoOrder.items.Add(new PlotMaterialRequirement { resource = RanchV10Resource.Rope, required = 4 });
                _cargoOrder.items.Add(new PlotMaterialRequirement { resource = RanchV10Resource.BerryJam, required = 2 });
                _cargoOrder.rewardCashG = 1480;
            }
        }

        private void ResetBoatSupplyItems()
        {
            _boatSupply.items.Clear();
            _boatSupply.items.Add(new PlotMaterialRequirement { resource = RanchV10Resource.Plank, required = 6 });
            _boatSupply.items.Add(new PlotMaterialRequirement { resource = RanchV10Resource.Rope, required = 4 });
            _boatSupply.items.Add(new PlotMaterialRequirement { resource = RanchV10Resource.GrilledFish, required = 2 });
        }

        private void ResetTrainSupplyItems()
        {
            _trainSupply.items.Clear();
            _trainSupply.items.Add(new PlotMaterialRequirement { resource = RanchV10Resource.Coal, required = 6 });
            _trainSupply.items.Add(new PlotMaterialRequirement { resource = RanchV10Resource.IronIngot, required = 4 });
            _trainSupply.items.Add(new PlotMaterialRequirement { resource = RanchV10Resource.Cheese, required = 2 });
        }

        private void HandlePlotZoneCompleted(EditablePlotZone zone)
        {
            SyncPlotCompletionEffects(zone, fromInit: false);
            ApplyAllVisibility();
            SyncGrassUnlocks();
            RefreshActivePads();
        }

        private void SyncPlotCompletionEffects(EditablePlotZone zone, bool fromInit)
        {
            if (zone == null) return;
            string id = zone.plotId;
            for (int i = 0; i < _v103Workshops.Count; i++)
                if (string.Equals(_v103Workshops[i].plotId, id, StringComparison.OrdinalIgnoreCase))
                    _v103Workshops[i].built = true;

            if (id == "plot_sawmill") SetMachineBuilt("sawmill");
            else if (id == "plot_canteen_lv1") CanteenLevel = Mathf.Max(CanteenLevel, 1);
            else if (id == "plot_blacksmith_food") SetMachineBuilt("bakery");
            else if (id == "plot_bridge_left") MarkLegacyConstructionCompleted("bridge_left");
            else if (id == "plot_north_west_pasture") SetMachineBuilt("loom");
            else if (id == "plot_red_barn") BarnBuilt = true;
            else if (id == "plot_bridge_right") MarkLegacyConstructionCompleted("bridge_right");
            else if (id == "plot_north_east_pasture") SetMachineBuilt("cheese");
        }

        private void SetMachineBuilt(string key)
        {
            var m = GetMachine(key);
            if (m != null) m.built = true;
        }

        private void MarkLegacyConstructionCompleted(string id)
        {
            var c = GetConstruction(id);
            if (c != null) { c.started = true; c.completed = true; c.remaining = 0f; }
        }

        private void TickV103(float dt, bool modalOpen)
        {
            if (_rvGoldenMowerLeft > 0f)
            {
                _rvGoldenMowerLeft = Mathf.Max(0f, _rvGoldenMowerLeft - dt);
                if (_rvGoldenMowerLeft <= 0f)
                    _gm.ShowToast("🚜 90秒黄金割草车试用结束！恢复徒步手持模式");
            }

            if (_handToolHideTimer > 0f)
            {
                _handToolHideTimer -= dt;
                if (_handToolHideTimer <= 0f) SetActiveHandheldTool(null);
            }

            // 1. Tick all 19 EditablePlotZone state machines (even with modal closed / open)
            Vector3 playerPos = _gm.PlayerPos;
            RanchV10Tool? requestedTool = null;
            for (int i = 0; i < _nodes.PlotZones.Count; i++)
            {
                _nodes.PlotZones[i].TickRuntime(dt, playerPos, this, _gm, out RanchV10Tool? zTool);
                if (zTool.HasValue) requestedTool = zTool;
            }
            if (requestedTool.HasValue) ShowHandheldToolBriefly(requestedTool.Value);

            // 2. Tick V10.3 compound multi-recipe workshops
            TickV103Workshops(dt);

            // 3. Tick V10.3 gather nodes regrow & interactions
            TickV103GatherNodes(dt, modalOpen, playerPos);

            // 4. Tick Cargo Wagon + Boat Pier + Train Station voyages & animations
            TickSupplySink(_cargoOrder, dt, modalOpen, playerPos, null, false, Vector3.zero, Vector3.zero);
            TickSupplySink(_boatSupply, dt, modalOpen, playerPos, _nodes.HubBoatVisual, _hasBoatBase, _boatBasePos, new Vector3(11f, 0f, 0.5f));
            TickSupplySink(_trainSupply, dt, modalOpen, playerPos, _nodes.HubTrainVisual, _hasTrainBase, _trainBasePos, new Vector3(24f, 0f, 0f));

            // 5. Tick 90s Golden Mower RV trial pad
            if (!modalOpen && _rvGoldenMowerLeft <= 0f && _nodes.TryPadPosition("Pad_RvTrial", out Vector3 rvPos))
            {
                if (FlatDistance(playerPos, rvPos) <= 1.85f)
                {
                    _rvPadHoldTimer += dt;
                    if (_rvPadHoldTimer >= 0.45f)
                    {
                        _rvPadHoldTimer = 0f;
                        ActivateRvGoldenMowerTrial();
                    }
                }
                else _rvPadHoldTimer = 0f;
            }
        }

        private void TickV103Workshops(float dt)
        {
            float speed = _waterwheelLeft > 0f ? 2f : 1f;
            Vector3 playerPos = _gm.PlayerPos;
            for (int i = 0; i < _v103Workshops.Count; i++)
            {
                var ws = _v103Workshops[i];
                if (!ws.built) ws.built = IsPlotZoneCompleted(ws.plotId);
                if (!ws.built) continue;

                // 靠近工坊自动投入所需配方原料
                if (ws.pad != null && FlatDistance(playerPos, ws.Position) <= 2.0f)
                {
                    ws.inputTimer -= dt;
                    if (ws.inputTimer <= 0f)
                    {
                        ws.inputTimer = 0.09f;
                        int depositRes = FindNeededWorkshopInput(ws);
                        if (depositRes >= 0 && Bag[depositRes] > 0)
                        {
                            Bag[depositRes]--;
                            ws.inbound[depositRes]++;
                            var capturedWs = ws;
                            int capturedRes = depositRes;
                            SpawnResourceFlight(playerPos + Vector3.up, ws.Position + Vector3.up * 0.8f, depositRes, () =>
                            {
                                capturedWs.inbound[capturedRes] = Mathf.Max(0, capturedWs.inbound[capturedRes] - 1);
                                capturedWs.inputs[capturedRes] = Mathf.Min(16, capturedWs.inputs[capturedRes] + 1);
                            });
                            _gm.V10PlayPop(2);
                        }
                    }
                }

                // 自动选择满足原料且目标托盘未满的配方进行 2→1 / 3→1 复合加工
                if (ws.activeRecipeIdx < 0)
                {
                    for (int r = 0; r < ws.recipes.Count; r++)
                    {
                        if (CanRunWorkshopRecipe(ws, ws.recipes[r]))
                        {
                            ws.activeRecipeIdx = r;
                            ws.timer = 0f;
                            break;
                        }
                    }
                }
                if (ws.activeRecipeIdx >= 0)
                {
                    var rec = ws.recipes[ws.activeRecipeIdx];
                    if (!CanRunWorkshopRecipe(ws, rec))
                    {
                        ws.activeRecipeIdx = -1;
                        ws.timer = 0f;
                        continue;
                    }
                    ws.timer += dt * speed;
                    if (ws.timer >= rec.processSec)
                    {
                        ws.timer = 0f;
                        if (rec.inputA >= 0) ws.inputs[rec.inputA] = Mathf.Max(0, ws.inputs[rec.inputA] - rec.amountA);
                        if (rec.inputB >= 0) ws.inputs[rec.inputB] = Mathf.Max(0, ws.inputs[rec.inputB] - rec.amountB);
                        if (rec.inputC >= 0) ws.inputs[rec.inputC] = Mathf.Max(0, ws.inputs[rec.inputC] - rec.amountC);
                        int outRes = rec.outputResource;
                        int outAmt = Mathf.Max(1, rec.outputAmount);
                        Vector3 palletPos = _nodes.PalletPosition(outRes);
                        if (palletPos.sqrMagnitude < 0.01f) palletPos = ws.Position + Vector3.right * 1.4f;
                        SpawnResourceFlight(ws.Position + Vector3.up, palletPos + Vector3.up * 0.35f, outRes, () =>
                        {
                            int added = AddPallet(outRes, outAmt);
                            if (added < outAmt) AddToBagOrOverflow(outRes, outAmt - added);
                        });
                        ws.activeRecipeIdx = -1;
                    }
                }
            }
        }

        private int FindNeededWorkshopInput(V103WorkshopRuntime ws)
        {
            for (int r = 0; r < ws.recipes.Count; r++)
            {
                var rec = ws.recipes[r];
                if (rec.inputA >= 0 && Bag[rec.inputA] > 0 && ws.inputs[rec.inputA] + ws.inbound[rec.inputA] < 12) return rec.inputA;
                if (rec.inputB >= 0 && Bag[rec.inputB] > 0 && ws.inputs[rec.inputB] + ws.inbound[rec.inputB] < 12) return rec.inputB;
                if (rec.inputC >= 0 && Bag[rec.inputC] > 0 && ws.inputs[rec.inputC] + ws.inbound[rec.inputC] < 12) return rec.inputC;
            }
            return -1;
        }

        private bool CanRunWorkshopRecipe(V103WorkshopRuntime ws, V103RecipeRecord rec)
        {
            if (rec.inputA >= 0 && ws.inputs[rec.inputA] < rec.amountA) return false;
            if (rec.inputB >= 0 && ws.inputs[rec.inputB] < rec.amountB) return false;
            if (rec.inputC >= 0 && ws.inputs[rec.inputC] < rec.amountC) return false;
            int palletIdx = RanchV10Rules.FindPalletIndexForResource(rec.outputResource);
            if (palletIdx >= 0 && palletIdx < Pallets.Count)
                return Pallets[palletIdx].count + rec.outputAmount <= Pallets[palletIdx].Capacity;
            return true;
        }

        private void TickV103GatherNodes(float dt, bool modalOpen, Vector3 playerPos)
        {
            for (int i = 0; i < _gatherNodes.Count; i++)
            {
                var node = _gatherNodes[i];
                if (node.visual == null) continue;
                bool unlocked = IsPlotZoneCompleted(node.requiredPlotId);
                if (node.visual.gameObject.activeSelf != unlocked)
                    node.visual.gameObject.SetActive(unlocked);
                if (!unlocked) continue;

                if (node.cooldown > 0f)
                {
                    node.cooldown = Mathf.Max(0f, node.cooldown - dt);
                    float regrow = 1f - Mathf.Clamp01(node.cooldown / Mathf.Max(1f, node.regrowSeconds));
                    float scaleMult = 0.25f + 0.75f * regrow;
                    node.visual.localScale = node.baseScale * scaleMult;
                    continue;
                }
                if (node.shakeTimer > 0f)
                {
                    node.shakeTimer = Mathf.Max(0f, node.shakeTimer - dt * 4f);
                    float pulse = 1f + Mathf.Sin(node.shakeTimer * Mathf.PI) * 0.18f;
                    node.visual.localScale = node.baseScale * pulse;
                }
                else
                {
                    node.visual.localScale = node.baseScale;
                }

                if (modalOpen) continue;
                if (FlatDistance(playerPos, node.Position) > 1.85f) continue;

                ShowHandheldToolBriefly(node.toolType);
                node.cooldown = node.regrowSeconds;
                node.shakeTimer = 1f;

                int res = node.resource;
                int qty = node.yieldPerAction;
                for (int k = 0; k < qty; k++)
                {
                    SpawnResourceFlight(node.Position + Vector3.up * 0.9f, playerPos + Vector3.up, res, () =>
                    {
                        AddToBagOrOverflow(res, 1);
                        _gm.NotifyUiDirty();
                    }, true);
                }
                if (node.secondaryResource >= 0 && node.secondaryYield > 0)
                {
                    int sec = node.secondaryResource;
                    int sy = node.secondaryYield;
                    SpawnResourceFlight(node.Position + Vector3.up * 1.0f, playerPos + Vector3.up, sec, () =>
                    {
                        AddToBagOrOverflow(sec, sy);
                        _gm.NotifyUiDirty();
                    }, true);
                }
                _gm.V10PlayObstacleHit(node.Position + Vector3.up * 0.6f, node.toolType != RanchV10Tool.Pick);
                _gm.AddPopup(node.Position + Vector3.up * 1.4f, $"+{qty}{RanchV10Rules.ResourceIcons[res]} {RanchV10Rules.ResourceNames[res]}", new Color(0.98f, 0.96f, 0.72f));
            }
        }

        private void TickSupplySink(V103SupplyOrderRuntime order, float dt, bool modalOpen, Vector3 playerPos, Transform vehicleVisual, bool hasBasePos, Vector3 basePos, Vector3 departDelta)
        {
            if (order == null || !IsPlotZoneCompleted(order.requiredPlotId)) return;

            if (order.voyageRemaining > 0f)
            {
                order.voyageRemaining = Mathf.Max(0f, order.voyageRemaining - dt);
                if (vehicleVisual != null && hasBasePos)
                {
                    float u = 1f - (order.voyageRemaining / Mathf.Max(1f, order.voyageDuration));
                    float slide = u < 0.5f ? Mathf.SmoothStep(0f, 1f, u * 2f) : Mathf.SmoothStep(1f, 0f, (u - 0.5f) * 2f);
                    vehicleVisual.position = basePos + departDelta * slide;
                }
                if (order.voyageRemaining <= 0f)
                {
                    if (vehicleVisual != null && hasBasePos) vehicleVisual.position = basePos;
                    order.completedCount++;
                    _gm.Gold += order.rewardCashG;
                    if (order.rewardDiamonds > 0) _gm.Diamonds += order.rewardDiamonds;
                    if (order.rewardGoldParts > 0) _goldMowerParts += order.rewardGoldParts;
                    if (order == _cargoOrder) { _cargoOrdersCompleted = order.completedCount; RollNextCargoOrder(); }
                    else if (order == _boatSupply) { _boatVoyagesCompleted = order.completedCount; ResetBoatSupplyItems(); }
                    else if (order == _trainSupply) { _trainVoyagesCompleted = order.completedCount; ResetTrainSupplyItems(); }

                    _nodes.TryPadPosition(order.padKey, out Vector3 popPos);
                    _gm.V10CashPicked(popPos + Vector3.up * 0.6f, order.rewardCashG);
                    _gm.ShowToast($"🎉 {order.title} 结算完成！获得绿色钞票 +{order.rewardCashG}G");
                    _gm.SaveAutoNow();
                    _gm.NotifyUiDirty();
                }
                return;
            }

            if (modalOpen || !_nodes.TryPadPosition(order.padKey, out Vector3 padPos)) return;
            if (FlatDistance(playerPos, padPos) > 2.0f) { order.depositCooldown = 0f; return; }

            order.depositCooldown -= dt;
            if (order.depositCooldown > 0f) return;
            order.depositCooldown = 0.08f;

            for (int i = 0; i < order.items.Count; i++)
            {
                var req = order.items[i];
                if (req.Remaining <= 0) continue;
                int res = (int)req.resource;
                if (TryConsumeForBuild(res, 1))
                {
                    req.deposited++;
                    SpawnVisualResourceArc(playerPos + Vector3.up, padPos + Vector3.up * 0.5f, res);
                    _gm.V10PlayPop(3 + i);
                    _gm.NotifyUiDirty();
                    break;
                }
            }

            if (order.IsFull)
            {
                order.voyageRemaining = order.voyageDuration;
                _gm.V10PlayUpgrade(padPos + Vector3.up);
                _gm.ShowToast($"🚀 {order.title} 装填满载已发车！返程耗时 {RanchV10Rules.FormatTime(order.voyageDuration)}");
                _gm.NotifyUiDirty();
            }
        }

        public void ActivateRvGoldenMowerTrial()
        {
            var cfg = RanchV103Config.Load();
            float dur = cfg.GameConfig != null ? cfg.GameConfig.rvTrialDurationSeconds : 90f;
            _rvGoldenMowerLeft = dur;
            _gm.ShowToast($"🚜 黄金割草车限时暴走启动（{dur:0}s）！3倍宽幅 + 2倍移速 + 自动吸草不占背包");
            _gm.V10PlayUpgrade(_gm.PlayerPos + Vector3.up);
            _gm.NotifyUiDirty();
        }

        public bool TryConsumeForBuild(int resource, int amount)
        {
            if (resource < 0 || resource >= Bag.Length || amount <= 0) return false;
            int total = Bag[resource] + (BarnBuilt ? Barn[resource] : 0);
            if (total < amount) return false;
            int fromBag = Mathf.Min(Bag[resource], amount);
            Bag[resource] -= fromBag;
            int rem = amount - fromBag;
            if (rem > 0 && BarnBuilt) Barn[resource] -= rem;
            return true;
        }

        public void SpawnVisualCashArc(Vector3 start, Vector3 end)
        {
            SpawnCashFlight(start, end, null, trackPlayer: false);
        }

        public void SpawnVisualResourceArc(Vector3 start, Vector3 end, int resource)
        {
            SpawnResourceFlight(start, end, resource, null, trackPlayer: false);
        }

        public void ShowHandheldToolBriefly(RanchV10Tool tool)
        {
            EnsureHandheldToolRig();
            SetActiveHandheldTool(tool);
            _handToolHideTimer = 0.70f;
        }

        private void EnsureHandheldToolRig()
        {
            if (_handToolMount != null || _gm.Bindings?.playerFootVisual == null) return;
            Transform existing = _gm.Bindings.playerFootVisual.Find("V103_HandheldToolMount");
            if (existing != null)
            {
                _handToolMount = existing;
                _handToolSickle = existing.Find("Tool_Sickle")?.gameObject;
                _handToolAxe = existing.Find("Tool_Axe")?.gameObject;
                _handToolPick = existing.Find("Tool_Pick")?.gameObject;
                SetActiveHandheldTool(null);
                return;
            }
            var mount = new GameObject("V103_HandheldToolMount").transform;
            mount.SetParent(_gm.Bindings.playerFootVisual, false);
            mount.localPosition = new Vector3(0.36f, 0.72f, 0.34f);
            mount.localRotation = Quaternion.Euler(18f, 0f, -16f);
            _handToolMount = mount;

            _handToolSickle = CreateLightweightToolProp(mount, "Tool_Sickle", new Color(0.84f, 0.88f, 0.92f), new Vector3(0.08f, 0.45f, 0.28f));
            _handToolAxe = CreateLightweightToolProp(mount, "Tool_Axe", new Color(0.55f, 0.34f, 0.18f), new Vector3(0.10f, 0.50f, 0.18f));
            _handToolPick = CreateLightweightToolProp(mount, "Tool_Pick", new Color(0.45f, 0.50f, 0.58f), new Vector3(0.32f, 0.48f, 0.10f));
            SetActiveHandheldTool(null);
        }

        private GameObject CreateLightweightToolProp(Transform parent, string name, Color color, Vector3 size)
        {
            Transform t = _gm.V10SpawnPrimitive(name, PrimitiveType.Cube, Vector3.zero, size, color);
            if (t == null) return null;
            t.SetParent(parent, false);
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            var r = t.GetComponent<Renderer>();
            if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t.gameObject;
        }

        private void SetActiveHandheldTool(RanchV10Tool? tool)
        {
            if (_handToolSickle != null) _handToolSickle.SetActive(tool == RanchV10Tool.Mower);
            if (_handToolAxe != null) _handToolAxe.SetActive(tool == RanchV10Tool.Axe);
            if (_handToolPick != null) _handToolPick.SetActive(tool == RanchV10Tool.Pick);
        }

        private void FillV103Save(RanchV10SaveData save)
        {
            if (save == null) return;
            save.version = 1030;
            save.cargoOrdersCompleted = _cargoOrdersCompleted;
            save.boatVoyagesCompleted = _boatVoyagesCompleted;
            save.trainVoyagesCompleted = _trainVoyagesCompleted;
            save.goldMowerParts = _goldMowerParts;
            if (_nodes.PlotZones.Count > 0)
            {
                save.plotZones = new EditablePlotZoneSnapshot[_nodes.PlotZones.Count];
                for (int i = 0; i < _nodes.PlotZones.Count; i++)
                    save.plotZones[i] = _nodes.PlotZones[i].CaptureSnapshot();
            }
        }
    }
}
