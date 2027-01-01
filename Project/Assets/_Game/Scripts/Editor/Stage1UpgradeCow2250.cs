#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CozyMowRanch.Editor
{
    /// <summary>
    /// Batch-mode ONLY upgrade of PF_Meshy_Cow / AC_Cow / 03_Cow_Rigged.fbx to 2,250 Tris
    /// (2026-12-28 animal standard 2,000-2,500 Tris) with Self-AO Albedo + 3 clips.
    /// ZERO [MenuItem].
    /// </summary>
    public static class Stage1UpgradeCow2250
    {
        private const string CowFbx = "Assets/_Game/Art/Models/Meshy/02_Animals/03_Cow_Rigged.fbx";
        private const string CowAlbedo = "Assets/_Game/Art/Models/Meshy/02_Animals/03_Cow_Rigged_Albedo.png";
        private const string CowAnimDir = "Assets/Animations/Animals/Cow";
        private const string CowCtrlPath = "Assets/_Game/Art/Models/Meshy/02_Animals/AC_Cow.controller";
        private const string CowPrefabPath = "Assets/_Game/Art/Models/Meshy/Prefabs/PF_Meshy_Cow.prefab";
        private const string ScenePath = "Assets/_Game/Scenes/Stage1_Ranch.scene";
        private const string ShotPath = @"C:\Users\Administrator\.gemini\antigravity\brain\dd904d17-7caf-41f2-af2b-04231d374c75\scratch\unity_shots_upgrade12\cow2250_closeup.png";

        public static void RunUpgrade()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== Stage1UpgradeCow2250 ===");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var ti = AssetImporter.GetAtPath(CowAlbedo) as TextureImporter;
            if (ti != null)
            {
                ti.sRGBTexture = true;
                ti.maxTextureSize = 512;
                ti.mipmapEnabled = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.SaveAndReimport();
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(CowAlbedo);

            var mi = AssetImporter.GetAtPath(CowFbx) as ModelImporter;
            if (mi == null) { Debug.LogError("[COW2250] Missing " + CowFbx); return; }
            mi.animationType = ModelImporterAnimationType.Generic;
            mi.importAnimation = true;
            mi.isReadable = false;
            mi.meshCompression = ModelImporterMeshCompression.Medium;
            mi.optimizeMeshPolygons = true;
            mi.optimizeMeshVertices = true;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            var defs = mi.defaultClipAnimations;
            if (defs != null && defs.Length > 0)
            {
                for (int i = 0; i < defs.Length; i++)
                {
                    defs[i].loopTime = true;
                    defs[i].loopPose = true;
                }
                mi.clipAnimations = defs;
            }
            mi.SaveAndReimport();

            var clips = AssetDatabase.LoadAllAssetsAtPath(CowFbx)
                .OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__"))
                .ToList();
            sb.AppendLine($"[FOUND] {clips.Count} clips: {string.Join(", ", clips.Select(c => $"{c.name}({c.length:F2}s)"))}");

            var idleClip = ExtractInPlace(clips, "cattle_idle",  $"{CowAnimDir}/Cow_Idle.anim", sb);
            var walkClip = ExtractInPlace(clips, "cattle_Fwalk", $"{CowAnimDir}/Cow_Walk.anim", sb);
            var eatClip  = ExtractInPlace(clips, "fawn_idle01",  $"{CowAnimDir}/Cow_Eat.anim",  sb);

            // Rebind AC_Cow states
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(CowCtrlPath);
            if (ctrl != null && ctrl.layers.Length > 0)
            {
                var sm = ctrl.layers[0].stateMachine;
                foreach (var st in sm.states)
                {
                    if (st.state.name.Contains("Idle") && idleClip != null) st.state.motion = idleClip;
                    else if (st.state.name.Contains("Walk") && walkClip != null) st.state.motion = walkClip;
                    else if (st.state.name.Contains("Eat") && eatClip != null) st.state.motion = eatClip;
                }
                EditorUtility.SetDirty(ctrl);
                sb.AppendLine("[CTRL] Rebound AC_Cow.controller states cleanly.");
            }

            // Verify PF_Meshy_Cow material binds updated Self-AO 512px Pure Albedo
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CowPrefabPath);
            if (prefab != null)
            {
                var smr = prefab.GetComponentInChildren<SkinnedMeshRenderer>(true);
                int tris = smr != null && smr.sharedMesh != null ? smr.sharedMesh.triangles.Length / 3 : 0;
                if (smr != null && smr.sharedMaterial != null && tex != null)
                {
                    if (smr.sharedMaterial.HasProperty("_BaseMap")) smr.sharedMaterial.SetTexture("_BaseMap", tex);
                    if (smr.sharedMaterial.HasProperty("_BaseColor")) smr.sharedMaterial.SetColor("_BaseColor", Color.white);
                    EditorUtility.SetDirty(smr.sharedMaterial);
                }
                sb.AppendLine($"[PREFAB] PF_Meshy_Cow SkinnedMesh tris={tris} (target 2,000-2,500)");
            }

            AssetDatabase.SaveAssets();

            // Open Stage1_Ranch.scene & verify Cow Pen closeup render
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Shader.SetGlobalFloat("_DayCloudShadowAmt", 1.0f);
            Shader.SetGlobalFloat("_DuskFactor", 0.0f);
            Shader.SetGlobalFloat("_NightFactor", 0.0f);
            Shader.SetGlobalColor("_AtmosphereShadowTint", new Color(0.518f, 0.659f, 0.769f));
            DynamicGI.UpdateEnvironment();

            var camGo = new GameObject("_TempCowCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 38f;
            cam.allowHDR = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.824f, 0.902f, 0.969f);
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            var look = new Vector3(11.5f, 0.8f, 16.0f);
            cam.transform.position = look + Quaternion.Euler(32f, 18f, 0f) * (Vector3.back * 10.5f);
            cam.transform.LookAt(look);

            var rt = new RenderTexture(800, 600, 24, RenderTextureFormat.DefaultHDR);
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();
            RenderTexture.active = rt;
            var img = new Texture2D(800, 600, TextureFormat.RGB24, false);
            img.ReadPixels(new Rect(0, 0, 800, 600), 0, 0);
            img.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(ShotPath));
            File.WriteAllBytes(ShotPath, img.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(img);
            UnityEngine.Object.DestroyImmediate(camGo);

            long totalTris = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(false))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) totalTris += mf.sharedMesh.triangles.Length / 3;
                else if (r is SkinnedMeshRenderer s2 && s2.sharedMesh != null) totalTris += s2.sharedMesh.triangles.Length / 3;
            }
            sb.AppendLine($"[STATS] ActiveTris={totalTris:N0} / 350,000");
            sb.AppendLine($"[SHOT] {ShotPath}");
            Debug.Log(sb.ToString());
        }

        private static AnimationClip ExtractInPlace(System.Collections.Generic.List<AnimationClip> clips, string match, string outPath, StringBuilder sb)
        {
            var src = clips.FirstOrDefault(c => c.name.Contains(match));
            if (src == null) { sb.AppendLine($"[MISS] {match}"); return null; }
            var clone = UnityEngine.Object.Instantiate(src);
            clone.name = Path.GetFileNameWithoutExtension(outPath);
            var settings = AnimationUtility.GetAnimationClipSettings(clone);
            settings.loopTime = true;
            settings.loopBlend = true;
            AnimationUtility.SetAnimationClipSettings(clone, settings);

            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(outPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(clone, existing);
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(clone);
                sb.AppendLine($"[UPDATED] {outPath} <- {src.name} ({existing.length:F2}s)");
                return existing;
            }
            AssetDatabase.CreateAsset(clone, outPath);
            sb.AppendLine($"[CREATED] {outPath} <- {src.name} ({clone.length:F2}s)");
            return clone;
        }
    }
}
#endif
