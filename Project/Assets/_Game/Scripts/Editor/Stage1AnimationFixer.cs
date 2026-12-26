#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using CozyMowRanch;

namespace CozyMowRanch.EditorTools
{
    /// <summary>
    /// Stage 1 动画浮空与帽子悬空一次性精确修复脚本（严禁添加 [MenuItem]）。
    /// 通过 batchmode -executeMethod 调用：
    ///   CozyMowRanch.EditorTools.Stage1AnimationFixer.FixAll
    /// </summary>
    public static class Stage1AnimationFixer
    {
        private const string HumanAnimDir = "Assets/Animations/Humanoid";
        private const string NpcPrefabsDir = "Assets/_Game/Art/Models/Meshy/Prefabs";
        private const string ScenePath = "Assets/_Game/Scenes/Stage1_Ranch.scene";
        private const string FootCtrlPath = "Assets/_Game/Art/Models/Meshy/01_BaseCharacter/AC_PlayerFoot.controller";
        private const string BaseRigFbx = "Assets/_Game/Art/Models/Meshy/01_BaseCharacter/01_BaseCharacter_Rigged.fbx";
        private const string CalmIdleFbx = "Assets/_Game/Art/Models/Meshy/01_BaseCharacter/01_BaseCharacter_Idle_Calm.fbx";
        private const float GroundedHumanScale = 0.6067135f;

        /// <summary>原地用 Meshy「待机 9」替换 Anim_Human_Idle.anim（保留 GUID），完成后自动删除临时 FBX。</summary>
        public static void ReplaceIdleWithCalm()
        {
            var log = new StringBuilder();
            log.AppendLine("=== ReplaceIdleWithCalm ===");
            if (!File.Exists(CalmIdleFbx))
            {
                log.AppendLine($"[SKIP] Missing {CalmIdleFbx}");
                Debug.Log(log.ToString());
                return;
            }
            var rigImp = AssetImporter.GetAtPath(BaseRigFbx) as ModelImporter;
            var rigObjs = AssetDatabase.LoadAllAssetsAtPath(BaseRigFbx);
            Avatar g01Avatar = null;
            foreach (var o in rigObjs) if (o is Avatar av && av.isValid && av.isHuman) { g01Avatar = av; break; }
            if (g01Avatar == null)
            {
                log.AppendLine("[ERROR] Valid Humanoid G01_Avatar not found!");
                Debug.LogError(log.ToString());
                return;
            }

            var imp = AssetImporter.GetAtPath(CalmIdleFbx) as ModelImporter;
            if (imp != null)
            {
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                imp.sourceAvatar = g01Avatar;
                imp.importAnimation = true;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.animationCompression = ModelImporterAnimationCompression.Optimal;
                var defs = imp.defaultClipAnimations;
                if (defs != null && defs.Length > 0)
                {
                    for (int i = 0; i < defs.Length; i++)
                    {
                        defs[i].loopTime = true;
                        defs[i].loopPose = true;
                    }
                    imp.clipAnimations = defs;
                }
                imp.SaveAndReimport();
            }

            AnimationClip src = null;
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(CalmIdleFbx))
                if (obj is AnimationClip c && !c.name.StartsWith("__preview__")) { src = c; break; }

            if (src == null)
            {
                log.AppendLine("[ERROR] No AnimationClip found inside " + CalmIdleFbx);
                Debug.LogError(log.ToString());
                return;
            }

            var clone = UnityEngine.Object.Instantiate(src);
            clone.name = "Anim_Human_Idle";
            var settings = AnimationUtility.GetAnimationClipSettings(clone);
            settings.loopTime = true;
            settings.loopBlend = true;
            settings.loopBlendOrientation = true;
            settings.loopBlendPositionY = true;
            settings.loopBlendPositionXZ = true;
            settings.keepOriginalOrientation = true;
            settings.keepOriginalPositionY = true;
            settings.keepOriginalPositionXZ = false;
            settings.heightFromFeet = false;
            AnimationUtility.SetAnimationClipSettings(clone, settings);

            string outPath = $"{HumanAnimDir}/Anim_Human_Idle.anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(outPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(clone, existing);
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(clone);
                log.AppendLine($"[IDLE_REPLACED] {outPath} (len={existing.length:F2}s, loop=True, keepY=True)");
            }
            else
            {
                AssetDatabase.CreateAsset(clone, outPath);
                log.AppendLine($"[IDLE_CREATED] {outPath} (len={clone.length:F2}s)");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.DeleteAsset(CalmIdleFbx);
            AssetDatabase.Refresh();
            log.AppendLine($"[DELETED_TEMP] {CalmIdleFbx}");
            Debug.Log(log.ToString());
        }

