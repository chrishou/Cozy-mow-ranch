using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyMowRanch
{
    public enum RanchModalType
    {
        None,
        Bench,
        Pen,
        Warehouse,
        Helper,
        Talent,
        Ad,
        DayDetail,
        Offline,
        Save,
        PenExpand   // 果冻扩建弹窗（RanchUIManager 从 Pen 面板跳转，含 penKey）
    }

    public class SideAlertItem
    {
        public string uid;
        public string key;
        public string severity; // "danger", "warn", "info"
        public string icon;
        public string title;
        public string desc;
        public Vector3 worldPos;
        public bool hasPos;
        public int count;
        public float life;
        public float maxLife;
    }

    public class FloatingPopupItem
    {
        public Vector3 worldPos;
        public string text;
        public Color color;
        public float life;
        public float maxLife;
    }

    public class ActivePadInfo
    {
        public string id;
        public Vector3 worldPos;
        public float radiusMeters;
        public string icon;
        public string label;
        public string sub;
        public int cost;
        public Color color;
        public bool compact;
        public bool isAd;
        public Action onActivate;
    }

    public class ChapterQuestDef
    {
        public string id;
        public int ch;
        public string step;
        public string chName;
        public string text;
        public int gold;
        public int gem;
        public int promoteStar;
        public Func<RanchGameManager, Vector2Int> progressFn;
        public Func<RanchGameManager, Vector3> targetFn;
    }

    /// <summary>
    /// Central V9.0 SSOT runtime manager for Cozy Mow Ranch Stage 1 in 3D.
    /// Ports 100% of the validated HTML5 prototype gameplay loops directly into Tuanjie/Unity.
    /// </summary>
    public partial class RanchGameManager : MonoBehaviour
    {
        public static RanchGameManager Instance { get; private set; }

        [SerializeField] private RanchSceneBindings bindings;

        public EconomySSOT SSOT { get; private set; }
        public IAdService Ads { get; private set; }
        public RanchSceneBindings Bindings => bindings;

        // ---- Core Time & Progression ----
        public int DayCount { get; private set; } = 1;
        public float DayTime { get; private set; } = 38.57f;
        public bool SettledToday { get; private set; }
        public bool Stage2Unlocked { get; private set; }
        public int QuestIdx { get; private set; }
        public int RanchStar { get; private set; } = 1;
        public bool FreeExploreUnlocked { get; private set; }
        public bool IsPlayerInShopZone { get; private set; }

        // ---- Plan D: F06 Automatic Feeder Pickup Truck (Unlimited Grass Stock, L-Shaped Uniform Feeding) ----
        public int FeederGrassStock { get; private set; }
        public int FeederSpeedLv { get; private set; } = 1;
        public string FeederState { get; private set; } = "idle"; // idle | loading | to_lane | feeding | returning
        public Vector3 FeederPos;
        public float FeederYawDeg = 90f;
        public int FeederCarriedGrass { get; private set; }
        private float _feederDispatchTimer;
        private int _feederFeedStep;
        private readonly int[] _feederAlloc = new int[3];

        // Pre-built stack slots are resolved once; per-frame refresh only changes visibility and transforms.
        private bool _stackVisualCacheInitialized;
        private Transform[][] _shelfItemSlots;
        private Transform[][] _outputPalletSlots;
        private Transform _backDrawerItemsRoot;

        // ---- Economy ----
        public int Gold { get; set; } = 60;
        public int Diamonds { get; set; }
        public int GrassLv { get; private set; } = 1;
        public int ShopCapLv { get; private set; } = 1;
        public int BestDailyRevenue { get; private set; }
        public int DailyRevenue { get; private set; }
        public int DailyDiamonds { get; private set; }
        public readonly int[] DailySold = new int[ProductMeta.Count];
        public readonly int[] LifetimeSold = new int[ProductMeta.Count];
        public int LifetimeMowed { get; private set; }
        public int LifetimeTruckOrders { get; private set; }
        public readonly List<int> RecentNetPerMin = new List<int>(4);

        public bool HasLastSettlement { get; private set; }
        public int LastSettleDay { get; private set; }
        public int LastSettleRev { get; private set; }
        public int LastSettleWages { get; private set; }
        public int LastSettleNet { get; private set; }
        public int LastSettleDiamonds { get; private set; }
        public bool LastSettleDoubleClaimed { get; private set; }

        // ---- Permanent Talents & Mower ----
        public int TalentSpeed { get; private set; }
        public int TalentWage { get; private set; }
        public int TalentShelf { get; private set; }
        public int TalentGrass { get; private set; }

        public int MowerAtkLv { get; private set; } = 1;
        public int MowerRadLv { get; private set; } = 1;
        public int GrassBinLv { get; private set; } = 1;
        public int CargoBagLv { get; private set; } = 1;

        // ---- Player ----
        public Vector3 PlayerPos { get; private set; }
        public float PlayerYawDeg { get; private set; }
        public bool PlayerInMower { get; private set; }
        public int PlayerGrass { get; private set; }
        public int PlayerPills { get; private set; }
        private CharacterController _playerCC;
        private readonly Collider[] _obstacleHits = new Collider[16];
        private const float PlayerFootRadius = 0.42f;
        private const float PlayerMowerRadius = 0.62f;
        public readonly int[] PlayerBag = new int[ProductMeta.Count];
        private float _yieldCarry;
        private float _mowTickTimer;
        private float _shoutCd;
        public float StreetShoutActiveLeft { get; private set; }
        public float StreetShoutCooldownLeft => _shoutCd;
        public float StreetShoutRadius => SSOT?.shop_and_events?.street_shout != null ? RanchCoords.PxToMeters(SSOT.shop_and_events.street_shout.radius_px) : 4.75f;
        public float StreetShoutActiveDuration => Mathf.Max(0.1f, SSOT?.shop_and_events?.street_shout?.active_sec ?? 1.2f);
        public float StreetShoutCooldownDuration => Mathf.Max(0.1f, SSOT?.shop_and_events?.street_shout?.interval_sec ?? 6f);
        private float _attackCd;
        public float CashierTimer { get; private set; }
        public float CheckoutRate { get; private set; }

        // Parked / Returning Mower
        private enum MowerParkMode { Parked, Riding, Returning }
        private MowerParkMode _mowerParkMode = MowerParkMode.Parked;
        private Vector3 _parkedMowerPos;
        private float _parkedMowerYaw;

        // ---- Buffs ----
        public float BuffSpeedLeft { get; private set; }
        public float BuffDroneLeft { get; private set; }
        public float BuffFrenzyLeft { get; private set; }
        private float _droneAngle;
        private float _droneTick;
        private Vector3 _dronePos;

        // ---- Active Modals & UI Events ----
        public RanchModalType ActiveModal { get; private set; } = RanchModalType.None;
        public string ActivePenKey { get; private set; }
        public string ActiveHelperRole { get; private set; }
        public string PendingAdSlot { get; private set; }
        public bool PendingAdIsField { get; private set; }
        public string PendingAdTitle { get; private set; }
        public string PendingAdDesc { get; private set; }
        public int PendingOfflineGold { get; private set; }
        public int PendingOfflineMins { get; private set; }

        public readonly List<SideAlertItem> SideAlerts = new List<SideAlertItem>(6);
        public readonly List<FloatingPopupItem> FloatingPopups = new List<FloatingPopupItem>(24);
        public string ToastMessage { get; private set; }
        public float ToastTimer { get; private set; }

        public string ActivePadHoldId { get; private set; }
        public float ActivePadHoldProgress { get; private set; }
        public Vector3 ActivePadHoldPos { get; private set; }
        private readonly Dictionary<string, float> _padCds = new Dictionary<string, float>();

        // Input drag joystick
        private bool _dragging;
        private Vector2 _dragOrigin;
        private Vector2 _dragDelta;

        // Internal state flags
        private bool _wasNight;
        private bool _wasStaffShift = true;
        private float _autoSaveTimer;
        public string LastSavedAt { get; private set; } = "";
        private float _padRefreshTimer;
        private readonly List<ActivePadInfo> _activePadsCache = new List<ActivePadInfo>(32);
        private readonly List<string> _padCdKeysBuf = new List<string>(32);

        public IReadOnlyList<ActivePadInfo> ActivePads => _activePadsCache;
        public List<ChapterQuestDef> ChapterQuests { get; private set; }

        public event Action OnUiDirty;

        public void SetBindings(RanchSceneBindings b) => bindings = b;

        private void Awake()
        {
            Instance = this;
            SSOT = EconomySSOT.LoadFromResources();
            if (SSOT == null) return;
            if (bindings == null) bindings = FindObjectOfType<RanchSceneBindings>();
            AutoResolveOrCreateLogicAnchors();
            Ads = new MockAdService(SSOT.monetization_and_offline);
            BuildChapterQuests();
            InitSimulationStructures();

            if (bindings != null && bindings.grassSystem != null)
            {
                bindings.grassSystem.OnTuftDamaged += HandleGrassDamaged;
            }
        }

        /// <summary>
        /// Ensures all Editor logic anchors in RanchSceneBindings are populated even if Play was pressed
        /// before running CozyMow -> Setup Editor Logic Anchors (prevents any null -> Vector3.zero fallback!).
        /// </summary>
        private void AutoResolveOrCreateLogicAnchors()
        {
            if (bindings == null) return;
            Transform root = GameObject.Find("14_Logic_Anchors_And_Bounds")?.transform;
            if (root == null) root = new GameObject("14_Logic_Anchors_And_Bounds").transform;

            Transform FindOrCreatePt(string name, Vector3 defaultPos)
            {
                var ex = GameObject.Find(name);
                if (ex != null) return ex.transform;
                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                go.transform.position = defaultPos;
                return go.transform;
            }

            BoxCollider FindOrCreateZone(string name, Vector3 defaultCenter, Vector3 defaultSize)
            {
                var ex = GameObject.Find(name);
                if (ex != null && ex.GetComponent<BoxCollider>() != null) return ex.GetComponent<BoxCollider>();
                var go = ex != null ? ex : new GameObject(name);
                if (ex == null) { go.transform.SetParent(root, false); go.transform.position = defaultCenter; }
                var bc = go.AddComponent<BoxCollider>();
                bc.isTrigger = true;
                bc.size = defaultSize;
                return bc;
            }

            if (bindings.playableAreaBounds == null) bindings.playableAreaBounds = FindOrCreateZone("PlayableAreaBounds", new Vector3(0f, 1.0f, -0.2f), new Vector3(35.4f, 2.0f, 62.8f));
            if (bindings.grassFieldZone == null)     bindings.grassFieldZone     = FindOrCreateZone("GrassFieldZone",     new Vector3(-0.2f, 1.0f, -10.8f), new Vector3(27.6f, 2.0f, 14.0f));
            if (bindings.shopInteriorZone == null)   bindings.shopInteriorZone   = FindOrCreateZone("ShopInteriorZone",   new Vector3(-3.6f, 1.0f, -24.2f), new Vector3(22.6f, 2.0f, 7.0f));
            if (bindings.spPlayer == null)           bindings.spPlayer           = FindOrCreatePt("SP_Player",       new Vector3(-1.8f, 0.04f, -1.8f));
            if (bindings.portalStage2 == null)       bindings.portalStage2       = FindOrCreatePt("Portal_Stage2",   new Vector3(15.5f, 0.04f, 30.7f));
            if (bindings.parkedMowerHome == null)    bindings.parkedMowerHome    = FindOrCreatePt("ParkedMowerHome", new Vector3(11.9f, 0.04f, -9.5f));

            if (bindings.penCenters == null || bindings.penCenters.Length < 3 || bindings.penCenters[0] == null)
            {
                bindings.penCenters = new[]
                {
                    FindOrCreatePt("SP_Cow",     new Vector3(-7.6f, 0.04f, 19.2f)),
                    FindOrCreatePt("SP_Sheep",   new Vector3(-7.6f, 0.04f, 12.2f)),
                    FindOrCreatePt("SP_Chicken", new Vector3(-7.6f, 0.04f,  5.1f))
                };
            }
            if (bindings.penTroughs == null || bindings.penTroughs.Length < 3 || bindings.penTroughs[0] == null)
            {
                bindings.penTroughs = new[]
                {
                    FindOrCreatePt("Trough_Cow",     new Vector3(-2.0f, 0.04f, 19.2f)),
                    FindOrCreatePt("Trough_Sheep",   new Vector3(-2.0f, 0.04f, 12.2f)),
                    FindOrCreatePt("Trough_Chicken", new Vector3(-2.0f, 0.04f,  5.1f))
                };
            }
            if (bindings.penSafeBounds == null || bindings.penSafeBounds.Length < 3 || bindings.penSafeBounds[0] == null)
            {
                bindings.penSafeBounds = new[]
                {
                    FindOrCreateZone("SafeBounds_Cow",     new Vector3(-7.6f, 0.5f, 19.2f), new Vector3(11.0f, 1.0f, 3.2f)),
                    FindOrCreateZone("SafeBounds_Sheep",   new Vector3(-7.6f, 0.5f, 12.2f), new Vector3(11.0f, 1.0f, 3.2f)),
                    FindOrCreateZone("SafeBounds_Chicken", new Vector3(-7.6f, 0.5f,  5.1f), new Vector3(11.0f, 1.0f, 3.2f))
                };
            }
            if (bindings.interactionPads == null || bindings.interactionPads.Length < 15 || bindings.interactionPads[0] == null)
            {
                string[] padNames =
                {
                    "P01_CowSouthGate", "P02_SheepSouthGate", "P03_ChickenSouthGate",
                    "P04_CowTrough", "P05_SheepTrough", "P06_ChickenTrough",
                    "P07_PickupGrassBay", "P08_MeadowCenter", "P09_TractorGarage", "P10_RedBarnHR",
                    "P11_BakeryPad", "P12_LoomPad", "P13_CheesePad",
                    "P14_CashierPad", "P15_WholesaleTruckPad"
                };
                bindings.interactionPads = new Transform[15];
                for (int i = 0; i < 15; i++)
                    bindings.interactionPads[i] = FindOrCreatePt(padNames[i], PlanDLogicGizmosDrawer.InteractionPadsP01ToP15[i]);
            }
            if (bindings.workshopPositions == null || bindings.workshopPositions.Length < 3 || bindings.workshopPositions[0] == null)
            {
                bindings.workshopPositions = new[]
                {
                    FindOrCreatePt("Workshop_Bakery", new Vector3(12.8f, 0.04f, 12.8f)),
                    FindOrCreatePt("Workshop_Loom",   new Vector3(12.8f, 0.04f,  7.0f)),
                    FindOrCreatePt("Workshop_Cheese", new Vector3(12.8f, 0.04f,  1.2f))
                };
            }
            if (bindings.outputPallets == null || bindings.outputPallets.Length < 3 || bindings.outputPallets[0] == null)
            {
                bindings.outputPallets = new[]
                {
                    FindOrCreatePt("O01_BakeryPallet", new Vector3(8.8f, 0.04f, 14.2f)),
                    FindOrCreatePt("O02_LoomPallet",   new Vector3(8.8f, 0.04f,  8.4f)),
                    FindOrCreatePt("O03_CheesePallet", new Vector3(8.8f, 0.04f,  2.6f))
                };
            }
            if (bindings.shelfAnchors == null || bindings.shelfAnchors.Length < 6 || bindings.shelfAnchors[0] == null)
            {
                Vector3[] sDef =
                {
                    new Vector3(-11.4f, 0.04f, -23.4f), new Vector3(-6.4f, 0.04f, -23.4f), new Vector3(-1.4f, 0.04f, -23.4f),
                    new Vector3(-11.4f, 0.04f, -25.8f), new Vector3(-6.4f, 0.04f, -25.8f), new Vector3(-1.4f, 0.04f, -25.8f)
                };
                bindings.shelfAnchors = new Transform[6];
                for (int i = 0; i < 6; i++)
                {
                    var vis = (bindings.shelfVisuals != null && i < bindings.shelfVisuals.Length) ? bindings.shelfVisuals[i] : null;
                    bindings.shelfAnchors[i] = FindOrCreatePt($"S0{i + 1}_Shelf", vis != null ? vis.position : sDef[i]);
                }
            }
            if (bindings.cashierPadAnchor == null)  bindings.cashierPadAnchor  = bindings.interactionPads[13];
            if (bindings.shopSouthDoorExit == null) bindings.shopSouthDoorExit = FindOrCreatePt("ShopSouthDoorExit", new Vector3(-3.6f, 0.04f, -28.6f));
            if (bindings.queueSlots == null || bindings.queueSlots.Length < 4 || bindings.queueSlots[0] == null)
            {
                bindings.queueSlots = new[]
                {
                    FindOrCreatePt("WP_Queue_0", new Vector3(5.2f, 0.04f, -23.7f)),
                    FindOrCreatePt("WP_Queue_1", new Vector3(5.2f, 0.04f, -24.75f)),
                    FindOrCreatePt("WP_Queue_2", new Vector3(5.2f, 0.04f, -25.8f)),
                    FindOrCreatePt("WP_Queue_3", new Vector3(5.2f, 0.04f, -26.85f))
                };
            }
            if (bindings.spCustLeft == null)      bindings.spCustLeft      = FindOrCreatePt("SP_Cust_L",  new Vector3(-16.5f, 0.04f, -28.6f));
            if (bindings.spCustRight == null)     bindings.spCustRight     = FindOrCreatePt("SP_Cust_R",  new Vector3(  9.0f, 0.04f, -28.6f));
            if (bindings.streetLaneWalk == null)  bindings.streetLaneWalk  = FindOrCreatePt("Lane_Walk",  new Vector3(  0.0f, 0.04f, -28.6f));
            if (bindings.streetLaneBike == null)  bindings.streetLaneBike  = FindOrCreatePt("Lane_Bike",  new Vector3(  0.0f, 0.04f, -29.1f));
            if (bindings.streetLaneTrike == null) bindings.streetLaneTrike = FindOrCreatePt("Lane_Trike", new Vector3(  0.0f, 0.04f, -29.8f));
            if (bindings.streetLaneCar == null)   bindings.streetLaneCar   = FindOrCreatePt("Lane_Car",   new Vector3(  0.0f, 0.04f, -30.7f));
            if (bindings.truckLRouteWaypoints == null || bindings.truckLRouteWaypoints.Length < 6 || bindings.truckLRouteWaypoints[0] == null)
            {
                string[] wpNames = { "WP_0_Park", "WP_1_Load", "WP_2_Corner", "WP_3_ChickenTrough", "WP_4_SheepTrough", "WP_5_CowTrough" };
                bindings.truckLRouteWaypoints = new Transform[6];
                for (int i = 0; i < 6; i++)
                    bindings.truckLRouteWaypoints[i] = FindOrCreatePt(wpNames[i], PlanDLogicGizmosDrawer.TruckLRouteWaypoints[i]);
            }
        }

        private void Start()
        {
            if (SSOT == null) return;
            var saved = RanchSaveSystem.LoadAuto();
            if (saved != null)
            {
                ApplySaveData(saved);
                ShowToast($"☁️ 已续档：第{DayCount}天 · {Gold}G");
                if (saved.savedAtUnixMs > 0)
                {
                    long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    double awayMins = (nowMs - saved.savedAtUnixMs) / 60000.0;
                    if (awayMins >= 2.0) TriggerOfflineEarnings((int)awayMins, false);
                }
            }
            else
            {
                ResetToInitialState();
            }

            EnsurePlayerAndSceneColliders();
            // Hide static Edit-mode preview pen animals & preview raccoon so live simulated entities take over cleanly!
            var previewAnimals = GameObject.Find("PreviewPenAnimals");
            if (previewAnimals != null) previewAnimals.SetActive(false);
            var previewRaccoon = GameObject.Find("PreviewRaccoon");
            if (previewRaccoon != null) previewRaccoon.SetActive(false);
            var previewNpcs = GameObject.Find("PreviewHelpersAndShoppers");
            if (previewNpcs != null) previewNpcs.SetActive(false);
            var previewTraffic = GameObject.Find("StreetPreviewTraffic");
            if (previewTraffic != null) previewTraffic.SetActive(false);

            EnsureSwingDoors();

            if (bindings != null && bindings.cameraFollow != null && bindings.playerRoot != null)
            {
                bindings.cameraFollow.SetTarget(bindings.playerRoot);
            }
            TeleportPlayer(PlayerPos);
            RefreshActivePads();
            SyncPadVisuals();
            OnUiDirty?.Invoke();
        }

        private void OnApplicationQuit()
        {
            if (SSOT != null) SaveAutoNow();
        }

        private void OnDestroy()
        {
            if (bindings != null && bindings.grassSystem != null)
            {
                bindings.grassSystem.OnTuftDamaged -= HandleGrassDamaged;
            }
        }

        // ---- InteractiveSwingDoor 门总线 & 运行时挂载（Stage 1 任务三） ----
        // 仅响应玩家/员工/顾客/载具：动物靠近不会把门一直顶开。
        // 零每帧 GC：只遍历运行时 List，不分配临时对象。
        public static bool DoorBusNearest(Vector3 pos, float radius, out Vector3 nearest)
        {
            nearest = pos;
            var gm = Instance;
            if (gm == null) return false;
            float best = radius * radius;
            bool found = false;
            Vector3 bestPos = nearest;

            void Consider(Vector3 p)
            {
                float d = (p.x - pos.x) * (p.x - pos.x) + (p.z - pos.z) * (p.z - pos.z);
                if (d < best) { best = d; bestPos = p; found = true; }
            }

            Consider(gm.PlayerPos);
            var helpers = gm.HelperGroups;
            for (int i = 0; i < helpers.Count; i++)
            {
                var units = helpers[i].units;
                for (int u = 0; u < units.Count; u++)
                    if (!units[u].offMap) Consider(units[u].pos);
            }
            var customers = gm.Customers;
            for (int i = 0; i < customers.Count; i++) Consider(customers[i].pos);
            var passersby = gm.Passersby;
            for (int i = 0; i < passersby.Count; i++) Consider(passersby[i].pos);
            Consider(gm.FeederPos); // 红色自动拉草货车
            if (gm._mowerParkMode == MowerParkMode.Returning) Consider(gm._parkedMowerPos); // 自动回库拖拉机
            nearest = bestPos;
            return found;
        }

        private static bool IsSwingDoorCandidate(string n)
        {
            if (n.StartsWith("SouthGate_LV")) return true;              // 三座动物围栏各等级南门
            if (n.StartsWith("Gate_") || n.StartsWith("Door_")) return true; // 反重力后续补齐的门节点自动生效
            if (n == "MeadowNorthDoubleGate" || n == "MeadowSouthDoubleGate") return true; // 割草区南北门
            if (n == "NorthStoneGate") return true;                     // 北侧石墙门
            if (n == "P09_TractorGarage") return true;                  // 拖拉机车库（双开门，触发半径加大）
            return false;
        }

        /// <summary>一次性扫描场景给所有门节点挂载 InteractiveSwingDoor（纯增量 AddComponent，不触碰任何手动摆位）。</summary>
        private void EnsureSwingDoors()
        {
            var trs = UnityEngine.Object.FindObjectsOfType<Transform>(true); // Start 阶段一次性调用，非每帧
            for (int i = 0; i < trs.Length; i++)
            {
                Transform t = trs[i];
                if (t == null || !IsSwingDoorCandidate(t.name)) continue;
                if (t.GetComponent<InteractiveSwingDoor>() != null) continue;
                if (t.GetComponentInParent<InteractiveSwingDoor>() != null) continue; // 防父子重复挂
                var door = t.gameObject.AddComponent<InteractiveSwingDoor>();
                bool isGarage = t.name.Contains("Garage");
                door.Configure(isGarage ? 3.0f : 2.2f, isGarage ? 95f : 90f);
            }
        }

        // ---- Time & Economy Helpers ----
        public float GetDayProgressHour()
        {
            float daySec = SSOT.time_and_progression.day_sec;
            float nightSec = SSOT.time_and_progression.night_sec;
            if (DayTime <= daySec) return 6f + (DayTime / daySec) * 14f;
            return 20f + ((DayTime - daySec) / nightSec) * 10f;
        }

        public bool IsNightTime() => GetDayProgressHour() >= SSOT.time_and_progression.night_start_hour;

        public bool IsStaffShiftHour()
        {
            float h = GetDayProgressHour();
            float s0 = SSOT.helpers.shift_hours != null && SSOT.helpers.shift_hours.Length >= 2 ? SSOT.helpers.shift_hours[0] : 8f;
            float s1 = SSOT.helpers.shift_hours != null && SSOT.helpers.shift_hours.Length >= 2 ? SSOT.helpers.shift_hours[1] : 20f;
            return h >= s0 && h < s1;
        }

        public string GetClockString()
        {
            GetClockHourMin(out int hr, out int mn);
            return $"{hr:00}:{mn:00}";
        }

        /// <summary>零 GC 时钟读取：HUD 用 StringBuilder 直接拼装，避免每 0.15s 字符串分配。</summary>
        public void GetClockHourMin(out int hour, out int minute)
        {
            float h = GetDayProgressHour() % 24f;
            hour = Mathf.FloorToInt(h);
            minute = Mathf.FloorToInt((h - hour) * 60f);
        }

        public RanchStarConfig GetRanchStarCfg()
        {
            var stars = SSOT.time_and_progression.ranch_stars;
            if (stars == null || stars.Length == 0)
                return new RanchStarConfig { star = 1, name = "萌芽小院", perk = "起步畜牧", shelf_bonus = 0, cust_cd_mult = 1f, truck_gem_mult = 1f };
            int idx = Mathf.Clamp(RanchStar - 1, 0, stars.Length - 1);
            return stars[idx];
        }

        public int GetActiveChapter()
        {
            if (FreeExploreUnlocked) return 6;
            if (QuestIdx >= 0 && QuestIdx < ChapterQuests.Count) return ChapterQuests[QuestIdx].ch;
            return 6;
        }

        public int GetShelfCapacity()
        {
            return SSOT.shop_and_events.shelf_base_cap
                + TalentShelf * SSOT.shop_and_events.shelf_cap_bonus_per_talent_lv
                + GetRanchStarCfg().shelf_bonus;
        }

        public int GetMaxShopCustomers()
        {
            var caps = SSOT.shop_and_events.shop_capacity_levels?.caps;
            if (caps == null || caps.Length == 0) return SSOT.shop_and_events.max_customers_in_shop;
            return caps[Mathf.Clamp(ShopCapLv - 1, 0, caps.Length - 1)];
        }

        public int GetMaxGrassBin()
        {
            var vals = SSOT.mower_bench.grass_bin.values;
            return vals[Mathf.Clamp(GrassBinLv - 1, 0, vals.Length - 1)];
        }

        public int GetMaxCargoBag()
        {
            var vals = SSOT.mower_bench.product_bag.values;
            return vals[Mathf.Clamp(CargoBagLv - 1, 0, vals.Length - 1)];
        }

        public int GetTotalBagCount()
        {
            int sum = 0;
            for (int i = 0; i < PlayerBag.Length; i++) sum += PlayerBag[i];
            return sum;
        }

        public int GetMowerTier() => Mathf.Clamp((MowerAtkLv + MowerRadLv) / 2, 1, 5);

        public MowerEvolutionTier GetMowerTierCfg()
        {
            var tiers = SSOT.mower_bench.evolution_tiers;
            if (tiers == null || tiers.Length == 0) return new MowerEvolutionTier { tier = 1, name = "迷你单刀红车", speed_bonus = 0f, tick_sec = 0.22f };
            return tiers[Mathf.Clamp(GetMowerTier() - 1, 0, tiers.Length - 1)];
        }

        public float GetMowerAtk()
        {
            var vals = SSOT.mower_bench.atk.paired_hp_values;
            float baseAtk = vals[Mathf.Clamp(MowerAtkLv - 1, 0, vals.Length - 1)];
            return BuffFrenzyLeft > 0f ? baseAtk * SSOT.mower_bench.atk.frenzy_buff_mult : baseAtk;
        }

        public float GetMowerRadiusMeters()
        {
            float px = SSOT.mower_bench.radius.base_px + (MowerRadLv - 1) * SSOT.mower_bench.radius.step_px;
            return RanchCoords.PxToMeters(px);
        }

        public float GetPlayerSpeedMeters()
        {
            float mountMult = PlayerInMower ? (SSOT.time_and_progression.mower_mount_speed_mult + GetMowerTierCfg().speed_bonus) : 1f;
            float pxPerSec = SSOT.time_and_progression.player_base_speed_px_s * mountMult * (1f + TalentSpeed * 0.10f);
            if (BuffSpeedLeft > 0f) pxPerSec *= 1.65f;
            return RanchCoords.PxToMeters(pxPerSec);
        }

        public int GetProductSellPrice(ProductType pt)
        {
            float mult = SSOT.grass_system.tiers[Mathf.Clamp(GrassLv - 1, 0, SSOT.grass_system.tiers.Length - 1)].price_mult;
            return Mathf.RoundToInt(SSOT.GetBasePrice(pt) * mult);
        }

        public int GetTotalDailyWages()
        {
            int sum = 0;
            for (int i = 0; i < HelperGroups.Count; i++) sum += HelperGroups[i].count * HelperGroups[i].cfg.daily_wage;
            return Mathf.RoundToInt(sum * (1f - TalentWage * 0.10f));
        }

        public int GetStageCompletionPct()
        {
            int cur = 0;
            const int total = 48;
            for (int i = 1; i < PlotsUnlocked.Length; i++) if (PlotsUnlocked[i]) cur++;
            cur += (GrassLv - 1);
            cur += (BalerLevel - 1);
            for (int i = 0; i < Pens.Count; i++)
            {
                if (Pens[i].key != "chicken" && Pens[i].unlocked) cur++;
                cur += Pens[i].level;
                cur += (Pens[i].qtyLv - 1);
            }
            for (int i = 0; i < Machines.Count; i++)
            {
                if (Machines[i].unlocked) { cur++; cur += (Machines[i].level - 1); }
            }
            for (int i = 1; i < Shelves.Count; i++) if (Shelves[i].unlocked) cur++;
            for (int i = 0; i < HelperGroups.Count; i++) if (HelperGroups[i].count > 0) cur++;
            return Mathf.Min(100, Mathf.RoundToInt((cur / (float)total) * 100f));
        }

        public bool IsTruckUnlocked()
        {
            return FreeExploreUnlocked
                || RanchStar >= SSOT.wholesale_and_diamonds.unlock_min_star
                || GetStageCompletionPct() >= Mathf.RoundToInt(SSOT.wholesale_and_diamonds.unlock_completion_ratio * 100f);
        }

        public bool IsBottomSheetModal()
        {
            return ActiveModal == RanchModalType.Bench || ActiveModal == RanchModalType.Pen
                || ActiveModal == RanchModalType.Warehouse || ActiveModal == RanchModalType.Helper
                || ActiveModal == RanchModalType.Talent;
        }

        public bool AnyModalOpen() => ActiveModal != RanchModalType.None;

        public void RecordSale(ProductType? prod, int qty, int goldEarned)
        {
            DailyRevenue += goldEarned;
            if (DailyRevenue > BestDailyRevenue) BestDailyRevenue = DailyRevenue;
            if (prod.HasValue)
            {
                int idx = (int)prod.Value;
                DailySold[idx] += qty;
                LifetimeSold[idx] += qty;
            }
            CheckStage2Gate();
        }

        public int GetCurrentNetPerMinute()
        {
            return RanchGameplayRules.CalculateNetPerMinute(
                DailyRevenue, GetTotalDailyWages(), SSOT.time_and_progression.day_total_sec);
        }

        public int GetLastSettlementNetPerMinute()
        {
            return RanchGameplayRules.CalculateNetPerMinute(
                LastSettleRev, LastSettleWages, SSOT.time_and_progression.day_total_sec);
        }

        public void CheckStage2Gate()
        {
            if (DailyRevenue > BestDailyRevenue) BestDailyRevenue = DailyRevenue;
            var gate = SSOT.time_and_progression.stage2_gate;
            int minComp = Mathf.RoundToInt(gate.min_completion_ratio * 100f);
            bool eligible = RanchGameplayRules.IsStage2Eligible(
                GetStageCompletionPct() / 100f,
                DailyRevenue,
                GetTotalDailyWages(),
                SSOT.time_and_progression.day_total_sec,
                gate.min_completion_ratio,
                gate.min_net_per_min);
            if (!Stage2Unlocked && eligible)
            {
                Stage2Unlocked = true;
                ShowToast($"🎉 恭喜！完成度 ≥{minComp}% 且每分净利达到 {gate.min_net_per_min}G，第2关「风车花田」已解锁！");
                PushSideAlert("stage2_open", "info", "🌻", "第2关·风车花田已解锁！", "恭喜达标！牧场经营进入全新阶段！",
                    RanchCoords.PxToWorld(1045f, 175f, 0f), 10f);
            }
        }

        // ---- Update Loop ----
        private void Update()
        {
            if (SSOT == null) return;
            float dt = Mathf.Min(0.05f, Time.deltaTime);

            Ads?.TickCooldowns(dt);
            TickPadCooldowns(dt);
            TickFloatingPopups(dt);
            if (ToastTimer > 0f) ToastTimer = Mathf.Max(0f, ToastTimer - dt);

            if (AnyModalOpen())
            {
                if (IsBottomSheetModal())
                {
                    TickFlyingDrops(dt);
                    TickDeliveryStreams(dt); // 弹窗期间提交流继续飞，严禁中途冻结
                    TickIdleAnimalsVisualOnly(dt);
                }
                return;
            }

            // Auto-save every 5s
            _autoSaveTimer += dt;
            if (_autoSaveTimer >= 5f) { _autoSaveTimer = 0f; SaveAutoNow(); }

            // 300s Day/Night Cycle
            DayTime += dt;
            if (DayTime >= SSOT.time_and_progression.day_total_sec)
            {
                DayTime -= SSOT.time_and_progression.day_total_sec;
                DayCount++;
                SettledToday = false;
                TruckTodayCount = 0;
                SaveAutoNow();
                ShowToast($"☀️ 第 {DayCount} 天清晨！员工 08:00 到岗！");
            }

            float curHour = GetDayProgressHour();
            if (curHour >= SSOT.time_and_progression.night_start_hour && !SettledToday)
            {
                PerformLightweightSettlement();
            }

            bool shiftNow = IsStaffShiftHour();
            if (shiftNow && !_wasStaffShift) ShowToast("🕗 08:00 员工打卡上班啦！");
            _wasStaffShift = shiftNow;

            bool night = IsNightTime();
            if (night && !_wasNight) ShowToast("🌙 20:00 夜露降临！牧草生长加速 ×1.55（持续30秒）！");
            _wasNight = night;
            UpdateSunLighting(curHour, night);

            // Buffs
            if (BuffSpeedLeft > 0f) BuffSpeedLeft = Mathf.Max(0f, BuffSpeedLeft - dt);
            if (BuffDroneLeft > 0f) BuffDroneLeft = Mathf.Max(0f, BuffDroneLeft - dt);
            if (BuffFrenzyLeft > 0f) BuffFrenzyLeft = Mathf.Max(0f, BuffFrenzyLeft - dt);

            // Player Movement & Dual-Form Mower
            UpdatePlayerMovementAndMowing(dt, night);

            // Grass Regrowth
            bindings?.grassSystem?.TickRegrowth(dt, night, TalentGrass);

            // All Simulation Subsystems (defined in RanchGameManager.Simulation.cs)
            UpdateBalerAndMachines(dt);
            UpdateFeederTruckAndPlanDVisuals(dt);
            UpdatePensAndAnimals(dt, night);
            UpdateShelvesAndWholesaleTruck(dt);
            UpdateHelpersAI(dt);
            UpdateTrafficAndCustomers(dt, night);
            UpdateRaccoonsAndShopMaintenance(dt);
            TickFlyingDrops(dt);
            TickDeliveryStreams(dt);
            SyncStackVisuals();

            // Progressive Pads
            _padRefreshTimer -= dt;
            if (_padRefreshTimer <= 0f)
            {
                _padRefreshTimer = 0.25f;
                RefreshActivePads();
                SyncPadVisuals();
            }
            UpdatePadHoldInteraction(dt);
            UpdateQuestGuideArrow();
            if (!Stage2Unlocked) CheckStage2Gate();

            // Side alerts timer
            if (SideAlerts.Count > 0)
            {
                for (int i = SideAlerts.Count - 1; i >= 0; i--)
                {
                    SideAlerts[i].life -= dt;
                    if (SideAlerts[i].life <= 0f) SideAlerts.RemoveAt(i);
                }
            }
        }

        private List<GameObject> _nightGlowSpots;
        private List<(MeshRenderer mr, int slot)> _lanternGlassSlots;
        private Material _matLanternGlassDay;
        private Material _matLanternGlassNight;
        private bool? _lastNightLampsOn;
        private UnityEngine.Rendering.Universal.ColorAdjustments _nightColorAdj;
        private bool _searchedColorAdj;

        private void SyncNightLanterns(bool lampsOn)
        {
            if (_nightGlowSpots == null)
            {
                _nightGlowSpots = new List<GameObject>();
                foreach (var tr in UnityEngine.Object.FindObjectsOfType<Transform>(true))
                {
                    if (tr.name == "GlowSpot_Night" || tr.name == "WindowGlow_Night")
                        _nightGlowSpots.Add(tr.gameObject);
                }

                _matLanternGlassDay = Resources.Load<Material>("Materials/Mat_LanternGlass_Day");
                _matLanternGlassNight = Resources.Load<Material>("Materials/Mat_LanternGlass_Night");
                _lanternGlassSlots = new List<(MeshRenderer, int)>();
                if (_matLanternGlassDay != null && _matLanternGlassNight != null)
                {
                    foreach (var mr in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
                    {
                        var mats = mr.sharedMaterials;
                        for (int s = 0; s < mats.Length; s++)
                        {
                            if (mats[s] == _matLanternGlassDay || mats[s] == _matLanternGlassNight ||
                                (mats[s] != null && mats[s].name.StartsWith("Mat_LanternGlass")))
                            {
                                _lanternGlassSlots.Add((mr, s));
                            }
                        }
                    }
                }
            }

            if (_lastNightLampsOn.HasValue && _lastNightLampsOn.Value == lampsOn) return;
            _lastNightLampsOn = lampsOn;

            for (int i = 0; i < _nightGlowSpots.Count; i++)
            {
                if (_nightGlowSpots[i] != null)
                    _nightGlowSpots[i].SetActive(lampsOn);
            }

            Material targetGlass = lampsOn ? _matLanternGlassNight : _matLanternGlassDay;
            if (targetGlass != null && _lanternGlassSlots != null)
            {
                for (int i = 0; i < _lanternGlassSlots.Count; i++)
                {
                    var (mr, slot) = _lanternGlassSlots[i];
                    if (mr == null) continue;
                    var mats = mr.sharedMaterials;
                    if (slot >= 0 && slot < mats.Length)
                    {
                        mats[slot] = targetGlass;
                        mr.sharedMaterials = mats;
                    }
                }
            }
        }

        private void UpdateSunLighting(float curHour, bool night)
        {
            float nightAlpha = 0f;
            if (curHour >= 19.2f && curHour < 20f) nightAlpha = (curHour - 19.2f) / 0.8f;
            else if (curHour >= 20f && curHour <= 29f) nightAlpha = 1f;
            else if (curHour > 29f) nightAlpha = Mathf.Clamp01(30f - curHour);

            SyncNightLanterns(night || nightAlpha >= 0.25f);

            if (bindings != null && bindings.sunLight != null)
            {
                if (RenderSettings.sun != bindings.sunLight) RenderSettings.sun = bindings.sunLight;
                if (QualitySettings.shadows != ShadowQuality.All) QualitySettings.shadows = ShadowQuality.All;
                bindings.sunLight.color = Color.Lerp(new Color(1.0f, 0.957f, 0.863f), new Color(0.475f, 0.659f, 1.0f), nightAlpha); // -> #79A8FF
                bindings.sunLight.intensity = Mathf.Lerp(1.02f, 0.85f, nightAlpha);
                bindings.sunLight.shadows = LightShadows.Soft;
                bindings.sunLight.shadowStrength = Mathf.Lerp(0.68f, 0.70f, nightAlpha);
                bindings.sunLight.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            }

            // Keep the Trilight probe and ambientLight in sync: cool deep indigo (#263D6E / #1E325C / #14203B) at night.
            Color daySky = new Color(0.812f, 0.910f, 1.000f) * 0.92f;
            Color dayEquator = new Color(1.000f, 0.957f, 0.871f) * 0.92f;
            Color dayGround = new Color(0.722f, 0.792f, 0.549f) * 0.92f;
            Color nightSky = new Color(0.149f, 0.239f, 0.431f);     // #263D6E
            Color nightEquator = new Color(0.118f, 0.196f, 0.361f); // #1E325C
            Color nightGround = new Color(0.078f, 0.125f, 0.231f);  // #14203B
            Color sky = Color.Lerp(daySky, nightSky, nightAlpha);
            RenderSettings.ambientLight = sky;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = Color.Lerp(dayEquator, nightEquator, nightAlpha);
            RenderSettings.ambientGroundColor = Color.Lerp(dayGround, nightGround, nightAlpha);
            RenderSettings.ambientIntensity = Mathf.Lerp(0.95f, 1.00f, nightAlpha);

            if (!_searchedColorAdj)
            {
                _searchedColorAdj = true;
                var vol = UnityEngine.Object.FindObjectOfType<UnityEngine.Rendering.Volume>();
                if (vol != null && vol.sharedProfile != null)
                    vol.sharedProfile.TryGet(out _nightColorAdj);
            }
            if (_nightColorAdj != null)
            {
                _nightColorAdj.colorFilter.Override(Color.Lerp(Color.white, new Color(0.863f, 0.910f, 1.0f), nightAlpha)); // #DCE8FF
                _nightColorAdj.contrast.Override(Mathf.Lerp(4f, 10f, nightAlpha));
            }
        }

        private void UpdatePlayerMovementAndMowing(float dt, bool night)
        {
            float colRadius = PlayerInMower ? PlayerMowerRadius : PlayerFootRadius;
            Vector2 move = ReadInput();
            if (move.sqrMagnitude > 0.001f)
            {
                bindings?.cameraFollow?.CancelPeek();
                if (move.sqrMagnitude > 1f) move.Normalize();
                float spd = GetPlayerSpeedMeters();
                Vector3 desiredDelta = new Vector3(move.x, 0f, move.y) * (spd * dt);

                if (_playerCC != null && _playerCC.enabled)
                {
                    if (Mathf.Abs(_playerCC.radius - colRadius) > 0.01f) _playerCC.radius = colRadius;
                    // Sync in case PlayerPos was updated externally
                    Vector3 curTf = _playerCC.transform.position;
                    if ((curTf - PlayerPos).sqrMagnitude > 0.25f)
                    {
                        _playerCC.enabled = false;
                        _playerCC.transform.position = PlayerPos;
                        _playerCC.enabled = true;
                    }
                    _playerCC.Move(desiredDelta);
                    Vector3 moved = _playerCC.transform.position;
                    moved.y = 0.04f;
                    moved = ResolvePlayerObstacles(moved, colRadius);
                    PlayerPos = moved;
                }
                else
                {
                    Vector3 next = PlayerPos + desiredDelta;
                    next = ResolvePlayerObstacles(next, colRadius);
                    PlayerPos = next;
                }

                float targetYaw = Mathf.Atan2(move.x, move.y) * Mathf.Rad2Deg;
                PlayerYawDeg = Mathf.LerpAngle(PlayerYawDeg, targetYaw, Mathf.Clamp01(14f * dt));
            }
            else
            {
                // Even when idle, gently push player out if a newly unlocked shelf/machine activates on top of them
                Vector3 settled = ResolvePlayerObstacles(PlayerPos, colRadius);
                if ((settled - PlayerPos).sqrMagnitude > 0.0004f)
                {
                    PlayerPos = settled;
                    TeleportPlayer(PlayerPos);
                }
            }

            // Dual-form mounting: driven by Editor-placed GrassFieldZone trigger box (zero hardcoded coords!)
            bool insideFrame;
            if (bindings != null && bindings.grassFieldZone != null)
            {
                Bounds gb = bindings.grassFieldZone.bounds;
                insideFrame = PlayerPos.x >= gb.min.x && PlayerPos.x <= gb.max.x && PlayerPos.z >= gb.min.z && PlayerPos.z <= gb.max.z;
            }
            else
            {
                var gf = SSOT.map_layout_portrait_9_16.grass_field_frame;
                Vector2 pPxFallback = RanchCoords.WorldToPx(PlayerPos);
                insideFrame = pPxFallback.x >= gf.x && pPxFallback.x <= gf.x + gf.w && pPxFallback.y >= gf.y && pPxFallback.y <= gf.y + gf.h;
            }
            bool wasInMower = PlayerInMower;
            PlayerInMower = insideFrame;

            if (PlayerInMower)
            {
                if (!wasInMower) _mowerParkMode = MowerParkMode.Riding;
            }
            else if (wasInMower)
            {
                _parkedMowerPos = PlayerPos;
                _parkedMowerYaw = PlayerYawDeg;
                _mowerParkMode = MowerParkMode.Returning;
                AddPopup(PlayerPos + Vector3.up * 1.4f, "🚜 自动回库~", new Color(1f, 0.9f, 0.5f));
            }

            // Autonomous return-to-garage animation (driven by Editor-placed ParkedMowerHome anchor!)
            Vector3 garagePos = (bindings != null && bindings.parkedMowerHome != null)
                ? bindings.parkedMowerHome.position
                : (bindings != null && bindings.parkedGarageMower != null ? bindings.parkedGarageMower.position : Vector3.zero);
            if (_mowerParkMode == MowerParkMode.Returning)
            {
                float retSpd = RanchCoords.PxToMeters(SSOT.time_and_progression.mower_auto_return_speed_px_s);
                Vector3 toG = garagePos - _parkedMowerPos;
                toG.y = 0f;
                float d = toG.magnitude;
                if (d <= 0.25f)
                {
                    _parkedMowerPos = garagePos;
                    _parkedMowerYaw = -135f;
                    _mowerParkMode = MowerParkMode.Parked;
                }
                else
                {
                    _parkedMowerYaw = Mathf.Atan2(toG.x, toG.z) * Mathf.Rad2Deg;
                    _parkedMowerPos += (toG / d) * Mathf.Min(d, retSpd * dt);
                }
            }
            else if (_mowerParkMode == MowerParkMode.Parked)
            {
                _parkedMowerPos = garagePos;
            }

            // Apply 3D player visual transforms
            if (bindings != null)
            {
                if (bindings.playerRoot != null)
                {
                    if (_playerCC != null && _playerCC.enabled)
                    {
                        Vector3 diff = PlayerPos - bindings.playerRoot.position;
                        if (diff.sqrMagnitude > 0.0001f)
                        {
                            _playerCC.enabled = false;
                            bindings.playerRoot.position = PlayerPos;
                            _playerCC.enabled = true;
                        }
                    }
                    else
                    {
                        bindings.playerRoot.position = PlayerPos;
                    }
                    bindings.playerRoot.rotation = Quaternion.Euler(0f, PlayerYawDeg, 0f);
                }
                if (bindings.playerFootVisual != null) bindings.playerFootVisual.gameObject.SetActive(!PlayerInMower);
                if (bindings.playerMowerVisual != null)
                {
                    bindings.playerMowerVisual.gameObject.SetActive(PlayerInMower);
                    float tierScale = 1f + (GetMowerTier() - 1) * 0.09f;
                    bindings.playerMowerVisual.localScale = Vector3.one * tierScale;
                }
                if (bindings.mowerBladeVisual != null)
                {
                    bindings.mowerBladeVisual.gameObject.SetActive(PlayerInMower);
                    if (PlayerInMower)
                    {
                        float spin = BuffFrenzyLeft > 0f ? 1200f : 720f;
                        bindings.mowerBladeVisual.Rotate(0f, spin * dt, 0f, Space.Self);
                    }
                }
                if (bindings.parkedGarageMower != null)
                {
                    bool showParked = _mowerParkMode != MowerParkMode.Riding || ActiveModal == RanchModalType.Bench;
                    bindings.parkedGarageMower.gameObject.SetActive(showParked);
                    if (showParked)
                    {
                        bindings.parkedGarageMower.position = _mowerParkMode == MowerParkMode.Returning ? _parkedMowerPos : garagePos;
                        bindings.parkedGarageMower.rotation = Quaternion.Euler(0f, _mowerParkMode == MowerParkMode.Returning ? _parkedMowerYaw : -135f, 0f);
                    }
                }
                bindings.grassSystem?.PushMowerTrample(PlayerPos, PlayerInMower, PlayerGrass >= GetMaxGrassBin());
            }

            // Mowing Tick (割草判定圆心对齐前方旋转刀盘 mowerBladeVisual，周期性割草；车身脚底保留压草效果！)
            _mowTickTimer -= dt;
            if (PlayerInMower && _mowTickTimer <= 0f && PlayerGrass < GetMaxGrassBin() && bindings?.grassSystem != null)
            {
                Vector3 bladeCenter = bindings.mowerBladeVisual != null ? bindings.mowerBladeVisual.position : PlayerPos;
                float tickSec = GetMowerTierCfg().tick_sec;
                int cut = bindings.grassSystem.MowCircle(bladeCenter, GetMowerRadiusMeters(), GetMowerAtk(), out _);
                _mowTickTimer = tickSec; // 刀盘旋转期间固定周期触发，不再卡帧或乱跳
                if (cut > 0) GrantPlayerGrass(cut, bladeCenter);
            }

            // Drone buff
            if (BuffDroneLeft > 0f && bindings?.grassSystem != null)
            {
                _droneAngle += dt * 1.5f;
                _dronePos = RanchCoords.PxToWorld(465f + Mathf.Cos(_droneAngle * 1.6f) * 300f, 1057f + Mathf.Sin(_droneAngle * 1.3f) * 160f, 1.8f);
                _droneTick -= dt;
                if (_droneTick <= 0f && PlayerGrass < GetMaxGrassBin())
                {
                    _droneTick = 0.25f;
                    int cut = bindings.grassSystem.MowCircle(_dronePos, 1.25f, GetMowerAtk() * 1.3f, out _);
                    if (cut > 0) GrantPlayerGrass(cut, _dronePos);
                }
            }

            // Street auto-shout (lure traffic into shop every 6s during daytime!)
            if (StreetShoutActiveLeft > 0f) StreetShoutActiveLeft = Mathf.Max(0f, StreetShoutActiveLeft - dt);
            if (_shoutCd > 0f) _shoutCd = Mathf.Max(0f, _shoutCd - dt);
            // ⑦ 叫卖判定修复：必须走出商店南门、踏上门外街道（门线南侧 ≥0.4m）才触发；
            // 旧逻辑 +2.5f 会把触发区伸进店内南门走道（木地板上误触发）。
            bool nearStreet = bindings != null && bindings.shopSouthDoorExit != null
                ? PlayerPos.z <= bindings.shopSouthDoorExit.position.z - 0.4f
                : RanchCoords.WorldToPx(PlayerPos).y >= SSOT.shop_and_events.street_shout.trigger_min_y;
            if (!night && nearStreet && _shoutCd <= 0f)
            {
                PerformStreetAutoShout();
                _shoutCd = SSOT.shop_and_events.street_shout.interval_sec;
            }

            // Track whether player is inside Editor-placed ShopInteriorZone for dynamic camera zoom-in (-10%)
            if (bindings != null && bindings.shopInteriorZone != null)
            {
                Bounds sb = bindings.shopInteriorZone.bounds;
                IsPlayerInShopZone = PlayerPos.x >= sb.min.x && PlayerPos.x <= sb.max.x && PlayerPos.z >= sb.min.z && PlayerPos.z <= sb.max.z;
            }
            else
            {
                IsPlayerInShopZone = false;
            }
        }

        private void TeleportPlayer(Vector3 pos)
        {
            pos.y = 0.04f;
            PlayerPos = pos;
            if (bindings == null || bindings.playerRoot == null) return;
            if (_playerCC != null)
            {
                bool wasEnabled = _playerCC.enabled;
                _playerCC.enabled = false;
                bindings.playerRoot.position = pos;
                _playerCC.enabled = wasEnabled;
            }
            else
            {
                bindings.playerRoot.position = pos;
            }
        }

        /// <summary>
        /// Ensures the player has a native CharacterController and that all scene obstacles have lightweight
        /// primitive BoxColliders even if Play was pressed before re-running Build Stage 1 3D Scene.
        /// </summary>
        private void EnsurePlayerAndSceneColliders()
        {
            if (bindings != null && bindings.playerRoot != null)
            {
                // Replace any plain CapsuleCollider on playerRoot with CharacterController so it doesn't self-collide
                var cap = bindings.playerRoot.GetComponent<CapsuleCollider>();
                if (cap != null) Destroy(cap);

                _playerCC = bindings.playerRoot.GetComponent<CharacterController>();
                if (_playerCC == null) _playerCC = bindings.playerRoot.gameObject.AddComponent<CharacterController>();
                _playerCC.center = new Vector3(0f, 0.82f, 0f);
                _playerCC.radius = PlayerFootRadius;
                _playerCC.height = 1.6f;
                _playerCC.skinWidth = 0.04f;
                _playerCC.stepOffset = 0.25f;
                _playerCC.slopeLimit = 45f;
            }

            // If scene was already built by updated Stage1ArtSceneBuilder, all obstacle BoxColliders exist!
            if (GameObject.Find("FenceLineCollider") != null && GameObject.Find("SouthRoadCurbCollider") != null)
                return;

            // Runtime self-healing fallback: attach lightweight BoxColliders to existing scene objects
            EnsureRuntimeFenceCollider("NorthBoundaryFence", 0.32f, 1.6f);
            string[] penKeys = { "Cow", "Sheep", "Chicken" };
            for (int i = 0; i < penKeys.Length; i++)
            {
                string k = penKeys[i];
                EnsureRuntimeFenceCollider($"FenceNorth_{k}", 0.32f, 1.6f);
                EnsureRuntimeFenceCollider($"FenceSouth_{k}", 0.32f, 1.6f);
                EnsureRuntimeFenceCollider($"FenceEast_{k}", 0.32f, 1.6f);
                EnsureRuntimeFenceCollider($"FenceWestN_{k}", 0.32f, 1.6f);
                EnsureRuntimeFenceCollider($"FenceWestS_{k}", 0.32f, 1.6f);
                EnsureRuntimeFittedBox($"Trough_{k}", 0.80f, 1.4f);
                EnsureRuntimeFittedBox($"OutputPilePallet_{k}", 0.85f, 1.0f);
                EnsureRuntimeLocalBox($"Processor_{k}", new Vector3(0f, 0.9f, 0f), new Vector3(1.45f, 1.8f, 1.25f));
            }

            EnsureRuntimeFittedBox("BigBarn_Warehouse", 0.88f, 3.5f);
            EnsureRuntimeFittedBox("Warehouse_Silo", 0.85f, 3.5f);
            EnsureRuntimeFittedBox("Wholesale_Truck", 0.88f, 2.6f);
            EnsureRuntimeFittedBox("Wholesale_Crates", 0.85f, 1.4f);
            EnsureRuntimeLocalBox("CashierCounter", new Vector3(0f, 0.8f, 0f), new Vector3(2.10f, 1.6f, 0.85f));

            string[] directBoxNames = { "ShopNorthWallL", "ShopNorthWallR", "ShopWestWall", "ShopEastWall", "ShopSouthLipL", "ShopSouthLipR" };
            for (int i = 0; i < directBoxNames.Length; i++)
            {
                var go = GameObject.Find(directBoxNames[i]);
                if (go != null && go.GetComponent<BoxCollider>() == null) go.AddComponent<BoxCollider>();
            }
            for (int i = 1; i <= 6; i++)
                EnsureRuntimeLocalBox($"ShopShelf_{i}", new Vector3(0f, 0.8f, 0f), new Vector3(2.10f, 1.6f, 0.96f));

            var garage = GameObject.Find("MowerGarage_Striped");
            if (garage != null)
            {
                string[] gWalls = { "BackWall", "LeftWall", "RightWall" };
                for (int i = 0; i < gWalls.Length; i++)
                {
                    var w = garage.transform.Find(gWalls[i]);
                    if (w != null && w.GetComponent<BoxCollider>() == null) w.gameObject.AddComponent<BoxCollider>();
                }
            }
            for (int i = 0; i < 4; i++) EnsureRuntimeFittedBox($"StreetLamp_{i}", 0.42f, 2.4f);

            var southCurb = GameObject.Find("SouthRoadCurbCollider");
            if (southCurb != null && southCurb.transform.position.z > -31.2f)
            {
                // Push South boundary curb to bottom edge of street so player can walk onto street to summon customers!
                southCurb.transform.position = new Vector3(0f, 1.0f, -31.8f);
            }
            if (southCurb == null)
            {
                var boundsRoot = new GameObject("RuntimeBoundaryColliders");
                AddRuntimeWorldBox(boundsRoot.transform, "WestBoundaryCollider", new Vector3(-18.2f, 1.0f, 0f), new Vector3(0.5f, 2.0f, 64f));
                AddRuntimeWorldBox(boundsRoot.transform, "EastBoundaryCollider", new Vector3( 18.2f, 1.0f, 0f), new Vector3(0.5f, 2.0f, 64f));
                AddRuntimeWorldBox(boundsRoot.transform, "SouthRoadCurbCollider", new Vector3(0f, 1.0f, -31.8f), new Vector3(36.4f, 2.0f, 0.4f));
            }
            Physics.SyncTransforms();
        }

        private static void AddRuntimeWorldBox(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
        }

        private static void EnsureRuntimeLocalBox(string objName, Vector3 center, Vector3 size)
        {
            var go = GameObject.Find(objName);
            if (go == null || go.GetComponent<BoxCollider>() != null) return;
            var bc = go.AddComponent<BoxCollider>();
            bc.center = center;
            bc.size = size;
        }

        private static void EnsureRuntimeFittedBox(string objName, float shrinkXZ, float heightOverride)
        {
            var go = GameObject.Find(objName);
            if (go == null || go.GetComponentInChildren<Collider>(true) != null) return;
            var rends = go.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) return;
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);

            var colGo = new GameObject("ColliderBox");
            colGo.transform.SetParent(go.transform, false);
            colGo.transform.position = new Vector3(b.center.x, b.min.y + heightOverride * 0.5f, b.center.z);
            colGo.transform.rotation = Quaternion.identity;
            Vector3 ls = go.transform.lossyScale;
            colGo.transform.localScale = new Vector3(
                Mathf.Abs(ls.x) > 0.0001f ? 1f / ls.x : 1f,
                Mathf.Abs(ls.y) > 0.0001f ? 1f / ls.y : 1f,
                Mathf.Abs(ls.z) > 0.0001f ? 1f / ls.z : 1f);
            var col = colGo.AddComponent<BoxCollider>();
            col.size = new Vector3(Mathf.Max(0.4f, b.size.x * shrinkXZ), heightOverride, Mathf.Max(0.4f, b.size.z * shrinkXZ));
        }

        private static void EnsureRuntimeFenceCollider(string groupName, float thickness, float height)
        {
            var go = GameObject.Find(groupName);
            if (go == null || go.GetComponentInChildren<Collider>(true) != null) return;
            var rends = go.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) return;
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);

            var colGo = new GameObject("FenceLineCollider");
            colGo.transform.SetParent(go.transform, false);
            colGo.transform.position = new Vector3(b.center.x, height * 0.5f, b.center.z);
            var col = colGo.AddComponent<BoxCollider>();
            col.size = new Vector3(Mathf.Max(thickness, b.size.x), height, Mathf.Max(thickness, b.size.z));
        }

        /// <summary>
        /// Zero-GC 2-iteration circle-vs-Collider push-out so the player smoothly slides along
        /// fences, buildings, machines, shelves, and the wholesale truck without penetrating.
        /// </summary>
        private Vector3 ResolvePlayerObstacles(Vector3 candidate, float radius)
        {
            candidate = ResolveCharacterObstacles(candidate, radius, ignoreNearTarget: false, Vector3.zero, 0f);
            // Clamped strictly by Editor-placed PlayableAreaBounds trigger box (zero hardcoded world numbers!)
            if (bindings != null && bindings.playableAreaBounds != null)
            {
                Bounds pb = bindings.playableAreaBounds.bounds;
                candidate.x = Mathf.Clamp(candidate.x, pb.min.x + radius, pb.max.x - radius);
                candidate.z = Mathf.Clamp(candidate.z, pb.min.z + radius, pb.max.z - radius);
            }
            return candidate;
        }

        /// <summary>
        /// Shared zero-GC obstacle push-out for both Player and NPCs (Helpers, Customers, Raccoons).
        /// forPenAnimal=true 时跳过全部围栏/南门碰撞体：围栏动物只服从解析安全边界 ClampAnimalInsidePen，
        /// 任何幻影墙/残留碰撞体对动物永久无效（ helpers/顾客/玩家不受影响，仍正常绕栅栏）。
        /// </summary>
        private Vector3 ResolveCharacterObstacles(Vector3 candidate, float radius, bool ignoreNearTarget, Vector3 targetPos, float targetIgnoreRadius, bool forPenAnimal = false)
        {
            float rSq = radius * radius;
            Transform playerTf = bindings != null ? bindings.playerRoot : null;

            for (int iter = 0; iter < 2; iter++)
            {
                Vector3 probe = new Vector3(candidate.x, 0.8f, candidate.z);
                int count = Physics.OverlapSphereNonAlloc(probe, radius, _obstacleHits, ~0, QueryTriggerInteraction.Ignore);
                bool pushed = false;

                for (int i = 0; i < count; i++)
                {
                    Collider col = _obstacleHits[i];
                    if (col == null) continue;
                    string colName = col.gameObject.name;
                    if (colName == "OuterMeadowSkirt" || colName == "PlanD_MacroTerrainPlane") continue;
                    if (playerTf != null && (col.transform == playerTf || col.transform.IsChildOf(playerTf))) continue;
                    if (forPenAnimal)
                    {
                        string tn = col.transform.name;
                        if (colName == "FenceLineCollider" || tn.StartsWith("Fence") || tn.StartsWith("SouthGate")) continue;
                    }

                    // Allow NPCs to reach right up to an interactive target without jittering off its own box
                    if (ignoreNearTarget && targetIgnoreRadius > 0f)
                    {
                        Vector3 bCenter = col.bounds.center;
                        float tdx = bCenter.x - targetPos.x;
                        float tdz = bCenter.z - targetPos.z;
                        if (tdx * tdx + tdz * tdz <= targetIgnoreRadius * targetIgnoreRadius) continue;
                    }

                    Vector3 closest = col.ClosestPoint(probe);
                    float dx = probe.x - closest.x;
                    float dz = probe.z - closest.z;
                    float sqrDist = dx * dx + dz * dz;

                    if (sqrDist < rSq)
                    {
                        if (sqrDist > 0.00001f)
                        {
                            float dist = Mathf.Sqrt(sqrDist);
                            float push = (radius - dist) + 0.002f;
                            candidate.x += (dx / dist) * push;
                            candidate.z += (dz / dist) * push;
                        }
                        else
                        {
                            // Player/NPC center is strictly inside a newly activated collider: eject cleanly past nearest XZ face!
                            Bounds b = col.bounds;
                            float dLeft = Mathf.Abs(probe.x - b.min.x);
                            float dRight = Mathf.Abs(b.max.x - probe.x);
                            float dSouth = Mathf.Abs(probe.z - b.min.z);
                            float dNorth = Mathf.Abs(b.max.z - probe.z);
                            float minSide = Mathf.Min(Mathf.Min(dLeft, dRight), Mathf.Min(dSouth, dNorth));
                            float margin = radius + 0.12f;
                            if (minSide == dSouth) candidate.z = b.min.z - margin;
                            else if (minSide == dNorth) candidate.z = b.max.z + margin;
                            else if (minSide == dLeft) candidate.x = b.min.x - margin;
                            else candidate.x = b.max.x + margin;
                        }
                        probe.x = candidate.x;
                        probe.z = candidate.z;
                        pushed = true;
                    }
                }

                if (!pushed) break;
            }

            return candidate;
        }

        private void GrantPlayerGrass(int tuftsCut, Vector3 fxPos)
        {
            var tier = SSOT.grass_system.tiers[Mathf.Clamp(GrassLv - 1, 0, SSOT.grass_system.tiers.Length - 1)];
            _yieldCarry += tuftsCut * tier.player_yield;
            int whole = Mathf.FloorToInt(_yieldCarry + 0.0001f);
            _yieldCarry = Mathf.Max(0f, _yieldCarry - whole);
            int add = Mathf.Min(whole, GetMaxGrassBin() - PlayerGrass);
            if (add > 0)
            {
                PlayerGrass += add;
                LifetimeMowed += add;
                AddPopup(fxPos + Vector3.up * 1.1f, $"+{add}🌿", new Color(0.76f, 1f, 0.62f));
            }
        }

        private bool _grassFxConfigured;
        private static Mesh _grassBladeFxMesh;

        private void EnsureGrassBladeFx()
        {
            if (_grassFxConfigured || bindings?.grassClippingFx == null) return;
            _grassFxConfigured = true;
            if (_grassBladeFxMesh == null)
            {
                // 6-vertex pointed curved grass leaf blade mesh (zero texture needed, unmistakable leaf silhouette!)
                _grassBladeFxMesh = new Mesh { name = "GrassLeafBladeFX" };
                _grassBladeFxMesh.vertices = new[]
                {
                    new Vector3(-0.08f, -0.35f, 0.00f),
                    new Vector3( 0.08f, -0.35f, 0.00f),
                    new Vector3(-0.07f,  0.08f, 0.05f),
                    new Vector3( 0.07f,  0.08f, 0.05f),
                    new Vector3( 0.00f,  0.52f, 0.14f)
                };
                _grassBladeFxMesh.triangles = new[]
                {
                    0, 2, 1,  1, 2, 3,  2, 4, 3,
                    0, 1, 2,  1, 3, 2,  2, 3, 4 // double-sided
                };
                _grassBladeFxMesh.RecalculateNormals();
            }

            var psr = bindings.grassClippingFx.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                psr.renderMode = ParticleSystemRenderMode.Mesh;
                psr.mesh = _grassBladeFxMesh;
                psr.alignment = ParticleSystemRenderSpace.Local;
                psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                psr.receiveShadows = false;
                if (psr.sharedMaterial == null || psr.sharedMaterial.shader == null || psr.sharedMaterial.shader.name == "Hidden/InternalErrorShader")
                {
                    Shader ps = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("CozyMow/CozyLowPolyToon") ?? Shader.Find("Universal Render Pipeline/Unlit");
                    if (ps != null)
                    {
                        var mat = new Material(ps) { enableInstancing = true };
                        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                        psr.sharedMaterial = mat;
                    }
                }
            }
            var main = bindings.grassClippingFx.main;
            main.startRotation3D = true;
        }

        private void HandleGrassDamaged(Vector3 pos, Color col, bool wasCut)
        {
            if (bindings?.grassClippingFx == null) return;
            EnsureGrassBladeFx();
            var ep = new ParticleSystem.EmitParams
            {
                position = pos + Vector3.up * 0.25f,
                velocity = new Vector3(UnityEngine.Random.Range(-2f, 2f), UnityEngine.Random.Range(2.5f, 4.5f), UnityEngine.Random.Range(-2f, 2f)),
                startSize = wasCut ? 0.34f : 0.24f,
                startColor = col,
                startLifetime = 0.48f,
                rotation3D = new Vector3(UnityEngine.Random.Range(0f, 360f), UnityEngine.Random.Range(0f, 360f), UnityEngine.Random.Range(0f, 360f)),
                angularVelocity3D = new Vector3(UnityEngine.Random.Range(-320f, 320f), UnityEngine.Random.Range(-320f, 320f), UnityEngine.Random.Range(-320f, 320f))
            };
            bindings.grassClippingFx.Emit(ep, wasCut ? 3 : 2);
        }

        private Vector2 ReadInput()
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(h) > 0.01f || Mathf.Abs(v) > 0.01f) return new Vector2(h, v);

            // Ignore pointer drags when clicking on UI elements
            if (Input.GetMouseButtonDown(0))
            {
                if (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
                    return Vector2.zero;
                _dragging = true;
                _dragOrigin = Input.mousePosition;
                _dragDelta = Vector2.zero;
            }
            else if (Input.GetMouseButton(0) && _dragging)
            {
                Vector2 delta = (Vector2)Input.mousePosition - _dragOrigin;
                _dragDelta = delta.magnitude < 12f ? Vector2.zero : Vector2.ClampMagnitude(delta, 90f) / 90f;
            }
            else if (Input.GetMouseButtonUp(0))
            {
                _dragging = false;
                _dragDelta = Vector2.zero;
            }
            return _dragDelta;
        }

        // ---- Settlement & Offline ----
        public void PerformLightweightSettlement()
        {
            int wages = GetTotalDailyWages();
            int rev = DailyRevenue;
            int net = rev - wages;
            int npm = RanchGameplayRules.CalculateNetPerMinute(rev, wages, SSOT.time_and_progression.day_total_sec);
            CheckStage2Gate();

            Gold = Mathf.Max(0, Gold - wages);
            RecentNetPerMin.Add(Mathf.Max(0, npm));
            int maxLookback = SSOT.monetization_and_offline.offline_earnings.lookback_game_days;
            while (RecentNetPerMin.Count > maxLookback) RecentNetPerMin.RemoveAt(0);

            HasLastSettlement = true;
            LastSettleDay = DayCount;
            LastSettleRev = rev;
            LastSettleWages = wages;
            LastSettleNet = net;
            LastSettleDiamonds = DailyDiamonds;
            LastSettleDoubleClaimed = false;

            DailyRevenue = 0;
            DailyDiamonds = 0;
            Array.Clear(DailySold, 0, DailySold.Length);
            SettledToday = true;
            SaveAutoNow();
            OnUiDirty?.Invoke();
        }

        public bool IsDoubleSettleBannerVisible()
        {
            if (!HasLastSettlement || LastSettleDoubleClaimed || LastSettleNet <= 0) return false;
            if (LastSettleDay == DayCount) return true;
            if (LastSettleDay == DayCount - 1 && GetDayProgressHour() <= SSOT.time_and_progression.settlement_ui.double_profit_ad_expires_game_hour) return true;
            return false;
        }

        public void ClaimDoubleSettlementAd()
        {
            if (!IsDoubleSettleBannerVisible()) return;
            Ads.ShowRewardedAd("settlement_2x", false, ok =>
            {
                if (!ok) { ShowToast("⏳ 广告次数已满或冷却中"); return; }
                LastSettleDoubleClaimed = true;
                Gold += LastSettleNet;
                SaveAutoNow();
                ShowToast($"🎬 日结净利翻倍到账 +{LastSettleNet}G！");
                OnUiDirty?.Invoke();
            });
        }

        public void DismissSettlementBanner() { LastSettleDoubleClaimed = true; OnUiDirty?.Invoke(); }

        public void TriggerOfflineEarnings(int awayMins, bool isTest)
        {
            var oe = SSOT.monetization_and_offline.offline_earnings;
            int mins = Mathf.Clamp(awayMins, 0, oe.max_minutes);
            if (mins < 2) return;
            if (!isTest && oe.requires_settled_day && RecentNetPerMin.Count == 0) return;

            float avgNpm = 0f;
            if (RecentNetPerMin.Count > 0)
            {
                float sum = 0f;
                for (int i = 0; i < RecentNetPerMin.Count; i++) sum += RecentNetPerMin[i];
                avgNpm = sum / RecentNetPerMin.Count;
            }
            else if (isTest)
            {
                avgNpm = Mathf.Max(0, GetCurrentNetPerMinute());
            }

            PendingOfflineGold = RanchGameplayRules.CalculateOfflineGold(avgNpm, mins, oe.max_minutes, oe.rate_of_avg_net_per_min);
            PendingOfflineMins = mins;
            if (PendingOfflineGold <= 0)
            {
                // 零收益保护：避免弹出 +0 的尴尬弹窗
                PendingOfflineGold = 0;
                return;
            }
            OpenModal(RanchModalType.Offline);
        }

        public void ClaimOfflineEarnings(bool doubled)
        {
            if (ActiveModal != RanchModalType.Offline) return;
            if (doubled)
            {
                Ads.ShowRewardedAd("offline_2x", false, ok =>
                {
                    if (!ok) { ShowToast("⏳ 双倍广告不可用"); return; }
                    int bonus = PendingOfflineGold * 2;
                    Gold += bonus; PendingOfflineGold = 0;
                    CloseModal(); SaveAutoNow();
                    ShowToast($"🎬 离线收益双倍领取 +{bonus}G！");
                });
            }
            else
            {
                Gold += PendingOfflineGold; PendingOfflineGold = 0;
                CloseModal(); SaveAutoNow();
            }
        }

        // ---- Modal & Alert Helpers ----
        public void OpenModal(RanchModalType type, string penKey = null, string helperRole = null)
        {
            if (AnyModalOpen()) return;
            ActiveModal = type;
            ActivePenKey = penKey;
            ActiveHelperRole = helperRole;

            if (bindings?.cameraFollow != null && IsBottomSheetModal())
            {
                if (type == RanchModalType.Pen && !string.IsNullOrEmpty(penKey))
                {
                    var pen = GetPen(penKey);
                    if (pen != null) bindings.cameraFollow.SetBottomSheetFocus(true, pen.centerPos, true);
                }
                else if (type == RanchModalType.Bench)
                {
                    Vector3 gPos = RanchCoords.PxToWorld(SSOT.map_layout_portrait_9_16.right_logistics_column.mower_bench.cx,
                        SSOT.map_layout_portrait_9_16.right_logistics_column.mower_bench.cy, 0f);
                    bindings.cameraFollow.SetBottomSheetFocus(true, gPos, true);
                }
                else
                {
                    bindings.cameraFollow.SetBottomSheetFocus(true, PlayerPos, false);
                }
            }
            OnUiDirty?.Invoke();
        }

        public void CloseModal()
        {
            if (ActiveModal == RanchModalType.Bench) _padCds["bench"] = 2.8f;
            else if (ActiveModal == RanchModalType.Warehouse) _padCds["wh_manage"] = 2.8f;
            else if (ActiveModal == RanchModalType.Talent) _padCds["talent"] = 2.5f;
            else if (ActiveModal == RanchModalType.Pen && !string.IsNullOrEmpty(ActivePenKey)) _padCds["pm_" + ActivePenKey] = 2.8f;
            else if (ActiveModal == RanchModalType.Helper && !string.IsNullOrEmpty(ActiveHelperRole)) _padCds["hm_" + ActiveHelperRole] = 2.8f;
            else if (ActiveModal == RanchModalType.Ad && !string.IsNullOrEmpty(PendingAdSlot)) _padCds["ad_" + PendingAdSlot] = 3.2f;
            else if (ActiveModal == RanchModalType.PenExpand && !string.IsNullOrEmpty(ActivePenKey)) _padCds["pm_" + ActivePenKey] = 2.8f;

            ActiveModal = RanchModalType.None;
            ActivePenKey = null;
            ActiveHelperRole = null;
            bindings?.cameraFollow?.SetBottomSheetFocus(false, Vector3.zero, false);
            OnUiDirty?.Invoke();
        }

        public void ShowToast(string msg) { ToastMessage = msg; ToastTimer = 2.8f; }

        public void AddPopup(Vector3 worldPos, string text, Color color)
        {
            if (FloatingPopups.Count >= 28) FloatingPopups.RemoveAt(0);
            FloatingPopups.Add(new FloatingPopupItem { worldPos = worldPos, text = text, color = color, life = 1.25f, maxLife = 1.25f });
        }

        public void PushSideAlert(string key, string severity, string icon, string title, string desc, Vector3 worldPos, float durationSec = 7.5f)
        {
            for (int i = 0; i < SideAlerts.Count; i++)
            {
                if (SideAlerts[i].key == key)
                {
                    SideAlerts[i].count++;
                    SideAlerts[i].title = title;
                    SideAlerts[i].desc = desc;
                    SideAlerts[i].worldPos = worldPos;
                    SideAlerts[i].life = durationSec;
                    SideAlerts[i].maxLife = durationSec;
                    return;
                }
            }
            SideAlerts.Insert(0, new SideAlertItem
            {
                uid = Guid.NewGuid().ToString("N").Substring(0, 6),
                key = key, severity = severity, icon = icon, title = title, desc = desc,
                worldPos = worldPos, hasPos = true, count = 1, life = durationSec, maxLife = durationSec
            });
            if (SideAlerts.Count > 4) SideAlerts.RemoveAt(SideAlerts.Count - 1);
        }

        public void ClickSideAlert(string uid)
        {
            for (int i = 0; i < SideAlerts.Count; i++)
            {
                if (SideAlerts[i].uid == uid)
                {
                    if (SideAlerts[i].hasPos) bindings?.cameraFollow?.PeekAt(SideAlerts[i].worldPos, 2.0f);
                    SideAlerts.RemoveAt(i);
                    return;
                }
            }
        }

        public string GetRelativeDirectionLabel(Vector3 targetWorldPos)
        {
            Vector3 d = targetWorldPos - PlayerPos;
            d.y = 0f;
            if (d.magnitude < 5.5f) return "📍附近";
            if (Mathf.Abs(d.z) >= Mathf.Abs(d.x)) return d.z > 0f ? "⬆️上方" : "⬇️下方";
            return d.x > 0f ? "➡️右侧" : "⬅️左侧";
        }

        private void TickPadCooldowns(float dt)
        {
            if (_padCds.Count == 0) return;
            _padCdKeysBuf.Clear();
            foreach (var kv in _padCds) _padCdKeysBuf.Add(kv.Key);
            for (int i = 0; i < _padCdKeysBuf.Count; i++)
            {
                string k = _padCdKeysBuf[i];
                float v = _padCds[k] - dt;
                if (v <= 0f) _padCds.Remove(k); else _padCds[k] = v;
            }
        }

        private void TickFloatingPopups(float dt)
        {
            for (int i = FloatingPopups.Count - 1; i >= 0; i--)
            {
                FloatingPopups[i].worldPos.y += 1.05f * dt;
                FloatingPopups[i].life -= dt;
                if (FloatingPopups[i].life <= 0f) FloatingPopups.RemoveAt(i);
            }
        }

        public static float FlatDist(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // ---- 递升音高提交音效（程序合成正弦 pop，无需音频资产；每落一袋音高 +1 半音阶）----
        private AudioSource _deliverSfx;
        private AudioClip[] _deliverPopClips;

        private void PlayDeliverPop(int landedIndex)
        {
            try
            {
                if (_deliverSfx == null)
                {
                    _deliverSfx = gameObject.AddComponent<AudioSource>();
                    _deliverSfx.playOnAwake = false;
                    _deliverSfx.spatialBlend = 0f;
                    const int steps = 12;
                    _deliverPopClips = new AudioClip[steps];
                    for (int p = 0; p < steps; p++)
                        _deliverPopClips[p] = MakePopClip(430f * Mathf.Pow(1.0594631f, p)); // 每袋 +1 半音
                }
                if (_deliverPopClips == null || _deliverPopClips.Length == 0) return;
                var clip = _deliverPopClips[Mathf.Clamp(landedIndex, 0, _deliverPopClips.Length - 1)];
                if (clip != null) _deliverSfx.PlayOneShot(clip, 0.5f);
            }
            catch { /* 音频不可用时静默降级，绝不影响提交逻辑 */ }
        }

        private static AudioClip MakePopClip(float freq)
        {
            const int sr = 8000;
            int n = (int)(sr * 0.09f);
            var samples = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * 34f);
                samples[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.55f;
            }
            var clip = AudioClip.Create("DeliverPop", n, 1, sr, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // ---- 6-Chapter / 20-Task Quest System ----
        public ChapterQuestDef GetActiveQuest() => (QuestIdx >= 0 && QuestIdx < ChapterQuests.Count) ? ChapterQuests[QuestIdx] : null;

        public bool IsActiveQuestReady()
        {
            var q = GetActiveQuest();
            if (q == null) return false;
            Vector2Int p = q.progressFn(this);
            return p.x >= p.y;
        }

        public bool ClickQuestCard()
        {
            var q = GetActiveQuest();
            if (q == null) return false;
            if (IsActiveQuestReady()) return ClaimActiveQuest();
            Vector3 tgt = q.targetFn(this);
            bindings?.cameraFollow?.PeekAt(tgt, 2.0f);
            ShowToast($"📍 已定位目标：{q.text}");
            return false;
        }

        public bool ClaimActiveQuest()
        {
            var q = GetActiveQuest();
            if (q == null || !IsActiveQuestReady()) return false;
            Gold += q.gold;
            Diamonds += q.gem;
            AddPopup(PlayerPos + Vector3.up * 1.6f, $"🎉 +{q.gold}G{(q.gem > 0 ? $" +{q.gem}💎" : "")}", new Color(1f, 0.92f, 0.4f));
            QuestIdx++;
            if (q.promoteStar > RanchStar)
            {
                RanchStar = q.promoteStar;
                var sc = GetRanchStarCfg();
                ShowToast($"⭐ 牧场晋升 ★{sc.star}「{sc.name}」！特权：{sc.perk}");
                PushSideAlert("star_" + sc.star, "info", "⭐", $"晋升 ★{sc.star} {sc.name}！", $"特权：{sc.perk}", PlayerPos, 9f);
            }
            else
            {
                var nextQ = GetActiveQuest();
                if (nextQ != null && nextQ.ch > q.ch) ShowToast($"📖 进入第 {nextQ.ch} 章「{nextQ.chName}」！新设施踩圈已开放！");
                else ShowToast($"✅ 完成阶段目标！");
            }
            RefreshActivePads();
            SyncPadVisuals();
            SaveAutoNow();
            OnUiDirty?.Invoke();
            return true;
        }

        private void UpdateQuestGuideArrow()
        {
            if (bindings?.questGuideArrow == null) return;
            var q = GetActiveQuest();
            if (q == null || IsActiveQuestReady())
            {
                bindings.questGuideArrow.gameObject.SetActive(false);
                return;
            }
            Vector3 tgt = q.targetFn(this);
            Vector3 dir = tgt - PlayerPos;
            dir.y = 0f;
            bool show = dir.magnitude > 2.2f;
            bindings.questGuideArrow.gameObject.SetActive(show);
            if (show)
            {
                dir.Normalize();
                bindings.questGuideArrow.position = PlayerPos + dir * 1.45f + Vector3.up * 0.45f;
                bindings.questGuideArrow.rotation = Quaternion.LookRotation(dir, Vector3.up);
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // ---- Debug / Test Helpers (editor and development builds only) ----
        public void DebugAddGold(int amt) { FreeExploreUnlocked = true; Gold += amt; ShowToast($"测试金币 +{amt}G（全图自由模式）"); RefreshActivePads(); SyncPadVisuals(); }
        public void DebugAddDiamonds(int amt) { FreeExploreUnlocked = true; Diamonds += amt; ShowToast($"测试钻石 +{amt}💎"); RefreshActivePads(); SyncPadVisuals(); }
        public void DebugUnlockAllChapters() { FreeExploreUnlocked = true; ShowToast("⚡ 已开启全图自由模式，所有踩圈已开放！"); RefreshActivePads(); SyncPadVisuals(); }
        public void DebugToggleDayNight()
        {
            FreeExploreUnlocked = true;
            if (!SettledToday && GetDayProgressHour() < SSOT.time_and_progression.night_start_hour)
            {
                DayTime = SSOT.time_and_progression.day_sec + 0.1f;
                PerformLightweightSettlement();
                ShowToast("🌙 已跳至 20:00 日结！");
            }
            else
            {
                bindings?.grassSystem?.BoostAllTuftsPercent(0.55f);
                DayCount++;
                DayTime = ((SSOT.time_and_progression.day_start_hour - 6f) / 14f) * SSOT.time_and_progression.day_sec;
                SettledToday = false; _wasNight = false; TruckTodayCount = 0;
                SaveAutoNow();
                ShowToast($"☀️ 已跳至第 {DayCount} 天 08:00！");
            }
        }
#endif
    }
}
