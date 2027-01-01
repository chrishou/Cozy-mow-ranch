#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace CozyMowRanch.Editor
{
    /// <summary>
    /// Batch-mode ONLY extractor: extracts the 7 newly downloaded Farmer Idle variants
    /// from _Temp_Farmer_All24.fbx into Assets/Animations/Humanoid/, wires them into
    /// AC_PlayerFoot.controller, and deletes the temporary FBX to keep repo lean.
    /// ZERO [MenuItem].
    /// </summary>
    public static class Stage1ExtractIdleVariants
    {
        private const string TempFbx = "Assets/_Game/Art/Models/Meshy/01_BaseCharacter/_Temp_Farmer_All24.fbx";
        private const string BaseRigFbx = "Assets/_Game/Art/Models/Meshy/01_BaseCharacter/01_BaseCharacter_Rigged.fbx";
        private const string OutDir = "Assets/Animations/Humanoid";
        private const string CtrlPath = "Assets/_Game/Art/Models/Meshy/01_BaseCharacter/AC_PlayerFoot.controller";

        private static readonly (string match, string clipName, string stateName, string trigName)[] Variants =
        {
            ("Idle_02", "Anim_Human_Idle_02", "Idle_Var_02", "IdleVar02"),
            ("Idle_3",  "Anim_Human_Idle_03", "Idle_Var_03", "IdleVar03"),
            ("Idle_4",  "Anim_Human_Idle_04", "Idle_Var_04", "IdleVar04"),
            ("Idle_6",  "Anim_Human_Idle_06", "Idle_Var_06", "IdleVar06"),
            ("Idle_7",  "Anim_Human_Idle_07", "Idle_Var_07", "IdleVar07"),
            ("Idle_12", "Anim_Human_Idle_12", "Idle_Var_12", "IdleVar12"),
            ("Idle_15", "Anim_Human_Idle_15", "Idle_Var_15", "IdleVar15"),
        };

        public static void ExtractAndWire()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== Stage1ExtractIdleVariants ===");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var g01Avatar = AssetDatabase.LoadAllAssetsAtPath(BaseRigFbx).OfType<Avatar>()
                .FirstOrDefault(a => a.isValid && a.isHuman);
            if (g01Avatar == null)
            {
                Debug.LogError("[IDLE_VAR] Valid Humanoid G01_Avatar not found!");
                return;
            }

            var imp = AssetImporter.GetAtPath(TempFbx) as ModelImporter;
            if (imp == null)
            {
                Debug.LogError("[IDLE_VAR] Missing " + TempFbx);
                return;
            }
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

            var allClips = AssetDatabase.LoadAllAssetsAtPath(TempFbx)
                .OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__"))
                .ToList();
            sb.AppendLine($"[FOUND] {allClips.Count} clips inside _Temp_Farmer_All24.fbx");

            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(CtrlPath);
            var sm = ctrl != null ? ctrl.layers[0].stateMachine : null;
            var idleState = sm?.states.FirstOrDefault(s => s.state.name == "Idle").state;

            int savedCount = 0;
            foreach (var v in Variants)
            {
                var src = allClips.FirstOrDefault(c => c.name.Contains(v.match));
                if (src == null)
                {
                    sb.AppendLine($"[MISS] {v.match}");
                    continue;
                }
                var outPath = $"{OutDir}/{v.clipName}.anim";
                var clone = UnityEngine.Object.Instantiate(src);
                clone.name = v.clipName;
                var settings = AnimationUtility.GetAnimationClipSettings(clone);
                settings.loopTime = true;
                settings.loopBlend = true;
                settings.loopBlendOrientation = true;
                settings.loopBlendPositionY = true;
                settings.keepOriginalOrientation = true;
                settings.keepOriginalPositionY = true;
                settings.keepOriginalPositionXZ = true;
                AnimationUtility.SetAnimationClipSettings(clone, settings);

                var existingAsset = AssetDatabase.LoadAssetAtPath<AnimationClip>(outPath);
                if (existingAsset != null)
                {
                    EditorUtility.CopySerialized(clone, existingAsset);
                    EditorUtility.SetDirty(existingAsset);
                    UnityEngine.Object.DestroyImmediate(clone);
                }
                else
                {
                    AssetDatabase.CreateAsset(clone, outPath);
                }
                var finalClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(outPath);
                savedCount++;

                if (sm != null && finalClip != null)
                {
                    var st = sm.states.FirstOrDefault(s => s.state.name == v.stateName).state;
                    if (st == null)
                    {
                        st = sm.AddState(v.stateName);
                        st.motion = finalClip;
                        st.writeDefaultValues = true;
                        if (idleState != null)
                        {
                            var back = st.AddTransition(idleState);
                            back.hasExitTime = true;
                            back.exitTime = 0.96f;
                            back.duration = 0.22f;
                            back.hasFixedDuration = true;
                        }
                    }
                    else
                    {
                        st.motion = finalClip;
                    }
                }
                sb.AppendLine($"[EXTRACTED] {v.clipName}.anim ({finalClip.length:F2}s) -> state={v.stateName}");
            }

            if (ctrl != null) EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();

            // Clean up 10MB temporary multi-clip FBX from Assets/
            if (AssetDatabase.DeleteAsset(TempFbx))
                sb.AppendLine("[CLEANUP] Deleted temporary _Temp_Farmer_All24.fbx");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            sb.AppendLine($"[DONE] Extracted & wired {savedCount}/{Variants.Length} Idle variants.");
            Debug.Log(sb.ToString());
        }
    }
}
#endif
