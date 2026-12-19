using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using TMPro;

namespace CozyMowRanch
{
    /// <summary>
    /// 果冻 UI 中文字体烘焙：扫描工程全部 C# 源码与 economy_v9.json 中的全部字符，
    /// 用工程内 SimHei 字体文件（Assets/_Game/Art/Fonts/simhei.ttf）烘焙成静态 TMP Font Asset
    /// （SDFAA、36pt 采样、1024 图集可多图集扩展、静态人口模式），
    /// 输出到 Resources/Jelly/JellyCJK_TMP.asset，运行时 JellyUITheme 优先加载，彻底消除 □ 缺字。
    /// SimHei 缺的 emoji/符号另烘 JellyEmoji_TMP 并挂主资产 fallbackFontAssetTable。
    /// 编辑器启动时自动检测：资产缺失则自动烘焙（零点击）。
    /// </summary>
    public static class JellyUIFontBaker
    {
        const string OutPath = "Assets/_Game/Resources/Jelly/JellyCJK_TMP.asset";
        const string OutDir = "Assets/_Game/Resources/Jelly";
        // 烘焙源字体：工程内字体文件（FontEngine 无法加载按名称创建的 OS 动态字体，会返回 null）
        const string SourceFontPath = "Assets/_Game/Art/Fonts/simhei.ttf";
        const string EmojiFontPath = "Assets/_Game/Art/Fonts/seguiemj.ttf";
        const string EmojiOutPath = "Assets/_Game/Resources/Jelly/JellyEmoji_TMP.asset";

        [MenuItem("CozyMow/UI：烘焙 TMP 中文字体", false, 50)]
        public static void BakeFont()
        {
            AssetDatabase.ImportAsset(SourceFontPath, ImportAssetOptions.ForceUpdate);
            var font = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            if (font == null)
            {
                Debug.LogError("[Jelly] 源字体加载失败：" + SourceFontPath + "（文件缺失？）");
                return;
            }

            // 36pt 采样（默认 90pt 对 1000+ 汉字会摊出十几个图集；36pt 对本工程 22–36px 字号足够）。
            // 注意：GlyphRenderMode 在此 TMP 包中是 internal，无法直接命名类型，但可以用变量按推断类型传给重载。
            var fa = TMP_FontAsset.CreateFontAsset(font); // 兜底：默认 90pt
            if (fa != null)
            {
                var mode = fa.atlasRenderMode;
                var small = TMP_FontAsset.CreateFontAsset(font, 36, 9, mode, 1024, 1024, AtlasPopulationMode.Dynamic);
                if (small != null) { UnityEngine.Object.DestroyImmediate(fa); fa = small; }
            }
            if (fa == null)
            {
                Debug.LogError("[Jelly] CreateFontAsset 返回 null，烘焙失败！");
                return;
            }
            fa.name = "JellyCJK_TMP";

            string chars = CollectAllChars();
            // 本机 TMP 只有 uint[] 重载：手动把字符转成码位数组（正确处理 emoji 代理对）
            var unicodes = new List<uint>(chars.Length);
            for (int i = 0; i < chars.Length; i++)
            {
                char c = chars[i];
                if (char.IsHighSurrogate(c) && i + 1 < chars.Length && char.IsLowSurrogate(chars[i + 1]))
                {
                    unicodes.Add((uint)char.ConvertToUtf32(c, chars[i + 1]));
                    i++;
                }
                else unicodes.Add(c);
            }
            uint[] missing = null;
            try { fa.TryAddCharacters(unicodes.ToArray(), out missing); }
            catch (System.Exception e) { Debug.LogWarning("[Jelly] TryAddCharacters: " + e.Message); }

            // 全部字符已静态烘入图集：切静态人口模式，构建包体无需携带源字体
            fa.atlasPopulationMode = AtlasPopulationMode.Static;
            CreateMaterialIfMissing(fa); // TMP Settings 未配置时 CreateFontAsset 可能留下 null 材质

            // emoji/符号兜底：SimHei 缺的字用 Segoe UI Emoji 烘一个 fallback 资产挂到回退表
            if (missing != null && missing.Length > 0)
                BakeEmojiFallback(missing, fa);

            Directory.CreateDirectory(OutDir);
            AssetDatabase.DeleteAsset(OutPath);
            AssetDatabase.CreateAsset(fa, OutPath);
            EmbedSubAssets(fa); // 材质/图集显式入 .asset（防止引用丢失导致运行时 material 为 null）
            AssetDatabase.SaveAssets();

            // 复核：重新加载，材质必须存在
            var reload = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(OutPath);
            if (reload == null || reload.material == null)
                Debug.LogError("[Jelly] 字体资产已保存但材质缺失！TMP 文本将无法渲染，请把本条日志发给 Kimi。");
            else
                Debug.Log($"[Jelly] TMP 中文字体烘焙完成：{chars.Length} 字符，{reload.atlasTextures.Length} 张图集 → {OutPath}");
        }

