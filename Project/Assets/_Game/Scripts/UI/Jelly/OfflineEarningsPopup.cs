using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CozyMowRanch
{
    /// <summary>
    /// 牧场离线经营收益弹窗（IAA 变现入口，对齐日结弹窗视觉）：
    /// 暖橙缎带标题「离线收益」+ 灰字副标题（离线时长，上限 3 小时）
    /// + 中部高亮金色收益胶囊（大号绿钞图标 + 醒目 +NG，不含冗长公式）
    /// + 糖果绿宽幅主 CTA「▶ 双倍领取 +2N」（广告不可用置灰）
    /// + 弱化浅灰蓝次按钮「直接领取 +N」。
    /// </summary>
    public class OfflineEarningsPopup : BasePopupView
    {
        TMP_Text _txtSub, _txtGold, _txtDouble, _txtClaim;
        Button _btnDouble;
        Image _btnDoubleBg;
        int _cacheMins = -1, _cacheGold = -1;
        string _cacheDouble, _cacheClaim;
        bool _cacheDoubleOn = true; // 初始 true 强制首刷置灰态

        protected override void Build(Vector2 cardSize)
        {
            base.Build(cardSize);
            SetRibbon("UI_Ribbon_Orange");
            TitleText.text = "离线收益";

            var vlg = Content.GetComponent<VerticalLayoutGroup>(); // 基类已统一挂载（含 Padding 24）
            vlg.spacing = 26;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // 副标题：离线时长（简洁灰字）
            _txtSub = JellyUGUI.Text(Content, "Sub", "", new Color(0.55f, 0.58f, 0.62f), 28f, TextAlignmentOptions.Center);
            _txtSub.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;

            // 金色收益胶囊：暖黄圆角卡底板（细描边，不用行/按钮贴图拉高，避免中间横线接缝）
            var cap = JellyUGUI.Rect(Content, "GoldCapsule", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 150f));
            var capImg = cap.gameObject.AddComponent<Image>();
            capImg.sprite = JellyUITheme.Card;
            capImg.color = new Color(1f, 0.953f, 0.769f); // #FFF3C4 暖黄
            capImg.type = Image.Type.Sliced;
            var capOutline = cap.gameObject.AddComponent<Outline>();
            capOutline.effectColor = new Color(0.85f, 0.68f, 0.25f, 0.55f);
            capOutline.effectDistance = new Vector2(2f, -2f);
            cap.gameObject.AddComponent<LayoutElement>().preferredHeight = 150f;
            var ch = cap.gameObject.AddComponent<HorizontalLayoutGroup>();
            ch.childAlignment = TextAnchor.MiddleCenter;
            ch.spacing = 18;
            ch.padding = new RectOffset(30, 30, 0, 0);
            ch.childControlWidth = true;
            ch.childControlHeight = false;
            ch.childForceExpandWidth = false;

            var ic = JellyUGUI.Icon(cap, "UI_Icon_Cash", JellyUITheme.GoldDark, Vector2.zero, new Vector2(84f, 84f),
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            var ile = ic.gameObject.AddComponent<LayoutElement>();
            ile.preferredWidth = 84f; ile.preferredHeight = 84f; ile.flexibleWidth = 0f;

            _txtGold = JellyUGUI.Text(cap, "Gold", "", JellyUITheme.GoldDark, 64f, TextAlignmentOptions.Left, outlined: true);
            _txtGold.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0f;

            // 主 CTA：宽幅糖果绿果冻钮「▶ 双倍领取 +2N」
            _btnDouble = JellyUGUI.JellyButton(Content, "BtnDouble", "", JellyUITheme.BtnGreen, OnClickDouble,
                new Vector2(0f, 116f), fontSize: 40f, iconName: "Icon_Play");
            _btnDouble.gameObject.AddComponent<LayoutElement>().preferredHeight = 116f;
            _txtDouble = _btnDouble.GetComponentInChildren<TMP_Text>();
            _btnDoubleBg = _btnDouble.GetComponent<Image>();

            // 次按钮：弱化浅灰蓝「直接领取 +N」
            var btnClaim = JellyUGUI.JellyButton(Content, "BtnClaim", "", JellyUITheme.BtnGrayBlue, OnClickClaim,
                new Vector2(0f, 88f), fontSize: 30f, iconName: "UI_Icon_Cash");
            btnClaim.gameObject.AddComponent<LayoutElement>().preferredHeight = 88f;
            _txtClaim = btnClaim.GetComponentInChildren<TMP_Text>();
            _txtClaim.color = JellyUITheme.TextGrayBlue;
        }

        void OnClickDouble() => Gm?.ClaimOfflineEarnings(true);
        void OnClickClaim() => Gm?.ClaimOfflineEarnings(false);

        public override void RefreshData()
        {
            if (Gm == null) return;

            // 事件驱动重建：仅数值变化时拼接字符串，避免每帧 GC
            if (_cacheMins != Gm.PendingOfflineMins)
            {
                _cacheMins = Gm.PendingOfflineMins;
                _txtSub.SetText($"离线 {_cacheMins} 分钟（上限 3 小时）");
            }
            if (_cacheGold != Gm.PendingOfflineGold)
            {
                _cacheGold = Gm.PendingOfflineGold;
                _txtGold.SetText("+" + _cacheGold + " G");
            }

            var q = Gm.Ads != null ? Gm.Ads.CheckQuota("offline_2x", false) : default;
            bool canDouble = q.Available;
            if (canDouble != _cacheDoubleOn)
            {
                _cacheDoubleOn = canDouble;
                _btnDouble.interactable = canDouble;
                JellyUGUI.ApplyBtnVisual(_btnDoubleBg, canDouble ? JellyUITheme.BtnGreen : JellyUITheme.BtnGray);
            }
            JellyUGUI.SetTextCached(_txtDouble, ref _cacheDouble,
                canDouble ? "双倍领取 +" + Gm.PendingOfflineGold * 2 : "今日广告已满");
            JellyUGUI.SetTextCached(_txtClaim, ref _cacheClaim, "直接领取 +" + Gm.PendingOfflineGold);
        }
    }
}
