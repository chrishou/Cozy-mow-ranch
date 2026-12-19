#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Experimental.Rendering.Universal;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CozyMowRanch.Editor
{
    /// <summary>
    /// Production WebGL/Mobile Render Optimizer for Cozy Mow Ranch:
    /// 1. Configures 2 single-SetPass URP RenderObjects Outline Features (Layer 8 Outlined=0.013, Layer 9 OutlinedFine=0.0085).
    /// 2. Prunes Shadow Casters to < 80 (Buildings, Trees, Large Vehicles, Machines, Combined Fences ONLY).
    /// 3. Combines static meshes by (Material, Layer, ShadowCastingMode) & marks BatchingStatic to crush Batches <= 60.
    /// 4. Profiles Top Triangle Contributors so total Tris stays <= 110k.
    /// </summary>
    public static class CozyRenderOptimizer
    {
        private const string RendererAssetPath = "Assets/_Game/Settings/CozyMow_URP_Mobile_Renderer.asset";
        private const string ArtMatRoot = "Assets/_Game/Art/Materials/Stage1";
        private const string CombinedMeshDir = "Assets/_Game/Art/Models/CombinedStatic";
        public const int LayerDefault = 0;
        public const int LayerOutlinedBold = 8; // "Outlined"
        public const int LayerOutlinedFine = 9; // "OutlinedFine"

        public static void TestStaticCombineOnUnsealedScene()
        {
            const string scenePath = "Assets/_Game/Scenes/Stage1_Ranch.scene";
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Debug.Log("[CozyMow] === BEFORE BUILD-TIME COMBINE (Unsealed Dev Scene) ===");
            LogDetailedRenderBudget();
            CombineStaticSceneMeshesForBuild(scene);
            Debug.Log("[CozyMow] === AFTER BUILD-TIME COMBINE (In-Memory Preview, NOT Saved) ===");
            LogDetailedRenderBudget();
        }

        [MenuItem("CozyMow/渲染/静态合批预览 (Combine Static Batches)", false, 200)]
        public static void PreviewStaticCombineInScene()
        {
            UnsealActiveSceneRenderers();
            Scene activeScene = SceneManager.GetActiveScene();
            var (mergedSubmeshes, disabledRenderers, batchCount) = CombineStaticSceneMeshesForBuild(activeScene);
            if (!Application.isPlaying)
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
            }
            var root = GameObject.Find("00_CombinedStaticBatches");
            if (root != null)
            {
                Selection.activeGameObject = root;
                EditorGUIUtility.PingObject(root);
            }
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            LogDetailedRenderBudget();
            string msg = $"静态合批预览已完成！\n\n• 合并 Submesh：{mergedSubmeshes}\n• 隐藏原静态 Renderer：{disabledRenderers}\n• 生成合批节点 (00_CombinedStaticBatches)：{batchCount} 个\n\n提示：查看完 Stats 面板后，请点击\n「CozyMow/渲染/还原独立可编辑 (Unseal Static Batches)」恢复编辑状态。";
            Debug.Log($"[CozyMow] {msg.Replace("\n", " ")}");
            EditorUtility.DisplayDialog("静态合批预览完成", msg, "确定");
        }

        [MenuItem("CozyMow/渲染/还原独立可编辑 (Unseal Static Batches)", false, 201)]
        public static void UnsealActiveSceneMenu()
        {
            int reEnabled = UnsealActiveSceneRenderers();
            if (AssetDatabase.IsValidFolder(CombinedMeshDir))
            {
                AssetDatabase.DeleteAsset(CombinedMeshDir);
            }
            if (!Application.isPlaying)
            {
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            }
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            string msg = $"已还原场景为独立可编辑状态！\n\n• 恢复 MeshRenderer：{reEnabled} 个\n• 已清除 00_CombinedStaticBatches";
            Debug.Log($"[CozyMow] {msg.Replace("\n", " ")}");
            EditorUtility.DisplayDialog("已还原可编辑状态", msg, "确定");
        }

        private static int UnsealActiveSceneRenderers()
        {
            var oldRoot = GameObject.Find("00_CombinedStaticBatches");
            if (oldRoot != null)
            {
                UnityEngine.Object.DestroyImmediate(oldRoot);
            }

            int reEnabled = 0;
            var allRenderers = UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true);
            for (int i = 0; i < allRenderers.Length; i++)
            {
                var mr = allRenderers[i];
                if (mr == null || mr.enabled) continue;
                if ((GameObjectUtility.GetStaticEditorFlags(mr.gameObject) & StaticEditorFlags.BatchingStatic) != 0)
                {
                    mr.enabled = true;
                    reEnabled++;
                }
            }
            return reEnabled;
        }

        public static void RunFullSceneOptimization()
        {
            SetupUrpOutlineRendererFeatures();
            OptimizeMeshyAnimalAndPropPrefabs();
            AssignLayersAndPruneShadowsInScene();
            // Edit Mode must remain unsealed & individually editable (AGENTS.md Rule 4).
            // Static mesh combining runs strictly at build-time via CozyBuildTimeStaticBatcher.
            LogDetailedRenderBudget();
        }

        /// <summary>
        /// In-place unsealing of Stage1_Ranch.scene:
        /// restores merged MeshRenderers, removes 00_CombinedStaticBatches & CombinedStatic assets,
        /// and applies the pending shop floor/prop shadow fix without touching manual placements.
        /// </summary>
        public static void UnsealDevSceneInPlace()
        {
            const string scenePath = "Assets/_Game/Scenes/Stage1_Ranch.scene";
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            var oldRoot = GameObject.Find("00_CombinedStaticBatches");
            if (oldRoot != null)
            {
                UnityEngine.Object.DestroyImmediate(oldRoot);
            }

            int reEnabled = 0;
            var allRenderers = UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true);
            for (int i = 0; i < allRenderers.Length; i++)
            {
                var mr = allRenderers[i];
                if (mr == null || mr.enabled) continue;
                if ((GameObjectUtility.GetStaticEditorFlags(mr.gameObject) & StaticEditorFlags.BatchingStatic) != 0)
                {
                    mr.enabled = true;
                    reEnabled++;
                }
            }

            if (AssetDatabase.IsValidFolder(CombinedMeshDir))
            {
                AssetDatabase.DeleteAsset(CombinedMeshDir);
            }

            // Apply pending in-place shop floor & prop shadow fix
            string shopFloorMatPath = $"{ArtMatRoot}/Mat_S1_ShopFloor.mat";
            var shopFloorMat = AssetDatabase.LoadAssetAtPath<Material>(shopFloorMatPath);
            if (shopFloorMat != null)
            {
                Shader simpleLit = Shader.Find("Universal Render Pipeline/Simple Lit");
                if (simpleLit != null)
                {
                    Texture tex = shopFloorMat.HasProperty("_BaseMap") ? shopFloorMat.GetTexture("_BaseMap") : null;
                    if (tex == null && shopFloorMat.HasProperty("_MainTex")) tex = shopFloorMat.GetTexture("_MainTex");
                    Color col = shopFloorMat.HasProperty("_BaseColor") ? shopFloorMat.GetColor("_BaseColor") : Color.white;

                    shopFloorMat.shader = simpleLit;
                    if (tex != null) shopFloorMat.SetTexture("_BaseMap", tex);
                    shopFloorMat.SetColor("_BaseColor", col);
                    if (shopFloorMat.HasProperty("_ReceiveShadows")) shopFloorMat.SetFloat("_ReceiveShadows", 1f);
                    if (shopFloorMat.HasProperty("_Smoothness")) shopFloorMat.SetFloat("_Smoothness", 0f);
                    if (shopFloorMat.HasProperty("_SpecularHighlights")) shopFloorMat.SetFloat("_SpecularHighlights", 0f);
                    EditorUtility.SetDirty(shopFloorMat);
                }
            }

            for (int i = 0; i < allRenderers.Length; i++)
            {
                var mr = allRenderers[i];
                if (mr == null) continue;
                string n = mr.gameObject.name;
                if (n == "ShopFloor")
                {
                    mr.receiveShadows = true;
                }
                else if (n.StartsWith("ShopShelf_", StringComparison.OrdinalIgnoreCase)
                      || n.StartsWith("NorthWallCrate_", StringComparison.OrdinalIgnoreCase)
                      || n.StartsWith("WestWallCrate_", StringComparison.OrdinalIgnoreCase)
                      || n.StartsWith("CashierCounter", StringComparison.OrdinalIgnoreCase)
                      || n == "ShopWestWall")
                {
                    mr.shadowCastingMode = ShadowCastingMode.On;
                }
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[CozyMow] UnsealDevSceneInPlace complete: re-enabled {reEnabled} static MeshRenderers, removed 00_CombinedStaticBatches, applied shop shadow fix, saved {scenePath}.");
        }

        public static void SetupUrpOutlineRendererFeatures()
        {
            var rendererData = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(RendererAssetPath);
            if (rendererData == null)
            {
                Debug.LogWarning($"[CozyMow] URP Renderer not found at {RendererAssetPath}");
                return;
            }

            Shader outlineShader = Shader.Find("CozyMow/CozyOutline");
            if (outlineShader == null)
            {
                Debug.LogError("[CozyMow] CozyMow/CozyOutline shader not found!");
                return;
            }

            Material matBold = CreateOrUpdateOutlineMat("Mat_CozyOutline_Bold", outlineShader, 0.013f, 0.09f);
            Material matFine = CreateOrUpdateOutlineMat("Mat_CozyOutline_Fine", outlineShader, 0.0085f, 0.11f);

            // Remove any existing RenderObjects sub-assets to keep renderer clean & idempotent
            var allSub = AssetDatabase.LoadAllAssetsAtPath(RendererAssetPath);
            for (int i = 0; i < allSub.Length; i++)
            {
                if (allSub[i] is ScriptableRendererFeature feat && allSub[i] != rendererData)
                {
                    UnityEngine.Object.DestroyImmediate(feat, true);
                }
            }

            var featBold = CreateRenderObjectsFeature("CozyOutline_Bold", 1 << LayerOutlinedBold, matBold);
            var featFine = CreateRenderObjectsFeature("CozyOutline_Fine", 1 << LayerOutlinedFine, matFine);

            AssetDatabase.AddObjectToAsset(featBold, rendererData);
            AssetDatabase.AddObjectToAsset(featFine, rendererData);

            var so = new SerializedObject(rendererData);
            var listProp = so.FindProperty("m_RendererFeatures");
            var mapProp = so.FindProperty("m_RendererFeatureMap");
            listProp.ClearArray();
            listProp.InsertArrayElementAtIndex(0);
            listProp.GetArrayElementAtIndex(0).objectReferenceValue = featBold;
            listProp.InsertArrayElementAtIndex(1);
            listProp.GetArrayElementAtIndex(1).objectReferenceValue = featFine;

            if (mapProp != null)
            {
                mapProp.ClearArray();
                mapProp.InsertArrayElementAtIndex(0);
                mapProp.GetArrayElementAtIndex(0).longValue = featBold.GetInstanceID();
                mapProp.InsertArrayElementAtIndex(1);
                mapProp.GetArrayElementAtIndex(1).longValue = featFine.GetInstanceID();
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rendererData);
            rendererData.SetDirty();
            AssetDatabase.SaveAssets();
            Debug.Log("[CozyMow] Configured 2 URP RenderObjects Outline Features (Layer 8 Outlined=0.013, Layer 9 OutlinedFine=0.0085).");
        }

        private static RenderObjects CreateRenderObjectsFeature(string featureName, int layerMaskBits, Material overrideMat)
        {
            var feat = ScriptableObject.CreateInstance<RenderObjects>();
            feat.name = featureName;
            feat.settings.passTag = featureName;
            feat.settings.Event = RenderPassEvent.AfterRenderingOpaques;
            feat.settings.filterSettings.RenderQueueType = RenderQueueType.Opaque;
            feat.settings.filterSettings.LayerMask = layerMaskBits;
            feat.settings.overrideMaterial = overrideMat;
            feat.settings.overrideMaterialPassIndex = 0;
            feat.settings.overrideDepthState = false;
            feat.settings.cameraSettings.overrideCamera = false;
            return feat;
        }

        private static Material CreateOrUpdateOutlineMat(string name, Shader shader, float width, float zBias)
        {
            Directory.CreateDirectory(ArtMatRoot);
            string path = $"{ArtMatRoot}/{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != shader) m.shader = shader;

            m.SetColor("_OutlineColor", new Color(0.290f, 0.188f, 0.114f, 1f)); // #4A301D
            m.SetFloat("_OutlineWidth", width);
            m.SetFloat("_OutlineZBias", zBias);
            m.SetFloat("_UseSmoothNormalUV3", 1f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>
        /// Ensures saved Meshy Prefabs (animals/vehicles/goods) have OutlinedFine/Outlined layers and CastShadows=Off
        /// for blob-shadowed animals so runtime-spawned entities stay within <80 Shadow Casters!
        /// </summary>
        private static void OptimizeMeshyAnimalAndPropPrefabs()
        {
            const string dir = "Assets/_Game/Art/Models/Meshy/Prefabs";
            if (!Directory.Exists(dir)) return;
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { dir });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                string fileName = Path.GetFileNameWithoutExtension(path);
                bool isVehicle = fileName.Contains("Mower") || fileName.Contains("Harvester") || fileName.Contains("TourBus");
                int targetLayer = isVehicle ? LayerOutlinedBold : LayerOutlinedFine;
                bool castShadow = isVehicle;

                GameObject root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;
                var rends = root.GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < rends.Length; r++)
                {
                    if (rends[r].gameObject.name.Contains("BlobShadow"))
                    {
                        rends[r].gameObject.layer = LayerDefault;
                        rends[r].shadowCastingMode = ShadowCastingMode.Off;
                        rends[r].receiveShadows = false;
                    }
                    else
                    {
                        rends[r].gameObject.layer = targetLayer;
                        rends[r].shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    }
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void AssignLayersAndPruneShadowsInScene()
        {
            // Enforce Shadow Cascades = 1 (No Cascades), 1024 Shadow Map, Soft Shadows ON, clean Depth/Normal Bias on URP Asset
            var urp = GraphicsSettings.currentRenderPipeline ?? GraphicsSettings.defaultRenderPipeline;
            if (urp != null)
            {
                var so = new SerializedObject(urp);
                bool urpDirty = false;
                var sp = so.FindProperty("m_ShadowCascadeCount");
                if (sp != null && sp.intValue != 1) { sp.intValue = 1; urpDirty = true; }
                var spRes = so.FindProperty("m_MainLightShadowmapResolution");
                if (spRes != null && spRes.intValue != 2048) { spRes.intValue = 2048; urpDirty = true; }
                var spSoft = so.FindProperty("m_SoftShadowsSupported");
                if (spSoft != null && !spSoft.boolValue) { spSoft.boolValue = true; urpDirty = true; }
                var spDepthBias = so.FindProperty("m_ShadowDepthBias");
                if (spDepthBias != null && Mathf.Abs(spDepthBias.floatValue - 0.45f) > 0.05f) { spDepthBias.floatValue = 0.45f; urpDirty = true; }
                var spNormBias = so.FindProperty("m_ShadowNormalBias");
                if (spNormBias != null && Mathf.Abs(spNormBias.floatValue - 0.55f) > 0.05f) { spNormBias.floatValue = 0.55f; urpDirty = true; }
                if (urpDirty)
                {
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(urp);
                }
            }

            var rends = UnityEngine.Object.FindObjectsOfType<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                Renderer r = rends[i];
                if (r == null) continue;
                string fullPath = GetHierarchyPath(r.transform);
                string goName = r.gameObject.name;

                // 1. Always Default Layer (NO Outline) + No Shadow: Ground, Pads, Mountains, Tiny Props, Shelf Items, Off-screen Edge Trees, North Boundary Fence
                if (goName.Contains("BlobShadow") || goName.StartsWith("PadIcon_") || goName.StartsWith("PadLabel_")
                    || goName.StartsWith("SmokePuff_") || goName.Contains("GrassClippingFX")
                    || fullPath.Contains("01_Environment_Ground")
                    || fullPath.Contains("06b_Beveled_Floor_Pads")
                    || fullPath.Contains("06c_WorldPadLabelsCanvas")
                    || fullPath.Contains("09_GrassField_Instanced")
                    || fullPath.Contains("QuestGuideArrow")
                    || fullPath.Contains("PenFloor_")
                    || fullPath.Contains("Item_") || fullPath.Contains("CashStack_")
                    || fullPath.Contains("OutputPilePallet_") || fullPath.Contains("Wholesale_Crates")
                    || fullPath.Contains("VetBench") || fullPath.Contains("MowerScarecrow")
                    || fullPath.Contains("StreetLamp_") || fullPath.Contains("StreetBike_")
                    || fullPath.Contains("DistantHill_Stage2Windmill") || fullPath.Contains("Warehouse_Silo")
                    || fullPath.Contains("NorthBoundaryFence")
                    || goName.Contains("ShopFloor") || goName.Contains("TruckBay") || goName.Contains("BayFloor")
                    || goName.Contains("NorthSidewalk") || goName.Contains("AsphaltRoad") || goName.Contains("RoadDash_")
                    || goName.Contains("Stage2GateBase") || goName.Contains("PortalGlowPad")
                    || goName.Contains("Mountain") || goName.Contains("Foothill") || goName.Contains("SnowCap")
                    || goName.Contains("MachinePedestal") || goName.Contains("BalerPedestal")
                    || goName.Contains("PedCorner") || goName.Contains("BalerCorner"))
                {
                    r.gameObject.layer = LayerDefault;
                    // Ground, Pads, Grass, Fences, Edge Trees & tiny props: CastShadows = Off (keep Shadow Casters <= 30!)
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    continue;
                }

                // 2. Fine Outline (Layer 9, 0.0085): Pen Fences, Troughs, Animals, Player
                if (fullPath.Contains("Fence") || fullPath.Contains("Trough_")
                    || fullPath.Contains("PreviewPenAnimals") || fullPath.Contains("PreviewRaccoon") || fullPath.Contains("10_Player_DualForm"))
                {
                    r.gameObject.layer = LayerOutlinedFine;
                    // Static fences & Player main body cast directional shadows; blob-shadowed animals & troughs stay Off to keep ShadowCasters <= 50
                    bool isStaticFence = fullPath.Contains("Fence") && !fullPath.Contains("LV2") && !fullPath.Contains("LV3");
                    bool castChar = fullPath.Contains("FarmerModel_Meshy01");
                    r.shadowCastingMode = (isStaticFence || castChar) ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    continue;
                }

                // 3. Bold Outline (Layer 8, 0.013): Main Buildings, Workshops, Processing Machines, Trees, Vehicles, Shop Shell
                if (fullPath.Contains("NorthTree_") || fullPath.Contains("AppleTree_")
                    || fullPath.Contains("NorthAppleTree_") || fullPath.Contains("WestEdgeTree_") || fullPath.Contains("EastEdgeTree_")
                    || fullPath.Contains("BigBarn_Warehouse") || fullPath.Contains("NE_Stage2_Windmill")
                    || fullPath.Contains("WorkshopShell_") || fullPath.Contains("ChickenCoop_")
                    || fullPath.Contains("Wholesale_BlueRoofGarage") || fullPath.Contains("FeederPickup")
                    || fullPath.Contains("Pharmacy_Hospital") || fullPath.Contains("GrassQuality_Kiosk")
                    || fullPath.Contains("MowerGarage") || fullPath.Contains("Stage2_WoodenArch")
                    || fullPath.Contains("Processor_") || fullPath.Contains("HayBaler_Machine")
                    || fullPath.Contains("Wholesale_Truck") || fullPath.Contains("ParkedGarageMower")
                    || fullPath.Contains("StreetCar_") || fullPath.Contains("StreetRickshaw_")
                    || fullPath.Contains("ShopAwning") || fullPath.Contains("ShopNorthWall")
                    || fullPath.Contains("ShopWestWall") || fullPath.Contains("ShopEastWall")
                    || fullPath.Contains("ShopShelf_") || fullPath.Contains("CashierCounter")
                    || fullPath.Contains("NorthWallCrate_") || fullPath.Contains("WestWallCrate_"))
                {
                    r.gameObject.layer = LayerOutlinedBold;
                    bool isTinyDetail = goName.StartsWith("Apple_") || goName == "WorkingFX" || goName == "OvenMouthGlow"
                        || goName == "OccupationalHat" || goName.StartsWith("GarageCrate") || goName.StartsWith("GarageBarrel");
                    bool castShadow = !isTinyDetail && (
                        fullPath.Contains("NorthTree_") || fullPath.Contains("AppleTree_")
                        || fullPath.Contains("NorthAppleTree_") || fullPath.Contains("WestEdgeTree_") || fullPath.Contains("EastEdgeTree_")
                        || fullPath.Contains("BigBarn_Warehouse") || fullPath.Contains("NE_Stage2_Windmill")
                        || fullPath.Contains("WorkshopShell_") || fullPath.Contains("ChickenCoop_")
                        || fullPath.Contains("Wholesale_BlueRoofGarage") || fullPath.Contains("FeederPickup")
                        || fullPath.Contains("MowerGarage")
                        || fullPath.Contains("Processor_")
                        || fullPath.Contains("Wholesale_Truck") || fullPath.Contains("StreetCar_")
                        || fullPath.Contains("ShopAwning") || fullPath.Contains("ShopNorthWall")
                        || fullPath.Contains("ShopWestWall") || fullPath.Contains("ShopEastWall")
                        || fullPath.Contains("ShopShelf_") || fullPath.Contains("CashierCounter")
                        || fullPath.Contains("NorthWallCrate_") || fullPath.Contains("WestWallCrate_")
                        || fullPath.Contains("B08_ThatchAwning")
                        || fullPath.Contains("B09_WaterTrough"));
                    r.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    continue;
                }

                // Fallback: Default layer, no shadow
                r.gameObject.layer = LayerDefault;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private struct CombineKey : IEquatable<CombineKey>
        {
            public Material mat;
            public int layer;
            public ShadowCastingMode shadow;
            public bool receiveShadows;

            public bool Equals(CombineKey o) => mat == o.mat && layer == o.layer && shadow == o.shadow && receiveShadows == o.receiveShadows;
            public override int GetHashCode() => ((mat != null ? mat.GetInstanceID() : 0) * 397) ^ (layer * 31) ^ ((int)shadow * 7) ^ (receiveShadows ? 1 : 0);
        }

        private struct SubmeshEntry
        {
            public MeshFilter mf;
            public MeshRenderer mr;
            public int submeshIdx;
        }

        internal static (int mergedSubmeshes, int disabledRenderers, int batchCount) CombineStaticSceneMeshesForBuild(Scene scene)
        {
            var combinedRoot = new GameObject("00_CombinedStaticBatches");
            SceneManager.MoveGameObjectToScene(combinedRoot, scene);
            GameObjectUtility.SetStaticEditorFlags(combinedRoot, StaticEditorFlags.BatchingStatic);

            // Group ALL static submeshes by (Material, Layer, ShadowCastingMode, ReceiveShadows)
            var groups = new Dictionary<CombineKey, List<SubmeshEntry>>();
            var rendererTotalSubmeshes = new Dictionary<MeshRenderer, int>();
            var rendererMergedSubmeshes = new Dictionary<MeshRenderer, int>();

            var rootObjects = scene.GetRootGameObjects();
            var allFilters = new List<MeshFilter>();
            for (int r = 0; r < rootObjects.Length; r++)
            {
                allFilters.AddRange(rootObjects[r].GetComponentsInChildren<MeshFilter>(false));
            }

            for (int i = 0; i < allFilters.Count; i++)
            {
                MeshFilter mf = allFilters[i];
                if (mf == null || mf.sharedMesh == null) continue;
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || !mr.enabled) continue;
                if (mf.GetComponent<TextMesh>() != null) continue;

                string path = GetHierarchyPath(mf.transform);
                if (IsDynamicRuntimeObject(path)) continue;
                if (HasExcludedRuntimeMaterial(mr)) continue;

                GameObjectUtility.SetStaticEditorFlags(mf.gameObject, StaticEditorFlags.BatchingStatic);

                int smCount = Mathf.Min(mr.sharedMaterials.Length, mf.sharedMesh.subMeshCount);
                if (smCount <= 0) continue;
                rendererTotalSubmeshes[mr] = smCount;
                rendererMergedSubmeshes[mr] = 0;

                for (int sm = 0; sm < smCount; sm++)
                {
                    Material mat = mr.sharedMaterials[sm];
                    if (mat == null) continue;
                    var key = new CombineKey
                    {
                        mat = mat,
                        layer = mf.gameObject.layer,
                        shadow = mr.shadowCastingMode,
                        receiveShadows = mr.receiveShadows
                    };
                    if (!groups.TryGetValue(key, out var list))
                    {
                        list = new List<SubmeshEntry>();
                        groups[key] = list;
                    }
                    list.Add(new SubmeshEntry { mf = mf, mr = mr, submeshIdx = sm });
                }
            }

            int batchIdx = 0;
            int sourceSubmeshesMerged = 0;
            foreach (var kv in groups)
            {
                var list = kv.Value;
                if (list.Count < 2) continue; // Only combine when >= 2 submeshes share the exact same key

                int start = 0;
                while (start < list.Count)
                {
                    var chunk = new List<CombineInstance>();
                    int vertSum = 0;
                    int end = start;
                    while (end < list.Count)
                    {
                        Mesh m = list[end].mf.sharedMesh;
                        int vc = m.vertexCount;
                        if (chunk.Count > 0 && vertSum + vc > 58000) break;
                        chunk.Add(new CombineInstance
                        {
                            mesh = m,
                            subMeshIndex = list[end].submeshIdx,
                            transform = list[end].mf.transform.localToWorldMatrix
                        });
                        vertSum += vc;
                        end++;
                    }

                    if (chunk.Count >= 2)
                    {
                        Mesh combined = new Mesh { name = $"CombinedStatic_{batchIdx}_{kv.Key.mat.name}" };
                        combined.CombineMeshes(chunk.ToArray(), true, true, false);
                        if (kv.Key.layer == LayerOutlinedBold || kv.Key.layer == LayerOutlinedFine)
                        {
                            var uv3Check = new List<Vector3>();
                            combined.GetUVs(3, uv3Check);
                            if (uv3Check.Count != combined.vertexCount)
                                MeshySmoothNormalPostprocessor.BakeSmoothNormalsToUV3(combined);
                        }

                        var go = new GameObject($"StaticBatch_{batchIdx}_{kv.Key.mat.name}_L{kv.Key.layer}_x{chunk.Count}");
                        go.transform.SetParent(combinedRoot.transform, false);
                        go.layer = kv.Key.layer;
                        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                        var cmf = go.AddComponent<MeshFilter>();
                        cmf.sharedMesh = combined;
                        var cmr = go.AddComponent<MeshRenderer>();
                        cmr.sharedMaterial = kv.Key.mat;
                        cmr.shadowCastingMode = kv.Key.shadow;
                        cmr.receiveShadows = kv.Key.receiveShadows;

                        for (int k = start; k < end; k++)
                        {
                            rendererMergedSubmeshes[list[k].mr]++;
                            sourceSubmeshesMerged++;
                        }
                        batchIdx++;
                    }
                    start = end;
                }
            }

            // Disable every source MeshRenderer whose submeshes were ALL merged into combined batches
            int disabledRenderers = 0;
            foreach (var kv in rendererTotalSubmeshes)
            {
                if (rendererMergedSubmeshes[kv.Key] >= kv.Value)
                {
                    kv.Key.enabled = false;
                    disabledRenderers++;
                }
            }

            Debug.Log($"[CozyMow] Build-Time Static Combine ({scene.name}): merged {sourceSubmeshesMerged} submeshes ({disabledRenderers} renderers disabled) into {batchIdx} in-memory batches!");
            return (sourceSubmeshesMerged, disabledRenderers, batchIdx);
        }

        private static Mesh EnsureValidMeshForCombine(Mesh src)
        {
            // Unity's CombineMeshes requires consistent vertex attribute channels (if some have colors and some don't, keep src)
            return src;
        }

        private static bool HasExcludedRuntimeMaterial(MeshRenderer mr)
        {
            var mats = mr.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                Material m = mats[i];
                if (m == null) continue;
                string mn = m.name;
                if (mn.IndexOf("LanternGlass", StringComparison.OrdinalIgnoreCase) >= 0
                    || mn.IndexOf("NightGlow", StringComparison.OrdinalIgnoreCase) >= 0
                    || mn.IndexOf("WindowGlow", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsDynamicRuntimeObject(string path)
        {
            return path.Contains("Processor_")
                || path.Contains("ShopShelf_")
                || path.Contains("Wholesale_Truck")
                || path.Contains("ParkedGarageMower")
                || path.Contains("PreviewPenAnimals")
                || path.Contains("10_Player_DualForm")
                || path.Contains("09_GrassField_Instanced")
                || path.Contains("11_DynamicEntities")
                || path.Contains("12_DynamicPads")
                || path.Contains("13_RanchGameManager_V9")
                || path.Contains("QuestGuideArrow")
                || path.Contains("StreetPreviewTraffic")
                || path.Contains("FeedZoneHayPile")
                || path.Contains("Fences_")
                || path.Contains("Props_")
                || path.Contains("AnimalPenExpansionRig")
                || path.Contains("/LV1")
                || path.Contains("/LV2")
                || path.Contains("/LV3")
                || path.Contains("GlowSpot_Night")
                || path.Contains("WindowGlow_Night")
                || path.Contains("Socket_GroundGlow")
                || path.Contains("Socket_LanternCenter")
                || path.Contains("Mesh_LanternGlass")
                || path.Contains("BladesPivot")
                || path.Contains("Pivot_Blades")
                || path.Contains("Gate_")
                || path.Contains("Door_")
                || path.Contains("Pivot_Door_")
                || path.Contains("SouthGate_")
                || path.Contains("MeadowNorthDoubleGate")
                || path.Contains("NorthStoneGate");
        }

        public static void LogDetailedRenderBudget()
        {
            var rends = UnityEngine.Object.FindObjectsOfType<Renderer>(false);
            int activeRends = 0, shadowCasters = 0, outBold = 0, outFine = 0, totalTris = 0;
            var uniqueMats = new HashSet<Material>();
            var triByGroup = new Dictionary<string, int>();

            for (int i = 0; i < rends.Length; i++)
            {
                Renderer r = rends[i];
                if (r == null || !r.enabled) continue;
                activeRends++;
                if (r.shadowCastingMode != ShadowCastingMode.Off) shadowCasters++;
                if (r.gameObject.layer == LayerOutlinedBold) outBold++;
                else if (r.gameObject.layer == LayerOutlinedFine) outFine++;

                var ms = r.sharedMaterials;
                for (int m = 0; m < ms.Length; m++) if (ms[m] != null) uniqueMats.Add(ms[m]);

                Mesh mesh = null;
                if (r is MeshRenderer)
                {
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf != null) mesh = mf.sharedMesh;
                }
                else if (r is SkinnedMeshRenderer smr) mesh = smr.sharedMesh;

                if (mesh != null)
                {
                    int tris = mesh.triangles.Length / 3;
                    bool isOutlined = r.gameObject.layer == LayerOutlinedBold || r.gameObject.layer == LayerOutlinedFine;
                    int effectiveTris = isOutlined ? tris * 2 : tris;
                    totalTris += effectiveTris;
                    string key = r.gameObject.name + (isOutlined ? "(2xOut)" : "");
                    if (triByGroup.ContainsKey(key)) triByGroup[key] += effectiveTris;
                    else triByGroup[key] = effectiveTris;
                }
            }

            Debug.Log($"[CozyMow] PERF_BUDGET: ActiveRenderers={activeRends}, ShadowCasters={shadowCasters} (target<=80), " +
                $"UniqueMats={uniqueMats.Count}, OutlinedBold={outBold}, OutlinedFine={outFine}, EstRenderedTrisInclOutline={totalTris} (target<=110k)");

            var top = triByGroup.OrderByDescending(kv => kv.Value).Take(12).ToList();
            string topStr = string.Join(" | ", top.Select(kv => $"{kv.Key}:{kv.Value}"));
            Debug.Log($"[CozyMow] TOP_TRIS: {topStr}");
        }

        private static string GetHierarchyPath(Transform t)
        {
            string p = t.name;
            Transform cur = t.parent;
            while (cur != null)
            {
                p = cur.name + "/" + p;
                cur = cur.parent;
            }
            return p;
        }
    }

    /// <summary>
    /// Build-time static batcher (AGENTS.md Rule 4):
    /// Runs ONLY during player/WebGL/mobile builds on the temporary build scene in memory,
    /// keeping the development scene 100% unsealed and individually editable on disk.
    /// </summary>
    public class CozyBuildTimeStaticBatcher : IProcessSceneWithReport
    {
        public int callbackOrder => 100;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (!BuildPipeline.isBuildingPlayer) return;
            CozyRenderOptimizer.CombineStaticSceneMeshesForBuild(scene);
        }
    }
}
#endif
