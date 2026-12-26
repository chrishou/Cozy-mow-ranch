#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using CozyRanch;

namespace CozyMowRanch.Editor
{
    public static class Stage1AssetPipeline
    {
        private const string ModelsDir = "Assets/_Game/Art/Models/Stage1";
        private const string MaterialsDir = "Assets/_Game/Art/Materials/Stage1";
        private const string MeshesDir = "Assets/_Game/Art/Models/Stage1/Meshes";
        private const string PrefabsDir = "Assets/_Game/Prefabs/Stage1";
        private const string PreviewOutDir = "../Docs/Design/Stage1_3D_Previews";

        private struct AssetSpec
        {
            public string Id;
            public string PrefabName;
            public int TexSize;
            public int BudgetTris;
            public Vector3 TargetMeters; // X=width, Y=height, Z=depth (0 = proportional)
            public float YawDeg;
            public float OutlineWidth;
            public bool IsStatic;
            public bool CastShadows;
        }

        private static readonly AssetSpec[] Specs = new[]
        {
            new AssetSpec { Id = "G04_Cow_BW",           PrefabName = "PF_G04_Cow_BW",           TexSize = 256, BudgetTris = 1000, TargetMeters = new Vector3(0f, 1.35f, 0f),  YawDeg = 180f, OutlineWidth = 0.009f, IsStatic = false, CastShadows = false },
            new AssetSpec { Id = "B08_ThatchAwning",     PrefabName = "PF_B08_ThatchAwning",     TexSize = 512, BudgetTris = 260,  TargetMeters = new Vector3(3.0f, 2.3f, 2.0f), YawDeg = 180f, OutlineWidth = 0.008f, IsStatic = true,  CastShadows = true  },
            new AssetSpec { Id = "B09_WaterTrough",      PrefabName = "PF_B09_WaterTrough",      TexSize = 512, BudgetTris = 80,   TargetMeters = new Vector3(1.2f, 0.55f, 0.8f),YawDeg = 180f, OutlineWidth = 0.000f, IsStatic = true,  CastShadows = false },
            new AssetSpec { Id = "A11_ConicalHaystack",  PrefabName = "PF_A11_ConicalHaystack",  TexSize = 512, BudgetTris = 80,   TargetMeters = new Vector3(1.8f, 2.0f, 1.8f), YawDeg = 180f, OutlineWidth = 0.000f, IsStatic = true,  CastShadows = false },
            new AssetSpec { Id = "E03_ShopShell",        PrefabName = "PF_E03_ShopShell",        TexSize = 512, BudgetTris = 2200, TargetMeters = new Vector3(20.0f, 5.2f, 8.5f),YawDeg = 180f, OutlineWidth = 0.014f, IsStatic = true,  CastShadows = true  },
            new AssetSpec { Id = "F01_RideOnMower",      PrefabName = "PF_F01_RideOnMower",      TexSize = 512, BudgetTris = 2400, TargetMeters = new Vector3(0f, 0f, 2.2f),     YawDeg = 90f,  OutlineWidth = 0.012f, IsStatic = false, CastShadows = true  },
            new AssetSpec { Id = "F02_CombineHarvester", PrefabName = "PF_F02_CombineHarvester", TexSize = 512, BudgetTris = 2800, TargetMeters = new Vector3(0f, 0f, 3.8f),     YawDeg = 90f,  OutlineWidth = 0.012f, IsStatic = false, CastShadows = true  },
            new AssetSpec { Id = "B10_LanternPost",      PrefabName = "PF_B10_LanternPost",      TexSize = 512, BudgetTris = 160,  TargetMeters = new Vector3(0f, 3.2f, 0f),     YawDeg = 180f, OutlineWidth = 0.000f, IsStatic = true,  CastShadows = false },
            // Batch 1 (2026-12-20 100% Meshy Rule): pre-calibrated +Z in Blender, AO-baked pure Albedo + Rule 7 Sockets
            new AssetSpec { Id = "G01_Hat_Cashier",      PrefabName = "PF_G01_Hat_Cashier",      TexSize = 256, BudgetTris = 160,  TargetMeters = new Vector3(0f, 0f, 0.42f),    YawDeg = 0f,   OutlineWidth = 0.008f, IsStatic = false, CastShadows = false },
            new AssetSpec { Id = "G01_Hat_Chicken",      PrefabName = "PF_G01_Hat_Chicken",      TexSize = 256, BudgetTris = 160,  TargetMeters = new Vector3(0f, 0f, 0.42f),    YawDeg = 0f,   OutlineWidth = 0.008f, IsStatic = false, CastShadows = false },
            new AssetSpec { Id = "G01_Hat_Cow",          PrefabName = "PF_G01_Hat_Cow",          TexSize = 256, BudgetTris = 160,  TargetMeters = new Vector3(0f, 0f, 0.42f),    YawDeg = 0f,   OutlineWidth = 0.008f, IsStatic = false, CastShadows = false },
            new AssetSpec { Id = "G01_Hat_Mechanic",     PrefabName = "PF_G01_Hat_Mechanic",     TexSize = 256, BudgetTris = 240,  TargetMeters = new Vector3(0f, 0f, 0.42f),    YawDeg = 0f,   OutlineWidth = 0.008f, IsStatic = false, CastShadows = false },
            new AssetSpec { Id = "G01_Hat_Sheep",        PrefabName = "PF_G01_Hat_Sheep",        TexSize = 256, BudgetTris = 140,  TargetMeters = new Vector3(0f, 0f, 0.42f),    YawDeg = 0f,   OutlineWidth = 0.008f, IsStatic = false, CastShadows = false },
            new AssetSpec { Id = "A10_AppleTree",        PrefabName = "PF_A10_AppleTree",        TexSize = 512, BudgetTris = 280,  TargetMeters = new Vector3(0f, 2.6f, 0f),     YawDeg = 0f,   OutlineWidth = 0.000f, IsStatic = true,  CastShadows = true  },
        };

