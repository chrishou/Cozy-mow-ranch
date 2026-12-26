#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyMowRanch.Editor
{
    /// <summary>
    /// Batch-mode only in-place incremental updater for Stage 1 Batch 1/2/3 Meshy assets.
    /// Zero [MenuItem], zero scene rebuild, zero Edit-Mode static batching, never touches F02 or mowers.
    /// </summary>
    public static class Stage1Batch23InPlaceUpdater
    {
        private const string ScenePath = "Assets/_Game/Scenes/Stage1_Ranch.scene";
        private const string ModelsDir = "Assets/_Game/Art/Models/Stage1";
        private const string MaterialsDir = "Assets/_Game/Art/Materials/Stage1";
        private const string PrefabsDir = "Assets/_Game/Prefabs/Stage1";
        private const string NpcPrefabsDir = "Assets/_Game/Art/Models/Meshy/Prefabs";
        private const string BaseCharRig = "Assets/_Game/Art/Models/Meshy/01_BaseCharacter/01_BaseCharacter_Rigged.fbx";
        private const string BaseCharAlbedo = "Assets/_Game/Art/Models/Meshy/01_BaseCharacter/01_BaseCharacter_Textured_Albedo.png";
        private const string FootCtrlPath = "Assets/_Game/Art/Models/Meshy/01_BaseCharacter/AC_PlayerFoot.controller";

        private struct Spec
        {
            public string Id;
            public int TexSize;
            public float Outline;
            public bool CastShadows;
            public bool EnableInstancing;
        }

        private static readonly Spec[] BatchSpecs =
        {
            // Batch 2 — 3 remaining G01 hats
            new Spec { Id = "G01_Hat_Straw",      TexSize = 256, Outline = 0.008f, CastShadows = false, EnableInstancing = true },
            new Spec { Id = "G01_Hat_Vet",        TexSize = 256, Outline = 0.008f, CastShadows = false, EnableInstancing = true },
            new Spec { Id = "G01_Hat_Security",   TexSize = 256, Outline = 0.008f, CastShadows = false, EnableInstancing = true },
            // Batch 2 — 3 modular door leaves
            new Spec { Id = "Door_FenceGateLeaf", TexSize = 256, Outline = 0.000f, CastShadows = false, EnableInstancing = true },
            new Spec { Id = "Door_ShopBackLeaf",  TexSize = 256, Outline = 0.000f, CastShadows = false, EnableInstancing = true },
            new Spec { Id = "Door_GarageLeaf",    TexSize = 256, Outline = 0.000f, CastShadows = false, EnableInstancing = true },
            // Batch 2 — H04 handheld props
            new Spec { Id = "H04_Prop_Syringe",   TexSize = 256, Outline = 0.008f, CastShadows = false, EnableInstancing = true },
            new Spec { Id = "H04_Prop_Megaphone", TexSize = 256, Outline = 0.008f, CastShadows = false, EnableInstancing = true },
            new Spec { Id = "H04_Prop_Broom",     TexSize = 256, Outline = 0.008f, CastShadows = false, EnableInstancing = true },
            // Batch 2 — H03 / H02 welfare event props
            new Spec { Id = "H03_ShopTrash",      TexSize = 256, Outline = 0.000f, CastShadows = false, EnableInstancing = true },
            new Spec { Id = "H03_AnimalPoop",     TexSize = 256, Outline = 0.000f, CastShadows = false, EnableInstancing = true },
            new Spec { Id = "H02_BlueDiamond",    TexSize = 256, Outline = 0.000f, CastShadows = false, EnableInstancing = true },
            // Batch 3 — Street / Milestone / Vehicle props
            new Spec { Id = "A08_FlowerBed",      TexSize = 512, Outline = 0.000f, CastShadows = false, EnableInstancing = true },
            new Spec { Id = "A08_WoodBench",      TexSize = 256, Outline = 0.000f, CastShadows = false, EnableInstancing = true },
            new Spec { Id = "E09_BuntingFlags",   TexSize = 256, Outline = 0.000f, CastShadows = false, EnableInstancing = true },
            new Spec { Id = "E09_WeatherVane",    TexSize = 256, Outline = 0.000f, CastShadows = false, EnableInstancing = true },
            new Spec { Id = "F05_CarSedan",       TexSize = 512, Outline = 0.000f, CastShadows = false, EnableInstancing = true },
        };

        public static void ApplyAllInPlace()
        {
            var log = new StringBuilder();
            log.AppendLine("=== Stage1Batch23InPlaceUpdater ===");
            Directory.CreateDirectory(MaterialsDir);
            Directory.CreateDirectory(PrefabsDir);
            Directory.CreateDirectory(NpcPrefabsDir);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 1. Configure textures, FBXs, materials & build normalized Stage1 Prefabs
            var prefabs = new Dictionary<string, GameObject>();
            var mats = new Dictionary<string, Material>();
            foreach (var sp in BatchSpecs)
            {
                string fbxPath = $"{ModelsDir}/{sp.Id}.fbx";
                string albedoPath = $"{ModelsDir}/{sp.Id}_Albedo.png";
                if (!File.Exists(fbxPath) || !File.Exists(albedoPath))
                {
                    log.AppendLine($"[SKIP] Missing {sp.Id}");
                    continue;
                }
                ConfigureAlbedoTexture(albedoPath, sp.TexSize);
                ConfigureFbx(fbxPath);
                Material mat = CreateOrUpdateToonMat($"Mat_Stage1_{sp.Id}", albedoPath, sp.Outline, sp.EnableInstancing);
                mats[sp.Id] = mat;
                GameObject pf = BuildStage1Prefab(sp, fbxPath, mat, out int tris);
                prefabs[sp.Id] = pf;
                log.AppendLine($"[PREFAB] {sp.Id} -> {AssetDatabase.GetAssetPath(pf)} ({tris} tris, {sp.TexSize}px ASTC 6x6)");
            }

            // 1b. IRON LAW 8: Ensure A11 & B09 prefabs use untouched native FBXs (remove obsolete *_Decimated.asset)
            string[] decAssets = {
                "Assets/_Game/Art/Models/Stage1/Meshes/A11_ConicalHaystack_Decimated.asset",
                "Assets/_Game/Art/Models/Stage1/Meshes/B09_WaterTrough_Decimated.asset",
            };
            foreach (var da in decAssets)
            {
                if (File.Exists(da))
                {
                    AssetDatabase.DeleteAsset(da);
                    log.AppendLine($"[IRON_LAW_8] Deleted Unity-decimated asset: {da}");
                }
            }
            RebuildNativeStage1Prefab("A11_ConicalHaystack", new Vector3(1.8f, 2.0f, 1.8f), 180f, 0f, false, log);
            var b09Pf = RebuildNativeStage1Prefab("B09_WaterTrough", new Vector3(1.2f, 0.55f, 0.8f), 180f, 0f, false, log);
            if (b09Pf != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(b09Pf);
                inst.transform.localScale = Vector3.one * 0.65f;
                PrefabUtility.SaveAsPrefabAsset(inst, $"{PrefabsDir}/PF_B09_WaterTrough_Chicken065.prefab");
                UnityEngine.Object.DestroyImmediate(inst);
                log.AppendLine("[IRON_LAW_8] Rebuilt PF_B09_WaterTrough_Chicken065 from native FBX");
            }

            // Ensure Batch 1 hats & A10 tree mats/prefabs are loaded (REBUILD from lossless FBX!)
            string[] b1Ids = { "G01_Hat_Cashier", "G01_Hat_Chicken", "G01_Hat_Cow", "G01_Hat_Mechanic", "G01_Hat_Sheep", "A10_AppleTree" };
            foreach (var id in b1Ids)
            {
                string fbxPath = $"{ModelsDir}/{id}.fbx";
                string albedoPath = $"{ModelsDir}/{id}_Albedo.png";
                int texSz = id == "A10_AppleTree" ? 512 : 256;
                float outl = id.StartsWith("G01_") ? 0.008f : 0f;
                if (File.Exists(fbxPath) && File.Exists(albedoPath))
                {
                    ConfigureAlbedoTexture(albedoPath, texSz);
                    ConfigureFbx(fbxPath);
                    var mt = CreateOrUpdateToonMat($"Mat_Stage1_{id}", albedoPath, outl, true);
                    mats[id] = mt;
                    var spB1 = new Spec { Id = id, TexSize = texSz, Outline = outl, CastShadows = (id == "A10_AppleTree"), EnableInstancing = true };
                    var pf = BuildStage1Prefab(spB1, fbxPath, mt, out int b1Tris);
                    prefabs[id] = pf;
                    log.AppendLine($"[PREFAB_LOSSLESS] {id} -> {AssetDatabase.GetAssetPath(pf)} ({b1Tris} tris, native Meshy)");
                }
            }

            // 2. Update Worker/Vet/Security helper prefabs in-place with new Meshy hats
            SwapHatInNpcPrefab($"{NpcPrefabsDir}/PF_Meshy_Helper_Worker.prefab", $"{ModelsDir}/G01_Hat_Straw.fbx", mats["G01_Hat_Straw"], log);
            SwapHatInNpcPrefab($"{NpcPrefabsDir}/PF_Meshy_Helper_Vet.prefab", $"{ModelsDir}/G01_Hat_Vet.fbx", mats["G01_Hat_Vet"], log);
            SwapHatInNpcPrefab($"{NpcPrefabsDir}/PF_Meshy_Helper_Security.prefab", $"{ModelsDir}/G01_Hat_Security.fbx", mats["G01_Hat_Security"], log);

            // Ensure 5 Batch-1 occupational helper prefabs exist
            var matBlobShadow = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/Stage1/Mat_S1_BlobShadow.mat")
                             ?? FindMatByName("BlobShadow");
            var helperCashier = EnsureHelperNpcPrefab("PF_Meshy_Helper_Cashier", "Mat_Meshy_Helper_Cashier", new Color(0.95f, 0.90f, 0.84f), $"{ModelsDir}/G01_Hat_Cashier.fbx", mats.ContainsKey("G01_Hat_Cashier") ? mats["G01_Hat_Cashier"] : null, matBlobShadow, log);
            var helperChicken = EnsureHelperNpcPrefab("PF_Meshy_Helper_Chicken", "Mat_Meshy_Helper_Chicken", new Color(1.00f, 0.96f, 0.82f), $"{ModelsDir}/G01_Hat_Chicken.fbx", mats.ContainsKey("G01_Hat_Chicken") ? mats["G01_Hat_Chicken"] : null, matBlobShadow, log);
            var helperSheep   = EnsureHelperNpcPrefab("PF_Meshy_Helper_Sheep",   "Mat_Meshy_Helper_Sheep",   new Color(0.92f, 0.96f, 1.00f), $"{ModelsDir}/G01_Hat_Sheep.fbx",   mats.ContainsKey("G01_Hat_Sheep")   ? mats["G01_Hat_Sheep"]   : null, matBlobShadow, log);
            var helperCow     = EnsureHelperNpcPrefab("PF_Meshy_Helper_Cow",     "Mat_Meshy_Helper_Cow",     new Color(0.96f, 0.93f, 0.90f), $"{ModelsDir}/G01_Hat_Cow.fbx",     mats.ContainsKey("G01_Hat_Cow")     ? mats["G01_Hat_Cow"]     : null, matBlobShadow, log);
            var helperMech    = EnsureHelperNpcPrefab("PF_Meshy_Helper_Mechanic","Mat_Meshy_Helper_Mechanic",new Color(0.88f, 0.93f, 0.98f), $"{ModelsDir}/G01_Hat_Mechanic.fbx",mats.ContainsKey("G01_Hat_Mechanic")? mats["G01_Hat_Mechanic"]: null, matBlobShadow, log);

            // 3. Open Stage1_Ranch.scene strictly for in-place incremental mounting
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // 3a. Update RanchSceneBindings prefab references
            var bindings = UnityEngine.Object.FindObjectOfType<RanchSceneBindings>(true);
            if (bindings != null)
            {
                if (helperCashier != null) bindings.prefabHelperCashier = helperCashier;
                if (helperChicken != null) bindings.prefabHelperChicken = helperChicken;
                if (helperSheep   != null) bindings.prefabHelperSheep   = helperSheep;
                if (helperCow     != null) bindings.prefabHelperCow     = helperCow;
                if (helperMech    != null) bindings.prefabHelperMechanic= helperMech;
                if (prefabs.ContainsKey("A10_AppleTree"))      bindings.prefabAppleTree = prefabs["A10_AppleTree"];
                if (prefabs.ContainsKey("H04_Prop_Syringe"))   bindings.prefabSyringe   = prefabs["H04_Prop_Syringe"];
                if (prefabs.ContainsKey("H04_Prop_Megaphone")) bindings.prefabMegaphone = prefabs["H04_Prop_Megaphone"];
                if (prefabs.ContainsKey("H04_Prop_Broom"))     bindings.prefabBroom     = prefabs["H04_Prop_Broom"];
                if (prefabs.ContainsKey("H03_ShopTrash"))      bindings.prefabTrash     = prefabs["H03_ShopTrash"];
                if (prefabs.ContainsKey("H03_AnimalPoop"))     bindings.prefabPoop      = prefabs["H03_AnimalPoop"];
                if (prefabs.ContainsKey("H02_BlueDiamond"))    bindings.prefabDiamond   = prefabs["H02_BlueDiamond"];
                if (prefabs.ContainsKey("F05_CarSedan"))       bindings.prefabJeep      = prefabs["F05_CarSedan"];
                EditorUtility.SetDirty(bindings);
                log.AppendLine("[BINDINGS] Updated RanchSceneBindings (8/8 hats, A10, H04 x3, H03 x2, H02, F05_CarSedan)");
            }

            // 3b. Swap player foot & mower driver straw hat in-place
            int playerHatSwaps = 0;
            var playerTargets = new List<Transform>();
            foreach (var tr in UnityEngine.Object.FindObjectsOfType<Transform>(true))
                if (tr != null && (tr.name == "PlayerFootVisual" || tr.name == "MowerDriver_Meshy01"))
                    playerTargets.Add(tr);
            foreach (var tr in playerTargets)
            {
                if (tr != null && ReplaceHatInsideHierarchy(tr, $"{ModelsDir}/G01_Hat_Straw.fbx", mats["G01_Hat_Straw"]))
                    playerHatSwaps++;
            }
            log.AppendLine($"[PLAYER_HAT] Replaced {playerHatSwaps} straw hat(s) on player visuals with G01_Hat_Straw");

            // 3c. Swap all 13 InteractiveSwingDoor Pivot_Door_L/R panels in-place with strict hinge-edge pinning & identity reset
            int doorLeafSwaps = 0;
            var doorTargets = new List<(Transform tr, string leafId)>();
            foreach (var tr in UnityEngine.Object.FindObjectsOfType<Transform>(true))
            {
                if (tr == null) continue;
                string leafId = null;
                if (tr.name == "Door_ShopNorthBack") leafId = "Door_ShopBackLeaf";
                else if (tr.name == "Door_TractorGarage") leafId = "Door_GarageLeaf";
                else if (tr.name.StartsWith("SouthGate_LV") || tr.name == "MeadowNorthDoubleGate" || tr.name == "NorthStoneGate")
                    leafId = "Door_FenceGateLeaf";
                if (leafId != null && prefabs.ContainsKey(leafId))
                    doorTargets.Add((tr, leafId));
            }
            foreach (var dt in doorTargets)
            {
                if (dt.tr == null) continue;
                var pivL = dt.tr.Find("Pivot_Door_L");
                var pivR = dt.tr.Find("Pivot_Door_R");
                if (pivL != null && ReplaceDoorLeafChildren(pivL, $"{ModelsDir}/{dt.leafId}.fbx", mats[dt.leafId], isRight: false, dt.tr.name, log)) doorLeafSwaps++;
                if (pivR != null && ReplaceDoorLeafChildren(pivR, $"{ModelsDir}/{dt.leafId}.fbx", mats[dt.leafId], isRight: true, dt.tr.name, log)) doorLeafSwaps++;
            }
            log.AppendLine($"[DOORS] Replaced {doorLeafSwaps} hinged door leaf panel(s) across all InteractiveSwingDoor gates (strict hinge-edge pinned)");

            // 3d. Replace ShopPlanter_0..2 -> A08_FlowerBed and ShopBench_0..1 -> A08_WoodBench in-place
            int streetSwaps = 0;
            var allTrs = UnityEngine.Object.FindObjectsOfType<Transform>(true);
            var toReplaceStreet = new List<(Transform target, string id, float yaw)>();
            foreach (var tr in allTrs)
            {
                if (tr == null) continue;
                if (tr.name.StartsWith("ShopPlanter_") && prefabs.ContainsKey("A08_FlowerBed"))
                    toReplaceStreet.Add((tr, "A08_FlowerBed", 0f));
                else if (tr.name.StartsWith("ShopBench_") && prefabs.ContainsKey("A08_WoodBench"))
                    toReplaceStreet.Add((tr, "A08_WoodBench", 0f));
            }
            foreach (var item in toReplaceStreet)
            {
                if (item.target == null) continue;
                ReplacePlaceholderWithPrefab(item.target, prefabs[item.id], item.yaw, keepExactWidth: true);
                streetSwaps++;
            }
            log.AppendLine($"[A08_STREET] Replaced {streetSwaps} street planter(s)/bench(es) in-place with Meshy A08 assets");

            // 3e. Upgrade NorthAppleTree_0..6 in-place with A10_AppleTree if still old non-Meshy mesh
            int treeSwaps = 0;
            if (prefabs.ContainsKey("A10_AppleTree"))
            {
                allTrs = UnityEngine.Object.FindObjectsOfType<Transform>(true);
                var oldTrees = new List<Transform>();
                foreach (var tr in allTrs)
                {
                    if (tr == null) continue;
                    if (tr.name.StartsWith("NorthAppleTree_") && tr.Find("A10_AppleTree_Visual") == null)
                    {
                        bool alreadyA10 = false;
                        foreach (var mf in tr.GetComponentsInChildren<MeshFilter>(true))
                            if (mf.sharedMesh != null && mf.sharedMesh.name.Contains("A10_AppleTree")) { alreadyA10 = true; break; }
                        if (!alreadyA10) oldTrees.Add(tr);
                    }
                }
                foreach (var tr in oldTrees)
                {
                    ReplacePlaceholderWithPrefab(tr, prefabs["A10_AppleTree"], UnityEngine.Random.Range(0f, 360f), keepExactWidth: false);
                    treeSwaps++;
                }
            }
            log.AppendLine($"[A10_TREES] Replaced {treeSwaps} NorthAppleTree placeholder(s) with PF_A10_AppleTree");

            // 3f. Mount E09_BuntingFlags & E09_WeatherVane cleanly without blocking roads/doors/pads
            var streetParent = GameObject.Find("08_Front_Street_Traffic")?.transform;
            if (streetParent != null && prefabs.ContainsKey("E09_BuntingFlags") && prefabs.ContainsKey("E09_WeatherVane"))
            {
                var oldE09 = streetParent.Find("E09_MilestoneDecor");
                if (oldE09 != null) UnityEngine.Object.DestroyImmediate(oldE09.gameObject);
                var e09Root = new GameObject("E09_MilestoneDecor").transform;
                e09Root.SetParent(streetParent, false);

                // Two festive bunting posts framing the south entrance plaza well outside walking lanes
                PlaceE09Decor(e09Root, "E09_Bunting_West", prefabs["E09_BuntingFlags"], new Vector3(-9.2f, 0.03f, -27.9f), 0f, 2.3f);
                PlaceE09Decor(e09Root, "E09_Bunting_East", prefabs["E09_BuntingFlags"], new Vector3( 2.2f, 0.03f, -27.9f), 0f, 2.3f);
                // Ranch weather vane beside the meadow north-east edge near barn
                PlaceE09Decor(e09Root, "E09_WeatherVane_Barn", prefabs["E09_WeatherVane"], new Vector3(9.4f, 0.03f, -5.8f), 180f, 2.2f);
                log.AppendLine("[E09_DECOR] Mounted E09_Bunting_West/East + E09_WeatherVane_Barn inside 08_Front_Street_Traffic");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            // 4. Refresh AssetDatabase cleanly
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string reportPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Docs", "Design", "Stage1_3D_Previews", "batch23_inplace_report.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
            File.WriteAllText(reportPath, log.ToString(), Encoding.UTF8);
            Debug.Log(log.ToString());
        }

        private static void ConfigureAlbedoTexture(string path, int maxSize)
        {
            var tImp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (tImp == null) return;
            tImp.sRGBTexture = true;
            tImp.mipmapEnabled = false;
            tImp.isReadable = false;
            tImp.wrapMode = TextureWrapMode.Clamp;
            tImp.maxTextureSize = maxSize;
            SetAstc(tImp, "WebGL", maxSize);
            SetAstc(tImp, "Android", maxSize);
            SetAstc(tImp, "iPhone", maxSize);
            tImp.SaveAndReimport();
        }

        private static void SetAstc(TextureImporter tImp, string platform, int maxSize)
        {
            var ps = tImp.GetPlatformTextureSettings(platform);
            ps.overridden = true;
            ps.maxTextureSize = maxSize;
            ps.format = TextureImporterFormat.ASTC_6x6;
            ps.compressionQuality = 50;
            tImp.SetPlatformTextureSettings(ps);
        }

        private static void ConfigureFbx(string path)
        {
            var mImp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (mImp == null) return;
            mImp.bakeAxisConversion = true;
            mImp.meshCompression = ModelImporterMeshCompression.Off;
            mImp.materialImportMode = ModelImporterMaterialImportMode.None;
            mImp.importAnimation = false;
            mImp.isReadable = false;
            mImp.SaveAndReimport();
        }

        private static Material CreateOrUpdateToonMat(string matName, string albedoPath, float outlineWidth, bool instancing)
        {
            string matPath = $"{MaterialsDir}/{matName}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader sh = Shader.Find("CozyMow/CozyLowPolyToon") ?? Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(sh) { name = matName };
                AssetDatabase.CreateAsset(mat, matPath);
                mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            }
            else if (mat.shader != sh)
            {
                mat.shader = sh;
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_ShadowColor")) mat.SetColor("_ShadowColor", new Color(0.620f, 0.651f, 0.784f, 1f));
            if (mat.HasProperty("_ShadowThreshold")) mat.SetFloat("_ShadowThreshold", 0.48f);
            if (mat.HasProperty("_ShadowSmoothness")) mat.SetFloat("_ShadowSmoothness", 0.16f);
            if (mat.HasProperty("_ContactAOStrength")) mat.SetFloat("_ContactAOStrength", 0.08f);
            if (mat.HasProperty("_ContactAOHeight")) mat.SetFloat("_ContactAOHeight", 0.25f);
            if (mat.HasProperty("_EnableRim")) mat.SetFloat("_EnableRim", 0f);
            mat.enableInstancing = instancing;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject BuildStage1Prefab(Spec sp, string fbxPath, Material mat, out int tris)
        {
            tris = 0;
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (src == null) return null;

            var root = new GameObject($"PF_{sp.Id}");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(src);
            model.name = "Model";
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = src.transform.localRotation;
            model.transform.localScale = Vector3.one;

            int layer = sp.Outline > 0f ? 9 : 0;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var arr = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                for (int i = 0; i < arr.Length; i++) arr[i] = mat;
                r.sharedMaterials = arr;
                r.shadowCastingMode = sp.CastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.receiveShadows = true;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                r.gameObject.layer = layer;
            }
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null) tris += mf.sharedMesh.triangles.Length / 3;

            string pPath = $"{PrefabsDir}/PF_{sp.Id}.prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(root, pPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static void SwapHatInNpcPrefab(string prefabPath, string hatFbxPath, Material hatMat, StringBuilder log)
        {
            if (!File.Exists(prefabPath)) { log.AppendLine($"[SKIP] NPC prefab missing: {prefabPath}"); return; }
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            bool ok = ReplaceHatInsideHierarchy(root.transform, hatFbxPath, hatMat);
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            log.AppendLine($"[NPC_HAT] {Path.GetFileName(prefabPath)} -> {Path.GetFileNameWithoutExtension(hatFbxPath)} (ok={ok})");
        }

        private static GameObject EnsureHelperNpcPrefab(string prefabName, string matName, Color tint, string hatFbxPath, Material hatMat, Material matBlobShadow, StringBuilder log)
        {
            string pPath = $"{NpcPrefabsDir}/{prefabName}.prefab";
            if (File.Exists(pPath))
            {
                var existing = AssetDatabase.LoadAssetAtPath<GameObject>(pPath);
                if (existing != null)
                {
                    if (hatMat != null && File.Exists(hatFbxPath))
                        SwapHatInNpcPrefab(pPath, hatFbxPath, hatMat, log);
                    return AssetDatabase.LoadAssetAtPath<GameObject>(pPath);
                }
            }

            var rig = AssetDatabase.LoadAssetAtPath<GameObject>(BaseCharRig);
            if (rig == null) { log.AppendLine($"[SKIP] Missing BaseChar rig for {prefabName}"); return null; }

            var bodyMat = CreateOrUpdateToonMat(matName, BaseCharAlbedo, 0.009f, true);
            if (bodyMat.HasProperty("_BaseColor")) bodyMat.SetColor("_BaseColor", tint);
            EditorUtility.SetDirty(bodyMat);

            var root = new GameObject(prefabName);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(rig);
            model.name = "Model";
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = rig.transform.localRotation;
            model.transform.localScale = Vector3.one;

            var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(FootCtrlPath);
            var anim = model.GetComponentInChildren<Animator>(true);
            if (anim != null && ctrl != null)
            {
                anim.runtimeAnimatorController = ctrl;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var arr = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                for (int i = 0; i < arr.Length; i++) arr[i] = bodyMat;
                r.sharedMaterials = arr;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = true;
                r.gameObject.layer = 9;
            }

            if (hatMat != null && File.Exists(hatFbxPath))
                ReplaceHatInsideHierarchy(model.transform, hatFbxPath, hatMat);

            if (matBlobShadow != null)
            {
                var sh = GameObject.CreatePrimitive(PrimitiveType.Quad);
                sh.name = "BlobShadow";
                UnityEngine.Object.DestroyImmediate(sh.GetComponent<Collider>());
                sh.transform.SetParent(root.transform, false);
                sh.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                sh.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                sh.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
                var sr = sh.GetComponent<MeshRenderer>();
                sr.sharedMaterial = matBlobShadow;
                sr.shadowCastingMode = ShadowCastingMode.Off;
                sr.receiveShadows = false;
            }

            root.AddComponent<CozyMeshyPlayerMotion>();
            var saved = PrefabUtility.SaveAsPrefabAsset(root, pPath);
            UnityEngine.Object.DestroyImmediate(root);
            log.AppendLine($"[NPC_NEW] Created {prefabName} with {Path.GetFileNameWithoutExtension(hatFbxPath)}");
            return saved;
        }

        private static bool ReplaceHatInsideHierarchy(Transform charRoot, string hatFbxPath, Material hatMat)
        {
            var head = FindDescendant(charRoot, "Head") ?? FindDescendant(charRoot, "head");
            var hatFbx = AssetDatabase.LoadAssetAtPath<GameObject>(hatFbxPath);
            if (head == null || hatFbx == null) return false;

            // Remove old OccupationalHat(s)
            var olds = new List<GameObject>();
            foreach (var tr in charRoot.GetComponentsInChildren<Transform>(true))
                if (tr.name.StartsWith("OccupationalHat")) olds.Add(tr.gameObject);
            foreach (var o in olds) UnityEngine.Object.DestroyImmediate(o);

            if (!TryGetBounds(charRoot, out Bounds charBounds, excludeNameContains: "BlobShadow")) return false;

            var hatGo = (GameObject)PrefabUtility.InstantiatePrefab(hatFbx);
            hatGo.name = "OccupationalHat";
            foreach (var c in hatGo.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
            foreach (var r in hatGo.GetComponentsInChildren<Renderer>(true))
            {
                var arr = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                for (int i = 0; i < arr.Length; i++) arr[i] = hatMat;
                r.sharedMaterials = arr;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = true;
                r.gameObject.layer = 9;
            }

            hatGo.transform.position = Vector3.zero;
            hatGo.transform.rotation = charRoot.rotation * hatFbx.transform.localRotation;
            hatGo.transform.localScale = Vector3.one;

            if (TryGetBounds(hatGo.transform, out Bounds hb, null))
            {
                float curHoriz = Mathf.Max(hb.size.x, hb.size.z);
                float targetW = charBounds.size.y * 0.48f;
                if (curHoriz > 0.0001f)
                    hatGo.transform.localScale = Vector3.one * (targetW / curHoriz);
                if (TryGetBounds(hatGo.transform, out hb, null))
                {
                    float targetMinY = charBounds.max.y - charBounds.size.y * 0.10f;
                    hatGo.transform.position += new Vector3(
                        charBounds.center.x - hb.center.x,
                        targetMinY - hb.min.y,
                        charBounds.center.z - hb.center.z);
                }
            }
            hatGo.transform.SetParent(head, true);
            return true;
        }

        private static GameObject RebuildNativeStage1Prefab(string id, Vector3 targetMeters, float yawDeg, float outline, bool castShadows, StringBuilder log)
        {
            string fbxPath = $"{ModelsDir}/{id}.fbx";
            string albedoPath = $"{ModelsDir}/{id}_Albedo.png";
            if (!File.Exists(fbxPath) || !File.Exists(albedoPath)) return null;
            ConfigureFbx(fbxPath);
            string matName = $"MAT_{id}";
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/{matName}.mat")
                   ?? CreateOrUpdateToonMat(matName, albedoPath, outline, true);

            var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            var root = new GameObject($"PF_{id}");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(src);
            model.name = "Model";
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localScale = Vector3.one;
            model.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f) * model.transform.localRotation;

            int tris = 0;
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null) tris += mf.sharedMesh.triangles.Length / 3;

            if (TryGetBounds(model.transform, out Bounds b, null) && b.size.x > 0.0001f && b.size.y > 0.0001f && b.size.z > 0.0001f)
            {
                float sx = targetMeters.x > 0f ? targetMeters.x / b.size.x : 0f;
                float sy = targetMeters.y > 0f ? targetMeters.y / b.size.y : 0f;
                float sz = targetMeters.z > 0f ? targetMeters.z / b.size.z : 0f;
                Vector3 sv = (sx > 0f && sy > 0f && sz > 0f) ? new Vector3(sx, sy, sz) : Vector3.one * (sy > 0f ? sy : (sz > 0f ? sz : sx));
                model.transform.localScale = Vector3.Scale(model.transform.localScale, sv);
                Physics.SyncTransforms();
                if (TryGetBounds(model.transform, out b, null))
                    model.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
            }

            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var arr = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                for (int i = 0; i < arr.Length; i++) arr[i] = mat;
                r.sharedMaterials = arr;
                r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.receiveShadows = true;
            }

            string pPath = $"{PrefabsDir}/PF_{id}.prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(root, pPath);
            UnityEngine.Object.DestroyImmediate(root);
            log.AppendLine($"[IRON_LAW_8] Rebuilt {pPath} from native FBX ({tris} tris)");
            return saved;
        }

        private static bool ReplaceDoorLeafChildren(Transform pivot, string leafFbxPath, Material leafMat, bool isRight, string doorName, StringBuilder log)
        {
            var leafFbx = AssetDatabase.LoadAssetAtPath<GameObject>(leafFbxPath);
            if (leafFbx == null) return false;

            // Ensure pivot itself is cleanly at closed rest rotation (0,0,0) and unit scale (1,1,1)
            pivot.localRotation = Quaternion.identity;
            pivot.localScale = Vector3.one;

            // Measure existing placeholder bounds in pivot-local space
            bool hasBounds = false;
            Bounds localB = default;
            var oldChildren = new List<GameObject>();
            for (int i = 0; i < pivot.childCount; i++)
            {
                Transform ch = pivot.GetChild(i);
                oldChildren.Add(ch.gameObject);
                foreach (var mf in ch.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    Bounds mb = mf.sharedMesh.bounds;
                    Vector3[] corners =
                    {
                        new Vector3(mb.min.x, mb.min.y, mb.min.z), new Vector3(mb.max.x, mb.min.y, mb.min.z),
                        new Vector3(mb.min.x, mb.max.y, mb.min.z), new Vector3(mb.max.x, mb.max.y, mb.min.z),
                        new Vector3(mb.min.x, mb.min.y, mb.max.z), new Vector3(mb.max.x, mb.min.y, mb.max.z),
                        new Vector3(mb.min.x, mb.max.y, mb.max.z), new Vector3(mb.max.x, mb.max.y, mb.max.z),
                    };
                    foreach (var c in corners)
                    {
                        Vector3 p = pivot.InverseTransformPoint(mf.transform.TransformPoint(c));
                        if (!hasBounds) { localB = new Bounds(p, Vector3.zero); hasBounds = true; }
                        else localB.Encapsulate(p);
                    }
                }
            }
            if (!hasBounds) return false;

            // Exact canonical dimensions from original working Stage1_Ranch.scene.bak
            float targetW = localB.size.x;
            float targetH = localB.size.y;
            float targetMinY = localB.min.y;
            float targetThick = 0.09f;
            if (doorName == "Door_ShopNorthBack")         { targetW = 1.170f; targetMinY = 0.340f; targetH = 1.560f; targetThick = 0.09f; }
            else if (doorName == "Door_TractorGarage")    { targetW = 1.030f; targetMinY = 0.000f; targetH = 1.850f; targetThick = 0.10f; }
            else if (doorName.StartsWith("SouthGate_LV")) { targetW = 0.930f; targetMinY = 0.086f; targetH = 0.671f; targetThick = 0.08f; }
            else if (doorName == "MeadowNorthDoubleGate") { targetW = 1.280f; targetMinY = 0.086f; targetH = 0.671f; targetThick = 0.08f; }
            else if (doorName == "NorthStoneGate")        { targetW = 1.230f; targetMinY = 0.094f; targetH = 0.731f; targetThick = 0.08f; }

            foreach (var o in oldChildren) UnityEngine.Object.DestroyImmediate(o);

            var leafGo = (GameObject)PrefabUtility.InstantiatePrefab(leafFbx);
            leafGo.name = isRight ? "MeshyDoorLeaf_R" : "MeshyDoorLeaf_L";
            foreach (var c in leafGo.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
            foreach (var r in leafGo.GetComponentsInChildren<Renderer>(true))
            {
                var arr = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                for (int i = 0; i < arr.Length; i++) arr[i] = leafMat;
                r.sharedMaterials = arr;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = true;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }

            leafGo.transform.SetParent(pivot, false);
            leafGo.transform.localPosition = Vector3.zero;
            // Door_ShopBackLeaf 的门把手靠局部 X=0 侧，调换左右 180° 使双门把手在中缝对称相遇
            bool useYaw180 = isRight ^ (doorName == "Door_ShopNorthBack");
            leafGo.transform.localRotation = useYaw180
                ? Quaternion.Euler(0f, 180f, 0f) * leafFbx.transform.localRotation
                : leafFbx.transform.localRotation;
            leafGo.transform.localScale = Vector3.one;

            // Measure raw leaf bounds in pivot-local space, then scale strictly positively to match exact doorframe gap
            Bounds nb = ComputeLocalBoundsInSpace(leafGo.transform, pivot);
            float sx = nb.size.x > 0.001f ? targetW / nb.size.x : 1f;
            float sy = nb.size.y > 0.001f ? targetH / nb.size.y : 1f;
            float sz = nb.size.z > 0.001f ? Mathf.Clamp(targetThick / nb.size.z, 0.25f, 1.5f) : 1f;
            leafGo.transform.localScale = new Vector3(Mathf.Abs(sx), Mathf.Abs(sy), Mathf.Abs(sz));

            // STRICT HINGE-EDGE PINNING:
            //   Pivot_Door_L MUST span X ∈ [0, +W] (hinge edge X=0 at left post)
            //   Pivot_Door_R MUST span X ∈ [-W, 0] (hinge edge X=0 at right post)
            Bounds nb2 = ComputeLocalBoundsInSpace(leafGo.transform, pivot);
            float shiftX = isRight ? (0f - nb2.max.x) : (0f - nb2.min.x);
            float shiftY = targetMinY - nb2.min.y;
            float shiftZ = 0f - nb2.center.z;
            leafGo.transform.localPosition += new Vector3(shiftX, shiftY, shiftZ);

            Bounds nbFinal = ComputeLocalBoundsInSpace(leafGo.transform, pivot);
            if (doorName == "Door_ShopNorthBack" || doorName == "Door_TractorGarage" || doorName == "MeadowNorthDoubleGate" || doorName == "NorthStoneGate" || doorName == "SouthGate_LV1")
                log.AppendLine($"[DOOR_CHECK] {doorName}/{(isRight ? "R" : "L")} pivLocalX=[{nbFinal.min.x:F3},{nbFinal.max.x:F3}] Y=[{nbFinal.min.y:F3},{nbFinal.max.y:F3}] Z=[{nbFinal.min.z:F3},{nbFinal.max.z:F3}] scale={leafGo.transform.localScale}");
            return true;
        }

        private static void ReplacePlaceholderWithPrefab(Transform target, GameObject prefab, float yawOffset, bool keepExactWidth)
        {
            Vector3 origPos = target.position;
            Quaternion origRot = target.rotation * Quaternion.Euler(0f, yawOffset, 0f);
            float origSpan = 1.6f;
            if (TryGetBounds(target, out Bounds ob, "BlobShadow"))
                origSpan = Mathf.Max(ob.size.x, ob.size.z, ob.size.y * 0.6f);

            var children = new List<GameObject>();
            for (int i = 0; i < target.childCount; i++) children.Add(target.GetChild(i).gameObject);
            foreach (var c in children) UnityEngine.Object.DestroyImmediate(c);
            foreach (var r in target.GetComponents<Renderer>()) UnityEngine.Object.DestroyImmediate(r);
            foreach (var mf in target.GetComponents<MeshFilter>()) UnityEngine.Object.DestroyImmediate(mf);

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = prefab.name + "_Visual";
            inst.transform.SetParent(target, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.Euler(0f, yawOffset, 0f);
            inst.transform.localScale = Vector3.one;

            if (TryGetBounds(inst.transform, out Bounds nb, "BlobShadow"))
            {
                float curSpan = keepExactWidth ? Mathf.Max(nb.size.x, nb.size.z) : nb.size.y;
                float targetSpan = keepExactWidth ? origSpan : Mathf.Max(2.2f, origSpan);
                if (curSpan > 0.001f)
                {
                    float s = targetSpan / curSpan;
                    inst.transform.localScale = Vector3.one * s;
                }
                if (TryGetBounds(inst.transform, out nb, "BlobShadow"))
                {
                    inst.transform.position += new Vector3(
                        origPos.x - nb.center.x,
                        origPos.y - nb.min.y,
                        origPos.z - nb.center.z);
                }
            }
        }

        private static void PlaceE09Decor(Transform parent, string name, GameObject prefab, Vector3 worldPos, float yaw, float targetMaxDim)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.position = worldPos;
            inst.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            inst.transform.localScale = Vector3.one;
            if (TryGetBounds(inst.transform, out Bounds b, "BlobShadow"))
            {
                float maxD = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (maxD > 0.001f) inst.transform.localScale = Vector3.one * (targetMaxDim / maxD);
                if (TryGetBounds(inst.transform, out b, "BlobShadow"))
                    inst.transform.position += new Vector3(worldPos.x - b.center.x, worldPos.y - b.min.y, worldPos.z - b.center.z);
            }
        }

        private static Bounds ComputeLocalBoundsInSpace(Transform root, Transform space)
        {
            bool has = false;
            Bounds b = default;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                Bounds mb = mf.sharedMesh.bounds;
                Vector3[] cs =
                {
                    new Vector3(mb.min.x, mb.min.y, mb.min.z), new Vector3(mb.max.x, mb.min.y, mb.min.z),
                    new Vector3(mb.min.x, mb.max.y, mb.min.z), new Vector3(mb.max.x, mb.max.y, mb.min.z),
                    new Vector3(mb.min.x, mb.min.y, mb.max.z), new Vector3(mb.max.x, mb.min.y, mb.max.z),
                    new Vector3(mb.min.x, mb.max.y, mb.max.z), new Vector3(mb.max.x, mb.max.y, mb.max.z),
                };
                foreach (var c in cs)
                {
                    Vector3 p = space.InverseTransformPoint(mf.transform.TransformPoint(c));
                    if (!has) { b = new Bounds(p, Vector3.zero); has = true; }
                    else b.Encapsulate(p);
                }
            }
            return b;
        }

        private static bool TryGetBounds(Transform root, out Bounds b, string excludeNameContains)
        {
            bool has = false;
            b = default;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!string.IsNullOrEmpty(excludeNameContains) && r.gameObject.name.Contains(excludeNameContains)) continue;
                if (!has) { b = r.bounds; has = true; }
                else b.Encapsulate(r.bounds);
            }
            return has;
        }

        private static Transform FindDescendant(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                var c = parent.GetChild(i);
                if (string.Equals(c.name, name, StringComparison.OrdinalIgnoreCase) || c.name.EndsWith(":" + name, StringComparison.OrdinalIgnoreCase))
                    return c;
                var f = FindDescendant(c, name);
                if (f != null) return f;
            }
            return null;
        }

        private static Material FindMatByName(string contains)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Material " + contains))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (m != null) return m;
            }
            return null;
        }

        private static readonly Spec[] P1BatchSpecs =
        {
            new Spec { Id = "H01_WoolBall",     TexSize = 256, Outline = 0.000f, CastShadows = false, EnableInstancing = true },
            new Spec { Id = "E09_StarArch",     TexSize = 512, Outline = 0.000f, CastShadows = false, EnableInstancing = true },
            new Spec { Id = "F05_Bicycle",      TexSize = 512, Outline = 0.000f, CastShadows = false, EnableInstancing = true },
            new Spec { Id = "F05_Trike",        TexSize = 512, Outline = 0.000f, CastShadows = false, EnableInstancing = true },
            new Spec { Id = "E14_VeggieCrate",  TexSize = 512, Outline = 0.000f, CastShadows = false, EnableInstancing = true },
            new Spec { Id = "H04_BackCrate",    TexSize = 256, Outline = 0.000f, CastShadows = false, EnableInstancing = true },
            new Spec { Id = "H04_GrassBasket",  TexSize = 256, Outline = 0.000f, CastShadows = false, EnableInstancing = true },
            new Spec { Id = "A09_LowStoneWall", TexSize = 512, Outline = 0.000f, CastShadows = false, EnableInstancing = true },
        };

        /// <summary>
        /// Batch-mode only: builds Prefabs for the 8 new Meshy P0/P1 models (zero decimation)
        /// and binds prefabWool / prefabBike / prefabPickup / prefabRickshaw in-place in Stage1_Ranch.scene.
        /// </summary>
        public static void ApplyP1BatchInPlace()
        {
            var log = new StringBuilder();
            log.AppendLine("=== ApplyP1BatchInPlace ===");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var prefabs = new Dictionary<string, GameObject>();
            foreach (var sp in P1BatchSpecs)
            {
                string fbxPath = $"{ModelsDir}/{sp.Id}.fbx";
                string albedoPath = $"{ModelsDir}/{sp.Id}_Albedo.png";
                if (!File.Exists(fbxPath) || !File.Exists(albedoPath))
                {
                    log.AppendLine($"[SKIP] Missing {sp.Id}");
                    continue;
                }
                ConfigureAlbedoTexture(albedoPath, sp.TexSize);
                ConfigureFbx(fbxPath);
                Material mat = CreateOrUpdateToonMat($"Mat_Stage1_{sp.Id}", albedoPath, sp.Outline, sp.EnableInstancing);
                GameObject pf = BuildStage1Prefab(sp, fbxPath, mat, out int tris);
                prefabs[sp.Id] = pf;
                log.AppendLine($"[PREFAB] {sp.Id} tris={tris} -> {(pf != null ? AssetDatabase.GetAssetPath(pf) : "NULL")}");
            }

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var bindings = UnityEngine.Object.FindObjectOfType<RanchSceneBindings>(true);
            if (bindings != null)
            {
                if (prefabs.TryGetValue("H01_WoolBall", out var pfWool) && pfWool != null)
                {
                    bindings.prefabWool = pfWool;
                    log.AppendLine("[BIND] prefabWool -> PF_H01_WoolBall");
                }
                if (prefabs.TryGetValue("F05_Bicycle", out var pfBike) && pfBike != null)
                {
                    bindings.prefabBike = pfBike;
                    log.AppendLine("[BIND] prefabBike -> PF_F05_Bicycle");
                }
                if (prefabs.TryGetValue("F05_Trike", out var pfTrike) && pfTrike != null)
                {
                    bindings.prefabPickup = pfTrike;
                    bindings.prefabRickshaw = pfTrike;
                    log.AppendLine("[BIND] prefabPickup/prefabRickshaw -> PF_F05_Trike");
                }
                EditorUtility.SetDirty(bindings);
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log(log.ToString());
        }

        /// <summary>
        /// Batch-mode only: places PF_E09_StarArch, PF_E14_VeggieCrate, PF_H04_BackCrate,
        /// PF_H04_GrassBasket, and PF_A09_LowStoneWall in-place inside Stage1_Ranch.scene,
        /// replacing legacy Cube placeholders without touching unrelated objects or static batching.
        /// </summary>
        public static void ApplyP1ScenePlacementsInPlace()
        {
            var log = new StringBuilder();
            log.AppendLine("=== ApplyP1ScenePlacementsInPlace ===");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var pfArch = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/PF_E09_StarArch.prefab");
            var pfVeggie = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/PF_E14_VeggieCrate.prefab");
            var pfBackCrate = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/PF_H04_BackCrate.prefab");
            var pfGrassBasket = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/PF_H04_GrassBasket.prefab");
            var pfStoneWall = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/PF_A09_LowStoneWall.prefab");

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // 1. Bind prefabGrassBasket on RanchSceneBindings
            var bindings = UnityEngine.Object.FindObjectOfType<RanchSceneBindings>(true);
            if (bindings != null && pfGrassBasket != null)
            {
                bindings.prefabGrassBasket = pfGrassBasket;
                EditorUtility.SetDirty(bindings);
                log.AppendLine("[BIND] prefabGrassBasket -> PF_H04_GrassBasket");
            }

            // 2. Replace PF_PlayerBackDrawer's 4 old Cube walls with PF_H04_BackCrate (keep DrawerItems!)
            var drawerGo = FindSceneObjectByName(scene, "PF_PlayerBackDrawer");
            if (drawerGo != null && pfBackCrate != null)
            {
                string[] oldWalls = { "DrawerBase", "DrawerWallL", "DrawerWallR", "DrawerWallB", "H04_BackCrate_Visual" };
                foreach (var wn in oldWalls)
                {
                    var ch = drawerGo.transform.Find(wn);
                    if (ch != null) UnityEngine.Object.DestroyImmediate(ch.gameObject);
                }
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(pfBackCrate, drawerGo.transform);
                inst.name = "H04_BackCrate_Visual";
                inst.transform.localPosition = new Vector3(0f, -0.02f, 0f);
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * 0.85f;
                DisableShadowsStatic(inst);
                log.AppendLine("[PLACE] PF_H04_BackCrate -> PF_PlayerBackDrawer");
            }

            // 3. Replace shop NorthWallCrate_0..3 & WestWallCrate_0..1 placeholders with PF_E14_VeggieCrate
            if (pfVeggie != null)
            {
                var crateNames = new[]
                {
                    ("NorthWallCrate_0", 0f), ("NorthWallCrate_1", 0f), ("NorthWallCrate_2", 0f), ("NorthWallCrate_3", 0f),
                    ("WestWallCrate_0", 90f), ("WestWallCrate_1", 90f),
                };
                int replacedCrates = 0;
                foreach (var (cname, yaw) in crateNames)
                {
                    var go = FindSceneObjectByName(scene, cname);
                    if (go == null) continue;
                    for (int i = go.transform.childCount - 1; i >= 0; i--)
                        UnityEngine.Object.DestroyImmediate(go.transform.GetChild(i).gameObject);
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(pfVeggie, go.transform);
                    inst.name = "E14_VeggieCrate_Visual";
                    inst.transform.localPosition = new Vector3(0f, 0.01f, 0f);
                    inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    inst.transform.localScale = Vector3.one * 1.35f;
                    DisableShadowsStatic(inst);
                    replacedCrates++;
                }
                log.AppendLine($"[PLACE] PF_E14_VeggieCrate replaced {replacedCrates} shop crates");
            }

            // 4. Replace NorthLowStoneWallAndGate flat StoneWallL/R Cubes with tiled PF_A09_LowStoneWall segments
            var wallRoot = FindSceneObjectByName(scene, "NorthLowStoneWallAndGate");
            if (wallRoot != null && pfStoneWall != null)
            {
                string[] oldSegs = { "StoneWallL", "StoneWallR", "A09_LowStoneWall_Segments" };
                foreach (var sn in oldSegs)
                {
                    var ch = wallRoot.transform.Find(sn);
                    if (ch != null) UnityEngine.Object.DestroyImmediate(ch.gameObject);
                }
                var segParent = new GameObject("A09_LowStoneWall_Segments");
                segParent.transform.SetParent(wallRoot.transform, false);

                // Left span: X = -18.0 .. +2.52 (20.52m, 9 segments)
                int leftCount = 9;
                float leftSegW = 20.52f / leftCount;
                for (int i = 0; i < leftCount; i++)
                {
                    float cx = -18.0f + (i + 0.5f) * leftSegW;
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(pfStoneWall, segParent.transform);
                    inst.name = $"StoneWallL_{i}";
                    inst.transform.localPosition = new Vector3(cx, 0.0f, 24.0f);
                    inst.transform.localRotation = Quaternion.identity;
                    inst.transform.localScale = new Vector3(leftSegW / 2.40f, 1.12f, 1.15f);
                    DisableShadowsStatic(inst);
                }
                // Right span: X = +6.08 .. +18.0 (11.92m, 5 segments)
                int rightCount = 5;
                float rightSegW = 11.92f / rightCount;
                for (int i = 0; i < rightCount; i++)
                {
                    float cx = 6.08f + (i + 0.5f) * rightSegW;
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(pfStoneWall, segParent.transform);
                    inst.name = $"StoneWallR_{i}";
                    inst.transform.localPosition = new Vector3(cx, 0.0f, 24.0f);
                    inst.transform.localRotation = Quaternion.identity;
                    inst.transform.localScale = new Vector3(rightSegW / 2.40f, 1.12f, 1.15f);
                    DisableShadowsStatic(inst);
                }
                log.AppendLine("[PLACE] PF_A09_LowStoneWall tiled 9 left + 5 right segments (NorthStoneGate open)");
            }

            // 5. Place PF_E09_StarArch under E09_MilestoneDecor framing NorthStoneGate at (4.3, 0.02, 24.0)
            var e09Root = FindSceneObjectByName(scene, "E09_MilestoneDecor");
            if (e09Root != null && pfArch != null)
            {
                var oldArch = e09Root.transform.Find("E09_StarArch_NorthGate");
                if (oldArch != null) UnityEngine.Object.DestroyImmediate(oldArch.gameObject);
                var arch = (GameObject)PrefabUtility.InstantiatePrefab(pfArch, e09Root.transform);
                arch.name = "E09_StarArch_NorthGate";
                arch.transform.localPosition = new Vector3(4.3f, 0.02f, 24.0f);
                arch.transform.localRotation = Quaternion.identity;
                arch.transform.localScale = Vector3.one;
                DisableShadowsStatic(arch);
                log.AppendLine("[PLACE] PF_E09_StarArch -> E09_MilestoneDecor/E09_StarArch_NorthGate (4.3, 0.02, 24.0)");
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log(log.ToString());
        }

        private static GameObject FindSceneObjectByName(UnityEngine.SceneManagement.Scene scene, string targetName)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var found = FindSelfOrDescendant(root.transform, targetName);
                if (found != null) return found.gameObject;
            }
            return null;
        }

        private static Transform FindSelfOrDescendant(Transform t, string targetName)
        {
            if (t.name == targetName) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var f = FindSelfOrDescendant(t.GetChild(i), targetName);
                if (f != null) return f;
            }
            return null;
        }

        private static void DisableShadowsStatic(GameObject go)
        {
            if (go == null) return;
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                t.gameObject.isStatic = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = ShadowCastingMode.Off;
        }

        public static void VerifyAndFixH01Goods()
        {
            var log = new StringBuilder();
            log.AppendLine("=== VerifyAndFixH01Goods ===");
            string[] names = { "H01_Cake", "H01_Cheese", "H01_Sweater" };
            var builtPrefabs = new GameObject[names.Length];

            for (int i = 0; i < names.Length; i++)
            {
                string n = names[i];
                string fbxPath = $"Assets/_Game/Art/Models/Stage1/{n}.fbx";
                string texPath = $"Assets/_Game/Art/Models/Stage1/{n}_Albedo.png";
                string matPath = $"Assets/_Game/Art/Materials/Stage1/Mat_Stage1_{n}.mat";
                string pfPath  = $"Assets/_Game/Prefabs/Stage1/PF_{n}.prefab";

                AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
                AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceUpdate);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                var pf  = AssetDatabase.LoadAssetAtPath<GameObject>(pfPath);

                if (mat != null && tex != null && mat.GetTexture("_BaseMap") != tex)
                {
                    mat.SetTexture("_BaseMap", tex);
                    EditorUtility.SetDirty(mat);
                    log.AppendLine($"[FIX-MAT] {matPath} -> _BaseMap={tex.name}");
                }

                // Check prefab material & bounds
                if (pf != null)
                {
                    bool dirtyPf = false;
                    var pfRoot = PrefabUtility.LoadPrefabContents(pfPath);
                    var mr = pfRoot.GetComponentInChildren<MeshRenderer>(true);
                    var mf = pfRoot.GetComponentInChildren<MeshFilter>(true);
                    if (mr != null && mat != null && (mr.sharedMaterial == null || mr.sharedMaterial != mat))
                    {
                        mr.sharedMaterial = mat;
                        dirtyPf = true;
                        log.AppendLine($"[FIX-PF-MAT] {pfPath} -> {mat.name}");
                    }
                    if (mr != null)
                    {
                        mr.shadowCastingMode = ShadowCastingMode.Off;
                        mr.lightProbeUsage = LightProbeUsage.Off;
                        mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    }
                    if (mf != null && mf.sharedMesh != null)
                    {
                        // Fix Z-up Blender FBX orientation inside Unity: X=+90 stands flat bottom on ground (+Y up)
                        float yaw = (n == "H01_Cheese" || n == "H01_Sweater") ? 0f : 0f;
                        var targetRot = Quaternion.Euler(90f, yaw, 0f);
                        mf.transform.localPosition = Vector3.zero;
                        mf.transform.localRotation = targetRot;
                        var b0 = mr.bounds;
                        // Snap bottom flush at y=0 and center X/Z on prefab origin
                        mf.transform.localPosition = new Vector3(-b0.center.x, -b0.min.y, -b0.center.z);
                        dirtyPf = true;
                        var b = mr.bounds;
                        log.AppendLine($"[PF] {n}: mesh={mf.sharedMesh.name} verts={mf.sharedMesh.vertexCount} tris={mf.sharedMesh.triangles.Length / 3} mat={(mr.sharedMaterial != null ? mr.sharedMaterial.name : "NULL")} baseMap={(mr.sharedMaterial != null && mr.sharedMaterial.GetTexture("_BaseMap") != null ? mr.sharedMaterial.GetTexture("_BaseMap").name : "NULL")} childRot={mf.transform.localRotation.eulerAngles} childPos={mf.transform.localPosition} boundsMin={b.min} boundsSize={b.size}");
                    }
                    else
                    {
                        log.AppendLine($"[WARN] {n}: MeshFilter or Mesh missing!");
                    }
                    if (dirtyPf) PrefabUtility.SaveAsPrefabAsset(pfRoot, pfPath);
                    PrefabUtility.UnloadPrefabContents(pfRoot);
                }
                else
                {
                    log.AppendLine($"[ERR] Missing prefab {pfPath} (fbx={(fbx != null ? "OK" : "NULL")})");
                }
                builtPrefabs[i] = AssetDatabase.LoadAssetAtPath<GameObject>(pfPath);
            }

            AssetDatabase.SaveAssets();

            // Check & verify scene bindings
            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Stage1_Ranch.scene", OpenSceneMode.Single);
            var bindings = UnityEngine.Object.FindObjectOfType<CozyMowRanch.RanchSceneBindings>();
            if (bindings != null)
            {
                bool sceneDirty = false;
                if (bindings.prefabCake != builtPrefabs[0] && builtPrefabs[0] != null) { bindings.prefabCake = builtPrefabs[0]; sceneDirty = true; }
                if (bindings.prefabCheese != builtPrefabs[1] && builtPrefabs[1] != null) { bindings.prefabCheese = builtPrefabs[1]; sceneDirty = true; }
                if (bindings.prefabSweater != builtPrefabs[2] && builtPrefabs[2] != null) { bindings.prefabSweater = builtPrefabs[2]; sceneDirty = true; }
                if (sceneDirty)
                {
                    EditorUtility.SetDirty(bindings);
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    log.AppendLine("[FIX-SCENE] Updated Stage1_Ranch.scene bindings.");
                }
                log.AppendLine($"[BIND] Egg={(bindings.prefabEgg ? bindings.prefabEgg.name : "NULL")} Milk={(bindings.prefabMilk ? bindings.prefabMilk.name : "NULL")} Wool={(bindings.prefabWool ? bindings.prefabWool.name : "NULL")} Cake={(bindings.prefabCake ? bindings.prefabCake.name : "NULL")} Cheese={(bindings.prefabCheese ? bindings.prefabCheese.name : "NULL")} Sweater={(bindings.prefabSweater ? bindings.prefabSweater.name : "NULL")}");
            }
            else
            {
                log.AppendLine("[ERR] RanchSceneBindings not found!");
            }

            // Audit 5 Helper prefabs' actual materials (read-only)
            string[] helpers = { "Cashier", "Chicken", "Cow", "Mechanic", "Sheep" };
            foreach (var h in helpers)
            {
                string hp = $"Assets/_Game/Art/Models/Meshy/Prefabs/PF_Meshy_Helper_{h}.prefab";
                var hpf = AssetDatabase.LoadAssetAtPath<GameObject>(hp);
                if (hpf == null) { log.AppendLine($"[HELPER] {h}: prefab not found"); continue; }
                var rs = hpf.GetComponentsInChildren<Renderer>(true);
                var sb = new StringBuilder();
                foreach (var r in rs)
                {
                    if (r.name.Contains("BlobShadow")) continue;
                    var m = r.sharedMaterial;
                    var bm = (m != null && m.HasProperty("_BaseMap")) ? m.GetTexture("_BaseMap") : null;
                    sb.Append($"{r.name}={(m ? m.name : "NULL")}[tex={(bm ? bm.name : "NULL")}] ");
                }
                log.AppendLine($"[HELPER] {h}: {sb}");
            }

            // Render a quick offscreen preview of all 3 goods from South-Elevated game camera angle
            string previewDir = @"C:\Users\Administrator\.gemini\antigravity\brain\e43dbac2-e9af-43dd-8655-70200c27945c\scratch";
            System.IO.Directory.CreateDirectory(previewDir);
            string previewPath = System.IO.Path.Combine(previewDir, "unity_h01_goods_preview.png");
            var tempRoot = new GameObject("_TempPreviewRoot");
            try
            {
                float[] xs = { -0.60f, 0.0f, 0.60f };
                for (int i = 0; i < 3; i++)
                {
                    if (builtPrefabs[i] == null) continue;
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(builtPrefabs[i], tempRoot.transform);
                    inst.transform.localPosition = new Vector3(xs[i], 0f, 0f);
                }
                // Floor reference strip
                var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.transform.SetParent(tempRoot.transform, false);
                floor.transform.localPosition = new Vector3(0f, -0.02f, 0f);
                floor.transform.localScale = new Vector3(2.4f, 0.04f, 1.0f);

                var camGo = new GameObject("_TempPreviewCam");
                camGo.transform.SetParent(tempRoot.transform, false);
                // Exact game-style South (-Z) looking North (+Z) and slightly down
                camGo.transform.localPosition = new Vector3(0f, 0.78f, -1.28f);
                camGo.transform.LookAt(new Vector3(0f, 0.12f, 0f));
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.86f, 0.78f, 0.66f, 1f);
                cam.fieldOfView = 38f;
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 20f;
                // Render with scene lighting isolated to preview area? Move root way up to avoid scene occlusion
                tempRoot.transform.position = new Vector3(0f, 80f, 0f);
                camGo.transform.LookAt(new Vector3(0f, 80.12f, 0f));
                var rt = new RenderTexture(768, 320, 24);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var outTex = new Texture2D(768, 320, TextureFormat.RGB24, false);
                outTex.ReadPixels(new Rect(0, 0, 768, 320), 0, 0);
                outTex.Apply();
                System.IO.File.WriteAllBytes(previewPath, outTex.EncodeToPNG());
                RenderTexture.active = null;
                cam.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(outTex);
                log.AppendLine($"[PREVIEW] Saved {previewPath}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempRoot);
            }

            Debug.Log(log.ToString());
        }
    }
}
#endif
