using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CozyMowRanch
{
    /// <summary>
    /// 天赋升级界面：天蓝缎带 + 垂直 4 张大卡（图标 / 等级徽章 / 绿色分段进度条 / 果冻升级钮）。
    /// 升级即时扣钻并同步玩家数值与存档（RanchGameManager.TryUpgradeTalent）。
    /// </summary>
    public class TalentUpgradePopup : BasePopupView
    {
        struct TalentCard
        {
            public string key;
            public Image icon;
            public TMP_Text nameText;
            public TMP_Text lvText;
            public JellyUGUI.ProgressBar bar;
            public Button btn;
            public Image btnBg;
            public TMP_Text btnText;
            public RectTransform tickRoot;
            public int cacheLv, cacheCost, cacheDiamonds;
            public string cacheName, cacheBtn;
        }

        TalentCard[] _cards;
        TMP_Text _txtDiamonds;
        int _cacheDiamondsHeader = -1;
        string _cacheDiamondHeader = "";

        static readonly string[] Keys = { "speed", "wage", "shelf", "grass" };
        static readonly string[] Icons = { "Icon_Speed", "Icon_Coin", "Icon_Box", "Icon_Drop" };
        static readonly string[] Effects = { "割草移速 +10%/级", "雇员日薪 -10%/级", "货架容量 +2件/级", "牧草再生 +15%/级" };

        protected override void Build(Vector2 cardSize)
        {
            base.Build(cardSize);
            SetRibbon("UI_Ribbon_Blue");
            TitleText.SetText("天赋 TALENTS");

            var sub = JellyUGUI.Text(Content, "Diamonds", "", JellyUITheme.TextNavy, 28f, TextAlignmentOptions.Center);
            var sle = sub.gameObject.AddComponent<LayoutElement>();
            sle.preferredHeight = 44f;
            _txtDiamonds = sub;

            var list = JellyUGUI.Rect(Content, "List", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var vlg = list.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 18;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            var lle = list.gameObject.AddComponent<LayoutElement>();
            lle.flexibleHeight = 1f;
            lle.preferredHeight = 600f;

            _cards = new TalentCard[Keys.Length];
            for (int i = 0; i < Keys.Length; i++)
                _cards[i] = MakeCard(list.transform, Keys[i], Icons[i], Effects[i]);
        }

        TalentCard MakeCard(Transform parent, string key, string icon, string effect)
        {
            var card = new TalentCard { key = key };
            var row = JellyUGUI.Rect(parent, "Card_" + key, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 136f));
            var rowImg = row.gameObject.AddComponent<Image>();
            rowImg.sprite = JellyUITheme.Row;
            rowImg.color = JellyUITheme.RowSubBg;
            if (JellyUITheme.Row != null && JellyUITheme.Row.border != Vector4.zero) rowImg.type = Image.Type.Sliced;
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 136f;
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter;
            h.spacing = 14;
            h.padding = new RectOffset(18, 18, 14, 14);
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;

            // 左：大图标（天蓝染色）
            var iconImg = JellyUGUI.Icon(row, icon, JellyUITheme.RibbonBlue, Vector2.zero, new Vector2(64f, 64f),
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            iconImg.gameObject.AddComponent<LayoutElement>().preferredWidth = 64f;

            // 中：名称 + 等级徽章 + 分段进度条
            var mid = JellyUGUI.Rect(row, "Mid", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var mle = mid.gameObject.AddComponent<LayoutElement>();
            mle.flexibleWidth = 1f;
            mle.minWidth = 220f;
            var v = mid.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 8;
            v.childControlWidth = true;
            v.childControlHeight = false;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;

            var nameRow = JellyUGUI.Rect(mid, "NameRow", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 34f));
            var nh = nameRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            nh.spacing = 10;
            nh.childAlignment = TextAnchor.MiddleCenter;
            nh.childControlWidth = true;
            nh.childControlHeight = false;
            nh.childForceExpandWidth = false;
            var nameT = JellyUGUI.Text(nameRow, "Name", "", JellyUITheme.TextBrown, 26f, TextAlignmentOptions.Left);
            nameT.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var lvT = JellyUGUI.Text(nameRow, "Lv", "", JellyUITheme.TextGrayBlue, 22f, TextAlignmentOptions.Right);
            lvT.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0f;
            var effectT = JellyUGUI.Text(mid, "Effect", effect, JellyUITheme.TextGrayBlue, 20f, TextAlignmentOptions.Left);
            effectT.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;

            var barRoot = JellyUGUI.Rect(mid, "BarRoot", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 26f));
            barRoot.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;
            var bar = JellyUGUI.MakeProgress(barRoot, "Bar", Vector2.zero, Vector2.zero);
            bar.fillRt.anchorMin = new Vector2(0f, 0f);
            bar.fillRt.anchorMax = new Vector2(0f, 1f);
            bar.fillRt.pivot = new Vector2(0f, 0.5f);
            var trackRt = bar.fillRt.parent as RectTransform;
            trackRt.anchorMin = Vector2.zero; trackRt.anchorMax = Vector2.one;
            trackRt.offsetMin = Vector2.zero; trackRt.offsetMax = Vector2.zero;

            // 右：果冻金币升级钮（常规糖果绿，最后一级突破暖橙高亮）
            var btn = JellyUGUI.JellyButton(row, "BtnUp", "", JellyUITheme.BtnGreen, () => OnClickUpgrade(key),
                new Vector2(196f, 78f), fontSize: 24f, iconName: "Icon_Gem");
            btn.gameObject.AddComponent<LayoutElement>().preferredWidth = 196f;

            card.icon = iconImg;
            card.nameText = nameT;
            card.lvText = lvT;
            card.bar = bar;
            card.btn = btn;
            card.btnBg = btn.GetComponent<Image>();
            card.btnText = btn.GetComponentInChildren<TMP_Text>();
            card.cacheLv = -1;
            card.cacheDiamonds = -1;
            card.cacheCost = -1;
            return card;
        }

        void OnClickUpgrade(string key) => Gm?.TryUpgradeTalent(key);

        TalentTreeConfig GetCfg(string key)
        {
            var trees = Gm.SSOT.wholesale_and_diamonds.cross_stage_talents.trees;
            switch (key)
            {
                case "speed": return trees.speed;
                case "wage": return trees.wage;
                case "shelf": return trees.shelf;
                default: return trees.grass;
            }
        }

        int GetLv(string key)
        {
            switch (key)
            {
                case "speed": return Gm.TalentSpeed;
                case "wage": return Gm.TalentWage;
                case "shelf": return Gm.TalentShelf;
                default: return Gm.TalentGrass;
            }
        }

        public override void RefreshData()
        {
            if (Gm == null || Gm.SSOT == null) return;

            if (_cacheDiamondsHeader != Gm.Diamonds)
            {
                _cacheDiamondsHeader = Gm.Diamonds;
                _cacheDiamondHeader = "持有钻石 " + Gm.Diamonds;
                _txtDiamonds.SetText(_cacheDiamondHeader);
            }

            for (int i = 0; i < _cards.Length; i++)
            {
                ref var c = ref _cards[i];
                var cfg = GetCfg(c.key);
                if (cfg == null) continue;
                int lv = GetLv(c.key);

                // 绿色分段进度条：首次拿到 max_lv 时铺分割线
                if (c.tickRoot == null && cfg.max_lv > 1)
                {
                    var trackRt = (RectTransform)c.bar.fillRt.parent;
                    c.tickRoot = JellyUGUI.FullRect(trackRt, "Ticks");
                    for (int s = 1; s < cfg.max_lv; s++)
                    {
                        float p = s / (float)cfg.max_lv;
                        var tick = JellyUGUI.Slice(c.tickRoot, "T" + s, null,
                            new Color(0.25f, 0.35f, 0.30f, 0.28f),
                            new Vector2(p, 0f), new Vector2(p, 1f), new Vector2(0.5f, 0.5f),
                            Vector2.zero, Vector2.zero);
                        tick.raycastTarget = false;
                        tick.rectTransform.offsetMin = new Vector2(-1.5f, 5f);
                        tick.rectTransform.offsetMax = new Vector2(1.5f, -5f);
                    }
                }
                bool maxed = lv >= cfg.max_lv;
                int cost = maxed ? 0 : cfg.costs[Mathf.Clamp(lv, 0, cfg.costs.Length - 1)];

                if (c.cacheName == null || !c.cacheName.StartsWith(cfg.name))
                {
                    c.cacheName = cfg.name;
                    c.nameText.SetText(cfg.name);
                }
                if (c.cacheLv != lv)
                {
                    c.cacheLv = lv;
                    c.lvText.SetText("Lv." + lv + "/" + cfg.max_lv);
                }
                JellyUGUI.SetProgress(ref c.bar, cfg.max_lv > 0 ? lv / (float)cfg.max_lv : 0f);

                bool afford = !maxed && Gm.Diamonds >= cost;
                if (c.cacheCost != cost)
                {
                    c.cacheCost = cost;
                    c.cacheBtn = maxed ? "已满级" : "升级 " + cost;
                    c.btnText.SetText(c.cacheBtn);
                    JellyUGUI.ApplyBtnVisual(c.btnBg, maxed ? JellyUITheme.BtnGray
                        : (lv == cfg.max_lv - 1 ? JellyUITheme.BtnOrange : JellyUITheme.BtnGreen));
                }
                bool interactable = !maxed && afford;
                if (c.btn.interactable != interactable) c.btn.interactable = interactable;
            }
        }
    }
}
