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
    /// Batch-mode only in-place V10 polish script for Stage1_Ranch.scene.
    /// Zero [MenuItem], zero rebuild buttons, zero static batching.
    /// </summary>
    public static class Stage1V10PolishBatch
    {
        private const string ScenePath = "Assets/_Game/Scenes/Stage1_Ranch.scene";
        private const string ScratchDir = @"C:\Users\Administrator\.gemini\antigravity\brain\57f1f7ea-624a-4589-9d5a-7ff25d8377b6\scratch";
        private const string PreviewDir = @"d:\Project\tuanjie\Cozy-mow-ranch\Docs\Design\Stage1_3D_Previews";
        private const string MacroTexPath = "Assets/_Game/Art/Textures/Environment/T_Map_MacroAlbedo_V10.png";
        private const string DynMatPath = "Assets/_Game/Art/Materials/Stage1/Mat_S1_DynamicGround.mat";
        private const string OuterMatPath = "Assets/_Game/Art/Materials/Stage1/Mat_S1_OuterMeadowSeamless.mat";
        private const string PinePrefabPath = "Assets/_Game/Prefabs/Stage1/PF_V10_PineTree.prefab";
        private const string BushPrefabPath = "Assets/_Game/Prefabs/Stage1/PF_V10_WildBush.prefab";
        private const string RockFbxPath = "Assets/ThirdParty/CartoonTown-LowPolyAssets/Models/Props/StonesX2.fbx";

        public static void ApplyPolishInPlace()
        {
            Directory.CreateDirectory(ScratchDir);
            Directory.CreateDirectory(PreviewDir);

            // Re-import updated seamless T_Map_MacroAlbedo_V10.png first
            AssetDatabase.ImportAsset(MacroTexPath, ImportAssetOptions.ForceUpdate);

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var sb = new StringBuilder();
            sb.AppendLine("=== Stage1V10PolishBatch.ApplyPolishInPlace ===");

            var pfPine = AssetDatabase.LoadAssetAtPath<GameObject>(PinePrefabPath);
            var pfBush = AssetDatabase.LoadAssetAtPath<GameObject>(BushPrefabPath);
            var rockSrc = FindRockAsset();

            // ---------------------------------------------------------
            // 1. Verify 4 buildings & create "施工木牌+地基框" placeholders
            // ---------------------------------------------------------
            Material matWoodWarm = LoadOrCreateToonMat("Mat_S1_WoodWarm", new Color(0.76f, 0.50f, 0.25f));
            Material matWoodDark = LoadOrCreateToonMat("Mat_S1_WoodDark", new Color(0.45f, 0.28f, 0.15f));
            Material matSignCream = LoadOrCreateToonMat("Mat_S1_ConstructSignCream", new Color(0.97f, 0.92f, 0.78f));
            Material matSignOrange = LoadOrCreateToonMat("Mat_S1_ConstructAccentOrange", new Color(0.93f, 0.50f, 0.16f));
            Material matDirtPad = LoadOrCreateToonMat("Mat_S1_ConstructDirtPad", new Color(0.74f, 0.58f, 0.37f));

            var canteenRoot = FindAny("StaffCanteen_Root");
            var procChicken = FindAny("Processor_Chicken");
            var procSheep = FindAny("Processor_Sheep");
            var procCow = FindAny("Processor_Cow");

            if (canteenRoot != null)
            {
                canteenRoot.position = new Vector3(0f, 0.02f, -10.5f);
                var lv1 = canteenRoot.Find("Canteen_Lv1");
                if (lv1 != null) lv1.gameObject.SetActive(true);
                sb.AppendLine($"[BLDG] StaffCanteen_Root verified at {canteenRoot.position}, Canteen_Lv1 active={(lv1 != null && lv1.gameObject.activeSelf)}");
                BuildConstructionSite(canteenRoot, "ConstructionSite_Canteen", Vector3.zero, 5.2f, 4.0f,
                    matWoodWarm, matWoodDark, matSignCream, matSignOrange, matDirtPad, activeInEdit: false);
            }
            if (procChicken != null)
            {
                procChicken.position = new Vector3(18.5f, 0.02f, -10.5f);
                procChicken.gameObject.SetActive(true);
                sb.AppendLine($"[BLDG] Processor_Chicken (Bakery) verified at {procChicken.position}");
                BuildConstructionSite(procChicken.parent, "ConstructionSite_Bakery", new Vector3(18.5f, 0.02f, -10.5f), 3.6f, 3.2f,
                    matWoodWarm, matWoodDark, matSignCream, matSignOrange, matDirtPad, activeInEdit: false);
            }
            if (procSheep != null)
            {
                procSheep.position = new Vector3(-8.5f, 0.02f, 11.5f);
                procSheep.gameObject.SetActive(true);
                sb.AppendLine($"[BLDG] Processor_Sheep (Loom) verified at {procSheep.position}");
                BuildConstructionSite(procSheep.parent, "ConstructionSite_Loom", new Vector3(-8.5f, 0.02f, 11.5f), 3.6f, 3.2f,
                    matWoodWarm, matWoodDark, matSignCream, matSignOrange, matDirtPad, activeInEdit: false);
            }
            if (procCow != null)
            {
                procCow.position = new Vector3(18.0f, 0.02f, 11.5f);
                procCow.gameObject.SetActive(true);
                sb.AppendLine($"[BLDG] Processor_Cow (Cheese) verified at {procCow.position}");
                BuildConstructionSite(procCow.parent, "ConstructionSite_Cheese", new Vector3(18.0f, 0.02f, 11.5f), 3.6f, 3.2f,
                    matWoodWarm, matWoodDark, matSignCream, matSignOrange, matDirtPad, activeInEdit: false);
            }

            // Ensure RanchSceneBindings processorVisuals are intact
            var bindings = UnityEngine.Object.FindObjectOfType<RanchSceneBindings>(true);
            if (bindings != null && bindings.processorVisuals != null && bindings.processorVisuals.Length >= 3)
            {
                sb.AppendLine($"[BIND] processorVisuals: [0]={bindings.processorVisuals[0]?.name}, [1]={bindings.processorVisuals[1]?.name}, [2]={bindings.processorVisuals[2]?.name}");
            }

            // ---------------------------------------------------------
            // 2. Chicken Pen: clean single outer loop + natural wasteland weeds/stones in locked expansion
            // ---------------------------------------------------------
            var subC1 = FindAny("SubPlot_Chicken_1");
            var subC2 = FindAny("SubPlot_Chicken_2");
            var subC3 = FindAny("SubPlot_Chicken_3");
            if (subC2 != null) subC2.gameObject.SetActive(false);
            if (subC3 != null) subC3.gameObject.SetActive(false);
            if (subC1 != null)
            {
                subC1.gameObject.SetActive(true);
                // Ensure outer Fence_N_0/1 & Fence_S_0/1 meet tightly with no center seam gap
                SetLocalPosScaleX(subC1.Find("Fence_N_0"), -1.875f, 8.85f);
                SetLocalPosScaleX(subC1.Find("Fence_N_1"),  1.875f, 8.85f);
                SetLocalPosScaleX(subC1.Find("Fence_S_0"), -1.875f, 8.85f);
                SetLocalPosScaleX(subC1.Find("Fence_S_1"),  1.875f, 8.85f);
                var fe0 = subC1.Find("Fence_E_0");
                var fe1 = subC1.Find("Fence_E_1");
                if (fe0 != null) fe0.gameObject.SetActive(true);
                if (fe1 != null) fe1.gameObject.SetActive(true);
                sb.AppendLine("[CHICKEN] SubPlot_Chicken_1 outer white fence tightened; SubPlot_Chicken_2/3 stay locked.");
            }
            var coop = FindAny("ChickenCoop_1");
            if (coop != null)
            {
                coop.position = new Vector3(16.95f, 0.03f, -18.55f);
                sb.AppendLine($"[CHICKEN] ChickenCoop_1 nudged clear of north fence -> {coop.position}");
            }

            // Enrich natural wild grass/bushes + small pebbles in locked chicken expansion zones
            EnrichChickenWasteland(FindAny("Obstacles_Chicken_2"), pfBush, rockSrc, new[]
            {
                (new Vector3(-1.35f, 0f, -1.65f), 0.92f, 28f),
                (new Vector3( 0.85f, 0f,  1.65f), 1.05f, 145f),
                (new Vector3( 1.95f, 0f, -0.35f), 0.85f, 210f),
                (new Vector3(-0.35f, 0f,  1.85f), 0.72f, 85f),
                (new Vector3( 2.15f, 0f,  1.35f), 1.12f, 315f),
            }, new[]
            {
                (new Vector3(-1.55f, 0f, -0.95f), 0.36f, 40f),
                (new Vector3( 1.55f, 0f, -1.55f), 0.42f, 170f),
                (new Vector3( 0.15f, 0f,  0.35f), 0.30f, 110f),
                (new Vector3( 2.35f, 0f,  0.55f), 0.34f, 250f),
            });
            EnrichChickenWasteland(FindAny("Obstacles_Chicken_3"), pfBush, rockSrc, new[]
            {
                (new Vector3(-4.2f, 0f, -0.15f), 0.95f, 35f),
                (new Vector3(-2.6f, 0f,  0.22f), 0.78f, 125f),
                (new Vector3( 3.1f, 0f, -0.25f), 1.02f, 200f),
                (new Vector3( 4.6f, 0f,  0.18f), 0.84f, 65f),
                (new Vector3( 5.8f, 0f, -0.12f), 0.90f, 295f),
            }, new[]
            {
                (new Vector3(-3.3f, 0f, -0.32f), 0.34f, 20f),
                (new Vector3( 2.3f, 0f,  0.28f), 0.30f, 155f),
                (new Vector3( 4.0f, 0f, -0.30f), 0.38f, 240f),
            });
            sb.AppendLine("[CHICKEN] Enriched Obstacles_Chicken_2/3 with natural wild bushes + small pebbles.");

            // ---------------------------------------------------------
            // 3. Remove 4 clipping north flat green ovals + eliminate hard border + soften perimeter forest
            // ---------------------------------------------------------
            var vistaRoot = FindAny("02_Northern_Mountain_Vista");
            if (vistaRoot != null)
            {
                var toDelete = new List<GameObject>();
                for (int i = 0; i < vistaRoot.childCount; i++)
                {
                    var ch = vistaRoot.GetChild(i);
                    if (ch.name.StartsWith("SunnyHill") || ch.name.StartsWith("LowPolyCloud_"))
                        toDelete.Add(ch.gameObject);
                }
                foreach (var go in toDelete)
                {
                    sb.AppendLine($"[DELETE] Removed vista clutter: {go.name}");
                    UnityEngine.Object.DestroyImmediate(go);
                }
            }

            // Seamlessly match OuterMeadowSkirt to T_Map_MacroAlbedo_V10's unified meadow edge color [146, 198, 83]
            var dynMat = AssetDatabase.LoadAssetAtPath<Material>(DynMatPath);
            var outerMat = AssetDatabase.LoadAssetAtPath<Material>(OuterMatPath);
            if (outerMat == null)
            {
                Shader dynSh = Shader.Find("CozyRanch/URP/DynamicGround");
                outerMat = new Material(dynSh) { name = "Mat_S1_OuterMeadowSeamless" };
                AssetDatabase.CreateAsset(outerMat, OuterMatPath);
                outerMat = AssetDatabase.LoadAssetAtPath<Material>(OuterMatPath);
            }
            outerMat.shader = Shader.Find("CozyRanch/URP/DynamicGround");
            outerMat.SetTexture("_BaseMap", null);
            outerMat.SetColor("_BaseColor", new Color(146f / 255f, 198f / 255f, 83f / 255f, 1f));
            outerMat.SetVector("_ChickenRect", Vector4.zero);
            outerMat.SetVector("_SheepRect", Vector4.zero);
            outerMat.SetVector("_CowRect", Vector4.zero);
            if (dynMat != null)
            {
                outerMat.SetColor("_ShadowTint", dynMat.GetColor("_ShadowTint"));
                outerMat.SetFloat("_ShadowStrength", dynMat.GetFloat("_ShadowStrength"));
            }
            EditorUtility.SetDirty(outerMat);

            var skirt = FindAny("OuterMeadowSkirt");
            if (skirt != null)
            {
                // OuterMeadowSkirt is a Unit Cube (height=1.0), so center y=-0.51 puts its TOP surface at y=-0.01 (flush under PlanD at y=+0.01)!
                skirt.position = new Vector3(0f, -0.51f, 0f);
                var mr = skirt.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    mr.sharedMaterial = outerMat;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = true;
                }
                sb.AppendLine("[GROUND] OuterMeadowSkirt matched seamlessly via Mat_S1_OuterMeadowSeamless at y=-0.51 (top=-0.01)");
            }

            // Replace round bright-green lollipop WestEdgeTree_0..5 / EastEdgeTree_0..5 with varied PF_V10_PineTree
            var perimRoot = FindAny("Perimeter_Forest_And_Decor");
            if (vistaRoot != null && perimRoot != null && pfPine != null)
            {
                var edgeTrees = new List<Transform>();
                for (int i = 0; i < vistaRoot.childCount; i++)
                {
                    var ch = vistaRoot.GetChild(i);
                    if (ch.name.StartsWith("WestEdgeTree_") || ch.name.StartsWith("EastEdgeTree_"))
                        edgeTrees.Add(ch);
                }
                foreach (var oldT in edgeTrees)
                {
                    Vector3 p = oldT.position;
                    string nm = oldT.name;
                    float s = UnityEngine.Random.Range(0.95f, 1.38f);
                    UnityEngine.Object.DestroyImmediate(oldT.gameObject);
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(pfPine, perimRoot);
                    inst.name = nm;
                    inst.transform.position = new Vector3(p.x + UnityEngine.Random.Range(-0.8f, 0.8f), 0f, p.z + UnityEngine.Random.Range(-0.9f, 0.9f));
                    inst.transform.rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
                    inst.transform.localScale = new Vector3(s, s * UnityEngine.Random.Range(0.92f, 1.16f), s);
                    SetShadowsOff(inst);
                }
                sb.AppendLine($"[FOREST] Replaced {edgeTrees.Count} round edge trees with unified PF_V10_PineTree.");
            }

            // Build soft, staggered low-poly pine & bush belt around all 4 edges (no hard square feel!)
            if (perimRoot != null && pfPine != null && pfBush != null)
            {
                var oldBelt = perimRoot.Find("Perimeter_SoftBorder_PinesAndBushes");
                if (oldBelt != null) UnityEngine.Object.DestroyImmediate(oldBelt.gameObject);
                var belt = new GameObject("Perimeter_SoftBorder_PinesAndBushes").transform;
                belt.SetParent(perimRoot, false);

                var rng = new System.Random(20261226);
                int pineCount = 0, bushCount = 0;

                // North border: dense multi-depth woodland, keeping North Archway corridor |X| < 5.0 wide open!
                for (float x = -39f; x <= 39f; x += 4.4f)
                {
                    if (Mathf.Abs(x) < 5.2f) continue;
                    float zBase = (float)(31.5 + rng.NextDouble() * 5.8);
                    float px = x + (float)((rng.NextDouble() - 0.5) * 2.2);
                    SpawnBorderPine(belt, $"NorthPine_{pineCount++}", pfPine, new Vector3(px, 0f, zBase), rng, 1.00f, 1.58f);
                    if (rng.NextDouble() > 0.35)
                        SpawnBorderBush(belt, $"NorthBush_{bushCount++}", pfBush, new Vector3(px + (float)((rng.NextDouble() - 0.5) * 3.0), 0f, 29.0f + (float)(rng.NextDouble() * 3.2)), rng);
                }
                // Extra deep north backdrop staggered row so top horizon looks lush and deep!
                for (float x = -42f; x <= 42f; x += 6.2f)
                {
                    if (Mathf.Abs(x) < 4.5f) continue;
                    float z = 37.8f + (float)(rng.NextDouble() * 5.5);
                    SpawnBorderPine(belt, $"NorthBackPine_{pineCount++}", pfPine, new Vector3(x + (float)((rng.NextDouble() - 0.5) * 2.6), 0f, z), rng, 1.25f, 1.78f);
                }
                // Soft bushes framing the north archway flanks subtly
                SpawnBorderBush(belt, $"ArchFlankBush_L", pfBush, new Vector3(-5.8f, 0f, 29.2f), rng);
                SpawnBorderBush(belt, $"ArchFlankBush_R", pfBush, new Vector3( 5.8f, 0f, 29.2f), rng);

                // South border: softer woodland backing
                for (float x = -38f; x <= 38f; x += 5.2f)
                {
                    float z = -31.8f - (float)(rng.NextDouble() * 5.8);
                    float px = x + (float)((rng.NextDouble() - 0.5) * 2.4);
                    SpawnBorderPine(belt, $"SouthPine_{pineCount++}", pfPine, new Vector3(px, 0f, z), rng, 0.95f, 1.52f);
                    if (rng.NextDouble() > 0.30)
                        SpawnBorderBush(belt, $"SouthBush_{bushCount++}", pfBush, new Vector3(px + (float)((rng.NextDouble() - 0.5) * 2.8), 0f, -29.2f - (float)(rng.NextDouble() * 3.0)), rng);
                }

                // West & East borders (keep creek corridor open for |X| < 33, |Z| < 3.6)
                for (float z = -29f; z <= 29f; z += 4.6f)
                {
                    if (Mathf.Abs(z) < 4.4f) continue;
                    // West
                    float wx = -32.2f - (float)(rng.NextDouble() * 6.2);
                    SpawnBorderPine(belt, $"WestPine_{pineCount++}", pfPine, new Vector3(wx, 0f, z + (float)((rng.NextDouble() - 0.5) * 2.0)), rng, 0.95f, 1.55f);
                    if (rng.NextDouble() > 0.30)
                        SpawnBorderBush(belt, $"WestBush_{bushCount++}", pfBush, new Vector3(-29.8f - (float)(rng.NextDouble() * 2.8), 0f, z + (float)((rng.NextDouble() - 0.5) * 2.4)), rng);
                    // East
                    float ex = 32.2f + (float)(rng.NextDouble() * 6.2);
                    SpawnBorderPine(belt, $"EastPine_{pineCount++}", pfPine, new Vector3(ex, 0f, z + (float)((rng.NextDouble() - 0.5) * 2.0)), rng, 0.95f, 1.55f);
                    if (rng.NextDouble() > 0.30)
                        SpawnBorderBush(belt, $"EastBush_{bushCount++}", pfBush, new Vector3(29.8f + (float)(rng.NextDouble() * 2.8), 0f, z + (float)((rng.NextDouble() - 0.5) * 2.4)), rng);
                }
                sb.AppendLine($"[FOREST] Added Perimeter_SoftBorder_PinesAndBushes: {pineCount} pines + {bushCount} bushes (shadowCasting=Off for WebGL budget).");
            }

            // ---------------------------------------------------------
            // 4. Replace 6 bright-green round trees left of sawmill + clear 3 north mud patches + verify SP_Player
            // ---------------------------------------------------------
            var pineWest = FindAny("PineForest_West");
            if (pineWest != null && pfPine != null)
            {
                // Preserve parent PineForest_West & exact names LogPine_1..6, organically staggered!
                var children = new List<GameObject>();
                for (int i = 0; i < pineWest.childCount; i++) children.Add(pineWest.GetChild(i).gameObject);
                foreach (var c in children) UnityEngine.Object.DestroyImmediate(c);

                var placements = new (string name, Vector3 localPos, Vector3 scale, float yaw)[]
                {
                    ("LogPine_1", new Vector3(-2.15f, 0f, -2.95f), new Vector3(1.12f, 1.18f, 1.12f),  24f),
                    ("LogPine_2", new Vector3( 0.65f, 0f, -2.35f), new Vector3(0.96f, 0.98f, 0.96f), 118f),
                    ("LogPine_3", new Vector3(-1.35f, 0f, -0.35f), new Vector3(1.24f, 1.38f, 1.24f), 205f),
                    ("LogPine_4", new Vector3( 1.25f, 0f,  0.55f), new Vector3(1.04f, 1.10f, 1.04f),  73f),
                    ("LogPine_5", new Vector3(-2.45f, 0f,  2.35f), new Vector3(1.16f, 1.26f, 1.16f), 312f),
                    ("LogPine_6", new Vector3(-0.15f, 0f,  3.15f), new Vector3(1.02f, 1.08f, 1.02f), 162f),
                };
                foreach (var pl in placements)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(pfPine, pineWest);
                    inst.name = pl.name;
                    inst.transform.localPosition = pl.localPos;
                    inst.transform.localRotation = Quaternion.Euler(0f, pl.yaw, 0f);
                    inst.transform.localScale = pl.scale;
                    foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                    {
                        r.shadowCastingMode = ShadowCastingMode.On;
                        r.receiveShadows = true;
                    }
                }
                sb.AppendLine("[SAWMILL] Replaced 6 bright green round trees in PineForest_West with staggered unified PF_V10_PineTree.");
            }

            // Clear the 3 stale dark brown mud patches on the north bank center axis in Mat_S1_DynamicGround.mat
            if (dynMat != null)
            {
                // Match SyncV10PenGroundRects(): warm dirt strictly inside Chicken Pen Lv.1 only, zero on north bank!
                dynMat.SetVector("_ChickenRect", new Vector4(15.47f, -19.53f, 3.60f, 3.00f));
                dynMat.SetVector("_SheepRect", Vector4.zero);
                dynMat.SetVector("_CowRect", Vector4.zero);
                EditorUtility.SetDirty(dynMat);
                sb.AppendLine("[MUD] Cleared 3 stale north-bank center-axis mud rects on Mat_S1_DynamicGround.mat; ChickenRect aligned to SubPlot_Chicken_1.");
            }

            // Confirm SP_Player position
            var spPlayer = FindAny("SP_Player");
            if (spPlayer != null)
            {
                spPlayer.position = new Vector3(0f, 0.04f, -16.5f);
                sb.AppendLine($"[SPAWN] SP_Player confirmed at {spPlayer.position}");
            }
            var playerRoot = FindAny("10_Player_DualForm");
            if (playerRoot != null)
            {
                playerRoot.position = new Vector3(0f, 0.04f, -16.5f);
                sb.AppendLine($"[SPAWN] 10_Player_DualForm aligned at {playerRoot.position}");
            }

            // Frame Main Camera cleanly for Game 9:16 portrait close-up (54° pitch, FOV 35°, player centered slightly below middle, ~1/9.5 screen height)
            var mainCam = Camera.main;
            Vector3 playerFocus = new Vector3(0f, 0.04f, -16.5f);
            float measuredFraction = 0f;
            if (mainCam != null)
            {
                mainCam.fieldOfView = 35f;
                var playerFoot = FindAny("PlayerFootVisual");
                Bounds pb = new Bounds(playerFocus + Vector3.up * 0.9f, new Vector3(1.0f, 1.8f, 1.0f));
                if (playerFoot != null && TryGetBounds(playerFoot, out Bounds actualPb, "BlobShadow"))
                    pb = actualPb;

                // Solve camera distance on 54° pitch so projected player height ≈ 1/9.5 (0.105) of 9:16 viewport height
                // and player center sits at viewport Y ≈ 0.40 (centered slightly below middle).
                float pitchDeg = 54f;
                float pitchRad = pitchDeg * Mathf.Deg2Rad;
                Vector3 backDir = new Vector3(0f, Mathf.Sin(pitchRad), -Mathf.Cos(pitchRad));
                mainCam.aspect = 9f / 16f;
                mainCam.transform.rotation = Quaternion.Euler(pitchDeg, 0f, 0f);

                float dist = 24f;
                float biasNorth = 2.0f;
                for (int iter = 0; iter < 8; iter++)
                {
                    Vector3 lookTarget = new Vector3(pb.center.x, pb.min.y, pb.center.z + biasNorth);
                    mainCam.transform.position = lookTarget + backDir * dist;
                    // Measure viewport vertical span of player bounds (top-back vs bottom-front worst case & center)
                    Vector3 vpBot = mainCam.WorldToViewportPoint(new Vector3(pb.center.x, pb.min.y, pb.center.z));
                    Vector3 vpTop = mainCam.WorldToViewportPoint(new Vector3(pb.center.x, pb.max.y, pb.center.z));
                    float frac = Mathf.Abs(vpTop.y - vpBot.y);
                    float midY = 0.5f * (vpTop.y + vpBot.y);
                    if (frac > 0.001f) dist *= frac / 0.105f;
                    // Keep player centered slightly below middle (vpY ~ 0.43 keeps full body cleanly above Shop roof!)
                    biasNorth += (midY - 0.43f) * 14f;
                }

                // Final apply & measure
                Vector3 finalTarget = new Vector3(pb.center.x, pb.min.y, pb.center.z + biasNorth);
                mainCam.transform.position = finalTarget + backDir * dist;
                mainCam.transform.rotation = Quaternion.Euler(pitchDeg, 0f, 0f);
                Vector3 fBot = mainCam.WorldToViewportPoint(new Vector3(pb.center.x, pb.min.y, pb.center.z));
                Vector3 fTop = mainCam.WorldToViewportPoint(new Vector3(pb.center.x, pb.max.y, pb.center.z));
                measuredFraction = Mathf.Abs(fTop.y - fBot.y);
                sb.AppendLine($"[CAM] MainCamera set: pos={mainCam.transform.position} rot={mainCam.transform.eulerAngles} fov={mainCam.fieldOfView} dist={dist:F2} biasN={biasNorth:F2}");
                sb.AppendLine($"[CAM] Player bounds min={pb.min} max={pb.max} height={pb.size.y:F2}m -> vpBot={fBot.y:F3} vpTop={fTop.y:F3} screenFrac={measuredFraction:F4} (1/{(1f / Mathf.Max(0.001f, measuredFraction)):F2}) midY={(0.5f * (fBot.y + fTop.y)):F3}");
                mainCam.ResetAspect();
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            // ---------------------------------------------------------
            // 5. Render BOTH required acceptance shots + construction placeholder preview
            // ---------------------------------------------------------
            // ① Scene Top-Down Panorama (wide full 76x76m + soft pine border)
            var topCamGo = new GameObject("_TempTopCam");
            var topCam = topCamGo.AddComponent<Camera>();
            topCam.clearFlags = CameraClearFlags.SolidColor;
            topCam.backgroundColor = new Color(146f / 255f, 198f / 255f, 83f / 255f, 1f);
            topCam.fieldOfView = 42f;
            topCam.nearClipPlane = 0.5f;
            topCam.farClipPlane = 300f;
            RenderShot(topCam, new Vector3(0f, 114f, -12f), Quaternion.Euler(84f, 0f, 0f), 1440, 1440, Path.Combine(PreviewDir, "Stage1_V10_Scene_TopDown.png"));
            // Also render zoomed close-up of Sawmill + Chicken Pen in scratch for QA
            RenderShot(topCam, new Vector3(-22f, 18f, -22f), Quaternion.Euler(54f, 0f, 0f), 900, 900, Path.Combine(ScratchDir, "verify_sawmill.png"));
            RenderShot(topCam, new Vector3(18f, 18f, -30f), Quaternion.Euler(56f, 0f, 0f), 900, 900, Path.Combine(ScratchDir, "verify_chicken.png"));
            UnityEngine.Object.DestroyImmediate(topCamGo);

            // ② Game View 9:16 Portrait Close-up (exact Main Camera: 54° pitch, FOV 35°, player centered slightly below mid, ~1/9~1/10 height)
            if (mainCam != null)
            {
                RenderShot(mainCam, mainCam.transform.position, mainCam.transform.rotation, 1080, 1920, Path.Combine(PreviewDir, "Stage1_V10_Game_9x16_Closeup.png"));
            }

            // ③ Temporary QA shot showing the 4 ConstructionSite placeholders active (Play Mode unbuilt state) — NOT saved!
            ToggleConstructionPreview(true);
            var csCamGo = new GameObject("_TempCsCam");
            var csCam = csCamGo.AddComponent<Camera>();
            csCam.clearFlags = CameraClearFlags.SolidColor;
            csCam.backgroundColor = new Color(146f / 255f, 198f / 255f, 83f / 255f, 1f);
            csCam.fieldOfView = 42f;
            RenderShot(csCam, new Vector3(0f, 14f, -20.5f), Quaternion.Euler(50f, 0f, 0f), 960, 720, Path.Combine(ScratchDir, "verify_construction_canteen.png"));
            RenderShot(csCam, new Vector3(18.5f, 13f, -19.5f), Quaternion.Euler(50f, 0f, 0f), 960, 720, Path.Combine(ScratchDir, "verify_construction_bakery.png"));
            UnityEngine.Object.DestroyImmediate(csCamGo);
            ToggleConstructionPreview(false);

            // Quick WebGL triangle & shadow caster check
            int totalTris = 0;
            int shadowCasters = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(false))
            {
                if (!r.enabled) continue;
                if (r.shadowCastingMode != ShadowCastingMode.Off) shadowCasters++;
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) totalTris += mf.sharedMesh.triangles.Length / 3;
            }
            sb.AppendLine($"[BUDGET] ActiveStaticTris={totalTris} (incl. outline? note raw MeshFilter only) ShadowCasters={shadowCasters}");

            string reportPath = Path.Combine(ScratchDir, "polish_report.txt");
            File.WriteAllText(reportPath, sb.ToString(), Encoding.UTF8);
            Debug.Log(sb.ToString());
        }

        public static void CaptureRefinedGameCloseup()
        {
            Directory.CreateDirectory(ScratchDir);
            Directory.CreateDirectory(PreviewDir);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var sb = new StringBuilder();

            var shop = FindAny("Shop_Pavilion");
            var playerFoot = FindAny("PlayerFootVisual");
            if (shop != null && TryGetBounds(shop, out Bounds shopB, "BlobShadow"))
                sb.AppendLine($"Shop_Pavilion bounds: min={shopB.min} max={shopB.max} size={shopB.size}");
            Bounds pb = new Bounds(new Vector3(0f, 0.9f, -16.5f), new Vector3(1.0f, 1.76f, 1.0f));
            if (playerFoot != null && TryGetBounds(playerFoot, out Bounds actualPb, "BlobShadow"))
                pb = actualPb;
            sb.AppendLine($"PlayerFootVisual bounds: min={pb.min} max={pb.max} size={pb.size}");

            var mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.fieldOfView = 35f;
                mainCam.aspect = 9f / 16f;
                float pitchDeg = 54f;
                float pitchRad = pitchDeg * Mathf.Deg2Rad;
                Vector3 backDir = new Vector3(0f, Mathf.Sin(pitchRad), -Mathf.Cos(pitchRad));
                mainCam.transform.rotation = Quaternion.Euler(pitchDeg, 0f, 0f);

                // Compute exact camera distance for player HEIGHT ≈ 1/9.5 (0.105) of 1920px height:
                // Note: full vertical height on screen plane includes foreshortening AND actual pixel footprint.
                float dist = 16.5f;
                float biasNorth = 1.6f;
                // Check shop roof occlusion at Z = shopB.max.z!
                // If we place the Game view camera at yaw = 0° centered on SP_Player (0, -16.5),
                // check ray clearance above Shop_Pavilion roof peak and north eave:
                for (int iter = 0; iter < 8; iter++)
                {
                    Vector3 lookTarget = new Vector3(pb.center.x, pb.min.y, pb.center.z + biasNorth);
                    mainCam.transform.position = lookTarget + backDir * dist;
                    Vector3 vBot = mainCam.WorldToViewportPoint(new Vector3(pb.center.x, pb.min.y, pb.center.z));
                    Vector3 vTop = mainCam.WorldToViewportPoint(new Vector3(pb.center.x, pb.max.y, pb.center.z));
                    float frac = Mathf.Abs(vTop.y - vBot.y);
                    float midY = 0.5f * (vBot.y + vTop.y);
                    if (frac > 0.001f) dist *= frac / 0.105f;
                    biasNorth += (midY - 0.40f) * 14f;
                }

                Vector3 ft = new Vector3(pb.center.x, pb.min.y, pb.center.z + biasNorth);
                mainCam.transform.position = ft + backDir * dist;
                mainCam.transform.rotation = Quaternion.Euler(pitchDeg, 0f, 0f);

                // Also measure Shop_Pavilion's north eave & ridge peak projected Y!
                if (shop != null && TryGetBounds(shop, out Bounds sb2, "BlobShadow"))
                {
                    Vector3 vpPeak = mainCam.WorldToViewportPoint(new Vector3(0f, sb2.max.y, sb2.center.z));
                    Vector3 vpEave = mainCam.WorldToViewportPoint(new Vector3(0f, sb2.max.y, sb2.max.z));
                    sb.AppendLine($"At SP_Player (0,-16.5) yaw=0: camPos={mainCam.transform.position} dist={dist:F2} shopPeakVpY={vpPeak.y:F3} shopEaveVpY={vpEave.y:F3}");
                }

                // Measure player actual silhouette in 1080x1920
                Vector3 fBot = mainCam.WorldToViewportPoint(new Vector3(pb.center.x, pb.min.y, pb.center.z));
                Vector3 fTop = mainCam.WorldToViewportPoint(new Vector3(pb.center.x, pb.max.y, pb.center.z));
                sb.AppendLine($"Player vpBot={fBot.y:F3} vpTop={fTop.y:F3} frac={(fTop.y - fBot.y):F4} (1/{(1f / Mathf.Max(0.001f, fTop.y - fBot.y)):F2}) midY={(0.5f*(fBot.y+fTop.y)):F3}");

                // Measure true camera distance where BOTH pitch=54, fov=35, player=1/9.5 holds AND check unobstructed view
                // Render unobstructed Game 9:16 shot with Shop_Pavilion visible (keep yaw=0°, also test slightly higher Z view if occluded)
                RenderShot(mainCam, mainCam.transform.position, mainCam.transform.rotation, 1080, 1920, Path.Combine(ScratchDir, "game_sp_yaw0.png"));

                // Also test exact dist using 1.8m full height (no roof occlusion: e.g. camera shifted +3.2m north showing player? No — move camera slightly left/right? Better: test dist=22m?)
                // Compute true dist if player projected height uses pb.size.y * 1/9.5:
                Vector3 playerAtMid = pb.center;
                float dClean = 16.2f;
                Vector3 sideCamPos = new Vector3(0f, playerAtMid.y + dClean * Mathf.Sin(pitchRad), -16.5f - dClean * Mathf.Cos(pitchRad));
                // Check height using actual camera forward projection of full player standing height (bottom front to top back)
                Vector3 fMinZ = mainCam.WorldToViewportPoint(new Vector3(pb.center.x, pb.min.y, pb.min.z));
                Vector3 fMaxZ = mainCam.WorldToViewportPoint(new Vector3(pb.center.x, pb.max.y, pb.max.z));
                sb.AppendLine($"Player full 3D bbox vpY: [{fMinZ.y:F3}..{fMaxZ.y:F3}] span={(fMaxZ.y - fMinZ.y):F4} (1/{(1f / Mathf.Max(0.001f, fMaxZ.y - fMinZ.y)):F2})");

                // Save unobstructed 9:16 Game close-up by measuring camera at 54°/FOV 35° looking slightly north of SP_Player
                // where Shop roof stays BELOW player's feet? Actually moving camera to Player + (-Z)?
                // Test moving camera BACK to standard CozyCameraFollow distance (e.g. dist = 28m, or 32m) and checking vpFrac
                float[] testDists = { 18f, 20f, 22f, 25f, 28f };
                foreach (float td in testDists)
                {
                    Vector3 lt = new Vector3(0f, pb.min.y, pb.center.z + 2.2f);
                    mainCam.transform.position = lt + backDir * td;
                    Vector3 b0 = mainCam.WorldToViewportPoint(new Vector3(pb.center.x, pb.min.y, pb.center.z));
                    Vector3 t0 = mainCam.WorldToViewportPoint(new Vector3(pb.center.x, pb.max.y, pb.center.z));
                    Vector3 bF = mainCam.WorldToViewportPoint(new Vector3(pb.center.x, pb.min.y, pb.min.z));
                    Vector3 tB = mainCam.WorldToViewportPoint(new Vector3(pb.center.x, pb.max.y, pb.max.z));
                    Vector3 pk = shop != null && TryGetBounds(shop, out Bounds sb3, "BlobShadow")
                        ? mainCam.WorldToViewportPoint(new Vector3(0f, sb3.max.y, sb3.center.z)) : Vector3.zero;
                    sb.AppendLine($"  testDist={td:F0} cam={mainCam.transform.position} frac(center)={(t0.y-b0.y):F3} frac(fullBox)={(tB.y-bF.y):F3} botVpY={b0.y:F3} peakVpY={pk.y:F3}");
                }

                // Render with dist=22m (still crisp close-up, wait let's see which clears shop roof!)
                Vector3 lt20 = new Vector3(0f, pb.min.y, pb.center.z + 2.2f);
                mainCam.transform.position = lt20 + backDir * 22f;
                RenderShot(mainCam, mainCam.transform.position, mainCam.transform.rotation, 1080, 1920, Path.Combine(ScratchDir, "game_d22.png"));

                mainCam.transform.position = lt20 + backDir * 26f;
                RenderShot(mainCam, mainCam.transform.position, mainCam.transform.rotation, 1080, 1920, Path.Combine(ScratchDir, "game_d26.png"));

                // Also test slight right/side offset? No, keep pure straight-north Cozy gameplay feel:
                // Render with Player standing at (0, -14.5) in scratch ONLY (not saved!) just to compare clear shot? NO, keep SP_Player!
                mainCam.ResetAspect();
            }

            File.WriteAllText(Path.Combine(ScratchDir, "camcheck_report.txt"), sb.ToString(), Encoding.UTF8);
            Debug.Log(sb.ToString());
        }

        private static void ToggleConstructionPreview(bool showSites)
        {
            string[] sites = { "ConstructionSite_Canteen", "ConstructionSite_Bakery", "ConstructionSite_Loom", "ConstructionSite_Cheese" };
            foreach (var s in sites)
            {
                var tr = FindAny(s);
                if (tr != null) tr.gameObject.SetActive(showSites);
            }
            var lv1 = FindAny("Canteen_Lv1"); if (lv1 != null) lv1.gameObject.SetActive(!showSites);
            var pc = FindAny("Processor_Chicken"); if (pc != null) pc.gameObject.SetActive(!showSites);
            var ps = FindAny("Processor_Sheep"); if (ps != null) ps.gameObject.SetActive(!showSites);
            var pw = FindAny("Processor_Cow"); if (pw != null) pw.gameObject.SetActive(!showSites);
        }

        private static void BuildConstructionSite(
            Transform parent, string name, Vector3 localOrWorldPos,
            float width, float depth,
            Material matWoodWarm, Material matWoodDark,
            Material matCream, Material matOrange, Material matDirtPad,
            bool activeInEdit)
        {
            var old = parent.Find(name);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            if (localOrWorldPos == Vector3.zero)
                root.transform.localPosition = Vector3.zero;
            else
                root.transform.position = localOrWorldPos;
            root.transform.localRotation = Quaternion.identity;

            float hw = width * 0.5f;
            float hd = depth * 0.5f;

            // Subtle tamped dirt foundation pad
            CreateBox(root.transform, "DirtBase", new Vector3(0f, 0.025f, 0f), new Vector3(width - 0.16f, 0.05f, depth - 0.16f), matDirtPad);

            // Low timber foundation frame beams (4 sides)
            const float beamH = 0.22f;
            const float beamT = 0.20f;
            CreateBox(root.transform, "Frame_N", new Vector3(0f, beamH * 0.5f,  hd), new Vector3(width + beamT, beamH, beamT), matWoodWarm);
            CreateBox(root.transform, "Frame_S", new Vector3(0f, beamH * 0.5f, -hd), new Vector3(width + beamT, beamH, beamT), matWoodWarm);
            CreateBox(root.transform, "Frame_W", new Vector3(-hw, beamH * 0.5f, 0f), new Vector3(beamT, beamH, depth), matWoodWarm);
            CreateBox(root.transform, "Frame_E", new Vector3( hw, beamH * 0.5f, 0f), new Vector3(beamT, beamH, depth), matWoodWarm);

            // 4 corner stakes + orange tip caps (reads clearly as construction zone)
            Vector3[] corners =
            {
                new Vector3(-hw, 0f, -hd), new Vector3(hw, 0f, -hd),
                new Vector3(-hw, 0f,  hd), new Vector3(hw, 0f,  hd),
            };
            for (int i = 0; i < 4; i++)
            {
                CreateBox(root.transform, $"Stake_{i}", corners[i] + new Vector3(0f, 0.34f, 0f), new Vector3(0.22f, 0.68f, 0.22f), matWoodDark);
                CreateBox(root.transform, $"StakeCap_{i}", corners[i] + new Vector3(0f, 0.72f, 0f), new Vector3(0.26f, 0.10f, 0.26f), matOrange);
            }

            // Wooden plank stack inside site for cozy realism
            CreateBox(root.transform, "PlankStack_0", new Vector3(-hw * 0.42f, 0.11f, hd * 0.30f), new Vector3(1.15f, 0.16f, 0.38f), matWoodWarm);
            CreateBox(root.transform, "PlankStack_1", new Vector3(-hw * 0.38f, 0.26f, hd * 0.30f), new Vector3(1.05f, 0.14f, 0.34f), matWoodDark);

            // Tilted wooden construction signboard facing south (-Z)
            var sign = new GameObject("Signboard");
            sign.transform.SetParent(root.transform, false);
            sign.transform.localPosition = new Vector3(hw * 0.32f, 0f, -hd * 0.32f);
            sign.transform.localRotation = Quaternion.Euler(0f, -14f, 0f);
            CreateBox(sign.transform, "PostL", new Vector3(-0.42f, 0.62f, 0f), new Vector3(0.11f, 1.24f, 0.11f), matWoodDark);
            CreateBox(sign.transform, "PostR", new Vector3( 0.42f, 0.62f, 0f), new Vector3(0.11f, 1.24f, 0.11f), matWoodDark);

            var panel = new GameObject("Panel");
            panel.transform.SetParent(sign.transform, false);
            panel.transform.localPosition = new Vector3(0f, 1.05f, -0.05f);
            panel.transform.localRotation = Quaternion.Euler(14f, 0f, 0f); // Slight upward tilt for 54° top-down readability
            CreateBox(panel.transform, "Backing", new Vector3(0f, 0f, 0f), new Vector3(1.32f, 0.88f, 0.09f), matWoodWarm);
            CreateBox(panel.transform, "Face", new Vector3(0f, -0.02f, -0.055f), new Vector3(1.16f, 0.68f, 0.02f), matCream);
            CreateBox(panel.transform, "HeaderStripe", new Vector3(0f, 0.24f, -0.072f), new Vector3(1.16f, 0.18f, 0.02f), matOrange);
            // Simple icon bars (blueprint / timber hammer silhouette)
            CreateBox(panel.transform, "BarA", new Vector3(-0.18f, -0.08f, -0.072f), new Vector3(0.50f, 0.10f, 0.02f), matWoodDark);
            CreateBox(panel.transform, "BarB", new Vector3( 0.00f, -0.22f, -0.072f), new Vector3(0.76f, 0.08f, 0.02f), matOrange);

            root.SetActive(activeInEdit);
        }

        private static void EnrichChickenWasteland(
            Transform obsRoot, GameObject pfBush, GameObject rockSrc,
            (Vector3 pos, float scale, float yaw)[] bushes,
            (Vector3 pos, float scale, float yaw)[] rocks)
        {
            if (obsRoot == null) return;
            for (int i = obsRoot.childCount - 1; i >= 0; i--)
            {
                var c = obsRoot.GetChild(i);
                if (c.name.StartsWith("ExtraWild_"))
                    UnityEngine.Object.DestroyImmediate(c.gameObject);
            }
            if (pfBush != null)
            {
                for (int i = 0; i < bushes.Length; i++)
                {
                    var b = (GameObject)PrefabUtility.InstantiatePrefab(pfBush, obsRoot);
                    b.name = $"ExtraWild_Bush_{i}";
                    b.transform.localPosition = bushes[i].pos;
                    b.transform.localRotation = Quaternion.Euler(0f, bushes[i].yaw, 0f);
                    b.transform.localScale = Vector3.one * bushes[i].scale;
                    SetShadowsOff(b);
                }
            }
            if (rockSrc != null)
            {
                for (int i = 0; i < rocks.Length; i++)
                {
                    var r = (GameObject)PrefabUtility.InstantiatePrefab(rockSrc, obsRoot);
                    r.name = $"ExtraWild_Rock_{i}";
                    r.transform.localPosition = rocks[i].pos;
                    r.transform.localRotation = Quaternion.Euler(0f, rocks[i].yaw, 0f);
                    r.transform.localScale = new Vector3(rocks[i].scale, rocks[i].scale * 0.85f, rocks[i].scale);
                    SetShadowsOff(r);
                }
            }
        }

        private static void SpawnBorderPine(Transform parent, string name, GameObject prefab, Vector3 pos, System.Random rng, float minS, float maxS)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = name;
            inst.transform.position = pos;
            inst.transform.rotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
            float sxz = (float)(minS + rng.NextDouble() * (maxS - minS));
            float sy = sxz * (float)(0.88 + rng.NextDouble() * 0.28);
            inst.transform.localScale = new Vector3(sxz, sy, sxz);
            SetShadowsOff(inst);
        }

        private static void SpawnBorderBush(Transform parent, string name, GameObject prefab, Vector3 pos, System.Random rng)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = name;
            inst.transform.position = pos;
            inst.transform.rotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
            float s = (float)(0.82 + rng.NextDouble() * 0.65);
            inst.transform.localScale = new Vector3(s, s * (float)(0.80 + rng.NextDouble() * 0.35), s);
            SetShadowsOff(inst);
        }

        private static void SetLocalPosScaleX(Transform t, float localX, float scaleX)
        {
            if (t == null) return;
            var p = t.localPosition; p.x = localX; t.localPosition = p;
            var s = t.localScale; s.x = scaleX; t.localScale = s;
        }

        private static void CreateBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = true;
            }
        }

        private static Material LoadOrCreateToonMat(string matName, Color color)
        {
            string path = $"Assets/_Game/Art/Materials/Stage1/{matName}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            Shader s = Shader.Find("CozyMow/CozyLowPolyToon") ?? Shader.Find("Universal Render Pipeline/Simple Lit");
            m = new Material(s) { name = matName };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_ShadowColor")) m.SetColor("_ShadowColor", new Color(0.62f, 0.65f, 0.78f, 1f));
            m.enableInstancing = true;
            AssetDatabase.CreateAsset(m, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        private static GameObject FindRockAsset()
        {
            var direct = AssetDatabase.LoadAssetAtPath<GameObject>(RockFbxPath);
            if (direct != null) return direct;
            foreach (var guid in AssetDatabase.FindAssets("StonesX2 t:Model"))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (go != null) return go;
            }
            return null;
        }

        private static void SetShadowsOff(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = true;
            }
        }

        private static Transform FindAny(string name)
        {
            foreach (var tr in UnityEngine.Object.FindObjectsOfType<Transform>(true))
                if (tr != null && tr.name == name) return tr;
            return null;
        }

        private static bool TryGetBounds(Transform root, out Bounds b, string excludeContains = null)
        {
            bool has = false;
            b = default;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled) continue;
                if (!string.IsNullOrEmpty(excludeContains) && r.gameObject.name.Contains(excludeContains)) continue;
                if (!has) { b = r.bounds; has = true; }
                else b.Encapsulate(r.bounds);
            }
            return has;
        }

        private static void RenderShot(Camera cam, Vector3 pos, Quaternion rot, int w, int h, string path)
        {
            cam.transform.position = pos;
            cam.transform.rotation = rot;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
#endif
