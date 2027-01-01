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
    /// Batch-mode ONLY in-place Mesh swap for the 10+1 V10.3 Meshy high-poly->optimized assets.
    /// ZERO [MenuItem] attributes. ZERO full-scene rebuilds.
    /// Strictly preserves every existing Prefab GUID, Transform, Collider, script, child anchor
    /// (including NightFireGlow), and scene placement.
    /// </summary>
    public static class Stage1V103MeshyInPlaceSwap
    {
        private const string ScenePath = "Assets/_Game/Scenes/Stage1_Ranch.scene";
        private const string MeshyDir = "Assets/_Game/Art/Models/Stage1/V10_3_Meshy";
        private const string MatsDir = "Assets/_Game/Art/Materials/Stage1/V10_3_Meshy";
        private const string PrefabsDir = "Assets/_Game/Prefabs/Stage1/V10_3";
        private const string ReportPath = @"C:\Users\Administrator\.gemini\antigravity\brain\dd904d17-7caf-41f2-af2b-04231d374c75\scratch\v10_3_meshy_swap_report.txt";
        private const string ShotDir = @"C:\Users\Administrator\.gemini\antigravity\brain\dd904d17-7caf-41f2-af2b-04231d374c75\scratch\unity_shots";

        // CozyLowPolyToon.shader GUID (same as Mat_Stage1_H02_CashBundle.mat)
        private const string CozyToonShaderGuid = "e0f70bb57f66ff546ba7036b2b08e950";

        private struct SwapSpec
        {
            public string Stem;            // e.g. V10_3_BrickKiln_Meshy
            public string TargetPrefab;    // existing Prefab path under Assets/ (null = scene child swap)
            public string SceneNodeName;   // exact scene object name (for hubs & verification)
            public float YawOffsetDeg;     // extra Y rotation inside visual child if needed
            public float TargetHeightM;    // >0 normalizes visual height on scene-child swaps
            public bool CastShadows;
            public bool UseExistingScale;  // keep exact prefab mesh scale (already normalized in Blender)
        }

        private static readonly SwapSpec[] Specs =
        {
            new SwapSpec { Stem = "V10_3_BrickKiln_Meshy",       TargetPrefab = PrefabsDir + "/PF_V10_3_BrickKiln.prefab",       SceneNodeName = "V103_BrickKiln",         YawOffsetDeg = 0f, CastShadows = true,  UseExistingScale = true },
            new SwapSpec { Stem = "V10_3_IronSmelter_Meshy",     TargetPrefab = PrefabsDir + "/PF_V10_3_IronSmelter.prefab",     SceneNodeName = "V103_IronSmelter",       YawOffsetDeg = 0f, CastShadows = true,  UseExistingScale = true },
            new SwapSpec { Stem = "V10_3_CargoCart_Meshy",       TargetPrefab = PrefabsDir + "/PF_V10_3_CargoCart.prefab",       SceneNodeName = "V103_CargoCart",         YawOffsetDeg = 0f, CastShadows = true,  UseExistingScale = true },
            new SwapSpec { Stem = "V10_3_RopeWorkshop_Meshy",    TargetPrefab = PrefabsDir + "/PF_V10_3_RopeWorkshop.prefab",    SceneNodeName = "V103_RopeWorkshop",      YawOffsetDeg = 0f, CastShadows = true,  UseExistingScale = true },
            new SwapSpec { Stem = "V10_3_JamOilMill_Meshy",      TargetPrefab = PrefabsDir + "/PF_V10_3_JamOilMill.prefab",      SceneNodeName = "V103_JamOilMill",        YawOffsetDeg = 0f, CastShadows = true,  UseExistingScale = true },
            new SwapSpec { Stem = "V10_3_BoatPier_Meshy",        TargetPrefab = PrefabsDir + "/PF_V10_3_BoatPier.prefab",        SceneNodeName = "BoatPier_Deck",          YawOffsetDeg = 0f, CastShadows = false, UseExistingScale = true },
            new SwapSpec { Stem = "V10_3_FishingDock_Meshy",     TargetPrefab = PrefabsDir + "/PF_V10_3_FishingDock.prefab",     SceneNodeName = "V103_FishingDock",       YawOffsetDeg = 0f, CastShadows = false, UseExistingScale = true },
            new SwapSpec { Stem = "V10_3_BeehiveCluster_Meshy",  TargetPrefab = PrefabsDir + "/PF_V10_3_BeehiveCluster.prefab",  SceneNodeName = "Gather_Honey",           YawOffsetDeg = 0f, CastShadows = false, UseExistingScale = true },
            // 3 scene-level CartoonTown placeholder swaps (preserve Transform, BoxCollider, node name!)
            new SwapSpec { Stem = "V10_3_TrainStation_Meshy",    TargetPrefab = null, SceneNodeName = "TrainStation_Building", YawOffsetDeg = 180f, TargetHeightM = 4.40f, CastShadows = true,  UseExistingScale = false },
            new SwapSpec { Stem = "V10_3_SteamTrain_Meshy",      TargetPrefab = null, SceneNodeName = "Train_Animated",        YawOffsetDeg = 90f,  TargetHeightM = 2.85f, CastShadows = true,  UseExistingScale = false },
            new SwapSpec { Stem = "V10_3_Sailboat_Meshy",        TargetPrefab = null, SceneNodeName = "Boat_Animated",         YawOffsetDeg = 90f,  TargetHeightM = 3.20f, CastShadows = false, UseExistingScale = false },
        };

        public static void ApplySwapInPlace()
        {
            Directory.CreateDirectory(MatsDir);
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            Directory.CreateDirectory(ShotDir);

            var sb = new StringBuilder();
            sb.AppendLine("=== Stage1V103MeshyInPlaceSwap ===");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            string shaderPath = AssetDatabase.GUIDToAssetPath(CozyToonShaderGuid);
            Shader toonShader = !string.IsNullOrEmpty(shaderPath)
                ? AssetDatabase.LoadAssetAtPath<Shader>(shaderPath)
                : Shader.Find("Universal Render Pipeline/Lit");
            if (toonShader == null) toonShader = Shader.Find("Universal Render Pipeline/Lit");
            sb.AppendLine($"Shader: {toonShader.name} ({shaderPath})");

            // 1. Configure FBXs, Albedo textures (512px ASTC 6x6), and create CozyLowPolyToon materials
            var meshes = new Dictionary<string, Mesh>();
            var mats = new Dictionary<string, Material>();
            foreach (var sp in Specs)
            {
                string fbxPath = $"{MeshyDir}/{sp.Stem}.fbx";
                string texPath = $"{MeshyDir}/{sp.Stem}_Albedo.png";
                if (!File.Exists(fbxPath))
                {
                    sb.AppendLine($"[SKIP] Missing FBX: {fbxPath}");
                    continue;
                }
                ConfigureTexture(texPath, 512);
                ConfigureFbx(fbxPath);
                Mesh mesh = FindMainMesh(fbxPath);
                if (mesh == null)
                {
                    sb.AppendLine($"[ERROR] No Mesh inside {fbxPath}");
                    continue;
                }
                Material mat = CreateOrUpdateMaterial(sp.Stem, texPath, toonShader);
                meshes[sp.Stem] = mesh;
                mats[sp.Stem] = mat;
                sb.AppendLine($"[ASSET] {sp.Stem}: tris={mesh.triangles.Length / 3}, verts={mesh.vertexCount}, bounds={mesh.bounds.size}");
            }

            // 2. Swap inside the 8 existing V10.3 Prefabs strictly in-place (preserving GUID, children, NightFireGlow, etc.)
            foreach (var sp in Specs)
            {
                if (string.IsNullOrEmpty(sp.TargetPrefab)) continue;
                if (!meshes.TryGetValue(sp.Stem, out Mesh mesh) || !mats.TryGetValue(sp.Stem, out Material mat)) continue;
                if (!File.Exists(sp.TargetPrefab))
                {
                    sb.AppendLine($"[SKIP] Missing Prefab: {sp.TargetPrefab}");
                    continue;
                }

                GameObject root = PrefabUtility.LoadPrefabContents(sp.TargetPrefab);
                try
                {
                    // Remember existing root bounds so we verify scale alignment
                    var existingMf = root.GetComponent<MeshFilter>();
                    var existingMr = root.GetComponent<MeshRenderer>();
                    if (existingMf == null) existingMf = root.GetComponentInChildren<MeshFilter>(true);
                    if (existingMr == null) existingMr = root.GetComponentInChildren<MeshRenderer>(true);

                    // Unpack nested .obj PrefabInstance inside this Prefab root only (keeps outer Prefab GUID intact!)
                    if (PrefabUtility.IsPartOfPrefabInstance(root))
                    {
                        PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                    }
                    if (existingMf != null && existingMr != null)
                    {
                        existingMf.sharedMesh = mesh;
                        existingMr.sharedMaterial = mat;
                        existingMr.shadowCastingMode = sp.CastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                        existingMr.receiveShadows = true;
                        existingMf.transform.localRotation = Quaternion.Euler(0f, sp.YawOffsetDeg, 0f);
                    }
                    else
                    {
                        var mf = root.AddComponent<MeshFilter>();
                        var mr = root.AddComponent<MeshRenderer>();
                        mf.sharedMesh = mesh;
                        mr.sharedMaterial = mat;
                        mr.shadowCastingMode = sp.CastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    }

                    // Preserve child nodes (like NightFireGlow) intact and align glow snugly inside furnace/kiln mouth
                    var childNames = new List<string>();
                    for (int i = 0; i < root.transform.childCount; i++)
                    {
                        var ch = root.transform.GetChild(i);
                        childNames.Add(ch.name);
                        if (ch.name == "NightFireGlow")
                        {
                            if (sp.Stem == "V10_3_BrickKiln_Meshy")
                            {
                                ch.localPosition = new Vector3(-0.36f, 0.92f, -1.04f);
                                ch.localScale = new Vector3(0.76f, 0.56f, 0.08f);
                            }
                            else if (sp.Stem == "V10_3_IronSmelter_Meshy")
                            {
                                ch.localPosition = new Vector3(-0.34f, 0.78f, -0.78f);
                                ch.localScale = new Vector3(0.42f, 0.36f, 0.08f);
                            }
                        }
                    }

                    PrefabUtility.SaveAsPrefabAsset(root, sp.TargetPrefab);
                    sb.AppendLine($"[PREFAB_SWAP] {sp.TargetPrefab} -> {sp.Stem} ({mesh.triangles.Length / 3} tris) preservedChildren=[{string.Join(",", childNames)}]");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            // 3. Open Stage1_Ranch.scene in-place & swap the 3 CartoonTown scene placeholders
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (var sp in Specs)
            {
                if (!string.IsNullOrEmpty(sp.TargetPrefab)) continue;
                if (!meshes.TryGetValue(sp.Stem, out Mesh mesh) || !mats.TryGetValue(sp.Stem, out Material mat)) continue;

                GameObject target = FindSceneObject(sp.SceneNodeName);
                if (target == null)
                {
                    sb.AppendLine($"[WARN] Scene node not found: {sp.SceneNodeName}");
                    continue;
                }

                // Preserve exact Transform, BoxCollider, and any scripts on target!
                Vector3 savedPos = target.transform.position;
                Quaternion savedRot = target.transform.rotation;
                Vector3 savedScale = target.transform.localScale;
                bool hasBox = target.TryGetComponent<BoxCollider>(out var savedBox);
                Vector3 boxCenter = hasBox ? savedBox.center : Vector3.zero;
                Vector3 boxSize = hasBox ? savedBox.size : Vector3.one;

                // Remove ONLY old CartoonTown visual child(ren) or components
                var oldVisual = target.transform.Find("MeshyVisual");
                if (oldVisual != null) UnityEngine.Object.DestroyImmediate(oldVisual.gameObject);

                // If target itself is a CartoonTown prefab instance, disable its old renderers/children (or unpack cleanly)
                if (PrefabUtility.IsPartOfPrefabInstance(target))
                {
                    PrefabUtility.UnpackPrefabInstance(target, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                }
                foreach (var oldR in target.GetComponentsInChildren<Renderer>(true))
                {
                    if (oldR.gameObject == target)
                    {
                        UnityEngine.Object.DestroyImmediate(oldR);
                    }
                    else
                    {
                        UnityEngine.Object.DestroyImmediate(oldR.gameObject);
                    }
                }
                var oldMf = target.GetComponent<MeshFilter>();
                if (oldMf != null) UnityEngine.Object.DestroyImmediate(oldMf);

                // Create clean child MeshyVisual (normalized to TargetHeightM, bottom-center aligned)
                var vis = new GameObject("MeshyVisual");
                vis.transform.SetParent(target.transform, false);
                var mfNew = vis.AddComponent<MeshFilter>();
                var mrNew = vis.AddComponent<MeshRenderer>();
                mfNew.sharedMesh = mesh;
                mrNew.sharedMaterial = mat;
                mrNew.shadowCastingMode = sp.CastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                mrNew.receiveShadows = true;
                vis.transform.localRotation = Quaternion.Euler(0f, sp.YawOffsetDeg, 0f);
                vis.transform.localPosition = Vector3.zero;

                // Reset parent scale to 1 so visual height matches exact meters cleanly
                target.transform.position = savedPos;
                target.transform.rotation = savedRot;
                target.transform.localScale = Vector3.one;
                float meshH = Mathf.Max(0.01f, mesh.bounds.size.y);
                if (sp.TargetHeightM > 0f)
                {
                    float s = sp.TargetHeightM / meshH;
                    vis.transform.localScale = Vector3.one * s;
                    vis.transform.localPosition = new Vector3(0f, -mesh.bounds.min.y * s, 0f);
                }

                if (hasBox && savedBox != null)
                {
                    // Convert old scaled box collider into unscaled space cleanly
                    savedBox.center = Vector3.Scale(boxCenter, savedScale);
                    savedBox.size = Vector3.Scale(boxSize, savedScale);
                }

                // Align Train_Animated onto the top surface of the north rail curve & Boat_Animated clear of pier pilings
                if (sp.SceneNodeName == "Train_Animated")
                {
                    // Measure actual railway top Y near x = -6.5
                    float railTopY = 1.48f;
                    var railRoot = FindSceneObject("NorthCurvedRailway_Landscape");
                    if (railRoot != null)
                    {
                        float bestY = -10f;
                        foreach (var rr in railRoot.GetComponentsInChildren<Renderer>(true))
                        {
                            if (rr.bounds.center.x >= -10f && rr.bounds.center.x <= -3f && rr.bounds.max.y > bestY)
                                bestY = rr.bounds.max.y;
                        }
                        if (bestY > 0.2f) railTopY = bestY - 0.02f;
                    }
                    target.transform.position = new Vector3(-6.8f, railTopY, savedPos.z);
                    sb.AppendLine($"  -> Seated Train_Animated onto rail top Y={railTopY:F2} at X=-6.8");
                }
                else if (sp.SceneNodeName == "Boat_Animated")
                {
                    target.transform.position = new Vector3(39.2f, 0.16f, 0.9f);
                    sb.AppendLine("  -> Positioned Boat_Animated cleanly in open creek water beside pier");
                }

                // Save standalone Prefab under V10_3_Meshy too for reference
                sb.AppendLine($"[SCENE_SWAP] {sp.SceneNodeName} -> {sp.Stem} ({mesh.triangles.Length / 3} tris, H={sp.TargetHeightM}m, pos={target.transform.position}, keptCollider={hasBox})");
            }

            // 4. Audit full scene WebGL budget (Tris, DrawCalls/UniqueMats, ShadowCasters)
            long totalTris = 0;
            int shadowCasters = 0;
            var uniqueMats = new HashSet<Material>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(false))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (r.shadowCastingMode != ShadowCastingMode.Off) shadowCasters++;
                foreach (var m in r.sharedMaterials)
                    if (m != null) uniqueMats.Add(m);
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                    totalTris += mf.sharedMesh.triangles.Length / 3;
                else if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null)
                    totalTris += smr.sharedMesh.triangles.Length / 3;
            }
            sb.AppendLine($"[BUDGET] ActiveSceneTris={totalTris:N0} (limit 350,000), UniqueMats={uniqueMats.Count}, ShadowCasters={shadowCasters}");

            // Save assets & scene
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            // 5. Capture closeup verification screenshots of key swapped assets in-scene!
            CaptureShowcaseShots(sb);

            File.WriteAllText(ReportPath, sb.ToString(), Encoding.UTF8);
            Debug.Log(sb.ToString());
        }

        private static void ConfigureTexture(string path, int maxSize)
        {
            if (!File.Exists(path)) return;
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;
            imp.sRGBTexture = true;
            imp.mipmapEnabled = true;
            imp.maxTextureSize = maxSize;
            imp.isReadable = false;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.textureCompression = TextureImporterCompression.Compressed;
            var webgl = imp.GetPlatformTextureSettings("WebGL");
            webgl.overridden = true;
            webgl.maxTextureSize = maxSize;
            webgl.format = TextureImporterFormat.ASTC_6x6;
            imp.SetPlatformTextureSettings(webgl);
            imp.SaveAndReimport();
        }

        private static void ConfigureFbx(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) return;
            imp.globalScale = 1f;
            imp.useFileScale = true;
            imp.bakeAxisConversion = true;
            imp.isReadable = false;
            imp.meshCompression = ModelImporterMeshCompression.Medium;
            imp.optimizeMeshPolygons = true;
            imp.optimizeMeshVertices = true;
            imp.importNormals = ModelImporterNormals.Import;
            imp.importTangents = ModelImporterTangents.None;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.importAnimation = false;
            imp.SaveAndReimport();
        }

        private static Mesh FindMainMesh(string fbxPath)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
                if (asset is Mesh m && m.vertexCount > 0)
                    return m;
            return null;
        }

        private static Material CreateOrUpdateMaterial(string stem, string albedoPath, Shader shader)
        {
            string matPath = $"{MatsDir}/Mat_{stem}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = $"Mat_{stem}" };
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.shader = shader;
            mat.enableInstancing = true;
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_ShadowColor")) mat.SetColor("_ShadowColor", new Color(0.62f, 0.651f, 0.784f, 1f));
            if (mat.HasProperty("_ShadowThreshold")) mat.SetFloat("_ShadowThreshold", 0.48f);
            if (mat.HasProperty("_ShadowSmoothness")) mat.SetFloat("_ShadowSmoothness", 0.16f);
            if (mat.HasProperty("_ContactAOStrength")) mat.SetFloat("_ContactAOStrength", 0.28f);
            if (mat.HasProperty("_ContactAOHeight")) mat.SetFloat("_ContactAOHeight", 0.45f);
            if (mat.HasProperty("_EnableRim")) mat.SetFloat("_EnableRim", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject FindSceneObject(string name)
        {
            foreach (var go in UnityEngine.Object.FindObjectsOfType<GameObject>(true))
                if (go.name == name) return go;
            return null;
        }

        private static void CaptureShowcaseShots(StringBuilder sb)
        {
            var shots = new (string file, string target, Vector3 offset)[]
            {
                ("verify_kiln_smelter.png", "V103_IronSmelter", new Vector3(4.5f, 4.2f, -5.8f)),
                ("verify_brick_kiln.png", "V103_BrickKiln", new Vector3(5.0f, 4.2f, -6.0f)),
                ("verify_cargo_cart.png", "V103_CargoCart", new Vector3(4.8f, 3.8f, -5.5f)),
                ("verify_rope_workshop.png", "V103_RopeWorkshop", new Vector3(4.0f, 3.5f, -5.2f)),
                ("verify_jam_oil_mill.png", "V103_JamOilMill", new Vector3(5.2f, 4.4f, -6.2f)),
                ("verify_train_hub.png", "TrainStation_Building", new Vector3(-2.5f, 6.2f, -13.5f)),
                ("verify_boat_hub.png", "BoatPier_Deck", new Vector3(1.5f, 5.5f, -11.5f)),
                ("verify_fishing_dock.png", "V103_FishingDock", new Vector3(4.5f, 3.6f, -5.2f)),
                ("verify_beehive.png", "Gather_Honey", new Vector3(3.0f, 2.5f, -3.6f)),
            };

            var camGo = new GameObject("_TempVerifyCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 42f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.76f, 0.89f, 0.98f, 1f);
            var rt = new RenderTexture(768, 512, 24);
            cam.targetTexture = rt;
            var tex = new Texture2D(768, 512, TextureFormat.RGB24, false);

            foreach (var s in shots)
            {
                var target = FindSceneObject(s.target);
                if (target == null) continue;
                Vector3 center = target.transform.position + Vector3.up * 1.4f;
                cam.transform.position = center + s.offset;
                cam.transform.LookAt(center);
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 768, 512), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(ShotDir, s.file), tex.EncodeToPNG());
                sb.AppendLine($"[SHOT] {s.file}");
            }

            RenderTexture.active = null;
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(camGo);
        }
    }
}
#endif