        /// <summary>SimHei 缺的码位用 Segoe UI Emoji 烘 fallback 资产，写入主资产 fallbackFontAssetTable。</summary>
        static void BakeEmojiFallback(uint[] missing, TMP_FontAsset fa)
        {
            try
            {
                AssetDatabase.ImportAsset(EmojiFontPath, ImportAssetOptions.ForceUpdate);
                var emojiFont = AssetDatabase.LoadAssetAtPath<Font>(EmojiFontPath);
                if (emojiFont == null)
                {
                    Debug.LogWarning("[Jelly] emoji 源字体加载失败，emoji 将显示 □：" + EmojiFontPath);
                    return;
                }
                var emojiFa = TMP_FontAsset.CreateFontAsset(emojiFont);
                if (emojiFa == null)
                {
                    Debug.LogWarning("[Jelly] emoji 字体 CreateFontAsset 返回 null，emoji 将显示 □");
                    return;
                }
                emojiFa.name = "JellyEmoji_TMP";
                uint[] stillMissing = null;
                try { emojiFa.TryAddCharacters(missing, out stillMissing); }
                catch (System.Exception e) { Debug.LogWarning("[Jelly] emoji TryAddCharacters: " + e.Message); }
                emojiFa.atlasPopulationMode = AtlasPopulationMode.Static;
                CreateMaterialIfMissing(emojiFa);

                AssetDatabase.DeleteAsset(EmojiOutPath);
                AssetDatabase.CreateAsset(emojiFa, EmojiOutPath);
                EmbedSubAssets(emojiFa);
                AssetDatabase.SaveAssets();

                // fallbackFontAssetTable 是公共属性，跨 TMP 2.x/3.x 稳定
                if (fa.fallbackFontAssetTable == null)
                    fa.fallbackFontAssetTable = new List<TMP_FontAsset>();
                fa.fallbackFontAssetTable.Add(emojiFa);
                Debug.Log($"[Jelly] emoji fallback 已挂载：{missing.Length} 码位（仍缺 {(stillMissing == null ? 0 : stillMissing.Length)}）");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Jelly] emoji fallback 烘焙失败（不影响中文字体）：" + e.Message);
            }
        }

        /// <summary>材质与图集显式作为子资产写入 .asset（TMP Font Asset Creator 同款做法，防运行时 material 丢失）。</summary>
        static void EmbedSubAssets(TMP_FontAsset fa)
        {
            if (fa.material != null && !EditorUtility.IsPersistent(fa.material))
                AssetDatabase.AddObjectToAsset(fa.material, fa);
            if (fa.atlasTextures != null)
            {
                foreach (var tex in fa.atlasTextures)
                {
                    if (tex != null && !EditorUtility.IsPersistent(tex))
                        AssetDatabase.AddObjectToAsset(tex, fa);
                }
            }
        }

        /// <summary>TPM Settings 未配置时 CreateFontAsset 内部可能留下 null 材质，这里按 TMP 同款参数补建。</summary>
        static void CreateMaterialIfMissing(TMP_FontAsset fa)
        {
            if (fa == null || fa.material != null) return;
            var sh = Shader.Find("TextMeshPro/Mobile/Distance Field");
            if (sh == null) sh = Shader.Find("TextMeshPro/Distance Field");
            if (sh == null)
            {
                Debug.LogWarning("[Jelly] 找不到 TMP SDF shader，字体材质无法创建");
                return;
            }
            var mat = new Material(sh) { name = fa.name + " Material" };
            var tex = fa.atlasTexture;
            if (tex != null) mat.SetTexture("_MainTex", tex);
            mat.SetFloat("_TextureWidth", fa.atlasWidth);
            mat.SetFloat("_TextureHeight", fa.atlasHeight);
            mat.SetFloat("_GradientScale", fa.atlasPadding + 1);
            fa.material = mat;
            Debug.Log("[Jelly] 字体材质为 null，已手动补建：" + mat.name);
        }

        /// <summary>收集工程内全部可打印字符（源码 + 数值表 JSON），做并集去重。</summary>
        static string CollectAllChars()
        {
            var seen = new HashSet<char>();
            var sb = new StringBuilder(8192);

            void AddText(string text)
            {
                if (string.IsNullOrEmpty(text)) return;
                for (int i = 0; i < text.Length; i++)
                {
                    char c = text[i];
                    if (c < 32 || c == '\u007f') continue; // 控制字符
                    if (seen.Add(c)) sb.Append(c);
                }
            }

            // 1. 全部游戏脚本（含 UI 文案、任务文本、Toast、弹窗）
            var srcDir = new DirectoryInfo("Assets/_Game/Scripts");
            if (srcDir.Exists)
            {
                foreach (var f in srcDir.GetFiles("*.cs", SearchOption.AllDirectories))
                {
                    try { AddText(File.ReadAllText(f.FullName)); } catch { }
                }
            }

            // 2. 数值表 JSON（商品名、围栏名、广告位等中文）
            try { AddText(File.ReadAllText("Assets/_Game/Resources/economy_v9.json")); } catch { }

            // 3. 常用符号兜底
            AddText("0123456789/%+×·→—-.:：！!？?（）()【】[]★☆◆◇♪♫℃㎡¥$€GBMBkKxX2LV lvLV→↑↓←→✓✗✕＋－０１２３４５６７８９　");
            return sb.ToString();
        }

        /// <summary>编辑器启动自动补烘：资产缺失时延迟烘焙，保证任何机器首次打开即可用。</summary>
        [InitializeOnLoadMethod]
        static void AutoBakeIfMissing()
        {
            EditorApplication.delayCall += () =>
            {
                if (File.Exists(OutPath)) return;
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                Debug.Log("[Jelly] 检测到 TMP 中文字体缺失，自动烘焙…");
                BakeFont();
            };
        }
    }
}
