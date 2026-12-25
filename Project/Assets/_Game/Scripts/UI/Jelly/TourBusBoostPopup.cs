using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CozyMowRanch
{
    /// <summary>
    /// 旅游团双倍客流激励弹窗：暖橙缎带 + 居中卡通旅游巴士主视觉与 "x2 客流 · 120s" 缎带标签
    /// + 双利益点胶囊 + 糖果绿免费激励主按钮 + 底部低调灰色"暂不需要"文字链。
    /// </summary>
    public class TourBusBoostPopup : BasePopupView
    {
        Button _btnBoost;
        TMP_Text _btnBoostText;
        bool _cacheBoostOn;

        protected override void Build(Vector2 cardSize)
        {
            base.Build(cardSize);
            SetRibbon("UI_Ribbon_Orange");
            TitleText.SetText("TOUR BUS 旅游团");

            var vlg = Content.GetComponent<VerticalLayoutGroup>(); // 基类已统一挂载（含 Padding 24）
            vlg.spacing = 20;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // 主视觉：奶白圆盘 + 大号巴士图标
            var disc = JellyUGUI.Rect(Content, "BusDisc", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 240f));
            var discImg = disc.gameObject.AddComponent<Image>();
            discImg.sprite = JellyUITheme.Card;
            discImg.color = Color.white;
            discImg.type = Image.Type.Sliced;
            disc.gameObject.AddComponent<LayoutElement>().preferredHeight = 240f;
            var dhl = disc.gameObject.AddComponent<HorizontalLayoutGroup>();
            dhl.childAlignment = TextAnchor.MiddleCenter;
            dhl.childControlWidth = false;
            dhl.childControlHeight = false;
            var busIc = JellyUGUI.Icon(disc, "Icon_TourBus", Color.white, Vector2.zero,
                new Vector2(170f, 170f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            busIc.raycastTarget = false;

            // 缎带标签：x2 客流 · 120s
            var ribbonLabel = JellyUGUI.Rect(Content, "BoostRibbon", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 64f));
            var rlImg = ribbonLabel.gameObject.AddComponent<Image>();
            rlImg.sprite = JellyUITheme.Row;
            rlImg.color = JellyUITheme.RibbonOrange;
            if (JellyUITheme.Row != null && JellyUITheme.Row.border != Vector4.zero) rlImg.type = Image.Type.Sliced;
            var rle = ribbonLabel.gameObject.AddComponent<LayoutElement>();
            rle.preferredHeight = 64f;
            var rcsf = ribbonLabel.gameObject.AddComponent<ContentSizeFitter>();
            rcsf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            var rhl = ribbonLabel.gameObject.AddComponent<HorizontalLayoutGroup>();
            rhl.childAlignment = TextAnchor.MiddleCenter;
            rhl.padding = new RectOffset(36, 36, 0, 0);
            rhl.childControlWidth = true;
            rhl.childControlHeight = false;
            var rtxt = JellyUGUI.Text(ribbonLabel, "Txt", "x2 客流 · 120s", Color.white, 30f,
                TextAlignmentOptions.Center, outlined: true);
            rtxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0f;
            rle.preferredHeight = 64f;

            // 双利益点胶囊
            var row = JellyUGUI.Rect(Content, "Benefits", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 76f));
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 76f;
            var bhl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            bhl.spacing = 20;
            bhl.childAlignment = TextAnchor.MiddleCenter;
            bhl.childControlWidth = true;
            bhl.childControlHeight = false;
            bhl.childForceExpandWidth = false;
            MakeBenefitPill(row, "Icon_Up", "客流 ×2");
            MakeBenefitPill(row, "UI_Icon_Cash", "收益 +100%");

            // 主 CTA：大号糖果绿免费激励按钮
            _btnBoost = JellyUGUI.JellyButton(Content, "BtnBoost", "免费激励", JellyUITheme.BtnGreen,
                OnClickBoost, new Vector2(0f, 112f), fontSize: 40f, iconName: "Icon_Play");
            _btnBoost.gameObject.AddComponent<LayoutElement>().preferredHeight = 112f;
            _btnBoostText = _btnBoost.GetComponentInChildren<TMP_Text>();

            // 底部低调灰色"暂不需要"文字链
            var noThanks = JellyUGUI.Text(Content, "NoThanks", "暂不需要", JellyUITheme.TextGrayBlue, 26f,
                TextAlignmentOptions.Center, outlined: false, FontStyles.Normal);
            var nle = noThanks.gameObject.AddComponent<LayoutElement>();
            nle.preferredHeight = 48f;
            var nbtn = noThanks.gameObject.AddComponent<Button>();
            nbtn.transition = Selectable.Transition.None;
            nbtn.onClick.AddListener(Close);
        }

        void MakeBenefitPill(Transform parent, string icon, string label)
        {
            var pill = JellyUGUI.Pill(parent, "Pill_" + label, icon, JellyUITheme.RibbonOrange,
                label, JellyUITheme.TextNavy, 76f, fontSize: 28f, iconSize: 38f);
            var le = pill.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.preferredWidth = 320f;
        }

        void OnClickBoost() => Gm?.ConfirmPendingAd();

        public override void RefreshData()
        {
            if (Gm == null) return;
            var q = Gm.Ads != null ? Gm.Ads.CheckQuota("tour_bus", false) : default;
            if (q.Available != _cacheBoostOn)
            {
                _cacheBoostOn = q.Available;
                _btnBoost.interactable = q.Available;
                var bg = _btnBoost.GetComponent<Image>();
                JellyUGUI.ApplyBtnVisual(bg, q.Available ? JellyUITheme.BtnGreen : JellyUITheme.BtnGray);
                _btnBoostText.SetText(q.Available ? "免费激励" : "今日次数已满");
            }
        }
    }
}