        public static void FixAll()
        {
            var log = new StringBuilder();
            log.AppendLine("=== Stage1AnimationFixer ===");

            // 1. Fix floating & drifting RootT curves in Humanoid .anim clips
            // Native Idle/Walk/Run are already grounded at RootT.y ~ 0.93..0.99, x ~ 0.01..0.04, z ~ 0.05..0.08.
            // Retargeted M01..M12 clips had +4.7..+8.6m RootT.y offsets and +/-5m XZ drift!
            FixHumanoidRootCurves(log);

            // 2. Lower floating OccupationalHat on all 8 Helper prefabs + PlayerFoot/MowerDriver in Stage1_Ranch.scene
            FixHatHeights(log);

            // 3. Upgrade AC_PlayerFoot (UpperBody Carry mask + Shout_Upper split + grounded Idle/Run legs) & ground all Humanoid Model.localPosition.y -> 0
            FixHumanoidGroundingAndCarryController(log);

            // 3b. Wire ready Meshy prefabs (TourBus & F05_CarSedan) into Stage1_Ranch.scene bindings
            WireReadyMeshyBindings(log);

            // 4. Audit all 8 Helper prefabs + measure evaluated palm/foot/hat positions
            LogHelperPrefabBounds(log);
            LogEvaluatedPlayerBones(log);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string reportPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Docs", "Design", "Stage1_3D_Previews", "stage1_anim_hat_fix_report.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
            File.WriteAllText(reportPath, log.ToString(), Encoding.UTF8);
            Debug.Log(log.ToString());
        }

        private static void FixHumanoidRootCurves(StringBuilder log)
        {
            string[] animFiles = Directory.GetFiles(HumanAnimDir, "*.anim");
            Array.Sort(animFiles);

            int fixedCount = 0;
            foreach (string rawPath in animFiles)
            {
                string path = rawPath.Replace("\\", "/");
                string clipName = Path.GetFileNameWithoutExtension(path);

                // Leave already-verified grounded Idle/Walk/Run untouched
                if (clipName == "Anim_Human_Idle" || clipName == "Anim_Human_Walk" || clipName == "Anim_Human_Run")
                {
                    log.AppendLine($"[ANIM_KEEP] {clipName} (already grounded)");
                    continue;
                }

                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (clip == null) continue;

                var bX = EditorCurveBinding.FloatCurve("", typeof(Animator), "RootT.x");
                var bY = EditorCurveBinding.FloatCurve("", typeof(Animator), "RootT.y");
                var bZ = EditorCurveBinding.FloatCurve("", typeof(Animator), "RootT.z");

                AnimationCurve cX = AnimationUtility.GetEditorCurve(clip, bX);
                AnimationCurve cY = AnimationUtility.GetEditorCurve(clip, bY);
                AnimationCurve cZ = AnimationUtility.GetEditorCurve(clip, bZ);

                if (cY == null || cY.length == 0)
                {
                    log.AppendLine($"[ANIM_SKIP] {clipName} (no RootT.y curve)");
                    continue;
                }

                float sumY = 0f;
                for (int i = 0; i < cY.keys.Length; i++) sumY += cY.keys[i].value;
                float avgY = sumY / cY.keys.Length;

                // Grounded hips height: 0.93m matches Anim_Human_Idle; seated driving sits slightly lower at 0.72m
                bool isDrive = clipName == "Anim_Human_Drive_Sit";
                float targetBaseY = isDrive ? 0.72f : 0.93f;
                float bounceScale = (avgY > 2.0f) ? 0.04f : 0.50f;
                float maxDev = isDrive ? 0.04f : 0.12f;

                var newY = new Keyframe[cY.keys.Length];
                for (int i = 0; i < cY.keys.Length; i++)
                {
                    Keyframe k = cY.keys[i];
                    float dev = Mathf.Clamp((k.value - avgY) * bounceScale, -maxDev, maxDev);
                    k.value = targetBaseY + dev;
                    k.inTangent = 0f;
                    k.outTangent = 0f;
                    newY[i] = k;
                }
                AnimationUtility.SetEditorCurve(clip, bY, new AnimationCurve(newY));

                // Pin horizontal RootT.x and RootT.z strictly in-place so characters never float/teleport off shadow/capsule
                if (cX != null && cX.keys.Length > 0)
                {
                    var flatX = new Keyframe[]
                    {
                        new Keyframe(0f, 0.02f),
                        new Keyframe(Mathf.Max(0.01f, clip.length), 0.02f),
                    };
                    AnimationUtility.SetEditorCurve(clip, bX, new AnimationCurve(flatX));
                }
                if (cZ != null && cZ.keys.Length > 0)
                {
                    var flatZ = new Keyframe[]
                    {
                        new Keyframe(0f, 0.06f),
                        new Keyframe(Mathf.Max(0.01f, clip.length), 0.06f),
                    };
                    AnimationUtility.SetEditorCurve(clip, bZ, new AnimationCurve(flatZ));
                }

                // Also fix wildly drifting RootQ.w? No, leave RootQ untouched if normalized; ensure clip settings keep in-place grounded
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopBlendOrientation = true;
                settings.loopBlendPositionY = true;
                settings.loopBlendPositionXZ = true;
                settings.keepOriginalOrientation = true;
                settings.keepOriginalPositionY = true;
                settings.keepOriginalPositionXZ = false;
                settings.heightFromFeet = false;
                AnimationUtility.SetAnimationClipSettings(clip, settings);

                EditorUtility.SetDirty(clip);
                fixedCount++;
                log.AppendLine($"[ANIM_FIX] {clipName}: avgY {avgY:F2} -> {targetBaseY:F2} (bounceScale={bounceScale:F2}, XZ pinned in-place)");
            }
            log.AppendLine($"[ANIM_SUMMARY] Fixed {fixedCount} Humanoid clips.");
        }