        // Disabled MenuItem per AGENTS.md rule: use incremental in-place edits only
        public static void RunFullPipeline()
        {
            Directory.CreateDirectory(ModelsDir);
            Directory.CreateDirectory(MaterialsDir);
            Directory.CreateDirectory(MeshesDir);
            Directory.CreateDirectory(PrefabsDir);

            AssetDatabase.Refresh();
            ApplyImportRules();

            var report = new StringBuilder();
            report.AppendLine("ID | ModelPath | PrefabPath | ActualTris | BudgetTris | Status");

            foreach (var spec in Specs)
            {
                string fbxPath = $"{ModelsDir}/{spec.Id}.fbx";
                string albedoPath = $"{ModelsDir}/{spec.Id}_Albedo.png";
                if (!File.Exists(fbxPath))
                {
                    report.AppendLine($"{spec.Id} | MISSING | - | 0 | {spec.BudgetTris} | SKIPPED_NOT_FOUND");
                    continue;
                }

                int actualTris;
                string prefabPath = BuildNormalizedPrefab(spec, fbxPath, albedoPath, out actualTris);
                string status = actualTris <= Mathf.CeilToInt(spec.BudgetTris * 1.15f) ? "PASS" : "OVER_BUDGET";
                report.AppendLine($"{spec.Id} | {fbxPath} | {prefabPath} | {actualTris} | {spec.BudgetTris} | {status}");
            }

            // Build B09 0.65x Chicken variant
            string troughPath = $"{PrefabsDir}/PF_B09_WaterTrough.prefab";
            if (File.Exists(troughPath))
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(troughPath);
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
                inst.transform.localScale = Vector3.one * 0.65f;
                string chickenTroughPath = $"{PrefabsDir}/PF_B09_WaterTrough_Chicken065.prefab";
                PrefabUtility.SaveAsPrefabAsset(inst, chickenTroughPath);
                UnityEngine.Object.DestroyImmediate(inst);
            }

