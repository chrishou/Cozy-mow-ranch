using System.Text;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

namespace CozyMowRanch
{
    /// <summary>
    /// 糖果果冻风 UGUI 构建原语 + 零 GC 文本工具。
    /// 所有可行走 Image 共用单张 Atlas，所有 TMP 文本共用同一字体（白字描边共用一份 OutlinedMaterial）。
    /// </summary>
    public static class JellyUGUI
    {
        static readonly StringBuilder _sb = new StringBuilder(96);

        // ---------------------------------------------------------------- rect helpers
        public static RectTransform Rect(Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform FullRect(Transform parent, string name)
        {
            var rt = Rect(parent, name, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        // ---------------------------------------------------------------- image helpers
        public static Image Slice(Transform parent, string name, Sprite sprite, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, bool sliced = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            if (sliced && sprite != null && sprite.border != Vector4.zero)
                img.type = Image.Type.Sliced;
            return img;
        }

        public static Image Icon(Transform parent, string iconName, Color tint, Vector2 pos, Vector2 size,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot)
        {
            // 方案二全彩图标（Icon_*）禁止 tint 覆盖，强制白色渲染
            if (JellyUITheme.IsFullColorIcon(iconName)) tint = Color.white;
            var img = Slice(parent, "Icon_" + iconName, JellyUITheme.Icon(iconName), tint,
                anchorMin, anchorMax, pivot, pos, size, sliced: false);
            img.raycastTarget = false;
            img.preserveAspect = true; // 防图标压扁拉伸
            return img;
        }

        // ---------------------------------------------------------------- text helpers
        public static TMP_Text Text(Transform parent, string name, string content, Color color, float fontSize,
            TextAlignmentOptions align, bool outlined = false, FontStyles style = FontStyles.Bold,
            bool autoSize = false, bool useNumberFont = false, Material customMat = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            t.font = useNumberFont ? JellyUITheme.NumberFont : JellyUITheme.Font;
            if (customMat != null)
                t.fontSharedMaterial = customMat;
            else if (outlined)
            {
                var mat = useNumberFont ? JellyUITheme.NumberOutlinedMaterial : JellyUITheme.OutlinedMaterial;
                if (mat != null) t.fontSharedMaterial = mat;
            }
            t.text = content;
            t.color = color;
            t.fontSize = fontSize;
            t.alignment = align;
            t.fontStyle = style;
            t.enableWordWrapping = false;
            if (autoSize)
            {
                // 数字防 "..." 截断：空间不足时自动缩小字号而非省略
                t.enableAutoSizing = true;
                t.fontSizeMin = 16f;
                t.fontSizeMax = fontSize;
                t.overflowMode = TextOverflowModes.Overflow;
            }
            else
            {
                t.overflowMode = TextOverflowModes.Ellipsis;
            }
            t.raycastTarget = false;
            return t;
        }

        /// <summary>等宽内边距填充（用于 HorizontalLayoutGroup 内图标+文字排版）。</summary>
        public static RectTransform Pad(Transform parent, float width)
        {
            var rt = Rect(parent, "Pad", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, 0));
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            le.minWidth = width;
            le.flexibleWidth = 0f;
            return rt;
        }

        // ---------------------------------------------------------------- zero-GC int text
        public static void SetInt(TMP_Text t, ref int cache, int value)
        {
            if (cache == value) return;
            cache = value;
            _sb.Length = 0;
            _sb.Append(value);
            t.SetText(_sb);
        }

        /// <summary>"D3 14:20" 时钟：天数/时/分任一变化才重建（StringBuilder 零 GC 拼装）。</summary>
        public static void SetClock(TMP_Text t, ref int cDay, ref int cHour, ref int cMin, int day, int hour, int minute)
        {
            if (cDay == day && cHour == hour && cMin == minute) return;
            cDay = day; cHour = hour; cMin = minute;
            _sb.Length = 0;
            _sb.Append('D'); _sb.Append(day);
            _sb.Append(' ');
            _sb.Append((char)('0' + (hour / 10) % 10));
            _sb.Append((char)('0' + hour % 10));
            _sb.Append(':');
            _sb.Append((char)('0' + (minute / 10) % 10));
            _sb.Append((char)('0' + minute % 10));
            t.SetText(_sb);
        }

        /// <summary>"×3" 前缀整数（库存成品计数）。</summary>
        public static void SetIntPrefixed(TMP_Text t, ref int cache, int value, char prefix)
        {
            if (cache == value) return;
            cache = value;
            _sb.Length = 0;
            _sb.Append(prefix);
            _sb.Append(value);
            t.SetText(_sb);
        }

        public static void SetInt2(TMP_Text t, ref int cacheA, int a, ref int cacheB, int b, char sep = '/')
        {
            if (cacheA == a && cacheB == b) return;
            cacheA = a;
            cacheB = b;
            _sb.Length = 0;
            _sb.Append(a);
            _sb.Append(sep);
            _sb.Append(b);
            t.SetText(_sb);
        }

        public static void SetTextCached(TMP_Text t, ref string cache, string value)
        {
            if (cache == value) return;
            cache = value;
            t.SetText(value);
        }

        // ---------------------------------------------------------------- jelly button
        /// <summary>
        /// 果冻按钮：优先套用方案二彩色按钮切片（白染），无匹配时回退白底果冻钮染色。
        /// 宽按钮走 9-Slice，近方形按钮走 Simple 圆角。
        /// 自动挂载 JellyButtonFeedback（按下 0.92x，松手 0.12s 回弹）。
        /// </summary>
        public static Button JellyButton(Transform parent, string name, string label, Color tint, UnityAction onClick,
            Vector2 size, float fontSize = 30f, string iconName = null, bool outlined = true, float iconSize = 0f)
        {
            var root = Rect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            bool square = Mathf.Abs(size.x - size.y) < 24f;
            var bg = root.gameObject.AddComponent<Image>();
            ApplyBtnVisual(bg, tint, square);
            var btn = root.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            if (onClick != null) btn.onClick.AddListener(onClick);
            root.gameObject.AddComponent<JellyButtonFeedback>();

            var labelRt = FullRect(root, "LabelRoot");
            var h = labelRt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter;
            h.spacing = 8;
            h.childControlWidth = true;
            h.childControlHeight = false;
            h.childForceExpandWidth = false;
            if (iconName != null)
            {
                float isz = iconSize > 0f ? iconSize : fontSize * 1.15f;
                var ic = Icon(labelRt, iconName, Color.white, Vector2.zero, new Vector2(isz, isz),
                    Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
                var ile = ic.gameObject.AddComponent<LayoutElement>();
                ile.preferredWidth = isz;
                ile.preferredHeight = isz;
                ile.flexibleWidth = 0f;
            }
            var txt = Text(labelRt, "Label", label, Color.white, fontSize, TextAlignmentOptions.Center, outlined);
            var tle = txt.gameObject.AddComponent<LayoutElement>();
            tle.flexibleWidth = 0f;
            var csf = labelRt.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            return btn;
        }

        /// <summary>
        /// 刷新按钮皮肤：tint 匹配到方案二彩色 art 时白色染色，否则白底果冻钮染色。
        /// 运行时状态切换（置灰/高亮）必须走本方法而不是直接改 Image.color。
        /// </summary>
        public static void ApplyBtnVisual(Image bg, Color tint, bool square = false)
        {
            var art = JellyUITheme.ResolveBtnSprite(tint);
            if (art != null)
            {
                bg.sprite = art;
                bg.color = Color.white;
                bg.type = Image.Type.Sliced;
                return;
            }
            bg.sprite = JellyUITheme.Btn;
            bg.color = tint;
            bg.type = (JellyUITheme.Btn != null && JellyUITheme.Btn.border != Vector4.zero)
                ? Image.Type.Sliced : Image.Type.Simple;
        }

        /// <summary>右上角红色圆叉果冻关闭钮：优先 UI_Btn_Close_Red 彩色 art（Simple + preserveAspect），缺失回退白底红染。</summary>
        public static Button CloseButton(Transform parent, UnityAction onClick, float size = 76f)
        {
            var btn = JellyButton(parent, "CloseBtn", "", JellyUITheme.BtnRed, onClick, new Vector2(size, size));
            var bg = btn.GetComponent<Image>();
            if (JellyUITheme.BtnCloseRed != null)
            {
                bg.sprite = JellyUITheme.BtnCloseRed;
                bg.color = Color.white;
                bg.type = Image.Type.Simple;
                bg.preserveAspect = true;
            }
            return btn;
        }

        /// <summary>胶囊信息条（Row 切片），内含可选前置图标与 TMP 文本，宽度自适应内容。</summary>
        public static RectTransform Pill(Transform parent, string name, string iconName, Color iconTint,
            string label, Color textColor, float height, float fontSize = 26f, float iconSize = 36f,
            float hPadding = 16f, bool outlined = false)
        {
            var root = Rect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(height * 2.2f, height));
            var bg = root.gameObject.AddComponent<Image>();
            // 优先方案二白底蓝边胶囊 art（白染），缺失回退白底 Row 染色
            if (JellyUITheme.RowPill != null)
            {
                bg.sprite = JellyUITheme.RowPill;
                bg.color = Color.white;
            }
            else
            {
                bg.sprite = JellyUITheme.Row;
                bg.color = JellyUITheme.RowSubBg;
            }
            if (bg.sprite != null && bg.sprite.border != Vector4.zero) bg.type = Image.Type.Sliced;
            var h = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter;
            h.spacing = 8;
            h.padding = new RectOffset((int)hPadding, (int)hPadding, 0, 0);
            h.childControlWidth = true;
            h.childControlHeight = false;
            h.childForceExpandWidth = false;
            if (iconName != null)
            {
                var ic = Icon(root, iconName, iconTint, Vector2.zero, new Vector2(iconSize, iconSize),
                    Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
                var ile = ic.gameObject.AddComponent<LayoutElement>();
                ile.preferredWidth = iconSize;
                ile.preferredHeight = iconSize;
                ile.flexibleWidth = 0f;
            }
            var txt = Text(root, "Label", label, textColor, fontSize, TextAlignmentOptions.Center, outlined);
            var tle = txt.gameObject.AddComponent<LayoutElement>();
            tle.flexibleWidth = 0f;
            var csf = root.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            return root;
        }

        // ---------------------------------------------------------------- progress bar
        public struct ProgressBar
        {
            public Image fill;
            public RectTransform fillRt;
        }

        /// <summary>圆角进度条（专用纤细胶囊槽 + 亮薄荷绿填充，锚定左侧拉伸，零 GC 改 anchorMax）。</summary>
        public static ProgressBar MakeProgress(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var trackSp = JellyUITheme.ProgTrack != null ? JellyUITheme.ProgTrack : JellyUITheme.Bar;
            var track = Slice(parent, name, trackSp, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            track.raycastTarget = false;
            var fillRt = Rect(track.transform, "Fill", Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            fillRt.offsetMin = new Vector2(1.5f, 1.5f);
            fillRt.offsetMax = new Vector2(-1.5f, -1.5f);
            fillRt.anchorMax = new Vector2(0f, 1f);
            var fill = fillRt.gameObject.AddComponent<Image>();
            bool hasProgFill = JellyUITheme.ProgFill != null;
            fill.sprite = hasProgFill ? JellyUITheme.ProgFill : JellyUITheme.Bar;
            fill.color = hasProgFill ? Color.white : JellyUITheme.GrassGreen;
            fill.type = Image.Type.Sliced;
            fill.raycastTarget = false;
            fill.enabled = false;
            return new ProgressBar { fill = fill, fillRt = fillRt };
        }

        public static void SetProgress(ref ProgressBar bar, float ratio)
        {
            ratio = Mathf.Clamp01(ratio);
            bool visible = ratio > 0.001f;
            if (bar.fill != null && bar.fill.enabled != visible)
                bar.fill.enabled = visible;
            var a = bar.fillRt.anchorMax;
            if (Mathf.Abs(a.x - ratio) > 0.001f)
                bar.fillRt.anchorMax = new Vector2(ratio, 1f);
        }
    }
}
