using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

namespace CozyMowRanch
{
    /// <summary>
    /// Style 2（清新糖果果冻风）公共 UI 组件工厂——全局唯一入口。
    /// 业务脚本严禁再手写纯色直角 Image 充当按钮/卡片；所有按钮、条目行、悬浮钮、弹窗底座一律经本工厂构建。
    /// 底座弹窗 = BasePopupView（遮罩 + 奶白圆角卡 + 彩带标题 + 红叉关闭 + CSF 自适应高度）。
    /// </summary>
    public static class UIStyle2Factory
    {
        /// <summary>果冻按钮四款皮肤。Blue 用于系统/视角类，Green 主操作，Orange 次主/入口，Grey 禁用/次要。</summary>
        public enum BtnSkin { Green, Blue, Orange, Grey }

        public static Sprite SkinArt(BtnSkin skin)
        {
            switch (skin)
            {
                case BtnSkin.Blue: return JellyUITheme.BtnBlueArt;
                case BtnSkin.Orange: return JellyUITheme.BtnOrangeArt;
                case BtnSkin.Grey: return JellyUITheme.BtnGreyArt;
                default: return JellyUITheme.BtnGreenArt;
            }
        }

        /// <summary>皮肤回退染色（彩色 art 缺失时白底果冻钮按 token 色染）。</summary>
        public static Color SkinFallbackTint(BtnSkin skin)
        {
            switch (skin)
            {
                case BtnSkin.Blue: return JellyUITheme.RibbonBlue;
                case BtnSkin.Orange: return JellyUITheme.BtnOrange;
                case BtnSkin.Grey: return JellyUITheme.BtnGrayBlue;
                default: return JellyUITheme.BtnGreen;
            }
        }

        /// <summary>旧代码按染色调按钮时的皮肤推断（绿/蓝/橙/灰最近匹配）。</summary>
        public static BtnSkin SkinFromTint(Color c)
        {
            if (Nearest(c, new Color(0.28f, 0.62f, 0.24f)) || Nearest(c, new Color(0.28f, 0.58f, 0.24f)) || Nearest(c, JellyUITheme.BtnGreen))
                return BtnSkin.Green;
            if (Nearest(c, new Color(0.14f, 0.48f, 0.72f)) || Nearest(c, JellyUITheme.RibbonBlue))
                return BtnSkin.Blue;
            if (Nearest(c, new Color(0.62f, 0.58f, 0.52f)) || Nearest(c, JellyUITheme.BtnGrayBlue) || Nearest(c, JellyUITheme.BtnGray))
                return BtnSkin.Grey;
            return BtnSkin.Orange;
        }

        static bool Nearest(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.35f;
        }

        // ---------------------------------------------------------------- Style2_JellyButton
        /// <summary>
        /// 通用果冻按钮：9-Slice 皮肤（白染）+ 可选左侧小图标 + 居中粗体白字（深色描边）。
        /// 统一挂载 JellyButtonFeedback 按压回弹。
        /// </summary>
        public static Button JellyButton(Transform parent, string name, string label, BtnSkin skin,
            UnityAction onClick, Vector2 size, string iconName = null, float fontSize = 30f, float iconSize = 0f)
        {
            var art = SkinArt(skin);
            var root = JellyUGUI.Rect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, size);
            bool square = Mathf.Abs(size.x - size.y) < 24f;
            var bg = root.gameObject.AddComponent<Image>();
            if (art != null)
            {
                bg.sprite = art;
                bg.color = Color.white;
                bg.type = Image.Type.Sliced;
            }
            else
            {
                bg.sprite = JellyUITheme.Btn;
                bg.color = SkinFallbackTint(skin);
                bg.type = (JellyUITheme.Btn != null && JellyUITheme.Btn.border != Vector4.zero)
                    ? Image.Type.Sliced : Image.Type.Simple;
            }
            var btn = root.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            if (onClick != null) btn.onClick.AddListener(onClick);
            root.gameObject.AddComponent<JellyButtonFeedback>();

            bool hasText = !string.IsNullOrEmpty(label) && fontSize > 0.1f;
            var labelRt = JellyUGUI.FullRect(root, "LabelRoot");
            var h = labelRt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter;
            h.spacing = (iconName != null && hasText) ? 8 : 0;
            h.childControlWidth = true;
            h.childControlHeight = false;
            h.childForceExpandWidth = false;
            if (iconName != null)
            {
                float isz = iconSize > 0f ? iconSize : fontSize * 1.05f;
                var ic = JellyUGUI.Icon(labelRt, iconName, Color.white, Vector2.zero, new Vector2(isz, isz),
                    Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
                var ile = ic.gameObject.AddComponent<LayoutElement>();
                ile.preferredWidth = isz;
                ile.preferredHeight = isz;
                ile.flexibleWidth = 0f;
            }
            if (hasText)
            {
                var txt = JellyUGUI.Text(labelRt, "Label", label, Color.white, fontSize,
                    TextAlignmentOptions.Center, outlined: true);
                txt.rectTransform.sizeDelta = new Vector2(0f, Mathf.Max(32f, fontSize * 1.4f));
                var tle = txt.gameObject.AddComponent<LayoutElement>();
                tle.flexibleWidth = 0f;
            }
            var csf = labelRt.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            return btn;
        }

