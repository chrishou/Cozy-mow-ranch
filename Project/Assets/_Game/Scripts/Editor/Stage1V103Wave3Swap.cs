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
    /// Batch-mode ONLY in-place Mesh swap for Wave 3 V10.3 Meshy high-poly->Blender assets
    /// (Bldg_HubLoader + 6 resource gather nodes) AND pre-mounting the 3 handheld Meshy tool prefabs
    /// under playerFootVisual/V103_HandheldToolMount (zero runtime C# changes, zero [MenuItem]).
    /// Enforces 2026-12-28 import spec: Mesh Compression = Medium, Read/Write = OFF,
    /// Optimize Mesh = Everything, Cast Shadows only on HubLoader.
    /// </summary>
    public static class Stage1V103Wave3Swap
    {
        private const string ScenePath = "Assets/_Game/Scenes/Stage1_Ranch.scene";
        private const string MeshyDir = "Assets/_Game/Art/Models/Stage1/V10_3_Meshy";
        private const string MatsDir = "Assets/_Game/Art/Materials/Stage1/V10_3_Meshy";
        private const string V103Prefabs = "Assets/_Game/Prefabs/Stage1/V10_3";
        private const string ToolsPrefabs = "Assets/_Game/Prefabs/Stage1/Tools";
        private const string ReportPath = @"C:\Users\Administrator\.gemini\antigravity\brain\dd904d17-7caf-41f2-af2b-04231d374c75\scratch\v10_3_wave3_swap_report.txt";
        private const string ShotDir = @"C:\Users\Administrator\.gemini\antigravity\brain\dd904d17-7caf-41f2-af2b-04231d374c75\scratch\unity_shots_wave3";
        private const string CozyToonShaderGuid = "e0f70bb57f66ff546ba7036b2b08e950";

        private struct SwapSpec
        {
            public string Stem;
            public string PrefabPath;
            public bool CastShadows;
            public int TexSize;
        }

        private static readonly SwapSpec[] Specs =
        {
            new SwapSpec { Stem = "V10_3_HubLoader_Meshy",     PrefabPath = V103Prefabs + "/PF_V10_3_HubLoader.prefab",     CastShadows = true,  TexSize = 512 },
            new SwapSpec { Stem = "V10_3_QuarryOreNode_Meshy", PrefabPath = V103Prefabs + "/PF_V10_3_QuarryOreNode.prefab", CastShadows = false, TexSize = 512 },
            new SwapSpec { Stem = "V10_3_CoalNode_Meshy",      PrefabPath = V103Prefabs + "/PF_V10_3_CoalNode.prefab",      CastShadows = false, TexSize = 512 },
            new SwapSpec { Stem = "V10_3_RedClayPit_Meshy",    PrefabPath = V103Prefabs + "/PF_V10_3_RedClayPit.prefab",    CastShadows = false, TexSize = 512 },
            new SwapSpec { Stem = "V10_3_BambooCluster_Meshy", PrefabPath = V103Prefabs + "/PF_V10_3_BambooCluster.prefab", CastShadows = false, TexSize = 512 },
            new SwapSpec { Stem = "V10_3_BerryBush_Meshy",     PrefabPath = V103Prefabs + "/PF_V10_3_BerryBush.prefab",     CastShadows = false, TexSize = 512 },
            new SwapSpec { Stem = "V10_3_CottonCluster_Meshy", PrefabPath = V103Prefabs + "/PF_V10_3_CottonCluster.prefab", CastShadows = false, TexSize = 512 },
        };

        public static void ApplySwapInPlace()
        {
            Directory.CreateDirectory(MatsDir);
            Directory.CreateDirectory(ShotDir);
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));

            var sb = new StringBuilder();
            sb.AppendLine("=== Stage1V103Wave3Swap ===");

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

                if (!File.Exists(sp.PrefabPath))
                {
                    sb.AppendLine($"[SKIP] Missing Prefab: {sp.PrefabPath}");
                    continue;
                }

                GameObject root = PrefabUtility.LoadPrefabContents(sp.PrefabPath);
                try
                {
                    if (PrefabUtility.IsPartOfPrefabInstance(root))
                        PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

                    foreach (var oldMr in root.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (oldMr == null || oldMr.gameObject == root) continue;
                        if (oldMr.GetComponent<Collider>() != null || oldMr.GetComponent<MonoBehaviour>() != null)
                        {
                            var omf = oldMr.GetComponent<MeshFilter>();
                            if (omf != null) UnityEngine.Object.DestroyImmediate(omf);
                            UnityEngine.Object.DestroyImmediate(oldMr);
                        }
                        else
                        {
                            UnityEngine.Object.DestroyImmediate(oldMr.gameObject);
                        }
                    }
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

                    PrefabUtility.SaveAsPrefabAsset(root, sp.PrefabPath);
                    sb.AppendLine($"[PREFAB_SWAP] {sp.PrefabPath} -> {sp.Stem} ({tris} tris, shadow={(sp.CastShadows ? "On" : "Off")})");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            // Open Stage1_Ranch.scene to mount handheld tools + measure budget + capture screenshots
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            MountHandheldToolsInScene(sb);
            AlignTrainCoalLoaderOutsideEmbankment(sb);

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
            sb.AppendLine($"[BUDGET] ActiveSceneTris={totalTris:N0} (limit 350,000), UniqueMats={uniqueMats.Count}, ShadowCasters={shadowCasters} (limit 30)");

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            CaptureShots(sb);
            File.WriteAllText(ReportPath, sb.ToString(), Encoding.UTF8);
            Debug.Log(sb.ToString());
        }

        private static void AlignTrainCoalLoaderOutsideEmbankment(StringBuilder sb)
        {
            var loader = FindBySub("TrainCoalLoader");
            if (loader == null) { sb.AppendLine("[WARN] TrainCoalLoader not found."); return; }
            var lr = loader.GetComponentInChildren<Renderer>();
            float halfDepthZ = lr != null ? lr.bounds.extents.z : 1.6f;
            // Railway stone embankment southern wall sits at ~Z=33.7; place loader cleanly in front at Z=31.8 (base on Y=0.02).
            float targetZ = 31.8f;
            var p = loader.transform.position;
            loader.transform.position = new Vector3(p.x, 0.02f, targetZ);
            sb.AppendLine($"[ALIGN] TrainCoalLoader moved Z {p.z:F2} -> {targetZ:F2} (halfDepthZ={halfDepthZ:F2})");
            var pad = FindBySub("Pad_Hub_TrainCoal");
            if (pad != null)
            {
                var pp = pad.transform.position;
                float padZ = targetZ - halfDepthZ - 1.15f;
                pad.transform.position = new Vector3(pp.x, pp.y, padZ);
                sb.AppendLine($"[ALIGN] Pad_Hub_TrainCoal moved Z {pp.z:F2} -> {padZ:F2}");
            }
        }

        private static void MountHandheldToolsInScene(StringBuilder sb)
        {
            var bindings = UnityEngine.Object.FindObjectOfType<RanchSceneBindings>(true);
            if (bindings == null || bindings.playerFootVisual == null)
            {
                sb.AppendLine("[WARN] playerFootVisual not found; skipped handheld tool pre-mount.");
                return;
            }
            Transform parent = bindings.playerFootVisual;
            Transform existing = parent.Find("V103_HandheldToolMount");
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);

            var mount = new GameObject("V103_HandheldToolMount").transform;
            mount.SetParent(parent, false);
            mount.localPosition = new Vector3(0.36f, 0.72f, 0.34f);
            mount.localRotation = Quaternion.Euler(18f, 0f, -16f);

            var tools = new (string childName, string prefabPath, Vector3 rot)[]
            {
                ("Tool_Sickle", ToolsPrefabs + "/PF_Tool_HandSickle.prefab", new Vector3(0f, 90f, 0f)),
                ("Tool_Axe",    ToolsPrefabs + "/PF_Tool_HandAxe.prefab",    new Vector3(0f, 90f, 0f)),
                ("Tool_Pick",   ToolsPrefabs + "/PF_Tool_HandPickaxe.prefab", new Vector3(0f, 90f, 0f)),
            };
            int mounted = 0;
            foreach (var t in tools)
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(t.prefabPath);
                if (p == null) { sb.AppendLine($"[WARN] Missing tool prefab: {t.prefabPath}"); continue; }
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(p, mount);
                inst.name = t.childName;
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.Euler(t.rot);
                inst.transform.localScale = Vector3.one;
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = ShadowCastingMode.Off;
                inst.SetActive(false);
                mounted++;
            }
            sb.AppendLine($"[TOOLS_MOUNTED] V103_HandheldToolMount -> {mounted}/3 Meshy tool prefabs pre-mounted under {parent.name} (inactive by default)");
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
            var shots = new (string file, string target, Vector3 offset, float lookUp)[]
            {
                ("w3_hubloader.png", "TrainCoalLoader",   new Vector3(4.8f, 3.8f, -6.2f), 1.8f),
                ("w3_boatloader.png","BoatSupplyWarehouse",new Vector3(-4.5f, 3.8f, -5.8f), 1.6f),
                ("w3_quarry.png",    "Gather_CopperIron", new Vector3(3.0f, 2.4f, -3.8f), 0.7f),
                ("w3_coal.png",      "Gather_Coal",       new Vector3(3.0f, 2.4f, -3.8f), 0.7f),
                ("w3_redclay.png",   "Gather_RedClay",    new Vector3(3.0f, 2.4f, -3.8f), 0.6f),
                ("w3_bamboo.png",    "Gather_Bamboo",     new Vector3(3.6f, 3.2f, -4.6f), 1.5f),
                ("w3_berry.png",     "Gather_Berry",      new Vector3(2.8f, 2.1f, -3.4f), 0.6f),
                ("w3_cotton.png",    "Gather_Cotton",     new Vector3(2.6f, 2.0f, -3.2f), 0.5f),
            };
            var camGo = new GameObject("_TempVerifyCamW3");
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
                if (t == null) { sb.AppendLine($"[SHOT_SKIP] {s.target} not found"); continue; }
                Vector3 center = t.transform.position + Vector3.up * s.lookUp;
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
