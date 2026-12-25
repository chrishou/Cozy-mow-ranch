using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CozyMowRanch
{
    /// <summary>
    /// 动物农场扩建升级弹窗：草绿缎带（动物图标 + LV.a → LV.b）+ 顶部圆角牧场预览区
    /// + 3 条绿色向上箭头数值对比胶囊 + 底部宽幅糖果绿绿钞升级钮。
    /// 确认后无缝触发东侧锚定向西扩建动画（AnimalPenExpansionRig，由 TryExpandPen 驱动）。
    /// </summary>
    public class PenUpgradePopup : BasePopupView
    {
        string _penKey = "";
        Image _previewIcon;
        TMP_Text _previewText;
        TMP_Text _rowVals;      // 复用：3 条对比值文本
        TMP_Text[] _cmpValues = new TMP_Text[3];
        TMP_Text _btnText;
        Button _btn;
        Image _btnBg;
        int _cacheLv = -1, _cacheCost = -1, _cacheGold = -1;
        int _cacheCapA = -1, _cacheCapB = -1, _cacheGrA = -1, _cacheGrB = -1, _cacheGain = -1;
        bool _cacheMaxed;
        string _cacheTitle = "", _cachePreview = "", _cacheBtn = "";

        public void SetPenKey(string penKey) { _penKey = penKey ?? ""; }

        protected override void Build(Vector2 cardSize)
        {
            base.Build(cardSize); // Style2_PopupFrame：遮罩/CSF 自适应主卡/绿缎带/红叉关闭已统一在基类
            SetRibbon("UI_Ribbon_Green");

            var vlg = Content.GetComponent<VerticalLayoutGroup>(); // 基类已统一挂载（含 Padding 24）
            vlg.spacing = 24;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // 顶部圆角预览区（浅蓝底 + 动物大图标）
            var preview = JellyUGUI.Rect(Content, "Preview", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 260f));
            var pImg = preview.gameObject.AddComponent<Image>();
            pImg.sprite = JellyUITheme.Row;
            pImg.color = JellyUITheme.RowSubBlue;
            if (JellyUITheme.Row != null && JellyUITheme.Row.border != Vector4.zero) pImg.type = Image.Type.Sliced;
            preview.gameObject.AddComponent<LayoutElement>().preferredHeight = 260f;

            var pv = preview.gameObject.AddComponent<VerticalLayoutGroup>();
            pv.spacing = 6;
            pv.childAlignment = TextAnchor.MiddleCenter;
            pv.childControlWidth = true;
            pv.childControlHeight = false;
            pv.childForceExpandWidth = false;

            _previewIcon = JellyUGUI.Icon(preview, "Icon_Chicken", Color.white, Vector2.zero,
                new Vector2(110f, 110f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            var ile = _previewIcon.gameObject.AddComponent<LayoutElement>();
            ile.preferredWidth = 110f; ile.preferredHeight = 110f; ile.flexibleWidth = 0f;
            _previewText = JellyUGUI.Text(preview, "PreviewLabel", "", JellyUITheme.TextGrayBlue, 24f,
                TextAlignmentOptions.Center);

            // 3 条数值对比胶囊
            MakeCompareRow(Content, 0, "Icon_Chicken", "动物数量上限");
            MakeCompareRow(Content, 1, "Icon_Hay", "草料槽容量");
            MakeCompareRow(Content, 2, "Icon_Up", "产出增幅");

            // 底部宽幅绿钞升级钮
            _btn = JellyUGUI.JellyButton(Content, "BtnExpand", "", JellyUITheme.BtnGreen, OnClickConfirm,
                new Vector2(0f, 108f), fontSize: 38f, iconName: "UI_Icon_Cash");
            _btn.gameObject.AddComponent<LayoutElement>().preferredHeight = 108f;
            _btnText = _btn.GetComponentInChildren<TMP_Text>();
            _btnBg = _btn.GetComponent<Image>();
        }

        void MakeCompareRow(Transform parent, int idx, string icon, string label)
        {
            var row = JellyUGUI.Rect(parent, "Cmp" + idx, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 88f));
            var rowImg = row.gameObject.AddComponent<Image>();
            rowImg.sprite = JellyUITheme.Row;
            rowImg.color = JellyUITheme.RowSubBg;
            if (JellyUITheme.Row != null && JellyUITheme.Row.border != Vector4.zero) rowImg.type = Image.Type.Sliced;
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 88f;
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter;
            h.spacing = 14;
            h.padding = new RectOffset(22, 26, 0, 0);
            h.childControlWidth = true;
            h.childControlHeight = false;
            h.childForceExpandWidth = false;

            var upIc = JellyUGUI.Icon(row, icon, JellyUITheme.GrassGreen, Vector2.zero, new Vector2(40f, 40f),
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            var ule = upIc.gameObject.AddComponent<LayoutElement>();
            ule.preferredWidth = 40f; ule.preferredHeight = 40f; ule.flexibleWidth = 0f;

            var lbl = JellyUGUI.Text(row, "Label", label, JellyUITheme.TextNavy, 27f, TextAlignmentOptions.Left);
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var val = JellyUGUI.Text(row, "Value", "", JellyUITheme.GrassGreen, 32f, TextAlignmentOptions.Right, outlined: false);
            val.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0f;
            _cmpValues[idx] = val;
        }

        void OnClickConfirm()
        {
            if (Gm == null || string.IsNullOrEmpty(_penKey)) return;
            if (Gm.TryExpandPen(_penKey))
                Gm.CloseModal(); // 扩建动画由 AnimalPenExpansionRig 无缝播放
        }

        static string AnimalIcon(string penKey)
        {
            switch (penKey)
            {
                case "sheep": return "Icon_Sheep";
                case "cow": return "Icon_Cow";
                default: return "Icon_Chicken";
            }
        }

        public override void RefreshData()
        {
            if (Gm == null || string.IsNullOrEmpty(_penKey)) return;
            var pen = Gm.GetPen(_penKey);
            if (pen == null || pen.cfg == null) return;

            int lvNow = pen.level + 1;                    // 1..3 展示级
            int lvNext = Mathf.Min(3, pen.level + 2);
            bool maxed = pen.level >= 2;

            if (_cacheLv != pen.level)
            {
                _cacheLv = pen.level;
                _cacheTitle = pen.name + "  LV." + lvNow + " → LV." + lvNext;
                TitleText.SetText(_cacheTitle);
                var sp = JellyUITheme.Icon(AnimalIcon(pen.key));
                if (sp != null) _previewIcon.sprite = sp;
                _cachePreview = "扩建后牧场预览 · LV." + lvNext;
                _previewText.SetText(_cachePreview);
            }

            var caps = pen.cfg.animal_caps;
            var troughs = pen.cfg.trough_caps;
            int capA = caps != null ? caps[Mathf.Clamp(pen.level, 0, caps.Length - 1)] : 0;
            int capB = caps != null ? caps[Mathf.Clamp(pen.level + 1, 0, caps.Length - 1)] : 0;
            int grA = troughs != null ? troughs[Mathf.Clamp(pen.level, 0, troughs.Length - 1)] : 0;
            int grB = troughs != null ? troughs[Mathf.Clamp(pen.level + 1, 0, troughs.Length - 1)] : 0;
            int gain = capA > 0 ? Mathf.RoundToInt((capB - capA) * 100f / capA) : 0;

            // 事件驱动：仅数值变化时重建对比文本（避免常驻期间每帧 GC）
            if (_cacheCapA != capA || _cacheCapB != capB || _cacheMaxed != maxed)
            {
                _cacheCapA = capA; _cacheCapB = capB;
                _cmpValues[0].SetText(maxed ? "已满级" : capA + " → " + capB);
            }
            if (_cacheGrA != grA || _cacheGrB != grB || _cacheMaxed != maxed)
            {
                _cacheGrA = grA; _cacheGrB = grB;
                _cmpValues[1].SetText(maxed ? "已满级" : grA + " → " + grB);
            }
            if (_cacheGain != gain || _cacheMaxed != maxed)
            {
                _cacheGain = gain;
                _cmpValues[2].SetText(maxed ? "—" : "+" + gain + "%");
            }
            _cacheMaxed = maxed;

            int cost = maxed ? 0 : pen.cfg.expand_costs[Mathf.Clamp(pen.level + 1, 0, pen.cfg.expand_costs.Length - 1)];
            if (_cacheCost != cost)
            {
                _cacheCost = cost;
                _cacheBtn = maxed ? "已满级" : "扩建 " + cost;
                _btnText.SetText(_cacheBtn);
            }
            bool canPay = !maxed && Gm.Gold >= cost;
            if (_cacheGold != Gm.Gold)
            {
                _cacheGold = Gm.Gold;
                JellyUGUI.ApplyBtnVisual(_btnBg, canPay ? JellyUITheme.BtnGreen : JellyUITheme.BtnGray);
            }
            _btn.interactable = canPay;
        }
    }
}
