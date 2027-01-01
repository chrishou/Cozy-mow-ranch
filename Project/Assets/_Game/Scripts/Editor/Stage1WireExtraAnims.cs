#if UNITY_EDITOR
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace CozyMowRanch.Editor
{
    /// <summary>
    /// Batch-mode ONLY incremental upgrade: wires the 6 already-extracted unused Humanoid clips
    /// into AC_PlayerFoot.controller without altering any existing state/transition/UpperBody layer.
    /// ZERO [MenuItem].
    /// </summary>
    public static class Stage1WireExtraAnims
    {
        private const string CtrlPath = "Assets/_Game/Art/Models/Meshy/01_BaseCharacter/AC_PlayerFoot.controller";
        private const string AnimDir = "Assets/Animations/Humanoid";

        private static readonly (string state, string trigger, string clipFile, bool loop)[] Specs =
        {
            ("Feed_Toss",       "FeedToss",       "Anim_Human_FeedToss.anim",       false),
            ("Broom_Swing",     "BroomSwing",     "Anim_Human_BroomSwing.anim",     false),
            ("Victory_Spin",    "VictorySpin",    "Anim_Human_VictorySpin.anim",    false),
            ("Angry_Stomp",     "AngryStomp",     "Anim_Human_AngryStomp.anim",     false),
            ("Wipe_Sweat",      "WipeSweat",      "Anim_Human_WipeSweat.anim",      false),
            ("OffDuty_Stretch", "OffDutyStretch", "Anim_Human_OffDutyStretch.anim", false),
        };

        public static void WireExtraClips()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== Stage1WireExtraAnims ===");

            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(CtrlPath);
            if (ctrl == null)
            {
                Debug.LogError("[WIRE_ANIMS] Missing " + CtrlPath);
                return;
            }

            var sm = ctrl.layers[0].stateMachine;
            var idleState = sm.states.FirstOrDefault(s => s.state.name == "Idle").state;

            int added = 0;
            foreach (var sp in Specs)
            {
                string clipPath = $"{AnimDir}/{sp.clipFile}";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                if (clip == null)
                {
                    sb.AppendLine($"[SKIP] Missing clip: {clipPath}");
                    continue;
                }

                // Ensure trigger parameter exists (idempotent)
                if (!ctrl.parameters.Any(p => p.name == sp.trigger))
                    ctrl.AddParameter(sp.trigger, AnimatorControllerParameterType.Trigger);

                // Ensure state exists on Base Layer (idempotent)
                var existing = sm.states.FirstOrDefault(s => s.state.name == sp.state).state;
                if (existing == null)
                {
                    var st = sm.AddState(sp.state);
                    st.motion = clip;
                    st.writeDefaultValues = true;

                    // Return smoothly to Idle on exit
                    if (idleState != null)
                    {
                        var exitTr = st.AddTransition(idleState);
                        exitTr.hasExitTime = true;
                        exitTr.exitTime = 0.90f;
                        exitTr.duration = 0.14f;
                        exitTr.hasFixedDuration = true;
                    }

                    // AnyState trigger -> state (respects clean one-shot playback)
                    var tr = sm.AddAnyStateTransition(st);
                    tr.AddCondition(AnimatorConditionMode.If, 0f, sp.trigger);
                    tr.hasExitTime = false;
                    tr.duration = 0.08f;
                    tr.hasFixedDuration = true;
                    tr.canTransitionToSelf = false;
                    added++;
                    sb.AppendLine($"[ADDED] state={sp.state} trigger={sp.trigger} clip={clip.name} len={clip.length:F2}s");
                }
                else
                {
                    existing.motion = clip;
                    sb.AppendLine($"[OK] state={sp.state} already wired -> {clip.name} ({clip.length:F2}s)");
                }
            }

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            sb.AppendLine($"[DONE] Wired {added} new states. Total BaseLayer states={sm.states.Length}, Params={ctrl.parameters.Length}");
            Debug.Log(sb.ToString());
        }
    }
}
#endif