            // Build A12 Standalone Animal Farm Pads (12-30 Tris, Y=+0.02m, CastShadows=Off, No URP Decal)
            BuildA12AnimalFarmPads(report);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string logPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Docs", "Design", "Stage1_3D_Previews", "Stage1AssetReport.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(logPath));
            File.WriteAllText(logPath, report.ToString(), Encoding.UTF8);
            Debug.Log("[Stage1AssetPipeline]\n" + report.ToString());
        }

        public static void CapturePriority1Previews()
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Docs", "Design", "Stage1_3D_Previews"));
            Directory.CreateDirectory(outDir);

            var root = new GameObject("Stage1_Preview_Stage");
            try
            {
                // Ensure a warm Directional Light + Trilight ambient for CozyLowPolyToon
                var lightGo = new GameObject("PreviewSunLight");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.color = new Color(1f, 0.96f, 0.88f, 1f);
                light.intensity = 1.15f;

                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.812f, 0.910f, 1.000f, 1f);
                RenderSettings.ambientEquatorColor = new Color(1.000f, 0.957f, 0.871f, 1f);
                RenderSettings.ambientGroundColor = new Color(0.722f, 0.792f, 0.549f, 1f);

                // Ground backdrop
                var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.name = "BackdropGround";
                ground.transform.SetParent(root.transform, false);
                ground.transform.position = new Vector3(-4f, 0f, 0f);
                ground.transform.localScale = new Vector3(4.5f, 1f, 3.5f);
                var gMat = new Material(Shader.Find("CozyMow/CozyLowPolyToon") ?? Shader.Find("Universal Render Pipeline/Lit"));
                gMat.SetColor("_BaseColor", new Color(0.58f, 0.80f, 0.38f, 1f));
                if (gMat.HasProperty("_ContactAOStrength")) gMat.SetFloat("_ContactAOStrength", 0f);
                ground.GetComponent<Renderer>().sharedMaterial = gMat;

                // Spawn Priority 1 + A12 pads cleanly spaced
                PlacePreviewPrefab("PF_A12_AnimalPad_Chicken_LV3", new Vector3(-6.0f, 0f, 5.0f), root.transform);
                PlacePreviewPrefab("PF_A12_AnimalPad_Pasture_LV2", new Vector3(-6.0f, 0f, -2.5f), root.transform);
                PlacePreviewPrefab("PF_A12_AnimalPad_Pasture_LV1", new Vector3(-6.0f, 0f, -9.0f), root.transform);

                var cow = PlacePreviewPrefab("PF_G04_Cow_BW",          new Vector3(-12.0f, 0.02f, -2.5f), root.transform);
                if (cow != null) cow.transform.localRotation = Quaternion.Euler(0f, 150f, 0f);
                PlacePreviewPrefab("PF_B08_ThatchAwning",    new Vector3(-16.0f, 0.02f,  5.0f), root.transform);
                PlacePreviewPrefab("PF_B09_WaterTrough",     new Vector3(-11.0f, 0.02f,  5.0f), root.transform);
                PlacePreviewPrefab("PF_B09_WaterTrough_Chicken065", new Vector3(-8.5f, 0.02f, 5.0f), root.transform);
                var h1 = PlacePreviewPrefab("PF_A11_ConicalHaystack", new Vector3(3.0f, 0f, 3.0f), root.transform);
                var h2 = PlacePreviewPrefab("PF_A11_ConicalHaystack", new Vector3(5.2f, 0f, 2.2f), root.transform);
                if (h2 != null) { h2.transform.localScale = Vector3.one * 0.78f; h2.transform.localRotation = Quaternion.Euler(0f, 35f, 0f); }

                // Optional Priority 2 if already built
                PlacePreviewPrefab("PF_E03_ShopShell",        new Vector3(12.0f, 0f,  4.0f), root.transform);
                PlacePreviewPrefab("PF_F01_RideOnMower",      new Vector3(3.5f, 0f, -3.5f), root.transform);
                PlacePreviewPrefab("PF_F02_CombineHarvester", new Vector3(8.5f, 0f, -3.5f), root.transform);

                RenderCameraToPng(
                    Path.Combine(outDir, "Stage1_Priority1_TopDown.png"),
                    1280, 960,
                    new Vector3(-4.0f, 24.0f, -13.0f),
                    new Vector3(-4.0f, 0.5f, 0.0f),
                    42f
                );

                RenderCameraToPng(
                    Path.Combine(outDir, "Stage1_Priority1_Closeup.png"),
                    1280, 960,
                    new Vector3(-11.5f, 8.5f, -10.5f),
                    new Vector3(-11.5f, 0.8f, 1.0f),
                    38f
                );

                RenderCameraToPng(
                    Path.Combine(outDir, "Stage1_Priority2_TopDown.png"),
                    1280, 960,
                    new Vector3(9.0f, 22.0f, -15.0f),
                    new Vector3(9.0f, 1.0f, 0.0f),
                    44f
                );
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
            Debug.Log("[Stage1AssetPipeline] Captured Stage1_Priority1_TopDown.png and Stage1_Priority1_Closeup.png");
        }

        public static void CaptureDynamicGroundPreviews()
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Docs", "Design", "Stage1_3D_Previews"));
            Directory.CreateDirectory(outDir);

            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Stage1_Ranch.scene", OpenSceneMode.Single);
            var pgCtrl = UnityEngine.Object.FindObjectOfType<PenGroundController>(true);
            var rigs = UnityEngine.Object.FindObjectsOfType<AnimalPenExpansionRig>(true);
            foreach (var r in rigs) r.groundController = pgCtrl;

            // 1. LV.1 Preview (8m x 5m)
            foreach (var r in rigs) r.ApplyLevel(1, false);
            RenderCameraToPng(
                Path.Combine(outDir, "Stage1_DynamicGround_LV1.png"),
                1080, 1440,
                new Vector3(-4.5f, 32.0f, -12.0f),
                new Vector3(-6.0f, 0.2f, 11.5f),
                42f
            );

            // 2. LV.3 Preview (16m x 6m Westward expansion + B08/B09/B03 + soft shadows)
            foreach (var r in rigs) r.ApplyLevel(3, false);
            if (pgCtrl != null)
            {
                var rend = pgCtrl.GetComponent<Renderer>();
                if (rend != null && rend.sharedMaterial != null)
                {
                    Debug.Log($"[DynamicGroundCheck] mat={rend.sharedMaterial.name} shader={rend.sharedMaterial.shader.name} _ChickenRect={rend.sharedMaterial.GetVector("_ChickenRect")} _SheepRect={rend.sharedMaterial.GetVector("_SheepRect")} _CowRect={rend.sharedMaterial.GetVector("_CowRect")}");
                }
            }
            RenderCameraToPng(
                Path.Combine(outDir, "Stage1_DynamicGround_LV3.png"),
                1080, 1440,
                new Vector3(-4.5f, 32.0f, -12.0f),
                new Vector3(-6.0f, 0.2f, 11.5f),
                42f
            );
            RenderCameraToPng(
                Path.Combine(outDir, "Stage1_DynamicGround_LV3_Closeup.png"),
                1280, 960,
                new Vector3(-7.0f, 11.0f, -2.5f),
                new Vector3(-9.0f, 0.5f, 6.0f),
                40f
            );

            // Restore LV.1 as default scene state
            foreach (var r in rigs) r.ApplyLevel(1, false);
            EditorSceneManager.SaveScene(scene);

            // Gather scene stats + list shadow casters
            var renderers = UnityEngine.Object.FindObjectsOfType<Renderer>(false);
            int totalTris = 0, shadowCasters = 0, staticBatched = 0;
            var uniqueMats = new HashSet<Material>();
            var casterNames = new List<string>();
            int a12Remaining = 0;
            foreach (var r in renderers)
            {
                if (r.name.StartsWith("A12_Pad_")) a12Remaining++;
                if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off)
                {
                    shadowCasters++;
                    if (casterNames.Count < 40) casterNames.Add(r.name);
                }
                if (r.gameObject.isStatic) staticBatched++;
                foreach (var m in r.sharedMaterials) if (m != null) uniqueMats.Add(m);
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) totalTris += mf.sharedMesh.triangles.Length / 3;
            }

            string stats = $"ActiveRenderers={renderers.Length}\nShadowCasters={shadowCasters}\nStaticBatched={staticBatched}\nUniqueMaterials={uniqueMats.Count}\nStaticMeshTris={totalTris}\nA12_Remaining={a12Remaining}\nPenRigs={rigs.Length}\nSampleCasters={string.Join(", ", casterNames)}";
            File.WriteAllText(Path.Combine(outDir, "Stage1SceneStats.txt"), stats, Encoding.UTF8);
            Debug.Log("[Stage1SceneStats]\n" + stats);
        }

        public static void AuditStage1ClosingAssets()
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Docs", "Design", "Stage1_3D_Previews"));
            Directory.CreateDirectory(outDir);
            var sb = new StringBuilder();
            sb.AppendLine("ID | AssetPath | Tris | RawBoundsSize | RawBoundsMinY | RawLocalRot | BakeAxis | Notes");

            string[] paths = new[]
            {
                "E05|Assets/Art/Models/Meshy_Hero/E05_CashierCounter.fbx",
                "F03|Assets/Art/Models/Meshy_Hero/F03_BlueTruck.fbx",
                "E01|Assets/Art/Models/Meshy_Hero/E01_RedBarnSilo.fbx",
                "A03|Assets/Art/Models/Meshy_Hero/A03_Windmill.fbx",
                "G05|Assets/_Game/Art/Models/Meshy/02_Animals/07_Raccoon.fbx"
            };

            foreach (var entry in paths)
            {
                var parts = entry.Split('|');
                string id = parts[0], path = parts[1];
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null)
                {
                    sb.AppendLine($"{id} | {path} | 0 | MISSING | - | - | - | NOT_FOUND");
                    continue;
                }
                var mImp = AssetImporter.GetAtPath(path) as ModelImporter;
                bool bakeAxis = mImp != null && mImp.bakeAxisConversion;

                int tris = 0;
                var children = new List<string>();
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh != null) tris += mf.sharedMesh.triangles.Length / 3;
                    children.Add(mf.name);
                }
                foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (smr.sharedMesh != null) tris += smr.sharedMesh.triangles.Length / 3;
                    children.Add(smr.name);
                }

                var inst = (GameObject)PrefabUtility.InstantiatePrefab(go);
                Bounds b = CalculateBounds(inst);
                Vector3 rot = inst.transform.localEulerAngles;
                UnityEngine.Object.DestroyImmediate(inst);

                sb.AppendLine($"{id} | {path} | {tris} | ({b.size.x:F2},{b.size.y:F2},{b.size.z:F2}) | {b.min.y:F3} | {rot} | {bakeAxis} | meshes=[{string.Join(",", children)}]");
            }

            // Also check scene Windmill BladesPivot
            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Stage1_Ranch.scene", OpenSceneMode.Single);
            var windmill = GameObject.Find("MeshyWindmillNE");
            if (windmill != null)
            {
                var spinner = windmill.GetComponentInChildren<WindmillBladesSpinner>(true);
                var blades = windmill.transform.Find("BladesPivot");
                sb.AppendLine($"SceneWindmill | MeshyWindmillNE | BladesPivot={(blades != null)} | Spinner={(spinner != null)} | childCount={windmill.transform.childCount}");
            }

            string outPath = Path.Combine(outDir, "Stage1ClosingAudit.txt");
            File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8);
            Debug.Log("[Stage1ClosingAudit]\n" + sb.ToString());
        }

        public static void CaptureDayAndNightPanoramas()
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Docs", "Design", "Stage1_3D_Previews"));
            Directory.CreateDirectory(outDir);
            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Stage1_Ranch.scene", OpenSceneMode.Single);

            // Find all GlowSpot_Night / WindowGlow_Night quads and Mat_LanternGlass slots (works on both Prefab and StaticBatch)
            var nightNodes = new List<GameObject>();
            foreach (var tr in UnityEngine.Object.FindObjectsOfType<Transform>(true))
            {
                if (tr.name == "GlowSpot_Night" || tr.name == "WindowGlow_Night")
                    nightNodes.Add(tr.gameObject);
            }
            EnsureLanternGlassMaterials(out Material matGlassDay, out Material matGlassNight);
            var glassSlots = new List<(MeshRenderer mr, int slot)>();
            foreach (var mr in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                var mats = mr.sharedMaterials;
                for (int s = 0; s < mats.Length; s++)
                {
                    if (mats[s] == matGlassDay || mats[s] == matGlassNight ||
                        (mats[s] != null && mats[s].name.StartsWith("Mat_LanternGlass")))
                    {
                        glassSlots.Add((mr, s));
                    }
                }
            }
            System.Action<bool> applyNightVisuals = (on) =>
            {
                foreach (var n in nightNodes) n.SetActive(on);
                Material target = on ? matGlassNight : matGlassDay;
                foreach (var (mr, slot) in glassSlots)
                {
                    var mats = mr.sharedMaterials;
                    mats[slot] = target;
                    mr.sharedMaterials = mats;
                }
            };

            // 1. Nighttime Panorama & B10 Night Closeup (cool #79A8FF moonlight + deep indigo #263D6E/#1E325C/#14203B ambient + ACES/ColorAdjustments)
            applyNightVisuals(false);
            Light sun = null;
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
            {
                if (l.type == LightType.Directional) { sun = l; break; }
            }
            float origInt = sun != null ? sun.intensity : 1.25f;
            Color origCol = sun != null ? sun.color : Color.white;
            Quaternion origRot = sun != null ? sun.transform.rotation : Quaternion.Euler(48f, -35f, 0f);
            float origShadowStr = sun != null ? sun.shadowStrength : 0.70f;
            Color origSky = RenderSettings.ambientSkyColor;
            Color origEq  = RenderSettings.ambientEquatorColor;
            Color origGrd = RenderSettings.ambientGroundColor;
            float origAmbInt = RenderSettings.ambientIntensity;

            UnityEngine.Rendering.Universal.ColorAdjustments colorAdj = null;
            var vol = UnityEngine.Object.FindObjectOfType<UnityEngine.Rendering.Volume>(true);
            if (vol != null && vol.sharedProfile != null) vol.sharedProfile.TryGet(out colorAdj);
            Color origFilter = colorAdj != null ? colorAdj.colorFilter.value : Color.white;
            float origContrast = colorAdj != null ? colorAdj.contrast.value : 4f;

            try
            {
                if (sun != null)
                {
                    RenderSettings.sun = sun;
                    sun.enabled = true;
                    sun.gameObject.SetActive(true);
                    sun.cullingMask = -1;
                    sun.intensity = 0.85f;
                    sun.color = new Color(0.475f, 0.659f, 1.0f, 1f); // #79A8FF
                    sun.shadows = LightShadows.Soft;
                    sun.shadowStrength = 0.70f;
                    sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
                }
                QualitySettings.shadows = ShadowQuality.All;
                var activeUrp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
                int activeCasters = 0;
                foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(false))
                    if (r.enabled && r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) activeCasters++;
                var terrainGo = GameObject.Find("PlanD_MacroTerrainPlane");
                var terrainMr = terrainGo != null ? terrainGo.GetComponent<MeshRenderer>() : null;
                Debug.Log($"[NightShadowCheck] URP={(activeUrp != null ? activeUrp.name : "null")} sysShad={SystemInfo.supportsShadows} shadowDist={(activeUrp != null ? activeUrp.shadowDistance : -1f)} cascades={(activeUrp != null ? activeUrp.shadowCascadeCount : -1)} res={(activeUrp != null ? activeUrp.mainLightShadowmapResolution : -1)} supportsShadow={(activeUrp != null && activeUrp.supportsMainLightShadows)} qLvl={QualitySettings.GetQualityLevel()} qShad={QualitySettings.shadows} sunShadows={(sun != null ? sun.shadows.ToString() : "null")} sunStr={(sun != null ? sun.shadowStrength : -1f)} activeCasters={activeCasters} terrainRecv={(terrainMr != null && terrainMr.receiveShadows)} terrainSh={(terrainMr != null && terrainMr.sharedMaterial != null ? terrainMr.sharedMaterial.shader.name : "null")}");
                RenderSettings.ambientSkyColor = new Color(0.149f, 0.239f, 0.431f, 1f);     // #263D6E
                RenderSettings.ambientEquatorColor = new Color(0.118f, 0.196f, 0.361f, 1f); // #1E325C
                RenderSettings.ambientGroundColor = new Color(0.078f, 0.125f, 0.231f, 1f);  // #14203B
                RenderSettings.ambientIntensity = 1.0f;
                if (colorAdj != null)
                {
                    colorAdj.colorFilter.Override(new Color(0.863f, 0.910f, 1.0f, 1f)); // #DCE8FF
                    colorAdj.contrast.Override(10f);
                }
                applyNightVisuals(true);

                RenderCameraToPng(
                    Path.Combine(outDir, "Stage1_Panorama_Night.png"),
                    1080, 1920,
                    new Vector3(0f, 74f, -62f),
                    new Vector3(0f, 0.2f, 0f),
                    38f
                );

                RenderCameraToPng(
                    Path.Combine(outDir, "Stage1_Closeup_Windmill_NightLantern.png"),
                    1280, 960,
                    new Vector3(-1.5f, 16.5f, -4.5f),
                    new Vector3(8.5f, 2.0f, 17.5f),
                    42f
                );

                RenderCameraToPng(
                    Path.Combine(outDir, "Stage1_Closeup_B10_Night.png"),
                    1280, 960,
                    new Vector3(-1.2f, 4.8f, 7.6f),
                    new Vector3(2.0f, 1.5f, 12.2f),
                    38f
                );
            }
            finally
            {
                if (sun != null)
                {
                    sun.intensity = origInt;
                    sun.color = origCol;
                    sun.shadowStrength = origShadowStr;
                    sun.transform.rotation = origRot;
                }
                RenderSettings.ambientSkyColor = origSky;
                RenderSettings.ambientEquatorColor = origEq;
                RenderSettings.ambientGroundColor = origGrd;
                RenderSettings.ambientIntensity = origAmbInt;
                if (colorAdj != null)
                {
                    colorAdj.colorFilter.Override(origFilter);
                    colorAdj.contrast.Override(origContrast);
                }
                applyNightVisuals(false);
            }

            // Daytime Panorama rendered after night pass so batchmode SRP/shader buffers are fully warmed up
            RenderCameraToPng(
                Path.Combine(outDir, "Stage1_Panorama_Day.png"),
                1080, 1920,
                new Vector3(0f, 74f, -62f),
                new Vector3(0f, 0.2f, 0f),
                38f
            );

            Debug.Log($"[Stage1AssetPipeline] Captured Day & Night Panoramas + B10 Closeup (GlowSpots={nightNodes.Count}, GlassSlots={glassSlots.Count})");
        }

        private static GameObject PlacePreviewPrefab(string prefabName, Vector3 pos, Transform parent)
        {
            string path = $"{PrefabsDir}/{prefabName}.prefab";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            return go;
        }

        private static void RenderCameraToPng(string filePath, int width, int height, Vector3 camPos, Vector3 lookAt, float fov)
        {
            var camGo = new GameObject("TempPreviewCam");
            var cam = camGo.AddComponent<Camera>();
            var uacd = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            uacd.renderPostProcessing = true;
            uacd.renderShadows = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.81f, 0.91f, 1.0f, 1f);
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 200f;
            cam.transform.position = camPos;
            cam.transform.LookAt(lookAt);

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            cam.Render();

            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(filePath, tex.EncodeToPNG());

            RenderTexture.active = prev;
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(camGo);
        }

        private static void ApplyImportRules()
        {
            foreach (var spec in Specs)
            {
                string albedoPath = $"{ModelsDir}/{spec.Id}_Albedo.png";
                var tImp = AssetImporter.GetAtPath(albedoPath) as TextureImporter;
                if (tImp != null)
                {
                    tImp.sRGBTexture = true;
                    tImp.mipmapEnabled = false;
                    tImp.isReadable = false;
                    tImp.wrapMode = TextureWrapMode.Clamp;
                    tImp.maxTextureSize = spec.TexSize;
                    SetPlatformAstc(tImp, "Android", spec.TexSize);
                    SetPlatformAstc(tImp, "WebGL", spec.TexSize);
                    tImp.SaveAndReimport();
                }

                string fbxPath = $"{ModelsDir}/{spec.Id}.fbx";
                var mImp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (mImp != null)
                {
                    mImp.bakeAxisConversion = true;
                    mImp.isReadable = true; // Temporarily readable for bounds/decimation check
                    mImp.materialImportMode = ModelImporterMaterialImportMode.None;
                    mImp.importAnimation = false;
                    mImp.SaveAndReimport();
                }
            }
        }

        private static void SetPlatformAstc(TextureImporter imp, string platform, int size)
        {
            var ps = imp.GetPlatformTextureSettings(platform);
            ps.overridden = true;
            ps.maxTextureSize = size;
            ps.format = TextureImporterFormat.ASTC_6x6;
            imp.SetPlatformTextureSettings(ps);
        }

        private static string BuildNormalizedPrefab(AssetSpec spec, string fbxPath, string albedoPath, out int actualTris)
        {
            actualTris = 0;
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null) return "";

            Shader toon = Shader.Find("CozyMow/CozyLowPolyToon") ?? Shader.Find("Universal Render Pipeline/Lit");
            string matPath = $"{MaterialsDir}/MAT_{spec.Id}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(toon) { name = $"MAT_{spec.Id}" };
                AssetDatabase.CreateAsset(mat, matPath);
                mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            }
            else if (mat.shader != toon)
            {
                mat.shader = toon;
            }
            mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_ShadowColor")) mat.SetColor("_ShadowColor", new Color(0.620f, 0.651f, 0.784f, 1f));
            if (mat.HasProperty("_ShadowThreshold")) mat.SetFloat("_ShadowThreshold", 0.48f);
            if (mat.HasProperty("_ShadowSmoothness")) mat.SetFloat("_ShadowSmoothness", 0.16f);
            if (mat.HasProperty("_ContactAOStrength")) mat.SetFloat("_ContactAOStrength", 0.09f);
            if (mat.HasProperty("_ContactAOHeight")) mat.SetFloat("_ContactAOHeight", 0.25f);
            if (mat.HasProperty("_EnableRim")) mat.SetFloat("_EnableRim", 0f);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            if (tex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);

            // Empty root at (0,0,0) with Rotation=(0,0,0) per AGENTS.md
            var root = new GameObject(spec.PrefabName);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            model.name = "Model";
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localScale = Vector3.one;
            // Preserve native upright axis rotation by multiplying Yaw * fbxRotation
            model.transform.localRotation = Quaternion.Euler(0f, spec.YawDeg, 0f) * model.transform.localRotation;

            // IRON LAW 8 (2026-12-21): ZERO extra decimation outside Meshy! Keep native Meshy mesh intact.
            var mfs = model.GetComponentsInChildren<MeshFilter>(true);
            foreach (var mf in mfs)
            {
                if (mf.sharedMesh == null) continue;
                actualTris += mf.sharedMesh.triangles.Length / 3;
            }

            // Compute bounds and scale to metric TargetMeters
            Bounds b = CalculateBounds(model);
            if (b.size.x > 0.0001f && b.size.y > 0.0001f && b.size.z > 0.0001f)
            {
                float sx = spec.TargetMeters.x > 0f ? spec.TargetMeters.x / b.size.x : 0f;
                float sy = spec.TargetMeters.y > 0f ? spec.TargetMeters.y / b.size.y : 0f;
                float sz = spec.TargetMeters.z > 0f ? spec.TargetMeters.z / b.size.z : 0f;

                Vector3 scaleVec;
                if (sx > 0f && sy > 0f && sz > 0f) scaleVec = new Vector3(sx, sy, sz);
                else
                {
                    float uniform = sy > 0f ? sy : (sz > 0f ? sz : (sx > 0f ? sx : 1f));
                    scaleVec = new Vector3(uniform, uniform, uniform);
                }
                model.transform.localScale = Vector3.Scale(model.transform.localScale, scaleVec);
                Physics.SyncTransforms();
                b = CalculateBounds(model);
                model.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
            }

            int outlinedLayer = LayerMask.NameToLayer("Outlined");
            if (outlinedLayer < 0) outlinedLayer = 0;

            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
                r.shadowCastingMode = spec.CastShadows
                    ? UnityEngine.Rendering.ShadowCastingMode.On
                    : UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = true;
                if (spec.OutlineWidth > 0f) r.gameObject.layer = outlinedLayer;
            }

            if (spec.Id == "B10_LanternPost")
            {
                ApplyB10LanternSocketsAndGlassSplit(root, model, mat, albedoPath);
            }

            if (spec.IsStatic)
            {
                GameObjectUtility.SetStaticEditorFlags(root, StaticEditorFlags.BatchingStatic);
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            }

            string prefabPath = $"{PrefabsDir}/{spec.PrefabName}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);

            // Lock Read/Write OFF on FBX AFTER SaveAsPrefabAsset so PrefabInstance children are never invalidated
            var mImp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (mImp != null && mImp.isReadable)
            {
                mImp.isReadable = false;
                mImp.SaveAndReimport();
            }
            return prefabPath;
        }

        public static void EnsureLanternGlassMaterials(out Material matDay, out Material matNight)
        {
            const string resMatDir = "Assets/_Game/Resources/Materials";
            Directory.CreateDirectory(resMatDir);

            string dayPath = $"{resMatDir}/Mat_LanternGlass_Day.mat";
            matDay = AssetDatabase.LoadAssetAtPath<Material>(dayPath);
            if (matDay == null)
            {
                Shader shDay = Shader.Find("CozyMow/CozyLowPolyToon") ?? Shader.Find("Universal Render Pipeline/Lit");
                matDay = new Material(shDay) { name = "Mat_LanternGlass_Day" };
                if (matDay.HasProperty("_BaseColor")) matDay.SetColor("_BaseColor", new Color(0.95f, 0.92f, 0.80f, 1f));
                if (matDay.HasProperty("_ShadowColor")) matDay.SetColor("_ShadowColor", new Color(0.75f, 0.78f, 0.86f, 1f));
                if (matDay.HasProperty("_ContactAOStrength")) matDay.SetFloat("_ContactAOStrength", 0f);
                matDay.enableInstancing = true;
                AssetDatabase.CreateAsset(matDay, dayPath);
                matDay = AssetDatabase.LoadAssetAtPath<Material>(dayPath);
            }

            string nightPath = $"{resMatDir}/Mat_LanternGlass_Night.mat";
            matNight = AssetDatabase.LoadAssetAtPath<Material>(nightPath);
            if (matNight == null)
            {
                Shader shNight = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                matNight = new Material(shNight) { name = "Mat_LanternGlass_Night" };
                if (matNight.HasProperty("_BaseColor")) matNight.SetColor("_BaseColor", new Color(1.0f, 0.878f, 0.510f, 1f)); // #FFE082
                if (matNight.HasProperty("_Color")) matNight.SetColor("_Color", new Color(1.0f, 0.878f, 0.510f, 1f));
                matNight.enableInstancing = true;
                AssetDatabase.CreateAsset(matNight, nightPath);
                matNight = AssetDatabase.LoadAssetAtPath<Material>(nightPath);
            }
        }

        private static void ApplyB10LanternSocketsAndGlassSplit(GameObject root, GameObject model, Material baseMat, string albedoPath)
        {
            EnsureLanternGlassMaterials(out Material matGlassDay, out _);

            var mf = model.GetComponentInChildren<MeshFilter>(true);
            var mr = model.GetComponentInChildren<MeshRenderer>(true);
            if (mf == null || mf.sharedMesh == null || mr == null) return;

            Mesh src = mf.sharedMesh;
            Vector3[] verts = src.vertices;
            Vector2[] uvs = src.uv;
            int[] tris = src.triangles;
            if (verts == null || tris == null || tris.Length < 3) return;

            Texture2D tmpTex = null;
            if (File.Exists(albedoPath))
            {
                tmpTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                ImageConversion.LoadImage(tmpTex, File.ReadAllBytes(albedoPath));
            }

            var bodyTris = new List<int>(tris.Length);
            var glassTris = new List<int>();
            Bounds glassBounds = new Bounds();
            bool hasGlass = false;

            for (int i = 0; i < tris.Length; i += 3)
            {
                int i0 = tris[i], i1 = tris[i + 1], i2 = tris[i + 2];
                Vector3 cLocal = (verts[i0] + verts[i1] + verts[i2]) / 3f;
                Vector3 cRoot = root.transform.InverseTransformPoint(mf.transform.TransformPoint(cLocal));
                float horiz = Mathf.Sqrt(cRoot.x * cRoot.x + cRoot.z * cRoot.z);

                float lum = 0f;
                if (tmpTex != null && uvs != null && uvs.Length == verts.Length)
                {
                    Vector2 uvC = (uvs[i0] + uvs[i1] + uvs[i2]) / 3f;
                    Color col = tmpTex.GetPixelBilinear(uvC.x, uvC.y);
                    lum = 0.299f * col.r + 0.587f * col.g + 0.114f * col.b;
                }

                // Glass panes sit in the hanging lantern (y > 1.3m, offset from pole axis horiz > 0.14m) and have bright cream albedo
                if (cRoot.y > 1.3f && horiz > 0.14f && lum > 0.55f)
                {
                    glassTris.Add(i0);
                    glassTris.Add(i1);
                    glassTris.Add(i2);
                    Vector3 p0 = root.transform.InverseTransformPoint(mf.transform.TransformPoint(verts[i0]));
                    Vector3 p1 = root.transform.InverseTransformPoint(mf.transform.TransformPoint(verts[i1]));
                    Vector3 p2 = root.transform.InverseTransformPoint(mf.transform.TransformPoint(verts[i2]));
                    if (!hasGlass) { glassBounds = new Bounds(p0, Vector3.zero); hasGlass = true; }
                    else glassBounds.Encapsulate(p0);
                    glassBounds.Encapsulate(p1);
                    glassBounds.Encapsulate(p2);
                }
                else
                {
                    bodyTris.Add(i0);
                    bodyTris.Add(i1);
                    bodyTris.Add(i2);
                }
            }

            if (tmpTex != null) UnityEngine.Object.DestroyImmediate(tmpTex);

            if (glassTris.Count > 0)
            {
                Mesh splitMesh = new Mesh { name = "B10_LanternPost_Split" };
                splitMesh.vertices = verts;
                if (src.normals != null && src.normals.Length == verts.Length) splitMesh.normals = src.normals;
                if (src.tangents != null && src.tangents.Length == verts.Length) splitMesh.tangents = src.tangents;
                if (uvs != null && uvs.Length == verts.Length) splitMesh.uv = uvs;
                if (src.uv2 != null && src.uv2.Length == verts.Length) splitMesh.uv2 = src.uv2;
                splitMesh.subMeshCount = 2;
                splitMesh.SetTriangles(bodyTris, 0);
                splitMesh.SetTriangles(glassTris, 1);
                splitMesh.RecalculateBounds();

                Directory.CreateDirectory(MeshesDir);
                string splitPath = $"{MeshesDir}/B10_LanternPost_Split.asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(splitPath);
                if (existing != null)
                {
                    existing.Clear();
                    EditorUtility.CopySerialized(splitMesh, existing);
                    existing.name = splitMesh.name;
                    EditorUtility.SetDirty(existing);
                    splitMesh = existing;
                }
                else
                {
                    AssetDatabase.CreateAsset(splitMesh, splitPath);
                    splitMesh = AssetDatabase.LoadAssetAtPath<Mesh>(splitPath);
                }

                mf.sharedMesh = splitMesh;
                mr.sharedMaterials = new Material[] { baseMat, matGlassDay };
                Debug.Log($"[Stage1AssetPipeline] B10 split Mat_LanternGlass: bodyTris={bodyTris.Count / 3}, glassTris={glassTris.Count / 3}, center={glassBounds.center}");
            }
            else
            {
                Debug.LogWarning("[Stage1AssetPipeline] B10 glass tris not detected; fallback center used.");
                glassBounds = new Bounds(new Vector3(0f, 1.92f, 0.38f), new Vector3(0.22f, 0.28f, 0.22f));
            }

            // Pre-embed Rule-7 Empty Sockets as direct children of root (Scale = 1,1,1)
            var sockCenter = new GameObject("Socket_LanternCenter");
            sockCenter.transform.SetParent(root.transform, false);
            sockCenter.transform.localPosition = glassBounds.center;
            sockCenter.transform.localRotation = Quaternion.identity;
            sockCenter.transform.localScale = Vector3.one;

            var sockGlow = new GameObject("Socket_GroundGlow");
            sockGlow.transform.SetParent(root.transform, false);
            sockGlow.transform.localPosition = new Vector3(glassBounds.center.x, 0.02f, glassBounds.center.z);
            sockGlow.transform.localRotation = Quaternion.identity;
            sockGlow.transform.localScale = Vector3.one;
        }

        public static void RebuildB10LanternWithSocketsAndGlass()
        {
            var spec = Array.Find(Specs, s => s.Id == "B10_LanternPost");
            if (string.IsNullOrEmpty(spec.Id)) return;
            string fbxPath = $"{ModelsDir}/{spec.Id}.fbx";
            string albedoPath = $"{ModelsDir}/{spec.Id}_Albedo.png";
            var mImp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (mImp != null && !mImp.isReadable)
            {
                mImp.isReadable = true;
                mImp.SaveAndReimport();
            }
            BuildNormalizedPrefab(spec, fbxPath, albedoPath, out int tris);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            // AGENTS.md 铁律：严禁经任何入口整体重建 Stage1_Ranch.scene（会洗掉手动调好的布局）。
            // 仅重建 B10 预制体；如需把新灯笼放进场景，请在场景里手动增量替换。
            Debug.Log($"[Stage1AssetPipeline] Rebuilt PF_B10_LanternPost with Mat_LanternGlass + Rule-7 Sockets (tris={tris}). 场景未动：请手动拖入新预制体。");
        }

        [MenuItem("CozyMow/增量更新 Batch1 Meshy 预制体 (F02拆件+5顶职业帽+A10苹果树)")]
        public static void IncrementalUpdateBatch1Meshy()
        {
            Directory.CreateDirectory(ModelsDir);
            Directory.CreateDirectory(MaterialsDir);
            Directory.CreateDirectory(MeshesDir);
            Directory.CreateDirectory(PrefabsDir);

            string[] batchIds =
            {
                "F02_CombineHarvester",
                "G01_Hat_Cashier",
                "G01_Hat_Chicken",
                "G01_Hat_Cow",
                "G01_Hat_Mechanic",
                "G01_Hat_Sheep",
                "A10_AppleTree",
            };

            AssetDatabase.Refresh();
            var sb = new StringBuilder();
            sb.AppendLine("ID | PrefabPath | ActualTris | BudgetTris | Status");

            foreach (string id in batchIds)
            {
                var spec = Array.Find(Specs, s => s.Id == id);
                if (string.IsNullOrEmpty(spec.Id)) continue;

                string albedoPath = $"{ModelsDir}/{spec.Id}_Albedo.png";
                var tImp = AssetImporter.GetAtPath(albedoPath) as TextureImporter;
                if (tImp != null)
                {
                    tImp.sRGBTexture = true;
                    tImp.mipmapEnabled = false;
                    tImp.isReadable = false;
                    tImp.wrapMode = TextureWrapMode.Clamp;
                    tImp.maxTextureSize = spec.TexSize;
                    SetPlatformAstc(tImp, "Android", spec.TexSize);
                    SetPlatformAstc(tImp, "WebGL", spec.TexSize);
                    SetPlatformAstc(tImp, "iPhone", spec.TexSize);
                    tImp.SaveAndReimport();
                }

                string fbxPath = $"{ModelsDir}/{spec.Id}.fbx";
                var mImp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (mImp != null)
                {
                    mImp.bakeAxisConversion = true;
                    mImp.meshCompression = ModelImporterMeshCompression.Off;
                    mImp.isReadable = false;
                    mImp.materialImportMode = ModelImporterMaterialImportMode.None;
                    mImp.importAnimation = false;
                    mImp.SaveAndReimport();
                }

                if (!File.Exists(fbxPath))
                {
                    sb.AppendLine($"{spec.Id} | MISSING | 0 | {spec.BudgetTris} | SKIPPED");
                    continue;
                }

                string prefabPath = BuildNormalizedPrefab(spec, fbxPath, albedoPath, out int actualTris);
                string status = actualTris <= Mathf.CeilToInt(spec.BudgetTris * 1.15f) ? "PASS" : "OVER_BUDGET";
                sb.AppendLine($"{spec.Id} | {prefabPath} | {actualTris} | {spec.BudgetTris} | {status}");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Stage1AssetPipeline.IncrementalUpdateBatch1Meshy]\n" + sb.ToString());
        }

        private static Bounds CalculateBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        /// <summary>
        /// Simple grid vertex-clustering decimator for Low-Poly meshes that exceed budget.
        /// Preserves UVs and sharp flat-shaded look without external dependencies.
        /// </summary>
        private static Mesh DecimateByVertexClustering(Mesh src, int targetTris)
        {
            Vector3[] verts = src.vertices;
            Vector2[] uvs = src.uv;
            int[] tris = src.triangles;
            Bounds b = src.bounds;
            Vector3 size = Vector3.Max(b.size, Vector3.one * 0.001f);

            // Binary-search grid resolution N so resulting triangle count <= targetTris
            int bestN = 6;
            int[] bestTris = tris;
            Vector3[] bestVerts = verts;
            Vector2[] bestUvs = uvs;

            int lo = 3, hi = 32;
            while (lo <= hi)
            {
                int mid = (lo + hi) / 2;
                var cellMap = new Dictionary<long, int>();
                var newVerts = new List<Vector3>();
                var newUvs = new List<Vector2>();
                var counts = new List<int>();
                int[] remap = new int[verts.Length];

                for (int i = 0; i < verts.Length; i++)
                {
                    Vector3 norm = new Vector3(
                        (verts[i].x - b.min.x) / size.x,
                        (verts[i].y - b.min.y) / size.y,
                        (verts[i].z - b.min.z) / size.z);
                    int ix = Mathf.Clamp(Mathf.FloorToInt(norm.x * mid), 0, mid);
                    int iy = Mathf.Clamp(Mathf.FloorToInt(norm.y * mid), 0, mid);
                    int iz = Mathf.Clamp(Mathf.FloorToInt(norm.z * mid), 0, mid);
                    long key = ((long)ix << 40) | ((long)iy << 20) | (long)iz;
                    if (!cellMap.TryGetValue(key, out int cid))
                    {
                        cid = newVerts.Count;
                        cellMap[key] = cid;
                        newVerts.Add(verts[i]);
                        newUvs.Add(uvs != null && i < uvs.Length ? uvs[i] : Vector2.zero);
                        counts.Add(1);
                    }
                    else
                    {
                        newVerts[cid] += verts[i];
                        if (uvs != null && i < uvs.Length) newUvs[cid] += uvs[i];
                        counts[cid]++;
                    }
                    remap[i] = cid;
                }
                for (int c = 0; c < newVerts.Count; c++)
                {
                    newVerts[c] /= counts[c];
                    newUvs[c] /= counts[c];
                }

                var outTris = new List<int>(tris.Length);
                for (int i = 0; i < tris.Length; i += 3)
                {
                    int a = remap[tris[i]];
                    int bIdx = remap[tris[i + 1]];
                    int cIdx = remap[tris[i + 2]];
                    if (a != bIdx && bIdx != cIdx && cIdx != a)
                    {
                        outTris.Add(a);
                        outTris.Add(bIdx);
                        outTris.Add(cIdx);
                    }
                }

                int triCount = outTris.Count / 3;
                if (triCount <= targetTris)
                {
                    bestN = mid;
                    bestTris = outTris.ToArray();
                    bestVerts = newVerts.ToArray();
                    bestUvs = newUvs.ToArray();
                    lo = mid + 1;
                }
                else
                {
                    hi = mid - 1;
                }
            }

            var mesh = new Mesh();
            mesh.name = src.name + "_LowPoly";
            mesh.vertices = bestVerts;
            mesh.uv = bestUvs;
            mesh.triangles = bestTris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void BuildA12AnimalFarmPads(StringBuilder report)
        {
            Shader toon = Shader.Find("CozyMow/CozyLowPolyToon") ?? Shader.Find("Universal Render Pipeline/Lit");
            Material CreatePadMat(string name, Color color)
            {
                var m = new Material(toon);
                m.name = name;
                m.SetColor("_BaseColor", color);
                if (m.HasProperty("_ShadowColor")) m.SetColor("_ShadowColor", new Color(0.620f, 0.651f, 0.784f, 1f));
                if (m.HasProperty("_ShadowThreshold")) m.SetFloat("_ShadowThreshold", 0.48f);
                if (m.HasProperty("_ShadowSmoothness")) m.SetFloat("_ShadowSmoothness", 0.16f);
                if (m.HasProperty("_ContactAOStrength")) m.SetFloat("_ContactAOStrength", 0f);
                if (m.HasProperty("_EnableRim")) m.SetFloat("_EnableRim", 0f);
                m.enableInstancing = true;
                string p = $"{MaterialsDir}/{name}.mat";
                if (File.Exists(p)) AssetDatabase.DeleteAsset(p);
                AssetDatabase.CreateAsset(m, p);
                return AssetDatabase.LoadAssetAtPath<Material>(p);
            }

            // Shared palette variants: Chicken sandy-dirt (#DFC599) and Sheep/Cow pasture grass (#85C44E)
            var matChickenSand = CreatePadMat("MAT_A12_ChickenSand", new Color(0.875f, 0.773f, 0.600f, 1f));
            var matPastureGrass = CreatePadMat("MAT_A12_PastureGrass", new Color(0.522f, 0.769f, 0.306f, 1f));

            var levels = new (string tag, float width, float depth)[]
            {
                ("LV1", 8.0f, 5.0f),
                ("LV2", 12.0f, 5.5f),
                ("LV3", 16.0f, 6.0f),
            };

            foreach (var (tag, w, d) in levels)
            {
                // Chamfered 16-Tris flat low-poly pad anchored at East edge (X=0) extending Westward (-X), Y=+0.02m
                Mesh padMesh = CreateChamferedPadMesh($"Mesh_A12_Pad_{tag}", w, d, 0.45f);
                string meshPath = $"{MeshesDir}/Mesh_A12_Pad_{tag}.asset";
                if (File.Exists(meshPath)) AssetDatabase.DeleteAsset(meshPath);
                AssetDatabase.CreateAsset(padMesh, meshPath);
                padMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);

                foreach (var (variant, mat) in new[] { ("Chicken", matChickenSand), ("Pasture", matPastureGrass) })
                {
                    string prefabName = $"PF_A12_AnimalPad_{variant}_{tag}";
                    var go = new GameObject(prefabName);
                    var mf = go.AddComponent<MeshFilter>();
                    mf.sharedMesh = padMesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = mat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = true;
                    GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);

                    string pPath = $"{PrefabsDir}/{prefabName}.prefab";
                    PrefabUtility.SaveAsPrefabAsset(go, pPath);
                    UnityEngine.Object.DestroyImmediate(go);
                    report.AppendLine($"A12_{variant}_{tag} | {meshPath} | {pPath} | {padMesh.triangles.Length / 3} | 12-30 | PASS");
                }
            }
        }

        /// <summary>
        /// Creates a 16-triangle chamfered rectangular pad anchored at East edge (X=0) extending West (-X), at Y=+0.02m.
        /// </summary>
        private static Mesh CreateChamferedPadMesh(string name, float width, float depth, float chamfer)
        {
            float c = Mathf.Min(chamfer, width * 0.25f, depth * 0.25f);
            float y = 0.02f;
            float xE = 0f;
            float xW = -width;
            float zN = depth * 0.5f;
            float zS = -depth * 0.5f;

            // Center + 8 perimeter vertices (octagon-chamfered rectangle) -> 8 fan triangles + 8 skirt/bevel or flat 16 tris (2x4 grid + chamfer)
            // Let's build 16 triangles cleanly on a flat plane (with 4x2 internal split + 4 chamfered corners = 16 tris)
            var verts = new Vector3[]
            {
                new Vector3((xE + xW) * 0.5f, y, 0f),        // 0 center
                new Vector3(xE, y, zN - c),                  // 1 EN
                new Vector3(xE - c, y, zN),                  // 2 NE
                new Vector3((xE + xW) * 0.5f, y, zN),        // 3 N mid
                new Vector3(xW + c, y, zN),                  // 4 NW
                new Vector3(xW, y, zN - c),                  // 5 WN
                new Vector3(xW, y, 0f),                      // 6 W mid
                new Vector3(xW, y, zS + c),                  // 7 WS
                new Vector3(xW + c, y, zS),                  // 8 SW
                new Vector3((xE + xW) * 0.5f, y, zS),        // 9 S mid
                new Vector3(xE - c, y, zS),                  // 10 SE
                new Vector3(xE, y, zS + c),                  // 11 ES
                new Vector3(xE, y, 0f),                      // 12 E mid
            };

            // 12 triangles around center, clockwise from +Y so normals point upward (0, +1, 0)
            var tris = new int[]
            {
                0, 2, 1,
                0, 3, 2,
                0, 4, 3,
                0, 5, 4,
                0, 6, 5,
                0, 7, 6,
                0, 8, 7,
                0, 9, 8,
                0, 10, 9,
                0, 11, 10,
                0, 12, 11,
                0, 1, 12,
            };

            var uvs = new Vector2[verts.Length];
            for (int i = 0; i < verts.Length; i++)
            {
                uvs[i] = new Vector2((verts[i].x - xW) / width, (verts[i].z - zS) / depth);
            }

            var mesh = new Mesh { name = name, vertices = verts, uv = uvs, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
#endif
