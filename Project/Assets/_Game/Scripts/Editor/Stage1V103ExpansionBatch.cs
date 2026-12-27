#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyMowRanch.Editor
{
    /// <summary>
    /// Batch-mode ONLY in-place V10.3 scene expansion & asset wiring for Stage1_Ranch.scene.
    /// ZERO [MenuItem] attributes, ZERO full-scene rebuilds, preserves all tuned lighting,
    /// day/night cycle, south starter core, animals, and hand-placed transforms.
    /// </summary>
    public static class Stage1V103ExpansionBatch
    {
        private const string ScenePath = "Assets/_Game/Scenes/Stage1_Ranch.scene";
        private const string PaletteTexPath = "Assets/_Game/Art/Textures/Stage1/T_V10_3_SharedPalette_256.png";
        private const string PaletteMatPath = "Assets/_Game/Art/Materials/Stage1/Mat_V10_3_SharedPalette.mat";
        private const string MacroTexPath = "Assets/_Game/Art/Textures/Environment/T_Map_MacroAlbedo_V10.png";
        private const string CreekWaterMatPath = "Assets/_Game/Art/Materials/Stage1/Mat_V10_CreekWater.mat";
        private const string LanternMatPath = "Assets/_Game/Art/Materials/Stage1/Mat_S1_LanternGlass_Night.mat";
        private const string OuterMatPath = "Assets/_Game/Art/Materials/Stage1/Mat_S1_OuterMeadowSeamless.mat";
        private const string ModelsDir = "Assets/_Game/Art/Models/Stage1/V10_3";
        private const string PrefabsDir = "Assets/_Game/Prefabs/Stage1/V10_3";
        private const string GameConfigPath = "Assets/_Game/Resources/Stage1_GameConfig.asset";
        private const string PlotsCsvAssetPath = "Assets/_Game/Resources/V10_3/v10_3_plots.csv";

        private const string PfPinePath = "Assets/_Game/Prefabs/Stage1/PF_V10_PineTree.prefab";
        private const string PfBushPath = "Assets/_Game/Prefabs/Stage1/PF_V10_WildBush.prefab";
        private const string PfRockPath = "Assets/_Game/Prefabs/Stage1/PF_V10_WildRockCluster.prefab";
        private const string PfPadRingPath = "Assets/_Game/Prefabs/Stage1/PF_V10_PadRing.prefab";
        private const string PfPalletPath = "Assets/_Game/Prefabs/Stage1/PF_V10_Pallet.prefab";
        private const string PfCombinePath = "Assets/_Game/Prefabs/Stage1/PF_F02_CombineHarvester.prefab";

        private const string TpTrainStation = "Assets/ThirdParty/CartoonTown-LowPolyAssets/Prefabs/Buildings/Locations/TrainStation.prefab";
        private const string TpTrain = "Assets/ThirdParty/CartoonTown-LowPolyAssets/Prefabs/Props/Train.prefab";
        private const string TpRailway = "Assets/ThirdParty/CartoonTown-LowPolyAssets/Prefabs/Roads/Railway/Railway.prefab";
        private const string TpBoat = "Assets/ThirdParty/CartoonTown-LowPolyAssets/Prefabs/Props/Boat.prefab";
        private const string TpOrangeTree = "Assets/ThirdParty/CartoonTown-LowPolyAssets/Prefabs/Trees/Tree_Fruits_Oranges.prefab";
        private const string TpHardwoodTree = "Assets/ThirdParty/CartoonTown-LowPolyAssets/Prefabs/Trees/Tree_Green_Big_x3Crowns_Dark.prefab";
        private const string TpTrunk = "Assets/ThirdParty/CartoonTown-LowPolyAssets/Prefabs/Trees/Trunk.prefab";
        private const string TpSunflower = "Assets/ThirdParty/Farm Life/Content/Prefabs/Crops/Sunflower.prefab";

        private const string ReportDir = @"C:\Users\Administrator\.gemini\antigravity\brain\c25ac167-4c6c-4972-9c21-b59b6f135be0\scratch";

        public static void ApplyV103InPlace()
        {
            Directory.CreateDirectory(ReportDir);
            var sb = new StringBuilder();
            sb.AppendLine("=== Stage1V103ExpansionBatch.ApplyV103InPlace ===");

            // 1. Import textures, create shared 256x256 palette material, GameConfigSO, and V10.3 Prefabs
            ConfigureTextures();
            Material sharedPaletteMat = EnsureSharedPaletteMaterial();
            Material creekWaterMat = AssetDatabase.LoadAssetAtPath<Material>(CreekWaterMatPath);
            Material lanternMat = AssetDatabase.LoadAssetAtPath<Material>(LanternMatPath);
            if (creekWaterMat != null)
            {
                creekWaterMat.SetVector("_WheelPos", new Vector4(5.2f, 0f, -1.8f, 2.2f));
                EditorUtility.SetDirty(creekWaterMat);
            }
            EnsureGameConfigAsset();
            Dictionary<string, GameObject> v103Prefabs = BuildAllV103Prefabs(sharedPaletteMat, creekWaterMat, lanternMat, sb);

            // 2. Open Stage1_Ranch.scene strictly in-place
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // 3. Expand PlayableAreaBounds (76m x 76m), PlanD_MacroTerrainPlane (96m x 96m), OuterMeadowSkirt & Main Camera
            ExpandBoundsGroundAndCamera(sb);

            // 4. Remove obsolete Stage2_WoodenArch, move scenic Windmill, rebuild 96m outer valley buffer
            UpdatePerimeterAndScenic(v103Prefabs, sb);

            // 5. Replace straight Creek with winding S-curve Creek + Banks + Creek Colliders + BridgeBlock colliders
            Transform worldRoot = FindAny("16_V10_World_Terrain_And_Landmarks");
            Transform bindingRoot = FindAny("17_V10_BindingNodes");
            if (worldRoot == null || bindingRoot == null)
            {
                Debug.LogError("[V10.3] Missing 16_V10_World_Terrain_And_Landmarks or 17_V10_BindingNodes!");
                return;
            }
            UpdateWindingCreekAndColliders(worldRoot, v103Prefabs, out GameObject bridgeBlockLeft, out GameObject bridgeBlockRight, sb);

            // 6. Place all new V10.3 Landmarks, 3 Transport Hubs, Curved North Railway & 6 Gathering Lines
            var namedLandmarks = PlaceV103LandmarksHubsAndGatherNodes(worldRoot, v103Prefabs, sb);

            // 7. Expand to 18 Blue Pallets, add 10 V10.3 Pads & Shop_Queue_Origin
            var namedPallets = ExpandPalletsPadsAndQueue(bindingRoot, sb);

            // 8. Create & wire all 19 EditablePlotZone nodes from v10_3_plots.csv
            WireAll19EditablePlotZones(bindingRoot, v103Prefabs, namedLandmarks, namedPallets, bridgeBlockLeft, bridgeBlockRight, sb);

            // 9. Hide stray legacy V9 SquareZone boxes, frame West/East creek ends, optimize ShadowCasters & Instancing
            CleanupLegacyZonesAndOptimizeBatching(worldRoot, bindingRoot, v103Prefabs, sb);

            // 10. Save scene & audit WebGL budget
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            AuditSceneBudget(sb);
            string reportPath = Path.Combine(ReportDir, "v10_3_expansion_report.txt");
            File.WriteAllText(reportPath, sb.ToString(), Encoding.UTF8);
            Debug.Log(sb.ToString());
        }

        // -------------------------------------------------------------------
        // Shared Winding Creek & North Railway Math (1:1 synced with Python!)
        // -------------------------------------------------------------------
        private static float SmoothStep(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        private static float CreekCenterZ(float x)
        {
            float d = (x + 1.8f) / 5.2f;
            float cove = -1.15f * Mathf.Exp(-(d * d)) * (1f - SmoothStep(6.5f, 10.5f, Mathf.Abs(x)));
            float west = 11.4f * SmoothStep(-13.0f, -47.0f, x) + 0.85f * Mathf.Sin((x + 13.0f) * 0.24f) * SmoothStep(-13.0f, -24.0f, x);
            float east = 2.35f * SmoothStep(13.0f, 45.0f, x) - 0.45f * Mathf.Sin((x - 13.0f) * 0.20f) * SmoothStep(13.0f, 26.0f, x);
            return cove + west + east;
        }

        private static float CreekHalfWidth(float x)
        {
            float d = (x + 0.5f) / 5.4f;
            float coveW = 0.72f * Mathf.Exp(-(d * d)) * (1f - SmoothStep(7.0f, 10.6f, Mathf.Abs(x)));
            float eastW = 1.95f * SmoothStep(14.0f, 42.0f, x);
            float westNarrow = -0.32f * SmoothStep(-28.0f, -44.0f, x);
            return 2.45f + coveW + eastW + westNarrow;
        }

        private static float NorthRailZ(float x)
        {
            return 37.3f + 3.4f * SmoothStep(17.0f, 45.0f, Mathf.Abs(x));
        }

        // -------------------------------------------------------------------
        // Step 1: Textures, Palette Material, GameConfigSO, Prefabs
        // -------------------------------------------------------------------
        private static void ConfigureTextures()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var palImp = AssetImporter.GetAtPath(PaletteTexPath) as TextureImporter;
            if (palImp != null)
            {
                palImp.sRGBTexture = true;
                palImp.mipmapEnabled = false;
                palImp.filterMode = FilterMode.Point;
                palImp.wrapMode = TextureWrapMode.Clamp;
                palImp.textureCompression = TextureImporterCompression.Uncompressed;
                palImp.SaveAndReimport();
            }
            var groundImp = AssetImporter.GetAtPath(MacroTexPath) as TextureImporter;
            if (groundImp != null)
            {
                groundImp.sRGBTexture = true;
                groundImp.maxTextureSize = 2048;
                groundImp.wrapMode = TextureWrapMode.Clamp;
                groundImp.SaveAndReimport();
            }
        }

        private static Material EnsureSharedPaletteMaterial()
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(PaletteTexPath);
            Shader sh = Shader.Find("CozyMow/CozyToonURP") ?? Shader.Find("Universal Render Pipeline/Lit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatPath);
            if (mat == null)
            {
                mat = new Material(sh) { name = "Mat_V10_3_SharedPalette" };
                AssetDatabase.CreateAsset(mat, PaletteMatPath);
                mat = AssetDatabase.LoadAssetAtPath<Material>(PaletteMatPath);
            }
            mat.shader = sh;
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_ShadowTint")) mat.SetColor("_ShadowTint", new Color(0.56f, 0.62f, 0.78f, 1f));
            if (mat.HasProperty("_RampThreshold")) mat.SetFloat("_RampThreshold", 0.08f);
            if (mat.HasProperty("_RampSmooth")) mat.SetFloat("_RampSmooth", 0.22f);
            if (mat.HasProperty("_RimStrength")) mat.SetFloat("_RimStrength", 0.06f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureGameConfigAsset()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfigSO>(GameConfigPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<GameConfigSO>();
                AssetDatabase.CreateAsset(cfg, GameConfigPath);
            }
            cfg.buildTimeScale = 1.0f;
            cfg.nearbyBuildSpeedMult = 1.6f;
            cfg.payTickInterval = 0.075f;
            cfg.cashPerPayTick = 10;
            cfg.maxShopQueueLength = 5;
            cfg.shopQueueSpacingMeters = 1.4f;
            cfg.rvTrialDurationSeconds = 90f;
            cfg.rvBladeRadiusMultiplier = 3.0f;
            cfg.rvMoveSpeedMultiplier = 2.0f;
            cfg.cameraPitchDeg = 52f;
            cfg.cameraFovDeg = 35f;
            cfg.cameraHeightMeters = 13.2f;
            cfg.cameraOffsetZMeters = -10.2f;
            EditorUtility.SetDirty(cfg);
        }

        private static Dictionary<string, GameObject> BuildAllV103Prefabs(Material sharedMat, Material waterMat, Material lanternMat, StringBuilder sb)
        {
            if (!AssetDatabase.IsValidFolder(PrefabsDir))
                AssetDatabase.CreateFolder("Assets/_Game/Prefabs/Stage1", "V10_3");

            var shadowOnSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "V10_3_BrickKiln", "V10_3_IronSmelter", "V10_3_RopeWorkshop", "V10_3_JamOilMill",
                "V10_3_BoatPier", "V10_3_HubLoader", "V10_3_SubwayEntrance", "V10_3_CargoCart"
            };
            var result = new Dictionary<string, GameObject>(24, StringComparer.OrdinalIgnoreCase);

            string[] objPaths = Directory.GetFiles(Path.Combine(Application.dataPath, "_Game/Art/Models/Stage1/V10_3"), "*.obj");
            Array.Sort(objPaths);
            foreach (string fullPath in objPaths)
            {
                string stem = Path.GetFileNameWithoutExtension(fullPath);
                string assetPath = $"{ModelsDir}/{stem}.obj";
                var mi = AssetImporter.GetAtPath(assetPath) as ModelImporter;
                if (mi != null)
                {
                    mi.materialImportMode = ModelImporterMaterialImportMode.None;
                    mi.importNormals = ModelImporterNormals.Import;
                    mi.meshCompression = ModelImporterMeshCompression.Medium;
                    mi.isReadable = true;
                    mi.SaveAndReimport();
                }

                GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                if (modelAsset == null) continue;

                string pfName = "PF_" + stem;
                string pfPath = $"{PrefabsDir}/{pfName}.prefab";

                GameObject temp = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
                temp.name = pfName;
                bool isWater = stem.Equals("V10_3_CreekWater_Meander", StringComparison.OrdinalIgnoreCase);
                bool castShadow = shadowOnSet.Contains(stem);
                foreach (var mr in temp.GetComponentsInChildren<MeshRenderer>(true))
                {
                    mr.sharedMaterial = isWater && waterMat != null ? waterMat : sharedMat;
                    mr.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    mr.receiveShadows = true;
                }
                foreach (var col in temp.GetComponentsInChildren<Collider>(true))
                    UnityEngine.Object.DestroyImmediate(col);

                // Warm emissive fire-mouth glow for Brick Kiln & Iron Smelter at night!
                if (lanternMat != null && (stem == "V10_3_BrickKiln" || stem == "V10_3_IronSmelter"))
                {
                    var glow = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    glow.name = "NightFireGlow";
                    glow.transform.SetParent(temp.transform, false);
                    glow.transform.localPosition = stem == "V10_3_BrickKiln"
                        ? new Vector3(-0.25f, 0.56f, -1.46f)
                        : new Vector3(-0.20f, 0.54f, -1.30f);
                    glow.transform.localScale = new Vector3(0.56f, 0.52f, 0.08f);
                    UnityEngine.Object.DestroyImmediate(glow.GetComponent<Collider>());
                    var gmr = glow.GetComponent<MeshRenderer>();
                    gmr.sharedMaterial = lanternMat;
                    gmr.shadowCastingMode = ShadowCastingMode.Off;
                    gmr.receiveShadows = false;
                }

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(temp, pfPath);
                UnityEngine.Object.DestroyImmediate(temp);
                result[stem] = saved;
            }

            sb.AppendLine($"[PREFABS] Built/updated {result.Count} V10.3 Low-Poly Prefabs sharing 1 palette material (Mat_V10_3_SharedPalette).");
            return result;
        }

        // -------------------------------------------------------------------
        // Step 2: Bounds, 96m Ground Plane, Seamless Skirt & Camera
        // -------------------------------------------------------------------
        private static void ExpandBoundsGroundAndCamera(StringBuilder sb)
        {
            var playBounds = FindAny("PlayableAreaBounds");
            if (playBounds != null)
            {
                playBounds.position = new Vector3(0f, 4f, 0f);
                var bc = playBounds.GetComponent<BoxCollider>();
                if (bc != null)
                {
                    bc.center = Vector3.zero;
                    bc.size = new Vector3(76f, 8f, 76f);
                }
                sb.AppendLine("[BOUNDS] PlayableAreaBounds expanded to 76.0m x 76.0m (X/Z in [-38, +38]).");
            }

            var terrainPlane = FindAny("PlanD_MacroTerrainPlane");
            if (terrainPlane != null)
            {
                terrainPlane.position = new Vector3(0f, 0.01f, 0f);
                terrainPlane.rotation = Quaternion.identity;
                // Base mesh is 36m x 64m -> scale (96/36, 1, 96/64) = 96.0m x 96.0m!
                terrainPlane.localScale = new Vector3(96f / 36f, 1f, 96f / 64f);
                sb.AppendLine($"[GROUND] PlanD_MacroTerrainPlane scaled to 96.0m x 96.0m ({terrainPlane.localScale}).");
            }

            var skirt = FindAny("OuterMeadowSkirt");
            if (skirt != null)
            {
                skirt.position = new Vector3(0f, -0.51f, 0f);
                skirt.localScale = new Vector3(280f, 1f, 280f);
                var outerMat = AssetDatabase.LoadAssetAtPath<Material>(OuterMatPath);
                if (outerMat != null)
                {
                    outerMat.SetColor("_BaseColor", new Color(146f / 255f, 198f / 255f, 83f / 255f, 1f));
                    EditorUtility.SetDirty(outerMat);
                }
                sb.AppendLine("[GROUND] OuterMeadowSkirt expanded to 280m x 280m seamless meadow.");
            }

            var mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.fieldOfView = 35f;
                var follow = mainCam.GetComponent<CozyCameraFollow>();
                if (follow != null)
                {
                    var so = new SerializedObject(follow);
                    SetPropFloat(so, "fixedFov", 35f);
                    SetPropFloat(so, "fixedPitchDeg", 52f);
                    SetPropFloat(so, "followHeight", 13.4f);
                    SetPropFloat(so, "followBackZ", 10.2f);
                    SetPropFloat(so, "minFocusX", -35f);
                    SetPropFloat(so, "maxFocusX", 35f);
                    SetPropFloat(so, "minFocusZ", -35f);
                    SetPropFloat(so, "maxFocusZ", 35f);
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(follow);
                }
                mainCam.transform.rotation = Quaternion.Euler(52f, 0f, 0f);
                mainCam.transform.position = new Vector3(0f, 13.4f, -16.5f - 10.2f);
                sb.AppendLine("[CAMERA] Main Camera calibrated to Yaw=0, Pitch=52, FOV=35, H=13.4m, Z=-10.2m, Clamp=[-35,+35].");
            }
        }

        // -------------------------------------------------------------------
        // Step 3: Remove Stage2_WoodenArch, Relocate Windmill & 96m Valley Buffer
        // -------------------------------------------------------------------
        private static void UpdatePerimeterAndScenic(Dictionary<string, GameObject> v103Prefabs, StringBuilder sb)
        {
            var oldArch = FindAny("Stage2_WoodenArch");
            if (oldArch != null)
            {
                UnityEngine.Object.DestroyImmediate(oldArch.gameObject);
                sb.AppendLine("[CLEAN] Removed obsolete Stage2_WoodenArch (Permanent Base Map policy).");
            }
            var oldPortal = FindAny("Portal_Stage2");
            if (oldPortal != null) oldPortal.gameObject.SetActive(false);

            var windmill = FindAny("NE_Stage2_Windmill");
            if (windmill != null)
            {
                windmill.position = new Vector3(31.5f, 0.02f, 28.5f);
                sb.AppendLine("[SCENIC] Relocated NE_Stage2_Windmill to (+31.5, 0.02, +28.5).");
            }

            var perimRoot = FindAny("Perimeter_Forest_And_Decor");
            if (perimRoot != null)
            {
                // Clear old 56m inner-border trees/bushes that now fall INSIDE the 76m playable area!
                var toRemove = new List<GameObject>();
                for (int i = 0; i < perimRoot.childCount; i++)
                {
                    Transform ch = perimRoot.GetChild(i);
                    string n = ch.name;
                    if (n == "Perimeter_SoftBorder_PinesAndBushes" || n == "V103_OuterValleyBuffer_96m"
                        || n.StartsWith("WestEdgeTree_") || n.StartsWith("EastEdgeTree_")
                        || n.StartsWith("NorthPine_") || n.StartsWith("SouthPine_")
                        || n.StartsWith("WestPine_") || n.StartsWith("EastPine_"))
                    {
                        toRemove.Add(ch.gameObject);
                    }
                    else if (Mathf.Abs(ch.position.x) > 25.0f || Mathf.Abs(ch.position.z) > 25.0f)
                    {
                        // Remove stale 56m border decor falling in the new 56m..76m expansion band (keep Windmill!)
                        if (n != "NE_Stage2_Windmill" && n.IndexOf("Lantern", StringComparison.OrdinalIgnoreCase) < 0)
                            toRemove.Add(ch.gameObject);
                    }
                }
                foreach (var go in toRemove) UnityEngine.Object.DestroyImmediate(go);
                sb.AppendLine($"[PERIMETER] Cleaned {toRemove.Count} stale 56m inner-border trees/decor inside new 76m expansion band.");

                // Build organic 96m x 96m rolling hills + sparse staggered outer pine woodland (ultra lean Tris!)
                var bufRoot = new GameObject("V103_OuterValleyBuffer_96m").transform;
                bufRoot.SetParent(perimRoot, false);

                GameObject pfHill = v103Prefabs.TryGetValue("V10_3_HillMound", out var h) ? h : null;
                GameObject pfPine = AssetDatabase.LoadAssetAtPath<GameObject>(PfPinePath);
                var rng = new System.Random(2026103);

                // 12 rolling low-poly hills around outer perimeter (+-45m)
                if (pfHill != null)
                {
                    var hillCoords = new (Vector3 pos, float yaw, Vector3 scale)[]
                    {
                        (new Vector3(-34f, -0.3f,  45.5f),   8f, new Vector3(1.25f, 1.15f, 1.10f)),
                        (new Vector3(-14f, -0.3f,  46.2f),  -6f, new Vector3(1.40f, 1.30f, 1.15f)),
                        (new Vector3( 14f, -0.3f,  46.0f),  10f, new Vector3(1.45f, 1.35f, 1.15f)),
                        (new Vector3( 35f, -0.3f,  45.5f), -12f, new Vector3(1.30f, 1.15f, 1.10f)),
                        (new Vector3(-45.5f, -0.3f, 26f),   82f, new Vector3(1.25f, 1.20f, 1.10f)),
                        (new Vector3(-45.8f, -0.3f, -6f),   96f, new Vector3(1.30f, 1.10f, 1.10f)),
                        (new Vector3(-45.2f, -0.3f,-28f),   85f, new Vector3(1.20f, 1.05f, 1.05f)),
                        (new Vector3( 45.5f, -0.3f, 25f),  -86f, new Vector3(1.25f, 1.15f, 1.10f)),
                        (new Vector3( 45.5f, -0.3f,-22f),  -94f, new Vector3(1.25f, 1.10f, 1.05f)),
                        (new Vector3(-28f, -0.3f, -45.2f), 174f, new Vector3(1.35f, 0.95f, 1.05f)),
                        (new Vector3(  0f, -0.3f, -45.8f), 185f, new Vector3(1.45f, 0.90f, 1.05f)),
                        (new Vector3( 28f, -0.3f, -45.2f), 170f, new Vector3(1.35f, 0.95f, 1.05f)),
                    };
                    for (int i = 0; i < hillCoords.Length; i++)
                    {
                        var inst = (GameObject)PrefabUtility.InstantiatePrefab(pfHill, bufRoot);
                        inst.name = $"OuterHill_{i:00}";
                        inst.transform.position = hillCoords[i].pos;
                        inst.transform.rotation = Quaternion.Euler(0f, hillCoords[i].yaw, 0f);
                        inst.transform.localScale = hillCoords[i].scale;
                        MakeDecorativeStatic(inst);
                    }
                }

                // ~50 organically staggered outer pine trees (keeping waterfall, east harbor & rail open!)
                int pineCount = 0;
                if (pfPine != null)
                {
                    // North behind curved railway
                    for (float x = -43f; x <= 43f; x += 6.8f)
                    {
                        float rz = NorthRailZ(x);
                        float px = x + (float)((rng.NextDouble() - 0.5) * 2.4);
                        float pz = Mathf.Min(46.5f, rz + 4.4f + (float)(rng.NextDouble() * 3.0));
                        SpawnOuterPine(bufRoot, $"OuterPine_N_{pineCount++}", pfPine, new Vector3(px, 0f, pz), rng, 1.15f, 1.65f);
                    }
                    // South forest backing
                    for (float x = -42f; x <= 42f; x += 7.4f)
                    {
                        float px = x + (float)((rng.NextDouble() - 0.5) * 2.6);
                        float pz = -40.2f - (float)(rng.NextDouble() * 5.2);
                        SpawnOuterPine(bufRoot, $"OuterPine_S_{pineCount++}", pfPine, new Vector3(px, 0f, pz), rng, 1.10f, 1.55f);
                    }
                    // West & East forest flanks (skip creek entry/harbor corridors!)
                    for (float z = -34f; z <= 34f; z += 6.2f)
                    {
                        if (Mathf.Abs(z - CreekCenterZ(-41f)) > 5.0f)
                        {
                            float wx = -40.5f - (float)(rng.NextDouble() * 5.2);
                            SpawnOuterPine(bufRoot, $"OuterPine_W_{pineCount++}", pfPine, new Vector3(wx, 0f, z + (float)((rng.NextDouble() - 0.5) * 2.0)), rng, 1.10f, 1.60f);
                        }
                        if (Mathf.Abs(z - CreekCenterZ(41f)) > 6.5f)
                        {
                            float ex = 40.5f + (float)(rng.NextDouble() * 5.2);
                            SpawnOuterPine(bufRoot, $"OuterPine_E_{pineCount++}", pfPine, new Vector3(ex, 0f, z + (float)((rng.NextDouble() - 0.5) * 2.0)), rng, 1.10f, 1.60f);
                        }
                    }
                }
                sb.AppendLine($"[PERIMETER] Built V103_OuterValleyBuffer_96m: 12 Low-Poly hills + {pineCount} outer pines (zero colliders, BatchingStatic ON).");
            }
        }

        // -------------------------------------------------------------------
        // Step 4: Winding S-Curve Central Creek + Segmented Colliders
        // -------------------------------------------------------------------
        private static void UpdateWindingCreekAndColliders(
            Transform worldRoot, Dictionary<string, GameObject> v103Prefabs,
            out GameObject bridgeBlockLeft, out GameObject bridgeBlockRight, StringBuilder sb)
        {
            Transform creekAxis = worldRoot.Find("Creek_Axis");
            if (creekAxis == null)
            {
                creekAxis = new GameObject("Creek_Axis").transform;
                creekAxis.SetParent(worldRoot, false);
            }

            // Replace old straight Creek_Water & Creek_Banks
            DestroyChildIfExists(creekAxis, "Creek_Water");
            DestroyChildIfExists(creekAxis, "Creek_Banks");
            DestroyChildIfExists(creekAxis, "V103_CreekWater_Meander");
            DestroyChildIfExists(creekAxis, "V103_CreekBanks_Meander");

            if (v103Prefabs.TryGetValue("V10_3_CreekWater_Meander", out var pfWater))
            {
                var w = (GameObject)PrefabUtility.InstantiatePrefab(pfWater, creekAxis);
                w.name = "Creek_Water";
                w.transform.position = Vector3.zero;
                w.transform.rotation = Quaternion.identity;
                w.transform.localScale = Vector3.one;
            }
            if (v103Prefabs.TryGetValue("V10_3_CreekBanks_Meander", out var pfBanks))
            {
                var b = (GameObject)PrefabUtility.InstantiatePrefab(pfBanks, creekAxis);
                b.name = "Creek_Banks";
                b.transform.position = Vector3.zero;
                b.transform.rotation = Quaternion.identity;
                b.transform.localScale = Vector3.one;
                MakeDecorativeStatic(b);
            }

            // Ensure Waterwheel sits squarely at (+5.2, 0.02, -1.8) vertical in the pebble cove
            Transform wheel = creekAxis.Find("Waterwheel") ?? FindAny("Waterwheel");
            if (wheel != null)
            {
                wheel.position = new Vector3(5.2f, 0.02f, -1.8f);
            }

            // Update Creek colliders along the S-curve, leaving Left Bridge (-11,0) & Right Bridge (+11,0) clear!
            DestroyChildIfExists(creekAxis, "CreekCollider_West");
            DestroyChildIfExists(creekAxis, "CreekCollider_Center");
            DestroyChildIfExists(creekAxis, "CreekCollider_East");
            DestroyChildIfExists(creekAxis, "V103_CreekColliders");

            var colRoot = new GameObject("V103_CreekColliders").transform;
            colRoot.SetParent(creekAxis, false);
            int segIdx = 0;
            // Sample 2.8m-wide axis-aligned boxes along the creek excluding Left [-13.3..-8.7] and Right [+8.7..+13.3] bridges
            for (float x = -38.0f; x <= 38.0f; x += 2.6f)
            {
                if ((x > -13.1f && x < -8.9f) || (x > 8.9f && x < 13.1f)) continue;
                float cz = CreekCenterZ(x);
                float hw = CreekHalfWidth(x) - 0.15f;
                var seg = new GameObject($"CreekCol_{segIdx++:00}");
                seg.transform.SetParent(colRoot, false);
                seg.transform.position = new Vector3(x, 1.0f, cz);
                var bc = seg.AddComponent<BoxCollider>();
                bc.size = new Vector3(2.8f, 2.0f, hw * 2f);
            }

            // Dedicated removable bridge-block colliders wired to EditablePlotZone (plot_bridge_left / plot_bridge_right)
            bridgeBlockLeft = new GameObject("BridgeBlock_Left");
            bridgeBlockLeft.transform.SetParent(colRoot, false);
            bridgeBlockLeft.transform.position = new Vector3(-11.0f, 1.0f, 0.0f);
            bridgeBlockLeft.AddComponent<BoxCollider>().size = new Vector3(5.2f, 2.0f, 5.2f);

            bridgeBlockRight = new GameObject("BridgeBlock_Right");
            bridgeBlockRight.transform.SetParent(colRoot, false);
            bridgeBlockRight.transform.position = new Vector3(11.0f, 1.0f, 0.0f);
            bridgeBlockRight.AddComponent<BoxCollider>().size = new Vector3(5.2f, 2.0f, 5.2f);

            sb.AppendLine($"[CREEK] Installed winding S-curve Creek_Water & Creek_Banks + {segIdx} river colliders + 2 bridge blockers.");
        }

        // -------------------------------------------------------------------
        // Step 5: Place All V10.3 Landmarks, 3 Hubs, Curved Railway & 6 Gathering Lines
        // -------------------------------------------------------------------
        private static Dictionary<string, GameObject> PlaceV103LandmarksHubsAndGatherNodes(
            Transform worldRoot, Dictionary<string, GameObject> v103Prefabs, StringBuilder sb)
        {
            var refs = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);

            DestroyChildIfExists(worldRoot, "V103_Landmarks");
            DestroyChildIfExists(worldRoot, "V103_Hubs");
            DestroyChildIfExists(worldRoot, "V103_GatherNodes");

            var landRoot = new GameObject("V103_Landmarks").transform;
            landRoot.SetParent(worldRoot, false);
            var hubsRoot = new GameObject("V103_Hubs").transform;
            hubsRoot.SetParent(worldRoot, false);
            var gatherRoot = new GameObject("V103_GatherNodes").transform;
            gatherRoot.SetParent(worldRoot, false);

            // --- Workshops & Functional Landmarks ---
            refs["BrickKiln"] = SpawnV103Prefab(v103Prefabs, "V10_3_BrickKiln", landRoot, "V103_BrickKiln", new Vector3(-31.5f, 0.02f, -33.5f), 0f, 1.05f, addCollider: true);
            refs["IronSmelter"] = SpawnV103Prefab(v103Prefabs, "V10_3_IronSmelter", landRoot, "V103_IronSmelter", new Vector3(-16.2f, 0.02f, -5.8f), 0f, 1.05f, addCollider: true);
            refs["RopeWorkshop"] = SpawnV103Prefab(v103Prefabs, "V10_3_RopeWorkshop", landRoot, "V103_RopeWorkshop", new Vector3(21.5f, 0.02f, -5.8f), 0f, 1.05f, addCollider: true);
            refs["JamOilMill"] = SpawnV103Prefab(v103Prefabs, "V10_3_JamOilMill", landRoot, "V103_JamOilMill", new Vector3(-27.5f, 0.02f, 31.5f), 0f, 1.05f, addCollider: true);
            refs["FishingDock"] = SpawnV103Prefab(v103Prefabs, "V10_3_FishingDock", landRoot, "V103_FishingDock", new Vector3(-2.5f, 0.02f, -4.2f), 0f, 1.0f, addCollider: false);
            refs["CargoCart"] = SpawnV103Prefab(v103Prefabs, "V10_3_CargoCart", landRoot, "V103_CargoCart", new Vector3(13.5f, 0.02f, -32.5f), 0f, 1.05f, addCollider: true);

            // 90s Golden Mower RV Trial showcase vehicle (-16.0, -32.0) — always visible at south-west edge!
            GameObject pfCombine = AssetDatabase.LoadAssetAtPath<GameObject>(PfCombinePath);
            if (pfCombine != null)
            {
                var rv = (GameObject)PrefabUtility.InstantiatePrefab(pfCombine, landRoot);
                rv.name = "V103_RvGoldenMower_Display";
                rv.transform.position = new Vector3(-16.0f, 0.02f, -32.0f);
                rv.transform.rotation = Quaternion.Euler(0f, 28f, 0f);
                NormalizeHeight(rv, 2.35f);
                StripColliders(rv);
                refs["RvDisplay"] = rv;
            }

            // --- Hub 1: East Creek Sailboat Pier (+34.8, +1.8) + Supply Warehouse (+29.5, +6.2) ---
            var hubBoat = new GameObject("Hub_BoatPier").transform;
            hubBoat.SetParent(hubsRoot, false);
            SpawnV103Prefab(v103Prefabs, "V10_3_BoatPier", hubBoat, "BoatPier_Deck", new Vector3(34.8f, 0.02f, 1.8f), 0f, 1.05f, addCollider: false);
            SpawnV103Prefab(v103Prefabs, "V10_3_HubLoader", hubBoat, "BoatSupplyWarehouse", new Vector3(29.5f, 0.02f, 6.2f), 180f, 1.0f, addCollider: true);
            GameObject tpBoat = AssetDatabase.LoadAssetAtPath<GameObject>(TpBoat);
            if (tpBoat != null)
            {
                var boat = (GameObject)PrefabUtility.InstantiatePrefab(tpBoat, hubBoat);
                boat.name = "Boat_Animated";
                boat.transform.position = new Vector3(38.2f, 0.16f, 1.8f);
                boat.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                NormalizeHeight(boat, 3.2f);
                StripColliders(boat);
                SetShadowsOff(boat);
            }
            refs["Hub_BoatPier"] = hubBoat.gameObject;

            // --- Hub 2: North Train Station (0, +35.0) + Coal Loader (+13.5, +35.0) + Curved Railway & Stone Embankment ---
            var hubTrain = new GameObject("Hub_NorthTrainStation").transform;
            hubTrain.SetParent(hubsRoot, false);
            GameObject tpStation = AssetDatabase.LoadAssetAtPath<GameObject>(TpTrainStation);
            if (tpStation != null)
            {
                var st = (GameObject)PrefabUtility.InstantiatePrefab(tpStation, hubTrain);
                st.name = "TrainStation_Building";
                st.transform.position = new Vector3(0.0f, 0.02f, 34.4f);
                st.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                NormalizeHeight(st, 4.4f);
                StripColliders(st);
                var bc = st.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, 1.5f, 0f);
                bc.size = new Vector3(7.0f, 3.0f, 3.2f);
            }
            SpawnV103Prefab(v103Prefabs, "V10_3_HubLoader", hubTrain, "TrainCoalLoader", new Vector3(13.5f, 0.02f, 35.0f), 0f, 1.05f, addCollider: true);

            GameObject tpTrain = AssetDatabase.LoadAssetAtPath<GameObject>(TpTrain);
            if (tpTrain != null)
            {
                var tr = (GameObject)PrefabUtility.InstantiatePrefab(tpTrain, hubTrain);
                tr.name = "Train_Animated";
                tr.transform.position = new Vector3(-5.0f, 0.18f, NorthRailZ(-5.0f));
                tr.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                NormalizeHeight(tr, 2.85f);
                StripColliders(tr);
            }
            refs["Hub_NorthTrainStation"] = hubTrain.gameObject;

            // Curved North Railway + Mountain Stone Embankment (permanent landscape feature behind station!)
            var railRoot = new GameObject("NorthCurvedRailway_Landscape").transform;
            railRoot.SetParent(hubsRoot, false);
            GameObject tpRail = AssetDatabase.LoadAssetAtPath<GameObject>(TpRailway);
            GameObject pfEmbank = v103Prefabs.TryGetValue("V10_3_StoneEmbankment", out var emb) ? emb : null;
            if (tpRail != null)
            {
                // Measure natural length along X/Z of CartoonTown Railway segment once
                int rIdx = 0;
                for (float x = -44f; x <= 44f; x += 5.5f)
                {
                    float z = NorthRailZ(x);
                    float dz = NorthRailZ(x + 0.5f) - NorthRailZ(x - 0.5f);
                    float yaw = -Mathf.Atan2(dz, 1.0f) * Mathf.Rad2Deg;
                    var seg = (GameObject)PrefabUtility.InstantiatePrefab(tpRail, railRoot);
                    seg.name = $"RailSeg_{rIdx:00}";
                    seg.transform.position = new Vector3(x, 0.06f, z);
                    seg.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    // Scale nicely to span 5.8m horizontally
                    Bounds rb = MeasureRawBounds(seg.transform);
                    float len = Mathf.Max(0.5f, Mathf.Max(rb.size.x, rb.size.z));
                    if (rb.size.z > rb.size.x) seg.transform.rotation = Quaternion.Euler(0f, yaw + 90f, 0f);
                    float s = 5.8f / len;
                    seg.transform.localScale = new Vector3(s, Mathf.Min(s, 0.8f), s);
                    MakeDecorativeStatic(seg);

                    if (pfEmbank != null && rIdx % 2 == 0)
                    {
                        var em = (GameObject)PrefabUtility.InstantiatePrefab(pfEmbank, railRoot);
                        em.name = $"RailEmbankment_{rIdx:00}";
                        em.transform.position = new Vector3(x, 0.0f, z + 2.35f);
                        em.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                        em.transform.localScale = new Vector3(1.85f, 1.05f, 1.05f);
                        MakeDecorativeStatic(em);
                    }
                    rIdx++;
                }
            }

            // --- Hub 3: South-East Sunny Town Subway Entrance (+31.5, -32.5, Long-Term Teaser) ---
            var hubSub = SpawnV103Prefab(v103Prefabs, "V10_3_SubwayEntrance", hubsRoot, "Hub_SubwayStation", new Vector3(31.5f, 0.02f, -32.5f), 0f, 1.15f, addCollider: true);
            refs["Hub_SubwayStation"] = hubSub;

            // --- 6 Gathering Lines (Auto-bound by RanchV10System.V103.cs via name prefix!) ---
            GameObject pfPine = AssetDatabase.LoadAssetAtPath<GameObject>(PfPinePath);
            GameObject pfRock = AssetDatabase.LoadAssetAtPath<GameObject>(PfRockPath);
            GameObject tpOrange = AssetDatabase.LoadAssetAtPath<GameObject>(TpOrangeTree);
            GameObject tpHardwood = AssetDatabase.LoadAssetAtPath<GameObject>(TpHardwoodTree);
            GameObject tpSunflower = AssetDatabase.LoadAssetAtPath<GameObject>(TpSunflower);

            int gCount = 0;
            // Line 1: Pine Logs near Sawmill
            gCount += SpawnGatherGroup(gatherRoot, "Gather_PineLog", pfPine, 3.6f, new[]
            {
                new Vector3(-24.2f, 0f, -12.5f), new Vector3(-25.8f, 0f, -9.2f), new Vector3(-23.5f, 0f, -6.4f)
            });
            // Line 2: SW Quarry (Stone + CopperIron + Coal) & Red Clay Pit
            gCount += SpawnGatherGroup(gatherRoot, "Gather_Stone", pfRock, 1.15f, new[]
            {
                new Vector3(-33.5f, 0f, -13.2f), new Vector3(-30.2f, 0f, -12.5f), new Vector3(-33.8f, 0f, -19.8f)
            });
            gCount += SpawnGatherGroup(gatherRoot, "Gather_CopperIron", v103Prefabs["V10_3_QuarryOreNode"], 1.35f, new[]
            {
                new Vector3(-31.5f, 0f, -15.5f), new Vector3(-34.2f, 0f, -16.8f), new Vector3(-29.5f, 0f, -18.5f)
            });
            gCount += SpawnGatherGroup(gatherRoot, "Gather_Coal", v103Prefabs["V10_3_CoalNode"], 1.25f, new[]
            {
                new Vector3(-32.2f, 0f, -21.2f), new Vector3(-29.2f, 0f, -22.4f)
            });
            gCount += SpawnGatherGroup(gatherRoot, "Gather_RedClay", v103Prefabs["V10_3_RedClayPit"], 1.05f, new[]
            {
                new Vector3(-26.5f, 0f, -30.5f), new Vector3(-24.2f, 0f, -29.2f), new Vector3(-28.4f, 0f, -29.0f)
            });
            // Line 3: Creek Fishing Spots at Pebble Cove
            gCount += SpawnGatherGroup(gatherRoot, "Gather_Fish", v103Prefabs["V10_3_ReedCluster"], 0.95f, new[]
            {
                new Vector3(-3.6f, 0.05f, -3.6f), new Vector3(-1.3f, 0.05f, -3.5f)
            });
            // Line 4: NW Hardwood + Wild Berries + West Bamboo Grove
            gCount += SpawnGatherGroup(gatherRoot, "Gather_Hardwood", tpHardwood, 4.4f, new[]
            {
                new Vector3(-33.8f, 0f, 16.5f), new Vector3(-31.0f, 0f, 20.5f), new Vector3(-34.2f, 0f, 22.8f)
            });
            gCount += SpawnGatherGroup(gatherRoot, "Gather_Berry", v103Prefabs["V10_3_BerryBush"], 1.25f, new[]
            {
                new Vector3(-28.8f, 0f, 16.2f), new Vector3(-31.8f, 0f, 18.0f), new Vector3(-29.2f, 0f, 21.8f)
            });
            gCount += SpawnGatherGroup(gatherRoot, "Gather_Bamboo", v103Prefabs["V10_3_BambooCluster"], 3.8f, new[]
            {
                new Vector3(-31.8f, 0f, 8.2f), new Vector3(-29.2f, 0f, 9.6f), new Vector3(-27.2f, 0f, 7.6f), new Vector3(-32.8f, 0f, 11.2f)
            });
            // Line 5: East Reed Marsh + Beehives + NE Citrus Orchard
            gCount += SpawnGatherGroup(gatherRoot, "Gather_Reed", v103Prefabs["V10_3_ReedCluster"], 1.55f, new[]
            {
                new Vector3(28.5f, 0f, -7.8f), new Vector3(31.8f, 0f, -8.4f), new Vector3(33.2f, 0f, -11.5f), new Vector3(28.8f, 0f, -14.2f)
            });
            gCount += SpawnGatherGroup(gatherRoot, "Gather_Honey", v103Prefabs["V10_3_BeehiveCluster"], 1.15f, new[]
            {
                new Vector3(30.5f, 0f, -11.5f), new Vector3(33.0f, 0f, -14.2f), new Vector3(27.5f, 0f, -11.8f)
            });
            gCount += SpawnGatherGroup(gatherRoot, "Gather_Citrus", tpOrange, 3.8f, new[]
            {
                new Vector3(28.5f, 0f, 14.0f), new Vector3(32.5f, 0f, 14.5f), new Vector3(28.8f, 0f, 18.0f), new Vector3(32.8f, 0f, 18.2f)
            });
            // Line 6: North Highland Terraces (Cotton West + Sunflower East)
            gCount += SpawnGatherGroup(gatherRoot, "Gather_Cotton", v103Prefabs["V10_3_CottonCluster"], 0.95f, new[]
            {
                new Vector3(-14.5f, 0f, 28.0f), new Vector3(-11.5f, 0f, 28.0f), new Vector3(-8.5f, 0f, 28.0f),
                new Vector3(-13.0f, 0f, 30.5f), new Vector3(-10.0f, 0f, 30.5f)
            });
            gCount += SpawnGatherGroup(gatherRoot, "Gather_Sunflower", tpSunflower, 1.35f, new[]
            {
                new Vector3( 8.5f, 0f, 28.0f), new Vector3(11.5f, 0f, 28.0f), new Vector3(14.5f, 0f, 28.0f),
                new Vector3(10.0f, 0f, 30.5f), new Vector3(13.0f, 0f, 30.5f)
            });

            sb.AppendLine($"[WORLD] Placed 6 new workshops/docks, 3 Transport Hubs + curved North Railway, and {gCount} regrowing gather nodes.");
            return refs;
        }

        // -------------------------------------------------------------------
        // Step 6: 18 Blue Pallets, 10 New V10.3 Pads & Shop_Queue_Origin
        // -------------------------------------------------------------------
        private static Dictionary<string, GameObject> ExpandPalletsPadsAndQueue(Transform bindingRoot, StringBuilder sb)
        {
            var palletsMap = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
            Transform palletsRoot = bindingRoot.Find("Pallets");
            Transform padsRoot = bindingRoot.Find("Pads");
            Transform zonesRoot = bindingRoot.Find("Zones");

            GameObject pfPallet = AssetDatabase.LoadAssetAtPath<GameObject>(PfPalletPath);
            GameObject pfPad = AssetDatabase.LoadAssetAtPath<GameObject>(PfPadRingPath);

            // 6 New Blue Stacking Pallets (total 12 existing + 6 new = 18!)
            var newPallets = new (string key, Vector3 pos)[]
            {
                ("Quarry",    new Vector3(-26.8f, 0.02f, -16.5f)),
                ("RedBrick",  new Vector3(-27.6f, 0.02f, -33.5f)),
                ("IronIngot", new Vector3(-13.4f, 0.02f,  -5.8f)),
                ("Hardwood",  new Vector3(-26.8f, 0.02f,  18.5f)),
                ("Rope",      new Vector3( 24.4f, 0.02f,  -5.8f)),
                ("BerryJam",  new Vector3(-23.2f, 0.02f,  31.5f)),
            };
            if (palletsRoot != null && pfPallet != null)
            {
                foreach (var np in newPallets)
                {
                    string objName = "Slot_Pallet_" + np.key;
                    Transform existing = palletsRoot.Find(objName);
                    GameObject go;
                    if (existing != null)
                    {
                        go = existing.gameObject;
                        go.transform.position = np.pos;
                    }
                    else
                    {
                        go = (GameObject)PrefabUtility.InstantiatePrefab(pfPallet, palletsRoot);
                        go.name = objName;
                        go.transform.position = np.pos;
                        go.transform.rotation = Quaternion.identity;
                        SetShadowsOff(go);
                    }
                    palletsMap[np.key] = go;
                }
            }

            // 10 New V10.3 Interactive Pads (white hollow ground rings at Y=0.03)
            var newPads = new (string name, Vector3 pos)[]
            {
                ("Pad_Machine_Kiln",   new Vector3(-29.2f, 0.03f, -31.5f)),
                ("Pad_Machine_Smelter",new Vector3(-14.6f, 0.03f,  -7.6f)),
                ("Pad_Machine_Rope",   new Vector3( 21.5f, 0.03f,  -8.0f)),
                ("Pad_Machine_JamOil", new Vector3(-25.2f, 0.03f,  29.2f)),
                ("Pad_FishingDock",    new Vector3( -2.5f, 0.03f,  -5.9f)),
                ("Pad_CargoCart",      new Vector3( 13.5f, 0.03f, -30.2f)),
                ("Pad_RvTrial",        new Vector3(-16.0f, 0.03f, -29.6f)),
                ("Pad_Hub_BoatSupply", new Vector3( 29.5f, 0.03f,   8.5f)),
                ("Pad_Hub_TrainCoal",  new Vector3( 13.5f, 0.03f,  32.5f)),
                ("Pad_Hub_Subway",     new Vector3( 31.5f, 0.03f, -29.5f)),
            };
            if (padsRoot != null && pfPad != null)
            {
                foreach (var np in newPads)
                {
                    Transform existing = padsRoot.Find(np.name);
                    GameObject go;
                    if (existing != null)
                    {
                        go = existing.gameObject;
                        go.transform.position = np.pos;
                    }
                    else
                    {
                        go = (GameObject)PrefabUtility.InstantiatePrefab(pfPad, padsRoot);
                        go.name = np.name;
                        go.transform.position = np.pos;
                        go.transform.rotation = Quaternion.identity;
                        go.transform.localScale = Vector3.one;
                        SetShadowsOff(go);
                    }
                    palletsMap[np.name] = go;
                }
            }

            // Orthogonal -Z Single-File Shop Queue Origin (0, 0.04, -24.8)
            if (zonesRoot != null)
            {
                Transform q = zonesRoot.Find("Shop_Queue_Origin");
                if (q == null)
                {
                    q = new GameObject("Shop_Queue_Origin").transform;
                    q.SetParent(zonesRoot, false);
                }
                q.position = new Vector3(0.0f, 0.04f, -24.8f);
                q.rotation = Quaternion.identity;
            }

            sb.AppendLine($"[BINDINGS] Expanded Pallets to {palletsRoot?.childCount ?? 0}, Pads to {padsRoot?.childCount ?? 0}, created Shop_Queue_Origin at (0, 0.04, -24.8).");
            return palletsMap;
        }

        // -------------------------------------------------------------------
        // Step 7: Create & Wire All 19 EditablePlotZone Nodes from CSV SSOT
        // -------------------------------------------------------------------
        private static void WireAll19EditablePlotZones(
            Transform bindingRoot,
            Dictionary<string, GameObject> v103Prefabs,
            Dictionary<string, GameObject> namedLandmarks,
            Dictionary<string, GameObject> namedPalletsAndPads,
            GameObject bridgeBlockLeft,
            GameObject bridgeBlockRight,
            StringBuilder sb)
        {
            DestroyChildIfExists(bindingRoot, "PlotZones");
            Transform plotZonesRoot = new GameObject("PlotZones").transform;
            plotZonesRoot.SetParent(bindingRoot, false);

            GameObject pfPadRing = AssetDatabase.LoadAssetAtPath<GameObject>(PfPadRingPath);
            GameObject pfScaffold = v103Prefabs.TryGetValue("V10_3_BuildScaffold", out var sc) ? sc : null;
            GameObject pfRock = AssetDatabase.LoadAssetAtPath<GameObject>(PfRockPath);
            GameObject pfBush = AssetDatabase.LoadAssetAtPath<GameObject>(PfBushPath);
            GameObject tpTrunk = AssetDatabase.LoadAssetAtPath<GameObject>(TpTrunk);

            string csvFullPath = Path.Combine(Application.dataPath, "_Game/Resources/V10_3/v10_3_plots.csv");
            string[] lines = File.ReadAllLines(csvFullPath, Encoding.UTF8);

            // Resolve existing scene landmarks once for completedTargets wiring
            GameObject goSawmill = FindAny("OpenAir_Sawmill")?.gameObject;
            GameObject goCanteen = FindAny("StaffCanteen_Root")?.gameObject;
            GameObject goBlacksmith = FindAny("OpenAir_Blacksmith")?.gameObject;
            GameObject goBakery = FindAny("Processor_Chicken")?.gameObject;
            GameObject goBridgeLeft = FindAny("Bridge_Left")?.gameObject;
            GameObject goBridgeRight = FindAny("Bridge_Right")?.gameObject;
            GameObject goLoom = FindAny("Processor_Sheep")?.gameObject;
            GameObject goCheese = FindAny("Processor_Cow")?.gameObject;
            GameObject goRedBarn = FindAny("BigBarn_Warehouse")?.gameObject;

            int created = 0;
            int totalCashG = 0;
            var rng = new System.Random(202633);

            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (string.IsNullOrEmpty(line)) continue;
                string[] cols = line.Split(',');
                if (cols.Length < 15) continue;

                string plotId = cols[0].Trim();
                int day = int.Parse(cols[1].Trim(), CultureInfo.InvariantCulture);
                string displayName = cols[2].Trim();
                float wx = float.Parse(cols[3].Trim(), CultureInfo.InvariantCulture);
                float wz = float.Parse(cols[4].Trim(), CultureInfo.InvariantCulture);
                float w = float.Parse(cols[5].Trim(), CultureInfo.InvariantCulture);
                float d = float.Parse(cols[6].Trim(), CultureInfo.InvariantCulture);
                string obsSpec = cols[7].Trim();
                int cash = int.Parse(cols[8].Trim(), CultureInfo.InvariantCulture);
                string matSpec = cols[9].Trim();
                float buildSec = float.Parse(cols[10].Trim(), CultureInfo.InvariantCulture);
                bool defUnlocked = cols[11].Trim() == "1";
                bool isTeaser = cols[12].Trim() == "1";
                string prereq = cols[13].Trim();
                string note = cols[14].Trim();
                totalCashG += cash;

                var zoneGo = new GameObject("PlotZone_" + plotId);
                zoneGo.transform.SetParent(plotZonesRoot, false);
                zoneGo.transform.position = new Vector3(wx, 0.0f, wz);

                var epz = zoneGo.AddComponent<EditablePlotZone>();
                epz.plotId = plotId;
                epz.unlockDay = day;
                epz.displayName = displayName;
                epz.footprintSize = new Vector2(w, d);
                epz.cashCost = cash;
                epz.buildDurationSeconds = buildSec;
                epz.defaultUnlocked = defUnlocked;
                epz.isLongTermTeaser = isTeaser;
                epz.prereqPlotId = prereq;
                epz.unlockNote = note;
                epz.stage = defUnlocked ? PlotUnlockStage.Completed : PlotUnlockStage.Wilderness;

                // Parse compound material requirements
                epz.materialCosts.Clear();
                if (!string.IsNullOrEmpty(matSpec))
                {
                    foreach (string part in matSpec.Split(';'))
                    {
                        string[] kv = part.Split(':');
                        if (kv.Length == 2 && RanchV10Rules.TryParseResource(kv[0], out var res) && int.TryParse(kv[1], out int amt) && amt > 0)
                            epz.materialCosts.Add(new PlotMaterialRequirement { resource = res, required = amt });
                    }
                }

                // Spawn compact Low-Poly boundObstacles (2-6 per unbuilt plot, zero colliders, Instancing ON)
                if (!defUnlocked && !string.Equals(obsSpec, "none", StringComparison.OrdinalIgnoreCase))
                {
                    var obsGroup = new GameObject("BoundObstacles").transform;
                    obsGroup.SetParent(zoneGo.transform, false);
                    int obsIdx = 0;
                    foreach (string token in obsSpec.Split(';'))
                    {
                        string[] kv = token.Split(':');
                        if (kv.Length != 2) continue;
                        string kind = kv[0].Trim().ToLowerInvariant();
                        if (!int.TryParse(kv[1].Trim(), out int rawCnt) || rawCnt <= 0) continue;
                        // Keep 2..3 crisp visual obstacles per type -> snappy UX + lean WebGL Tris!
                        int count = Mathf.Clamp(Mathf.CeilToInt(rawCnt * 0.35f), 2, 3);
                        GameObject src = (kind == "rock" || kind == "boulder") ? pfRock
                            : (kind == "stump" && tpTrunk != null ? tpTrunk : pfBush);
                        if (src == null) continue;

                        for (int k = 0; k < count; k++)
                        {
                            float angle = (obsIdx * 137.5f + i * 29f) * Mathf.Deg2Rad;
                            float rx = Mathf.Min(w * 0.34f, 2.8f);
                            float rz = Mathf.Min(d * 0.34f, 2.4f);
                            float rad = 0.42f + 0.55f * (float)rng.NextDouble();
                            Vector3 lpos = new Vector3(Mathf.Cos(angle) * rx * rad, 0.0f, Mathf.Sin(angle) * rz * rad);
                            // Keep bridge obstacles positioned squarely on south bank approach so player can reach them!
                            if (plotId == "plot_bridge_left" || plotId == "plot_bridge_right")
                                lpos = new Vector3((k - 1) * 1.15f + (kind == "rock" ? -0.35f : 0.35f), 0f, -3.4f - (kind == "rock" ? 0.5f : 1.1f));

                            var ob = (GameObject)PrefabUtility.InstantiatePrefab(src, obsGroup);
                            ob.name = $"Obs_{char.ToUpper(kind[0])}{kind.Substring(1)}_{obsIdx++:00}";
                            ob.transform.localPosition = lpos;
                            ob.transform.localRotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                            float scVal = kind == "boulder" ? 1.35f : (kind == "stump" ? 0.85f : 0.92f);
                            ob.transform.localScale = Vector3.one * scVal;
                            StripColliders(ob);
                            SetShadowsOff(ob);
                            epz.boundObstacles.Add(ob);
                        }
                    }
                }

                // Stage 2: White Hollow Pay Ring Anchor (placed at south approach edge of bridges so player can stand inside!)
                if (!defUnlocked && pfPadRing != null)
                {
                    var ring = (GameObject)PrefabUtility.InstantiatePrefab(pfPadRing, zoneGo.transform);
                    ring.name = "PayRingAnchor";
                    Vector3 ringOffset = (plotId == "plot_bridge_left" || plotId == "plot_bridge_right")
                        ? new Vector3(0f, 0.03f, -3.7f)
                        : new Vector3(0f, 0.03f, -Mathf.Min(d * 0.32f, 2.2f));
                    ring.transform.localPosition = ringOffset;
                    ring.transform.localRotation = Quaternion.identity;
                    ring.transform.localScale = Vector3.one * 1.05f;
                    SetShadowsOff(ring);
                    ring.SetActive(false);
                    epz.payRingAnchor = ring.transform;
                }

                // Stage 3: Reusable Low-Poly Wooden Construction Scaffold
                if (!defUnlocked && pfScaffold != null)
                {
                    var scaf = (GameObject)PrefabUtility.InstantiatePrefab(pfScaffold, zoneGo.transform);
                    scaf.name = "BuildScaffoldVisual";
                    scaf.transform.localPosition = Vector3.zero;
                    scaf.transform.localRotation = Quaternion.identity;
                    float sx = Mathf.Clamp(w / 5.5f, 0.78f, 1.55f);
                    float sz = Mathf.Clamp(d / 4.8f, 0.78f, 1.45f);
                    scaf.transform.localScale = new Vector3(sx, 1.0f, sz);
                    SetShadowsOff(scaf);
                    scaf.SetActive(false);
                    epz.scaffoldVisual = scaf;
                }

                // Wire completedTargets & bridgeBlockCollider
                WirePlotCompletedTargets(epz, namedLandmarks, namedPalletsAndPads,
                    goSawmill, goCanteen, goBlacksmith, goBakery, goBridgeLeft, goBridgeRight, goLoom, goCheese, goRedBarn,
                    bridgeBlockLeft, bridgeBlockRight);

                created++;
            }

            sb.AppendLine($"[PLOTZONES] Wired {created} EditablePlotZone nodes (Total Cash = {totalCashG:N0} G) under 17_V10_BindingNodes/PlotZones.");
        }

        private static void WirePlotCompletedTargets(
            EditablePlotZone epz,
            Dictionary<string, GameObject> land,
            Dictionary<string, GameObject> palPad,
            GameObject goSawmill, GameObject goCanteen, GameObject goBlacksmith, GameObject goBakery,
            GameObject goBridgeLeft, GameObject goBridgeRight, GameObject goLoom, GameObject goCheese, GameObject goRedBarn,
            GameObject bridgeBlockLeft, GameObject bridgeBlockRight)
        {
            void Add(GameObject go) { if (go != null && !epz.completedTargets.Contains(go)) epz.completedTargets.Add(go); }
            GameObject GetL(string k) => land.TryGetValue(k, out var g) ? g : null;
            GameObject GetP(string k) => palPad.TryGetValue(k, out var g) ? g : null;

            switch (epz.plotId)
            {
                case "plot_sawmill":
                    Add(goSawmill);
                    Add(FindAny("Slot_Pallet_Plank")?.gameObject);
                    Add(FindAny("Pad_Machine_Sawmill")?.gameObject);
                    break;
                case "plot_canteen_lv1":
                    Add(goCanteen);
                    Add(FindAny("Pad_Canteen")?.gameObject);
                    break;
                case "plot_blacksmith_food":
                    Add(goBlacksmith);
                    Add(goBakery);
                    Add(FindAny("Pad_Blacksmith")?.gameObject);
                    Add(FindAny("Pad_Machine_Bakery")?.gameObject);
                    break;
                case "plot_quarry_clay":
                    Add(GetP("Quarry"));
                    break;
                case "plot_kiln_smelter":
                    Add(GetL("BrickKiln"));
                    Add(GetL("IronSmelter"));
                    Add(GetP("RedBrick"));
                    Add(GetP("IronIngot"));
                    Add(GetP("Pad_Machine_Kiln"));
                    Add(GetP("Pad_Machine_Smelter"));
                    break;
                case "plot_bridge_left":
                    Add(goBridgeLeft);
                    epz.bridgeBlockCollider = bridgeBlockLeft;
                    break;
                case "plot_fishing_cart":
                    Add(GetL("FishingDock"));
                    Add(GetL("CargoCart"));
                    Add(GetP("Pad_FishingDock"));
                    Add(GetP("Pad_CargoCart"));
                    break;
                case "plot_north_west_pasture":
                    Add(goLoom);
                    Add(FindAny("Pad_Machine_Loom")?.gameObject);
                    break;
                case "plot_red_barn":
                    Add(goRedBarn);
                    Add(FindAny("Slot_Pallet_Barn")?.gameObject);
                    break;
                case "plot_hardwood_bamboo":
                    Add(GetP("Hardwood"));
                    break;
                case "plot_bridge_right":
                    Add(goBridgeRight);
                    epz.bridgeBlockCollider = bridgeBlockRight;
                    break;
                case "plot_north_east_pasture":
                    Add(goCheese);
                    Add(FindAny("Pad_Machine_Cheese")?.gameObject);
                    break;
                case "plot_reed_rope":
                    Add(GetL("RopeWorkshop"));
                    Add(GetP("Rope"));
                    Add(GetP("Pad_Machine_Rope"));
                    break;
                case "plot_boat_pier":
                    Add(GetL("Hub_BoatPier"));
                    Add(GetP("Pad_Hub_BoatSupply"));
                    break;
                case "plot_jam_oil_mill":
                    Add(GetL("JamOilMill"));
                    Add(GetP("BerryJam"));
                    Add(GetP("Pad_Machine_JamOil"));
                    break;
                case "plot_train_station":
                    Add(GetL("Hub_NorthTrainStation"));
                    Add(GetP("Pad_Hub_TrainCoal"));
                    break;
                case "plot_subway_station":
                    Add(GetL("Hub_SubwayStation"));
                    Add(GetP("Pad_Hub_Subway"));
                    break;
            }
        }

        // -------------------------------------------------------------------
        // Helpers & WebGL Budget Audit
        // -------------------------------------------------------------------
        private static GameObject SpawnV103Prefab(
            Dictionary<string, GameObject> map, string key, Transform parent, string name,
            Vector3 pos, float yaw, float scale, bool addCollider)
        {
            if (!map.TryGetValue(key, out var pf) || pf == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            if (addCollider)
            {
                Bounds b = MeasureRawBounds(go.transform);
                var bc = go.AddComponent<BoxCollider>();
                bc.center = go.transform.InverseTransformPoint(b.center);
                bc.size = new Vector3(
                    Mathf.Max(0.8f, b.size.x / Mathf.Max(0.1f, scale) * 0.85f),
                    Mathf.Max(0.8f, b.size.y / Mathf.Max(0.1f, scale)),
                    Mathf.Max(0.8f, b.size.z / Mathf.Max(0.1f, scale) * 0.85f));
            }
            return go;
        }

        private static int SpawnGatherGroup(Transform parent, string prefix, GameObject prefab, float targetHeight, Vector3[] coords)
        {
            if (prefab == null) return 0;
            for (int i = 0; i < coords.Length; i++)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                inst.name = $"{prefix}_{i + 1}";
                inst.transform.position = coords[i];
                inst.transform.rotation = Quaternion.Euler(0f, (i * 73f + coords[i].x * 11f) % 360f, 0f);
                NormalizeHeight(inst, targetHeight);
                StripColliders(inst);
                SetShadowsOff(inst);
            }
            return coords.Length;
        }

        private static void SpawnOuterPine(Transform parent, string name, GameObject prefab, Vector3 pos, System.Random rng, float minS, float maxS)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = name;
            inst.transform.position = pos;
            inst.transform.rotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
            float s = (float)(minS + rng.NextDouble() * (maxS - minS));
            inst.transform.localScale = new Vector3(s, s * (float)(0.90 + rng.NextDouble() * 0.24), s);
            MakeDecorativeStatic(inst);
        }

        private static void MakeDecorativeStatic(GameObject go)
        {
            StripColliders(go);
            SetShadowsOff(go);
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
        }

        private static void StripColliders(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(c);
        }

        private static void SetShadowsOff(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = true;
            }
        }

        private static void NormalizeHeight(GameObject go, float targetHeight)
        {
            Bounds b = MeasureRawBounds(go.transform);
            if (b.size.y > 0.05f)
            {
                float mult = targetHeight / b.size.y;
                go.transform.localScale *= mult;
                Bounds after = MeasureRawBounds(go.transform);
                float lift = go.transform.position.y - after.min.y;
                if (Mathf.Abs(lift) > 0.02f && Mathf.Abs(lift) < 5f)
                    go.transform.position += Vector3.up * lift;
            }
        }

        private static Bounds MeasureRawBounds(Transform root)
        {
            bool found = false;
            Bounds b = new Bounds(root.position, Vector3.one);
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!found) { b = r.bounds; found = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        private static void DestroyChildIfExists(Transform parent, string name)
        {
            if (parent == null) return;
            Transform ch = parent.Find(name);
            if (ch != null) UnityEngine.Object.DestroyImmediate(ch.gameObject);
        }

        private static Transform FindAny(string name)
        {
            foreach (var t in UnityEngine.Object.FindObjectsOfType<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        private static void SetPropFloat(SerializedObject so, string prop, float val)
        {
            var p = so.FindProperty(prop);
            if (p != null) p.floatValue = val;
        }

        private static void CleanupLegacyZonesAndOptimizeBatching(
            Transform worldRoot, Transform bindingRoot, Dictionary<string, GameObject> v103Prefabs, StringBuilder sb)
        {
            // 1) Disable stray legacy V9 EditableItemZone / SquareZone overlays outside 17_V10_BindingNodes
            int hiddenLegacyZones = 0;
            foreach (var ez in UnityEngine.Object.FindObjectsOfType<EditableItemZone>(true))
            {
                if (ez == null) continue;
                if (!ez.transform.IsChildOf(bindingRoot))
                {
                    ez.gameObject.SetActive(false);
                    hiddenLegacyZones++;
                }
            }

            // 2) Naturally frame West Waterfall Gorge (-46, +11.2) & East Harbor Headlands (+46.5, +2.4) with rocks & pines (ZERO clipped river edges!)
            Transform perimRoot = FindAny("Perimeter_Forest_And_Decor");
            Transform bufRoot = perimRoot != null ? perimRoot.Find("V103_OuterValleyBuffer_96m") : null;
            GameObject pfPine = AssetDatabase.LoadAssetAtPath<GameObject>(PfPinePath);
            GameObject pfRock = AssetDatabase.LoadAssetAtPath<GameObject>(PfRockPath);
            if (bufRoot != null && pfPine != null && pfRock != null)
            {
                var rng = new System.Random(202699);
                Vector3[] westGorgePines = {
                    new Vector3(-46.5f, 0.8f, 15.2f), new Vector3(-47.2f, 1.4f, 11.4f),
                    new Vector3(-46.2f, 0.6f,  7.4f), new Vector3(-44.0f, 0.5f, 16.0f),
                    new Vector3(-43.8f, 0.4f,  6.2f)
                };
                for (int i = 0; i < westGorgePines.Length; i++)
                    SpawnOuterPine(bufRoot, $"WestGorgePine_{i}", pfPine, westGorgePines[i], rng, 1.35f, 1.85f);

                Vector3[] eastHeadlandPines = {
                    new Vector3(45.8f, 0f,  8.2f), new Vector3(46.5f, 0f, -3.6f),
                    new Vector3(43.2f, 0f,  8.6f), new Vector3(43.5f, 0f, -4.2f)
                };
                for (int i = 0; i < eastHeadlandPines.Length; i++)
                    SpawnOuterPine(bufRoot, $"EastHeadlandPine_{i}", pfPine, eastHeadlandPines[i], rng, 1.25f, 1.70f);

                // Rocky boulders hugging West Waterfall source & East Harbor capes
                Vector3[] cliffRocks = {
                    new Vector3(-46.8f, 1.8f, 11.4f), new Vector3(-45.2f, 0.9f, 14.5f), new Vector3(-45.0f, 0.7f, 8.2f),
                    new Vector3( 46.2f, 0.0f,  6.5f), new Vector3( 46.0f, 0.0f, -2.0f)
                };
                for (int i = 0; i < cliffRocks.Length; i++)
                {
                    var rk = (GameObject)PrefabUtility.InstantiatePrefab(pfRock, bufRoot);
                    rk.name = $"RiverEndBoulder_{i}";
                    rk.transform.position = cliffRocks[i];
                    rk.transform.rotation = Quaternion.Euler(0f, i * 67f, 0f);
                    rk.transform.localScale = Vector3.one * (i < 3 ? 2.4f : 2.1f);
                    MakeDecorativeStatic(rk);
                }
            }

            // 3) Trim unnecessary shadow casters on fences/crops/bushes/rocks/pads/pallets + enable GPU Instancing on all materials!
            int trimmedShadows = 0;
            int instancedMats = 0;
            var touchedMats = new HashSet<Material>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(true))
            {
                if (r == null) continue;
                foreach (var m in r.sharedMaterials)
                {
                    if (m != null && touchedMats.Add(m) && !m.enableInstancing)
                    {
                        m.enableInstancing = true;
                        EditorUtility.SetDirty(m);
                        instancedMats++;
                    }
                }
                if (r.shadowCastingMode == ShadowCastingMode.Off) continue;
                string path = GetHierarchyPath(r.transform);
                bool keepShadow = path.Contains("10_Player_DualForm")
                    || path.Contains("Shop_Pavilion")
                    || path.Contains("StaffCanteen_Root")
                    || path.Contains("BigBarn_Warehouse")
                    || path.Contains("NE_Stage2_Windmill")
                    || path.Contains("Bridge_Left")
                    || path.Contains("Bridge_Right")
                    || path.Contains("TrainStation_Building")
                    || path.Contains("Train_Animated")
                    || path.Contains("V103_BrickKiln")
                    || path.Contains("V103_IronSmelter")
                    || path.Contains("V103_JamOilMill")
                    || path.Contains("V103_CargoCart")
                    || path.Contains("Hub_SubwayStation")
                    || path.Contains("ChickenCoop_1");
                if (!keepShadow)
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    trimmedShadows++;
                }
            }

            sb.AppendLine($"[OPTIMIZE] Hid {hiddenLegacyZones} stray legacy SquareZones | Framed West/East creek ends | Trimmed {trimmedShadows} minor shadow casters | Enabled GPU Instancing on {instancedMats} materials.");
        }

        private static string GetHierarchyPath(Transform t)
        {
            var sb = new StringBuilder(t.name);
            while (t.parent != null)
            {
                t = t.parent;
                sb.Insert(0, '/');
                sb.Insert(0, t.name);
            }
            return sb.ToString();
        }

        private static void AuditSceneBudget(StringBuilder sb)
        {
            int activeTris = 0;
            int totalSceneTris = 0;
            int shadowCasters = 0;
            var uniqueMats = new HashSet<Material>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>();
                int tris = (mf != null && mf.sharedMesh != null) ? mf.sharedMesh.triangles.Length / 3 : 0;
                totalSceneTris += tris;
                if (!r.gameObject.activeInHierarchy || !r.enabled) continue;
                activeTris += tris;
                if (r.shadowCastingMode != ShadowCastingMode.Off) shadowCasters++;
                foreach (var m in r.sharedMaterials) if (m != null) uniqueMats.Add(m);
            }
            var zones = UnityEngine.Object.FindObjectsOfType<EditablePlotZone>(true);
            sb.AppendLine($"[AUDIT] ActiveTris={activeTris:N0} (Budget <= 100,000) | AllSceneTris={totalSceneTris:N0} | UniqueActiveMaterials={uniqueMats.Count} (Budget <= 50) | ShadowCasters={shadowCasters} | EditablePlotZones={zones.Length}");
        }
    }
}
#endif
