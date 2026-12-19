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

        /// <summary>方案二 Icons/ 目录下 16 枚全彩图标（Icon_ 前缀）：必须白色染色渲染，禁止彩色 tint 覆盖。</summary>
        public static bool IsFullColorIcon(string name)
        {
            return name != null && name.StartsWith("Icon_", System.StringComparison.Ordinal);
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

        // ---- TMP 字体与共享材质 ----
        static TMP_FontAsset _font;
        static Material _outlinedMat;
        static readonly Dictionary<string, Sprite> _icons = new Dictionary<string, Sprite>(64);

        public static TMP_FontAsset Font
        {
            get
            {
                Ensure();
                return _font;
            }
        }

        /// <summary>主标题/按钮白字共用的一份深色外描边材质（全游戏唯一实例，保证合批）。字体材质缺失时返回 null（降级无描边，不抛异常）。</summary>
        public static Material OutlinedMaterial
        {
            get
            {
                if (_outlinedMat == null && _font != null && _font.material != null)
                {
                    _outlinedMat = new Material(_font.material);
                    _outlinedMat.name = "JellyTMP_Outlined";
                    if (_outlinedMat.HasProperty(ShaderUtilities.ID_OutlineWidth))
                        _outlinedMat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.14f);
                    if (_outlinedMat.HasProperty(ShaderUtilities.ID_OutlineColor))
                        _outlinedMat.SetColor(ShaderUtilities.ID_OutlineColor, TextBrown);
                }
                return _outlinedMat;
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

        /// <summary>UI 全部 41 个 sprite（9 组件 + 28 彩色图标 + 4 白色 9-Slice 回退切片），由离线单贴图 manifest 提供。</summary>
        static readonly string[] AtlasSpriteNames =
        {
            // Components（方案二彩色成品）
            "UI_Btn_Close_Red", "UI_Btn_Green_9Slice", "UI_Btn_Blue_9Slice", "UI_Btn_Grey_9Slice", "UI_Btn_Orange_9Slice",
            "UI_Card_Main_9Slice", "UI_Ribbon_Blue", "UI_Ribbon_Green", "UI_Ribbon_Orange", "UI_Row_Pill_9Slice",
            // Icons（全彩，白色染色渲染）
            "Icon_Backpack", "Icon_Barn", "Icon_Box", "Icon_Cake", "Icon_Camera", "Icon_Chicken",
            "Icon_Cheese", "Icon_Coin", "Icon_Cow", "Icon_Drop", "Icon_Egg", "Icon_Gear", "Icon_Gem",
            "Icon_Hay", "Icon_Medal", "Icon_Megaphone", "Icon_Milk", "Icon_Moon", "Icon_Mower",
            "Icon_Play", "Icon_Sheep", "Icon_Speed", "Icon_Star", "Icon_Sun", "Icon_Sweater",
            "Icon_TourBus", "Icon_Up", "Icon_Wool",
            // 白色 9-Slice 回退切片（Row/白缎带/白果冻钮/进度条）
            "UI_Btn_Jelly_White_9Slice", "UI_Progress_Bar_9Slice",
            "UI_Ribbon_Header_White_9Slice", "UI_Row_Sub_9Slice",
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
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("[Jelly] Sprite.Create failed for " + name + ": " + e.Message);
                }
            }
            Debug.Log(string.Format("[Jelly] offline atlas loaded: {0}/{1} sprites, _icons={2}", loaded, AtlasSpriteNames.Length, _icons.Count));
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
            _font = Resources.Load<TMP_FontAsset>("Jelly/JellyCJK_TMP");
            if (_font != null) return;
            UnityEngine.Font os = null;
            string[] candidates = { "Microsoft YaHei", "PingFang SC", "SimHei", "Noto Sans CJK SC", "Arial" };
            for (int i = 0; i < candidates.Length && os == null; i++)
                os = UnityEngine.Font.CreateDynamicFontFromOSFont(candidates[i], 32);
            if (os != null) _font = TMP_FontAsset.CreateFontAsset(os);
            if (_font == null && TMP_Settings.defaultFontAsset != null) _font = TMP_Settings.defaultFontAsset;
        }
    }
}
