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
    public class RanchUIManager : MonoBehaviour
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

        // 顶部单行状态栏（纯白圆角胶囊，总高 ≤ 屏高 7%）
        private TMP_Text _txtClock;
        private TMP_Text _txtGold;
        private TMP_Text _txtDiamonds;
        private TMP_Text _txtStar;
        private Image _iconDayNight;

        // 左上任务胶囊（三段式：图标 + 文字/进度条 + 固定宽领奖钮，防重叠）
        private TMP_Text _txtQuest;
        private JellyUGUI.ProgressBar _questBar;
        private RectTransform _questClaimRt;
        private Image _questClaimBg;
        private TMP_Text _txtQuestClaim;
        private float _questPulse;

        // 右侧悬浮圆形入口（最多常驻 2 枚：旅游团巴士 + 视角切换）
        private GameObject _busBadgeGo;
        private TMP_Text _txtBusBadge;
        private Image _btnBusBg;

        // 底部库存栏（浮动白底圆角卡槽：图标 + 紧凑数字）
        private GameObject _invBar;
        private TMP_Text _txtGrassBin;
        private TMP_Text _txtCargoBag;
        private TMP_Text _txtWarehouse;
        private struct InvProdSlot { public GameObject go; public TMP_Text txt; public int cache; public bool cacheOn; }
        private InvProdSlot[] _prodSlots = new InvProdSlot[ProductMeta.Count];

        // Toast（奶白胶囊）
        private GameObject _toastObj;
        private TMP_Text _txtToast;

        // 零 GC 数值缓存（事件驱动：仅变化时写 TMP）
        private int _cDay = -1, _cHour = -1, _cMin = -1, _cGold = -1, _cDiamonds = -1, _cStar = -1;
        private bool _cNight;
        private bool _cBusBadge;
        private int _cGrassCur = -1, _cGrassMax = -1, _cBagCur = -1, _cBagMax = -1, _cWareCur = -1, _cWareMax = -1;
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
        }
        private PooledBadge[] _badgePool;
        private PooledPopup[] _popupPool;
        private PooledEdgeIndicator[] _edgePool;

        private void Start()
        {
            _gm = RanchGameManager.Instance;
            if (_gm == null) _gm = FindObjectOfType<RanchGameManager>();
            LoadChineseFont();
            EnsureEventSystem();
            BuildCanvasUI();
            BuildWorldOverlayPools();
            _popupHost = JellyPopupHost.Create(_gm); // 独立顶层 PopupCanvas（场景根级，Overlay + sortingOrder 100）
            ApplySafeArea(force: true);
            if (_gm != null) _gm.OnUiDirty += RefreshModalIfOpen;
        }

        private void OnDestroy()
        {
            if (_gm != null) _gm.OnUiDirty -= RefreshModalIfOpen;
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

            // Ironclad UGUI Multi-Resolution Rule: 1080x1920 + Expand ensures logical canvas is ALWAYS >= 1080w and >= 1920h
            // across 20:9 narrow phones, 9:16 standard phones, and 3:4 tablets with zero horizontal/vertical clipping.
            var scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            cGo.AddComponent<GraphicRaycaster>();

            RectTransform canvasRoot = cGo.GetComponent<RectTransform>();

            // SafeArea container for all HUD elements
            _safeAreaRoot = CreateEmptyRect(canvasRoot, "SafeAreaRoot", Vector2.zero, Vector2.one);

            // ============ 糖果果冻风 HUD（方案二）============
            BuildJellyTopStatusBar();   // 顶部单行状态栏（≤ 屏高 7%）
            BuildJellyQuestCapsule();     // 左上任务胶囊（≤ 屏宽 50%）
            BuildJellyRightFloats();      // 右侧悬浮圆形入口（≤ 2 枚）
            BuildJellyBottomInventory();  // 底部去文字化库存栏（图标 + 紧凑数字）
            BuildJellyToast();            // 奶白 Toast 胶囊

            // 1b. Collapsible Top-Right Settings / Debug Drawer (3-tier camera zoom + status + debug tools)
            var dbgRt = CreatePanel(_safeAreaRoot, "DebugDrawer", new Vector2(0.02f, 1f), new Vector2(0.98f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -84f), new Vector2(0f, 192f), new Color(0.14f, 0.10f, 0.06f, 0.95f));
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
            CreateButton(dbgBtnRow, "全开", new Color(0.45f, 0.34f, 0.20f), Color.white, 20, () => _gm?.DebugUnlockAllChapters());
            CreateButton(dbgBtnRow, "重置", new Color(0.58f, 0.24f, 0.20f), Color.white, 20, () => { _debugDrawer.SetActive(false); _gm?.ResetToInitialState(); });
#endif
            _debugDrawer.SetActive(false);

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
        // 糖果果冻风 HUD 构建（方案二：清新糖果果冻风，单 Atlas + 单 TMP 材质）
        // ==================================================================

        /// <summary>顶部单行状态栏：星级 / 昼夜时钟 / 金币 / 钻石 + 天赋·设置圆形果冻钮（高 96 ≤ 屏高 7%）。</summary>
        private void BuildJellyTopStatusBar()
        {
            var bar = JellyUGUI.Rect(_safeAreaRoot, "TopStatusBar",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -24f), new Vector2(300f, 96f));
            var bg = bar.gameObject.AddComponent<Image>();
            bg.sprite = JellyUITheme.Card;
            bg.color = Color.white;
            if (JellyUITheme.Card != null && JellyUITheme.Card.border != Vector4.zero) bg.type = Image.Type.Sliced;
            bar.gameObject.AddComponent<LayoutElement>().preferredHeight = 96f;
            var h = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter;
            h.padding = new RectOffset(14, 14, 0, 0);
            h.spacing = 10;
            h.childControlWidth = true;
            h.childControlHeight = false;
            h.childForceExpandWidth = false;
            var csf = bar.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            var starPill = JellyUGUI.Pill(bar, "StarPill", "Icon_Star", JellyUITheme.GoldDark,
                "", JellyUITheme.TextNavy, 74f, 26f, 34f);
            _txtStar = starPill.GetComponentInChildren<TMP_Text>();

            var clockPill = JellyUGUI.Pill(bar, "ClockPill", "Icon_Sun", JellyUITheme.RibbonOrange,
                "", JellyUITheme.TextNavy, 74f, 26f, 34f);
            _txtClock = clockPill.GetComponentInChildren<TMP_Text>();
            var clockIconTr = clockPill.transform.Find("Icon_Icon_Sun");
            if (clockIconTr != null) _iconDayNight = clockIconTr.GetComponent<Image>();

            var goldPill = JellyUGUI.Pill(bar, "GoldPill", "Icon_Coin", new Color(1f, 0.722f, 0.18f), // #FFB82E 金黄硬币
                "", JellyUITheme.TextNavy, 74f, 26f, 34f);
            _txtGold = goldPill.GetComponentInChildren<TMP_Text>();

            var gemPill = JellyUGUI.Pill(bar, "GemPill", "Icon_Gem", JellyUITheme.RibbonBlue,
                "", JellyUITheme.TextNavy, 74f, 26f, 34f);
            _txtDiamonds = gemPill.GetComponentInChildren<TMP_Text>();

            // 弹性间隔：把右侧圆形按钮推到最右
            var spacer = new GameObject("Spacer", typeof(RectTransform));
            spacer.transform.SetParent(bar, false);
            var sle = spacer.AddComponent<LayoutElement>();
            sle.flexibleWidth = 1f;
            sle.minWidth = 24f;

            // 天赋钮与设置钮同肤（BtnGrayBlue），视觉 76×76，LayoutElement 留 84（上下各 4px 内边距，不顶出胶囊）
            var talentBtn = UIStyle2Factory.JellyButton(bar, "BtnTalent", "", UIStyle2Factory.BtnSkin.Grey,
                () => _gm?.OpenModal(RanchModalType.Talent), new Vector2(76f, 76f), fontSize: 0f,
                iconName: "Icon_Medal", iconSize: 42f);
            var tle = talentBtn.gameObject.AddComponent<LayoutElement>();
            tle.preferredWidth = 84f; tle.preferredHeight = 84f; tle.flexibleWidth = 0f;

            var setBtn = UIStyle2Factory.JellyButton(bar, "BtnSettings", "", UIStyle2Factory.BtnSkin.Grey,
                ToggleDebugDrawer, new Vector2(76f, 76f), fontSize: 0f,
                iconName: "Icon_Gear", iconSize: 42f);
            var gble = setBtn.gameObject.AddComponent<LayoutElement>();
            gble.preferredWidth = 84f; gble.preferredHeight = 84f; gble.flexibleWidth = 0f;
            var setLabel = setBtn.GetComponentInChildren<TMP_Text>();
            if (setLabel != null) setLabel.color = JellyUITheme.TextGrayBlue;
        }

        private void ToggleDebugDrawer()
        {
            if (_debugDrawer == null) return;
            _debugDrawer.SetActive(!_debugDrawer.activeSelf);
            if (_debugDrawer.activeSelf) RefreshZoomTierButtons();
        }

        /// <summary>左上任务胶囊（560×96，三段式）：左图标 + 中(任务文字/绿进度条) + 右侧固定宽暖橙领奖钮。</summary>
        private void BuildJellyQuestCapsule()
        {
            var cap = JellyUGUI.Rect(_safeAreaRoot, "QuestCapsule",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -128f), new Vector2(560f, 96f));
            var bg = cap.gameObject.AddComponent<Image>();
            bg.sprite = JellyUITheme.Card;
            bg.color = Color.white;
            if (JellyUITheme.Card != null && JellyUITheme.Card.border != Vector4.zero) bg.type = Image.Type.Sliced;

            var h = cap.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter;
            h.padding = new RectOffset(12, 12, 0, 0);
            h.spacing = 10;
            h.childControlWidth = true;
            h.childControlHeight = false;
            h.childForceExpandWidth = false;

            var icon = JellyUGUI.Icon(cap, "Icon_Medal", JellyUITheme.RibbonOrange, Vector2.zero,
                new Vector2(46f, 46f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            var ile = icon.gameObject.AddComponent<LayoutElement>();
            ile.preferredWidth = 46f; ile.preferredHeight = 46f; ile.flexibleWidth = 0f;

            var mid = JellyUGUI.Rect(cap, "Mid", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var mle = mid.gameObject.AddComponent<LayoutElement>();
            mle.flexibleWidth = 1f;
            mle.minWidth = 100f;
            var v = mid.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 6;
            v.childControlWidth = true;
            v.childControlHeight = false;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;

            var questRow = JellyUGUI.Rect(mid, "QuestRow", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 30f));
            questRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 30f;
            var qh = questRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            qh.spacing = 8;
            qh.childAlignment = TextAnchor.MiddleCenter;
            qh.childControlWidth = true;
            qh.childControlHeight = false;
            qh.childForceExpandWidth = false;
            // 上行任务文字：字号略缩 + AutoSize，避免过早省略为 "..."
            _txtQuest = JellyUGUI.Text(questRow, "QuestText", "", JellyUITheme.TextNavy, 21f, TextAlignmentOptions.MidlineLeft,
                autoSize: true);
            _txtQuest.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            // 下行绿色进度条：12–14px 高，与文字上下分离互不遮挡
            var barRoot = JellyUGUI.Rect(mid, "BarRoot", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 14f));
            barRoot.gameObject.AddComponent<LayoutElement>().preferredHeight = 14f;
            _questBar = JellyUGUI.MakeProgress(barRoot, "QuestBar", Vector2.zero, Vector2.zero);
            var trackRt = (RectTransform)_questBar.fillRt.parent;
            trackRt.anchorMin = Vector2.zero; trackRt.anchorMax = Vector2.one;
            trackRt.offsetMin = Vector2.zero; trackRt.offsetMax = Vector2.zero;
            _questBar.fill.color = JellyUITheme.GrassGreen;

            var claim = JellyUGUI.JellyButton(cap, "BtnClaim", "", JellyUITheme.BtnOrange,
                () => _gm?.ClickQuestCard(), new Vector2(118f, 68f), fontSize: 26f);
            var cle = claim.gameObject.AddComponent<LayoutElement>();
            cle.preferredWidth = 118f; cle.preferredHeight = 68f; cle.flexibleWidth = 0f;
            _questClaimRt = (RectTransform)claim.transform;
            _questClaimBg = claim.GetComponent<Image>();
            _txtQuestClaim = claim.GetComponentInChildren<TMP_Text>();
        }

        /// <summary>右侧悬浮圆形入口（最多常驻 2 枚）：Style2_SideIconButton 统一圆角果冻底板——
        /// 橙色旅游团巴士（x2 角标）+ 蓝色视角切换相机。</summary>
        private void BuildJellyRightFloats()
        {
            var busBtn = UIStyle2Factory.SideIconButton(_safeAreaRoot, "FloatBus", "Icon_TourBus",
                UIStyle2Factory.BtnSkin.Orange,
                () => _gm?.OpenAdConfirm("tour_bus", false, "🚌 召唤旅游团 (14位游客)", "仅限白天 08:00–18:00 可用：立刻召唤 14 位游客进店扫货！"),
                108f);
            var brt = (RectTransform)busBtn.transform;
            brt.anchorMin = new Vector2(1f, 0.55f); brt.anchorMax = new Vector2(1f, 0.55f);
            brt.pivot = new Vector2(1f, 0.5f);
            brt.anchoredPosition = new Vector2(-44f, 66f); // 右边距 +28px，防 x2 角标被裁切
            _btnBusBg = busBtn.GetComponent<Image>();

            // x2 角标（激励可用时常显）
            _txtBusBadge = UIStyle2Factory.EnsureBadge(busBtn, "x2");
            _busBadgeGo = _txtBusBadge.transform.parent.gameObject;
            _busBadgeGo.SetActive(false);

            var camBtn = UIStyle2Factory.SideIconButton(_safeAreaRoot, "FloatCam", "Icon_Camera",
                UIStyle2Factory.BtnSkin.Blue,
                () => { _gm?.Bindings?.cameraFollow?.CycleZoom(); RefreshZoomTierButtons(); },
                108f);
            var crt = (RectTransform)camBtn.transform;
            crt.anchorMin = new Vector2(1f, 0.55f); crt.anchorMax = new Vector2(1f, 0.55f);
            crt.pivot = new Vector2(1f, 0.5f);
            crt.anchoredPosition = new Vector2(-44f, -66f);
        }

        /// <summary>底部去文字化库存栏：浮动白底圆角卡槽，仅「图标 + 紧凑数字」（左手区留给隐藏式虚拟摇杆）。</summary>
        private void BuildJellyBottomInventory()
        {
            // 88% 屏宽（左右各留 ~64px @1080p），贴底边 36px 安全边距，槽位等宽分配
            var inv = JellyUGUI.Rect(_safeAreaRoot, "BottomInvBar",
                new Vector2(0.06f, 0f), new Vector2(0.94f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 36f), new Vector2(0f, 104f));
            var bg = inv.gameObject.AddComponent<Image>();
            bg.sprite = JellyUITheme.Card;
            bg.color = Color.white;
            if (JellyUITheme.Card != null && JellyUITheme.Card.border != Vector4.zero) bg.type = Image.Type.Sliced;
            inv.gameObject.AddComponent<LayoutElement>().preferredHeight = 104f;
            var h = inv.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter;
            h.padding = new RectOffset(16, 16, 0, 0);
            h.spacing = 22;
            h.childControlWidth = true;
            h.childControlHeight = false;
            h.childForceExpandWidth = true;

            _txtGrassBin = MakeInvSlot(inv, "Icon_Hay", JellyUITheme.GrassGreen);
            _txtCargoBag = MakeInvSlot(inv, "Icon_Backpack", JellyUITheme.RibbonOrange);
            _txtWarehouse = MakeInvSlot(inv, "Icon_Barn", new Color(0.72f, 0.52f, 0.32f));

            string[] prodIcons = { null, "Icon_Egg", "Icon_Cake", "Icon_Wool", "Icon_Sweater", "Icon_Milk", "Icon_Cheese" };
            for (int i = 0; i < ProductMeta.Count; i++)
            {
                if (prodIcons[i] == null) continue;
                var slotTxt = MakeInvSlot(inv, prodIcons[i], ProductMeta.Colors[i]);
                _prodSlots[i].go = slotTxt.transform.parent.gameObject;
                _prodSlots[i].txt = slotTxt;
                _prodSlots[i].cache = -1;
                _prodSlots[i].go.SetActive(false);
            }
            _invBar = inv.gameObject;
        }

        private TMP_Text MakeInvSlot(Transform parent, string icon, Color tint)
        {
            var root = JellyUGUI.Rect(parent, "Slot_" + icon, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 60f));
            var sle = root.gameObject.AddComponent<LayoutElement>();
            sle.preferredWidth = 210f; sle.flexibleWidth = 1f; // 等宽槽位
            var h = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 6;
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = true;
            h.childControlHeight = false;
            h.childForceExpandWidth = false;
            var ic = JellyUGUI.Icon(root, icon, tint, Vector2.zero, new Vector2(48f, 48f),
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            var ile = ic.gameObject.AddComponent<LayoutElement>();
            ile.preferredWidth = 48f; ile.preferredHeight = 48f; ile.flexibleWidth = 0f;
            var txt = JellyUGUI.Text(root, "Num", "0/0", JellyUITheme.TextNavy, 26f, TextAlignmentOptions.Left,
                autoSize: true); // 防 "20/20" 变 "..."：空间不足自动缩字号
            txt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0f;
            return txt;
        }

        /// <summary>奶白 Toast 胶囊（居中上方，轻量提示）。</summary>
        private void BuildJellyToast()
        {
            var t = JellyUGUI.Rect(_safeAreaRoot, "ToastPill",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -246f), new Vector2(560f, 64f));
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
            _uiRefreshTimer -= Time.deltaTime;
            if (_uiRefreshTimer > 0f) return;
            _uiRefreshTimer = 0.15f;

            UpdateHudTexts();
            UpdateQuestCardUI();
            UpdateModalVisibility();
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
            var sc = _gm.GetRanchStarCfg();
            JellyUGUI.SetInt(_txtStar, ref _cStar, sc.star);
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

            // ---- 日结横幅已迁出主界面：由 DailySummaryPopup 自动承接（见 JellyPopupHost.Tick）----

            // ---- 右侧旅游团 x2 角标（激励可用时常显）----
            var qb = _gm.Ads != null ? _gm.Ads.CheckQuota("tour_bus", false) : default;
            if (qb.Available != _cBusBadge)
            {
                _cBusBadge = qb.Available;
                if (_busBadgeGo != null) _busBadgeGo.SetActive(qb.Available);
            }

            // ---- 底部库存栏（图标 + 紧凑数字，逐槽零 GC 更新）----
            if (_invBar != null)
                _invBar.SetActive(!_gm.IsBottomSheetModal());
            JellyUGUI.SetInt2(_txtGrassBin, ref _cGrassCur, _gm.PlayerGrass, ref _cGrassMax, _gm.GetMaxGrassBin());
            JellyUGUI.SetInt2(_txtCargoBag, ref _cBagCur, _gm.GetTotalBagCount(), ref _cBagMax, _gm.GetMaxCargoBag());
            JellyUGUI.SetInt2(_txtWarehouse, ref _cWareCur, _gm.GetWarehouseTotal(), ref _cWareMax, _gm.WarehouseCap);
            for (int i = 0; i < _prodSlots.Length; i++)
            {
                var slot = _prodSlots[i];
                if (slot.go == null) continue;
                int cnt = _gm.PlayerBag[i];
                bool on = cnt > 0;
                if (slot.cacheOn != on)
                {
                    slot.cacheOn = on;
                    slot.go.SetActive(on);
                }
                if (on)
                {
                    int c = slot.cache;
                    JellyUGUI.SetIntPrefixed(slot.txt, ref c, cnt, '×');
                    slot.cache = c;
                }
                _prodSlots[i] = slot;
            }

            // ---- Toast ----
            bool showToast = _gm.ToastTimer > 0f && !string.IsNullOrEmpty(_gm.ToastMessage);
            if (_toastObj.activeSelf != showToast) _toastObj.SetActive(showToast);
            if (showToast) JellyUGUI.SetTextCached(_txtToast, ref _cToast, _gm.ToastMessage);
        }

        private void UpdateQuestCardUI()
        {
            var q = _gm.GetActiveQuest();
            if (q == null)
            {
                if (!_cQuestDone)
                {
                    _cQuestDone = true;
                    _txtQuest.SetText("🏆 全章节通关 · ★" + _gm.RanchStar + " " + _gm.GetRanchStarCfg().name + " · 第2关已解锁！");
                }
                JellyUGUI.SetProgress(ref _questBar, 1f);
                if (_questClaimRt.gameObject.activeSelf) _questClaimRt.gameObject.SetActive(false);
                _cQuestReady = false;
                return;
            }

            Vector2Int p = q.progressFn(_gm);
            bool ready = p.x >= p.y;
            float ratio = Mathf.Clamp01(p.x / (float)Mathf.Max(1, p.y));

            // 事件驱动：章节目标 / 进度 / 奖励任一变化才重建文本
            int qIdx = _gm.QuestIdx;
            if (_cQuestIdx != qIdx || _cQuestX != p.x || _cQuestY != p.y || _cQuestGold != q.gold || _cQuestReady != ready || _cQuestDone)
            {
                _cQuestIdx = qIdx; _cQuestX = p.x; _cQuestY = p.y; _cQuestGold = q.gold; _cQuestReady = ready; _cQuestDone = false;
                _txtQuest.SetText("第" + q.ch + "章(" + q.step + ") " + q.text + " (" + p.x + "/" + p.y + ")");
                if (_txtQuestClaim != null) _txtQuestClaim.SetText("+" + q.gold);
            }
            JellyUGUI.SetProgress(ref _questBar, ratio);

            // 领奖钮：达成时出现并轻微呼吸弹跳，领完平滑切换下一条（ClickQuestCard 内部推进）
            if (_questClaimRt != null)
            {
                if (_questClaimRt.gameObject.activeSelf != ready)
                    _questClaimRt.gameObject.SetActive(ready);
                if (ready)
                {
                    _questPulse += 0.15f;
                    float s = 1f + 0.06f * Mathf.Sin(_questPulse * 6.28f);
                    _questClaimRt.localScale = new Vector3(s, s, 1f);
                }
                else
                {
                    _questClaimRt.localScale = Vector3.one;
                }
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
            if (_gm == null || !_gm.AnyModalOpen()) { if (_modalBackdrop != null) _modalBackdrop.SetActive(false); return; }
            if (JellyPopupHost.IsPopupModal(_gm)) return; // 弹窗接管，不重建 BottomSheet 内容
            _modalBackdrop.SetActive(true);
            _builtModalType = _gm.ActiveModal;
            _builtModalArg = _gm.ActivePenKey ?? _gm.ActiveHelperRole ?? _gm.PendingAdSlot ?? "";

            UpdateModalCardGeometry(_gm.IsBottomSheetModal());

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
            }

            if (_modalScroll != null) _modalScroll.verticalNormalizedPosition = 1f;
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
                btnIcon: "Icon_Coin", iconName: aniIcon);

            int expCost = pen.level < 2 ? pen.cfg.expand_costs[pen.level + 1] : 0;
            int nextCap = pen.level < 2 ? RanchGameplayRules.GetPenAnimalCapacity(pen.cfg.animal_caps, pen.level + 1) : cap;
            // 扩建升级已升级为独立果冻弹窗 PenUpgradePopup（草绿缎带 + 预览 + 数值对比胶囊）
            AddModalRow($"📐 扩建至 Lv.{Mathf.Min(3, pen.level + 2)}/3 (上限 {nextCap} 只)", pen.level >= 2 ? "已满级" : $"扩建 {expCost}G",
                pen.level < 2 && _gm.Gold >= expCost, () => { _gm.CloseModal(); _gm.OpenModal(RanchModalType.PenExpand, penKey); },
                btnIcon: "Icon_Coin");

            int qCost = pen.qtyLv < 4 ? pen.cfg.qty_upgrade_costs[pen.qtyLv] : 0;
            AddModalRow($"📦 产出倍率 ×{pen.qtyLv}/4 (固耗 {pen.cfg.grass_per_eat} 草)", pen.qtyLv >= 4 ? "已满级" : $"升级 {qCost}G",
                pen.qtyLv < 4 && _gm.Gold >= qCost, () => _gm.TryUpgradePenQty(penKey),
                btnIcon: "Icon_Coin");

            string rId = "pen_" + penKey;
            var grp = _gm.GetHelperGroup(rId);
            if (grp != null)
            {
                int hCost = Mathf.RoundToInt(grp.cfg.first_hire_cost * Mathf.Pow(_gm.SSOT.helpers.hire_cost_mult, grp.count));
                AddModalRow($"🧑‍🌾 {grp.cfg.name} ({grp.count}/{grp.cfg.max_count}人 · 日薪{grp.cfg.daily_wage}G)",
                    grp.count >= grp.cfg.max_count ? "已满编" : $"雇佣 {hCost}G", grp.count < grp.cfg.max_count && _gm.Gold >= hCost, () => _gm.TryHireHelper(rId),
                    btnIcon: "Icon_Coin");
            }
        }

        private void BuildHelperModal(string roleId)
        {
            var grp = _gm.GetHelperGroup(roleId); if (grp == null) return;
            _txtModalTitle.text = $"👷 {grp.cfg.name} ({grp.count}/{grp.cfg.max_count}人)";
            _txtModalSub.text = $"08:00–20:00 在岗 · 基础日薪 {grp.cfg.daily_wage}G/人";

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
            }
        }

        private void BuildWarehouseModal()
        {
            _txtModalTitle.text = $"🏚️ 牧场谷仓 & 人力中心 Lv.{_gm.WarehouseLevel} ({_gm.GetWarehouseTotal()}/{_gm.WarehouseCap})";
            _txtModalSub.text = "合并仓库存货/扩容 与 牧场人力招募（割草工/工坊技工/兽医/保安）";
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

            // Merged Ranch HR Center (Mower Worker, Workshop Tech, Vet, Security)
            string[] hrRoles = { "mower", "workshop", "vet", "security" };
            for (int r = 0; r < hrRoles.Length; r++)
            {
                string role = hrRoles[r];
                var grp = _gm.GetHelperGroup(role);
                if (grp == null) continue;
                int hCost = Mathf.RoundToInt(grp.cfg.first_hire_cost * Mathf.Pow(_gm.SSOT.helpers.hire_cost_mult, grp.count));
                bool full = grp.count >= grp.cfg.max_count;
                AddModalRow($"👷 {grp.cfg.name} ({grp.count}/{grp.cfg.max_count}人 · Lv.{grp.speedLv})",
                    full ? "已满编" : $"招募 {hCost}G", !full && _gm.Gold >= hCost, () => _gm.TryHireHelper(role));
            }
        }

        private void BuildTalentModal()
        {
            _txtModalTitle.text = $"💎 永久跨关天赋 · 当前 {_gm.Diamonds} 💎";
            _txtModalSub.text = "500 钻永久科技树 · 跨关保留生效";
            var tr = _gm.SSOT.wholesale_and_diamonds.cross_stage_talents.trees;
            AddTalentRow("speed", "⚡ " + tr.speed.name + " (移速+10%/级)", _gm.TalentSpeed, tr.speed);
            AddTalentRow("wage", "🧾 " + tr.wage.name + " (日薪-10%/级)", _gm.TalentWage, tr.wage);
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
            AddModalInfoText($"💰 当日营业额：+{_gm.LastSettleRev}G", new Color(0.16f, 0.48f, 0.14f), 28, TextAnchor.MiddleLeft, 50f);
            AddModalInfoText($"🏆 历史最高日营业额：{_gm.BestDailyRevenue}G{(isRec ? "  🆕新纪录！" : "")}", new Color(0.75f, 0.45f, 0.05f), 28, TextAnchor.MiddleLeft, 50f);
            AddModalInfoText($"👷 雇员总日薪：-{_gm.LastSettleWages}G", new Color(0.75f, 0.22f, 0.18f), 26, TextAnchor.MiddleLeft, 48f);
            AddModalInfoText($"📈 单日净利润：{_gm.LastSettleNet}G  |  💎 获钻 +{_gm.LastSettleDiamonds}", new Color(0.20f, 0.20f, 0.20f), 26, TextAnchor.MiddleLeft, 50f);
            int minNetPerMin = _gm.SSOT.time_and_progression.stage2_gate.min_net_per_min;
            AddModalInfoText($"🏆 第2关门槛：完成度 {_gm.GetStageCompletionPct()}%/75% · 每分净利 {_gm.GetLastSettlementNetPerMinute()}/{minNetPerMin}G", new Color(0.42f, 0.26f, 0.08f), 24, TextAnchor.MiddleLeft, 56f);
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
                    if (_gm != null && !string.IsNullOrEmpty(_edgePool[slotIdx].alertUid))
                        _gm.ClickSideAlert(_edgePool[slotIdx].alertUid);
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
        }

        private void LateUpdate()
        {
            if (_worldOverlayRoot == null || _gm == null || _gm.SSOT == null) return;
            bool hideAll = _gm.AnyModalOpen();
            if (_worldOverlayRoot.gameObject.activeSelf == hideAll)
                _worldOverlayRoot.gameObject.SetActive(!hideAll);
            if (hideAll) return;

            Camera cam = Camera.main;
            if (cam == null) return;

            int badgeUsed = 0;
            int popupUsed = 0;
            int edgeUsed = 0;

            // 1. Active Progressive Ground Pads (only show progress/prompt when holding or dynamic unlock pad)
            var pads = _gm.ActivePads;
            for (int i = 0; i < pads.Count && badgeUsed < _badgePool.Length; i++)
            {
                var p = pads[i];
                bool holding = _gm.ActivePadHoldId == p.id && _gm.ActivePadHoldProgress > 0.01f;
                if (!holding && !p.id.StartsWith("plot_")) continue;
                string txt = holding ? $"{p.label} {Mathf.RoundToInt(_gm.ActivePadHoldProgress * 100)}%" : $"{p.label}\n{p.sub}";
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

            // 5. Wholesale Truck Order Board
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
        }

        private bool WorldToOverlayLocal(Camera cam, Vector3 worldPos, out Vector2 localPos)
        {
            Vector3 sp = cam.WorldToScreenPoint(worldPos);
            if (sp.z < 0.5f || sp.x < -80f || sp.x > Screen.width + 80f || sp.y < -40f || sp.y > Screen.height + 40f)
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
            if (_gm.SideAlerts.Count == 0) return;
            Vector2 rectSize = _worldOverlayRoot.rect.size;
            float halfW = rectSize.x * 0.5f - 88f;
            float halfHTop = rectSize.y * 0.5f - 170f;
            float halfHBot = rectSize.y * 0.5f - 120f;

            for (int i = 0; i < _gm.SideAlerts.Count && edgeUsed < _edgePool.Length; i++)
            {
                var al = _gm.SideAlerts[i];
                Vector3 sp = al.hasPos ? cam.WorldToScreenPoint(al.worldPos) : new Vector3(Screen.width, Screen.height * 0.3f, 1f);
                if (sp.z < 0f) { sp.x = Screen.width - sp.x; sp.y = Screen.height - sp.y; }
                bool onScreen = sp.z > 0.5f && sp.x > 60f && sp.x < Screen.width - 60f && sp.y > 110f && sp.y < Screen.height - 160f;
                if (onScreen) continue;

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
                    Mathf.Clamp(dy * t - i * 44f, -halfHBot, halfHTop));

                ref var slot = ref _edgePool[edgeUsed++];
                if (!slot.go.activeSelf) slot.go.SetActive(true);
                slot.rt.anchoredPosition = clamped;
                slot.alertUid = al.uid;
                string shortTitle = al.title.Length > 6 ? al.title.Substring(0, 6) : al.title;
                string txt = $"{arrow} {shortTitle}{(al.count > 1 ? $"×{al.count}" : "")}";
                if (slot.label.text != txt) slot.label.text = txt;
                slot.bg.color = al.severity == "danger" ? new Color(0.75f, 0.14f, 0.14f, 0.94f)
                    : (al.severity == "info" ? new Color(0.12f, 0.44f, 0.62f, 0.94f) : new Color(0.68f, 0.42f, 0.10f, 0.94f));
            }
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
