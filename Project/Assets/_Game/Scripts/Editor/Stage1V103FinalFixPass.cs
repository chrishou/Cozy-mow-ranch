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
    /// Batch-mode ONLY Final Rework Fix Pass (Items 1-6) on Stage1_Ranch.scene.
    /// ZERO [MenuItem]. ZERO static mesh baking. Day/Night cycle preserved.
    /// </summary>
    public static class Stage1V103FinalFixPass
    {
        private const string ScenePath = "Assets/_Game/Scenes/Stage1_Ranch.scene";
        private const string ReportPath = @"C:\Users\Administrator\.gemini\antigravity\brain\dd904d17-7caf-41f2-af2b-04231d374c75\scratch\v10_3_final_fix_report.txt";
        private const string ShotDir = @"C:\Users\Administrator\.gemini\antigravity\brain\dd904d17-7caf-41f2-af2b-04231d374c75\scratch\unity_shots_final";
        private const string MeshyDir = "Assets/_Game/Art/Models/Stage1/V10_3_Meshy";
        private const string MeshyMatsDir = "Assets/_Game/Art/Materials/Stage1/V10_3_Meshy";
        private const string PolishMatsDir = "Assets/_Game/Art/Materials/Stage1/Polish";
        private const string SoftShadowTexPath = "Assets/_Game/Art/Textures/T_SoftShadow_Radial.png";
        private const string AwningTexPath = "Assets/_Game/Art/Textures/T_Awning_RedWhite_Flat.png";
        private const string CozyToonGuid = "e0f70bb57f66ff546ba7036b2b08e950";
        private const string PineLightPath = "Assets/ThirdParty/CartoonTown-LowPolyAssets/Prefabs/Trees/PineTree_Bright.prefab";
        private const string PineDarkPath  = "Assets/ThirdParty/CartoonTown-LowPolyAssets/Models/Trees/PineTree_Dark.fbx";
        private const string BushPrefab    = "Assets/ThirdParty/Farm Life/Content/Meshes/Nature/Bush1.prefab";
        private const string StonesPath    = "Assets/ThirdParty/CartoonTown-LowPolyAssets/Models/StonesX2.fbx";

        public static void ApplyFinalFixes()
        {
            Directory.CreateDirectory(ShotDir);
            Directory.CreateDirectory(PolishMatsDir);
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));

            var sb = new StringBuilder();
            sb.AppendLine("=== Stage1V103FinalFixPass (Items 1-6) ===");

            // Reimport freshly Self-AO-baked Albedo PNGs + radial soft shadow + flat awning textures
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureSoftShadowTex();
            ConfigureAwningTex();

            var toonShader = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(CozyToonGuid));

            // Item 6A+6B: Force crisp Contact AO (0.26 @ 0.45m) on ALL V10.3 Meshy mats + hero mats
            UpdateMeshyAOAndBrightness(toonShader, sb);

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // Item 1: Delete ALL hard-edged flat cylinder Plinth_* discs (incl. waterwheel north semicircle!)
            DeleteHardDiscs(sb);

            // Item 2: Fix WishingWell glaring white roof -> matte warm cedar CozyLowPolyToon
            FixWishingWell(toonShader, sb);

            // Item 5: Calm down Apple Tree neon plastic foliage -> warm soft matcha green
            FixAppleTrees(toonShader, sb);

            // Item 4: North Railway ballast lowered slightly so brown sleepers + steel rails show cleanly!
            //         Denser back-hill & border pines + bushes; flat shop awning; sailboat moored beside pier.
            FixRailwayBallastShowSleepers(toonShader, sb);
            BuildSoftShadowsAndCornerDecor(sb);
            BuildDenseForestFraming(sb);
            FixShopFlatAwning(toonShader, sb);
            VerifySailboatDocked(sb);

            // Item 3: Force REAL Cast Shadows = On on all core buildings, workshops, bridges, waterwheel, trees, lamps
            EnforceStrictShadowsAndSun(sb);

            ReportStats(sb);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            CaptureFinalShots(sb);

            File.WriteAllText(ReportPath, sb.ToString(), Encoding.UTF8);
            Debug.Log(sb.ToString());
        }

        private static void ConfigureSoftShadowTex()
        {
            var imp = AssetImporter.GetAtPath(SoftShadowTexPath) as TextureImporter;
            if (imp == null) return;
            imp.sRGBTexture = true;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.maxTextureSize = 128;
            imp.SaveAndReimport();
        }

        private static void ConfigureAwningTex()
        {
            var imp = AssetImporter.GetAtPath(AwningTexPath) as TextureImporter;
            if (imp == null) return;
            imp.sRGBTexture = true;
            imp.mipmapEnabled = true;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.maxTextureSize = 256;
            imp.SaveAndReimport();
        }

        private static void UpdateMeshyAOAndBrightness(Shader toonShader, StringBuilder sb)
        {
            int count = 0;
            if (Directory.Exists(MeshyMatsDir))
            {
                foreach (var fp in Directory.GetFiles(MeshyMatsDir, "*.mat"))
                {
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(fp.Replace('\\', '/'));
                    if (mat == null) continue;
                    if (toonShader != null) mat.shader = toonShader;
                    mat.enableInstancing = true;
                    // Lift base slightly to harmonize with baked 0.38 Self-AO!
                    bool isNature = fp.Contains("Citrus") || fp.Contains("Hardwood") || fp.Contains("Bamboo")
                                 || fp.Contains("Berry") || fp.Contains("Cotton") || fp.Contains("Sunflower");
                    Color boost = isNature ? new Color(1.08f, 1.06f, 1.00f, 1f) : new Color(1.22f, 1.17f, 1.08f, 1f);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", boost);
                    if (mat.HasProperty("_ShadowColor")) mat.SetColor("_ShadowColor", new Color(0.60f, 0.64f, 0.78f, 1f));
                    if (mat.HasProperty("_ShadowThreshold")) mat.SetFloat("_ShadowThreshold", 0.46f);
                    if (mat.HasProperty("_ShadowSmoothness")) mat.SetFloat("_ShadowSmoothness", 0.14f);
                    if (mat.HasProperty("_ContactAOStrength")) mat.SetFloat("_ContactAOStrength", isNature ? 0.22f : 0.28f);
                    if (mat.HasProperty("_ContactAOHeight")) mat.SetFloat("_ContactAOHeight", 0.45f);
                    if (mat.HasProperty("_TopLightStrength")) mat.SetFloat("_TopLightStrength", 0.08f);
                    if (mat.HasProperty("_EnableRim")) mat.SetFloat("_EnableRim", 0f);
                    EditorUtility.SetDirty(mat);
                    count++;
                }
            }
            // Re-enable Contact AO on dynamic ground shadow tint (#84A8C4)
            var dg = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/Stage1/Mat_S1_DynamicGround.mat");
            if (dg != null)
            {
                if (dg.HasProperty("_ShadowTint")) dg.SetColor("_ShadowTint", new Color(0.518f, 0.659f, 0.769f, 1f));
                if (dg.HasProperty("_ShadowStrength")) dg.SetFloat("_ShadowStrength", 0.66f);
                EditorUtility.SetDirty(dg);
            }
            sb.AppendLine($"[AO] Updated {count} V10.3 Meshy mats: ContactAO=0.22-0.28 @ 0.45m, Self-AO baked albedos refreshed.");
        }

        private static void DeleteHardDiscs(StringBuilder sb)
        {
            int removed = 0;
            var toKill = new List<GameObject>();
            foreach (var g in UnityEngine.Object.FindObjectsOfType<GameObject>(true))
            {
                if (g.name.StartsWith("Plinth_", StringComparison.Ordinal))
                    toKill.Add(g);
                // Also remove any leftover flat grey/white cylinder/disc sitting right near Waterwheel north bank
                else if (g.name.Contains("Disc") || g.name.Contains("WaterwheelPad"))
                    toKill.Add(g);
            }
            foreach (var g in toKill) { UnityEngine.Object.DestroyImmediate(g); removed++; }

            // Also remove old 18_V103_Polish_Grounding so we rebuild cleanly without ANY hard discs!
            var oldGrp = GameObject.Find("18_V103_Polish_Grounding");
            if (oldGrp != null) UnityEngine.Object.DestroyImmediate(oldGrp);
            sb.AppendLine($"[ITEM1] Deleted {removed} hard-edged Plinth_* / disc slabs + cleared old grounding group.");
        }

        private static void FixWishingWell(Shader toonShader, StringBuilder sb)
        {
            int fixedRenderers = 0;
            string woodPath = PolishMatsDir + "/Mat_Well_WarmCedar.mat";
            string stonePath = PolishMatsDir + "/Mat_Well_WarmStone.mat";
            var woodMat = GetOrCreateToonMat(woodPath, toonShader, new Color(0.46f, 0.31f, 0.19f), 0.28f, 0.45f, 0.0f);
            var stoneMat = GetOrCreateToonMat(stonePath, toonShader, new Color(0.58f, 0.55f, 0.50f), 0.28f, 0.45f, 0.0f);

            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(true))
            {
                if (r == null) continue;
                string path = GetPath(r.transform);
                if (path.Contains("Pad_Well") || path.Contains("Waterwheel")) continue;
                // Catch Well by name, hierarchy, OR proximity to Pad_Well
                var padWell = GameObject.Find("Pad_Well");
                bool nearPad = padWell != null && Vector2.Distance(new Vector2(r.transform.position.x, r.transform.position.z),
                                                                   new Vector2(padWell.transform.position.x, padWell.transform.position.z)) < 3.0f
                               && r.bounds.size.y > 0.8f && !r.gameObject.name.Contains("Canteen") && !r.gameObject.name.Contains("Lamp");
                if (path.Contains("Well") || nearPad)
                {
                    var mats = r.sharedMaterials;
                    bool isRoofOrWood = r.gameObject.name.ToLower().Contains("roof") || r.gameObject.name.ToLower().Contains("wood")
                                     || r.bounds.center.y > 1.3f;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] == null) continue;
                        string mn = mats[i].name.ToLower();
                        if (mn.Contains("water")) continue;
                        mats[i] = (isRoofOrWood || mn.Contains("roof") || mn.Contains("wood") || i == 0) ? woodMat : stoneMat;
                    }
                    r.sharedMaterials = mats;
                    r.shadowCastingMode = ShadowCastingMode.On;
                    fixedRenderers++;
                    sb.AppendLine($"[ITEM2_WELL] Fixed {path} (mats={mats.Length}, wood={isRoofOrWood})");
                }
            }
            sb.AppendLine($"[ITEM2] WishingWell total renderers switched to matte CozyLowPolyToon: {fixedRenderers}");
        }

        private static void FixAppleTrees(Shader toonShader, StringBuilder sb)
        {
            // Restore exact original Colors (canopy+trunk) vs GlossyColors (apples) from CartoonTown materials!
            var origColors = AssetDatabase.LoadAssetAtPath<Material>("Assets/ThirdParty/CartoonTown-LowPolyAssets/Materials/Colors.mat");
            var origGloss  = AssetDatabase.LoadAssetAtPath<Material>("Assets/ThirdParty/CartoonTown-LowPolyAssets/Materials/GlossyColors.mat");
            var matLeaf = CloneToMatchaToon(origColors, toonShader, PolishMatsDir + "/Mat_AppleColors_Matcha.mat", new Color(0.82f, 0.80f, 0.68f));
            var matFruit = CloneToMatchaToon(origGloss, toonShader, PolishMatsDir + "/Mat_AppleGlossy_Matcha.mat", new Color(0.90f, 0.84f, 0.78f));

            // Build exact childName -> isGlossy lookup from original Tree_Fruits_Apples.prefab!
            var applePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/CartoonTown-LowPolyAssets/Prefabs/Trees/Tree_Fruits_Apples.prefab");
            var glossyByName = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            if (applePrefab != null)
            {
                foreach (var pmr in applePrefab.GetComponentsInChildren<Renderer>(true))
                {
                    if (pmr != null && pmr.sharedMaterial != null)
                        glossyByName[pmr.gameObject.name] = pmr.sharedMaterial.name.Contains("Glossy");
                }
            }

            int treeFixed = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(true))
            {
                if (r == null) continue;
                string path = GetPath(r.transform);
                if (!(path.Contains("Tree_Fruits_Apples") || path.Contains("AppleTree"))) continue;
                if (path.Contains("Obstacle") || path.Contains("Stone") || path.Contains("Rock") || path.Contains("Basket") || path.Contains("Crate")) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;

                // Match exact prefab child (or fall back to vertex count: canopy+trunk has >> apples, apples are small sub-objects)
                bool isGlossy = false;
                if (!glossyByName.TryGetValue(r.gameObject.name, out isGlossy))
                    isGlossy = r.gameObject.name.Contains("Fruit") || r.gameObject.name.Contains("Apple_");
                r.sharedMaterials = new[] { isGlossy ? matFruit : matLeaf };
                r.shadowCastingMode = isGlossy ? ShadowCastingMode.Off : ShadowCastingMode.On;
                treeFixed++;
            }

            // Restore ANY rock/stone near the orchard that accidentally received Mat_Apple*!
            var stoneMat = GetOrCreateToonMat(PolishMatsDir + "/Mat_Orchard_CleanStone.mat", toonShader, new Color(0.68f, 0.65f, 0.60f), 0.24f, 0.45f, 0.02f);
            int rocksFixed = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(true))
            {
                if (r == null) continue;
                if (r.sharedMaterial != null && r.sharedMaterial.name.Contains("Apple"))
                {
                    string p = GetPath(r.transform);
                    if (p.Contains("Stone") || p.Contains("Rock") || p.Contains("Obstacle") || r.bounds.size.y < 1.3f)
                    {
                        r.sharedMaterials = new[] { stoneMat };
                        r.shadowCastingMode = ShadowCastingMode.Off;
                        rocksFixed++;
                    }
                }
            }
            sb.AppendLine($"[ITEM5_APPLE] Fixed {treeFixed} apple renderers (Colors=canopy/trunk, Glossy=apples, prefabMap={glossyByName.Count}), restored {rocksFixed} rocks.");
        }

        private static Material CloneToMatchaToon(Material src, Shader toon, string outPath, Color tint)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(outPath);
            if (m == null) { m = new Material(toon) { name = Path.GetFileNameWithoutExtension(outPath) }; AssetDatabase.CreateAsset(m, outPath); }
            m.shader = toon;
            m.enableInstancing = true;
            Texture tex = null;
            if (src != null)
            {
                if (src.HasProperty("_BaseMap")) tex = src.GetTexture("_BaseMap");
                if (tex == null && src.HasProperty("_MainTex")) tex = src.GetTexture("_MainTex");
            }
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", tint);
            m.SetColor("_ShadowColor", new Color(0.56f, 0.60f, 0.74f, 1f));
            m.SetFloat("_ShadowThreshold", 0.48f);
            m.SetFloat("_ShadowSmoothness", 0.16f);
            m.SetFloat("_TopLightStrength", 0.03f);
            m.SetFloat("_ContactAOStrength", 0.26f);
            m.SetFloat("_ContactAOHeight", 0.45f);
            m.SetFloat("_EnableRim", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void FixRailwayBallastShowSleepers(Shader toonShader, StringBuilder sb)
        {
            const string grpName = "18_V103_RailwayBallast";
            var old = GameObject.Find(grpName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old);

            float trackZ = 37.30f;
            float ballastTopY = 1.98f;
            var train = GameObject.Find("Train_Animated");
            if (train != null)
            {
                var tr = train.GetComponentInChildren<Renderer>();
                if (tr != null)
                {
                    trackZ = tr.bounds.center.z;
                    ballastTopY = tr.bounds.min.y - 0.14f; // Cleanly BELOW rail top & sleepers, ABOVE green grass!
                }
            }
            // Note: probe real rail height to keep sleepers peeking slightly above ballast!
            var balMat = GetOrCreateToonMat(PolishMatsDir + "/Mat_V10_RailwayBallast.mat", toonShader, new Color(0.35f, 0.33f, 0.32f), 0.0f, 0.45f, 0.01f);
            var grp = new GameObject(grpName);
            var bed = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bed.name = "Railway_BallastBed_Continuous";
            bed.transform.SetParent(grp.transform, false);
            bed.transform.position = new Vector3(0f, ballastTopY - 0.12f, trackZ);
            bed.transform.localScale = new Vector3(92f, 0.08f, 3.65f);
            var col = bed.GetComponent<Collider>(); if (col != null) UnityEngine.Object.DestroyImmediate(col);
            var mr = bed.GetComponent<MeshRenderer>();
            mr.sharedMaterial = balMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
            sb.AppendLine($"[ITEM4_RAIL] Ballast bed set at Y={ballastTopY - 0.12f:F2}, Z={trackZ:F2}, width=3.65m (covers green grass, exposes sleepers & rails).");
        }

        private static void BuildSoftShadowsAndCornerDecor(StringBuilder sb)
        {
            var root = new GameObject("18_V103_Polish_Grounding");
            var softMat = GetOrCreateSoftShadowMat();
            var bushAsset = AssetDatabase.LoadAssetAtPath<GameObject>(BushPrefab);
            var stoneAsset = AssetDatabase.LoadAssetAtPath<GameObject>(StonesPath);
            var rng = new System.Random(20261229);

            // Soft feathered radial ground AO decals (ZERO hard edges!) under big buildings & major landmarks
            var shadowTargets = new (string name, Vector2 size)[]
            {
                ("StaffCanteen_Root",     new Vector2(6.4f, 4.4f)),
                ("OpenAir_Blacksmith",    new Vector2(5.6f, 5.0f)),
                ("OpenAir_Sawmill",       new Vector2(5.8f, 4.6f)),
                ("IronSmelter",           new Vector2(3.8f, 3.6f)),
                ("BrickKiln",             new Vector2(4.6f, 4.2f)),
                ("RopeWorkshop",          new Vector2(4.2f, 3.8f)),
                ("JamOilMill",            new Vector2(5.4f, 4.2f)),
                ("TrainStation_Building", new Vector2(6.0f, 4.8f)),
                ("BoatSupplyWarehouse",   new Vector2(4.6f, 4.2f)),
                ("TrainCoalLoader",       new Vector2(4.6f, 4.2f)),
                ("RedBarn",               new Vector2(8.2f, 6.6f)),
                ("Windmill",              new Vector2(5.2f, 5.2f)),
            };
            int decalCount = 0;
            foreach (var st in shadowTargets)
            {
                var go = FindFirst(st.name);
                if (go == null) continue;
                Vector3 wp = go.transform.position;
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = $"SoftAO_{st.name}";
                q.transform.SetParent(root.transform, false);
                q.transform.position = new Vector3(wp.x, 0.025f, wp.z);
                q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                q.transform.localScale = new Vector3(st.size.x, st.size.y, 1f);
                var c = q.GetComponent<Collider>(); if (c != null) UnityEngine.Object.DestroyImmediate(c);
                var mr = q.GetComponent<MeshRenderer>();
                mr.sharedMaterial = softMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                decalCount++;

                // Small organic corner bushes / stones (replaces hard discs!)
                if (bushAsset != null)
                {
                    for (int k = 0; k < 2; k++)
                    {
                        float ox = (k == 0 ? -1f : 1f) * (st.size.x * 0.42f);
                        float oz = st.size.y * 0.34f + (float)(rng.NextDouble() * 0.25);
                        var b = (GameObject)PrefabUtility.InstantiatePrefab(bushAsset, root.transform);
                        b.name = $"CornerBush_{st.name}_{k}";
                        b.transform.position = new Vector3(wp.x + ox, 0.02f, wp.z + oz);
                        b.transform.localScale = Vector3.one * (0.62f + (float)rng.NextDouble() * 0.38f);
                        b.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                        StripCollidersAndShadows(b);
                    }
                }
                if (stoneAsset != null)
                {
                    var stObj = (GameObject)PrefabUtility.InstantiatePrefab(stoneAsset, root.transform);
                    stObj.name = $"CornerStone_{st.name}";
                    stObj.transform.position = new Vector3(wp.x - st.size.x * 0.40f, 0.02f, wp.z - st.size.y * 0.28f);
                    stObj.transform.localScale = Vector3.one * (0.45f + (float)rng.NextDouble() * 0.22f);
                    stObj.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                    StripCollidersAndShadows(stObj);
                }
            }
            sb.AppendLine($"[ITEM6C] Placed {decalCount} feathered radial soft AO ground decals (zero hard edges!) + corner bushes/stones.");
        }

        private static void BuildDenseForestFraming(StringBuilder sb)
        {
            var root = GameObject.Find("18_V103_Polish_Grounding") ?? new GameObject("18_V103_Polish_Grounding");
            var pineLight = AssetDatabase.LoadAssetAtPath<GameObject>(PineLightPath);
            var pineDark  = AssetDatabase.LoadAssetAtPath<GameObject>(PineDarkPath) ?? pineLight;
            var bushAsset = AssetDatabase.LoadAssetAtPath<GameObject>(BushPrefab);
            var rng = new System.Random(20261230);
            int pineCount = 0;

            if (pineLight != null)
            {
                // Double-row dense forest behind the North Railway hiding blocky green hills!
                for (float x = -45f; x <= 45f; x += 2.6f)
                {
                    float jx = x + (float)(rng.NextDouble() * 1.4 - 0.7);
                    float jz = 40.4f + (float)(rng.NextDouble() * 4.5);
                    float sc = 1.00f + (float)rng.NextDouble() * 1.25f;
                    var pick = (pineCount % 2 == 0) ? pineLight : pineDark;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(pick, root.transform);
                    go.name = $"BackPine_N_{pineCount}";
                    go.transform.position = new Vector3(jx, 0.0f, jz);
                    go.transform.localScale = Vector3.one * sc;
                    go.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                    StripCollidersAndShadows(go);
                    pineCount++;
                }
                // Left & right border pine clusters (skip river channel |z| < 8.5 so pier & sailboat stay wide open!)
                for (float z = -30f; z <= 38f; z += 4.2f)
                {
                    if (Mathf.Abs(z) < 8.5f) continue;
                    foreach (float side in new[] { -1f, 1f })
                    {
                        float jx = side * (39.0f + (float)(rng.NextDouble() * 5.5));
                        float jz = z + (float)(rng.NextDouble() * 2.0 - 1.0);
                        float sc = 0.90f + (float)rng.NextDouble() * 1.05f;
                        var pick = (pineCount % 2 == 0) ? pineDark : pineLight;
                        var go = (GameObject)PrefabUtility.InstantiatePrefab(pick, root.transform);
                        go.name = $"BorderPine_{pineCount}";
                        go.transform.position = new Vector3(jx, 0.0f, jz);
                        go.transform.localScale = Vector3.one * sc;
                        go.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                        StripCollidersAndShadows(go);
                        pineCount++;
                    }
                }
                if (bushAsset != null)
                {
                    for (float x = -40f; x <= 40f; x += 4.8f)
                    {
                        var b = (GameObject)PrefabUtility.InstantiatePrefab(bushAsset, root.transform);
                        b.name = $"RidgeBush_{pineCount}";
                        b.transform.position = new Vector3(x + (float)(rng.NextDouble() * 1.8 - 0.9), 0.02f, 39.8f + (float)(rng.NextDouble() * 1.2));
                        b.transform.localScale = Vector3.one * (0.9f + (float)rng.NextDouble() * 0.7f);
                        StripCollidersAndShadows(b);
                    }
                }
            }
            sb.AppendLine($"[ITEM4_FOREST] Placed {pineCount} dense alternating light/dark pines + ridge bushes.");
        }

        private static void FixShopFlatAwning(Shader toonShader, StringBuilder sb)
        {
            var shop = FindFirst("E03_ShopShell");
            if (shop == null) { sb.AppendLine("[ITEM4_AWNING] E03_ShopShell not found."); return; }
            var oldAwning = GameObject.Find("Shop_FlatAwning_Overlay");
            if (oldAwning != null) UnityEngine.Object.DestroyImmediate(oldAwning);

            var r = shop.GetComponentInChildren<Renderer>();
            if (r == null) return;
            Bounds b = r.bounds;

            string awMatPath = PolishMatsDir + "/Mat_Shop_FlatAwning.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(awMatPath);
            if (mat == null) { mat = new Material(toonShader) { name = "Mat_Shop_FlatAwning" }; AssetDatabase.CreateAsset(mat, awMatPath); }
            mat.shader = toonShader;
            mat.enableInstancing = true;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(AwningTexPath);
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_ContactAOStrength", 0.22f);
            mat.SetFloat("_ContactAOHeight", 0.45f);
            mat.SetFloat("_TopLightStrength", 0.05f);
            EditorUtility.SetDirty(mat);

            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "Shop_FlatAwning_Overlay";
            panel.transform.SetParent(shop.transform.parent, true);
            // Smooth flat sloped awning covering the wrinkled front edge cleanly
            panel.transform.position = new Vector3(b.center.x, b.min.y + b.size.y * 0.62f, b.min.z + 0.42f);
            panel.transform.rotation = Quaternion.Euler(22f, 0f, 0f);
            panel.transform.localScale = new Vector3(b.size.x * 0.96f, 0.10f, 1.55f);
            var col = panel.GetComponent<Collider>(); if (col != null) UnityEngine.Object.DestroyImmediate(col);
            var mr = panel.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;
            sb.AppendLine($"[ITEM4_AWNING] Placed flat sloped red-white striped awning over {shop.name} front edge.");
        }

        private static void VerifySailboatDocked(StringBuilder sb)
        {
            var boat = GameObject.Find("Boat_Animated");
            var pier = GameObject.Find("Hub_BoatPier");
            if (boat == null || pier == null) { sb.AppendLine("[ITEM4_BOAT] Boat_Animated or Hub_BoatPier missing."); return; }
            boat.SetActive(true);
            var pr = pier.GetComponentInChildren<Renderer>();
            Vector3 pierPos = pr != null ? pr.bounds.center : pier.transform.position;
            // Dock cleanly on the open west/left blue creek side of Hub_BoatPier so 100% visible!
            boat.transform.position = new Vector3(pierPos.x - 3.9f, 0.16f, pierPos.z - 0.9f);
            sb.AppendLine($"[ITEM4_BOAT] Docked Boat_Animated active cleanly beside Hub_BoatPier at {boat.transform.position}.");
        }

        private static void EnforceStrictShadowsAndSun(StringBuilder sb)
        {
            var sunGo = GameObject.Find("SunLight");
            if (sunGo != null)
            {
                var sun = sunGo.GetComponent<Light>();
                if (sun != null)
                {
                    sun.shadows = LightShadows.Soft;
                    sun.shadowStrength = 0.68f;
                    sun.shadowBias = 0.03f;
                    sun.shadowNormalBias = 0.25f;
                    sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
                    RenderSettings.sun = sun;
                }
            }
            string[] castOnKeys =
            {
                "IronSmelter", "Blacksmith", "BrickKiln", "Sawmill", "WoodBridge", "Bridge_Left", "Bridge_Right",
                "Waterwheel", "Apple", "StaffCanteen", "Canteen_Lv", "E03_ShopShell", "Shop_FlatAwning",
                "Lantern", "StreetLamp", "TrainStation", "Train_Animated", "TrainCoalLoader", "BoatSupplyWarehouse",
                "RedBarn", "Windmill", "ChickenCoop", "RopeWorkshop", "JamOilMill", "CargoCart", "WishingWell", "Well"
            };
            string[] forceOffKeys =
            {
                "Crop", "Grass", "Pallet", "Fence", "PadRing", "Pad_", "CornerBush", "CornerStone",
                "BackPine", "BorderPine", "RidgeBush", "SoftAO_", "Ballast", "Obstacle", "Gather_Cotton", "Gather_Berry"
            };

            int onCount = 0; int turnedOn = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(false))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                string path = GetPath(r.transform);
                bool off = false;
                for (int i = 0; i < forceOffKeys.Length; i++) if (path.Contains(forceOffKeys[i])) { off = true; break; }
                if (off)
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    continue;
                }
                bool wantOn = false;
                for (int i = 0; i < castOnKeys.Length; i++) if (path.Contains(castOnKeys[i])) { wantOn = true; break; }
                if (wantOn && r.shadowCastingMode != ShadowCastingMode.On)
                {
                    r.shadowCastingMode = ShadowCastingMode.On;
                    turnedOn++;
                }
                if (r.shadowCastingMode != ShadowCastingMode.Off) onCount++;
            }
            sb.AppendLine($"[ITEM3_SHADOWS] Active ShadowCasters={onCount} (turnedOn={turnedOn}); SunLight soft strength=0.68 rot=(48,-35,0).");
        }

        private static Material GetOrCreateToonMat(string path, Shader toon, Color baseCol, float aoStr, float aoH, float topStr)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(toon) { name = Path.GetFileNameWithoutExtension(path) }; AssetDatabase.CreateAsset(m, path); }
            m.shader = toon;
            m.enableInstancing = true;
            m.SetColor("_BaseColor", baseCol);
            m.SetColor("_ShadowColor", new Color(0.58f, 0.62f, 0.76f, 1f));
            m.SetFloat("_ShadowThreshold", 0.46f);
            m.SetFloat("_ShadowSmoothness", 0.14f);
            m.SetFloat("_TopLightStrength", topStr);
            m.SetFloat("_ContactAOStrength", aoStr);
            m.SetFloat("_ContactAOHeight", aoH);
            m.SetFloat("_EnableRim", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material GetOrCreateSoftShadowMat()
        {
            string path = PolishMatsDir + "/Mat_SoftGroundShadow.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (m == null) { m = new Material(unlit) { name = "Mat_SoftGroundShadow" }; AssetDatabase.CreateAsset(m, path); }
            m.shader = unlit;
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3001;
            m.enableInstancing = true;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(SoftShadowTexPath);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(m);
            return m;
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

        private static GameObject FindFirst(string token)
        {
            foreach (var g in UnityEngine.Object.FindObjectsOfType<GameObject>(true))
                if (g.name == token) return g;
            foreach (var g in UnityEngine.Object.FindObjectsOfType<GameObject>(true))
                if (g.name.Contains(token)) return g;
            return null;
        }

        private static string GetPath(Transform t)
        {
            var p = t.name;
            while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
            return p;
        }

        private static void ReportStats(StringBuilder sb)
        {
            long tris = 0; int renderers = 0; int shadowCasters = 0;
            var mats = new HashSet<Material>();
            int instanced = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(false))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                renderers++;
                if (r.shadowCastingMode != ShadowCastingMode.Off) shadowCasters++;
                foreach (var m in r.sharedMaterials)
                    if (m != null && mats.Add(m) && m.enableInstancing) instanced++;
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) tris += mf.sharedMesh.triangles.Length / 3;
                else if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null) tris += smr.sharedMesh.triangles.Length / 3;
            }
            sb.AppendLine($"[STATS] ActiveTris={tris:N0} (limit 350,000), Renderers={renderers}, UniqueMats={mats.Count} (Instanced={instanced}), ShadowCasters={shadowCasters}");
        }

        private static void CaptureFinalShots(StringBuilder sb)
        {
            var camGo = new GameObject("_TempVerifyCamFinal");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 42f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.824f, 0.902f, 0.969f, 1f);
            cam.farClipPlane = 240f;
            var rt = new RenderTexture(1024, 680, 24);
            cam.targetTexture = rt;
            var tex = new Texture2D(1024, 680, TextureFormat.RGB24, false);

            var shots = new (string file, Vector3 look, float dist, float yawDeg, float pitchDeg)[]
            {
                ("final_52deg_south.png",   new Vector3(-2f, 1.2f, -13.5f), 25f,  0f, 52f),
                ("final_52deg_ao_close.png",new Vector3(-7f, 1.3f,  -8.5f), 14f, 18f, 40f),
                ("final_52deg_bridges.png", new Vector3( 2f, 0.8f,  -1.0f), 24f, 12f, 52f),
                ("final_52deg_north.png",   new Vector3( 4f, 1.6f,  31.5f), 25f, -8f, 52f),
                ("final_52deg_east.png",    new Vector3(31f, 1.0f,   2.0f), 20f,-22f, 48f),
                ("final_overview.png",      new Vector3( 0f, 0.5f,   2.0f), 64f,  0f, 44f),
            };
            // Warm up 1 dummy frame so shaders/volumes/shadowmaps stabilize before final_52deg_south!
            cam.transform.position = new Vector3(0f, 18f, -24f);
            cam.transform.LookAt(Vector3.zero);
            cam.Render();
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
                sb.AppendLine($"[SHOT] {s.file}");
            }
            RenderTexture.active = null; cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(camGo);
        }
    }
}
#endif
