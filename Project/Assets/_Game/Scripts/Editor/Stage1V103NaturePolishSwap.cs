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
    /// Batch-mode ONLY Nature & Scene Polish pass:
    /// 1. Imports Meshy high-poly->Blender CitrusOrchard, HardwoodTree, SunflowerCluster.
    /// 2. In-place replaces primitive Gather_Citrus_1..4, Gather_Hardwood_1..3, Gather_Sunflower_1..5
    ///    while preserving parent/scripts/colliders & nudging sunflowers clear of TrainCoalLoader slab.
    /// 3. Recenters NightFireGlow inside IronSmelter & BrickKiln furnace mouths (hidden in daytime).
    /// 4. Reports final budget & captures whole-ranch overview + closeup verification screenshots.
    /// ZERO [MenuItem].
    /// </summary>
    public static class Stage1V103NaturePolishSwap
    {
        private const string ScenePath = "Assets/_Game/Scenes/Stage1_Ranch.scene";
        private const string MeshyDir = "Assets/_Game/Art/Models/Stage1/V10_3_Meshy";
        private const string MatsDir = "Assets/_Game/Art/Materials/Stage1/V10_3_Meshy";
        private const string V103Prefabs = "Assets/_Game/Prefabs/Stage1/V10_3";
        private const string ReportPath = @"C:\Users\Administrator\.gemini\antigravity\brain\dd904d17-7caf-41f2-af2b-04231d374c75\scratch\v10_3_polish_report.txt";
        private const string ShotDir = @"C:\Users\Administrator\.gemini\antigravity\brain\dd904d17-7caf-41f2-af2b-04231d374c75\scratch\unity_shots_polish";
        private const string CozyToonShaderGuid = "e0f70bb57f66ff546ba7036b2b08e950";

        private struct NatureSpec
        {
            public string Stem;
            public string PrefabPath;
            public string ScenePrefix;
            public bool CastShadows;
        }

        private static readonly NatureSpec[] Specs =
        {
            new NatureSpec { Stem = "V10_3_CitrusOrchard_Meshy",    PrefabPath = V103Prefabs + "/PF_V10_3_CitrusOrchard.prefab",    ScenePrefix = "Gather_Citrus_",    CastShadows = false },
            new NatureSpec { Stem = "V10_3_HardwoodTree_Meshy",     PrefabPath = V103Prefabs + "/PF_V10_3_HardwoodTree.prefab",     ScenePrefix = "Gather_Hardwood_",  CastShadows = false },
            new NatureSpec { Stem = "V10_3_SunflowerCluster_Meshy", PrefabPath = V103Prefabs + "/PF_V10_3_SunflowerCluster.prefab", ScenePrefix = "Gather_Sunflower_", CastShadows = false },
        };

        public static void ApplyPolish()
        {
            Directory.CreateDirectory(MatsDir);
            Directory.CreateDirectory(ShotDir);
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));

            var sb = new StringBuilder();
            sb.AppendLine("=== Stage1V103NaturePolishSwap ===");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            string shaderPath = AssetDatabase.GUIDToAssetPath(CozyToonShaderGuid);
            Shader toonShader = !string.IsNullOrEmpty(shaderPath)
                ? AssetDatabase.LoadAssetAtPath<Shader>(shaderPath)
                : Shader.Find("Universal Render Pipeline/Lit");
            if (toonShader == null) toonShader = Shader.Find("Universal Render Pipeline/Lit");

            // 1. Recenter & hide daytime NightFireGlow cubes inside IronSmelter and BrickKiln
            FixFireGlow(V103Prefabs + "/PF_V10_3_IronSmelter.prefab", new Vector3(0.0f, 0.72f, -0.50f), new Vector3(0.32f, 0.26f, 0.05f), sb);
            FixFireGlow(V103Prefabs + "/PF_V10_3_BrickKiln.prefab",   new Vector3(0.0f, 0.88f, -0.82f), new Vector3(0.58f, 0.44f, 0.05f), sb);

            // 2. Build clean prefabs for the 3 nature polish models
            var meshMap = new Dictionary<string, (Mesh mesh, Material mat, GameObject prefab)>();
            foreach (var sp in Specs)
            {
                string fbxPath = $"{MeshyDir}/{sp.Stem}.fbx";
                string texPath = $"{MeshyDir}/{sp.Stem}_Albedo.png";
                if (!File.Exists(fbxPath)) { sb.AppendLine($"[SKIP] Missing FBX: {fbxPath}"); continue; }
                ConfigureTexture(texPath, 512);
                ConfigureFbx(fbxPath);
                Mesh mesh = FindMainMesh(fbxPath);
                if (mesh == null) { sb.AppendLine($"[ERROR] No Mesh in {fbxPath}"); continue; }
                Material mat = CreateOrUpdateMaterial(sp.Stem, texPath, toonShader);
                int tris = mesh.triangles.Length / 3;

                var go = new GameObject(Path.GetFileNameWithoutExtension(sp.PrefabPath));
                var mf = go.AddComponent<MeshFilter>();
                var mr = go.AddComponent<MeshRenderer>();
                mf.sharedMesh = mesh;
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = sp.CastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                mr.receiveShadows = true;
                var saved = PrefabUtility.SaveAsPrefabAsset(go, sp.PrefabPath);
                UnityEngine.Object.DestroyImmediate(go);
                meshMap[sp.ScenePrefix] = (mesh, mat, saved);
                sb.AppendLine($"[PREFAB_READY] {sp.PrefabPath} -> {sp.Stem} ({tris} tris, shadow={(sp.CastShadows ? "On" : "Off")})");
            }

            // 3. Replace matching scene instances in-place (preserving name, position, rotation, parent, scripts)
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (var sp in Specs)
            {
                if (!meshMap.TryGetValue(sp.ScenePrefix, out var asset)) continue;
                int replaced = 0;
                var targets = new List<GameObject>();
                foreach (var go in UnityEngine.Object.FindObjectsOfType<GameObject>(true))
                {
                    if (go.name.StartsWith(sp.ScenePrefix, StringComparison.Ordinal))
                        targets.Add(go);
                }
                foreach (var t in targets)
                {
                    if (PrefabUtility.IsPartOfPrefabInstance(t))
                        PrefabUtility.UnpackPrefabInstance(t, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

                    // Strip old child visual meshes (keep Colliders / MonoBehaviours on root)
                    foreach (var oldMr in t.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (oldMr == null || oldMr.gameObject == t) continue;
                        if (oldMr.GetComponent<Collider>() != null || oldMr.GetComponent<MonoBehaviour>() != null)
                        {
                            var omf = oldMr.GetComponent<MeshFilter>();
                            if (omf != null) UnityEngine.Object.DestroyImmediate(omf);
                            UnityEngine.Object.DestroyImmediate(oldMr);
                        }
                        else UnityEngine.Object.DestroyImmediate(oldMr.gameObject);
                    }
                    // Clean empty wrapper child nodes
                    for (int ci = t.transform.childCount - 1; ci >= 0; ci--)
                    {
                        var ch = t.transform.GetChild(ci);
                        if (ch.childCount == 0 && ch.GetComponent<Collider>() == null && ch.GetComponent<MonoBehaviour>() == null)
                            UnityEngine.Object.DestroyImmediate(ch.gameObject);
                    }

                    var mf = t.GetComponent<MeshFilter>();
                    if (mf == null) mf = t.AddComponent<MeshFilter>();
                    var mr = t.GetComponent<MeshRenderer>();
                    if (mr == null) mr = t.AddComponent<MeshRenderer>();
                    mf.sharedMesh = asset.mesh;
                    mr.sharedMaterials = new[] { asset.mat }; // Force single clean material slot!
                    mr.SetPropertyBlock(null);                // Clear any leftover tint MPB!
                    mr.shadowCastingMode = sp.CastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    mr.receiveShadows = true;
                    t.transform.localScale = Vector3.one;
                    t.transform.position = new Vector3(t.transform.position.x, 0.02f, t.transform.position.z);
                    if (t.name == "Gather_Sunflower_4")
                        sb.AppendLine($"[DEBUG_SF] subMeshes={asset.mesh.subMeshCount} uvLen={asset.mesh.uv.Length} mat={asset.mat.name} tex={(asset.mat.GetTexture("_BaseMap") != null ? asset.mat.GetTexture("_BaseMap").name : "NULL")}");
                    replaced++;
                }
                sb.AppendLine($"[SCENE_SWAP] {sp.ScenePrefix}* -> {replaced} instances updated in-place");
            }

            // 4. Nudge Gather_Sunflower_4 / 5 clear of TrainCoalLoader stone slab (Z=31.80, X=13.50)
            NudgeObject("Gather_Sunflower_5", new Vector3(11.6f, 0.02f, 26.8f), sb);
            NudgeObject("Gather_Sunflower_4", new Vector3(9.4f,  0.02f, 27.6f), sb);
            NudgeObject("Gather_Sunflower_3", new Vector3(14.8f, 0.02f, 26.5f), sb);

            // 5. Final WebGL budget report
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

            CapturePolishShots(sb);
            File.WriteAllText(ReportPath, sb.ToString(), Encoding.UTF8);
            Debug.Log(sb.ToString());
        }

        private static void FixFireGlow(string prefabPath, Vector3 localPos, Vector3 localScale, StringBuilder sb)
        {
            if (!File.Exists(prefabPath)) return;
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var glow = root.transform.Find("NightFireGlow");
                if (glow != null)
                {
                    glow.localPosition = localPos;
                    glow.localScale = localScale;
                    glow.gameObject.SetActive(false); // Hidden in daytime (night lighting system toggles glow on!)
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    sb.AppendLine($"[GLOW_FIX] {prefabPath}: NightFireGlow centered={localPos} scale={localScale} active=false (daytime)");
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void NudgeObject(string name, Vector3 newPos, StringBuilder sb)
        {
            var go = GameObject.Find(name);
            if (go == null)
            {
                foreach (var g in UnityEngine.Object.FindObjectsOfType<GameObject>(true))
                    if (g.name == name) { go = g; break; }
            }
            if (go == null) return;
            var old = go.transform.position;
            go.transform.position = newPos;
            sb.AppendLine($"[NUDGE] {name}: ({old.x:F2},{old.z:F2}) -> ({newPos.x:F2},{newPos.z:F2})");
        }

        private static void ConfigureTexture(string path, int maxSize)
        {
            if (!File.Exists(path)) return;
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;
            imp.sRGBTexture = true; imp.mipmapEnabled = true; imp.maxTextureSize = maxSize;
            imp.isReadable = false; imp.wrapMode = TextureWrapMode.Repeat;
            imp.textureCompression = TextureImporterCompression.Compressed;
            var webgl = imp.GetPlatformTextureSettings("WebGL");
            webgl.overridden = true; webgl.maxTextureSize = maxSize; webgl.format = TextureImporterFormat.ASTC_6x6;
            imp.SetPlatformTextureSettings(webgl);
            imp.SaveAndReimport();
        }

        private static void ConfigureFbx(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) return;
            imp.globalScale = 1f; imp.useFileScale = true; imp.bakeAxisConversion = true;
            imp.isReadable = false;
            imp.meshCompression = ModelImporterMeshCompression.Medium;
            imp.optimizeMeshPolygons = true; imp.optimizeMeshVertices = true;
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
            if (mat == null) { mat = new Material(shader) { name = $"Mat_{stem}" }; AssetDatabase.CreateAsset(mat, matPath); }
            mat.shader = shader; mat.enableInstancing = true;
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

        private static void CapturePolishShots(StringBuilder sb)
        {
            var camGo = new GameObject("_TempVerifyCamPolish");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 42f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.76f, 0.89f, 0.98f, 1f);
            var rt = new RenderTexture(960, 640, 24);
            cam.targetTexture = rt;
            var tex = new Texture2D(960, 640, TextureFormat.RGB24, false);

            var fixedShots = new (string file, Vector3 pos, Vector3 look)[]
            {
                ("overview_full.png",   new Vector3(0f, 38f, -52f),   new Vector3(0f, 0f, 2f)),
                ("overview_north.png",  new Vector3(4f, 18f, 10f),    new Vector3(4f, 1.5f, 32f)),
                ("overview_east.png",   new Vector3(16f, 14f, -14f),  new Vector3(31f, 0.8f, 10f)),
                ("closeup_smelter.png", new Vector3(-13.5f, 4.0f, -10.8f), new Vector3(-16.2f, 1.3f, -5.8f)),
            };
            foreach (var s in fixedShots)
            {
                cam.transform.position = s.pos; cam.transform.LookAt(s.look);
                cam.Render(); RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 960, 640), 0, 0); tex.Apply();
                File.WriteAllBytes(Path.Combine(ShotDir, s.file), tex.EncodeToPNG());
                sb.AppendLine($"[SHOT] {s.file}");
            }

            var targetShots = new (string file, string target, Vector3 offset, float lookUp)[]
            {
                ("closeup_citrus.png",    "Gather_Citrus_1",    new Vector3(4.2f, 3.4f, -5.8f), 1.7f),
                ("closeup_hardwood.png",  "Gather_Hardwood_1",  new Vector3(4.8f, 3.6f, -6.5f), 2.0f),
                ("closeup_sunflower.png", "Gather_Sunflower_4", new Vector3(3.2f, 2.2f, -3.8f), 0.7f),
            };
            foreach (var s in targetShots)
            {
                var t = FindBySub(s.target);
                if (t == null) continue;
                Vector3 center = t.transform.position + Vector3.up * s.lookUp;
                cam.transform.position = center + s.offset; cam.transform.LookAt(center);
                cam.Render(); RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 960, 640), 0, 0); tex.Apply();
                File.WriteAllBytes(Path.Combine(ShotDir, s.file), tex.EncodeToPNG());
                sb.AppendLine($"[SHOT] {s.file} (target={t.name})");
            }

            RenderTexture.active = null; cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(camGo);
        }
    }
}
#endif
