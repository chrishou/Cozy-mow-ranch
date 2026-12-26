#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyMowRanch.EditorTools
{
    /// <summary>
    /// Stage 1 奶牛/绵羊四足动作提取、状态机生成与 Prefab 原地升级管线（无 [MenuItem]）。
    /// 通过 batchmode -executeMethod 调用：
    ///   CozyMowRanch.EditorTools.Stage1AnimalAnimationPipeline.RunAll
    /// </summary>
    public static class Stage1AnimalAnimationPipeline
    {
        private const string AnimalsDir = "Assets/_Game/Art/Models/Meshy/02_Animals";
        private const string PrefabsDir = "Assets/_Game/Art/Models/Meshy/Prefabs";
        private const string CowAnimDir = "Assets/Animations/Animals/Cow";
        private const string SheepAnimDir = "Assets/Animations/Animals/Sheep";

        private const string CowRigFbx = AnimalsDir + "/03_Cow_Rigged.fbx";
        private const string CowWalkFbx = AnimalsDir + "/03_Cow_Walk.fbx";
        private const string CowEatFbx = AnimalsDir + "/03_Cow_Eat.fbx";
        private const string CowAlbedo = AnimalsDir + "/03_Cow_Rigged_Albedo.png";
        private const string CowCtrlPath = AnimalsDir + "/AC_Cow.controller";
        private const string CowPrefabPath = PrefabsDir + "/PF_Meshy_Cow.prefab";

        private const string SheepRigFbx = AnimalsDir + "/04_Sheep_Rigged.fbx";
        private const string SheepWalkFbx = AnimalsDir + "/04_Sheep_Walk.fbx";
        private const string SheepCtrlPath = AnimalsDir + "/AC_Sheep.controller";
        private const string SheepPrefabPath = PrefabsDir + "/PF_Meshy_Sheep.prefab";

        public static void RunAll()
        {
            var log = new StringBuilder();
            log.AppendLine("=== Stage1AnimalAnimationPipeline ===");

            Directory.CreateDirectory(CowAnimDir);
            Directory.CreateDirectory(SheepAnimDir);
            AssetDatabase.Refresh();

            // Configure Cow rigged Albedo (512px ASTC 6x6 pure Albedo)
            ConfigureAlbedo(CowAlbedo, 512);

            // Configure Generic rigs & extract .anim clips
            ConfigureGeneric(CowRigFbx, true);
            ConfigureGeneric(CowWalkFbx, true);
            ConfigureGeneric(CowEatFbx, true);
            ConfigureGeneric(SheepRigFbx, true);
            ConfigureGeneric(SheepWalkFbx, true);

            AnimationClip cowIdle = ExtractClip(CowRigFbx, $"{CowAnimDir}/Cow_Idle.anim", true, log);
            AnimationClip cowWalk = ExtractClip(CowWalkFbx, $"{CowAnimDir}/Cow_Walk.anim", true, log);
            AnimationClip cowEat  = ExtractClip(CowEatFbx,  $"{CowAnimDir}/Cow_Eat.anim",  true, log);
            AnimationClip sheepIdle = ExtractClip(SheepRigFbx,  $"{SheepAnimDir}/Sheep_Idle.anim", true, log);
            AnimationClip sheepWalk = ExtractClip(SheepWalkFbx, $"{SheepAnimDir}/Sheep_Walk.anim", true, log);

            var cowCtrl = BuildAnimalController(CowCtrlPath, cowIdle, cowWalk, cowEat, log);
            var sheepCtrl = BuildAnimalController(SheepCtrlPath, sheepIdle, sheepWalk, null, log);

            // Rebind PF_Meshy_Cow.prefab (create dedicated cow rigged toon material)
            Material cowMat = CreateOrUpdateCowMat(log);
            UpgradeAnimalPrefab(CowPrefabPath, CowRigFbx, cowCtrl, cowMat, targetMaxDim: 1.0f, log);

            // Rebind PF_Meshy_Sheep.prefab (keep existing Mat_Meshy_Sheep & SheepWoolShell!)
            UpgradeAnimalPrefab(SheepPrefabPath, SheepRigFbx, sheepCtrl, overrideMat: null, targetMaxDim: 1.0f, log);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Delete redundant duplicate motion FBXs (keep 03_Cow_Rigged.fbx & 04_Sheep_Rigged.fbx!)
            long freed = 0;
            string[] dups = { AnimalsDir + "/03_Cow_Idle.fbx", CowWalkFbx, CowEatFbx, AnimalsDir + "/04_Sheep_Idle.fbx", SheepWalkFbx };
            foreach (var d in dups)
            {
                if (!File.Exists(d)) continue;
                long sz = new FileInfo(d).Length;
                if (AssetDatabase.DeleteAsset(d))
                {
                    freed += sz;
                    log.AppendLine($"[DELETED_DUP] {d} (freed {sz / 1024} KB)");
                }
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            log.AppendLine($"[SUMMARY] Freed {freed / (1024f * 1024f):F2} MB of duplicate animal motion FBXs.");
            string reportPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Docs", "Design", "Stage1_3D_Previews", "stage1_animal_anim_report.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
            File.WriteAllText(reportPath, log.ToString(), Encoding.UTF8);
            Debug.Log(log.ToString());
        }

        private static void ConfigureAlbedo(string path, int maxSize)
        {
            var tImp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (tImp == null) return;
            tImp.sRGBTexture = true;
            tImp.mipmapEnabled = false;
            tImp.isReadable = false;
            tImp.wrapMode = TextureWrapMode.Clamp;
            tImp.maxTextureSize = maxSize;
            foreach (var plat in new[] { "WebGL", "Android", "iPhone" })
            {
                var ps = tImp.GetPlatformTextureSettings(plat);
                ps.overridden = true;
                ps.maxTextureSize = maxSize;
                ps.format = TextureImporterFormat.ASTC_6x6;
                ps.compressionQuality = 50;
                tImp.SetPlatformTextureSettings(ps);
            }
            tImp.SaveAndReimport();
        }

        private static void ConfigureGeneric(string path, bool loop)
        {
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) return;
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.importAnimation = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.animationCompression = ModelImporterAnimationCompression.Optimal;
            imp.isReadable = false;
            var defs = imp.defaultClipAnimations;
            if (defs != null && defs.Length > 0)
            {
                for (int i = 0; i < defs.Length; i++)
                {
                    defs[i].loopTime = loop;
                    defs[i].loopPose = loop;
                }
                imp.clipAnimations = defs;
            }
            imp.SaveAndReimport();
        }

        private static AnimationClip ExtractClip(string fbxPath, string outPath, bool loop, StringBuilder log)
        {
            AnimationClip src = null;
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (obj is AnimationClip c && !c.name.StartsWith("__preview__")) { src = c; break; }
            }
            if (src == null) { log.AppendLine($"[WARN] No clip in {fbxPath}"); return null; }

            var clone = UnityEngine.Object.Instantiate(src);
            clone.name = Path.GetFileNameWithoutExtension(outPath);

            int stripped = 0;
            foreach (var b in AnimationUtility.GetCurveBindings(clone))
            {
                if (b.propertyName.StartsWith("m_LocalScale") || b.propertyName.StartsWith("localScale"))
                {
                    AnimationUtility.SetEditorCurve(clone, b, null);
                    stripped++;
                }
            }
            var settings = AnimationUtility.GetAnimationClipSettings(clone);
            settings.loopTime = loop;
            settings.loopBlend = loop;
            settings.keepOriginalOrientation = true;
            settings.keepOriginalPositionY = true;
            AnimationUtility.SetAnimationClipSettings(clone, settings);

            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(outPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(clone, existing);
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(clone);
                log.AppendLine($"[ANIM_UPD] {outPath} (len={existing.length:F2}s, strippedScale={stripped})");
                return existing;
            }
            AssetDatabase.CreateAsset(clone, outPath);
            log.AppendLine($"[ANIM_NEW] {outPath} (len={clone.length:F2}s, strippedScale={stripped})");
            return clone;
        }

        private static AnimatorController BuildAnimalController(string path, AnimationClip idle, AnimationClip walk, AnimationClip eat, StringBuilder log)
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (ctrl == null) ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);

            var sm = ctrl.layers[0].stateMachine;
            foreach (var st in sm.states.ToArray()) sm.RemoveState(st.state);
            foreach (var tr in sm.anyStateTransitions.ToArray()) sm.RemoveAnyStateTransition(tr);
            foreach (var p in ctrl.parameters.ToArray()) ctrl.RemoveParameter(p);

            ctrl.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            if (eat != null) ctrl.AddParameter("IsEating", AnimatorControllerParameterType.Bool);

            var sIdle = sm.AddState("Idle", new Vector3(240, 0, 0)); sIdle.motion = idle;
            var sWalk = sm.AddState("Walk", new Vector3(480, 0, 0)); sWalk.motion = walk;
            sm.defaultState = sIdle;

            var tIW = sIdle.AddTransition(sWalk); tIW.hasExitTime = false; tIW.duration = 0.14f; tIW.AddCondition(AnimatorConditionMode.If, 0, "IsMoving");
            var tWI = sWalk.AddTransition(sIdle); tWI.hasExitTime = false; tWI.duration = 0.14f; tWI.AddCondition(AnimatorConditionMode.IfNot, 0, "IsMoving");

            if (eat != null)
            {
                var sEat = sm.AddState("Eat", new Vector3(240, 120, 0)); sEat.motion = eat;
                var tIE = sIdle.AddTransition(sEat); tIE.hasExitTime = false; tIE.duration = 0.18f; tIE.AddCondition(AnimatorConditionMode.If, 0, "IsEating"); tIE.AddCondition(AnimatorConditionMode.IfNot, 0, "IsMoving");
                var tEI = sEat.AddTransition(sIdle); tEI.hasExitTime = false; tEI.duration = 0.18f; tEI.AddCondition(AnimatorConditionMode.IfNot, 0, "IsEating");
                var tEW = sEat.AddTransition(sWalk); tEW.hasExitTime = false; tEW.duration = 0.12f; tEW.AddCondition(AnimatorConditionMode.If, 0, "IsMoving");
            }

            EditorUtility.SetDirty(ctrl);
            log.AppendLine($"[CTRL] Built {path} (Idle/Walk{(eat != null ? "/Eat" : "")})");
            return ctrl;
        }

        private static Material CreateOrUpdateCowMat(StringBuilder log)
        {
            const string matPath = "Assets/_Game/Art/Materials/Stage1/Mat_Meshy_Cow_Rigged.mat";
            Shader sh = Shader.Find("CozyMow/CozyLowPolyToon") ?? Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(sh) { name = "Mat_Meshy_Cow_Rigged" };
                AssetDatabase.CreateAsset(mat, matPath);
                mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(CowAlbedo);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_ShadowColor")) mat.SetColor("_ShadowColor", new Color(0.620f, 0.651f, 0.784f, 1f));
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            log.AppendLine($"[MAT] Ready {matPath} (512px ASTC 6x6)");
            return mat;
        }

        /// <summary>单独修复 PF_Meshy_Sheep.prefab：删除残留的静态 SheepBody、把材质 Mat_Meshy_Sheep 赋给 04_Sheep_Rigged 并对齐尺寸。</summary>
        public static void FixSheepPrefabOnly()
        {
            var log = new StringBuilder();
            log.AppendLine("=== FixSheepPrefabOnly ===");
            var sheepCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(SheepCtrlPath);
            var sheepMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/Stage1/Mat_Meshy_SheepBody.mat");
            if (sheepMat == null)
            {
                // Fallback: load by searching Sheep material
                foreach (var guid in AssetDatabase.FindAssets("t:Material Sheep"))
                {
                    var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                    if (m != null && m.name.Contains("Sheep") && !m.name.Contains("Wool") && !m.name.Contains("Helper"))
                    { sheepMat = m; break; }
                }
            }
            UpgradeAnimalPrefab(SheepPrefabPath, SheepRigFbx, sheepCtrl, sheepMat, targetMaxDim: 1.0f, log);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(log.ToString());
        }

        private static void UpgradeAnimalPrefab(string prefabPath, string rigFbxPath, RuntimeAnimatorController ctrl, Material overrideMat, float targetMaxDim, StringBuilder log)
        {
            if (!File.Exists(prefabPath)) { log.AppendLine($"[SKIP] Missing prefab {prefabPath}"); return; }
            var rigSrc = AssetDatabase.LoadAssetAtPath<GameObject>(rigFbxPath);
            if (rigSrc == null) { log.AppendLine($"[SKIP] Missing rig {rigFbxPath}"); return; }

            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            Transform oldBody = root.transform.Find("SheepBody");
            Transform oldModel = root.transform.Find("Model");

            // Measure existing visual size & grab existing material from SheepBody (or Model) before removing old static mesh
            Material keepMat = overrideMat;
            float targetSpan = targetMaxDim;
            int keepLayer = 9;
            Transform measureTarget = oldBody != null ? oldBody : oldModel;
            if (measureTarget != null)
            {
                var r0 = measureTarget.GetComponentInChildren<Renderer>(true);
                if (r0 != null)
                {
                    if (keepMat == null && r0.sharedMaterial != null) keepMat = r0.sharedMaterial;
                    keepLayer = r0.gameObject.layer;
                }
                var rends = measureTarget.GetComponentsInChildren<Renderer>(true);
                if (rends.Length > 0)
                {
                    Bounds ob = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) ob.Encapsulate(rends[i].bounds);
                    targetSpan = Mathf.Max(ob.size.x, Mathf.Max(ob.size.y, ob.size.z));
                }
            }
            // Destroy BOTH old static SheepBody and any previous Model to prevent duplicate overlapping meshes!
            if (oldBody != null) UnityEngine.Object.DestroyImmediate(oldBody.gameObject);
            if (oldModel != null) UnityEngine.Object.DestroyImmediate(oldModel.gameObject);

            var newModel = (GameObject)PrefabUtility.InstantiatePrefab(rigSrc);
            newModel.name = "Model";
            newModel.transform.SetParent(root.transform, false);
            newModel.transform.localPosition = Vector3.zero;
            newModel.transform.localRotation = rigSrc.transform.localRotation;
            newModel.transform.localScale = Vector3.one;

            foreach (var r in newModel.GetComponentsInChildren<Renderer>(true))
            {
                if (keepMat != null)
                {
                    var arr = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                    for (int i = 0; i < arr.Length; i++) arr[i] = keepMat;
                    r.sharedMaterials = arr;
                }
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = true;
                r.gameObject.layer = keepLayer;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = false;
            }

            // Normalize to match original prefab span & flush feet at y = 0
            var newRends = newModel.GetComponentsInChildren<Renderer>(true);
            if (newRends.Length > 0)
            {
                Bounds nb = newRends[0].bounds;
                for (int i = 1; i < newRends.Length; i++) nb.Encapsulate(newRends[i].bounds);
                float curSpan = Mathf.Max(nb.size.x, Mathf.Max(nb.size.y, nb.size.z));
                if (curSpan > 0.001f) newModel.transform.localScale = Vector3.one * (targetSpan / curSpan);

                Bounds nb2 = newRends[0].bounds;
                for (int i = 1; i < newRends.Length; i++) nb2.Encapsulate(newRends[i].bounds);
                newModel.transform.localPosition += new Vector3(-nb2.center.x, -nb2.min.y, -nb2.center.z);
            }

            var anim = newModel.GetComponent<Animator>();
            if (anim == null) anim = newModel.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // Keep SheepWoolShell intact under root (existing 50% shear scale works cleanly!)
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            log.AppendLine($"[PREFAB_UPD] {Path.GetFileName(prefabPath)} -> {Path.GetFileName(rigFbxPath)} (span={targetSpan:F2}m, ctrl={ctrl?.name})");
        }
    }
}
#endif
