using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CozyMowRanch
{
    /// <summary>
    /// 9:16 全局天赋弹窗（蓝钻 + 关卡上限双锁）：
    /// - 托管于根级 PopupCanvas（sortingOrder 100 > 主 HUD / 任务抽屉 sortingOrder 10），全屏遮罩杜绝压边误触；
    /// - 顶部薄荷绿糖果渐变横幅（嫩芽图标 + 「全局天赋」+ 右上角红叉关闭）；
    /// - 固定关卡上限状态条（当前：第 X 关 · 上限 Lv.2X | 通关第 X+1 关解锁 Lv.2(X+1)）；
    /// - 3 组纵向滚动卡片（效率与移动 / 牧场与产线 / 商业与经济），完整区分 3 种状态（可升级 / 本关上限锁 / 高阶预告灰化）；
    /// - 底部吸底补钻条（「钻石不足？」+ 亮橙色「免费领 25 钻」激励视频按钮，与顶部蓝钻 + 共用冷却）；
    /// - 全程复用 1024×1024 单图集与统一 TMP 材质，StringBuilder + 状态缓存零每帧 GC。
    /// </summary>
    public class TalentUpgradePopup : BasePopupView
    {
        struct TalentCardView
        {
            public TalentType type;
            public CanvasGroup canvasGroup;
            public Image cardBg;
            public Image iconFrameImg;
            public Image iconImg;
            public GameObject iconLockOverlay;
            public TMP_Text nameText;
            public GameObject lvBadgeGo;
            public TMP_Text lvText;
            public GameObject barRootGo;
            public JellyUGUI.ProgressBar bar;
            public TMP_Text effectText;
            public Button actionBtn;
            public Image actionBtnBg;
            public Image actionIconImg;
            public TMP_Text actionText;

            // 缓存状态：仅变化时写 UI，严格零每帧 GC
            public int cLv, cCap, cCost, cStage;
            public TalentUpgradeState cState;
            public bool cInit;
        }

        private TalentCardView[] _cards;
        private TMP_Text _txtCapLeft;
        private TMP_Text _txtCapNext;
        private GameObject _capNextPillGo;
        private LayoutElement _scrollLayoutEl;
        private RectTransform _scrollRt;
        private int _cScreenW = -1;
        private int _cScreenH = -1;
        private Button _btnFreeDiamonds;
        private Image _btnFreeDiamondsBg;
        private TMP_Text _txtFreeDiamonds;

        private int _cHeaderStage = -1;
        private int _cHeaderCap = -1;
        private int _cAdCdSec = -2;
        private bool _cAdAvailable = true;

        private static readonly StringBuilder _sb = new StringBuilder(128);

        private static readonly Color ColStageCapText = JellyUITheme.Hex("254738");
        private static readonly Color ColAmberText = JellyUITheme.Hex("5C3A0E");
        private static readonly Color ColGroupText = JellyUITheme.Hex("254738");
        private static readonly Color ColLvText = JellyUITheme.Hex("1E9E63");
        private static readonly Color ColCardTitle = JellyUITheme.Hex("222B35");
        private static readonly Color ColCardDesc = JellyUITheme.Hex("4A5568");
        private static readonly Color ColCardNormal = Color.white;
        private static readonly Color ColCardLocked = new Color(1f, 1f, 1f, 0.78f);
        private static readonly Color ColIconFrameLocked = new Color(0.88f, 0.87f, 0.84f, 1f);
        private static readonly Color ColIconDimmed = new Color(0.72f, 0.72f, 0.72f, 0.60f);
        private static readonly Color ColNameLocked = new Color(0.42f, 0.44f, 0.46f, 1f);
        private static readonly Color ColEffectLocked = new Color(0.50f, 0.52f, 0.54f, 1f);
        private static readonly Color ColCapLockText = JellyUITheme.Hex("5C7068");
        private static readonly Color ColFooterText = JellyUITheme.Hex("254B6E");

        private static readonly TalentCategory[] OrderedCategories =
        {
            TalentCategory.EfficiencyAndMovement,
            TalentCategory.RanchAndProduction,
            TalentCategory.CommerceAndEconomy
        };

        protected override void Build(Vector2 cardSize)
        {
            base.Build(cardSize);

            // 1. 暖奶油金边主弹窗底板（UI_Popup_Card_Cream，总宽 848px，内边距左右各 32px -> 内容精控 784px）
            var cardImg = CardRt.GetComponent<Image>();
            if (cardImg != null && JellyUITheme.PopupCardCream != null)
            {
                cardImg.sprite = JellyUITheme.PopupCardCream;
                cardImg.color = Color.white;
                cardImg.type = Image.Type.Sliced;
            }

            var cardVlg = CardRt.GetComponent<VerticalLayoutGroup>();
            if (cardVlg != null)
            {
                cardVlg.padding = new RectOffset(32, 32, 82, 24);
            }

            // 2. 顶部薄荷绿糖果横幅（UI_Redline_03：635×108px，嫩芽图标 + 「全局天赋」48px #FFFDF5 描边 #2C6E49 4px）
            if (JellyUITheme.PopupHeaderMint != null)
            {
                RibbonImg.sprite = JellyUITheme.PopupHeaderMint;
                RibbonImg.color = Color.white;
                RibbonImg.type = Image.Type.Sliced;
            }
            else
            {
                SetRibbon("UI_Ribbon_Green");
            }
            var rrt = RibbonImg.rectTransform;
            rrt.sizeDelta = new Vector2(635f, 108f);
            rrt.anchoredPosition = new Vector2(0f, 48f);

            // 右上角珊瑚红圆叉关闭钮校准为 84×84px（UI_Btn_Close_Red）
            var closeTf = CardRt.Find("CloseBtn");
            if (closeTf != null)
            {
                var crt = (RectTransform)closeTf;
                crt.sizeDelta = new Vector2(84f, 84f);
                crt.anchoredPosition = new Vector2(24f, 26f);
            }

            // 使用水平布局把嫩芽图标与「全局天赋」完美居中
            var headerRow = JellyUGUI.FullRect(RibbonImg.transform, "HeaderRow");
            var hhl = headerRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hhl.childAlignment = TextAnchor.MiddleCenter;
            hhl.spacing = 14f;
            hhl.padding = new RectOffset(0, 0, 0, 10);
            hhl.childControlWidth = true;
            hhl.childControlHeight = false;
            hhl.childForceExpandWidth = false;

            var sproutIc = JellyUGUI.Icon(headerRow, "UI_Icon_Sprout", Color.white,
                Vector2.zero, new Vector2(64f, 64f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            sproutIc.raycastTarget = false;
            var sile = sproutIc.gameObject.AddComponent<LayoutElement>();
            sile.preferredWidth = 64f; sile.preferredHeight = 64f; sile.flexibleWidth = 0f;

            TitleText.transform.SetParent(headerRow, false);
            TitleText.SetText("全局天赋");
            TitleText.color = JellyUITheme.Hex("FFFDF5");
            TitleText.fontSize = 48f;
            TitleText.alignment = TextAlignmentOptions.MidlineLeft;
            if (JellyUITheme.MintHeaderOutlinedMaterial != null)
                TitleText.fontSharedMaterial = JellyUITheme.MintHeaderOutlinedMaterial;
            TitleText.rectTransform.sizeDelta = new Vector2(204f, 64f);
            var titleLe = TitleText.gameObject.AddComponent<LayoutElement>();
            titleLe.preferredHeight = 64f;
            titleLe.flexibleWidth = 0f;

            // Content 左右内边距归零（由 CardRt.padding=32 精确控制 Content 宽度 = 784px）
            var contentVlg = Content.GetComponent<VerticalLayoutGroup>();
            if (contentVlg != null)
            {
                contentVlg.spacing = 12f;
                contentVlg.padding = new RectOffset(0, 0, 6, 4);
                contentVlg.childControlWidth = true;
                contentVlg.childControlHeight = true;
                contentVlg.childForceExpandWidth = true;
                contentVlg.childForceExpandHeight = false;
            }

            // 1. 固定关卡上限状态条
            BuildStageCapBar(Content);

            // 2. 3 组纵向滚动卡片区（单图集 9-Slice）
            BuildScrollableTalentList(Content);

            // 3. 底部吸底补钻条（不随列表滚动）
            BuildBottomDiamondAdBar(Content);
        }

        private void BuildStageCapBar(Transform parent)
        {
            // UI_Redline_03：关卡上限状态条 784×80px（UI_Banner_MintSoft + UI_Pill_Amber）
            var bar = JellyUGUI.Rect(parent, "StageCapBar", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 80f));
            var barImg = bar.gameObject.AddComponent<Image>();
            barImg.sprite = JellyUITheme.BannerMintSoft != null ? JellyUITheme.BannerMintSoft : JellyUITheme.Row;
            barImg.color = Color.white;
            if (barImg.sprite != null && barImg.sprite.border != Vector4.zero) barImg.type = Image.Type.Sliced;
            bar.gameObject.AddComponent<LayoutElement>().preferredHeight = 80f;

            var h = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter;
            h.padding = new RectOffset(20, 14, 10, 10);
            h.spacing = 12f;
            h.childControlWidth = true;
            h.childControlHeight = false;
            h.childForceExpandWidth = false;

            _txtCapLeft = JellyUGUI.Text(bar, "CapLeft", "当前：第1关  上限 Lv.2", ColStageCapText, 29f,
                TextAlignmentOptions.MidlineLeft, autoSize: true);
            _txtCapLeft.fontSizeMin = 20f;
            _txtCapLeft.fontSizeMax = 29f;
            _txtCapLeft.richText = true;
            _txtCapLeft.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var nextPill = JellyUGUI.Rect(bar, "CapNextPill", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(294f, 50f));
            var pillImg = nextPill.gameObject.AddComponent<Image>();
            pillImg.sprite = JellyUITheme.PillAmber != null ? JellyUITheme.PillAmber : JellyUITheme.Row;
            pillImg.color = Color.white;
            if (pillImg.sprite != null && pillImg.sprite.border != Vector4.zero) pillImg.type = Image.Type.Sliced;
            var ple = nextPill.gameObject.AddComponent<LayoutElement>();
            ple.preferredWidth = 294f;
            ple.preferredHeight = 50f;
            ple.flexibleWidth = 0f;
            _capNextPillGo = nextPill.gameObject;

            _txtCapNext = JellyUGUI.Text(nextPill, "TxtNext", "通关第2关解锁 Lv.4", ColAmberText, 25f,
                TextAlignmentOptions.Center, autoSize: true);
            _txtCapNext.fontSizeMin = 17f;
            _txtCapNext.fontSizeMax = 25f;
            var nrt = _txtCapNext.rectTransform;
            nrt.anchorMin = Vector2.zero; nrt.anchorMax = Vector2.one;
            nrt.offsetMin = new Vector2(12f, 0f); nrt.offsetMax = new Vector2(-12f, 0f);
        }

        private void BuildScrollableTalentList(Transform parent)
        {
            var scrollGo = new GameObject("TalentScroll", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect), typeof(LayoutElement));
            scrollGo.transform.SetParent(parent, false);
            _scrollRt = (RectTransform)scrollGo.transform;
            scrollGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            _scrollLayoutEl = scrollGo.GetComponent<LayoutElement>();
            _scrollLayoutEl.minHeight = 680f;
            _scrollLayoutEl.flexibleHeight = 1f;
            UpdateAdaptiveScrollHeight();

            var listGo = new GameObject("ListContent", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            listGo.transform.SetParent(scrollGo.transform, false);
            var listRt = (RectTransform)listGo.transform;
            listRt.anchorMin = new Vector2(0f, 1f);
            listRt.anchorMax = new Vector2(1f, 1f);
            listRt.pivot = new Vector2(0.5f, 1f);
            listRt.anchoredPosition = Vector2.zero;
            listRt.sizeDelta = Vector2.zero;

            var vlg = listGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.padding = new RectOffset(2, 2, 2, 10);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = listGo.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = scrollGo.GetComponent<ScrollRect>();
            sr.content = listRt;
            sr.viewport = (RectTransform)scrollGo.transform;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 28f;

            var cfg = TalentManager.Instance.Config;
            _cards = new TalentCardView[TalentConfigSO.TalentCount];

            for (int cIdx = 0; cIdx < OrderedCategories.Length; cIdx++)
            {
                var cat = OrderedCategories[cIdx];
                BuildGroupHeader(listRt, TalentConfigSO.GetCategoryTitle(cat));

                if (cfg == null || cfg.talents == null) continue;
                for (int i = 0; i < cfg.talents.Length; i++)
                {
                    var def = cfg.talents[i];
                    if (def == null || def.category != cat) continue;
                    int slotIdx = (int)def.type;
                    if (slotIdx >= 0 && slotIdx < _cards.Length)
                        _cards[slotIdx] = BuildTalentCard(listRt, def);
                }
            }
        }

        private void BuildGroupHeader(Transform parent, string title)
        {
            var row = JellyUGUI.Rect(parent, "Group_" + title, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 40f));
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;

            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter;
            h.spacing = 12f;
            h.padding = new RectOffset(8, 8, 0, 0);
            h.childControlWidth = true;
            h.childControlHeight = false;
            h.childForceExpandWidth = false;

            AddDividerLine(row);

            var pill = JellyUGUI.Rect(row, "Pill", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(174f, 36f));
            var pImg = pill.gameObject.AddComponent<Image>();
            if (JellyUITheme.MintBadge != null)
            {
                pImg.sprite = JellyUITheme.MintBadge;
                pImg.color = Color.white;
            }
            else
            {
                pImg.sprite = JellyUITheme.Row;
                pImg.color = new Color(0.86f, 0.95f, 0.89f, 1f);
            }
            if (pImg.sprite != null && pImg.sprite.border != Vector4.zero) pImg.type = Image.Type.Sliced;
            var ple = pill.gameObject.AddComponent<LayoutElement>();
            ple.preferredWidth = 174f; ple.preferredHeight = 36f; ple.flexibleWidth = 0f;

            var txt = JellyUGUI.Text(pill, "Title", title, ColGroupText, 22f, TextAlignmentOptions.Center);
            var trt = txt.rectTransform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;

            AddDividerLine(row);
        }

        private static void AddDividerLine(Transform parent)
        {
            var line = JellyUGUI.Slice(parent, "Line", null, new Color(0.85f, 0.82f, 0.77f, 0.85f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 2f), sliced: false);
            line.raycastTarget = false;
            var le = line.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.preferredHeight = 2f;
        }

        private TalentCardView BuildTalentCard(Transform parent, TalentDefinition def)
        {
            var view = new TalentCardView { type = def.type, cLv = -1, cCap = -1, cCost = -1, cStage = -1 };
            TalentType capturedType = def.type;

            // UI_Redline_03：天赋卡片 784×138px（UI_Card_White / UI_Card_Locked）
            var row = JellyUGUI.Rect(parent, "Card_" + def.id, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 138f));
            view.canvasGroup = row.gameObject.AddComponent<CanvasGroup>();
            view.cardBg = row.gameObject.AddComponent<Image>();
            view.cardBg.sprite = JellyUITheme.CardWhite != null ? JellyUITheme.CardWhite : JellyUITheme.Row;
            view.cardBg.color = ColCardNormal;
            if (view.cardBg.sprite != null && view.cardBg.sprite.border != Vector4.zero)
                view.cardBg.type = Image.Type.Sliced;
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 138f;

            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter;
            h.spacing = 14f;
            h.padding = new RectOffset(16, 16, 14, 16);
            h.childControlWidth = true;
            h.childControlHeight = false;
            h.childForceExpandWidth = false;

            // 左：暖米金圆角图标框（96×96 UI_IconBox_Warm）+ 128×128 成品天赋 Icon + 锁角标
            var iconFrame = JellyUGUI.Rect(row, "IconFrame", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96f, 96f));
            var ifImg = iconFrame.gameObject.AddComponent<Image>();
            ifImg.sprite = JellyUITheme.IconBoxWarm != null ? JellyUITheme.IconBoxWarm : JellyUITheme.Row;
            ifImg.color = Color.white;
            if (ifImg.sprite != null && ifImg.sprite.border != Vector4.zero) ifImg.type = Image.Type.Sliced;
            view.iconFrameImg = ifImg;
            var ifLe = iconFrame.gameObject.AddComponent<LayoutElement>();
            ifLe.preferredWidth = 96f; ifLe.preferredHeight = 96f; ifLe.flexibleWidth = 0f;

            view.iconImg = JellyUGUI.Icon(iconFrame, def.iconName, Color.white, Vector2.zero, new Vector2(74f, 74f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));

            var lockOverlay = JellyUGUI.Icon(iconFrame, "UI_Icon_Lock", Color.white, Vector2.zero, new Vector2(52f, 52f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            view.iconLockOverlay = lockOverlay.gameObject;
            view.iconLockOverlay.SetActive(false);

            // 中：标题 34px Bold #222B35 + 等级胶囊 + 360×18px 进度条 + 说明 26px Regular #4A5568
            var mid = JellyUGUI.Rect(row, "Mid", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 104f));
            var mle = mid.gameObject.AddComponent<LayoutElement>();
            mle.flexibleWidth = 1f;
            mle.minWidth = 240f;
            mle.preferredHeight = 104f;

            var mv = mid.gameObject.AddComponent<VerticalLayoutGroup>();
            mv.childAlignment = TextAnchor.MiddleLeft;
            mv.spacing = 6f;
            mv.childControlWidth = true;
            mv.childControlHeight = true;
            mv.childForceExpandWidth = true;
            mv.childForceExpandHeight = false;

            var topRow = JellyUGUI.Rect(mid, "TopRow", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 40f));
            topRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
            var th = topRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            th.childAlignment = TextAnchor.MiddleLeft;
            th.spacing = 10f;
            th.childControlWidth = true;
            th.childControlHeight = true;
            th.childForceExpandWidth = false;

            view.nameText = JellyUGUI.Text(topRow, "Name", def.displayName, ColCardTitle, 34f,
                TextAlignmentOptions.MidlineLeft, autoSize: true);
            view.nameText.fontSizeMin = 22f;
            view.nameText.fontSizeMax = 34f;
            var nameLe = view.nameText.gameObject.AddComponent<LayoutElement>();
            nameLe.preferredHeight = 40f;
            nameLe.flexibleWidth = 0f;

            var lvBadge = JellyUGUI.Rect(topRow, "LvBadge", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96f, 32f));
            var lbImg = lvBadge.gameObject.AddComponent<Image>();
            lbImg.sprite = JellyUITheme.PillMintSoft != null ? JellyUITheme.PillMintSoft : JellyUITheme.Row;
            lbImg.color = Color.white;
            if (lbImg.sprite != null && lbImg.sprite.border != Vector4.zero) lbImg.type = Image.Type.Sliced;
            var lble = lvBadge.gameObject.AddComponent<LayoutElement>();
            lble.preferredWidth = 96f; lble.preferredHeight = 32f; lble.flexibleWidth = 0f;
            view.lvBadgeGo = lvBadge.gameObject;

            view.lvText = JellyUGUI.Text(lvBadge, "Lv", "Lv.0/2", ColLvText, 22f, TextAlignmentOptions.Center, useNumberFont: true);
            var lrt = view.lvText.rectTransform;
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;

            // 中行：进度条（UI_Bar_Bg + UI_Bar_Fill_Mint，高 18px，宽度自适应填满中栏约 360px）
            var barRoot = JellyUGUI.Rect(mid, "BarRoot", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 18f));
            barRoot.gameObject.AddComponent<LayoutElement>().preferredHeight = 18f;
            view.barRootGo = barRoot.gameObject;
            view.bar = JellyUGUI.MakeProgress(barRoot, "Bar", Vector2.zero, Vector2.zero);
            var trackRt = (RectTransform)view.bar.fillRt.parent;
            trackRt.anchorMin = Vector2.zero; trackRt.anchorMax = Vector2.one;
            trackRt.offsetMin = Vector2.zero; trackRt.offsetMax = Vector2.zero;

            // 下行：说明 25px Bold #334155，增量高亮 #159957（对齐参考图清晰利落字重）
            view.effectText = JellyUGUI.Text(mid, "Effect", "", JellyUITheme.Hex("334155"), 25f,
                TextAlignmentOptions.MidlineLeft, style: FontStyles.Bold, autoSize: true);
            view.effectText.fontSizeMin = 17f;
            view.effectText.fontSizeMax = 25f;
            view.effectText.richText = true;
            view.effectText.rectTransform.sizeDelta = new Vector2(0f, 32f);
            view.effectText.gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;

            // 右：3 态动作按钮（UI_Redline_03：188×72px，UI_Btn_Upgrade_Mint / UI_Btn_Locked）
            var btnRt = JellyUGUI.Rect(row, "BtnAction", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(188f, 72f));
            var ble = btnRt.gameObject.AddComponent<LayoutElement>();
            ble.preferredWidth = 188f; ble.minWidth = 188f; ble.preferredHeight = 72f; ble.flexibleWidth = 0f;

            view.actionBtnBg = btnRt.gameObject.AddComponent<Image>();
            view.actionBtnBg.sprite = JellyUITheme.BtnUpgradeMint != null ? JellyUITheme.BtnUpgradeMint : JellyUITheme.Btn;
            view.actionBtnBg.color = Color.white;
            view.actionBtnBg.type = Image.Type.Sliced;

            view.actionBtn = btnRt.gameObject.AddComponent<Button>();
            view.actionBtn.transition = Selectable.Transition.None;
            view.actionBtn.onClick.AddListener(() => OnClickTalent(capturedType));
            btnRt.gameObject.AddComponent<JellyButtonFeedback>();

            var btnInner = JellyUGUI.FullRect(btnRt, "Inner");
            var bh = btnInner.gameObject.AddComponent<HorizontalLayoutGroup>();
            bh.childAlignment = TextAnchor.MiddleCenter;
            bh.spacing = 6f;
            bh.padding = new RectOffset(10, 10, 0, 4);
            bh.childControlWidth = true;
            bh.childControlHeight = false;
            bh.childForceExpandWidth = false;

            view.actionIconImg = JellyUGUI.Icon(btnInner, "UI_Icon_Diamond", Color.white, Vector2.zero, new Vector2(34f, 34f),
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            var aile = view.actionIconImg.gameObject.AddComponent<LayoutElement>();
            aile.preferredWidth = 34f; aile.preferredHeight = 34f; aile.flexibleWidth = 0f;

            view.actionText = JellyUGUI.Text(btnInner, "Label", "15", Color.white, 34f,
                TextAlignmentOptions.Center, outlined: true, autoSize: true, useNumberFont: true);
            view.actionText.fontSizeMin = 20f;
            view.actionText.fontSizeMax = 34f;
            view.actionText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0f;

            return view;
        }

        private void BuildBottomDiamondAdBar(Transform parent)
        {
            // UI_Redline_03：吸底补钻条 784×100px（UI_Footer_SkyBlue + UI_Btn_Ad_Orange 250×72 + UI_Icon_VideoAd）
            var bar = JellyUGUI.Rect(parent, "BottomDiamondAdBar", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 100f));
            var bg = bar.gameObject.AddComponent<Image>();
            bg.sprite = JellyUITheme.FooterSkyBlue != null ? JellyUITheme.FooterSkyBlue : JellyUITheme.Row;
            bg.color = Color.white;
            if (bg.sprite != null && bg.sprite.border != Vector4.zero) bg.type = Image.Type.Sliced;
            bar.gameObject.AddComponent<LayoutElement>().preferredHeight = 100f;

            var h = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter;
            h.padding = new RectOffset(24, 16, 12, 12);
            h.spacing = 12f;
            h.childControlWidth = true;
            h.childControlHeight = false;
            h.childForceExpandWidth = false;

            var lbl = JellyUGUI.Text(bar, "Hint", "钻石不足？", ColFooterText, 30f, TextAlignmentOptions.MidlineLeft);
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            // 亮橙色激励视频按钮（272×72px，预留充足水平呼吸空间防字号被压小）
            var adBtnRt = JellyUGUI.Rect(bar, "BtnFreeDiamonds", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(272f, 72f));
            var fle = adBtnRt.gameObject.AddComponent<LayoutElement>();
            fle.preferredWidth = 272f; fle.minWidth = 272f; fle.preferredHeight = 72f; fle.flexibleWidth = 0f;

            _btnFreeDiamondsBg = adBtnRt.gameObject.AddComponent<Image>();
            _btnFreeDiamondsBg.sprite = JellyUITheme.BtnAdOrange != null ? JellyUITheme.BtnAdOrange : JellyUITheme.BtnOrangeArt;
            _btnFreeDiamondsBg.color = Color.white;
            if (_btnFreeDiamondsBg.sprite != null && _btnFreeDiamondsBg.sprite.border != Vector4.zero)
                _btnFreeDiamondsBg.type = Image.Type.Sliced;

            _btnFreeDiamonds = adBtnRt.gameObject.AddComponent<Button>();
            _btnFreeDiamonds.transition = Selectable.Transition.None;
            _btnFreeDiamonds.onClick.AddListener(OnClickFreeDiamonds);
            adBtnRt.gameObject.AddComponent<JellyButtonFeedback>();

            var adInner = JellyUGUI.FullRect(adBtnRt, "Inner");
            var adHl = adInner.gameObject.AddComponent<HorizontalLayoutGroup>();
            adHl.childAlignment = TextAnchor.MiddleCenter;
            adHl.spacing = 6f;
            adHl.padding = new RectOffset(10, 10, 0, 4);
            adHl.childControlWidth = true; adHl.childControlHeight = false; adHl.childForceExpandWidth = false;

            var adIc = JellyUGUI.Icon(adInner, "UI_Icon_VideoAd", Color.white, Vector2.zero, new Vector2(36f, 36f),
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            var adIle = adIc.gameObject.AddComponent<LayoutElement>();
            adIle.preferredWidth = 36f; adIle.preferredHeight = 36f; adIle.flexibleWidth = 0f;

            _txtFreeDiamonds = JellyUGUI.Text(adInner, "Label", "免费领 25 钻", Color.white, 29f,
                TextAlignmentOptions.Center, outlined: true, autoSize: true,
                customMat: JellyUITheme.OrangeAdOutlinedMaterial);
            _txtFreeDiamonds.fontSizeMin = 20f;
            _txtFreeDiamonds.fontSizeMax = 29f;
            _txtFreeDiamonds.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0f;
        }

        private void UpdateAdaptiveScrollHeight()
        {
            if (_scrollLayoutEl == null || _scrollRt == null) return;
            int sw = Mathf.Max(1, Screen.width);
            int sh = Mathf.Max(1, Screen.height);
            if (sw == _cScreenW && sh == _cScreenH) return;
            _cScreenW = sw;
            _cScreenH = sh;

            // PopupCanvas 已锁定 1080×2400 (Match=1.0)，逻辑高度恒为 2400px，
            // 1160px 滚动视口可一次性完整展示「效率与移动(3)+牧场与产线(3)+商业与经济(金字招牌)」且上下留白充裕。
            const float targetH = 1160f;
            _scrollLayoutEl.preferredHeight = targetH;
            _scrollRt.sizeDelta = new Vector2(0f, targetH);
        }

        private void OnClickTalent(TalentType type)
        {
            if (Gm == null) return;
            if (TalentManager.Instance.TryUpgrade(type, Gm))
                RefreshData();
        }

        private void OnClickFreeDiamonds()
        {
            if (Gm == null) return;
            Gm.ClaimFreeDiamondsAd();
            RefreshData();
        }

        public override void RefreshData()
        {
            if (Gm == null) return;
            UpdateAdaptiveScrollHeight();
            var tm = TalentManager.Instance;
            int stage = tm.HighestUnlockedStage;
            int cap = tm.CurrentLevelCap;
            int maxLv = tm.MaxLevel;
            int diamonds = Gm.Diamonds;

            // 1. 顶部关卡上限状态条
            if (_cHeaderStage != stage || _cHeaderCap != cap)
            {
                _cHeaderStage = stage;
                _cHeaderCap = cap;

                _sb.Length = 0;
                _sb.Append("当前：第").Append(stage).Append("关 <size=20>•</size> 上限 Lv.").Append(cap);
                _txtCapLeft.SetText(_sb);

                if (stage < 5 && cap < maxLv)
                {
                    int nextStage = stage + 1;
                    int nextCap = Mathf.Min(maxLv, nextStage * (tm.Config != null ? tm.Config.levelsPerStage : 2));
                    _sb.Length = 0;
                    _sb.Append("通关第").Append(nextStage).Append("关解锁 Lv.").Append(nextCap);
                    _txtCapNext.SetText(_sb);
                    if (_capNextPillGo != null && !_capNextPillGo.activeSelf) _capNextPillGo.SetActive(true);
                }
                else
                {
                    _txtCapNext.SetText("已解锁最高上限 Lv.10");
                    if (_capNextPillGo != null && !_capNextPillGo.activeSelf) _capNextPillGo.SetActive(true);
                }
            }

            // 2. 底部吸底补钻按钮冷却同步（与顶部蓝钻 + 共用 RanchGameManager.FreeDiamondsAdSlot）
            RefreshFreeDiamondAdButton();

            // 3. 刷新 9 张天赋卡片（严格零 GC，仅状态变化时刷新）
            if (_cards == null) return;
            for (int i = 0; i < _cards.Length; i++)
            {
                ref var card = ref _cards[i];
                var def = tm.GetDefinition(card.type);
                if (def == null) continue;

                int lv = tm.GetLevel(card.type);
                int cost = tm.GetUpgradeCost(card.type);
                var state = tm.GetState(card.type, diamonds);

                if (card.cInit && card.cLv == lv && card.cCap == cap && card.cCost == cost && card.cStage == stage && card.cState == state)
                    continue;

                card.cInit = true;
                card.cLv = lv;
                card.cCap = cap;
                card.cCost = cost;
                card.cStage = stage;
                card.cState = state;

                bool stageLocked = state == TalentUpgradeState.StageLocked;
                bool capLocked = state == TalentUpgradeState.StageCapReached;
                bool maxed = state == TalentUpgradeState.Maxed;
                bool canUpgrade = state == TalentUpgradeState.Upgradeable;

                // 卡片整体显隐与三态视觉（UI_Card_White / UI_Card_Locked Alpha 70%~78%）
                card.canvasGroup.alpha = 1f;
                card.cardBg.sprite = stageLocked
                    ? (JellyUITheme.CardLocked != null ? JellyUITheme.CardLocked : JellyUITheme.CardWhite)
                    : (JellyUITheme.CardWhite != null ? JellyUITheme.CardWhite : JellyUITheme.Row);
                card.cardBg.color = stageLocked ? ColCardLocked : ColCardNormal;
                if (card.iconFrameImg != null)
                    card.iconFrameImg.color = stageLocked ? ColIconFrameLocked : Color.white;
                if (card.iconImg != null)
                    card.iconImg.color = stageLocked ? ColIconDimmed : Color.white;
                if (card.nameText != null)
                    card.nameText.color = stageLocked ? ColNameLocked : ColCardTitle;
                if (card.effectText != null)
                    card.effectText.color = stageLocked ? ColEffectLocked : JellyUITheme.Hex("334155");
                if (card.iconLockOverlay.activeSelf != stageLocked)
                    card.iconLockOverlay.SetActive(stageLocked);
                if (card.lvBadgeGo.activeSelf == stageLocked)
                    card.lvBadgeGo.SetActive(!stageLocked);
                if (card.barRootGo.activeSelf == stageLocked)
                    card.barRootGo.SetActive(!stageLocked);

                if (!stageLocked)
                {
                    _sb.Length = 0;
                    _sb.Append("Lv.").Append(lv).Append('/').Append(cap);
                    card.lvText.SetText(_sb);
                    JellyUGUI.SetProgress(ref card.bar, cap > 0 ? Mathf.Clamp01(lv / (float)cap) : 0f);
                }

                // 副标题数值（可升级态展示 当前 → 下级，其余态展示当前/预告）
                BuildEffectText(def, lv, state);
                card.effectText.SetText(_sb);

                // 右侧按钮 3 态外观（188×72px：UI_Btn_Upgrade_Mint / UI_Btn_Locked）
                if (stageLocked)
                {
                    card.actionBtnBg.sprite = JellyUITheme.BtnLocked != null ? JellyUITheme.BtnLocked : JellyUITheme.Row;
                    card.actionBtnBg.color = new Color(0.92f, 0.93f, 0.92f, 0.92f);
                    card.actionBtnBg.type = Image.Type.Sliced;
                    card.actionIconImg.gameObject.SetActive(false);
                    SetButtonTextStyle(card.actionText, ColCapLockText, outlined: false, useNumberFont: false, fontSizeMax: 26f);
                    _sb.Length = 0;
                    _sb.Append('第').Append(def.unlockStage).Append("关解锁");
                    card.actionText.SetText(_sb);
                    card.actionBtn.interactable = false;
                }
                else if (capLocked)
                {
                    card.actionBtnBg.sprite = JellyUITheme.BtnLocked != null ? JellyUITheme.BtnLocked : JellyUITheme.Row;
                    card.actionBtnBg.color = Color.white;
                    card.actionBtnBg.type = Image.Type.Sliced;
                    card.actionIconImg.gameObject.SetActive(true);
                    card.actionIconImg.sprite = JellyUITheme.Icon("UI_Icon_Lock");
                    SetButtonTextStyle(card.actionText, ColCapLockText, outlined: false, useNumberFont: false, fontSizeMax: 26f);
                    _sb.Length = 0;
                    _sb.Append('第').Append(Mathf.Min(5, stage + 1)).Append("关解锁");
                    card.actionText.SetText(_sb);
                    card.actionBtn.interactable = true;
                }
                else if (maxed)
                {
                    card.actionBtnBg.sprite = JellyUITheme.BtnLocked != null ? JellyUITheme.BtnLocked : JellyUITheme.Row;
                    card.actionBtnBg.color = Color.white;
                    card.actionBtnBg.type = Image.Type.Sliced;
                    card.actionIconImg.gameObject.SetActive(false);
                    SetButtonTextStyle(card.actionText, ColCapLockText, outlined: false, useNumberFont: false, fontSizeMax: 26f);
                    card.actionText.SetText("已满级");
                    card.actionBtn.interactable = false;
                }
                else
                {
                    if (canUpgrade)
                    {
                        card.actionBtnBg.sprite = JellyUITheme.BtnUpgradeMint != null ? JellyUITheme.BtnUpgradeMint : JellyUITheme.BtnGreenArt;
                        card.actionBtnBg.color = Color.white;
                        SetButtonTextStyle(card.actionText, Color.white, outlined: true, useNumberFont: true, fontSizeMax: 34f);
                    }
                    else
                    {
                        card.actionBtnBg.sprite = JellyUITheme.BtnLocked != null ? JellyUITheme.BtnLocked : JellyUITheme.BtnGreyArt;
                        card.actionBtnBg.color = Color.white;
                        SetButtonTextStyle(card.actionText, ColCapLockText, outlined: false, useNumberFont: true, fontSizeMax: 34f);
                    }
                    card.actionBtnBg.type = Image.Type.Sliced;
                    card.actionIconImg.gameObject.SetActive(true);
                    card.actionIconImg.sprite = JellyUITheme.Icon("UI_Icon_Diamond");
                    _sb.Length = 0;
                    _sb.Append(cost);
                    card.actionText.SetText(_sb);
                    card.actionBtn.interactable = true;
                }
            }
        }

        private void RefreshFreeDiamondAdButton()
        {
            if (_btnFreeDiamonds == null || Gm == null || Gm.Ads == null) return;
            var quota = Gm.Ads.CheckQuota(RanchGameManager.FreeDiamondsAdSlot, false);
            int cdSec = Mathf.CeilToInt(Gm.Ads.GetCooldownLeft(RanchGameManager.FreeDiamondsAdSlot));

            if (quota.Available == _cAdAvailable && cdSec == _cAdCdSec) return;
            _cAdAvailable = quota.Available;
            _cAdCdSec = cdSec;

            if (quota.Available)
            {
                if (JellyUITheme.BtnAdOrange != null)
                {
                    _btnFreeDiamondsBg.sprite = JellyUITheme.BtnAdOrange;
                    _btnFreeDiamondsBg.color = Color.white;
                    _btnFreeDiamondsBg.type = Image.Type.Sliced;
                }
                else
                {
                    UIStyle2Factory.ApplySkin(_btnFreeDiamondsBg, UIStyle2Factory.BtnSkin.Orange);
                }
                SetButtonTextStyle(_txtFreeDiamonds, Color.white, outlined: true, useNumberFont: false, fontSizeMax: 30f, customOutlinedMat: JellyUITheme.OrangeAdOutlinedMaterial);
                _txtFreeDiamonds.SetText("免费领 25 钻");
                _btnFreeDiamonds.interactable = true;
            }
            else if (cdSec > 0)
            {
                _btnFreeDiamondsBg.sprite = JellyUITheme.BtnLocked != null ? JellyUITheme.BtnLocked : JellyUITheme.BtnGreyArt;
                _btnFreeDiamondsBg.color = Color.white;
                _btnFreeDiamondsBg.type = Image.Type.Sliced;
                SetButtonTextStyle(_txtFreeDiamonds, ColCapLockText, outlined: false, useNumberFont: false, fontSizeMax: 26f);
                _sb.Length = 0;
                _sb.Append("冷却 ").Append(cdSec).Append('s');
                _txtFreeDiamonds.SetText(_sb);
                _btnFreeDiamonds.interactable = false;
            }
            else
            {
                _btnFreeDiamondsBg.sprite = JellyUITheme.BtnLocked != null ? JellyUITheme.BtnLocked : JellyUITheme.BtnGreyArt;
                _btnFreeDiamondsBg.color = Color.white;
                _btnFreeDiamondsBg.type = Image.Type.Sliced;
                SetButtonTextStyle(_txtFreeDiamonds, ColCapLockText, outlined: false, useNumberFont: false, fontSizeMax: 26f);
                _txtFreeDiamonds.SetText("今日已领满");
                _btnFreeDiamonds.interactable = false;
            }
        }

        private static void BuildEffectText(TalentDefinition def, int lv, TalentUpgradeState state)
        {
            _sb.Length = 0;
            _sb.Append(def.effectLabel).Append(' ');

            if (state == TalentUpgradeState.StageLocked)
            {
                AppendBonusValue(def, 1);
                return;
            }

            if (state == TalentUpgradeState.StageCapReached || state == TalentUpgradeState.Maxed)
            {
                AppendBonusValue(def, lv);
                return;
            }

            // 可升级态 / 钻不足态：Lv.0 时简洁显示「+15%」，Lv>=1 显示「当前 → 下级」对比
            if (lv <= 0)
            {
                AppendBonusValue(def, 1);
            }
            else
            {
                AppendBonusValue(def, lv);
                _sb.Append(" → <color=#159957>");
                AppendBonusValue(def, lv + 1);
                _sb.Append("</color>");
            }
        }

        private static void AppendBonusValue(TalentDefinition def, int level)
        {
            _sb.Append('+');
            if (def.isFlatBonus)
            {
                _sb.Append(Mathf.RoundToInt(def.bonusPerLevel * level)).Append('G');
            }
            else
            {
                _sb.Append(Mathf.RoundToInt(def.bonusPerLevel * level * 100f)).Append('%');
            }
        }

        private static void SetButtonTextStyle(TMP_Text txt, Color col, bool outlined,
            bool useNumberFont = false, float fontSizeMax = 0f, Material customOutlinedMat = null)
        {
            if (txt == null) return;
            txt.color = col;
            if (fontSizeMax > 0f)
            {
                txt.fontSize = fontSizeMax;
                txt.fontSizeMax = fontSizeMax;
            }
            var targetFont = useNumberFont ? JellyUITheme.NumberFont : JellyUITheme.Font;
            if (targetFont != null)
            {
                txt.font = targetFont;
                Material mat = targetFont.material;
                if (outlined)
                {
                    if (customOutlinedMat != null) mat = customOutlinedMat;
                    else if (useNumberFont && JellyUITheme.NumberOutlinedMaterial != null) mat = JellyUITheme.NumberOutlinedMaterial;
                    else if (JellyUITheme.OutlinedMaterial != null) mat = JellyUITheme.OutlinedMaterial;
                }
                if (mat != null) txt.fontSharedMaterial = mat;
            }
        }
    }
}
