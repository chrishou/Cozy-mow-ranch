using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CozyMowRanch
{
    /// <summary>
    /// 日结双倍结算弹窗（IAA 核心变现入口）：暖橙缎带 + 销售额/支出/金色净利条
    /// + 居中大号糖果绿激励视频主按钮（x2 +N）+ 弱化浅灰蓝普通领取按钮。
    /// </summary>
    public class DailySummaryPopup : BasePopupView
    {
        TMP_Text _txtTitle, _txtRev, _txtCost, _txtNet, _txtDouble, _txtClaim;
        TMP_Text _lblRev, _lblCost, _lblNet;
        Button _btnDouble;
        Image _btnDoubleBg;
        int _cacheDay = -1, _cacheRev = -1, _cacheCost = -1, _cacheNet = -1;
        string _cacheDouble, _cacheClaim;
        bool _cacheDoubleOn;

        protected override void Build(Vector2 cardSize)
        {
            base.Build(cardSize);
            SetRibbon("UI_Ribbon_Orange");

            var vlg = Content.GetComponent<VerticalLayoutGroup>(); // 基类已统一挂载（含 Padding 24）
            vlg.spacing = 22;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            MakeInfoRow(Content, "RowRev", "Icon_Coin", "今日销售额", JellyUITheme.GrassGreen,
                out _lblRev, out _txtRev, 96f);
            MakeInfoRow(Content, "RowCost", "Icon_Hay", "草料及雇员支出", new Color(0.94f, 0.42f, 0.36f),
                out _lblCost, out _txtCost, 96f);
            var netRowImg = MakeInfoRow(Content, "RowNet", "Icon_Star", "净利润 PROFIT", JellyUITheme.TextBrown,
                out _lblNet, out _txtNet, 104f);
            netRowImg.color = JellyUITheme.GoldDark;

            _txtTitle = TitleText;

            _btnDouble = JellyUGUI.JellyButton(Content, "BtnDouble", "", JellyUITheme.BtnGreen, OnClickDouble,
                new Vector2(0f, 112f), fontSize: 40f, iconName: "Icon_Play");
            _btnDouble.gameObject.AddComponent<LayoutElement>().preferredHeight = 112f;
            _txtDouble = _btnDouble.GetComponentInChildren<TMP_Text>();
            _btnDoubleBg = _btnDouble.GetComponent<Image>();

            var btnClaim = JellyUGUI.JellyButton(Content, "BtnClaim", "", JellyUITheme.BtnGrayBlue, OnClickClaim,
                new Vector2(0f, 86f), fontSize: 30f, iconName: "Icon_Coin");
            btnClaim.gameObject.AddComponent<LayoutElement>().preferredHeight = 86f;
            _txtClaim = btnClaim.GetComponentInChildren<TMP_Text>();
            _txtClaim.color = JellyUITheme.TextGrayBlue;
        }

        Image MakeInfoRow(Transform parent, string name, string icon, string label, Color valueColor,
            out TMP_Text labelText, out TMP_Text valueText, float height)
        {
            var row = JellyUGUI.Rect(parent, name, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, height));
            var rowImg = row.gameObject.AddComponent<Image>();
            rowImg.sprite = JellyUITheme.Row;
            rowImg.color = JellyUITheme.RowSubBg;
            if (JellyUITheme.Row != null && JellyUITheme.Row.border != Vector4.zero) rowImg.type = Image.Type.Sliced;
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter;
            h.spacing = 14;
            h.padding = new RectOffset(22, 26, 0, 0);
            h.childControlWidth = true;
            h.childControlHeight = false;
            h.childForceExpandWidth = false;

            var ic = JellyUGUI.Icon(row, icon, valueColor, Vector2.zero, new Vector2(44f, 44f),
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            var ile = ic.gameObject.AddComponent<LayoutElement>();
            ile.preferredWidth = 44f; ile.preferredHeight = 44f; ile.flexibleWidth = 0f;

            var labelT = JellyUGUI.Text(row, "Label", label, JellyUITheme.TextNavy, 28f, TextAlignmentOptions.Left);
            var lle = labelT.gameObject.AddComponent<LayoutElement>();
            lle.flexibleWidth = 1f;

            var valueT = JellyUGUI.Text(row, "Value", "", valueColor, 34f, TextAlignmentOptions.Right);
            var vle = valueT.gameObject.AddComponent<LayoutElement>();
            vle.flexibleWidth = 0f;
            labelText = labelT;
            valueText = valueT;
            return rowImg;
        }

        void OnClickDouble() => Gm?.ClaimDoubleSettlementAd();
        void OnClickClaim() => Gm?.DismissSettlementBanner();

        public override void RefreshData()
        {
            if (Gm == null) return;

            // 事件驱动重建：仅数值变化时拼接字符串，避免每帧 GC
            if (_cacheDay != Gm.LastSettleDay) { _cacheDay = Gm.LastSettleDay; _txtTitle.SetText("DAY " + _cacheDay + " · 日结"); }
            if (_cacheRev != Gm.LastSettleRev) { _cacheRev = Gm.LastSettleRev; _txtRev.SetText("+" + _cacheRev); }
            if (_cacheCost != Gm.LastSettleWages) { _cacheCost = Gm.LastSettleWages; _txtCost.SetText("-" + _cacheCost); }
            if (_cacheNet != Gm.LastSettleNet) { _cacheNet = Gm.LastSettleNet; _txtNet.SetText("+" + _cacheNet); }

            var q = Gm.Ads != null ? Gm.Ads.CheckQuota("settlement_2x", false) : default;
            bool canDouble = q.Available;
            if (canDouble != _cacheDoubleOn)
            {
                _cacheDoubleOn = canDouble;
                _btnDouble.interactable = canDouble;
                JellyUGUI.ApplyBtnVisual(_btnDoubleBg, canDouble ? JellyUITheme.BtnGreen : JellyUITheme.BtnGray);
            }
            string doubleLabel = canDouble ? "x2 +" + Gm.LastSettleNet : "今日广告已满";
            JellyUGUI.SetTextCached(_txtDouble, ref _cacheDouble, doubleLabel);
            string claimLabel = "领取 +" + Gm.LastSettleNet;
            JellyUGUI.SetTextCached(_txtClaim, ref _cacheClaim, claimLabel);
        }
    }
}
