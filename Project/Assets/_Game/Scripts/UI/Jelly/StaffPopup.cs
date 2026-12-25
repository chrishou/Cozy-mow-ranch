using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CozyMowRanch
{
    /// <summary>
    /// 牧场员工雇佣与提速弹窗（底部 Btn_Staff 专属入口，1080×2400 糖果风统一视觉体系）：
    /// - 暖奶油金边主底板（848px 宽，内容 784px）+ 暖杏橙顶栏（草帽图标 + 「牧场员工」48px）+ 84×84 珊瑚红关闭钮；
    /// - 顶部状态条（在岗人数 / 0日薪 + 右侧绿钞胶囊）；
    /// - 纯白圆角卡片（784×132px）+ 暖米金图标框 + 薄荷绿雇佣钮 / 亮橙提速钮 / 灰绿锁态深字（杜绝灰底白字）；
    /// - 全程复用单一 1024×1024 UI 图集与共享 TMP 材质，StringBuilder + 状态缓存零每帧 GC。
    /// </summary>
    public class StaffPopup : BasePopupView
    {
        struct StaffCard
        {
            public string roleId;
            public GameObject root;
            public TMP_Text nameText;
            public TMP_Text countText;
            public TMP_Text subText;
            public Button hireBtn;
            public Image hireBg;
            public GameObject hireIconGo;
            public TMP_Text hireText;
            public Button spdBtn;
            public Image spdBg;
            public GameObject spdIconGo;
            public TMP_Text spdText;
            public int cCount, cSpdLv, cHireCost, cSpdCost;
            public bool cCanHire, cCanSpd, cInit;
        }

        readonly List<StaffCard> _cards = new List<StaffCard>(8);
        RectTransform _listRoot;
        TMP_Text _txtHeaderLeft;
        TMP_Text _txtHeaderGold;
        int _cGold = -1, _cWage = -1, _cTotal = -1;
        static readonly System.Text.StringBuilder _sb = new System.Text.StringBuilder(96);

        static readonly Color ColCardTitle = JellyUITheme.Hex("222B35");
        static readonly Color ColCardDesc = JellyUITheme.Hex("4A5568");
        static readonly Color ColBannerText = JellyUITheme.Hex("254738");
        static readonly Color ColAmberText = JellyUITheme.Hex("5C3A0E");
        static readonly Color ColBadgeText = JellyUITheme.Hex("1E9E63");
        static readonly Color ColLockText = JellyUITheme.Hex("5C7068");

        protected override void Build(Vector2 cardSize)
        {
            base.Build(cardSize);

            // 1. 统一暖奶油金边主底板（848px 宽，左右各 32px -> 内容精控 784px）
            var cardImg = CardRt.GetComponent<Image>();
            if (cardImg != null && JellyUITheme.PopupCardCream != null)
            {
                cardImg.sprite = JellyUITheme.PopupCardCream;
                cardImg.color = Color.white;
                cardImg.type = Image.Type.Sliced;
            }
            var cardVlg = CardRt.GetComponent<VerticalLayoutGroup>();
            if (cardVlg != null)
                cardVlg.padding = new RectOffset(32, 32, 82, 24);

            // 2. 暖杏橙光泽顶栏（635×108px，草帽图标 + 「牧场员工」48px #FFFDF5 描边 #993E00）
            if (JellyUITheme.TabOrange != null)
            {
                RibbonImg.sprite = JellyUITheme.TabOrange;
                RibbonImg.color = Color.white;
                RibbonImg.type = Image.Type.Sliced;
            }
            else
            {
                SetRibbon("UI_Ribbon_Orange");
            }
            var rrt = RibbonImg.rectTransform;
            rrt.sizeDelta = new Vector2(635f, 108f);
            rrt.anchoredPosition = new Vector2(0f, 48f);

            var closeTf = CardRt.Find("CloseBtn");
            if (closeTf != null)
            {
                var crt = (RectTransform)closeTf;
                crt.sizeDelta = new Vector2(84f, 84f);
                crt.anchoredPosition = new Vector2(24f, 26f);
            }

            var headerRow = JellyUGUI.FullRect(RibbonImg.transform, "HeaderRow");
            var hhl = headerRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hhl.childAlignment = TextAnchor.MiddleCenter;
            hhl.spacing = 14f;
            hhl.padding = new RectOffset(0, 0, 0, 10);
            hhl.childControlWidth = true;
            hhl.childControlHeight = false;
            hhl.childForceExpandWidth = false;

            var hatIc = JellyUGUI.Icon(headerRow, "UI_Icon_Hat", Color.white, Vector2.zero, new Vector2(64f, 64f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            var hile = hatIc.gameObject.AddComponent<LayoutElement>();
            hile.preferredWidth = 64f; hile.preferredHeight = 64f; hile.flexibleWidth = 0f;

            TitleText.transform.SetParent(headerRow, false);
            TitleText.SetText("牧场员工");
            TitleText.color = JellyUITheme.Hex("FFFDF5");
            TitleText.fontSize = 48f;
            TitleText.alignment = TextAlignmentOptions.MidlineLeft;
            if (JellyUITheme.OrangeAdOutlinedMaterial != null)
                TitleText.fontSharedMaterial = JellyUITheme.OrangeAdOutlinedMaterial;
            TitleText.rectTransform.sizeDelta = new Vector2(204f, 64f);
            var titleLe = TitleText.gameObject.AddComponent<LayoutElement>();
            titleLe.preferredHeight = 64f;
            titleLe.flexibleWidth = 0f;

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

            // 3. 顶部状态条（784×80px：左侧在岗信息 + 右侧琥珀金当前绿钞胶囊）
            BuildStatusBanner(Content);

            // 4. 员工滚动卡片列表（高 1080px，轻松展示全 6~7 种岗位）
            var scrollGo = new GameObject("StaffScroll", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect), typeof(LayoutElement));
            scrollGo.transform.SetParent(Content, false);
            var scrollRt = (RectTransform)scrollGo.transform;
            scrollRt.sizeDelta = new Vector2(0f, 1080f);
            scrollGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            var sle = scrollGo.GetComponent<LayoutElement>();
            sle.preferredHeight = 1080f;
            sle.minHeight = 680f;
            sle.flexibleHeight = 1f;

            var listGo = new GameObject("List", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            listGo.transform.SetParent(scrollGo.transform, false);
            _listRoot = (RectTransform)listGo.transform;
            _listRoot.anchorMin = new Vector2(0f, 1f);
            _listRoot.anchorMax = new Vector2(1f, 1f);
            _listRoot.pivot = new Vector2(0.5f, 1f);
            _listRoot.anchoredPosition = Vector2.zero;
            _listRoot.sizeDelta = Vector2.zero;

            var vlg = listGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 12f;
            vlg.padding = new RectOffset(0, 0, 2, 10);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = listGo.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = scrollGo.GetComponent<ScrollRect>();
            sr.content = _listRoot;
            sr.viewport = scrollRt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 28f;
        }

        void BuildStatusBanner(Transform parent)
        {
            var bar = JellyUGUI.Rect(parent, "StaffStatusBar", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 80f));
            var barImg = bar.gameObject.AddComponent<Image>();
            barImg.sprite = JellyUITheme.BannerMintSoft != null ? JellyUITheme.BannerMintSoft : JellyUITheme.Row;
            barImg.color = Color.white;
            if (barImg.sprite != null && barImg.sprite.border != Vector4.zero) barImg.type = Image.Type.Sliced;
            bar.gameObject.AddComponent<LayoutElement>().preferredHeight = 80f;

            var h = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter;
            h.padding = new RectOffset(20, 16, 10, 10);
            h.spacing = 12f;
            h.childControlWidth = true;
            h.childControlHeight = false;
            h.childForceExpandWidth = false;

            _txtHeaderLeft = JellyUGUI.Text(bar, "HeaderLeft", "在岗 0 人 · 全天候0日薪", ColBannerText, 28f,
                TextAlignmentOptions.MidlineLeft, autoSize: true);
            _txtHeaderLeft.fontSizeMin = 20f;
            _txtHeaderLeft.fontSizeMax = 28f;
            _txtHeaderLeft.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var goldPill = JellyUGUI.Rect(bar, "GoldPill", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(188f, 50f));
            var gpImg = goldPill.gameObject.AddComponent<Image>();
            gpImg.sprite = JellyUITheme.PillAmber != null ? JellyUITheme.PillAmber : JellyUITheme.Row;
            gpImg.color = Color.white;
            if (gpImg.sprite != null && gpImg.sprite.border != Vector4.zero) gpImg.type = Image.Type.Sliced;
            var gple = goldPill.gameObject.AddComponent<LayoutElement>();
            gple.preferredWidth = 188f; gple.preferredHeight = 50f; gple.flexibleWidth = 0f;

            var gph = goldPill.gameObject.AddComponent<HorizontalLayoutGroup>();
            gph.childAlignment = TextAnchor.MiddleCenter;
            gph.spacing = 6f;
            gph.padding = new RectOffset(14, 14, 0, 0);
            gph.childControlWidth = true; gph.childControlHeight = false; gph.childForceExpandWidth = false;

            var gIc = JellyUGUI.Icon(goldPill, "UI_Icon_Cash", Color.white, Vector2.zero, new Vector2(34f, 34f),
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            var gile = gIc.gameObject.AddComponent<LayoutElement>();
            gile.preferredWidth = 34f; gile.preferredHeight = 34f; gile.flexibleWidth = 0f;

            _txtHeaderGold = JellyUGUI.Text(goldPill, "GoldVal", "0", ColAmberText, 28f,
                TextAlignmentOptions.Center, autoSize: true, useNumberFont: true);
            _txtHeaderGold.fontSizeMin = 20f; _txtHeaderGold.fontSizeMax = 28f;
            _txtHeaderGold.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0f;
        }

        void EnsureCards()
        {
            if (Gm == null || Gm.HelperGroups == null) return;
            if (_cards.Count == Gm.HelperGroups.Count) return;

            for (int i = _listRoot.childCount - 1; i >= 0; i--)
                Destroy(_listRoot.GetChild(i).gameObject);
            _cards.Clear();

            for (int i = 0; i < Gm.HelperGroups.Count; i++)
            {
                var grp = Gm.HelperGroups[i];
                if (grp == null || grp.cfg == null) continue;
                _cards.Add(MakeCard(grp));
            }
        }

        StaffCard MakeCard(HelperGroupRuntime grp)
        {
            string roleId = grp.roleId;
            var card = new StaffCard
            {
                roleId = roleId,
                cCount = -1, cSpdLv = -1, cHireCost = -1, cSpdCost = -1
            };

            // 纯白圆角卡片（784×132px，与全局天赋卡片同一套视觉语言）
            var row = JellyUGUI.Rect(_listRoot, "Staff_" + roleId, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 132f));
            var rowImg = row.gameObject.AddComponent<Image>();
            rowImg.sprite = JellyUITheme.CardWhite != null ? JellyUITheme.CardWhite : JellyUITheme.Row;
            rowImg.color = Color.white;
            if (rowImg.sprite != null && rowImg.sprite.border != Vector4.zero) rowImg.type = Image.Type.Sliced;
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 132f;

            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter;
            h.spacing = 12f;
            h.padding = new RectOffset(16, 16, 14, 16);
            h.childControlWidth = true;
            h.childControlHeight = false;
            h.childForceExpandWidth = false;

            // 左：暖米金圆角图标框（92×92）+ 68×68 岗位图标
            var iconFrame = JellyUGUI.Rect(row, "IconFrame", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(92f, 92f));
            var ifImg = iconFrame.gameObject.AddComponent<Image>();
            ifImg.sprite = JellyUITheme.IconBoxWarm != null ? JellyUITheme.IconBoxWarm : JellyUITheme.Row;
            ifImg.color = Color.white;
            if (ifImg.sprite != null && ifImg.sprite.border != Vector4.zero) ifImg.type = Image.Type.Sliced;
            var ifLe = iconFrame.gameObject.AddComponent<LayoutElement>();
            ifLe.preferredWidth = 92f; ifLe.preferredHeight = 92f; ifLe.flexibleWidth = 0f;

            JellyUGUI.Icon(iconFrame, ResolveRoleIcon(roleId), Color.white, Vector2.zero, new Vector2(68f, 68f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));

            // 中：岗位名 + 在岗人数胶囊 + 清晰移速等级
            var mid = JellyUGUI.Rect(row, "Mid", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 92f));
            var mle = mid.gameObject.AddComponent<LayoutElement>();
            mle.flexibleWidth = 1f; mle.minWidth = 200f; mle.preferredHeight = 92f;
            var mv = mid.gameObject.AddComponent<VerticalLayoutGroup>();
            mv.spacing = 8f;
            mv.childAlignment = TextAnchor.MiddleLeft;
            mv.childControlWidth = true;
            mv.childControlHeight = true;
            mv.childForceExpandWidth = true;
            mv.childForceExpandHeight = false;

            var nameRow = JellyUGUI.Rect(mid, "NameRow", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 40f));
            nameRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
            var nh = nameRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            nh.spacing = 10f;
            nh.childAlignment = TextAnchor.MiddleLeft;
            nh.childControlWidth = true;
            nh.childControlHeight = true;
            nh.childForceExpandWidth = false;

            card.nameText = JellyUGUI.Text(nameRow, "Name", grp.cfg.name, ColCardTitle, 32f, TextAlignmentOptions.MidlineLeft, autoSize: true);
            card.nameText.fontSizeMin = 22f; card.nameText.fontSizeMax = 32f;
            var nle = card.nameText.gameObject.AddComponent<LayoutElement>();
            nle.preferredHeight = 40f; nle.flexibleWidth = 0f;

            var cntPill = JellyUGUI.Rect(nameRow, "CntBadge", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(72f, 32f));
            var cpImg = cntPill.gameObject.AddComponent<Image>();
            cpImg.sprite = JellyUITheme.PillMintSoft != null ? JellyUITheme.PillMintSoft : JellyUITheme.Row;
            cpImg.color = Color.white;
            if (cpImg.sprite != null && cpImg.sprite.border != Vector4.zero) cpImg.type = Image.Type.Sliced;
            var cple = cntPill.gameObject.AddComponent<LayoutElement>();
            cple.preferredWidth = 72f; cple.preferredHeight = 32f; cple.flexibleWidth = 0f;

            card.countText = JellyUGUI.Text(cntPill, "Cnt", "0/0", ColBadgeText, 22f, TextAlignmentOptions.Center, useNumberFont: true);
            var crt = card.countText.rectTransform;
            crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one;
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;

            card.subText = JellyUGUI.Text(mid, "Sub", "", ColCardDesc, 24f, TextAlignmentOptions.MidlineLeft, autoSize: true);
            card.subText.fontSizeMin = 17f; card.subText.fontSizeMax = 24f;
            card.subText.gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;

            // 右 1：雇佣钮（152×70，薄荷绿可雇 / 灰绿锁态深字，绿色钞票 UI_Icon_Cash）
            card.hireBtn = BuildActionPill(row, "BtnHire", "UI_Icon_Cash", 152f, 70f,
                () => Gm?.TryHireHelper(roleId), out card.hireBg, out card.hireIconGo, out card.hireText);

            // 右 2：提速钮（148×70，暖橙可升 / 灰绿锁态深字）
            card.spdBtn = BuildActionPill(row, "BtnSpeed", "Icon_Speed", 148f, 70f,
                () => Gm?.TryUpgradeHelperSpeed(roleId), out card.spdBg, out card.spdIconGo, out card.spdText);

            card.root = row.gameObject;
            return card;
        }

        static Button BuildActionPill(Transform parent, string name, string iconName, float w, float h,
            UnityEngine.Events.UnityAction onClick, out Image bgImg, out GameObject iconGo, out TMP_Text label)
        {
            var rt = JellyUGUI.Rect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h));
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = w; le.minWidth = w; le.preferredHeight = h; le.flexibleWidth = 0f;

            bgImg = rt.gameObject.AddComponent<Image>();
            bgImg.sprite = JellyUITheme.BtnUpgradeMint != null ? JellyUITheme.BtnUpgradeMint : JellyUITheme.Btn;
            bgImg.color = Color.white;
            if (bgImg.sprite != null && bgImg.sprite.border != Vector4.zero) bgImg.type = Image.Type.Sliced;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            if (onClick != null) btn.onClick.AddListener(onClick);
            rt.gameObject.AddComponent<JellyButtonFeedback>();

            var inner = JellyUGUI.FullRect(rt, "Inner");
            var hl = inner.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.childAlignment = TextAnchor.MiddleCenter;
            hl.spacing = 6f;
            hl.padding = new RectOffset(8, 8, 0, 4);
            hl.childControlWidth = true; hl.childControlHeight = false; hl.childForceExpandWidth = false;

            var ic = JellyUGUI.Icon(inner, iconName, Color.white, Vector2.zero, new Vector2(30f, 30f),
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            var ile = ic.gameObject.AddComponent<LayoutElement>();
            ile.preferredWidth = 30f; ile.preferredHeight = 30f; ile.flexibleWidth = 0f;
            iconGo = ic.gameObject;

            label = JellyUGUI.Text(inner, "Label", "", Color.white, 28f, TextAlignmentOptions.Center,
                outlined: true, autoSize: true, useNumberFont: true);
            label.fontSizeMin = 19f; label.fontSizeMax = 28f;
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0f;
            return btn;
        }

        static void ApplyPillStyle(Image bg, TMP_Text txt, Sprite activeSprite, bool active, bool isOrange, bool isNumber)
        {
            if (active)
            {
                bg.sprite = activeSprite != null ? activeSprite : JellyUITheme.BtnUpgradeMint;
                bg.color = Color.white;
                bg.type = Image.Type.Sliced;
                txt.color = Color.white;
                var font = isNumber ? JellyUITheme.NumberFont : JellyUITheme.Font;
                if (font != null)
                {
                    txt.font = font;
                    var mat = isOrange
                        ? (isNumber ? JellyUITheme.OrangeNumberOutlinedMaterial : JellyUITheme.OrangeAdOutlinedMaterial)
                        : (isNumber ? JellyUITheme.NumberOutlinedMaterial : JellyUITheme.OutlinedMaterial);
                    if (mat != null) txt.fontSharedMaterial = mat;
                }
            }
            else
            {
                bg.sprite = JellyUITheme.BtnLocked != null ? JellyUITheme.BtnLocked : JellyUITheme.BtnGreyArt;
                bg.color = Color.white;
                bg.type = Image.Type.Sliced;
                txt.color = ColLockText;
                var font = isNumber ? JellyUITheme.NumberFont : JellyUITheme.Font;
                if (font != null)
                {
                    txt.font = font;
                    txt.fontSharedMaterial = font.material;
                }
            }
        }

        static string ResolveRoleIcon(string roleId)
        {
            switch (roleId)
            {
                case "mower": return "Icon_Mower";
                case "cashier": return "UI_Icon_Cash";
                case "workshop": return "Icon_Cake";
                case "vet": return "Icon_Drop";
                case "security": return "UI_Icon_MedalCheck";
                case "pen_chicken": return "Icon_Chicken";
                case "pen_sheep": return "Icon_Sheep";
                case "pen_cow": return "Icon_Cow";
                default: return "UI_Icon_Hat";
            }
        }

        public override void RefreshData()
        {
            if (Gm == null || Gm.SSOT == null) return;
            EnsureCards();

            int totalStaff = 0;
            for (int i = 0; i < Gm.HelperGroups.Count; i++) totalStaff += Gm.HelperGroups[i].count;
            int totalWage = Gm.GetTotalDailyWages();
            if (_cGold != Gm.Gold || _cWage != totalWage || _cTotal != totalStaff)
            {
                _cGold = Gm.Gold;
                _cWage = totalWage;
                _cTotal = totalStaff;
                _sb.Length = 0;
                _sb.Append("在岗 ").Append(totalStaff).Append(" 人  <size=22>•</size>  全天候0日薪");
                _txtHeaderLeft.SetText(_sb);
                _sb.Length = 0;
                _sb.Append(Gm.Gold);
                _txtHeaderGold.SetText(_sb);
            }

            float hireMult = Gm.SSOT.helpers.hire_cost_mult;
            float spdMult = Gm.SSOT.helpers.speed_cost_mult;
            int spdMax = Gm.SSOT.helpers.speed_max_lv;

            for (int i = 0; i < _cards.Count; i++)
            {
                var c = _cards[i];
                var grp = Gm.GetHelperGroup(c.roleId);
                if (grp == null) continue;

                bool full = grp.count >= grp.cfg.max_count;
                int hireCost = full ? 0 : Mathf.RoundToInt(grp.cfg.first_hire_cost * Mathf.Pow(hireMult, grp.count));
                bool canHire = !full && Gm.Gold >= hireCost;

                bool spdMaxed = grp.speedLv >= spdMax;
                int spdCost = spdMaxed ? 0 : Mathf.RoundToInt(grp.cfg.speed_base_cost * Mathf.Pow(spdMult, grp.speedLv - 1));
                bool canSpd = grp.count > 0 && !spdMaxed && Gm.Gold >= spdCost;

                if (!c.cInit || c.cCount != grp.count || c.cSpdLv != grp.speedLv)
                {
                    c.cCount = grp.count;
                    c.cSpdLv = grp.speedLv;

                    _sb.Length = 0;
                    _sb.Append(grp.count).Append('/').Append(grp.cfg.max_count);
                    c.countText.SetText(_sb);

                    _sb.Length = 0;
                    _sb.Append("0日薪常驻  移速 Lv.").Append(grp.speedLv).Append('/').Append(spdMax);
                    c.subText.SetText(_sb);
                }

                if (!c.cInit || c.cHireCost != hireCost || c.cCanHire != canHire)
                {
                    c.cHireCost = hireCost;
                    c.cCanHire = canHire;
                    if (c.hireIconGo != null) c.hireIconGo.SetActive(!full);
                    if (full) c.hireText.SetText("满编");
                    else
                    {
                        _sb.Length = 0;
                        _sb.Append(hireCost);
                        c.hireText.SetText(_sb);
                    }
                    ApplyPillStyle(c.hireBg, c.hireText, JellyUITheme.BtnUpgradeMint, canHire, isOrange: false, isNumber: !full);
                    c.hireBtn.interactable = canHire;
                }

                if (!c.cInit || c.cSpdCost != spdCost || c.cCanSpd != canSpd)
                {
                    c.cSpdCost = spdCost;
                    c.cCanSpd = canSpd;
                    bool showNum = grp.count > 0 && !spdMaxed;
                    if (c.spdIconGo != null) c.spdIconGo.SetActive(showNum);
                    if (spdMaxed) c.spdText.SetText("满级");
                    else if (grp.count <= 0) c.spdText.SetText("未雇");
                    else
                    {
                        _sb.Length = 0;
                        _sb.Append(spdCost);
                        c.spdText.SetText(_sb);
                    }
                    ApplyPillStyle(c.spdBg, c.spdText, JellyUITheme.BtnAdOrange, canSpd, isOrange: true, isNumber: showNum);
                    c.spdBtn.interactable = canSpd;
                }

                c.cInit = true;
                _cards[i] = c;
            }
        }
    }
}
