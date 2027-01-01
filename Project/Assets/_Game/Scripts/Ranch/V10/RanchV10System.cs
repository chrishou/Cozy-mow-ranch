using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyMowRanch
{
    public sealed class V10PalletRuntime
    {
        public int resource;
        public Transform anchor;
        public Vector3 Position => anchor != null ? anchor.position : Vector3.zero;
        public int count;
        public int Capacity => RanchV10Rules.PalletCapacity(resource);
        public float collectTimer;
        public Transform[] visualSlots;
        public int visibleCount = -1;
        public float bounceTimer;
    }

    public sealed class V10GroundToken
    {
        public Transform visual;
        public Vector3 pos;
        public float age;
        public Vector3 baseScale = Vector3.one;
        public bool golden;
    }

    public sealed class V10PenRuntime
    {
        public string key;
        public int group;
        public int inputResource;
        public int outputResource;
        public Transform pad;
        public Vector3 troughPos;
        public Vector3 eatAnchorPos;
        public Transform feedFillVisual;
        public Vector3 feedFillBaseScale = Vector3.one;
        public float troughBounceTimer;
        public int feed;
        public int feedInFlight;
        public int FeedCapacity => 16;
        public float timer;
        public float processSeconds;
        public float fertilizerBoostLeft;
        public readonly List<Rect> walkRects = new List<Rect>(3);
        public readonly List<Rect> obstacleRects = new List<Rect>(6);
        public readonly List<V10AnimalRuntime> animals = new List<V10AnimalRuntime>(7);
        public readonly List<V10GroundToken> groundEggs = new List<V10GroundToken>(12);
        public readonly List<V10GroundToken> poops = new List<V10GroundToken>(6);
    }

    public sealed class V10AnimalRuntime
    {
        public Transform visual;
        public Vector3 position;
        public Vector3 target;
        public float yawDeg;
        public float wanderTimer;
        public int plotIndex;
        public string state = "hungry";
        public float eatTimer;
        public float prodTimer;
        public float readyAutoTimer;
        public float stuckCheckTimer;
        public float idleUntil;
        public Vector3 lastStuckPos;
        public Vector3 baseScale = Vector3.one;
        public Transform shadowVisual;
        public Vector3 shadowBaseLocalScale = Vector3.one;
        public Transform woolShell;
        public Vector3 woolBaseScale = Vector3.one;
        public Animator anim;
        public bool animParamsCached;
        public bool hasAnimIsMoving;
        public bool hasAnimIsEating;
        public float joyHopTimer;
        internal Transform henHead;
    }

    public sealed class V10MachineRuntime
    {
        public string key;
        public string title;
        public string constructionId;
        public Transform pad;
        public int inputA;
        public int inputB;
        public int amountA;
        public int amountB;
        public int outputResource;
        public int outputAmount;
        public float processSeconds;
        public bool built;
        public float timer;
        public readonly int[] inputs = new int[RanchV10Rules.ResourceCount];
        public readonly int[] inbound = new int[RanchV10Rules.ResourceCount];
        public float inputTimer;
        public bool IsWorking { get; set; }
        public Vector3 Position => pad != null ? pad.position : Vector3.zero;
    }

    public sealed class V10ShelfRuntime
    {
        public int id;
        public Transform pad;
        public bool unlocked;
        public readonly int[] items = new int[RanchV10Rules.ResourceCount];
        public readonly int[] inbound = new int[RanchV10Rules.ResourceCount];
        public float stockTimer;
        public int Capacity => 24;
        public Transform[] visualSlots;
        public int[] visualResources;
        public int visibleCount = -1;
        public Vector3 Position => pad != null ? pad.position : Vector3.zero;
        public int Total
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < items.Length; i++) sum += items[i];
                return sum;
            }
        }
        public int InboundTotal
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < inbound.Length; i++) sum += inbound[i];
                return sum;
            }
        }
    }

    public sealed class V10ConstructionRuntime
    {
        public RanchV10ConstructionDefinition definition;
        public Transform pad;
        public int goldDeposited;
        public readonly int[] deposited = new int[RanchV10Rules.ResourceCount];
        public bool started;
        public bool completed;
        public float remaining;
        public float duration;
        public bool adHalved;
        public float Progress => !started ? 0f : (completed ? 1f : 1f - Mathf.Clamp01(remaining / Mathf.Max(0.01f, duration)));
        public Vector3 Position => pad != null ? pad.position : Vector3.zero;
    }

    public sealed class V10WorkerRuntime
    {
        public int assignment;
        public float stamina = 100f;
        public float buffLeft;
        public string state = "ToCrop";
        public Vector3 position;
        public Vector3 target;
        public Transform visual;
        public CozyMeshyPlayerMotion motion;
        public int targetTuft = -1;
        public int carried;
        public float actionTimer;
        public float retargetTimer;
        public bool snackConsumed;
        public bool snackAteApple;
        public float idleNoticeTimer;
        public Vector3 Position => position;
        public string StatusText => state == "Resting" ? $"休息 {Mathf.RoundToInt(stamina)}%" : (state == "IdleFull" ? "托盘满载 · 发呆" : (state == "ToCanteen" ? "返回食堂" : $"体力 {Mathf.RoundToInt(stamina)}%"));
    }

    public sealed class V10ObstacleRuntime
    {
        public string key;
        public string group;
        public int groupIndex = -1;
        public int subplotIndex = -1;
        public Transform visual;
        public RanchV10Tool tool;
        public int requiredLevel;
        public float hp;
        public float maxHp;
        public bool cleared;
        public float attackTimer;
        public float warningTimer;
        public Vector3 Position => visual != null ? visual.position : Vector3.zero;
    }

    public sealed class V10CustomerRuntime
    {
        public Transform visual;
        internal int look;
        public CozyMeshyPlayerMotion motion;
        public Vector3 position;
        public int shelfId;
        public int wantResource = -1;
        public int wantQty;
        public int bought;
        public int queueLane; // 0=左队, 1=右队（独立两列前进，前人离开后由本队后人顺位补上）
        public float buyTimer;
        public float slotOffsetX;
        public string state;
        public float waitSwayTimer;
        public float outOfStockTime;
        public float cheerTimer;
        public bool isVip;
        public float vipTimeLeft;
        public float vipMaxTime;
        public Vector3 baseScale = Vector3.one;
        public Vector3 Position => position;
    }

    public sealed class V10GopherRuntime
    {
        public Transform visual;
        public Vector3 position;
        public Vector3 target;
        public int cropGroup;
        public float life;
        public float hopPhase;
        public float wanderTimer;
    }

    public sealed class V10FlightRuntime
    {
        public Transform visual;
        public Vector3 start;
        public Vector3 end;
        public Func<Vector3> liveEnd;
        public float t;
        public float duration;
        public Action onArrive;

        public void Settle()
        {
            var transfer = onArrive;
            onArrive = null;
            transfer?.Invoke();
        }
    }

    public sealed class V10AppleTreeRuntime
    {
        public Transform visual;
        public int plotIndex;
        public float cooldown;
        public float shake;
        public Quaternion baseRotation;
        public Vector3 Position => visual != null ? visual.position : Vector3.zero;
    }

    public sealed class V10RiverItemRuntime
    {
        public Transform visual;
        public Vector3 position;
        public Vector3 velocity;
        public bool duck;
        public int amount;
        public float life;
    }

    /// <summary>V10 单关运行时 SSOT。所有节点仅在 Initialize 解析一次，所有库存变化均走本类。</summary>
    public sealed partial class RanchV10System
    {
        private readonly RanchGameManager _gm;
        private readonly RanchV10Nodes _nodes = new RanchV10Nodes();
        private readonly List<Transform> _ownedVisuals = new List<Transform>(256);
        private readonly List<V10FlightRuntime> _flights = new List<V10FlightRuntime>(64);
        private readonly List<V10CustomerRuntime> _customers = new List<V10CustomerRuntime>(8);
        private readonly List<V10AppleTreeRuntime> _appleTrees = new List<V10AppleTreeRuntime>(24);
        private readonly List<V10RiverItemRuntime> _riverItems = new List<V10RiverItemRuntime>(8);
        private readonly Transform[] _cashVisuals = new Transform[12];
        private readonly bool[] _cropUnlockBuffer = new bool[RanchV10Rules.CropPlotCount];
        private readonly Bounds[] _cropBoundsBuffer = new Bounds[RanchV10Rules.CropPlotCount];

        private float _interactionTimer;
        private float _padRefreshTimer;
        private float _customerSpawnTimer = 1.5f;
        private float _riverSpawnTimer = 12f;
        private float _waterwheelLeft;
        private float _wellCooldown;
        private float _bagYieldCarry;
        private float _bagFullNoticeCooldown;
        private float _forgeTimer = -1f;
        private int _forgeStrike;
        private int _bagInbound;
        private int _cashVisibleCount = -1;
        private float _cashBounceTimer;
        private int _collectionCombo;
        private float _collectionComboTimer;
        private int _mowStreakCount;
        private float _mowStreakTimer;
        private int _hotShelfId = -1;
        private float _hotShelfTimer = 25f;
        private int _customersSpawnedCount;
        private float _shopBellCooldown;
        private float _speedBoostLeft;
        private V10GopherRuntime _gopher;
        private float _gopherSpawnTimer = 38f;
        private bool _scenePrepared;

        public bool IsInitialized { get; private set; }

        /// <summary>NPC 移动速度：严格比玩家在地里干活时 (50% 移速) 再慢 30%（即玩家基础移速 × 0.50 × 0.70 = 35%）。</summary>
        public float GetNpcMoveSpeed()
        {
            float basePx = _gm != null && _gm.SSOT != null ? _gm.SSOT.time_and_progression.player_base_speed_px_s : 150f;
            float playerBaseMeters = RanchCoords.PxToMeters(basePx);
            return Mathf.Max(0.85f, playerBaseMeters * 0.50f * 0.70f);
        }
        public int MowerLevel { get; private set; } = 1;
        public int PickLevel { get; private set; } = 1;
        public int AxeLevel { get; private set; } = 1;
        public int CanteenLevel { get; private set; }
        public int CanteenApples { get; private set; }
        public bool BarnBuilt { get; private set; }
        public int PendingShopCash { get; private set; }
        public float WaterwheelLeft => _waterwheelLeft;
        public float WellCooldown => _wellCooldown;
        public int HotShelfId => _hotShelfId;
        public float ShopBellCooldown => _shopBellCooldown;
        public float SpeedBoostLeft => _speedBoostLeft;
        public int WorkerCapacity => RanchV10Rules.CanteenStaffCap(CanteenLevel);
        public int BagInbound => _bagInbound;
        public int BagCapacity => _gm.GetMaxCargoBag();
        public int BagCount
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < Bag.Length; i++)
                    if (!RanchV10Rules.IsSlotFreeCarryMaterial(i)) sum += Bag[i];
                return sum;
            }
        }
        public int BarnTotal
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < Barn.Length; i++) sum += Barn[i];
                return sum;
            }
        }

        public readonly int[] Bag = new int[RanchV10Rules.ResourceCount];
        public readonly int[] Barn = new int[RanchV10Rules.ResourceCount];
        public readonly bool[] UnlockedPlots = new bool[RanchV10Rules.PlotGroupCount * RanchV10Rules.PlotsPerGroup];
        public readonly List<V10PalletRuntime> Pallets = new List<V10PalletRuntime>(RanchV10Rules.PalletCount);
        public readonly List<V10PenRuntime> Pens = new List<V10PenRuntime>(3);
        public readonly List<V10MachineRuntime> Machines = new List<V10MachineRuntime>(4);
        public readonly List<V10ShelfRuntime> Shelves = new List<V10ShelfRuntime>(RanchV10Rules.ShelfCount);
        public readonly List<V10ConstructionRuntime> Constructions = new List<V10ConstructionRuntime>(16);
        public readonly List<V10WorkerRuntime> Workers = new List<V10WorkerRuntime>(8);
        public readonly List<V10ObstacleRuntime> Obstacles = new List<V10ObstacleRuntime>(24);
        public IReadOnlyList<V10CustomerRuntime> Customers => _customers;
        public IReadOnlyList<V10RiverItemRuntime> RiverItems => _riverItems;
        public RanchV10Nodes Nodes => _nodes;

        private int _storedWheat;
        private bool _firstSale, _tomatoHarvested, _juiceProduced, _tomatoExpansion, _chickenFed;

        // 任务卡、脚下箭头与屏边提示共用同一个目标，支持玩家自行改变顺序。
        public bool TryStarterGoal(out Vector3 target, out string label, out string objective)
        {
            target = default;
            label = objective = null;
            if (_starterWildGrass.Count == 0 || Shelves.Count < 2 || !HasTomatoField) return false;
            int hay = (int)RanchV10Resource.HayBale;
            int grass = (int)RanchV10Resource.WildGrass;
            int fruit = (int)RanchV10Resource.Tomato;
            int juice = (int)RanchV10Resource.TomatoJuice;
            bool needUpgrade = MowerLevel == 1;
            bool needCash = needUpgrade && _gm.Gold < 80;
            if (PendingShopCash > 0 && _nodes.CashZone != null && (needUpgrade || !_chickenFed))
            {
                target = _nodes.CashZone.position;
                label = "收钱"; objective = "走到集市收银处，收取绿钞";
            }
            else if (!_firstSale && (Bag[hay] > 0 || Shelves[0].Total > 0 || Shelves[0].InboundTotal > 0))
            {
                target = Shelves[0].Position;
                label = "卖草捆"; objective = "把干草捆送到集市左摊";
            }
            else if (!_firstSale && Bag[fruit] == 0 && !_juiceProduced && !_tomatoHarvested)
            {
                if (Bag[grass] + _hayBalerInput + _hayBalerInbound >= 2 || _hayBalerOutput > 0)
                {
                    target = HayBalerWorldPos;
                    label = "打包"; objective = "去左边打包机，站近加速";
                }
                else
                {
                    label = "割草"; objective = "往左走，割野草装满第一捆";
                    if (FindNearestGroundCropDrop(_gm.PlayerPos, grass, out target) < 0)
                    {
                        target = HayBalerWorldPos;
                        foreach (var tuft in _starterWildGrass)
                            if (tuft.alive) { target = tuft.worldPos; break; }
                    }
                }
            }
            else if (needUpgrade && GetAvailableResource(juice) >= 3 && !needCash)
            {
                target = ScytheNpcPos;
                label = "升镰刀"; objective = "带3杯果汁和80G找镰刀大师";
            }
            else if (needUpgrade && needCash && (Bag[juice] > 3 || Shelves[1].Total > 0 || Shelves[1].InboundTotal > 0))
            {
                target = Shelves[1].Position;
                label = "卖果汁"; objective = "中摊卖果汁，自动留3杯升级";
            }
            else if (needUpgrade)
            {
                bool full = BagCount + _bagInbound >= BagCapacity;
                if (full && Bag[grass] >= 2)
                {
                    target = HayBalerWorldPos;
                    label = "打包"; objective = "背包已满，先去打包野草";
                }
                else if (full && Bag[hay] > 0)
                {
                    target = Shelves[0].Position;
                    label = "卖草捆"; objective = "先到左摊卖掉干草捆";
                }
                else if ((Bag[fruit] > 0 && (full || CountUncollectedTomatoDrops() == 0)) ||
                         _juicerInput + _juicerInbound >= 2 || _juicerOutput > 0)
                {
                    target = TomatoJuicerPos;
                    label = "榨汁"; objective = "站在榨汁机旁，把番茄榨成果汁";
                }
                else if (FindNearestGroundCropDrop(_gm.PlayerPos, fruit, out target) >= 0)
                {
                    label = "捡番茄"; objective = "捡起红番茄，送到田边榨汁机";
                }
                else if (_tomatoDropZoneCount > 0)
                {
                    target = _tomatoDropZonePos;
                    label = "取番茄"; objective = "取走助手收好的番茄";
                }
                else
                {
                    bool digging = CountClearableTomatoBeds() > 0;
                    bool sowing = !digging && HasAnyEmptyTomatoBed() && !HasAnyGrowingOrPostHarvestTomatoBed();
                    var desired = digging ? V10TomatoBedStage.LockedRock :
                        sowing ? V10TomatoBedStage.Empty : V10TomatoBedStage.Seeded;
                    target = TomatoFieldCenter + Vector3.right * 3.9f;
                    label = "等成熟"; objective = "等番茄变红，走近捡起落果";
                    foreach (var bed in _tomatoBeds)
                    {
                        if (bed.stage != desired || (digging && (IsTutorialBedLocked(bed) || PickLevel < bed.requiredShovelLv))) continue;
                        target = bed.worldPos;
                        label = digging ? "清荒" : sowing ? "播苗" : "浇水";
                        objective = digging ? "清理番茄田东侧的石块" : sowing ? "走进翻好的地，种下番茄苗" : "走过幼苗，给番茄浇水";
                        break;
                    }
                }
            }
            else if (!_tomatoNpcRescued && CountClearableTomatoBeds() > 0)
            {
                foreach (var bed in _tomatoBeds)
                    if (bed.stage == V10TomatoBedStage.LockedRock && !IsTutorialBedLocked(bed) && PickLevel >= bed.requiredShovelLv)
                    { target = bed.worldPos; break; }
                label = "扩田"; objective = "清出新田格，让园丁接手种植";
            }
            else if (!_tomatoNpcRescued)
            {
                target = RescueNpcOriginPos;
                foreach (var ob in _rescueObstacles)
                    if (!ob.cleared) { target = ob.worldPos; break; }
                label = "救助手"; objective = "清除助手身边的树石，救出园丁";
            }
            else if (_plotZoneMap.TryGetValue("plot_chicken_pen", out var coop) && coop.stage != PlotUnlockStage.Completed)
            {
                target = coop.RingWorldPos;
                if (coop.stage == PlotUnlockStage.Wilderness)
                {
                    foreach (var ob in coop.boundObstacles)
                        if (ob != null && ob.activeSelf) { target = ob.transform.position; break; }
                    label = "建鸡栏"; objective = "去右侧清理鸡栏附近的树石";
                }
                else if (coop.stage == PlotUnlockStage.ReadyToPay)
                {
                    if (_gm.Gold < coop.RemainingCash && Bag[juice] > 0)
                    {
                        target = Shelves[1].Position;
                        label = "卖果汁"; objective = "到中摊出售多余果汁，赚取鸡栏建造费";
                    }
                    else if (_gm.Gold < coop.RemainingCash && Bag[hay] > 0)
                    {
                        target = Shelves[0].Position;
                        label = "卖草捆"; objective = "把干草捆送到集市左摊";
                    }
                    else if (_gm.Gold < coop.RemainingCash)
                    {
                        target = HayBalerWorldPos;
                        label = "赚绿钞"; objective = "去打包机附近割草，卖草捆筹建鸡栏";
                    }
                    else { label = "投料"; objective = "走进白圈，投入木石和绿钞"; }
                }
                else { target = GetStarterFarmGuideTarget(); label = "种小麦"; objective = "趁鸡栏施工，去南边种小麦"; }
            }
            else if (!_chickenFed && Pens.Count > 0 && IsPenUnlocked("Chicken"))
            {
                bool feeding = Bag[(int)RanchV10Resource.Wheat] > 0 || _storedWheat > 0;
                target = feeding ? Pens[0].troughPos : GetStarterFarmGuideTarget();
                label = feeding ? "喂鸡" : "种小麦";
                objective = feeding ? "把小麦放进木食槽" : "在东南麦田种麦，收割后喂鸡";
            }
            return label != null;
        }

        public string CurrentStep
        {
            get
            {
                if (_nodes.PlotZones.Count > 0)
                {
                    var next = GetNextRecommendedPlotZone();
                    if (TryStarterGoal(out _, out var label, out _)) return label;
                    return next != null ? $"Lv.{next.RequiredClearToolLevel}" : "已完工";
                }
                if (!IsMachineBuilt("bakery")) return "Step 1";
                if (!IsMachineBuilt("loom") || !IsMachineBuilt("cheese")) return "Step 2";
                if (!IsStep4B) return "Step 3";
                if (!BarnBuilt) return "Step 4A";
                return "Step 4B";
            }
        }

        public bool IsStep4B => IsMachineBuilt("bakery") && IsMachineBuilt("loom") && IsMachineBuilt("cheese")
            && CanteenLevel >= 2 && ClearedObstacleCount >= 4;

        public int ClearedObstacleCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Obstacles.Count; i++) if (Obstacles[i].cleared) count++;
                return count;
            }
        }

        public string CurrentObjective
        {
            get
            {
                if (TryStarterGoal(out _, out _, out var goal)) return goal;
                if (_farmTiles.Count > 0 && !HasClearedAnyStarterFarmTile)
                    return "清理起步农田首格杂草石头，翻土播种小麦";
                if (_nodes.PlotZones.Count > 0)
                {
                    var next = GetNextRecommendedPlotZone();
                    if (next == null) return "全图开荒完成 · 持续经营暖阳牧场";
                    if (next.stage == PlotUnlockStage.Wilderness) return $"清理杂物，开荒「{next.displayName}」";
                    if (next.stage == PlotUnlockStage.ReadyToPay) return $"投入绿钞与建材，建造「{next.displayName}」";
                    if (next.stage == PlotUnlockStage.Constructing) return $"建造中「{next.displayName}」{RanchV10Rules.FormatTime(next.buildRemainingSeconds)}";
                }
                if (!IsMachineBuilt("bakery")) return "收割小麦并喂鸡，投料建造烘焙炉";
                if (!IsMachineBuilt("loom") || !IsMachineBuilt("cheese")) return "开通三条产线，完成织布机与芝士机";
                if (CanteenLevel < 2) return "升级员工食堂 Lv.2，扩充员工上限";
                if (ClearedObstacleCount < 4) return $"清障开荒 {ClearedObstacleCount}/4";
                if (!BarnBuilt) return "Step 4B 已开放：建造西北红谷仓";
                return "主循环完成 · 继续经营牧场";
            }
        }

        public RanchV10System(RanchGameManager gm)
        {
            _gm = gm;
        }

        public void Initialize(RanchV10SaveData save)
        {
            ClearWorldVisuals();
            IsInitialized = false;
            _gm.V10PrepareLegacyScene();
            _scenePrepared = true;
            _nodes.Resolve();
            LoadCoreState(save);
            BuildConstructions(save);
            BuildPallets(save);
            ClampBagOverflowToStorage();
            BuildPens(save);
            BuildMachines(save);
            BuildShelves(save);
            BuildObstacles(save);
            BuildWorkers(save);
            BuildAppleTrees();
            InitializeV103(save);
            ApplyAllVisibility();
            InitializeGrass();
            SyncAllPalletVisuals();
            SyncAllShelfVisuals();
            SyncCashVisuals();
            InitializeHayBaler();
            InitializeFarmTiles(save);
            InitializeTomatoLoop(save);
            _storedWheat = Mathf.Max(0, save?.storedWheat ?? 0);
            _chickenFed = save != null && (save.chickenFed || (save.version < 1060 && IsPenUnlocked("Chicken")));
            _firstSale = save != null && (save.firstSale || MowerLevel > 1 || PendingShopCash > 0);
            _juiceProduced = save != null && (save.juiceProduced || MowerLevel > 1 || _juicerOutput > 0);
            _tomatoHarvested = save != null && (save.tomatoHarvested || _juiceProduced || _juicerInput > 0);
            _tomatoExpansion = save != null && (save.tomatoExpansion || MowerLevel > 1 || save.version < 1060);
            _hayBalerInput = Mathf.Max(0, save?.hayInput ?? 0);
            _hayBalerOutput = Mathf.Max(0, save?.hayOutput ?? 0);
            _hayBalerTimer = Mathf.Clamp(save?.hayTimer ?? 0f, 0f, HayBalerProcessSec);
            _juicerTimer = Mathf.Clamp(save?.juiceTimer ?? 0f, 0f, TomatoJuicerProcessSec);
            SyncHayBalerOutputVisuals();
            if (save?.groundDrops != null)
                foreach (var drop in save.groundDrops)
                    if (drop != null) SpawnGroundCropDrop(new Vector3(drop.x, 0.06f, drop.z), drop.resource, drop.qty, 0f, true);
            _customerSpawnTimer = 1.5f;
            _bagFullNoticeCooldown = 0f;
            _mowStreakCount = 0;
            _mowStreakTimer = 0f;
            _hotShelfId = -1;
            _hotShelfTimer = 25f;
            _customersSpawnedCount = 0;
            _shopBellCooldown = 0f;
            _speedBoostLeft = 0f;
            _gopher = null;
            _gopherSpawnTimer = 38f;
            _riverSpawnTimer = save != null ? Mathf.Max(2f, save.riverSpawnTimer) : 12f;
            _waterwheelLeft = save != null ? Mathf.Max(0f, save.waterwheelLeft) : 0f;
            _wellCooldown = save != null ? Mathf.Max(0f, save.wellCooldown) : 0f;
            _bagYieldCarry = save != null ? Mathf.Max(0f, save.bagYieldCarry) : 0f;
            IsInitialized = true;
            RefreshActivePads();
            _gm.NotifyUiDirty();
            if (_nodes.MissingNodeCount > 0)
                Debug.LogWarning($"[V10] {_nodes.MissingNodeCount} 个可选场景节点未解析；对应交互已安全停用，不使用写死世界坐标兜底。");
        }

        private void LoadCoreState(RanchV10SaveData save)
        {
            Array.Clear(Bag, 0, Bag.Length);
            Array.Clear(Barn, 0, Barn.Length);
            for (int g = 0; g < RanchV10Rules.PlotGroupCount; g++)
                for (int s = 0; s < 3; s++) UnlockedPlots[RanchV10Nodes.PlotIndex(g, s)] = s == 0;
            MowerLevel = PickLevel = AxeLevel = 1;
            CanteenLevel = 0;
            CanteenApples = 0;
            BarnBuilt = false;
            PendingShopCash = 0;
            _bagInbound = 0;
            if (save == null) return;
            MowerLevel = Mathf.Clamp(save.mowerLevel, 1, 4);
            PickLevel = Mathf.Clamp(save.pickLevel, 1, 4);
            AxeLevel = Mathf.Clamp(save.axeLevel, 1, 4);
            CanteenLevel = Mathf.Clamp(save.canteenLevel, 0, 4);
            CanteenApples = Mathf.Clamp(save.canteenApples, 0, 40);
            BarnBuilt = save.barnBuilt;
            PendingShopCash = Mathf.Max(0, save.pendingShopCash);
            Copy(save.bag, Bag);
            Copy(save.barn, Barn);
            if (save.unlockedPlots != null)
                for (int i = 0; i < UnlockedPlots.Length && i < save.unlockedPlots.Length; i++) UnlockedPlots[i] = save.unlockedPlots[i] || i % 3 == 0;
        }

        private void ClampBagOverflowToStorage()
        {
            int excess = BagCount - BagCapacity;
            if (excess <= 0) return;
            for (int i = Bag.Length - 1; i >= 0 && excess > 0; i--)
            {
                if (Bag[i] <= 0 || RanchV10Rules.IsSlotFreeCarryMaterial(i)) continue;
                int move = Mathf.Min(Bag[i], excess);
                Bag[i] -= move;
                excess -= move;
                int moved = 0;
                if (i != (int)RanchV10Resource.Barn)
                    moved = AddPallet(i, move);
                int rem = move - moved;
                if (rem > 0 && BarnBuilt)
                {
                    int toBarn = Mathf.Min(rem, Mathf.Max(0, RanchV10Rules.BarnCapacity - BarnTotal));
                    if (toBarn > 0) Barn[i] += toBarn;
                }
            }
        }

        private static void Copy(int[] source, int[] destination)
        {
            if (source == null) return;
            for (int i = 0; i < destination.Length && i < source.Length; i++) destination[i] = Mathf.Max(0, source[i]);
        }

        private void BuildConstructions(RanchV10SaveData save)
        {
            Constructions.Clear();
            var defs = RanchV10Rules.CreateConstructions();
            for (int i = 0; i < defs.Length; i++)
            {
                var def = defs[i];
                _nodes.Pads.TryGetValue(def.padKey, out Transform pad);
                Constructions.Add(new V10ConstructionRuntime { definition = def, pad = pad, duration = def.duration, remaining = def.duration });
            }
            if (save?.constructions == null) return;
            for (int i = 0; i < save.constructions.Length; i++)
            {
                var data = save.constructions[i];
                var runtime = GetConstruction(data.id);
                if (runtime == null) continue;
                runtime.goldDeposited = Mathf.Clamp(data.goldDeposited, 0, runtime.definition.recipe.gold);
                Copy(data.deposited, runtime.deposited);
                runtime.started = data.started;
                runtime.completed = data.completed;
                runtime.duration = Mathf.Max(0.01f, data.duration > 0f ? data.duration : runtime.definition.duration);
                runtime.remaining = Mathf.Clamp(data.remaining, 0f, runtime.duration);
                runtime.adHalved = data.adHalved;
            }
        }

        private void BuildPallets(RanchV10SaveData save)
        {
            Pallets.Clear();
            for (int i = 0; i < RanchV10Rules.PalletCount; i++)
            {
                _nodes.Pallets.TryGetValue(RanchV10Rules.PalletNames[i], out Transform anchor);
                var pallet = new V10PalletRuntime { resource = RanchV10Rules.ResourceForPallet(i), anchor = anchor };
                Pallets.Add(pallet);
                CreatePalletSlots(pallet);
            }
            if (save?.pallets == null) return;
            for (int i = 0; i < save.pallets.Length; i++)
            {
                var data = save.pallets[i];
                for (int p = 0; p < Pallets.Count; p++)
                {
                    if (RanchV10Rules.PalletNames[p] != data.key) continue;
                    Pallets[p].count = Mathf.Clamp(data.count, 0, Pallets[p].Capacity);
                    break;
                }
            }
        }

        private void BuildPens(RanchV10SaveData save)
        {
            Pens.Clear();
            AddPen("Chicken", 4, (int)RanchV10Resource.Wheat, (int)RanchV10Resource.Egg, 6f);
            AddPen("Sheep", 5, (int)RanchV10Resource.Clover, (int)RanchV10Resource.Wool, 9f);
            AddPen("Cow", 6, (int)RanchV10Resource.Alfalfa, (int)RanchV10Resource.Milk, 12f);
            if (save?.pens == null) return;
            for (int i = 0; i < save.pens.Length; i++)
            {
                var data = save.pens[i];
                var pen = Pens.Find(p => string.Equals(p.key, data.key, StringComparison.OrdinalIgnoreCase));
                if (pen == null) continue;
                pen.feed = Mathf.Clamp(data.feed, 0, pen.FeedCapacity);
                pen.timer = Mathf.Clamp(data.productionTimer, 0f, pen.processSeconds);
            }
        }

        private void AddPen(string key, int group, int input, int output, float seconds)
        {
            _nodes.Pads.TryGetValue("Pad_Feeder_" + key, out Transform pad);
            var pen = new V10PenRuntime { key = key, group = group, inputResource = input, outputResource = output, pad = pad, processSeconds = seconds };
            Pens.Add(pen);
            RefreshPenBoundsAndObstacles(pen);
            EnsureAnimalCount(pen);
        }

        private void BuildMachines(RanchV10SaveData save)
        {
            Machines.Clear();
            AddMachine("sawmill", "锯木台", null, "Pad_Machine_Sawmill", (int)RanchV10Resource.Log, -1, 1, 0, (int)RanchV10Resource.Plank, 2, 4f, true);
            AddMachine("bakery", "烘焙炉", "bakery", "Pad_Machine_Bakery", (int)RanchV10Resource.Egg, (int)RanchV10Resource.Wheat, 2, 1, (int)RanchV10Resource.Cake, 1, 6f, false);
            AddMachine("loom", "织布机", "loom", "Pad_Machine_Loom", (int)RanchV10Resource.Wool, (int)RanchV10Resource.Clover, 2, 1, (int)RanchV10Resource.Sweater, 1, 8f, false);
            AddMachine("cheese", "芝士机", "cheese", "Pad_Machine_Cheese", (int)RanchV10Resource.Milk, (int)RanchV10Resource.Alfalfa, 2, 1, (int)RanchV10Resource.Cheese, 1, 10f, false);
            if (save?.machines == null) return;
            for (int i = 0; i < save.machines.Length; i++)
            {
                var data = save.machines[i];
                var machine = GetMachine(data.key);
                if (machine == null) continue;
                machine.built = data.built || machine.key == "sawmill";
                Copy(data.inputs, machine.inputs);
                machine.timer = Mathf.Clamp(data.timer, 0f, machine.processSeconds);
            }
        }

        private void AddMachine(string key, string title, string constructionId, string padKey, int a, int b, int amountA, int amountB, int output, int outputAmount, float seconds, bool built)
        {
            _nodes.Pads.TryGetValue(padKey, out Transform pad);
            Machines.Add(new V10MachineRuntime
            {
                key = key, title = title, constructionId = constructionId, pad = pad,
                inputA = a, inputB = b, amountA = amountA, amountB = amountB,
                outputResource = output, outputAmount = outputAmount, processSeconds = seconds, built = built
            });
        }

        private void BuildShelves(RanchV10SaveData save)
        {
            Shelves.Clear();
            for (int i = 0; i < RanchV10Rules.ShelfCount; i++)
            {
                _nodes.Pads.TryGetValue("Pad_Shelf_" + (i + 1), out Transform pad);
                var shelf = new V10ShelfRuntime { id = i, pad = pad, unlocked = true };
                Shelves.Add(shelf);
                CreateShelfSlots(shelf);
            }
            if (save?.shelves == null) return;
            for (int i = 0; i < save.shelves.Length; i++)
            {
                var data = save.shelves[i];
                if (data.id < 0 || data.id >= Shelves.Count) continue;
                var shelf = Shelves[data.id];
                shelf.unlocked = true;
                Copy(data.items, shelf.items);
                ClampShelf(shelf);
            }
        }

        private void BuildObstacles(RanchV10SaveData save)
        {
            Obstacles.Clear();
            foreach (var pair in _nodes.Obstacles)
            {
                if (pair.Value == null) continue;
                ParseObstacle(pair.Key, out int group, out int subplot);
                string groupName = group >= 0 ? RanchV10Rules.CropGroupNames[group] : (pair.Key.Contains("Left") ? "Wheat" : "Alfalfa");
                var tool = group == 0 || group == 1 || group == 3 || pair.Key.Contains("Left") ? RanchV10Tool.Axe : RanchV10Tool.Pick;
                float hp = RanchV10Rules.ObstacleMaxHp(groupName, Mathf.Max(0, subplot));
                int requiredLevel = group < 0 ? 2 : RanchV10Rules.RequiredToolLevel(groupName, subplot);
                Obstacles.Add(new V10ObstacleRuntime
                {
                    key = pair.Key, group = groupName, groupIndex = group, subplotIndex = subplot, visual = pair.Value,
                    tool = tool, requiredLevel = requiredLevel,
                    hp = hp, maxHp = hp
                });
            }
            if (save?.clearedObstacles == null) return;
            for (int i = 0; i < Obstacles.Count; i++)
            {
                var obstacle = Obstacles[i];
                if (Array.IndexOf(save.clearedObstacles, obstacle.key) >= 0)
                {
                    obstacle.cleared = true;
                    obstacle.hp = 0f;
                    if (obstacle.groupIndex >= 0 && obstacle.subplotIndex >= 0)
                        UnlockedPlots[RanchV10Nodes.PlotIndex(obstacle.groupIndex, obstacle.subplotIndex)] = true;
                }
            }
        }

        private static void ParseObstacle(string key, out int group, out int subplot)
        {
            group = -1; subplot = -1;
            for (int g = 0; g < RanchV10Rules.CropGroupNames.Length; g++)
            {
                string token = "Obstacles_" + RanchV10Rules.CropGroupNames[g] + "_";
                if (!key.StartsWith(token, StringComparison.Ordinal)) continue;
                group = g;
                int.TryParse(key.Substring(token.Length), out int parsed);
                subplot = parsed - 1;
                return;
            }
        }

        private void BuildWorkers(RanchV10SaveData save)
        {
            Workers.Clear();
            if (save?.workers == null) return;
            int count = Mathf.Min(save.workers.Length, WorkerCapacity);
            for (int i = 0; i < count; i++)
            {
                var data = save.workers[i];
                int assignment = IsWorkerAssignmentUnlocked(data.assignment) ? data.assignment : 0;
                SpawnWorker(assignment, data.stamina, data.buffLeft);
            }
        }

        public void Tick(float dt, bool modalOpen)
        {
            if (!IsInitialized) return;
            if (_waterwheelLeft > 0f) _waterwheelLeft = Mathf.Max(0f, _waterwheelLeft - dt);
            if (_wellCooldown > 0f) _wellCooldown = Mathf.Max(0f, _wellCooldown - dt);
            if (_bagFullNoticeCooldown > 0f) _bagFullNoticeCooldown = Mathf.Max(0f, _bagFullNoticeCooldown - dt);
            if (_shopBellCooldown > 0f) _shopBellCooldown = Mathf.Max(0f, _shopBellCooldown - dt);
            if (_speedBoostLeft > 0f) _speedBoostLeft = Mathf.Max(0f, _speedBoostLeft - dt);
            if (_mowStreakTimer > 0f)
            {
                _mowStreakTimer -= dt;
                if (_mowStreakTimer <= 0f)
                {
                    _mowStreakCount = 0;
                    _gm.Bindings?.cameraFollow?.SetMowFlowIntensity(0f);
                }
            }
            if (_collectionComboTimer > 0f)
            {
                _collectionComboTimer -= dt;
                if (_collectionComboTimer <= 0f) _collectionCombo = 0;
            }
            TickForge(dt);
            TickConstructions(dt);
            TickMachines(dt);
            TickHayBaler(dt);
            TickFarmTiles(dt, modalOpen);
            TickTomatoLoop(dt, modalOpen);
            // 鸡栏完工前的小麦存入饲料袋，靠近食槽再领取，不挤占首次收获的背包。
            int wheat = (int)RanchV10Resource.Wheat;
            if (!IsPenUnlocked("Chicken") && Bag[wheat] > 0)
            {
                _storedWheat += Bag[wheat];
                Bag[wheat] = 0;
                SyncPlayerBackStackVisuals(force: true);
                _gm.ShowToast("小麦已存入饲料袋，鸡栏建好后走近木槽投喂");
            }
            TickPens(dt);
            TickWorkers(dt);
            TickHotShelf(dt);
            TickCustomers(dt);
            TickGopher(dt);
            TickFlights(dt);
            TickRiver(dt);
            TickAppleTrees(dt);
            TickMachineVisuals(dt);
            TickV103(dt, modalOpen);

            if (modalOpen) return;
            _interactionTimer -= dt;
            if (_interactionTimer <= 0f)
            {
                _interactionTimer = 0.08f;
                UpdateObstacleInteractions(0.08f);
                UpdateFeederInteractions(0.08f);
                UpdateMachineInputInteractions(0.08f);
                UpdateShelfInteractions(0.08f);
                UpdatePalletCollection(0.08f);
                UpdateCashCollection();
                UpdateCanteenAppleDeposit();
                UpdateRiverCollection();
                UpdateAppleCollection();
            }
            _padRefreshTimer -= dt;
            if (_padRefreshTimer <= 0f)
            {
                _padRefreshTimer = 0.25f;
                RefreshActivePads();
            }
            _gm.V10UpdatePadHold(dt);
        }

        public void OnPlayerHarvest(Vector3 fxPos, bool night, out bool critHit)
        {
            critHit = false;
            if (!IsInitialized || _gm.Bindings?.grassSystem == null) return;
            ShowHandheldToolBriefly(RanchV10Tool.Mower);
            TriggerFarmActionSlow(0.42f);
            float multiplier = (night ? 2f : 1f) * (1f + (MowerLevel - 1) * 0.25f) * (_rvGoldenMowerLeft > 0f ? 1.5f : 1f);
            int totalCut = 0;
            var counts = _gm.Bindings.grassSystem.LastHarvestCounts;
            for (int p = 0; p < counts.Length; p++)
            {
                int cut = counts[p];
                if (cut <= 0) continue;
                totalCut += cut;
                int resource = RanchV10Rules.CropResourceForGroup(p / 3);
                if (resource < 0) continue;
                NotifyFieldHarvested(p / 3);
                _bagYieldCarry += cut * multiplier * 0.45f; // 每割 ~2-3 株成熟草掉 1 捆在地上
                int whole = Mathf.FloorToInt(_bagYieldCarry + 0.0001f);
                _bagYieldCarry = Mathf.Max(0f, _bagYieldCarry - whole);
                if (whole <= 0) continue;
                // 割完掉在地上带作物图标，玩家走过去拾取再飞到背后背堆！
                SpawnGroundCropDrop(fxPos, resource, whole);
            }
            if (totalCut > 0)
            {
                _gm.V10AddLifetimeMowed(totalCut);
                int prevMilestone = _mowStreakCount / 10;
                _mowStreakCount += totalCut;
                _mowStreakTimer = 2.2f;
                _gm.Bindings?.cameraFollow?.SetMowFlowIntensity(Mathf.Clamp01(_mowStreakCount / 18f));
                if (_mowStreakCount / 10 > prevMilestone)
                {
                    critHit = true;
                    int bonusRes = (int)RanchV10Resource.Wheat;
                    for (int p = 0; p < counts.Length; p++)
                    {
                        if (counts[p] > 0) { bonusRes = RanchV10Rules.CropResourceForGroup(p / 3); break; }
                    }
                    if (bonusRes >= 0) AddToBagOrOverflow(bonusRes, 2);
                    _gm.V10PlayPop(_collectionCombo++);
                    _gm.Bindings?.cameraFollow?.AddTrauma(0.11f);
                    _gm.AddPopup(fxPos + Vector3.up * 1.55f, $"✨ 连割暴击！+2{RanchV10Rules.ResourceIcons[Mathf.Max(0, bonusRes)]}", new Color(1f, 0.88f, 0.25f));
                }
            }
            _gm.NotifyUiDirty();
        }

        public int AddToBagOrOverflow(int resource, int amount)
        {
            if (resource < 0 || resource >= Bag.Length || amount <= 0) return 0;
            // 石头与木头直接保留在主角身上，不占任何背包格子
            if (RanchV10Rules.IsSlotFreeCarryMaterial(resource))
            {
                Bag[resource] += amount;
                return amount;
            }
            int free = Mathf.Max(0, BagCapacity - BagCount);
            int toBag = Mathf.Min(free, amount);
            Bag[resource] += toBag;
            int remaining = amount - toBag;
            int toPallet = 0, toBarn = 0;
            if (remaining > 0 && resource != (int)RanchV10Resource.Barn)
                toPallet = AddPallet(resource, remaining);
            remaining -= toPallet;
            if (remaining > 0 && BarnBuilt)
            {
                toBarn = Mathf.Min(remaining, RanchV10Rules.BarnCapacity - BarnTotal);
                if (toBarn > 0) Barn[resource] += toBarn;
            }
            if (toBag < amount && toPallet > 0 && _bagFullNoticeCooldown <= 0f)
            {
                _bagFullNoticeCooldown = 8f;
                string hint = IsPlotZoneCompleted("plot_blacksmith_food")
                    ? "🎒 背包已满（溢入托盘）· 铁匠铺可扩容"
                    : "🎒 背包已满 · 多余物资已入托盘";
                _gm.AddPopup(_gm.PlayerPos + Vector3.up * 1.9f, hint, new Color(1f, 0.88f, 0.45f));
            }
            return toBag + toPallet + toBarn;
        }

        public bool TryAddBag(int resource, int amount)
        {
            if (resource < 0 || resource >= Bag.Length || amount < 0) return false;
            if (RanchV10Rules.IsSlotFreeCarryMaterial(resource)) { Bag[resource] += amount; return true; }
            if (BagCount + amount > BagCapacity) return false;
            Bag[resource] += amount;
            return true;
        }

        public int AddPallet(int resource, int amount)
        {
            if (resource < 0 || resource == (int)RanchV10Resource.Barn || amount <= 0) return 0;
            int palletIdx = RanchV10Rules.FindPalletIndexForResource(resource);
            if (palletIdx < 0 || palletIdx >= Pallets.Count) return 0;
            var pallet = Pallets[palletIdx];
            // 加工成品与产出托盘不设上限卡死，直接累加产出
            pallet.count += amount;
            SyncPalletVisual(pallet);
            return amount;
        }

        public V10ConstructionRuntime GetConstruction(string id)
        {
            for (int i = 0; i < Constructions.Count; i++) if (Constructions[i].definition.id == id) return Constructions[i];
            return null;
        }

        public V10MachineRuntime GetMachine(string key)
        {
            for (int i = 0; i < Machines.Count; i++) if (Machines[i].key == key) return Machines[i];
            return null;
        }

        public bool IsMachineBuilt(string key) => GetMachine(key)?.built == true;

        public V10ConstructionRuntime GetNextCanteenConstruction()
        {
            return CanteenLevel >= 4 ? null : GetConstruction("canteen_" + (CanteenLevel + 1));
        }

        public int GetToolLevel(RanchV10Tool tool)
        {
            switch (tool)
            {
                case RanchV10Tool.Mower: return MowerLevel;
                case RanchV10Tool.Pick: return PickLevel;
                default: return AxeLevel;
            }
        }

        public RanchV10Recipe GetToolRecipe(RanchV10Tool tool) => RanchV10Rules.GetToolUpgradeRecipe(tool, GetToolLevel(tool));

        public int GetAvailableResource(int resource)
        {
            if (resource < 0 || resource >= Bag.Length) return 0;
            return Bag[resource] + (BarnBuilt ? Barn[resource] : 0);
        }

        public bool CanAfford(RanchV10Recipe recipe)
        {
            if (recipe == null || _gm.Gold < recipe.gold) return false;
            if (recipe.items == null) return true;
            for (int i = 0; i < Bag.Length && i < recipe.items.Length; i++)
                if (GetAvailableResource(i) < recipe.items[i]) return false;
            return true;
        }

        private void Spend(RanchV10Recipe recipe)
        {
            _gm.Gold -= recipe.gold;
            if (recipe.items == null) return;
            for (int i = 0; i < Bag.Length && i < recipe.items.Length; i++)
            {
                int need = recipe.items[i];
                if (need <= 0) continue;
                int fromBag = Mathf.Min(Bag[i], need);
                Bag[i] -= fromBag;
                int rem = need - fromBag;
                if (rem > 0 && BarnBuilt) Barn[i] = Mathf.Max(0, Barn[i] - rem);
            }
        }

        public int BagUpgradeLevel => _gm.CargoBagLv;

        public int BagUpgradeMaxLevel
        {
            get
            {
                var cfg = _gm.SSOT?.mower_bench?.product_bag;
                return cfg != null ? Mathf.Max(1, cfg.max_lv) : 1;
            }
        }

        public int GetBagUpgradeCost()
        {
            var cfg = _gm.SSOT?.mower_bench?.product_bag;
            if (cfg == null || cfg.upgrade_costs == null || BagUpgradeLevel >= cfg.max_lv) return 0;
            int idx = Mathf.Clamp(BagUpgradeLevel - 1, 0, cfg.upgrade_costs.Length - 1);
            return cfg.upgrade_costs[idx];
        }

        public int GetNextBagCapacity()
        {
            var cfg = _gm.SSOT?.mower_bench?.product_bag;
            if (cfg == null || cfg.values == null || cfg.values.Length == 0) return BagCapacity;
            int nextIdx = Mathf.Clamp(BagUpgradeLevel, 0, cfg.values.Length - 1);
            return Mathf.RoundToInt(cfg.values[nextIdx] * TalentManager.Instance.GetMultiplier(TalentType.BottomlessBag));
        }

        public bool TryUpgradeBag()
        {
            if (BagUpgradeLevel >= BagUpgradeMaxLevel) { _gm.ShowToast("背包容量已升至满级"); return false; }
            int cost = GetBagUpgradeCost();
            if (_gm.Gold < cost) { _gm.ShowToast($"背包扩容需要 {cost}G 绿钞"); return false; }
            if (!_gm.TryUpgradeMowerStat("bag")) return false;
            _forgeTimer = 0f;
            _forgeStrike = 0;
            _gm.ShowToast($"🎒 随身背包升至 Lv.{BagUpgradeLevel}（容量 {BagCapacity} 格）！");
            return true;
        }

        public bool TryUpgradeTool(RanchV10Tool tool)
        {
            int level = GetToolLevel(tool);
            if (level >= RanchV10Rules.ToolMaxLevel(tool)) { _gm.ShowToast("该工具已升至满级"); return false; }
            var recipe = GetToolRecipe(tool);
            if (!CanAfford(recipe)) { _gm.ShowToast("材料不足：" + GetRecipeText(recipe)); return false; }
            Spend(recipe);
            if (tool == RanchV10Tool.Mower) MowerLevel++;
            else if (tool == RanchV10Tool.Pick) PickLevel++;
            else AxeLevel++;
            _forgeTimer = 0f;
            _forgeStrike = 0;
            _gm.ShowToast($"🔨 {GetToolName(tool)}升至 Lv.{level + 1}！三连打铁完成");
            _gm.SaveAutoNow();
            _gm.NotifyUiDirty();
            return true;
        }

        public static string GetToolName(RanchV10Tool tool)
        {
            switch (tool)
            {
                case RanchV10Tool.Mower: return "镰刀";
                case RanchV10Tool.Pick: return "铁锹/镐";
                default: return "斧头";
            }
        }

        public static string GetRecipeText(RanchV10Recipe recipe)
        {
            if (recipe == null) return "无需材料";
            string text = recipe.gold > 0 ? recipe.gold + "G" : "";
            for (int i = 0; i < RanchV10Rules.ResourceCount; i++)
            {
                int amount = recipe.items != null ? recipe.items[i] : 0;
                if (amount <= 0) continue;
                if (text.Length > 0) text += " + ";
                text += $"{amount}{RanchV10Rules.ResourceNames[i]}";
            }
            return text;
        }

        public string GetConstructionDepositText(V10ConstructionRuntime construction)
        {
            if (construction == null) return "";
            var recipe = construction.definition.recipe;
            string text = $"绿钞 {construction.goldDeposited}/{recipe.gold}";
            for (int i = 0; i < RanchV10Rules.ResourceCount; i++)
                if (recipe.items[i] > 0) text += $" · {RanchV10Rules.ResourceNames[i]} {construction.deposited[i]}/{recipe.items[i]}";
            return text;
        }

        public bool CanAccessConstruction(V10ConstructionRuntime construction, out string reason)
        {
            reason = null;
            if (construction == null) { reason = "设施不存在"; return false; }
            if (construction.completed) { reason = "已建成"; return false; }
            string required = construction.definition.requiredStep;
            if (required == "Step3" && !IsMachineBuilt("bakery")) { reason = "先完成 Step 2 烘焙炉"; return false; }
            if (required == "Step4A" && (!IsMachineBuilt("loom") || !IsMachineBuilt("cheese"))) { reason = "先完成 Step 3 三条产线"; return false; }
            if (required == "Step4B" && !IsStep4B) { reason = "红谷仓仅在 Step 4B 开放（三机台 + 食堂 Lv.2 + 清障 4 处）"; return false; }
            return true;
        }

        public bool ContributeConstruction(string id)
        {
            var construction = GetConstruction(id);
            if (!CanAccessConstruction(construction, out string reason)) { _gm.ShowToast(reason); return false; }
            if (construction.started) { _gm.ShowToast("投料已完成，设施正在建造"); return false; }
            var recipe = construction.definition.recipe;
            int goldGive = Mathf.Min(recipe.gold - construction.goldDeposited, _gm.Gold);
            construction.goldDeposited += goldGive;
            _gm.Gold -= goldGive;
            for (int i = 0; i < Bag.Length; i++)
            {
                int give = Mathf.Min(Bag[i], recipe.items[i] - construction.deposited[i]);
                if (give <= 0) continue;
                Bag[i] -= give;
                construction.deposited[i] += give;
            }
            bool complete = construction.goldDeposited >= recipe.gold;
            for (int i = 0; i < Bag.Length; i++) if (construction.deposited[i] < recipe.items[i]) complete = false;
            if (complete)
            {
                construction.started = true;
                construction.duration = construction.definition.duration;
                construction.remaining = construction.duration;
                _gm.ShowToast($"🏗️ {construction.definition.title}投料完成，倒计时 {RanchV10Rules.FormatTime(construction.remaining)}");
            }
            else _gm.ShowToast("已投入背包内全部可用材料 · " + GetConstructionDepositText(construction));
            _gm.NotifyUiDirty();
            _gm.SaveAutoNow();
            return complete;
        }

        private void TickConstructions(float dt)
        {
            for (int i = 0; i < Constructions.Count; i++)
            {
                var c = Constructions[i];
                if (!c.started || c.completed) continue;
                c.remaining = Mathf.Max(0f, c.remaining - dt);
                if (c.remaining <= 0f) CompleteConstruction(c);
            }
        }

        public bool HalveConstructionWithAd(string id)
        {
            var c = GetConstruction(id);
            if (c == null || !c.started || c.completed || c.adHalved) return false;
            if (_gm.Ads == null) return false;
            var quota = _gm.Ads.CheckQuota("v10_build_" + id, false);
            if (!quota.Available) { _gm.ShowToast(quota.Reason); return false; }
            _gm.Ads.ShowRewardedAd("v10_build_" + id, false, ok =>
            {
                if (!ok || c.completed || c.adHalved) return;
                c.adHalved = true;
                c.remaining *= 0.5f;
                _gm.ShowToast($"🎬 {c.definition.title}剩余时间已减半");
                _gm.NotifyUiDirty();
            });
            return true;
        }

        public int GetDiamondRushCost(string id)
        {
            var c = GetConstruction(id);
            return c == null || !c.started || c.completed ? 0 : Mathf.Max(1, Mathf.CeilToInt(c.remaining / 10f));
        }

        public bool CompleteConstructionWithDiamonds(string id)
        {
            var c = GetConstruction(id);
            int cost = GetDiamondRushCost(id);
            if (c == null || cost <= 0) return false;
            if (_gm.Diamonds < cost) { _gm.ShowToast($"钻石不足，需要 {cost}💎"); return false; }
            _gm.Diamonds -= cost;
            c.remaining = 0f;
            CompleteConstruction(c);
            return true;
        }

        private void CompleteConstruction(V10ConstructionRuntime c)
        {
            if (c.completed) return;
            c.completed = true;
            c.started = true;
            c.remaining = 0f;
            string id = c.definition.id;
            if (id.StartsWith("canteen_")) CanteenLevel = Mathf.Max(CanteenLevel, int.Parse(id.Substring(8)));
            else if (id == "barn") BarnBuilt = true;
            else if (id == "bridge_left" || id == "bridge_right")
            {
                string obstacleKey = id == "bridge_left" ? "Obstacles_Bridge_Left" : "Obstacles_Bridge_Right";
                var obstacle = Obstacles.Find(o => o.key == obstacleKey);
                if (obstacle != null) { obstacle.cleared = true; obstacle.hp = 0f; }
            }
            else if (id.StartsWith("shelf_"))
            {
                int shelfId = int.Parse(id.Substring(6)) - 1;
                if (shelfId >= 0 && shelfId < Shelves.Count) Shelves[shelfId].unlocked = true;
            }
            else
            {
                var machine = GetMachine(id);
                if (machine != null) machine.built = true;
            }
            string linkedPlot = id == "canteen_1" ? "plot_canteen_lv1"
                : (id == "bakery" ? "plot_blacksmith_food"
                : (id == "bridge_left" ? "plot_bridge_left"
                : (id == "bridge_right" ? "plot_bridge_right"
                : (id == "barn" ? "plot_red_barn" : null))));
            if (linkedPlot != null && _plotZoneMap.TryGetValue(linkedPlot, out var lz) && lz.stage != PlotUnlockStage.Completed)
                lz.CompleteImmediately(null);
            ApplyAllVisibility();
            RefreshActivePads();
            _gm.V10PlayUpgrade(c.Position + Vector3.up * 1.2f);
            _gm.ShowToast($"✅ {c.definition.title}建造完成！");
            _gm.SaveAutoNow();
            _gm.NotifyUiDirty();
        }

        public bool MakeWish()
        {
            if (_wellCooldown > 0f) { _gm.ShowToast($"许愿井还需 {_wellCooldown:0}s 恢复"); return false; }
            if (_gm.Gold < 20) { _gm.ShowToast("许愿需要 20G 绿钞"); return false; }
            _gm.Gold -= 20;
            _wellCooldown = 8f;
            float roll = UnityEngine.Random.value;
            int resource = roll < 0.52f ? (int)RanchV10Resource.Plank : (int)RanchV10Resource.Stone;
            int amount = UnityEngine.Random.Range(2, 6);
            AddToBagOrOverflow(resource, amount);
            _gm.ShowToast($"✨ 许愿井回应：{RanchV10Rules.ResourceNames[resource]} +{amount}");
            _gm.V10PlayUpgrade(_nodes.PadPosition("Pad_Well") + Vector3.up);
            _gm.NotifyUiDirty();
            return true;
        }

        public bool ActivateWaterwheel()
        {
            if (_waterwheelLeft > 8f) { _gm.ShowToast($"水车加速仍在生效 {_waterwheelLeft:0}s"); return false; }
            _waterwheelLeft = 60f;
            _gm.ShowToast("🌊 水车闸门开启：全图机台加速 60 秒！");
            _gm.V10PlayUpgrade(_nodes.PadPosition("Pad_Waterwheel") + Vector3.up);
            _gm.NotifyUiDirty();
            return true;
        }

        public int GetHireCost() => 120 + Workers.Count * 80;

        public bool IsWorkerAssignmentUnlocked(int assignment)
        {
            switch (assignment)
            {
                case 0: return true;
                case 1: return CanProduceResource((int)RanchV10Resource.Clover);
                case 2: return CanProduceResource((int)RanchV10Resource.Alfalfa);
                default: return false;
            }
        }

        private int PickInitialWorkerAssignment()
        {
            int bestAssignment = 0;
            int bestCount = int.MaxValue;
            for (int a = 0; a < 3; a++)
            {
                if (!IsWorkerAssignmentUnlocked(a)) continue;
                int cnt = 0;
                for (int i = 0; i < Workers.Count; i++)
                    if (Workers[i].assignment == a) cnt++;
                if (cnt < bestCount)
                {
                    bestCount = cnt;
                    bestAssignment = a;
                }
            }
            return bestAssignment;
        }

        public void CycleWorkerAssignment(int index)
        {
            if (index < 0 || index >= Workers.Count) return;
            var worker = Workers[index];
            if (worker.state == "ToCanteen" || worker.state == "Resting")
            {
                _gm.ShowToast("员工正在食堂休息，恢复体力后可调整岗位");
                return;
            }
            int nextAssignment = -1;
            for (int step = 1; step <= 2; step++)
            {
                int cand = (worker.assignment + step) % 3;
                if (IsWorkerAssignmentUnlocked(cand)) { nextAssignment = cand; break; }
            }
            if (nextAssignment < 0)
            {
                _gm.ShowToast("修通断桥并开拓对岸牧场后，可切换员工至牧草/苜蓿");
                return;
            }
            if (worker.carried > 0)
            {
                int resource = RanchV10Rules.CropResourceForGroup(worker.assignment);
                worker.carried -= AddPallet(resource, worker.carried);
                if (worker.carried > 0)
                {
                    _gm.ShowToast("原岗位托盘已满，请先巡视收货再调整岗位");
                    worker.state = "IdleFull";
                    return;
                }
            }
            worker.assignment = nextAssignment;
            worker.targetTuft = -1;
            worker.retargetTimer = 0f;
            worker.state = "ToCrop";
            worker.motion?.SetWorking(false);
            worker.motion?.SetCarry(false);
            _gm.ShowToast($"🧑‍🌾 员工 {index + 1} 已切换至{WorkerAssignmentName(worker.assignment)}");
            _gm.NotifyUiDirty();
        }

        public static string WorkerAssignmentName(int assignment)
        {
            switch (assignment)
            {
                case 0: return "小麦";
                case 1: return "牧草";
                default: return "苜蓿";
            }
        }

        public bool HireWorker()
        {
            if (Workers.Count >= WorkerCapacity) { _gm.ShowToast(CanteenLevel <= 0 ? "先建造员工食堂 Lv.1" : "员工已满编，请升级食堂"); return false; }
            int cost = GetHireCost();
            if (_gm.Gold < cost) { _gm.ShowToast($"雇佣需要 {cost}G 绿钞"); return false; }
            _gm.Gold -= cost;
            SpawnWorker(PickInitialWorkerAssignment(), 100f, 0f);
            _gm.ShowToast($"🧑‍🌾 新员工到岗 {Workers.Count}/{WorkerCapacity} · 无日薪");
            _gm.SaveAutoNow();
            _gm.NotifyUiDirty();
            return true;
        }

        public int DepositBagToBarn()
        {
            if (!BarnBuilt) { _gm.ShowToast("红谷仓尚未开放"); return 0; }
            int moved = 0;
            int free = RanchV10Rules.BarnCapacity - BarnTotal;
            for (int i = 0; i < Bag.Length && free > 0; i++)
            {
                if (RanchV10Rules.IsSlotFreeCarryMaterial(i)) continue;
                int amount = Mathf.Min(Bag[i], free);
                Bag[i] -= amount; Barn[i] += amount; moved += amount; free -= amount;
            }
            _gm.ShowToast(moved > 0 ? $"🏚️ 已存入 {moved} 件物资" : "背包为空或谷仓已满");
            _gm.NotifyUiDirty();
            return moved;
        }

        public bool WithdrawBarnResource(int resource)
        {
            if (!BarnBuilt || resource < 0 || resource >= Barn.Length || Barn[resource] <= 0) return false;
            int amount = Mathf.Min(Barn[resource], BagCapacity - BagCount);
            if (amount <= 0) { _gm.ShowToast("背包已满"); return false; }
            Barn[resource] -= amount; Bag[resource] += amount;
            _gm.NotifyUiDirty();
            return true;
        }

        public string GetShelfCategory(int id)
        {
            switch (id)
            {
                case 0: return "生鲜/草捆";
                case 1: return "暖炉美食";
                default: return "匠心手作";
            }
        }

        public bool ShelfAccepts(int shelfId, int resource)
        {
            switch (shelfId)
            {
                case 0:
                    return resource == (int)RanchV10Resource.HayBale
                        || resource == (int)RanchV10Resource.Tomato
                        || resource == (int)RanchV10Resource.Egg
                        || resource == (int)RanchV10Resource.Fish
                        || resource == (int)RanchV10Resource.Wool
                        || resource == (int)RanchV10Resource.Milk
                        || resource == (int)RanchV10Resource.Apple
                        || resource == (int)RanchV10Resource.Berry
                        || resource == (int)RanchV10Resource.Citrus;
                case 1:
                    return resource == (int)RanchV10Resource.TomatoJuice
                        || resource == (int)RanchV10Resource.Cake
                        || resource == (int)RanchV10Resource.GrilledFish
                        || resource == (int)RanchV10Resource.Cheese
                        || resource == (int)RanchV10Resource.Honey
                        || resource == (int)RanchV10Resource.BerryJam
                        || resource == (int)RanchV10Resource.SunflowerOil;
                case 2:
                    return resource == (int)RanchV10Resource.Sweater
                        || resource == (int)RanchV10Resource.FineCloth
                        || resource == (int)RanchV10Resource.Rope
                        || resource == (int)RanchV10Resource.ClayPot;
                default: return false;
            }
        }

        /// <summary>判断动物围栏（鸡/羊/牛）是否已通过开荒建造解锁。</summary>
        public bool IsPenUnlocked(string penKey)
        {
            if (_plotZoneMap.Count == 0 || string.IsNullOrEmpty(penKey)) return true;
            if (penKey == "Chicken") return IsPlotZoneCompleted("plot_chicken_pen");
            if (penKey == "Sheep") return IsPlotZoneCompleted("plot_north_west_pasture");
            if (penKey == "Cow") return IsPlotZoneCompleted("plot_north_east_pasture");
            return true;
        }

        /// <summary>判断地块大类（0麦/1草/2苜/3苹果/4鸡/5羊/6牛）的基础区域是否已完成开荒立项。</summary>
        public bool IsPlotGroupBaseUnlocked(int group)
        {
            if (_plotZoneMap.Count == 0) return true;
            switch (group)
            {
                case 0: return true; // 起始麦田（内部逐格由铁锹开荒控制）
                case 1: return IsPlotZoneCompleted("plot_north_west_pasture");
                case 2: return IsPlotZoneCompleted("plot_north_east_pasture");
                case 3: return IsPlotZoneCompleted("plot_north_east_pasture");
                case 4: return IsPenUnlocked("Chicken");
                case 5: return IsPenUnlocked("Sheep");
                case 6: return IsPenUnlocked("Cow");
                default: return true;
            }
        }

        /// <summary>判断某商品当前阶段是否已可产出或已有存货，避免顾客需求前期无法提供的物品造成排队死锁。</summary>
        public bool CanProduceResource(int resource)
        {
            if (resource < 0 || resource >= RanchV10Rules.ResourceCount) return false;
            if (Bag[resource] > 0 || (BarnBuilt && Barn[resource] > 0)) return true;
            for (int s = 0; s < Shelves.Count; s++)
                if (Shelves[s].items[resource] > 0) return true;
            int palletIdx = RanchV10Rules.FindPalletIndexForResource(resource);
            if (palletIdx >= 0 && palletIdx < Pallets.Count && Pallets[palletIdx].resource == resource && Pallets[palletIdx].count > 0)
                return true;

            bool hasPlots = _nodes.PlotZones.Count > 0;
            bool leftBridgeOpen = hasPlots ? IsPlotZoneCompleted("plot_bridge_left") : (GetConstruction("bridge_left")?.completed == true);
            bool rightBridgeOpen = hasPlots ? IsPlotZoneCompleted("plot_bridge_right") : (GetConstruction("bridge_right")?.completed == true);
            bool bakeryReady = IsMachineBuilt("bakery") || (hasPlots && IsPlotZoneCompleted("plot_blacksmith_food"));
            bool loomReady = leftBridgeOpen && (IsMachineBuilt("loom") || (hasPlots && IsPlotZoneCompleted("plot_north_west_pasture")));
            bool cheeseReady = rightBridgeOpen && (IsMachineBuilt("cheese") || (hasPlots && IsPlotZoneCompleted("plot_north_east_pasture")));

            switch ((RanchV10Resource)resource)
            {
                case RanchV10Resource.Wheat:
                case RanchV10Resource.WildGrass:
                case RanchV10Resource.HayBale: return true;
                case RanchV10Resource.Tomato: return _tomatoHarvested;
                case RanchV10Resource.TomatoJuice: return _juiceProduced;
                case RanchV10Resource.Egg: return IsPenUnlocked("Chicken");
                case RanchV10Resource.Log:
                case RanchV10Resource.Plank: return !hasPlots || IsPlotZoneCompleted("plot_sawmill");
                case RanchV10Resource.Cake: return bakeryReady;
                case RanchV10Resource.Fish: return hasPlots && IsPlotZoneCompleted("plot_fishing_cart");
                case RanchV10Resource.GrilledFish: return bakeryReady && hasPlots && IsPlotZoneCompleted("plot_fishing_cart");
                case RanchV10Resource.Clover:
                case RanchV10Resource.Wool: return leftBridgeOpen && (!hasPlots || IsPlotZoneCompleted("plot_north_west_pasture"));
                case RanchV10Resource.Sweater: return loomReady;
                case RanchV10Resource.FineCloth: return loomReady && hasPlots && IsPlotZoneCompleted("plot_highland_crops");
                case RanchV10Resource.Alfalfa:
                case RanchV10Resource.Milk:
                case RanchV10Resource.Apple:
                case RanchV10Resource.Citrus: return rightBridgeOpen && (!hasPlots || IsPlotZoneCompleted("plot_north_east_pasture"));
                case RanchV10Resource.Cheese: return cheeseReady;
                case RanchV10Resource.Berry: return leftBridgeOpen && hasPlots && IsPlotZoneCompleted("plot_hardwood_bamboo");
                case RanchV10Resource.Honey:
                case RanchV10Resource.Rope: return hasPlots && IsPlotZoneCompleted("plot_reed_rope");
                case RanchV10Resource.BerryJam:
                case RanchV10Resource.SunflowerOil: return leftBridgeOpen && hasPlots && IsPlotZoneCompleted("plot_jam_oil_mill");
                default: return false;
            }
        }

        public bool IsShelfProducible(int shelfId)
        {
            if (shelfId < 0 || shelfId >= Shelves.Count) return false;
            var shelf = Shelves[shelfId];
            if (!shelf.unlocked || shelf.pad == null) return false;
            if (shelf.Total > 0) return true;
            for (int r = 0; r < RanchV10Rules.ResourceCount; r++)
                if (ShelfAccepts(shelfId, r) && CanProduceResource(r)) return true;
            return false;
        }

        public string GetWorkerSummary()
        {
            if (Workers.Count == 0) return "尚未雇佣员工";
            float total = 0f;
            int resting = 0;
            for (int i = 0; i < Workers.Count; i++)
            {
                total += Workers[i].stamina;
                if (Workers[i].state == "Resting" || Workers[i].state == "ToCanteen") resting++;
            }
            return $"{Workers.Count}/{WorkerCapacity} 人 · 平均体力 {Mathf.RoundToInt(total / Workers.Count)}% · 休息 {resting} 人 · 食堂苹果 {CanteenApples}";
        }

        // 飞行动画可以继续播放。保存前先结清物资和钱款，回调只执行一次。
        public void SettlePendingTransfers()
        {
            for (int i = 0; i < _flights.Count; i++) _flights[i].Settle();
        }

        public RanchV10SaveData BuildSave()
        {
            SettlePendingTransfers();
            var save = new RanchV10SaveData
            {
                mowerLevel = MowerLevel, pickLevel = PickLevel, axeLevel = AxeLevel,
                canteenLevel = CanteenLevel, canteenApples = CanteenApples,
                bagYieldCarry = _bagYieldCarry, barnBuilt = BarnBuilt,
                pendingShopCash = PendingShopCash, waterwheelLeft = _waterwheelLeft,
                riverSpawnTimer = _riverSpawnTimer, wellCooldown = _wellCooldown
            };
            Array.Copy(Bag, save.bag, Bag.Length);
            Array.Copy(Barn, save.barn, Barn.Length);
            Array.Copy(UnlockedPlots, save.unlockedPlots, UnlockedPlots.Length);
            var cleared = new List<string>();
            for (int i = 0; i < Obstacles.Count; i++) if (Obstacles[i].cleared) cleared.Add(Obstacles[i].key);
            save.clearedObstacles = cleared.ToArray();
            save.pallets = new RanchV10PalletSave[Pallets.Count];
            for (int i = 0; i < Pallets.Count; i++) save.pallets[i] = new RanchV10PalletSave { key = RanchV10Rules.PalletNames[i], count = Pallets[i].count };
            save.pens = new RanchV10PenSave[Pens.Count];
            for (int i = 0; i < Pens.Count; i++) save.pens[i] = new RanchV10PenSave { key = Pens[i].key, feed = Pens[i].feed, productionTimer = Pens[i].timer };
            save.machines = new RanchV10MachineSave[Machines.Count];
            for (int i = 0; i < Machines.Count; i++)
            {
                var m = Machines[i];
                save.machines[i] = new RanchV10MachineSave { key = m.key, built = m.built, timer = m.timer };
                Array.Copy(m.inputs, save.machines[i].inputs, m.inputs.Length);
            }
            save.shelves = new RanchV10ShelfSave[Shelves.Count];
            for (int i = 0; i < Shelves.Count; i++)
            {
                var s = Shelves[i];
                save.shelves[i] = new RanchV10ShelfSave { id = s.id, unlocked = s.unlocked };
                Array.Copy(s.items, save.shelves[i].items, s.items.Length);
            }
            save.constructions = new RanchV10ConstructionSave[Constructions.Count];
            for (int i = 0; i < Constructions.Count; i++)
            {
                var c = Constructions[i];
                save.constructions[i] = new RanchV10ConstructionSave
                {
                    id = c.definition.id, goldDeposited = c.goldDeposited, started = c.started,
                    completed = c.completed, remaining = c.remaining, duration = c.duration, adHalved = c.adHalved
                };
                Array.Copy(c.deposited, save.constructions[i].deposited, c.deposited.Length);
            }
            save.workers = new RanchV10WorkerSave[Workers.Count];
            for (int i = 0; i < Workers.Count; i++) save.workers[i] = new RanchV10WorkerSave { assignment = Workers[i].assignment, stamina = Workers[i].stamina, buffLeft = Workers[i].buffLeft };
            save.storedWheat = _storedWheat;
            save.chickenFed = _chickenFed;
            save.firstSale = _firstSale;
            save.juiceProduced = _juiceProduced;
            save.tomatoHarvested = _tomatoHarvested;
            save.tomatoExpansion = _tomatoExpansion;
            save.helperCarried = _rescueNpcCarried;
            save.hayInput = _hayBalerInput;
            save.hayOutput = _hayBalerOutput;
            save.hayTimer = _hayBalerTimer;
            save.juiceTimer = _juicerTimer;
            save.groundDrops = new V10DropSave[_groundCropDrops.Count];
            for (int i = 0; i < _groundCropDrops.Count; i++)
            {
                var drop = _groundCropDrops[i];
                save.groundDrops[i] = new V10DropSave { resource = drop.resource, qty = drop.qty,
                    x = drop.landPos.x, z = drop.landPos.z };
            }
            FillV103Save(save);
            FillFarmTilesSave(save);
            FillTomatoLoopSave(save);
            return save;
        }

        public void DebugGrantResources()
        {
            _gm.Gold += 10000;
            _gm.Diamonds += 100;
            Array.Clear(Bag, 0, Bag.Length);
            int[] amounts = { 30, 55, 16, 20, 30, 16, 20, 30, 16, 20, 20, 24, 45 };
            for (int i = 0; i < amounts.Length && i < Barn.Length; i++) Barn[i] = amounts[i];
            for (int i = 14; i < Barn.Length; i++) Barn[i] = 25;
            for (int i = 0; i < Bag.Length; i++)
            {
                if (i == (int)RanchV10Resource.Barn) continue;
                int room = Mathf.Max(0, BagCapacity - BagCount);
                if (room <= 0) break;
                Bag[i] = Mathf.Min(Mathf.Min(12, Barn[i]), room);
            }
            _gm.ShowToast("V10.3 全量测试物资已发放（含复合建材与谷仓缓冲）");
            _gm.NotifyUiDirty();
        }
    }
}
