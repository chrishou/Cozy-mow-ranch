#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using CozyRanch;

namespace CozyMowRanch.Editor
{
    /// <summary>
    /// Assembles Stage 1 ("晨光草原 / Cozy Mow Ranch") 3D scene strictly aligned with the
    /// V9.0 9:16 portrait SSOT layout (1260x2240 px = 31.5m x 56m, 40px = 1m) using curated
    /// low-poly assets extracted from ArtSource/Models into Assets/ThirdParty/.
    /// </summary>
    public static class Stage1ArtSceneBuilder
    {
        private const string ScenePath = "Assets/_Game/Scenes/Stage1_Ranch.scene";
        private const string ArtMatRoot = "Assets/_Game/Art/Materials/Stage1";
        private const string ConfigPath = "Assets/_Game/Stage1_GameConfig.asset";
        private const string UrpAssetPath = "Assets/_Game/Settings/CozyMow_URP_Mobile.asset";

        // Plan D Final 36.0m x 64.0m (1440x2560 px @ 40px/m): X centered at 720px; Z north = (1280 - py)/40
        private static Vector3 PxToWorld(float px, float py, float y = 0f)
        {
            return new Vector3((px - 720f) / 40f, y, (1280f - py) / 40f);
        }

        public static void UpgradeThirdPartyMaterialsToURP()
        {
            Shader toonShader = Shader.Find("CozyMow/CozyLowPolyToon") ?? Shader.Find("CozyMow/CozyToonURP");
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (toonShader == null) toonShader = urpLit;
            if (urpLit == null) urpLit = toonShader;

            if (toonShader == null)
            {
                Debug.LogError("[CozyMow] Neither CozyMow/CozyLowPolyToon nor URP/Lit shader was found!");
                return;
            }

            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/ThirdParty" });
            int upgraded = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) continue;

                string sName = mat.shader != null ? mat.shader.name : string.Empty;
                Texture mainTexProp = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                Texture baseMapProp = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
                bool missingBaseMapSync = mainTexProp != null && baseMapProp == null;
                bool isCozyToon = sName == "CozyMow/CozyToonURP" || sName == "CozyMow/CozyLowPolyToon";

                bool needsUpgrade = string.IsNullOrEmpty(sName)
                    || sName == "Standard"
                    || sName.StartsWith("Legacy Shaders/")
                    || sName.StartsWith("Mobile/")
                    || sName == "Hidden/InternalErrorShader"
                    || (!sName.StartsWith("CozyMow/") && !sName.StartsWith("Universal Render Pipeline/"))
                    || missingBaseMapSync
                    || isCozyToon;

                if (!needsUpgrade) continue;

                Texture mainTex = mainTexProp != null ? mainTexProp : baseMapProp;
                Color col = Color.white;
                if (mat.HasProperty("_Color")) col = mat.GetColor("_Color");
                else if (mat.HasProperty("_BaseColor")) col = mat.GetColor("_BaseColor");

                bool isTransparent = path.IndexOf("Alpha", StringComparison.OrdinalIgnoreCase) >= 0
                    || path.IndexOf("Glass", StringComparison.OrdinalIgnoreCase) >= 0
                    || path.IndexOf("Window", StringComparison.OrdinalIgnoreCase) >= 0
                    || path.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0
                    || col.a < 0.96f;

                if (isTransparent && urpLit != null)
                {
                    mat.shader = urpLit;
                    if (mat.HasProperty("_BaseMap") && mainTex != null) mat.SetTexture("_BaseMap", mainTex);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                    if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", col.a < 0.96f ? 1f : 0f);
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.35f);
                }
                else
                {
                    bool enableRim = path.IndexOf("Animal", StringComparison.OrdinalIgnoreCase) >= 0
                        || path.IndexOf("Character", StringComparison.OrdinalIgnoreCase) >= 0
                        || path.IndexOf("People", StringComparison.OrdinalIgnoreCase) >= 0
                        || path.IndexOf("LPAP", StringComparison.OrdinalIgnoreCase) >= 0
                        || path.IndexOf("Cow", StringComparison.OrdinalIgnoreCase) >= 0
                        || path.IndexOf("Sheep", StringComparison.OrdinalIgnoreCase) >= 0
                        || path.IndexOf("Chicken", StringComparison.OrdinalIgnoreCase) >= 0
                        || path.IndexOf("Farmer", StringComparison.OrdinalIgnoreCase) >= 0
                        || path.IndexOf("Raccoon", StringComparison.OrdinalIgnoreCase) >= 0;

                    bool isTree = path.IndexOf("Tree", StringComparison.OrdinalIgnoreCase) >= 0
                        || path.IndexOf("Pine", StringComparison.OrdinalIgnoreCase) >= 0
                        || path.IndexOf("Bush", StringComparison.OrdinalIgnoreCase) >= 0;
                    bool isFence = path.IndexOf("Fence", StringComparison.OrdinalIgnoreCase) >= 0;

                    bool enableOutline = path.IndexOf("Building", StringComparison.OrdinalIgnoreCase) >= 0
                        || isFence
                        || isTree
                        || path.IndexOf("Vehicle", StringComparison.OrdinalIgnoreCase) >= 0
                        || path.IndexOf("Car", StringComparison.OrdinalIgnoreCase) >= 0
                        || path.IndexOf("Prop", StringComparison.OrdinalIgnoreCase) >= 0
                        || path.IndexOf("Food", StringComparison.OrdinalIgnoreCase) >= 0
                        || enableRim;

                    float gradedOutlineWidth = isFence ? 0.008f
                        : (enableRim ? 0.009f
                        : (isTree ? 0.012f : 0.014f));
                    float gradedZBias = (enableRim || isTree) ? 0.10f : 0.07f;

                    mat.shader = toonShader;
                    if (mat.HasProperty("_BaseMap") && mainTex != null) mat.SetTexture("_BaseMap", mainTex);
                    // Strip heavy PBR maps (Normal / Metallic / Roughness / Occlusion) for Mini-Game memory budget
                    if (mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", null);
                    if (mat.HasProperty("_MetallicGlossMap")) mat.SetTexture("_MetallicGlossMap", null);
                    if (mat.HasProperty("_SpecGlossMap")) mat.SetTexture("_SpecGlossMap", null);
                    if (mat.HasProperty("_OcclusionMap")) mat.SetTexture("_OcclusionMap", null);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(col.r, col.g, col.b, 1f));
                    if (mat.HasProperty("_ShadowColor")) mat.SetColor("_ShadowColor", new Color(0.620f, 0.651f, 0.784f, 1f)); // #9EA6C8 airy lavender-blue
                    if (mat.HasProperty("_ShadowThreshold")) mat.SetFloat("_ShadowThreshold", 0.48f);
                    if (mat.HasProperty("_ShadowSmoothness")) mat.SetFloat("_ShadowSmoothness", 0.16f);
                    if (mat.HasProperty("_ContactAOStrength")) mat.SetFloat("_ContactAOStrength", 0.09f);
                    if (mat.HasProperty("_ContactAOHeight")) mat.SetFloat("_ContactAOHeight", 0.25f);
                    if (mat.HasProperty("_ShadowSmoothness")) mat.SetFloat("_ShadowSmoothness", 0.16f);
                    if (mat.HasProperty("_TopLightColor")) mat.SetColor("_TopLightColor", new Color(1.0f, 0.97f, 0.90f, 1f));
                    if (mat.HasProperty("_TopLightStrength")) mat.SetFloat("_TopLightStrength", 0.14f);
                    if (mat.HasProperty("_EnableRim")) mat.SetFloat("_EnableRim", enableRim ? 1f : 0f);
                    if (mat.HasProperty("_RimColor")) mat.SetColor("_RimColor", new Color(1.0f, 0.96f, 0.86f, 1f));
                    if (mat.HasProperty("_RimPower")) mat.SetFloat("_RimPower", 3.2f);
                    if (mat.HasProperty("_RimStrength")) mat.SetFloat("_RimStrength", enableRim ? 0.35f : 0f);
                    if (mat.HasProperty("_EnableOutline")) mat.SetFloat("_EnableOutline", enableOutline ? 1f : 0f);
                    if (mat.HasProperty("_OutlineColor")) mat.SetColor("_OutlineColor", new Color(0.290f, 0.188f, 0.114f, 1f));
                    if (mat.HasProperty("_OutlineWidth")) mat.SetFloat("_OutlineWidth", gradedOutlineWidth);
                    if (mat.HasProperty("_OutlineZBias")) mat.SetFloat("_OutlineZBias", gradedZBias);
                    if (mat.HasProperty("_UseSmoothNormalUV3")) mat.SetFloat("_UseSmoothNormalUV3", 1f);
                }

                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
                upgraded++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[CozyMow] Upgraded {upgraded} ThirdParty materials to URP / CozyLowPolyToon (total scanned: {guids.Length}).");
        }

        // V10 uses live instanced crops. Keep baked crop meshes available for authoring,
        // but never render their uncut silhouettes on top of harvested ground.
        public static void ApplyCropPresentation()
        {
            if (GameObject.Find(RanchV10Nodes.BindingRoot) == null) return;
            var nodes = new RanchV10Nodes();
            nodes.Resolve();
            for (int i = 0; i < RanchV10Rules.CropPlotCount; i++)
            {
                var preview = nodes.SubPlots[i]?.Find("CropVisualRoot");
                if (preview != null) preview.gameObject.SetActive(false);
            }
        }

        // ⚠️ AGENTS.md 铁律：此函数会新建空场景并整体重建 Stage1_Ranch.scene（NewScene + SaveScene），
        // 会彻底洗掉用户在场景/Canvas 里手动调好的布局。严禁给它重新挂 [MenuItem] 或在编辑器内手动调用；
        // 仅允许命令行批处理（-batchmode -executeMethod 建场景流水线）使用。增量修改请直接改场景内目标节点。
        // Disabled MenuItem per AGENTS.md rule: never wipe/rebuild the tuned Stage1_Ranch.scene via menu
        public static void BuildStage1ArtScene()
        {
            EnsureUrpBound();
            UpgradeThirdPartyMaterialsToURP();
            OptimizeThirdPartyTexturesForMiniGame();
            EnforceMeshyTexture2080Rule();
            EnforceEnvironmentTextures512Astc();
            EnforceMeshyHeroTextures512Astc();
            BakeAxisConversionForStaticMeshyFbx();
            Directory.CreateDirectory(ArtMatRoot);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Scene RenderSettings: Airy Cozy Gradient Trilight Ambient (Sky #CFE8FF / Equator #FFF4DE / Ground #B8CA8C, Intensity 1.15)
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor     = new Color(0.812f, 0.910f, 1.000f) * 1.15f; // #CFE8FF * 1.15
            RenderSettings.ambientEquatorColor = new Color(1.000f, 0.957f, 0.871f) * 1.15f; // #FFF4DE * 1.15
            RenderSettings.ambientGroundColor  = new Color(0.722f, 0.792f, 0.549f) * 1.15f; // #B8CA8C * 1.15
            RenderSettings.ambientIntensity    = 1.15f;
            RenderSettings.fog = false;

            // 0. URP Global Volume (ACES Tonemapping + Color Adjustments + Light Bloom)
            CreateGlobalPostProcessVolume();

            // Keep the single shadow cascade focused on the playable area.
            SetUrpShadowDistance(45f);
            var lightRoot = new GameObject("Lighting");
            var sunGo = new GameObject("SunLight");
            sunGo.transform.SetParent(lightRoot.transform);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.957f, 0.863f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.70f;
            // Diagonal side-top sunlight/moonlight casting unified deep blue-indigo shadows
            sunGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            RenderSettings.sun = sun;

            // 2. Plan D Macro Terrain (1024 MacroAlbedo + 512 Linear SplatMask) & Seamless 512px Detail Textures
            const string envTexDir = "Assets/_Game/Art/Textures/Environment";
            Texture2D texMacroAlbedo   = AssetDatabase.LoadAssetAtPath<Texture2D>($"{envTexDir}/T_Map_MacroAlbedo.png");
            Texture2D texSplatMask     = AssetDatabase.LoadAssetAtPath<Texture2D>($"{envTexDir}/T_Map_SplatMask.png");
            Texture2D texEnvGrass      = AssetDatabase.LoadAssetAtPath<Texture2D>($"{envTexDir}/T_Env_GrassBase_512.png")     ?? GenerateOrLoadGroundTexture("T_S1_FacetedGrassPlot", 512, 1);
            Texture2D texEnvDirt       = AssetDatabase.LoadAssetAtPath<Texture2D>($"{envTexDir}/T_Env_DirtPath_512.png")      ?? GenerateOrLoadGroundTexture("T_S1_WarmSandDirt", 512, 0);
            Texture2D texEnvCobble     = AssetDatabase.LoadAssetAtPath<Texture2D>($"{envTexDir}/T_Env_Cobblestone_512.png")   ?? GenerateOrLoadGroundTexture("T_S1_CobbleStonePath", 512, 2);
            Texture2D texEnvShopWood   = AssetDatabase.LoadAssetAtPath<Texture2D>($"{envTexDir}/T_Env_ShopWoodFloor_512.png");
            Texture2D texEnvStoneWall  = AssetDatabase.LoadAssetAtPath<Texture2D>($"{envTexDir}/T_Env_StoneWall_512.png");
            Texture2D texEnvSidewalk   = AssetDatabase.LoadAssetAtPath<Texture2D>($"{envTexDir}/T_Env_SidewalkBrick_512.png");
            Texture2D texEnvAsphalt    = AssetDatabase.LoadAssetAtPath<Texture2D>($"{envTexDir}/T_Env_AsphaltGrain_512.png");

            Material matMacroTerrain = CreateOrLoadDynamicGroundMat(texMacroAlbedo);

            Material matBlobShadow = CreateOrLoadBlobShadowMat();
            Material matPadIconAtlas = CreateOrLoadPadIconAtlasMat();

            Material matMeadow = CreateMat("Mat_S1_MeadowBase", new Color(1.04f, 0.90f, 0.48f), enableOutline: false);
            ApplyBaseMap(matMeadow, texEnvGrass, Vector2.one);
            if (matMeadow.HasProperty("_ContactAOStrength")) matMeadow.SetFloat("_ContactAOStrength", 0f);
            Material matDirtPlaza = CreateMat("Mat_S1_RanchDirt", Color.white, enableOutline: false);
            ApplyBaseMap(matDirtPlaza, texEnvDirt, Vector2.one);
            Material matGrassFrame = CreateMat("Mat_S1_GrassFrame", new Color(0.94f, 0.96f, 0.92f), enableOutline: false);
            ApplyBaseMap(matGrassFrame, texEnvGrass, Vector2.one);
            Material matPlotDark = CreateMat("Mat_S1_PlotSoil", new Color(0.92f, 0.95f, 0.90f), enableOutline: false);
            ApplyBaseMap(matPlotDark, texEnvGrass, Vector2.one);
            Material matStonePath = CreateMat("Mat_S1_StonePath", Color.white, enableOutline: false);
            ApplyBaseMap(matStonePath, texEnvCobble, Vector2.one);
            if (matStonePath.HasProperty("_ContactAOStrength")) matStonePath.SetFloat("_ContactAOStrength", 0f);
            Material matPenGrass = CreateMat("Mat_S1_PenGrass", Color.white, enableOutline: false);
            ApplyBaseMap(matPenGrass, texEnvGrass, Vector2.one);
            Shader shSimpleLit = Shader.Find("Universal Render Pipeline/Simple Lit") ?? Shader.Find("Universal Render Pipeline/Lit");
            Material matShopFloor = AssetDatabase.LoadAssetAtPath<Material>(ArtMatRoot + "/Mat_S1_ShopFloor.mat");
            if (matShopFloor == null)
            {
                matShopFloor = new Material(shSimpleLit) { name = "Mat_S1_ShopFloor" };
                AssetDatabase.CreateAsset(matShopFloor, ArtMatRoot + "/Mat_S1_ShopFloor.mat");
            }
            else if (matShopFloor.shader != shSimpleLit)
            {
                matShopFloor.shader = shSimpleLit;
            }
            if (matShopFloor.HasProperty("_BaseColor")) matShopFloor.SetColor("_BaseColor", texEnvShopWood != null ? Color.white : new Color(0.94f, 0.86f, 0.71f));
            if (matShopFloor.HasProperty("_Smoothness")) matShopFloor.SetFloat("_Smoothness", 0f);
            if (matShopFloor.HasProperty("_SpecularHighlights")) matShopFloor.SetFloat("_SpecularHighlights", 0f);
            if (matShopFloor.HasProperty("_ReceiveShadows")) matShopFloor.SetFloat("_ReceiveShadows", 1f);
            matShopFloor.DisableKeyword("_RECEIVE_SHADOWS_OFF");
            matShopFloor.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            matShopFloor.enableInstancing = true;
            if (texEnvShopWood != null) ApplyBaseMap(matShopFloor, texEnvShopWood, Vector2.one);
            EditorUtility.SetDirty(matShopFloor);
            Material matShopTrim = CreateMat("Mat_S1_ShopTrim", new Color(0.71f, 0.51f, 0.30f), enableOutline: true, outlineWidth: 0.013f);
            Material matShopWallInner = CreateMat("Mat_S1_ShopWallInner", new Color(0.88f, 0.78f, 0.62f), enableOutline: true, outlineWidth: 0.012f);
            Material matWorkshopWallWarm = CreateMat("Mat_S1_WorkshopWallWarm", new Color(0.93f, 0.87f, 0.75f), enableOutline: true, outlineWidth: 0.013f);
            Material matWorkshopRoofTile = CreateMat("Mat_S1_WorkshopRoofTile", new Color(0.65f, 0.41f, 0.27f), enableOutline: true, outlineWidth: 0.013f);
            Material matBarnRoofRed = CreateMat("Mat_S1_BarnRoofRed", new Color(0.845f, 0.325f, 0.275f), enableOutline: true, outlineWidth: 0.014f);
            Material matFenceCaramel = CreateMat("Mat_S1_FenceCaramel", new Color(0.620f, 0.415f, 0.225f), enableOutline: true, outlineWidth: 0.008f, outlineZBias: 0.06f);
            Material matTruckBay = CreateMat("Mat_S1_TruckConcrete", new Color(0.80f, 0.83f, 0.85f), enableOutline: false);
            Material matSidewalk = CreateMat("Mat_S1_Sidewalk", texEnvSidewalk != null ? Color.white : new Color(0.82f, 0.78f, 0.71f), enableOutline: false);
            if (texEnvSidewalk != null) ApplyBaseMap(matSidewalk, texEnvSidewalk, Vector2.one);
            Material matAsphalt = CreateMat("Mat_S1_Asphalt", texEnvAsphalt != null ? Color.white : new Color(0.32f, 0.35f, 0.40f), enableOutline: false);
            if (texEnvAsphalt != null) ApplyBaseMap(matAsphalt, texEnvAsphalt, Vector2.one);
            Material matRoadLine = CreateMat("Mat_S1_RoadLine", new Color(0.95f, 0.85f, 0.45f), enableOutline: false);
            Material matPadGold = CreateMat("Mat_S1_PadGold", new Color(0.95f, 0.79f, 0.32f));
            Material matPadBlue = CreateMat("Mat_S1_PadBlue", new Color(0.373f, 0.659f, 0.827f)); // #5FA8D3
            Material matPadGreen = CreateMat("Mat_S1_PadGreen", new Color(0.522f, 0.769f, 0.306f));
            Material matAwningRed = CreateMat("Mat_S1_AwningRed", new Color(0.84f, 0.34f, 0.29f), enableOutline: true, outlineWidth: 0.013f);
            Material matAwningCream = CreateMat("Mat_S1_AwningCream", new Color(0.98f, 0.94f, 0.84f), enableOutline: true, outlineWidth: 0.013f);
            Material matWoodWarm = CreateMat("Mat_S1_WoodWarm", new Color(0.67f, 0.46f, 0.26f), enableOutline: true, outlineWidth: 0.013f);
            Material matWoodDark = CreateMat("Mat_S1_WoodDark", new Color(0.46f, 0.30f, 0.16f), enableOutline: true, outlineWidth: 0.012f);
            Material matCream = CreateMat("Mat_S1_Cream", new Color(0.94f, 0.89f, 0.78f), enableOutline: true, outlineWidth: 0.013f);
            Material matGarageOrange = CreateMat("Mat_S1_GarageOrange", new Color(0.91f, 0.56f, 0.26f), enableOutline: true, outlineWidth: 0.013f);
            Material matLoomBlue = CreateMat("Mat_S1_LoomBlue", new Color(0.373f, 0.659f, 0.827f), enableOutline: true, outlineWidth: 0.013f); // #5FA8D3 pastel sky blue
            Material matBrickOven = CreateMat("Mat_S1_BrickOven", new Color(0.875f, 0.478f, 0.306f), enableOutline: true, outlineWidth: 0.013f); // #DF7A4E warm terracotta
            Material matBalerYellow = CreateMat("Mat_S1_BalerYellow", new Color(0.94f, 0.75f, 0.34f), enableOutline: true, outlineWidth: 0.013f);
            Material matCashGreen = CreateMat("Mat_S1_CashGreen", new Color(0.35f, 0.67f, 0.36f), enableOutline: true, outlineWidth: 0.012f);
            Material matMetalDark = CreateMat("Mat_S1_MetalDark", new Color(0.34f, 0.36f, 0.40f), enableOutline: true, outlineWidth: 0.012f);
            Material matBlade = CreateMat("Mat_S1_BladeSilver", new Color(0.86f, 0.89f, 0.92f), enableOutline: true, outlineWidth: 0.010f);
            Material matArrow = CreateMat("Mat_S1_GuideArrow", new Color(1.0f, 0.72f, 0.14f));
            Material matGrassInstanced = CreateOrLoadGrassMat();
            Material matGrassParticle = CreateOrLoadParticleMat();

            // 3. Plan D Reference-Faithful Environment & Ground Layers (36.0m x 64.0m = 1440x2560 px, Central Axis x=635)
            var envRoot = new GameObject("01_Environment_Ground");

            // Lush sunlit meadow skirt outside the 36m x 64m playable map
            CreateTiledFlatBox(envRoot.transform, "OuterMeadowSkirt", new Vector3(0f, -0.55f, 4f), new Vector3(150f, 1f, 150f), matMeadow, 4.0f, 4.0f, true);

            // SINGLE 36.0m x 64.0m Unified Macro Terrain Plane strictly centered at (0, 0, 0), X[-18,+18], Z[-32,+32], UV 0..1!
            CreateMacroTerrainPlane(envRoot.transform, "PlanD_MacroTerrainPlane", 36.0f, 64.0f, 0.015f, 0.0f, matMacroTerrain);

            // A09_CobblestonePlaza: Rounded-corner Cobblestone Plaza at (+10.8, +7.0), 7.6m x 16.0m, Y = +0.022f (zero Z-fighting!)
            CreateRoundedCobblestonePlaza(envRoot.transform, "A09_CobblestonePlaza", new Vector3(10.8f, 0.022f, 7.0f), 7.6f, 16.0f, 1.15f, matStonePath);

            // Continuous Modular Wooden Fence Ring enclosing Grass Meadow (X: -14.0..+13.6, Z: -17.8..-3.8)
            // Strict >=3.0m North & South double-gate gaps on X = -1.8 (-3.35 .. -0.25 = 3.1m) + >=2.6m East garage bend gap!
            var meadowFenceRoot = new GameObject("MeadowPerimeterFence");
            meadowFenceRoot.transform.SetParent(envRoot.transform, false);
            BuildFenceLine(meadowFenceRoot.transform, "MeadowFenceN_W", new Vector3(-14.0f, 0f, -3.8f), new Vector3(-3.35f, 0f, -3.8f), 2.15f);
            BuildFenceLine(meadowFenceRoot.transform, "MeadowFenceN_E", new Vector3(-0.25f, 0f, -3.8f), new Vector3(10.8f, 0f, -3.8f), 2.2f);
            BuildFenceLine(meadowFenceRoot.transform, "MeadowFenceS_W", new Vector3(-14.0f, 0f, -17.8f), new Vector3(-3.35f, 0f, -17.8f), 2.15f);
            BuildFenceLine(meadowFenceRoot.transform, "MeadowFenceS_E", new Vector3(-0.25f, 0f, -17.8f), new Vector3(13.6f, 0f, -17.8f), 2.2f);
            BuildFenceLine(meadowFenceRoot.transform, "MeadowFenceW", new Vector3(-14.0f, 0f, -3.8f), new Vector3(-14.0f, 0f, -17.8f), 2.3f);
            BuildFenceLine(meadowFenceRoot.transform, "MeadowFenceE", new Vector3(13.6f, 0f, -11.8f), new Vector3(13.6f, 0f, -17.8f), 2.0f);
            BuildDoubleWoodenGatePosts(meadowFenceRoot.transform, "MeadowNorthDoubleGate", new Vector3(-1.8f, 0f, -3.8f), matWoodDark, matWoodWarm);
            BuildDoubleWoodenGatePosts(meadowFenceRoot.transform, "MeadowSouthDoubleGate", new Vector3(-1.8f, 0f, -17.8f), matWoodDark, matWoodWarm);

            // 4 Symmetric Full-Fill Grass Plots (beds painted seamlessly on PlanD_MacroTerrainPlane — zero extra flat boxes!)

            // 4. Northern Scenic Vista: Cheerful Warm Yellow-Green Rolling Hills (#A6D86E / #8BC34A) + 3 Low-Poly Clouds + Apple Orchard + 2 Haystacks + Textured Stone Wall + Far-NE Windmill!
            var vistaRoot = new GameObject("02_Northern_Mountain_Vista");
            Material matHillLight = CreateMat("Mat_S1_HillSunnyLight", new Color(0.680f, 0.865f, 0.435f), enableOutline: false); // Bright sunlit hilltop yellow-green
            Material matHillRich  = CreateMat("Mat_S1_HillSunnyRich",  new Color(0.545f, 0.765f, 0.290f), enableOutline: false); // Deeper hillside green
            if (matHillLight.HasProperty("_ContactAOStrength")) { matHillLight.SetFloat("_ContactAOStrength", 0.24f); matHillLight.SetFloat("_ContactAOHeight", 2.8f); }
            if (matHillRich.HasProperty("_ContactAOStrength"))  { matHillRich.SetFloat("_ContactAOStrength", 0.26f);  matHillRich.SetFloat("_ContactAOHeight", 3.2f); }
            Material matCloudWhite = CreateMat("Mat_S1_LowPolyCloud",  new Color(0.99f, 0.99f, 0.97f), enableOutline: false);
            // Stone Wall uses T_Env_StoneWall_512, _BaseColor = #FFFFFF, Outline = OFF!
            Material matStoneWall = CreateMat("Mat_S1_LowStoneWall", texEnvStoneWall != null ? Color.white : new Color(0.76f, 0.75f, 0.71f), enableOutline: false);
            if (texEnvStoneWall != null) ApplyBaseMap(matStoneWall, texEnvStoneWall, Vector2.one);
            Material matAppleRed = CreateMat("Mat_S1_AppleRed", new Color(0.90f, 0.24f, 0.22f), enableOutline: false);
            Material matHayGold = CreateMat("Mat_S1_GoldenHaystack", new Color(0.93f, 0.77f, 0.35f), enableOutline: true, outlineWidth: 0.010f, outlineZBias: 0.08f);

            BuildStylizedMountainRange(vistaRoot.transform, matHillRich, matCloudWhite, matHillLight);

            // A03_Windmill: Northeast hillside (+15.5, +30.7) — clear of Red Barn & Silo silhouette, blades facing Southwest!
            Transform windmillRingTf = BuildNortheastWindmillAndPortalRing(vistaRoot.transform, new Vector3(15.5f, 0f, 30.7f), new Vector3(15.5f, 0.05f, 28.3f),
                matWorkshopWallWarm, matWorkshopRoofTile, matWoodWarm, matWoodDark, matPadGold);

            // Northern Apple Orchard (NW hill behind stone wall) + 2 Golden Conical Haystacks
            Material matTreeFoliage = CreateMat("Mat_S1_TreeFoliage", new Color(0.435f, 0.702f, 0.314f), enableOutline: true, outlineWidth: 0.012f, outlineZBias: 0.10f);
            if (matTreeFoliage.HasProperty("_TopLightStrength")) matTreeFoliage.SetFloat("_TopLightStrength", 0.20f);
            EditorUtility.SetDirty(matTreeFoliage);
            Material matTreeTrunk = CreateMat("Mat_S1_TreeTrunk", new Color(0.569f, 0.376f, 0.224f), enableOutline: true, outlineWidth: 0.012f, outlineZBias: 0.10f);
            Vector2[] appleOrchardPos =
            {
                new Vector2(95f, -35f), new Vector2(210f, -60f), new Vector2(335f, -45f), new Vector2(455f, -55f),
                new Vector2(155f, 35f), new Vector2(275f, 25f), new Vector2(395f, 40f)
            };
            for (int i = 0; i < appleOrchardPos.Length; i++)
            {
                BuildLowPolyAppleTree(vistaRoot.transform, $"NorthAppleTree_{i}", PxToWorld(appleOrchardPos[i].x, appleOrchardPos[i].y, 0f),
                    3.1f + (i % 3) * 0.35f, i * 47f, matTreeFoliage, matTreeTrunk, matAppleRed);
            }
            // 2 Iconic Golden Haystacks behind the North Stone Wall (A11_ConicalHaystack Stage1 Prefab)
            var pfA11 = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Stage1/PF_A11_ConicalHaystack.prefab");
            if (pfA11 != null)
            {
                var hs1 = (GameObject)PrefabUtility.InstantiatePrefab(pfA11, vistaRoot.transform);
                hs1.name = "NorthHaystack_1";
                hs1.transform.position = new Vector3(-4.2f, 0f, 26.8f);
                var hs2 = (GameObject)PrefabUtility.InstantiatePrefab(pfA11, vistaRoot.transform);
                hs2.name = "NorthHaystack_2";
                hs2.transform.position = new Vector3(-2.0f, 0f, 27.6f);
                hs2.transform.localScale = Vector3.one * 1.15f;
                hs2.transform.localRotation = Quaternion.Euler(0f, 35f, 0f);
            }
            else
            {
                BuildGoldenHaystack(vistaRoot.transform, "NorthHaystack_1", new Vector3(-4.2f, 0f, 26.8f), 1.0f, matHayGold, matWoodDark);
                BuildGoldenHaystack(vistaRoot.transform, "NorthHaystack_2", new Vector3(-2.0f, 0f, 27.6f), 1.15f, matHayGold, matWoodDark);
            }

            // A08_StoneWall: Full width 36.0m at Z=+24.0, North wooden gate gap strictly at X=+4.3 on the North dirt road!
            BuildLowStoneWallWithGate(vistaRoot.transform, new Vector3(-18.0f, 0f, 24.0f), new Vector3(18.0f, 0f, 24.0f), new Vector3(4.3f, 0f, 24.0f), matStoneWall, matWoodDark, matWoodWarm);

            // Side Perimeter Stylized Trees framing West & East ranch edges (matching Reference!)
            float[] westTreeY = { 215f, 520f, 840f, 1355f, 1690f, 2060f };
            for (int i = 0; i < westTreeY.Length; i++)
            {
                var wt = BuildLowPolyStylizedTree(vistaRoot.transform, $"WestEdgeTree_{i}", PxToWorld(38f, westTreeY[i], 0f), 3.3f, i * 63f, true, matTreeFoliage, matTreeTrunk);
                AttachBlobShadow(wt.transform, matBlobShadow, 2.5f, 2.2f, 0.025f);
                AddFittedBoxCollider(wt, 0.40f, 3.0f);
            }
            float[] eastTreeY = { 195f, 550f, 920f, 1280f, 1680f, 2080f };
            for (int i = 0; i < eastTreeY.Length; i++)
            {
                var et = BuildLowPolyStylizedTree(vistaRoot.transform, $"EastEdgeTree_{i}", PxToWorld(1402f, eastTreeY[i], 0f), 3.3f, i * 51f, true, matTreeFoliage, matTreeTrunk);
                AttachBlobShadow(et.transform, matBlobShadow, 2.5f, 2.2f, 0.025f);
                AddFittedBoxCollider(et, 0.40f, 3.0f);
            }

            // Perimeter Colliders strictly aligned to 36.0m x 64.0m playable bounds (South curb at Z=-31.8 so player can walk onto street to summon customers!)
            AddWorldBoxCollider(envRoot.transform, "WestBoundaryCollider", new Vector3(-18.2f, 1.0f, 0f), new Vector3(0.5f, 2.0f, 64f));
            AddWorldBoxCollider(envRoot.transform, "EastBoundaryCollider", new Vector3( 18.2f, 1.0f, 0f), new Vector3(0.5f, 2.0f, 64f));
            AddWorldBoxCollider(envRoot.transform, "SouthRoadCurbCollider", new Vector3(0f, 1.0f, -31.8f), new Vector3(36.4f, 2.0f, 0.4f));

            // 5. West Rectangular Animal Pens (Cow 305, Sheep 610, Chicken 915 w/ 2x C05_ChickenCoop + Gate Leaves)
            //    + East Three Workshops: 1x Reused D05_WorkshopShell Prefab (Static Batch) + Independent D01/D02/D03 Machines w/ Zero-Rig Working Animations!
            var pensRoot = new GameObject("03_Animal_Pens_And_Workshops");
            var processorVisuals = new Transform[3];
            var workshopAnimators = new WorkshopMachineAnimator[3];
            var troughHayVisuals = new Transform[3];
            var outputPalletVisuals = new Transform[3];
            Material matTroughHay = CreateMat("Mat_S1_TroughHay", new Color(0.54f, 0.79f, 0.30f));

            // D05_WorkshopShell permanently cancelled (open-air D01/D02/D03 on cobblestone plaza)
            GameObject workshopShellPrefab = null;
            GameObject chickenCoopPrefab = GetOrBuildMeshyHeroPrefab("PF_MeshyHero_ChickenCoop",
                "Assets/Art/Models/Meshy_Hero/C05_ChickenCoop.fbx",
                "Assets/Art/Models/Meshy_Hero/C05_ChickenCoop_Albedo.png", 1.85f, 0f, 0.012f);

            // Exact World Table: Cow(-7.6,+19.2)/Cheese(+12.8,+1.2), Sheep(-7.6,+12.2)/Loom(+12.8,+7.0), Chicken(-7.6,+5.1)/Bakery(+12.8,+12.8)
            processorVisuals[0] = BuildPenAndWorkshopPlanD(pensRoot.transform, "Cow", 512f, 1232f, matPenGrass, 0,
                matWoodWarm, matWoodDark, matLoomBlue, matWorkshopWallWarm, matWorkshopRoofTile, matMetalDark, matTroughHay,
                workshopShellPrefab, chickenCoopPrefab, out troughHayVisuals[0], out outputPalletVisuals[0], out workshopAnimators[0]);
            processorVisuals[1] = BuildPenAndWorkshopPlanD(pensRoot.transform, "Sheep", 792f, 1000f, matPenGrass, 1,
                matWoodWarm, matWoodDark, matLoomBlue, matWorkshopWallWarm, matWorkshopRoofTile, matMetalDark, matTroughHay,
                workshopShellPrefab, chickenCoopPrefab, out troughHayVisuals[1], out outputPalletVisuals[1], out workshopAnimators[1]);
            processorVisuals[2] = BuildPenAndWorkshopPlanD(pensRoot.transform, "Chicken", 1076f, 768f, matPenGrass, 2,
                matWoodWarm, matWoodDark, matLoomBlue, matWorkshopWallWarm, matWorkshopRoofTile, matMetalDark, matTroughHay,
                workshopShellPrefab, chickenCoopPrefab, out troughHayVisuals[2], out outputPalletVisuals[2], out workshopAnimators[2]);

            // 6. F06_GrassPickup at (-13.0, -1.0) nose East (+X) + Grass Loading Bay at (-7.9, -1.8)
            var feederRoot = new GameObject("04_Feeder_Truck_And_LoadingBay");
            var feederTruckVisual = BuildFeederPickupTruck(feederRoot.transform, new Vector3(-13.0f, 0.04f, -1.0f),
                matBarnRoofRed, matCream, matMetalDark, matWoodWarm, matTroughHay, matBlobShadow, out Transform[] feederTruckGrassTiers);
            BuildGrassLoadingBay(feederRoot.transform, new Vector3(-8.0f, 0.03f, -1.8f), matTroughHay, matWoodDark, matWoodWarm, matPadIconAtlas);

            // 7. E01_RedBarnSilo (+11.2, +20.2) & E02_TractorBarn (+12.8, -8.8)
            var rightRoot = new GameObject("05_Barn_And_MeadowGarage");

            Material matMeshyBarn = CreateTexturedMeshyMat("Mat_MeshyHero_E01_RedBarnSilo",
                "Assets/Art/Models/Meshy_Hero/E01_RedBarnSilo_Albedo.png", 0.014f, 0.08f);
            var barnGo = PlacePrefabWithFallback(rightRoot.transform, "BigBarn_Warehouse",
                "Assets/Art/Models/Meshy_Hero/E01_RedBarnSilo.fbx",
                "Assets/_Game/Art/Models/Meshy/03_MachinesAndBuildings/12_BarnWarehouse.fbx",
                new Vector3(11.2f, 0f, 20.2f), 6.8f, 22f);
            ApplyMaterialToRenderers(barnGo, matMeshyBarn);
            AddFittedBoxCollider(barnGo, 0.85f, 3.6f);
            AttachBlobShadow(rightRoot.transform, matBlobShadow, 6.6f, 5.4f, 0.02f);
            var barnBlob = rightRoot.transform.Find("BlobShadow");
            if (barnBlob != null) barnBlob.position = new Vector3(11.2f, 0.02f, 20.2f);
            CreateNightWindowQuad(barnGo.transform, "WindowGlow_Night", new Vector3(0f, 2.55f, -3.20f), Quaternion.Euler(0f, 180f, 0f), new Vector3(0.75f, 0.75f, 1f));

            // E02_TractorBarn at (+12.8, -8.8), double doors facing Southwest (+48 deg from raw -Z) toward P09 pad & east meadow dirt road!
            Material matMeshyGarage = CreateTexturedMeshyMat("Mat_MeshyHero_E02_TractorBarn",
                "Assets/Art/Models/Meshy_Hero/E02_TractorBarn_Albedo.png", 0.013f, 0.08f);
            var garageGo = PlacePrefabWithFallback(rightRoot.transform, "MowerGarage_Meshy",
                "Assets/Art/Models/Meshy_Hero/E02_TractorBarn.fbx",
                "Assets/_Game/Art/Models/Meshy/03_MachinesAndBuildings/26_TractorGarageRed.fbx",
                new Vector3(12.8f, 0.03f, -8.8f), 4.60f, 48f);
            if (garageGo != null)
            {
                ApplyMaterialToRenderers(garageGo, matMeshyGarage);
                AddFittedBoxCollider(garageGo, 0.82f, 3.2f);
            }
            else BuildStripedGarage(rightRoot.transform, new Vector3(12.8f, 0.03f, -8.8f), matCream, matBarnRoofRed, matAwningCream, matMetalDark);

            // Wrap ParkedGarageMower in an empty (0,0,0) Root so runtime rotation (RanchGameManager) NEVER wipes FBX X-axis!
            // F01_RideOnMower raw nose is -X -> yawDeg = 90f aligns Model nose to +Z; Root yaw = -135f faces Southwest out of garage doors!
            Material matMeshyMower = CreateTexturedMeshyMat("Mat_Meshy_RidingMower",
                "Assets/_Game/Art/Models/Stage1/F01_RideOnMower_Albedo.png", 0.012f, 0.09f);
            var parkedMowerGo = new GameObject("ParkedGarageMower");
            parkedMowerGo.transform.SetParent(rightRoot.transform, false);
            parkedMowerGo.transform.position = new Vector3(11.9f, 0.04f, -9.5f);
            parkedMowerGo.transform.rotation = Quaternion.Euler(0f, -135f, 0f);
            var parkedMowerModel = PlacePrefabWithFallback(parkedMowerGo.transform, "Model",
                "Assets/_Game/Art/Models/Stage1/F01_RideOnMower.fbx",
                "Assets/_Game/Art/Models/Meshy/04_Vehicles/16_T1_RidingMower.fbx",
                Vector3.zero, 2.00f, 90f, localSpace: true);
            ApplyMaterialToRenderers(parkedMowerModel, matMeshyMower);

            // 8. E03_FarmShop: Center (-3.6, -24.2), Size 23.0m x 7.2m (X: -15.1..+7.9, Z: -27.8..-20.6), North Back Door strictly at X = -1.8!
            var shopRoot = new GameObject("06_Direct_Retail_Shop");
            var shopFloorGo = CreateTiledFlatBox(shopRoot.transform, "ShopFloor", new Vector3(-3.6f, 0.025f, -24.2f), new Vector3(23.0f, 0.04f, 7.2f), matShopFloor, 2.4f, 2.4f, false);
            var sfRend = shopFloorGo.GetComponent<Renderer>();
            if (sfRend != null) sfRend.receiveShadows = true;
            float shopGlowY = (sfRend != null ? sfRend.bounds.max.y : 0.05f) + 0.03f;
            Material matShopGlow = CreateOrLoadLanternGlowSpotMat();
            CreateNightGlowQuad(shopRoot.transform, "GlowSpot_Night", new Vector3(-8.5f, shopGlowY, -24.2f), Quaternion.Euler(90f, 0f, 0f), new Vector3(14.5f, 8.5f, 1f), new Color(1.0f, 0.655f, 0.149f, 0.55f), matShopGlow);
            CreateNightGlowQuad(shopRoot.transform, "GlowSpot_Night", new Vector3( 1.5f, shopGlowY, -24.2f), Quaternion.Euler(90f, 0f, 0f), new Vector3(14.5f, 8.5f, 1f), new Color(1.0f, 0.655f, 0.149f, 0.55f), matShopGlow);
            // Red-and-white awning ONLY along North Wall (Z = -20.6), cleanly SPLIT at Central Axis Back Door X = -1.8 (gap -3.1..-0.5)!
            for (int i = 0; i < 10; i++)
            {
                float ax = -14.5f + i * 1.18f;
                CreateFlatBox(shopRoot.transform, $"ShopAwningNL_{i}", new Vector3(ax, 2.38f, -20.75f), new Vector3(1.16f, 0.22f, 1.05f), i % 2 == 0 ? matAwningRed : matAwningCream, false);
            }
            for (int i = 0; i < 7; i++)
            {
                float ax = 0.1f + i * 1.18f;
                CreateFlatBox(shopRoot.transform, $"ShopAwningNR_{i}", new Vector3(ax, 2.38f, -20.75f), new Vector3(1.16f, 0.22f, 1.05f), i % 2 == 0 ? matAwningRed : matAwningCream, false);
            }
            // Wooden Door Frame strictly at North Central Axis Back Door X = -1.8!
            CreateFlatBox(shopRoot.transform, "ShopBackDoorHeader", new Vector3(-1.8f, 2.25f, -20.6f), new Vector3(2.80f, 0.28f, 0.36f), matWoodDark, false);
            CreateFlatBox(shopRoot.transform, "ShopBackDoorPostL", new Vector3(-3.1f, 1.15f, -20.6f), new Vector3(0.22f, 2.30f, 0.36f), matWoodDark, false);
            CreateFlatBox(shopRoot.transform, "ShopBackDoorPostR", new Vector3(-0.5f, 1.15f, -20.6f), new Vector3(0.22f, 2.30f, 0.36f), matWoodDark, false);

            // Split North Wall (>=2.4m back door gap at X=-1.8: -3.05..-0.55 = 2.5m) + South Wall (>=3.2m front door gap centered at X=-3.6: -5.4..-1.8 = 3.6m)!
            CreateFlatBox(shopRoot.transform, "ShopNorthWallL", new Vector3(-9.05f, 1.15f, -20.6f), new Vector3(11.9f, 2.3f, 0.28f), matShopWallInner, true);
            CreateFlatBox(shopRoot.transform, "ShopNorthWallR", new Vector3(3.65f, 1.15f, -20.6f), new Vector3(8.3f, 2.3f, 0.28f), matShopWallInner, true);
            CreateFlatBox(shopRoot.transform, "ShopWestWall", new Vector3(-15.0f, 0.65f, -24.2f), new Vector3(0.28f, 1.3f, 7.2f), matShopTrim, true);
            CreateFlatBox(shopRoot.transform, "ShopEastWall", new Vector3(7.8f, 0.65f, -24.2f), new Vector3(0.28f, 1.3f, 7.2f), matShopTrim, true);
            CreateFlatBox(shopRoot.transform, "ShopSouthLipL", new Vector3(-10.2f, 0.16f, -27.75f), new Vector3(9.6f, 0.32f, 0.20f), matWoodWarm, true);
            CreateFlatBox(shopRoot.transform, "ShopSouthLipR", new Vector3(3.0f, 0.16f, -27.75f), new Vector3(9.6f, 0.32f, 0.20f), matWoodWarm, true);

            // Supermarket Interior Perimeter Decor
            BuildSupermarketPerimeterDecor(shopRoot.transform, matWoodWarm, matWoodDark, matAppleRed, matTroughHay, matPadGold, matCashGreen);

            // 6 Strongly Stepped 3-Tier Display Shelves inside (-3.6, -24.2) shop
            Vector3[] shelfWorldCoords =
            {
                new Vector3(-11.4f, 0.04f, -23.4f), new Vector3(-6.4f, 0.04f, -23.4f), new Vector3(-1.4f, 0.04f, -23.4f),
                new Vector3(-11.4f, 0.04f, -25.8f), new Vector3(-6.4f, 0.04f, -25.8f), new Vector3(-1.4f, 0.04f, -25.8f)
            };
            string[] shelfProductPrefabs =
            {
                "Assets/ThirdParty/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Food_T/egg.prefab",
                "Assets/ThirdParty/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Food_T/milk-box.prefab",
                "Assets/ThirdParty/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Food_T/cheese-slice.prefab",
                "Assets/ThirdParty/Low Poly Floating Islands/Prefabs/LPFI_Backyardland/Cake_1.prefab",
                "Assets/_Game/Art/Models/Meshy/05_PropsAndGoods/21b_Good_Sweater.fbx",
                "Assets/ThirdParty/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Food_T/cheese-circle.prefab"
            };
            GameObject shopShelfMasterPrefab = GetOrBuildMeshyHeroPrefab("PF_MeshyHero_ShopShelf",
                "Assets/Art/Models/Meshy_Hero/E04_ShopShelf.fbx",
                "Assets/Art/Models/Meshy_Hero/E04_ShopShelf_Albedo.png", 2.40f, 0f, 0.012f);
            var shelfVisuals = new Transform[shelfWorldCoords.Length];
            var shelfLockOverlays = new Transform[shelfWorldCoords.Length];
            Material matShelfLockFrame = CreateMat("Mat_S1_ShelfLockFrame", new Color(0.95f, 0.84f, 0.45f));
            for (int i = 0; i < shelfWorldCoords.Length; i++)
            {
                Vector3 sPos = shelfWorldCoords[i];
                var shGo = BuildOpenWoodShelf(shopRoot.transform, $"ShopShelf_{i + 1}", sPos, matWoodWarm, matWoodDark, shelfProductPrefabs[i], shopShelfMasterPrefab);
                if (shGo != null)
                {
                    shelfVisuals[i] = shGo.transform;
                    AttachBlobShadow(shGo.transform, matBlobShadow, 2.75f, 1.55f, 0.015f);
                }
                var lockGo = CreateFlatBox(shopRoot.transform, $"ShelfLockOverlay_{i + 1}", sPos + new Vector3(0f, 0.015f, 0f), new Vector3(2.25f, 0.03f, 1.15f), matShelfLockFrame, false);
                lockGo.SetActive(false);
                shelfLockOverlays[i] = lockGo.transform;
            }

            // E05_CashierCounter: Straight single-side counter at (+5.2, -22.5) with >=1.2m open left aisle!
            BuildCashierCounter(shopRoot.transform, new Vector3(5.2f, 0.04f, -22.5f), matWoodWarm, matWoodDark, matMetalDark, matCream, matCashGreen);
            BuildRedRopeQueueStanchions(shopRoot.transform, new Vector3(5.2f, 0.04f, -25.1f), matMetalDark, matAwningRed);

            // Plan D Consolidated 15 Uniform 1.1m x 1.1m Ground Pads (Strict Reference Alignment!)
            var ssotPads = EconomySSOT.LoadFromResources();
            Material matPadWarmCream = CreateMat("Mat_S1_PadWarmCream", new Color(1.0f, 0.957f, 0.863f));
            int cCheese = ssotPads?.processing_and_pricing?.machines?.cheese_maker?.build_and_upgrade_costs != null ? ssotPads.processing_and_pricing.machines.cheese_maker.build_and_upgrade_costs[0] : 1100;
            int cLoom = ssotPads?.processing_and_pricing?.machines?.loom?.build_and_upgrade_costs != null ? ssotPads.processing_and_pricing.machines.loom.build_and_upgrade_costs[0] : 475;
            int cBakery = ssotPads?.processing_and_pricing?.machines?.bakery?.build_and_upgrade_costs != null ? ssotPads.processing_and_pricing.machines.bakery.build_and_upgrade_costs[0] : 190;
            int cCowPen = ssotPads?.pens?.items?.cow != null ? ssotPads.pens.items.cow.unlock_cost : 670;
            int cSheepPen = ssotPads?.pens?.items?.sheep != null ? ssotPads.pens.items.sheep.unlock_cost : 240;
            int cChickBuy = ssotPads?.pens?.items?.chicken != null ? Mathf.RoundToInt(ssotPads.pens.items.chicken.buy_base_cost) : 70;
            int cCowTrough = ssotPads?.pens?.items?.cow?.trough_upgrade_costs != null ? ssotPads.pens.items.cow.trough_upgrade_costs[1] : 260;
            int cSheepTrough = ssotPads?.pens?.items?.sheep?.trough_upgrade_costs != null ? ssotPads.pens.items.sheep.trough_upgrade_costs[1] : 150;
            int cChickTrough = ssotPads?.pens?.items?.chicken?.trough_upgrade_costs != null ? ssotPads.pens.items.chicken.trough_upgrade_costs[1] : 90;
            int cMowerAtk = ssotPads?.mower_bench?.atk != null ? Mathf.RoundToInt(ssotPads.mower_bench.atk.cost_base) : 60;
            int cCashierHire = FindHelperFirstCost(ssotPads, "cashier", 300);

            var staticPadsRoot = new GameObject("06b_Beveled_Floor_Pads_PlanD");
            (Vector3 pos, string icon, string label, float size)[] planDPads =
            {
                // P01-P03: exactly 0.2m south of the locked 5.2m-deep pen fence.
                (new Vector3(-7.6f, 0.03f, 16.40f), "coin",    $"{cCowPen}G",      1.10f),
                (new Vector3(-7.6f, 0.03f,  9.40f), "coin",    $"{cSheepPen}G",    1.10f),
                (new Vector3(-7.6f, 0.03f,  2.30f), "coin",    $"{cChickBuy}G",    1.10f),
                // P04-P06: 3 Pen East Trough Pads (X=+0.6)
                (new Vector3( 0.6f, 0.03f, 19.2f), "hay",     $"{cCowTrough}G",   1.10f),
                (new Vector3( 0.6f, 0.03f, 12.2f), "hay",     $"{cSheepTrough}G", 1.10f),
                (new Vector3( 0.6f, 0.03f,  5.1f), "hay",     $"{cChickTrough}G", 1.10f),
                // P07: Feeder Truck Loading & Upgrade Pad (-6.5, -1.8)
                (new Vector3(-6.5f, 0.03f, -1.8f), "hay",     "140G",             1.10f),
                // P08: Meadow Center Single Upgrade Pad (-1.8, -10.6)
                (new Vector3(-1.8f, 0.03f,-10.6f), "hay",     "110G",             1.10f),
                // P09: NE Tractor Garage Front Upgrade Pad (+10.8, -9.8)
                (new Vector3(10.8f, 0.03f, -9.8f), "wrench",  $"{cMowerAtk}G",    1.10f),
                // P10: Northeast Red Barn Warehouse + HR Merged Pad (+7.8, +18.2)
                (new Vector3( 7.8f, 0.03f, 18.2f), "crate",   "谷仓/人力",         1.10f),
                // P11-P13: 3 East Workshop Pads (+8.8, +12.8 / +7.0 / +1.2) directly south of O01-O03 (+8.8, +14.2 / +8.4 / +2.6)!
                (new Vector3( 8.8f, 0.03f, 12.8f), "cake",    $"{cBakery}G",      1.10f),
                (new Vector3( 8.8f, 0.03f,  7.0f), "wool",    $"{cLoom}G",        1.10f),
                (new Vector3( 8.8f, 0.03f,  1.2f), "cheese",  $"{cCheese}G",      1.10f),
                // P14: Open-Left Cashier Pad (+3.2, -22.8)
                (new Vector3( 3.2f, 0.03f,-22.8f), "coin",    $"{cCashierHire}G", 1.10f),
                // P15: Wholesale Truck Front Pad (+13.3, -29.0)
                (new Vector3(13.3f, 0.03f,-29.0f), "diamond", "批发车",           1.10f)
            };
            var worldLabelCanvasGo = new GameObject("06c_WorldPadLabelsCanvas");
            var worldCanvas = worldLabelCanvasGo.AddComponent<Canvas>();
            worldCanvas.renderMode = RenderMode.WorldSpace;
            worldLabelCanvasGo.transform.position = Vector3.zero;
            worldLabelCanvasGo.transform.rotation = Quaternion.identity;
            worldLabelCanvasGo.transform.localScale = Vector3.one;
            Font sharedPadFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

            for (int i = 0; i < planDPads.Length; i++)
            {
                BuildBeveledFloorPad(staticPadsRoot.transform, $"FloorPad_{i + 1}", planDPads[i].pos,
                    matFenceCaramel, matPadWarmCream, planDPads[i].icon, planDPads[i].label, matPadIconAtlas, planDPads[i].size,
                    worldLabelCanvasGo.transform, sharedPadFont);
            }

            // 9. E13_BlueGarage (+13.3, -22.2) & F03_BlueTruck (+13.3, -26.0)
            var truckRoot = new GameObject("07_Wholesale_Truck_Bay");
            BuildWholesaleBlueGarage(truckRoot.transform, new Vector3(13.3f, 0.03f, -22.2f), matLoomBlue, matCream, matMetalDark, matWoodWarm, matWoodDark);

            Material matMeshyTruck = CreateTexturedMeshyMat("Mat_MeshyHero_F03_BlueTruck",
                "Assets/Art/Models/Meshy_Hero/F03_BlueTruck_Albedo.png", 0.013f, 0.08f);
            var truckVisualGo = PlacePrefabWithFallback(truckRoot.transform, "Wholesale_Truck",
                "Assets/Art/Models/Meshy_Hero/F03_BlueTruck.fbx",
                "Assets/_Game/Art/Models/Meshy/04_Vehicles/19_WholesaleTruck.fbx",
                new Vector3(13.3f, 0.04f, -26.0f), 4.20f, 90f);
            ApplyMaterialToRenderers(truckVisualGo, matMeshyTruck);
            AddFittedBoxCollider(truckVisualGo, 0.85f, 2.5f);
            RanchGameplayRules.GetBlobShadowDimensions("WholesaleTruck", 4.20f, out float truckShadowW, out float truckShadowD);
            AttachBlobShadow(truckRoot.transform, matBlobShadow, truckShadowW, truckShadowD, 0.055f);
            var truckBlob = truckRoot.transform.Find("BlobShadow");
            if (truckBlob != null) truckBlob.position = new Vector3(13.3f, 0.055f, -26.0f);

            // 10. Front Street Props along South sidewalk (Z = -28.0..-28.4)
            var streetRoot = new GameObject("08_Front_Street_Traffic");

            Material matFlowerPink = CreateMat("Mat_S1_FlowerPink", new Color(0.96f, 0.48f, 0.60f), enableOutline: false);
            float[] planterX = { -13.0f, -8.2f, 2.2f };
            for (int p = 0; p < planterX.Length; p++)
                BuildFlowerPlanterBox(streetRoot.transform, $"ShopPlanter_{p}", new Vector3(planterX[p], 0.04f, -28.05f), matWoodWarm, matTroughHay, matFlowerPink, matPadGold);
            float[] benchX = { -10.6f, 4.8f };
            for (int b = 0; b < benchX.Length; b++)
                BuildSidewalkWoodenBench(streetRoot.transform, $"ShopBench_{b}", new Vector3(benchX[b], 0.04f, -28.10f), matWoodDark, matWoodWarm);

            Material matLampGlow = CreateMat("Mat_S1_LampGlow", new Color(1.0f, 0.92f, 0.62f), enableOutline: false);
            Material matNightSpot = CreateOrLoadLanternGlowSpotMat();
            // 6 B10 Lantern Posts strictly on safe curb/sidewalk edges (never on asphalt road or crosswalks):
            // 2x South commercial sidewalk flanking shop main entrance (arm -> -Z road)
            BuildVerticalStreetLamp(streetRoot.transform, "StreetLamp_ShopL",       new Vector3(-7.00f, 0.04f, -28.05f), matMetalDark, matLampGlow, matNightSpot, 180f);
            BuildVerticalStreetLamp(streetRoot.transform, "StreetLamp_ShopR",       new Vector3( 0.60f, 0.04f, -28.05f), matMetalDark, matLampGlow, matNightSpot, 180f);
            // 2x Mid-section meadow crossroads diagonal curbs (arm -> crossroads center)
            BuildVerticalStreetLamp(streetRoot.transform, "StreetLamp_MeadowNW",    new Vector3(-3.65f, 0.03f,  -8.85f), matMetalDark, matLampGlow, matNightSpot, 135f);
            BuildVerticalStreetLamp(streetRoot.transform, "StreetLamp_MeadowSE",    new Vector3( 0.05f, 0.03f, -12.35f), matMetalDark, matLampGlow, matNightSpot, -45f);
            // 2x North ranch & processing main road curbs (arm -> road center; NorthPens nudged +0.5m East to X=+1.65 clear of trough pad)
            BuildVerticalStreetLamp(streetRoot.transform, "StreetLamp_NorthPens",   new Vector3( 1.65f, 0.03f,  12.20f), matMetalDark, matLampGlow, matNightSpot,  90f);
            BuildVerticalStreetLamp(streetRoot.transform, "StreetLamp_NorthPlaza",  new Vector3( 7.15f, 0.03f,   4.20f), matMetalDark, matLampGlow, matNightSpot, -90f);

            var previewTraffic = new GameObject("StreetPreviewTraffic");
            previewTraffic.transform.SetParent(streetRoot.transform, false);
            PlacePrefabWithFallback(previewTraffic.transform, "StreetCar_White",
                "Assets/ThirdParty/City Adventure/Prefabs/CityVehciles/Vehicle_Car_Small_Yellow.prefab",
                "Assets/ThirdParty/Farm Life/Content/Prefabs/Vehicles & Machines/Jeep.prefab",
                new Vector3(-5.0f, 0.035f, -30.38f), 2.85f, 90f);
            AttachPreviewBlobShadow(previewTraffic.transform, matBlobShadow, "Traffic_car_White", new Vector3(-5.0f, 0.035f, -30.38f), 2.85f, 90f);
            PlacePrefabWithFallback(previewTraffic.transform, "StreetCar_Mint",
                "Assets/ThirdParty/City Adventure/Prefabs/CityVehciles/Vehicle_Car_Small_Blue.prefab",
                "Assets/ThirdParty/Farm Life/Content/Prefabs/Vehicles & Machines/Pickup.prefab",
                new Vector3(7.5f, 0.035f, -31.02f), 2.75f, -90f);
            AttachPreviewBlobShadow(previewTraffic.transform, matBlobShadow, "Traffic_car_Mint", new Vector3(7.5f, 0.035f, -31.02f), 2.75f, -90f);
            PlacePrefabWithFallback(previewTraffic.transform, "StreetBike_W",
                "Assets/ThirdParty/City Adventure/Prefabs/CityVehciles/Vehicle_Bike_Bike.prefab",
                "Assets/ThirdParty/Farm Life/Content/Prefabs/Vehicles & Machines/Bike.prefab",
                new Vector3(-10.4f, 0.045f, -28.9f), 1.35f, 90f);
            AttachPreviewBlobShadow(previewTraffic.transform, matBlobShadow, "Traffic_bike_W", new Vector3(-10.4f, 0.045f, -28.9f), 1.35f, 90f);
            PlacePrefabWithFallback(previewTraffic.transform, "StreetBike_E",
                "Assets/ThirdParty/City Adventure/Prefabs/CityVehciles/Vehicle_Bike_Bike.prefab",
                "Assets/ThirdParty/Farm Life/Content/Prefabs/Vehicles & Machines/Bike.prefab",
                new Vector3(4.2f, 0.045f, -28.9f), 1.35f, -90f);
            AttachPreviewBlobShadow(previewTraffic.transform, matBlobShadow, "Traffic_bike_E", new Vector3(4.2f, 0.045f, -28.9f), 1.35f, -90f);

            // 11. Plan D 4-Plot GPU-Instanced Dense 4-Stage Grass Field (Zero GameObjects per tuft!)
            var fieldGo = new GameObject("09_GrassField_Instanced");
            var grassSys = fieldGo.AddComponent<RanchGrassSystem>();
            grassSys.SetMaterial(matGrassInstanced);
            var ssotPreview = EconomySSOT.LoadFromResources();
            if (ssotPreview != null) grassSys.InitializeFromSSOT(ssotPreview, new[] { true, true, true, true }, 1);

            // 12. Dual-Form Player SP_Player strictly at (-1.8, -1.8) just north of Meadow North Double Gate!
            var playerRoot = new GameObject("10_Player_DualForm");
            playerRoot.transform.position = new Vector3(-1.8f, 0.04f, -1.8f);
            var playerCc = playerRoot.AddComponent<CharacterController>();
            playerCc.center = new Vector3(0f, 0.82f, 0f);
            playerCc.radius = 0.42f;
            playerCc.height = 1.6f;
            playerCc.skinWidth = 0.04f;
            playerCc.stepOffset = 0.25f;
            playerCc.slopeLimit = 45f;

            // Ensure 01_BaseCharacter_Rigged.fbx & all motion FBXs are imported as Humanoid BEFORE instantiating player/NPCs!
            ImportAllMeshyCustomMotionClips();

            var footVisual = new GameObject("PlayerFootVisual");
            footVisual.transform.SetParent(playerRoot.transform, false);
            Material matPlayerMeshy = CreateTexturedMeshyMat("Mat_S1_PlayerMeshy",
                "Assets/_Game/Art/Models/Meshy/01_BaseCharacter/01_BaseCharacter_Textured_Albedo.png", 0.009f, 0.11f, enableRim: true);

            Material matMeshyHatStraw = CreateMat("Mat_Meshy_HatStraw", new Color(0.93f, 0.78f, 0.40f), enableOutline: true, outlineWidth: 0.009f, outlineZBias: 0.10f);
            var farmerGo = PlacePrefabWithFallback(footVisual.transform, "FarmerModel_Meshy01",
                "Assets/_Game/Art/Models/Meshy/01_BaseCharacter/01_BaseCharacter_Rigged.fbx",
                "Assets/ThirdParty/Farm Life/Content/Prefabs/Characters/WhiteSkin/FarmerAnimations.prefab",
                Vector3.zero, 1.42f, 0f, localSpace: true);
            ApplyMaterialToRenderers(farmerGo, matPlayerMeshy);
            AttachHatToHeadBone(farmerGo, "Assets/_Game/Art/Models/Meshy/05_PropsAndGoods/02a_Hat_Straw.fbx", matMeshyHatStraw);
            RanchGameplayRules.GetBlobShadowDimensions("Humanoid", 1.42f, out float playerShadowW, out float playerShadowD);
            AttachBlobShadow(footVisual.transform, matBlobShadow, playerShadowW, playerShadowD, 0.02f);
            BindMeshyFootAnimator(farmerGo);
            // E12: Player Back Wooden Drawer (<= 160 Tris, 2x2 per tier stacking upward!)
            Transform playerBackDrawerRoot = BuildPlayerBackDrawer(footVisual.transform, matWoodWarm, matWoodDark, matPadGold);
            footVisual.AddComponent<CozyMeshyPlayerMotion>();

            var mowerVisual = new GameObject("PlayerMowerVisual");
            mowerVisual.transform.SetParent(playerRoot.transform, false);
            // F01_RideOnMower raw nose is -X -> yawDeg = 90f aligns hood & steering wheel strictly to +Z forward!
            var ridingMowerGo = PlacePrefabWithFallback(mowerVisual.transform, "TractorModel",
                "Assets/_Game/Art/Models/Stage1/F01_RideOnMower.fbx",
                "Assets/_Game/Art/Models/Meshy/04_Vehicles/16_T1_RidingMower.fbx",
                Vector3.zero, 2.15f, 90f, localSpace: true);
            ApplyMaterialToRenderers(ridingMowerGo, matMeshyMower);
            // Explicit DriverSeatAnchor on F01 yellow seat cushion (z=-0.22m, y=0.44m), facing +Z toward steering wheel (z=+0.25m)
            var driverSeatAnchor = new GameObject("DriverSeatAnchor");
            driverSeatAnchor.transform.SetParent(mowerVisual.transform, false);
            driverSeatAnchor.transform.localPosition = new Vector3(0f, 0.44f, -0.22f);
            driverSeatAnchor.transform.localRotation = Quaternion.identity;
            var mowerDriverGo = PlacePrefabWithFallback(driverSeatAnchor.transform, "MowerDriver_Meshy01",
                "Assets/_Game/Art/Models/Meshy/01_BaseCharacter/01_BaseCharacter_Rigged.fbx",
                "Assets/_Game/Art/Models/Meshy/01_BaseCharacter/01_BaseCharacter_M01_DrivingIdle.fbx",
                Vector3.zero, 1.08f, 0f, localSpace: true);
            ApplyMaterialToRenderers(mowerDriverGo, matPlayerMeshy);
            AttachHatToHeadBone(mowerDriverGo, "Assets/_Game/Art/Models/Meshy/05_PropsAndGoods/02a_Hat_Straw.fbx", matMeshyHatStraw);
            BindMeshyDrivingAnimator(mowerDriverGo);
            RanchGameplayRules.GetBlobShadowDimensions("PlayerMower", 2.15f, out float mowerShadowW, out float mowerShadowD);
            AttachBlobShadow(mowerVisual.transform, matBlobShadow, mowerShadowW, mowerShadowD, 0.02f);
            Material matMowerHeadlight = CreateOrLoadLanternGlowSpotMat();
            CreateNightGlowQuad(mowerVisual.transform, "GlowSpot_Night", new Vector3(-0.36f, 0.03f, 2.65f), Quaternion.Euler(90f, 0f, 0f), new Vector3(1.5f, 4.0f, 1f), new Color(1.0f, 0.90f, 0.60f, 0.52f), matMowerHeadlight);
            CreateNightGlowQuad(mowerVisual.transform, "GlowSpot_Night", new Vector3( 0.36f, 0.03f, 2.65f), Quaternion.Euler(90f, 0f, 0f), new Vector3(1.5f, 4.0f, 1f), new Color(1.0f, 0.90f, 0.60f, 0.52f), matMowerHeadlight);
            mowerVisual.SetActive(false);

            // Horizontal spinning cutter deck blade disc (parent spins around Y; child lays flat via X=90)
            var bladeGo = new GameObject("MowerBladeVisual");
            bladeGo.transform.SetParent(playerRoot.transform, false);
            bladeGo.transform.localPosition = new Vector3(0f, 0.14f, 1.08f);
            var bladeMeshGo = PlacePrefabWithFallback(bladeGo.transform, "BladeDiscMesh",
                "Assets/_Game/Art/Models/Meshy/05_PropsAndGoods/18a_MowerBladeDisc.fbx",
                "",
                Vector3.zero, 1.25f, 0f, localSpace: true);
            if (bladeMeshGo != null)
            {
                bladeMeshGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                bladeMeshGo.transform.localPosition = Vector3.zero;
                ApplyMaterialToRenderers(bladeMeshGo, matBlade);
            }
            else
            {
                var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cyl.transform.SetParent(bladeGo.transform, false);
                cyl.transform.localScale = new Vector3(1.35f, 0.05f, 1.35f);
                cyl.GetComponent<MeshRenderer>().sharedMaterial = matBlade;
                UnityEngine.Object.DestroyImmediate(cyl.GetComponent<Collider>());
            }
            bladeGo.SetActive(false);

            // Directional Quest Guide Arrow
            var arrowRoot = new GameObject("QuestGuideArrow");
            arrowRoot.transform.position = playerRoot.transform.position + Vector3.up * 0.5f;
            var shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shaft.transform.SetParent(arrowRoot.transform, false);
            shaft.transform.localPosition = new Vector3(0f, 0f, 0.15f);
            shaft.transform.localScale = new Vector3(0.20f, 0.09f, 0.65f);
            shaft.GetComponent<MeshRenderer>().sharedMaterial = matArrow;
            UnityEngine.Object.DestroyImmediate(shaft.GetComponent<Collider>());
            var tip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tip.transform.SetParent(arrowRoot.transform, false);
            tip.transform.localPosition = new Vector3(0f, 0f, 0.55f);
            tip.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            tip.transform.localScale = new Vector3(0.36f, 0.09f, 0.36f);
            tip.GetComponent<MeshRenderer>().sharedMaterial = matArrow;
            UnityEngine.Object.DestroyImmediate(tip.GetComponent<Collider>());
            arrowRoot.SetActive(false);

            // Grass clipping VFX
            var fxGo = new GameObject("GrassClippingFX");
            fxGo.transform.SetParent(playerRoot.transform, false);
            fxGo.transform.localPosition = new Vector3(0f, 0.28f, 1.05f);
            var ps = fxGo.AddComponent<ParticleSystem>();
            var psMain = ps.main; psMain.playOnAwake = false; psMain.simulationSpace = ParticleSystemSimulationSpace.World;
            var psEm = ps.emission; psEm.enabled = false;
            var psRend = fxGo.GetComponent<ParticleSystemRenderer>();
            if (psRend != null && matGrassParticle != null) psRend.sharedMaterial = matGrassParticle;

            // 13. Main Camera (Low-FOV 30 deg, 50-deg Pitch Isometric Follow Cam + Post-Processing)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.710f, 0.878f, 1.0f);
            cam.fieldOfView = 36f;
            cam.allowMSAA = true;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 240f;
            camGo.transform.position = playerRoot.transform.position + new Vector3(0f, 22.0f, -18.46f);
            camGo.transform.LookAt(playerRoot.transform.position + new Vector3(0f, 0.4f, 0f));
            var mainCamData = camGo.GetComponent<UniversalAdditionalCameraData>() ?? camGo.AddComponent<UniversalAdditionalCameraData>();
            mainCamData.renderPostProcessing = true;
            mainCamData.renderShadows = true;
            var follow = camGo.AddComponent<CozyCameraFollow>();
            follow.SetTarget(playerRoot.transform);

            // 14. Full V9.0 Runtime Controller Stack (RanchSceneBindings + RanchGameManager + RanchUIManager)
            var dynamicEntitiesRoot = new GameObject("11_DynamicEntities");
            var dynamicPadsRoot = new GameObject("12_DynamicPads");
            var mgrGo = new GameObject("13_RanchGameManager_V9");
            var bindingsComp = mgrGo.AddComponent<RanchSceneBindings>();
            bindingsComp.sunLight = sun;
            bindingsComp.cameraFollow = follow;
            bindingsComp.grassSystem = grassSys;
            bindingsComp.playerRoot = playerRoot.transform;
            bindingsComp.playerFootVisual = footVisual.transform;
            bindingsComp.playerMowerVisual = mowerVisual.transform;
            bindingsComp.mowerBladeVisual = bladeGo.transform;
            bindingsComp.parkedGarageMower = parkedMowerGo != null ? parkedMowerGo.transform : null;
            bindingsComp.questGuideArrow = arrowRoot.transform;
            bindingsComp.grassClippingFx = ps;
            bindingsComp.dynamicEntitiesRoot = dynamicEntitiesRoot.transform;
            bindingsComp.dynamicPadsRoot = dynamicPadsRoot.transform;
            bindingsComp.wholesaleTruckVisual = truckVisualGo != null ? truckVisualGo.transform : null;
            bindingsComp.processorVisuals = processorVisuals;
            bindingsComp.workshopMachineAnimators = workshopAnimators;
            bindingsComp.outputPalletVisuals = outputPalletVisuals;
            bindingsComp.troughHayVisuals = troughHayVisuals;
            bindingsComp.shelfVisuals = shelfVisuals;
            bindingsComp.shelfLockOverlays = shelfLockOverlays;
            bindingsComp.feederTruckVisual = feederTruckVisual;
            bindingsComp.feederTruckGrassTiers = feederTruckGrassTiers;
            bindingsComp.playerBackDrawerRoot = playerBackDrawerRoot;
            bindingsComp.windmillStage2Ring = windmillRingTf;
            bindingsComp.matPadGold = matPadGold;
            bindingsComp.matPadBlue = matPadBlue;
            bindingsComp.matPadGreen = matPadGreen;
            bindingsComp.matBlobShadow = matBlobShadow;

            // Bind unified Textured Meshy animal prefabs (G04 pure black-and-white cow, +Z forward)
            bindingsComp.prefabCow = BuildMeshyAnimalPrefab("PF_Meshy_Cow", "Assets/_Game/Art/Models/Stage1/G04_Cow_BW.fbx",
                CreateTexturedMeshyMat("Mat_Meshy_Cow", "Assets/_Game/Art/Models/Stage1/G04_Cow_BW_Albedo.png", 0.009f, 0.12f, enableRim: true),
                "cow", matBlobShadow, 180f)
                ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Stage1/PF_G04_Cow_BW.prefab");
            bindingsComp.prefabSheep = BuildMeshySheepWithWoolPrefab(
                CreateTexturedMeshyMat("Mat_Meshy_SheepBody", "Assets/_Game/Art/Models/Meshy/02_Animals/04_Sheep_Shaved_Albedo.png", 0.009f, 0.12f, enableRim: true),
                CreateRimToonMat("Mat_Meshy_SheepWool", new Color(0.995f, 0.985f, 0.955f), 0.009f, 0.12f),
                matBlobShadow)
                ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/Farm Life/Content/Prefabs/Animals/SheepAnimations.prefab");
            bindingsComp.prefabChicken = BuildMeshyAnimalPrefab("PF_Meshy_Chicken", "Assets/_Game/Art/Models/Meshy/02_Animals/06_Chicken.fbx",
                CreateTexturedMeshyMat("Mat_Meshy_Chicken", "Assets/_Game/Art/Models/Meshy/02_Animals/06_Chicken_Albedo.png", 0.008f, 0.12f, enableRim: true),
                "chicken", matBlobShadow, 180f)
                ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/Farm Life/Content/Prefabs/Animals/ChickenAnimations.prefab");
            // Build unified animated Meshy Humanoid Helper & Shopper prefabs (replaces old ThirdParty Farm Life characters!)
            Material matMeshyHatNurse = CreateMat("Mat_Meshy_HatNurse", new Color(0.96f, 0.98f, 0.99f), enableOutline: true, outlineWidth: 0.009f, outlineZBias: 0.10f);
            Material matMeshyHatSecurity = CreateMat("Mat_Meshy_HatSecurity", new Color(0.24f, 0.36f, 0.56f), enableOutline: true, outlineWidth: 0.009f, outlineZBias: 0.10f);
            const string charAlbedoPath = "Assets/_Game/Art/Models/Meshy/01_BaseCharacter/01_BaseCharacter_Textured_Albedo.png";

            bindingsComp.prefabFarmer = BuildMeshyHumanoidNpcPrefab("PF_Meshy_Helper_Worker",
                CreateTexturedMeshyMat("Mat_Meshy_Helper_Worker", charAlbedoPath, 0.009f, 0.11f, enableRim: true, tint: new Color(1.00f, 0.97f, 0.90f)),
                "Assets/_Game/Art/Models/Meshy/05_PropsAndGoods/02a_Hat_Straw.fbx", matMeshyHatStraw, matBlobShadow);
            bindingsComp.prefabHelperVet = BuildMeshyHumanoidNpcPrefab("PF_Meshy_Helper_Vet",
                CreateTexturedMeshyMat("Mat_Meshy_Helper_Vet", charAlbedoPath, 0.009f, 0.11f, enableRim: true, tint: new Color(0.90f, 0.98f, 0.94f)),
                "Assets/_Game/Art/Models/Meshy/05_PropsAndGoods/02c_Hat_Nurse.fbx", matMeshyHatNurse, matBlobShadow);
            bindingsComp.prefabHelperSecurity = BuildMeshyHumanoidNpcPrefab("PF_Meshy_Helper_Security",
                CreateTexturedMeshyMat("Mat_Meshy_Helper_Security", charAlbedoPath, 0.009f, 0.11f, enableRim: true, tint: new Color(0.86f, 0.92f, 1.00f)),
                "Assets/_Game/Art/Models/Meshy/05_PropsAndGoods/02b_Hat_Security.fbx", matMeshyHatSecurity, matBlobShadow);
            bindingsComp.prefabHelperCashier = BuildMeshyHumanoidNpcPrefab("PF_Meshy_Helper_Cashier",
                CreateTexturedMeshyMat("Mat_Meshy_Helper_Cashier", charAlbedoPath, 0.009f, 0.11f, enableRim: true, tint: new Color(1.00f, 0.95f, 0.92f)),
                "Assets/_Game/Art/Models/Stage1/G01_Hat_Cashier.fbx",
                CreateTexturedMeshyMat("Mat_Stage1_G01_Hat_Cashier", "Assets/_Game/Art/Models/Stage1/G01_Hat_Cashier_Albedo.png", 0.008f, 0.10f), matBlobShadow);
            bindingsComp.prefabHelperChicken = BuildMeshyHumanoidNpcPrefab("PF_Meshy_Helper_Chicken",
                CreateTexturedMeshyMat("Mat_Meshy_Helper_Chicken", charAlbedoPath, 0.009f, 0.11f, enableRim: true, tint: new Color(1.00f, 0.99f, 0.90f)),
                "Assets/_Game/Art/Models/Stage1/G01_Hat_Chicken.fbx",
                CreateTexturedMeshyMat("Mat_Stage1_G01_Hat_Chicken", "Assets/_Game/Art/Models/Stage1/G01_Hat_Chicken_Albedo.png", 0.008f, 0.10f), matBlobShadow);
            bindingsComp.prefabHelperSheep = BuildMeshyHumanoidNpcPrefab("PF_Meshy_Helper_Sheep",
                CreateTexturedMeshyMat("Mat_Meshy_Helper_Sheep", charAlbedoPath, 0.009f, 0.11f, enableRim: true, tint: new Color(0.95f, 0.98f, 1.00f)),
                "Assets/_Game/Art/Models/Stage1/G01_Hat_Sheep.fbx",
                CreateTexturedMeshyMat("Mat_Stage1_G01_Hat_Sheep", "Assets/_Game/Art/Models/Stage1/G01_Hat_Sheep_Albedo.png", 0.008f, 0.10f), matBlobShadow);
            bindingsComp.prefabHelperCow = BuildMeshyHumanoidNpcPrefab("PF_Meshy_Helper_Cow",
                CreateTexturedMeshyMat("Mat_Meshy_Helper_Cow", charAlbedoPath, 0.009f, 0.11f, enableRim: true, tint: new Color(0.96f, 0.96f, 0.96f)),
                "Assets/_Game/Art/Models/Stage1/G01_Hat_Cow.fbx",
                CreateTexturedMeshyMat("Mat_Stage1_G01_Hat_Cow", "Assets/_Game/Art/Models/Stage1/G01_Hat_Cow_Albedo.png", 0.008f, 0.10f), matBlobShadow);
            bindingsComp.prefabHelperMechanic = BuildMeshyHumanoidNpcPrefab("PF_Meshy_Helper_Mechanic",
                CreateTexturedMeshyMat("Mat_Meshy_Helper_Mechanic", charAlbedoPath, 0.009f, 0.11f, enableRim: true, tint: new Color(1.00f, 0.93f, 0.85f)),
                "Assets/_Game/Art/Models/Stage1/G01_Hat_Mechanic.fbx",
                CreateTexturedMeshyMat("Mat_Stage1_G01_Hat_Mechanic", "Assets/_Game/Art/Models/Stage1/G01_Hat_Mechanic_Albedo.png", 0.008f, 0.10f), matBlobShadow);
            bindingsComp.prefabAppleTree = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Stage1/PF_A10_AppleTree.prefab");
            bindingsComp.prefabShopperWoman = BuildMeshyHumanoidNpcPrefab("PF_Meshy_Shopper_1",
                CreateTexturedMeshyMat("Mat_Meshy_Shopper_1", charAlbedoPath, 0.009f, 0.11f, enableRim: true, tint: new Color(1.00f, 0.90f, 0.87f)),
                null, null, matBlobShadow);
            bindingsComp.prefabShopperBoy = BuildMeshyHumanoidNpcPrefab("PF_Meshy_Shopper_2",
                CreateTexturedMeshyMat("Mat_Meshy_Shopper_2", charAlbedoPath, 0.009f, 0.11f, enableRim: true, tint: new Color(1.00f, 0.96f, 0.82f)),
                null, null, matBlobShadow);
            bindingsComp.prefabShopperGirl = BuildMeshyHumanoidNpcPrefab("PF_Meshy_Shopper_3",
                CreateTexturedMeshyMat("Mat_Meshy_Shopper_3", charAlbedoPath, 0.009f, 0.11f, enableRim: true, tint: new Color(0.91f, 0.93f, 1.00f)),
                null, null, matBlobShadow);
            bindingsComp.prefabJeep = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/City Adventure/Prefabs/CityVehciles/Vehicle_Car_Small_Yellow.prefab")
                ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/Farm Life/Content/Prefabs/Vehicles & Machines/Jeep.prefab");
            bindingsComp.prefabPickup = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Vehicles_T/cars/rickshaw.prefab")
                ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/Farm Life/Content/Prefabs/Vehicles & Machines/Pickup.prefab");
            bindingsComp.prefabBike = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/City Adventure/Prefabs/CityVehciles/Vehicle_Bike_Bike.prefab")
                ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/Farm Life/Content/Prefabs/Vehicles & Machines/Bike.prefab");
            bindingsComp.prefabHayBale = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Farm_T/hay-cube.prefab")
                ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/Farm Life/Content/Prefabs/Crops/Hay_1.prefab");
            bindingsComp.prefabCrate = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/Farm Life/Content/Prefabs/Props/Crate.prefab");
            bindingsComp.prefabTractor = BuildMeshySpawnPrefab("PF_Meshy_RidingMower", "Assets/_Game/Art/Models/Stage1/F01_RideOnMower.fbx", matMeshyMower, 90f)
                ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Stage1/PF_F01_RideOnMower.prefab");
            bindingsComp.prefabHarvester = BuildMeshySpawnPrefab("PF_Meshy_GoldenHarvester", "Assets/_Game/Art/Models/Stage1/F02_CombineHarvester.fbx",
                CreateTexturedMeshyMat("Mat_Meshy_GoldHarvester", "Assets/_Game/Art/Models/Stage1/F02_CombineHarvester_Albedo.png", 0.012f, 0.09f), 90f)
                ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Stage1/PF_F02_CombineHarvester.prefab");

            // Plan D: Deprecated TourBus (F04) removed (instance count = 0)
            bindingsComp.prefabRidingMower = bindingsComp.prefabTractor;
            bindingsComp.prefabTourBus = null;
            bindingsComp.prefabRickshaw = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Vehicles_T/cars/rickshaw.prefab");
            bindingsComp.prefabCarSedan = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/City Adventure/Prefabs/CityVehciles/Vehicle_Car_Small_Blue.prefab")
                ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Vehicles_T/cars/car-passenger.prefab");
            bindingsComp.prefabEgg = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Food_T/egg.prefab");
            bindingsComp.prefabMilk = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Food_T/milk-box.prefab");
            bindingsComp.prefabCheese = BuildMeshySpawnPrefab("PF_Meshy_Cheese", "Assets/_Game/Art/Models/Meshy/05_PropsAndGoods/21c_Good_Cheese.fbx",
                CreateMat("Mat_Meshy_Cheese", new Color(0.96f, 0.79f, 0.28f), enableOutline: true))
                ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Food_T/cheese-circle.prefab");
            bindingsComp.prefabCake = BuildMeshySpawnPrefab("PF_Meshy_Cake", "Assets/_Game/Art/Models/Meshy/05_PropsAndGoods/21a_Good_Cake.fbx",
                CreateMat("Mat_Meshy_Cake", new Color(0.96f, 0.66f, 0.74f), enableOutline: true))
                ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/Low Poly Floating Islands/Prefabs/LPFI_Backyardland/Cake_1.prefab");
            bindingsComp.prefabDiamond = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Nature_T/Stones_T/stone-diamond.prefab");
            bindingsComp.prefabTrash = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/City Adventure/Prefabs/CityProps/Trash.prefab")
                ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Food_T/banana-peel.prefab");
            bindingsComp.prefabSyringe = BuildMeshySpawnPrefab("PF_Meshy_Syringe", "Assets/_Game/Art/Models/Meshy/05_PropsAndGoods/22a_Prop_Syringe.fbx",
                CreateMat("Mat_Meshy_Syringe", new Color(0.94f, 0.42f, 0.42f), enableOutline: true))
                ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/PolygonIcons/Prefabs/SM_Icon_Syringe_01.prefab");
            bindingsComp.prefabMegaphone = BuildMeshySpawnPrefab("PF_Meshy_Megaphone", "Assets/_Game/Art/Models/Meshy/05_PropsAndGoods/22b_Prop_Megaphone.fbx",
                CreateMat("Mat_Meshy_Megaphone", new Color(0.97f, 0.80f, 0.26f), enableOutline: true))
                ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/PolygonIcons/Prefabs/SM_Icon_Megaphone_01.prefab");
            bindingsComp.prefabBroom = BuildMeshySpawnPrefab("PF_Meshy_Broom", "Assets/_Game/Art/Models/Meshy/05_PropsAndGoods/22c_Prop_Broom.fbx",
                CreateMat("Mat_Meshy_Broom", new Color(0.76f, 0.54f, 0.28f), enableOutline: true))
                ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Tools_T/broom.prefab");
            // Also bake Textured Raccoon (Quadruped Rig + Walk animation + 256px Albedo), Sweater, Hats, and Harvester Reel prefabs
            bindingsComp.prefabRaccoon = BuildMeshyAnimalPrefab("PF_Meshy_Raccoon", "Assets/_Game/Art/Models/Meshy/02_Animals/07_Raccoon.fbx",
                CreateTexturedMeshyMat("Mat_Meshy_Raccoon", "Assets/_Game/Art/Models/Meshy/02_Animals/07_Raccoon_Albedo.png", 0.009f, 0.12f, enableRim: true),
                "raccoon", matBlobShadow, 180f);
            BindRaccoonAnimator(bindingsComp.prefabRaccoon);
            BuildMeshySpawnPrefab("PF_Meshy_Sweater", "Assets/_Game/Art/Models/Meshy/05_PropsAndGoods/21b_Good_Sweater.fbx",
                CreateMat("Mat_Meshy_Sweater", new Color(0.54f, 0.72f, 0.88f), enableOutline: true, outlineWidth: 0.010f));

            // Bake static preview animals inside the 3 pens + PreviewRaccoon (1.85m) + PreviewHelpersAndShoppers near shop (auto-hidden at runtime!)
            BuildPreviewPenAnimals(pensRoot.transform, bindingsComp.prefabCow, bindingsComp.prefabSheep, bindingsComp.prefabChicken);
            if (bindingsComp.prefabRaccoon != null)
            {
                var racPrevRoot = new GameObject("PreviewRaccoon");
                racPrevRoot.transform.SetParent(shopRoot.transform, false);
                SpawnPreviewAnimal(racPrevRoot.transform, "PreviewRaccoon_0", bindingsComp.prefabRaccoon,
                    new Vector3(-3.9f, 0.04f, -24.6f), 1.85f, 155f);
            }
            var npcPrevRoot = new GameObject("PreviewHelpersAndShoppers");
            npcPrevRoot.transform.SetParent(shopRoot.transform, false);
            // Cashier standing behind the northeast open-left straight counter!
            if (bindingsComp.prefabFarmer != null)
                SpawnPreviewAnimal(npcPrevRoot.transform, "PreviewHelper_Cashier", bindingsComp.prefabFarmer, new Vector3(5.2f, 0.04f, -21.5f), 1.40f, 180f);
            // 4 queued shoppers neatly lined up inside the red-rope stanchion queue!
            if (bindingsComp.prefabShopperWoman != null)
                SpawnPreviewAnimal(npcPrevRoot.transform, "PreviewShopper_Q1", bindingsComp.prefabShopperWoman, new Vector3(5.2f, 0.04f, -23.7f), 1.35f, 0f);
            if (bindingsComp.prefabShopperBoy != null)
                SpawnPreviewAnimal(npcPrevRoot.transform, "PreviewShopper_Q2", bindingsComp.prefabShopperBoy, new Vector3(5.2f, 0.04f, -24.8f), 1.35f, 0f);
            if (bindingsComp.prefabShopperGirl != null)
                SpawnPreviewAnimal(npcPrevRoot.transform, "PreviewShopper_Q3", bindingsComp.prefabShopperGirl, new Vector3(5.2f, 0.04f, -25.9f), 1.35f, 0f);
            if (bindingsComp.prefabShopperWoman != null)
                SpawnPreviewAnimal(npcPrevRoot.transform, "PreviewShopper_Q4", bindingsComp.prefabShopperWoman, new Vector3(3.2f, 0.04f, -26.2f), 1.35f, 90f);
            if (bindingsComp.prefabHelperVet != null)
                SpawnPreviewAnimal(npcPrevRoot.transform, "PreviewHelper_Vet", bindingsComp.prefabHelperVet, new Vector3(3.4f, 0.04f, 12.2f), 1.42f, -90f);

            var gameMgr = mgrGo.AddComponent<RanchGameManager>();
            gameMgr.SetBindings(bindingsComp);
            playerRoot.AddComponent<StreetShoutFeedback>().Configure(gameMgr);
            mgrGo.AddComponent<RanchUIManager>();
            BuildEditorLogicAnchors(bindingsComp);
            var gizmoDrawer = mgrGo.AddComponent<PlanDLogicGizmosDrawer>();
            gizmoDrawer.bindings = bindingsComp;

            // Run full WebGL/Mobile Render Optimization (URP RenderObjects Outlines + Shadow Caster Pruning + Static Mesh Combine + Tris Profiling)
            CozyRenderOptimizer.RunFullSceneOptimization();

            // Keep dynamic expandable pen fences ShadowCastingMode.Off and persist LV.1 ground SDF bounds
            foreach (var rRig in UnityEngine.Object.FindObjectsOfType<AnimalPenExpansionRig>(true))
            {
                if (rRig.lv1FenceGroup != null)
                    foreach (var mr in rRig.lv1FenceGroup.GetComponentsInChildren<Renderer>(true)) mr.shadowCastingMode = ShadowCastingMode.Off;
                if (rRig.lv2FenceGroup != null)
                    foreach (var mr in rRig.lv2FenceGroup.GetComponentsInChildren<Renderer>(true)) mr.shadowCastingMode = ShadowCastingMode.Off;
                if (rRig.lv3FenceGroup != null)
                    foreach (var mr in rRig.lv3FenceGroup.GetComponentsInChildren<Renderer>(true)) mr.shadowCastingMode = ShadowCastingMode.Off;
                rRig.ApplyLevel(1, false);
            }

            ApplyCropPresentation();
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);

            var buildScenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            EditorBuildSettings.scenes = buildScenes.ToArray();

            Selection.activeGameObject = playerRoot;
            Debug.Log($"[CozyMow] Stage 1 Full V9.0 Playable 3D Scene built and saved to {ScenePath}!");
        }

        /// <summary>
        /// Batchmode entry point: builds Stage 1 3D scene and renders 3 visual inspection screenshots.
        /// </summary>
        public static void BuildAndCaptureBatch()
        {
            var ssot = EconomySSOT.LoadFromResources();
            if (ssot == null || ssot.time_and_progression == null || ssot.time_and_progression.stage2_gate == null)
            {
                throw new Exception("[CozyMow] Failed to parse Resources/economy_v9.json!");
            }
            Debug.Log($"[CozyMow] SSOT VERIFIED: version={ssot.meta.version}, gate={ssot.time_and_progression.stage2_gate.min_net_per_min}G/min net, " +
                $"stars={ssot.time_and_progression.ranch_stars.Length}, shopCaps={ssot.shop_and_events.shop_capacity_levels.max_lv}, " +
                $"healSec={ssot.pens.heal_duration_sec}, wholesaleTargeted={ssot.wholesale_and_diamonds.targeted_orders.enabled}");

            BuildStage1ArtScene();
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Docs", "Design", "Stage1_3D_Previews"));
            Directory.CreateDirectory(outDir);

            // 1. Full 9:16 Portrait Oblique Overview (50-deg pitch!) covering entire 36m x 64m Plan D Map
            SetUrpShadowDistance(170f);
            CaptureView(Path.Combine(outDir, "01_overview_portrait.png"), 720, 1280,
                new Vector3(0f, 88f, -72.5f), new Vector3(0f, 0f, 1.5f), 31f);
            CaptureView(Path.Combine(outDir, "01_overview_portrait.png"), 720, 1280,
                new Vector3(0f, 88f, -72.5f), new Vector3(0f, 0f, 1.5f), 31f);
            SetUrpShadowDistance(100f);

            // 2. Pens & Grass Field Close-Up (50-deg oblique framing Chicken/Sheep/Cow pens + Pickup + 4 Grass Plots + CenterPad)
            CaptureView(Path.Combine(outDir, "02_gameplay_view.png"), 900, 1200,
                new Vector3(-4.5f, 34.0f, -29.5f),
                new Vector3(-4.5f, 0.4f, -1.0f), 34f);

            // 3. West Pens + Feeding Lane + NE Red Barn + NE Windmill + Apple Orchard + Haystacks
            CaptureView(Path.Combine(outDir, "03_pens_and_mountains.png"), 900, 1200,
                PxToWorld(720f, 440f, 0f) + new Vector3(0f, 32.0f, -26.0f),
                PxToWorld(720f, 380f, 0.8f), 30f);

            // 4. Green Buffer Belt + Retail Shop + Blue Wholesale Garage + Street + Upright Streetlamps
            CaptureView(Path.Combine(outDir, "04_shop_and_street.png"), 900, 1200,
                PxToWorld(720f, 2140f, 0f) + new Vector3(0f, 30.0f, -25.2f),
                PxToWorld(720f, 2120f, 0.5f), 30f);

            // 5. Classic 45-deg Isometric Telephoto View
            CaptureView(Path.Combine(outDir, "05_isometric_45deg.png"), 900, 1200,
                PxToWorld(640f, 1300f, 0f) + new Vector3(-24f, 28f, -24f),
                PxToWorld(680f, 1300f, 0.5f), 32f);

            // 6. iPhone 16 Pro (1206x2622) Medium-Tier Live Gameplay Reference Shot
            float aspect16Pro = 1206f / 2622f;
            float dist16Pro = (14.5f * 0.5f) / (Mathf.Tan(18f * Mathf.Deg2Rad) * aspect16Pro);
            float pitch16Pro = 49f * Mathf.Deg2Rad;
            Vector3 medOffset = new Vector3(0f, dist16Pro * Mathf.Sin(pitch16Pro), -dist16Pro * Mathf.Cos(pitch16Pro));

            Vector3 focus16Pro = PxToWorld(635f, 1460f, 0f) + new Vector3(0f, 0f, 0.8f);
            CaptureView(Path.Combine(outDir, "06_iphone16pro_medium_view.png"), 1206, 2622,
                focus16Pro + medOffset, focus16Pro + new Vector3(0f, 0.4f, 0f), 36f);

            // 7. iPhone 16 Pro Zone 1: West Pens + 2 Chicken Coops + Feeder Truck + Loading Bay
            Vector3 z1Focus = PxToWorld(480f, 820f, 0f);
            CaptureView(Path.Combine(outDir, "07_zone1_pens_iphone16pro.png"), 1206, 2622,
                z1Focus + medOffset, z1Focus + new Vector3(0f, 0.4f, 0f), 36f);

            // 8. iPhone 16 Pro Zone 2: East Workshops (Bakery->Loom->Cheese) + Open Houses + NE Garage
            Vector3 z2Focus = PxToWorld(1060f, 1080f, 0f);
            CaptureView(Path.Combine(outDir, "08_zone2_grass_garage_baler_iphone16pro.png"), 1206, 2622,
                z2Focus + medOffset, z2Focus + new Vector3(0f, 0.4f, 0f), 36f);

            // 9. iPhone 16 Pro Zone 3: Green Buffer Belt + Stepped Shelves + Open-Left Counter + Blue Wholesale Garage
            Vector3 z3Focus = PxToWorld(820f, 2120f, 0f);
            CaptureView(Path.Combine(outDir, "09_zone3_shop_truck_street_iphone16pro.png"), 1206, 2622,
                z3Focus + medOffset, z3Focus + new Vector3(0f, 0.4f, 0f), 36f);

            // 10. Dedicated Supermarket Interior Close-Up (Produce Wall Crates + Vertical Wood Planks + Stepped Shelves + Open-Left Counter + Red Rope Queue)
            CaptureView(Path.Combine(outDir, "10_supermarket_closeup.png"), 1280, 960,
                PxToWorld(600f, 2090f, 0f) + new Vector3(0f, 18.5f, -15.5f),
                PxToWorld(600f, 2070f, 0.5f), 32f);

            // 11. Dedicated East Workshops Working Close-Up (D05_WorkshopShell x3 + D01/D02/D03 + Pallets)
            var anims = UnityEngine.Object.FindObjectsOfType<WorkshopMachineAnimator>(true);
            for (int a = 0; a < anims.Length; a++) anims[a].SetWorking(true);
            CaptureView(Path.Combine(outDir, "11_workshops_working_closeup.png"), 1280, 960,
                PxToWorld(1140f, 920f, 0f) + new Vector3(-14f, 18.5f, -14.5f),
                PxToWorld(1160f, 910f, 0.8f), 32f);
            for (int a = 0; a < anims.Length; a++) anims[a].SetWorking(false);

            LogSceneRenderStats();
            CozyFrameBudgetProfiler.DumpFrameBill();

            // 12. Full-Map Logic & Colliders Gizmos Verification Capture (Red Colliders + Yellow P01-P15 + Orange O01-O03 + Cyan/Blue Spawns & Truck L-Route)
            CaptureLogicGizmosOverview(Path.Combine(outDir, "12_gizmos_logic_overview.png"));
            Debug.Log($"[CozyMow] Verified V9.0 SSOT + built playable Stage1_Ranch.scene + captured previews & Gizmos verification map into {outDir}");
        }

        private static void BuildStylizedMountainRange(Transform parent, Material richHillMat, Material cloudMat, Material sunnyHillMat)
        {
            // Cheerful soft warm yellow-green Low-Poly rolling hills (#A6D86E / #8BC34A) replacing dark gray pointed peaks!
            Vector4[] frontHills =
            {
                new Vector4(-22f, 36f, 28f, 2.8f),
                new Vector4( -2f, 38f, 32f, 3.3f),
                new Vector4( 20f, 37f, 28f, 3.0f),
                new Vector4( 36f, 40f, 24f, 3.4f),
                new Vector4(-36f, 40f, 24f, 3.2f)
            };
            for (int i = 0; i < frontHills.Length; i++)
            {
                var h = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                h.name = $"SunnyHillFront_{i}";
                h.transform.SetParent(parent, false);
                h.transform.position = new Vector3(frontHills[i].x, -frontHills[i].w * 0.52f, frontHills[i].y);
                h.transform.localScale = new Vector3(frontHills[i].z, frontHills[i].w * 1.9f, frontHills[i].z * 0.52f);
                h.GetComponent<MeshRenderer>().sharedMaterial = i % 2 == 0 ? sunnyHillMat : richHillMat;
                h.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                UnityEngine.Object.DestroyImmediate(h.GetComponent<Collider>());
            }

            Vector4[] backHills =
            {
                new Vector4(-28f, 49f, 36f, 5.2f),
                new Vector4(  0f, 52f, 42f, 6.0f),
                new Vector4( 26f, 49f, 36f, 5.4f)
            };
            for (int i = 0; i < backHills.Length; i++)
            {
                var h = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                h.name = $"SunnyHillBack_{i}";
                h.transform.SetParent(parent, false);
                h.transform.position = new Vector3(backHills[i].x, -backHills[i].w * 0.38f, backHills[i].y);
                h.transform.localScale = new Vector3(backHills[i].z, backHills[i].w * 1.8f, backHills[i].z * 0.48f);
                h.GetComponent<MeshRenderer>().sharedMaterial = i == 1 ? sunnyHillMat : richHillMat;
                h.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                UnityEngine.Object.DestroyImmediate(h.GetComponent<Collider>());
            }

            // 3 Fluffy Low-Poly White Clouds floating peacefully over the sunny northern hillside (matching Reference!)
            Vector3[] cloudCenters = { new Vector3(-7.5f, 3.4f, 34.5f), new Vector3(5.2f, 3.8f, 35.8f), new Vector3(13.5f, 3.2f, 39.2f) };
            for (int c = 0; c < cloudCenters.Length; c++)
            {
                var cl = new GameObject($"LowPolyCloud_{c}");
                cl.transform.SetParent(parent, false);
                cl.transform.position = cloudCenters[c];
                Vector3[] puffPos = { new Vector3(-0.95f, 0f, 0f), new Vector3(0f, 0.35f, 0.1f), new Vector3(0.95f, 0.05f, -0.05f) };
                Vector3[] puffScl = { new Vector3(1.55f, 0.85f, 1.15f), new Vector3(1.95f, 1.15f, 1.35f), new Vector3(1.45f, 0.80f, 1.10f) };
                for (int p = 0; p < 3; p++)
                {
                    var pf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    pf.name = $"Puff_{p}";
                    pf.transform.SetParent(cl.transform, false);
                    pf.transform.localPosition = puffPos[p];
                    pf.transform.localScale = puffScl[p];
                    var mr = pf.GetComponent<MeshRenderer>();
                    mr.sharedMaterial = cloudMat;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    UnityEngine.Object.DestroyImmediate(pf.GetComponent<Collider>());
                }
            }
        }

        private static Mesh LoadOrCreatePeakMeshAsset()
        {
            const string meshPath = "Assets/_Game/Art/Models/Environment/StylizedAlpinePeak.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing != null) return existing;
            Directory.CreateDirectory(Path.GetDirectoryName(meshPath));
            Mesh m = BuildLowPolyPeakMesh();
            AssetDatabase.CreateAsset(m, meshPath);
            AssetDatabase.SaveAssets();
            return m;
        }

        private static Mesh BuildLowPolyPeakMesh()
        {
            var mesh = new Mesh { name = "StylizedAlpinePeak" };
            const int sides = 6;
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            Vector3 apex = new Vector3(0f, 1f, 0f);
            float[] radii = { 0.52f, 0.44f, 0.56f, 0.46f, 0.50f, 0.48f };

            for (int i = 0; i < sides; i++)
            {
                float a0 = (i / (float)sides) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * radii[i], 0f, Mathf.Sin(a0) * radii[i]);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * radii[(i + 1) % sides], 0f, Mathf.Sin(a1) * radii[(i + 1) % sides]);
                Vector3 n = Vector3.Cross(p1 - apex, p0 - apex).normalized;

                int idx = verts.Count;
                verts.Add(apex); verts.Add(p1); verts.Add(p0);
                norms.Add(n); norms.Add(n); norms.Add(n);
                uvs.Add(new Vector2(0.5f, 1f)); uvs.Add(new Vector2(1f, 0f)); uvs.Add(new Vector2(0f, 0f));
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
            }
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void CaptureView(string filePath, int width, int height, Vector3 camPos, Vector3 lookTarget, float fov)
        {
            var tempCamGo = new GameObject("TempPreviewCam");
            var cam = tempCamGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.710f, 0.878f, 1.0f);
            cam.fieldOfView = fov;
            cam.allowMSAA = true;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 280f;
            var camData = tempCamGo.GetComponent<UniversalAdditionalCameraData>() ?? tempCamGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            tempCamGo.transform.position = camPos;
            tempCamGo.transform.LookAt(lookTarget);

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;
            var ranchGrass = UnityEngine.Object.FindObjectOfType<RanchGrassSystem>();
            if (ranchGrass != null) ranchGrass.DrawAllBatches(cam);
            var legacyGrass = UnityEngine.Object.FindObjectOfType<GrassInstancedRenderer>();
            if (legacyGrass != null) legacyGrass.DrawAllBatches(cam);
            cam.Render();

            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(filePath, tex.EncodeToPNG());

            RenderTexture.active = prev;
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(tempCamGo);
        }

        public static void ApplyCrispCozyDaylightPolishInCurrentScene()
        {
            EnforceEnvironmentTextures512Astc();

            // 1. Gradient Trilight Ambient (#CFE8FF / #FFF4DE / #B8CA8C, Intensity 1.15)
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor     = new Color(0.812f, 0.910f, 1.000f) * 1.15f;
            RenderSettings.ambientEquatorColor = new Color(1.000f, 0.957f, 0.871f) * 1.15f;
            RenderSettings.ambientGroundColor  = new Color(0.722f, 0.792f, 0.549f) * 1.15f;
            RenderSettings.ambientIntensity    = 1.15f;

            // 2. Main SunLight translucent shadow strength
            var lights = UnityEngine.Object.FindObjectsOfType<Light>();
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional)
                {
                    lights[i].shadows = LightShadows.Soft;
                    lights[i].shadowStrength = 0.34f;
                    EditorUtility.SetDirty(lights[i]);
                }
            }

            // 3. Update URP Asset Soft Shadows + Depth/Normal Bias
            var urp = GraphicsSettings.currentRenderPipeline ?? GraphicsSettings.defaultRenderPipeline;
            if (urp != null)
            {
                var so = new SerializedObject(urp);
                var spSoft = so.FindProperty("m_SoftShadowsSupported"); if (spSoft != null) spSoft.boolValue = true;
                var spRes  = so.FindProperty("m_MainLightShadowmapResolution"); if (spRes != null) spRes.intValue = 1024;
                var spC    = so.FindProperty("m_ShadowCascadeCount"); if (spC != null) spC.intValue = 1;
                var spDB   = so.FindProperty("m_ShadowDepthBias"); if (spDB != null) spDB.floatValue = 1.15f;
                var spNB   = so.FindProperty("m_ShadowNormalBias"); if (spNB != null) spNB.floatValue = 1.35f;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(urp);
            }

            // 4. Update RanchTerrainBlend material
            var terrainMat = AssetDatabase.LoadAssetAtPath<Material>(ArtMatRoot + "/Mat_S1_RanchTerrainBlend.mat");
            if (terrainMat != null)
            {
                if (terrainMat.HasProperty("_DetailTiling")) terrainMat.SetVector("_DetailTiling", new Vector4(20f, 35.56f, 0f, 0f));
                if (terrainMat.HasProperty("_DetailStrength")) terrainMat.SetFloat("_DetailStrength", 0.50f);
                if (terrainMat.HasProperty("_ShadowColor")) terrainMat.SetColor("_ShadowColor", new Color(0.518f, 0.659f, 0.769f, 1f));
                if (terrainMat.HasProperty("_TerrainShadowStrength")) terrainMat.SetFloat("_TerrainShadowStrength", 0.32f);
                EditorUtility.SetDirty(terrainMat);
            }

            // 5. Update all CozyLowPolyToon materials to airy lavender-blue (#9EA6C8) + ultra-light 9% 0..0.25m Contact AO
            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { ArtMatRoot });
            int updated = 0;
            for (int i = 0; i < matGuids.Length; i++)
            {
                string mp = AssetDatabase.GUIDToAssetPath(matGuids[i]);
                var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
                if (m == null || m.shader == null || m.shader.name != "CozyMow/CozyLowPolyToon") continue;
                bool isFlatGround = m.name.Contains("MeadowBase") || m.name.Contains("StonePath") || m.name.Contains("ShopFloor");
                bool isHill = m.name.Contains("HillSunny");
                if (m.HasProperty("_ShadowColor")) m.SetColor("_ShadowColor", new Color(0.620f, 0.651f, 0.784f, 1f));
                if (m.HasProperty("_ShadowThreshold")) m.SetFloat("_ShadowThreshold", 0.48f);
                if (m.HasProperty("_ShadowSmoothness")) m.SetFloat("_ShadowSmoothness", 0.16f);
                if (m.HasProperty("_ContactAOStrength")) m.SetFloat("_ContactAOStrength", isFlatGround ? 0f : (isHill ? 0.18f : 0.09f));
                if (m.HasProperty("_ContactAOHeight")) m.SetFloat("_ContactAOHeight", isHill ? 2.8f : 0.25f);
                EditorUtility.SetDirty(m);
                updated++;
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            // 6. Capture updated verification previews
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Docs", "Design", "Stage1_3D_Previews"));
            Directory.CreateDirectory(outDir);
            SetUrpShadowDistance(170f);
            CaptureView(Path.Combine(outDir, "01_overview_portrait.png"), 720, 1280, new Vector3(0f, 88f, -72.5f), new Vector3(0f, 0f, 1.5f), 31f);
            SetUrpShadowDistance(100f);
            CaptureView(Path.Combine(outDir, "02_gameplay_view.png"), 900, 1200, new Vector3(-4.5f, 34.0f, -29.5f), new Vector3(-4.5f, 0.4f, -1.0f), 34f);
            Debug.Log($"[CozyMow] Applied Crisp Cozy Daylight Polish to {updated} toon materials + Terrain + Trilight + URP Shadow Bias & captured previews!");
        }

        public static void SetupEditorLogicAnchorsInCurrentScene()
        {
            var bindings = UnityEngine.Object.FindObjectOfType<RanchSceneBindings>();
            if (bindings == null)
            {
                Debug.LogWarning("[CozyMow] No RanchSceneBindings found in current scene!");
                return;
            }
            BuildEditorLogicAnchors(bindings);
            var gizmo = bindings.GetComponent<PlanDLogicGizmosDrawer>() ?? bindings.gameObject.AddComponent<PlanDLogicGizmosDrawer>();
            gizmo.bindings = bindings;
            EditorUtility.SetDirty(bindings);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = GameObject.Find("14_Logic_Anchors_And_Bounds");
            Debug.Log("[CozyMow] Generated 14_Logic_Anchors_And_Bounds and wired all Editor-editable anchors into RanchSceneBindings!");
        }

        private static void BuildEditorLogicAnchors(RanchSceneBindings bindings)
        {
            var oldRoot = GameObject.Find("14_Logic_Anchors_And_Bounds");
            if (oldRoot != null) UnityEngine.Object.DestroyImmediate(oldRoot);

            var root = new GameObject("14_Logic_Anchors_And_Bounds");

            Transform MakePt(Transform parent, string name, Vector3 pos)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.transform.position = pos;
                return go.transform;
            }

            BoxCollider MakeTriggerZone(Transform parent, string name, Vector3 center, Vector3 size)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.transform.position = center;
                var bc = go.AddComponent<BoxCollider>();
                bc.isTrigger = true;
                bc.size = size;
                return bc;
            }

            // 1. Trigger Zones (Playable bounds, Grass Field mower zone, Shop interior zone)
            var zonesRoot = MakePt(root.transform, "01_Zones", Vector3.zero);
            bindings.playableAreaBounds = MakeTriggerZone(zonesRoot, "PlayableAreaBounds", new Vector3(0f, 1.0f, -0.2f), new Vector3(35.4f, 2.0f, 62.8f));
            bindings.grassFieldZone     = MakeTriggerZone(zonesRoot, "GrassFieldZone",     new Vector3(-0.2f, 1.0f, -10.8f), new Vector3(27.6f, 2.0f, 14.0f));
            bindings.shopInteriorZone   = MakeTriggerZone(zonesRoot, "ShopInteriorZone",   new Vector3(-3.6f, 1.0f, -24.2f), new Vector3(22.6f, 2.0f, 7.0f));

            // 2. Core Single Spawns
            var spawnsRoot = MakePt(root.transform, "02_CoreSpawns", Vector3.zero);
            bindings.spPlayer        = MakePt(spawnsRoot, "SP_Player",       new Vector3(-1.8f, 0.04f, -1.8f));
            bindings.portalStage2    = MakePt(spawnsRoot, "Portal_Stage2",   new Vector3(15.5f, 0.04f, 30.7f));
            bindings.parkedMowerHome = MakePt(spawnsRoot, "ParkedMowerHome", new Vector3(11.9f, 0.04f, -9.5f));

            // 3. Animal Pens (Centers, Troughs, 11.0x3.2m Safe Roam Boxes)
            var pensRoot = MakePt(root.transform, "03_Pens", Vector3.zero);
            string[] penNames = { "Cow", "Sheep", "Chicken" };
            float[] penZs = { 19.2f, 12.2f, 5.1f };
            bindings.penCenters = new Transform[3];
            bindings.penTroughs = new Transform[3];
            bindings.penSafeBounds = new BoxCollider[3];
            for (int i = 0; i < 3; i++)
            {
                bindings.penCenters[i]    = MakePt(pensRoot, $"SP_{penNames[i]}",         new Vector3(-7.6f, 0.04f, penZs[i]));
                bindings.penTroughs[i]    = MakePt(pensRoot, $"Trough_{penNames[i]}",     new Vector3(-1.1f, 0.04f, penZs[i]));
                bindings.penSafeBounds[i] = MakeTriggerZone(pensRoot, $"SafeBounds_{penNames[i]}", new Vector3(-7.6f, 0.5f, penZs[i]), new Vector3(11.0f, 1.0f, 3.2f));
            }

            // 4. 15 Interaction Pads (P01..P15)
            var padsRoot = MakePt(root.transform, "04_InteractionPads_P01_P15", Vector3.zero);
            string[] padNames =
            {
                "P01_CowSouthGate", "P02_SheepSouthGate", "P03_ChickenSouthGate",
                "P04_CowTrough", "P05_SheepTrough", "P06_ChickenTrough",
                "P07_PickupGrassBay", "P08_MeadowCenter", "P09_TractorGarage", "P10_RedBarnHR",
                "P11_BakeryPad", "P12_LoomPad", "P13_CheesePad",
                "P14_CashierPad", "P15_WholesaleTruckPad"
            };
            bindings.interactionPads = new Transform[15];
            for (int i = 0; i < 15; i++)
                bindings.interactionPads[i] = MakePt(padsRoot, padNames[i], PlanDLogicGizmosDrawer.InteractionPadsP01ToP15[i]);

            // 5. East Workshops & Output Pallets (O01..O03)
            var wsRoot = MakePt(root.transform, "05_Workshops_And_Pallets", Vector3.zero);
            bindings.workshopPositions = new[]
            {
                MakePt(wsRoot, "Workshop_Bakery", new Vector3(12.8f, 0.04f, 12.8f)),
                MakePt(wsRoot, "Workshop_Loom",   new Vector3(12.8f, 0.04f,  7.0f)),
                MakePt(wsRoot, "Workshop_Cheese", new Vector3(12.8f, 0.04f,  1.2f))
            };
            bindings.outputPallets = new[]
            {
                MakePt(wsRoot, "O01_BakeryPallet", new Vector3(8.8f, 0.04f, 14.2f)),
                MakePt(wsRoot, "O02_LoomPallet",   new Vector3(8.8f, 0.04f,  8.4f)),
                MakePt(wsRoot, "O03_CheesePallet", new Vector3(8.8f, 0.04f,  2.6f))
            };

            // 6. Shop Shelves (S01..S06), Cashier & Queue Slots
            var shopRoot = MakePt(root.transform, "06_Shop_Shelves_And_Queue", Vector3.zero);
            Vector3[] sCoords =
            {
                new Vector3(-11.4f, 0.04f, -23.4f), new Vector3(-6.4f, 0.04f, -23.4f), new Vector3(-1.4f, 0.04f, -23.4f),
                new Vector3(-11.4f, 0.04f, -25.8f), new Vector3(-6.4f, 0.04f, -25.8f), new Vector3(-1.4f, 0.04f, -25.8f)
            };
            bindings.shelfAnchors = new Transform[6];
            for (int i = 0; i < 6; i++)
                bindings.shelfAnchors[i] = MakePt(shopRoot, $"S0{i + 1}_Shelf", sCoords[i]);
            bindings.cashierPadAnchor  = bindings.interactionPads[13]; // P14_CashierPad
            bindings.shopSouthDoorExit = MakePt(shopRoot, "ShopSouthDoorExit", new Vector3(-3.6f, 0.04f, -28.6f));
            bindings.queueSlots = new[]
            {
                MakePt(shopRoot, "WP_Queue_0", new Vector3(5.2f, 0.04f, -23.7f)),
                MakePt(shopRoot, "WP_Queue_1", new Vector3(5.2f, 0.04f, -24.75f)),
                MakePt(shopRoot, "WP_Queue_2", new Vector3(5.2f, 0.04f, -25.8f)),
                MakePt(shopRoot, "WP_Queue_3", new Vector3(5.2f, 0.04f, -26.85f))
            };

            // 7. Street Spawns & Traffic Lanes
            var streetRoot = MakePt(root.transform, "07_Street_And_TrafficLanes", Vector3.zero);
            bindings.spCustLeft      = MakePt(streetRoot, "SP_Cust_L",       new Vector3(-16.5f, 0.04f, -28.6f));
            bindings.spCustRight     = MakePt(streetRoot, "SP_Cust_R",       new Vector3(  9.0f, 0.04f, -28.6f));
            bindings.streetLaneWalk  = MakePt(streetRoot, "Lane_Walk",       new Vector3(  0.0f, 0.04f, -28.6f));
            bindings.streetLaneBike  = MakePt(streetRoot, "Lane_Bike",       new Vector3(  0.0f, 0.04f, -29.1f));
            bindings.streetLaneTrike = MakePt(streetRoot, "Lane_Trike",      new Vector3(  0.0f, 0.04f, -29.8f));
            bindings.streetLaneCar   = MakePt(streetRoot, "Lane_Car",        new Vector3(  0.0f, 0.04f, -30.7f));

            // 8. Truck L-Route Waypoints
            var routeRoot = MakePt(root.transform, "08_Truck_L_Route", Vector3.zero);
            string[] wpNames = { "WP_0_Park", "WP_1_Load", "WP_2_Corner", "WP_3_ChickenTrough", "WP_4_SheepTrough", "WP_5_CowTrough" };
            bindings.truckLRouteWaypoints = new Transform[wpNames.Length];
            for (int i = 0; i < wpNames.Length; i++)
                bindings.truckLRouteWaypoints[i] = MakePt(routeRoot, wpNames[i], PlanDLogicGizmosDrawer.TruckLRouteWaypoints[i]);
        }

        private static void CaptureLogicGizmosOverview(string filePath)
        {
            var overlayRoot = new GameObject("TempGizmosOverlay");
            Shader unlit = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            Material MakeOverlayMat(Color col)
            {
                var m = new Material(unlit);
                m.color = col;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
                return m;
            }
            Material matRed    = MakeOverlayMat(new Color(1.0f, 0.14f, 0.14f, 1f));
            Material matYellow = MakeOverlayMat(new Color(1.0f, 0.92f, 0.12f, 1f));
            Material matOrange = MakeOverlayMat(new Color(1.0f, 0.50f, 0.08f, 1f));
            Material matCyan   = MakeOverlayMat(new Color(0.08f, 0.80f, 1.0f, 1f));

            void SpawnBar(Vector3 a, Vector3 b, float thick, Material m)
            {
                Vector3 d = b - a;
                float len = d.magnitude;
                if (len < 0.02f) return;
                var q = GameObject.CreatePrimitive(PrimitiveType.Cube);
                q.transform.SetParent(overlayRoot.transform, false);
                q.transform.position = (a + b) * 0.5f;
                q.transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
                q.transform.localScale = new Vector3(thick, 0.12f, len + thick * 0.5f);
                UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
                var mr = q.GetComponent<MeshRenderer>();
                mr.sharedMaterial = m;
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }

            void SpawnWireRect(Vector3 center, float w, float d, float y, float thick, Material m)
            {
                float hw = w * 0.5f, hd = d * 0.5f;
                Vector3 p0 = new Vector3(center.x - hw, y, center.z - hd);
                Vector3 p1 = new Vector3(center.x + hw, y, center.z - hd);
                Vector3 p2 = new Vector3(center.x + hw, y, center.z + hd);
                Vector3 p3 = new Vector3(center.x - hw, y, center.z + hd);
                SpawnBar(p0, p1, thick, m); SpawnBar(p1, p2, thick, m);
                SpawnBar(p2, p3, thick, m); SpawnBar(p3, p0, thick, m);
            }

            // 1. Red Static Collider Wireframes (projected clearly at Y=2.45m so buildings don't hide them!)
            var cols = UnityEngine.Object.FindObjectsOfType<BoxCollider>(false);
            for (int i = 0; i < cols.Length; i++)
            {
                var c = cols[i];
                if (!c.enabled) continue;
                string n = c.gameObject.name;
                if (n.Contains("MacroTerrainPlane") || n.Contains("OuterMeadowSkirt")) continue;
                Bounds b = c.bounds;
                SpawnWireRect(b.center, b.size.x, b.size.z, Mathf.Max(b.max.y + 0.15f, 1.35f), 0.16f, matRed);
            }

            // 2. Yellow Pads (P01-P15)
            for (int i = 0; i < PlanDLogicGizmosDrawer.InteractionPadsP01ToP15.Length; i++)
            {
                var p = PlanDLogicGizmosDrawer.InteractionPadsP01ToP15[i];
                var q = GameObject.CreatePrimitive(PrimitiveType.Cube);
                q.transform.SetParent(overlayRoot.transform, false);
                q.transform.position = new Vector3(p.x, 0.35f, p.z);
                q.transform.localScale = new Vector3(1.25f, 0.14f, 1.25f);
                UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
                q.GetComponent<MeshRenderer>().sharedMaterial = matYellow;
                q.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            // 3. Orange Pallets (O01-O03)
            for (int i = 0; i < PlanDLogicGizmosDrawer.OutputPalletsO01ToO03.Length; i++)
            {
                var p = PlanDLogicGizmosDrawer.OutputPalletsO01ToO03[i];
                var q = GameObject.CreatePrimitive(PrimitiveType.Cube);
                q.transform.SetParent(overlayRoot.transform, false);
                q.transform.position = new Vector3(p.x, 0.45f, p.z);
                q.transform.localScale = new Vector3(1.25f, 0.16f, 1.25f);
                UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
                q.GetComponent<MeshRenderer>().sharedMaterial = matOrange;
                q.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            // 4. Cyan/Blue Spawns, Safe 11.0x3.2m Pen Inner Bounds & Truck L-Route
            for (int i = 0; i < PlanDLogicGizmosDrawer.SpawnAndWaypoints.Length; i++)
            {
                var p = PlanDLogicGizmosDrawer.SpawnAndWaypoints[i];
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                s.transform.SetParent(overlayRoot.transform, false);
                s.transform.position = new Vector3(p.x, 1.10f, p.z);
                s.transform.localScale = Vector3.one * 0.95f;
                UnityEngine.Object.DestroyImmediate(s.GetComponent<Collider>());
                s.GetComponent<MeshRenderer>().sharedMaterial = matCyan;
                s.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            float[] penZs = { 19.2f, 12.2f, 5.1f };
            for (int i = 0; i < penZs.Length; i++)
                SpawnWireRect(new Vector3(-7.6f, 0f, penZs[i]), 11.0f, 3.2f, 0.65f, 0.12f, matCyan);

            var route = PlanDLogicGizmosDrawer.TruckLRouteWaypoints;
            for (int i = 0; i < route.Length - 1; i++)
                SpawnBar(new Vector3(route[i].x, 0.95f, route[i].z), new Vector3(route[i + 1].x, 0.95f, route[i + 1].z), 0.28f, matCyan);

            SetUrpShadowDistance(170f);
            CaptureView(filePath, 720, 1280, new Vector3(0f, 88f, -72.5f), new Vector3(0f, 0f, 1.5f), 31f);
            SetUrpShadowDistance(100f);

            UnityEngine.Object.DestroyImmediate(overlayRoot);
            UnityEngine.Object.DestroyImmediate(matRed);
            UnityEngine.Object.DestroyImmediate(matYellow);
            UnityEngine.Object.DestroyImmediate(matOrange);
            UnityEngine.Object.DestroyImmediate(matCyan);
        }

        private static Transform BuildPenPipeline(
            Transform parent, string key, float centerYpx, Material penGrassMat,
            int machineType, string processorLabel, string penLabel,
            Material matWoodWarm, Material matWoodDark, Material matLoomBlue, Material matCream, Material matBrickOven, Material matMetalDark)
        {
            var root = new GameObject($"Pipeline_{key}");
            root.transform.SetParent(parent);

            Vector3 penCenter = PxToWorld(520f, centerYpx, 0.025f);
            CreateFlatBox(root.transform, $"PenFloor_{key}", penCenter, new Vector3(9.5f, 0.03f, 5.25f), penGrassMat, false);

            float leftX = penCenter.x - 4.75f, rightX = penCenter.x + 4.75f;
            float southZ = penCenter.z - 2.62f, northZ = penCenter.z + 2.62f;
            BuildFenceLine(root.transform, $"FenceNorth_{key}", new Vector3(leftX, 0f, northZ), new Vector3(rightX, 0f, northZ), 1.6f);
            BuildFenceLine(root.transform, $"FenceSouth_{key}", new Vector3(leftX, 0f, southZ), new Vector3(rightX, 0f, southZ), 1.6f);
            BuildFenceLine(root.transform, $"FenceEast_{key}", new Vector3(rightX, 0f, southZ), new Vector3(rightX, 0f, northZ), 1.6f);
            BuildFenceLine(root.transform, $"FenceWestN_{key}", new Vector3(leftX, 0f, penCenter.z + 0.85f), new Vector3(leftX, 0f, northZ), 1.5f);
            BuildFenceLine(root.transform, $"FenceWestS_{key}", new Vector3(leftX, 0f, southZ), new Vector3(leftX, 0f, penCenter.z - 0.85f), 1.5f);

            // Waist-high compact wooden trough (~0.86m tall) placed INSIDE pen NW corner so west doorway is 100% clear!
            Vector3 troughPos = new Vector3(leftX + 0.65f, 0.02f, penCenter.z + 1.55f);
            BuildWaistHighTrough(root.transform, $"Trough_{key}", troughPos, matWoodWarm, matWoodDark,
                CreateMat("Mat_S1_TroughHay", new Color(0.86f, 0.76f, 0.32f)));

            // Reference-faithful Compact Processing Machine (cx=790) + Output Drop Pallet (cx=848)
            Vector3 procPos = PxToWorld(790f, centerYpx, 0.02f);
            Transform procVisual = BuildProcessingMachine(root.transform, $"Processor_{key}", machineType, procPos,
                matWoodWarm, matWoodDark, matLoomBlue, matCream, matBrickOven, matMetalDark);
            var palletGo = PlacePrefabFit(root.transform, $"OutputPilePallet_{key}",
                "Assets/ThirdParty/Farm Life/Content/Prefabs/Props/Crate.prefab",
                PxToWorld(848f, centerYpx + 14f, 0.02f), 0.75f, 15f);
            AddFittedBoxCollider(palletGo, 0.85f, 1.0f);
            return procVisual;
        }

        private static Transform BuildProcessingMachine(
            Transform parent, string name, int machineType, Vector3 pos,
            Material matWoodWarm, Material matWoodDark, Material matLoomBlue, Material matCream, Material matBrickOven, Material matMetalDark)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var procCol = root.AddComponent<BoxCollider>();
            procCol.center = new Vector3(0f, 0.9f, 0f);
            procCol.size = new Vector3(1.45f, 1.8f, 1.25f);

            // Multi-block creamy pastel materials (strictly 2-3+ distinct color blocks per machine, graded 0.014 outline!)
            Material matCheeseGold = CreateMat("Mat_S1_CheeseGold", new Color(0.955f, 0.765f, 0.315f), enableOutline: true, outlineWidth: 0.013f);     // Butter gold
            Material matLoomBlueSoft = CreateMat("Mat_S1_LoomBlueBright", new Color(0.373f, 0.659f, 0.827f), enableOutline: true, outlineWidth: 0.014f); // #5FA8D3 sky blue
            Material matClothCream = CreateMat("Mat_S1_ClothCream", new Color(1.0f, 0.965f, 0.890f), enableOutline: true, outlineWidth: 0.012f);       // #FFF6E3
            Material matOvenBrick = CreateMat("Mat_S1_OvenBrick", new Color(0.875f, 0.478f, 0.306f), enableOutline: true, outlineWidth: 0.014f);       // #DF7A4E warm terracotta
            Material matOvenMouth = CreateMat("Mat_S1_OvenMouth", new Color(0.243f, 0.227f, 0.216f), enableOutline: false);                             // #3E3A37
            Material matPedestalWood = CreateMat("Mat_S1_MachinePedestalWood", new Color(0.675f, 0.490f, 0.310f), enableOutline: true, outlineWidth: 0.010f, outlineZBias: 0.07f);
            Material matPedestalStone = CreateMat("Mat_S1_MachineBaseCream", new Color(0.935f, 0.895f, 0.815f), enableOutline: true, outlineWidth: 0.008f, outlineZBias: 0.06f);
            Material matBlob = CreateOrLoadBlobShadowMat();

            // 0.10m thick rounded wood-edged stone pedestal + subtle ground contact shadow (replaces flat white slab!)
            AttachBlobShadow(root.transform, matBlob, 2.02f, 1.82f, 0.014f);
            CreateLocalBox(root.transform, "MachinePedestalWoodRim", new Vector3(0f, 0.052f, 0f), new Vector3(1.74f, 0.104f, 1.54f), matPedestalWood);
            // Soft rounded wooden corner pegs so the pedestal reads like a handcrafted chamfered platform
            float cx = 0.84f, cz = 0.74f;
            CreateLocalCyl(root.transform, "PedCornerNW", new Vector3(-cx, 0.052f, cz), new Vector3(0.22f, 0.052f, 0.22f), matPedestalWood);
            CreateLocalCyl(root.transform, "PedCornerNE", new Vector3(cx, 0.052f, cz), new Vector3(0.22f, 0.052f, 0.22f), matPedestalWood);
            CreateLocalCyl(root.transform, "PedCornerSW", new Vector3(-cx, 0.052f, -cz), new Vector3(0.22f, 0.052f, 0.22f), matPedestalWood);
            CreateLocalCyl(root.transform, "PedCornerSE", new Vector3(cx, 0.052f, -cz), new Vector3(0.22f, 0.052f, 0.22f), matPedestalWood);
            CreateLocalBox(root.transform, "MachinePedestalStoneDeck", new Vector3(0f, 0.062f, 0f), new Vector3(1.56f, 0.112f, 1.36f), matPedestalStone);

            if (machineType == 0)
            {
                // 奶酪坊: 带 Albedo 贴图 Meshy 原模 (_BaseColor = #FFFFFF, Outline 0.014)
                Material matTexCheese = CreateTexturedMeshyMat("Mat_Meshy_CheesePress",
                    "Assets/_Game/Art/Models/Meshy/03_MachinesAndBuildings/08_CheesePress_Albedo.png", 0.014f, 0.08f);
                var meshyInst = PlacePrefabFit(root.transform, "MeshyCheesePress",
                    "Assets/_Game/Art/Models/Meshy/03_MachinesAndBuildings/08_CheesePress.fbx",
                    new Vector3(0f, 0.115f, 0f), 1.72f, 0f, localSpace: true);
                if (meshyInst != null) ApplyMaterialToRenderers(meshyInst, matTexCheese);
                return root.transform;
            }
            if (machineType == 1)
            {
                // 织布机: 带 Albedo 贴图 Meshy 原模 (_BaseColor = #FFFFFF, Outline 0.014)
                Material matTexLoom = CreateTexturedMeshyMat("Mat_Meshy_WeavingLoom",
                    "Assets/_Game/Art/Models/Meshy/03_MachinesAndBuildings/09_WeavingLoom_Albedo.png", 0.014f, 0.08f);
                var meshyInst = PlacePrefabFit(root.transform, "MeshyWeavingLoom",
                    "Assets/_Game/Art/Models/Meshy/03_MachinesAndBuildings/09_WeavingLoom.fbx",
                    new Vector3(0f, 0.115f, 0f), 1.78f, 0f, localSpace: true);
                if (meshyInst != null) ApplyMaterialToRenderers(meshyInst, matTexLoom);
                return root.transform;
            }
            {
                // 烘焙坊: 带 Albedo 贴图 Meshy 原模 (_BaseColor = #FFFFFF, Outline 0.014) + 烟囱白烟球
                Material matTexOven = CreateTexturedMeshyMat("Mat_Meshy_BakeryOven",
                    "Assets/_Game/Art/Models/Meshy/03_MachinesAndBuildings/10_BakeryOven_Albedo.png", 0.014f, 0.08f);
                var meshyInst = PlacePrefabFit(root.transform, "MeshyBakeryOven",
                    "Assets/_Game/Art/Models/Meshy/03_MachinesAndBuildings/10_BakeryOven.fbx",
                    new Vector3(0f, 0.115f, 0f), 1.78f, 0f, localSpace: true);
                if (meshyInst != null) ApplyMaterialToRenderers(meshyInst, matTexOven);
                // Cute rising low-poly white chimney smoke puffs
                Material matSmoke = CreateMat("Mat_S1_OvenSmoke", new Color(0.99f, 0.98f, 0.96f), enableOutline: true, outlineWidth: 0.010f, outlineZBias: 0.08f);
                var sp1 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sp1.name = "SmokePuff_1"; sp1.transform.SetParent(root.transform, false);
                sp1.transform.localPosition = new Vector3(0.02f, 2.08f, 0.05f); sp1.transform.localScale = Vector3.one * 0.24f;
                sp1.GetComponent<MeshRenderer>().sharedMaterial = matSmoke; UnityEngine.Object.DestroyImmediate(sp1.GetComponent<Collider>());
                var sp2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sp2.name = "SmokePuff_2"; sp2.transform.SetParent(root.transform, false);
                sp2.transform.localPosition = new Vector3(0.14f, 2.38f, 0.08f); sp2.transform.localScale = Vector3.one * 0.34f;
                sp2.GetComponent<MeshRenderer>().sharedMaterial = matSmoke; UnityEngine.Object.DestroyImmediate(sp2.GetComponent<Collider>());
                var sp3 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sp3.name = "SmokePuff_3"; sp3.transform.SetParent(root.transform, false);
                sp3.transform.localPosition = new Vector3(0.26f, 2.74f, 0.10f); sp3.transform.localScale = Vector3.one * 0.42f;
                sp3.GetComponent<MeshRenderer>().sharedMaterial = matSmoke; UnityEngine.Object.DestroyImmediate(sp3.GetComponent<Collider>());
                return root.transform;
            }
        }

        private static void BuildHayBalerMachine(Transform parent, Vector3 pos, Material matYellow, Material matRed, Material matDark)
        {
            var root = new GameObject("HayBaler_Machine");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            var balerCol = root.AddComponent<BoxCollider>();
            balerCol.center = new Vector3(0f, 0.8f, 0f);
            balerCol.size = new Vector3(1.55f, 1.6f, 1.85f);

            // Grounded 0.10m rounded wood-edged stone pedestal + Blob Shadow (unified with pen machines!)
            Material matPedWood = CreateMat("Mat_S1_MachinePedestalWood", new Color(0.675f, 0.490f, 0.310f), enableOutline: true, outlineWidth: 0.010f, outlineZBias: 0.07f);
            Material matPedStone = CreateMat("Mat_S1_MachineBaseCream", new Color(0.935f, 0.895f, 0.815f), enableOutline: true, outlineWidth: 0.008f, outlineZBias: 0.06f);
            Material matBalerOrange = CreateMat("Mat_S1_BalerOrange", new Color(0.910f, 0.560f, 0.255f), enableOutline: true, outlineWidth: 0.014f);
            Material matBlob = CreateOrLoadBlobShadowMat();

            AttachBlobShadow(root.transform, matBlob, 2.25f, 2.45f, 0.014f);
            CreateLocalBox(root.transform, "BalerPedestalWood", new Vector3(0f, 0.052f, 0f), new Vector3(1.92f, 0.104f, 2.15f), matPedWood);
            CreateLocalCyl(root.transform, "BalerCornerNW", new Vector3(-0.92f, 0.052f, 1.02f), new Vector3(0.22f, 0.052f, 0.22f), matPedWood);
            CreateLocalCyl(root.transform, "BalerCornerNE", new Vector3(0.92f, 0.052f, 1.02f), new Vector3(0.22f, 0.052f, 0.22f), matPedWood);
            CreateLocalCyl(root.transform, "BalerCornerSW", new Vector3(-0.92f, 0.052f, -1.02f), new Vector3(0.22f, 0.052f, 0.22f), matPedWood);
            CreateLocalCyl(root.transform, "BalerCornerSE", new Vector3(0.92f, 0.052f, -1.02f), new Vector3(0.22f, 0.052f, 0.22f), matPedWood);
            CreateLocalBox(root.transform, "BalerPedestalStone", new Vector3(0f, 0.062f, 0f), new Vector3(1.72f, 0.112f, 1.95f), matPedStone);

            Material matTexBaler = CreateTexturedMeshyMat("Mat_Meshy_HayBaler",
                "Assets/_Game/Art/Models/Meshy/03_MachinesAndBuildings/11_HayBaler_Albedo.png", 0.014f, 0.08f);
            var meshyBaler = PlacePrefabFit(root.transform, "MeshyHayBaler",
                "Assets/_Game/Art/Models/Meshy/03_MachinesAndBuildings/11_HayBaler.fbx",
                new Vector3(0f, 0.115f, 0f), 2.05f, 0f, localSpace: true);
            if (meshyBaler != null)
            {
                ApplyMaterialToRenderers(meshyBaler, matTexBaler);
                return;
            }

            CreateLocalBox(root.transform, "ChassisBody", new Vector3(0f, 0.72f, 0f), new Vector3(1.38f, 0.92f, 1.65f), matYellow);
            CreateLocalBox(root.transform, "TopHopper", new Vector3(0f, 1.24f, 0.15f), new Vector3(1.18f, 0.26f, 1.05f), matRed);
            CreateLocalBox(root.transform, "OutputChute", new Vector3(0f, 0.48f, -1.05f), new Vector3(0.88f, 0.14f, 0.65f), matDark);
            CreateLocalCyl(root.transform, "WheelL", new Vector3(-0.76f, 0.30f, -0.15f), new Vector3(0.56f, 0.12f, 0.56f), matDark, Quaternion.Euler(0f, 0f, 90f));
            CreateLocalCyl(root.transform, "WheelR", new Vector3(0.76f, 0.30f, -0.15f), new Vector3(0.56f, 0.12f, 0.56f), matDark, Quaternion.Euler(0f, 0f, 90f));
            PlacePrefabWithFallback(root.transform, "OutputHayCube",
                "Assets/ThirdParty/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Farm_T/hay-cube.prefab",
                "Assets/ThirdParty/Farm Life/Content/Prefabs/Crops/Hay_1.prefab",
                new Vector3(0f, 0.55f, -1.10f), 0.72f, 0f, localSpace: true);
        }

        private static void BuildStripedGarage(Transform parent, Vector3 pos, Material matCream, Material matOrange, Material matWhite, Material matDark)
        {
            var root = new GameObject("MowerGarage_Striped");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            CreateLocalBox(root.transform, "BackWall", new Vector3(0f, 0.95f, 0.95f), new Vector3(2.9f, 1.9f, 0.22f), matCream, keepCollider: true);
            CreateLocalBox(root.transform, "LeftWall", new Vector3(-1.34f, 0.95f, 0f), new Vector3(0.22f, 1.9f, 2.0f), matCream, keepCollider: true);
            CreateLocalBox(root.transform, "RightWall", new Vector3(1.34f, 0.95f, 0f), new Vector3(0.22f, 1.9f, 2.0f), matCream, keepCollider: true);
            CreateLocalBox(root.transform, "BayFloor", new Vector3(0f, 0.02f, 0f), new Vector3(2.5f, 0.04f, 1.9f), matDark);

            // 6 alternating orange & cream pitched roof stripes
            for (int i = 0; i < 6; i++)
            {
                float sx = -1.25f + i * 0.50f;
                Material m = (i % 2 == 0) ? matOrange : matWhite;
                var frontSlope = CreateLocalBox(root.transform, $"RoofF_{i}", new Vector3(sx, 2.12f, -0.52f), new Vector3(0.50f, 0.14f, 1.38f), m);
                frontSlope.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
                var backSlope = CreateLocalBox(root.transform, $"RoofB_{i}", new Vector3(sx, 2.12f, 0.52f), new Vector3(0.50f, 0.14f, 1.38f), m);
                backSlope.transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            }
        }

        private static void BuildStage2Arch(Transform parent, Vector3 pos, Material matWoodDark, Material matWoodWarm, Material matPadGold)
        {
            var root = new GameObject("Stage2_WoodenArch");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            CreateLocalBox(root.transform, "PostL", new Vector3(-1.65f, 1.35f, 0f), new Vector3(0.28f, 2.7f, 0.28f), matWoodDark, keepCollider: true);
            CreateLocalBox(root.transform, "PostR", new Vector3(1.65f, 1.35f, 0f), new Vector3(0.28f, 2.7f, 0.28f), matWoodDark, keepCollider: true);
            CreateLocalBox(root.transform, "TopBeam", new Vector3(0f, 2.65f, 0f), new Vector3(3.9f, 0.26f, 0.34f), matWoodDark);
            CreateLocalBox(root.transform, "SignBoard", new Vector3(0f, 2.30f, 0f), new Vector3(2.2f, 0.56f, 0.18f), matWoodWarm);
            CreateLocalCyl(root.transform, "PortalGlowPad", new Vector3(0f, 0.03f, 0f), new Vector3(2.6f, 0.02f, 1.6f), matPadGold);
        }

        private static GameObject BuildOpenWoodShelf(Transform parent, string name, Vector3 pos, Material matWoodWarm, Material matWoodDark, string productPrefabPath, GameObject masterShelfPrefab = null)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var shelfCol = root.AddComponent<BoxCollider>();
            shelfCol.center = new Vector3(0f, 0.8f, 0f);
            shelfCol.size = new Vector3(2.20f, 1.6f, 1.05f);

            // E04_ShopShelf: Reuse 1 master Meshy_Hero Prefab across all 6 shelves!
            if (masterShelfPrefab != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(masterShelfPrefab);
                if (inst == null) inst = UnityEngine.Object.Instantiate(masterShelfPrefab);
                inst.name = "ShelfWoodFrame";
                inst.transform.SetParent(root.transform, false);
                inst.transform.localPosition = Vector3.zero;
            }
            else
            {
                var frameGo = new GameObject("ShelfWoodFrame");
                frameGo.transform.SetParent(root.transform, false);
                var fmf = frameGo.AddComponent<MeshFilter>();
                var fmr = frameGo.AddComponent<MeshRenderer>();
                fmf.sharedMesh = GetOrBuildSharedShelfFrameMesh();
                fmr.sharedMaterials = new[] { matWoodDark, matWoodWarm };
            }

            // E04_ShopShelf.fbx (scaled 2.40m) exact measured plank top surfaces vs procedural fallback:
            // Meshy E04_ShopShelf planks sit at Y=0.362/0.856/1.406m, Z=-0.40/+0.01/+0.39m; PlacePrefabFit snaps bounds.min.y flush to tierY[t]!
            float[] tierY = masterShelfPrefab != null ? new[] { 0.365f, 0.860f, 1.410f } : new[] { 0.29f, 0.69f, 1.09f };
            float[] tierZ = masterShelfPrefab != null ? new[] { -0.40f, 0.01f, 0.39f } : new[] { -0.44f, -0.02f, 0.38f };
            for (int t = 0; t < tierY.Length; t++)
            {
                for (int c = -1; c <= 1; c++)
                {
                    var itemGo = PlacePrefabFit(root.transform, $"Item_{t}_{c + 1}", productPrefabPath,
                        new Vector3(c * 0.64f, tierY[t], tierZ[t]), 0.38f, (t * 25 + c * 15), localSpace: true);
                    if (itemGo != null)
                    {
                        var rends = itemGo.GetComponentsInChildren<Renderer>(true);
                        for (int r = 0; r < rends.Length; r++)
                        {
                            var ms = rends[r].sharedMaterials;
                            for (int m = 0; m < ms.Length; m++) if (ms[m] != null) ms[m].enableInstancing = true;
                        }
                    }
                }
            }
            return root;
        }

        private static Mesh GetOrBuildSharedShelfFrameMesh()
        {
            const string path = "Assets/_Game/Art/Models/Meshy/BakedMeshes/Mesh_SharedSteppedShelfFrame_V2.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var tmpCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh cubeMesh = tmpCube.GetComponent<MeshFilter>().sharedMesh;

            var darkParts = new CombineInstance[]
            {
                // Stepped staircase side cheeks & back riser
                new CombineInstance { mesh = cubeMesh, transform = Matrix4x4.TRS(new Vector3(-1.18f, 0.24f, -0.10f), Quaternion.identity, new Vector3(0.10f, 0.48f, 1.18f)) },
                new CombineInstance { mesh = cubeMesh, transform = Matrix4x4.TRS(new Vector3( 1.18f, 0.24f, -0.10f), Quaternion.identity, new Vector3(0.10f, 0.48f, 1.18f)) },
                new CombineInstance { mesh = cubeMesh, transform = Matrix4x4.TRS(new Vector3(-1.18f, 0.66f,  0.14f), Quaternion.identity, new Vector3(0.10f, 0.44f, 0.72f)) },
                new CombineInstance { mesh = cubeMesh, transform = Matrix4x4.TRS(new Vector3( 1.18f, 0.66f,  0.14f), Quaternion.identity, new Vector3(0.10f, 0.44f, 0.72f)) },
                new CombineInstance { mesh = cubeMesh, transform = Matrix4x4.TRS(new Vector3( 0.00f, 0.56f,  0.54f), Quaternion.identity, new Vector3(2.38f, 1.12f, 0.08f)) }
            };
            var warmParts = new CombineInstance[]
            {
                // 3 boldly stepped-out horizontal display tiers (bottom projects furthest South -Z!)
                new CombineInstance { mesh = cubeMesh, transform = Matrix4x4.TRS(new Vector3(0f, 0.22f, -0.44f), Quaternion.identity, new Vector3(2.36f, 0.14f, 0.42f)) },
                new CombineInstance { mesh = cubeMesh, transform = Matrix4x4.TRS(new Vector3(0f, 0.62f, -0.02f), Quaternion.identity, new Vector3(2.36f, 0.14f, 0.42f)) },
                new CombineInstance { mesh = cubeMesh, transform = Matrix4x4.TRS(new Vector3(0f, 1.02f,  0.38f), Quaternion.identity, new Vector3(2.36f, 0.14f, 0.40f)) }
            };
            Mesh mDark = new Mesh(); mDark.CombineMeshes(darkParts, true, true, false);
            Mesh mWarm = new Mesh(); mWarm.CombineMeshes(warmParts, true, true, false);
            Mesh final = new Mesh { name = "Mesh_SharedSteppedShelfFrame_V2" };
            final.CombineMeshes(new[]
            {
                new CombineInstance { mesh = mDark, transform = Matrix4x4.identity },
                new CombineInstance { mesh = mWarm, transform = Matrix4x4.identity }
            }, false, false, false);
            MeshySmoothNormalPostprocessor.BakeSmoothNormalsToUV3(final);
            UnityEngine.Object.DestroyImmediate(tmpCube);
            UnityEngine.Object.DestroyImmediate(mDark);
            UnityEngine.Object.DestroyImmediate(mWarm);
            AssetDatabase.CreateAsset(final, path);
            return final;
        }

        // E05_CashierCounter: Straight single-side counter (LEFT side >=1.2m clear aisle!)
        private static void BuildCashierCounter(Transform parent, Vector3 pos, Material matWoodWarm, Material matWoodDark, Material matMetalDark, Material matCream, Material matCashGreen)
        {
            var root = new GameObject("CashierCounter");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var deskCol = root.AddComponent<BoxCollider>();
            deskCol.center = new Vector3(0f, 0.8f, 0f);
            deskCol.size = new Vector3(2.25f, 1.6f, 0.82f);

            var meshyCounter = PlacePrefabFit(root.transform, "MeshyCashierCounter",
                "Assets/Art/Models/Meshy_Hero/E05_CashierCounter.fbx",
                Vector3.zero, 2.30f, 0f, localSpace: true);
            if (meshyCounter != null)
            {
                Material matC = CreateTexturedMeshyMat("Mat_MeshyHero_E05_CashierCounter",
                    "Assets/Art/Models/Meshy_Hero/E05_CashierCounter_Albedo.png", 0.012f, 0.08f);
                ApplyMaterialToRenderers(meshyCounter, matC);
            }
            else
            {
                CreateLocalBox(root.transform, "DeskBody", new Vector3(0f, 0.45f, 0f), new Vector3(2.25f, 0.90f, 0.72f), matWoodWarm);
                CreateLocalBox(root.transform, "DeskTop", new Vector3(0f, 0.94f, 0f), new Vector3(2.38f, 0.12f, 0.84f), matWoodDark);
                CreateLocalBox(root.transform, "RegisterBase", new Vector3(0.55f, 1.16f, 0f), new Vector3(0.52f, 0.34f, 0.44f), matMetalDark);
                CreateLocalBox(root.transform, "RegisterScreen", new Vector3(0.55f, 1.44f, 0.10f), new Vector3(0.38f, 0.24f, 0.08f), matCream);
            }
            for (int s = 0; s < 3; s++)
            {
                CreateLocalBox(root.transform, $"CashStack_{s}", new Vector3(-0.55f + (s % 2) * 0.28f, 1.04f + (s / 2) * 0.14f, 0.04f),
                    new Vector3(0.24f, 0.12f, 0.34f), matCashGreen);
            }
        }

        // ---- Plan D Reference-Matched Builders ----
        private static Transform BuildPenAndWorkshopPlanD(
            Transform parent, string key, float penCenterYpx, float workshopYpx, Material penGrassMat, int machineType,
            Material matWoodWarm, Material matWoodDark, Material matLoomBlue, Material matCream, Material matBrickOven, Material matMetalDark,
            Material matTroughHay, GameObject workshopShellPrefab, GameObject chickenCoopPrefab,
            out Transform troughHayVisual, out Transform outputPalletVisual, out WorkshopMachineAnimator machineAnim)
        {
            var root = new GameObject($"Pipeline_{key}");
            root.transform.SetParent(parent);

            // East-anchored Westward LV.1-LV.3 Expansion (East fence, trough, & road feed pad 100% locked at eastFixedX = -0.45f!)
            float penZ = (1280f - penCenterYpx) / 40f;
            float eastFixedX = -0.45f;

            // Fixed East fence (shared across all 3 levels, locked 5.2m Z height)
            BuildFenceLine(root.transform, $"FenceEast_{key}", new Vector3(eastFixedX, 0f, penZ - 2.6f), new Vector3(eastFixedX, 0f, penZ + 2.6f), 2.3f);

            GameObject BuildLevelFences(string tag, float w, float h)
            {
                var grp = new GameObject($"Fences_{key}_{tag}");
                grp.transform.SetParent(root.transform, false);
                float lx = eastFixedX - w;
                float rx = eastFixedX;
                float sz = penZ - h * 0.5f;
                float nz = penZ + h * 0.5f;
                float cx = eastFixedX - w * 0.5f;
                BuildFenceLine(grp.transform, $"FenceN_{tag}", new Vector3(lx, 0f, nz), new Vector3(rx, 0f, nz), 2.1f);
                BuildFenceLine(grp.transform, $"FenceSW_{tag}", new Vector3(lx, 0f, sz), new Vector3(cx - 1.05f, 0f, sz), 2.1f);
                BuildFenceLine(grp.transform, $"FenceSE_{tag}", new Vector3(cx + 1.05f, 0f, sz), new Vector3(rx, 0f, sz), 2.1f);
                BuildFenceLine(grp.transform, $"FenceW_{tag}", new Vector3(lx, 0f, sz), new Vector3(lx, 0f, nz), 2.3f);
                BuildDoubleWoodenGatePosts(grp.transform, $"SouthGate_{tag}", new Vector3(cx, 0f, sz), matWoodDark, matWoodWarm);
                // Dynamic expandable pen fences must NOT be marked Static (otherwise CozyRenderOptimizer bakes LV1 into 00_CombinedStaticBatches)
                foreach (Transform t in grp.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                foreach (var r in grp.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = ShadowCastingMode.On;
                return grp;
            }

            var lv1Fences = BuildLevelFences("LV1", 8.0f, 5.2f);
            var lv2Fences = BuildLevelFences("LV2", 12.0f, 5.2f);
            var lv3Fences = BuildLevelFences("LV3", 16.0f, 5.2f);

            // LV.2+ Props: a second trough and B03 hay bale on the newly expanded west side.
            var lv2Props = new GameObject($"Props_{key}_LV2");
            lv2Props.transform.SetParent(root.transform, false);
            var trough2 = new GameObject($"Trough_{key}_2");
            trough2.transform.SetParent(lv2Props.transform, false);
            trough2.transform.position = new Vector3(eastFixedX - 6.5f, 0.02f, penZ + (key == "Chicken" ? -1.25f : 1.15f));
            var trough2Col = trough2.AddComponent<BoxCollider>();
            trough2Col.center = new Vector3(0f, 0.40f, 0f);
            trough2Col.size = new Vector3(0.68f, 0.80f, 1.75f);
            CreateLocalBox(trough2.transform, "BaseBottom", new Vector3(0f, 0.16f, 0f), new Vector3(0.66f, 0.22f, 1.68f), matWoodDark);
            CreateLocalBox(trough2.transform, "WallW", new Vector3(-0.30f, 0.45f, 0f), new Vector3(0.08f, 0.58f, 1.74f), matWoodWarm);
            CreateLocalBox(trough2.transform, "WallE", new Vector3(0.30f, 0.45f, 0f), new Vector3(0.08f, 0.58f, 1.74f), matWoodWarm);
            CreateLocalBox(trough2.transform, "WallN", new Vector3(0f, 0.45f, 0.84f), new Vector3(0.70f, 0.58f, 0.08f), matWoodDark);
            CreateLocalBox(trough2.transform, "WallS", new Vector3(0f, 0.45f, -0.84f), new Vector3(0.70f, 0.58f, 0.08f), matWoodDark);
            CreateLocalBox(trough2.transform, "HayFill", new Vector3(0f, 0.56f, 0f), new Vector3(0.52f, 0.24f, 1.56f), matTroughHay);
            var b03Lv2Asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Farm_T/hay-cube.prefab");
            if (b03Lv2Asset != null)
            {
                var hay2 = (GameObject)PrefabUtility.InstantiatePrefab(b03Lv2Asset, lv2Props.transform);
                hay2.name = $"B03_HayBale_{key}_LV2";
                hay2.transform.position = new Vector3(eastFixedX - 8.7f, 0f, penZ - 1.55f);
                hay2.transform.localScale = Vector3.one * 0.65f;
            }

            // LV.3 Props on West side: Shared B08 ThatchAwning + B09 WaterTrough (0.65x for Chicken) + B03 HayBale
            var lv3Props = new GameObject($"Props_{key}_LV3");
            lv3Props.transform.SetParent(root.transform, false);

            var b08Asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Stage1/PF_B08_ThatchAwning.prefab");
            if (b08Asset != null)
            {
                var awning = (GameObject)PrefabUtility.InstantiatePrefab(b08Asset, lv3Props.transform);
                awning.name = $"B08_ThatchAwning_{key}";
                awning.transform.position = new Vector3(eastFixedX - 13.5f, 0f, penZ + 0.35f);
                foreach (var r in awning.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = ShadowCastingMode.On;
            }

            string b09Path = key == "Chicken"
                ? "Assets/_Game/Prefabs/Stage1/PF_B09_WaterTrough_Chicken065.prefab"
                : "Assets/_Game/Prefabs/Stage1/PF_B09_WaterTrough.prefab";
            var b09Asset = AssetDatabase.LoadAssetAtPath<GameObject>(b09Path);
            if (b09Asset != null)
            {
                var water = (GameObject)PrefabUtility.InstantiatePrefab(b09Asset, lv3Props.transform);
                water.name = $"B09_WaterTrough_{key}";
                water.transform.position = new Vector3(eastFixedX - 11.4f, 0f, penZ - 1.35f);
                foreach (var r in water.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = ShadowCastingMode.On;
            }

            var b03Asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Farm_T/hay-cube.prefab");
            if (b03Asset != null)
            {
                var hay = (GameObject)PrefabUtility.InstantiatePrefab(b03Asset, lv3Props.transform);
                hay.name = $"B03_HayBale_{key}";
                hay.transform.position = new Vector3(eastFixedX - 13.6f, 0f, penZ - 1.55f);
                hay.transform.localScale = Vector3.one * 0.85f;
            }

            // Static-batched low-poly grass tufts (8-12 Tris), pebbles & scattered hay inside/around pens (0 extra DrawCalls)
            ScatterPenCornerTuftsAndPebbles(root.transform, key, eastFixedX, penZ, penGrassMat, matTroughHay);

            // Chicken Coops: Coop_1 in root (LV.1+), Coop_2 in lv2Props (LV.2+)
            if (key == "Chicken")
            {
                Material matFenceAo = CreateOrLoadBlobShadowMat();
                if (chickenCoopPrefab != null)
                {
                    var cc1 = SpawnReusedHeroInstance(root.transform, "ChickenCoop_1", chickenCoopPrefab, new Vector3(eastFixedX - 5.2f, 0.03f, penZ + 1.05f));
                    AttachBlobShadow(cc1.transform, matFenceAo, 2.2f, 2.0f, 0.02f);
                    var cc2 = SpawnReusedHeroInstance(lv2Props.transform, "ChickenCoop_2", chickenCoopPrefab, new Vector3(eastFixedX - 8.4f, 0.03f, penZ + 1.05f));
                    AttachBlobShadow(cc2.transform, matFenceAo, 2.2f, 2.0f, 0.02f);
                }
                else
                {
                    BuildChickenCoopWithRamp(root.transform, "ChickenCoop_1", new Vector3(eastFixedX - 5.2f, 0.03f, penZ + 1.05f), matWoodWarm, matWoodDark, matBrickOven);
                    BuildChickenCoopWithRamp(lv2Props.transform, "ChickenCoop_2", new Vector3(eastFixedX - 8.4f, 0.03f, penZ + 1.05f), matWoodWarm, matWoodDark, matBrickOven);
                }
            }

            var rig = root.AddComponent<AnimalPenExpansionRig>();
            rig.penType = key == "Chicken" ? AnimalPenType.Chicken : (key == "Sheep" ? AnimalPenType.Sheep : AnimalPenType.Cow);
            rig.eastFixedX = eastFixedX;
            rig.centerZ = penZ;
            rig.groundController = UnityEngine.Object.FindObjectOfType<PenGroundController>();
            rig.lv1FenceGroup = lv1Fences;
            rig.lv2FenceGroup = lv2Fences;
            rig.lv3FenceGroup = lv3Fences;
            rig.lv2PropsGroup = lv2Props;
            rig.lv3PropsGroup = lv3Props;
            rig.ApplyLevel(1, false);

            // C02: East-edge inner trough just inside East fence (eastFixedX - 0.65f = -1.10f)
            Vector3 troughPos = new Vector3(eastFixedX - 0.65f, 0.02f, penZ);
            var tRoot = new GameObject($"Trough_{key}");
            tRoot.transform.SetParent(root.transform, false);
            tRoot.transform.position = troughPos;
            var tCol = tRoot.AddComponent<BoxCollider>();
            tCol.center = new Vector3(0f, 0.45f, 0f);
            tCol.size = new Vector3(0.68f, 0.90f, 1.95f);
            CreateLocalBox(tRoot.transform, "BaseBottom", new Vector3(0f, 0.18f, 0f), new Vector3(0.66f, 0.24f, 1.88f), matWoodDark);
            CreateLocalBox(tRoot.transform, "WallW", new Vector3(-0.30f, 0.50f, 0f), new Vector3(0.08f, 0.64f, 1.94f), matWoodWarm);
            CreateLocalBox(tRoot.transform, "WallE", new Vector3( 0.30f, 0.50f, 0f), new Vector3(0.08f, 0.64f, 1.94f), matWoodWarm);
            CreateLocalBox(tRoot.transform, "WallN", new Vector3(0f, 0.50f,  0.94f), new Vector3(0.70f, 0.64f, 0.08f), matWoodDark);
            CreateLocalBox(tRoot.transform, "WallS", new Vector3(0f, 0.50f, -0.94f), new Vector3(0.70f, 0.64f, 0.08f), matWoodDark);
            troughHayVisual = CreateLocalBox(tRoot.transform, "HayFill", new Vector3(0f, 0.62f, 0f), new Vector3(0.52f, 0.28f, 1.76f), matTroughHay).transform;

            // East Open-Air Workshops strictly at (+12.8, workshopZ): Bakery (+12.8,+12.8), Loom (+12.8,+7.0), Cheese (+12.8,+1.2)
            // D05 enclosure removed per Plan D final spec — D01/D02/D03 placed open-air on A09_CobblestonePlaza!
            float workshopZ = (1280f - workshopYpx) / 40f;
            Vector3 procPos = new Vector3(12.8f, 0.025f, workshopZ);

            string machFbx = machineType == 0
                ? "Assets/Art/Models/Meshy_Hero/D03_CheeseMachine.fbx"
                : (machineType == 1
                    ? "Assets/Art/Models/Meshy_Hero/D02_LoomMachine.fbx"
                    : "Assets/Art/Models/Meshy_Hero/D01_BakeryOven.fbx");
            string machAlb = machineType == 0
                ? "Assets/Art/Models/Meshy_Hero/D03_CheeseMachine_Albedo.png"
                : (machineType == 1
                    ? "Assets/Art/Models/Meshy_Hero/D02_LoomMachine_Albedo.png"
                    : "Assets/Art/Models/Meshy_Hero/D01_BakeryOven_Albedo.png");
            string machMatName = machineType == 0 ? "Mat_MeshyHero_D03_Cheese" : (machineType == 1 ? "Mat_MeshyHero_D02_Loom" : "Mat_MeshyHero_D01_Bakery");
            WorkshopMachineAnimKind animKind = machineType == 0 ? WorkshopMachineAnimKind.CheeseMachine
                : (machineType == 1 ? WorkshopMachineAnimKind.LoomMachine : WorkshopMachineAnimKind.BakeryOven);

            var machHolder = new GameObject($"Processor_{key}");
            machHolder.transform.SetParent(root.transform, false);
            machHolder.transform.position = procPos + new Vector3(-0.35f, 0.00f, -0.15f);
            // Unified Meshy +Z convention: preserve source upright rotation, then apply authored 180° yaw (1.2x visual fullness = 2.46m).
            GameObject machMesh = PlacePrefabFit(machHolder.transform, "MachineModel", machFbx, Vector3.zero, 2.46f, 180f, localSpace: true);
            if (machMesh != null)
            {
                ApplyMaterialToRenderers(machMesh, CreateTexturedMeshyMat(machMatName, machAlb, 0.013f, 0.08f));
            }
            machHolder.isStatic = false;
            if (machMesh != null) machMesh.isStatic = false;

            Renderer glowRend = null;
            if (animKind == WorkshopMachineAnimKind.BakeryOven)
            {
                var glow = CreateLocalBox(machHolder.transform, "OvenMouthGlow", new Vector3(-0.35f, 0.48f, 0f), new Vector3(0.18f, 0.24f, 0.34f),
                    CreateMat("Mat_S1_OvenGlow", new Color(1.0f, 0.478f, 0.161f), enableOutline: false));
                glow.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                glowRend = glow.GetComponent<MeshRenderer>();
                CreateNightGlowQuad(machHolder.transform, "GlowSpot_Night", new Vector3(-0.65f, 0.055f, -0.75f), Quaternion.Euler(90f, 0f, 0f), new Vector3(2.2f, 2.2f, 1f), new Color(1.0f, 0.478f, 0.161f, 0.95f), CreateOrLoadLanternGlowSpotMat());
            }
            ParticleSystem ps = AttachWorkshopParticleFx(machHolder.transform, animKind);
            machineAnim = machHolder.AddComponent<WorkshopMachineAnimator>();
            machineAnim.Configure(animKind, machMesh != null ? machMesh.transform : machHolder.transform, ps, glowRend);
            Transform procVisual = machHolder.transform;

            // E11: Independent Output Wood Pallet O01-O03 strictly at (+8.8, workshopZ + 1.4) directly NORTH of P11-P13 (+8.8, workshopZ)!
            var pallet = new GameObject($"PF_OutputPallet_{key}");
            pallet.transform.SetParent(root.transform, false);
            pallet.transform.position = new Vector3(8.8f, 0.03f, workshopZ + 1.40f);
            CreateLocalBox(pallet.transform, "RunnerL", new Vector3(-0.46f, 0.06f, 0f), new Vector3(0.12f, 0.12f, 1.15f), matWoodDark);
            CreateLocalBox(pallet.transform, "RunnerM", new Vector3( 0.00f, 0.06f, 0f), new Vector3(0.12f, 0.12f, 1.15f), matWoodDark);
            CreateLocalBox(pallet.transform, "RunnerR", new Vector3( 0.46f, 0.06f, 0f), new Vector3(0.12f, 0.12f, 1.15f), matWoodDark);
            for (int s = 0; s < 4; s++)
                CreateLocalBox(pallet.transform, $"Slat_{s}", new Vector3(0f, 0.145f, -0.42f + s * 0.28f), new Vector3(1.18f, 0.05f, 0.22f), matWoodWarm);
            // Sample finished-good visual stack sitting on pallet for immediate silhouette clarity!
            Material matGoodSample = machineType == 0 ? CreateMat("Mat_S1_CheeseWheel", new Color(0.96f, 0.78f, 0.24f), enableOutline: true, outlineWidth: 0.008f)
                : (machineType == 1 ? matLoomBlue : matCream);
            CreateLocalBox(pallet.transform, "PalletSample_0", new Vector3(-0.24f, 0.28f,  0.14f), new Vector3(0.36f, 0.22f, 0.36f), matGoodSample);
            CreateLocalBox(pallet.transform, "PalletSample_1", new Vector3( 0.24f, 0.28f, -0.10f), new Vector3(0.36f, 0.22f, 0.36f), matGoodSample);
            CreateLocalBox(pallet.transform, "PalletSample_2", new Vector3( 0.00f, 0.48f,  0.04f), new Vector3(0.34f, 0.20f, 0.34f), matGoodSample);
            outputPalletVisual = pallet.transform;
            return procVisual;
        }

        private static void BuildWorkshopOpenHouseShell(Transform parent, string name, Vector3 pos, Material matWoodWarm, Material matWoodDark, Material matCream, Material matRoof)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            // Raised timber interior floor
            CreateLocalBox(root.transform, "HouseFloor", new Vector3(0f, 0.06f, 0f), new Vector3(4.30f, 0.12f, 3.80f), matWoodWarm);
            // 3 low cutaway walls (North, East, South; West side completely open toward cobblestone path!)
            CreateLocalBox(root.transform, "WallNorth", new Vector3(0f, 1.05f,  1.84f), new Vector3(4.30f, 2.00f, 0.18f), matCream, keepCollider: true);
            CreateLocalBox(root.transform, "WallEast",  new Vector3( 2.06f, 1.05f, 0f), new Vector3(0.18f, 2.00f, 3.80f), matCream, keepCollider: true);
            CreateLocalBox(root.transform, "WallSouth", new Vector3(0.45f, 0.55f, -1.84f), new Vector3(3.40f, 1.00f, 0.18f), matCream, keepCollider: true);
            // Timber corner beams & half-pitched overhang gable on North/East edge
            CreateLocalBox(root.transform, "BeamNW", new Vector3(-2.06f, 1.05f,  1.84f), new Vector3(0.20f, 2.10f, 0.20f), matWoodDark);
            CreateLocalBox(root.transform, "BeamNE", new Vector3( 2.06f, 1.05f,  1.84f), new Vector3(0.20f, 2.10f, 0.20f), matWoodDark);
            CreateLocalBox(root.transform, "BeamSE", new Vector3( 2.06f, 1.05f, -1.84f), new Vector3(0.20f, 2.10f, 0.20f), matWoodDark);
            var roofEave = CreateLocalBox(root.transform, "RoofHalfEave", new Vector3(0.35f, 2.18f, 1.48f), new Vector3(4.65f, 0.16f, 1.35f), matRoof);
            roofEave.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
            // Cozy barrel prop in SE corner
            CreateLocalCyl(root.transform, "CornerBarrel", new Vector3(1.55f, 0.42f, -1.28f), new Vector3(0.55f, 0.42f, 0.55f), matWoodDark);
        }

        private static void BuildChickenCoopWithRamp(Transform parent, string name, Vector3 pos, Material matWoodWarm, Material matWoodDark, Material matRoof)
        {
            var coop = new GameObject(name);
            coop.transform.SetParent(parent, false);
            coop.transform.position = pos;
            // Stilts + raised wooden coop body + pitched roof + dark doorway + small angled ramp!
            CreateLocalBox(coop.transform, "LegFL", new Vector3(-0.62f, 0.25f, -0.52f), new Vector3(0.14f, 0.50f, 0.14f), matWoodDark);
            CreateLocalBox(coop.transform, "LegFR", new Vector3( 0.62f, 0.25f, -0.52f), new Vector3(0.14f, 0.50f, 0.14f), matWoodDark);
            CreateLocalBox(coop.transform, "LegBL", new Vector3(-0.62f, 0.25f,  0.52f), new Vector3(0.14f, 0.50f, 0.14f), matWoodDark);
            CreateLocalBox(coop.transform, "LegBR", new Vector3( 0.62f, 0.25f,  0.52f), new Vector3(0.14f, 0.50f, 0.14f), matWoodDark);
            CreateLocalBox(coop.transform, "CoopBody", new Vector3(0f, 0.95f, 0f), new Vector3(1.50f, 1.05f, 1.25f), matWoodWarm);
            CreateLocalBox(coop.transform, "DoorHole", new Vector3(0f, 0.78f, -0.63f), new Vector3(0.46f, 0.58f, 0.06f), matWoodDark);
            var roofL = CreateLocalBox(coop.transform, "RoofL", new Vector3(-0.46f, 1.68f, 0f), new Vector3(1.12f, 0.12f, 1.52f), matRoof);
            roofL.transform.localRotation = Quaternion.Euler(0f, 0f, 28f);
            var roofR = CreateLocalBox(coop.transform, "RoofR", new Vector3( 0.46f, 1.68f, 0f), new Vector3(1.12f, 0.12f, 1.52f), matRoof);
            roofR.transform.localRotation = Quaternion.Euler(0f, 0f, -28f);
            // Angled wooden chicken ramp descending South (-Z)
            var ramp = CreateLocalBox(coop.transform, "ChickenRamp", new Vector3(0f, 0.26f, -1.02f), new Vector3(0.46f, 0.06f, 1.05f), matWoodWarm);
            ramp.transform.localRotation = Quaternion.Euler(26f, 0f, 0f);
        }

        private static void BuildWholesaleBlueGarage(Transform parent, Vector3 pos, Material matBlueRoof, Material matCreamWall, Material matDarkDoor, Material matWoodWarm, Material matWoodDark)
        {
            var g = new GameObject("Wholesale_BlueRoofGarage");
            g.transform.SetParent(parent, false);
            g.transform.position = pos;

            // E13_BlueGarage: Meshy_Hero Blue-Roof Roll-Up Shutter Wholesale Garage (512px Albedo!)
            var meshyGarage = PlacePrefabWithFallback(g.transform, "MeshyWholesaleGarageBlue",
                "Assets/Art/Models/Meshy_Hero/E13_BlueGarage.fbx",
                "Assets/_Game/Art/Models/Meshy/03_MachinesAndBuildings/27_WholesaleGarageBlue.fbx",
                Vector3.zero, 5.20f, 180f, localSpace: true);
            if (meshyGarage != null)
            {
                Material matWg = CreateTexturedMeshyMat("Mat_MeshyHero_E13_BlueGarage",
                    "Assets/Art/Models/Meshy_Hero/E13_BlueGarage_Albedo.png", 0.013f, 0.08f);
                ApplyMaterialToRenderers(meshyGarage, matWg);
                AddFittedBoxCollider(meshyGarage, 0.85f, 3.2f);
            }
            else
            {
                CreateLocalBox(g.transform, "GarageWallN", new Vector3(0f, 1.45f,  1.45f), new Vector3(4.90f, 2.90f, 0.26f), matCreamWall, keepCollider: true);
                CreateLocalBox(g.transform, "GarageWallW", new Vector3(-2.32f, 1.45f, 0f), new Vector3(0.26f, 2.90f, 3.15f), matCreamWall, keepCollider: true);
                CreateLocalBox(g.transform, "GarageWallE", new Vector3( 2.32f, 1.45f, 0f), new Vector3(0.26f, 2.90f, 3.15f), matCreamWall, keepCollider: true);
                CreateLocalBox(g.transform, "ShutterHeader", new Vector3(0f, 2.52f, -1.45f), new Vector3(4.80f, 0.76f, 0.26f), matCreamWall);
                CreateLocalBox(g.transform, "ShutterInterior", new Vector3(0f, 1.15f, -1.10f), new Vector3(3.85f, 2.25f, 0.40f), matDarkDoor);
                var rL = CreateLocalBox(g.transform, "BlueRoofL", new Vector3(-1.38f, 3.45f, 0f), new Vector3(3.15f, 0.22f, 3.65f), matBlueRoof);
                rL.transform.localRotation = Quaternion.Euler(0f, 0f, 24f);
                var rR = CreateLocalBox(g.transform, "BlueRoofR", new Vector3( 1.38f, 3.45f, 0f), new Vector3(3.15f, 0.22f, 3.65f), matBlueRoof);
                rR.transform.localRotation = Quaternion.Euler(0f, 0f, -24f);
            }
            // Side barrel (west) & stacked wooden crates (east)
            CreateLocalCyl(g.transform, "GarageBarrelW", new Vector3(-2.85f, 0.48f, -0.85f), new Vector3(0.68f, 0.48f, 0.68f), matWoodDark);
            CreateLocalBox(g.transform, "GarageCrateE1", new Vector3( 2.85f, 0.42f, -0.75f), new Vector3(0.84f, 0.84f, 0.84f), matWoodWarm);
            CreateLocalBox(g.transform, "GarageCrateE2", new Vector3( 2.85f, 1.15f, -0.75f), new Vector3(0.68f, 0.62f, 0.68f), matWoodWarm);
        }

        private static void BuildRedRopeQueueStanchions(Transform parent, Vector3 centerPos, Material matPost, Material matRedRope)
        {
            var q = new GameObject("CashierRedRopeQueue");
            q.transform.SetParent(parent, false);
            q.transform.position = centerPos;
            // 4 upright stanchion posts forming an L-shaped queue corridor (left side of counter stays 100% open!)
            Vector3[] posts =
            {
                new Vector3( 0.82f, 0f,  0.95f),
                new Vector3( 0.82f, 0f, -0.95f),
                new Vector3(-0.78f, 0f, -0.95f),
                new Vector3(-2.35f, 0f, -0.95f)
            };
            for (int i = 0; i < posts.Length; i++)
            {
                var p = CreateLocalCyl(q.transform, $"Stanchion_{i}", posts[i] + Vector3.up * 0.46f, new Vector3(0.11f, 0.46f, 0.11f), matPost);
                p.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            // Horizontal velvet red ropes linking posts
            var r1 = CreateLocalBox(q.transform, "Rope_East", new Vector3(0.82f, 0.72f, 0f), new Vector3(0.06f, 0.06f, 1.90f), matRedRope);
            var r2 = CreateLocalBox(q.transform, "Rope_South1", new Vector3(0.02f, 0.72f, -0.95f), new Vector3(1.60f, 0.06f, 0.06f), matRedRope);
            var r3 = CreateLocalBox(q.transform, "Rope_South2", new Vector3(-1.56f, 0.72f, -0.95f), new Vector3(1.56f, 0.06f, 0.06f), matRedRope);
            r1.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            r2.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            r3.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private static Material CreateOrLoadLanternGlowSpotMat()
        {
            const string texPath = "Assets/_Game/Art/Textures/Stage1/T_S1_NightGlow_128.png";
            const string matPath = "Assets/_Game/Resources/Materials/Mat_NightGlow_Additive.mat";
            Texture2D glowTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (glowTex == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(texPath));
                const int sz = 128;
                var t = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                var px = new Color[sz * sz];
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float dx = (x + 0.5f) / sz * 2f - 1f;
                        float dy = (y + 0.5f) / sz * 2f - 1f;
                        float r = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Pow(Mathf.Clamp01(1f - r), 2.5f);
                        px[y * sz + x] = new Color(1f, 1f, 1f, a);
                    }
                }
                t.SetPixels(px);
                t.Apply();
                File.WriteAllBytes(texPath, t.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceSynchronousImport);
                var imp = AssetImporter.GetAtPath(texPath) as TextureImporter;
                if (imp != null)
                {
                    imp.alphaIsTransparency = true;
                    imp.mipmapEnabled = false;
                    imp.isReadable = false;
                    imp.wrapMode = TextureWrapMode.Clamp;
                    SetMobileAstc6x6(imp, 128);
                    imp.SaveAndReimport();
                }
                glowTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(matPath));
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != sh)
            {
                mat.shader = sh;
            }
            if (glowTex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", glowTex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2f); // Additive
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.One);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = 3000;
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject CreateNightGlowQuad(Transform parent, string name, Vector3 localPos, Quaternion localRot, Vector3 localScale, Color vertexColor, Material matNightGlow)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(parent, false);
            q.transform.localPosition = localPos;
            q.transform.localRotation = localRot;
            q.transform.localScale = localScale;

            var mf = q.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                Mesh tinted = UnityEngine.Object.Instantiate(mf.sharedMesh);
                tinted.name = "NightGlowQuad_Tinted";
                var cols = new Color[tinted.vertexCount];
                for (int i = 0; i < cols.Length; i++) cols[i] = vertexColor;
                tinted.colors = cols;
                mf.sharedMesh = tinted;
            }
            var mr = q.GetComponent<MeshRenderer>();
            mr.sharedMaterial = matNightGlow;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            q.SetActive(false); // Hidden in daytime
            return q;
        }

        private static GameObject CreateNightWindowQuad(Transform parent, string name, Vector3 localPos, Quaternion localRot, Vector3 localScale)
        {
            const string winMatPath = "Assets/_Game/Resources/Materials/Mat_NightWindow_Unlit.mat";
            Directory.CreateDirectory(Path.GetDirectoryName(winMatPath));
            Material matWin = AssetDatabase.LoadAssetAtPath<Material>(winMatPath);
            if (matWin == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                matWin = new Material(sh) { name = "Mat_NightWindow_Unlit" };
                if (matWin.HasProperty("_BaseColor")) matWin.SetColor("_BaseColor", new Color(1.0f, 0.835f, 0.420f, 1f)); // #FFD56B
                if (matWin.HasProperty("_Color")) matWin.SetColor("_Color", new Color(1.0f, 0.835f, 0.420f, 1f));
                matWin.enableInstancing = true;
                AssetDatabase.CreateAsset(matWin, winMatPath);
            }
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(parent, false);
            q.transform.localPosition = localPos;
            q.transform.localRotation = localRot;
            q.transform.localScale = localScale;
            var mr = q.GetComponent<MeshRenderer>();
            mr.sharedMaterial = matWin;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            q.SetActive(false); // Hidden in daytime
            return q;
        }

        private static void BuildVerticalStreetLamp(Transform parent, string name, Vector3 pos, Material matIron, Material matGlow, Material matNightSpot, float yawDeg = 180f)
        {
            var b10Prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Stage1/PF_B10_LanternPost.prefab");
            if (b10Prefab != null)
            {
                var lamp = (GameObject)PrefabUtility.InstantiatePrefab(b10Prefab, parent);
                lamp.name = name;
                lamp.transform.position = pos;
                lamp.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
                var colB10 = lamp.GetComponent<BoxCollider>();
                if (colB10 == null) colB10 = lamp.AddComponent<BoxCollider>();
                colB10.center = new Vector3(0f, 1.4f, 0f);
                colB10.size = new Vector3(0.36f, 2.8f, 0.36f);

                // Large soft warm glow pool (5.0m diameter, #FFCC66) bound to Rule-7 Socket_GroundGlow (zero Point Lights!)
                Transform groundSocket = lamp.transform.Find("Socket_GroundGlow");
                if (groundSocket == null)
                {
                    var sockGo = new GameObject("Socket_GroundGlow");
                    sockGo.transform.SetParent(lamp.transform, false);
                    sockGo.transform.localPosition = new Vector3(0f, 0.02f, 0.38f);
                    groundSocket = sockGo.transform;
                }
                CreateNightGlowQuad(groundSocket, "GlowSpot_Night", new Vector3(0f, 0.015f, 0f), Quaternion.Euler(90f, 0f, 0f),
                    new Vector3(5.0f, 5.0f, 1f), new Color(1.0f, 0.718f, 0.302f, 0.85f), matNightSpot); // #FFB74D

                // Mini warm starburst billboard (0.6m) at Socket_LanternCenter
                Transform centerSocket = lamp.transform.Find("Socket_LanternCenter");
                if (centerSocket != null)
                {
                    CreateNightGlowQuad(centerSocket, "GlowSpot_Night", Vector3.zero, Quaternion.Euler(48f, 0f, 0f),
                        new Vector3(0.60f, 0.60f, 1f), new Color(1.0f, 0.76f, 0.36f, 0.90f), matNightSpot);
                }
                return;
            }

            var fallback = new GameObject(name);
            fallback.transform.SetParent(parent, false);
            fallback.transform.position = pos;
            // Strictly upright along +Y axis!
            CreateLocalCyl(fallback.transform, "BasePlinth", new Vector3(0f, 0.18f, 0f), new Vector3(0.28f, 0.18f, 0.28f), matIron);
            CreateLocalCyl(fallback.transform, "Pole", new Vector3(0f, 1.45f, 0f), new Vector3(0.11f, 1.25f, 0.11f), matIron);
            var bulb = CreateLocalBox(fallback.transform, "LanternGlow", new Vector3(0f, 2.72f, 0f), new Vector3(0.28f, 0.34f, 0.28f), matGlow);
            bulb.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            CreateLocalBox(fallback.transform, "LanternCap", new Vector3(0f, 2.96f, 0f), new Vector3(0.36f, 0.12f, 0.36f), matIron);
            var col = fallback.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.2f, 0f);
            col.size = new Vector3(0.32f, 2.4f, 0.32f);
        }

        private static void BuildFlowerPlanterBox(Transform parent, string name, Vector3 pos, Material matWood, Material matGreen, Material matPink, Material matYellow)
        {
            var box = new GameObject(name);
            box.transform.SetParent(parent, false);
            box.transform.position = pos;
            CreateLocalBox(box.transform, "PlanterBody", new Vector3(0f, 0.22f, 0f), new Vector3(1.85f, 0.44f, 0.56f), matWood);
            CreateLocalBox(box.transform, "FoliageStrip", new Vector3(0f, 0.48f, 0f), new Vector3(1.68f, 0.16f, 0.42f), matGreen);
            for (int f = 0; f < 5; f++)
            {
                var fl = CreateLocalBox(box.transform, $"Flower_{f}", new Vector3(-0.64f + f * 0.32f, 0.60f, (f % 2 == 0 ? 0.06f : -0.06f)),
                    new Vector3(0.16f, 0.14f, 0.16f), f % 2 == 0 ? matPink : matYellow);
                fl.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static void BuildSidewalkWoodenBench(Transform parent, string name, Vector3 pos, Material matDark, Material matWarm)
        {
            var bench = new GameObject(name);
            bench.transform.SetParent(parent, false);
            bench.transform.position = pos;
            CreateLocalBox(bench.transform, "LegL", new Vector3(-0.68f, 0.22f, 0f), new Vector3(0.12f, 0.44f, 0.46f), matDark);
            CreateLocalBox(bench.transform, "LegR", new Vector3( 0.68f, 0.22f, 0f), new Vector3(0.12f, 0.44f, 0.46f), matDark);
            CreateLocalBox(bench.transform, "Seat", new Vector3(0f, 0.46f, 0f), new Vector3(1.68f, 0.10f, 0.52f), matWarm);
            CreateLocalBox(bench.transform, "Backrest", new Vector3(0f, 0.78f, 0.22f), new Vector3(1.68f, 0.42f, 0.08f), matWarm);
        }

        private static void BuildGoldenHaystack(Transform parent, string name, Vector3 pos, float scale, Material matHayGold, Material matTie)
        {
            var h = new GameObject(name);
            h.transform.SetParent(parent, false);
            h.transform.position = pos;
            h.transform.localScale = Vector3.one * scale;
            CreateLocalCyl(h.transform, "BaseTier", new Vector3(0f, 0.55f, 0f), new Vector3(1.65f, 0.55f, 1.65f), matHayGold);
            CreateLocalCyl(h.transform, "MidTier",  new Vector3(0f, 1.25f, 0f), new Vector3(1.20f, 0.42f, 1.20f), matHayGold);
            CreateLocalCyl(h.transform, "TopCone",  new Vector3(0f, 1.78f, 0f), new Vector3(0.68f, 0.30f, 0.68f), matHayGold);
            CreateLocalCyl(h.transform, "WaistBand",new Vector3(0f, 0.92f, 0f), new Vector3(1.52f, 0.06f, 1.52f), matTie);
        }

        // F06: Meshy Textured Red Farm Feeder Pickup Truck (29_FeederPickupTruck.fbx, 1,392 faces + 512px Albedo!) with 3-tier cargo bed grass
        private static Transform BuildFeederPickupTruck(Transform parent, Vector3 pos, Material matRed, Material matCream, Material matDark, Material matWood, Material matGrass, Material matBlobShadow, out Transform[] grassTiers)
        {
            var root = new GameObject("PF_FeederPickupTruck");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, 90f, 0f); // Nose facing East (+X)

            // F06_GrassPickup raw nose is -Z -> yawDeg = 180f aligns cab nose to +Z (forward) & bed to -Z (matches BedGrass_Half/Full)!
            var meshyTruck = PlacePrefabWithFallback(root.transform, "MeshyFeederPickupTruck",
                "Assets/Art/Models/Meshy_Hero/F06_GrassPickup.fbx",
                "Assets/_Game/Art/Models/Meshy/04_Vehicles/29_FeederPickupTruck.fbx",
                Vector3.zero, 3.10f, 180f, localSpace: true);
            if (meshyTruck != null)
            {
                Material matTruck = CreateTexturedMeshyMat("Mat_MeshyHero_F06_GrassPickup",
                    "Assets/Art/Models/Meshy_Hero/F06_GrassPickup_Albedo.png", 0.012f, 0.09f);
                ApplyMaterialToRenderers(meshyTruck, matTruck);
            }
            else
            {
                CreateLocalBox(root.transform, "Chassis", new Vector3(0f, 0.34f, 0f), new Vector3(1.42f, 0.24f, 3.10f), matDark);
                CreateLocalBox(root.transform, "Hood", new Vector3(0f, 0.66f, 1.05f), new Vector3(1.36f, 0.46f, 0.96f), matRed);
                CreateLocalBox(root.transform, "CabBody", new Vector3(0f, 1.02f, 0.28f), new Vector3(1.38f, 0.92f, 0.92f), matRed);
                CreateLocalBox(root.transform, "CabRoof", new Vector3(0f, 1.52f, 0.24f), new Vector3(1.32f, 0.10f, 0.86f), matCream);
                CreateLocalBox(root.transform, "BedFloor", new Vector3(0f, 0.48f, -0.86f), new Vector3(1.34f, 0.10f, 1.32f), matWood);
            }
            // Extra 2-tier dynamic grass cargo crest for live Half/Full visual feedback during L-shaped feeding runs
            var gHalf = CreateLocalBox(root.transform, "BedGrass_Half", new Vector3(0f, 0.85f, -0.78f), new Vector3(0.95f, 0.26f, 1.02f), matGrass);
            var gFull = CreateLocalBox(root.transform, "BedGrass_Full", new Vector3(0f, 1.12f, -0.78f), new Vector3(0.82f, 0.24f, 0.88f), matGrass);
            gHalf.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            gFull.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            gHalf.SetActive(false);
            gFull.SetActive(false);
            grassTiers = new[] { gHalf.transform, gFull.transform };
            RanchGameplayRules.GetBlobShadowDimensions("FeederPickup", 3.10f, out float feederShadowW, out float feederShadowD);
            AttachBlobShadow(root.transform, matBlobShadow, feederShadowW, feederShadowD, 0.02f);
            Material matTruckHeadlight = CreateOrLoadLanternGlowSpotMat();
            CreateNightGlowQuad(root.transform, "GlowSpot_Night", new Vector3(-0.42f, 0.03f, 3.15f), Quaternion.Euler(90f, 0f, 0f), new Vector3(1.6f, 4.0f, 1f), new Color(1.0f, 0.90f, 0.60f, 0.52f), matTruckHeadlight);
            CreateNightGlowQuad(root.transform, "GlowSpot_Night", new Vector3( 0.42f, 0.03f, 3.15f), Quaternion.Euler(90f, 0f, 0f), new Vector3(1.6f, 4.0f, 1f), new Color(1.0f, 0.90f, 0.60f, 0.52f), matTruckHeadlight);
            return root.transform;
        }

        // E10: Multi-Bale Grass Loading Bay (<= 300 Tris): 3 tied green fresh grass bundles + small icon-only wooden sign (zero text!)
        private static void BuildGrassLoadingBay(Transform parent, Vector3 pos, Material matGrass, Material matWoodDark, Material matWoodWarm, Material matIconAtlas)
        {
            var root = new GameObject("PF_GrassLoadingBay");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            // 3 stacked tied fresh green grass bundles (matching Reference!)
            CreateLocalBox(root.transform, "GrassBale_1", new Vector3(-0.45f, 0.24f,  0.12f), new Vector3(0.88f, 0.48f, 0.62f), matGrass);
            CreateLocalBox(root.transform, "GrassBale_2", new Vector3( 0.48f, 0.24f, -0.06f), new Vector3(0.92f, 0.48f, 0.66f), matGrass);
            CreateLocalBox(root.transform, "GrassBale_3", new Vector3( 0.12f, 0.68f,  0.04f), new Vector3(0.86f, 0.44f, 0.60f), matGrass);
            // Small icon-only wooden sign beside grass pile (zero text, pure grass-bundle icon cell 0!)
            CreateLocalBox(root.transform, "SignPost", new Vector3(1.28f, 0.42f, 0.28f), new Vector3(0.10f, 0.84f, 0.10f), matWoodDark);
            CreateLocalBox(root.transform, "SignBoard", new Vector3(1.28f, 0.88f, 0.28f), new Vector3(0.62f, 0.52f, 0.08f), matWoodWarm);
            var iconQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            iconQuad.name = "SignGrassIcon";
            iconQuad.transform.SetParent(root.transform, false);
            iconQuad.transform.localPosition = new Vector3(1.28f, 0.88f, 0.23f);
            iconQuad.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
            UnityEngine.Object.DestroyImmediate(iconQuad.GetComponent<Collider>());
            var mr = iconQuad.GetComponent<MeshRenderer>();
            if (mr != null && matIconAtlas != null) { mr.sharedMaterial = matIconAtlas; mr.shadowCastingMode = ShadowCastingMode.Off; }
            var mf = iconQuad.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                Mesh m = UnityEngine.Object.Instantiate(mf.sharedMesh);
                m.uv = new[] { new Vector2(0f, 0f), new Vector2(1f / 3f, 0f), new Vector2(0f, 1f / 3f), new Vector2(1f / 3f, 1f / 3f) };
                mf.sharedMesh = m;
            }
        }

        // E12: Player Back Wooden Drawer (<= 160 Tris): 2x2 per tier stacking upward on player's back!
        private static Transform BuildPlayerBackDrawer(Transform footVisual, Material matWoodWarm, Material matWoodDark, Material matItemGold)
        {
            var root = new GameObject("PF_PlayerBackDrawer");
            root.transform.SetParent(footVisual, false);
            root.transform.localPosition = new Vector3(0f, 0.56f, -0.34f);
            CreateLocalBox(root.transform, "DrawerBase", new Vector3(0f, 0f, 0f), new Vector3(0.46f, 0.06f, 0.34f), matWoodDark);
            CreateLocalBox(root.transform, "DrawerWallL", new Vector3(-0.22f, 0.10f, 0f), new Vector3(0.04f, 0.20f, 0.34f), matWoodWarm);
            CreateLocalBox(root.transform, "DrawerWallR", new Vector3( 0.22f, 0.10f, 0f), new Vector3(0.04f, 0.20f, 0.34f), matWoodWarm);
            CreateLocalBox(root.transform, "DrawerWallB", new Vector3(0f, 0.10f, -0.16f), new Vector3(0.46f, 0.20f, 0.04f), matWoodWarm);
            var itemsRoot = new GameObject("DrawerItems");
            itemsRoot.transform.SetParent(root.transform, false);
            for (int i = 0; i < 16; i++)
            {
                int tier = i / 4;
                int slot = i % 4;
                float sx = (slot % 2 == 0) ? -0.10f : 0.10f;
                float sz = (slot < 2) ? -0.07f : 0.07f;
                float sy = 0.10f + tier * 0.16f;
                var blk = CreateLocalBox(itemsRoot.transform, $"Slot_{i}", new Vector3(sx, sy, sz), new Vector3(0.15f, 0.13f, 0.12f), matItemGold);
                blk.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                blk.SetActive(false);
            }
            return root.transform;
        }

        private static void BuildDoubleWoodenGatePosts(Transform parent, string name, Vector3 pos, Material matWoodDark, Material matWoodWarm)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            CreateLocalBox(root.transform, "PostL", new Vector3(-1.05f, 0.62f, 0f), new Vector3(0.20f, 1.24f, 0.20f), matWoodDark);
            CreateLocalBox(root.transform, "PostR", new Vector3( 1.05f, 0.62f, 0f), new Vector3(0.20f, 1.24f, 0.20f), matWoodDark);
            // Open double-leaf wooden gate wings swung outward
            var wingL = CreateLocalBox(root.transform, "WingL", new Vector3(-1.28f, 0.50f, 0.38f), new Vector3(0.10f, 0.72f, 0.85f), matWoodWarm);
            wingL.transform.localRotation = Quaternion.Euler(0f, -25f, 0f);
            var wingR = CreateLocalBox(root.transform, "WingR", new Vector3( 1.28f, 0.50f, 0.38f), new Vector3(0.10f, 0.72f, 0.85f), matWoodWarm);
            wingR.transform.localRotation = Quaternion.Euler(0f, 25f, 0f);
        }

        private static GameObject BuildLowPolyAppleTree(Transform parent, string name, Vector3 pos, float height, float yawDeg, Material matFoliage, Material matTrunk, Material matApple)
        {
            var meshyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Stage1/PF_A10_AppleTree.prefab");
            if (meshyPrefab != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(meshyPrefab, parent);
                inst.name = name;
                inst.transform.position = pos;
                inst.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
                float scaleFactor = Mathf.Max(0.4f, height / 2.6f);
                inst.transform.localScale = Vector3.one * scaleFactor;
                return inst;
            }
            var tree = BuildLowPolyStylizedTree(parent, name, pos, height, yawDeg, true, matFoliage, matTrunk);
            Vector3[] aOff = { new Vector3(0.55f, height * 0.58f, 0.38f), new Vector3(-0.52f, height * 0.65f, 0.35f), new Vector3(0.18f, height * 0.74f, -0.45f), new Vector3(-0.36f, height * 0.54f, -0.42f) };
            for (int i = 0; i < aOff.Length; i++)
            {
                var ap = CreateLocalBox(tree.transform, $"Apple_{i}", aOff[i], new Vector3(0.20f, 0.20f, 0.20f), matApple);
                ap.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            return tree;
        }

        private static void BuildLowStoneWallWithGate(Transform parent, Vector3 start, Vector3 end, Vector3 gateCenter, Material matStone, Material matWoodDark, Material matWoodWarm)
        {
            var root = new GameObject("NorthLowStoneWallAndGate");
            root.transform.SetParent(parent, false);
            // Guarantee >= 2.8m clear gate gap at X = +4.3 (pillars at +-1.78m with 0.66m width -> 2.90m clear inner width!)
            float halfOpening = 1.78f;
            float leftLen = Mathf.Max(1f, (gateCenter.x - halfOpening) - start.x);
            float rightLen = Mathf.Max(1f, end.x - (gateCenter.x + halfOpening));
            CreateTiledWallBox(root.transform, "StoneWallL", new Vector3(start.x + leftLen * 0.5f, 0.44f, start.z), new Vector3(leftLen, 0.88f, 0.54f), matStone, 2.2f, 1.0f, true);
            CreateTiledWallBox(root.transform, "StoneWallR", new Vector3((gateCenter.x + halfOpening) + rightLen * 0.5f, 0.44f, start.z), new Vector3(rightLen, 0.88f, 0.54f), matStone, 2.2f, 1.0f, true);
            CreateTiledWallBox(root.transform, "StonePillarL", new Vector3(gateCenter.x - halfOpening, 0.56f, start.z), new Vector3(0.66f, 1.12f, 0.68f), matStone, 1.2f, 1.0f, true);
            CreateTiledWallBox(root.transform, "StonePillarR", new Vector3(gateCenter.x + halfOpening, 0.56f, start.z), new Vector3(0.66f, 1.12f, 0.68f), matStone, 1.2f, 1.0f, true);
            BuildDoubleWoodenGatePosts(root.transform, "NorthStoneGate", gateCenter, matWoodDark, matWoodWarm);
        }

        // Supermarket Interior Perimeter Decor (Static Batch): wall-hugging wooden produce crates along North & West inner walls + extra green cash stacks beside cashier!
        private static void BuildSupermarketPerimeterDecor(Transform shopRoot, Material matWoodWarm, Material matWoodDark, Material matRed, Material matGreen, Material matGold, Material matCashGreen)
        {
            var decor = new GameObject("SupermarketPerimeterDecor");
            decor.transform.SetParent(shopRoot, false);

            // North inner wall produce crates (Z = -21.25, keeping back door X = -1.8 100% open!)
            (Vector3 pos, Material fillMat)[] northBins =
            {
                (new Vector3(-13.1f, 0.04f, -21.25f), matGreen),
                (new Vector3(-10.1f, 0.04f, -21.25f), matRed),
                (new Vector3( -7.1f, 0.04f, -21.25f), matGold),
                (new Vector3(  1.2f, 0.04f, -21.25f), matGold)
            };
            for (int i = 0; i < northBins.Length; i++)
            {
                var bin = new GameObject($"NorthWallCrate_{i}");
                bin.transform.SetParent(decor.transform, false);
                bin.transform.position = northBins[i].pos;
                CreateLocalBox(bin.transform, "CrateBox", new Vector3(0f, 0.34f, 0f), new Vector3(1.65f, 0.68f, 0.66f), matWoodWarm);
                CreateLocalBox(bin.transform, "CrateRim", new Vector3(0f, 0.70f, 0f), new Vector3(1.74f, 0.08f, 0.72f), matWoodDark);
                for (int k = -1; k <= 1; k++)
                {
                    var prod = CreateLocalBox(bin.transform, $"Produce_{k + 1}", new Vector3(k * 0.44f, 0.78f, 0f), new Vector3(0.36f, 0.24f, 0.38f), northBins[i].fillMat);
                    prod.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            // West inner wall produce crates (X = -14.3, Z = -23.4 & -25.8)
            float[] westZ = { -23.4f, -25.8f };
            for (int i = 0; i < westZ.Length; i++)
            {
                var bin = new GameObject($"WestWallCrate_{i}");
                bin.transform.SetParent(decor.transform, false);
                bin.transform.position = new Vector3(-14.3f, 0.04f, westZ[i]);
                CreateLocalBox(bin.transform, "CrateBox", new Vector3(0f, 0.34f, 0f), new Vector3(0.66f, 0.68f, 1.75f), matWoodWarm);
                CreateLocalBox(bin.transform, "CrateRim", new Vector3(0f, 0.70f, 0f), new Vector3(0.72f, 0.08f, 1.84f), matWoodDark);
                for (int k = -1; k <= 1; k++)
                {
                    var prod = CreateLocalBox(bin.transform, $"Produce_{k + 1}", new Vector3(0f, 0.78f, k * 0.48f), new Vector3(0.38f, 0.24f, 0.36f), i == 0 ? matGreen : matRed);
                    prod.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            // Extra stacked green cash bundle pile right beside East side of Cashier Counter (keeps left side 100% open!)
            Vector3 cashPilePos = new Vector3(6.8f, 0.04f, -22.5f);
            var cashRoot = new GameObject("CashierBonusCashPile");
            cashRoot.transform.SetParent(decor.transform, false);
            cashRoot.transform.position = cashPilePos;
            for (int c = 0; c < 6; c++)
            {
                float bx = (c % 2) * 0.34f - 0.17f;
                float by = 0.08f + (c / 2) * 0.14f;
                var bill = CreateLocalBox(cashRoot.transform, $"CashBill_{c}", new Vector3(bx, by, 0f), new Vector3(0.30f, 0.12f, 0.44f), matCashGreen);
                bill.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // World-space proportional UV-tiled flat ground box (zero UV stretching while sharing ONE material for 100% Static Batching!)
        private static GameObject CreateTiledFlatBox(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, float tileMetersX, float tileMetersZ, bool keepCollider)
        {
            var go = CreateFlatBox(parent, name, pos, size, mat, keepCollider);
            var mf = go.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                Mesh m = UnityEngine.Object.Instantiate(mf.sharedMesh);
                m.name = $"{name}_TiledMesh";
                Vector3[] verts = m.vertices;
                Vector2[] uvs = new Vector2[verts.Length];
                float invX = tileMetersX > 0.01f ? 1f / tileMetersX : 1f;
                float invZ = tileMetersZ > 0.01f ? 1f / tileMetersZ : 1f;
                for (int i = 0; i < verts.Length; i++)
                {
                    float wx = pos.x + verts[i].x * size.x;
                    float wz = pos.z + verts[i].z * size.z;
                    uvs[i] = new Vector2(wx * invX, wz * invZ);
                }
                m.uv = uvs;
                mf.sharedMesh = m;
            }
            return go;
        }

        // Soft rounded cylindrical dirt junction disc with world-projected UVs (eliminates harsh 90-degree square corners!)
        private static GameObject CreateTiledRoundDirtCap(Transform parent, string name, Vector3 pos, float radiusMeters, Material mat, float tileMeters)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(radiusMeters * 2f, 0.01f, radiusMeters * 2f);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            var mf = go.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                Mesh m = UnityEngine.Object.Instantiate(mf.sharedMesh);
                m.name = $"{name}_RoundDirtMesh";
                Vector3[] verts = m.vertices;
                Vector2[] uvs = new Vector2[verts.Length];
                float inv = tileMeters > 0.01f ? 1f / tileMeters : 1f;
                for (int i = 0; i < verts.Length; i++)
                {
                    float wx = pos.x + verts[i].x * radiusMeters * 2f;
                    float wz = pos.z + verts[i].z * radiusMeters * 2f;
                    uvs[i] = new Vector2(wx * inv, wz * inv);
                }
                m.uv = uvs;
                mf.sharedMesh = m;
            }
            return go;
        }

        // World-space proportional UV-tiled vertical wall box (for T_Env_StoneWall_512 on North Low Stone Wall!)
        private static GameObject CreateTiledWallBox(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, float tileMetersU, float tileMetersV, bool keepCollider)
        {
            var go = CreateLocalBox(parent, name, pos, size, mat, keepCollider);
            var mf = go.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                Mesh m = UnityEngine.Object.Instantiate(mf.sharedMesh);
                m.name = $"{name}_WallMesh";
                Vector3[] verts = m.vertices;
                Vector3[] norms = m.normals;
                Vector2[] uvs = new Vector2[verts.Length];
                float invU = tileMetersU > 0.01f ? 1f / tileMetersU : 1f;
                float invV = tileMetersV > 0.01f ? 1f / tileMetersV : 1f;
                for (int i = 0; i < verts.Length; i++)
                {
                    Vector3 n = norms[i];
                    float wx = pos.x + verts[i].x * size.x;
                    float wy = pos.y + verts[i].y * size.y;
                    float wz = pos.z + verts[i].z * size.z;
                    if (Mathf.Abs(n.y) > 0.5f) uvs[i] = new Vector2(wx * invU, wz * invU);
                    else if (Mathf.Abs(n.z) > 0.5f) uvs[i] = new Vector2(wx * invU, wy * invV);
                    else uvs[i] = new Vector2(wz * invU, wy * invV);
                }
                m.uv = uvs;
                mf.sharedMesh = m;
            }
            return go;
        }

        private static void EnforceMeshyHeroTextures512Astc()
        {
            const string heroDir = "Assets/Art/Models/Meshy_Hero";
            if (!Directory.Exists(heroDir)) return;
            AssetDatabase.Refresh();
            string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { heroDir });
            int kept = 0, stripped = 0;
            for (int i = 0; i < texGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(texGuids[i]);
                bool isPbr = path.IndexOf("Normal", StringComparison.OrdinalIgnoreCase) >= 0
                    || path.IndexOf("Metallic", StringComparison.OrdinalIgnoreCase) >= 0
                    || path.IndexOf("Roughness", StringComparison.OrdinalIgnoreCase) >= 0
                    || path.IndexOf("Bump", StringComparison.OrdinalIgnoreCase) >= 0
                    || path.IndexOf("AO", StringComparison.OrdinalIgnoreCase) >= 0;
                if (isPbr) { AssetDatabase.DeleteAsset(path); stripped++; continue; }

                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                bool dirty = false;
                if (imp.maxTextureSize != 512) { imp.maxTextureSize = 512; dirty = true; }
                if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
                if (imp.isReadable) { imp.isReadable = false; dirty = true; }
                if (!imp.sRGBTexture) { imp.sRGBTexture = true; dirty = true; }
                var andSet = imp.GetPlatformTextureSettings("Android");
                if (!andSet.overridden || andSet.maxTextureSize != 512 || andSet.format != TextureImporterFormat.ASTC_6x6) dirty = true;
                if (dirty)
                {
                    SetMobileAstc6x6(imp, 512);
                    imp.SaveAndReimport();
                }
                kept++;
            }

            string[] fbxGuids = AssetDatabase.FindAssets("t:Model", new[] { heroDir });
            for (int i = 0; i < fbxGuids.Length; i++)
            {
                string fbxPath = AssetDatabase.GUIDToAssetPath(fbxGuids[i]);
                var mImp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (mImp == null) continue;
                bool dirty = false;
                if (mImp.isReadable) { mImp.isReadable = false; dirty = true; }
                if (!mImp.bakeAxisConversion) { mImp.bakeAxisConversion = true; dirty = true; }
                if (mImp.materialImportMode != ModelImporterMaterialImportMode.None) { mImp.materialImportMode = ModelImporterMaterialImportMode.None; dirty = true; }
                if (dirty) mImp.SaveAndReimport();
            }
            Debug.Log($"[CozyMow] Meshy_Hero Import Rule applied: {kept}x 512px ASTC 6x6 Albedo (MipMap OFF, Read/Write OFF), PBR stripped={stripped}.");
        }

        private static GameObject GetOrBuildMeshyHeroPrefab(string prefabName, string fbxPath, string albedoPath, float targetSize, float yawDeg, float outlineWidth)
        {
            bool needCutaway = prefabName == "PF_MeshyHero_WorkshopShell";
            ModelImporter cutImp = null;
            bool toggledReadable = false;
            if (needCutaway)
            {
                cutImp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (cutImp != null && !cutImp.isReadable)
                {
                    cutImp.isReadable = true;
                    cutImp.SaveAndReimport();
                    toggledReadable = true;
                }
            }
            try
            {
                GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (fbx == null) return null;
                const string dir = "Assets/Art/Models/Meshy_Hero/Prefabs";
                Directory.CreateDirectory(dir);
                string prefabPath = $"{dir}/{prefabName}.prefab";

                GameObject root = new GameObject(prefabName);
                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                model.name = "Model";
                model.transform.SetParent(root.transform, false);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f) * fbx.transform.localRotation;
                model.transform.localScale = Vector3.one;

                Material mat = CreateTexturedMeshyMat($"Mat_MeshyHero_{prefabName}", albedoPath, outlineWidth, 0.08f);
                ApplyMaterialToRenderers(model, mat);
                foreach (var c in model.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);

                if (TryGetHierarchyBounds(model, out Bounds b))
                {
                    float maxD = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                    if (maxD > 0.001f) model.transform.localScale = Vector3.one * (targetSize / maxD);
                    if (TryGetHierarchyBounds(model, out Bounds b2))
                    {
                        model.transform.localPosition = new Vector3(-b2.center.x, -b2.min.y, -b2.center.z);
                    }
                }
                if (needCutaway)
                {
                    ApplyWorkshopCutawayMesh(model, root.transform);
                }
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                UnityEngine.Object.DestroyImmediate(root);
                return saved;
            }
            finally
            {
                if (toggledReadable && cutImp != null)
                {
                    cutImp.isReadable = false;
                    cutImp.SaveAndReimport();
                }
            }
        }

        private static void ApplyWorkshopCutawayMesh(GameObject model, Transform root)
        {
            if (!TryGetHierarchyBounds(root.gameObject, out Bounds rb)) return;
            var mfs = model.GetComponentsInChildren<MeshFilter>(true);
            int idx = 0;
            for (int i = 0; i < mfs.Length; i++)
            {
                Mesh src = mfs[i].sharedMesh;
                if (src == null || !src.isReadable) continue;
                Matrix4x4 toRoot = root.worldToLocalMatrix * mfs[i].transform.localToWorldMatrix;
                Vector3[] verts = src.vertices;
                int[] tris = src.triangles;
                var keptTris = new List<int>(tris.Length);
                float minY = 0.16f;
                float maxY = rb.size.y * 0.48f;
                float cutX = -rb.size.x * 0.12f;
                float cutZ = -rb.size.z * 0.12f;

                for (int t = 0; t + 2 < tris.Length; t += 3)
                {
                    Vector3 p0 = toRoot.MultiplyPoint3x4(verts[tris[t]]);
                    Vector3 p1 = toRoot.MultiplyPoint3x4(verts[tris[t + 1]]);
                    Vector3 p2 = toRoot.MultiplyPoint3x4(verts[tris[t + 2]]);
                    Vector3 c = (p0 + p1 + p2) * (1f / 3f);
                    bool inCutawayWall = (c.y > minY && c.y < maxY) && (c.x < cutX || c.z < cutZ);
                    if (!inCutawayWall)
                    {
                        keptTris.Add(tris[t]);
                        keptTris.Add(tris[t + 1]);
                        keptTris.Add(tris[t + 2]);
                    }
                }

                Mesh cutMesh = UnityEngine.Object.Instantiate(src);
                cutMesh.name = $"D05_WorkshopShell_Cutaway_{idx}";
                cutMesh.triangles = keptTris.ToArray();
                cutMesh.RecalculateBounds();
                string meshAssetPath = $"Assets/Art/Models/Meshy_Hero/Prefabs/D05_WorkshopShell_Cutaway_{idx}.asset";
                if (AssetDatabase.LoadAssetAtPath<Mesh>(meshAssetPath) != null)
                    AssetDatabase.DeleteAsset(meshAssetPath);
                AssetDatabase.CreateAsset(cutMesh, meshAssetPath);
                mfs[i].sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshAssetPath);
                idx++;
            }
            AssetDatabase.SaveAssets();
        }

        private static GameObject SpawnReusedHeroInstance(Transform parent, string name, GameObject prefab, Vector3 worldPos)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (inst == null) inst = UnityEngine.Object.Instantiate(prefab);
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.position = worldPos;
            return inst;
        }

        private static ParticleSystem AttachWorkshopParticleFx(Transform parent, WorkshopMachineAnimKind kind)
        {
            var fxGo = new GameObject("WorkingFX");
            fxGo.transform.SetParent(parent, false);
            fxGo.transform.localPosition = kind == WorkshopMachineAnimKind.BakeryOven
                ? new Vector3(0.25f, 1.95f, 0f)
                : new Vector3(0f, 1.45f, 0f);
            var ps = fxGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.55f, 1.05f);
            main.startSize = kind == WorkshopMachineAnimKind.BakeryOven
                ? new ParticleSystem.MinMaxCurve(0.18f, 0.30f)
                : new ParticleSystem.MinMaxCurve(0.10f, 0.18f);
            main.startColor = kind == WorkshopMachineAnimKind.CheeseMachine
                ? new Color(1.0f, 0.90f, 0.45f, 0.9f)
                : new Color(1.0f, 1.0f, 1.0f, 0.9f);
            main.maxParticles = 16;
            var em = ps.emission;
            em.rateOverTime = 7f;
            em.enabled = false;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.18f;
            var rend = fxGo.GetComponent<ParticleSystemRenderer>();
            if (rend != null)
            {
                rend.renderMode = ParticleSystemRenderMode.Mesh;
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                rend.mesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                UnityEngine.Object.DestroyImmediate(tmp);
                rend.sharedMaterial = CreateMat($"Mat_FX_{kind}", main.startColor.color, enableOutline: false);
                rend.shadowCastingMode = ShadowCastingMode.Off;
            }
            return ps;
        }

        private static void AttachWindmillBladesSpinner(GameObject windmillModel, Material matWoodDark, Material matWoodWarm)
        {
            Transform bladeNode = null;
            var tfs = windmillModel.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < tfs.Length; i++)
            {
                string n = tfs[i].name;
                if (n.IndexOf("blade", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("wing", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    bladeNode = tfs[i];
                    break;
                }
            }
            if (bladeNode != null && bladeNode != windmillModel.transform)
            {
                bladeNode.gameObject.AddComponent<WindmillBladesSpinner>().Configure(Vector3.forward, 38f);
                return;
            }

            // Split the 4 baked Meshy blades out of A03_Windmill single mesh into BladesPivot (zero duplicate procedural blades!)
            const string towerMeshPath = "Assets/_Game/Art/Models/Stage1/Meshes/A03_Windmill_Tower.asset";
            const string bladesMeshPath = "Assets/_Game/Art/Models/Stage1/Meshes/A03_Windmill_Blades.asset";
            const string fbxPath = "Assets/Art/Models/Meshy_Hero/A03_Windmill.fbx";

            var mf = windmillModel.GetComponentInChildren<MeshFilter>(true);
            var mr = windmillModel.GetComponentInChildren<MeshRenderer>(true);
            if (mf == null || mf.sharedMesh == null || !TryGetHierarchyBounds(windmillModel, out Bounds wb)) return;

            Transform rootParent = windmillModel.transform.parent != null ? windmillModel.transform.parent : windmillModel.transform;
            Vector3 hubWorld = new Vector3(wb.center.x, wb.min.y + wb.size.y * 0.70f, wb.min.z + wb.size.z * 0.16f);

            Mesh towerMesh = AssetDatabase.LoadAssetAtPath<Mesh>(towerMeshPath);
            Mesh bladesMesh = AssetDatabase.LoadAssetAtPath<Mesh>(bladesMeshPath);
            if (towerMesh == null || bladesMesh == null)
            {
                var mImp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                bool toggled = false;
                if (mImp != null && !mImp.isReadable) { mImp.isReadable = true; mImp.SaveAndReimport(); toggled = true; }
                try
                {
                    Mesh src = mf.sharedMesh;
                    Vector3[] verts = src.vertices;
                    Vector2[] uvs = src.uv;
                    int[] tris = src.triangles;
                    Matrix4x4 l2w = mf.transform.localToWorldMatrix;
                    Matrix4x4 w2l = mf.transform.worldToLocalMatrix;
                    Vector3 hubLocal = w2l.MultiplyPoint3x4(hubWorld);

                    float frontCutZ = wb.min.z + wb.size.z * 0.25f;
                    float minBladeY = wb.min.y + wb.size.y * 0.36f;

                    var towerTris = new List<int>(tris.Length);
                    var bladeTris = new List<int>(tris.Length / 4);
                    for (int t = 0; t + 2 < tris.Length; t += 3)
                    {
                        Vector3 p0 = l2w.MultiplyPoint3x4(verts[tris[t]]);
                        Vector3 p1 = l2w.MultiplyPoint3x4(verts[tris[t + 1]]);
                        Vector3 p2 = l2w.MultiplyPoint3x4(verts[tris[t + 2]]);
                        Vector3 c = (p0 + p1 + p2) * (1f / 3f);
                        bool isBlade = c.z < frontCutZ && c.y > minBladeY;
                        if (isBlade) { bladeTris.Add(tris[t]); bladeTris.Add(tris[t + 1]); bladeTris.Add(tris[t + 2]); }
                        else         { towerTris.Add(tris[t]); towerTris.Add(tris[t + 1]); towerTris.Add(tris[t + 2]); }
                    }

                    Directory.CreateDirectory("Assets/_Game/Art/Models/Stage1/Meshes");
                    towerMesh = new Mesh { name = "A03_Windmill_Tower", vertices = verts, uv = uvs, triangles = towerTris.ToArray() };
                    towerMesh.RecalculateNormals(); towerMesh.RecalculateBounds();
                    if (File.Exists(towerMeshPath)) AssetDatabase.DeleteAsset(towerMeshPath);
                    AssetDatabase.CreateAsset(towerMesh, towerMeshPath);

                    // Offset blade vertices around hubLocal so BladesPivot rotates cleanly at hubWorld
                    var bVerts = new Vector3[verts.Length];
                    for (int i = 0; i < verts.Length; i++) bVerts[i] = verts[i] - hubLocal;
                    bladesMesh = new Mesh { name = "A03_Windmill_Blades", vertices = bVerts, uv = uvs, triangles = bladeTris.ToArray() };
                    bladesMesh.RecalculateNormals(); bladesMesh.RecalculateBounds();
                    if (File.Exists(bladesMeshPath)) AssetDatabase.DeleteAsset(bladesMeshPath);
                    AssetDatabase.CreateAsset(bladesMesh, bladesMeshPath);
                }
                finally
                {
                    if (toggled && mImp != null) { mImp.isReadable = false; mImp.SaveAndReimport(); }
                }
            }

            mf.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(towerMeshPath);

            var pivot = new GameObject("BladesPivot");
            pivot.transform.SetParent(rootParent, false);
            pivot.transform.position = hubWorld;
            pivot.transform.rotation = mf.transform.rotation;
            pivot.transform.localScale = mf.transform.lossyScale;

            var bmf = pivot.AddComponent<MeshFilter>();
            bmf.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(bladesMeshPath);
            var bmr = pivot.AddComponent<MeshRenderer>();
            if (mr != null) bmr.sharedMaterials = mr.sharedMaterials;
            bmr.shadowCastingMode = ShadowCastingMode.Off;

            pivot.AddComponent<WindmillBladesSpinner>().Configure(Vector3.forward, 38f);
        }

        private static void EnforceEnvironmentTextures512Astc()
        {
            const string envDir = "Assets/_Game/Art/Textures/Environment";
            if (!Directory.Exists(envDir)) return;
            AssetDatabase.Refresh();
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { envDir });
            int count = 0;
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                bool isMacro = path.EndsWith("T_Map_MacroAlbedo.png", StringComparison.OrdinalIgnoreCase);
                bool isSplat = path.EndsWith("T_Map_SplatMask.png", StringComparison.OrdinalIgnoreCase);
                bool isDetail = path.EndsWith("T_Env_GrassBase_512.png", StringComparison.OrdinalIgnoreCase)
                    || path.EndsWith("T_Env_DirtPath_512.png", StringComparison.OrdinalIgnoreCase)
                    || path.EndsWith("T_Env_Cobblestone_512.png", StringComparison.OrdinalIgnoreCase);
                int targetMax = isMacro ? 2048 : 512;
                TextureWrapMode targetWrap = (isMacro || isSplat) ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                bool targetSrgb = !isSplat;
                bool targetMip = !isSplat; // Keep mipmaps + -0.5 bias + Aniso 4 on Macro & Details for crisp 50-deg oblique filtering!
                int targetAniso = (isMacro || isDetail) ? 4 : 1;
                float targetBias = isMacro ? -0.5f : 0f;

                bool dirty = false;
                if (imp.maxTextureSize != targetMax) { imp.maxTextureSize = targetMax; dirty = true; }
                if (imp.wrapMode != targetWrap) { imp.wrapMode = targetWrap; dirty = true; }
                if (imp.isReadable) { imp.isReadable = false; dirty = true; }
                if (imp.sRGBTexture != targetSrgb) { imp.sRGBTexture = targetSrgb; dirty = true; }
                if (imp.mipmapEnabled != targetMip) { imp.mipmapEnabled = targetMip; dirty = true; }
                if (imp.anisoLevel != targetAniso) { imp.anisoLevel = targetAniso; dirty = true; }
                if (Mathf.Abs(imp.mipMapBias - targetBias) > 0.01f) { imp.mipMapBias = targetBias; dirty = true; }
                if (imp.textureType != TextureImporterType.Default) { imp.textureType = TextureImporterType.Default; dirty = true; }
                var andSet = imp.GetPlatformTextureSettings("Android");
                if (!andSet.overridden || andSet.maxTextureSize != targetMax || andSet.format != TextureImporterFormat.ASTC_6x6) dirty = true;
                if (dirty)
                {
                    SetMobileAstc6x6(imp, targetMax);
                    imp.SaveAndReimport();
                }
                count++;
            }
            Debug.Log($"[CozyMow] Locked {count} Environment textures (MacroAlbedo=2048 Aniso4 Bias-0.5 ASTC6x6, SplatMask=512 Clamp Linear, Seamless=512 Aniso4 Repeat).");
        }

        private static Material CreateOrLoadDynamicGroundMat(Texture2D macroAlbedo)
        {
            const string matPath = ArtMatRoot + "/Mat_S1_DynamicGround.mat";
            Shader sh = Shader.Find("CozyRanch/URP/DynamicGround") ?? Shader.Find("CozyMow/RanchTerrainBlend") ?? Shader.Find("CozyMow/CozyLowPolyToon");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != sh)
            {
                mat.shader = sh;
            }
            if (macroAlbedo != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", macroAlbedo);
            if (mat.HasProperty("_GrassColorA")) mat.SetColor("_GrassColorA", new Color(1.03f, 1.03f, 1.00f, 1f));
            if (mat.HasProperty("_GrassColorB")) mat.SetColor("_GrassColorB", new Color(0.94f, 0.96f, 0.92f, 1f));
            if (mat.HasProperty("_ChickenDirtA")) mat.SetColor("_ChickenDirtA", new Color(0.84f, 0.67f, 0.39f, 1f));
            if (mat.HasProperty("_ChickenDirtB")) mat.SetColor("_ChickenDirtB", new Color(0.79f, 0.62f, 0.36f, 1f));
            if (mat.HasProperty("_PastureColor")) mat.SetColor("_PastureColor", new Color(0.60f, 0.77f, 0.24f, 1f));
            if (mat.HasProperty("_PastureTrample")) mat.SetColor("_PastureTrample", new Color(0.76f, 0.68f, 0.40f, 1f));
            if (mat.HasProperty("_CornerRadius")) mat.SetFloat("_CornerRadius", 0.85f);
            if (mat.HasProperty("_EdgeSoftness")) mat.SetFloat("_EdgeSoftness", 0.10f);
            if (mat.HasProperty("_EdgeNoiseAmp")) mat.SetFloat("_EdgeNoiseAmp", 0.18f);
            if (mat.HasProperty("_NoiseScale")) mat.SetFloat("_NoiseScale", 0.80f);
            if (mat.HasProperty("_ShadowTint")) mat.SetColor("_ShadowTint", new Color(0.36f, 0.48f, 0.78f, 1f));
            if (mat.HasProperty("_ShadowStrength")) mat.SetFloat("_ShadowStrength", 0.72f);
            // Initialize LV.1 East-anchored bounds (-0.45f, 5.2m height) for Chicken (+5.1), Sheep (+12.2), Cow (+19.2)
            if (mat.HasProperty("_ChickenRect")) mat.SetVector("_ChickenRect", new Vector4(-4.45f, 5.10f, 4.0f, 2.6f));
            if (mat.HasProperty("_SheepRect"))   mat.SetVector("_SheepRect",   new Vector4(-4.45f, 12.20f, 4.0f, 2.6f));
            if (mat.HasProperty("_CowRect"))     mat.SetVector("_CowRect",     new Vector4(-4.45f, 19.20f, 4.0f, 2.6f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrLoadMacroTerrainMat(Texture2D macroAlbedo, Texture2D splatMask, Texture2D detailDirt, Texture2D detailGrass, Texture2D detailCobble)
        {
            const string matPath = ArtMatRoot + "/Mat_S1_RanchTerrainBlend.mat";
            Shader sh = Shader.Find("CozyMow/RanchTerrainBlend");
            if (sh == null) sh = Shader.Find("CozyMow/CozyLowPolyToon");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != sh)
            {
                mat.shader = sh;
            }
            if (macroAlbedo != null && mat.HasProperty("_MacroAlbedo")) mat.SetTexture("_MacroAlbedo", macroAlbedo);
            if (splatMask != null && mat.HasProperty("_SplatMask")) mat.SetTexture("_SplatMask", splatMask);
            if (detailDirt != null && mat.HasProperty("_DetailDirt")) mat.SetTexture("_DetailDirt", detailDirt);
            if (detailGrass != null && mat.HasProperty("_DetailGrass")) mat.SetTexture("_DetailGrass", detailGrass);
            if (detailCobble != null && mat.HasProperty("_DetailCobble")) mat.SetTexture("_DetailCobble", detailCobble);
            if (mat.HasProperty("_SplatST")) mat.SetVector("_SplatST", new Vector4(1f, 1f, 0f, 0f));
            if (mat.HasProperty("_DetailTiling")) mat.SetVector("_DetailTiling", new Vector4(20f, 35.56f, 0f, 0f));
            if (mat.HasProperty("_DetailStrength")) mat.SetFloat("_DetailStrength", 0.50f);
            if (mat.HasProperty("_ShadowColor")) mat.SetColor("_ShadowColor", new Color(0.518f, 0.659f, 0.769f, 1f)); // #84A8C4 cool sky-blue shadow
            if (mat.HasProperty("_TerrainShadowStrength")) mat.SetFloat("_TerrainShadowStrength", 0.32f);
            if (mat.HasProperty("_Brightness")) mat.SetFloat("_Brightness", 1.02f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject CreateMacroTerrainPlane(Transform parent, string name, float width, float length, float y, float zOffset, Material mat)
        {
            const string meshPath = "Assets/_Game/Art/Models/Environment/PlanD_MacroTerrainPlane.asset";
            Directory.CreateDirectory(Path.GetDirectoryName(meshPath));
            Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (m == null)
            {
                m = new Mesh { name = "PlanD_MacroTerrainPlane" };
                float hw = width * 0.5f;
                float hl = length * 0.5f;
                m.vertices = new[]
                {
                    new Vector3(-hw, 0f, -hl),
                    new Vector3( hw, 0f, -hl),
                    new Vector3(-hw, 0f,  hl),
                    new Vector3( hw, 0f,  hl)
                };
                m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
                m.uv = new[]
                {
                    new Vector2(0f, 0f),
                    new Vector2(1f, 0f),
                    new Vector2(0f, 1f),
                    new Vector2(1f, 1f)
                };
                m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
                m.RecalculateBounds();
                AssetDatabase.CreateAsset(m, meshPath);
                AssetDatabase.SaveAssets();
            }

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0f, y, zOffset);
            go.isStatic = true;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;

            var pgCtrl = go.AddComponent<PenGroundController>();
            var so = new SerializedObject(pgCtrl);
            so.FindProperty("groundRenderer").objectReferenceValue = mr;
            so.ApplyModifiedPropertiesWithoutUndo();
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(width, 0.04f, length);
            col.center = new Vector3(0f, -0.02f, 0f);
            return go;
        }

        private static GameObject CreateRoundedCobblestonePlaza(Transform parent, string name, Vector3 pos, float width, float length, float cornerRadius, Material mat)
        {
            const string meshPath = "Assets/_Game/Art/Models/Environment/A09_CobblestonePlaza_Mesh.asset";
            Directory.CreateDirectory(Path.GetDirectoryName(meshPath));
            Mesh m = new Mesh { name = "A09_CobblestonePlaza" };
            var verts = new List<Vector3> { Vector3.zero };
            var uvs = new List<Vector2> { new Vector2(0.5f * width / 2.5f, 0.5f * length / 2.5f) };
            float hw = width * 0.5f;
            float hl = length * 0.5f;
            float r = Mathf.Min(cornerRadius, Mathf.Min(hw, hl) * 0.45f);
            const int arcSegs = 6;
            Vector2[] cornerCenters =
            {
                new Vector2( hw - r,  hl - r),
                new Vector2(-hw + r,  hl - r),
                new Vector2(-hw + r, -hl + r),
                new Vector2( hw - r, -hl + r)
            };
            float[] startAngles = { 0f, Mathf.PI * 0.5f, Mathf.PI, Mathf.PI * 1.5f };
            for (int c = 0; c < 4; c++)
            {
                for (int s = 0; s <= arcSegs; s++)
                {
                    float a = startAngles[c] + (Mathf.PI * 0.5f) * (s / (float)arcSegs);
                    float vx = cornerCenters[c].x + Mathf.Cos(a) * r;
                    float vz = cornerCenters[c].y + Mathf.Sin(a) * r;
                    verts.Add(new Vector3(vx, 0f, vz));
                    uvs.Add(new Vector2((vx + hw) / 2.5f, (vz + hl) / 2.5f));
                }
            }
            var tris = new List<int>();
            int ringCount = verts.Count - 1;
            for (int i = 1; i <= ringCount; i++)
            {
                int next = i < ringCount ? i + 1 : 1;
                tris.Add(0);
                tris.Add(next);
                tris.Add(i);
            }
            var norms = new Vector3[verts.Count];
            for (int i = 0; i < norms.Length; i++) norms[i] = Vector3.up;
            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null) AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(m, meshPath);
            AssetDatabase.SaveAssets();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.isStatic = true;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return go;
        }

        private static void ScatterPenCornerTuftsAndPebbles(Transform parent, string key, float eastFixedX, float penZ, Material matGrass, Material matHay)
        {
            Material matStone = AssetDatabase.LoadAssetAtPath<Material>(ArtMatRoot + "/Mat_S1_StonePath.mat") ?? matGrass;
            Material matGoldenStraw = CreateMat("Mat_S1_GoldenStraw", new Color(0.88f, 0.75f, 0.35f), enableOutline: false);

            // Build flattened 7-sided irregular low-poly rounded pebble mesh (14 Tris)
            Mesh pebbleMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Art/Models/Stage1/Meshes/Mesh_LowPolyPebble.asset");
            if (pebbleMesh == null)
            {
                pebbleMesh = new Mesh { name = "Mesh_LowPolyPebble" };
                const int sides = 7;
                var pVerts = new Vector3[sides + 2];
                pVerts[0] = new Vector3(0f, 0.08f, 0f); // top center
                pVerts[sides + 1] = new Vector3(0f, 0f, 0f); // bottom center
                float[] rads = { 0.14f, 0.11f, 0.15f, 0.12f, 0.13f, 0.10f, 0.14f };
                for (int s = 0; s < sides; s++)
                {
                    float ang = (s / (float)sides) * Mathf.PI * 2f;
                    pVerts[s + 1] = new Vector3(Mathf.Cos(ang) * rads[s], 0.02f, Mathf.Sin(ang) * rads[s] * 0.82f);
                }
                var pTris = new List<int>(sides * 3);
                for (int s = 0; s < sides; s++)
                {
                    int next = (s + 1) % sides;
                    pTris.Add(0); pTris.Add(next + 1); pTris.Add(s + 1);
                }
                pebbleMesh.vertices = pVerts;
                pebbleMesh.triangles = pTris.ToArray();
                pebbleMesh.RecalculateNormals();
                pebbleMesh.RecalculateBounds();
                Directory.CreateDirectory("Assets/_Game/Art/Models/Stage1/Meshes");
                AssetDatabase.CreateAsset(pebbleMesh, "Assets/_Game/Art/Models/Stage1/Meshes/Mesh_LowPolyPebble.asset");
            }

            Mesh tuftMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Art/Models/Stage1/Meshes/Mesh_PenTuft_12Tris.asset");
            if (tuftMesh == null)
            {
                // 12-Tris 3-blade low-poly grass tuft
                tuftMesh = new Mesh { name = "Mesh_PenTuft_12Tris" };
                tuftMesh.vertices = new[]
                {
                    new Vector3(-0.08f, 0f, 0f), new Vector3(0.08f, 0f, 0f), new Vector3(0f, 0.34f, 0.04f),
                    new Vector3(0f, 0f, -0.08f), new Vector3(0f, 0f, 0.08f), new Vector3(0.05f, 0.30f, -0.02f),
                    new Vector3(-0.06f, 0f, -0.06f), new Vector3(0.06f, 0f, 0.06f), new Vector3(-0.05f, 0.26f, 0.03f)
                };
                tuftMesh.triangles = new[] { 0, 2, 1, 1, 2, 0, 3, 5, 4, 4, 5, 3, 6, 8, 7, 7, 8, 6 };
                tuftMesh.RecalculateNormals();
                tuftMesh.RecalculateBounds();
                Directory.CreateDirectory("Assets/_Game/Art/Models/Stage1/Meshes");
                AssetDatabase.CreateAsset(tuftMesh, "Assets/_Game/Art/Models/Stage1/Meshes/Mesh_PenTuft_12Tris.asset");
            }

            if (key == "Cow" || key == "Sheep")
            {
                // 5 dark-green low-poly grass tufts inside Cow/Sheep pens near inner corners & fence edges
                Vector3[] innerTufts = new[]
                {
                    new Vector3(eastFixedX - 0.55f, 0.02f, penZ + 2.05f),
                    new Vector3(eastFixedX - 0.55f, 0.02f, penZ - 2.05f),
                    new Vector3(eastFixedX - 7.45f, 0.02f, penZ + 2.05f),
                    new Vector3(eastFixedX - 7.45f, 0.02f, penZ - 2.05f),
                    new Vector3(eastFixedX - 3.60f, 0.02f, penZ + 2.15f),
                };
                for (int i = 0; i < innerTufts.Length; i++)
                {
                    var go = new GameObject($"PenInnerTuft_{key}_{i}");
                    go.transform.SetParent(parent, false);
                    go.transform.position = innerTufts[i];
                    go.transform.localRotation = Quaternion.Euler(0f, i * 67f, 0f);
                    go.transform.localScale = Vector3.one * (0.95f + (i % 2) * 0.25f);
                    go.AddComponent<MeshFilter>().sharedMesh = tuftMesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = matGrass;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                }
            }
            else if (key == "Chicken")
            {
                // 4 small pebbles & 5 scattered hay wisps inside Chicken pen to ground fence/dirt seam
                Vector3[] innerPebbles = new[]
                {
                    new Vector3(eastFixedX - 0.70f, 0.035f, penZ + 1.95f),
                    new Vector3(eastFixedX - 7.25f, 0.035f, penZ - 1.90f),
                    new Vector3(eastFixedX - 6.80f, 0.030f, penZ + 1.85f),
                    new Vector3(eastFixedX - 2.40f, 0.035f, penZ - 2.00f),
                };
                for (int i = 0; i < innerPebbles.Length; i++)
                {
                    var p = new GameObject($"ChickenInnerPebble_{i}");
                    p.transform.SetParent(parent, false);
                    p.transform.position = new Vector3(innerPebbles[i].x, 0.015f, innerPebbles[i].z);
                    p.transform.localRotation = Quaternion.Euler(0f, 47f * i, 0f);
                    p.transform.localScale = new Vector3(1.1f + (i % 2) * 0.25f, 0.75f, 0.95f);
                    p.AddComponent<MeshFilter>().sharedMesh = pebbleMesh;
                    var mr = p.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = matStone;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    GameObjectUtility.SetStaticEditorFlags(p, StaticEditorFlags.BatchingStatic);
                }

                Vector3[] hayWisps = new[]
                {
                    new Vector3(eastFixedX - 1.35f, 0.022f, penZ + 1.25f),
                    new Vector3(eastFixedX - 2.80f, 0.022f, penZ - 1.35f),
                    new Vector3(eastFixedX - 5.10f, 0.022f, penZ + 0.15f),
                    new Vector3(eastFixedX - 6.60f, 0.022f, penZ - 0.90f),
                    new Vector3(eastFixedX - 3.90f, 0.022f, penZ + 1.60f),
                };
                for (int i = 0; i < hayWisps.Length; i++)
                {
                    var h = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    h.name = $"ChickenScatteredHay_{i}";
                    UnityEngine.Object.DestroyImmediate(h.GetComponent<Collider>());
                    h.transform.SetParent(parent, false);
                    h.transform.position = hayWisps[i];
                    h.transform.localRotation = Quaternion.Euler(2f, 28f * i + 15f, (i % 2 == 0 ? 1.5f : -1.5f));
                    h.transform.localScale = new Vector3(0.44f, 0.025f, 0.09f);
                    var mr = h.GetComponent<MeshRenderer>();
                    mr.sharedMaterial = matGoldenStraw;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    GameObjectUtility.SetStaticEditorFlags(h, StaticEditorFlags.BatchingStatic);
                }
            }

            Vector3[] pebbleOffsets = new[]
            {
                new Vector3(eastFixedX - 10.6f, 0.015f, penZ - 1.45f),
                new Vector3(eastFixedX - 10.9f, 0.015f, penZ - 1.65f),
            };
            for (int i = 0; i < pebbleOffsets.Length; i++)
            {
                var p = new GameObject($"PenPebble_{key}_{i}");
                p.transform.SetParent(parent, false);
                p.transform.position = pebbleOffsets[i];
                p.transform.localRotation = Quaternion.Euler(0f, 35f * i, 0f);
                p.transform.localScale = new Vector3(1.15f, 0.8f, 1.0f);
                p.AddComponent<MeshFilter>().sharedMesh = pebbleMesh;
                var mr = p.AddComponent<MeshRenderer>();
                mr.sharedMaterial = matStone;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(p, StaticEditorFlags.BatchingStatic);
            }
        }

        private static GameObject CreateChickenPenMudDecal(Transform parent, string name, Vector3 pos, float width, float depth)
        {
            const string texPath = "Assets/_Game/Art/Textures/Stage1/T_S1_ChickenMudDecal.png";
            const string matPath = ArtMatRoot + "/Mat_S1_ChickenMudDecal.mat";
            Directory.CreateDirectory(Path.GetDirectoryName(texPath));
            if (!File.Exists(texPath))
            {
                const int sz = 128;
                var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float u = (x / (float)(sz - 1)) * 2f - 1f;
                        float v = (y / (float)(sz - 1)) * 2f - 1f;
                        float edge = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v));
                        float rad = Mathf.Sqrt(u * u + v * v);
                        float organic = Mathf.Sin(u * 4.2f) * 0.06f + Mathf.Cos(v * 3.7f) * 0.06f;
                        float d = Mathf.Lerp(edge, rad, 0.45f) + organic;
                        float alpha = Mathf.SmoothStep(1.02f, 0.58f, d) * 0.72f;
                        float grain = (Mathf.PerlinNoise(x * 0.14f, y * 0.14f) - 0.5f) * 0.10f;
                        tex.SetPixel(x, y, new Color(0.84f + grain, 0.68f + grain * 0.8f, 0.42f + grain * 0.5f, alpha));
                    }
                }
                tex.Apply();
                File.WriteAllBytes(texPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(texPath);
                var imp = AssetImporter.GetAtPath(texPath) as TextureImporter;
                if (imp != null)
                {
                    imp.alphaIsTransparency = true;
                    imp.wrapMode = TextureWrapMode.Clamp;
                    imp.maxTextureSize = 256;
                    imp.isReadable = false;
                    SetMobileAstc6x6(imp, 256);
                    imp.SaveAndReimport();
                }
            }
            Texture2D decalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, matPath); }
            else mat.shader = sh;
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = (int)RenderQueue.Transparent - 10;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", decalTex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);

            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            q.transform.SetParent(parent, false);
            q.transform.position = pos;
            q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            q.transform.localScale = new Vector3(width, depth, 1f);
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            var mr = q.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return q;
        }

        private static void AttachFenceContactAO(Transform parent, string name, Vector3 center, float width, float depth, Material matBlob)
        {
            if (matBlob == null) return;
            var aoRoot = new GameObject(name);
            aoRoot.transform.SetParent(parent, false);
            aoRoot.transform.position = new Vector3(center.x, 0.021f, center.z);
            (Vector3 lp, Vector3 sc)[] strips =
            {
                (new Vector3(0f, 0f,  depth * 0.5f), new Vector3(width + 0.4f, 0.55f, 1f)),
                (new Vector3(0f, 0f, -depth * 0.5f), new Vector3(width + 0.4f, 0.55f, 1f)),
                (new Vector3(-width * 0.5f, 0f, 0f), new Vector3(0.55f, depth + 0.4f, 1f)),
                (new Vector3( width * 0.5f, 0f, 0f), new Vector3(0.55f, depth + 0.4f, 1f))
            };
            for (int i = 0; i < strips.Length; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = $"BlobShadow_FenceAO_{i}";
                q.transform.SetParent(aoRoot.transform, false);
                q.transform.localPosition = strips[i].lp;
                q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                q.transform.localScale = strips[i].sc;
                UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
                var mr = q.GetComponent<MeshRenderer>();
                mr.sharedMaterial = matBlob;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }

        private static Transform BuildNortheastWindmillAndPortalRing(Transform parent, Vector3 windmillPos, Vector3 ringPos,
            Material matCream, Material matRoofRed, Material matWoodWarm, Material matWoodDark, Material matPadGold)
        {
            var wm = new GameObject("NE_Stage2_Windmill");
            wm.transform.SetParent(parent, false);
            wm.transform.position = windmillPos;

            // A03_Windmill: Meshy_Hero Countryside Windmill (3.5x3.5 footprint, blades facing Southwest!)
            var meshyWm = PlacePrefabWithFallback(wm.transform, "MeshyWindmillNE",
                "Assets/Art/Models/Meshy_Hero/A03_Windmill.fbx",
                "Assets/_Game/Art/Models/Meshy/03_MachinesAndBuildings/28_WindmillNE.fbx",
                Vector3.zero, 5.2f, 225f, localSpace: true);
            if (meshyWm != null)
            {
                Material matWm = CreateTexturedMeshyMat("Mat_MeshyHero_A03_Windmill",
                    "Assets/Art/Models/Meshy_Hero/A03_Windmill_Albedo.png", 0.014f, 0.08f);
                ApplyMaterialToRenderers(meshyWm, matWm);
                AttachWindmillBladesSpinner(meshyWm, matWoodDark, matWoodWarm);
                CreateNightWindowQuad(wm.transform, "WindowGlow_Night", new Vector3(-0.55f, 2.55f, -0.78f), Quaternion.Euler(0f, 225f, 0f), new Vector3(0.42f, 0.52f, 1f));
            }
            else
            {
                CreateLocalCyl(wm.transform, "TowerBase", new Vector3(0f, 1.8f, 0f), new Vector3(2.8f, 1.8f, 2.8f), matCream);
                CreateLocalCyl(wm.transform, "TowerMid", new Vector3(0f, 4.2f, 0f), new Vector3(2.2f, 1.4f, 2.2f), matCream);
                CreateLocalCyl(wm.transform, "RoofCap", new Vector3(0f, 5.9f, 0f), new Vector3(2.4f, 0.9f, 2.4f), matRoofRed);
            }
            AddFittedBoxCollider(wm, 0.85f, 4.5f);

            // Stage 2 Rotating Golden Portal Ring in front of Windmill Door (lights up at 5-Star Ranch!)
            var ring = new GameObject("Windmill_Stage2_Ring");
            ring.transform.SetParent(parent, false);
            ring.transform.position = ringPos;
            for (int s = 0; s < 12; s++)
            {
                float ang = s * 30f * Mathf.Deg2Rad;
                var seg = CreateLocalBox(ring.transform, $"RingSeg_{s}", new Vector3(Mathf.Cos(ang) * 1.35f, 0.06f, Mathf.Sin(ang) * 1.35f),
                    new Vector3(0.62f, 0.08f, 0.22f), matPadGold);
                seg.transform.localRotation = Quaternion.Euler(0f, -s * 30f + 90f, 0f);
                seg.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            ring.SetActive(false);
            return ring.transform;
        }

        private static GameObject CreateLocalBox(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!keepCollider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static void AddWorldBoxCollider(Transform parent, string name, Vector3 worldCenter, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldCenter;
            var col = go.AddComponent<BoxCollider>();
            col.center = Vector3.zero;
            col.size = size;
        }

        /// <summary>
        /// Attaches a lightweight world-aligned BoxCollider child fitted to a prefab's rendered bounds.
        /// Never uses MeshCollider (WebGL mobile redline). Automatically toggles with target.SetActive().
        /// </summary>
        private static void AddFittedBoxCollider(GameObject target, float shrinkXZ = 0.88f, float heightOverride = 2.2f)
        {
            if (target == null || !TryGetHierarchyBounds(target, out Bounds b)) return;
            var colGo = new GameObject("ColliderBox");
            colGo.transform.SetParent(target.transform, false);
            colGo.transform.position = new Vector3(b.center.x, b.min.y + heightOverride * 0.5f, b.center.z);
            colGo.transform.rotation = Quaternion.identity;
            Vector3 ls = target.transform.lossyScale;
            colGo.transform.localScale = new Vector3(
                Mathf.Abs(ls.x) > 0.0001f ? 1f / ls.x : 1f,
                Mathf.Abs(ls.y) > 0.0001f ? 1f / ls.y : 1f,
                Mathf.Abs(ls.z) > 0.0001f ? 1f / ls.z : 1f);
            var col = colGo.AddComponent<BoxCollider>();
            col.center = Vector3.zero;
            col.size = new Vector3(Mathf.Max(0.4f, b.size.x * shrinkXZ), heightOverride, Mathf.Max(0.4f, b.size.z * shrinkXZ));
        }

        private static GameObject CreateLocalCyl(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat, Quaternion? localRot = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            if (localRot.HasValue) go.transform.localRotation = localRot.Value;
            go.transform.localScale = localScale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject PlacePrefabWithFallback(
            Transform parent, string objName, string primaryPath, string fallbackPath,
            Vector3 position, float targetSizeMeters, float yawDeg, bool localSpace = false)
        {
            GameObject primary = AssetDatabase.LoadAssetAtPath<GameObject>(primaryPath);
            string chosenPath = primary != null ? primaryPath : fallbackPath;
            return PlacePrefabFit(parent, objName, chosenPath, position, targetSizeMeters, yawDeg, localSpace);
        }

        private static Transform[] BuildHayBalePile(Transform parent, Vector3 center)
        {
            var pileRoot = new GameObject("FeedZoneHayPile");
            pileRoot.transform.SetParent(parent);
            pileRoot.transform.position = center;

            Transform[] bales = new Transform[8];
            Vector3[] offsets =
            {
                new Vector3(-0.7f, 0f, -0.35f), new Vector3(0.0f, 0f, -0.35f), new Vector3(0.7f, 0f, -0.35f),
                new Vector3(-0.7f, 0f,  0.35f), new Vector3(0.0f, 0f,  0.35f), new Vector3(0.7f, 0f,  0.35f),
                new Vector3(-0.35f, 0.55f, 0f), new Vector3(0.35f, 0.55f, 0f)
            };
            for (int i = 0; i < bales.Length; i++)
            {
                var go = PlacePrefabFit(pileRoot.transform, $"HayBale_{i}",
                    "Assets/ThirdParty/Farm Life/Content/Prefabs/Crops/Hay_1.prefab",
                    offsets[i], 0.85f, (i % 3) * 18f, localSpace: true);
                if (go == null)
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.transform.SetParent(pileRoot.transform, false);
                    go.transform.localPosition = offsets[i] + Vector3.up * 0.25f;
                    go.transform.localScale = new Vector3(0.65f, 0.45f, 0.55f);
                    UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
                }
                go.SetActive(i < 4);
                bales[i] = go.transform;
            }
            return bales;
        }

        /// <summary>
        /// Builds a crisp ultra-low-poly caramel-wood ranch rail fence (<= 48 tris per ~2.4m span; total ranch fences ~3.8k tris incl. Outline!).
        /// Replaces heavy 167-tri ThirdParty segments (previously 51k tris) while preserving the iconic double-rail + X-post ranch look.
        /// </summary>
        private static void BuildFenceLine(Transform parent, string name, Vector3 start, Vector3 end, float segLen)
        {
            var group = new GameObject(name);
            group.transform.SetParent(parent);
            Vector3 delta = end - start;
            float dist = delta.magnitude;
            if (dist < 0.2f) return;

            float spanTarget = Mathf.Max(2.35f, segLen);
            int count = Mathf.Max(1, Mathf.RoundToInt(dist / spanTarget));
            float actualStep = dist / count;
            Quaternion lineRot = Quaternion.LookRotation(delta.normalized, Vector3.up);
            Material caramelMat = CreateMat("Mat_S1_FenceCaramel", new Color(0.620f, 0.415f, 0.225f), enableOutline: true, outlineWidth: 0.008f, outlineZBias: 0.06f);

            // 2 continuous horizontal rails spanning the entire fence line (only 24 tris total!)
            var railTop = CreateLocalBox(group.transform, "RailTop", (start + end) * 0.5f + Vector3.up * 0.86f, new Vector3(0.11f, 0.13f, dist), caramelMat);
            railTop.transform.rotation = lineRot;
            var railMid = CreateLocalBox(group.transform, "RailMid", (start + end) * 0.5f + Vector3.up * 0.44f, new Vector3(0.11f, 0.13f, dist), caramelMat);
            railMid.transform.rotation = lineRot;

            // Vertical fence posts at each span boundary + crisp angled brace per span (only 12 tris per post/brace!)
            for (int i = 0; i <= count; i++)
            {
                Vector3 p = Vector3.Lerp(start, end, i / (float)count);
                var post = CreateLocalBox(group.transform, $"Post_{i}", p + Vector3.up * 0.54f, new Vector3(0.18f, 1.08f, 0.18f), caramelMat);
                post.transform.rotation = lineRot;
            }
            for (int i = 0; i < count; i++)
            {
                Vector3 mid = Vector3.Lerp(start, end, (i + 0.5f) / count) + Vector3.up * 0.65f;
                float diagLen = Mathf.Sqrt(actualStep * actualStep * 0.72f + 0.44f * 0.44f);
                var brace = CreateLocalBox(group.transform, $"Brace_{i}", mid, new Vector3(0.08f, 0.09f, diagLen), caramelMat);
                brace.transform.rotation = lineRot * Quaternion.Euler((i % 2 == 0 ? 15f : -15f), 0f, 0f);
            }

            // Single lightweight BoxCollider spanning the entire fence line
            var fenceColGo = new GameObject("FenceLineCollider");
            fenceColGo.transform.SetParent(group.transform, false);
            fenceColGo.transform.position = (start + end) * 0.5f + Vector3.up * 0.8f;
            fenceColGo.transform.rotation = lineRot;
            var fenceCol = fenceColGo.AddComponent<BoxCollider>();
            fenceCol.center = Vector3.zero;
            fenceCol.size = new Vector3(0.32f, 1.6f, dist);
        }

        private static GameObject BuildLowPolyStylizedTree(
            Transform parent, string name, Vector3 pos, float heightMeters, float yawDeg, bool isBroadleaf,
            Material matFoliage, Material matTrunk)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            go.transform.localScale = Vector3.one * (heightMeters / 3.8f);

            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mf.sharedMesh = GetOrBuildLowPolyTreeMesh(isBroadleaf);
            mr.sharedMaterials = new[] { matTrunk, matFoliage };
            return go;
        }

        /// <summary>
        /// Generates crisp ultra-low-poly 2-submesh tree meshes (Trunk=submesh 0, Foliage=submesh 1):
        /// Pine = ~96 tris, Broadleaf = ~144 tris (vs 1,101 tris on ThirdParty Tree_High -> saves 37,000+ tris!).
        /// </summary>
        private static Mesh GetOrBuildLowPolyTreeMesh(bool isBroadleaf)
        {
            string path = isBroadleaf
                ? "Assets/_Game/Art/Models/Meshy/BakedMeshes/Mesh_LowPolyTree_Broadleaf.asset"
                : "Assets/_Game/Art/Models/Meshy/BakedMeshes/Mesh_LowPolyTree_Pine.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var trunkTris = new List<int>();
            var leafTris = new List<int>();

            // Submesh 0: 6-sided tapered warm trunk (24 tris)
            AddTaperedPrism(verts, norms, uvs, trunkTris, 6, 0f, 1.45f, 0.24f, 0.14f);

            if (!isBroadleaf)
            {
                // Submesh 1: 3 stacked 6-sided low-poly pine tiers (72 tris -> total 96 tris!)
                AddFacetedCone(verts, norms, uvs, leafTris, 6, new Vector3(0f, 0.85f, 0f), 1.35f, 1.45f);
                AddFacetedCone(verts, norms, uvs, leafTris, 6, new Vector3(0f, 1.75f, 0f), 1.05f, 1.30f);
                AddFacetedCone(verts, norms, uvs, leafTris, 6, new Vector3(0f, 2.55f, 0f), 0.72f, 1.20f);
            }
            else
            {
                // Submesh 1: 3 clustered faceted octahedron/bipyramid broadleaf crowns (120 tris -> total 144 tris!)
                AddFacetedCluster(verts, norms, uvs, leafTris, 7, new Vector3(0f, 2.55f, 0f), 1.22f, 0.95f);
                AddFacetedCluster(verts, norms, uvs, leafTris, 6, new Vector3(0.68f, 2.05f, 0.32f), 0.82f, 0.72f);
                AddFacetedCluster(verts, norms, uvs, leafTris, 6, new Vector3(-0.62f, 2.12f, -0.28f), 0.78f, 0.68f);
            }

            var mesh = new Mesh { name = isBroadleaf ? "Mesh_LowPolyTree_Broadleaf" : "Mesh_LowPolyTree_Pine" };
            mesh.subMeshCount = 2;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(trunkTris, 0);
            mesh.SetTriangles(leafTris, 1);
            mesh.RecalculateBounds();
            MeshySmoothNormalPostprocessor.BakeSmoothNormalsToUV3(mesh);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static void AddTaperedPrism(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris, int sides, float y0, float y1, float r0, float r1)
        {
            for (int i = 0; i < sides; i++)
            {
                float a0 = (i / (float)sides) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                Vector3 b0 = new Vector3(Mathf.Cos(a0) * r0, y0, Mathf.Sin(a0) * r0);
                Vector3 b1 = new Vector3(Mathf.Cos(a1) * r0, y0, Mathf.Sin(a1) * r0);
                Vector3 t0 = new Vector3(Mathf.Cos(a0) * r1, y1, Mathf.Sin(a0) * r1);
                Vector3 t1 = new Vector3(Mathf.Cos(a1) * r1, y1, Mathf.Sin(a1) * r1);
                Vector3 n = Vector3.Cross(t0 - b0, b1 - b0).normalized;
                int idx = verts.Count;
                verts.Add(b0); verts.Add(t0); verts.Add(t1); verts.Add(b1);
                norms.Add(n); norms.Add(n); norms.Add(n); norms.Add(n);
                uvs.Add(Vector2.zero); uvs.Add(Vector2.up); uvs.Add(Vector2.one); uvs.Add(Vector2.right);
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
                tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 3);
            }
        }

        private static void AddFacetedCone(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris, int sides, Vector3 baseCenter, float radius, float height)
        {
            Vector3 apex = baseCenter + Vector3.up * height;
            for (int i = 0; i < sides; i++)
            {
                float a0 = (i / (float)sides) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                Vector3 p0 = baseCenter + new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                Vector3 p1 = baseCenter + new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
                Vector3 n = Vector3.Cross(p1 - apex, p0 - apex).normalized;
                int idx = verts.Count;
                verts.Add(apex); verts.Add(p1); verts.Add(p0);
                norms.Add(n); norms.Add(n); norms.Add(n);
                uvs.Add(new Vector2(0.5f, 1f)); uvs.Add(Vector2.right); uvs.Add(Vector2.zero);
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
            }
        }

        private static void AddFacetedCluster(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris, int sides, Vector3 center, float radiusXZ, float halfH)
        {
            Vector3 top = center + Vector3.up * halfH;
            Vector3 bot = center - Vector3.up * (halfH * 0.85f);
            for (int i = 0; i < sides; i++)
            {
                float a0 = (i / (float)sides) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                Vector3 p0 = center + new Vector3(Mathf.Cos(a0) * radiusXZ, 0f, Mathf.Sin(a0) * radiusXZ);
                Vector3 p1 = center + new Vector3(Mathf.Cos(a1) * radiusXZ, 0f, Mathf.Sin(a1) * radiusXZ);
                // Top facet
                Vector3 nTop = Vector3.Cross(p1 - top, p0 - top).normalized;
                int idx = verts.Count;
                verts.Add(top); verts.Add(p1); verts.Add(p0);
                norms.Add(nTop); norms.Add(nTop); norms.Add(nTop);
                uvs.Add(Vector2.up); uvs.Add(Vector2.right); uvs.Add(Vector2.zero);
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
                // Bottom facet
                Vector3 nBot = Vector3.Cross(p0 - bot, p1 - bot).normalized;
                int idx2 = verts.Count;
                verts.Add(bot); verts.Add(p0); verts.Add(p1);
                norms.Add(nBot); norms.Add(nBot); norms.Add(nBot);
                uvs.Add(Vector2.zero); uvs.Add(Vector2.right); uvs.Add(Vector2.one);
                tris.Add(idx2); tris.Add(idx2 + 1); tris.Add(idx2 + 2);
            }
        }

        /// <summary>
        /// Bakes Blender/Meshy Z-up -> Unity Y-up axis conversion directly into all static Meshy FBX meshes
        /// so every animal, machine, building, vehicle, hat, and prop stands 100% upright with identity (0,0,0) rotation.
        /// </summary>
        private static void BakeAxisConversionForStaticMeshyFbx()
        {
            string[] staticDirs =
            {
                "Assets/_Game/Art/Models/Meshy/02_Animals",
                "Assets/_Game/Art/Models/Meshy/03_MachinesAndBuildings",
                "Assets/_Game/Art/Models/Meshy/04_Vehicles",
                "Assets/_Game/Art/Models/Meshy/05_PropsAndGoods"
            };
            int baked = 0;
            for (int d = 0; d < staticDirs.Length; d++)
            {
                if (!Directory.Exists(staticDirs[d])) continue;
                string[] guids = AssetDatabase.FindAssets("t:Model", new[] { staticDirs[d] });
                for (int i = 0; i < guids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    if (path.IndexOf("07_Raccoon", StringComparison.OrdinalIgnoreCase) >= 0) continue; // Rigged Quadruped!
                    var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                    if (imp == null) continue;
                    bool dirty = false;
                    if (!imp.bakeAxisConversion)
                    {
                        imp.bakeAxisConversion = true;
                        dirty = true;
                    }
                    if (imp.meshCompression != ModelImporterMeshCompression.Off)
                    {
                        imp.meshCompression = ModelImporterMeshCompression.Off;
                        dirty = true;
                    }
                    if (dirty)
                    {
                        imp.SaveAndReimport();
                        baked++;
                    }
                }
            }
            if (baked > 0) Debug.Log($"[CozyMow] Baked Z-up -> Y-up axis conversion on {baked} static Meshy FBX assets.");
        }

        /// <summary>
        /// Attaches a static Meshy hat FBX onto a Humanoid Head bone using world-space placement first,
        /// then SetParent(head, worldPositionStays: true) so Neck/Head bone pitch (~48 deg in Meshy rigs)
        /// and armature scale never tilt, invert, or shrink the hat.
        /// </summary>
        private static void AttachHatToHeadBone(GameObject charGo, string hatFbxPath, Material hatMat)
        {
            if (charGo == null) return;
            Transform head = FindDescendantByName(charGo.transform, "Head") ?? FindDescendantByName(charGo.transform, "head");
            if (head == null) return;
            GameObject hatPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(hatFbxPath);
            if (hatPrefab == null) return;
            if (!TryGetHierarchyBounds(charGo, out Bounds charBounds)) return;

            GameObject hatGo = PrefabUtility.InstantiatePrefab(hatPrefab) as GameObject;
            if (hatGo == null) hatGo = UnityEngine.Object.Instantiate(hatPrefab);
            hatGo.name = "OccupationalHat";
            CleanHierarchy(hatGo);
            ApplyMaterialToRenderers(hatGo, hatMat);

            // Place upright in world space first (preserving FBX upright root rotation!)
            hatGo.transform.position = Vector3.zero;
            hatGo.transform.rotation = charGo.transform.rotation * hatPrefab.transform.localRotation;
            hatGo.transform.localScale = Vector3.one;

            if (TryGetHierarchyBounds(hatGo, out Bounds hatBounds))
            {
                float curHoriz = Mathf.Max(hatBounds.size.x, hatBounds.size.z);
                float targetWidth = charBounds.size.y * 0.48f;
                if (curHoriz > 0.0001f)
                    hatGo.transform.localScale = Vector3.one * (targetWidth / curHoriz);

                if (TryGetHierarchyBounds(hatGo, out hatBounds))
                {
                    // Seat crown snugly on top of character's head (slightly overlapping top 10% of skull)
                    float targetMinY = charBounds.max.y - charBounds.size.y * 0.10f;
                    Vector3 delta = new Vector3(
                        charBounds.center.x - hatBounds.center.x,
                        targetMinY - hatBounds.min.y,
                        charBounds.center.z - hatBounds.center.z);
                    hatGo.transform.position += delta;
                }
            }

            // Attach preserving exact world transform so Neck/Head local rotation is automatically compensated!
            hatGo.transform.SetParent(head, true);
        }

        private static Transform FindDescendantByName(Transform parent, string targetName)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (string.Equals(c.name, targetName, StringComparison.OrdinalIgnoreCase)
                    || c.name.EndsWith(":" + targetName, StringComparison.OrdinalIgnoreCase))
                    return c;
                Transform found = FindDescendantByName(c, targetName);
                if (found != null) return found;
            }
            return null;
        }

        private static void ImportAllMeshyCustomMotionClips()
        {
            const string rootDir = "Assets/_Game/Art/Models/Meshy/01_BaseCharacter";
            const string rigPath = rootDir + "/01_BaseCharacter_Rigged.fbx";
            var rigImp = AssetImporter.GetAtPath(rigPath) as ModelImporter;
            Avatar existingAv = AssetDatabase.LoadAssetAtPath<Avatar>(rigPath);
            if (rigImp != null)
            {
                bool rDirty = false;
                if (rigImp.animationType != ModelImporterAnimationType.Human) { rigImp.animationType = ModelImporterAnimationType.Human; rDirty = true; }
                if (rigImp.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel) { rigImp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; rDirty = true; }
                if (existingAv == null || !existingAv.isValid || !existingAv.isHuman)
                {
                    // Clear stale humanDescription from older FBX bone names (e.g. Hips vs mixamorig:Hips) so Unity auto-maps the new skeleton!
                    rigImp.humanDescription = new HumanDescription();
                    rigImp.autoGenerateAvatarMappingIfUnspecified = true;
                    rDirty = true;
                }
                if (rDirty) rigImp.SaveAndReimport();
            }
            Avatar baseAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(rigPath);
            Debug.Log($"[CozyMow] BaseCharacter Avatar check: valid={(baseAvatar != null && baseAvatar.isValid)}, isHuman={(baseAvatar != null && baseAvatar.isHuman)}");
            if (baseAvatar == null) return;
            string[] motionFiles =
            {
                "01_BaseCharacter_Carry.fbx",
                "01_BaseCharacter_M01_DrivingIdle.fbx",
                "01_BaseCharacter_M02_CarryRun.fbx",
                "01_BaseCharacter_M03_FeedToss.fbx",
                "01_BaseCharacter_M04_MegaphoneShout.fbx",
                "01_BaseCharacter_M05_BroomSwing.fbx",
                "01_BaseCharacter_M06_VictorySpin.fbx",
                "01_BaseCharacter_M07_SyringePlunge.fbx",
                "01_BaseCharacter_M08_SweepFloor.fbx",
                "01_BaseCharacter_M09_AngryStomp.fbx",
                "01_BaseCharacter_M10_HappyClap.fbx",
                "01_BaseCharacter_M11_WipeSweat.fbx",
                "01_BaseCharacter_M12_OffDutyStretch.fbx"
            };
            for (int i = 0; i < motionFiles.Length; i++)
            {
                EnsureHumanoidLoopClip(rootDir + "/" + motionFiles[i], baseAvatar);
            }
        }

        private static Material CreateRimToonMat(string matName, Color col, float outlineWidth = 0.009f, float outlineZBias = 0.12f)
        {
            Material m = CreateMat(matName, col, enableOutline: true, outlineWidth: outlineWidth, outlineZBias: outlineZBias);
            if (m.HasProperty("_EnableRim")) m.SetFloat("_EnableRim", 1f);
            if (m.HasProperty("_RimStrength")) m.SetFloat("_RimStrength", 0.34f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void BuildWaistHighTrough(Transform parent, string name, Vector3 pos, Material matWoodWarm, Material matWoodDark, Material matHay)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.45f, 0f);
            col.size = new Vector3(0.68f, 0.90f, 1.65f);

            // Waist-high (~0.86m) sleek wooden ranch trough with hay fill
            CreateLocalBox(root.transform, "BaseBottom", new Vector3(0f, 0.18f, 0f), new Vector3(0.62f, 0.24f, 1.56f), matWoodDark);
            CreateLocalBox(root.transform, "WallW", new Vector3(-0.28f, 0.50f, 0f), new Vector3(0.08f, 0.64f, 1.62f), matWoodWarm);
            CreateLocalBox(root.transform, "WallE", new Vector3(0.28f, 0.50f, 0f), new Vector3(0.08f, 0.64f, 1.62f), matWoodWarm);
            CreateLocalBox(root.transform, "WallN", new Vector3(0f, 0.50f, 0.78f), new Vector3(0.66f, 0.64f, 0.08f), matWoodDark);
            CreateLocalBox(root.transform, "WallS", new Vector3(0f, 0.50f, -0.78f), new Vector3(0.66f, 0.64f, 0.08f), matWoodDark);
            CreateLocalBox(root.transform, "HayFill", new Vector3(0f, 0.62f, 0f), new Vector3(0.50f, 0.24f, 1.44f), matHay);
        }

        private static GameObject BuildMeshySpawnPrefab(string prefabName, string fbxPath, Material mat, float yawOffset = 0f)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null) return null;
            const string dir = "Assets/_Game/Art/Models/Meshy/Prefabs";
            Directory.CreateDirectory(dir);
            string prefabPath = $"{dir}/{prefabName}.prefab";

            GameObject root = new GameObject(prefabName);
            GameObject meshChild = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            meshChild.name = "Model";
            meshChild.transform.SetParent(root.transform, false);
            meshChild.transform.localPosition = Vector3.zero;
            // IRONCLAD RULE: Multiply yawOffset with fbx.transform.localRotation so FBX upright X-axis is NEVER wiped!
            meshChild.transform.localRotation = Quaternion.Euler(0f, yawOffset, 0f) * fbx.transform.localRotation;
            meshChild.transform.localScale = Vector3.one;
            CleanHierarchy(meshChild);
            ApplyMaterialToRenderers(meshChild, mat);

            // IRONCLAD RULE: Meshy static pivots sit at geometric center; shift child so bottom sits flush at y = 0!
            if (TryGetHierarchyBounds(root, out Bounds b))
            {
                meshChild.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildMeshyAnimalPrefab(string prefabName, string fbxPath, Material mat, string animalKind, Material blobShadowMat, float yawOffset = 0f)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null) return null;
            const string dir = "Assets/_Game/Art/Models/Meshy/Prefabs";
            Directory.CreateDirectory(dir);
            string prefabPath = $"{dir}/{prefabName}.prefab";

            GameObject root = new GameObject(prefabName);
            GameObject meshChild = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            meshChild.name = "Model";
            meshChild.transform.SetParent(root.transform, false);
            meshChild.transform.localPosition = Vector3.zero;
            // IRONCLAD RULE: Multiply yawOffset with fbx.transform.localRotation so FBX upright X-axis is NEVER wiped!
            meshChild.transform.localRotation = Quaternion.Euler(0f, yawOffset, 0f) * fbx.transform.localRotation;
            meshChild.transform.localScale = Vector3.one;
            CleanHierarchy(meshChild);
            ApplyMaterialToRenderers(meshChild, mat);

            // IRONCLAD RULE: Normalize raw Meshy FBX (~0.018cm scale) to 1.0m unit scale BEFORE baking features & BlobShadow,
            // and shift child so bottom sits flush at y = 0!
            if (TryGetHierarchyBounds(root, out Bounds b))
            {
                float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (maxDim > 0.00001f) meshChild.transform.localScale = Vector3.one * (1.0f / maxDim);
                if (TryGetHierarchyBounds(root, out b))
                {
                    meshChild.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
                }
            }

            // Bake stylized vertex colors + uncompressed UV3 smooth normals + CastShadows On + 3D accents + Blob Shadow!
            BakeAnimalFeaturesAndShadow(root, meshChild, animalKind, blobShadowMat);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildMeshySheepWithWoolPrefab(Material bodyMat, Material woolMat, Material blobShadowMat = null)
        {
            GameObject bodyFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Models/Meshy/02_Animals/04_Sheep_Shaved.fbx");
            if (bodyFbx == null) return null;
            const string dir = "Assets/_Game/Art/Models/Meshy/Prefabs";
            Directory.CreateDirectory(dir);
            string prefabPath = $"{dir}/PF_Meshy_Sheep.prefab";

            GameObject root = new GameObject("PF_Meshy_Sheep");
            GameObject body = (GameObject)PrefabUtility.InstantiatePrefab(bodyFbx);
            body.name = "SheepBody";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = Vector3.zero;
            // Preserve FBX upright localRotation!
            body.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * bodyFbx.transform.localRotation;
            body.transform.localScale = Vector3.one;
            CleanHierarchy(body);
            ApplyMaterialToRenderers(body, bodyMat);

            Bounds bodyBounds = new Bounds(Vector3.zero, Vector3.one);
            if (TryGetHierarchyBounds(body, out bodyBounds))
            {
                float maxDim = Mathf.Max(bodyBounds.size.x, Mathf.Max(bodyBounds.size.y, bodyBounds.size.z));
                if (maxDim > 0.00001f) body.transform.localScale = Vector3.one * (1.0f / maxDim);
                if (TryGetHierarchyBounds(body, out bodyBounds))
                {
                    body.transform.localPosition = new Vector3(-bodyBounds.center.x, -bodyBounds.min.y, -bodyBounds.center.z);
                    TryGetHierarchyBounds(body, out bodyBounds);
                }
            }

            // Paint dark charcoal-brown (#4A3F38) sheep face/ears & 4 lower legs + UV3 smooth normals + CastShadows On + Blob Shadow!
            BakeAnimalFeaturesAndShadow(root, body, "sheep", blobShadowMat);

            GameObject woolFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Models/Meshy/02_Animals/05_Sheep_WoolBall.fbx");
            if (woolFbx != null)
            {
                GameObject wool = (GameObject)PrefabUtility.InstantiatePrefab(woolFbx);
                wool.name = "SheepWoolShell";
                wool.transform.SetParent(root.transform, false);
                wool.transform.localPosition = Vector3.zero;
                // 05_Sheep_WoolBall raw long axis is X (90 deg rotated vs 04_Sheep_Shaved raw long axis Y) -> yaw = 90f aligns wool along +Z spine!
                wool.transform.localRotation = Quaternion.Euler(0f, 90f, 0f) * woolFbx.transform.localRotation;
                wool.transform.localScale = Vector3.one;
                CleanHierarchy(wool);
                ApplyMaterialToRenderers(wool, woolMat);
                ForceCastShadowsOn(wool);

                if (TryGetHierarchyBounds(wool, out Bounds woolBounds))
                {
                    float woolMax = Mathf.Max(woolBounds.size.x, Mathf.Max(woolBounds.size.y, woolBounds.size.z));
                    float targetWool = bodyBounds.size.z * 0.78f;
                    if (woolMax > 0.0001f) wool.transform.localScale = Vector3.one * (targetWool / woolMax);
                    if (TryGetHierarchyBounds(wool, out woolBounds))
                    {
                        // Center fluffy wool cleanly over sheep's upper torso (leaving dark face/ears & 4 dark legs clearly visible!)
                        Vector3 torsoTarget = new Vector3(bodyBounds.center.x, bodyBounds.min.y + bodyBounds.size.y * 0.56f, bodyBounds.center.z - bodyBounds.size.z * 0.09f);
                        wool.transform.localPosition += (torsoTarget - woolBounds.center);
                    }
                }
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static void BindRaccoonAnimator(GameObject racPrefab)
        {
            if (racPrefab == null) return;
            const string racWalkPath = "Assets/_Game/Art/Models/Meshy/02_Animals/07_Raccoon_Walk.fbx";
            const string racCtrlPath = "Assets/_Game/Art/Models/Meshy/02_Animals/AC_Raccoon.controller";
            var walkImp = AssetImporter.GetAtPath(racWalkPath) as ModelImporter;
            if (walkImp != null && walkImp.defaultClipAnimations != null && walkImp.defaultClipAnimations.Length > 0)
            {
                var clips = walkImp.defaultClipAnimations;
                if (walkImp.clipAnimations == null || walkImp.clipAnimations.Length == 0 || !walkImp.clipAnimations[0].loopTime)
                {
                    for (int i = 0; i < clips.Length; i++) clips[i].loopTime = true;
                    walkImp.clipAnimations = clips;
                    walkImp.SaveAndReimport();
                }
            }
            AnimationClip walkClip = null;
            var sub = AssetDatabase.LoadAllAssetsAtPath(racWalkPath);
            for (int i = 0; i < sub.Length; i++)
                if (sub[i] is AnimationClip c && !c.name.StartsWith("__preview__")) { walkClip = c; break; }
            if (walkClip == null) return;

            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(racCtrlPath);
            if (ctrl == null)
            {
                ctrl = AnimatorController.CreateAnimatorControllerAtPath(racCtrlPath);
                var sm = ctrl.layers[0].stateMachine;
                var st = sm.AddState("Walk");
                st.motion = walkClip;
                sm.defaultState = st;
                EditorUtility.SetDirty(ctrl);
                AssetDatabase.SaveAssets();
            }
            else
            {
                var sm = ctrl.layers[0].stateMachine;
                if (sm.states.Length == 0)
                {
                    var st = sm.AddState("Walk");
                    st.motion = walkClip;
                    sm.defaultState = st;
                }
                else
                {
                    sm.states[0].state.motion = walkClip;
                }
                EditorUtility.SetDirty(ctrl);
                AssetDatabase.SaveAssets();
            }

            string pPath = AssetDatabase.GetAssetPath(racPrefab);
            GameObject root = PrefabUtility.LoadPrefabContents(pPath);
            if (root != null)
            {
                var model = root.transform.Find("Model");
                var target = model != null ? model.gameObject : root;
                var anim = target.GetComponent<Animator>();
                if (anim == null) anim = target.AddComponent<Animator>();
                anim.runtimeAnimatorController = ctrl;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                PrefabUtility.SaveAsPrefabAsset(root, pPath);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ForceCastShadowsOn(GameObject go)
        {
            if (go == null) return;
            var rends = go.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                rends[i].shadowCastingMode = ShadowCastingMode.On;
                rends[i].receiveShadows = true;
            }
        }

        /// <summary>
        /// Configures newly textured Meshy animal prefabs cleanly:
        /// - Removes ALL temporary procedural bean eyes, nostrils, comb/beak, and vertex-color overrides
        /// - Preserves original Meshy Albedo texture + UV3 smooth normals from ModelImporter
        /// - Forces real-time shadow casting (CastShadows=On) + attaches grounded Blob Shadow ellipse!
        /// </summary>
        private static void BakeAnimalFeaturesAndShadow(GameObject root, GameObject meshChild, string animalKind, Material blobShadowMat)
        {
            if (root == null || meshChild == null) return;
            ForceCastShadowsOn(meshChild);
            // Check both SkinnedMeshRenderer & MeshFilter bounds cleanly for rigged & static Meshy prefabs!
            var smrs = meshChild.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < smrs.Length; i++) if (smrs[i] != null) smrs[i].updateWhenOffscreen = true;
            if (!TryGetHierarchyBounds(meshChild, out Bounds wb)) return;

            // Compact species-specific footprint. Runtime re-applies the same world-space rule after sizing.
            if (blobShadowMat != null)
            {
                RanchGameplayRules.GetBlobShadowDimensions($"Animal_{animalKind}", 1.0f, out float shadowW, out float shadowD);
                AttachBlobShadow(root.transform, blobShadowMat, shadowW, shadowD, 0.015f);
            }
            Debug.Log($"[CozyMow] Configured textured Meshy {animalKind} prefab (Albedo _BaseColor=#FFFFFF, procedural eyes/nostrils removed, CastShadows=On + BlobShadow).");
        }

        private static Material CreateOrLoadBlobShadowMat()
        {
            const string texDir = "Assets/_Game/Art/Textures/Stage1";
            Directory.CreateDirectory(texDir);
            string texPath = $"{texDir}/T_S1_BlobShadow.png";
            if (!File.Exists(texPath))
            {
                const int sz = 64;
                var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                var pixels = new Color[sz * sz];
                for (int y = 0; y < sz; y++)
                {
                    float dy = (y / (float)(sz - 1)) * 2f - 1f;
                    for (int x = 0; x < sz; x++)
                    {
                        float dx = (x / (float)(sz - 1)) * 2f - 1f;
                        float r = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(1f - Mathf.SmoothStep(0.22f, 0.96f, r));
                        a = Mathf.Pow(a, 1.35f) * 0.65f;
                        pixels[y * sz + x] = new Color(0.10f, 0.08f, 0.07f, a);
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(texPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceSynchronousImport);
                var imp = AssetImporter.GetAtPath(texPath) as TextureImporter;
                if (imp != null)
                {
                    imp.alphaIsTransparency = true;
                    imp.maxTextureSize = 64;
                    imp.isReadable = false;
                    imp.wrapMode = TextureWrapMode.Clamp;
                    imp.SaveAndReimport();
                }
            }
            Texture2D shadowTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

            string matPath = $"{ArtMatRoot}/Mat_S1_BlobShadow.mat";
            Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(s);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != s) mat.shader = s;

            ConfigureTransparentUnlit(mat, shadowTex, Color.white, 2950);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ConfigureTransparentUnlit(Material mat, Texture2D tex, Color col, int renderQueue)
        {
            if (mat.HasProperty("_BaseMap") && tex != null) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex") && tex != null) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = renderQueue;
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
        }

        private static void AttachPreviewBlobShadow(Transform parent, Material blobMat, string entityName, Vector3 localGroundPos, float targetSize, float yawDeg)
        {
            if (parent == null || blobMat == null) return;
            RanchGameplayRules.GetBlobShadowDimensions(entityName, targetSize, out float width, out float depth);
            AttachBlobShadow(parent, blobMat, width, depth, 0.02f);
            Transform shadow = parent.GetChild(parent.childCount - 1);
            shadow.name = $"BlobShadow_{entityName}";
            shadow.localPosition = localGroundPos + Vector3.up * 0.02f;
            shadow.localRotation = Quaternion.Euler(0f, yawDeg, 0f) * Quaternion.Euler(90f, 0f, 0f);
        }

        private static void AttachBlobShadow(Transform parent, Material blobMat, float widthX, float depthZ, float yOffset = 0.02f)
        {
            if (parent == null || blobMat == null) return;
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "BlobShadow";
            quad.isStatic = false;
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = new Vector3(0f, yOffset, 0f);
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(Mathf.Max(0.02f, widthX), Mathf.Max(0.02f, depthZ), 1f);
            var mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = blobMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
        }

        private static void ApplyMaterialToRenderers(GameObject root, Material mat)
        {
            if (root == null || mat == null) return;
            var rends = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                var mats = new Material[rends[i].sharedMaterials.Length];
                for (int m = 0; m < mats.Length; m++) mats[m] = mat;
                rends[i].sharedMaterials = mats;
            }
        }

        private static AnimationClip EnsureHumanoidLoopClip(string fbxPath, Avatar baseAvatar)
        {
            var imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (imp == null) return null;

            bool dirty = false;
            if (imp.animationType != ModelImporterAnimationType.Human)
            {
                imp.animationType = ModelImporterAnimationType.Human;
                dirty = true;
            }
            // Each Meshy motion FBX embeds its own full skeleton; CreateFromThisModel builds a guaranteed-valid Humanoid avatar
            // so Unity's Humanoid muscle retargeting plays cleanly onto 01_BaseCharacter_Rigged.fbx regardless of rig export batch!
            if (imp.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                dirty = true;
            }
            Avatar clipAv = AssetDatabase.LoadAssetAtPath<Avatar>(fbxPath);
            if (clipAv == null || !clipAv.isValid || !clipAv.isHuman)
            {
                imp.humanDescription = new HumanDescription();
                imp.autoGenerateAvatarMappingIfUnspecified = true;
                dirty = true;
            }
            if (!imp.importAnimation)
            {
                imp.importAnimation = true;
                dirty = true;
            }
            if (dirty) imp.SaveAndReimport();

            var defClips = imp.defaultClipAnimations;
            if (defClips != null && defClips.Length > 0)
            {
                bool needsClipLoop = imp.clipAnimations == null || imp.clipAnimations.Length == 0 || !imp.clipAnimations[0].loopTime;
                if (needsClipLoop)
                {
                    for (int i = 0; i < defClips.Length; i++) defClips[i].loopTime = true;
                    imp.clipAnimations = defClips;
                    imp.SaveAndReimport();
                }
            }

            var subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            for (int i = 0; i < subAssets.Length; i++)
            {
                if (subAssets[i] is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    return clip;
            }
            return null;
        }

        private static void BindMeshyFootAnimator(GameObject farmerGo)
        {
            if (farmerGo == null) return;
            const string rootDir = "Assets/_Game/Art/Models/Meshy/01_BaseCharacter";
            const string rigPath = rootDir + "/01_BaseCharacter_Rigged.fbx";
            const string ctrlPath = rootDir + "/AC_PlayerFoot.controller";

            Avatar baseAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(rigPath);
            AnimationClip idleClip = EnsureHumanoidLoopClip(rootDir + "/01_BaseCharacter_Idle.fbx", baseAvatar);
            AnimationClip walkClip = EnsureHumanoidLoopClip(rootDir + "/01_BaseCharacter_Walk.fbx", baseAvatar);
            AnimationClip runClip = EnsureHumanoidLoopClip(rootDir + "/01_BaseCharacter_Run.fbx", baseAvatar);
            if (idleClip == null && walkClip == null && runClip == null) return;

            var existingCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (existingCtrl != null)
            {
                var existingAnim = farmerGo.GetComponentInChildren<Animator>(true) ?? farmerGo.AddComponent<Animator>();
                existingAnim.runtimeAnimatorController = existingCtrl;
                if (baseAvatar != null) existingAnim.avatar = baseAvatar;
                existingAnim.applyRootMotion = false;
                existingAnim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                return;
            }

            var controller = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            var sm = controller.layers[0].stateMachine;

            var sIdle = sm.AddState("Idle");
            sIdle.motion = idleClip ?? walkClip ?? runClip;
            sm.defaultState = sIdle;

            var sWalk = sm.AddState("Walk");
            sWalk.motion = walkClip ?? runClip ?? idleClip;

            var sRun = sm.AddState("Run");
            sRun.motion = runClip ?? walkClip ?? idleClip;

            var tIdleWalk = sIdle.AddTransition(sWalk);
            tIdleWalk.hasExitTime = false; tIdleWalk.duration = 0.12f;
            tIdleWalk.AddCondition(AnimatorConditionMode.Greater, 0.2f, "Speed");

            var tWalkIdle = sWalk.AddTransition(sIdle);
            tWalkIdle.hasExitTime = false; tWalkIdle.duration = 0.12f;
            tWalkIdle.AddCondition(AnimatorConditionMode.Less, 0.15f, "Speed");

            var tWalkRun = sWalk.AddTransition(sRun);
            tWalkRun.hasExitTime = false; tWalkRun.duration = 0.12f;
            tWalkRun.AddCondition(AnimatorConditionMode.Greater, 3.2f, "Speed");

            var tRunWalk = sRun.AddTransition(sWalk);
            tRunWalk.hasExitTime = false; tRunWalk.duration = 0.12f;
            tRunWalk.AddCondition(AnimatorConditionMode.Less, 2.8f, "Speed");

            var tRunIdle = sRun.AddTransition(sIdle);
            tRunIdle.hasExitTime = false; tRunIdle.duration = 0.12f;
            tRunIdle.AddCondition(AnimatorConditionMode.Less, 0.15f, "Speed");

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();

            var anim = farmerGo.GetComponent<Animator>();
            if (anim == null) anim = farmerGo.AddComponent<Animator>();
            anim.avatar = baseAvatar;
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Debug.Log($"[CozyMow] Bound Humanoid Animator on {farmerGo.name}: avatarValid={(baseAvatar != null && baseAvatar.isValid)}, isHuman={(baseAvatar != null && baseAvatar.isHuman)}, idle={(idleClip != null ? idleClip.name : "null")}, walk={(walkClip != null ? walkClip.name : "null")}, run={(runClip != null ? runClip.name : "null")}");
        }

        private static GameObject BuildMeshyHumanoidNpcPrefab(string prefabName, Material matBody, string hatFbxPath, Material matHat, Material matBlobShadow)
        {
            const string rigPath = "Assets/_Game/Art/Models/Meshy/01_BaseCharacter/01_BaseCharacter_Rigged.fbx";
            const string ctrlPath = "Assets/_Game/Art/Models/Meshy/01_BaseCharacter/AC_PlayerFoot.controller";
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(rigPath);
            if (fbx == null) return null;

            const string dir = "Assets/_Game/Art/Models/Meshy/Prefabs";
            Directory.CreateDirectory(dir);
            string prefabPath = $"{dir}/{prefabName}.prefab";

            GameObject root = new GameObject(prefabName);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            model.name = "Model";
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = fbx.transform.localRotation;
            model.transform.localScale = Vector3.one;

            ApplyMaterialToRenderers(model, matBody);
            foreach (var c in model.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);

            // Normalize height to 1.42m with feet flush at y = 0
            var rends = model.GetComponentsInChildren<Renderer>(true);
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                float maxD = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (maxD > 0.001f) model.transform.localScale = Vector3.one * (1.42f / maxD);

                Bounds b2 = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b2.Encapsulate(rends[i].bounds);
                model.transform.localPosition = new Vector3(0f, -b2.min.y, 0f);
            }

            if (!string.IsNullOrEmpty(hatFbxPath) && matHat != null)
            {
                AttachHatToHeadBone(model, hatFbxPath, matHat);
            }

            // Set OutlinedFine (Layer 9) & CastShadows = Off on all character/hat renderers
            var allRends = model.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < allRends.Length; i++)
            {
                allRends[i].gameObject.layer = 9;
                allRends[i].shadowCastingMode = ShadowCastingMode.Off;
                allRends[i].receiveShadows = true;
            }

            Avatar baseAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(rigPath);
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            var anim = model.GetComponent<Animator>();
            if (anim == null) anim = model.AddComponent<Animator>();
            if (baseAvatar != null) anim.avatar = baseAvatar;
            if (ctrl != null) anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            root.AddComponent<CozyMeshyPlayerMotion>();
            if (matBlobShadow != null)
            {
                RanchGameplayRules.GetBlobShadowDimensions("Humanoid", 1.42f, out float shadowW, out float shadowD);
                AttachBlobShadow(root.transform, matBlobShadow, shadowW, shadowD, 0.02f);
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static void BindMeshyDrivingAnimator(GameObject driverGo)
        {
            if (driverGo == null) return;
            const string animFbxPath = "Assets/_Game/Art/Models/Meshy/01_BaseCharacter/01_BaseCharacter_M01_DrivingIdle.fbx";
            const string ctrlPath = "Assets/_Game/Art/Models/Meshy/01_BaseCharacter/AC_PlayerMowerDriver.controller";

            var animImp = AssetImporter.GetAtPath(animFbxPath) as ModelImporter;
            if (animImp != null && animImp.defaultClipAnimations != null && animImp.defaultClipAnimations.Length > 0)
            {
                var clips = animImp.defaultClipAnimations;
                bool needsReimport = animImp.clipAnimations == null || animImp.clipAnimations.Length == 0 || !animImp.clipAnimations[0].loopTime;
                if (needsReimport)
                {
                    for (int i = 0; i < clips.Length; i++) clips[i].loopTime = true;
                    animImp.clipAnimations = clips;
                    animImp.SaveAndReimport();
                }
            }

            AnimationClip drivingClip = null;
            var subAssets = AssetDatabase.LoadAllAssetsAtPath(animFbxPath);
            for (int i = 0; i < subAssets.Length; i++)
            {
                if (subAssets[i] is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    drivingClip = clip;
                    break;
                }
            }
            if (drivingClip == null) return;

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
                var sm = controller.layers[0].stateMachine;
                var state = sm.AddState("M01_DrivingIdle");
                state.motion = drivingClip;
                sm.defaultState = state;
                EditorUtility.SetDirty(controller);
                AssetDatabase.SaveAssets();
            }

            const string rigPath = "Assets/_Game/Art/Models/Meshy/01_BaseCharacter/01_BaseCharacter_Rigged.fbx";
            Avatar baseAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(rigPath);
            var anim = driverGo.GetComponent<Animator>();
            if (anim == null) anim = driverGo.AddComponent<Animator>();
            if (baseAvatar != null) anim.avatar = baseAvatar;
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        private static void FixBarnRoofMaterial(GameObject barnGo, Material roofRedMat, Material trimCreamMat = null)
        {
            if (barnGo == null || roofRedMat == null) return;
            var rends = barnGo.GetComponentsInChildren<MeshRenderer>(true);
            for (int r = 0; r < rends.Length; r++)
            {
                var src = rends[r].sharedMaterials;
                bool changed = false;
                var dst = new Material[src.Length];
                for (int m = 0; m < src.Length; m++)
                {
                    Material mat = src[m];
                    dst[m] = mat;
                    if (mat == null) continue;
                    Color c = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
                    float lum = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
                    bool looksLikeDarkRoof = mat.name.IndexOf("Roof", StringComparison.OrdinalIgnoreCase) >= 0
                        || mat.name.IndexOf("Black", StringComparison.OrdinalIgnoreCase) >= 0
                        || mat.name.IndexOf("Dark", StringComparison.OrdinalIgnoreCase) >= 0
                        || mat.name.IndexOf("Grey", StringComparison.OrdinalIgnoreCase) >= 0
                        || lum < 0.28f;
                    if (looksLikeDarkRoof)
                    {
                        dst[m] = roofRedMat;
                        changed = true;
                    }
                }
                if (changed) rends[r].sharedMaterials = dst;
            }
            // Add crisp cream-white X-braced barn door trim on the south gable face (matches reference art)
            if (trimCreamMat != null && rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int r = 1; r < rends.Length; r++) b.Encapsulate(rends[r].bounds);
                if (b.size.sqrMagnitude > 0.01f)
                {
                    var trimRoot = new GameObject("BarnWhiteDoorTrim");
                    trimRoot.transform.SetParent(barnGo.transform, true);
                    float doorZ = b.min.z - 0.04f;
                    float doorY = b.min.y + 1.05f;
                    float doorW = 1.65f, doorH = 2.05f;
                    CreateLocalBox(trimRoot.transform, "DoorFrameL", new Vector3(b.center.x - doorW * 0.5f, doorY, doorZ), new Vector3(0.14f, doorH, 0.12f), trimCreamMat);
                    CreateLocalBox(trimRoot.transform, "DoorFrameR", new Vector3(b.center.x + doorW * 0.5f, doorY, doorZ), new Vector3(0.14f, doorH, 0.12f), trimCreamMat);
                    CreateLocalBox(trimRoot.transform, "DoorFrameTop", new Vector3(b.center.x, b.min.y + doorH, doorZ), new Vector3(doorW + 0.20f, 0.16f, 0.14f), trimCreamMat);
                    CreateLocalBox(trimRoot.transform, "DoorFrameMid", new Vector3(b.center.x, doorY, doorZ), new Vector3(doorW, 0.12f, 0.10f), trimCreamMat);
                    var diag1 = CreateLocalBox(trimRoot.transform, "DoorDiag1", new Vector3(b.center.x, doorY, doorZ - 0.02f), new Vector3(0.11f, 2.15f, 0.08f), trimCreamMat);
                    diag1.transform.rotation = Quaternion.Euler(0f, 0f, 36f);
                    var diag2 = CreateLocalBox(trimRoot.transform, "DoorDiag2", new Vector3(b.center.x, doorY, doorZ - 0.02f), new Vector3(0.11f, 2.15f, 0.08f), trimCreamMat);
                    diag2.transform.rotation = Quaternion.Euler(0f, 0f, -36f);
                }
            }
        }

        private static void TintTreeToCozyPalette(GameObject treeGo, Material matFoliage, Material matTrunk)
        {
            if (treeGo == null) return;
            var rends = treeGo.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                var src = rends[i].sharedMaterials;
                var dst = new Material[src.Length];
                for (int m = 0; m < src.Length; m++)
                {
                    Material sm = src[m];
                    bool isTrunk = false;
                    if (sm != null)
                    {
                        string n = sm.name;
                        if (n.IndexOf("Trunk", StringComparison.OrdinalIgnoreCase) >= 0
                            || n.IndexOf("Wood", StringComparison.OrdinalIgnoreCase) >= 0
                            || n.IndexOf("Bark", StringComparison.OrdinalIgnoreCase) >= 0
                            || n.IndexOf("Log", StringComparison.OrdinalIgnoreCase) >= 0
                            || n.IndexOf("Brown", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            isTrunk = true;
                        }
                        else if (sm.HasProperty("_BaseColor"))
                        {
                            Color c = sm.GetColor("_BaseColor");
                            if (c.r > c.g * 1.15f && c.r > c.b * 1.2f) isTrunk = true;
                        }
                    }
                    dst[m] = isTrunk ? matTrunk : matFoliage;
                }
                rends[i].sharedMaterials = dst;
            }
        }

        private static void BuildBeveledFloorPad(
            Transform parent, string name, Vector3 pos,
            Material frameWoodMat, Material innerCreamMat,
            string iconType = "", string shortLabel = "", Material padIconAtlasMat = null, float padSize = 1.88f,
            Transform sharedWorldCanvas = null, Font sharedFont = null)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            float s = padSize / 1.88f;
            // 0.08m thick beveled caramel-wood pedestal + warm cream (#FFF4DC) inset
            CreateLocalBox(root.transform, "OuterWoodPlinth", new Vector3(0f, 0.04f, 0f), new Vector3(padSize, 0.08f, padSize), frameWoodMat);
            CreateLocalBox(root.transform, "BevelStepRim", new Vector3(0f, 0.075f, 0f), new Vector3(padSize * 0.89f, 0.03f, padSize * 0.89f), frameWoodMat);
            CreateLocalBox(root.transform, "InnerWarmCream", new Vector3(0f, 0.088f, 0f), new Vector3(padSize * 0.79f, 0.025f, padSize * 0.79f), innerCreamMat);

            // Crisp 2D functional icon mapped from shared 3x3 icon atlas (replaces plain colored circles!)
            if (!string.IsNullOrEmpty(iconType) && padIconAtlasMat != null)
            {
                int cellIdx = GetPadIconAtlasCell(iconType);
                int col = cellIdx % 3;
                int row = cellIdx / 3;
                float u0 = col / 3f, u1 = (col + 1) / 3f;
                float v0 = row / 3f, v1 = (row + 1) / 3f;

                var iconGo = new GameObject($"PadIcon_{iconType}");
                iconGo.transform.SetParent(root.transform, false);
                iconGo.transform.localPosition = new Vector3(0f, 0.106f, string.IsNullOrEmpty(shortLabel) ? 0f : 0.15f * s);
                iconGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                iconGo.transform.localScale = Vector3.one * s;
                var mf = iconGo.AddComponent<MeshFilter>();
                var mr = iconGo.AddComponent<MeshRenderer>();
                const string quadMeshDir = "Assets/_Game/Art/Models/Meshy/BakedMeshes";
                Directory.CreateDirectory(quadMeshDir);
                string quadMeshPath = $"{quadMeshDir}/PadIconQuad_{iconType}.asset";
                Mesh qm = AssetDatabase.LoadAssetAtPath<Mesh>(quadMeshPath);
                if (qm == null)
                {
                    qm = new Mesh { name = $"PadIconQuad_{iconType}" };
                    float half = 0.42f;
                    qm.vertices = new[]
                    {
                        new Vector3(-half, -half, 0f),
                        new Vector3( half, -half, 0f),
                        new Vector3(-half,  half, 0f),
                        new Vector3( half,  half, 0f)
                    };
                    qm.uv = new[]
                    {
                        new Vector2(u0, v0),
                        new Vector2(u1, v0),
                        new Vector2(u0, v1),
                        new Vector2(u1, v1)
                    };
                    qm.triangles = new[] { 0, 2, 1, 2, 3, 1 };
                    qm.RecalculateNormals();
                    AssetDatabase.CreateAsset(qm, quadMeshPath);
                }
                mf.sharedMesh = qm;
                mr.sharedMaterial = padIconAtlasMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            // Crisp deep-brown (#3B2716) short price/function label inside ONE shared World-Space Canvas (1 SetPass for all 26 labels!)
            if (!string.IsNullOrEmpty(shortLabel) && sharedWorldCanvas != null)
            {
                var lblGo = new GameObject($"PadLabel_{name}");
                lblGo.transform.SetParent(sharedWorldCanvas, false);
                var rt = lblGo.AddComponent<RectTransform>();
                rt.position = pos + new Vector3(0f, 0.114f, -0.45f * s);
                rt.rotation = Quaternion.Euler(90f, 0f, 0f);
                rt.sizeDelta = new Vector2(180f, 52f);
                rt.localScale = Vector3.one * (0.0092f * s);
                var uiTxt = lblGo.AddComponent<Text>();
                uiTxt.text = shortLabel;
                if (sharedFont != null) uiTxt.font = sharedFont;
                uiTxt.fontSize = 36;
                uiTxt.fontStyle = FontStyle.Bold;
                uiTxt.alignment = TextAnchor.MiddleCenter;
                uiTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
                uiTxt.verticalOverflow = VerticalWrapMode.Overflow;
                uiTxt.raycastTarget = false;
                uiTxt.color = new Color(0.231f, 0.153f, 0.086f, 1f); // #3B2716 deep warm brown
            }
        }

        private static GameObject CreateLocalSphere(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = mat;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static int FindHelperFirstCost(EconomySSOT ssot, string roleId, int fallback)
        {
            if (ssot?.helpers?.roles == null) return fallback;
            for (int i = 0; i < ssot.helpers.roles.Length; i++)
                if (ssot.helpers.roles[i].id == roleId) return ssot.helpers.roles[i].first_hire_cost;
            return fallback;
        }

        /// <summary>
        /// Enforces Lightweight Meshy Albedo Import Rule:
        /// Keeps ONLY Albedo maps (deletes Normal/Metallic/Roughness/Bump/AO), sets ASTC 6x6 + Read/Write OFF,
        /// caps large buildings (Barn/RetailShop) at 512px and animals/characters/machines/vehicles at 256px (total VRAM <= 3 MB).
        /// </summary>
        private static void EnforceMeshyTexture2080Rule()
        {
            const string meshyRoot = "Assets/_Game/Art/Models/Meshy";
            if (!Directory.Exists(meshyRoot)) return;
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { meshyRoot });
            int kept256 = 0, kept512 = 0, stripped = 0;
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                bool isPbrMap = path.IndexOf("Normal", StringComparison.OrdinalIgnoreCase) >= 0
                    || path.IndexOf("Metallic", StringComparison.OrdinalIgnoreCase) >= 0
                    || path.IndexOf("Roughness", StringComparison.OrdinalIgnoreCase) >= 0
                    || path.IndexOf("Bump", StringComparison.OrdinalIgnoreCase) >= 0
                    || path.IndexOf("AO", StringComparison.OrdinalIgnoreCase) >= 0;
                if (isPbrMap)
                {
                    AssetDatabase.DeleteAsset(path);
                    stripped++;
                    continue;
                }
                // Keep 512px pure Albedo (ASTC 6x6) for all Meshy buildings & vehicles (Bakery, Loom, Cheese, Garage, BlueGarage, Windmill, FeederPickup, Barn, Shop, WholesaleTruck!)
                bool isLargeBuilding = path.IndexOf("08_CheesePress", StringComparison.OrdinalIgnoreCase) >= 0
                    || path.IndexOf("09_WeavingLoom", StringComparison.OrdinalIgnoreCase) >= 0
                    || path.IndexOf("10_BakeryOven", StringComparison.OrdinalIgnoreCase) >= 0
                    || path.IndexOf("12_BarnWarehouse", StringComparison.OrdinalIgnoreCase) >= 0
                    || path.IndexOf("13_RetailShop", StringComparison.OrdinalIgnoreCase) >= 0
                    || path.IndexOf("14_MowerGarage", StringComparison.OrdinalIgnoreCase) >= 0
                    || path.IndexOf("19_WholesaleTruck", StringComparison.OrdinalIgnoreCase) >= 0
                    || path.IndexOf("Workshop", StringComparison.OrdinalIgnoreCase) >= 0
                    || path.IndexOf("Windmill", StringComparison.OrdinalIgnoreCase) >= 0
                    || path.IndexOf("Garage", StringComparison.OrdinalIgnoreCase) >= 0
                    || path.IndexOf("Pickup", StringComparison.OrdinalIgnoreCase) >= 0;
                int cap = isLargeBuilding ? 512 : 256;
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp != null)
                {
                    bool dirty = false;
                    if (imp.maxTextureSize != cap) { imp.maxTextureSize = cap; dirty = true; }
                    if (imp.isReadable) { imp.isReadable = false; dirty = true; }
                    if (!imp.sRGBTexture) { imp.sRGBTexture = true; dirty = true; }
                    var andSet = imp.GetPlatformTextureSettings("Android");
                    if (!andSet.overridden || andSet.maxTextureSize != cap || andSet.format != TextureImporterFormat.ASTC_6x6) dirty = true;
                    if (dirty)
                    {
                        SetMobileAstc6x6(imp, cap);
                        imp.SaveAndReimport();
                    }
                    if (cap == 512) kept512++; else kept256++;
                }
            }
            Debug.Log($"[CozyMow] Meshy Albedo Import Rule applied: 256px={kept256}, 512px(large buildings)={kept512}, PBR stripped={stripped} (ASTC 6x6, Read/Write OFF).");
        }

        private static Material CreateTexturedMeshyMat(string matName, string albedoPath, float outlineWidth, float outlineZBias, bool enableRim = false, Color? tint = null)
        {
            Material m = CreateMat(matName, tint ?? Color.white, enableOutline: true, outlineWidth: outlineWidth, outlineZBias: outlineZBias);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            if (tex != null && m.HasProperty("_BaseMap"))
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", Vector2.one);
                m.SetTextureOffset("_BaseMap", Vector2.zero);
            }
            if (m.HasProperty("_EnableRim")) m.SetFloat("_EnableRim", enableRim ? 1f : 0f);
            if (m.HasProperty("_RimStrength")) m.SetFloat("_RimStrength", enableRim ? 0.30f : 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static int GetPadIconAtlasCell(string iconType)
        {
            switch (iconType)
            {
                case "cheese": return 6;  // (0,2)
                case "wool": return 7;    // (1,2)
                case "cake": return 8;    // (2,2)
                case "shop": return 3;    // (0,1)
                case "coin": return 4;    // (1,1)
                case "crate": return 5;   // (2,1)
                case "hay": return 0;     // (0,0)
                case "wrench": return 1;  // (1,0)
                case "diamond": return 2; // (2,0)
                default: return 4;
            }
        }

        /// <summary>
        /// Generates a single shared 512x512 3x3 crisp 2D flat icon atlas (transparent background, warm dark-brown outlines)
        /// for all ground interaction pads (1 shared material -> minimal Draw Calls, ~0.12 MB ASTC VRAM).
        /// </summary>
        private static Material CreateOrLoadPadIconAtlasMat()
        {
            const string texDir = "Assets/_Game/Art/Textures/Stage1";
            Directory.CreateDirectory(texDir);
            string texPath = $"{texDir}/T_S1_PadIconAtlas.png";

            const int size = 512;
            const int cell = 170;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(0f, 0f, 0f, 0f);

            Color ink = new Color(0.290f, 0.188f, 0.114f, 1f);    // #4A301D warm dark brown
            Color gold = new Color(0.955f, 0.765f, 0.295f, 1f);
            Color goldDark = new Color(0.840f, 0.595f, 0.180f, 1f);
            Color sky = new Color(0.373f, 0.659f, 0.827f, 1f);    // #5FA8D3
            Color skyLight = new Color(0.680f, 0.865f, 0.960f, 1f);
            Color brick = new Color(0.875f, 0.478f, 0.306f, 1f);  // #DF7A4E
            Color cream = new Color(0.996f, 0.965f, 0.895f, 1f);
            Color wood = new Color(0.710f, 0.495f, 0.285f, 1f);
            Color red = new Color(0.860f, 0.335f, 0.285f, 1f);
            Color steel = new Color(0.470f, 0.515f, 0.565f, 1f);

            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    int idx = r * 3 + c;
                    int ox = c * cell;
                    int oy = r * cell;
                    for (int py = 0; py < cell; py++)
                    {
                        float v = (py + 0.5f) / cell * 2f - 1f; // -1..1
                        for (int px = 0; px < cell; px++)
                        {
                            float u = (px + 0.5f) / cell * 2f - 1f; // -1..1
                            Color col = Color.clear;

                            if (idx == 6) // Cheese wedge
                            {
                                bool inWedge = v > -0.45f && v < (0.48f - (u + 0.65f) * 0.62f) && u > -0.66f && u < 0.68f;
                                bool inBorder = v > -0.53f && v < (0.56f - (u + 0.65f) * 0.62f) && u > -0.74f && u < 0.76f;
                                if (inWedge)
                                {
                                    col = gold;
                                    if (Vector2.Distance(new Vector2(u, v), new Vector2(-0.22f, -0.04f)) < 0.14f
                                        || Vector2.Distance(new Vector2(u, v), new Vector2(0.18f, -0.18f)) < 0.11f
                                        || Vector2.Distance(new Vector2(u, v), new Vector2(-0.36f, 0.22f)) < 0.09f)
                                        col = goldDark;
                                }
                                else if (inBorder) col = ink;
                            }
                            else if (idx == 7) // Wool / yarn ball with knitting needle
                            {
                                float d = Mathf.Sqrt(u * u + v * v);
                                float needleDist = Mathf.Abs(u - v);
                                if (d < 0.56f)
                                {
                                    col = sky;
                                    if (Mathf.Sin((u * 8f + v * 5f)) > 0.72f || Mathf.Sin((u * 5f - v * 9f)) > 0.78f) col = skyLight;
                                }
                                else if (d < 0.65f) col = ink;
                                else if (needleDist < 0.07f && Mathf.Abs(u + v) < 1.35f) col = wood;
                                if (Vector2.Distance(new Vector2(u, v), new Vector2(0.66f, 0.66f)) < 0.12f) col = ink;
                            }
                            else if (idx == 8) // Bakery loaf / frosted cupcake
                            {
                                bool baseCup = v > -0.60f && v < 0.02f && Mathf.Abs(u) < (0.42f + (v + 0.60f) * 0.28f);
                                bool baseBorder = v > -0.68f && v < 0.08f && Mathf.Abs(u) < (0.50f + (v + 0.60f) * 0.28f);
                                float topD = Vector2.Distance(new Vector2(u * 0.85f, (v - 0.12f) * 1.15f), Vector2.zero);
                                float cherryD = Vector2.Distance(new Vector2(u, v - 0.55f), Vector2.zero);
                                if (cherryD < 0.15f) col = red;
                                else if (cherryD < 0.21f) col = ink;
                                else if (topD < 0.48f && v > -0.04f) col = cream;
                                else if (topD < 0.56f && v > -0.06f) col = ink;
                                else if (baseCup) col = brick;
                                else if (baseBorder) col = ink;
                            }
                            else if (idx == 3) // Retail shop awning stall
                            {
                                bool awning = v > 0.10f && v < 0.58f && Mathf.Abs(u) < 0.68f;
                                bool awningBorder = v > 0.03f && v < 0.65f && Mathf.Abs(u) < 0.75f;
                                bool body = v > -0.60f && v <= 0.10f && Mathf.Abs(u) < 0.58f;
                                bool bodyBorder = v > -0.67f && v <= 0.10f && Mathf.Abs(u) < 0.65f;
                                if (awning) col = ((Mathf.FloorToInt((u + 0.7f) * 3.5f) % 2) == 0) ? red : cream;
                                else if (awningBorder) col = ink;
                                else if (body) col = (v < -0.18f && Mathf.Abs(u) < 0.28f) ? wood : cream;
                                else if (bodyBorder) col = ink;
                            }
                            else if (idx == 4) // Gold coin
                            {
                                float d = Mathf.Sqrt(u * u + v * v);
                                if (d < 0.42f)
                                {
                                    col = gold;
                                    if (Mathf.Abs(u) < 0.08f && Mathf.Abs(v) < 0.26f) col = cream;
                                    else if (Mathf.Abs(v) < 0.08f && Mathf.Abs(u) < 0.22f) col = cream;
                                }
                                else if (d < 0.56f) col = goldDark;
                                else if (d < 0.65f) col = ink;
                            }
                            else if (idx == 5) // Wooden warehouse crate
                            {
                                bool inner = Mathf.Abs(u) < 0.54f && Mathf.Abs(v) < 0.54f;
                                bool border = Mathf.Abs(u) < 0.63f && Mathf.Abs(v) < 0.63f;
                                if (inner)
                                {
                                    bool diag = Mathf.Abs(u - v) < 0.10f || Mathf.Abs(u + v) < 0.10f;
                                    bool frame = Mathf.Abs(u) > 0.40f || Mathf.Abs(v) > 0.40f;
                                    col = (diag || frame) ? wood : cream;
                                }
                                else if (border) col = ink;
                            }
                            else if (idx == 0) // Golden hay bale with 2 brown twine bands
                            {
                                bool bale = Mathf.Abs(u) < 0.62f && Mathf.Abs(v) < 0.44f;
                                bool border = Mathf.Abs(u) < 0.70f && Mathf.Abs(v) < 0.52f;
                                if (bale)
                                {
                                    bool band = Mathf.Abs(u - 0.28f) < 0.06f || Mathf.Abs(u + 0.28f) < 0.06f;
                                    col = band ? ink : gold;
                                }
                                else if (border) col = ink;
                            }
                            else if (idx == 1) // Mechanic wrench (Mower Garage)
                            {
                                float rotU = u * 0.707f + v * 0.707f;
                                float rotV = -u * 0.707f + v * 0.707f;
                                bool shaft = Mathf.Abs(rotU) < 0.13f && Mathf.Abs(rotV) < 0.55f;
                                float headA = Vector2.Distance(new Vector2(rotU, rotV - 0.48f), Vector2.zero);
                                float headB = Vector2.Distance(new Vector2(rotU, rotV + 0.48f), Vector2.zero);
                                bool notchA = Mathf.Abs(rotU) < 0.10f && rotV > 0.46f;
                                bool inWrench = (shaft || (headA < 0.25f && !notchA) || headB < 0.20f);
                                bool inOutline = ((Mathf.Abs(rotU) < 0.20f && Mathf.Abs(rotV) < 0.60f) || (headA < 0.32f && !notchA) || headB < 0.27f);
                                if (inWrench) col = steel;
                                else if (inOutline) col = ink;
                            }
                            else if (idx == 2) // Faceted wholesale diamond
                            {
                                float manh = Mathf.Abs(u) + Mathf.Abs(v) * 0.92f;
                                if (manh < 0.58f)
                                {
                                    col = (v > 0.06f) ? skyLight : sky;
                                    if (Mathf.Abs(u) < 0.14f && v > -0.10f) col = cream;
                                }
                                else if (manh < 0.68f) col = ink;
                            }

                            int gx = ox + px;
                            int gy = oy + py;
                            if (gx < size && gy < size) pixels[gy * size + gx] = col;
                        }
                    }
                }
            }

            Texture2D atlasTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (atlasTex == null)
            {
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(texPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceSynchronousImport);
                var imp = AssetImporter.GetAtPath(texPath) as TextureImporter;
                if (imp != null)
                {
                    imp.alphaIsTransparency = true;
                    imp.maxTextureSize = 512;
                    imp.isReadable = false;
                    imp.wrapMode = TextureWrapMode.Clamp;
                    imp.filterMode = FilterMode.Bilinear;
                    SetMobileAstc6x6(imp, 512);
                    imp.SaveAndReimport();
                }
                atlasTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }

            string matPath = $"{ArtMatRoot}/Mat_S1_PadIconAtlas.mat";
            Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(s);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != s) mat.shader = s;

            ConfigureTransparentUnlit(mat, atlasTex, Color.white, 2960);
            return mat;
        }

        private static void BuildPreviewPenAnimals(Transform pensRoot, GameObject prefabCow, GameObject prefabSheep, GameObject prefabChicken)
        {
            var previewRoot = new GameObject("PreviewPenAnimals");
            previewRoot.transform.SetParent(pensRoot, false);

            // 3 Cows strictly inside LV.1 Cow Pen (eastFixedX = -0.45f, X: -8.45..-0.45, Z: 19.2±2.5)
            Vector3[] cowOffsets = { new Vector3(-2.1f, 0.04f, 0.5f), new Vector3(0.1f, 0.04f, 0.7f), new Vector3(1.5f, 0.04f, -0.7f) };
            Vector3 cowCenter = new Vector3(-4.45f, 0f, 19.2f);
            for (int i = 0; i < cowOffsets.Length && prefabCow != null; i++)
                SpawnPreviewAnimal(previewRoot.transform, $"PreviewCow_{i}", prefabCow, cowCenter + cowOffsets[i], 2.40f, 140f + i * 55f);

            // 3 Fluffy Sheep strictly inside LV.1 Sheep Pen (eastFixedX = -0.45f, X: -8.45..-0.45, Z: 12.2±2.5)
            Vector3[] sheepOffsets = { new Vector3(-2.2f, 0.04f, 0.5f), new Vector3(0.2f, 0.04f, -0.5f), new Vector3(1.6f, 0.04f, 0.4f) };
            Vector3 sheepCenter = new Vector3(-4.45f, 0f, 12.2f);
            for (int i = 0; i < sheepOffsets.Length && prefabSheep != null; i++)
                SpawnPreviewAnimal(previewRoot.transform, $"PreviewSheep_{i}", prefabSheep, sheepCenter + sheepOffsets[i], 1.78f, 120f + i * 70f);

            // 4 Chickens strictly inside LV.1 Chicken Pen (eastFixedX = -0.45f, X: -8.45..-0.45, Z: 5.1±2.5)
            Vector3[] chickOffsets = { new Vector3(-1.4f, 0.04f, -0.9f), new Vector3(0.3f, 0.04f, -0.5f), new Vector3(1.5f, 0.04f, -0.8f), new Vector3(1.8f, 0.04f, 0.6f) };
            Vector3 chickCenter = new Vector3(-4.45f, 0f, 5.1f);
            for (int i = 0; i < chickOffsets.Length && prefabChicken != null; i++)
                SpawnPreviewAnimal(previewRoot.transform, $"PreviewChicken_{i}", prefabChicken, chickCenter + chickOffsets[i], 0.96f, 110f + i * 65f);
        }

        private static void SpawnPreviewAnimal(Transform parent, string name, GameObject prefab, Vector3 worldPos, float targetSize, float yawDeg)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (inst == null) inst = UnityEngine.Object.Instantiate(prefab);
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.position = Vector3.zero;
            inst.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            inst.transform.localScale = Vector3.one;
            CleanHierarchy(inst);
            if (TryGetHierarchyBounds(inst, out Bounds b))
            {
                float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (maxDim > 0.001f) inst.transform.localScale = Vector3.one * (targetSize / maxDim);
                if (TryGetHierarchyBounds(inst, out b))
                    inst.transform.position = worldPos + new Vector3(inst.transform.position.x - b.center.x, inst.transform.position.y - b.min.y, inst.transform.position.z - b.center.z);
            }
            else inst.transform.position = worldPos;
        }

        private static void BuildLandscapeTransitionScatter(Transform envRoot, Material matTuftGreen, Material matPebble)
        {
            var scatterRoot = new GameObject("01b_Landscape_Transition_Scatter");
            scatterRoot.transform.SetParent(envRoot, false);

            // Fence corners, pen edges, grass-frame borders, barn & garage corners
            Vector2[] clusterPx =
            {
                new Vector2(68f, 52f), new Vector2(290f, 56f), new Vector2(745f, 56f), new Vector2(1180f, 56f),
                new Vector2(315f, 295f), new Vector2(315f, 535f), new Vector2(715f, 295f), new Vector2(715f, 535f),
                new Vector2(75f, 808f), new Vector2(465f, 808f), new Vector2(860f, 808f),
                new Vector2(75f, 1308f), new Vector2(465f, 1308f), new Vector2(860f, 1308f),
                new Vector2(920f, 500f), new Vector2(1185f, 650f), new Vector2(890f, 895f), new Vector2(1150f, 1075f)
            };

            for (int i = 0; i < clusterPx.Length; i++)
            {
                Vector3 p = PxToWorld(clusterPx[i].x, clusterPx[i].y, 0.03f);
                // Small low-poly grass tuft accent (2 crossed tiny blades)
                var t1 = CreateLocalBox(scatterRoot.transform, $"CornerTuftA_{i}", p + new Vector3(0f, 0.12f, 0f), new Vector3(0.22f, 0.24f, 0.08f), matTuftGreen);
                t1.transform.rotation = Quaternion.Euler(10f, i * 37f, 14f);
                var t2 = CreateLocalBox(scatterRoot.transform, $"CornerTuftB_{i}", p + new Vector3(0.14f, 0.10f, 0.08f), new Vector3(0.18f, 0.20f, 0.07f), matTuftGreen);
                t2.transform.rotation = Quaternion.Euler(-12f, i * 53f + 45f, -10f);

                // Every 2nd spot: tiny faceted low-poly pebble
                if (i % 2 == 0)
                {
                    var st = CreateLocalBox(scatterRoot.transform, $"Pebble_{i}", p + new Vector3(-0.22f, 0.06f, 0.16f), new Vector3(0.26f, 0.12f, 0.20f), matPebble);
                    st.transform.rotation = Quaternion.Euler(4f, i * 29f, -6f);
                }
                // Every 3rd spot: tiny meadow flower prefab
                if (i % 3 == 1)
                {
                    PlacePrefabFit(scatterRoot.transform, $"BorderFlower_{i}",
                        "Assets/ThirdParty/Farm Life/Content/Prefabs/Plants/Flower.prefab",
                        p + new Vector3(0.26f, 0.01f, -0.15f), 0.42f, i * 48f);
                }
            }
        }

        private static void CreateGlobalPostProcessVolume()
        {
            const string profilePath = "Assets/_Game/Settings/Stage1_VolumeProfile.asset";
            Directory.CreateDirectory(Path.GetDirectoryName(profilePath));
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }

            if (!profile.TryGet<Tonemapping>(out var tonemap))
                tonemap = profile.Add<Tonemapping>(true);
            tonemap.active = true;
            tonemap.mode.Override(TonemappingMode.ACES);

            if (!profile.TryGet<ColorAdjustments>(out var colorAdj))
                colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.active = true;
            colorAdj.postExposure.Override(0.0f);
            colorAdj.contrast.Override(4f);
            colorAdj.colorFilter.Override(Color.white);
            colorAdj.saturation.Override(0f);

            if (!profile.TryGet<Bloom>(out var bloom))
                bloom = profile.Add<Bloom>(true);
            bloom.active = false;

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var volGo = new GameObject("00_GlobalPostProcessVolume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = profile;
        }

        private static void LogSceneRenderStats()
        {
            var rends = UnityEngine.Object.FindObjectsOfType<Renderer>(false);
            var uniqueMats = new HashSet<Material>();
            int toonMatCount = 0;
            int totalSubmeshes = 0;
            for (int i = 0; i < rends.Length; i++)
            {
                if (!rends[i].enabled) continue;
                var ms = rends[i].sharedMaterials;
                totalSubmeshes += ms.Length;
                for (int m = 0; m < ms.Length; m++)
                {
                    if (ms[m] != null && uniqueMats.Add(ms[m]))
                    {
                        if (ms[m].shader != null && ms[m].shader.name == "CozyMow/CozyLowPolyToon")
                            toonMatCount++;
                    }
                }
            }
            // Estimate total VRAM of added custom ground/UI textures + Meshy Albedo textures (ASTC 6x6 = ~3.56 bits/pixel + 1.33x mipmaps)
            long diskBytes = 0;
            double groundVramMB = 0.0;
            double meshyVramMB = 0.0;
            const string texDir = "Assets/_Game/Art/Textures/Stage1";
            if (Directory.Exists(texDir))
            {
                string[] pngs = Directory.GetFiles(texDir, "*.png");
                for (int i = 0; i < pngs.Length; i++)
                {
                    diskBytes += new FileInfo(pngs[i]).Length;
                    var t = AssetDatabase.LoadAssetAtPath<Texture2D>(pngs[i].Replace('\\', '/'));
                    if (t != null) groundVramMB += (t.width * (double)t.height * 3.56 / 8.0 * 1.33) / (1024.0 * 1024.0);
                }
            }
            string[] meshyTexGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Game/Art/Models/Meshy" });
            for (int i = 0; i < meshyTexGuids.Length; i++)
            {
                string tp = AssetDatabase.GUIDToAssetPath(meshyTexGuids[i]);
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
                if (t != null) meshyVramMB += (t.width * (double)t.height * 3.56 / 8.0 * 1.33) / (1024.0 * 1024.0);
            }
            Debug.Log($"[CozyMow] STATS: ActiveRenderers={rends.Length}, Submeshes={totalSubmeshes}, UniqueMaterials={uniqueMats.Count}, CozyLowPolyToonMats={toonMatCount}, GroundUI_VRAM={groundVramMB:F2}MB, MeshyAlbedo({meshyTexGuids.Length})_VRAM={meshyVramMB:F2}MB, TotalAddedVRAM={(groundVramMB + meshyVramMB):F2}MB ASTC6x6 (budget <= 3.0MB, Batches <= 50)");
            for (int i = 0; i < rends.Length; i++)
            {
                var r = rends[i];
                if (!r.enabled) continue;
                string n = r.name;
                if (n.Contains("OuterMeadowSkirt") || n.Contains("SunnyHill") || n.Contains("AsphaltRoad") || n.Contains("NorthSidewalk") || n.Contains("Ground") || n.Contains("Lawn"))
                    continue;
                if (r.bounds.size.magnitude > 120f)
                {
                    Debug.LogWarning($"[CozyMow] HUGE_BOUNDS: name={n}, layer={LayerMask.LayerToName(r.gameObject.layer)}({r.gameObject.layer}), center={r.bounds.center}, size={r.bounds.size}, mat={(r.sharedMaterial != null ? r.sharedMaterial.name : "null")}, shader={(r.sharedMaterial != null && r.sharedMaterial.shader != null ? r.sharedMaterial.shader.name : "null")}");
                }
            }
        }

        private static void ApplyBaseMap(Material mat, Texture2D tex, Vector2 tiling)
        {
            if (mat == null || tex == null) return;
            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            EditorUtility.SetDirty(mat);
        }

        /// <summary>
        /// Enforces Mini-Game WebGL texture budget on ThirdParty Albedo textures (MaxSize<=512, ASTC 6x6, non-readable).
        /// </summary>
        private static void OptimizeThirdPartyTexturesForMiniGame()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/ThirdParty" });
            int optimized = 0;
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                bool isLargeEnv = path.IndexOf("Building", StringComparison.OrdinalIgnoreCase) >= 0
                    || path.IndexOf("Ground", StringComparison.OrdinalIgnoreCase) >= 0;
                int cap = isLargeEnv ? 1024 : 512;
                bool dirty = false;
                if (imp.maxTextureSize > cap) { imp.maxTextureSize = cap; dirty = true; }
                if (imp.isReadable) { imp.isReadable = false; dirty = true; }
                if (dirty)
                {
                    SetMobileAstc6x6(imp, cap);
                    imp.SaveAndReimport();
                    optimized++;
                }
            }
            if (optimized > 0) Debug.Log($"[CozyMow] Optimized {optimized} ThirdParty textures (MaxSize<=512/1024, Read/Write OFF, ASTC 6x6).");
        }

        private static void SetMobileAstc6x6(TextureImporter imp, int maxSize)
        {
            string[] platforms = { "Android", "iPhone", "WebGL" };
            for (int p = 0; p < platforms.Length; p++)
            {
                var ps = imp.GetPlatformTextureSettings(platforms[p]);
                ps.overridden = true;
                ps.maxTextureSize = maxSize;
                ps.format = platforms[p] == "WebGL" ? TextureImporterFormat.DXT1 : TextureImporterFormat.ASTC_6x6;
                imp.SetPlatformTextureSettings(ps);
            }
        }

        /// <summary>
        /// Generates seamless hand-painted 512x512 Albedo textures for the 3 dominant ground surfaces:
        /// 0 = Warm Sand Dirt (#DFC599 + subtle grain/wheel streaks),
        /// 1 = Faceted Low-Poly Green Grass Patchwork + mowing stripes,
        /// 2 = Sunlit Cobblestone Path with earthy grout joints.
        /// </summary>
        private static Texture2D GenerateOrLoadGroundTexture(string texName, int size, int style, bool forceRegenerate = false)
        {
            const string dir = "Assets/_Game/Art/Textures/Stage1";
            Directory.CreateDirectory(dir);
            string path = $"{dir}/{texName}.png";
            if (forceRegenerate || !File.Exists(path))
            {
                var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    float v = y / (float)size;
                    for (int x = 0; x < size; x++)
                    {
                        float u = x / (float)size;
                        Color c;
                        if (style == 0)
                        {
                            // Warm sand dirt (#DFC599) + soft organic painterly waves + fine sand speckles
                            float n1 = Mathf.PerlinNoise(u * 6f + 1.3f, v * 6f + 2.7f);
                            float n2 = Mathf.PerlinNoise(u * 22f + 5.1f, v * 22f + 8.4f);
                            float streak = Mathf.Sin((u * 3f + n1 * 0.4f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                            float grain = (Mathf.PerlinNoise(u * 64f, v * 64f) - 0.5f) * 0.055f;
                            Color baseSand = new Color(0.875f, 0.773f, 0.600f); // #DFC599
                            Color warmTrack = new Color(0.835f, 0.715f, 0.530f);
                            Color sunlitPatch = new Color(0.915f, 0.825f, 0.655f);
                            c = Color.Lerp(warmTrack, baseSand, Mathf.Clamp01(n1 * 0.7f + streak * 0.3f));
                            c = Color.Lerp(c, sunlitPatch, Mathf.Clamp01((n2 - 0.45f) * 0.8f));
                            c.r = Mathf.Clamp01(c.r + grain);
                            c.g = Mathf.Clamp01(c.g + grain * 0.9f);
                            c.b = Mathf.Clamp01(c.b + grain * 0.7f);
                        }
                        else if (style == 1)
                        {
                            // Low-contrast creamy pastel yellow-green grass (#94D15A light / #85C44E dark) — ZERO neon green!
                            const float cells = 5f;
                            float gx = u * cells, gy = v * cells;
                            int ix = Mathf.FloorToInt(gx), iy = Mathf.FloorToInt(gy);
                            float fx = gx - ix, fy = gy - iy;
                            int triId = (fx + fy > 1f) ? 1 : 0;
                            float hash = Mathf.Sin((ix * 127.1f + iy * 311.7f + triId * 74.7f)) * 43758.5453f;
                            hash = hash - Mathf.Floor(hash);
                            float stripe = (Mathf.FloorToInt(u * 4f) % 2 == 0) ? 0.016f : -0.014f;
                            Color gLight = new Color(0.580f, 0.820f, 0.353f); // #94D15A
                            Color gDark = new Color(0.522f, 0.769f, 0.306f);  // #85C44E
                            c = Color.Lerp(gDark, gLight, 0.25f + hash * 0.55f);
                            c.r = Mathf.Clamp01(c.r + stripe);
                            c.g = Mathf.Clamp01(c.g + stripe * 1.05f);
                            c.b = Mathf.Clamp01(c.b + stripe * 0.55f);
                        }
                        else
                        {
                            // Cobblestone path with warm-earth grout lines & varied sunlit stones
                            const float cols = 4f, rows = 6f;
                            float ry = v * rows;
                            int rowIdx = Mathf.FloorToInt(ry);
                            float rx = u * cols + (rowIdx % 2 == 0 ? 0f : 0.5f);
                            int colIdx = Mathf.FloorToInt(rx);
                            float lx = rx - colIdx, ly = ry - rowIdx;
                            float edge = Mathf.Min(Mathf.Min(lx, 1f - lx), Mathf.Min(ly, 1f - ly));
                            float h = Mathf.Sin(colIdx * 91.7f + rowIdx * 213.3f) * 19432.1f;
                            h = h - Mathf.Floor(h);
                            Color grout = new Color(0.66f, 0.58f, 0.46f);
                            Color stoneA = new Color(0.89f, 0.85f, 0.77f);
                            Color stoneB = new Color(0.82f, 0.77f, 0.68f);
                            Color stone = Color.Lerp(stoneB, stoneA, h);
                            float mask = Mathf.SmoothStep(0.06f, 0.14f, edge);
                            c = Color.Lerp(grout, stone, mask);
                        }
                        pixels[y * size + x] = c;
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp != null)
                {
                    imp.maxTextureSize = size;
                    imp.isReadable = false;
                    imp.wrapMode = TextureWrapMode.Repeat;
                    imp.filterMode = FilterMode.Bilinear;
                    SetMobileAstc6x6(imp, size);
                    imp.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void Build3DCobbleCrossPath(Transform envRoot, Material matGroutBed, Material matCobbleBase)
        {
            var pathRoot = new GameObject("GrassCrossCobblePath");
            pathRoot.transform.SetParent(envRoot, false);

            // Recessed earthy grout strips underneath
            CreateFlatBox(pathRoot.transform, "CrossGroutV", PxToWorld(463f, 1057.5f, 0.030f), new Vector3(1.05f, 0.018f, 11.45f), matGroutBed, false);
            CreateFlatBox(pathRoot.transform, "CrossGroutH", PxToWorld(465f, 1055f, 0.030f), new Vector3(19.85f, 0.018f, 1.05f), matGroutBed, false);

            Material matStoneA = CreateMat("Mat_S1_StepStoneA", new Color(0.90f, 0.86f, 0.78f));
            Material matStoneB = CreateMat("Mat_S1_StepStoneB", new Color(0.83f, 0.78f, 0.69f));
            Material matStoneC = CreateMat("Mat_S1_StepStoneC", new Color(0.93f, 0.90f, 0.83f));
            Material[] stoneMats = { matStoneA, matStoneB, matStoneC };

            // Raised 3D stepping stones along vertical arm (N-S)
            for (int i = 0; i < 16; i++)
            {
                float py = 835f + i * 29.5f;
                float xOff = (i % 2 == 0) ? -7f : 7f;
                var st = CreateLocalBox(pathRoot.transform, $"StepV_{i}", PxToWorld(463f + xOff, py, 0.052f),
                    new Vector3(0.68f + (i % 3) * 0.07f, 0.052f, 0.56f + ((i + 1) % 2) * 0.08f), stoneMats[i % 3]);
                st.transform.rotation = Quaternion.Euler(0f, ((i * 19) % 15) - 7f, 0f);
            }
            // Raised 3D stepping stones along horizontal arm (W-E)
            for (int i = 0; i < 28; i++)
            {
                float px = 78f + i * 28.6f;
                if (Mathf.Abs(px - 463f) < 22f) continue; // Keep center intersection uncluttered
                float yOff = (i % 2 == 0) ? -6f : 6f;
                var st = CreateLocalBox(pathRoot.transform, $"StepH_{i}", PxToWorld(px, 1055f + yOff, 0.052f),
                    new Vector3(0.58f + (i % 2) * 0.09f, 0.052f, 0.68f + (i % 3) * 0.06f), stoneMats[(i + 1) % 3]);
                st.transform.rotation = Quaternion.Euler(0f, ((i * 23) % 15) - 7f, 0f);
            }
        }

        /// <summary>
        /// Instantiates a prefab, cleans any broken scripts/colliders, uniformly scales its largest
        /// horizontal/total extent to targetSizeMeters, and snaps bounds.min.y flush onto position.y.
        /// </summary>
        private static GameObject PlacePrefabFit(
            Transform parent, string objName, string assetPath,
            Vector3 position, float targetSizeMeters, float yawDeg, bool localSpace = false)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[CozyMow] Missing prefab at {assetPath} for {objName}");
                return null;
            }

            GameObject inst = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (inst == null) inst = UnityEngine.Object.Instantiate(prefab);
            inst.name = objName;
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = Vector3.zero;
            // Preserve the prefab's own upright axis rotation instead of wiping it out!
            inst.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f) * prefab.transform.localRotation;
            inst.transform.localScale = Vector3.one;

            // Remove missing scripts and heavy mesh colliders on decorative art
            CleanHierarchy(inst);

            Bounds b;
            if (TryGetHierarchyBounds(inst, out b))
            {
                float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (maxDim > 0.0001f)
                {
                    float scale = targetSizeMeters / maxDim;
                    inst.transform.localScale = Vector3.one * scale;
                }
                if (TryGetHierarchyBounds(inst, out b))
                {
                    Vector3 centerOffset = new Vector3(
                        inst.transform.position.x - b.center.x,
                        inst.transform.position.y - b.min.y,
                        inst.transform.position.z - b.center.z);
                    if (localSpace)
                    {
                        inst.transform.position = parent.TransformPoint(position) + centerOffset;
                    }
                    else
                    {
                        inst.transform.position = position + centerOffset;
                    }
                }
            }
            else
            {
                if (localSpace) inst.transform.localPosition = position;
                else inst.transform.position = position;
            }

            return inst;
        }

        private static void CleanHierarchy(GameObject root)
        {
            var transforms = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                GameObject go = transforms[i].gameObject;
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
                // Disable Animator in static scene preview so posed animals stand naturally on ground
                var cols = go.GetComponents<Collider>();
                for (int c = 0; c < cols.Length; c++)
                {
                    UnityEngine.Object.DestroyImmediate(cols[c]);
                }
            }
        }

        private static bool TryGetHierarchyBounds(GameObject root, out Bounds bounds)
        {
            var rends = root.GetComponentsInChildren<Renderer>(true);
            bool hasAny = false;
            bounds = new Bounds(root.transform.position, Vector3.zero);
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] == null || !rends[i].enabled) continue;
                if (!hasAny) { bounds = rends[i].bounds; hasAny = true; }
                else bounds.Encapsulate(rends[i].bounds);
            }
            return hasAny;
        }

        private static GameObject CreateFlatBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!keepCollider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject CreateActionPad(Transform parent, string name, Vector3 pos, float diameter, Material mat, string label)
        {
            var pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pad.name = name;
            pad.transform.SetParent(parent, false);
            pad.transform.position = pos;
            pad.transform.localScale = new Vector3(diameter, 0.03f, diameter);
            pad.GetComponent<MeshRenderer>().sharedMaterial = mat;
            UnityEngine.Object.DestroyImmediate(pad.GetComponent<Collider>());
            if (!string.IsNullOrEmpty(label))
            {
                CreateWorldLabel(parent, $"Label_{name}", label, pos + new Vector3(0f, 0.85f, 0f), new Color(1f, 0.97f, 0.85f), 0.09f);
            }
            return pad;
        }

        private static void CreateWorldLabel(Transform parent, string objName, string text, Vector3 position, Color color, float characterSize)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(48f, 0f, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 36;
            tm.characterSize = characterSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;
        }

        private static Material CreateMat(string matName, Color col, bool enableOutline = false, float outlineWidth = 0.014f, float outlineZBias = 0.08f)
        {
            string path = $"{ArtMatRoot}/{matName}.mat";
            Shader s = Shader.Find("CozyMow/CozyLowPolyToon") ?? Shader.Find("CozyMow/CozyToonURP") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(s);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != s)
            {
                mat.shader = s;
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
            if (mat.HasProperty("_ShadowColor")) mat.SetColor("_ShadowColor", new Color(0.620f, 0.651f, 0.784f, 1f)); // #9EA6C8 airy lavender-blue
            if (mat.HasProperty("_ShadowThreshold")) mat.SetFloat("_ShadowThreshold", 0.48f);
            if (mat.HasProperty("_ShadowSmoothness")) mat.SetFloat("_ShadowSmoothness", 0.16f);
            if (mat.HasProperty("_ContactAOStrength")) mat.SetFloat("_ContactAOStrength", 0.09f);
            if (mat.HasProperty("_ContactAOHeight")) mat.SetFloat("_ContactAOHeight", 0.25f);
            if (mat.HasProperty("_ShadowSmoothness")) mat.SetFloat("_ShadowSmoothness", 0.16f);
            if (mat.HasProperty("_TopLightColor")) mat.SetColor("_TopLightColor", new Color(1.0f, 0.97f, 0.90f, 1f));
            if (mat.HasProperty("_TopLightStrength")) mat.SetFloat("_TopLightStrength", 0.14f);
            if (mat.HasProperty("_EnableRim")) mat.SetFloat("_EnableRim", 0f);
            if (mat.HasProperty("_RimStrength")) mat.SetFloat("_RimStrength", 0f);
            if (mat.HasProperty("_EnableOutline")) mat.SetFloat("_EnableOutline", enableOutline ? 1f : 0f);
            if (mat.HasProperty("_OutlineColor")) mat.SetColor("_OutlineColor", new Color(0.290f, 0.188f, 0.114f, 1f)); // #4A301D
            if (mat.HasProperty("_OutlineWidth")) mat.SetFloat("_OutlineWidth", outlineWidth);
            if (mat.HasProperty("_OutlineZBias")) mat.SetFloat("_OutlineZBias", outlineZBias);
            if (mat.HasProperty("_UseSmoothNormalUV3")) mat.SetFloat("_UseSmoothNormalUV3", 1f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static float SetUrpShadowDistance(float newDistance)
        {
            RenderPipelineAsset urp = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(UrpAssetPath)
                ?? GraphicsSettings.currentRenderPipeline
                ?? GraphicsSettings.defaultRenderPipeline;
            if (urp == null) return 65f;
            if (GraphicsSettings.defaultRenderPipeline != urp) GraphicsSettings.defaultRenderPipeline = urp;
            QualitySettings.renderPipeline = urp;
            float prev = 65f;
            var prop = urp.GetType().GetProperty("shadowDistance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            if (prop != null && prop.CanWrite)
            {
                prev = (float)prop.GetValue(urp);
                prop.SetValue(urp, newDistance);
            }
            var so = new SerializedObject(urp);
            var sp = so.FindProperty("m_ShadowDistance");
            if (sp != null)
            {
                if (prop == null) prev = sp.floatValue;
                sp.floatValue = newDistance;
            }
            var msaaSp = so.FindProperty("m_MSAA");
            if (msaaSp != null) msaaSp.intValue = 4;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urp);
            return prev;
        }

        private static Material CreateOrLoadGrassMat()
        {
            string path = "Assets/_Game/WhiteboxMaterials/Mat_GrassInstanced.mat";
            Shader s = Shader.Find("CozyMow/GrassInstancedURP") ?? Shader.Find("Universal Render Pipeline/Lit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Directory.CreateDirectory("Assets/_Game/WhiteboxMaterials");
                mat = new Material(s) { enableInstancing = true };
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = s;
                mat.enableInstancing = true;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrLoadParticleMat()
        {
            string path = "Assets/_Game/WhiteboxMaterials/Mat_GrassParticle.mat";
            Shader s = Shader.Find("CozyMow/GrassParticleURP") ?? Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Directory.CreateDirectory("Assets/_Game/WhiteboxMaterials");
                mat = new Material(s);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = s;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureUrpBound()
        {
            if (GraphicsSettings.defaultRenderPipeline != null) return;
            RenderPipelineAsset urp = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(UrpAssetPath);
            if (urp != null)
            {
                GraphicsSettings.defaultRenderPipeline = urp;
                QualitySettings.renderPipeline = urp;
            }
        }
    }
}
#endif