        /// <summary>运行时换肤（置灰/高亮）：走皮肤而不是直接改 Image.color。</summary>
        public static void ApplySkin(Image bg, BtnSkin skin)
        {
            var art = SkinArt(skin);
            if (art != null)
            {
                bg.sprite = art;
                bg.color = Color.white;
                bg.type = Image.Type.Sliced;
            }
            else
            {
                bg.sprite = JellyUITheme.Btn;
                bg.color = SkinFallbackTint(skin);
                bg.type = Image.Type.Sliced;
            }
        }

        // ---------------------------------------------------------------- Style2_RowCard
        /// <summary>
        /// 通用列表条目卡片：圆角浅色条底板 + 左侧图标/信息区（flexible）+ 右侧 Style2_JellyButton。
        /// 用于天赋、动物场升级、离线收益等所有条目行。返回按钮便于外部控制 interactable。
        /// </summary>
        public static Button RowCard(Transform parent, string name, string label, BtnSkin skin, string btnLabel,
            bool interactable, UnityAction onClick, float height = 84f, string iconName = null,
            string btnIcon = null, float btnWidth = 240f)
        {
            var row = JellyUGUI.Rect(parent, name, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, height));
            var rowImg = row.gameObject.AddComponent<Image>();
            rowImg.sprite = JellyUITheme.Row;
            rowImg.color = JellyUITheme.RowSubBg;
            if (JellyUITheme.Row != null && JellyUITheme.Row.border != Vector4.zero) rowImg.type = Image.Type.Sliced;
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.childAlignment = TextAnchor.MiddleCenter;
            hl.spacing = 12;
            hl.padding = new RectOffset(16, 16, 8, 8);
            hl.childControlWidth = true;
            hl.childControlHeight = true;
            hl.childForceExpandWidth = false;

            if (iconName != null)
            {
                var ic = JellyUGUI.Icon(row, iconName, Color.white, Vector2.zero, new Vector2(40f, 40f),
                    Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
                var ile = ic.gameObject.AddComponent<LayoutElement>();
                ile.preferredWidth = 40f; ile.preferredHeight = 40f; ile.flexibleWidth = 0f;
            }
            // 条目文字统一 TMP（深色粗体），替代旧 legacy Text + emoji 剪影
            var txt = JellyUGUI.Text(row, "Label", label, JellyUITheme.TextNavy, 25f, TextAlignmentOptions.Left);
            txt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var btn = JellyButton(row, "Btn", btnLabel, skin, onClick, new Vector2(btnWidth, height - 20f),
                iconName: btnIcon, fontSize: 24f);
            var ble = btn.gameObject.AddComponent<LayoutElement>();
            ble.preferredWidth = btnWidth;
            ble.minWidth = btnWidth;
            ble.flexibleWidth = 0f;
            btn.interactable = interactable;
            return btn;
        }

        // ---------------------------------------------------------------- Style2_SideIconButton
        /// <summary>
        /// 主界面侧边悬浮按钮：采用 1080×2400 标准圆角果冻方块（UI_Btn_Sq_Orange / UI_Btn_Sq_Blue）+ 居中高清图标。
        /// </summary>
        public static Button SideIconButton(Transform parent, string name, string iconName, BtnSkin skin,
            UnityAction onClick, float size = 88f)
        {
            var btn = JellyButton(parent, name, "", skin, onClick, new Vector2(size, size), iconName: iconName, iconSize: size * 0.60f);
            var bg = btn.GetComponent<Image>();
            if (bg != null)
            {
                Sprite sq = skin == BtnSkin.Orange ? JellyUITheme.BtnSqOrange : (skin == BtnSkin.Blue ? JellyUITheme.BtnSqBlue : null);
                if (sq != null)
                {
                    bg.sprite = sq;
                    bg.color = Color.white;
                    bg.type = Image.Type.Sliced;
                }
            }
            return btn;
        }

        /// <summary>给悬浮钮加右上角圆润红底白字角标（如 x2），内收不越出屏幕右边缘。</summary>
        public static TMP_Text EnsureBadge(Button target, string text)
        {
            var rt = (RectTransform)target.transform;
            var badgeSp = JellyUITheme.DotRed != null ? JellyUITheme.DotRed : JellyUITheme.Btn;
            var badge = JellyUGUI.Slice(rt, "Badge", badgeSp, badgeSp == JellyUITheme.DotRed ? Color.white : JellyUITheme.BtnRed,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(-6f, -4f), new Vector2(44f, 34f), sliced: false);
            badge.raycastTarget = false;
            var badgeBtn = badge.gameObject.AddComponent<Button>();
            badgeBtn.transition = Selectable.Transition.None;
            badgeBtn.onClick.AddListener(() => target.onClick.Invoke());
            var badgeTxt = JellyUGUI.Text(badge.transform, "Txt", text, Color.white, 20f,
                TextAlignmentOptions.Center, outlined: true, useNumberFont: true,
                customMat: JellyUITheme.OrangeNumberOutlinedMaterial);
            badgeTxt.rectTransform.anchorMin = Vector2.zero;
            badgeTxt.rectTransform.anchorMax = Vector2.one;
            badgeTxt.rectTransform.offsetMin = Vector2.zero;
            badgeTxt.rectTransform.offsetMax = Vector2.zero;
            return badgeTxt;
        }
    }
}
