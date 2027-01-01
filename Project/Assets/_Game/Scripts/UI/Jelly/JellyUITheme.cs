using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace CozyMowRanch
{
    /// <summary>
    /// 方案二「清新糖果果冻风」统一 UI 主题：色板 Token + 1024x1024 单图集（离线打包，运行时 Sprite.Create）
    /// + 统一 TMP 字体/材质。所有 HUD 与二级弹窗共用本主题，确保单 Atlas + 单 TMP 材质的低 DrawCall 预算。
    /// </summary>
    public static class JellyUITheme
    {
        public static bool Ready { get; private set; }

        // ---- 9-Slice 基础切片 ----
        public static Sprite Card { get; private set; }   // UI_Card_Main_9Slice 奶白蓝边圆角主卡（彩色成品 art，白色染色）
        public static Sprite Row { get; private set; }    // UI_Row_Sub_9Slice 浅色内嵌信息条
        public static Sprite Ribbon { get; private set; } // UI_Ribbon_Header_White_9Slice 白底拱形缎带（运行时染色，回退用）
        public static Sprite Btn { get; private set; }    // UI_Btn_Jelly_White_9Slice 白底高光果冻按钮（运行时染色，回退用）
        public static Sprite Bar { get; private set; }   // UI_Progress_Bar_9Slice 圆角进度条

        // ---- 方案二彩色成品切片（Style2_Jelly，全彩 art，使用时一律白色染色）----
        public static Sprite BtnGreenArt { get; private set; }   // UI_Btn_Green_9Slice
        public static Sprite BtnBlueArt { get; private set; }    // UI_Btn_Blue_9Slice
        public static Sprite BtnOrangeArt { get; private set; }  // UI_Btn_Orange_9Slice
        public static Sprite BtnGreyArt { get; private set; }    // UI_Btn_Grey_9Slice
        public static Sprite BtnCloseRed { get; private set; }   // UI_Btn_Close_Red 红底圆叉
        public static Sprite RowPill { get; private set; }       // UI_Row_Pill_9Slice 白底蓝边胶囊
        // ---- 2026-12-22 1080x2400 全量切图 9-Slice 资产（Atlas_MainUI / 单 1024x1024 图集）----
        public static Sprite HudPillCream { get; private set; }         // UI_HUD_Pill_Cream (213x80, 24,24,20,20)
        public static Sprite HudCurrencyBar { get; private set; }       // UI_HUD_CurrencyBar (410x80, 32,32,20,20)
        public static Sprite BtnSqOrange { get; private set; }          // UI_Btn_Sq_Orange (76x76)
        public static Sprite BtnSqBlue { get; private set; }            // UI_Btn_Sq_Blue (76x76)
        public static Sprite TabOrange { get; private set; }            // UI_Tab_Orange (246x130)
        public static Sprite TabMint { get; private set; }              // UI_Tab_Mint (246x130)
        public static Sprite TabLocked { get; private set; }            // UI_Tab_Locked (246x130)
        public static Sprite QuestTabCollapsed { get; private set; }    // UI_Quest_Tab_Collapsed (242x97, 36,0,24,24)
        public static Sprite QuestDrawerExpanded { get; private set; }  // UI_Quest_Drawer_Expanded (542x97, 36,0,24,24)
        public static Sprite BtnRewardOrange { get; private set; }      // UI_Btn_Reward_Orange
        public static Sprite PopupHeaderMint { get; private set; }      // UI_Popup_Header_Mint (635x108, 48,48,24,24)
        public static Sprite PopupCardCream { get; private set; }       // UI_Popup_Card_Cream
        public static Sprite BannerMintSoft { get; private set; }       // UI_Banner_MintSoft (784x80)
        public static Sprite PillAmber { get; private set; }            // UI_Pill_Amber
        public static Sprite CardWhite { get; private set; }            // UI_Card_White (784x138)
        public static Sprite CardLocked { get; private set; }           // UI_Card_Locked (784x138)
        public static Sprite BtnUpgradeMint { get; private set; }       // UI_Btn_Upgrade_Mint (188x72)
        public static Sprite BtnLocked { get; private set; }            // UI_Btn_Locked (188x72)
        public static Sprite BarBg { get; private set; }                // UI_Bar_Bg (360x18)
        public static Sprite BarFillMint { get; private set; }          // UI_Bar_Fill_Mint (360x18)
        public static Sprite FooterSkyBlue { get; private set; }        // UI_Footer_SkyBlue (784x100)
        public static Sprite BtnAdOrange { get; private set; }          // UI_Btn_Ad_Orange (250x72)
        public static Sprite PillMintSoft { get; private set; }         // UI_Pill_MintSoft
        public static Sprite IconBoxWarm { get; private set; }          // UI_IconBox_Warm
        public static Sprite DotRed { get; private set; }               // UI_Dot_Red

        // 兼容旧引用属性（全部指向最新 1080x2400 标准切片，零破坏）
        public static Sprite DrawerCreamLeftRound => QuestDrawerExpanded ?? QuestTabCollapsed;
        public static Sprite BtnApricotArt => TabOrange;
        public static Sprite BtnMintArt => BtnUpgradeMint ?? TabMint;
        public static Sprite BtnPlaceholderArt => TabLocked;
        public static Sprite CardWarmCream => PopupCardCream;
        public static Sprite TalentCardWhite => CardWhite;
        public static Sprite CapLockPill => BtnLocked;
        public static Sprite TopPillFrosted => HudPillCream;
        public static Sprite ProgTrack => BarBg;
        public static Sprite ProgFill => BarFillMint;
        public static Sprite AmberPill => PillAmber;
        public static Sprite MintBadge => PillMintSoft;

        /// <summary>全彩独立图标（Icon_ / UI_Icon_ / UI_Talent_ / UI_Btn_Plus_Green）：必须白色渲染，禁止彩色 tint 覆盖。</summary>
        public static bool IsFullColorIcon(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return name.StartsWith("Icon_", System.StringComparison.Ordinal)
                || name.StartsWith("UI_Icon_", System.StringComparison.Ordinal)
                || name.StartsWith("UI_Talent_", System.StringComparison.Ordinal)
                || name == "UI_Btn_Plus_Green";
        }

        /// <summary>
        /// 按 tint 匹配方案二彩色按钮切片（BtnGreen/BtnOrange → 绿/橙 art，BtnGrayBlue/BtnGray → 灰 art）。
        /// 无匹配返回 null，调用方回退白底果冻钮染色。
        /// </summary>
        public static Sprite ResolveBtnSprite(Color tint)
        {
            if (BtnGreenArt == null && BtnOrangeArt == null && BtnGreyArt == null) return null;
            if (Approx(tint, BtnGreen)) return BtnGreenArt;
            if (Approx(tint, BtnOrange)) return BtnOrangeArt;
            if (Approx(tint, BtnGrayBlue) || Approx(tint, BtnGray)) return BtnGreyArt;
            return null;
        }

        static bool Approx(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) < 0.02f && Mathf.Abs(a.g - b.g) < 0.02f
                && Mathf.Abs(a.b - b.b) < 0.02f && Mathf.Abs(a.a - b.a) < 0.02f;
        }

        // ---- 色彩 Token（规范 4.1）----
        public static readonly Color CardBg = Hex("FFFDF7");
        public static readonly Color CardStroke = Hex("D8E4EE");
        public static readonly Color RowSubBg = Hex("FBF7EE");
        public static readonly Color RowSubBlue = Hex("ECF5FC");
        public static readonly Color RibbonOrange = Hex("FF9E2C"); // 日结 / 活动激励
        public static readonly Color RibbonBlue = Hex("2FA4FF");   // 天赋 / 系统功能
        public static readonly Color RibbonGreen = Hex("4CD048"); // 农场扩建 / 生态成长
        public static readonly Color BtnGreen = Hex("3FD13F");     // 主操作 / 激励视频
        public static readonly Color BtnGreenEdge = Hex("259625");
        public static readonly Color BtnOrange = Hex("FFA326");   // 次主操作 / 领奖
        public static readonly Color BtnOrangeEdge = Hex("D47208");
        public static readonly Color BtnGrayBlue = Hex("E2EBF2"); // 普通领取 / 次要
        public static readonly Color BtnRed = Hex("F24949");      // 关闭 / 警告
        public static readonly Color BtnGray = Hex("C7CFD8");     // 禁用态
        public static readonly Color TextBrown = Hex("4A3525");
        public static readonly Color TextNavy = Hex("2C3E50");
        public static readonly Color TextGrayBlue = Hex("3D5166");
        public static readonly Color GoldLight = Hex("FFE066");
        public static readonly Color GoldDark = Hex("F5B82E");
        public static readonly Color MaskDim = new Color(0.09f, 0.11f, 0.14f, 0.5f);
        public static readonly Color GrassGreen = Hex("5BC94A");

        // ---- TMP 字体与共享材质（中文主字体 + DIN-Bold 等宽数字字体，全游戏复用零重复实例化）----
        static TMP_FontAsset _font;
        static TMP_FontAsset _numberFont;
        static Material _outlinedMat;
        static Material _mintHeaderOutlinedMat;
        static Material _orangeAdOutlinedMat;
        static Material _numberOutlinedMat;
        static Material _orangeNumberOutlinedMat;
        static readonly Dictionary<string, Sprite> _icons = new Dictionary<string, Sprite>(128);

        public static TMP_FontAsset Font
        {
            get
            {
                Ensure();
                return _font;
            }
        }

        /// <summary>等宽数字专用字体（DIN-Bold / Bahnschrift），用于货币、倒计时、蓝钻价格与进度数字，防抖动。</summary>
        public static TMP_FontAsset NumberFont
        {
            get
            {
                Ensure();
                return _numberFont != null ? _numberFont : _font;
            }
        }

        static Material BuildOutlinedMat(TMP_FontAsset font, string matName, Color outlineCol, float outlineWidth, float dilate = 0.08f)
        {
            if (font == null || font.material == null) return null;
            var m = new Material(font.material);
            m.name = matName;
            // TMP_SDF-Mobile 必须显式开启 OUTLINE_ON / UNDERLAY_ON 宏，否则描边与阴影会被 GPU 裁剪不渲染
            m.EnableKeyword(ShaderUtilities.Keyword_Outline);
            m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            if (m.HasProperty(ShaderUtilities.ID_FaceDilate))
                m.SetFloat(ShaderUtilities.ID_FaceDilate, dilate);
            if (m.HasProperty(ShaderUtilities.ID_OutlineWidth))
                m.SetFloat(ShaderUtilities.ID_OutlineWidth, outlineWidth);
            if (m.HasProperty(ShaderUtilities.ID_OutlineColor))
                m.SetColor(ShaderUtilities.ID_OutlineColor, outlineCol);
            if (m.HasProperty(ShaderUtilities.ID_UnderlayColor))
                m.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(outlineCol.r * 0.45f, outlineCol.g * 0.45f, outlineCol.b * 0.45f, 0.48f));
            if (m.HasProperty(ShaderUtilities.ID_UnderlayOffsetX))
                m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
            if (m.HasProperty(ShaderUtilities.ID_UnderlayOffsetY))
                m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.55f);
            if (m.HasProperty(ShaderUtilities.ID_UnderlayDilate))
                m.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.18f);
            if (m.HasProperty(ShaderUtilities.ID_UnderlaySoftness))
                m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.28f);
            return m;
        }

        /// <summary>通用白字深棕描边材质（全游戏共享唯一实例）。</summary>
        public static Material OutlinedMaterial
        {
            get
            {
                Ensure();
                if (_outlinedMat == null)
                    _outlinedMat = BuildOutlinedMat(_font, "JellyTMP_Outlined", Hex("3E2A17"), 0.22f, 0.08f);
                return _outlinedMat;
            }
        }

        /// <summary>全局天赋弹窗大标题专用深绿厚描边材质（字 #FFFDF5 描边 #1F5E3B + 立体投影）。</summary>
        public static Material MintHeaderOutlinedMaterial
        {
            get
            {
                Ensure();
                if (_mintHeaderOutlinedMat == null)
                    _mintHeaderOutlinedMat = BuildOutlinedMat(_font, "JellyTMP_MintHeaderOutlined", Hex("1F5E3B"), 0.28f, 0.14f);
                return _mintHeaderOutlinedMat;
            }
        }

        /// <summary>橙色激励视频/员工顶栏专用暖棕橙描边材质（字 #FFFFFF 描边 #993E00）。</summary>
        public static Material OrangeAdOutlinedMaterial
        {
            get
            {
                Ensure();
                if (_orangeAdOutlinedMat == null)
                    _orangeAdOutlinedMat = BuildOutlinedMat(_font, "JellyTMP_OrangeAdOutlined", Hex("993E00"), 0.26f, 0.12f);
                return _orangeAdOutlinedMat;
            }
        }

        /// <summary>薄荷绿按钮 DIN-Bold 数字白字厚描边材质（用于蓝钻价格 15/30 与绿钞雇佣价）。</summary>
        public static Material NumberOutlinedMaterial
        {
            get
            {
                Ensure();
                if (_numberOutlinedMat == null)
                {
                    var nf = NumberFont;
                    _numberOutlinedMat = nf == _font
                        ? OutlinedMaterial
                        : BuildOutlinedMat(nf, "JellyTMP_NumberOutlined", Hex("17593A"), 0.28f, 0.16f);
                }
                return _numberOutlinedMat;
            }
        }

        /// <summary>暖橙按钮 DIN-Bold 数字白字厚描边材质（用于任务奖励 +50/+60 与橙色价格按钮）。</summary>
        public static Material OrangeNumberOutlinedMaterial
        {
            get
            {
                Ensure();
                if (_orangeNumberOutlinedMat == null)
                {
                    var nf = NumberFont;
                    _orangeNumberOutlinedMat = nf == _font
                        ? OrangeAdOutlinedMaterial
                        : BuildOutlinedMat(nf, "JellyTMP_OrangeNumberOutlined", Hex("993E00"), 0.28f, 0.16f);
                }
                return _orangeNumberOutlinedMat;
            }
        }

        public static Sprite Icon(string name)
        {
            Ensure();
            return _icons.TryGetValue(name, out var s) ? s : null;
        }

        public static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString("#" + h, out var c);
            return c;
        }

        /// <summary>幂等初始化：图集 + 图标 + 字体。任何失败都降级（白色无描边），绝不阻塞游戏。</summary>
        public static void Ensure()
        {
            if (Ready) return;
            Ready = true; // 防重入
            try { LoadAtlas(); } catch (System.Exception e) { Debug.LogWarning("[Jelly] atlas load failed: " + e.Message); }
            try { LoadFont(); } catch (System.Exception e) { Debug.LogWarning("[Jelly] font load failed: " + e.Message); }
        }

        /// <summary>单张 1024x1024 UI 图集全部 83 枚 sprite（24 枚官方成品 Icon + 28 枚 9-Slice 底板 + 31 枚历史二级弹窗兼容图）。</summary>
        static readonly string[] AtlasSpriteNames =
        {
            // 2026-12-22 v2 绿色钞票版 24 枚透明底成品 Icon（128x128 官方包，普通货币统一使用 UI_Icon_Cash 禁用绿钞）
            "UI_Icon_Sun", "UI_Icon_Moon", "UI_Icon_Cash", "UI_Icon_Diamond", "UI_Btn_Plus_Green",
            "UI_Icon_Trophy", "UI_Icon_Settings", "UI_Icon_Hat", "UI_Icon_Sprout", "UI_Icon_Lock",
            "UI_Icon_MedalCheck", "UI_Icon_VideoAd",
            "UI_Talent_Boot", "UI_Talent_Blade", "UI_Talent_Bag", "UI_Talent_MilkHay",
            "UI_Talent_Team", "UI_Talent_Dew", "UI_Talent_Sign", "UI_Talent_Fund", "UI_Talent_VIP",
            "UI_Icon_Egg", "UI_Icon_Milk", "UI_Icon_Grass",
            // 2026-12-22 1080x2400 无字 9-Slice 底板与通用角标（28 枚）
            "UI_HUD_Pill_Cream", "UI_HUD_CurrencyBar", "UI_Btn_Sq_Orange", "UI_Btn_Sq_Blue",
            "UI_Tab_Orange", "UI_Tab_Mint", "UI_Tab_Locked",
            "UI_Quest_Tab_Collapsed", "UI_Quest_Drawer_Expanded", "UI_Btn_Reward_Orange",
            "UI_Popup_Header_Mint", "UI_Btn_Close_Red", "UI_Popup_Card_Cream",
            "UI_Banner_MintSoft", "UI_Pill_Amber", "UI_Card_White", "UI_Card_Locked",
            "UI_Btn_Upgrade_Mint", "UI_Btn_Locked", "UI_Bar_Bg", "UI_Bar_Fill_Mint",
            "UI_Footer_SkyBlue", "UI_Btn_Ad_Orange", "UI_Pill_MintSoft", "UI_IconBox_Warm",
            "UI_Icon_ArrowL", "UI_Icon_ArrowR", "UI_Dot_Red",
            // 保留的二级弹窗兼容切片与旧图标（31 枚，全在同一 1024x1024 单图集内）
            "UI_Card_Main_9Slice", "UI_Row_Sub_9Slice", "UI_Ribbon_Header_White_9Slice",
            "UI_Btn_Jelly_White_9Slice", "UI_Progress_Bar_9Slice", "UI_Row_Pill_9Slice",
            "UI_Btn_Green_9Slice", "UI_Btn_Blue_9Slice", "UI_Btn_Grey_9Slice", "UI_Btn_Orange_9Slice",
            "UI_Ribbon_Blue", "UI_Ribbon_Green", "UI_Ribbon_Orange",
            "Icon_Barn", "Icon_Box", "Icon_Cake", "Icon_Camera", "Icon_Cheese", "Icon_Chicken",
            "Icon_Cow", "Icon_Drop", "Icon_Megaphone", "Icon_Mower", "Icon_Play", "Icon_Sheep",
            "Icon_Speed", "Icon_Star", "Icon_Sweater", "Icon_TourBus", "Icon_Up", "Icon_Wool",
        };

        static void LoadAtlas()
        {
            // 离线单贴图方案（1024x1024 单 Texture + manifest 运行时 Sprite.Create）。
            // 双路加载：先 Resources；miss 时直读 StreamingAssets 文件（绕过导入管线，PNG 用 LoadImage 解码为可读纹理）。
            var tex = Resources.Load<Texture2D>("Jelly/T_UI_JellyAtlas_1024");
            var manifestAsset = Resources.Load<TextAsset>("Jelly/jelly_atlas_manifest");
            string json = manifestAsset != null ? manifestAsset.text : null;
            if (tex == null || json == null)
            {
                try
                {
                    var dir = System.IO.Path.Combine(Application.streamingAssetsPath, "Jelly");
                    if (tex == null)
                    {
                        var bytes = System.IO.File.ReadAllBytes(System.IO.Path.Combine(dir, "T_UI_JellyAtlas_1024.png"));
                        tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                        tex.LoadImage(bytes); // 生成可读纹理
                        tex.filterMode = FilterMode.Bilinear;
                        tex.name = "T_UI_JellyAtlas_1024";
                    }
                    if (json == null)
                        json = System.IO.File.ReadAllText(System.IO.Path.Combine(dir, "jelly_atlas_manifest.json"));
                    Debug.Log("[Jelly] loaded from StreamingAssets (Resources import unavailable)");
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("[Jelly] StreamingAssets fallback failed: " + e.Message);
                }
            }
            JellyAtlasManifest manifest = null;
            if (json != null)
            {
                try { manifest = JsonUtility.FromJson<JellyAtlasManifest>(json); }
                catch (System.Exception e) { Debug.LogWarning("[Jelly] manifest parse failed: " + e.Message); }
            }
            Debug.Log("[Jelly] probe tex=" + (tex != null ? tex.width + "x" + tex.height + " readable=" + tex.isReadable : "NULL")
                + " defs=" + (manifest != null && manifest.sprites != null ? manifest.sprites.Length : -1));
            if (tex == null || manifest == null || manifest.sprites == null)
            {
                Debug.LogWarning("[Jelly] offline atlas unavailable, UI sprites missing");
                return;
            }

            int loaded = 0;
            for (int i = 0; i < AtlasSpriteNames.Length; i++)
            {
                var name = AtlasSpriteNames[i];
                var d = FindDef(manifest, name);
                if (d == null) { Debug.LogWarning("[Jelly] sprite missing in manifest: " + name); continue; }
                try
                {
                    var border = d.border != null && d.border.Length == 4
                        ? new Vector4(d.border[0], d.border[1], d.border[2], d.border[3])
                        : Vector4.zero;
                    var sp = Sprite.Create(tex, new Rect(d.x, d.y, d.w, d.h), new Vector2(0.5f, 0.5f),
                        100f, 0, SpriteMeshType.FullRect, border);
                    sp.name = name;
                    loaded++;
                    _icons[name] = sp;
                    switch (name)
                    {
                        case "UI_Card_Main_9Slice": Card = sp; break;
                        case "UI_Row_Sub_9Slice": Row = sp; break;
                        case "UI_Ribbon_Header_White_9Slice": Ribbon = sp; break;
                        case "UI_Btn_Jelly_White_9Slice": Btn = sp; break;
                        case "UI_Progress_Bar_9Slice": Bar = sp; break;
                        case "UI_Btn_Green_9Slice": BtnGreenArt = sp; break;
                        case "UI_Btn_Blue_9Slice": BtnBlueArt = sp; break;
                        case "UI_Btn_Orange_9Slice": BtnOrangeArt = sp; break;
                        case "UI_Btn_Grey_9Slice": BtnGreyArt = sp; break;
                        case "UI_Btn_Close_Red": BtnCloseRed = sp; break;
                        case "UI_Row_Pill_9Slice": RowPill = sp; break;
                        case "UI_HUD_Pill_Cream": HudPillCream = sp; break;
                        case "UI_HUD_CurrencyBar": HudCurrencyBar = sp; break;
                        case "UI_Btn_Sq_Orange": BtnSqOrange = sp; break;
                        case "UI_Btn_Sq_Blue": BtnSqBlue = sp; break;
                        case "UI_Tab_Orange": TabOrange = sp; break;
                        case "UI_Tab_Mint": TabMint = sp; break;
                        case "UI_Tab_Locked": TabLocked = sp; break;
                        case "UI_Quest_Tab_Collapsed": QuestTabCollapsed = sp; break;
                        case "UI_Quest_Drawer_Expanded": QuestDrawerExpanded = sp; break;
                        case "UI_Btn_Reward_Orange": BtnRewardOrange = sp; break;
                        case "UI_Popup_Header_Mint": PopupHeaderMint = sp; break;
                        case "UI_Popup_Card_Cream": PopupCardCream = sp; break;
                        case "UI_Banner_MintSoft": BannerMintSoft = sp; break;
                        case "UI_Pill_Amber": PillAmber = sp; break;
                        case "UI_Card_White": CardWhite = sp; break;
                        case "UI_Card_Locked": CardLocked = sp; break;
                        case "UI_Btn_Upgrade_Mint": BtnUpgradeMint = sp; break;
                        case "UI_Btn_Locked": BtnLocked = sp; break;
                        case "UI_Bar_Bg": BarBg = sp; break;
                        case "UI_Bar_Fill_Mint": BarFillMint = sp; break;
                        case "UI_Footer_SkyBlue": FooterSkyBlue = sp; break;
                        case "UI_Btn_Ad_Orange": BtnAdOrange = sp; break;
                        case "UI_Pill_MintSoft": PillMintSoft = sp; break;
                        case "UI_IconBox_Warm": IconBoxWarm = sp; break;
                        case "UI_Dot_Red": DotRed = sp; break;
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("[Jelly] Sprite.Create failed for " + name + ": " + e.Message);
                }
            }

            // 兼容别名映射：确保全工程旧 Icon_* 引用全部自动升级为 v2 绿色钞票版 24 枚官方高清成品 Icon
            AliasIcon("Icon_Sun", "UI_Icon_Sun");
            AliasIcon("Icon_Moon", "UI_Icon_Moon");
            AliasIcon("Icon_Coin", "UI_Icon_Cash");
            AliasIcon("UI_Icon_Coin", "UI_Icon_Cash");
            AliasIcon("Icon_Gem", "UI_Icon_Diamond");
            AliasIcon("Icon_Plus", "UI_Btn_Plus_Green");
            AliasIcon("Icon_Trophy", "UI_Icon_Trophy");
            AliasIcon("Icon_Gear", "UI_Icon_Settings");
            AliasIcon("Icon_GearWhite", "UI_Icon_Settings");
            AliasIcon("Icon_StrawHat", "UI_Icon_Hat");
            AliasIcon("Icon_Sprout", "UI_Icon_Sprout");
            AliasIcon("Icon_Lock", "UI_Icon_Lock");
            AliasIcon("Icon_Medal", "UI_Icon_MedalCheck");
            AliasIcon("Icon_CheckGreen", "UI_Icon_MedalCheck");
            AliasIcon("Icon_VideoWhite", "UI_Icon_VideoAd");
            AliasIcon("Icon_Egg", "UI_Icon_Egg");
            AliasIcon("Icon_Milk", "UI_Icon_Milk");
            AliasIcon("Icon_Hay", "UI_Icon_Grass");
            AliasIcon("Icon_Backpack", "UI_Talent_Bag");
            AliasIcon("Icon_WingBoot", "UI_Talent_Boot");
            AliasIcon("Icon_GoldBlade", "UI_Talent_Blade");
            AliasIcon("Icon_SoldSign", "UI_Talent_Sign");
            AliasIcon("Icon_ChevLeft", "UI_Icon_ArrowL");
            AliasIcon("Icon_ChevRight", "UI_Icon_ArrowR");

            LoadV103IconAtlas();

            Debug.Log(string.Format("[Jelly] offline atlas loaded: {0}/{1} sprites, _icons={2}", loaded, AtlasSpriteNames.Length, _icons.Count));
        }

        /// <summary>加载 V10.3 新增 39 枚透明糖果果冻风图标单图集（T_UI_V103_Icons_1024，仅 1 DrawCall）。</summary>
        static void LoadV103IconAtlas()
        {
            var tex = Resources.Load<Texture2D>("Jelly/T_UI_V103_Icons_1024");
            var manifestAsset = Resources.Load<TextAsset>("Jelly/v103_icons_manifest");
            string json = manifestAsset != null ? manifestAsset.text : null;
            if (tex == null || json == null)
            {
                try
                {
                    var dir = System.IO.Path.Combine(Application.streamingAssetsPath, "Jelly");
                    var texPath = System.IO.Path.Combine(dir, "T_UI_V103_Icons_1024.png");
                    var manPath = System.IO.Path.Combine(dir, "v103_icons_manifest.json");
                    if (tex == null && System.IO.File.Exists(texPath))
                    {
                        var bytes = System.IO.File.ReadAllBytes(texPath);
                        tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                        tex.LoadImage(bytes);
                        tex.filterMode = FilterMode.Bilinear;
                        tex.name = "T_UI_V103_Icons_1024";
                    }
                    if (json == null && System.IO.File.Exists(manPath))
                        json = System.IO.File.ReadAllText(manPath);
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("[Jelly] V10.3 StreamingAssets fallback failed: " + e.Message);
                }
            }
            if (tex == null || string.IsNullOrEmpty(json)) return;
            var manifest = JsonUtility.FromJson<JellyAtlasManifest>(json);
            if (manifest == null || manifest.sprites == null) return;
            for (int i = 0; i < manifest.sprites.Length; i++)
            {
                var d = manifest.sprites[i];
                if (d == null || string.IsNullOrEmpty(d.name)) continue;
                var sp = Sprite.Create(tex, new Rect(d.x, d.y, d.w, d.h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                sp.name = d.name;
                _icons[d.name] = sp;
            }
            // 优先使用新版高清绿钞图标覆盖旧版映射
            if (_icons.TryGetValue("Icon_Cash_Green", out var cashSp) && cashSp != null)
            {
                _icons["UI_Icon_Cash"] = cashSp;
                _icons["Icon_Coin"] = cashSp;
            }
            AliasIcon("Icon_Log", "Icon_PineLog");
        }

        /// <summary>按 V10.3 资源枚举返回对应糖果果冻风 2D 图标 Sprite。</summary>
        public static Sprite GetResourceSprite(RanchV10Resource res)
        {
            Ensure();
            string key;
            switch (res)
            {
                case RanchV10Resource.Wheat: key = "Icon_Wheat"; break;
                case RanchV10Resource.Plank: key = "Icon_Plank"; break;
                case RanchV10Resource.Egg: key = "Icon_Egg"; break;
                case RanchV10Resource.Cake: key = "Icon_Cake"; break;
                case RanchV10Resource.Clover: key = "Icon_Clover"; break;
                case RanchV10Resource.Wool: key = "Icon_Wool"; break;
                case RanchV10Resource.Sweater: key = "Icon_Sweater"; break;
                case RanchV10Resource.Alfalfa: key = "Icon_Alfalfa"; break;
                case RanchV10Resource.Milk: key = "Icon_Milk"; break;
                case RanchV10Resource.Cheese: key = "Icon_Cheese"; break;
                case RanchV10Resource.Apple: key = "Icon_Apple"; break;
                case RanchV10Resource.Log: key = "Icon_PineLog"; break;
                case RanchV10Resource.Stone: key = "Icon_Stone"; break;
                case RanchV10Resource.Barn: key = "Icon_Barn"; break;
                case RanchV10Resource.Cotton: key = "Icon_Cotton"; break;
                case RanchV10Resource.Sunflower: key = "Icon_Sunflower"; break;
                case RanchV10Resource.Reed: key = "Icon_Reed"; break;
                case RanchV10Resource.Hardwood: key = "Icon_Hardwood"; break;
                case RanchV10Resource.Bamboo: key = "Icon_Bamboo"; break;
                case RanchV10Resource.Resin: key = "Icon_Resin"; break;
                case RanchV10Resource.Berry: key = "Icon_Berry"; break;
                case RanchV10Resource.Citrus: key = "Icon_Citrus"; break;
                case RanchV10Resource.CopperIron: key = "Icon_CopperIron"; break;
                case RanchV10Resource.Coal: key = "Icon_Coal"; break;
                case RanchV10Resource.RedClay: key = "Icon_RedClay"; break;
                case RanchV10Resource.Fish: key = "Icon_Fish"; break;
                case RanchV10Resource.Honey: key = "Icon_Honey"; break;
                case RanchV10Resource.Beeswax: key = "Icon_Beeswax"; break;
                case RanchV10Resource.RedBrick: key = "Icon_RedBrick"; break;
                case RanchV10Resource.ClayPot: key = "Icon_ClayPot"; break;
                case RanchV10Resource.IronIngot: key = "Icon_IronIngot"; break;
                case RanchV10Resource.GrilledFish: key = "Icon_GrilledFish"; break;
                case RanchV10Resource.Rope: key = "Icon_Rope"; break;
                case RanchV10Resource.FineCloth: key = "Icon_FineCloth"; break;
                case RanchV10Resource.BerryJam: key = "Icon_BerryJam"; break;
                case RanchV10Resource.SunflowerOil: key = "Icon_SunflowerOil"; break;
                case RanchV10Resource.WildGrass: key = "Icon_Clover"; break;
                case RanchV10Resource.HayBale: key = "Icon_Wheat"; break;
                case RanchV10Resource.Tomato: key = "Icon_Apple"; break;
                case RanchV10Resource.TomatoJuice: key = "Icon_BerryJam"; break;
                default: key = "Icon_Box"; break;
            }
            return _icons.TryGetValue(key, out var sp) ? sp : null;
        }

        static void AliasIcon(string alias, string target)
        {
            if (!_icons.ContainsKey(alias) && _icons.TryGetValue(target, out var sp) && sp != null)
                _icons[alias] = sp;
        }

        static JellySpriteDef FindDef(JellyAtlasManifest m, string name)
        {
            for (int i = 0; i < m.sprites.Length; i++)
                if (m.sprites[i] != null && m.sprites[i].name == name) return m.sprites[i];
            return null;
        }

        [System.Serializable]
        class JellyAtlasManifest
        {
            public string texture;
            public int size;
            public JellySpriteDef[] sprites;
        }

        [System.Serializable]
        class JellySpriteDef
        {
            public string name;
            public int x, y, w, h;
            public int[] border;
        }

        static void LoadFont()
        {
            // 1. 中文主字体：优先 SourceHanSansCN_TMP，回退内置 JellyCJK_TMP + Noto Sans SC / Microsoft YaHei 动态补字
            _font = Resources.Load<TMP_FontAsset>("Jelly/SourceHanSansCN_TMP")
                 ?? Resources.Load<TMP_FontAsset>("Jelly/JellyCJK_TMP");

            UnityEngine.Font osCjk = null;
            string[] candidates = { "Noto Sans SC", "Source Han Sans CN", "Microsoft YaHei", "PingFang SC", "SimHei", "Arial" };
            for (int i = 0; i < candidates.Length && osCjk == null; i++)
                osCjk = UnityEngine.Font.CreateDynamicFontFromOSFont(candidates[i], 36);

            if (_font != null && osCjk != null)
            {
                var fallback = TMP_FontAsset.CreateFontAsset(osCjk);
                if (fallback != null)
                {
                    fallback.name = "JellyCJK_OSFallback";
                    if (_font.fallbackFontAssetTable == null)
                        _font.fallbackFontAssetTable = new List<TMP_FontAsset>();
                    bool exists = false;
                    for (int i = 0; i < _font.fallbackFontAssetTable.Count; i++)
                    {
                        if (_font.fallbackFontAssetTable[i] != null && _font.fallbackFontAssetTable[i].name == fallback.name)
                        { exists = true; break; }
                    }
                    if (!exists) _font.fallbackFontAssetTable.Add(fallback);
                }
            }
            else if (_font == null)
            {
                if (osCjk != null) _font = TMP_FontAsset.CreateFontAsset(osCjk);
                if (_font == null && TMP_Settings.defaultFontAsset != null) _font = TMP_Settings.defaultFontAsset;
            }

            // 2. 等宽数字专用字体（DIN-Bold）：优先预烘焙 DIN_Bold_TMP，其次内置 Resources/Jelly/DIN_Bold.ttf（Bahnschrift DIN 1451，WebGL/Editor 通用），最后回退主字体
            _numberFont = Resources.Load<TMP_FontAsset>("Jelly/DIN_Bold_TMP");
            if (_numberFont == null)
            {
                var dinTtf = Resources.Load<UnityEngine.Font>("Jelly/DIN_Bold");
                if (dinTtf != null)
                {
                    _numberFont = TMP_FontAsset.CreateFontAsset(dinTtf);
                    if (_numberFont != null) _numberFont.name = "DIN_Bold_RuntimeTMP";
                }
            }
            if (_numberFont == null) _numberFont = _font;
        }
    }
}