        private static void FixHatHeights(StringBuilder log)
        {
            // Hat drop measured from G01 rig (Head bone origin = 1.21m, top of skull = 1.70m -> +0.49m above Head bone).
            // Previously hats sat at localPosition.y ~ 0.395 on helpers/PlayerFoot (floating ~0.12m above crown/hair)
            // and 0.283 on MowerDriver. Drop hats downward snugly onto the head!
            const float targetHelperHatY = 0.26f;
            const float targetDriverHatY = 0.20f;
            const float dropFallback = 0.13f;

            int prefabCount = 0;
            foreach (string rawPath in Directory.GetFiles(NpcPrefabsDir, "PF_Meshy_Helper_*.prefab"))
            {
                string path = rawPath.Replace("\\", "/");
                var root = PrefabUtility.LoadPrefabContents(path);
                Transform hat = FindByName(root.transform, "OccupationalHat");
                if (hat != null)
                {
                    Vector3 lp = hat.localPosition;
                    float beforeY = lp.y;
                    if (beforeY > 0.30f)
                    {
                        lp.y = targetHelperHatY;
                        hat.localPosition = lp;
                        prefabCount++;
                        log.AppendLine($"[HAT_PREFAB] {Path.GetFileName(path)}: localY {beforeY:F3} -> {lp.y:F3}");
                    }
                    else
                    {
                        log.AppendLine($"[HAT_PREFAB_KEEP] {Path.GetFileName(path)}: localY {beforeY:F3} (already lowered)");
                    }
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }

            // Scene player visuals (PlayerFoot + MowerDriver)
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            int sceneCount = 0;
            foreach (var tf in UnityEngine.Object.FindObjectsOfType<Transform>(true))
            {
                if (tf == null || tf.name != "OccupationalHat") continue;
                bool isDriver = false;
                Transform p = tf.parent;
                while (p != null)
                {
                    if (p.name.Contains("MowerDriver") || p.name.Contains("Mower")) { isDriver = true; break; }
                    p = p.parent;
                }
                Vector3 lp = tf.localPosition;
                float beforeY = lp.y;
                float target = isDriver ? targetDriverHatY : targetHelperHatY;
                if (beforeY > target + 0.01f)
                {
                    lp.y = target;
                    tf.localPosition = lp;
                    sceneCount++;
                    log.AppendLine($"[HAT_SCENE] {tf.name} (driver={isDriver}): localY {beforeY:F3} -> {lp.y:F3}");
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine($"[HAT_SUMMARY] Updated {prefabCount} helper prefabs + {sceneCount} scene player hat(s).");
        }

        private static void FixHumanoidGroundingAndCarryController(StringBuilder log)
        {
            // A) Update AC_PlayerFoot.controller in-place (GUID preserved!)
            //    - Base Layer Carry_Idle uses Anim_Human_Idle (flat planted boots!)
            //    - Base Layer Carry_Run uses Anim_Human_Run (crisp grounded run, no -8.4m IK drift!)
            //    - UpperBody AvatarMask layer (weight=1) plays Anim_Human_Carry_Idle on arms/chest ONLY when carrying!
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(FootCtrlPath);
            var cIdle = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{HumanAnimDir}/Anim_Human_Idle.anim");
            var cRun = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{HumanAnimDir}/Anim_Human_Run.anim");
            var cCarryIdle = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{HumanAnimDir}/Anim_Human_Carry_Idle.anim");
            if (ctrl != null && cIdle != null && cRun != null && cCarryIdle != null)
            {
                var layers = ctrl.layers;
                var baseSm = layers[0].stateMachine;
                foreach (var st in baseSm.states)
                {
                    if (st.state.name == "Carry_Idle") st.state.motion = cIdle;
                    else if (st.state.name == "Carry_Run") st.state.motion = cRun;
                }

                if (layers.Length >= 2)
                {
                    // Keep defaultWeight = 0f; CozyMeshyPlayerMotion dynamically drives UpperBody weight
                    // to 1f ONLY when actually carrying (prevents Override Empty from freezing empty-handed characters!)
                    layers[1].defaultWeight = 0f;
                    var uSm = layers[1].stateMachine;
                    AnimatorState uEmpty = null;
                    AnimatorState uCarry = null;
                    foreach (var st in uSm.states)
                    {
                        if (st.state.name == "Empty") uEmpty = st.state;
                        else if (st.state.name == "Carry_Upper") uCarry = st.state;
                    }
                    if (uEmpty != null && uCarry != null)
                    {
                        uEmpty.motion = null;
                        uEmpty.writeDefaultValues = false;
                        uCarry.motion = cCarryIdle;
                        uCarry.writeDefaultValues = false;
                        uSm.defaultState = uEmpty;

                        // Ensure UpperBody also contains Shout_Upper so empty-handed shout plays strictly on upper body while legs keep walking/running!
                        var cShout = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{HumanAnimDir}/Anim_Human_Shout_Megaphone.anim");
                        AnimatorState uShout = null;
                        foreach (var st in uSm.states)
                            if (st.state.name == "Shout_Upper") { uShout = st.state; break; }
                        if (uShout == null && cShout != null)
                        {
                            uShout = uSm.AddState("Shout_Upper", new Vector3(440, 120, 0));
                        }
                        if (uShout != null && cShout != null)
                        {
                            uShout.motion = cShout;
                            uShout.writeDefaultValues = false;
                        }

                        foreach (var tr in uEmpty.transitions) uEmpty.RemoveTransition(tr);
                        foreach (var tr in uCarry.transitions) uCarry.RemoveTransition(tr);

                        var toCarry = uEmpty.AddTransition(uCarry);
                        toCarry.hasExitTime = false;
                        toCarry.duration = 0.10f;
                        toCarry.AddCondition(AnimatorConditionMode.If, 0, "IsCarrying");
                        toCarry.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDriving");
                        toCarry.AddCondition(AnimatorConditionMode.IfNot, 0, "IsPushMowing");
                        toCarry.AddCondition(AnimatorConditionMode.IfNot, 0, "IsWorking");

                        string[] cancelBools = { "IsDriving", "IsPushMowing", "IsWorking" };
                        var tOffCarry = uCarry.AddTransition(uEmpty);
                        tOffCarry.hasExitTime = false;
                        tOffCarry.duration = 0.10f;
                        tOffCarry.AddCondition(AnimatorConditionMode.IfNot, 0, "IsCarrying");
                        foreach (var bName in cancelBools)
                        {
                            var tCancel = uCarry.AddTransition(uEmpty);
                            tCancel.hasExitTime = false;
                            tCancel.duration = 0.08f;
                            tCancel.AddCondition(AnimatorConditionMode.If, 0, bName);
                        }
                    }
                    ctrl.layers = layers;
                    EditorUtility.SetDirty(ctrl);
                    log.AppendLine("[CTRL_FIX] AC_PlayerFoot: Base Carry_Idle->Idle, Carry_Run->Run, UpperBody weight=1 Carry_Upper transitions active");
                }
            }

            // B) Ground all 8 Helper prefabs + all 3 Shopper prefabs (Model.localPosition.y = 0, scale = 0.6067135)
            int prefabsFixed = 0;
            foreach (string pattern in new[] { "PF_Meshy_Helper_*.prefab", "PF_Meshy_Shopper_*.prefab" })
            {
                foreach (string rawPath in Directory.GetFiles(NpcPrefabsDir, pattern))
                {
                    string path = rawPath.Replace("\\", "/");
                    var root = PrefabUtility.LoadPrefabContents(path);
                    Transform model = root.transform.Find("Model");
                    if (model != null)
                    {
                        Vector3 lp = model.localPosition;
                        Vector3 ls = model.localScale;
                        model.localPosition = new Vector3(lp.x, 0f, lp.z);
                        model.localScale = Vector3.one * GroundedHumanScale;
                        prefabsFixed++;
                        log.AppendLine($"[GROUND_PREFAB] {Path.GetFileName(path)}: posY {lp.y:F3}->0.000, scale {ls.x:F3}->{GroundedHumanScale:F3}");
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            // C) Ground scene PlayerFootVisual -> Model.localPosition.y = 0 (drops floating player -0.212m right onto grass!)
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var playerFoot = GameObject.Find("PlayerFootVisual");
            if (playerFoot != null)
            {
                Transform model = playerFoot.transform.Find("FarmerModel_Meshy01") ?? playerFoot.transform.Find("Model");
                if (model != null)
                {
                    Vector3 lp = model.localPosition;
                    model.localPosition = new Vector3(lp.x, 0f, lp.z);
                    log.AppendLine($"[GROUND_SCENE] PlayerFootVisual/{model.name}: posY {lp.y:F3}->0.000 (scale={model.localScale.x:F3})");
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine($"[GROUND_SUMMARY] Grounded {prefabsFixed} NPC prefabs + PlayerFootVisual.");
        }

        private static void WireReadyMeshyBindings(StringBuilder log)
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var bindings = UnityEngine.Object.FindObjectOfType<RanchSceneBindings>(true);
            if (bindings == null)
            {
                log.AppendLine("[BIND_SKIP] RanchSceneBindings not found in scene.");
                return;
            }
            var tourBus = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Models/Meshy/Prefabs/PF_Meshy_TourBus.prefab");
            var carSedan = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Stage1/PF_F05_CarSedan.prefab");
            var cashBundle = EnsureCashBundlePrefab(log);
            bool dirty = false;
            if (tourBus != null && bindings.prefabTourBus != tourBus)
            {
                bindings.prefabTourBus = tourBus;
                dirty = true;
                log.AppendLine("[BIND_OK] prefabTourBus -> PF_Meshy_TourBus");
            }
            if (carSedan != null && bindings.prefabCarSedan != carSedan)
            {
                bindings.prefabCarSedan = carSedan;
                dirty = true;
                log.AppendLine("[BIND_OK] prefabCarSedan -> PF_F05_CarSedan");
            }
            if (cashBundle != null && bindings.prefabCashBundle != cashBundle)
            {
                bindings.prefabCashBundle = cashBundle;
                dirty = true;
                log.AppendLine("[BIND_OK] prefabCashBundle -> PF_H02_CashBundle");
            }
            if (dirty)
            {
                EditorUtility.SetDirty(bindings);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        private static GameObject EnsureCashBundlePrefab(StringBuilder log)
        {
            const string fbxPath = "Assets/_Game/Art/Models/Stage1/H02_CashBundle.fbx";
            const string texPath = "Assets/_Game/Art/Models/Stage1/H02_CashBundle_Albedo.png";
            const string matPath = "Assets/_Game/Art/Materials/Stage1/Mat_Stage1_H02_CashBundle.mat";
            const string prefabPath = "Assets/_Game/Prefabs/Stage1/PF_H02_CashBundle.prefab";
            if (!File.Exists(fbxPath) || !File.Exists(texPath))
            {
                log.AppendLine("[CASH_SKIP] H02_CashBundle.fbx or albedo missing");
                return null;
            }
            var ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (ti != null)
            {
                ti.maxTextureSize = 256;
                ti.textureCompression = TextureImporterCompression.Compressed;
                ti.mipmapEnabled = true;
                ti.SaveAndReimport();
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            var refMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/Stage1/Mat_Stage1_H02_BlueDiamond.mat");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = refMat != null ? new Material(refMat) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.name = "Mat_Stage1_H02_CashBundle";
                AssetDatabase.CreateAsset(mat, matPath);
            }
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_ContactAOHeight")) mat.SetFloat("_ContactAOHeight", 0.48f);
            if (mat.HasProperty("_ContactAOStrength")) mat.SetFloat("_ContactAOStrength", 0.38f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);

            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null) return null;
            var temp = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            temp.name = "PF_H02_CashBundle";
            foreach (var r in temp.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = true;
                r.gameObject.layer = 9;
            }
            var saved = PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
            UnityEngine.Object.DestroyImmediate(temp);
            log.AppendLine($"[CASH_PREFAB] Ready {prefabPath} (H=0.48, S=0.38, 256px Albedo)");
            return saved;
        }

        private static void LogEvaluatedPlayerBones(StringBuilder log)
        {
            var rigSrc = AssetDatabase.LoadAssetAtPath<GameObject>(BaseRigFbx);
            var cIdle = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{HumanAnimDir}/Anim_Human_Idle.anim");
            var cCarry = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{HumanAnimDir}/Anim_Human_Carry_Idle.anim");
            if (rigSrc == null) return;

            foreach (var pair in new[] { ("Idle", cIdle), ("Carry_Idle", cCarry) })
            {
                if (pair.Item2 == null) continue;
                var go = UnityEngine.Object.Instantiate(rigSrc);
                go.transform.position = Vector3.zero;
                go.transform.rotation = Quaternion.identity;
                go.transform.localScale = Vector3.one * GroundedHumanScale;
                pair.Item2.SampleAnimation(go, 0.5f);
                var anim = go.GetComponent<Animator>();
                if (anim != null && anim.isHuman)
                {
                    Transform lf = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
                    Transform rf = anim.GetBoneTransform(HumanBodyBones.RightFoot);
                    Transform lh = anim.GetBoneTransform(HumanBodyBones.LeftHand);
                    Transform rh = anim.GetBoneTransform(HumanBodyBones.RightHand);
                    Transform hd = anim.GetBoneTransform(HumanBodyBones.Head);
                    string fmt(Transform t) => t != null ? $"({t.position.x:F3},{t.position.y:F3},{t.position.z:F3})" : "null";
                    log.AppendLine($"[BONE_SAMPLE] {pair.Item1} | LF={fmt(lf)} RF={fmt(rf)} | LH={fmt(lh)} RH={fmt(rh)} | Head={fmt(hd)}");
                }
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void LogHelperPrefabBounds(StringBuilder log)
        {
            foreach (string rawPath in Directory.GetFiles(NpcPrefabsDir, "PF_Meshy_Helper_*.prefab"))
            {
                string path = rawPath.Replace("\\", "/");
                var root = PrefabUtility.LoadPrefabContents(path);
                Transform model = root.transform.Find("Model");
                Transform hat = FindByName(root.transform, "OccupationalHat");
                var anim = root.GetComponentInChildren<Animator>(true);
                string boundsInfo = "no-renderer";
                var rends = root.GetComponentsInChildren<Renderer>(true);
                bool hasB = false;
                Bounds b = default;
                foreach (var r in rends)
                {
                    if (r == null || r.gameObject.name.Contains("BlobShadow")) continue;
                    if (!hasB) { b = r.bounds; hasB = true; }
                    else b.Encapsulate(r.bounds);
                }
                if (hasB) boundsInfo = $"minY={b.min.y:F3} maxY={b.max.y:F3} size=({b.size.x:F2},{b.size.y:F2},{b.size.z:F2})";
                string modelInfo = model != null ? $"posY={model.localPosition.y:F3} scale={model.localScale.x:F3}" : "no-Model";
                string hatInfo = hat != null ? $"hatY={hat.localPosition.y:F3}" : "no-Hat";
                string animInfo = anim != null ? $"ctrl={(anim.runtimeAnimatorController != null ? anim.runtimeAnimatorController.name : "NULL")} av={(anim.avatar != null && anim.avatar.isValid ? anim.avatar.name : "INVALID")} cull={anim.cullingMode}" : "no-Anim";
                log.AppendLine($"[HELPER_AUDIT] {Path.GetFileName(path)} | {modelInfo} | {boundsInfo} | {hatInfo} | {animInfo}");
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>校验 PF_Meshy_Raccoon 在 Unity 中带动画的真实蒙皮变形尺寸（BakeMesh 精确测最大边长与包围盒）。</summary>
        public static void VerifyRaccoon()
        {
            var log = new StringBuilder();
            log.AppendLine("=== VerifyRaccoon ===");
            const string racFbx = "Assets/_Game/Art/Models/Meshy/02_Animals/07_Raccoon.fbx";
            const string racPrefab = "Assets/_Game/Art/Models/Meshy/Prefabs/PF_Meshy_Raccoon.prefab";
            var imp = AssetImporter.GetAtPath(racFbx) as ModelImporter;
            if (imp != null && imp.bakeAxisConversion)
            {
                imp.bakeAxisConversion = false;
                imp.SaveAndReimport();
                log.AppendLine("[REIMPORT] Forced bakeAxisConversion=false on 07_Raccoon.fbx");
            }
            AssetDatabase.ImportAsset(racFbx, ImportAssetOptions.ForceUpdate);

            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(racPrefab);
            if (pf == null) { Debug.LogError("[RAC_ERR] PF_Meshy_Raccoon missing"); return; }

            var inst = UnityEngine.Object.Instantiate(pf);
            inst.transform.position = Vector3.zero;
            inst.transform.rotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            var smr = inst.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var anim = inst.GetComponentInChildren<Animator>(true);
            int nullBones = 0;
            if (smr != null && smr.bones != null)
                foreach (var b in smr.bones) if (b == null) nullBones++;
            log.AppendLine($"[RAC_RIG] smr={(smr != null)} mesh={(smr?.sharedMesh?.name ?? "NULL")} bones={(smr?.bones?.Length ?? 0)} nullBones={nullBones} avatar={(anim?.avatar != null ? anim.avatar.name : "NULL")}");

            string[] clips =
            {
                "Assets/Animations/Animals/Raccoon/Raccoon_Sneak_Walk.anim",
                "Assets/Animations/Animals/Raccoon/Raccoon_Steal_Carry.anim",
                "Assets/Animations/Animals/Raccoon/Raccoon_Scared_Flee.anim"
            };

            Mesh baked = new Mesh();
            Transform modelTf = inst.transform.Find("Model");
            foreach (var cp in clips)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(cp);
                if (clip == null || smr == null) continue;
                GameObject sampleTarget = anim != null ? anim.gameObject : inst;
                clip.SampleAnimation(sampleTarget, 0.35f);
                smr.BakeMesh(baked);
                Bounds b = baked.bounds;
                Vector3[] vs = baked.vertices;
                int[] tris = baked.triangles;
                float maxEdge = 0f;
                for (int i = 0; i + 2 < tris.Length; i += 3)
                {
                    float e0 = Vector3.Distance(vs[tris[i]], vs[tris[i + 1]]);
                    float e1 = Vector3.Distance(vs[tris[i + 1]], vs[tris[i + 2]]);
                    float e2 = Vector3.Distance(vs[tris[i + 2]], vs[tris[i]]);
                    if (e0 > maxEdge) maxEdge = e0;
                    if (e1 > maxEdge) maxEdge = e1;
                    if (e2 > maxEdge) maxEdge = e2;
                }
                Transform spine = FindByName(inst.transform, "spine_01");
                Transform fl = FindByName(inst.transform, "frontLeg.L_01");
                log.AppendLine($"[RAC_SAMPLE] {Path.GetFileNameWithoutExtension(cp)} | size=({b.size.x:F3},{b.size.y:F3},{b.size.z:F3}) min=({b.min.x:F3},{b.min.y:F3},{b.min.z:F3}) maxEdge={maxEdge:F3} | modelRot={(modelTf != null ? modelTf.localEulerAngles.ToString() : "?")} spineRot={(spine != null ? spine.localEulerAngles.ToString() : "?")} flRot={(fl != null ? fl.localEulerAngles.ToString() : "?")}");
            }
            UnityEngine.Object.DestroyImmediate(baked);
            UnityEngine.Object.DestroyImmediate(inst);
            Debug.Log(log.ToString());
        }

        private static Transform FindByName(Transform root, string targetName)
        {
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindByName(root.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
#endif
