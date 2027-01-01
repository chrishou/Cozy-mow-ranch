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
        Staff,
        Talent,
        Ad,
        DayDetail,
        Offline,
        Save,
        PenExpand,  // 果冻扩建弹窗（RanchUIManager 从 Pen 面板跳转，含 penKey）
        V10Blacksmith,
        V10Canteen,
        V10Construction,
        V10Well,
        V10Barn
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
        public bool targetBottomStaffBtn;
        public bool targetBottomTalentBtn;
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
        private int _diamonds;
        public int Diamonds
        {
            get => _diamonds;
            set
            {
                int next = Mathf.Max(0, value);
                if (_diamonds == next) return;
                _diamonds = next;
                TalentManager.Instance.SyncGlobalDiamonds(_diamonds);
                TalentManager.Instance.NotifyDiamondsChanged(_diamonds);
            }
        }
        public const string FreeDiamondsAdSlot = "free_diamonds_25";
        public const int FreeDiamondsAdAmount = 25;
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
        public bool IsPlayerStopped { get; private set; } = true;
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
        private int _mowLuckyCounter;
        private int _mowOverflowCarry;
        private int _mowSnipCombo;
        // P0/P1 割草爽感状态（全部值类型/缓存引用，0 GC）
        private int _mowStreakCount;
        private float _mowStreakDecayTimer;
        private float _mowFlowLevel;
        private float _mowActiveCutTimer;
        private float _mowSfxCooldown;
        private Vector3 _mowLastSweepBladePos;
        private bool _hasLastSweepBladePos;
        private float _mowBladeSpinRad;
        private float _mowerCutBounce;
        private float _mowerCutBounceStrength;
        private float _mowerRollDeg;
        private float _mowerPitchDeg;
        private float _mowerRumblePhase;
        private float _mowerPrevYawDeg;
        private float _mowerPrevSpeed;
        private bool _wasGrassBinFull;
        private int _mowParticleLastFrame = -1;
        private int _mowParticleFrameCount;
        private Transform _mowerBladeArcRing;
        private Material _mowerBladeArcMat;
        private Transform _mowerBinFillRing;
        private Material _mowerBinFillMat;
        private float _shoutCd;
        private bool _wasNearStreet;
        private bool _shoutFeedbackEnsured;
        private CozyMeshyPlayerMotion _playerMotion;
        private bool _playerMotionResolved;
        public int ShoutLv { get; private set; } = 1;
        public const int ShoutMaxLv = 5;
        public float StreetShoutActiveLeft { get; private set; }
        public float StreetShoutCooldownLeft => _shoutCd;
        // 初始 1/5（38px = 0.95m，仅影响面前约一个身位），升级每级 +0.75m
        public float StreetShoutRadius
        {
            get
            {
                float baseR = SSOT?.shop_and_events?.street_shout != null
                    ? RanchCoords.PxToMeters(SSOT.shop_and_events.street_shout.radius_px)
                    : 0.95f;
                return baseR + Mathf.Max(0, ShoutLv - 1) * 0.75f;
            }
        }
        public int GetShoutUpgradeCost() => 120 * ShoutLv * ShoutLv;
        public bool TryUpgradeStreetShout()
        {
            if (ShoutLv >= ShoutMaxLv) return false;
            int cost = GetShoutUpgradeCost();
            if (Gold < cost) return false;
            Gold -= cost;
            ShoutLv++;
            OnUiDirty?.Invoke();
            ShowToast($"📣 吆喝喇叭升至 Lv.{ShoutLv}！覆盖半径 {StreetShoutRadius:0.0}m");
            return true;
        }
        public float StreetShoutActiveDuration => Mathf.Max(0.1f, SSOT?.shop_and_events?.street_shout?.active_sec ?? 1.4f);
        public float StreetShoutCooldownDuration => Mathf.Max(0.1f, SSOT?.shop_and_events?.street_shout?.interval_sec ?? 6f);
        private float _mowerRipplePhase = 1f;
        private Vector3 _mowerRippleCenter;
        private Transform _mowerRippleRing;
        private Material _mowerRippleMat;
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
        public event Action<Vector3, int> OnCashPickedUp;

        public void NotifyUiDirty() => OnUiDirty?.Invoke();

        /// <summary>激励视频补钻入口（+25 蓝钻），供天赋弹窗底部吸底条与顶部蓝钻「+」钮共用同一冷却与每日配额。</summary>
        public bool ClaimFreeDiamondsAd()
        {
            if (Ads == null) return false;
            var quota = Ads.CheckQuota(FreeDiamondsAdSlot, false);
            if (!quota.Available)
            {
                ShowToast("⏳ " + quota.Reason);
                return false;
            }
            bool granted = false;
            Ads.ShowRewardedAd(FreeDiamondsAdSlot, false, ok =>
            {
                if (!ok)
                {
                    ShowToast("⏳ 补钻视频暂不可用，请稍后再试");
                    return;
                }
                granted = true;
                Diamonds += FreeDiamondsAdAmount;
                DailyDiamonds += FreeDiamondsAdAmount;
                SaveAutoNow();
                RanchVfxController.Instance.PlayDiamondBurst(PlayerPos + Vector3.up * 1.2f, 12);
                AddPopup(PlayerPos + Vector3.up * 1.6f, $"💎 +{FreeDiamondsAdAmount} 蓝钻！", new Color(0.45f, 0.92f, 1f));
                ShowToast($"🎬 免费领取 +{FreeDiamondsAdAmount} 蓝钻到账！");
                OnUiDirty?.Invoke();
            });
            return granted;
        }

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
            _v10 = new RanchV10System(this);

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
            InitializeV10Runtime(saved?.v10);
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
            int outlinedChanged = CozyOutlineUnifier.ApplyToScene();
            if (outlinedChanged > 0)
                Debug.Log($"[CozyMow] CozyOutlineUnifier unified {outlinedChanged} renderers onto Bold(L8)/Fine(L9) outlines.");

            if (bindings != null && bindings.cameraFollow != null && bindings.playerRoot != null)
            {
                bindings.cameraFollow.SetTarget(bindings.playerRoot);
            }
            TeleportPlayer(PlayerPos);
            if (!IsV10Running) RefreshActivePads();
            SyncPadVisuals();
            OnUiDirty?.Invoke();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && IsV10Running && _v10.IsInitialized && SSOT != null) SaveAutoNow();
        }

        private void OnApplicationQuit()
        {
            if (SSOT != null) SaveAutoNow();
        }

        private void OnDestroy()
        {
            _v10?.ReleaseStarterArt();
            if (bindings != null && bindings.grassSystem != null)
            {
                bindings.grassSystem.OnTuftDamaged -= HandleGrassDamaged;
            }
            if (_mowerRippleMat != null) { Destroy(_mowerRippleMat); _mowerRippleMat = null; }
            if (_mowerBladeArcMat != null) { Destroy(_mowerBladeArcMat); _mowerBladeArcMat = null; }
            if (_mowerBinFillMat != null) { Destroy(_mowerBinFillMat); _mowerBinFillMat = null; }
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
            Consider(gm.FeederPos); // 红色自动拉草货车
            if (gm._mowerParkMode == MowerParkMode.Returning) Consider(gm._parkedMowerPos); // 自动回库拖拉机
            nearest = bestPos;
            return found;
        }

        private static bool IsSwingDoorCandidate(string n)
        {
            // 严禁把门扇子网格本身（Door_FenceGateLeaf / Door_ShopBackLeaf / Door_GarageLeaf 等）误判为门根节点！
            if (n.EndsWith("Leaf") || n.StartsWith("MeshyDoorLeaf") || n.StartsWith("Pivot_Door_")) return false;
            if (n.StartsWith("SouthGate_LV")) return true;              // 三座动物围栏各等级南门
            if (n.StartsWith("Gate_") || n.StartsWith("Door_")) return true; // 门框根节点
            if (n == "MeadowNorthDoubleGate" || n == "MeadowSouthDoubleGate") return true; // 割草区南北门
            if (n == "NorthStoneGate") return true;                     // 北侧石墙门
            return false;
        }

        /// <summary>一次性扫描场景给所有门根节点挂载 InteractiveSwingDoor（纯增量 AddComponent，绝不误挂到子门扇网格）。</summary>
        private void EnsureSwingDoors()
        {
            var trs = UnityEngine.Object.FindObjectsOfType<Transform>(true); // Start 阶段一次性调用，非每帧
            // Pass 1：先挂到所有拥有 Pivot_Door_L/R 的门框根节点，彻底杜绝 FindObjectsOfType 顺序导致的子物体抢挂
            for (int i = 0; i < trs.Length; i++)
            {
                Transform t = trs[i];
                if (t == null || !IsSwingDoorCandidate(t.name)) continue;
                if (t.GetComponent<MeshFilter>() != null) continue;
                if (t.Find("Pivot_Door_L") == null && t.Find("Pivot_Door_R") == null) continue;
                if (t.GetComponent<InteractiveSwingDoor>() != null) continue;
                if (t.GetComponentInParent<InteractiveSwingDoor>() != null) continue;
                var door = t.gameObject.AddComponent<InteractiveSwingDoor>();
                bool isGarage = t.name.Contains("Garage");
                door.Configure(isGarage ? 2.15f : 1.45f, isGarage ? 95f : 90f);
                if (t.name == "Door_ShopNorthBack")
                    door.EnsureLeavesSwappedForCenterHandle();
            }
            // Pass 2：兼容暂未补齐 Pivot_Door_L/R 的静态南门等（跳过已有父级门组件或自身带网格的叶子节点）
            for (int i = 0; i < trs.Length; i++)
            {
                Transform t = trs[i];
                if (t == null || !IsSwingDoorCandidate(t.name)) continue;
                if (t.GetComponent<MeshFilter>() != null) continue;
                if (t.GetComponent<InteractiveSwingDoor>() != null) continue;
                if (t.GetComponentInParent<InteractiveSwingDoor>() != null) continue;
                var door = t.gameObject.AddComponent<InteractiveSwingDoor>();
                bool isGarage = t.name.Contains("Garage");
                door.Configure(isGarage ? 2.15f : 1.45f, isGarage ? 95f : 90f);
                if (t.name == "Door_ShopNorthBack")
                    door.EnsureLeavesSwappedForCenterHandle();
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

        // V9.1：夜晚不停工，雇员全天候在岗工作
        public bool IsStaffShiftHour() => true;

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
            int baseCap = vals[Mathf.Clamp(GrassBinLv - 1, 0, vals.Length - 1)];
            return Mathf.RoundToInt(baseCap * TalentManager.Instance.GetMultiplier(TalentType.BottomlessBag));
        }

        public int GetMaxCargoBag()
        {
            var vals = SSOT.mower_bench.product_bag.values;
            int baseCap = vals[Mathf.Clamp(CargoBagLv - 1, 0, vals.Length - 1)];
            return Mathf.RoundToInt(baseCap * TalentManager.Instance.GetMultiplier(TalentType.BottomlessBag));
        }

        public int GetTotalBagCount()
        {
            if (IsV10Running) return _v10.BagCount;
            int sum = 0;
            for (int i = 0; i < PlayerBag.Length; i++) sum += PlayerBag[i];
            return sum;
        }

        public int GetMowerTier() => IsV10Running ? _v10.MowerLevel : Mathf.Clamp((MowerAtkLv + MowerRadLv) / 2, 1, 5);

        public MowerEvolutionTier GetMowerTierCfg()
        {
            var tiers = SSOT.mower_bench.evolution_tiers;
            if (tiers == null || tiers.Length == 0) return new MowerEvolutionTier { tier = 1, name = "迷你单刀红车", speed_bonus = 0f, tick_sec = 0.22f };
            return tiers[Mathf.Clamp(GetMowerTier() - 1, 0, tiers.Length - 1)];
        }

        public float GetMowerAtk()
        {
            var vals = SSOT.mower_bench.atk.paired_hp_values;
            int attackLevel = IsV10Running ? _v10.MowerLevel : MowerAtkLv;
            float baseAtk = vals[Mathf.Clamp(attackLevel - 1, 0, vals.Length - 1)];
            return BuffFrenzyLeft > 0f ? baseAtk * SSOT.mower_bench.atk.frenzy_buff_mult : baseAtk;
        }

        public float GetMowerRadiusMeters()
        {
            int radiusLevel = IsV10Running ? _v10.MowerLevel : MowerRadLv;
            float px = SSOT.mower_bench.radius.base_px + (radiusLevel - 1) * SSOT.mower_bench.radius.step_px;
            float r = RanchCoords.PxToMeters(px);
            if (IsV10Running && _v10.IsRvGoldenMowerActive)
            {
                var cfg = RanchV103Config.Load().GameConfig;
                r *= cfg != null ? cfg.rvBladeRadiusMultiplier : 3.0f;
            }
            return r;
        }

        public float GetPlayerSpeedMeters()
        {
            float mountMult = PlayerInMower ? (SSOT.time_and_progression.mower_mount_speed_mult + GetMowerTierCfg().speed_bonus) : 1f;
            float swiftMult = TalentManager.Instance.GetMultiplier(TalentType.SwiftStep);
            float pxPerSec = SSOT.time_and_progression.player_base_speed_px_s * mountMult * swiftMult;
            if (BuffSpeedLeft > 0f) pxPerSec *= 1.65f;
            if (IsV10Running && _v10.SpeedBoostLeft > 0f) pxPerSec *= 1.30f;
            if (IsV10Running) pxPerSec *= _v10.FarmActionSpeedMult;
            if (IsV10Running && _v10.IsRvGoldenMowerActive)
            {
                var cfg = RanchV103Config.Load().GameConfig;
                pxPerSec *= cfg != null ? cfg.rvMoveSpeedMultiplier : 2.0f;
            }
            return RanchCoords.PxToMeters(pxPerSec);
        }

        public int GetProductSellPrice(ProductType pt)
        {
            float mult = SSOT.grass_system.tiers[Mathf.Clamp(GrassLv - 1, 0, SSOT.grass_system.tiers.Length - 1)].price_mult;
            float brandMult = TalentManager.Instance.GetMultiplier(TalentType.GoldenBrand);
            return Mathf.RoundToInt(SSOT.GetBasePrice(pt) * mult * brandMult);
        }

        // V9.1：关闭雇员日薪扣款，全员免费常驻
        public int GetTotalDailyWages() => 0;

        public int GetStageCompletionPct()
        {
            int cur = 0;
            const int total = 48;
            for (int i = 1; i < PlotsUnlocked.Length; i++) if (PlotsUnlocked[i]) cur++;
            cur += (GrassLv - 1);
            cur += Mathf.Min(2, FeederSpeedLv - 1);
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
                || ActiveModal == RanchModalType.Staff || ActiveModal == RanchModalType.Talent
                || ActiveModal == RanchModalType.V10Blacksmith || ActiveModal == RanchModalType.V10Canteen
                || ActiveModal == RanchModalType.V10Construction || ActiveModal == RanchModalType.V10Well
                || ActiveModal == RanchModalType.V10Barn;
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
            if (IsV10Running) return;
            if (DailyRevenue > BestDailyRevenue) BestDailyRevenue = DailyRevenue;
            var gate = SSOT.time_and_progression.stage2_gate;
            int minComp = Mathf.RoundToInt(gate.min_completion_ratio * 100f);
            int evalRev = Mathf.Max(DailyRevenue, BestDailyRevenue);
            bool eligible = RanchGameplayRules.IsStage2Eligible(
                GetStageCompletionPct() / 100f,
                evalRev,
                0,
                SSOT.time_and_progression.day_total_sec,
                gate.min_completion_ratio,
                gate.min_net_per_min);
            if (!Stage2Unlocked && eligible)
            {
                Stage2Unlocked = true;
                TalentManager.Instance.SetHighestUnlockedStage(2, Diamonds);
                if (RanchStar < 5) RanchStar = 5;
                Vector3 portalPos = bindings != null && bindings.portalStage2 != null
                    ? bindings.portalStage2.position
                    : RanchCoords.PxToWorld(1045f, 175f, 0f);
                RanchVfxController.Instance.PlayStarConfetti(PlayerPos, 24);
                ShowToast($"🎉 达成 ★5！第2关传送门已点亮！");
                PushSideAlert("stage2_open", "info", "🌻", "第2关传送门已点亮！", "前往东北风车传送门开启第2关！", portalPos, 10f);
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
                if (IsV10Running)
                {
                    _v10.Tick(dt, true);
                    return;
                }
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
                ShowToast($"☀️ 第 {DayCount} 天清晨！元气满满继续营业！");
            }

            float curHour = GetDayProgressHour();
            if (!IsV10Running && curHour >= SSOT.time_and_progression.night_start_hour && !SettledToday)
            {
                PerformLightweightSettlement();
            }

            _wasStaffShift = true;

            bool night = IsNightTime();
            if (night && !_wasNight) ShowToast("🌙 夜露爽期（30秒）！全员不停工 · 割草掉落 ×2！");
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

            if (IsV10Running)
            {
                _v10.Tick(dt, false);
                UpdateQuestGuideArrow();
                for (int i = SideAlerts.Count - 1; i >= 0; i--)
                {
                    SideAlerts[i].life -= dt;
                    if (SideAlerts[i].life <= 0f) SideAlerts.RemoveAt(i);
                }
                return;
            }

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

        private static readonly int PropDayCloudShadowAmt = Shader.PropertyToID("_DayCloudShadowAmt");
        private static readonly int PropDuskFactor = Shader.PropertyToID("_DuskFactor");
        private static readonly int PropNightFactor = Shader.PropertyToID("_NightFactor");
        private static readonly int PropAtmosShadowTint = Shader.PropertyToID("_AtmosphereShadowTint");

        public void ApplyAtmosphereForHour(float curHour)
        {
            bool night = curHour >= 19.8f || curHour < 5.5f;
            UpdateSunLighting(curHour, night);
        }

        private void UpdateSunLighting(float curHour, bool night)
        {
            // Normalize hour into [6..30) window matching game day cycle (17.83 = 17:50 dusk, 21.0 = 21:00 night)
            float h = curHour;
            while (h < 6f) h += 24f;
            while (h >= 30f) h -= 24f;

            // 1. Golden Hour Dusk curve (16:30 -> peak 17:55-18:35 -> 19:30)
            float duskAlpha = 0f;
            if (h >= 16.5f && h < 17.85f) duskAlpha = Mathf.SmoothStep(0f, 1f, (h - 16.5f) / 1.35f);
            else if (h >= 17.85f && h < 18.65f) duskAlpha = 1f;
            else if (h >= 18.65f && h < 19.75f) duskAlpha = 1f - Mathf.SmoothStep(0f, 1f, (h - 18.65f) / 1.10f);

            // 2. Indigo Night curve (18:55 -> full 20:00..29:00 -> fade 29:00..30:00)
            float nightAlpha = 0f;
            if (h >= 18.90f && h < 20.0f) nightAlpha = Mathf.SmoothStep(0f, 1f, (h - 18.90f) / 1.10f);
            else if (h >= 20.0f && h <= 29.0f) nightAlpha = 1f;
            else if (h > 29.0f) nightAlpha = Mathf.Clamp01(30f - h);

            // Turn warm amber lamp pools + hearth fireflies on starting at 17:35 (early dusk glow)
            SyncNightLanterns(night || nightAlpha >= 0.20f || h >= 17.55f);

            // Global shader atmosphere uniforms (0 GC, 0 extra DrawCalls)
            float cloudAmt = Mathf.Clamp01(1f - nightAlpha * 1.15f - duskAlpha * 0.45f);
            Shader.SetGlobalFloat(PropDayCloudShadowAmt, cloudAmt);
            Shader.SetGlobalFloat(PropDuskFactor, duskAlpha);
            Shader.SetGlobalFloat(PropNightFactor, nightAlpha);

            Color dayShadowTint   = new Color(0.518f, 0.659f, 0.769f, 1f); // #84A8C4 clear sky blue
            Color duskShadowTint  = new Color(0.412f, 0.455f, 0.718f, 1f); // cool blue-violet Golden Hour
            Color nightShadowTint = new Color(0.145f, 0.225f, 0.415f, 1f); // deep indigo night shadow
            Color shadowTint = Color.Lerp(Color.Lerp(dayShadowTint, duskShadowTint, duskAlpha), nightShadowTint, nightAlpha);
            Shader.SetGlobalColor(PropAtmosShadowTint, shadowTint);

            if (bindings != null && bindings.sunLight != null)
            {
                if (RenderSettings.sun != bindings.sunLight) RenderSettings.sun = bindings.sunLight;
                if (QualitySettings.shadows != ShadowQuality.All) QualitySettings.shadows = ShadowQuality.All;

                Color daySun   = new Color(1.000f, 0.965f, 0.895f); // #FFF6E4 warm sunlit cream
                Color duskSun  = new Color(1.000f, 0.815f, 0.540f); // #FFD08A honey golden-hour (never muddy red)
                Color nightSun = new Color(0.560f, 0.735f, 1.000f); // #8FBbff crisp clear moonlight
                Color sunCol = Color.Lerp(Color.Lerp(daySun, duskSun, duskAlpha), nightSun, nightAlpha);

                bindings.sunLight.color = sunCol;
                bindings.sunLight.intensity = Mathf.Lerp(Mathf.Lerp(1.18f, 1.24f, duskAlpha), 1.12f, nightAlpha);
                bindings.sunLight.shadows = LightShadows.Soft;
                bindings.sunLight.shadowStrength = Mathf.Lerp(Mathf.Lerp(0.58f, 0.66f, duskAlpha), 0.58f, nightAlpha);

                // Elongate shadows dramatically during Golden Hour dusk (48° -> 22° pitch, swing yaw -35° -> -56°)
                float pitch = Mathf.Lerp(Mathf.Lerp(48f, 22f, duskAlpha), 44f, nightAlpha);
                float yaw   = Mathf.Lerp(Mathf.Lerp(-35f, -56f, duskAlpha), -42f, nightAlpha);
                bindings.sunLight.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            }

            // Trilight ambient: luminous cozy indigo night (#345AA3 / #243C70), NEVER pitch black or muddy grey!
            Color daySky     = new Color(0.840f, 0.920f, 1.000f);
            Color dayEq      = new Color(1.000f, 0.965f, 0.890f);
            Color dayGnd     = new Color(0.760f, 0.825f, 0.620f);

            Color duskSky    = new Color(0.460f, 0.550f, 0.800f); // clear blue-violet upper sky
            Color duskEq     = new Color(0.920f, 0.720f, 0.550f); // warm peach horizon glow
            Color duskGnd    = new Color(0.350f, 0.400f, 0.610f); // cool blue-violet bounce

            Color nightSky   = new Color(0.200f, 0.360f, 0.720f); // crisp fairy-tale indigo #2A4882+
            Color nightEq    = new Color(0.155f, 0.295f, 0.610f);
            Color nightGnd   = new Color(0.120f, 0.225f, 0.485f);

            Color sky = Color.Lerp(Color.Lerp(daySky, duskSky, duskAlpha), nightSky, nightAlpha);
            Color eq  = Color.Lerp(Color.Lerp(dayEq,  duskEq,  duskAlpha), nightEq,  nightAlpha);
            Color gnd = Color.Lerp(Color.Lerp(dayGnd, duskGnd, duskAlpha), nightGnd, nightAlpha);
            RenderSettings.ambientLight = sky;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = eq;
            RenderSettings.ambientGroundColor = gnd;
            RenderSettings.ambientIntensity = Mathf.Lerp(Mathf.Lerp(1.00f, 1.02f, duskAlpha), 1.25f, nightAlpha);

            if (RenderSettings.fog)
            {
                Color dayFog   = new Color(0.824f, 0.902f, 0.969f);
                Color duskFog  = new Color(0.800f, 0.680f, 0.700f);
                Color nightFog = new Color(0.145f, 0.228f, 0.425f);
                RenderSettings.fogColor = Color.Lerp(Color.Lerp(dayFog, duskFog, duskAlpha), nightFog, nightAlpha);
            }

            if (!_searchedColorAdj)
            {
                _searchedColorAdj = true;
                var vol = UnityEngine.Object.FindObjectOfType<UnityEngine.Rendering.Volume>();
                if (vol != null && vol.sharedProfile != null)
                    vol.sharedProfile.TryGet(out _nightColorAdj);
            }
            if (_nightColorAdj != null)
            {
                Color dayFilter   = new Color(1.000f, 0.996f, 0.985f);
                Color duskFilter  = new Color(1.000f, 0.955f, 0.905f);
                Color nightFilter = new Color(0.875f, 0.928f, 1.000f);
                _nightColorAdj.colorFilter.Override(Color.Lerp(Color.Lerp(dayFilter, duskFilter, duskAlpha), nightFilter, nightAlpha));
                _nightColorAdj.contrast.Override(Mathf.Lerp(Mathf.Lerp(2f, 6f, duskAlpha), 8f, nightAlpha));
                _nightColorAdj.saturation.Override(Mathf.Lerp(Mathf.Lerp(5f, 7f, duskAlpha), 4f, nightAlpha));
                _nightColorAdj.postExposure.Override(Mathf.Lerp(Mathf.Lerp(0.32f, 0.36f, duskAlpha), 0.56f, nightAlpha));
            }

            RanchAtmosphereFx.SyncGlobalTimeOfDay(h, duskAlpha, nightAlpha);
        }

        private void UpdatePlayerMovementAndMowing(float dt, bool night)
        {
            float colRadius = PlayerInMower ? PlayerMowerRadius : PlayerFootRadius;
            float prevYaw = PlayerYawDeg;
            Vector3 prevPos = PlayerPos;
            Vector2 move = ReadInput();
            if (move.sqrMagnitude > 0.001f)
            {
                IsPlayerStopped = false;
                bindings?.cameraFollow?.CancelPeek();
                if (move.sqrMagnitude > 1f) move.Normalize();
                float spd = GetPlayerSpeedMeters();
                Vector3 moveDir = new Vector3(move.x, 0f, move.y);
                Vector3 desiredDelta = moveDir * (spd * dt);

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
                IsPlayerStopped = true;
                // Even when idle, gently push player out if a newly unlocked shelf/machine activates on top of them
                Vector3 settled = ResolvePlayerObstacles(PlayerPos, colRadius);
                if ((settled - PlayerPos).sqrMagnitude > 0.0004f)
                {
                    PlayerPos = settled;
                    TeleportPlayer(PlayerPos);
                }
            }

            // Track ShopInteriorZone first so mower mounting strictly excludes indoor shop & animal pens (V9.1)
            if (bindings != null && bindings.shopInteriorZone != null)
            {
                Bounds sb = bindings.shopInteriorZone.bounds;
                IsPlayerInShopZone = PlayerPos.x >= sb.min.x && PlayerPos.x <= sb.max.x && PlayerPos.z >= sb.min.z && PlayerPos.z <= sb.max.z;
            }
            else
            {
                IsPlayerInShopZone = false;
            }

            // 在整个草场围栏范围内（含中间十字土路）玩家始终处于割草机驾驶态；离开草场后割草机自动开回车库
            bool insideGrassField = false;
            if (!IsPlayerInShopZone && !IsPointInsideAnyPen(PlayerPos))
            {
                if (IsV10Running && _v10 != null)
                {
                    // 严格要求玩家本人踏入已开垦农田内部才挥镰割草，在田外不提前动作
                    insideGrassField = _v10.IsPlayerInsideUnlockedField(PlayerPos, out _);
                }
                else if (bindings != null && bindings.grassFieldZone != null)
                {
                    Bounds gb = bindings.grassFieldZone.bounds;
                    insideGrassField = PlayerPos.x >= gb.min.x && PlayerPos.x <= gb.max.x && PlayerPos.z >= gb.min.z && PlayerPos.z <= gb.max.z;
                }
                else if (bindings != null && bindings.grassSystem != null)
                {
                    insideGrassField = bindings.grassSystem.IsWorldPosInUnlockedPlot(PlayerPos, 0.35f);
                }
            }
            bool wasInMower = PlayerInMower;
            // V10.3: 常态保持徒步手持工具收割（镰刀/手持割草机），仅 90s 黄金割草车 RV 暴走期间驾驶重型载具！
            PlayerInMower = IsV10Running ? _v10.IsRvGoldenMowerActive : insideGrassField;

            if (PlayerInMower)
            {
                if (!wasInMower)
                {
                    _mowerParkMode = MowerParkMode.Riding;
                    _mowTickTimer = 0f; // 踏入草场首帧立刻开割，零延迟
                    _hasLastSweepBladePos = false;
                    _mowerPrevYawDeg = PlayerYawDeg;
                    _mowerPrevSpeed = 0f;
                    _wasGrassBinFull = IsMowStorageFull;
                }
            }
            else if (wasInMower)
            {
                // 离开草场：割草车从当前离场位置自动行驶回车库
                _parkedMowerPos = PlayerPos;
                _parkedMowerYaw = PlayerYawDeg;
                _mowerParkMode = MowerParkMode.Returning;
                _mowStreakCount = 0;
                _mowStreakDecayTimer = 0f;
                _mowFlowLevel = 0f;
                _mowActiveCutTimer = 0f;
                _mowerCutBounce = 0f;
                _mowerRollDeg = 0f;
                _mowerPitchDeg = 0f;
                bindings?.cameraFollow?.SetMowFlowIntensity(0f);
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
                if (bindings.playerFootVisual != null)
                {
                    bindings.playerFootVisual.gameObject.SetActive(!PlayerInMower);
                    if (!_playerMotionResolved)
                    {
                        _playerMotion = bindings.playerFootVisual.GetComponentInChildren<CozyMeshyPlayerMotion>(true);
                        _playerMotionResolved = true;
                    }
                    if (_playerMotion != null)
                    {
                        // 区分空手与抱物：仅当双手真的抱着鲜草 (PlayerGrass > 0) 时切抱物动作；背后木箱装商品时双手保持空手自然摆臂
                        _playerMotion.SetCarry(PlayerGrass > 0);
                        _playerMotion.SetPushMowing(PlayerInMower && GetMowerTier() == 1);
                        _playerMotion.SetDriving(PlayerInMower);
                    }
                }
                if (bindings.playerMowerVisual != null)
                {
                    bindings.playerMowerVisual.gameObject.SetActive(PlayerInMower);
                    if (PlayerInMower)
                    {
                        UpdateMowerChassisJuice(dt, prevPos, prevYaw);
                    }
                    else
                    {
                        float tierScale = 1f + (GetMowerTier() - 1) * 0.09f;
                        bindings.playerMowerVisual.localScale = Vector3.one * tierScale;
                        bindings.playerMowerVisual.localRotation = Quaternion.identity;
                        bindings.playerMowerVisual.localPosition = Vector3.zero;
                    }
                }
                if (bindings.mowerBladeVisual != null)
                {
                    bindings.mowerBladeVisual.gameObject.SetActive(PlayerInMower);
                    if (PlayerInMower)
                    {
                        float cutRad = GetMowerRadiusMeters();
                        float radScale = Mathf.Clamp(cutRad / 0.90f, 0.95f, 2.15f);
                        bindings.mowerBladeVisual.localScale = new Vector3(radScale, 1f, radScale);
                        float flowBoost = 1f + _mowFlowLevel * 0.30f + (_mowActiveCutTimer > 0f ? 0.18f : 0f);
                        float spin = (BuffFrenzyLeft > 0f ? 1320f : 780f) * flowBoost;
                        bindings.mowerBladeVisual.Rotate(0f, spin * dt, 0f, Space.Self);
                        _mowBladeSpinRad += spin * Mathf.Deg2Rad * dt;
                        if (_mowBladeSpinRad > 628.318f) _mowBladeSpinRad -= 628.318f;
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
                bindings.grassSystem?.PushMowerTrample(PlayerPos, PlayerInMower, IsMowStorageFull);
            }

            // P0/P1 丝滑连续割草判定 + 连割心流 + 满载仪式感
            if (_mowActiveCutTimer > 0f) _mowActiveCutTimer = Mathf.Max(0f, _mowActiveCutTimer - dt);
            if (_mowSfxCooldown > 0f) _mowSfxCooldown = Mathf.Max(0f, _mowSfxCooldown - dt);

            if (_mowStreakDecayTimer > 0f)
            {
                _mowStreakDecayTimer = Mathf.Max(0f, _mowStreakDecayTimer - dt);
                if (_mowStreakDecayTimer <= 0f)
                {
                    _mowStreakCount = 0;
                    _mowSnipCombo = 0;
                }
            }
            float targetFlow = PlayerInMower && _mowStreakCount >= 3
                ? Mathf.Clamp01((_mowStreakCount - 2) / 16f)
                : 0f;
            _mowFlowLevel = Mathf.Lerp(_mowFlowLevel, targetFlow, Mathf.Clamp01(dt * (targetFlow > _mowFlowLevel ? 5.5f : 2.8f)));
            if (PlayerInMower) bindings?.cameraFollow?.SetMowFlowIntensity(_mowFlowLevel);

            _mowTickTimer -= dt;
            bool isBinFull = IsMowStorageFull;
            bool canMowNow = (PlayerInMower || (IsV10Running && insideGrassField)) && bindings?.grassSystem != null;
            if (canMowNow)
            {
                Vector3 bladeCenter = (PlayerInMower && bindings.mowerBladeVisual != null)
                    ? bindings.mowerBladeVisual.position
                    : (PlayerPos + Quaternion.Euler(0f, PlayerYawDeg, 0f) * Vector3.forward * 0.65f);
                float cutRad = GetMowerRadiusMeters();
                float movedSinceSweepSq = _hasLastSweepBladePos
                    ? (bladeCenter.x - _mowLastSweepBladePos.x) * (bladeCenter.x - _mowLastSweepBladePos.x)
                      + (bladeCenter.z - _mowLastSweepBladePos.z) * (bladeCenter.z - _mowLastSweepBladePos.z)
                    : 999f;

                // 高频连续扫掠（每 0.045s 或刀盘前进 0.22m 即扫），新碰到的草零延迟立刻切，多血草由单株 HitCooldown 严格遵循 tick_sec
                if (_mowTickTimer <= 0f || movedSinceSweepSq >= 0.0484f)
                {
                    _mowTickTimer = 0.045f;
                    _mowLastSweepBladePos = bladeCenter;
                    _hasLastSweepBladePos = true;

                    // 满箱不停割：无论草箱是否已满都保持零延迟丝滑切割（溢出草自动折算少量碎金，不打断割草心流！）
                    float tickSec = GetMowerTierCfg().tick_sec;
                    float mowerAtk = GetMowerAtk();
                    int cut = bindings.grassSystem.MowCircleContinuous(bladeCenter, cutRad, mowerAtk, tickSec, out int hitCount, out int cutPlotMask);
                    if (PlacedGrassPatch.ActivePatches.Count > 0)
                    {
                        for (int pi = 0; pi < PlacedGrassPatch.ActivePatches.Count; pi++)
                        {
                            var patch = PlacedGrassPatch.ActivePatches[pi];
                            if (patch == null) continue;
                            cut += patch.MowCircle(bladeCenter, cutRad, mowerAtk, tickSec, out int pHits);
                            hitCount += pHits;
                        }
                    }
                    if (hitCount > 0 || cut > 0)
                    {
                        _mowerRipplePhase = 0f;
                        _mowerRippleCenter = bladeCenter;
                        _mowActiveCutTimer = 0.22f;
                        _mowerCutBounce = 1f;
                        _mowerCutBounceStrength = Mathf.Clamp01(0.45f + hitCount * 0.13f);
                    }
                    if (cut > 0)
                    {
                        int prevMilestone = _mowStreakCount / 15;
                        _mowStreakCount += cut;
                        _mowStreakDecayTimer = 0.80f;

                        GrantPlayerGrass(cut, bladeCenter, night, out bool critHit);
                        if (!IsV10Running) TriggerFirstMowSurprises(cutPlotMask, bladeCenter);

                        if (_mowSfxCooldown <= 0f)
                        {
                            PlayMowSnip(_mowSnipCombo++);
                            _mowSfxCooldown = Mathf.Lerp(0.088f, 0.062f, _mowFlowLevel);
                        }
                        if (critHit)
                        {
                            PlayMowCritChime();
                            bindings.cameraFollow?.AddTrauma(0.32f);
                            RanchHaptics.TriggerMedium(0.20f);
                        }
                        else if (cut >= 4)
                        {
                            bindings.cameraFollow?.AddTrauma(0.18f);
                            RanchHaptics.TriggerMedium(0.22f);
                        }
                        else
                        {
                            RanchHaptics.TriggerLight(0.15f);
                        }

                        int newMilestone = _mowStreakCount / 15;
                        if (newMilestone > prevMilestone && _mowStreakCount >= 15)
                        {
                            bindings.cameraFollow?.AddTrauma(0.16f);
                            RanchVfxController.Instance.PlayGrassGoldenSparkle(bladeCenter, 5);
                            AddPopup(PlayerPos + Vector3.up * 1.72f, $"🌿 连割 ×{_mowStreakCount}!", new Color(0.62f, 1.0f, 0.42f));
                        }
                    }
                }

                // 满载瞬间仪式感：叮咚和弦 + 全车斗草堆波浪弹跳 + 星花 + 轻震屏 + 震动（不打断继续割草！）
                bool nowFull = IsMowStorageFull;
                if (nowFull && !_wasGrassBinFull)
                {
                    PlayBinFullChime();
                    RanchHaptics.TriggerMedium(0.20f);
                    bindings.cameraFollow?.AddTrauma(0.28f);
                    TriggerAllMowerGrassStackPop();
                    RanchVfxController.Instance.PlayProduceSparkle(PlayerPos + Vector3.up * 0.75f, 10);
                    AddPopup(PlayerPos + Vector3.up * 1.80f, "✨ 草箱已满！去喂草或续割碎金", new Color(0.55f, 1.0f, 0.44f));
                }
                _wasGrassBinFull = nowFull;
            }
            else
            {
                _wasGrassBinFull = isBinFull;
            }
            UpdateMowerBladeRippleVisual(dt);
            UpdateMowerDiegeticRings(dt);
            UpdateMowerHumAudio(dt);

            // Drone buff（V10 不启用旧临时增益）
            if (!IsV10Running && BuffDroneLeft > 0f && bindings?.grassSystem != null)
            {
                _droneAngle += dt * 1.5f;
                _dronePos = RanchCoords.PxToWorld(465f + Mathf.Cos(_droneAngle * 1.6f) * 300f, 1057f + Mathf.Sin(_droneAngle * 1.3f) * 160f, 1.8f);
                _droneTick -= dt;
                if (_droneTick <= 0f)
                {
                    _droneTick = 0.25f;
                    int cut = bindings.grassSystem.MowCircle(_dronePos, 1.25f, GetMowerAtk() * 1.3f, out _, out int dronePlotMask);
                    if (cut > 0)
                    {
                        GrantPlayerGrass(cut, _dronePos, night, out _);
                        TriggerFirstMowSurprises(dronePlotMask, _dronePos);
                    }
                }
            }

            if (IsV10Running) return;

            // Ensure visible street shout feedback component is always attached to PlayerRoot
            if (!_shoutFeedbackEnsured && bindings?.playerRoot != null)
            {
                _shoutFeedbackEnsured = true;
                var fb = bindings.playerRoot.GetComponent<StreetShoutFeedback>();
                if (fb == null) fb = bindings.playerRoot.gameObject.AddComponent<StreetShoutFeedback>();
                fb.Configure(this);
            }

            // Street auto-shout (刚进入街上时 CD 必定为空，立即喊话后再开始计时)
            if (StreetShoutActiveLeft > 0f) StreetShoutActiveLeft = Mathf.Max(0f, StreetShoutActiveLeft - dt);
            if (_shoutCd > 0f) _shoutCd = Mathf.Max(0f, _shoutCd - dt);
            bool nearStreet = bindings != null && bindings.shopSouthDoorExit != null
                ? PlayerPos.z <= bindings.shopSouthDoorExit.position.z - 0.4f
                : RanchCoords.WorldToPx(PlayerPos).y >= SSOT.shop_and_events.street_shout.trigger_min_y;
            if (nearStreet && !_wasNearStreet)
            {
                _shoutCd = 0f; // 刚踏上街道 CD 必清零，立刻能看到第一声吆喝波纹！
            }
            _wasNearStreet = nearStreet;
            if (nearStreet && _shoutCd <= 0f)
            {
                PerformStreetAutoShout();
                _shoutCd = SSOT.shop_and_events.street_shout.interval_sec;
            }
        }

        private bool IsPointInsideAnyPen(Vector3 worldPos)
        {
            if (IsV10Running) return _v10.IsPointInsideAnyPen(worldPos);
            for (int i = 0; i < Pens.Count; i++)
            {
                GetPenSafeBounds(Pens[i], out float minX, out float maxX, out float minZ, out float maxZ);
                if (worldPos.x >= minX - 0.85f && worldPos.x <= maxX + 0.85f &&
                    worldPos.z >= minZ - 0.85f && worldPos.z <= maxZ + 0.85f)
                    return true;
            }
            return false;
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

            // Always ensure street benches/planters & meadow perimeter fences have BoxColliders
            // (even when the scene already ships with pen FenceLineColliders & SouthRoadCurbCollider).
            EnsureStreetAndMeadowColliders();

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
            if (southCurb == null && (bindings == null || bindings.playableAreaBounds == null))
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

        private void EnsureStreetAndMeadowColliders()
        {
            // Street benches, flowerbeds, wall crates, workshops & loading bay (both player & A* navgrid respect them)
            string[] solidDecor =
            {
                "ShopBench_0", "ShopBench_1", "ShopPlanter_0", "ShopPlanter_1", "ShopPlanter_2",
                "NorthWallCrate_0", "NorthWallCrate_1", "NorthWallCrate_2", "NorthWallCrate_3",
                "WestWallCrate_0", "WestWallCrate_1",
                "Workshop_Bakery", "Workshop_Loom", "Workshop_Cheese",
                "Wholesale_BlueRoofGarage", "PF_GrassLoadingBay"
            };
            for (int i = 0; i < solidDecor.Length; i++)
                EnsureRuntimeFittedBox(solidDecor[i], 0.90f, 1.4f);

            // Meadow perimeter fence segments (open gaps kept free at North Double Gate X=[-3.2,-0.4] and South Gate X=[-3.4,-0.22])
            string[] meadowFences = { "MeadowFenceW", "MeadowFenceE", "MeadowFenceE (1)", "MeadowFenceN_W", "MeadowFenceN_E", "MeadowFenceS_W", "MeadowFenceS_E" };
            for (int i = 0; i < meadowFences.Length; i++)
                EnsureRuntimeFenceCollider(meadowFences[i], 0.34f, 1.5f);

            Physics.SyncTransforms();
            MarkNavGridDirty();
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
            colGo.transform.rotation = Quaternion.identity;
            Vector3 ls = go.transform.lossyScale;
            colGo.transform.localScale = new Vector3(
                Mathf.Abs(ls.x) > 0.0001f ? 1f / ls.x : 1f,
                Mathf.Abs(ls.y) > 0.0001f ? 1f / ls.y : 1f,
                Mathf.Abs(ls.z) > 0.0001f ? 1f / ls.z : 1f);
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

        private void UpdateMowerChassisJuice(float dt, Vector3 prevPos, float prevYaw)
        {
            if (bindings == null || bindings.playerMowerVisual == null) return;
            float safeDt = Mathf.Max(dt, 0.0001f);

            // 1. Kart-like turn roll (leans into turns) + acceleration pitch
            float yawRate = Mathf.DeltaAngle(prevYaw, PlayerYawDeg) / safeDt;
            float targetRoll = Mathf.Clamp(-yawRate * 0.032f, -7.5f, 7.5f);
            _mowerRollDeg = Mathf.Lerp(_mowerRollDeg, targetRoll, Mathf.Clamp01(dt * 11f));

            float curSpeed = FlatDist(prevPos, PlayerPos) / safeDt;
            float accel = (curSpeed - _mowerPrevSpeed) / safeDt;
            _mowerPrevSpeed = curSpeed;
            float targetPitch = Mathf.Clamp(-accel * 0.22f + (_mowActiveCutTimer > 0f ? -1.4f : 0f), -4.0f, 3.8f);
            _mowerPitchDeg = Mathf.Lerp(_mowerPitchDeg, targetPitch, Mathf.Clamp01(dt * 9.5f));

            // 2. Cozy engine idle/cut rumble micro-vibration
            float rumbleFreq = _mowActiveCutTimer > 0f ? 46f : (curSpeed > 0.2f ? 34f : 22f);
            _mowerRumblePhase += dt * rumbleFreq;
            if (_mowerRumblePhase > 628.318f) _mowerRumblePhase -= 628.318f;
            float rumbleAmp = _mowActiveCutTimer > 0f ? (0.017f + _mowFlowLevel * 0.008f) : (curSpeed > 0.2f ? 0.010f : 0.005f);
            float rumbleY = Mathf.Abs(Mathf.Sin(_mowerRumblePhase)) * rumbleAmp;
            float rumbleRoll = Mathf.Sin(_mowerRumblePhase * 0.73f) * (_mowActiveCutTimer > 0f ? 1.45f : 0.45f);

            // 3. Elastic squash-and-stretch cut bounce
            float tierScale = 1f + (GetMowerTier() - 1) * 0.09f;
            float sx = tierScale, sy = tierScale, sz = tierScale;
            if (_mowerCutBounce > 0f)
            {
                _mowerCutBounce = Mathf.Max(0f, _mowerCutBounce - dt / 0.11f);
                float pulse = Mathf.Sin(_mowerCutBounce * Mathf.PI) * 0.075f * Mathf.Clamp01(_mowerCutBounceStrength);
                sx *= (1f + pulse);
                sy *= (1f - pulse * 0.65f);
                sz *= (1f + pulse);
            }

            bindings.playerMowerVisual.localScale = new Vector3(sx, sy, sz);
            bindings.playerMowerVisual.localRotation = Quaternion.Euler(_mowerPitchDeg, 0f, _mowerRollDeg + rumbleRoll);
            bindings.playerMowerVisual.localPosition = new Vector3(0f, rumbleY, 0f);
        }

        private void UpdateMowerDiegeticRings(float dt)
        {
            if (bindings == null) return;
            Shader ringShader = null;

            // 1. Front spinning blade cut-zone slash arc (matches exact GetMowerRadiusMeters!)
            if (PlayerInMower && bindings.mowerBladeVisual != null)
            {
                if (_mowerBladeArcRing == null)
                {
                    ringShader = Shader.Find("CozyMow/URP/InteractRing");
                    if (ringShader != null)
                    {
                        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                        go.name = "FX_MowerBladeSlashArc";
                        var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
                        Transform parent = bindings.dynamicEntitiesRoot != null ? bindings.dynamicEntitiesRoot : transform;
                        go.transform.SetParent(parent, false);
                        _mowerBladeArcMat = new Material(ringShader) { renderQueue = 3011 };
                        if (_mowerBladeArcMat.HasProperty("_BgColor")) _mowerBladeArcMat.SetColor("_BgColor", new Color(0.85f, 1.0f, 0.72f, 0.12f));
                        if (_mowerBladeArcMat.HasProperty("_OutlineColor")) _mowerBladeArcMat.SetColor("_OutlineColor", new Color(1f, 1f, 1f, 0f));
                        if (_mowerBladeArcMat.HasProperty("_FillAmount")) _mowerBladeArcMat.SetFloat("_FillAmount", 0.38f);
                        if (_mowerBladeArcMat.HasProperty("_InnerRadius")) _mowerBladeArcMat.SetFloat("_InnerRadius", 0.41f);
                        if (_mowerBladeArcMat.HasProperty("_OuterRadius")) _mowerBladeArcMat.SetFloat("_OuterRadius", 0.485f);
                        var mr = go.GetComponent<MeshRenderer>();
                        mr.sharedMaterial = _mowerBladeArcMat;
                        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        mr.receiveShadows = false;
                        _mowerBladeArcRing = go.transform;
                    }
                }
                if (_mowerBladeArcRing != null)
                {
                    if (!_mowerBladeArcRing.gameObject.activeSelf) _mowerBladeArcRing.gameObject.SetActive(true);
                    Vector3 bPos = bindings.mowerBladeVisual.position;
                    float cutRad = GetMowerRadiusMeters();
                    bool full = IsMowStorageFull;
                    float activeBoost = _mowActiveCutTimer > 0f ? 1f : 0f;
                    _mowerBladeArcRing.position = new Vector3(bPos.x, 0.07f, bPos.z);
                    _mowerBladeArcRing.rotation = Quaternion.Euler(90f, _mowBladeSpinRad * Mathf.Rad2Deg, 0f);
                    _mowerBladeArcRing.localScale = Vector3.one * (cutRad * 2.08f);
                    if (_mowerBladeArcMat != null)
                    {
                        float arcSpan = Mathf.Lerp(0.34f, 0.70f, Mathf.Max(activeBoost * 0.7f, _mowFlowLevel));
                        if (_mowerBladeArcMat.HasProperty("_FillAmount")) _mowerBladeArcMat.SetFloat("_FillAmount", arcSpan);
                        Color arcCol = full
                            ? Color.Lerp(new Color(1.0f, 0.84f, 0.28f, 0.52f), new Color(1.0f, 0.94f, 0.46f, 0.90f), Mathf.Max(activeBoost * 0.7f, _mowFlowLevel))
                            : Color.Lerp(new Color(0.74f, 1.0f, 0.56f, 0.42f), new Color(1.0f, 0.96f, 0.48f, 0.88f), Mathf.Max(activeBoost * 0.65f, _mowFlowLevel));
                        if (_mowerBladeArcMat.HasProperty("_BaseColor")) _mowerBladeArcMat.SetColor("_BaseColor", arcCol);
                        if (_mowerBladeArcMat.HasProperty("_BgColor"))
                            _mowerBladeArcMat.SetColor("_BgColor", new Color(0.86f, 1.0f, 0.76f, 0.14f + activeBoost * 0.14f));
                    }
                }
            }
            else if (_mowerBladeArcRing != null && _mowerBladeArcRing.gameObject.activeSelf)
            {
                _mowerBladeArcRing.gameObject.SetActive(false);
            }

            // 2. Diegetic grass-bin fill ring around mower chassis (subtle while filling, pulsing gold-green when full!)
            bool showBinRing = PlayerInMower && PlayerGrass > 0;
            if (showBinRing)
            {
                if (_mowerBinFillRing == null)
                {
                    if (ringShader == null) ringShader = Shader.Find("CozyMow/URP/InteractRing");
                    if (ringShader != null)
                    {
                        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                        go.name = "FX_MowerBinFillRing";
                        var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
                        Transform parent = bindings.dynamicEntitiesRoot != null ? bindings.dynamicEntitiesRoot : transform;
                        go.transform.SetParent(parent, false);
                        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                        _mowerBinFillMat = new Material(ringShader) { renderQueue = 3010 };
                        if (_mowerBinFillMat.HasProperty("_InnerRadius")) _mowerBinFillMat.SetFloat("_InnerRadius", 0.42f);
                        if (_mowerBinFillMat.HasProperty("_OuterRadius")) _mowerBinFillMat.SetFloat("_OuterRadius", 0.485f);
                        if (_mowerBinFillMat.HasProperty("_OutlineColor")) _mowerBinFillMat.SetColor("_OutlineColor", new Color(0.18f, 0.28f, 0.10f, 0.36f));
                        var mr = go.GetComponent<MeshRenderer>();
                        mr.sharedMaterial = _mowerBinFillMat;
                        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        mr.receiveShadows = false;
                        _mowerBinFillRing = go.transform;
                    }
                }
                if (_mowerBinFillRing != null)
                {
                    if (!_mowerBinFillRing.gameObject.activeSelf) _mowerBinFillRing.gameObject.SetActive(true);
                    float ratio = Mathf.Clamp01(PlayerGrass / (float)Mathf.Max(1, GetMaxGrassBin()));
                    bool full = ratio >= 0.999f;
                    float pulse = full ? (1f + Mathf.Sin(Time.time * 8f) * 0.06f) : 1f;
                    _mowerBinFillRing.position = new Vector3(PlayerPos.x, 0.055f, PlayerPos.z);
                    _mowerBinFillRing.localScale = Vector3.one * (2.35f * pulse);
                    if (_mowerBinFillMat != null)
                    {
                        if (_mowerBinFillMat.HasProperty("_FillAmount")) _mowerBinFillMat.SetFloat("_FillAmount", ratio);
                        Color fillCol = full
                            ? new Color(1.0f, 0.86f, 0.24f, 0.86f)
                            : Color.Lerp(new Color(0.36f, 0.88f, 0.34f, 0.56f), new Color(0.86f, 0.96f, 0.26f, 0.72f), ratio);
                        if (_mowerBinFillMat.HasProperty("_BaseColor")) _mowerBinFillMat.SetColor("_BaseColor", fillCol);
                        if (_mowerBinFillMat.HasProperty("_BgColor")) _mowerBinFillMat.SetColor("_BgColor", new Color(1f, 0.98f, 0.90f, full ? 0.35f : 0.22f));
                    }
                }
            }
            else if (_mowerBinFillRing != null && _mowerBinFillRing.gameObject.activeSelf)
            {
                _mowerBinFillRing.gameObject.SetActive(false);
            }
        }

        private void UpdateMowerBladeRippleVisual(float dt)
        {
            float rad = GetMowerRadiusMeters();
            float swirlStrength = PlayerInMower ? (0.76f + _mowFlowLevel * 0.45f) : 0f;
            Vector3 liveBladePos = (bindings != null && bindings.mowerBladeVisual != null) ? bindings.mowerBladeVisual.position : PlayerPos;

            if (_mowerRipplePhase < 1f)
            {
                _mowerRipplePhase = Mathf.Min(1f, _mowerRipplePhase + dt / 0.28f);
                bindings?.grassSystem?.PushMowerBladeRipple(
                    PlayerInMower ? liveBladePos : _mowerRippleCenter,
                    rad,
                    _mowerRipplePhase,
                    1.05f,
                    swirlStrength,
                    _mowBladeSpinRad);

                if (_mowerRippleRing == null)
                {
                    Shader sh = Shader.Find("CozyMow/URP/InteractRing");
                    if (sh != null)
                    {
                        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                        go.name = "FX_MowerCutRipple";
                        var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
                        Transform parent = bindings?.dynamicEntitiesRoot != null ? bindings.dynamicEntitiesRoot : transform;
                        go.transform.SetParent(parent, false);
                        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                        _mowerRippleMat = new Material(sh) { renderQueue = 3012 };
                        if (_mowerRippleMat.HasProperty("_BgColor")) _mowerRippleMat.SetColor("_BgColor", new Color(1f, 1f, 1f, 0f));
                        if (_mowerRippleMat.HasProperty("_OutlineColor")) _mowerRippleMat.SetColor("_OutlineColor", new Color(0.2f, 0.5f, 0.1f, 0f));
                        if (_mowerRippleMat.HasProperty("_FillAmount")) _mowerRippleMat.SetFloat("_FillAmount", 1f);
                        if (_mowerRippleMat.HasProperty("_InnerRadius")) _mowerRippleMat.SetFloat("_InnerRadius", 0.43f);
                        if (_mowerRippleMat.HasProperty("_OuterRadius")) _mowerRippleMat.SetFloat("_OuterRadius", 0.48f);
                        var mr = go.GetComponent<MeshRenderer>();
                        mr.sharedMaterial = _mowerRippleMat;
                        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        mr.receiveShadows = false;
                        _mowerRippleRing = go.transform;
                    }
                }
                if (_mowerRippleRing != null)
                {
                    if (!_mowerRippleRing.gameObject.activeSelf) _mowerRippleRing.gameObject.SetActive(true);
                    float t = _mowerRipplePhase;
                    float scale = Mathf.Lerp(rad * 1.10f, rad * 2.40f, 1f - (1f - t) * (1f - t));
                    _mowerRippleRing.position = new Vector3(_mowerRippleCenter.x, 0.085f, _mowerRippleCenter.z);
                    _mowerRippleRing.localScale = Vector3.one * scale;
                    if (_mowerRippleMat != null && _mowerRippleMat.HasProperty("_BaseColor"))
                        _mowerRippleMat.SetColor("_BaseColor", new Color(0.84f, 1.00f, 0.52f, (1f - t) * 0.52f));
                }
            }
            else
            {
                if (PlayerInMower && swirlStrength > 0.01f)
                {
                    bindings?.grassSystem?.PushMowerBladeRipple(liveBladePos, rad, 1f, 0f, swirlStrength, _mowBladeSpinRad);
                }
                else
                {
                    bindings?.grassSystem?.PushMowerBladeRipple(Vector3.zero, 0f, 1f, 0f, 0f, 0f);
                }
                if (_mowerRippleRing != null && _mowerRippleRing.gameObject.activeSelf)
                    _mowerRippleRing.gameObject.SetActive(false);
            }
        }

        private void GrantPlayerGrass(int tuftsCut, Vector3 fxPos, bool isNight, out bool critHit)
        {
            if (IsV10Running)
            {
                _v10.OnPlayerHarvest(fxPos, isNight, out critHit);
                return;
            }
            var tier = SSOT.grass_system.tiers[Mathf.Clamp(GrassLv - 1, 0, SSOT.grass_system.tiers.Length - 1)];
            // V9.1 夜露爽期：夜晚割草双倍掉落 + 预埋 Stage 2「夜露祝福」倍率
            float dewMult = RanchGameplayRules.GetNightDewYieldMultiplier(isNight);
            if (isNight) dewMult *= TalentManager.Instance.GetMultiplier(TalentType.NightDewBlessing);

            // 全局天赋「锋利刀锋」：手动割草双倍掉草/幸运币暴击率 (+10%/级)
            float critRate = PlayerInMower ? TalentManager.Instance.GetBonusRate(TalentType.SharpBlade) : 0f;
            critHit = critRate > 0f && UnityEngine.Random.value < critRate;
            float critMult = critHit ? 2.0f : 1.0f;

            _yieldCarry += tuftsCut * tier.player_yield * dewMult * critMult;
            int whole = Mathf.FloorToInt(_yieldCarry + 0.0001f);
            _yieldCarry = Mathf.Max(0f, _yieldCarry - whole);
            int maxBin = GetMaxGrassBin();
            int add = Mathf.Min(whole, Mathf.Max(0, maxBin - PlayerGrass));
            int overflow = Mathf.Max(0, whole - add);
            if (whole > 0) LifetimeMowed += whole;

            if (add > 0)
            {
                PlayerGrass += add;
                if (PlayerInMower)
                    SpawnGrassBundleToMowerBack(fxPos + Vector3.up * 0.25f, add);
                if (isNight || critHit)
                    RanchVfxController.Instance.PlayGrassGoldenSparkle(fxPos, critHit ? 6 : 3);
            }

            // 满箱溢流碎金：继续割草不打断心流，溢出草按低倍率折算碎金（约 0.33~0.5G/草，远低于喂动物加工 5~12.7G/草，保留扩容与喂养动力）
            if (overflow > 0)
            {
                _mowOverflowCarry += overflow;
                int grassPerCoin = (GrassLv >= 3 || isNight) ? 2 : 3;
                if (_mowOverflowCarry >= grassPerCoin)
                {
                    int coinChunks = _mowOverflowCarry / grassPerCoin;
                    _mowOverflowCarry %= grassPerCoin;
                    int overflowGold = coinChunks * (critHit ? 2 : 1);
                    Gold += overflowGold;
                    RecordSale(null, 0, overflowGold);
                    OnCashPickedUp?.Invoke(fxPos + Vector3.up * 0.35f, overflowGold);
                    RanchVfxController.Instance.PlayGrassGoldenSparkle(fxPos, critHit ? 6 : 4);
                    AddPopup(fxPos + Vector3.up * 1.22f, critHit ? $"💵暴击碎金+{overflowGold}G" : $"💵碎金+{overflowGold}G", new Color(1f, 0.88f, 0.26f));
                    OnUiDirty?.Invoke();
                }
            }

            // V9.1 日常割草微反馈 + 锋利刀锋暴击幸运币
            _mowLuckyCounter += tuftsCut;
            if (_mowLuckyCounter >= 6 || critHit)
            {
                if (_mowLuckyCounter >= 6) _mowLuckyCounter -= 6;
                int luckyGold = (GrassLv >= 3 ? 2 : 1) * (isNight ? 2 : 1) * (critHit ? 2 : 1);
                Gold += luckyGold;
                RecordSale(null, 0, luckyGold);
                OnCashPickedUp?.Invoke(fxPos + Vector3.up * 0.3f, luckyGold);
                RanchVfxController.Instance.PlayGrassGoldenSparkle(fxPos, 4);
                AddPopup(fxPos + Vector3.up * 1.15f, critHit ? $"⚡暴击+{luckyGold}G" : (isNight ? $"🌙+{luckyGold}G" : $"+{luckyGold}G"), new Color(1f, 0.90f, 0.30f));
                OnUiDirty?.Invoke();
            }
        }

        private void TriggerFirstMowSurprises(int cutPlotMask, Vector3 fxPos)
        {
            if (cutPlotMask == 0) return;
            for (int p = 0; p < PlotFirstMowClaimed.Length; p++)
            {
                if ((cutPlotMask & (1 << p)) == 0) continue;
                if (PlotFirstMowClaimed[p]) continue;
                PlotFirstMowClaimed[p] = true;
                RanchGameplayRules.GetFirstMowSurpriseReward(p, out int bonusGold, out int bonusGems);
                Gold += bonusGold;
                RecordSale(null, 0, bonusGold);
                if (bonusGems > 0) { Diamonds += bonusGems; DailyDiamonds += bonusGems; }
                OnCashPickedUp?.Invoke(fxPos + Vector3.up * 0.4f, bonusGold);
                if (bonusGems > 0) RanchVfxController.Instance.PlayDiamondBurst(fxPos, 12);
                else RanchVfxController.Instance.PlayStarConfetti(fxPos, 14);
                string msg = bonusGems > 0
                    ? $"🎁 草场{p + 1}开荒彩蛋！+{bonusGold}G +{bonusGems}💎"
                    : $"✨ 草场{p + 1}开荒惊喜！+{bonusGold}G";
                AddPopup(fxPos + Vector3.up * 1.65f, msg, new Color(1f, 0.92f, 0.36f));
                ShowToast(msg);
                SaveAutoNow();
                OnUiDirty?.Invoke();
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
            main.gravityModifier = 2.05f;
            main.maxParticles = 260;

            var sizeOverLife = bindings.grassClippingFx.sizeOverLifetime;
            sizeOverLife.enabled = true;
            var szCurve = new AnimationCurve(
                new Keyframe(0f, 0.72f),
                new Keyframe(0.16f, 1.12f),
                new Keyframe(0.75f, 0.90f),
                new Keyframe(1f, 0f));
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, szCurve);
        }

        private void HandleGrassDamaged(Vector3 pos, Color col, bool wasCut)
        {
            if (bindings?.grassClippingFx == null) return;
            int frame = Time.frameCount;
            if (_mowParticleLastFrame != frame)
            {
                _mowParticleLastFrame = frame;
                _mowParticleFrameCount = 0;
            }
            if (_mowParticleFrameCount >= 22) return;

            EnsureGrassBladeFx();

            // Tangential right-rear discharge chute fountain when player is riding mower
            Vector3 chuteDir;
            if (PlayerInMower)
            {
                float rad = PlayerYawDeg * Mathf.Deg2Rad;
                Vector3 fwd = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
                Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
                chuteDir = (right * 0.80f - fwd * 0.52f).normalized;
            }
            else
            {
                chuteDir = Vector3.zero;
            }

            int emitCount = wasCut ? 4 : 2;
            for (int i = 0; i < emitCount; i++)
            {
                if (_mowParticleFrameCount >= 22) break;
                _mowParticleFrameCount++;

                Vector3 spread = new Vector3(UnityEngine.Random.Range(-1.35f, 1.35f), 0f, UnityEngine.Random.Range(-1.35f, 1.35f));
                Vector3 vel = PlayerInMower
                    ? chuteDir * UnityEngine.Random.Range(2.4f, 4.4f) + spread + Vector3.up * UnityEngine.Random.Range(3.6f, 5.8f)
                    : new Vector3(UnityEngine.Random.Range(-2.0f, 2.0f), UnityEngine.Random.Range(2.6f, 4.6f), UnityEngine.Random.Range(-2.0f, 2.0f));

                Color leafCol = Color.Lerp(col, new Color(0.84f, 1.0f, 0.44f, 1f), UnityEngine.Random.Range(0.08f, 0.32f));
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + new Vector3(UnityEngine.Random.Range(-0.14f, 0.14f), 0.28f, UnityEngine.Random.Range(-0.14f, 0.14f)),
                    velocity = vel,
                    startSize = wasCut ? UnityEngine.Random.Range(0.42f, 0.68f) : UnityEngine.Random.Range(0.28f, 0.44f),
                    startColor = leafCol,
                    startLifetime = UnityEngine.Random.Range(0.42f, 0.62f),
                    rotation3D = new Vector3(UnityEngine.Random.Range(0f, 360f), UnityEngine.Random.Range(0f, 360f), UnityEngine.Random.Range(0f, 360f)),
                    angularVelocity3D = new Vector3(UnityEngine.Random.Range(-420f, 420f), UnityEngine.Random.Range(-520f, 520f), UnityEngine.Random.Range(-420f, 420f))
                };
                bindings.grassClippingFx.Emit(ep, 1);
            }

            if (wasCut && (GrassLv >= 2 || IsNightTime() || _mowFlowLevel > 0.45f))
                RanchVfxController.Instance.PlayGrassGoldenSparkle(pos, (IsNightTime() || _mowFlowLevel > 0.7f) ? 4 : 2);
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

        // ---- Settlement & Offline (V9.1: Zero daily wages deduction!) ----
        public void PerformLightweightSettlement()
        {
            int wages = 0;
            int rev = DailyRevenue;
            int net = rev;
            int npm = RanchGameplayRules.CalculateNetPerMinute(rev, 0, SSOT.time_and_progression.day_total_sec);
            CheckStage2Gate();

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

        // ---- P0/P1 ASMR 割草脆切 + 五声音阶连割升调 + 满载叮咚 + 柔和割草机引擎底噪（全程序合成，零音频包体） ----
        private AudioSource _deliverSfx;
        private AudioSource _mowerHumSource;
        private AudioClip[] _deliverPopClips;
        private AudioClip[] _mowSnipClips;
        private AudioClip _mowCritClip;
        private AudioClip _binFullClip;
        private AudioClip _mowerHumClip;

        private void EnsureDeliverAudioSource()
        {
            if (_deliverSfx == null)
            {
                _deliverSfx = gameObject.AddComponent<AudioSource>();
                _deliverSfx.playOnAwake = false;
                _deliverSfx.spatialBlend = 0f;
            }
        }

        private void PlayMowSnip(int comboIndex)
        {
            try
            {
                EnsureDeliverAudioSource();
                if (_mowSnipClips == null)
                {
                    // 12-note C Major Pentatonic climbing scale for addictive continuous mowing ASMR
                    float[] pentatonic =
                    {
                        523.25f, 587.33f, 659.25f, 783.99f, 880.00f,
                        1046.50f, 1174.66f, 1318.51f, 1567.98f, 1760.00f,
                        2093.00f, 2349.32f
                    };
                    _mowSnipClips = new AudioClip[pentatonic.Length];
                    for (int k = 0; k < pentatonic.Length; k++)
                        _mowSnipClips[k] = MakeSnipClip(pentatonic[k], k);
                }
                int idx = Mathf.Clamp(comboIndex, 0, _mowSnipClips.Length - 1);
                if (comboIndex >= _mowSnipClips.Length)
                {
                    // Keep sparkling softly across the top 4 pentatonic notes at peak Flow
                    idx = _mowSnipClips.Length - 4 + (comboIndex % 4);
                }
                var clip = _mowSnipClips[idx];
                if (clip != null) _deliverSfx.PlayOneShot(clip, Mathf.Lerp(0.32f, 0.44f, _mowFlowLevel));
            }
            catch { }
        }

        private void PlayMowCritChime()
        {
            try
            {
                EnsureDeliverAudioSource();
                if (_mowCritClip == null) _mowCritClip = MakeChimeClip(1318.51f, 1975.53f, 0.14f);
                if (_mowCritClip != null) _deliverSfx.PlayOneShot(_mowCritClip, 0.42f);
            }
            catch { }
        }

        private void PlayBinFullChime()
        {
            try
            {
                EnsureDeliverAudioSource();
                if (_binFullClip == null) _binFullClip = MakeTwoNoteChimeClip(783.99f, 1046.50f, 0.24f);
                if (_binFullClip != null) _deliverSfx.PlayOneShot(_binFullClip, 0.52f);
            }
            catch { }
        }

        private void UpdateMowerHumAudio(float dt)
        {
            try
            {
                bool shouldHum = PlayerInMower && !AnyModalOpen();
                if (shouldHum)
                {
                    if (_mowerHumSource == null)
                    {
                        _mowerHumSource = gameObject.AddComponent<AudioSource>();
                        _mowerHumSource.playOnAwake = false;
                        _mowerHumSource.loop = true;
                        _mowerHumSource.spatialBlend = 0f;
                        _mowerHumSource.volume = 0f;
                        _mowerHumClip = MakeMowerHumClip();
                        _mowerHumSource.clip = _mowerHumClip;
                    }
                    if (!_mowerHumSource.isPlaying) _mowerHumSource.Play();

                    bool activeCut = _mowActiveCutTimer > 0f;
                    float targetVol = activeCut ? (0.11f + _mowFlowLevel * 0.03f) : (IsPlayerStopped ? 0.045f : 0.075f);
                    float targetPitch = activeCut
                        ? (1.14f + _mowFlowLevel * 0.14f)
                        : (IsPlayerStopped ? 0.84f : 1.00f);
                    if (BuffFrenzyLeft > 0f) targetPitch += 0.16f;

                    _mowerHumSource.volume = Mathf.Lerp(_mowerHumSource.volume, targetVol, Mathf.Clamp01(dt * 8f));
                    _mowerHumSource.pitch = Mathf.Lerp(_mowerHumSource.pitch, targetPitch, Mathf.Clamp01(dt * 7f));
                }
                else if (_mowerHumSource != null && _mowerHumSource.isPlaying)
                {
                    _mowerHumSource.volume = Mathf.Lerp(_mowerHumSource.volume, 0f, Mathf.Clamp01(dt * 10f));
                    if (_mowerHumSource.volume < 0.004f) _mowerHumSource.Stop();
                }
            }
            catch { }
        }

        /// <summary>
        /// 22050 Hz ASMR grass snip: bandpass-shaped crisp leaf shear noise + warm pentatonic marimba transient.
        /// </summary>
        private static AudioClip MakeSnipClip(float freq, int stepIndex)
        {
            const int sr = 22050;
            int n = (int)(sr * 0.068f);
            var samples = new float[n];
            uint rng = (uint)(0x9E3779B9u ^ (stepIndex * 2654435761u + 17u));
            float prevNoise = 0f;
            float lpNoise = 0f;
            float sparkleBoost = stepIndex >= 5 ? 0.24f : 0.10f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float attack = Mathf.Clamp01(t / 0.0025f);

                // Fast deterministic xorshift white noise -> high-passed then gently smoothed = crisp "shhk" blade slice!
                rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
                float white = ((rng & 0xFFFF) / 32768f) - 1f;
                float hp = white - prevNoise * 0.72f;
                prevNoise = white;
                lpNoise = lpNoise * 0.42f + hp * 0.58f;
                float noiseEnv = attack * Mathf.Exp(-t * 74f);
                float crispShear = lpNoise * noiseEnv * 0.46f;

                // Soft woody pentatonic pluck for musical streak satisfaction
                float pluckEnv = attack * Mathf.Exp(-t * 48f);
                float body = Mathf.Sin(2f * Mathf.PI * freq * t);
                float overtone = Mathf.Sin(2f * Mathf.PI * (freq * 2.0f) * t) * sparkleBoost;
                float pluck = (body + overtone) * pluckEnv * 0.34f;

                samples[i] = Mathf.Clamp(crispShear + pluck, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create($"MowAsmr_{stepIndex}", n, 1, sr, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip MakeChimeClip(float freqA, float freqB, float durSec)
        {
            const int sr = 22050;
            int n = (int)(sr * durSec);
            var samples = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * 22f);
                float sig = Mathf.Sin(2f * Mathf.PI * freqA * t) * 0.55f
                          + Mathf.Sin(2f * Mathf.PI * freqB * t) * 0.45f;
                samples[i] = sig * env * 0.55f;
            }
            var clip = AudioClip.Create("MowCritChime", n, 1, sr, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip MakeTwoNoteChimeClip(float freq1, float freq2, float durSec)
        {
            const int sr = 22050;
            int n = (int)(sr * durSec);
            int split = (int)(sr * 0.085f);
            var samples = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float s1 = Mathf.Sin(2f * Mathf.PI * freq1 * t) * Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * 24f);
                float s2 = 0f;
                if (i >= split)
                {
                    float t2 = (i - split) / (float)sr;
                    s2 = (Mathf.Sin(2f * Mathf.PI * freq2 * t2) + 0.30f * Mathf.Sin(2f * Mathf.PI * freq2 * 2f * t2))
                         * Mathf.Clamp01(t2 / 0.004f) * Mathf.Exp(-t2 * 16f);
                }
                samples[i] = Mathf.Clamp((s1 * 0.42f + s2 * 0.55f), -0.95f, 0.95f);
            }
            var clip = AudioClip.Create("BinFullChime", n, 1, sr, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip MakeMowerHumClip()
        {
            const int sr = 22050;
            // Exact integer-cycle seamless loop (base 55 Hz warm mower purr, 0.5s = 27.5 -> use 56 Hz * 0.5s = 28 exact cycles!)
            const float baseFreq = 56f;
            int n = sr / 2;
            var samples = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float chug = 0.78f + 0.22f * Mathf.Sin(2f * Mathf.PI * 14f * t);
                float wave = Mathf.Sin(2f * Mathf.PI * baseFreq * t) * 0.55f
                           + Mathf.Sin(2f * Mathf.PI * (baseFreq * 2f) * t) * 0.28f
                           + Mathf.Sin(2f * Mathf.PI * (baseFreq * 3f) * t) * 0.12f;
                samples[i] = wave * chug * 0.42f;
            }
            var clip = AudioClip.Create("MowerCozyHum", n, 1, sr, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void PlayDeliverPop(int landedIndex)
        {
            try
            {
                EnsureDeliverAudioSource();
                if (_deliverPopClips == null)
                {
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
            if (IsV10Running)
            {
                if (V10TryGetGuideTarget(out Vector3 v10Target, out string v10Label, out _))
                {
                    bindings?.cameraFollow?.PeekAt(v10Target, 2f);
                    ShowToast("📍 已定位：" + v10Label);
                }
                return false;
            }
            var q = GetActiveQuest();
            if (q == null) return false;
            if (IsActiveQuestReady()) return ClaimActiveQuest();
            if (q.targetBottomStaffBtn)
            {
                OpenModal(RanchModalType.Staff);
                return false;
            }
            if (q.targetBottomTalentBtn)
            {
                OpenModal(RanchModalType.Talent);
                return false;
            }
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

        /// <summary>
        /// V9.1 统一目标指引（3D 脚底箭头 + 9:16 屏外边缘箭头共用，零 GC）：
        /// 优先引导满草卸货 / 满包上架装车，其次引导当前主线任务目标或已点亮的 Stage 2 传送门。
        /// </summary>
        public bool TryGetPrimaryGuideTarget(out Vector3 targetPos, out string shortLabel, out Color badgeColor)
        {
            if (IsV10Running) return V10TryGetGuideTarget(out targetPos, out shortLabel, out badgeColor);
            // 1. 草箱满载 -> 指向缺草食槽或 P07 装草站台
            if (IsMowStorageFull)
            {
                PenRuntime hungry = FindHungryTroughPen();
                if (hungry != null)
                {
                    targetPos = hungry.troughPos;
                    shortLabel = "去喂草";
                    badgeColor = new Color(0.24f, 0.64f, 0.22f, 0.94f);
                    return true;
                }
                targetPos = GetAnchorPos(bindings?.interactionPads, 6, new Vector3(-6.80f, 0.05f, -2.35f));
                shortLabel = "去卸草";
                badgeColor = new Color(0.24f, 0.64f, 0.22f, 0.94f);
                return true;
            }

            // 2. 产物背包满载 -> 优先批发车（若有匹配需求），否则指向空闲货架或谷仓
            if (GetTotalBagCount() >= GetMaxCargoBag())
            {
                if (IsTruckUnlocked() && TruckState == "ready" && TruckOrder != null)
                {
                    for (int i = 0; i < TruckOrder.lines.Count; i++)
                    {
                        var l = TruckOrder.lines[i];
                        if (l.got < l.req && PlayerBag[(int)l.prod] > 0)
                        {
                            var lp = SSOT.map_layout_portrait_9_16.wholesale_truck_bay.load_pad;
                            targetPos = GetAnchorPos(bindings?.interactionPads, 14, RanchCoords.PxToWorld(lp.cx, lp.cy, 0f));
                            shortLabel = "去装车";
                            badgeColor = new Color(0.14f, 0.48f, 0.72f, 0.94f);
                            return true;
                        }
                    }
                }
                ShelfRuntime openSh = FindOpenShelf(GetShelfCapacity());
                if (openSh != null)
                {
                    targetPos = openSh.pos;
                    shortLabel = "去上架";
                    badgeColor = new Color(0.84f, 0.48f, 0.14f, 0.94f);
                    return true;
                }
                targetPos = GetBarnWarehousePos();
                shortLabel = "存谷仓";
                badgeColor = new Color(0.68f, 0.38f, 0.16f, 0.94f);
                return true;
            }

            // 3. Stage 2 传送门已激活
            if (Stage2Unlocked && bindings != null && bindings.portalStage2 != null)
            {
                targetPos = bindings.portalStage2.position;
                shortLabel = "第2关";
                badgeColor = new Color(0.22f, 0.62f, 0.30f, 0.94f);
                return true;
            }

            // 4. 当前活跃任务目标
            var q = GetActiveQuest();
            if (q != null && !IsActiveQuestReady() && !q.targetBottomStaffBtn && !q.targetBottomTalentBtn && q.targetFn != null)
            {
                targetPos = q.targetFn(this);
                shortLabel = "任务目标";
                badgeColor = new Color(0.86f, 0.48f, 0.12f, 0.94f);
                return true;
            }

            targetPos = Vector3.zero;
            shortLabel = null;
            badgeColor = Color.white;
            return false;
        }

        private void UpdateQuestGuideArrow()
        {
            if (bindings?.questGuideArrow == null) return;
            if (!TryGetPrimaryGuideTarget(out Vector3 tgt, out _, out _))
            {
                bindings.questGuideArrow.gameObject.SetActive(false);
                return;
            }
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
        public void DebugAddGold(int amt)
        {
            if (IsV10Running) { Gold += amt; ShowToast($"测试绿钞 +{amt}"); NotifyUiDirty(); return; }
            FreeExploreUnlocked = true; Gold += amt; ShowToast($"测试绿钞 +{amt}G（全图自由模式）"); RefreshActivePads(); SyncPadVisuals();
        }
        public void DebugAddDiamonds(int amt)
        {
            if (IsV10Running) { Diamonds += amt; ShowToast($"测试钻石 +{amt}💎"); NotifyUiDirty(); return; }
            FreeExploreUnlocked = true; Diamonds += amt; ShowToast($"测试钻石 +{amt}💎"); RefreshActivePads(); SyncPadVisuals();
        }
        public void DebugUnlockAllChapters()
        {
            if (IsV10Running) { _v10.DebugGrantResources(); return; }
            FreeExploreUnlocked = true; ShowToast("⚡ 已开启全图自由模式，所有踩圈已开放！"); RefreshActivePads(); SyncPadVisuals();
        }
        public void DebugToggleDayNight()
        {
            if (IsV10Running) { ShowToast("V10 无旧版日结，请继续经营或使用测试物资"); return; }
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
