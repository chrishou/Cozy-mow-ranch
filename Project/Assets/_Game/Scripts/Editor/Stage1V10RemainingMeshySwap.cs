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
    /// Batch-mode ONLY in-place Mesh swap for the remaining 14 V10/V10.3 Meshy high-poly->Blender assets
    /// (9 buildings/landmarks + BuildScaffold + Pallet + 3 handheld tool prefabs).
    /// ZERO [MenuItem] attributes. ZERO full-scene rebuilds.
    /// Strictly enforces 2026-12-28 import settings: Mesh Compression = Medium, Read/Write = OFF,
    /// Optimize Mesh = Everything, Cast Shadows only on buildings/major landmarks.
    /// </summary>
    public static class Stage1V10RemainingMeshySwap
    {
        private const string ScenePath = "Assets/_Game/Scenes/Stage1_Ranch.scene";
        private const string MeshyDir = "Assets/_Game/Art/Models/Stage1/V10_3_Meshy";
        private const string MatsDir = "Assets/_Game/Art/Materials/Stage1/V10_3_Meshy";
        private const string Stage1Prefabs = "Assets/_Game/Prefabs/Stage1";
        private const string V103Prefabs = "Assets/_Game/Prefabs/Stage1/V10_3";
        private const string ToolsPrefabs = "Assets/_Game/Prefabs/Stage1/Tools";
        private const string ReportPath = @"C:\Users\Administrator\.gemini\antigravity\brain\dd904d17-7caf-41f2-af2b-04231d374c75\scratch\v10_remaining_swap_report.txt";
        private const string ShotDir = @"C:\Users\Administrator\.gemini\antigravity\brain\dd904d17-7caf-41f2-af2b-04231d374c75\scratch\unity_shots_wave2";
        private const string CozyToonShaderGuid = "e0f70bb57f66ff546ba7036b2b08e950";

        private struct SwapSpec
        {
            public string Stem;
            public string PrefabPath;      // existing prefab to swap in-place, or new prefab under Tools/
            public bool CreateNewPrefab;
            public bool CastShadows;
            public int TexSize;
            public float YawDeg;
            public string KeepEmptyChild;  // optional empty pivot anchor name to preserve (e.g. Pivot_SawBlade / Pivot_Wheel)
        }

        private static readonly SwapSpec[] Specs =
        {
            new SwapSpec { Stem = "V10_Blacksmith_Meshy",        PrefabPath = Stage1Prefabs + "/PF_V10_Blacksmith.prefab",         CastShadows = true,  TexSize = 512, YawDeg = 0f },
            new SwapSpec { Stem = "V10_Sawmill_Meshy",           PrefabPath = Stage1Prefabs + "/PF_V10_Sawmill.prefab",            CastShadows = true,  TexSize = 512, YawDeg = 0f, KeepEmptyChild = "Pivot_SawBlade" },
            new SwapSpec { Stem = "V10_Waterwheel_Meshy",        PrefabPath = Stage1Prefabs + "/PF_V10_Waterwheel.prefab",         CastShadows = true,  TexSize = 512, YawDeg = 0f, KeepEmptyChild = "Pivot_Wheel" },
            new SwapSpec { Stem = "V10_WoodBridge_Meshy",        PrefabPath = Stage1Prefabs + "/PF_V10_WoodBridge.prefab",         CastShadows = true,  TexSize = 512, YawDeg = 0f },
            new SwapSpec { Stem = "V10_3_SubwayEntrance_Meshy",  PrefabPath = V103Prefabs + "/PF_V10_3_SubwayEntrance.prefab",     CastShadows = true,  TexSize = 512, YawDeg = 0f },
            new SwapSpec { Stem = "V10_Canteen_Lv1_Meshy",       PrefabPath = Stage1Prefabs + "/PF_V10_Canteen_Lv1.prefab",        CastShadows = true,  TexSize = 512, YawDeg = 0f },
            new SwapSpec { Stem = "V10_Canteen_Lv2_Meshy",       PrefabPath = Stage1Prefabs + "/PF_V10_Canteen_Lv2.prefab",        CastShadows = true,  TexSize = 512, YawDeg = 0f },
            new SwapSpec { Stem = "V10_Canteen_Lv3_Meshy",       PrefabPath = Stage1Prefabs + "/PF_V10_Canteen_Lv3.prefab",        CastShadows = true,  TexSize = 512, YawDeg = 0f },
            new SwapSpec { Stem = "V10_Canteen_Lv4_Meshy",       PrefabPath = Stage1Prefabs + "/PF_V10_Canteen_Lv4.prefab",        CastShadows = true,  TexSize = 512, YawDeg = 0f },
            new SwapSpec { Stem = "V10_3_BuildScaffold_Meshy",   PrefabPath = V103Prefabs + "/PF_V10_3_BuildScaffold.prefab",      CastShadows = false, TexSize = 512, YawDeg = 0f },
            new SwapSpec { Stem = "V10_Pallet_Meshy",            PrefabPath = Stage1Prefabs + "/PF_V10_Pallet.prefab",             CastShadows = false, TexSize = 256, YawDeg = 0f },
            // 3 Handheld Tool Prefabs (replacing PrimitiveType.Cube runtime placeholders!)
            new SwapSpec { Stem = "Tool_HandSickle_Meshy",       PrefabPath = ToolsPrefabs + "/PF_Tool_HandSickle.prefab",        CreateNewPrefab = true, CastShadows = false, TexSize = 256, YawDeg = 0f },
            new SwapSpec { Stem = "Tool_HandAxe_Meshy",          PrefabPath = ToolsPrefabs + "/PF_Tool_HandAxe.prefab",           CreateNewPrefab = true, CastShadows = false, TexSize = 256, YawDeg = 0f },
            new SwapSpec { Stem = "Tool_HandPickaxe_Meshy",      PrefabPath = ToolsPrefabs + "/PF_Tool_HandPickaxe.prefab",       CreateNewPrefab = true, CastShadows = false, TexSize = 256, YawDeg = 0f },
        };

        public static void ApplySwapInPlace()
        {
            Directory.CreateDirectory(MatsDir);
            Directory.CreateDirectory(ToolsPrefabs);
            Directory.CreateDirectory(ShotDir);
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));

            var sb = new StringBuilder();
            sb.AppendLine("=== Stage1V10RemainingMeshySwap ===");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            string shaderPath = AssetDatabase.GUIDToAssetPath(CozyToonShaderGuid);
            Shader toonShader = !string.IsNullOrEmpty(shaderPath)
                ? AssetDatabase.LoadAssetAtPath<Shader>(shaderPath)
                : Shader.Find("Universal Render Pipeline/Lit");
            if (toonShader == null) toonShader = Shader.Find("Universal Render Pipeline/Lit");

            foreach (var sp in Specs)
            {
                string fbxPath = $"{MeshyDir}/{sp.Stem}.fbx";
                string texPath = $"{MeshyDir}/{sp.Stem}_Albedo.png";
                if (!File.Exists(fbxPath))
                {
                    sb.AppendLine($"[SKIP] Missing FBX: {fbxPath}");
                    continue;
                }
                ConfigureTexture(texPath, sp.TexSize);
                ConfigureFbx(fbxPath);
                Mesh mesh = FindMainMesh(fbxPath);
                if (mesh == null)
                {
                    sb.AppendLine($"[ERROR] No Mesh in {fbxPath}");
                    continue;
                }
                Material mat = CreateOrUpdateMaterial(sp.Stem, texPath, toonShader);
                int tris = mesh.triangles.Length / 3;

                if (sp.CreateNewPrefab)
                {
                    var go = new GameObject(Path.GetFileNameWithoutExtension(sp.PrefabPath));
                    var mf = go.AddComponent<MeshFilter>();
                    var mr = go.AddComponent<MeshRenderer>();
                    mf.sharedMesh = mesh;
                    mr.sharedMaterial = mat;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = true;
                    PrefabUtility.SaveAsPrefabAsset(go, sp.PrefabPath);
                    UnityEngine.Object.DestroyImmediate(go);
                    sb.AppendLine($"[NEW_PREFAB] {sp.PrefabPath} -> {sp.Stem} ({tris} tris)");
                    continue;
                }

                if (!File.Exists(sp.PrefabPath))
                {
                    sb.AppendLine($"[SKIP] Missing Prefab: {sp.PrefabPath}");
                    continue;
                }

                GameObject root = PrefabUtility.LoadPrefabContents(sp.PrefabPath);
                try
                {
                    if (PrefabUtility.IsPartOfPrefabInstance(root))
                    {
                        PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    }

                    // Preserve any requested empty pivot anchor transform (reparent to root first if nested under old Model!)
                    if (!string.IsNullOrEmpty(sp.KeepEmptyChild))
                    {
                        foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                        {
                            if (tr != null && tr.name == sp.KeepEmptyChild)
                            {
                                tr.SetParent(root.transform, true);
                                var omf = tr.GetComponent<MeshFilter>();
                                if (omf != null) UnityEngine.Object.DestroyImmediate(omf);
                                var omr = tr.GetComponent<MeshRenderer>();
                                if (omr != null) UnityEngine.Object.DestroyImmediate(omr);
                                // Clear any child geometry under pivot anchor too
                                for (int ci = tr.childCount - 1; ci >= 0; ci--)
                                    UnityEngine.Object.DestroyImmediate(tr.GetChild(ci).gameObject);
                                break;
                            }
                        }
                    }

                    // Remove any old procedural/previous mesh child geometry (Model / MeshBody / default / etc.)
                    // so ZERO double-mesh overlap or Z-fighting occurs! Keep root Transform, Colliders, scripts intact.
                    foreach (var oldMr in root.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (oldMr == null || oldMr.gameObject == root) continue;
                        if (oldMr.GetComponent<Collider>() != null || oldMr.GetComponent<MonoBehaviour>() != null)
                        {
                            // Preserve collider/script carrier GameObject, just strip its old Mesh components!
                            var omf = oldMr.GetComponent<MeshFilter>();
                            if (omf != null) UnityEngine.Object.DestroyImmediate(omf);
                            UnityEngine.Object.DestroyImmediate(oldMr);
                        }
                        else
                        {
                            UnityEngine.Object.DestroyImmediate(oldMr.gameObject);
                        }
                    }
                    // Clean up empty leftover "Model" wrapper node if any
                    var oldModel = root.transform.Find("Model");
                    if (oldModel != null && oldModel.childCount == 0 && oldModel.GetComponent<Collider>() == null && oldModel.GetComponent<MonoBehaviour>() == null)
                        UnityEngine.Object.DestroyImmediate(oldModel.gameObject);

                    var mf = root.GetComponent<MeshFilter>();
                    if (mf == null) mf = root.AddComponent<MeshFilter>();
                    var mr = root.GetComponent<MeshRenderer>();
                    if (mr == null) mr = root.AddComponent<MeshRenderer>();

                    mf.sharedMesh = mesh;
                    mr.sharedMaterial = mat;
                    mr.shadowCastingMode = sp.CastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    mr.receiveShadows = true;

                    // Ensure optional pivot anchor exists if requested
                    if (!string.IsNullOrEmpty(sp.KeepEmptyChild) && root.transform.Find(sp.KeepEmptyChild) == null)
                    {
                        var pivotGo = new GameObject(sp.KeepEmptyChild);
                        pivotGo.transform.SetParent(root.transform, false);
                    }

                    PrefabUtility.SaveAsPrefabAsset(root, sp.PrefabPath);
                    sb.AppendLine($"[PREFAB_SWAP] {sp.PrefabPath} -> {sp.Stem} ({tris} tris, shadow={(sp.CastShadows ? "On" : "Off")})");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            // Open Stage1_Ranch.scene to measure final WebGL budget & capture verification screenshots
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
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
                if (mf != null && mf.sharedMesh != null) totalTris += mf.sharedMesh.triangles.Length / 3;
                else if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null) totalTris += smr.sharedMesh.triangles.Length / 3;
            }
            sb.AppendLine($"[BUDGET] ActiveSceneTris={totalTris:N0} (limit 350,000), UniqueMats={uniqueMats.Count}, ShadowCasters={shadowCasters}");

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            CaptureShots(sb);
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
                if (asset is Mesh m && m.vertexCount > 0) return m;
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

        private static GameObject FindBySub(string token)
        {
            foreach (var go in UnityEngine.Object.FindObjectsOfType<GameObject>(true))
                if (go.name == token && go.activeInHierarchy) return go;
            foreach (var go in UnityEngine.Object.FindObjectsOfType<GameObject>(true))
                if (go.name.Contains(token) && go.activeInHierarchy) return go;
            return null;
        }

        private static void CaptureShots(StringBuilder sb)
        {
            var shots = new (string file, string target, Vector3 offset)[]
            {
                ("w2_blacksmith.png", "Blacksmith", new Vector3(4.5f, 4.2f, -5.8f)),
                ("w2_sawmill.png",    "Sawmill",    new Vector3(4.8f, 4.2f, -6.0f)),
                ("w2_waterwheel.png", "Waterwheel", new Vector3(5.2f, 4.0f, -6.2f)),
                ("w2_bridge.png",     "Bridge_Left", new Vector3(5.5f, 4.8f, -7.2f)),
                ("w2_canteen.png",    "StaffCanteen_Root", new Vector3(6.5f, 5.5f, -8.5f)),
                ("w2_subway.png",     "Subway",     new Vector3(-5.0f, 4.8f, -7.2f)),
                ("w2_pallet.png",     "Slot_Pallet_Wheat", new Vector3(2.8f, 2.5f, -3.2f)),
            };
            var camGo = new GameObject("_TempVerifyCamW2");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 42f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.76f, 0.89f, 0.98f, 1f);
            var rt = new RenderTexture(768, 512, 24);
            cam.targetTexture = rt;
            var tex = new Texture2D(768, 512, TextureFormat.RGB24, false);
            foreach (var s in shots)
            {
                var t = FindBySub(s.target);
                if (t == null) continue;
                Vector3 center = t.transform.position + Vector3.up * 1.3f;
                cam.transform.position = center + s.offset;
                cam.transform.LookAt(center);
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 768, 512), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(ShotDir, s.file), tex.EncodeToPNG());
                sb.AppendLine($"[SHOT] {s.file} (target={t.name})");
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
