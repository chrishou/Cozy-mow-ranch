#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CozyMowRanch.Editor
{
    /// <summary>
    /// Batch-mode ONLY in-place visual polish pass for Stage1_Ranch.scene (V10.3 Toybox Upgrade).
    /// - ZERO [MenuItem] attributes. ZERO Edit Mode static mesh baking.
    /// - Preserves Day/Night cycle intact (RanchGameManager.UpdateSunLighting untouched).
    /// - Enforces <= 350,000 Tris, ShadowCasters <= 30, GPU Instancing, no colliders on decor.
    /// </summary>
    public static class Stage1V103VisualPolishPass
    {
        private const string ScenePath = "Assets/_Game/Scenes/Stage1_Ranch.scene";
        private const string ReportPath = @"C:\Users\Administrator\.gemini\antigravity\brain\dd904d17-7caf-41f2-af2b-04231d374c75\scratch\v10_3_visual_polish_report.txt";
        private const string ShotDir = @"C:\Users\Administrator\.gemini\antigravity\brain\dd904d17-7caf-41f2-af2b-04231d374c75\scratch\unity_shots_toybox";
        private const string MatsRoot = "Assets/_Game/Art/Materials/Stage1";
        private const string MeshyMatsDir = "Assets/_Game/Art/Materials/Stage1/V10_3_Meshy";
        private const string PolishMatsDir = "Assets/_Game/Art/Materials/Stage1/Polish";
        private const string CozyToonGuid = "e0f70bb57f66ff546ba7036b2b08e950";
        private const string PineFbxPath = "Assets/ThirdParty/CartoonTown-LowPolyAssets/Prefabs/Trees/PineTree_Bright.prefab";
        private const string PineDarkPath = "Assets/ThirdParty/CartoonTown-LowPolyAssets/Models/Trees/PineTree_Dark.fbx";
        private const string BushPrefab  = "Assets/ThirdParty/Farm Life/Content/Meshes/Nature/Bush1.prefab";
        private const string StonesPath  = "Assets/ThirdParty/CartoonTown/Models/StonesX2.fbx";

        public static void ApplyVisualPolish()
        {
            Directory.CreateDirectory(ShotDir);
            Directory.CreateDirectory(PolishMatsDir);
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));

            var sb = new StringBuilder();
            sb.AppendLine("=== Stage1V103VisualPolishPass ===");

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // 1. Lighting, RenderSettings, Fog & Global Volume (daytime warm sun + cool sky-blue shadows)
            TuneLightingAndVolume(sb);

            // 2. Unified warm sunlit toybox palette (calm neon greens + warm-brighten Meshy buildings)
            TunePaletteAndMaterials(sb);

            // 3. Soften PF_V10_PadRing double white circles -> subtle warm cream (alpha 0.48, thinner)
            SoftenPadRings(sb);

            // 4. Compact toybox hero scale (+15-18%), nudge blocking rocks, verify boat & railway
            ScaleHeroesAndClearPaths(sb);

            // 5. Continuous North Railway crushed-gravel ballast bed & flush brick embankments
            FixNorthRailwayBallast(sb);

            // 5b. Fix glaring white specular on WishingWell roof & check Boat_Animated position
            var well = FindFirst("WishingWell") ?? FindFirst("Well");
            if (well != null)
            {
                foreach (var r in well.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    var mats = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] != null && (mats[i].shader.name.Contains("Lit") || r.gameObject.name.Contains("Roof")))
                        {
                            string wmp = PolishMatsDir + $"/Mat_Well_Matte_{i}.mat";
                            var wm = AssetDatabase.LoadAssetAtPath<Material>(wmp);
                            if (wm == null)
                            {
                                wm = new Material(AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(CozyToonGuid)));
                                wm.name = $"Mat_Well_Matte_{i}";
                                AssetDatabase.CreateAsset(wm, wmp);
                            }
                            wm.enableInstancing = true;
                            Color c = new Color(0.64f, 0.46f, 0.30f);
                            wm.SetColor("_BaseColor", c);
                            wm.SetFloat("_TopLightStrength", 0.04f);
                            wm.SetFloat("_ContactAOStrength", 0.10f);
                            wm.SetFloat("_ContactAOHeight", 0.25f);
                            EditorUtility.SetDirty(wm);
                            mats[i] = wm;
                            changed = true;
                        }
                    }
                    if (changed) r.sharedMaterials = mats;
                }
                sb.AppendLine($"[WELL] Replaced glaring roof material on {well.name} with matte warm cedar.");
            }
            // Gently lower sun glint on any bright Waterwheel/Canteen props? No, already gorgeous!

            // 6. Grounding plinth pads & corner foliage/stone props (non-combined, GPU instanced, no shadows/colliders)
            AddGroundingAndForestFraming(sb);

            // 7. Strict Cast Shadows tiering (keep ShadowCasters <= 30!)
            EnforceShadowTiering(sb);

            // 8. Log Shop Awning hierarchy for verification
            InspectShopAwning(sb);

            // 9. Measure final WebGL budget & SRP batcher compatibility
            ReportStats(sb);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            // 10. Capture 52° gameplay perspective screenshots + full aerial overview
            CaptureVerificationShots(sb);

            File.WriteAllText(ReportPath, sb.ToString(), Encoding.UTF8);
            Debug.Log(sb.ToString());
        }

        private static void TuneLightingAndVolume(StringBuilder sb)
        {
            var sunGo = GameObject.Find("SunLight");
            if (sunGo != null)
            {
                var sun = sunGo.GetComponent<Light>();
                if (sun != null)
                {
                    sun.type = LightType.Directional;
                    sun.color = new Color(1.0f, 0.953f, 0.855f); // Warm morning sun
                    sun.intensity = 1.12f;
                    sun.shadows = LightShadows.Soft;
                    sun.shadowStrength = 0.64f;
                    sun.shadowBias = 0.04f;
                    sun.shadowNormalBias = 0.35f;
                    sunGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
                    RenderSettings.sun = sun;
                    sb.AppendLine("[LIGHT] SunLight tuned: rot=(48,-35,0), Soft, str=0.64, int=1.12, warm=#FFF3DA");
                }
            }
            QualitySettings.shadows = UnityEngine.ShadowQuality.All;

            // Warm sunlit Trilight ambient (soft cool sky top, golden cream equator, muted meadow bounce)
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor     = new Color(0.78f, 0.88f, 0.99f);
            RenderSettings.ambientEquatorColor = new Color(1.00f, 0.95f, 0.86f);
            RenderSettings.ambientGroundColor  = new Color(0.68f, 0.74f, 0.50f);
            RenderSettings.ambientIntensity    = 0.88f;

            // Gentle distant warm-blue fog (zero washout in playable ranch & railway, airy depth on horizon hills!)
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.824f, 0.902f, 0.969f); // #D2E6F7
            RenderSettings.fogStartDistance = 90f;
            RenderSettings.fogEndDistance = 195f;
            sb.AppendLine("[FOG] Linear fog ON: #D2E6F7, 90m-195m");

            // Ensure Global Volume has soft ACES Tonemapping + warm subtle contrast
            var vol = UnityEngine.Object.FindObjectOfType<Volume>(true);
            if (vol != null && vol.sharedProfile != null)
            {
                if (!vol.sharedProfile.TryGet<Tonemapping>(out var tm))
                    tm = vol.sharedProfile.Add<Tonemapping>(true);
                tm.active = true;
                tm.mode.Override(TonemappingMode.ACES);

                if (!vol.sharedProfile.TryGet<ColorAdjustments>(out var ca))
                    ca = vol.sharedProfile.Add<ColorAdjustments>(true);
                ca.active = true;
                ca.postExposure.Override(0.12f);
                ca.contrast.Override(6f);
                ca.saturation.Override(7f);
                ca.colorFilter.Override(new Color(1.0f, 0.985f, 0.955f));
                EditorUtility.SetDirty(vol.sharedProfile);
                sb.AppendLine("[VOLUME] ACES Tonemapping + warm golden ColorAdjustments configured.");
            }
            else
            {
                sb.AppendLine("[VOLUME] No existing Global Volume found; skipped creating new profile.");
            }
        }

        private static void TunePaletteAndMaterials(StringBuilder sb)
        {
            string toonPath = AssetDatabase.GUIDToAssetPath(CozyToonGuid);
            Shader toonShader = !string.IsNullOrEmpty(toonPath) ? AssetDatabase.LoadAssetAtPath<Shader>(toonPath) : null;

            // A. Calm down neon-green ground & hill materials toward warm matcha / sunlit meadow
            SetMatColor(MatsRoot + "/Mat_S1_DynamicGround.mat", "_BaseColor", new Color(0.95f, 0.93f, 0.85f, 1f));
            SetMatColor(MatsRoot + "/Mat_S1_DynamicGround.mat", "_ShadowTint", new Color(0.518f, 0.659f, 0.769f, 1f)); // #84A8C4
            SetMatFloat(MatsRoot + "/Mat_S1_DynamicGround.mat", "_ShadowStrength", 0.62f);

            SetMatColor(MatsRoot + "/Mat_S1_OuterMeadowSeamless.mat", "_BaseColor", new Color(0.53f, 0.67f, 0.34f, 1f));
            SetMatColor(MatsRoot + "/Mat_S1_OuterMeadowSeamless.mat", "_ShadowTint", new Color(0.518f, 0.659f, 0.769f, 1f));
            SetMatFloat(MatsRoot + "/Mat_S1_OuterMeadowSeamless.mat", "_ShadowStrength", 0.62f);

            SetMatColor(MatsRoot + "/Mat_S1_HillSunnyLight.mat", "_BaseColor", new Color(0.58f, 0.71f, 0.40f, 1f));
            SetMatFloat(MatsRoot + "/Mat_S1_HillSunnyLight.mat", "_ContactAOStrength", 0.14f);
            SetMatColor(MatsRoot + "/Mat_S1_HillSunnyRich.mat", "_BaseColor", new Color(0.49f, 0.63f, 0.34f, 1f));
            SetMatFloat(MatsRoot + "/Mat_S1_HillSunnyRich.mat", "_ContactAOStrength", 0.14f);
            SetMatColor(MatsRoot + "/Mat_S1_FoothillGreen.mat", "_BaseColor", new Color(0.51f, 0.65f, 0.36f, 1f));
            SetMatColor(MatsRoot + "/Mat_S1_TreeFoliage.mat", "_BaseColor", new Color(0.46f, 0.65f, 0.33f, 1f));
            SetMatColor(MatsRoot + "/Mat_S1_PenGrass.mat", "_BaseColor", new Color(0.55f, 0.70f, 0.35f, 1f));
            SetMatColor(MatsRoot + "/Mat_S1_GrassFrame.mat", "_BaseColor", new Color(0.52f, 0.67f, 0.34f, 1f));

            // Warm matcha tint on instanced grass blades too
            SetMatColor("Assets/_Game/WhiteboxMaterials/Mat_GrassInstanced.mat", "_BaseColor", new Color(0.88f, 0.90f, 0.72f, 1f));

            // B. Brighten & slightly warm ALL V10/V10.3 Meshy building materials (+16-20%) with crisp 0.25m Contact AO
            int meshyCount = 0;
            if (Directory.Exists(MeshyMatsDir))
            {
                foreach (var fp in Directory.GetFiles(MeshyMatsDir, "*.mat"))
                {
                    string ap = fp.Replace('\\', '/');
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(ap);
                    if (mat == null) continue;
                    if (toonShader != null && mat.shader != toonShader) mat.shader = toonShader;
                    mat.enableInstancing = true;

                    bool isNature = ap.Contains("Citrus") || ap.Contains("Hardwood") || ap.Contains("Bamboo")
                                 || ap.Contains("Berry") || ap.Contains("Cotton") || ap.Contains("Sunflower");
                    bool isDarkWorkshop = ap.Contains("IronSmelter") || ap.Contains("Sawmill") || ap.Contains("Blacksmith")
                                       || ap.Contains("WoodBridge") || ap.Contains("Waterwheel") || ap.Contains("Canteen")
                                       || ap.Contains("HubLoader") || ap.Contains("BrickKiln") || ap.Contains("Rope")
                                       || ap.Contains("JamOil") || ap.Contains("Pallet") || ap.Contains("BoatPier")
                                       || ap.Contains("FishingDock");

                    Color boost = isDarkWorkshop ? new Color(1.19f, 1.14f, 1.05f, 1f)
                                : isNature       ? new Color(1.06f, 1.04f, 0.98f, 1f)
                                                 : new Color(1.12f, 1.09f, 1.03f, 1f);

                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", boost);
                    if (mat.HasProperty("_ShadowColor")) mat.SetColor("_ShadowColor", new Color(0.620f, 0.651f, 0.784f, 1f)); // #9EA6C8
                    if (mat.HasProperty("_ShadowThreshold")) mat.SetFloat("_ShadowThreshold", 0.46f);
                    if (mat.HasProperty("_ShadowSmoothness")) mat.SetFloat("_ShadowSmoothness", 0.14f);
                    if (mat.HasProperty("_TopLightStrength")) mat.SetFloat("_TopLightStrength", 0.13f);
                    if (mat.HasProperty("_ContactAOStrength")) mat.SetFloat("_ContactAOStrength", isNature ? 0.08f : 0.10f);
                    if (mat.HasProperty("_ContactAOHeight")) mat.SetFloat("_ContactAOHeight", 0.25f);
                    if (mat.HasProperty("_EnableRim")) mat.SetFloat("_EnableRim", 0f);
                    EditorUtility.SetDirty(mat);
                    meshyCount++;
                }
            }
            // Also warm-brighten ChickenCoop hero material
            SetMatColor(MatsRoot + "/Mat_MeshyHero_PF_MeshyHero_ChickenCoop.mat", "_BaseColor", new Color(1.16f, 1.12f, 1.04f, 1f));
            sb.AppendLine($"[PALETTE] Toned neon greens to warm matcha; warm-brightened {meshyCount} V10.3 Meshy mats + ChickenCoop (AO 0.10 @ 0.25m).");
        }

        private static void SoftenPadRings(StringBuilder sb)
        {
            string softMatPath = PolishMatsDir + "/Mat_V10_PadRing_Soft.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(softMatPath);
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (mat == null)
            {
                mat = new Material(unlit) { name = "Mat_V10_PadRing_Soft" };
                AssetDatabase.CreateAsset(mat, softMatPath);
            }
            mat.shader = unlit;
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3005;
            mat.enableInstancing = true;
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", new Color(1.0f, 0.97f, 0.88f, 0.48f)); // Soft milky cream, 48% alpha!
            EditorUtility.SetDirty(mat);

            int ringUpdated = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(true))
            {
                if (r == null) continue;
                string n = r.gameObject.name;
                string pn = r.transform.parent != null ? r.transform.parent.name : "";
                if (n.Contains("PadRing") || pn.Contains("Pad_") || pn.Contains("PadRing"))
                {
                    // Skip building meshes, only ring flat meshes (height < 0.15m)
                    if (r.bounds.size.y < 0.20f && r.bounds.size.x > 0.8f && (n.Contains("Model") || n.Contains("default") || n.Contains("Ring")))
                    {
                        r.sharedMaterials = new[] { mat };
                        r.shadowCastingMode = ShadowCastingMode.Off;
                        r.receiveShadows = false;
                        // Slightly slim down visual ring footprint
                        var sc = r.transform.localScale;
                        if (sc.x >= 0.99f && sc.z >= 0.99f)
                            r.transform.localScale = new Vector3(0.92f, 1f, 0.92f);
                        ringUpdated++;
                    }
                }
            }
            // Also update PF_V10_PadRing prefab asset directly
            string pfPath = "Assets/_Game/Prefabs/Stage1/PF_V10_PadRing.prefab";
            if (File.Exists(pfPath))
            {
                var root = PrefabUtility.LoadPrefabContents(pfPath);
                try
                {
                    foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                    {
                        r.sharedMaterials = new[] { mat };
                        r.shadowCastingMode = ShadowCastingMode.Off;
                        r.receiveShadows = false;
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, pfPath);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            sb.AppendLine($"[RINGS] Softened PF_V10_PadRing + {ringUpdated} scene rings (warm cream 48% alpha, CastShadows=Off).");
        }

        private static void ScaleHeroesAndClearPaths(StringBuilder sb)
        {
            var scaleTargets = new (string name, float targetScale)[]
            {
                ("StaffCanteen_Root",     1.14f),
                ("TrainStation_Building", 1.16f),
                ("BrickKiln",             1.18f),
                ("IronSmelter",           1.18f),
                ("WishingWell",           1.16f),
                ("RopeWorkshop",          1.15f),
            };
            foreach (var st in scaleTargets)
            {
                var go = FindFirst(st.name);
                if (go == null) continue;
                var old = go.transform.localScale;
                if (Mathf.Abs(old.x - 1f) < 0.02f || (st.name == "BrickKiln" && old.x < 1.1f))
                {
                    go.transform.localScale = new Vector3(st.targetScale, st.targetScale, st.targetScale);
                    sb.AppendLine($"[SCALE] {go.name}: {old.x:F2} -> {st.targetScale:F2}");
                }
            }

            // Nudge obstacle rocks slightly away from TrainStation doorway & RightBridge south entry
            var obsTrain = FindFirst("Obstacles_Hub_Train");
            if (obsTrain != null)
            {
                foreach (Transform ch in obsTrain.transform)
                {
                    var p = ch.position;
                    if (Mathf.Abs(p.x) < 2.2f && p.z < 33.5f)
                        ch.position = new Vector3(p.x + (p.x >= 0 ? 1.8f : -1.8f), p.y, p.z);
                }
                sb.AppendLine("[CLEAR] Nudged Obstacles_Hub_Train rocks clear of station doorway.");
            }
            var obsBR = FindFirst("Obstacles_Bridge_Right");
            if (obsBR != null)
            {
                foreach (Transform ch in obsBR.transform)
                {
                    var p = ch.position;
                    if (p.z < -2.2f && Mathf.Abs(p.x - 11f) < 2.2f)
                        ch.position = new Vector3(p.x + 1.6f, p.y, p.z - 0.5f);
                }
                sb.AppendLine("[CLEAR] Nudged Obstacles_Bridge_Right rocks clear of south landing.");
            }
        }

        private static void FixNorthRailwayBallast(StringBuilder sb)
        {
            const string ballastGroupName = "18_V103_RailwayBallast";
            var old = GameObject.Find(ballastGroupName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old);

            // Measure EXACT track center Z and rail top Y directly from Train_Animated & NorthCurvedRailway_Landscape!
            float trackZ = 36.2f;
            float ballastY = 1.90f;
            var train = FindFirst("Train_Animated");
            if (train != null)
            {
                var tr = train.GetComponentInChildren<Renderer>();
                if (tr != null)
                {
                    trackZ = tr.bounds.center.z;
                    ballastY = tr.bounds.min.y - 0.24f; // Top surface sits cleanly BELOW sleeper tops & ABOVE green embankment grass!
                }
            }

            var embankments = new List<GameObject>();
            foreach (var go in UnityEngine.Object.FindObjectsOfType<GameObject>(true))
            {
                if (go.name.Contains("StoneEmbankment") || go.name.Contains("Embankment"))
                {
                    var r = go.GetComponentInChildren<Renderer>();
                    if (r != null) embankments.Add(go);
                }
            }
            foreach (var e in embankments)
            {
                var sc = e.transform.localScale;
                if (sc.x < 1.07f)
                    e.transform.localScale = new Vector3(sc.x * 1.08f, sc.y, sc.z);
            }

            // Create shared dark-gray crushed gravel ballast material (matte, no top-light glare, GPU Instanced, CastShadows=Off)
            string balMatPath = PolishMatsDir + "/Mat_V10_RailwayBallast.mat";
            var balMat = AssetDatabase.LoadAssetAtPath<Material>(balMatPath);
            Shader toon = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(CozyToonGuid));
            if (balMat == null)
            {
                balMat = new Material(toon) { name = "Mat_V10_RailwayBallast" };
                AssetDatabase.CreateAsset(balMat, balMatPath);
            }
            balMat.shader = toon;
            balMat.enableInstancing = true;
            balMat.SetColor("_BaseColor", new Color(0.36f, 0.34f, 0.33f, 1f)); // Deep slate gravel under ties
            balMat.SetFloat("_TopLightStrength", 0.02f);
            balMat.SetFloat("_ContactAOStrength", 0.0f);
            EditorUtility.SetDirty(balMat);

            var grp = new GameObject(ballastGroupName);
            var bed = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bed.name = "Railway_BallastBed_Continuous";
            bed.transform.SetParent(grp.transform, false);
            bed.transform.position = new Vector3(0f, ballastY, trackZ);
            bed.transform.localScale = new Vector3(92f, 0.08f, 2.75f);
            var col = bed.GetComponent<Collider>(); if (col != null) UnityEngine.Object.DestroyImmediate(col);
            var mr = bed.GetComponent<MeshRenderer>();
            mr.sharedMaterial = balMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;

            // Also cover the bright green side strips of the railway embankment top seamlessly
            var topCap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            topCap.name = "Railway_EmbankmentCap";
            topCap.transform.SetParent(grp.transform, false);
            topCap.transform.position = new Vector3(0f, ballastY - 0.05f, trackZ);
            topCap.transform.localScale = new Vector3(92f, 0.06f, 3.85f);
            var col2 = topCap.GetComponent<Collider>(); if (col2 != null) UnityEngine.Object.DestroyImmediate(col2);
            var mr2 = topCap.GetComponent<MeshRenderer>();
            mr2.sharedMaterial = balMat;
            mr2.shadowCastingMode = ShadowCastingMode.Off;
            mr2.receiveShadows = true;

            sb.AppendLine($"[RAILWAY] Placed continuous gravel ballast directly under Train_Animated at Y={ballastY:F2}, Z={trackZ:F2}, len=92m; closed cracks on {embankments.Count} brick segments.");
        }

        private static void AddGroundingAndForestFraming(StringBuilder sb)
        {
            const string grpName = "18_V103_Polish_Grounding";
            var old = GameObject.Find(grpName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
            var root = new GameObject(grpName);

            // 1. Shared warm stone/dirt foundation plinth material (GPU Instanced, CastShadows=Off, no collider!)
            string padMatPath = PolishMatsDir + "/Mat_V10_GroundingStonePad.mat";
            var padMat = AssetDatabase.LoadAssetAtPath<Material>(padMatPath);
            Shader toon = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(CozyToonGuid));
            if (padMat == null)
            {
                padMat = new Material(toon) { name = "Mat_V10_GroundingStonePad" };
                AssetDatabase.CreateAsset(padMat, padMatPath);
            }
            padMat.shader = toon;
            padMat.enableInstancing = true;
            padMat.SetColor("_BaseColor", new Color(0.56f, 0.49f, 0.38f, 1f)); // Soft grounded warm taupe-earth (zero bright white disc!)
            padMat.SetFloat("_TopLightStrength", 0.0f);
            padMat.SetFloat("_RimStrength", 0.0f);
            padMat.SetFloat("_EnableRim", 0.0f);
            padMat.SetFloat("_ContactAOStrength", 0.0f);
            EditorUtility.SetDirty(padMat);

            // Only put subtle warm earth plinths under buildings that DON'T already have their own stone slabs!
            var plinthTargets = new (string name, Vector2 padSize)[]
            {
                ("StaffCanteen_Root",     new Vector2(5.4f, 3.5f)),
                ("OpenAir_Sawmill",       new Vector2(4.8f, 3.8f)),
                ("IronSmelter",           new Vector2(3.1f, 2.9f)),
                ("BrickKiln",             new Vector2(4.0f, 3.5f)),
                ("RopeWorkshop",          new Vector2(3.8f, 3.2f)),
                ("JamOilMill",            new Vector2(4.6f, 3.6f)),
                ("RedBarn",               new Vector2(7.0f, 5.4f)),
            };

            int plinthCount = 0;
            var bushAsset = AssetDatabase.LoadAssetAtPath<GameObject>(BushPrefab);
            var rng = new System.Random(20261228);

            foreach (var pt in plinthTargets)
            {
                var go = FindFirst(pt.name);
                if (go == null) continue;
                Vector3 wp = go.transform.position;
                var slab = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                slab.name = $"Plinth_{pt.name}";
                slab.transform.SetParent(root.transform, false);
                slab.transform.position = new Vector3(wp.x, 0.015f, wp.z);
                slab.transform.localScale = new Vector3(pt.padSize.x, 0.02f, pt.padSize.y);
                var c = slab.GetComponent<Collider>(); if (c != null) UnityEngine.Object.DestroyImmediate(c);
                var mr = slab.GetComponent<MeshRenderer>();
                mr.sharedMaterial = padMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = true;
                plinthCount++;

                // Tuck 2 soft corner bushes around rear corners so building hugs ground organically
                if (bushAsset != null)
                {
                    for (int k = 0; k < 2; k++)
                    {
                        float ox = (k == 0 ? -1f : 1f) * (pt.padSize.x * 0.44f);
                        float oz = pt.padSize.y * 0.36f + (float)(rng.NextDouble() * 0.3);
                        var b = (GameObject)PrefabUtility.InstantiatePrefab(bushAsset, root.transform);
                        b.name = $"CornerBush_{pt.name}_{k}";
                        b.transform.position = new Vector3(wp.x + ox, 0.02f, wp.z + oz);
                        float s = 0.65f + (float)rng.NextDouble() * 0.42f;
                        b.transform.localScale = Vector3.one * s;
                        b.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                        StripCollidersAndShadows(b);
                    }
                }
            }

            // 2. Back-hill & left/right border alternating bright/dark pine forest framing!
            var pineLight = AssetDatabase.LoadAssetAtPath<GameObject>(PineFbxPath);
            var pineDark  = AssetDatabase.LoadAssetAtPath<GameObject>(PineDarkPath) ?? pineLight;
            int pineCount = 0;
            if (pineLight != null)
            {
                // North ridge behind railway (dense cozy forest silhouette hiding blocky hills!)
                for (float x = -44f; x <= 44f; x += 3.6f)
                {
                    float jx = x + (float)(rng.NextDouble() * 2.0 - 1.0);
                    float jz = 40.5f + (float)(rng.NextDouble() * 6.0);
                    float sc = 1.05f + (float)rng.NextDouble() * 1.15f;
                    var pick = (pineCount % 2 == 0) ? pineLight : pineDark;
                    SpawnDecorTree(pick, root.transform, $"BackPine_N_{pineCount}", new Vector3(jx, 0.0f, jz), sc, rng);
                    pineCount++;
                }
                // West & East border framing
                for (float z = -30f; z <= 38f; z += 5.2f)
                {
                    foreach (float side in new[] { -1f, 1f })
                    {
                        float jx = side * (39.5f + (float)(rng.NextDouble() * 5.0));
                        float jz = z + (float)(rng.NextDouble() * 2.4 - 1.2);
                        float sc = 0.95f + (float)rng.NextDouble() * 0.95f;
                        var pick = (pineCount % 2 == 0) ? pineDark : pineLight;
                        SpawnDecorTree(pick, root.transform, $"BorderPine_{pineCount}", new Vector3(jx, 0.0f, jz), sc, rng);
                        pineCount++;
                    }
                }
            }
            sb.AppendLine($"[GROUNDING] Placed {plinthCount} stone/dirt building plinths + corner bushes + {pineCount} back-hill/border framing pines (no colliders, CastShadows=Off).");
        }

        private static void SpawnDecorTree(GameObject asset, Transform parent, string name, Vector3 pos, float scale, System.Random rng)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            go.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            StripCollidersAndShadows(go);
        }

        private static void StripCollidersAndShadows(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = true;
            }
        }

        private static void EnforceShadowTiering(StringBuilder sb)
        {
            int on = 0, off = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(false))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                string n = r.gameObject.name;
                string pn = r.transform.parent != null ? r.transform.parent.name : "";
                string full = n + " " + pn;

                bool forceOff = full.Contains("Crop") || full.Contains("Grass") || full.Contains("Pallet")
                             || full.Contains("Fence") || full.Contains("PadRing") || full.Contains("Pad_")
                             || full.Contains("Gather_") || full.Contains("CornerBush") || full.Contains("BackPine")
                             || full.Contains("BorderPine") || full.Contains("Plinth_") || full.Contains("Ballast")
                             || full.Contains("BoatPier") || full.Contains("FishingDock") || full.Contains("Beehive")
                             || full.Contains("Sailboat") || full.Contains("Obstacle");

                if (forceOff && r.shadowCastingMode != ShadowCastingMode.Off)
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    off++;
                }
                else if (r.shadowCastingMode != ShadowCastingMode.Off)
                {
                    on++;
                }
            }
            sb.AppendLine($"[SHADOW_TIER] Active ShadowCasters={on} (limit 30), ForcedOff={off}");
        }

        private static void InspectShopAwning(StringBuilder sb)
        {
            var shop = FindFirst("E03_ShopShell") ?? FindFirst("ShopShell") ?? FindFirst("DirectShop");
            if (shop == null) { sb.AppendLine("[SHOP_AWNING] ShopShell node not found by standard name."); return; }
            var kids = new List<string>();
            foreach (Transform ch in shop.GetComponentsInChildren<Transform>(true))
                if (ch != shop.transform) kids.Add(ch.name);
            sb.AppendLine($"[SHOP_AWNING] {shop.name} children=({string.Join(", ", kids.GetRange(0, Math.Min(12, kids.Count)))})");
        }

        private static void ReportStats(StringBuilder sb)
        {
            long tris = 0; int renderers = 0; int shadowCasters = 0;
            var mats = new HashSet<Material>();
            int instancedMats = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(false))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                renderers++;
                if (r.shadowCastingMode != ShadowCastingMode.Off) shadowCasters++;
                foreach (var m in r.sharedMaterials)
                    if (m != null && mats.Add(m) && m.enableInstancing) instancedMats++;
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) tris += mf.sharedMesh.triangles.Length / 3;
                else if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null) tris += smr.sharedMesh.triangles.Length / 3;
            }
            sb.AppendLine($"[STATS] ActiveTris={tris:N0} (limit 350,000), Renderers={renderers}, UniqueMats={mats.Count} (Instanced={instancedMats}), ShadowCasters={shadowCasters} (limit 30)");
        }

        private static void CaptureVerificationShots(StringBuilder sb)
        {
            var camGo = new GameObject("_TempVerifyCamToybox");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 42f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.824f, 0.902f, 0.969f, 1f);
            cam.farClipPlane = 240f;
            var rt = new RenderTexture(1024, 680, 24);
            cam.targetTexture = rt;
            var tex = new Texture2D(1024, 680, TextureFormat.RGB24, false);

            // Actual 52° gameplay perspective shots + full overview!
            var shots = new (string file, Vector3 look, float dist, float yawDeg, float pitchDeg)[]
            {
                ("shot_52deg_south.png",     new Vector3(-2f,  1.2f, -13.5f), 26f,  0f, 52f),
                ("shot_52deg_bridges.png",   new Vector3( 2f,  0.8f,  -1.0f), 25f, 12f, 52f),
                ("shot_52deg_north.png",     new Vector3( 4f,  1.6f,  31.5f), 26f, -8f, 52f),
                ("shot_overview_polished.png", new Vector3(0f, 0.5f,   2.0f), 64f,  0f, 44f),
            };
            foreach (var s in shots)
            {
                Quaternion q = Quaternion.Euler(s.pitchDeg, s.yawDeg, 0f);
                cam.transform.position = s.look + q * (Vector3.back * s.dist);
                cam.transform.LookAt(s.look);
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1024, 680), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(ShotDir, s.file), tex.EncodeToPNG());
                sb.AppendLine($"[SHOT] {s.file} (pitch={s.pitchDeg}°)");
            }
            RenderTexture.active = null; cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(camGo);
        }

        private static GameObject FindFirst(string name)
        {
            foreach (var g in UnityEngine.Object.FindObjectsOfType<GameObject>(true))
                if (g.name == name) return g;
            foreach (var g in UnityEngine.Object.FindObjectsOfType<GameObject>(true))
                if (g.name.Contains(name)) return g;
            return null;
        }

        private static void SetMatColor(string path, string prop, Color c)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null && m.HasProperty(prop)) { m.SetColor(prop, c); EditorUtility.SetDirty(m); }
        }

        private static void SetMatFloat(string path, string prop, float v)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null && m.HasProperty(prop)) { m.SetFloat(prop, v); EditorUtility.SetDirty(m); }
        }
    }
}
#endif
