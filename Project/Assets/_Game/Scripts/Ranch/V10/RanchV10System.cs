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
    }

    public sealed class V10GroundToken
    {
        public Transform visual;
        public Vector3 pos;
        public float age;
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
        public CozyMeshyPlayerMotion motion;
        public Vector3 position;
        public int shelfId;
        public int wantQty;
        public int bought;
        public float buyTimer;
        public float slotOffsetX;
        public string state;
        public Vector3 Position => position;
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
        private float _customerSpawnTimer = 5f;
        private float _riverSpawnTimer = 12f;
        private float _waterwheelLeft;
        private float _wellCooldown;
        private float _bagYieldCarry;
        private float _forgeTimer = -1f;
        private int _forgeStrike;
        private int _bagInbound;
        private int _cashVisibleCount = -1;
        private int _collectionCombo;
        private float _collectionComboTimer;
        private bool _scenePrepared;

        public bool IsInitialized { get; private set; }
        public int MowerLevel { get; private set; } = 1;
        public int PickLevel { get; private set; } = 1;
        public int AxeLevel { get; private set; } = 1;
        public int CanteenLevel { get; private set; }
        public int CanteenApples { get; private set; }
        public bool BarnBuilt { get; private set; }
        public int PendingShopCash { get; private set; }
        public float WaterwheelLeft => _waterwheelLeft;
        public float WellCooldown => _wellCooldown;
        public int WorkerCapacity => RanchV10Rules.CanteenStaffCap(CanteenLevel);
        public int BagInbound => _bagInbound;
        public int BagCapacity => _gm.GetMaxCargoBag();
        public int BagCount
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < Bag.Length; i++) sum += Bag[i];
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

        public string CurrentStep
        {
            get
            {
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
            _customerSpawnTimer = 5f;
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
            AxeLevel = Mathf.Clamp(save.axeLevel, 1, 3);
            CanteenLevel = Mathf.Clamp(save.canteenLevel, 0, 4);
            CanteenApples = Mathf.Clamp(save.canteenApples, 0, 40);
            BarnBuilt = save.barnBuilt;
            PendingShopCash = Mathf.Max(0, save.pendingShopCash);
            Copy(save.bag, Bag);
            Copy(save.barn, Barn);
            if (save.unlockedPlots != null)
                for (int i = 0; i < UnlockedPlots.Length && i < save.unlockedPlots.Length; i++) UnlockedPlots[i] = save.unlockedPlots[i] || i % 3 == 0;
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
                var shelf = new V10ShelfRuntime { id = i, pad = pad, unlocked = i < 4 };
                Shelves.Add(shelf);
                CreateShelfSlots(shelf);
            }
            if (save?.shelves == null) return;
            for (int i = 0; i < save.shelves.Length; i++)
            {
                var data = save.shelves[i];
                if (data.id < 0 || data.id >= Shelves.Count) continue;
                var shelf = Shelves[data.id];
                shelf.unlocked = data.unlocked || data.id < 4;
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
                SpawnWorker(data.assignment, data.stamina, data.buffLeft);
            }
        }

        public void Tick(float dt, bool modalOpen)
        {
            if (!IsInitialized) return;
            if (_waterwheelLeft > 0f) _waterwheelLeft = Mathf.Max(0f, _waterwheelLeft - dt);
            if (_wellCooldown > 0f) _wellCooldown = Mathf.Max(0f, _wellCooldown - dt);
            if (_collectionComboTimer > 0f)
            {
                _collectionComboTimer -= dt;
                if (_collectionComboTimer <= 0f) _collectionCombo = 0;
            }
            TickForge(dt);
            TickConstructions(dt);
            TickMachines(dt);
            TickPens(dt);
            TickWorkers(dt);
            TickCustomers(dt);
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
                _bagYieldCarry += cut * multiplier;
                int whole = Mathf.FloorToInt(_bagYieldCarry + 0.0001f);
                _bagYieldCarry = Mathf.Max(0f, _bagYieldCarry - whole);
                if (whole <= 0) continue;
                int accepted = _rvGoldenMowerLeft > 0f
                    ? AddPallet(resource, whole)
                    : AddToBagOrOverflow(resource, whole);
                if (_rvGoldenMowerLeft > 0f && accepted < whole)
                    accepted += AddToBagOrOverflow(resource, whole - accepted);
                if (accepted < whole)
                    _gm.ShowToast("🎒 背包与托盘已满，先巡视收货或建造红谷仓");
                SpawnResourceFlight(fxPos + Vector3.up * 0.3f, _gm.PlayerPos + Vector3.up * 1.0f, resource, null, true);
            }
            if (totalCut > 0) _gm.V10AddLifetimeMowed(totalCut);
            _gm.NotifyUiDirty();
        }

        public int AddToBagOrOverflow(int resource, int amount)
        {
            if (resource < 0 || resource >= Bag.Length || amount <= 0) return 0;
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
            return toBag + toPallet + toBarn;
        }

        public bool TryAddBag(int resource, int amount)
        {
            if (resource < 0 || resource >= Bag.Length || amount < 0 || BagCount + amount > BagCapacity) return false;
            Bag[resource] += amount;
            return true;
        }

        public int AddPallet(int resource, int amount)
        {
            if (resource < 0 || resource == (int)RanchV10Resource.Barn || amount <= 0) return 0;
            int palletIdx = RanchV10Rules.FindPalletIndexForResource(resource);
            if (palletIdx < 0 || palletIdx >= Pallets.Count) return 0;
            var pallet = Pallets[palletIdx];
            int accepted = Mathf.Min(amount, Mathf.Max(0, pallet.Capacity - pallet.count));
            if (accepted > 0)
            {
                pallet.count += accepted;
                SyncPalletVisual(pallet);
            }
            return accepted;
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

        public bool CanAfford(RanchV10Recipe recipe)
        {
            if (recipe == null || _gm.Gold < recipe.gold) return false;
            for (int i = 0; i < Bag.Length; i++) if (Bag[i] < (recipe.items != null ? recipe.items[i] : 0)) return false;
            return true;
        }

        private void Spend(RanchV10Recipe recipe)
        {
            _gm.Gold -= recipe.gold;
            for (int i = 0; i < Bag.Length; i++) Bag[i] -= recipe.items != null ? recipe.items[i] : 0;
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
                case RanchV10Tool.Mower: return "割草机";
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
            if (roll < 0.12f)
            {
                _gm.Diamonds += 1;
                _gm.ShowToast("💎 许愿井回应：钻石 +1");
            }
            else
            {
                int resource = roll < 0.56f ? (int)RanchV10Resource.Plank : (int)RanchV10Resource.Stone;
                int amount = UnityEngine.Random.Range(2, 6);
                AddToBagOrOverflow(resource, amount);
                _gm.ShowToast($"✨ 许愿井回应：{RanchV10Rules.ResourceNames[resource]} +{amount}");
            }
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

        public void CycleWorkerAssignment(int index)
        {
            if (index < 0 || index >= Workers.Count) return;
            var worker = Workers[index];
            if (worker.state == "ToCanteen" || worker.state == "Resting")
            {
                _gm.ShowToast("员工正在食堂休息，恢复体力后可调整岗位");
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
            worker.assignment = (worker.assignment + 1) % 3;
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
            SpawnWorker(Workers.Count % 3, 100f, 0f);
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
                case 0: return "禽蛋";
                case 1: return "烘焙";
                case 2: return "毛纺";
                case 3: return "乳品";
                case 4: return "水果";
                default: return "牧场特产";
            }
        }

        public bool ShelfAccepts(int shelfId, int resource)
        {
            switch (shelfId)
            {
                case 0: return resource == (int)RanchV10Resource.Egg || resource == (int)RanchV10Resource.Fish;
                case 1: return resource == (int)RanchV10Resource.Cake || resource == (int)RanchV10Resource.GrilledFish;
                case 2: return resource == (int)RanchV10Resource.Wool || resource == (int)RanchV10Resource.Sweater || resource == (int)RanchV10Resource.FineCloth;
                case 3: return resource == (int)RanchV10Resource.Milk || resource == (int)RanchV10Resource.Cheese;
                case 4: return resource == (int)RanchV10Resource.Apple || resource == (int)RanchV10Resource.Berry || resource == (int)RanchV10Resource.Citrus;
                case 5: return resource == (int)RanchV10Resource.Honey || resource == (int)RanchV10Resource.BerryJam || resource == (int)RanchV10Resource.SunflowerOil || resource == (int)RanchV10Resource.Cheese;
                default: return false;
            }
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

        public RanchV10SaveData BuildSave()
        {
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
            FillV103Save(save);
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
                Bag[i] = Mathf.Min(12, Barn[i]);
            }
            _gm.ShowToast("V10.3 全量测试物资已发放（含复合建材与谷仓缓冲）");
            _gm.NotifyUiDirty();
        }
    }
}
