using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CozyMowRanch
{
    /// <summary>
    /// Style2_PopupFrame 通用弹窗底座（UIStyle2Factory 体系）：全屏黑遮罩(Alpha 0.45) + 奶白蓝边圆角主卡
    /// （ContentSizeFitter 垂直自适应、底部留白 28）+ 顶部彩带标题栏（UI_Ribbon_Blue/Green/Orange，标题上移 +12 避飘带阴影）
    /// + 右上角红底圆叉关闭钮；开启 0.22s EaseOutBack 弹性缩放 0.85 → 1.0。
    /// 所有二级弹窗共用本底座与单张 UI 贴图 + 单套 TMP 材质（新增 ≤ 3 Batches 预算）。
    /// </summary>
    public abstract class BasePopupView : MonoBehaviour
    {
        protected RectTransform CardRt;
        protected RectTransform Content;
        protected TMP_Text TitleText;
        protected Image RibbonImg;
        protected Image MaskImg;
        protected RanchGameManager Gm;

        public const float OpenSec = 0.22f;
        public const float CloseSec = 0.12f;
        protected const float EaseBackC1 = 1.70158f;
        protected const float EaseBackC3 = EaseBackC1 + 1f;

        /// <summary>全屏遮罩统一纯黑 0.45（RGBA(0,0,0,115)）。</summary>
        protected static Color MaskColor => new Color(0f, 0f, 0f, 0.45f);

        Action _onClosed;
        Coroutine _anim;

        public bool IsOpen => gameObject != null && gameObject.activeSelf;

        public static T Create<T>(Transform parent, string name, Vector2 cardSize) where T : BasePopupView
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;   // 防父节点残留偏移
            rt.localScale = Vector3.one;          // 防父节点缩放污染（等价 Instantiate(prefab, root, false) 后重置）
            var view = go.AddComponent<T>();
            view.Build(cardSize);
            go.SetActive(false);
            return view;
        }

        protected virtual void Build(Vector2 cardSize)
        {
            // 1. 全屏黑遮罩（RGBA(0,0,0,115) ≈ 0.45，拦截底层点击）
            MaskImg = JellyUGUI.Slice(transform, "Mask", null, MaskColor,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            MaskImg.rectTransform.offsetMin = Vector2.zero;
            MaskImg.rectTransform.offsetMax = Vector2.zero;
            MaskImg.raycastTarget = true; // 拦截底层 3D 场景与侧边 x2 按钮点击

            // 2. 奶白蓝边圆角主卡（卡片挂 VLG + CSF 垂直自适应，底部固定留白 28，杜绝底部大空白）
            CardRt = JellyUGUI.Slice(transform, "Card", JellyUITheme.Card, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, cardSize)
                .rectTransform;
            var cardVlg = CardRt.gameObject.AddComponent<VerticalLayoutGroup>();
            cardVlg.spacing = 0;
            cardVlg.padding = new RectOffset(0, 0, 120, 28); // 顶部让位缎带，底部固定留白 28
            cardVlg.childControlWidth = true;
            cardVlg.childControlHeight = true;
            cardVlg.childForceExpandWidth = true;
            cardVlg.childForceExpandHeight = false;
            var cardCsf = CardRt.gameObject.AddComponent<ContentSizeFitter>();
            cardCsf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            cardCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // 3. 彩带标题栏（子类 SetRibbon 切 UI_Ribbon_Blue/Green/Orange；默认白底染暖橙）
            RibbonImg = JellyUGUI.Slice(CardRt, "Ribbon", JellyUITheme.Ribbon, JellyUITheme.RibbonOrange,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, 20f), new Vector2(cardSize.x - 140f, 110f));
            var rle0 = RibbonImg.gameObject.AddComponent<LayoutElement>();
            rle0.ignoreLayout = true; // 卡片挂布局组（CSF），缎带保持绝对定位压顶边
            TitleText = JellyUGUI.Text(RibbonImg.transform, "Title", "", Color.white, 42f,
                TextAlignmentOptions.Center, outlined: true);
            var trt = TitleText.rectTransform;
            trt.anchorMin = new Vector2(0.5f, 0.5f); trt.anchorMax = new Vector2(0.5f, 0.5f);
            trt.pivot = new Vector2(0.5f, 0.5f);
            trt.sizeDelta = new Vector2(cardSize.x - 220f, 64f);
            trt.anchoredPosition = new Vector2(0f, 12f); // 标题上移 +12，避开丝带底部飘带阴影区

            // 4. 右上角红色圆叉果冻关闭钮（UI_Btn_Close_Red 彩色 art）
            var closeBtn = JellyUGUI.CloseButton(CardRt, Close, 76f);
            var crt = (RectTransform)closeBtn.transform;
            crt.anchorMin = new Vector2(1f, 1f); crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(1f, 1f);
            crt.anchoredPosition = new Vector2(22f, 22f);
            var cle0 = closeBtn.gameObject.AddComponent<LayoutElement>();
            cle0.ignoreLayout = true;

            // 5. 内容区（顶部锚定 + 自身 CSF，高度由条目 preferredHeight 之和决定）
            Content = JellyUGUI.Rect(CardRt, "Content", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            Content.offsetMin = new Vector2(46f, 0f);
            Content.offsetMax = new Vector2(-46f, 0f);
            var contentCsf = Content.gameObject.AddComponent<ContentSizeFitter>();
            contentCsf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            contentCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var contentLe = Content.gameObject.AddComponent<LayoutElement>();
            contentLe.flexibleWidth = 1f;

            // 6. 内容区统一 VLG（公共底座强制左右/底部内边距 24，元素严禁顶破外框）；
            //    子类 AddComponent<VerticalLayoutGroup> 复用本组件，只调整 spacing，勿覆盖 padding。
            var contentVlg = Content.gameObject.AddComponent<VerticalLayoutGroup>();
            contentVlg.spacing = 24;
            contentVlg.padding = new RectOffset(24, 24, 10, 24);
            contentVlg.childControlWidth = true;
            contentVlg.childControlHeight = false;
            contentVlg.childForceExpandWidth = true;
            contentVlg.childForceExpandHeight = false;
        }

        public void Attach(RanchGameManager gm) { Gm = gm; }

        /// <summary>换方案二彩色拱形缎带（UI_Ribbon_Orange/Blue/Green），白色染色 9-Slice 拉伸；缺失时保留白底染色。</summary>
        protected void SetRibbon(string spriteName)
        {
            var sp = JellyUITheme.Icon(spriteName);
            if (sp == null) return;
            RibbonImg.sprite = sp;
            RibbonImg.color = Color.white;
            RibbonImg.type = sp.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        }

        /// <summary>刷新数据并播放入场动画；onClosed 在弹窗完全关闭后回调（用于同步 gm 状态）。</summary>
        public void RefreshAndOpen(Action onClosed)
        {
            RefreshData();
            Open(onClosed);
        }

        public void Open(Action onClosed = null)
        {
            _onClosed = onClosed;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (_anim != null) StopCoroutine(_anim);
            _anim = StartCoroutine(CoOpenAnim());
        }

        public void Close()
        {
            if (!IsOpen) return;
            if (_anim != null) StopCoroutine(_anim);
            _anim = StartCoroutine(CoCloseAnim());
        }

        /// <summary>数据驱动刷新（打开时与常驻期间由 PopupHost 驱动）。</summary>
        public abstract void RefreshData();

        IEnumerator CoOpenAnim()
        {
            float t = 0f;
            Color c = MaskColor;
            while (t < OpenSec)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / OpenSec);
                float ease = 1f + EaseBackC3 * Mathf.Pow(k - 1f, 3f) + EaseBackC1 * Mathf.Pow(k - 1f, 2f);
                CardRt.localScale = Vector3.LerpUnclamped(Vector3.one * 0.85f, Vector3.one, ease);
                c.a = MaskColor.a * k;
                MaskImg.color = c;
                yield return null;
            }
            CardRt.localScale = Vector3.one;
            MaskImg.color = MaskColor;
            _anim = null;
        }

        IEnumerator CoCloseAnim()
        {
            float t = 0f;
            Vector3 fromScale = CardRt.localScale;
            Color c = MaskImg.color;
            while (t < CloseSec)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / CloseSec);
                CardRt.localScale = Vector3.LerpUnclamped(fromScale, Vector3.one * 0.9f, k);
                c.a = Mathf.Lerp(MaskColor.a, 0f, k);
                MaskImg.color = c;
                yield return null;
            }
            gameObject.SetActive(false);
            _anim = null;
            var cb = _onClosed;
            _onClosed = null;
            cb?.Invoke();
        }

        protected static float EaseOutBack(float k)
        {
            return 1f + EaseBackC3 * Mathf.Pow(k - 1f, 3f) + EaseBackC1 * Mathf.Pow(k - 1f, 2f);
        }
    }
}
