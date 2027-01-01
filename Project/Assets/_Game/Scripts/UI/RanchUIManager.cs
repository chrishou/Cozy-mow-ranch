using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

namespace CozyMowRanch
{
    /// <summary>
    /// Multi-resolution adaptive UGUI HUD (1080x1920 Expand + SafeArea) + Bottom-Sheet Drawers +
    /// Right-Side Sudden Event Feed + World-projected 3D status overlays (auto-hidden when any modal is open).
    /// </summary>
    public partial class RanchUIManager : MonoBehaviour
    {
        private RanchGameManager _gm;
        private Font _font;
        private Canvas _canvas;
        private RectTransform _safeAreaRoot;
        private RectTransform _modalSafeRoot;

        // SafeArea tracking (zero GC)
        private Rect _lastSafeArea;
        private int _lastScreenW;
        private int _lastScreenH;

        // ---- 糖果果冻风 HUD（方案二：清新糖果果冻风）----
        private Canvas _canvasHud;
        private JellyPopupHost _popupHost;

        // 顶部微信小游戏安全区布局（右上角 100% 留空避让胶囊位）
        private TMP_Text _txtClock;
        private TMP_Text _txtGold;
        private TMP_Text _txtDiamonds;
        private Image _iconDayNight;

        // 底部满宽四格独立果冻横块（方案 B）
        private GameObject _bottomNavRoot;
        private RectTransform _btnStaffRt;
        private RectTransform _btnTalentRt;
        private GameObject _staffRedDot;
        private GameObject _talentRedDot;
        private Button _btnReserved1;
        private Button _btnReserved2;
        private bool _cStaffRed;
        private bool _cTalentRed;

        // 右下角贴边可折叠抽屉式任务浮签（2026-12-22 1080x2400 红线：折叠 242x97 / 展开 542x97，零 GC 状态机补间）
        private const float QuestDrawerExpandedW = 542f;
        private const float QuestDrawerCollapsedW = 242f;
        private const float QuestDrawerHeight = 97f;
        private const float QuestDrawerOverhangR = 40f; // 右侧隐藏延展量，防止 EaseOutBack 回弹时露出右缝
        private const float QuestDrawerCollapsedX = QuestDrawerExpandedW - QuestDrawerCollapsedW;
        private const float QuestDrawerOpenSec = 0.22f;
        private const float QuestDrawerCloseSec = 0.20f;
        private const float QuestDrawerAutoCloseSec = 5.0f;

        private RectTransform _questDrawerRt;
        private Image _questDrawerBgImg;
        private RectTransform _questEarRt;
        private RectTransform _questIconRt;
        private Image _questIconImg;
        private Image _questChevLeftImg;
        private GameObject _questCheckBadgeGo;
        private TMP_Text _txtQuestEarStatus;
        private GameObject _questExpandedContentGo;
        private TMP_Text _txtQuest;
        private RectTransform _questClaimRt;
        private Image _questClaimBg;
        private TMP_Text _txtQuestClaim;
        private bool _questExpanded;
        private bool _questAnimActive;
        private float _questAnimT;
        private float _questAnimDur;
        private float _questAnimFromX;
        private float _questAnimToX;
        private float _questAutoCloseTimer;
        private float _questPulse;
        private float _btnGuidePulse;
        private static readonly System.Text.StringBuilder _hudSb = new System.Text.StringBuilder(64);

        // 右侧悬浮圆形入口（最多常驻 2 枚：旅游团巴士 + 视角切换；弹窗打开时自动隐藏防止透底）
        private GameObject _rightFloatsRoot;
        private GameObject _busBadgeGo;
        private TMP_Text _txtBusBadge;
        private Image _btnBusBg;

        // Toast（奶白胶囊）
        private GameObject _toastObj;
        private TMP_Text _txtToast;

        // 零 GC 数值缓存（事件驱动：仅变化时写 TMP）
        private int _cDay = -1, _cHour = -1, _cMin = -1, _cGold = -1, _cDiamonds = -1;
        private bool _cNight;
        private bool _cBusBadge;
        private int _cQuestIdx = -2, _cQuestX = -1, _cQuestY = -1, _cQuestGold = -1;
        private bool _cQuestReady, _cQuestDone;
        private string _cToast = "";

        // Collapsible Settings/Debug Drawer（调试功能保留，入口收进设置钮）
        private Text _txtZoomBtn;
        private GameObject _debugDrawer;
        private Button[] _camTierBtns;
        private Text _txtGoal;
        private Text _txtShop;

        // Modal Backdrop & Sheet
        private GameObject _modalBackdrop;
        private RectTransform _modalCard;
        private Text _txtModalTitle;
        private Text _txtModalSub;
        private RectTransform _modalBody;
        private ScrollRect _modalScroll;
        private RanchModalType _builtModalType = RanchModalType.None;
        private string _builtModalArg;

        private float _uiRefreshTimer;

        // Zero-GC Pooled UGUI World Overlay (replaces legacy OnGUI -> eliminates 45-60 SetPass calls & per-frame GC!)
        private RectTransform _worldOverlayRoot;
        private struct PooledBadge
        {
            public GameObject go;
            public RectTransform rt;
            public Image borderImg;
            public Image bgImg;
            public Text label;
            public GameObject barRoot;
            public Image barFill;
        }
        private struct PooledPopup
        {
            public GameObject go;
            public RectTransform rt;
            public Text label;
        }
        private struct PooledEdgeIndicator
        {
            public GameObject go;
            public RectTransform rt;
            public Image bg;
            public Text label;
            public Button btn;
            public string alertUid;
            public Vector3 peekWorldPos;
            public bool hasPeekPos;
        }
        private struct PooledCustBubble
        {
            public GameObject go;
            public RectTransform rt;
            public Image bgImg;
            public Image iconImg;
            public Image badgeBg;
            public Text countText;
        }
        private RectTransform _goldIconRt;
        private float _goldPunchTimer;
        private struct PooledFlyCoin
        {
            public GameObject go;
            public RectTransform rt;
            public Image img;
            public Vector2 startPos;
            public float t;
            public int amount;
            public bool active;
        }
        private PooledFlyCoin[] _flyCoinPool;
        private PooledBadge[] _badgePool;
        private PooledPopup[] _popupPool;
        private PooledEdgeIndicator[] _edgePool;
        private PooledCustBubble[] _custBubblePool;
        private static readonly string[] ProdIconKeys = { "Icon_Hay", "Icon_Egg", "Icon_Cake", "Icon_Wool", "Icon_Sweater", "Icon_Milk", "Icon_Cheese" };

        private void Start()
        {
            _gm = RanchGameManager.Instance;
            if (_gm == null) _gm = FindObjectOfType<RanchGameManager>();
            LoadChineseFont();
            EnsureEventSystem();
            BuildCanvasUI();
            _gm.OnCashPickedUp -= HandleCashPickedUp;
            _gm.OnCashPickedUp += HandleCashPickedUp;
            BuildWorldOverlayPools();
            _popupHost = JellyPopupHost.Create(_gm); // 独立顶层 PopupCanvas（场景根级，Overlay + sortingOrder 100）
            ApplySafeArea(force: true);
            if (_gm != null)
            {
                _gm.OnUiDirty += RefreshModalIfOpen;
                TalentManager.Instance.OnTalentRedDotChanged -= HandleTalentRedDotChanged;
                TalentManager.Instance.OnTalentRedDotChanged += HandleTalentRedDotChanged;
                TalentManager.Instance.ForceRefreshRedDot(_gm.Diamonds);
            }
        }

        private void OnDestroy()
        {
            if (_gm != null) _gm.OnUiDirty -= RefreshModalIfOpen;
            TalentManager.Instance.OnTalentRedDotChanged -= HandleTalentRedDotChanged;
        }

        private void HandleTalentRedDotChanged(bool show)
        {
            _cTalentRed = show;
            if (_talentRedDot != null && _talentRedDot.activeSelf != show)
                _talentRedDot.SetActive(show);
        }

        private void LoadChineseFont()
        {
            try
            {
                _font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "PingFang SC", "SimHei", "Noto Sans CJK SC", "Arial" }, 28);
            }
            catch { _font = null; }
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        private void BuildCanvasUI()
        {
            JellyUITheme.Ensure();

            var cGo = new GameObject("RanchCanvas_UGUI");
            cGo.transform.SetParent(transform, false);
            _canvas = cGo.AddComponent<Canvas>();
            _canvasHud = _canvas;
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

            // 2026-12-22 1080×2400 全量红线基准：Reference Resolution = 1080×2400, Match Width Or Height, Match = 1.0
            // 配合 SafeArea 顶部/底部锚点，在 1080×2400（逻辑 1080×2400）与 1080×1920（逻辑 1350×2400）均零裁切。
            var scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 2400f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1.0f;
            cGo.AddComponent<GraphicRaycaster>();

            RectTransform canvasRoot = cGo.GetComponent<RectTransform>();

            // SafeArea container for all HUD elements
            _safeAreaRoot = CreateEmptyRect(canvasRoot, "SafeAreaRoot", Vector2.zero, Vector2.one);

            // ============ 方案 B · 微信小游戏适配版 HUD ============
            BuildWeChatTopSafeAreaHUD();  // 右上角留空；中上居中货币胶囊；左上日期+成就/设置
            BuildV10OptionBHUD();
            BuildJellyRightFloats();      // 中右侧悬浮圆形入口（≤ 2 枚，避让右上胶囊）
            BuildBottomFourJellyCards();  // 底部满宽四格独立果冻横块（无底条、无物品栏）
            BuildRightEdgeQuestDrawer();  // 右下角贴边可折叠抽屉式任务浮签
            BuildJellyToast();            // 奶白 Toast 胶囊

            // 1b. Collapsible Settings / Debug Drawer（左上设置钮正下方展开，避让右上微信胶囊）
            var dbgRt = CreatePanel(_safeAreaRoot, "DebugDrawer", new Vector2(0.02f, 1f), new Vector2(0.98f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -196f), new Vector2(0f, 192f), new Color(0.14f, 0.10f, 0.06f, 0.95f));
            _debugDrawer = dbgRt.gameObject;
            var dbgV = dbgRt.gameObject.AddComponent<VerticalLayoutGroup>();
            dbgV.padding = new RectOffset(12, 12, 8, 8);
            dbgV.spacing = 6;
            dbgV.childControlWidth = true;
            dbgV.childControlHeight = true;

            var camRow = CreateRow(dbgRt, "CamTierRow", 50f);
            CreatePillText(camRow, "视角档位", new Color(1f, 0.92f, 0.70f), 20, 13, 1.0f);
            _camTierBtns = new Button[3];
            string[] tierNames = { "低 (近景)", "中 (默认)", "高 (广角)" };
            for (int t = 0; t < 3; t++)
            {
                int capturedT = t;
                _camTierBtns[t] = CreateButton(camRow, tierNames[t], new Color(0.36f, 0.28f, 0.20f), Color.white, 19, () =>
                {
                    _gm?.Bindings?.cameraFollow?.SetZoomTier(capturedT);
                    RefreshZoomTierButtons();
                });
            }

            var dbgInfoRow = CreateRow(dbgRt, "DbgInfoRow", 48f);
            _txtGoal = CreatePillText(dbgInfoRow, "完成 0%/75% · 净利 0/1350G/分", new Color(0.66f, 0.96f, 0.72f), 20, 12, 2.2f);
            _txtShop = CreatePillText(dbgInfoRow, "客流 0/8 · 整洁100%", new Color(0.95f, 0.92f, 0.84f), 20, 12, 1.0f);
            var dbgBtnRow = CreateRow(dbgRt, "DbgBtnRow", 54f);
            CreateButton(dbgBtnRow, "存档", new Color(0.20f, 0.52f, 0.70f), Color.white, 20, () => { _debugDrawer.SetActive(false); _gm?.OpenModal(RanchModalType.Save); });
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            CreateButton(dbgBtnRow, "20点日结", new Color(0.55f, 0.40f, 0.22f), Color.white, 20, () => _gm?.DebugToggleDayNight());
            CreateButton(dbgBtnRow, "+1kG", new Color(0.32f, 0.58f, 0.24f), Color.white, 20, () => _gm?.DebugAddGold(1000));
            CreateButton(dbgBtnRow, "+50💎", new Color(0.14f, 0.48f, 0.72f), Color.white, 20, () => _gm?.DebugAddDiamonds(50));
            CreateButton(dbgBtnRow, _gm != null && _gm.IsV10Running ? "物资" : "全开", new Color(0.45f, 0.34f, 0.20f), Color.white, 20, () => _gm?.DebugUnlockAllChapters());
            CreateButton(dbgBtnRow, "重置", new Color(0.58f, 0.24f, 0.20f), Color.white, 20, () => { _debugDrawer.SetActive(false); _gm?.ResetToInitialState(); });
#endif
            _debugDrawer.SetActive(false);

            // Check if QuestDrawer needs to update (idle/active handled inside TickQuestDrawerAnimation)
            // Keep BuildCanvasUI's Toast above DebugDrawer when shown
            if (_toastObj != null) _toastObj.transform.SetAsLastSibling();
            // Ensure DebugDrawer renders on top of HUD elements when expanded
            dbgRt.SetAsLastSibling();

            // 7. Modal Backdrop (Full-screen dim) + SafeArea Modal Container + Scrollable Card（方案二换肤：遮罩 0.5 + 奶白圆角卡）
            var mbRt = CreatePanel(canvasRoot, "ModalBackdrop", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.45f)); // Style2 统一全屏黑遮罩
            _modalBackdrop = mbRt.gameObject;
            var bgClick = _modalBackdrop.AddComponent<Button>();
            bgClick.onClick.AddListener(() => { if (_gm != null && _gm.IsBottomSheetModal()) _gm.CloseModal(); });

            _modalSafeRoot = CreateEmptyRect(mbRt, "ModalSafeRoot", Vector2.zero, Vector2.one);

            _modalCard = CreatePanel(_modalSafeRoot, "ModalCard", new Vector2(0.03f, 0f), new Vector2(0.97f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 18f), new Vector2(0f, 680f), JellyUITheme.CardBg);
            var cardImg = _modalCard.GetComponent<Image>();
            cardImg.sprite = JellyUITheme.Card;
            cardImg.color = Color.white; // 彩色成品卡 art 保持原色
            if (JellyUITheme.Card != null && JellyUITheme.Card.border != Vector4.zero) cardImg.type = Image.Type.Sliced;
            var cardV = _modalCard.gameObject.AddComponent<VerticalLayoutGroup>();
            cardV.padding = new RectOffset(22, 22, 18, 18);
            cardV.spacing = 12;
            cardV.childControlWidth = true;
            cardV.childControlHeight = true;
            cardV.childForceExpandWidth = true;
            cardV.childForceExpandHeight = false;

