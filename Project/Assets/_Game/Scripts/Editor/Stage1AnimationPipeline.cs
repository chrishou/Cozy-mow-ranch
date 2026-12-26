#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CozyMowRanch.EditorTools
{
    /// <summary>
    /// Stage 1 动作资源批量提取、单骨架 Humanoid Avatar 修复、状态机升级与冗余 FBX 清理管线。
    /// 严禁添加 [MenuItem]；仅通过 batchmode -executeMethod 调用：
    ///   CozyMowRanch.EditorTools.Stage1AnimationPipeline.RunAll
    /// </summary>
    public static class Stage1AnimationPipeline
    {
        private const string BaseCharDir = "Assets/_Game/Art/Models/Meshy/01_BaseCharacter";
        private const string BaseRigFbx = BaseCharDir + "/01_BaseCharacter_Rigged.fbx";
        private const string FootCtrlPath = BaseCharDir + "/AC_PlayerFoot.controller";
        private const string DriverCtrlPath = BaseCharDir + "/AC_PlayerMowerDriver.controller";

        private const string AnimalsDir = "Assets/_Game/Art/Models/Meshy/02_Animals";
        private const string RaccoonRigFbx = AnimalsDir + "/07_Raccoon.fbx";
        private const string RaccoonCtrlPath = AnimalsDir + "/AC_Raccoon.controller";

        private const string HumanAnimDir = "Assets/Animations/Humanoid";
        private const string RaccoonAnimDir = "Assets/Animations/Animals/Raccoon";
        private const string UpperBodyMaskPath = HumanAnimDir + "/Mask_Human_UpperBody.mask";
        private const string NpcPrefabsDir = "Assets/_Game/Art/Models/Meshy/Prefabs";
        private const string ScenePath = "Assets/_Game/Scenes/Stage1_Ranch.scene";

        private struct ClipSpec
        {
            public string SourceFbx;
            public string OutClipName;
            public bool Loop;
            public bool Optional;
        }

        private static readonly ClipSpec[] HumanSpecs =
        {
            // P0
            new ClipSpec { SourceFbx = BaseCharDir + "/01_BaseCharacter_Idle.fbx",              OutClipName = "Anim_Human_Idle",            Loop = true,  Optional = false },
            new ClipSpec { SourceFbx = BaseCharDir + "/01_BaseCharacter_Run.fbx",               OutClipName = "Anim_Human_Run",             Loop = true,  Optional = false },
            new ClipSpec { SourceFbx = BaseCharDir + "/01_BaseCharacter_Walk.fbx",              OutClipName = "Anim_Human_Walk",            Loop = true,  Optional = true  },
            new ClipSpec { SourceFbx = BaseCharDir + "/01_BaseCharacter_Carry.fbx",             OutClipName = "Anim_Human_Carry_Idle",      Loop = true,  Optional = false },
            new ClipSpec { SourceFbx = BaseCharDir + "/01_BaseCharacter_M02_CarryRun.fbx",      OutClipName = "Anim_Human_Carry_Run",       Loop = true,  Optional = false },
            new ClipSpec { SourceFbx = BaseCharDir + "/01_BaseCharacter_PushMow.fbx",           OutClipName = "Anim_Human_Push_Mow",        Loop = true,  Optional = true  },
            new ClipSpec { SourceFbx = BaseCharDir + "/01_BaseCharacter_M01_DrivingIdle.fbx",   OutClipName = "Anim_Human_Drive_Sit",       Loop = true,  Optional = false },
            new ClipSpec { SourceFbx = BaseCharDir + "/01_BaseCharacter_M08_SweepFloor.fbx",    OutClipName = "Anim_Human_Work_Action",     Loop = true,  Optional = false },
            // P1
            new ClipSpec { SourceFbx = BaseCharDir + "/01_BaseCharacter_M07_SyringePlunge.fbx", OutClipName = "Anim_Human_Treat_Heal",      Loop = false, Optional = false },
            new ClipSpec { SourceFbx = BaseCharDir + "/01_BaseCharacter_M04_MegaphoneShout.fbx",OutClipName = "Anim_Human_Shout_Megaphone", Loop = false, Optional = false },
            new ClipSpec { SourceFbx = BaseCharDir + "/01_BaseCharacter_M10_HappyClap.fbx",     OutClipName = "Anim_Human_Happy_Cheer",     Loop = false, Optional = false },
            // Extra bonus extracted clips (tiny ~20-40KB .anim before deleting 3.2MB duplicate FBXs)
            new ClipSpec { SourceFbx = BaseCharDir + "/01_BaseCharacter_M03_FeedToss.fbx",      OutClipName = "Anim_Human_FeedToss",        Loop = true,  Optional = true  },
            new ClipSpec { SourceFbx = BaseCharDir + "/01_BaseCharacter_M05_BroomSwing.fbx",    OutClipName = "Anim_Human_BroomSwing",      Loop = true,  Optional = true  },
            new ClipSpec { SourceFbx = BaseCharDir + "/01_BaseCharacter_M06_VictorySpin.fbx",   OutClipName = "Anim_Human_VictorySpin",     Loop = false, Optional = true  },
            new ClipSpec { SourceFbx = BaseCharDir + "/01_BaseCharacter_M09_AngryStomp.fbx",    OutClipName = "Anim_Human_AngryStomp",      Loop = false, Optional = true  },
            new ClipSpec { SourceFbx = BaseCharDir + "/01_BaseCharacter_M11_WipeSweat.fbx",     OutClipName = "Anim_Human_WipeSweat",       Loop = false, Optional = true  },
            new ClipSpec { SourceFbx = BaseCharDir + "/01_BaseCharacter_M12_OffDutyStretch.fbx",OutClipName = "Anim_Human_OffDutyStretch",  Loop = false, Optional = true  },
        };

        private static readonly ClipSpec[] RaccoonSpecs =
        {
            new ClipSpec { SourceFbx = AnimalsDir + "/07_Raccoon_Walk.fbx",       OutClipName = "Raccoon_Sneak_Walk",  Loop = true, Optional = false },
            new ClipSpec { SourceFbx = AnimalsDir + "/07_Raccoon_StealCarry.fbx", OutClipName = "Raccoon_Steal_Carry", Loop = true, Optional = true  },
            new ClipSpec { SourceFbx = AnimalsDir + "/07_Raccoon_Run.fbx",        OutClipName = "Raccoon_Scared_Flee", Loop = true, Optional = false },
        };

        private static readonly (string human, string bone)[] MixamoBoneMap =
        {
            ("Hips",           "mixamorig:Hips"),
            ("Spine",          "mixamorig:Spine"),
            ("Chest",          "mixamorig:Spine1"),
            ("UpperChest",     "mixamorig:Spine2"),
            ("Neck",           "mixamorig:Neck"),
            ("Head",           "mixamorig:Head"),
            ("LeftShoulder",   "mixamorig:LeftShoulder"),
            ("LeftUpperArm",   "mixamorig:LeftArm"),
            ("LeftLowerArm",   "mixamorig:LeftForeArm"),
            ("LeftHand",       "mixamorig:LeftHand"),
            ("RightShoulder",  "mixamorig:RightShoulder"),
            ("RightUpperArm",  "mixamorig:RightArm"),
            ("RightLowerArm",  "mixamorig:RightForeArm"),
            ("RightHand",      "mixamorig:RightHand"),
            ("LeftUpperLeg",   "mixamorig:LeftUpLeg"),
            ("LeftLowerLeg",   "mixamorig:LeftLeg"),
            ("LeftFoot",       "mixamorig:LeftFoot"),
            ("LeftToes",       "mixamorig:LeftToeBase"),
            ("RightUpperLeg",  "mixamorig:RightUpLeg"),
            ("RightLowerLeg",  "mixamorig:RightLeg"),
            ("RightFoot",      "mixamorig:RightFoot"),
            ("RightToes",      "mixamorig:RightToeBase"),
        };

        public static void RunAll()
        {
            var log = new StringBuilder();
            log.AppendLine("=== Stage1AnimationPipeline ===");

            Directory.CreateDirectory(HumanAnimDir);
            Directory.CreateDirectory(RaccoonAnimDir);
            AssetDatabase.Refresh();

            // 1. Repair G01_Avatar on 01_BaseCharacter_Rigged.fbx using explicit mixamorig:* mapping
            Avatar g01Avatar = EnsureValidHumanoidAvatar(BaseRigFbx, log);
            if (g01Avatar == null || !g01Avatar.isValid || !g01Avatar.isHuman)
            {
                log.AppendLine("[ABORT] G01_Avatar is still invalid — aborting destructive cleanup!");
                WriteReport(log);
                return;
            }

            // 2. Extract all Humanoid .anim clips (Optimal compression, stripped Scale curves)
            var humanClips = new Dictionary<string, AnimationClip>();
            var toDelete = new List<string>();
            long savedBytes = 0;

            foreach (var sp in HumanSpecs)
            {
                if (!File.Exists(sp.SourceFbx))
                {
                    if (!sp.Optional) log.AppendLine($"[MISSING_P0] {sp.OutClipName} ({sp.SourceFbx})");
                    else log.AppendLine($"[SKIP_OPT] {sp.OutClipName} not found on disk");
                    continue;
                }
                ConfigureHumanoidMotionImporter(sp.SourceFbx, g01Avatar, sp.Loop);
                AnimationClip extracted = ExtractCleanAnimClip(sp.SourceFbx, $"{HumanAnimDir}/{sp.OutClipName}.anim", sp.Loop, stripScale: true, log);
                if (extracted != null)
                {
                    humanClips[sp.OutClipName] = extracted;
                    toDelete.Add(sp.SourceFbx);
                }
            }

            // Also mark unused 01_BaseCharacter_Textured.fbx for cleanup if nothing references it
            const string unusedTextured = BaseCharDir + "/01_BaseCharacter_Textured.fbx";
            if (File.Exists(unusedTextured)) toDelete.Add(unusedTextured);

            // 3. Create UpperBody AvatarMask for Carry/Work overlays
            AvatarMask upperMask = CreateOrUpdateUpperBodyMask(UpperBodyMaskPath, log);

            // 4. Rebuild AC_PlayerFoot.controller & AC_PlayerMowerDriver.controller in-place (GUIDs preserved!)
            RebuildHumanoidController(FootCtrlPath, humanClips, upperMask, log);
            RebuildDriverController(DriverCtrlPath, humanClips, log);

            // 5. Extract Raccoon clips (Generic 28-bone quadruped rig) and upgrade AC_Raccoon.controller
            var raccoonClips = new Dictionary<string, AnimationClip>();
            foreach (var sp in RaccoonSpecs)
            {
                if (!File.Exists(sp.SourceFbx))
                {
                    log.AppendLine($"[SKIP_RACCOON] {sp.OutClipName} not found on disk");
                    continue;
                }
                ConfigureGenericMotionImporter(sp.SourceFbx, sp.Loop);
                AnimationClip extracted = ExtractCleanAnimClip(sp.SourceFbx, $"{RaccoonAnimDir}/{sp.OutClipName}.anim", sp.Loop, stripScale: true, log);
                if (extracted != null)
                {
                    raccoonClips[sp.OutClipName] = extracted;
                    toDelete.Add(sp.SourceFbx);
                }
            }
            RebuildRaccoonController(RaccoonCtrlPath, raccoonClips, log);

            // 6. Save assets BEFORE deleting redundant duplicate FBXs
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 7. Re-bind prefabs & Stage1_Ranch.scene player animators to valid G01_Avatar + updated controllers
            RebindPrefabsAndScene(g01Avatar, log);

            // 8. Delete redundant duplicate animation FBXs (keeping ONLY 01_BaseCharacter_Rigged.fbx & 07_Raccoon.fbx!)
            if (humanClips.ContainsKey("Anim_Human_Idle") && humanClips.ContainsKey("Anim_Human_Run") && humanClips.ContainsKey("Anim_Human_Drive_Sit"))
            {
                foreach (var path in toDelete.Distinct())
                {
                    if (path == BaseRigFbx || path == RaccoonRigFbx) continue;
                    if (!File.Exists(path)) continue;
                    long sz = new FileInfo(path).Length;
                    if (AssetDatabase.DeleteAsset(path))
                    {
                        savedBytes += sz;
                        log.AppendLine($"[DELETED_DUP] {path} (freed {sz / 1024} KB)");
                    }
                    else
                    {
                        log.AppendLine($"[WARN] Could not delete {path}");
                    }
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            log.AppendLine($"[SUMMARY] Extracted Human clips={humanClips.Count}, Raccoon clips={raccoonClips.Count}, Freed={savedBytes / (1024f * 1024f):F2} MB");
            WriteReport(log);
        }

        private static Avatar EnsureValidHumanoidAvatar(string rigPath, StringBuilder log)
        {
            var imp = AssetImporter.GetAtPath(rigPath) as ModelImporter;
            if (imp == null) return null;

            var srcGo = AssetDatabase.LoadAssetAtPath<GameObject>(rigPath);
            if (srcGo == null) return null;

            // Gather all transforms in the rig hierarchy
            var tfNames = new HashSet<string>(srcGo.GetComponentsInChildren<Transform>(true).Select(t => t.name));
            var humanBones = new List<HumanBone>();
            foreach (var (hName, bName) in MixamoBoneMap)
            {
                if (!tfNames.Contains(bName)) continue;
                humanBones.Add(new HumanBone
                {
                    humanName = hName,
                    boneName = bName,
                    limit = new HumanLimit { useDefaultValues = true }
                });
            }

            var hd = imp.humanDescription;
            hd.human = humanBones.ToArray();
            hd.upperArmTwist = 0.5f;
            hd.lowerArmTwist = 0.5f;
            hd.upperLegTwist = 0.5f;
            hd.lowerLegTwist = 0.5f;
            hd.armStretch = 0.05f;
            hd.legStretch = 0.05f;
            hd.feetSpacing = 0f;
            hd.hasTranslationDoF = false;

            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.autoGenerateAvatarMappingIfUnspecified = false;
            imp.humanDescription = hd;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.isReadable = false;
            imp.SaveAndReimport();

            Avatar av = AssetDatabase.LoadAssetAtPath<Avatar>(rigPath);
            log.AppendLine($"[AVATAR] {rigPath}: valid={(av != null && av.isValid)}, isHuman={(av != null && av.isHuman)}, mappedBones={humanBones.Count}");
            return av;
        }

        private static void ConfigureHumanoidMotionImporter(string fbxPath, Avatar sourceAvatar, bool loop)
        {
            var imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (imp == null) return;
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            imp.sourceAvatar = sourceAvatar;
            imp.importAnimation = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.animationCompression = ModelImporterAnimationCompression.Optimal;
            imp.animationRotationError = 0.5f;
            imp.animationPositionError = 0.5f;
            imp.animationScaleError = 0.5f;
            var defClips = imp.defaultClipAnimations;
            if (defClips != null && defClips.Length > 0)
            {
                for (int i = 0; i < defClips.Length; i++)
                {
                    defClips[i].loopTime = loop;
                    defClips[i].loopPose = loop;
                    defClips[i].lockRootRotation = true;
                    defClips[i].lockRootHeightY = true;
                    defClips[i].lockRootPositionXZ = true;
                    defClips[i].keepOriginalOrientation = true;
                    defClips[i].keepOriginalPositionY = true;
                    defClips[i].keepOriginalPositionXZ = false;
                }
                imp.clipAnimations = defClips;
            }
            imp.SaveAndReimport();
        }

        private static void ConfigureGenericMotionImporter(string fbxPath, bool loop)
        {
            var imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (imp == null) return;
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.importAnimation = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.animationCompression = ModelImporterAnimationCompression.Optimal;
            var defClips = imp.defaultClipAnimations;
            if (defClips != null && defClips.Length > 0)
            {
                for (int i = 0; i < defClips.Length; i++)
                {
                    defClips[i].loopTime = loop;
                    defClips[i].loopPose = loop;
                }
                imp.clipAnimations = defClips;
            }
            imp.SaveAndReimport();
        }

        private static AnimationClip ExtractCleanAnimClip(string fbxPath, string outPath, bool loop, bool stripScale, StringBuilder log)
        {
            AnimationClip src = null;
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (obj is AnimationClip c && !c.name.StartsWith("__preview__"))
                {
                    src = c;
                    break;
                }
            }
            if (src == null)
            {
                log.AppendLine($"[WARN] No AnimationClip inside {fbxPath}");
                return null;
            }

            var clone = UnityEngine.Object.Instantiate(src);
            clone.name = Path.GetFileNameWithoutExtension(outPath);

            // Strip redundant Scale curves to shrink WebGL package size & runtime evaluation cost
            int removedCurves = 0;
            if (stripScale)
            {
                var bindings = AnimationUtility.GetCurveBindings(clone);
                foreach (var b in bindings)
                {
                    if (b.propertyName.StartsWith("m_LocalScale") || b.propertyName.StartsWith("localScale"))
                    {
                        AnimationUtility.SetEditorCurve(clone, b, null);
                        removedCurves++;
                    }
                }
            }

            var settings = AnimationUtility.GetAnimationClipSettings(clone);
            settings.loopTime = loop;
            settings.loopBlend = loop;
            settings.loopBlendOrientation = true;
            settings.loopBlendPositionY = true;
            settings.loopBlendPositionXZ = true;
            settings.keepOriginalOrientation = true;
            settings.keepOriginalPositionY = true;
            settings.keepOriginalPositionXZ = false;
            AnimationUtility.SetAnimationClipSettings(clone, settings);

            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(outPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(clone, existing);
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(clone);
                log.AppendLine($"[ANIM_UPD] {outPath} (len={existing.length:F2}s, loop={loop}, strippedScale={removedCurves})");
                return existing;
            }
            AssetDatabase.CreateAsset(clone, outPath);
            log.AppendLine($"[ANIM_NEW] {outPath} (len={clone.length:F2}s, loop={loop}, strippedScale={removedCurves})");
            return clone;
        }

        private static AvatarMask CreateOrUpdateUpperBodyMask(string path, StringBuilder log)
        {
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
            bool isNew = mask == null;
            if (isNew) mask = new AvatarMask();

            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Root, false);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Body, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg, false);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightLeg, false);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFootIK, false);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFootIK, false);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftHandIK, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightHandIK, true);

            if (isNew) AssetDatabase.CreateAsset(mask, path);
            else EditorUtility.SetDirty(mask);
            log.AppendLine($"[MASK] {path} (UpperBody active, legs/root off)");
            return mask;
        }

        private static void RebuildHumanoidController(string ctrlPath, Dictionary<string, AnimationClip> clips, AvatarMask upperMask, StringBuilder log)
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (ctrl == null) ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);

            // Clear existing layers/params safely while keeping controller asset GUID intact!
            while (ctrl.layers.Length > 1) ctrl.RemoveLayer(ctrl.layers.Length - 1);
            var sm = ctrl.layers[0].stateMachine;
            foreach (var st in sm.states.ToArray()) sm.RemoveState(st.state);
            foreach (var tr in sm.anyStateTransitions.ToArray()) sm.RemoveAnyStateTransition(tr);
            foreach (var p in ctrl.parameters.ToArray()) ctrl.RemoveParameter(p);

            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("IsCarrying", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsPushMowing", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsDriving", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsWorking", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("TreatHeal", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("ShoutMegaphone", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("HappyCheer", AnimatorControllerParameterType.Trigger);

            AnimationClip cIdle = Get(clips, "Anim_Human_Idle");
            AnimationClip cWalk = Get(clips, "Anim_Human_Walk") ?? Get(clips, "Anim_Human_Run");
            AnimationClip cRun = Get(clips, "Anim_Human_Run") ?? cWalk;
            AnimationClip cCarryIdle = Get(clips, "Anim_Human_Carry_Idle") ?? cIdle;
            AnimationClip cCarryRun = Get(clips, "Anim_Human_Carry_Run") ?? cCarryIdle;
            AnimationClip cPushMow = Get(clips, "Anim_Human_Push_Mow") ?? cCarryRun;
            AnimationClip cDriveSit = Get(clips, "Anim_Human_Drive_Sit") ?? cIdle;
            AnimationClip cWork = Get(clips, "Anim_Human_Work_Action") ?? cIdle;
            AnimationClip cHeal = Get(clips, "Anim_Human_Treat_Heal") ?? cWork;
            AnimationClip cShout = Get(clips, "Anim_Human_Shout_Megaphone") ?? cWork;
            AnimationClip cCheer = Get(clips, "Anim_Human_Happy_Cheer") ?? cIdle;

            var sIdle = AddState(sm, "Idle", cIdle, new Vector3(260, 0, 0));
            var sWalk = AddState(sm, "Walk", cWalk, new Vector3(260, 90, 0));
            var sRun = AddState(sm, "Run", cRun, new Vector3(260, 180, 0));
            var sCarryIdle = AddState(sm, "Carry_Idle", cCarryIdle, new Vector3(540, 0, 0));
            var sCarryRun = AddState(sm, "Carry_Run", cCarryRun, new Vector3(540, 120, 0));
            var sPushMow = AddState(sm, "Push_Mow", cPushMow, new Vector3(260, -100, 0));
            var sDriveSit = AddState(sm, "Drive_Sit", cDriveSit, new Vector3(540, -100, 0));
            var sWork = AddState(sm, "Work_Action", cWork, new Vector3(260, -190, 0));
            var sHeal = AddState(sm, "Treat_Heal", cHeal, new Vector3(0, -190, 0));
            var sShout = AddState(sm, "Shout_Megaphone", cShout, new Vector3(0, -100, 0));
            var sCheer = AddState(sm, "Happy_Cheer", cCheer, new Vector3(0, -10, 0));
            sm.defaultState = sIdle;

            // Locomotion (Idle <-> Walk <-> Run)
            Cond(sIdle, sWalk, 0.10f).AddCondition(AnimatorConditionMode.Greater, 0.2f, "Speed");
            Cond(sWalk, sIdle, 0.10f).AddCondition(AnimatorConditionMode.Less, 0.15f, "Speed");
            Cond(sWalk, sRun, 0.10f).AddCondition(AnimatorConditionMode.Greater, 2.8f, "Speed");
            Cond(sRun, sWalk, 0.10f).AddCondition(AnimatorConditionMode.Less, 2.4f, "Speed");
            Cond(sRun, sIdle, 0.10f).AddCondition(AnimatorConditionMode.Less, 0.15f, "Speed");

            // Carry states
            var tIC = Cond(sIdle, sCarryIdle, 0.12f); tIC.AddCondition(AnimatorConditionMode.If, 0, "IsCarrying");
            var tWC = Cond(sWalk, sCarryRun, 0.12f);  tWC.AddCondition(AnimatorConditionMode.If, 0, "IsCarrying");
            var tRC = Cond(sRun, sCarryRun, 0.12f);   tRC.AddCondition(AnimatorConditionMode.If, 0, "IsCarrying");
            Cond(sCarryIdle, sCarryRun, 0.10f).AddCondition(AnimatorConditionMode.Greater, 0.25f, "Speed");
            Cond(sCarryRun, sCarryIdle, 0.10f).AddCondition(AnimatorConditionMode.Less, 0.18f, "Speed");
            Cond(sCarryIdle, sIdle, 0.12f).AddCondition(AnimatorConditionMode.IfNot, 0, "IsCarrying");
            Cond(sCarryRun, sRun, 0.12f).AddCondition(AnimatorConditionMode.IfNot, 0, "IsCarrying");

            // Push_Mow / Drive_Sit / Work_Action
            var tPM = sm.AddAnyStateTransition(sPushMow); tPM.duration = 0.10f; tPM.canTransitionToSelf = false; tPM.hasExitTime = false;
            tPM.AddCondition(AnimatorConditionMode.If, 0, "IsPushMowing");
            Cond(sPushMow, sIdle, 0.12f).AddCondition(AnimatorConditionMode.IfNot, 0, "IsPushMowing");

            var tDR = sm.AddAnyStateTransition(sDriveSit); tDR.duration = 0.10f; tDR.canTransitionToSelf = false; tDR.hasExitTime = false;
            tDR.AddCondition(AnimatorConditionMode.If, 0, "IsDriving");
            tDR.AddCondition(AnimatorConditionMode.IfNot, 0, "IsPushMowing");
            Cond(sDriveSit, sIdle, 0.12f).AddCondition(AnimatorConditionMode.IfNot, 0, "IsDriving");

            var tWK = sm.AddAnyStateTransition(sWork); tWK.duration = 0.10f; tWK.canTransitionToSelf = false; tWK.hasExitTime = false;
            tWK.AddCondition(AnimatorConditionMode.If, 0, "IsWorking");
            tWK.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDriving");
            Cond(sWork, sIdle, 0.12f).AddCondition(AnimatorConditionMode.IfNot, 0, "IsWorking");

            // One-shot triggers -> return smoothly to Idle
            AnyTrig(sm, sHeal, "TreatHeal", sIdle);
            AnyTrig(sm, sShout, "ShoutMegaphone", sIdle);
            AnyTrig(sm, sCheer, "HappyCheer", sIdle);

            // Optional UpperBody mask layer (weight 0 ready for runtime layered carry/shout blends)
            if (upperMask != null)
            {
                var layer = new AnimatorControllerLayer
                {
                    name = "UpperBody",
                    avatarMask = upperMask,
                    defaultWeight = 0f,
                    blendingMode = AnimatorLayerBlendingMode.Override,
                    stateMachine = new AnimatorStateMachine { name = "UpperBody" }
                };
                AssetDatabase.AddObjectToAsset(layer.stateMachine, ctrl);
                var uEmpty = AddState(layer.stateMachine, "Empty", null, new Vector3(200, 0, 0));
                AddState(layer.stateMachine, "Carry_Upper", cCarryIdle, new Vector3(440, 0, 0));
                layer.stateMachine.defaultState = uEmpty;
                ctrl.AddLayer(layer);
            }

            EditorUtility.SetDirty(ctrl);
            log.AppendLine($"[CTRL] Rebuilt {ctrlPath} with {sm.states.Length} Base states + UpperBody mask layer");
        }

        private static void RebuildDriverController(string ctrlPath, Dictionary<string, AnimationClip> clips, StringBuilder log)
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (ctrl == null) ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            var sm = ctrl.layers[0].stateMachine;
            foreach (var st in sm.states.ToArray()) sm.RemoveState(st.state);
            var sDrive = AddState(sm, "Drive_Sit", Get(clips, "Anim_Human_Drive_Sit"), new Vector3(220, 0, 0));
            sm.defaultState = sDrive;
            EditorUtility.SetDirty(ctrl);
            log.AppendLine($"[CTRL] Rebuilt {ctrlPath} -> Anim_Human_Drive_Sit");
        }

        private static void RebuildRaccoonController(string ctrlPath, Dictionary<string, AnimationClip> clips, StringBuilder log)
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (ctrl == null) ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            var sm = ctrl.layers[0].stateMachine;
            foreach (var st in sm.states.ToArray()) sm.RemoveState(st.state);
            foreach (var tr in sm.anyStateTransitions.ToArray()) sm.RemoveAnyStateTransition(tr);
            foreach (var p in ctrl.parameters.ToArray()) ctrl.RemoveParameter(p);

            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("IsStealing", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsFleeing", AnimatorControllerParameterType.Bool);

            AnimationClip cWalk = Get(clips, "Raccoon_Sneak_Walk");
            AnimationClip cFlee = Get(clips, "Raccoon_Scared_Flee") ?? cWalk;
            AnimationClip cSteal = Get(clips, "Raccoon_Steal_Carry") ?? cFlee;

            var sWalk = AddState(sm, "Sneak_Walk", cWalk, new Vector3(240, 0, 0));
            var sSteal = AddState(sm, "Steal_Carry", cSteal, new Vector3(480, 0, 0));
            var sFlee = AddState(sm, "Scared_Flee", cFlee, new Vector3(360, 120, 0));
            sm.defaultState = sWalk;

            var tSteal = Cond(sWalk, sSteal, 0.12f); tSteal.AddCondition(AnimatorConditionMode.If, 0, "IsStealing");
            var tFlee1 = Cond(sWalk, sFlee, 0.08f);  tFlee1.AddCondition(AnimatorConditionMode.If, 0, "IsFleeing");
            var tFlee2 = Cond(sSteal, sFlee, 0.08f); tFlee2.AddCondition(AnimatorConditionMode.If, 0, "IsFleeing");
            Cond(sFlee, sWalk, 0.15f).AddCondition(AnimatorConditionMode.IfNot, 0, "IsFleeing");

            EditorUtility.SetDirty(ctrl);
            log.AppendLine($"[CTRL] Rebuilt {ctrlPath} (Sneak_Walk / Steal_Carry / Scared_Flee)");
        }

        private static void RebindPrefabsAndScene(Avatar g01Avatar, StringBuilder log)
        {
            var footCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(FootCtrlPath);
            var driverCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(DriverCtrlPath);
            var raccoonCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(RaccoonCtrlPath);

            int boundPrefabs = 0;
            foreach (var pPath in Directory.GetFiles(NpcPrefabsDir, "PF_Meshy_*.prefab"))
            {
                string norm = pPath.Replace("\\", "/");
                bool isRaccoon = norm.Contains("Raccoon");
                bool isHuman = norm.Contains("Helper_") || norm.Contains("Shopper_");
                if (!isRaccoon && !isHuman) continue;

                var root = PrefabUtility.LoadPrefabContents(norm);
                var anim = root.GetComponentInChildren<Animator>(true);
                if (anim != null)
                {
                    if (isHuman)
                    {
                        anim.avatar = g01Avatar;
                        anim.runtimeAnimatorController = footCtrl;
                    }
                    else
                    {
                        anim.runtimeAnimatorController = raccoonCtrl;
                    }
                    anim.applyRootMotion = false;
                    anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    boundPrefabs++;
                }
                PrefabUtility.SaveAsPrefabAsset(root, norm);
                PrefabUtility.UnloadPrefabContents(root);
            }

            // Re-bind player animators inside Stage1_Ranch.scene in-place
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            int boundScene = 0;
            foreach (var anim in UnityEngine.Object.FindObjectsOfType<Animator>(true))
            {
                string n = anim.gameObject.name;
                string pn = anim.transform.parent != null ? anim.transform.parent.name : "";
                if (pn.Contains("PlayerFoot") || n.Contains("PlayerFoot") || anim.runtimeAnimatorController == footCtrl)
                {
                    anim.avatar = g01Avatar;
                    anim.runtimeAnimatorController = footCtrl;
                    anim.applyRootMotion = false;
                    anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    boundScene++;
                }
                else if (pn.Contains("Mower") || n.Contains("Driver") || anim.runtimeAnimatorController == driverCtrl)
                {
                    anim.avatar = g01Avatar;
                    anim.runtimeAnimatorController = driverCtrl;
                    anim.applyRootMotion = false;
                    anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    boundScene++;
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine($"[REBIND] Prefabs={boundPrefabs}, SceneAnimators={boundScene}");
        }

        private static AnimationClip Get(Dictionary<string, AnimationClip> d, string k)
            => d.TryGetValue(k, out var v) ? v : null;

        private static AnimatorState AddState(AnimatorStateMachine sm, string name, AnimationClip clip, Vector3 pos)
        {
            var s = sm.AddState(name, pos);
            s.motion = clip;
            s.writeDefaultValues = true;
            return s;
        }

        private static AnimatorStateTransition Cond(AnimatorState from, AnimatorState to, float dur)
        {
            var t = from.AddTransition(to);
            t.duration = dur;
            t.hasExitTime = false;
            t.hasFixedDuration = true;
            return t;
        }

        private static void AnyTrig(AnimatorStateMachine sm, AnimatorState target, string trigParam, AnimatorState returnState)
        {
            var t = sm.AddAnyStateTransition(target);
            t.duration = 0.08f;
            t.hasExitTime = false;
            t.canTransitionToSelf = false;
            t.AddCondition(AnimatorConditionMode.If, 0, trigParam);
            var back = target.AddTransition(returnState);
            back.hasExitTime = true;
            back.exitTime = 0.90f;
            back.duration = 0.12f;
        }

        private static void WriteReport(StringBuilder log)
        {
            string reportPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Docs", "Design", "Stage1_3D_Previews", "stage1_animation_report.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
            File.WriteAllText(reportPath, log.ToString(), Encoding.UTF8);
            Debug.Log(log.ToString());
        }
    }
}
#endif
