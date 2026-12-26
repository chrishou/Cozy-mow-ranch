using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CozyMowRanch
{
    /// <summary>
    /// 每日结算双倍弹窗（1080×2400 糖果风统一视觉体系，IAA 核心变现入口）：
    /// - 暖奶油金边主底板（848px 宽，内容精控 784px）+ 暖杏橙光泽顶栏（太阳图标 + 「DAY X 日结」48px）+ 84×84 珊瑚红关闭钮；
    /// - 纯白圆角明细卡（今日销售额 / 雇员福利0日薪）+ 暖琥珀金净利高亮卡（绿色钞票 UI_Icon_Cash + DIN-Bold 粗体数字）；
    /// - 大号薄荷绿激励视频主按钮（UI_Icon_VideoAd + 双倍领取）+ 柔灰绿次按钮（UI_Icon_Cash + 深灰绿字普通领取，杜绝灰底白字）；
    /// - 全程复用单一 1024×1024 图集与共享 TMP 材质，StringBuilder 零每帧 GC。
    /// </summary>
    public class DailySummaryPopup : BasePopupView
    {
        TMP_Text _txtTitle, _txtRev, _txtCost, _txtNet, _txtDouble, _txtClaim;
        Button _btnDouble;
        Image _btnDoubleBg;
        int _cacheDay = -1, _cacheRev = -1, _cacheCost = -1, _cacheNet = -1;
        bool _cacheDoubleOn = true;
        bool _cacheInit;

        static readonly System.Text.StringBuilder _sb = new System.Text.StringBuilder(64);
        static readonly Color ColCardTitle = JellyUITheme.Hex("222B35");
        static readonly Color ColGreenVal = JellyUITheme.Hex("159957");
        static readonly Color ColAmberText = JellyUITheme.Hex("5C3A0E");
        static readonly Color ColLockText = JellyUITheme.Hex("5C7068");

        protected override void Build(Vector2 cardSize)
        {
            base.Build(cardSize);

            // 1. 暖奶油金边主底板（848px 宽，左右内边距 32px -> 内容精控 784px）
            var cardImg = CardRt.GetComponent<Image>();
            if (cardImg != null && JellyUITheme.PopupCardCream != null)
            {
                cardImg.sprite = JellyUITheme.PopupCardCream;
                cardImg.color = Color.white;
                cardImg.type = Image.Type.Sliced;
            }
            var cardVlg = CardRt.GetComponent<VerticalLayoutGroup>();
            if (cardVlg != null)
                cardVlg.padding = new RectOffset(32, 32, 82, 26);

            // 2. 暖杏橙光泽顶栏（635×108px，太阳图标 + 「DAY 1 日结」48px #FFFDF5 描边 #993E00）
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

            var sunIc = JellyUGUI.Icon(headerRow, "UI_Icon_Sun", Color.white, Vector2.zero, new Vector2(60f, 60f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            var sile = sunIc.gameObject.AddComponent<LayoutElement>();
            sile.preferredWidth = 60f; sile.preferredHeight = 60f; sile.flexibleWidth = 0f;

            TitleText.transform.SetParent(headerRow, false);
            TitleText.SetText("DAY 1 日结");
            TitleText.color = JellyUITheme.Hex("FFFDF5");
            TitleText.fontSize = 46f;
            TitleText.alignment = TextAlignmentOptions.MidlineLeft;
            if (JellyUITheme.OrangeAdOutlinedMaterial != null)
                TitleText.fontSharedMaterial = JellyUITheme.OrangeAdOutlinedMaterial;
            TitleText.rectTransform.sizeDelta = new Vector2(280f, 64f);
            var titleLe = TitleText.gameObject.AddComponent<LayoutElement>();
            titleLe.preferredHeight = 64f;
            titleLe.flexibleWidth = 0f;
            _txtTitle = TitleText;

            // 3. 内容区（784px 精控）
            var vlg = Content.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 16f;
            vlg.padding = new RectOffset(0, 0, 8, 4);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // 明细行 1：今日销售额（纯白圆角卡 + 暖米金图标框 + 绿色钞票 UI_Icon_Cash）
            MakeInfoRow(Content, "RowRev", JellyUITheme.CardWhite, "UI_Icon_Cash", "今日销售额",
                ColCardTitle, ColGreenVal, 100f, useIconBox: true, out _txtRev);

            // 明细行 2：雇员福利（0日薪免扣）
            MakeInfoRow(Content, "RowCost", JellyUITheme.CardWhite, "UI_Icon_Hat", "雇员福利（0日薪）",
                ColCardTitle, ColGreenVal, 100f, useIconBox: true, out _txtCost);

            // 明细行 3：暖琥珀金今日净利润高亮卡
            MakeInfoRow(Content, "RowNet", JellyUITheme.PillAmber, "UI_Icon_Cash", "今日净利润",
                ColAmberText, ColAmberText, 110f, useIconBox: false, out _txtNet, valueFontSize: 40f);

            // 主按钮：亮薄荷绿激励视频双倍领取（784×96px，UI_Btn_Upgrade_Mint + UI_Icon_VideoAd）
            _btnDouble = BuildWideActionButton(Content, "BtnDouble", JellyUITheme.BtnUpgradeMint, "UI_Icon_VideoAd",
                "双倍领取 +0", 96f, 36f, Color.white, outlined: true, useOrangeOutline: false,
                OnClickDouble, out _btnDoubleBg, out _txtDouble);

            // 次按钮：柔和灰绿普通领取（784×80px，UI_Btn_Locked + UI_Icon_Cash + 深灰绿字 #5C7068）
            BuildWideActionButton(Content, "BtnClaim", JellyUITheme.BtnLocked, "UI_Icon_Cash",
                "普通领取 +0", 80f, 30f, ColLockText, outlined: false, useOrangeOutline: false,
                OnClickClaim, out _, out _txtClaim);
        }

        static void MakeInfoRow(Transform parent, string name, Sprite cardSprite, string iconName, string label,
            Color labelColor, Color valueColor, float height, bool useIconBox, out TMP_Text valueText, float valueFontSize = 34f)
        {
            var row = JellyUGUI.Rect(parent, name, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, height));
            var rowImg = row.gameObject.AddComponent<Image>();
            rowImg.sprite = cardSprite != null ? cardSprite : JellyUITheme.Row;
            rowImg.color = Color.white;
            if (rowImg.sprite != null && rowImg.sprite.border != Vector4.zero) rowImg.type = Image.Type.Sliced;
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = height;

            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter;
            h.spacing = 16f;
            h.padding = new RectOffset(20, 26, 10, 12);
            h.childControlWidth = true;
            h.childControlHeight = false;
            h.childForceExpandWidth = false;

            if (useIconBox)
            {
                var box = JellyUGUI.Rect(row, "IconBox", Vector2.zero, Vector2.one,
                    new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(68f, 68f));
                var bImg = box.gameObject.AddComponent<Image>();
                bImg.sprite = JellyUITheme.IconBoxWarm != null ? JellyUITheme.IconBoxWarm : JellyUITheme.Row;
                bImg.color = Color.white;
                if (bImg.sprite != null && bImg.sprite.border != Vector4.zero) bImg.type = Image.Type.Sliced;
                var ble = box.gameObject.AddComponent<LayoutElement>();
                ble.preferredWidth = 68f; ble.preferredHeight = 68f; ble.flexibleWidth = 0f;

                JellyUGUI.Icon(box, iconName, Color.white, Vector2.zero, new Vector2(50f, 50f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            }
            else
            {
                var ic = JellyUGUI.Icon(row, iconName, Color.white, Vector2.zero, new Vector2(56f, 56f),
                    Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
                var ile = ic.gameObject.AddComponent<LayoutElement>();
                ile.preferredWidth = 56f; ile.preferredHeight = 56f; ile.flexibleWidth = 0f;
            }

            var labelT = JellyUGUI.Text(row, "Label", label, labelColor, 30f, TextAlignmentOptions.MidlineLeft, autoSize: true);
            labelT.fontSizeMin = 22f; labelT.fontSizeMax = 30f;
            labelT.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            valueText = JellyUGUI.Text(row, "Value", "", valueColor, valueFontSize, TextAlignmentOptions.MidlineRight,
                useNumberFont: true);
            valueText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0f;
        }

        static Button BuildWideActionButton(Transform parent, string name, Sprite bgSprite, string iconName,
            string initLabel, float height, float fontSize, Color textCol, bool outlined, bool useOrangeOutline,
            UnityEngine.Events.UnityAction onClick, out Image bgImg, out TMP_Text txt)
        {
            var rt = JellyUGUI.Rect(parent, name, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, height));
            rt.gameObject.AddComponent<LayoutElement>().preferredHeight = height;

            bgImg = rt.gameObject.AddComponent<Image>();
            bgImg.sprite = bgSprite != null ? bgSprite : JellyUITheme.Btn;
            bgImg.color = Color.white;
            if (bgImg.sprite != null && bgImg.sprite.border != Vector4.zero) bgImg.type = Image.Type.Sliced;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            if (onClick != null) btn.onClick.AddListener(onClick);
            rt.gameObject.AddComponent<JellyButtonFeedback>();

            var inner = JellyUGUI.FullRect(rt, "Inner");
            var hl = inner.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.childAlignment = TextAnchor.MiddleCenter;
            hl.spacing = 12f;
            hl.padding = new RectOffset(16, 16, 0, 6);
            hl.childControlWidth = true; hl.childControlHeight = false; hl.childForceExpandWidth = false;

            float icSz = height >= 90f ? 46f : 38f;
            var ic = JellyUGUI.Icon(inner, iconName, Color.white, Vector2.zero, new Vector2(icSz, icSz),
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            var ile = ic.gameObject.AddComponent<LayoutElement>();
            ile.preferredWidth = icSz; ile.preferredHeight = icSz; ile.flexibleWidth = 0f;

            Material mat = null;
            if (outlined)
                mat = useOrangeOutline ? JellyUITheme.OrangeAdOutlinedMaterial : JellyUITheme.MintHeaderOutlinedMaterial;
            txt = JellyUGUI.Text(inner, "Label", initLabel, textCol, fontSize, TextAlignmentOptions.Center,
                outlined: outlined, autoSize: true, customMat: mat);
            txt.fontSizeMin = 22f; txt.fontSizeMax = fontSize;
            txt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0f;
            return btn;
        }

        void OnClickDouble() => Gm?.ClaimDoubleSettlementAd();
        void OnClickClaim() => Gm?.DismissSettlementBanner();

        public override void RefreshData()
        {
            if (Gm == null) return;

            if (_cacheDay != Gm.LastSettleDay)
            {
                _cacheDay = Gm.LastSettleDay;
                _sb.Length = 0;
                _sb.Append("DAY ").Append(_cacheDay).Append(" 日结");
                _txtTitle.SetText(_sb);
            }
            if (_cacheRev != Gm.LastSettleRev)
            {
                _cacheRev = Gm.LastSettleRev;
                _sb.Length = 0;
                _sb.Append('+').Append(_cacheRev);
                _txtRev.SetText(_sb);
            }
            if (_cacheCost != Gm.LastSettleWages)
            {
                _cacheCost = Gm.LastSettleWages;
                if (_cacheCost <= 0) _txtCost.SetText("免扣 0");
                else
                {
                    _sb.Length = 0;
                    _sb.Append('-').Append(_cacheCost);
                    _txtCost.SetText(_sb);
                }
            }
            if (_cacheNet != Gm.LastSettleNet)
            {
                _cacheNet = Gm.LastSettleNet;
                _sb.Length = 0;
                _sb.Append('+').Append(_cacheNet);
                _txtNet.SetText(_sb);

                _sb.Length = 0;
                _sb.Append("普通领取 +").Append(_cacheNet);
                _txtClaim.SetText(_sb);
            }

            var q = Gm.Ads != null ? Gm.Ads.CheckQuota("settlement_2x", false) : default;
            bool canDouble = q.Available;
            if (!_cacheInit || canDouble != _cacheDoubleOn || _cacheNet == Gm.LastSettleNet)
            {
                if (!_cacheInit || canDouble != _cacheDoubleOn)
                {
                    _cacheInit = true;
                    _cacheDoubleOn = canDouble;
                    _btnDouble.interactable = canDouble;
                    _btnDoubleBg.sprite = canDouble
                        ? (JellyUITheme.BtnUpgradeMint != null ? JellyUITheme.BtnUpgradeMint : JellyUITheme.BtnGreenArt)
                        : (JellyUITheme.BtnLocked != null ? JellyUITheme.BtnLocked : JellyUITheme.BtnGreyArt);
                    _btnDoubleBg.color = Color.white;
                    _btnDoubleBg.type = Image.Type.Sliced;
                    _txtDouble.color = canDouble ? Color.white : ColLockText;
                    if (JellyUITheme.Font != null)
                        _txtDouble.fontSharedMaterial = (canDouble && JellyUITheme.MintHeaderOutlinedMaterial != null)
                            ? JellyUITheme.MintHeaderOutlinedMaterial
                            : JellyUITheme.Font.material;
                }
                _sb.Length = 0;
                if (canDouble) _sb.Append("双倍领取  x2 +").Append(Gm.LastSettleNet);
                else _sb.Append("今日双倍次数已用完");
                _txtDouble.SetText(_sb);
            }
        }
    }
}