            var mHead = CreateRow(_modalCard, "ModalHead", 64f);
            _txtModalTitle = CreateText(mHead, "管理", JellyUITheme.TextNavy, 32, TextAnchor.MiddleLeft, bestFit: true, minSize: 18);
            // 红色圆形果冻关闭钮（UI_Btn_Close_Red 彩色 art）
            var modalClose = JellyUGUI.CloseButton(mHead, () => _gm?.CloseModal(), 76f);
            var mcle = modalClose.gameObject.AddComponent<LayoutElement>();
            mcle.preferredWidth = 76f; mcle.preferredHeight = 76f; mcle.flexibleWidth = 0f;

            _txtModalSub = CreateText(_modalCard, "", JellyUITheme.TextGrayBlue, 23, TextAnchor.MiddleLeft, bestFit: true, minSize: 14);
            _txtModalSub.gameObject.GetComponent<LayoutElement>().preferredHeight = 40f;

            // ScrollRect viewport for ModalBody so long modals (Warehouse / Save) never clip on any aspect ratio
            var scrollGo = new GameObject("ModalScrollView", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect), typeof(LayoutElement));
            scrollGo.transform.SetParent(_modalCard, false);
            scrollGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            var scrollLe = scrollGo.GetComponent<LayoutElement>();
            scrollLe.flexibleHeight = 1f;
            scrollLe.minHeight = 260f;

            var contentGo = new GameObject("ModalBody", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            _modalBody = contentGo.GetComponent<RectTransform>();
            _modalBody.anchorMin = new Vector2(0f, 1f);
            _modalBody.anchorMax = new Vector2(1f, 1f);
            _modalBody.pivot = new Vector2(0.5f, 1f);
            _modalBody.anchoredPosition = Vector2.zero;
            _modalBody.sizeDelta = Vector2.zero;

            var bodyV = contentGo.GetComponent<VerticalLayoutGroup>();
            bodyV.spacing = 12;
            bodyV.padding = new RectOffset(0, 0, 2, 6);
            bodyV.childControlWidth = true;
            bodyV.childControlHeight = false;
            bodyV.childForceExpandWidth = true;
            bodyV.childForceExpandHeight = false;

            var csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _modalScroll = scrollGo.GetComponent<ScrollRect>();
            _modalScroll.content = _modalBody;
            _modalScroll.viewport = scrollGo.GetComponent<RectTransform>();
            _modalScroll.horizontal = false;
            _modalScroll.vertical = true;
            _modalScroll.movementType = ScrollRect.MovementType.Clamped;
            _modalScroll.scrollSensitivity = 28f;

            _modalBackdrop.SetActive(false);
        }

        // ==================================================================
        // 方案 B · 微信小游戏适配版 HUD（单 Atlas + 单 TMP 材质，常驻 ≤ 4 Batches）
        // ==================================================================

        /// <summary>
        /// 顶部微信小游戏安全区布局（1080×2400 红线对齐 UI_Redline_01）：
        /// - 右上角 270×120px（x: 790–1060, y: 20–140）100% 留空避让微信/抖音系统胶囊；
        /// - 左上角：日期胶囊 213×80px（UI_HUD_Pill_Cream + UI_Icon_Sun，28px Bold #2C3A2B），正下方奖杯/设置双键（76×76，间距 16px）；
        /// - 中上方居中：货币条 410×80px（UI_HUD_CurrencyBar + DIN-Bold 32px #2B2B2B）。
        /// </summary>
        private void BuildWeChatTopSafeAreaHUD()
        {
            Color colDateText = JellyUITheme.Hex("2C3A2B");
            Color colCurrencyText = JellyUITheme.Hex("2B2B2B");

            // 1. 左上角：日期/时钟胶囊（213×80px）
            var clockRoot = JellyUGUI.Rect(_safeAreaRoot, "ClockCapsule",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -24f), new Vector2(213f, 80f));
            var clockBg = clockRoot.gameObject.AddComponent<Image>();
            clockBg.sprite = JellyUITheme.HudPillCream != null ? JellyUITheme.HudPillCream : JellyUITheme.Card;
            clockBg.color = Color.white;
            if (clockBg.sprite != null && clockBg.sprite.border != Vector4.zero) clockBg.type = Image.Type.Sliced;
            var ch = clockRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
            ch.childAlignment = TextAnchor.MiddleCenter;
            ch.padding = new RectOffset(14, 16, 0, 0);
            ch.spacing = 8f;
            ch.childControlWidth = true;
            ch.childControlHeight = false;
            ch.childForceExpandWidth = false;

            _iconDayNight = JellyUGUI.Icon(clockRoot, "UI_Icon_Sun", Color.white, Vector2.zero, new Vector2(44f, 44f),
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            var cile = _iconDayNight.gameObject.AddComponent<LayoutElement>();
            cile.preferredWidth = 44f; cile.preferredHeight = 44f; cile.flexibleWidth = 0f;

            _txtClock = JellyUGUI.Text(clockRoot, "ClockText", "D1 08:00", colDateText, 28f,
                TextAlignmentOptions.MidlineLeft, autoSize: true, useNumberFont: true);
            _txtClock.fontSizeMin = 20f;
            _txtClock.fontSizeMax = 28f;
            _txtClock.rectTransform.sizeDelta = new Vector2(132f, 48f);
            var cleClock = _txtClock.gameObject.AddComponent<LayoutElement>();
            cleClock.flexibleWidth = 1f; cleClock.preferredHeight = 48f;

            // 2. 左上角时钟正下方：奖杯（76×76 UI_Btn_Sq_Orange）+ 设置（76×76 UI_Btn_Sq_Blue），间距 16px
            var btnRow = JellyUGUI.Rect(_safeAreaRoot, "TopLeftActionRow",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -120f), new Vector2(168f, 76f));
            var blh = btnRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            blh.childAlignment = TextAnchor.MiddleLeft;
            blh.spacing = 16f;
            blh.childControlWidth = false;
            blh.childControlHeight = false;
            blh.childForceExpandWidth = false;

            var achBtn = BuildTopSquareIconButton(btnRow, "Btn_Achievement", JellyUITheme.BtnSqOrange, "UI_Icon_Trophy", OnClickAchievementBtn);
            achBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 76f;

            var setBtn = BuildTopSquareIconButton(btnRow, "Btn_Settings", JellyUITheme.BtnSqBlue, "UI_Icon_Settings", ToggleDebugDrawer);
            setBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 76f;

            // 3. 中上方居中：货币条（410×80px，DIN-Bold 32px #2B2B2B）
            var curBar = JellyUGUI.Rect(_safeAreaRoot, "TopCurrencyCapsule",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -24f), new Vector2(410f, 80f));
            var curBg = curBar.gameObject.AddComponent<Image>();
            curBg.sprite = JellyUITheme.HudCurrencyBar != null ? JellyUITheme.HudCurrencyBar : JellyUITheme.HudPillCream;
            curBg.color = Color.white;
            if (curBg.sprite != null && curBg.sprite.border != Vector4.zero) curBg.type = Image.Type.Sliced;
            var curH = curBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            curH.childAlignment = TextAnchor.MiddleCenter;
            curH.padding = new RectOffset(18, 18, 0, 0);
            curH.spacing = 16f;
            curH.childControlWidth = true;
            curH.childControlHeight = false;
            curH.childForceExpandWidth = false;

            _txtGold = BuildCurrencySlot(curBar, "GoldSlot", "UI_Icon_Cash", colCurrencyText, out _goldIconRt,
                () => _gm?.ShowToast("卖货、做任务或接批发单都能赚钞票哦！"));

            // 绿钞 / 蓝钻中间细竖分割线（对齐 UI_Redline_01 双槽胶囊质感）
            var div = JellyUGUI.Slice(curBar, "Divider", null, new Color(0.76f, 0.84f, 0.78f, 0.85f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2f, 38f), sliced: false);
            div.raycastTarget = false;
            var dle = div.gameObject.AddComponent<LayoutElement>();
            dle.preferredWidth = 2f; dle.preferredHeight = 38f; dle.flexibleWidth = 0f;

            _txtDiamonds = BuildCurrencySlot(curBar, "GemSlot", "UI_Icon_Diamond", colCurrencyText, out _,
                () => _gm?.ClaimFreeDiamondsAd());
        }

        private Button BuildTopSquareIconButton(Transform parent, string name, Sprite bgSprite, string iconName, UnityAction onClick)
        {
            var rt = JellyUGUI.Rect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(76f, 76f));
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = bgSprite != null ? bgSprite : JellyUITheme.BtnOrangeArt;
            bg.color = Color.white;
            if (bg.sprite != null && bg.sprite.border != Vector4.zero) bg.type = Image.Type.Sliced;
            var btn = rt.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            if (onClick != null) btn.onClick.AddListener(onClick);
            rt.gameObject.AddComponent<JellyButtonFeedback>();
            JellyUGUI.Icon(rt, iconName, Color.white, new Vector2(0f, 2f), new Vector2(48f, 48f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            return btn;
        }

        private TMP_Text BuildCurrencySlot(Transform parent, string name, string iconName, Color textColor, out RectTransform iconRt, UnityAction onPlus)
        {
            var slot = JellyUGUI.Rect(parent, name, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(176f, 60f));
            var sle = slot.gameObject.AddComponent<LayoutElement>();
            sle.flexibleWidth = 1f; sle.preferredHeight = 60f;
            var sh = slot.gameObject.AddComponent<HorizontalLayoutGroup>();
            sh.childAlignment = TextAnchor.MiddleCenter;
            sh.spacing = 6f;
            sh.childControlWidth = true;
            sh.childControlHeight = false;
            sh.childForceExpandWidth = false;

            var ic = JellyUGUI.Icon(slot, iconName, Color.white, Vector2.zero, new Vector2(42f, 42f),
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            var ile = ic.gameObject.AddComponent<LayoutElement>();
            ile.preferredWidth = 42f; ile.preferredHeight = 42f; ile.flexibleWidth = 0f;
            iconRt = ic.rectTransform;

            var num = JellyUGUI.Text(slot, "Num", "0", textColor, 32f, TextAlignmentOptions.Center,
                autoSize: true, useNumberFont: true);
            num.fontSizeMin = 20f;
            num.fontSizeMax = 32f;
            num.rectTransform.sizeDelta = new Vector2(76f, 48f);
            var nle = num.gameObject.AddComponent<LayoutElement>();
            nle.flexibleWidth = 1f; nle.minWidth = 52f; nle.preferredHeight = 48f;

            var plusGo = new GameObject("BtnPlus", typeof(RectTransform), typeof(Image), typeof(Button), typeof(JellyButtonFeedback), typeof(LayoutElement));
            plusGo.transform.SetParent(slot, false);
            var plusRt = (RectTransform)plusGo.transform;
            plusRt.sizeDelta = new Vector2(36f, 36f);
            var pImg = plusGo.GetComponent<Image>();
            pImg.sprite = JellyUITheme.Icon("UI_Btn_Plus_Green");
            pImg.color = Color.white;
            pImg.preserveAspect = true;
            var ple = plusGo.GetComponent<LayoutElement>();
            ple.preferredWidth = 36f; ple.preferredHeight = 36f; ple.flexibleWidth = 0f;
            var pBtn = plusGo.GetComponent<Button>();
            pBtn.transition = Selectable.Transition.None;
            if (onPlus != null) pBtn.onClick.AddListener(onPlus);

            return num;
        }

        private void OnClickAchievementBtn()
        {
            if (_gm == null) return;
            if (_gm.HasLastSettlement)
            {
                _gm.OpenModal(RanchModalType.DayDetail);
            }
            else
            {
                var sc = _gm.GetRanchStarCfg();
                _gm.ShowToast($"★{sc.star} {sc.name} · 完成度 {_gm.GetStageCompletionPct()}%");
            }
        }

        private void ToggleDebugDrawer()
        {
            if (_debugDrawer == null) return;
            _debugDrawer.SetActive(!_debugDrawer.activeSelf);
            if (_debugDrawer.activeSelf) RefreshZoomTierButtons();
        }

        /// <summary>
        /// 底部满宽四格独立果冻横块（1080×2400 红线对齐 UI_Redline_01）：
        /// 总宽 1032×130px（左右各留 24px），单块 246×130px，间距 16px，点击 0.92× Q 弹缩放。
        /// </summary>
        private void BuildBottomFourJellyCards()
        {
            var root = JellyUGUI.Rect(_safeAreaRoot, "BottomFourNav",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 24f), new Vector2(-48f, 130f));
            _bottomNavRoot = root.gameObject;

            var h = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter;
            h.spacing = 16f;
            h.padding = new RectOffset(0, 0, 0, 0);
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;

            // 1. 员工（UI_Tab_Orange + UI_Icon_Hat + 34px Bold #5C2E14）
            var staffBtn = BuildBottomCard(root, "Btn_Staff", JellyUITheme.TabOrange, JellyUITheme.BtnOrange,
                "UI_Icon_Hat", "员工", JellyUITheme.Hex("5C2E14"), 34f, true,
                () => _gm?.OpenModal(_gm.IsV10Running ? RanchModalType.V10Canteen : RanchModalType.Staff), out _staffRedDot);
            _btnStaffRt = (RectTransform)staffBtn.transform;

            // 2. 天赋（UI_Tab_Mint + UI_Icon_Sprout + 34px Bold #1E4D33）
            var talentBtn = BuildBottomCard(root, "Btn_Talent", JellyUITheme.TabMint, JellyUITheme.GrassGreen,
                "UI_Icon_Sprout", "天赋", JellyUITheme.Hex("1E4D33"), 34f, true,
                () => _gm?.OpenModal(RanchModalType.Talent), out _talentRedDot);
            _btnTalentRt = (RectTransform)talentBtn.transform;

            // 3. 占位 1（UI_Tab_Locked + UI_Icon_Lock + 30px Bold #5B6B82）
            _btnReserved1 = BuildBottomCard(root, "Btn_Reserved_1", JellyUITheme.TabLocked, JellyUITheme.BtnGrayBlue,
                "UI_Icon_Lock", "敬请期待", JellyUITheme.Hex("5B6B82"), 30f, false, null, out _);

            // 4. 占位 2（UI_Tab_Locked + UI_Icon_Lock + 30px Bold #5B6B82）
            _btnReserved2 = BuildBottomCard(root, "Btn_Reserved_2", JellyUITheme.TabLocked, JellyUITheme.BtnGrayBlue,
                "UI_Icon_Lock", "敬请期待", JellyUITheme.Hex("5B6B82"), 30f, false, null, out _);
        }

        private Button BuildBottomCard(Transform parent, string name, Sprite cardArt, Color fallbackCol,
            string iconName, string label, Color textCol, float fontSize, bool interactable,
            UnityAction onClick, out GameObject redDotGo)
        {
            var rt = JellyUGUI.Rect(parent, name, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var bg = rt.gameObject.AddComponent<Image>();
            if (cardArt != null)
            {
                bg.sprite = cardArt;
                bg.color = Color.white;
                bg.type = Image.Type.Sliced;
            }
            else
            {
                bg.sprite = JellyUITheme.Btn;
                bg.color = fallbackCol;
                bg.type = Image.Type.Sliced;
            }

            var btn = rt.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.interactable = interactable;
            if (onClick != null) btn.onClick.AddListener(onClick);
            if (interactable) rt.gameObject.AddComponent<JellyButtonFeedback>();

            var inner = JellyUGUI.FullRect(rt, "Inner");
            var h = inner.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter;
            h.spacing = 8f;
            h.padding = new RectOffset(10, 10, 0, 6);
            h.childControlWidth = true;
            h.childControlHeight = false;
            h.childForceExpandWidth = false;

            float icSize = interactable ? 64f : 46f;
            var ic = JellyUGUI.Icon(inner, iconName, Color.white, Vector2.zero, new Vector2(icSize, icSize),
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            var ile = ic.gameObject.AddComponent<LayoutElement>();
            ile.preferredWidth = icSize; ile.preferredHeight = icSize; ile.flexibleWidth = 0f;

            var txt = JellyUGUI.Text(inner, "Label", label, textCol, fontSize, TextAlignmentOptions.MidlineLeft,
                outlined: false, autoSize: true);
            txt.fontSizeMin = 20f;
            txt.fontSizeMax = fontSize;
            txt.rectTransform.sizeDelta = new Vector2(132f, 52f);
            var tle = txt.gameObject.AddComponent<LayoutElement>();
            tle.flexibleWidth = 0f;

            // 可升级小红点（仅启用位挂点）
            redDotGo = null;
            if (interactable)
            {
                var dotImg = JellyUGUI.Slice(rt, "RedDot", JellyUITheme.DotRed, Color.white,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                    new Vector2(-14f, -14f), new Vector2(28f, 28f), sliced: false);
                dotImg.raycastTarget = false;
                dotImg.preserveAspect = true;
                redDotGo = dotImg.gameObject;
                redDotGo.SetActive(false);
            }

            return btn;
        }

        /// <summary>供后续版本扩展底部预留槽位（index: 1 或 2）。</summary>
        public void ConfigureReservedBottomSlot(int index, string label, string iconName, Action onClick, bool interactable = true)
        {
            var btn = index == 1 ? _btnReserved1 : (index == 2 ? _btnReserved2 : null);
            if (btn == null) return;
            btn.interactable = interactable;
            btn.onClick.RemoveAllListeners();
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            var txt = btn.GetComponentInChildren<TMP_Text>();
            if (txt != null && label != null) txt.SetText(label);
            var inner = btn.transform.Find("Inner");
            if (inner != null && !string.IsNullOrEmpty(iconName))
            {
                var sp = JellyUITheme.Icon(iconName);
                var img = inner.GetComponentInChildren<Image>();
                if (img != null && sp != null) img.sprite = sp;
            }
        }

        /// <summary>
        /// 右下角贴边可折叠抽屉式任务浮签（1080×2400 红线对齐 UI_Redline_01 / UI_Redline_02）：
        /// - 位于底部 4 块上方保留 20px 呼吸间距（y = 24 + 130 + 20 = 174px）；
        /// - 折叠态 242×97px：UI_Quest_Tab_Collapsed + UI_Icon_ArrowL + UI_Icon_MedalCheck + 30px Bold #2C3A2B；
        /// - 展开态 542×97px：UI_Quest_Drawer_Expanded + 目标 28px #333A42 + UI_Btn_Reward_Orange (DIN-Bold 30px #FFFFFF) + UI_Icon_ArrowR；
        /// - 0.22s EaseOutBack 展开 / 0.20s EaseInOutCubic 收起（纯 anchoredPosition.x 零 GC）。
        /// </summary>
        private void BuildRightEdgeQuestDrawer()
        {
            var drawer = JellyUGUI.Rect(_safeAreaRoot, "QuestDrawer",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(QuestDrawerCollapsedX, 174f),
                new Vector2(QuestDrawerExpandedW, QuestDrawerHeight));
            _questDrawerRt = drawer;

            // 底板（右侧额外延展 QuestDrawerOverhangR=40px 避开 EaseOutBack 回弹露缝）
            var bgSprite = JellyUITheme.QuestTabCollapsed != null ? JellyUITheme.QuestTabCollapsed : JellyUITheme.Card;
            var bgImg = JellyUGUI.Slice(drawer, "Bg", bgSprite,
                Color.white, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, sliced: true);
            bgImg.rectTransform.offsetMin = Vector2.zero;
            bgImg.rectTransform.offsetMax = new Vector2(QuestDrawerOverhangR, 0f);
            bgImg.raycastTarget = true;
            _questDrawerBgImg = bgImg;

            // 整个抽屉点击区（收起态点击展开；展开态点击目标定位/领奖）
            var drawerBtn = drawer.gameObject.AddComponent<Button>();
            drawerBtn.targetGraphic = bgImg;
            drawerBtn.transition = Selectable.Transition.None;
            drawerBtn.onClick.AddListener(OnClickQuestDrawerBody);

            // 左端常显小耳朵区域（242×97px）
            var ear = JellyUGUI.Rect(drawer, "Ear",
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(QuestDrawerCollapsedW, 0f));
            _questEarRt = ear;

            _questChevLeftImg = JellyUGUI.Icon(ear, "UI_Icon_ArrowL", Color.white,
                new Vector2(28f, 0f), new Vector2(26f, 26f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f));

            _questIconImg = JellyUGUI.Icon(ear, "UI_Icon_MedalCheck", Color.white,
                new Vector2(78f, 0f), new Vector2(54f, 54f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f));
            _questIconRt = _questIconImg.rectTransform;

            // 保留兼容节点（官方 UI_Icon_MedalCheck 已自带绿勾角标）
            _questCheckBadgeGo = new GameObject("CheckAnchor", typeof(RectTransform));
            _questCheckBadgeGo.transform.SetParent(_questIconRt, false);
            _questCheckBadgeGo.SetActive(false);

            _txtQuestEarStatus = JellyUGUI.Text(ear, "EarStatus", "0/0", JellyUITheme.Hex("2C3A2B"), 30f,
                TextAlignmentOptions.MidlineLeft, autoSize: true);
            _txtQuestEarStatus.fontSizeMin = 20f;
            _txtQuestEarStatus.fontSizeMax = 30f;
            var esrt = _txtQuestEarStatus.rectTransform;
            esrt.anchorMin = new Vector2(0f, 0f); esrt.anchorMax = new Vector2(1f, 1f);
            esrt.offsetMin = new Vector2(114f, 0f); esrt.offsetMax = new Vector2(-10f, 0f);

            // 展开态单行完整区（542×97px，收起时隐藏）
            var exp = JellyUGUI.Rect(drawer, "ExpandedContent",
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            exp.offsetMin = new Vector2(84f, 0f);
            exp.offsetMax = new Vector2(-12f, 0f);
            _questExpandedContentGo = exp.gameObject;

            var eh = exp.gameObject.AddComponent<HorizontalLayoutGroup>();
            eh.childAlignment = TextAnchor.MiddleCenter;
            eh.spacing = 10f;
            eh.padding = new RectOffset(4, 4, 0, 0);
            eh.childControlWidth = true;
            eh.childControlHeight = false;
            eh.childForceExpandWidth = false;

            _txtQuest = JellyUGUI.Text(exp, "QuestText", "", JellyUITheme.Hex("2B3540"), 26f,
                TextAlignmentOptions.MidlineLeft, style: FontStyles.Bold, autoSize: true);
            _txtQuest.fontSizeMin = 18f;
            _txtQuest.fontSizeMax = 26f;
            _txtQuest.rectTransform.sizeDelta = new Vector2(240f, 52f);
            var qle = _txtQuest.gameObject.AddComponent<LayoutElement>();
            qle.flexibleWidth = 1f;
            qle.minWidth = 180f;

            // 亮橙色奖励胶囊（UI_Btn_Reward_Orange + UI_UI_Icon_Cash + DIN-Bold 30px #FFFFFF 暖棕描边）
            var claimRt = JellyUGUI.Rect(exp, "BtnRewardPill", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(142f, 60f));
            var cle = claimRt.gameObject.AddComponent<LayoutElement>();
            cle.preferredWidth = 142f; cle.minWidth = 136f; cle.preferredHeight = 60f; cle.flexibleWidth = 0f;
            _questClaimBg = claimRt.gameObject.AddComponent<Image>();
            _questClaimBg.sprite = JellyUITheme.BtnRewardOrange != null ? JellyUITheme.BtnRewardOrange : JellyUITheme.BtnOrangeArt;
            _questClaimBg.color = Color.white;
            if (_questClaimBg.sprite != null && _questClaimBg.sprite.border != Vector4.zero) _questClaimBg.type = Image.Type.Sliced;
            var claimBtn = claimRt.gameObject.AddComponent<Button>();
            claimBtn.transition = Selectable.Transition.None;
            claimBtn.onClick.AddListener(OnClickQuestRewardPill);
            claimRt.gameObject.AddComponent<JellyButtonFeedback>();
            var cInner = JellyUGUI.FullRect(claimRt, "Inner");
            var cHl = cInner.gameObject.AddComponent<HorizontalLayoutGroup>();
            cHl.childAlignment = TextAnchor.MiddleCenter;
            cHl.spacing = 4f;
            cHl.padding = new RectOffset(8, 8, 0, 4);
            cHl.childControlWidth = true; cHl.childControlHeight = false; cHl.childForceExpandWidth = false;
            var cIc = JellyUGUI.Icon(cInner, "UI_Icon_Cash", Color.white, Vector2.zero, new Vector2(32f, 32f),
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            var cIle = cIc.gameObject.AddComponent<LayoutElement>();
            cIle.preferredWidth = 32f; cIle.preferredHeight = 32f; cIle.flexibleWidth = 0f;
            _txtQuestClaim = JellyUGUI.Text(cInner, "Label", "+60", Color.white, 30f, TextAlignmentOptions.Center,
                outlined: true, autoSize: true, useNumberFont: true,
                customMat: JellyUITheme.OrangeNumberOutlinedMaterial);
            _txtQuestClaim.fontSizeMin = 20f; _txtQuestClaim.fontSizeMax = 30f;
            _txtQuestClaim.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0f;
            _questClaimRt = claimRt;

            // 最右侧 > 收起箭头（UI_Icon_ArrowR，34×34）
            var closeGo = new GameObject("BtnCollapse", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            closeGo.transform.SetParent(exp, false);
            var closeRt = (RectTransform)closeGo.transform;
            closeRt.sizeDelta = new Vector2(34f, 34f);
            var clImg = closeGo.GetComponent<Image>();
            clImg.sprite = JellyUITheme.Icon("UI_Icon_ArrowR");
            clImg.color = Color.white;
            clImg.preserveAspect = true;
            var clLe = closeGo.GetComponent<LayoutElement>();
            clLe.preferredWidth = 34f; clLe.preferredHeight = 34f; clLe.flexibleWidth = 0f;
            var clBtn = closeGo.GetComponent<Button>();
            clBtn.transition = Selectable.Transition.None;
            clBtn.onClick.AddListener(CollapseQuestDrawer);

            _questExpandedContentGo.SetActive(false);
        }

        private void OnClickQuestDrawerBody()
        {
            if (!_questExpanded)
            {
                ExpandQuestDrawer();
                return;
            }
            _questAutoCloseTimer = QuestDrawerAutoCloseSec;
            if (_gm != null)
            {
                if (_gm.IsActiveQuestReady())
                    _gm.ClaimActiveQuest();
                else
                    _gm.ClickQuestCard();
            }
        }

        private void OnClickQuestRewardPill()
        {
            _questAutoCloseTimer = QuestDrawerAutoCloseSec;
            if (_gm == null) return;
            if (_gm.IsActiveQuestReady())
            {
                _gm.ClaimActiveQuest();
            }
            else if (!_questExpanded)
            {
                ExpandQuestDrawer();
            }
            else
            {
                _gm.ClickQuestCard();
            }
        }

        private void ExpandQuestDrawer()
        {
            if (_questExpanded && !_questAnimActive) return;
            _questExpanded = true;
            _questAutoCloseTimer = QuestDrawerAutoCloseSec;
            if (_questDrawerBgImg != null && JellyUITheme.QuestDrawerExpanded != null)
                _questDrawerBgImg.sprite = JellyUITheme.QuestDrawerExpanded;
            if (_questExpandedContentGo != null) _questExpandedContentGo.SetActive(true);
            if (_questChevLeftImg != null) _questChevLeftImg.gameObject.SetActive(false);
            if (_txtQuestEarStatus != null) _txtQuestEarStatus.gameObject.SetActive(false);
            if (_questIconRt != null) _questIconRt.anchoredPosition = new Vector2(46f, 0f);
            StartQuestDrawerAnim(0f, QuestDrawerOpenSec);
        }

        private void CollapseQuestDrawer()
        {
            if (!_questExpanded && !_questAnimActive) return;
            _questExpanded = false;
            _questAutoCloseTimer = 0f;
            if (_questDrawerBgImg != null && JellyUITheme.QuestTabCollapsed != null)
                _questDrawerBgImg.sprite = JellyUITheme.QuestTabCollapsed;
            if (_questChevLeftImg != null) _questChevLeftImg.gameObject.SetActive(true);
            if (_txtQuestEarStatus != null) _txtQuestEarStatus.gameObject.SetActive(true);
            if (_questIconRt != null) _questIconRt.anchoredPosition = new Vector2(78f, 0f);
            StartQuestDrawerAnim(QuestDrawerCollapsedX, QuestDrawerCloseSec);
        }

        private void StartQuestDrawerAnim(float toX, float duration)
        {
            if (_questDrawerRt == null) return;
            _questAnimActive = true;
            _questAnimT = 0f;
            _questAnimDur = Mathf.Max(0.01f, duration);
            _questAnimFromX = _questDrawerRt.anchoredPosition.x;
            _questAnimToX = toX;
        }

        private void TickQuestDrawerAnimation(float dt)
        {
            if (_questDrawerRt == null) return;

            // 展开状态下：点击抽屉外任意空白处平滑缩回（仅用 Legacy UnityEngine.Input）
            if (_questExpanded && Input.GetMouseButtonDown(0))
            {
                if (!RectTransformUtility.RectangleContainsScreenPoint(_questDrawerRt, Input.mousePosition, null))
                    CollapseQuestDrawer();
            }

            // 展开后无操作 5s 自动缩回
            if (_questExpanded && !_questAnimActive)
            {
                _questAutoCloseTimer -= dt;
                if (_questAutoCloseTimer <= 0f)
                    CollapseQuestDrawer();
            }

            // 零 GC 纯值补间（展开：0.22s EaseOutBack 轻回弹；收起：0.20s EaseInOutCubic）
            if (_questAnimActive)
            {
                _questAnimT += dt;
                float k = Mathf.Clamp01(_questAnimT / _questAnimDur);
                float eased;
                if (_questExpanded)
                {
                    const float c1 = 1.15f;
                    const float c3 = c1 + 1f;
                    float m = k - 1f;
                    eased = 1f + c3 * m * m * m + c1 * m * m;
                }
                else
                {
                    eased = k < 0.5f ? 4f * k * k * k : 1f - Mathf.Pow(-2f * k + 2f, 3f) * 0.5f;
                }
                var ap = _questDrawerRt.anchoredPosition;
                ap.x = Mathf.LerpUnclamped(_questAnimFromX, _questAnimToX, eased);
                _questDrawerRt.anchoredPosition = ap;
                if (k >= 1f)
                {
                    ap.x = _questAnimToX;
                    _questDrawerRt.anchoredPosition = ap;
                    _questAnimActive = false;
                    if (!_questExpanded && _questExpandedContentGo != null)
                        _questExpandedContentGo.SetActive(false);
                }
            }

            // 任务可领取时轻微呼吸缩放提醒
            if (_cQuestReady && !_cQuestDone)
            {
                _questPulse += dt * 4.2f;
                float s = 1f + 0.045f * Mathf.Sin(_questPulse);
                if (!_questExpanded && _questEarRt != null)
                    _questEarRt.localScale = new Vector3(s, s, 1f);
                else if (_questEarRt != null)
                    _questEarRt.localScale = Vector3.one;
                if (_questExpanded && _questClaimRt != null)
                    _questClaimRt.localScale = new Vector3(s, s, 1f);
                else if (_questClaimRt != null)
                    _questClaimRt.localScale = Vector3.one;
            }
            else
            {
                if (_questEarRt != null && _questEarRt.localScale != Vector3.one) _questEarRt.localScale = Vector3.one;
                if (_questClaimRt != null && _questClaimRt.localScale != Vector3.one) _questClaimRt.localScale = Vector3.one;
            }

            // 章节任务指向底部「员工 / 天赋」按钮时轻呼吸提醒
            var activeQ = _gm != null ? _gm.GetActiveQuest() : null;
            bool guideStaff = activeQ != null && activeQ.targetBottomStaffBtn && !_cQuestReady;
            bool guideTalent = activeQ != null && activeQ.targetBottomTalentBtn && !_cQuestReady;
            if (guideStaff || guideTalent)
            {
                _btnGuidePulse += dt * 5.0f;
                float gs = 1f + 0.055f * Mathf.Sin(_btnGuidePulse);
                if (_btnStaffRt != null) _btnStaffRt.localScale = guideStaff ? new Vector3(gs, gs, 1f) : Vector3.one;
                if (_btnTalentRt != null) _btnTalentRt.localScale = guideTalent ? new Vector3(gs, gs, 1f) : Vector3.one;
            }
            else
            {
                if (_btnStaffRt != null && _btnStaffRt.localScale != Vector3.one) _btnStaffRt.localScale = Vector3.one;
                if (_btnTalentRt != null && _btnTalentRt.localScale != Vector3.one) _btnTalentRt.localScale = Vector3.one;
            }
        }

        /// <summary>右侧悬浮圆形入口（最多常驻 2 枚）：Style2_SideIconButton 统一圆角果冻底板——
        /// 橙色旅游团巴士（x2 角标）+ 蓝色视角切换相机。</summary>
        private void BuildJellyRightFloats()
        {
            var floatRoot = JellyUGUI.FullRect(_safeAreaRoot, "RightFloatsRoot");
            _rightFloatsRoot = floatRoot.gameObject;

            // V10 移除旅游巴士与南侧街道拉客，只保留视角切换。
            var camBtn = UIStyle2Factory.SideIconButton(floatRoot, "FloatCam", "Icon_Camera",
                UIStyle2Factory.BtnSkin.Blue,
                () => { _gm?.Bindings?.cameraFollow?.CycleZoom(); RefreshZoomTierButtons(); },
                88f);
            var crt = (RectTransform)camBtn.transform;
            crt.anchorMin = new Vector2(1f, 0.50f); crt.anchorMax = new Vector2(1f, 0.50f);
            crt.pivot = new Vector2(1f, 0.5f);
            crt.anchoredPosition = new Vector2(-24f, 0f);
        }

        /// <summary>奶白 Toast 胶囊（居中上方，避开顶部货币栏与微信胶囊）。</summary>
        private void BuildJellyToast()
        {
            var t = JellyUGUI.Rect(_safeAreaRoot, "ToastPill",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -120f), new Vector2(560f, 64f));
            var bg = t.gameObject.AddComponent<Image>();
            bg.sprite = JellyUITheme.Card;
            bg.color = Color.white;
            if (JellyUITheme.Card != null && JellyUITheme.Card.border != Vector4.zero) bg.type = Image.Type.Sliced;
            t.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;
            var h = t.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter;
            h.padding = new RectOffset(24, 24, 0, 0);
            h.childControlWidth = true;
            h.childControlHeight = false;
            h.childForceExpandWidth = false;
            var csf = t.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            _txtToast = JellyUGUI.Text(t, "ToastText", "", JellyUITheme.TextBrown, 26f, TextAlignmentOptions.Center);
            _txtToast.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0f;
            _toastObj = t.gameObject;
            _toastObj.SetActive(false);
        }

        private void ApplySafeArea(bool force = false)
        {
            if (_safeAreaRoot == null) return;
            Rect sa = Screen.safeArea;
            int sw = Mathf.Max(1, Screen.width);
            int sh = Mathf.Max(1, Screen.height);
            if (!force && sw == _lastScreenW && sh == _lastScreenH && sa == _lastSafeArea) return;

            _lastScreenW = sw;
            _lastScreenH = sh;
            _lastSafeArea = sa;

            Vector2 minAnchor = new Vector2(sa.x / sw, sa.y / sh);
            Vector2 maxAnchor = new Vector2((sa.x + sa.width) / sw, (sa.y + sa.height) / sh);

            // 注意：编辑器里不再模拟假刘海边距（验收要求无刘海屏顶栏距顶 24–32px）。
            // 真机有刘海时 Screen.safeArea 会返回真实内嵌，此处直接使用即可。

            // Clamp defensively in case platform returns invalid safeArea during startup
            minAnchor.x = Mathf.Clamp(minAnchor.x, 0f, 0.25f);
            minAnchor.y = Mathf.Clamp(minAnchor.y, 0f, 0.20f);
            maxAnchor.x = Mathf.Clamp(maxAnchor.x, 0.75f, 1f);
            maxAnchor.y = Mathf.Clamp(maxAnchor.y, 0.80f, 1f);

            _safeAreaRoot.anchorMin = minAnchor;
            _safeAreaRoot.anchorMax = maxAnchor;
            _safeAreaRoot.offsetMin = Vector2.zero;
            _safeAreaRoot.offsetMax = Vector2.zero;

            if (_modalSafeRoot != null)
            {
                _modalSafeRoot.anchorMin = minAnchor;
                _modalSafeRoot.anchorMax = maxAnchor;
                _modalSafeRoot.offsetMin = Vector2.zero;
                _modalSafeRoot.offsetMax = Vector2.zero;
            }

            // Re-layout modal width anchors if a modal is currently open and orientation/aspect changed
            if (_gm != null && _gm.AnyModalOpen())
            {
                UpdateModalCardGeometry(_gm.IsBottomSheetModal());
            }
        }

        private void UpdateModalCardGeometry(bool isSheet)
        {
            if (_modalCard == null) return;
            float aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            // On wide tablets/landscape (> 0.65), keep modal comfortably centered; on portrait phones, stretch 3%..97%
            float sideMargin = aspect > 0.65f ? 0.14f : 0.03f;

            if (isSheet)
            {
                _modalCard.anchorMin = new Vector2(sideMargin, 0f);
                _modalCard.anchorMax = new Vector2(1f - sideMargin, 0f);
                _modalCard.pivot = new Vector2(0.5f, 0f);
                _modalCard.anchoredPosition = new Vector2(0f, 18f);
                _modalCard.sizeDelta = new Vector2(0f, 680f);
            }
            else
            {
                _modalCard.anchorMin = new Vector2(sideMargin, 0.5f);
                _modalCard.anchorMax = new Vector2(1f - sideMargin, 0.5f);
                _modalCard.pivot = new Vector2(0.5f, 0.5f);
                _modalCard.anchoredPosition = Vector2.zero;
                _modalCard.sizeDelta = new Vector2(0f, 760f);
            }
        }

        private void Update()
        {
            ApplySafeArea(force: false);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // F8 只读导出当前运行时布局（AGENTS.md 铁律：绝不修改/重建节点；供用户调好后把 Console 输出贴回，回填为代码新基准）
            if (Input.GetKeyDown(KeyCode.F8)) DumpUILayout();
#endif

            if (_gm == null || _gm.SSOT == null) return;
            TickQuestDrawerAnimation(Time.unscaledDeltaTime);

            _uiRefreshTimer -= Time.deltaTime;
            if (_uiRefreshTimer > 0f) return;
            _uiRefreshTimer = 0.15f;

            UpdateHudTexts();
            UpdateQuestCardUI();
            UpdateModalVisibility();
            TickV10ModalRefresh();
            if (_popupHost != null) _popupHost.Tick();
        }

        private void RefreshZoomTierButtons()
        {
            var cf = _gm?.Bindings?.cameraFollow;
            if (cf == null) return;
            if (_txtZoomBtn != null) _txtZoomBtn.text = "视·" + cf.GetZoomTierLabel();
            if (_camTierBtns != null)
            {
                for (int i = 0; i < _camTierBtns.Length; i++)
                {
                    if (_camTierBtns[i] == null) continue;
                    var img = _camTierBtns[i].GetComponent<Image>();
                    if (img != null) img.color = (i == cf.ZoomTier) ? new Color(0.26f, 0.62f, 0.26f) : new Color(0.36f, 0.28f, 0.20f);
                }
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>F8：把 HUD + 弹窗全部节点的当前布局值导出到 Console（只读，绝不修改任何节点）。
        /// 配合 AGENTS.md 铁律的工作流：Play 模式手动调到满意 → 按 F8 → 复制 Console 输出贴回 → 回填为代码新基准。</summary>
        void DumpUILayout()
        {
            Debug.Log("[LayoutDump] ==== HUD Canvas ====");
            if (_canvas != null) DumpNode((RectTransform)_canvas.transform, 0);
            Debug.Log("[LayoutDump] ==== Popup Canvas ====");
            if (_popupHost != null) DumpNode((RectTransform)_popupHost.transform, 0);
            Debug.Log("[LayoutDump] ==== 复制以上全部行发回即完成基准回填 ====");
        }

        static void DumpNode(RectTransform rt, int depth)
        {
            if (rt == null || depth > 14) return;
            var sb = new System.Text.StringBuilder(256);
            sb.Append("[LayoutDump] ");
            for (int i = 0; i < depth; i++) sb.Append("· ");
            sb.Append(rt.name)
              .Append(" | a=(").Append(FF(rt.anchorMin.x)).Append(',').Append(FF(rt.anchorMin.y))
              .Append(")-(").Append(FF(rt.anchorMax.x)).Append(',').Append(FF(rt.anchorMax.y))
              .Append(") p=(").Append(FF(rt.pivot.x)).Append(',').Append(FF(rt.pivot.y))
              .Append(") pos=(").Append(FF(rt.anchoredPosition.x)).Append(',').Append(FF(rt.anchoredPosition.y))
              .Append(") size=(").Append(FF(rt.sizeDelta.x)).Append(',').Append(FF(rt.sizeDelta.y))
              .Append(") offMin=(").Append(FF(rt.offsetMin.x)).Append(',').Append(FF(rt.offsetMin.y))
              .Append(") offMax=(").Append(FF(rt.offsetMax.x)).Append(',').Append(FF(rt.offsetMax.y)).Append(')');
            var le = rt.GetComponent<LayoutElement>();
            if (le != null)
                sb.Append(" | LE: pref=(").Append(FF(le.preferredWidth)).Append(',').Append(FF(le.preferredHeight))
                  .Append(") flex=(").Append(FF(le.flexibleWidth)).Append(',').Append(FF(le.flexibleHeight)).Append(')');
            var img = rt.GetComponent<Image>();
            if (img != null && img.sprite != null)
                sb.Append(" | Img:").Append(img.sprite.name).Append('/').Append(img.type).Append('/').Append(img.color);
            var tmp = rt.GetComponent<TMP_Text>();
            if (tmp != null)
                sb.Append(" | TMP:").Append(FF(tmp.fontSize)).Append('/').Append(tmp.alignment)
                  .Append(" \"").Append(tmp.text).Append('"');
            Debug.Log(sb.ToString());
            for (int i = 0; i < rt.childCount; i++)
                DumpNode(rt.GetChild(i) as RectTransform, depth + 1);
        }

        static string FF(float v) => v.ToString("0.##");
#endif

        private void UpdateHudTexts()
        {
            UpdateV10OptionBHUD();
            // ---- 顶部状态栏（零 GC：StringBuilder + 变化才写 TMP）----
            bool night = _gm.IsNightTime();
            if (night != _cNight)
            {
                _cNight = night;
                if (_iconDayNight != null)
                    _iconDayNight.sprite = JellyUITheme.Icon(night ? "Icon_Moon" : "Icon_Sun");
            }
            _gm.GetClockHourMin(out int hr, out int mn);
            JellyUGUI.SetClock(_txtClock, ref _cDay, ref _cHour, ref _cMin, _gm.DayCount, hr, mn);
            JellyUGUI.SetInt(_txtGold, ref _cGold, _gm.Gold);
            JellyUGUI.SetInt(_txtDiamonds, ref _cDiamonds, _gm.Diamonds);
            if (_txtZoomBtn != null && _gm.Bindings?.cameraFollow != null)
                _txtZoomBtn.text = "视·" + _gm.Bindings.cameraFollow.GetZoomTierLabel();

            // ---- Debug Drawer 信息（低频调试文本，保留 legacy）----
            int comp = _gm.GetStageCompletionPct();
            int minComp = Mathf.RoundToInt(_gm.SSOT.time_and_progression.stage2_gate.min_completion_ratio * 100f);
            int minNetPerMin = _gm.SSOT.time_and_progression.stage2_gate.min_net_per_min;
            int netPerMin = _gm.GetCurrentNetPerMinute();
            _txtGoal.text = _gm.Stage2Unlocked
                ? $"第2关已开 ({comp}% · 净利{netPerMin}G/分)"
                : $"完成 {comp}%/{minComp}% · 净利 {netPerMin}/{minNetPerMin}G/分";
            _txtShop.text = $"客流 {_gm.GetActiveInShopCustomers()}/{_gm.GetMaxShopCustomers()} · 整洁{_gm.GetEnvironmentScore()}%{(_gm.Raccoons.Count > 0 ? $" (浣熊×{_gm.Raccoons.Count})" : "")}";
            if (_gm.IsV10Running)
            {
                _txtGoal.text = $"{_gm.V10.CurrentStep} · {_gm.V10.CurrentObjective}";
                _txtShop.text = _gm.V10.GetWorkerSummary();
            }

            // ---- 日结横幅已迁出主界面：由 DailySummaryPopup 自动承接（见 JellyPopupHost.Tick）----

            // V10 不再提供旅游巴士入口。

            // ---- 底部四格横块小红点 + 任务抽屉/右侧悬浮钮弹窗避让（兼容日结弹窗等所有 Popup，零 GC）----
            bool sheetOpen = _gm.AnyModalOpen() || (_popupHost != null && _popupHost.AnyPopupOpen);
            if (_bottomNavRoot != null && _bottomNavRoot.activeSelf == sheetOpen)
                _bottomNavRoot.SetActive(!sheetOpen);
            if (_questDrawerRt != null && _questDrawerRt.gameObject.activeSelf == sheetOpen)
                _questDrawerRt.gameObject.SetActive(!sheetOpen);
            if (_rightFloatsRoot != null && _rightFloatsRoot.activeSelf == sheetOpen)
                _rightFloatsRoot.SetActive(!sheetOpen);

            bool staffRed = _gm.CanUpgradeAnyStaff();
            if (staffRed != _cStaffRed)
            {
                _cStaffRed = staffRed;
                if (_staffRedDot != null) _staffRedDot.SetActive(staffRed);
            }
            // 全局天赋小红点已改为纯事件驱动（TalentManager.OnTalentRedDotChanged），此处严禁轮询！

            // ---- Toast ----
            bool showToast = _gm.ToastTimer > 0f && !string.IsNullOrEmpty(_gm.ToastMessage);
            if (_toastObj.activeSelf != showToast) _toastObj.SetActive(showToast);
            if (showToast) JellyUGUI.SetTextCached(_txtToast, ref _cToast, _gm.ToastMessage);
        }

        private void UpdateQuestCardUI()
        {
            if (_gm.IsV10Running)
            {
                UpdateV10QuestCard();
                return;
            }
            var q = _gm.GetActiveQuest();
            if (q == null)
            {
                if (!_cQuestDone)
                {
                    _cQuestDone = true;
                    _cQuestReady = false;
                    _txtQuest.SetText("全章节已通关 · 第2关已解锁");
                    if (_txtQuestEarStatus != null) _txtQuestEarStatus.SetText("通关");
                    if (_questCheckBadgeGo != null) _questCheckBadgeGo.SetActive(true);
                    if (_questClaimRt != null && _questClaimRt.gameObject.activeSelf)
                        _questClaimRt.gameObject.SetActive(false);
                }
                return;
            }

            Vector2Int p = q.progressFn(_gm);
            bool ready = p.x >= p.y;

            // 事件驱动：任务索引 / 进度 / 奖励 / 就绪状态变化才写 TMP（零 GC）
            int qIdx = _gm.QuestIdx;
            if (_cQuestIdx != qIdx || _cQuestX != p.x || _cQuestY != p.y || _cQuestGold != q.gold || _cQuestReady != ready || _cQuestDone)
            {
                _cQuestIdx = qIdx; _cQuestX = p.x; _cQuestY = p.y; _cQuestGold = q.gold; _cQuestReady = ready; _cQuestDone = false;

                // 去掉章节号与数字两侧多余空格：紧凑利落呈现「需要完成什么 (x/y)」
                _hudSb.Length = 0;
                string rawQ = q.text ?? "";
                for (int ci = 0; ci < rawQ.Length; ci++)
                {
                    if (rawQ[ci] != ' ') _hudSb.Append(rawQ[ci]);
                }
                _hudSb.Append(" (").Append(p.x).Append('/').Append(p.y).Append(')');
                _txtQuest.SetText(_hudSb);

                if (_txtQuestEarStatus != null)
                {
                    if (ready)
                    {
                        _txtQuestEarStatus.color = new Color(0.16f, 0.62f, 0.24f);
                        _txtQuestEarStatus.SetText("可领取");
                    }
                    else
                    {
                        _txtQuestEarStatus.color = JellyUITheme.TextNavy;
                        _hudSb.Length = 0;
                        _hudSb.Append(p.x).Append('/').Append(p.y);
                        _txtQuestEarStatus.SetText(_hudSb);
                    }
                }
                if (_questCheckBadgeGo != null && _questCheckBadgeGo.activeSelf != ready)
                    _questCheckBadgeGo.SetActive(ready);

                if (_questIconImg != null)
                {
                    string qIcon = "UI_Icon_MedalCheck";
                    if (!ready && q.text != null)
                    {
                        if (q.text.IndexOf("蛋", StringComparison.Ordinal) >= 0) qIcon = "UI_Icon_Egg";
                        else if (q.text.IndexOf("奶", StringComparison.Ordinal) >= 0) qIcon = "UI_Icon_Milk";
                        else if (q.text.IndexOf("草", StringComparison.Ordinal) >= 0) qIcon = "UI_Icon_Grass";
                    }
                    var sp = JellyUITheme.Icon(qIcon);
                    if (sp != null) _questIconImg.sprite = sp;
                }

                if (_txtQuestClaim != null)
                {
                    _hudSb.Length = 0;
                    _hudSb.Append('+').Append(q.gold);
                    _txtQuestClaim.SetText(_hudSb);
                }
                if (_questClaimBg != null)
                {
                    if (JellyUITheme.BtnRewardOrange != null)
                    {
                        _questClaimBg.sprite = JellyUITheme.BtnRewardOrange;
                        _questClaimBg.type = Image.Type.Sliced;
                    }
                    else
                    {
                        JellyUGUI.ApplyBtnVisual(_questClaimBg, JellyUITheme.BtnOrange);
                    }
                    _questClaimBg.color = ready ? Color.white : new Color(1f, 0.96f, 0.90f, 0.94f);
                }
                if (_questClaimRt != null && !_questClaimRt.gameObject.activeSelf)
                    _questClaimRt.gameObject.SetActive(true);
            }
        }

        private void UpdateModalVisibility()
        {
            bool open = _gm.AnyModalOpen();
            // 果冻弹窗接管的模态（天赋 / 旅游团 / 扩建）：隐藏 BottomSheet 底板，由 JellyPopupHost 呈现
            bool popupOwned = JellyPopupHost.IsPopupModal(_gm);
            _modalBackdrop.SetActive(open && !popupOwned);
            if (!open) { _builtModalType = RanchModalType.None; return; }
            if (popupOwned) { _builtModalType = RanchModalType.None; return; }
            string curArg = _gm.ActivePenKey ?? _gm.ActiveHelperRole ?? _gm.PendingAdSlot ?? "";
            if (_builtModalType != _gm.ActiveModal || _builtModalArg != curArg) RefreshModalIfOpen();
        }

        private void RefreshModalIfOpen()
        {
            bool anyOpen = (_gm != null && _gm.AnyModalOpen()) || (_popupHost != null && _popupHost.AnyPopupOpen);
            if (_bottomNavRoot != null && _bottomNavRoot.activeSelf == anyOpen)
                _bottomNavRoot.SetActive(!anyOpen);
            if (_questDrawerRt != null && _questDrawerRt.gameObject.activeSelf == anyOpen)
                _questDrawerRt.gameObject.SetActive(!anyOpen);
            if (_rightFloatsRoot != null && _rightFloatsRoot.activeSelf == anyOpen)
                _rightFloatsRoot.SetActive(!anyOpen);

            if (!anyOpen)
            {
                if (_modalBackdrop != null) _modalBackdrop.SetActive(false);
                if (_popupHost != null) _popupHost.Tick();
                return;
            }
            if (JellyPopupHost.IsPopupModal(_gm))
            {
                // 同步驱动果冻弹窗宿主立即刷新打开，消除 0.15s 轮询延迟
                if (_popupHost != null) _popupHost.Tick();
                return;
            }
            _modalBackdrop.SetActive(true);
            _builtModalType = _gm.ActiveModal;
            _builtModalArg = _gm.ActivePenKey ?? _gm.ActiveHelperRole ?? _gm.PendingAdSlot ?? "";

            UpdateModalCardGeometry(_gm.IsBottomSheetModal());

            float preservedScroll = _modalScroll != null ? _modalScroll.verticalNormalizedPosition : 1f;
            for (int i = _modalBody.childCount - 1; i >= 0; i--) Destroy(_modalBody.GetChild(i).gameObject);

            switch (_gm.ActiveModal)
            {
                case RanchModalType.Bench: BuildBenchModal(); break;
                case RanchModalType.Pen: BuildPenModal(_gm.ActivePenKey); break;
                case RanchModalType.Helper: BuildHelperModal(_gm.ActiveHelperRole); break;
                case RanchModalType.Warehouse: BuildWarehouseModal(); break;
                case RanchModalType.Ad: BuildAdModal(); break;
                case RanchModalType.DayDetail: BuildDayDetailModal(); break;
                case RanchModalType.Save: BuildSaveModal(); break;
                case RanchModalType.V10Blacksmith: BuildV10BlacksmithModal(); break;
                case RanchModalType.V10Canteen: BuildV10CanteenModal(); break;
                case RanchModalType.V10Construction: BuildV10ConstructionModal(); break;
                case RanchModalType.V10Well: BuildV10WellModal(); break;
                case RanchModalType.V10Barn: BuildV10BarnModal(); break;
            }

            if (_modalScroll != null)
                _modalScroll.verticalNormalizedPosition = IsV10Modal(_gm.ActiveModal) ? preservedScroll : 1f;
        }

        private void BuildBenchModal()
        {
            var tc = _gm.GetMowerTierCfg();
            var mb = _gm.SSOT.mower_bench;
            _txtModalTitle.text = $"🚜 收割机改装车库 · T{tc.tier} {tc.name}";
            _txtModalSub.text = $"切割间隔 {tc.tick_sec:0.00}s · 升刀片与半径自动进化车型与车速";

            int atkCost = _gm.MowerAtkLv < mb.atk.max_lv ? Mathf.RoundToInt(mb.atk.cost_base * Mathf.Pow(mb.atk.cost_mult, _gm.MowerAtkLv - 1)) : 0;
            AddModalRow($"⚔️ 对位刀片 Lv.{_gm.MowerAtkLv}/{mb.atk.max_lv} (伤害 {mb.atk.paired_hp_values[_gm.MowerAtkLv - 1]})",
                _gm.MowerAtkLv >= mb.atk.max_lv ? "已满级" : $"升级 {atkCost}G", _gm.MowerAtkLv < mb.atk.max_lv && _gm.Gold >= atkCost, () => _gm.TryUpgradeMowerStat("atk"));

            int radCost = _gm.MowerRadLv < mb.radius.max_lv ? Mathf.RoundToInt(mb.radius.cost_base * Mathf.Pow(mb.radius.cost_mult, _gm.MowerRadLv - 1)) : 0;
            AddModalRow($"⭕ 割草半径 Lv.{_gm.MowerRadLv}/{mb.radius.max_lv} ({_gm.GetMowerRadiusMeters():0.2}m)",
                _gm.MowerRadLv >= mb.radius.max_lv ? "已满级" : $"升级 {radCost}G", _gm.MowerRadLv < mb.radius.max_lv && _gm.Gold >= radCost, () => _gm.TryUpgradeMowerStat("rad"));

            int binCost = _gm.GrassBinLv < mb.grass_bin.max_lv ? mb.grass_bin.upgrade_costs[_gm.GrassBinLv - 1] : 0;
            AddModalRow($"🌿 独立草箱 Lv.{_gm.GrassBinLv}/{mb.grass_bin.max_lv} (上限 {_gm.GetMaxGrassBin()} 份)",
                _gm.GrassBinLv >= mb.grass_bin.max_lv ? "已满级" : $"升级 {binCost}G", _gm.GrassBinLv < mb.grass_bin.max_lv && _gm.Gold >= binCost, () => _gm.TryUpgradeMowerStat("bin"));

            int bagCost = _gm.CargoBagLv < mb.product_bag.max_lv ? mb.product_bag.upgrade_costs[_gm.CargoBagLv - 1] : 0;
            AddModalRow($"🎒 产物背包 Lv.{_gm.CargoBagLv}/{mb.product_bag.max_lv} (上限 {_gm.GetMaxCargoBag()} 件)",
                _gm.CargoBagLv >= mb.product_bag.max_lv ? "已满级" : $"升级 {bagCost}G", _gm.CargoBagLv < mb.product_bag.max_lv && _gm.Gold >= bagCost, () => _gm.TryUpgradeMowerStat("bag"));
        }

        private void BuildPenModal(string penKey)
        {
            var pen = _gm.GetPen(penKey); if (pen == null) return;
            int cap = pen.cfg.animal_caps[pen.level];
            _txtModalTitle.text = $"{pen.animalIcon} {pen.name}升级 ({pen.animals.Count}/{cap}只)";
            _txtModalSub.text = $"单餐固耗 {pen.cfg.grass_per_eat} 草（升产量不加耗草）· 食槽与加工机在地面踩圈解锁";

            int aniCost = Mathf.RoundToInt(pen.cfg.buy_base_cost * Mathf.Pow(pen.cfg.buy_cost_mult, Mathf.Max(0, pen.animals.Count - 1)));
            string aniIcon = penKey == "sheep" ? "Icon_Sheep" : penKey == "cow" ? "Icon_Cow" : "Icon_Chicken";
            AddModalRow($"{pen.animalIcon} 添置动物 ({pen.animals.Count}/{cap})", pen.animals.Count >= cap ? "满栏" : $"购买 {aniCost}G",
                pen.animals.Count < cap && _gm.Gold >= aniCost, () => _gm.TryBuyAnimal(penKey),
                btnIcon: "UI_Icon_Cash", iconName: aniIcon);

            int expCost = pen.level < 2 ? pen.cfg.expand_costs[pen.level + 1] : 0;
            int nextCap = pen.level < 2 ? RanchGameplayRules.GetPenAnimalCapacity(pen.cfg.animal_caps, pen.level + 1) : cap;
            // 扩建升级已升级为独立果冻弹窗 PenUpgradePopup（草绿缎带 + 预览 + 数值对比胶囊）
            AddModalRow($"📐 扩建至 Lv.{Mathf.Min(3, pen.level + 2)}/3 (上限 {nextCap} 只)", pen.level >= 2 ? "已满级" : $"扩建 {expCost}G",
                pen.level < 2 && _gm.Gold >= expCost, () => { _gm.CloseModal(); _gm.OpenModal(RanchModalType.PenExpand, penKey); },
                btnIcon: "UI_Icon_Cash");

            int qCost = pen.qtyLv < 4 ? pen.cfg.qty_upgrade_costs[pen.qtyLv] : 0;
            AddModalRow($"📦 产出倍率 ×{pen.qtyLv}/4 (固耗 {pen.cfg.grass_per_eat} 草)", pen.qtyLv >= 4 ? "已满级" : $"升级 {qCost}G",
                pen.qtyLv < 4 && _gm.Gold >= qCost, () => _gm.TryUpgradePenQty(penKey),
                btnIcon: "UI_Icon_Cash");

            bool tMax = pen.troughLv >= pen.cfg.trough_caps.Length - 1;
            int tCost = tMax ? 0 : pen.cfg.trough_upgrade_costs[pen.troughLv + 1];
            int tCurCap = pen.cfg.trough_caps[pen.troughLv];
            int tNextCap = tMax ? tCurCap : pen.cfg.trough_caps[pen.troughLv + 1];
            AddModalRow($"🪵 食槽扩容 Lv.{pen.troughLv + 1}/{pen.cfg.trough_caps.Length} ({tCurCap}→{tNextCap}草)",
                tMax ? "已满级" : $"升级 {tCost}G", !tMax && _gm.Gold >= tCost, () => _gm.TryUpgradePenTrough(penKey),
                btnIcon: "UI_Icon_Cash");

            string rId = "pen_" + penKey;
            var grp = _gm.GetHelperGroup(rId);
            if (grp != null)
            {
                int hCost = Mathf.RoundToInt(grp.cfg.first_hire_cost * Mathf.Pow(_gm.SSOT.helpers.hire_cost_mult, grp.count));
                AddModalRow($"🧑‍🌾 {grp.cfg.name} ({grp.count}/{grp.cfg.max_count}人 · 0日薪)",
                    grp.count >= grp.cfg.max_count ? "已满编" : $"雇佣 {hCost}G", grp.count < grp.cfg.max_count && _gm.Gold >= hCost, () => _gm.TryHireHelper(rId),
                    btnIcon: "UI_Icon_Cash");
            }
        }

        private void BuildHelperModal(string roleId)
        {
            var grp = _gm.GetHelperGroup(roleId); if (grp == null) return;
            _txtModalTitle.text = $"👷 {grp.cfg.name} ({grp.count}/{grp.cfg.max_count}人)";
            _txtModalSub.text = "全天候在岗不停工 · 免费常驻 0 日薪";

            int hCost = Mathf.RoundToInt(grp.cfg.first_hire_cost * Mathf.Pow(_gm.SSOT.helpers.hire_cost_mult, grp.count));
            AddModalRow($"➕ 增聘 {grp.cfg.name} ({grp.count}/{grp.cfg.max_count})", grp.count >= grp.cfg.max_count ? "已满编" : $"雇佣 {hCost}G",
                grp.count < grp.cfg.max_count && _gm.Gold >= hCost, () => _gm.TryHireHelper(roleId));

            int sCost = Mathf.RoundToInt(grp.cfg.speed_base_cost * Mathf.Pow(_gm.SSOT.helpers.speed_cost_mult, grp.speedLv - 1));
            AddModalRow($"⚡ 行动速度 Lv.{grp.speedLv}/{_gm.SSOT.helpers.speed_max_lv} (+{(grp.speedLv - 1) * 28}%)",
                grp.speedLv >= _gm.SSOT.helpers.speed_max_lv ? "已满级" : $"升级 {sCost}G",
                grp.count > 0 && grp.speedLv < _gm.SSOT.helpers.speed_max_lv && _gm.Gold >= sCost, () => _gm.TryUpgradeHelperSpeed(roleId));

            if (roleId == "cashier")
            {
                var sc = _gm.SSOT.shop_and_events.shop_capacity_levels;
                bool max = _gm.ShopCapLv >= sc.max_lv;
                int cCost = max ? 0 : sc.upgrade_costs[_gm.ShopCapLv];
                int nextCap = max ? _gm.GetMaxShopCustomers() : sc.caps[_gm.ShopCapLv];
                AddModalRow($"👥 商店排队上限 Lv.{_gm.ShopCapLv}/{sc.max_lv} ({_gm.GetMaxShopCustomers()}→{nextCap}人)",
                    max ? "已满级" : $"扩容 {cCost}G", !max && _gm.Gold >= cCost, () => _gm.TryUpgradeShopCapacity());

                bool shoutMax = _gm.ShoutLv >= RanchGameManager.ShoutMaxLv;
                int sUpgCost = shoutMax ? 0 : _gm.GetShoutUpgradeCost();
                float curR = _gm.StreetShoutRadius;
                float nextR = shoutMax ? curR : curR + 0.75f;
                AddModalRow($"📣 街头吆喝范围 Lv.{_gm.ShoutLv}/{RanchGameManager.ShoutMaxLv} ({curR:0.0}→{nextR:0.0}m)",
                    shoutMax ? "已满级" : $"升级 {sUpgCost}G", !shoutMax && _gm.Gold >= sUpgCost, () => _gm.TryUpgradeStreetShout());
            }
        }

        private void BuildWarehouseModal()
        {
            _txtModalTitle.text = $"🏚️ 牧场谷仓 Lv.{_gm.WarehouseLevel} ({_gm.GetWarehouseTotal()}/{_gm.WarehouseCap})";
            _txtModalSub.text = "踩进谷仓前圆环自动打开；点「全部存入」扔进仓库，点物品「取出」跳回背包";
            int bagCnt = _gm.GetTotalBagCount();
            int freeCap = Mathf.Max(0, _gm.WarehouseCap - _gm.GetWarehouseTotal());
            AddModalRow($"📥 全部存入仓库 (背包 {bagCnt} 件 · 余位 {freeCap})",
                bagCnt <= 0 ? "背包为空" : (freeCap <= 0 ? "仓库已满" : "全部存入"),
                bagCnt > 0 && freeCap > 0, () => _gm.DepositBagToWarehouse());
            int upgCost = Mathf.RoundToInt(_gm.SSOT.shop_and_events.warehouse.upgrade_cost_base * Mathf.Pow(_gm.SSOT.shop_and_events.warehouse.upgrade_cost_mult, _gm.WarehouseLevel - 1));
            AddModalRow("📦 仓库扩容 +80", $"扩容 {upgCost}G", _gm.Gold >= upgCost, () => _gm.TryUpgradeWarehouseCap());

            // Strictly 6 active products (HayBale removed!)
            for (int i = 0; i < ProductMeta.Count; i++)
            {
                ProductType pt = (ProductType)i;
                if (!ProductMeta.IsActiveProduct(pt)) continue;
                int cnt = _gm.WarehouseItems[i];
                if (cnt <= 0 && i > 2) continue;
                AddModalRow($"{ProductMeta.Icons[i]} {ProductMeta.Names[i]} ×{cnt} (单价 {_gm.GetProductSellPrice(pt)}G)",
                    "取出到背包", cnt > 0 && _gm.GetTotalBagCount() < _gm.GetMaxCargoBag(), () => _gm.WithdrawFromWarehouse(pt));
            }
        }

        private void BuildTalentModal()
        {
            _txtModalTitle.text = $"💎 永久跨关天赋 · 当前 {_gm.Diamonds} 💎";
            _txtModalSub.text = "500 钻永久科技树 · 跨关保留生效";
            var tr = _gm.SSOT.wholesale_and_diamonds.cross_stage_talents.trees;
            AddTalentRow("speed", "⚡ " + tr.speed.name + " (移速+10%/级)", _gm.TalentSpeed, tr.speed);
            AddTalentRow("wage", "⚡ " + tr.wage.name + " (员工提速+12%/级)", _gm.TalentWage, tr.wage);
            AddTalentRow("shelf", "🪵 " + tr.shelf.name + " (货架+2件/级)", _gm.TalentShelf, tr.shelf);
            AddTalentRow("grass", "💧 " + tr.grass.name + " (再生+15%/级)", _gm.TalentGrass, tr.grass);
        }

        private void AddTalentRow(string key, string label, int lv, TalentTreeConfig cfg)
        {
            bool maxed = lv >= cfg.max_lv;
            int cost = maxed ? 0 : cfg.costs[lv];
            AddModalRow($"{label} [Lv.{lv}/{cfg.max_lv}]", maxed ? "已满级" : $"升级 {cost}💎", !maxed && _gm.Diamonds >= cost, () => _gm.TryUpgradeTalent(key));
        }

        private void BuildAdModal()
        {
            _txtModalTitle.text = _gm.PendingAdTitle;
            _txtModalSub.text = "🎬 激励视频商业化位 (服务器自然日限额)";
            AddModalInfoText(_gm.PendingAdDesc, new Color(0.25f, 0.18f, 0.10f), 26, TextAnchor.MiddleCenter, 110f);
            AddModalRow("观看激励视频免费领取奖励", "📺 立即领取", true, () => _gm.ConfirmPendingAd());
        }

        private void BuildDayDetailModal()
        {
            _txtModalTitle.text = $"📜 第 {_gm.LastSettleDay} 天 20:00 日结明细";
            _txtModalSub.text = "当日收支与二阶段冲关进度";
            bool isRec = _gm.LastSettleRev > 0 && _gm.LastSettleRev >= _gm.BestDailyRevenue;
            AddModalInfoText($"💵 当日营业额：+{_gm.LastSettleRev}G", new Color(0.16f, 0.48f, 0.14f), 28, TextAnchor.MiddleLeft, 50f);
            AddModalInfoText($"🏆 历史最高日营业额：{_gm.BestDailyRevenue}G{(isRec ? "  🆕新纪录！" : "")}", new Color(0.75f, 0.45f, 0.05f), 28, TextAnchor.MiddleLeft, 50f);
            AddModalInfoText("👷 雇员福利：0 日薪免扣款", new Color(0.16f, 0.56f, 0.30f), 26, TextAnchor.MiddleLeft, 48f);
            AddModalInfoText($"📈 单日净利润：+{_gm.LastSettleNet}G  |  💎 获钻 +{_gm.LastSettleDiamonds}", new Color(0.20f, 0.20f, 0.20f), 26, TextAnchor.MiddleLeft, 50f);
            int minComp = Mathf.RoundToInt(_gm.SSOT.time_and_progression.stage2_gate.min_completion_ratio * 100f);
            int minNetPerMin = _gm.SSOT.time_and_progression.stage2_gate.min_net_per_min;
            AddModalInfoText($"🏆 第2关门槛：完成度 {_gm.GetStageCompletionPct()}%/{minComp}% · 每分净利 {_gm.GetLastSettlementNetPerMinute()}/{minNetPerMin}G", new Color(0.42f, 0.26f, 0.08f), 24, TextAnchor.MiddleLeft, 56f);
        }

        private void BuildSaveModal()
        {
            _txtModalTitle.text = "☁️ 牧场本地存档与测试槽位";
            _txtModalSub.text = $"第 {_gm.DayCount} 天 · {_gm.Gold}G · 💎{_gm.Diamonds} · 自动保存：{_gm.LastSavedAt}";
            AddModalRow("💾 立即保存当前自动存档", "立即保存", true, () => { _gm.SaveAutoNow(); _gm.ShowToast("💾 自动存档已更新！"); RefreshModalIfOpen(); });
            for (int slot = 1; slot <= 3; slot++)
            {
                int s = slot;
                var saved = RanchSaveSystem.LoadSlot(s);
                string info = saved != null ? $"第{saved.dayCount}天 · {saved.gold}G · 最高日营{saved.bestDailyRevenue}G" : "空槽位";
                var bg = CreatePanel(_modalBody, $"Slot_{s}", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 84f), JellyUITheme.RowSubBg);
                var slotImg = bg.GetComponent<Image>();
                slotImg.sprite = JellyUITheme.Row;
                if (JellyUITheme.Row != null && JellyUITheme.Row.border != Vector4.zero) slotImg.type = Image.Type.Sliced;
                bg.gameObject.AddComponent<LayoutElement>().preferredHeight = 84f;
                var hl = bg.gameObject.AddComponent<HorizontalLayoutGroup>();
                hl.padding = new RectOffset(14, 14, 10, 10);
                hl.spacing = 10;
                hl.childControlWidth = true;
                hl.childControlHeight = true;
                hl.childForceExpandWidth = false;
                CreateText(bg, $"🗂️ 槽位 {s} ({info})", new Color(0.24f, 0.15f, 0.08f), 24, TextAnchor.MiddleLeft, bestFit: true, minSize: 15);
                CreateButton(bg, "存入", new Color(0.28f, 0.58f, 0.24f), Color.white, 22, () => { RanchSaveSystem.SaveSlot(s, _gm.BuildSaveData()); _gm.ShowToast($"已存入槽位 {s}"); RefreshModalIfOpen(); }, 118f);
                var bLoad = CreateButton(bg, "读取", new Color(0.14f, 0.48f, 0.72f), Color.white, 22, () => { if (saved != null) { _gm.ApplySaveData(saved); _gm.CloseModal(); _gm.ShowToast($"已读取槽位 {s}"); } }, 118f);
                bLoad.interactable = saved != null;
            }
        }

        private void AddModalInfoText(string text, Color color, int fontSize, TextAnchor align, float prefHeight)
        {
            var t = CreateText(_modalBody, text, color, fontSize, align, bestFit: true, minSize: 16);
            t.gameObject.GetComponent<LayoutElement>().preferredHeight = prefHeight;
        }

        // Style2：条目行统一走 UIStyle2Factory.RowCard（圆角条 + TMP 深色标签 + 果冻钮）。
        private void AddModalRow(string label, string btnText, bool interactable, Action onClick, string btnIcon = null, string iconName = null)
        {
            var btn = UIStyle2Factory.RowCard(_modalBody, "Row", label,
                interactable ? UIStyle2Factory.BtnSkin.Green : UIStyle2Factory.BtnSkin.Grey,
                btnText, interactable,
                onClick != null ? new UnityAction(onClick) : (UnityAction)null,
                height: 84f, iconName: iconName, btnIcon: btnIcon, btnWidth: 240f);
        }

        // ---- Zero-GC Pooled UGUI World Overlay (Replaces OnGUI completely -> 1-2 SetPass calls total!) ----
        private void BuildWorldOverlayPools()
        {
            if (_canvas == null) return;
            // 世界浮标独立 Canvas（动静分离：浮标不触发 HUD 重建，HUD 不触发浮标重建）
            var wgo = new GameObject("Canvas_WorldOverlay", typeof(RectTransform), typeof(Canvas));
            wgo.transform.SetParent(_canvas.transform, false);
            var wrt = (RectTransform)wgo.transform;
            wrt.anchorMin = Vector2.zero; wrt.anchorMax = Vector2.one;
            wrt.offsetMin = Vector2.zero; wrt.offsetMax = Vector2.zero;
            var wcanvas = wgo.GetComponent<Canvas>();
            wcanvas.overrideSorting = true;
            wcanvas.sortingOrder = 6; // 低于 HUD(10)，高于 3D 场景
            _worldOverlayRoot = wrt;

            _badgePool = new PooledBadge[48];
            for (int i = 0; i < _badgePool.Length; i++)
            {
                var borderRt = CreatePanel(_worldOverlayRoot, $"WBadge_{i}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 44f), new Color(0.612f, 0.392f, 0.196f, 0.90f));
                var borderImg = borderRt.GetComponent<Image>();
                borderImg.raycastTarget = false;

                var bgRt = CreatePanel(borderRt, "Bg", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero,
                    new Color(1.0f, 0.960f, 0.870f, 0.96f));
                bgRt.offsetMin = new Vector2(2f, 2f);
                bgRt.offsetMax = new Vector2(-2f, -2f);
                var bgImg = bgRt.GetComponent<Image>();
                bgImg.raycastTarget = false;

                var lbl = CreateText(bgRt, "", new Color(0.231f, 0.153f, 0.086f), 20, TextAnchor.MiddleCenter, bestFit: false, minSize: 14);
                lbl.raycastTarget = false;
                lbl.horizontalOverflow = HorizontalWrapMode.Overflow;
                lbl.verticalOverflow = VerticalWrapMode.Overflow;
                lbl.rectTransform.anchorMin = Vector2.zero;
                lbl.rectTransform.anchorMax = Vector2.one;
                lbl.rectTransform.offsetMin = new Vector2(4f, 4f);
                lbl.rectTransform.offsetMax = new Vector2(-4f, -2f);

                var barBg = CreatePanel(bgRt, "BarBg", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 3f), new Vector2(-10f, 6f), new Color(0.32f, 0.22f, 0.12f, 0.24f));
                barBg.GetComponent<Image>().raycastTarget = false;
                var barFillRt = CreatePanel(barBg, "Fill", Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero,
                    new Color(0.34f, 0.78f, 0.32f, 1f));
                var barFill = barFillRt.GetComponent<Image>();
                barFill.raycastTarget = false;

                borderRt.gameObject.SetActive(false);
                _badgePool[i] = new PooledBadge
                {
                    go = borderRt.gameObject, rt = borderRt, borderImg = borderImg, bgImg = bgImg,
                    label = lbl, barRoot = barBg.gameObject, barFill = barFill
                };
            }

            _popupPool = new PooledPopup[24];
            for (int i = 0; i < _popupPool.Length; i++)
            {
                var t = CreateText(_worldOverlayRoot, "", Color.white, 24, TextAnchor.MiddleCenter, bestFit: false, minSize: 16);
                t.raycastTarget = false;
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.verticalOverflow = VerticalWrapMode.Overflow;
                t.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                t.rectTransform.sizeDelta = new Vector2(260f, 38f);
                t.gameObject.SetActive(false);
                _popupPool[i] = new PooledPopup { go = t.gameObject, rt = t.rectTransform, label = t };
            }

            _edgePool = new PooledEdgeIndicator[6];
            for (int i = 0; i < _edgePool.Length; i++)
            {
                int slotIdx = i;
                var rt = CreatePanel(_worldOverlayRoot, $"EdgeInd_{i}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(148f, 40f), new Color(0.68f, 0.42f, 0.10f, 0.94f));
                var bg = rt.GetComponent<Image>();
                var btn = rt.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() =>
                {
                    if (_gm == null) return;
                    if (!string.IsNullOrEmpty(_edgePool[slotIdx].alertUid))
                        _gm.ClickSideAlert(_edgePool[slotIdx].alertUid);
                    else if (_edgePool[slotIdx].hasPeekPos)
                        _gm.Bindings?.cameraFollow?.PeekAt(_edgePool[slotIdx].peekWorldPos, 2.0f);
                });
                var lbl = CreateText(rt, "", new Color(1f, 0.96f, 0.84f), 20, TextAnchor.MiddleCenter, bestFit: true, minSize: 13);
                lbl.raycastTarget = false;
                lbl.rectTransform.anchorMin = Vector2.zero;
                lbl.rectTransform.anchorMax = Vector2.one;
                lbl.rectTransform.offsetMin = new Vector2(6f, 2f);
                lbl.rectTransform.offsetMax = new Vector2(-6f, -2f);
                rt.gameObject.SetActive(false);
                _edgePool[i] = new PooledEdgeIndicator { go = rt.gameObject, rt = rt, bg = bg, label = lbl, btn = btn, alertUid = "" };
            }

            // 顾客头顶需求气泡池（圆角气泡背景 + 底部尖角尾巴 + 商品 icon + 数目角标，复用 JellyUITheme，0 新增 DrawCall）
            _custBubblePool = new PooledCustBubble[16];
            for (int i = 0; i < _custBubblePool.Length; i++)
            {
                var rt = CreatePanel(_worldOverlayRoot, $"CustBubble_{i}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0f), Vector2.zero, new Vector2(68f, 54f), new Color(1f, 0.985f, 0.92f, 0.98f));
                var bgImg = rt.GetComponent<Image>();
                bgImg.raycastTarget = false;
                if (JellyUITheme.Card != null)
                {
                    bgImg.sprite = JellyUITheme.Card;
                    if (JellyUITheme.Card.border != Vector4.zero) bgImg.type = Image.Type.Sliced;
                }

                // 气泡底部尖角小尾巴
                var tailRt = CreatePanel(rt, "Tail", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0.5f, 0.5f), new Vector2(0f, -1f), new Vector2(12f, 12f), new Color(1f, 0.985f, 0.92f, 0.98f));
                tailRt.localRotation = Quaternion.Euler(0f, 0f, 45f);
                tailRt.GetComponent<Image>().raycastTarget = false;
                tailRt.SetAsFirstSibling();

                var iconRt = CreatePanel(rt, "Icon", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f), new Vector2(-10f, 1f), new Vector2(34f, 34f), Color.white);
                var iconImg = iconRt.GetComponent<Image>();
                iconImg.raycastTarget = false;
                iconImg.preserveAspect = true;

                var badgeRt = CreatePanel(rt, "CountBadge", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(0.5f, 0.5f), new Vector2(-15f, -1f), new Vector2(28f, 22f), new Color(0.95f, 0.48f, 0.14f, 1f));
                var badgeBg = badgeRt.GetComponent<Image>();
                badgeBg.raycastTarget = false;
                if (JellyUITheme.Card != null)
                {
                    badgeBg.sprite = JellyUITheme.Card;
                    if (JellyUITheme.Card.border != Vector4.zero) badgeBg.type = Image.Type.Sliced;
                }
                var cntTxt = CreateText(badgeRt, "×1", Color.white, 14, TextAnchor.MiddleCenter, bestFit: true, minSize: 10);
                cntTxt.raycastTarget = false;
                cntTxt.fontStyle = FontStyle.Bold;
                cntTxt.rectTransform.anchorMin = Vector2.zero;
                cntTxt.rectTransform.anchorMax = Vector2.one;
                cntTxt.rectTransform.offsetMin = Vector2.zero;
                cntTxt.rectTransform.offsetMax = Vector2.zero;

                rt.gameObject.SetActive(false);
                _custBubblePool[i] = new PooledCustBubble
                {
                    go = rt.gameObject, rt = rt, bgImg = bgImg, iconImg = iconImg, badgeBg = badgeBg, countText = cntTxt
                };
            }

            // 拾取钞票后飞向顶部绿色钞票图标的 UI 池（零 GC）
            _flyCoinPool = new PooledFlyCoin[16];
            Sprite coinSp = JellyUITheme.Icon("UI_Icon_Cash");
            for (int i = 0; i < _flyCoinPool.Length; i++)
            {
                var rt = CreatePanel(_worldOverlayRoot, $"FlyCash_{i}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40f, 40f), Color.white);
                var img = rt.GetComponent<Image>();
                img.raycastTarget = false;
                img.preserveAspect = true;
                if (coinSp != null) img.sprite = coinSp;
                rt.gameObject.SetActive(false);
                _flyCoinPool[i] = new PooledFlyCoin { go = rt.gameObject, rt = rt, img = img };
            }
        }

        private void HandleCashPickedUp(Vector3 worldPos, int amount)
        {
            if (_flyCoinPool == null || _worldOverlayRoot == null) return;
            Camera cam = Camera.main;
            Vector2 startLp = Vector2.zero;
            if (cam != null) WorldToOverlayLocal(cam, worldPos + Vector3.up * 0.5f, out startLp);
            int spawnCnt = Mathf.Clamp(amount >= 100 ? 4 : (amount >= 40 ? 3 : 2), 1, 4);
            int spawned = 0;
            for (int i = 0; i < _flyCoinPool.Length && spawned < spawnCnt; i++)
            {
                if (_flyCoinPool[i].active) continue;
                _flyCoinPool[i].active = true;
                _flyCoinPool[i].t = -spawned * 0.12f;
                _flyCoinPool[i].amount = amount;
                _flyCoinPool[i].startPos = startLp + new Vector2(UnityEngine.Random.Range(-18f, 18f), UnityEngine.Random.Range(-14f, 14f));
                _flyCoinPool[i].rt.anchoredPosition = _flyCoinPool[i].startPos;
                _flyCoinPool[i].go.SetActive(true);
                spawned++;
            }
        }

        private void LateUpdate()
        {
            if (_worldOverlayRoot == null || _gm == null || _gm.SSOT == null) return;
            bool hideAll = _gm.AnyModalOpen() || (_popupHost != null && _popupHost.AnyPopupOpen);
            if (_worldOverlayRoot.gameObject.activeSelf == hideAll)
                _worldOverlayRoot.gameObject.SetActive(!hideAll);
            if (hideAll) return;

            Camera cam = Camera.main;
            if (cam == null) return;

            int badgeUsed = 0;
            int popupUsed = 0;
            int edgeUsed = 0;
            int custBubbleUsed = 0;

            if (_gm.IsV10Running)
            {
                UpdateV10WorldBadges(cam, ref badgeUsed, ref custBubbleUsed);
            }
            else
            {
            // 1. Active Progressive Ground Pads (only show progress/prompt when holding or dynamic unlock pad)
            var pads = _gm.ActivePads;
            for (int i = 0; i < pads.Count && badgeUsed < _badgePool.Length; i++)
            {
                var p = pads[i];
                bool holding = _gm.ActivePadHoldId == p.id && _gm.ActivePadHoldProgress > 0.01f;
                if (!holding && !p.id.StartsWith("plot_")) continue;
                string txt = holding ? p.label : $"{p.label}\n{p.sub}";
                if (ShowPooledBadge(ref badgeUsed, cam, p.worldPos + Vector3.up * 0.35f, txt, new Color(0.231f, 0.153f, 0.086f), holding ? _gm.ActivePadHoldProgress : -1f, false))
                { }
            }

            // 2. Cashier Checkout CD
            int qCount = 0;
            for (int i = 0; i < _gm.Customers.Count; i++) if (_gm.Customers[i].state == "checkout") qCount++;
            if (qCount > 0 && badgeUsed < _badgePool.Length)
            {
                Vector3 cPos = RanchCoords.PxToWorld(735f, 1495f, 2.5f);
                if (_gm.CheckoutRate > 0f)
                {
                    float cdSec = _gm.SSOT.shop_and_events.cashier_checkout_sec;
                    float pct = Mathf.Clamp01(_gm.CashierTimer / cdSec);
                    float rem = Mathf.Max(0f, (cdSec - _gm.CashierTimer) / _gm.CheckoutRate);
                    ShowPooledBadge(ref badgeUsed, cam, cPos, $"结账 {rem:0.0}s ({qCount}人)", new Color(0.18f, 0.45f, 0.16f), pct, false);
                }
                else
                {
                    ShowPooledBadge(ref badgeUsed, cam, cPos, $"待收银 ({qCount}人)", new Color(0.75f, 0.20f, 0.16f), -1f, false);
                }
            }

            // 3. Trough Stock & Minimal Single-Icon Animal Bubbles
            for (int pi = 0; pi < _gm.Pens.Count && badgeUsed < _badgePool.Length; pi++)
            {
                var pen = _gm.Pens[pi];
                if (!pen.unlocked) continue;
                int tCap = pen.cfg.trough_caps[pen.troughLv];
                ShowPooledBadge(ref badgeUsed, cam, pen.troughPos + Vector3.up * 1.15f, $"草 {Mathf.FloorToInt(pen.troughGrass)}/{tCap}", new Color(0.24f, 0.46f, 0.16f), pen.troughGrass / Mathf.Max(1, tCap), false);
                for (int ai = 0; ai < pen.animals.Count && badgeUsed < _badgePool.Length; ai++)
                {
                    var a = pen.animals[ai];
                    if (a.state == "sick")
                        ShowPooledBadge(ref badgeUsed, cam, a.pos + Vector3.up * 1.45f, "✚", new Color(0.85f, 0.20f, 0.20f), a.healProgress > 0.01f ? a.healProgress : -1f, true);
                    else if (a.state == "ready")
                    {
                        string sym = pen.key == "sheep" ? "✂" : "奶";
                        Color col = pen.key == "sheep" ? new Color(0.55f, 0.34f, 0.12f) : new Color(0.16f, 0.48f, 0.76f);
                        ShowPooledBadge(ref badgeUsed, cam, a.pos + Vector3.up * 1.40f, sym, col, -1f, true);
                    }
                }
            }

            // 4. Machines & Hay Baler Output Piles
            if (_gm.BalerOutBuf > 0 && badgeUsed < _badgePool.Length)
                ShowPooledBadge(ref badgeUsed, cam, _gm.BalerPilePos + Vector3.up * 1.1f, $"草捆 ×{_gm.BalerOutBuf}", new Color(0.55f, 0.34f, 0.10f), -1f, false);
            for (int i = 0; i < _gm.Machines.Count && badgeUsed < _badgePool.Length; i++)
            {
                var m = _gm.Machines[i];
                if (!m.unlocked) continue;
                if (m.timer > 0.05f)
                    ShowPooledBadge(ref badgeUsed, cam, m.pos + Vector3.up * 2.1f, $"{m.name} {m.inBuf}料", new Color(0.23f, 0.15f, 0.09f), m.timer / m.cfg.base_process_sec, false);
                if (m.outBuf > 0)
                    ShowPooledBadge(ref badgeUsed, cam, m.outPilePos + Vector3.up * 1.1f, $"{ProductMeta.GetShortName(m.outProd)} ×{m.outBuf}", new Color(0.55f, 0.34f, 0.10f), -1f, false);
            }

            // 5. Red Barn Warehouse clear label + Wholesale Truck Order Board
            if (badgeUsed < _badgePool.Length)
            {
                Vector3 whPos = _gm.Bindings != null && _gm.Bindings.interactionPads != null && _gm.Bindings.interactionPads.Length > 9 && _gm.Bindings.interactionPads[9] != null
                    ? _gm.Bindings.interactionPads[9].position + Vector3.up * 1.95f
                    : new Vector3(8.20f, 1.95f, 2.60f);
                ShowPooledBadge(ref badgeUsed, cam, whPos, $"仓 {_gm.GetWarehouseTotal()}/{_gm.WarehouseCap}", new Color(0.45f, 0.25f, 0.10f), -1f, false);
            }
            if (_gm.IsTruckUnlocked() && _gm.TruckOrder != null && badgeUsed < _badgePool.Length)
            {
                Vector3 tPos = RanchCoords.PxToWorld(1080f, 1520f, 2.9f);
                string header = _gm.TruckState == "ready"
                    ? $"本班收购 ({Mathf.CeilToInt(_gm.TruckStayLeft)}s)"
                    : $"下班收购 ({Mathf.CeilToInt(_gm.TruckCdLeft)}s后)";
                for (int i = 0; i < _gm.TruckOrder.lines.Count; i++)
                {
                    var l = _gm.TruckOrder.lines[i];
                    header += $"\n{(l.got >= l.req ? "✓" : "·")} {ProductMeta.Names[(int)l.prod]} {l.got}/{l.req}";
                }
                ShowPooledBadge(ref badgeUsed, cam, tPos, header, new Color(0.14f, 0.36f, 0.56f), -1f, false);
            }

            // 5b. Customer Overhead Desire Bubbles (Product Icon + Corner Count Badge)
            if (_custBubblePool != null)
            {
                for (int i = 0; i < _gm.Customers.Count && custBubbleUsed < _custBubblePool.Length; i++)
                {
                    var cu = _gm.Customers[i];
                    if (cu.state == "leaving" && !cu.angry) continue; // 结账开心离开不再遮挡视野
                    if (!WorldToOverlayLocal(cam, cu.pos + Vector3.up * 1.38f, out Vector2 bp)) continue;
                    ref var cb = ref _custBubblePool[custBubbleUsed++];
                    if (!cb.go.activeSelf) cb.go.SetActive(true);
                    cb.rt.anchoredPosition = bp;
                    int pIdx = Mathf.Clamp((int)cu.wantProd, 0, ProdIconKeys.Length - 1);
                    var sp = JellyUITheme.Icon(ProdIconKeys[pIdx]);
                    if (sp != null) cb.iconImg.sprite = sp;
                    cb.iconImg.enabled = sp != null;
                    if (cu.angry)
                    {
                        cb.bgImg.color = new Color(1f, 0.88f, 0.86f, 0.96f);
                        cb.badgeBg.color = new Color(0.88f, 0.22f, 0.18f, 1f);
                        if (cb.countText.text != "!") cb.countText.text = "!";
                    }
                    else if (cu.state == "toCashier" || cu.state == "checkout")
                    {
                        cb.bgImg.color = new Color(0.90f, 1f, 0.90f, 0.96f);
                        cb.badgeBg.color = new Color(0.22f, 0.72f, 0.30f, 1f);
                        string bt = $"×{Mathf.Max(1, cu.gotQty)}";
                        if (cb.countText.text != bt) cb.countText.text = bt;
                    }
                    else
                    {
                        int need = Mathf.Max(1, cu.wantQty - cu.gotQty);
                        cb.bgImg.color = new Color(1f, 0.98f, 0.90f, 0.96f);
                        cb.badgeBg.color = new Color(0.95f, 0.48f, 0.14f, 1f);
                        string bt = $"×{need}";
                        if (cb.countText.text != bt) cb.countText.text = bt;
                    }
                }
            }
            }

            // 6. Floating Popups
            for (int i = 0; i < _gm.FloatingPopups.Count && popupUsed < _popupPool.Length; i++)
            {
                var fp = _gm.FloatingPopups[i];
                if (!WorldToOverlayLocal(cam, fp.worldPos, out Vector2 lp)) continue;
                ref var slot = ref _popupPool[popupUsed++];
                if (!slot.go.activeSelf) slot.go.SetActive(true);
                slot.rt.anchoredPosition = lp;
                if (slot.label.text != fp.text) slot.label.text = fp.text;
                slot.label.color = fp.color;
            }

            // 7. Off-Screen Edge Direction Indicators
            UpdateEdgeIndicators(cam, ref edgeUsed);

            // Hide unused pooled items
            for (int i = badgeUsed; i < _badgePool.Length; i++) if (_badgePool[i].go.activeSelf) _badgePool[i].go.SetActive(false);
            for (int i = popupUsed; i < _popupPool.Length; i++) if (_popupPool[i].go.activeSelf) _popupPool[i].go.SetActive(false);
            for (int i = edgeUsed; i < _edgePool.Length; i++) if (_edgePool[i].go.activeSelf) _edgePool[i].go.SetActive(false);
            if (_custBubblePool != null)
                for (int i = custBubbleUsed; i < _custBubblePool.Length; i++) if (_custBubblePool[i].go.activeSelf) _custBubblePool[i].go.SetActive(false);

            // 更新飞向顶部绿色钱币图标的 UI 钞票动画
            if (_flyCoinPool != null)
            {
                Vector2 targetLp = new Vector2(0f, _worldOverlayRoot.rect.height * 0.45f);
                if (_goldIconRt != null)
                {
                    Vector3 screenGoal = RectTransformUtility.WorldToScreenPoint(null, _goldIconRt.position);
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(_worldOverlayRoot, screenGoal, null, out targetLp);
                }
                float fdt = Time.deltaTime;
                for (int i = 0; i < _flyCoinPool.Length; i++)
                {
                    if (!_flyCoinPool[i].active) continue;
                    _flyCoinPool[i].t += fdt / 0.52f;
                    if (_flyCoinPool[i].t < 0f) continue;
                    if (_flyCoinPool[i].t >= 1f)
                    {
                        _flyCoinPool[i].active = false;
                        _flyCoinPool[i].go.SetActive(false);
                        _goldPunchTimer = 0.16f;
                    }
                    else
                    {
                        float p = _flyCoinPool[i].t;
                        float ease = 1f - (1f - p) * (1f - p);
                        Vector2 pos = Vector2.Lerp(_flyCoinPool[i].startPos, targetLp, ease);
                        pos.y += Mathf.Sin(p * Mathf.PI) * 58f;
                        _flyCoinPool[i].rt.anchoredPosition = pos;
                        _flyCoinPool[i].rt.localScale = Vector3.one * Mathf.Lerp(1.1f, 0.85f, p);
                    }
                }
            }
            if (_goldIconRt != null)
            {
                if (_goldPunchTimer > 0f)
                {
                    _goldPunchTimer = Mathf.Max(0f, _goldPunchTimer - Time.deltaTime);
                    float s = 1f + Mathf.Sin((_goldPunchTimer / 0.16f) * Mathf.PI) * 0.30f;
                    _goldIconRt.localScale = Vector3.one * s;
                }
                else if (_goldIconRt.localScale != Vector3.one) _goldIconRt.localScale = Vector3.one;
            }
        }

        private bool WorldToOverlayLocal(Camera cam, Vector3 worldPos, out Vector2 localPos)
        {
            Vector3 sp = cam.WorldToScreenPoint(worldPos);
            // 裁掉底部导航横块区（底 8.8%）、右下任务抽屉区（右半屏底 14.2%）与顶部状态栏区（顶 6.5%），杜绝世界浮标穿帮露角
            float minY = Screen.height * 0.088f;
            float maxY = Screen.height * 0.935f;
            bool behindQuestDrawer = sp.y < Screen.height * 0.142f && sp.x > Screen.width * 0.48f;
            if (sp.z < 0.5f || sp.x < -80f || sp.x > Screen.width + 80f || sp.y < minY || sp.y > maxY || behindQuestDrawer)
            {
                localPos = Vector2.zero;
                return false;
            }
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_worldOverlayRoot, new Vector2(sp.x, sp.y), null, out localPos);
        }

        private bool ShowPooledBadge(ref int idx, Camera cam, Vector3 worldPos, string text, Color textColor, float progress01, bool isIconBubble)
        {
            if (idx >= _badgePool.Length) return false;
            if (!WorldToOverlayLocal(cam, worldPos, out Vector2 lp)) return false;
            ref var slot = ref _badgePool[idx++];
            if (!slot.go.activeSelf) slot.go.SetActive(true);
            slot.rt.anchoredPosition = lp;
            if (slot.label.text != text) slot.label.text = text;
            slot.label.color = textColor;
            slot.label.fontSize = isIconBubble ? 24 : 18;
            int lines = 1;
            int maxLineLen = 0, curLen = 0;
            for (int c = 0; c < text.Length; c++)
            {
                if (text[c] == '\n') { lines++; if (curLen > maxLineLen) maxLineLen = curLen; curLen = 0; }
                else curLen++;
            }
            if (curLen > maxLineLen) maxLineLen = curLen;

            float w = isIconBubble ? 42f : Mathf.Clamp(maxLineLen * 15f + 22f, 84f, 220f);
            float h = isIconBubble ? (progress01 >= 0f ? 48f : 42f) : (lines * 24f + (progress01 >= 0f ? 16f : 10f));
            slot.rt.sizeDelta = new Vector2(w, h);

            bool hasBar = progress01 >= 0f;
            if (slot.barRoot.activeSelf != hasBar) slot.barRoot.SetActive(hasBar);
            if (hasBar) slot.barFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(progress01), 1f);
            return true;
        }

        private void UpdateEdgeIndicators(Camera cam, ref int edgeUsed)
        {
            Vector2 rectSize = _worldOverlayRoot.rect.size;
            float halfW = rectSize.x * 0.5f - 88f;
            float halfHTop = rectSize.y * 0.5f - 170f;
            float halfHBot = rectSize.y * 0.5f - 265f;

            // V9.1 9:16 屏外主目标轻量方向箭头（优先满草卸货 / 满包上架装车 / 当前任务目标 / 第2关传送门）
            if (edgeUsed < _edgePool.Length && _gm.TryGetPrimaryGuideTarget(out Vector3 guidePos, out string guideLabel, out Color guideCol))
            {
                PlaceOffscreenEdgeArrow(cam, ref edgeUsed, guidePos, guideLabel, guideCol, "", 0, halfW, halfHTop, halfHBot);
            }

            if (_gm.SideAlerts.Count == 0) return;

            for (int i = 0; i < _gm.SideAlerts.Count && edgeUsed < _edgePool.Length; i++)
            {
                var al = _gm.SideAlerts[i];
                if (!al.hasPos) continue;
                string shortTitle = al.title.Length > 6 ? al.title.Substring(0, 6) : al.title;
                if (al.count > 1) shortTitle = shortTitle + "×" + al.count;
                Color bgCol = al.severity == "danger" ? new Color(0.75f, 0.14f, 0.14f, 0.94f)
                    : (al.severity == "info" ? new Color(0.12f, 0.44f, 0.62f, 0.94f) : new Color(0.68f, 0.42f, 0.10f, 0.94f));
                PlaceOffscreenEdgeArrow(cam, ref edgeUsed, al.worldPos, shortTitle, bgCol, al.uid, i + 1, halfW, halfHTop, halfHBot);
            }
        }

        private void PlaceOffscreenEdgeArrow(Camera cam, ref int edgeUsed, Vector3 worldPos, string shortTitle, Color bgCol,
            string alertUid, int stackOffsetIdx, float halfW, float halfHTop, float halfHBot)
        {
            if (edgeUsed >= _edgePool.Length) return;
            Vector3 sp = cam.WorldToScreenPoint(worldPos);
            if (sp.z < 0f) { sp.x = Screen.width - sp.x; sp.y = Screen.height - sp.y; }
            bool onScreen = sp.z > 0.5f && sp.x > 60f && sp.x < Screen.width - 60f && sp.y > 140f && sp.y < Screen.height - 160f;
            if (onScreen) return;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(_worldOverlayRoot, new Vector2(sp.x, sp.y), null, out Vector2 lp);
            float dx = lp.x, dy = lp.y;
            float angle = Mathf.Atan2(-dy, dx) * Mathf.Rad2Deg;
            string arrow = (angle >= -22.5f && angle < 22.5f) ? "▶"
                : (angle >= 22.5f && angle < 67.5f) ? "↘"
                : (angle >= 67.5f && angle < 112.5f) ? "▼"
                : (angle >= 112.5f && angle < 157.5f) ? "↙"
                : (angle >= -67.5f && angle < -22.5f) ? "↗"
                : (angle >= -112.5f && angle < -67.5f) ? "▲"
                : (angle >= -157.5f && angle < -112.5f) ? "↖" : "◀";

            float tx = Mathf.Abs(dx) > 0.01f ? halfW / Mathf.Abs(dx) : 999f;
            float ty = Mathf.Abs(dy) > 0.01f ? (dy > 0f ? halfHTop : halfHBot) / Mathf.Abs(dy) : 999f;
            float t = Mathf.Min(tx, ty);
            Vector2 clamped = new Vector2(
                Mathf.Clamp(dx * t, -halfW, halfW),
                Mathf.Clamp(dy * t - stackOffsetIdx * 44f, -halfHBot, halfHTop));

            ref var slot = ref _edgePool[edgeUsed++];
            if (!slot.go.activeSelf) slot.go.SetActive(true);
            slot.rt.anchoredPosition = clamped;
            slot.alertUid = alertUid;
            slot.peekWorldPos = worldPos;
            slot.hasPeekPos = true;
            _hudSb.Length = 0;
            _hudSb.Append(arrow).Append(' ').Append(shortTitle);
            string txt = _hudSb.ToString();
            if (slot.label.text != txt) slot.label.text = txt;
            slot.bg.color = bgCol;
        }

        // ---- UGUI Builder Primitives ----
        private RectTransform CreateEmptyRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        private RectTransform CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = color;
            return rt;
        }

        private RectTransform CreateRow(Transform parent, string name, float prefHeight)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var hl = go.GetComponent<HorizontalLayoutGroup>();
            hl.spacing = 8;
            hl.childControlWidth = true;
            hl.childControlHeight = true;
            hl.childForceExpandWidth = false;
            go.GetComponent<LayoutElement>().preferredHeight = prefHeight;
            return go.GetComponent<RectTransform>();
        }

        private Text CreateText(Transform parent, string text, Color color, int fontSize, TextAnchor align, bool bestFit = true, int minSize = 14)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = _font;
            t.text = text;
            t.color = color;
            t.fontSize = fontSize;
            t.alignment = align;
            t.fontStyle = FontStyle.Bold;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = bestFit;
            t.resizeTextMinSize = Mathf.Max(10, minSize);
            t.resizeTextMaxSize = Mathf.Max(minSize, fontSize);
            var le = go.AddComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            return t;
        }

        private Text CreatePillText(Transform parent, string text, Color color, int fontSize, int minSize = 13, float flexWidth = 1f)
        {
            var bg = CreatePanel(parent, "Pill", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.12f, 0.08f, 0.05f, 0.85f));
            var le = bg.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = flexWidth;
            le.minWidth = 60f;
            var t = CreateText(bg, text, color, fontSize, TextAnchor.MiddleCenter, bestFit: true, minSize: minSize);
            t.rectTransform.anchorMin = Vector2.zero;
            t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = new Vector2(8f, 3f);
            t.rectTransform.offsetMax = new Vector2(-8f, -3f);
            return t;
        }

        // Style2：所有按钮统一走 UIStyle2Factory 的果冻皮肤，禁止再手写纯色直角 Image。
        // 旧签名保留以兼容全部存量调用点；bgColor 仅用于推断皮肤，txtColor ≠ 白时染 TMP 标签色。
        private Button CreateButton(Transform parent, string text, Color bgColor, Color txtColor, int fontSize, Action onClick, float fixedWidth = 0f, float flexWidth = 0.8f)
        {
            var skin = UIStyle2Factory.SkinFromTint(bgColor);
            float width = fixedWidth > 0f ? fixedWidth : 240f;
            var btn = UIStyle2Factory.JellyButton(parent, "Btn_" + text, text, skin,
                onClick != null ? new UnityAction(onClick) : (UnityAction)null,
                new Vector2(width, 64f), fontSize: fontSize);
            var le = btn.gameObject.GetComponent<LayoutElement>();
            if (le == null) le = btn.gameObject.AddComponent<LayoutElement>();
            if (fixedWidth > 0f)
            {
                le.preferredWidth = fixedWidth;
                le.minWidth = fixedWidth;
                le.flexibleWidth = 0f;
            }
            else
            {
                le.flexibleWidth = flexWidth;
                le.minWidth = 80f;
            }
            var label = btn.GetComponentInChildren<TMP_Text>();
            if (label != null && txtColor != Color.white) label.color = txtColor;
            return btn;
        }
    }
}
