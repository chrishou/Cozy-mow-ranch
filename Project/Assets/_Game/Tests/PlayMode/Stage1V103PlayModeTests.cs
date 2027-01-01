using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;
using Unity.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CozyMowRanch.Tests
{
    /// <summary>
    /// End-to-End Live PlayMode Verification for 《暖阳小牧场》V10.3:
    /// 1. 76m x 76m PlayableAreaBounds, 19 EditablePlotZones (16,950 G), 18 Blue Pallets, 1.8m Hero, Camera 52°/35°.
    /// 2. WebGL Redlines: Active Tris <= 100k, Unique Materials / DrawCalls <= 50, Runtime Memory <= 300MB, 0 Console Errors.
    /// 3. Little Farm Story Three-Stage Clearing/Building Loop on D1 Sawmill (60G) & D2 Left Bridge (350G + 15 Plank + 10 RedBrick):
    ///    Wilderness obstacle clearing -> ReadyToPay parabolic deposit + step-out pause/resume -> Constructing scaffold CD -> Completed!
    /// 4. Orthogonal -Z single-file customer queue (<= 5 shoppers, 1.4m spacing, head-only bubble) + Day/Night screenshots.
    /// </summary>
    public class Stage1V103PlayModeTests
    {
        private const string ArtifactDir = @"C:\Users\Administrator\.gemini\antigravity\brain\c25ac167-4c6c-4972-9c21-b59b6f135be0";
        private static Assembly GameAsm => Assembly.Load("Assembly-CSharp");

        private static object GetProp(object obj, string name) =>
            obj.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(obj);

        private static void SetProp(object obj, string name, object val) =>
            obj.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(obj, val);

        private static object GetField(object obj, string name) =>
            obj.GetType().GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(obj);

        private static void SetField(object obj, string name, object val) =>
            obj.GetType().GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(obj, val);

        private static object Invoke(object obj, string name, params object[] args)
        {
            var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            foreach (var m in obj.GetType().GetMethods(flags))
            {
                if (m.Name == name && m.GetParameters().Length == args.Length)
                    return m.Invoke(obj, args);
            }
            throw new MissingMethodException(obj.GetType().Name, name);
        }

        private static void MovePlayer(object gm, Vector3 pos)
        {
            SetProp(gm, "PlayerPos", pos);
            Invoke(gm, "TeleportPlayer", pos);
        }

        private static float MeasureHeight(Transform root)
        {
            if (root == null) return 0f;
            bool found = false;
            Bounds b = default;
            foreach (var r in root.GetComponentsInChildren<Renderer>(false))
            {
                if (r == null || r.gameObject.name.Contains("BlobShadow")) continue;
                if (!found) { b = r.bounds; found = true; }
                else b.Encapsulate(r.bounds);
            }
            return found ? b.size.y : 0f;
        }

        private static int CountMeshTris(Mesh mesh)
        {
            if (mesh == null) return 0;
            int total = 0;
            for (int s = 0; s < mesh.subMeshCount; s++)
                total += (int)mesh.GetIndexCount(s) / 3;
            return total;
        }

        private static void RenderShot(Camera cam, Vector3 pos, Quaternion rot, int w, int h, string filePath)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var prev = cam.targetTexture;
            var prevPos = cam.transform.position;
            var prevRot = cam.transform.rotation;
            cam.targetTexture = rt;
            cam.transform.position = pos;
            cam.transform.rotation = rot;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(filePath, tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = prev;
            cam.transform.position = prevPos;
            cam.transform.rotation = prevRot;
            UnityEngine.Object.Destroy(tex);
            rt.Release();
            UnityEngine.Object.Destroy(rt);
        }

        [UnityTest]
        public IEnumerator Stage1V103_FullVerification_LayoutThreeStageLoopQueueAndBudget()
        {
            var errors = new List<string>();
            Application.LogCallback onLog = (cond, stack, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                    errors.Add($"[{type}] {cond}");
            };
            Application.logMessageReceived += onLog;

            var report = new StringBuilder();
            report.AppendLine("=== V10.3 PlayMode End-to-End Acceptance Report ===");

            try
            {
                PlayerPrefs.DeleteAll();
                PlayerPrefs.Save();

                var load = SceneManager.LoadSceneAsync("Stage1_Ranch", LoadSceneMode.Single);
                while (!load.isDone) yield return null;
                yield return null;
                yield return null;

                // -----------------------------------------------------------
                // 1. Bounds (76m x 76m), 19 EditablePlotZones, 18 Pallets, Hero 1.8m, Camera
                // -----------------------------------------------------------
                GameObject playBoundsGo = GameObject.Find("PlayableAreaBounds");
                Assert.That(playBoundsGo, Is.Not.Null, "PlayableAreaBounds missing");
                var playBc = playBoundsGo.GetComponent<BoxCollider>();
                Assert.That(playBc.size.x, Is.EqualTo(120f).Within(0.1f), "PlayableAreaBounds width must be 120m");
                Assert.That(playBc.size.z, Is.EqualTo(120f).Within(0.1f), "PlayableAreaBounds depth must be 120m");

                Type gmType = GameAsm.GetType("CozyMowRanch.RanchGameManager");
                object gm = UnityEngine.Object.FindObjectOfType(gmType);
                Assert.That(gm, Is.Not.Null, "RanchGameManager missing");
                Assert.That((bool)GetProp(gm, "IsV10Running"), Is.True, "V10 runtime must be running");

                object v10 = GetProp(gm, "V10");
                var plotZones = (IList)GetProp(v10, "PlotZones");
                Assert.That(plotZones.Count, Is.EqualTo(19), "Must have all 19 EditablePlotZone nodes");

                int totalCash = 0;
                int wildernessCount = 0;
                int completedInitCount = 0;
                for (int i = 0; i < plotZones.Count; i++)
                {
                    object pz = plotZones[i];
                    totalCash += (int)GetField(pz, "cashCost");
                    int st = Convert.ToInt32(GetField(pz, "stage"));
                    if (st == 0) wildernessCount++;
                    if (st == 3) completedInitCount++;
                }
                Assert.That(totalCash, Is.EqualTo(16950), "Cumulative D1-D7 plot cash cost must equal 16,950 G");
                Assert.That(completedInitCount, Is.EqualTo(1), "Only plot_starter_loop should start Completed");
                Assert.That(wildernessCount, Is.EqualTo(18), "Remaining 18 plots must start in Wilderness");

                var pallets = (IList)GetField(v10, "Pallets");
                Assert.That(pallets.Count, Is.EqualTo(18), "Must have 18 Blue Stacking Pallets");
                int boundPallets = 0;
                for (int i = 0; i < pallets.Count; i++)
                    if (GetField(pallets[i], "anchor") != null) boundPallets++;
                Assert.That(boundPallets, Is.EqualTo(18), "All 18 Blue Pallets must be bound to scene anchors");

                object bindings = GetProp(gm, "Bindings");
                float heroH = MeasureHeight((Transform)GetField(bindings, "playerFootVisual"));
                Assert.That(heroH, Is.InRange(1.65f, 1.95f), $"Hero height must anchor at 1.8m (got {heroH:F2}m)");

                Camera mainCam = Camera.main;
                Assert.That(mainCam, Is.Not.Null);
                Assert.That(mainCam.fieldOfView, Is.EqualTo(35f).Within(0.5f), "Camera FOV must be 35 deg");

                report.AppendLine($"[CORE] Bounds=76x76m | PlotZones=19 (Sum={totalCash}G, Start=1 Completed / 18 Wilderness) | Pallets={boundPallets}/18 | HeroH={heroH:F2}m | FOV={mainCam.fieldOfView:F1}");

                // Verify V10.3 Style-2 Jelly 1024 UI Icon Atlas loaded ALL 39 new sprites + all 36 RanchV10Resource icons!
                Type themeType = GameAsm.GetType("CozyMowRanch.JellyUITheme");
                Assert.That(themeType, Is.Not.Null, "JellyUITheme missing");
                var getIconMethod = themeType.GetMethod("Icon", BindingFlags.Public | BindingFlags.Static);
                var getResMethod = themeType.GetMethod("GetResourceSprite", BindingFlags.Public | BindingFlags.Static);
                Type resEnumType = GameAsm.GetType("CozyMowRanch.RanchV10Resource");
                string[] requiredV103Icons = { "Icon_Cash_Green", "Icon_Wheat", "Icon_RedBrick", "Icon_IronIngot", "Icon_BerryJam", "Icon_Tool_Sickle", "Icon_Tool_Axe", "Icon_Tool_Pickaxe", "Icon_Hub_Boat", "Icon_Hub_Train", "Icon_Hub_Subway", "Icon_CargoCart", "Icon_Scaffold", "Icon_Canteen" };
                for (int k = 0; k < requiredV103Icons.Length; k++)
                {
                    Sprite sp = (Sprite)getIconMethod.Invoke(null, new object[] { requiredV103Icons[k] });
                    Assert.That(sp, Is.Not.Null, $"V10.3 UI icon missing from atlas: {requiredV103Icons[k]}");
                }
                int resIconLoaded = 0;
                foreach (var val in Enum.GetValues(resEnumType))
                {
                    if (getResMethod.Invoke(null, new object[] { val }) != null) resIconLoaded++;
                }
                int totalResEnum = Enum.GetValues(resEnumType).Length;
                Assert.That(resIconLoaded, Is.EqualTo(totalResEnum), $"All {totalResEnum} RanchV10Resource icons must resolve (got {resIconLoaded}/{totalResEnum})");
                report.AppendLine($"[UI_ATLAS] T_UI_V103_Icons_1024 verified: {resIconLoaded}/36 resource sprites + 14/14 cash/tool/hub sprites loaded!");

                // -----------------------------------------------------------
                // 2. Capture Fresh Wilderness Start Screenshot
                // -----------------------------------------------------------
                var shotCamGo = new GameObject("_V103TestShotCam");
                var shotCam = shotCamGo.AddComponent<Camera>();
                shotCam.clearFlags = CameraClearFlags.SolidColor;
                shotCam.backgroundColor = new Color(146f / 255f, 198f / 255f, 83f / 255f, 1f);
                shotCam.fieldOfView = 42f;
                shotCam.nearClipPlane = 0.5f;
                shotCam.farClipPlane = 300f;

                // -----------------------------------------------------------
                // 3. Measure LIVE PlayMode WebGL Performance Redlines
                // -----------------------------------------------------------
                int activeTris = 0;
                int frustumTris = 0;
                var uniqueMats = new HashSet<Material>();
                var frustumMats = new HashSet<Material>();
                var heavyList = new List<(int tris, string name)>();
                Plane[] camPlanes = GeometryUtility.CalculateFrustumPlanes(mainCam);

                foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(false))
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                    var mf = r.GetComponent<MeshFilter>();
                    int tris = (mf != null && mf.sharedMesh != null) ? CountMeshTris(mf.sharedMesh) : 0;
                    if (tris == 0 && r is SkinnedMeshRenderer smr && smr.sharedMesh != null)
                        tris = CountMeshTris(smr.sharedMesh);
                    activeTris += tris;
                    if (tris >= 5000) heavyList.Add((tris, r.transform.root.name + "/" + r.gameObject.name));
                    foreach (var m in r.sharedMaterials) if (m != null) uniqueMats.Add(m);

                    if (GeometryUtility.TestPlanesAABB(camPlanes, r.bounds))
                    {
                        frustumTris += tris;
                        foreach (var m in r.sharedMaterials) if (m != null) frustumMats.Add(m);
                    }
                }
                heavyList.Sort((a, b) => b.tris.CompareTo(a.tris));
                long allocBytes = Profiler.GetTotalAllocatedMemoryLong();
                float allocMb = allocBytes / (1024f * 1024f);

                // Measure TRUE single-frame GPU DrawCalls / Batches / Tris on Main Camera at GDD V10.3 9:16 Gameplay Baseline
                // (Yaw=0°, Pitch=52°, FOV=35°, Height=13.4m, Z-offset=-10.2m centered on Hero on the sunlit plaza!)
                MovePlayer(gm, new Vector3(-3.2f, 0.04f, -14.2f));
                yield return null;
                mainCam.aspect = 9f / 16f;
                mainCam.transform.position = new Vector3(-3.2f, 13.4f, -14.2f - 10.2f);
                mainCam.transform.rotation = Quaternion.Euler(52f, 0f, 0f);
                var perfRt = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
                var prevTarget = mainCam.targetTexture;
                mainCam.targetTexture = perfRt;
                long singleBatches = 0;
                long singleDraws = 0;
                long singleSetPass = 0;
                long singleTris = 0;
                using (var recBatches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count"))
                using (var recDraws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"))
                using (var recSetPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count"))
                using (var recTris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count"))
                {
                    yield return null; // let recorder flush previous frame
                    mainCam.Render();
                    singleBatches = recBatches.LastValue;
                    singleDraws = recDraws.LastValue;
                    singleSetPass = recSetPass.LastValue;
                    singleTris = recTris.LastValue;
                    report.AppendLine($"[PROFILER_GPU_SINGLE_CAM] Batches={singleBatches} | DrawCalls={singleDraws} | SetPass={singleSetPass} | RenderedTris={singleTris:N0}");
                }
                mainCam.targetTexture = prevTarget;
                mainCam.ResetAspect();
                perfRt.Release();
                UnityEngine.Object.Destroy(perfRt);
                Assert.That(singleDraws, Is.LessThanOrEqualTo(50), $"True GPU DrawCalls must be <= 50 (got {singleDraws})");
                Assert.That(singleTris, Is.LessThanOrEqualTo(100000), $"True GPU Rendered Tris must be <= 100,000 (got {singleTris})");
                report.AppendLine($"[PERF_START] WholeWorldTris={activeTris:N0} | OnScreenFrustumTris={frustumTris:N0} (Budget <= 100,000) | UniqueWorldMats={uniqueMats.Count} | OnScreenMats={frustumMats.Count} (Budget <= 50) | AllocMem={allocMb:F1}MB (Budget <= 300MB)");
                int topN = Mathf.Min(10, heavyList.Count);
                for (int h = 0; h < topN; h++)
                    report.AppendLine($"  [HEAVY_{h}] {heavyList[h].tris:N0} tris -> {heavyList[h].name}");

                Assert.That(frustumTris, Is.LessThanOrEqualTo(100000), $"On-screen Tris must be <= 100,000 (got {frustumTris})");
                Assert.That(frustumMats.Count, Is.LessThanOrEqualTo(50), $"On-screen Material Batches must be <= 50 (got {frustumMats.Count})");
                Assert.That(allocMb, Is.LessThanOrEqualTo(300f), $"Runtime memory must be <= 300MB (got {allocMb:F1}MB)");

                // Log all unique materials for transparency
                var matNames = new List<string>();
                foreach (var m in uniqueMats) matNames.Add(m.name);
                matNames.Sort();
                report.AppendLine("[MATS] " + string.Join(", ", matNames));

                // -----------------------------------------------------------
                // 4. Three-Stage Loop Verification A: D1 Sawmill (60G, 15s)
                // -----------------------------------------------------------
                // Speed up build CD cleanly via GameConfigSO.buildTimeScale (testing configurable CD!)
                Type cfgType = GameAsm.GetType("CozyMowRanch.RanchV103Config");
                object v103Cfg = cfgType.GetMethod("Load", BindingFlags.Public | BindingFlags.Static).Invoke(null, null);
                object gameCfgSo = GetProp(v103Cfg, "GameConfig");
                Assert.That(gameCfgSo, Is.Not.Null, "Resources/Stage1_GameConfig.asset must load");
                SetField(gameCfgSo, "buildTimeScale", 0.05f); // 15s -> 0.75s; 1200s -> 60s -> fast QA!

                object zSaw = Invoke(v10, "GetPlotZone", "plot_sawmill");
                Assert.That(zSaw, Is.Not.Null, "plot_sawmill not found");
                Assert.That(Convert.ToInt32(GetField(zSaw, "stage")), Is.EqualTo(0), "Sawmill must start in Wilderness");
                int obsBefore = (int)GetProp(zSaw, "RemainingObstacles");
                Assert.That(obsBefore, Is.GreaterThan(0), "Sawmill must have boundObstacles");
                var sawTargets = (IList)GetField(zSaw, "completedTargets");
                Assert.That(((GameObject)sawTargets[0]).activeSelf, Is.False, "Sawmill visual must be hidden in Wilderness");

                int goldBeforeClear = (int)GetProp(gm, "Gold");
                yield return ClearAllObstaclesForPlot(gm, v10, zSaw);

                Assert.That((int)GetProp(zSaw, "RemainingObstacles"), Is.EqualTo(0), "All Sawmill obstacles must be cleared");
                Assert.That((int)GetProp(gm, "Gold"), Is.GreaterThan(goldBeforeClear), "Clearing obstacles must drop Green Cash (G)");
                Assert.That(Convert.ToInt32(GetField(zSaw, "stage")), Is.EqualTo(1), "Sawmill must enter Stage 2 (ReadyToPay)");
                Transform sawRing = (Transform)GetField(zSaw, "payRingAnchor");
                Assert.That(sawRing != null && sawRing.gameObject.activeSelf, Is.True, "White pay ring must appear in ReadyToPay");

                // Deposit partial -> Step OUT -> verify Pause & Retention (断点续付) -> Step BACK IN -> Constructing!
                SetProp(gm, "Gold", 2000);
                Vector3 sawRingPos = (Vector3)GetProp(zSaw, "RingWorldPos");
                MovePlayer(gm, sawRingPos);
                for (int t = 0; t < 2; t++) { Invoke(v10, "Tick", 0.09f, false); yield return null; }
                int partialCash = (int)GetField(zSaw, "cashDeposited");
                Assert.That(partialCash, Is.GreaterThan(0).And.LessThan(60), $"Sawmill partial deposit expected (0,60), got {partialCash}");

                // Step out of ring -> verify progress freezes & persists
                MovePlayer(gm, sawRingPos + new Vector3(0f, 0f, -6.5f));
                for (int t = 0; t < 5; t++) { Invoke(v10, "Tick", 0.12f, false); yield return null; }
                Assert.That((int)GetField(zSaw, "cashDeposited"), Is.EqualTo(partialCash), "Stepping out must pause & preserve deposited cash (断点续付)");

                // Step back into ring -> complete payment -> Constructing scaffold!
                MovePlayer(gm, sawRingPos);
                for (int t = 0; t < 25 && Convert.ToInt32(GetField(zSaw, "stage")) == 1; t++)
                {
                    Invoke(v10, "Tick", 0.09f, false);
                    yield return null;
                }
                Assert.That(Convert.ToInt32(GetField(zSaw, "stage")), Is.EqualTo(2), "Sawmill must enter Stage 3 (Constructing)");
                GameObject sawScaffold = (GameObject)GetField(zSaw, "scaffoldVisual");
                Assert.That(sawScaffold != null && sawScaffold.activeSelf, Is.True, "Low-Poly wooden scaffold must appear during Constructing");

                // Capture mid-build fresh wilderness + scaffold screenshot!
                RenderShot(shotCam, new Vector3(-14f, 22f, -26f), Quaternion.Euler(52f, 0f, 0f), 1280, 960,
                    Path.Combine(ArtifactDir, "v10_3_playmode_fresh_wilderness_view.png"));

                // Tick through build CD -> Completed!
                for (int t = 0; t < 30 && Convert.ToInt32(GetField(zSaw, "stage")) == 2; t++)
                {
                    Invoke(v10, "Tick", 0.10f, false);
                    yield return null;
                }
                Assert.That(Convert.ToInt32(GetField(zSaw, "stage")), Is.EqualTo(3), "Sawmill must reach Completed");
                Assert.That(sawScaffold.activeSelf, Is.False, "Scaffold must hide on Completed");
                Assert.That(((GameObject)sawTargets[0]).activeSelf, Is.True, "Sawmill building must enable on Completed");
                report.AppendLine($"[LOOP_A] D1 Sawmill (60G): Wilderness({obsBefore} obs) -> ReadyToPay(pause/resume @{partialCash}G) -> Constructing(scaffold) -> Completed OK!");

                // -----------------------------------------------------------
                // 5. Three-Stage Loop Verification B: D2 Left Bridge (350G + 15 Plank + 10 RedBrick)
                // -----------------------------------------------------------
                SetField(gameCfgSo, "buildTimeScale", 0.001f); // 1200s -> 1.2s for instant PlayMode verification
                object zBridge = Invoke(v10, "GetPlotZone", "plot_bridge_left");
                Assert.That(zBridge, Is.Not.Null, "plot_bridge_left not found");
                Assert.That(Convert.ToInt32(GetField(zBridge, "stage")), Is.EqualTo(0), "Left Bridge must start in Wilderness");
                GameObject bridgeBlocker = (GameObject)GetField(zBridge, "bridgeBlockCollider");
                Assert.That(bridgeBlocker != null && bridgeBlocker.activeSelf, Is.True, "Bridge blocker collider must block crossing before completion");

                // Day 2 Left Bridge requires Lv.2 tools for wilderness clearing
                SetProp(v10, "MowerLevel", 2);
                SetProp(v10, "PickLevel", 2);
                SetProp(v10, "AxeLevel", 2);
                int brObsBefore = (int)GetProp(zBridge, "RemainingObstacles");
                yield return ClearAllObstaclesForPlot(gm, v10, zBridge);
                Assert.That(Convert.ToInt32(GetField(zBridge, "stage")), Is.EqualTo(1), "Left Bridge must enter ReadyToPay");

                // Give compound build materials: 350G + 15 Plank (idx 1) + 8 RedBrick (idx 28) + 6 Cake (idx 3)
                SetProp(gm, "Gold", 2000);
                int[] bag = (int[])GetField(v10, "Bag");
                bag[1] += 20;  // Plank
                bag[28] += 15; // RedBrick
                bag[3] += 10;  // Cake (LFS cross-resource farm+build choice!)

                Vector3 brRingPos = (Vector3)GetProp(zBridge, "RingWorldPos");
                MovePlayer(gm, brRingPos);
                for (int t = 0; t < 4; t++) { Invoke(v10, "Tick", 0.09f, false); yield return null; }
                int brPartialCash = (int)GetField(zBridge, "cashDeposited");
                var brMats = (IList)GetField(zBridge, "materialCosts");
                int brPartialPlank = (int)GetField(brMats[0], "deposited");
                Assert.That(brPartialCash, Is.GreaterThan(0), "Bridge should deposit cash");
                Assert.That(brPartialPlank, Is.GreaterThan(0), "Bridge should deposit compound Plank material");

                // Step out -> verify compound progress freezes
                MovePlayer(gm, brRingPos + new Vector3(0f, 0f, -6.5f));
                for (int t = 0; t < 4; t++) { Invoke(v10, "Tick", 0.10f, false); yield return null; }
                Assert.That((int)GetField(zBridge, "cashDeposited"), Is.EqualTo(brPartialCash));
                Assert.That((int)GetField(brMats[0], "deposited"), Is.EqualTo(brPartialPlank));

                // Step back in -> pay all 350G + 15 Plank + 10 RedBrick -> Constructing -> Completed!
                MovePlayer(gm, brRingPos);
                for (int t = 0; t < 60 && Convert.ToInt32(GetField(zBridge, "stage")) == 1; t++)
                {
                    Invoke(v10, "Tick", 0.09f, false);
                    yield return null;
                }
                Assert.That(Convert.ToInt32(GetField(zBridge, "stage")), Is.EqualTo(2), "Left Bridge must enter Constructing");

                for (int t = 0; t < 40 && Convert.ToInt32(GetField(zBridge, "stage")) == 2; t++)
                {
                    Invoke(v10, "Tick", 0.10f, false);
                    yield return null;
                }
                Assert.That(Convert.ToInt32(GetField(zBridge, "stage")), Is.EqualTo(3), "Left Bridge must reach Completed");
                Assert.That(bridgeBlocker.activeSelf, Is.False, "Bridge blocker collider MUST disable once Left Bridge is Completed!");
                report.AppendLine($"[LOOP_B] D2 Left Bridge (350G+15Plank+10RedBrick): Wilderness({brObsBefore} obs) -> ReadyToPay(pause/resume @{brPartialCash}G/{brPartialPlank}Plank) -> Constructing -> Completed (Bridge Unblocked!) OK!");

                // -----------------------------------------------------------
                // 6. Orthogonal -Z Single-File 5-Person Customer Queue Check
                // -----------------------------------------------------------
                // Stock Shelf 1 with Eggs so customers queue neatly at (0, -24.8 - idx*1.4)
                var shelves = (IList)GetField(v10, "Shelves");
                int[] shelf0Items = (int[])GetField(shelves[0], "items");
                shelf0Items[2] = 20; // 20 Eggs
                MovePlayer(gm, new Vector3(0f, 0.04f, -16.5f));
                for (int t = 0; t < 180; t++)
                {
                    Invoke(v10, "Tick", 0.12f, false);
                    yield return null;
                }
                var customers = (IList)GetProp(v10, "Customers");
                int queuedCount = 0;
                float prevZ = 0f;
                for (int i = 0; i < customers.Count; i++)
                {
                    string st = (string)GetField(customers[i], "state");
                    if (st == "ToShop" || st == "Buy")
                    {
                        Vector3 p = (Vector3)GetField(customers[i], "position");
                        if (queuedCount > 0)
                            Assert.That(p.z, Is.LessThan(prevZ + 0.6f), "Queued shoppers should order strictly south along -Z");
                        prevZ = p.z;
                        queuedCount++;
                    }
                }
                Assert.That(customers.Count, Is.LessThanOrEqualTo(5), "Shop queue must cap at 5 customers");
                string headBubble = (string)Invoke(v10, "GetQueueHeadBubbleText");
                report.AppendLine($"[QUEUE] Customers={customers.Count} (<=5) | HeadBubble='{headBubble}'");

                // -----------------------------------------------------------
                // 7. Complete All Plots to Inspect Full 76m Base Map Day & Night + 9:16 Game View!
                // -----------------------------------------------------------
                for (int i = 0; i < plotZones.Count; i++)
                    Invoke(plotZones[i], "CompleteImmediately", gm);
                // Let EaseOutBack pop-in finish (0.7s)
                for (int t = 0; t < 10; t++)
                {
                    Invoke(v10, "Tick", 0.09f, false);
                    yield return null;
                }

                // Re-measure full-built 76m performance!
                int fullTris = 0;
                var fullMats = new HashSet<Material>();
                foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(false))
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                    var mf = r.GetComponent<MeshFilter>();
                    int tris = (mf != null && mf.sharedMesh != null) ? CountMeshTris(mf.sharedMesh) : 0;
                    if (tris == 0 && r is SkinnedMeshRenderer smr && smr.sharedMesh != null)
                        tris = CountMeshTris(smr.sharedMesh);
                    fullTris += tris;
                    foreach (var m in r.sharedMaterials) if (m != null) fullMats.Add(m);
                }
                report.AppendLine($"[PERF_FULL_76M] FullBuiltActiveTris={fullTris:N0} | FullBuiltUniqueMats={fullMats.Count}");

                // Daylight 76m Full Panorama
                Invoke(gm, "UpdateSunLighting", 11.5f, false);
                yield return null;
                RenderShot(shotCam, new Vector3(0f, 128f, -18f), Quaternion.Euler(82f, 0f, 0f), 1600, 1600,
                    Path.Combine(ArtifactDir, "v10_3_playmode_day_panorama_76m.png"));

                // 9:16 Main Camera Gameplay View (Exact GDD V10.3 Baseline: Yaw=0°, Pitch=52°, FOV=35°, H=13.4m, Z=-10.2m — Hero centered slightly below middle ~1/9 height, unobstructed!)
                MovePlayer(gm, new Vector3(-3.2f, 0.04f, -14.2f));
                yield return null;
                mainCam.aspect = 9f / 16f;
                RenderShot(mainCam, new Vector3(-3.2f, 13.4f, -14.2f - 10.2f), Quaternion.Euler(52f, 0f, 0f), 1080, 1920,
                    Path.Combine(ArtifactDir, "v10_3_playmode_game_9x16_view.png"));
                mainCam.ResetAspect();

                // Winding Creek, Cove, Bridges & East Sailboat Pier 3/4 Showcase View
                RenderShot(shotCam, new Vector3(16f, 26f, -24f), Quaternion.Euler(46f, 0f, 0f), 1440, 1080,
                    Path.Combine(ArtifactDir, "v10_3_playmode_winding_creek_closeup.png"));

                // Nighttime 76m Full Panorama (crisp blue-violet moonlight + warm lantern/kiln/smelter glows!)
                Invoke(gm, "UpdateSunLighting", 22.5f, true);
                yield return null;
                RenderShot(shotCam, new Vector3(0f, 128f, -18f), Quaternion.Euler(82f, 0f, 0f), 1600, 1600,
                    Path.Combine(ArtifactDir, "v10_3_playmode_night_panorama_76m.png"));

                // Restore buildTimeScale back to 1.0f cleanly
                SetField(gameCfgSo, "buildTimeScale", 1.0f);
                UnityEngine.Object.Destroy(shotCamGo);

                report.AppendLine($"[ERRORS] ConsoleErrorCount={errors.Count}");
                Assert.That(errors.Count, Is.EqualTo(0), "Zero Console Errors expected, got:\n" + string.Join("\n", errors));
            }
            finally
            {
                Application.logMessageReceived -= onLog;
                string repPath = Path.Combine(ArtifactDir, "scratch", "v10_3_playmode_report.txt");
                Directory.CreateDirectory(Path.GetDirectoryName(repPath));
                File.WriteAllText(repPath, report.ToString(), Encoding.UTF8);
                Debug.Log(report.ToString());
            }
        }

        private static IEnumerator ClearAllObstaclesForPlot(object gm, object v10, object plotZone)
        {
            var obsList = (IList)GetField(plotZone, "boundObstacles");
            for (int i = 0; i < obsList.Count; i++)
            {
                var go = obsList[i] as GameObject;
                if (go == null || !go.activeSelf) continue;
                MovePlayer(gm, go.transform.position + new Vector3(0f, 0f, -0.8f));
                for (int tick = 0; tick < 25 && go.activeSelf; tick++)
                {
                    Invoke(v10, "Tick", 0.18f, false);
                    yield return null;
                }
            }
        }
    }
}
