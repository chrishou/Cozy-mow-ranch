#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CozyMowRanch.Editor
{
    public static class MeshySampleVerifier
    {
        private const string RiggedPath = "Assets/_Game/Art/Models/Meshy/01_BaseCharacter/01_BaseCharacter_Rigged.fbx";
        private const string AnimPath = "Assets/_Game/Art/Models/Meshy/01_BaseCharacter/01_BaseCharacter_M01_DrivingIdle.fbx";
        private const string PreviewOutPath = "Docs/Design/Stage1_3D_Previews/verify_01_meshy_sample.png";

        // ⚠️ AGENTS.md 铁律：此函数会整体重建 Stage1_Ranch.scene（内部调用 BuildStage1ArtScene），仅限命令行批处理验证使用，严禁挂菜单/编辑器内调用。
        public static void VerifySample01Batch()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 1. Configure 01_BaseCharacter_Rigged.fbx as Humanoid
            var rigImp = AssetImporter.GetAtPath(RiggedPath) as ModelImporter;
            if (rigImp == null) throw new Exception($"[MeshyVerify] Missing FBX at {RiggedPath}");
            rigImp.animationType = ModelImporterAnimationType.Human;
            rigImp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            rigImp.meshCompression = ModelImporterMeshCompression.Medium;
            rigImp.importBlendShapes = false;
            rigImp.importCameras = false;
            rigImp.importLights = false;
            rigImp.SaveAndReimport();

            Avatar baseAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(RiggedPath);
            GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RiggedPath);
            if (baseAvatar == null || !baseAvatar.isValid || !baseAvatar.isHuman)
            {
                Debug.LogError($"[MeshyVerify] FAIL: Avatar invalid or not Humanoid! avatar={baseAvatar}, valid={baseAvatar?.isValid}, human={baseAvatar?.isHuman}");
            }
            else
            {
                int mappedBones = 0;
                if (rigImp.humanDescription.human != null) mappedBones = rigImp.humanDescription.human.Length;
                Debug.Log($"[MeshyVerify] PASS Humanoid Avatar: name={baseAvatar.name}, isValid={baseAvatar.isValid}, isHuman={baseAvatar.isHuman}, mappedBones={mappedBones}");
            }

            // 2. Configure 01_BaseCharacter_M01_DrivingIdle.fbx as Humanoid copying baseAvatar
            var animImp = AssetImporter.GetAtPath(AnimPath) as ModelImporter;
            if (animImp == null) throw new Exception($"[MeshyVerify] Missing Anim FBX at {AnimPath}");
            animImp.animationType = ModelImporterAnimationType.Human;
            animImp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            animImp.sourceAvatar = baseAvatar;
            animImp.importAnimation = true;
            animImp.importCameras = false;
            animImp.importLights = false;
            animImp.SaveAndReimport();

            AnimationClip m01Clip = null;
            var subAssets = AssetDatabase.LoadAllAssetsAtPath(AnimPath);
            for (int i = 0; i < subAssets.Length; i++)
            {
                if (subAssets[i] is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    m01Clip = clip;
                    Debug.Log($"[MeshyVerify] PASS AnimationClip: name={clip.name}, length={clip.length:0.00}s, frameRate={clip.frameRate}, isHumanMotion={clip.isHumanMotion}, legacy={clip.legacy}");
                }
            }

            // 3. Also rebuild Stage1_Ranch.scene to bake CharacterController + all new BoxColliders
            Stage1ArtSceneBuilder.BuildStage1ArtScene();

            // 4. Render side-by-side verification screenshot with CozyLowPolyToon.shader (Rim ON)
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.710f, 0.878f, 1.0f);
            RenderSettings.ambientEquatorColor = new Color(0.980f, 0.910f, 0.784f);
            RenderSettings.ambientGroundColor = new Color(0.490f, 0.639f, 0.353f);

            var volProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Game/Settings/Stage1_VolumeProfile.asset");
            if (volProfile != null)
            {
                var vGo = new GameObject("PreviewVolume");
                var vol = vGo.AddComponent<Volume>();
                vol.isGlobal = true;
                vol.sharedProfile = volProfile;
            }

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.957f, 0.863f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.45f;
            sunGo.transform.rotation = Quaternion.Euler(46f, -38f, 0f);

            Shader toonShader = Shader.Find("CozyMow/CozyLowPolyToon") ?? Shader.Find("Universal Render Pipeline/Lit");
            Material matGround = new Material(toonShader);
            matGround.SetColor("_BaseColor", new Color(0.48f, 0.75f, 0.32f));
            Material matChar = new Material(toonShader);
            matChar.SetColor("_BaseColor", new Color(0.96f, 0.84f, 0.68f));
            if (matChar.HasProperty("_ShadowColor")) matChar.SetColor("_ShadowColor", new Color(0.557f, 0.518f, 0.620f, 1f));
            if (matChar.HasProperty("_TopLightStrength")) matChar.SetFloat("_TopLightStrength", 0.16f);
            if (matChar.HasProperty("_EnableRim")) matChar.SetFloat("_EnableRim", 1f);
            if (matChar.HasProperty("_RimStrength")) matChar.SetFloat("_RimStrength", 0.38f);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.localScale = new Vector3(2f, 1f, 2f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = matGround;

            // Left: Base A-Pose character
            GameObject leftInst = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            leftInst.transform.position = new Vector3(-0.95f, 0f, 0f);
            leftInst.transform.rotation = Quaternion.Euler(0f, 165f, 0f);
            ApplyToonAndLogStats(leftInst, matChar, "A-Pose");

            // Right: Same character posed with M01 Driving Idle
            GameObject rightInst = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            rightInst.transform.position = new Vector3(0.95f, 0f, 0f);
            rightInst.transform.rotation = Quaternion.Euler(0f, 145f, 0f);
            ApplyToonAndLogStats(rightInst, matChar, "M01-Posed");
            if (m01Clip != null)
            {
                m01Clip.SampleAnimation(rightInst, Mathf.Min(0.8f, m01Clip.length * 0.4f));
            }

            // Also test animating with the M01 FBX directly on far right for comparison
            GameObject animPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AnimPath);
            if (animPrefab != null && m01Clip != null)
            {
                GameObject farRight = (GameObject)PrefabUtility.InstantiatePrefab(animPrefab);
                farRight.transform.position = new Vector3(2.4f, 0f, 0f);
                farRight.transform.rotation = Quaternion.Euler(0f, 145f, 0f);
                ApplyToonAndLogStats(farRight, matChar, "M01-Direct");
                m01Clip.SampleAnimation(farRight, Mathf.Min(0.8f, m01Clip.length * 0.4f));
            }

            var camGo = new GameObject("VerifyCam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.76f, 0.90f, 1.0f);
            cam.fieldOfView = 30f;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camGo.transform.position = new Vector3(0.6f, 2.3f, 6.2f);
            camGo.transform.LookAt(new Vector3(0.6f, 0.85f, 0f));

            string fullOut = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", PreviewOutPath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullOut));
            var rt = new RenderTexture(1024, 640, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1024, 640, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1024, 640), 0, 0);
            tex.Apply();
            File.WriteAllBytes(fullOut, tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);

            // Re-open Stage1_Ranch.scene so Editor opens cleanly next time
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Stage1_Ranch.scene", OpenSceneMode.Single);
            Debug.Log($"[MeshyVerify] Saved verification render to {fullOut}");
        }

        private static void ApplyToonAndLogStats(GameObject inst, Material mat, string label)
        {
            var smrs = inst.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            int totalTris = 0, totalVerts = 0;
            Bounds b = new Bounds(inst.transform.position, Vector3.zero);
            bool hasB = false;
            for (int i = 0; i < smrs.Length; i++)
            {
                var mats = new Material[smrs[i].sharedMaterials.Length];
                for (int m = 0; m < mats.Length; m++) mats[m] = mat;
                smrs[i].sharedMaterials = mats;
                if (smrs[i].sharedMesh != null)
                {
                    totalTris += smrs[i].sharedMesh.triangles.Length / 3;
                    totalVerts += smrs[i].sharedMesh.vertexCount;
                }
                if (!hasB) { b = smrs[i].bounds; hasB = true; } else b.Encapsulate(smrs[i].bounds);
            }
            if (label == "A-Pose")
            {
                Debug.Log($"[MeshyVerify] MESH STATS ({label}): SkinnedRenderers={smrs.Length}, Tris={totalTris}, Verts={totalVerts}, BoundsSize=({b.size.x:0.2f}, {b.size.y:0.2f}, {b.size.z:0.2f})m");
            }
        }
    }
}
#endif
