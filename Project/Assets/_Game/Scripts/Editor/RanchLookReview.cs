using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor.SceneManagement;

namespace CozyMowRanch
{
    // Batch-only. All changes live in the temporary editor session, never save the scene.
    public static class RanchLookReview
    {
        public static void Capture()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Use batch mode.");
            var args = Environment.GetCommandLineArgs();
            int arg = Array.IndexOf(args, "-lookFolder");
            var folder = arg >= 0 && arg+1 < args.Length ? args[arg+1] : "ranch";
            var dir = Path.Combine(Application.dataPath, "../../verification", Path.GetFileName(folder));
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Stage1_Ranch.scene");
            var nodes = new RanchV10Nodes();
            nodes.Resolve();
            for (int i=0; i<RanchV10Rules.CropPlotCount; i++)
            {
                if (nodes.GrassAnchors[i] == null || nodes.SubPlots[i] == null ||
                    nodes.SubPlots[i].Find("CropVisualRoot")?.gameObject.activeSelf == true)
                    throw new Exception($"Invalid crop presentation in plot {i}");
            }
            Editor.Stage1ArtSceneBuilder.ApplyCropPresentation();
            var grass = UnityEngine.Object.FindObjectOfType<RanchGrassSystem>();
            var gm = UnityEngine.Object.FindObjectOfType<RanchGameManager>();
            var cam = Camera.main;
            var unlocked = Enumerable.Repeat(true, RanchV10Rules.CropPlotCount).ToArray();
            grass.InitializeV10(EconomySSOT.LoadFromResources(), nodes.SubPlotBounds, unlocked);
            var renderers = UnityEngine.Object.FindObjectsOfType<Renderer>().Where(r=>r.enabled && r.sharedMaterial != null).ToArray();
            File.WriteAllLines(Path.Combine(dir, "scene.txt"), renderers.Select(r => $"{AnimationUtility.CalculateTransformPath(r.transform,null)} {r.shadowCastingMode} {r.bounds} {r.sharedMaterial.name} {r.sharedMaterial.shader.name}"));
            Debug.Log($"LOOK {SystemInfo.graphicsDeviceName} {grass.Tufts.Length} tufts, {cam}, manager {gm}");
            for(int i=0;i<9;i++) Debug.Log($"LOOK {i} {nodes.SubPlotBounds[i]}");
            Debug.Log("Ground map " + AssetDatabase.GetAssetPath(GameObject.Find("PlanD_MacroTerrainPlane").GetComponent<Renderer>().sharedMaterial.mainTexture));
            var rt = new RenderTexture(720,1280,24,RenderTextureFormat.ARGB32);
            var tex = new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            cam.targetTexture = rt;
            cam.aspect = 9f/16;
            cam.fieldOfView = 35f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 180f;
            var old = RenderTexture.active;
            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            float range = pipeline.shadowDistance;
            void Shot(string name, Vector3 focus, float width, float pitch=52, float yaw=0)
            {
                var rot = Quaternion.Euler(pitch, yaw, 0);
                cam.transform.SetPositionAndRotation(focus - rot * Vector3.forward * (width / (2*cam.aspect*Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad/2))), rot);
                pipeline.shadowDistance = CozyCameraFollow.ShadowRange(Vector3.Distance(cam.transform.position,focus));
                grass.DrawAllBatches(cam);
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(dir,name+".png"),tex.EncodeToPNG());
                RenderTexture.active = old;
            }
            gm.ApplyAtmosphereForHour(10);

            Shot("overview",Vector3.zero,40,65);
            Debug.Log($"LOOK {grass.CropTriangles} crop triangles and {grass.MeadowTriangles} detail triangles before culling.");
            Shot("pasture",nodes.SubPlotBounds[0].center,12.2f);
            Shot("creek",new Vector3(3,0,-3),12.2f);
            Shot("silo",new Vector3(-20,0,17),13,42,20);
            Shot("wheat",new Vector3(-14,0,-16),12.2f);
            Shot("sheep",new Vector3(-10,0,14),12.2f);
            Shot("south",new Vector3(-5,0,-24),12.2f);
            Shot("orchard",new Vector3(17,0,6),12.2f);
            Shot("bridge",new Vector3(-11,0,0),12.2f);
            Shot("farm",new Vector3(-19,0,18),12.2f);
            Shot("flowers",new Vector3(8,0,14),12.2f);
            Shot("coop",new Vector3(15,0,-19),12.2f);
            int cut = 0;
            for (int i = 0; i < 12; i++)
                cut += grass.MowCircle(new Vector3(-16 + Mathf.Sin(i*0.4f),0,-24+i*0.65f), 1, 999, out _);
            for (int i = 0; i < 12; i++) grass.TickRegrowth(1f/30f,false,0);
            if (cut == 0 || grass.Tufts.Count(t => t.VisualHeight < 0.18f) != cut)
                throw new Exception("Crop stubble does not match the cut count.");
            Shot("cut",nodes.SubPlotBounds[0].center,12.2f);
            Shot("north",new Vector3(11,1,21),13,43,-16);
            Shot("market",new Vector3(-2,0,-20),14,46,10);
            gm.ApplyAtmosphereForHour(18);
            Shot("dusk",nodes.SubPlotBounds[0].center,12.2f);
            Shot("evening",new Vector3(-11,0,-3),12.2f);
            gm.ApplyAtmosphereForHour(22);
            Shot("night",new Vector3(3,0,-3),12.2f);
            Shot("nightmarket",new Vector3(-2,0,-20),14,46,10);
            grass.TickRegrowth(600f,false,0);
            if (grass.Tufts.Any(t => t.VisualHeight < 0.99f))
                throw new Exception("Harvested plots did not regrow.");
            Debug.Log($"LOOK verified {cut} cut and regrown tufts.");
            gm.ApplyAtmosphereForHour(10);
            unlocked[1] = false;
            grass.RefreshV10Bounds(nodes.SubPlotBounds,unlocked);
            if (grass.MowCircle(nodes.SubPlotBounds[1].center,1,999,out _) != 0)
                throw new Exception("Locked plot was harvestable.");
            Shot("locked",nodes.SubPlotBounds[0].center,12.2f);
            Shader[] shaders = { Shader.Find("CozyRanch/URP/CreekWater"), Shader.Find("CozyRanch/URP/DynamicGround"),
                Shader.Find("CozyMow/GrassInstancedURP"), Shader.Find("CozyMow/CozyLowPolyToon"), Shader.Find("CozyMow/MeadowDetails") };
            pipeline.shadowDistance = range;
            foreach (var shader in shaders)
                if (shader == null || ShaderUtil.ShaderHasError(shader)) throw new Exception($"Shader failed: {shader}");
            cam.targetTexture=null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
            Debug.Log("LOOK capture complete");
        }
    }
}

