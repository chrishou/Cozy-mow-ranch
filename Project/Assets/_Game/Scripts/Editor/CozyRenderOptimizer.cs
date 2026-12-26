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
            string msg = $"静态合批预览已完成！\n\n• 合并 Submesh：{mergedSubmeshes}\n• 隐藏原静态 Renderer：{disabledRenderers}\n• 生成合批节点 (含围栏组内 LocalStaticBatch)：{batchCount} 个\n• 已自动保护：草车/车辆/门扇/交互区/属性块/透明物体\n\n提示：查看完 Stats 面板后，请点击\n「CozyMow/渲染/还原独立可编辑 (Unseal Static Batches)」恢复编辑状态。";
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

            // Destroy any per-scope local static batch meshes inside pen fence/prop LV groups
            var allTransforms = UnityEngine.Object.FindObjectsOfType<Transform>(true);
            var localBatchesToDestroy = new List<GameObject>();
            for (int i = 0; i < allTransforms.Length; i++)
            {
                if (allTransforms[i] != null && allTransforms[i].name.StartsWith("LocalStaticBatch_", StringComparison.Ordinal))
                    localBatchesToDestroy.Add(allTransforms[i].gameObject);
            }
            for (int i = 0; i < localBatchesToDestroy.Count; i++)
                UnityEngine.Object.DestroyImmediate(localBatchesToDestroy[i]);

            var bindingExclusions = BuildBindingsExclusionSet(SceneManager.GetActiveScene());
            int reEnabled = 0;
            var allRenderers = UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true);
            for (int i = 0; i < allRenderers.Length; i++)
            {
                var mr = allRenderers[i];
                if (mr == null) continue;
                bool isDynamic = IsExcludedFromBatching(mr, GetHierarchyPath(mr.transform), bindingExclusions);
                if (!mr.enabled)
                {
                    bool wasBatched = (GameObjectUtility.GetStaticEditorFlags(mr.gameObject) & StaticEditorFlags.BatchingStatic) != 0;
                    if (wasBatched || isDynamic)
                    {
                        // Only auto-restore dynamic renderers that were mistakenly disabled by older batching runs
                        if (wasBatched)
                        {
                            mr.enabled = true;
                            reEnabled++;
                        }
                    }
                }
                if (isDynamic && (GameObjectUtility.GetStaticEditorFlags(mr.gameObject) & StaticEditorFlags.BatchingStatic) != 0)
                {
                    GameObjectUtility.SetStaticEditorFlags(mr.gameObject, GameObjectUtility.GetStaticEditorFlags(mr.gameObject) & ~StaticEditorFlags.BatchingStatic);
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

            // Destroy any per-scope local static batch meshes inside pen fence/prop LV groups
            var allTransforms = UnityEngine.Object.FindObjectsOfType<Transform>(true);
            var localBatchesToDestroy = new List<GameObject>();
            for (int i = 0; i < allTransforms.Length; i++)
            {
                if (allTransforms[i] != null && allTransforms[i].name.StartsWith("LocalStaticBatch_", StringComparison.Ordinal))
                    localBatchesToDestroy.Add(allTransforms[i].gameObject);
            }
            for (int i = 0; i < localBatchesToDestroy.Count; i++)
                UnityEngine.Object.DestroyImmediate(localBatchesToDestroy[i]);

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

            Material matBold = CreateOrUpdateOutlineMat("Mat_CozyOutline_Bold", outlineShader, 0.015f, 0.045f);
            Material matFine = CreateOrUpdateOutlineMat("Mat_CozyOutline_Fine", outlineShader, 0.0115f, 0.040f);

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

                int unifiedLayer = CozyOutlineUnifier.ClassifyRenderer(r);
                r.gameObject.layer = unifiedLayer;
                // Keep ground, pads, grass, shadows, FX & tiny props non-shadow-casting; preserve existing ShadowCasters budget
                if (unifiedLayer == LayerDefault || goName.Contains("BlobShadow") || goName.StartsWith("Apple_")
                    || goName == "OccupationalHat" || goName.StartsWith("GarageCrate") || goName.StartsWith("GarageBarrel"))
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    continue;
                }
                if (fullPath.Contains("Fence") || fullPath.Contains("Trough_")
                    || fullPath.Contains("PreviewPenAnimals") || fullPath.Contains("PreviewRaccoon") || fullPath.Contains("10_Player_DualForm"))
                {
                    bool isStaticFence = fullPath.Contains("Fence") && !fullPath.Contains("LV2") && !fullPath.Contains("LV3");
                    bool castChar = fullPath.Contains("FarmerModel_Meshy01");
                    r.shadowCastingMode = (isStaticFence || castChar) ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    continue;
                }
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

            // Auto-exclude every Transform referenced as a dynamic/animated slot in RanchSceneBindings!
            var bindingExclusions = BuildBindingsExclusionSet(scene);

            // Group ALL static opaque submeshes by (Material, Layer, ShadowCastingMode, ReceiveShadows)
            var groups = new Dictionary<CombineKey, List<SubmeshEntry>>();
            var rendererTotalSubmeshes = new Dictionary<MeshRenderer, int>();
            var rendererMergedSubmeshes = new Dictionary<MeshRenderer, int>();
            int skippedDynamic = 0;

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

                string path = GetHierarchyPath(mf.transform);
                if (IsExcludedFromBatching(mr, path, bindingExclusions))
                {
                    skippedDynamic++;
                    continue;
                }

                // Skip inverted-winding negative-scale meshes so combined normals/faces never flip inside-out
                Vector3 ls = mf.transform.lossyScale;
                if (ls.x * ls.y * ls.z < 0f)
                {
                    skippedDynamic++;
                    continue;
                }

                int smCount = Mathf.Min(mr.sharedMaterials.Length, mf.sharedMesh.subMeshCount);
                if (smCount <= 0) continue;
                rendererTotalSubmeshes[mr] = smCount;
                rendererMergedSubmeshes[mr] = 0;

                for (int sm = 0; sm < smCount; sm++)
                {
                    Material mat = mr.sharedMaterials[sm];
                    if (mat == null || IsExcludedMaterial(mat)) continue;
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
                        try
                        {
                            combined.CombineMeshes(chunk.ToArray(), true, true, false);
                        }
                        catch (Exception ex)
                        {
                            Debug.LogWarning($"[CozyMow] Skipped static batch chunk ({kv.Key.mat.name}): {ex.Message}");
                            UnityEngine.Object.DestroyImmediate(combined);
                            start = end;
                            continue;
                        }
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
                            GameObjectUtility.SetStaticEditorFlags(list[k].mr.gameObject, StaticEditorFlags.BatchingStatic);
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

            Debug.Log($"[CozyMow] Build-Time Static Combine ({scene.name}): global merged {sourceSubmeshesMerged} submeshes ({disabledRenderers} renderers) into {batchIdx} batches (skipped {skippedDynamic} dynamic/UI/zone).");

            // Second pass: per-group local combining for toggleable pen fence & prop levels (Fences_*_LV*, Props_*_LV*, FenceEast_*).
            // Each combined mesh lives inside its own toggle group so LV.1 -> LV.2 -> LV.3 SetActive() works identically
            // while crushing ~260 fence DrawCalls down to ~6-12!
            var localResult = CombineLocalStaticGroups(scene, bindingExclusions);
            sourceSubmeshesMerged += localResult.merged;
            disabledRenderers += localResult.disabled;
            batchIdx += localResult.batches;

            return (sourceSubmeshesMerged, disabledRenderers, batchIdx);
        }

        private static (int merged, int disabled, int batches) CombineLocalStaticGroups(Scene scene, HashSet<Transform> bindingExclusions)
        {
            int mergedTotal = 0, disabledTotal = 0, batchTotal = 0;
            var rootObjects = scene.GetRootGameObjects();
            var candidateParents = new List<Transform>();
            for (int r = 0; r < rootObjects.Length; r++)
            {
                var trs = rootObjects[r].GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < trs.Length; i++)
                {
                    string n = trs[i].name;
                    if (n.StartsWith("Fences_", StringComparison.Ordinal)
                        || n.StartsWith("Props_", StringComparison.Ordinal)
                        || n.StartsWith("FenceEast_", StringComparison.Ordinal))
                    {
                        candidateParents.Add(trs[i]);
                    }
                }
            }

            for (int p = 0; p < candidateParents.Count; p++)
            {
                Transform parent = candidateParents[p];
                if (parent == null) continue;

                // Clean any previous local batch children first
                for (int c = parent.childCount - 1; c >= 0; c--)
                {
                    var ch = parent.GetChild(c);
                    if (ch.name.StartsWith("LocalStaticBatch_", StringComparison.Ordinal))
                        UnityEngine.Object.DestroyImmediate(ch.gameObject);
                }

                var filters = parent.GetComponentsInChildren<MeshFilter>(false);
                var groups = new Dictionary<CombineKey, List<SubmeshEntry>>();
                var rendererTotal = new Dictionary<MeshRenderer, int>();
                var rendererMerged = new Dictionary<MeshRenderer, int>();

                for (int i = 0; i < filters.Length; i++)
                {
                    var mf = filters[i];
                    if (mf == null || mf.sharedMesh == null) continue;
                    var mr = mf.GetComponent<MeshRenderer>();
                    if (mr == null || !mr.enabled) continue;
                    if (bindingExclusions != null && bindingExclusions.Contains(mr.transform)) continue;
                    if (mr.HasPropertyBlock()) continue;
                    if (mr.GetComponent<TextMesh>() != null) continue;

                    // Strictly skip moving doors/gates/pivots/troughs/shadows/FX/editable zones inside the group!
                    string subPath = GetHierarchyPath(mf.transform);
                    if (IsLocalGroupChildExcluded(mf.transform, parent, subPath, mr)) continue;

                    Vector3 ls = mf.transform.lossyScale;
                    if (ls.x * ls.y * ls.z < 0f) continue;

                    int smCount = Mathf.Min(mr.sharedMaterials.Length, mf.sharedMesh.subMeshCount);
                    if (smCount <= 0) continue;
                    rendererTotal[mr] = smCount;
                    rendererMerged[mr] = 0;

                    for (int sm = 0; sm < smCount; sm++)
                    {
                        Material mat = mr.sharedMaterials[sm];
                        if (mat == null || IsExcludedMaterial(mat)) continue;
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

                Matrix4x4 parentWorldToLocal = parent.worldToLocalMatrix;
                int localIdx = 0;
                foreach (var kv in groups)
                {
                    var list = kv.Value;
                    if (list.Count < 2) continue;

                    var chunk = new List<CombineInstance>(list.Count);
                    for (int k = 0; k < list.Count; k++)
                    {
                        chunk.Add(new CombineInstance
                        {
                            mesh = list[k].mf.sharedMesh,
                            subMeshIndex = list[k].submeshIdx,
                            transform = parentWorldToLocal * list[k].mf.transform.localToWorldMatrix
                        });
                    }

                    Mesh combined = new Mesh { name = $"LocalStatic_{parent.name}_{localIdx}_{kv.Key.mat.name}" };
                    try
                    {
                        combined.CombineMeshes(chunk.ToArray(), true, true, false);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[CozyMow] Skipped local batch ({parent.name}/{kv.Key.mat.name}): {ex.Message}");
                        UnityEngine.Object.DestroyImmediate(combined);
                        continue;
                    }

                    if (kv.Key.layer == LayerOutlinedBold || kv.Key.layer == LayerOutlinedFine)
                    {
                        var uv3Check = new List<Vector3>();
                        combined.GetUVs(3, uv3Check);
                        if (uv3Check.Count != combined.vertexCount)
                            MeshySmoothNormalPostprocessor.BakeSmoothNormalsToUV3(combined);
                    }

                    var go = new GameObject($"LocalStaticBatch_{localIdx}_{kv.Key.mat.name}_L{kv.Key.layer}_x{chunk.Count}");
                    go.transform.SetParent(parent, false);
                    go.layer = kv.Key.layer;
                    GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                    go.AddComponent<MeshFilter>().sharedMesh = combined;
                    var cmr = go.AddComponent<MeshRenderer>();
                    cmr.sharedMaterial = kv.Key.mat;
                    cmr.shadowCastingMode = kv.Key.shadow;
                    cmr.receiveShadows = kv.Key.receiveShadows;

                    for (int k = 0; k < list.Count; k++)
                    {
                        GameObjectUtility.SetStaticEditorFlags(list[k].mr.gameObject, StaticEditorFlags.BatchingStatic);
                        rendererMerged[list[k].mr]++;
                        mergedTotal++;
                    }
                    localIdx++;
                    batchTotal++;
                }

                foreach (var kv in rendererTotal)
                {
                    if (rendererMerged[kv.Key] >= kv.Value)
                    {
                        kv.Key.enabled = false;
                        disabledTotal++;
                    }
                }
            }

            Debug.Log($"[CozyMow] Local Group Static Combine (Fences/Props): merged {mergedTotal} submeshes ({disabledTotal} renderers) into {batchTotal} toggle-safe batches!");
            return (mergedTotal, disabledTotal, batchTotal);
        }

        private static bool IsLocalGroupChildExcluded(Transform t, Transform stopParent, string path, MeshRenderer mr)
        {
            if (HasExcludedRuntimeMaterial(mr)) return true;
            Transform cur = t;
            while (cur != null && cur != stopParent)
            {
                string n = cur.name;
                if (n.Contains("Gate_") || n.Contains("Door_") || n.Contains("Pivot_Door_")
                    || n.Contains("SouthGate_") || n.Contains("Trough_") || n.Contains("WaterTrough")
                    || n.Contains("HayFill") || n.Contains("BlobShadow") || n.Contains("ContactShadow")
                    || n.Contains("FX_") || n.Contains("Zone_") || n.Contains("FloorPad_")
                    || cur.GetComponent<InteractiveSwingDoor>() != null
                    || cur.GetComponent<EditableItemZone>() != null
                    || cur.GetComponent<ParticleSystem>() != null
                    || cur.GetComponent<Animator>() != null)
                {
                    return true;
                }
                cur = cur.parent;
            }
            return false;
        }

        private static HashSet<Transform> BuildBindingsExclusionSet(Scene scene)
        {
            var set = new HashSet<Transform>();
            var roots = scene.GetRootGameObjects();
            void AddTree(Transform t)
            {
                if (t == null) return;
                set.Add(t);
                for (int i = 0; i < t.childCount; i++) AddTree(t.GetChild(i));
            }
            void AddArr(Transform[] arr)
            {
                if (arr == null) return;
                for (int i = 0; i < arr.Length; i++) AddTree(arr[i]);
            }

            for (int r = 0; r < roots.Length; r++)
            {
                var bindingsList = roots[r].GetComponentsInChildren<RanchSceneBindings>(true);
                for (int b = 0; b < bindingsList.Length; b++)
                {
                    var bd = bindingsList[b];
                    AddTree(bd.playerRoot);
                    AddTree(bd.playerFootVisual);
                    AddTree(bd.playerMowerVisual);
                    AddTree(bd.mowerBladeVisual);
                    AddTree(bd.parkedGarageMower);
                    AddTree(bd.questGuideArrow);
                    AddTree(bd.dynamicEntitiesRoot);
                    AddTree(bd.dynamicPadsRoot);
                    AddTree(bd.wholesaleTruckVisual);
                    AddTree(bd.feederTruckVisual);
                    AddTree(bd.playerBackDrawerRoot);
                    AddTree(bd.windmillStage2Ring);
                    AddArr(bd.feederTruckGrassTiers);
                    AddArr(bd.processorVisuals);
                    AddArr(bd.outputPalletVisuals);
                    AddArr(bd.troughHayVisuals);
                    AddArr(bd.shelfVisuals);
                    AddArr(bd.shelfLockOverlays);
                    AddArr(bd.plotLockOverlays);
                    if (bd.workshopMachineAnimators != null)
                        for (int i = 0; i < bd.workshopMachineAnimators.Length; i++)
                            if (bd.workshopMachineAnimators[i] != null) AddTree(bd.workshopMachineAnimators[i].transform);
                }
            }
            return set;
        }

        private static bool IsExcludedFromBatching(MeshRenderer mr, string path, HashSet<Transform> bindingExclusions)
        {
            if (mr == null) return true;
            if (bindingExclusions != null && bindingExclusions.Contains(mr.transform)) return true;
            if (mr.HasPropertyBlock()) return true; // Preserve MaterialPropertyBlock overrides (zones, progress, glows!)
            if (mr.GetComponent<TextMesh>() != null) return true;
            if (HasDynamicComponentInHierarchy(mr.transform)) return true;
            if (IsDynamicRuntimeObject(path)) return true;
            if (HasExcludedRuntimeMaterial(mr)) return true;
            return false;
        }

        private static bool HasDynamicComponentInHierarchy(Transform t)
        {
            Transform cur = t;
            while (cur != null)
            {
                if (cur.GetComponent<EditableItemZone>() != null
                    || cur.GetComponent<InteractiveSwingDoor>() != null
                    || cur.GetComponent<WorkshopMachineAnimator>() != null
                    || cur.GetComponent<WindmillBladesSpinner>() != null
                    || cur.GetComponent<CozyRanch.AnimalPenExpansionRig>() != null
                    || cur.GetComponent<ParticleSystem>() != null
                    || cur.GetComponent<Animator>() != null)
                {
                    return true;
                }
                cur = cur.parent;
            }
            return false;
        }

        private static bool IsExcludedMaterial(Material m)
        {
            if (m == null) return true;
            if (m.hideFlags != HideFlags.None) return true; // Never bake runtime HideAndDontSave materials!
            if (m.renderQueue >= 2450) return true; // Never bake transparent/overlay/decal/FX/zone/ring materials!
            string mn = m.name;
            return mn.IndexOf("LanternGlass", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.IndexOf("NightGlow", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.IndexOf("WindowGlow", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.IndexOf("InteractRing", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.IndexOf("SquareZone", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.IndexOf("EditableSquareZone", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.IndexOf("BlobShadow", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.IndexOf("ContactShadow", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.IndexOf("Cloud", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.IndexOf("LockOverlay", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.IndexOf("LockFrame", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.IndexOf("OvenMouthGlow", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.IndexOf("OvenGlow", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.IndexOf("MacroTerrain", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.IndexOf("DynamicGround", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.IndexOf("RanchTerrainBlend", StringComparison.OrdinalIgnoreCase) >= 0
                || mn.IndexOf("FX_", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool HasExcludedRuntimeMaterial(MeshRenderer mr)
        {
            var mats = mr.sharedMaterials;
            if (mats == null || mats.Length == 0) return true;
            for (int i = 0; i < mats.Length; i++)
            {
                if (IsExcludedMaterial(mats[i])) return true;
            }
            return false;
        }

        private static bool IsDynamicRuntimeObject(string path)
        {
            return path.Contains("00_CombinedStaticBatches")
                || path.Contains("Processor_")
                || path.Contains("ShopShelf_")
                || path.Contains("Wholesale_Truck")
                || path.Contains("FeederPickup")
                || path.Contains("FeederTruck")
                || path.Contains("GrassPickup")
                || path.Contains("F06_")
                || path.Contains("BedGrass")
                || path.Contains("CombineHarvester")
                || path.Contains("GoldenHarvester")
                || path.Contains("F02_")
                || path.Contains("HeaderReel")
                || path.Contains("RideOnMower")
                || path.Contains("F01_")
                || path.Contains("MowerBlade")
                || path.Contains("ParkedGarageMower")
                || path.Contains("PreviewPenAnimals")
                || path.Contains("PreviewRaccoon")
                || path.Contains("PreviewHelpersAndShoppers")
                || path.Contains("10_Player_DualForm")
                || path.Contains("09_GrassField_Instanced")
                || path.Contains("11_DynamicEntities")
                || path.Contains("12_DynamicPads")
                || path.Contains("13_RanchGameManager_V9")
                || path.Contains("15_ItemDropZones_Editable")
                || path.Contains("ZoneVisualQuad")
                || path.Contains("Zone_")
                || path.Contains("06b_Beveled_Floor_Pads")
                || path.Contains("06c_WorldPadLabelsCanvas")
                || path.Contains("FloorPad_")
                || path.Contains("PadLabel_")
                || path.Contains("PadIcon_")
                || path.Contains("ShelfLockOverlay")
                || path.Contains("PlotLockOverlay")
                || path.Contains("QuestGuideArrow")
                || path.Contains("StreetPreviewTraffic")
                || path.Contains("StreetCar_")
                || path.Contains("StreetBike_")
                || path.Contains("StreetRickshaw_")
                || path.Contains("FeedZoneHayPile")
                || path.Contains("OutputPallet")
                || path.Contains("PalletSample")
                || path.Contains("TroughHay")
                || path.Contains("HayFill")
                || path.Contains("CashPile")
                || path.Contains("CashStack")
                || path.Contains("CashBill")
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
                || path.Contains("LowPolyCloud")
                || path.Contains("CloudShadow")
                || path.Contains("BladesPivot")
                || path.Contains("Pivot_Blades")
                || path.Contains("Windmill_Stage2_Ring")
                || path.Contains("Stage2GateBase")
                || path.Contains("PortalGlowPad")
                || path.Contains("Gate_")
                || path.Contains("Door_")
                || path.Contains("Pivot_Door_")
                || path.Contains("SouthGate_")
                || path.Contains("MeadowNorthDoubleGate")
                || path.Contains("NorthStoneGate")
                || path.Contains("BlobShadow")
                || path.Contains("ContactShadow")
                || path.Contains("FX_");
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
