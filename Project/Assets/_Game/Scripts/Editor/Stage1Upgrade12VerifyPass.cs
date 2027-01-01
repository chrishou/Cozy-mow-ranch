#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CozyMowRanch.Editor
{
    /// <summary>
    /// Batch-mode ONLY verification & in-place material/meta refresh pass after upgrading
    /// 12 Stage1/Hero/Vehicle assets from Meshy account `cassandra.pearl3294` + optimizing 22 Batch1-3 props.
    /// ZERO [MenuItem]. ZERO scene rebuilds. Leaves Stage1_Ranch.scene clean in Daytime (12:00).
    /// </summary>
    public static class Stage1Upgrade12VerifyPass
    {
        private const string ScenePath = "Assets/_Game/Scenes/Stage1_Ranch.scene";
        private const string CozyToonGuid = "e0f70bb57f66ff546ba7036b2b08e950";
        private const string ReportPath = @"C:\Users\Administrator\.gemini\antigravity\brain\dd904d17-7caf-41f2-af2b-04231d374c75\scratch\upgrade12_unity_report.txt";
        private const string ShotDir = @"C:\Users\Administrator\.gemini\antigravity\brain\dd904d17-7caf-41f2-af2b-04231d374c75\scratch\unity_shots_upgrade12";

        private static readonly (string stem, string dir)[] Upgraded12 =
        {
            ("E03_ShopShell",        "Assets/_Game/Art/Models/Stage1"),
            ("F01_RideOnMower",      "Assets/_Game/Art/Models/Stage1"),
            ("F02_CombineHarvester", "Assets/_Game/Art/Models/Stage1"),
            ("G04_Cow_BW",           "Assets/_Game/Art/Models/Stage1"),
            ("B08_ThatchAwning",     "Assets/_Game/Art/Models/Stage1"),
            ("B09_WaterTrough",      "Assets/_Game/Art/Models/Stage1"),
            ("A11_ConicalHaystack",  "Assets/_Game/Art/Models/Stage1"),
            ("B10_LanternPost",      "Assets/_Game/Art/Models/Stage1"),
            ("E01_RedBarnSilo",      "Assets/Art/Models/Meshy_Hero"),
            ("F03_BlueTruck",        "Assets/Art/Models/Meshy_Hero"),
            ("E04_ShopShelf",        "Assets/Art/Models/Meshy_Hero"),
            ("20_OrangeTourBus",     "Assets/_Game/Art/Models/Meshy/04_Vehicles"),
        };

        public static void VerifyAndApply()
        {
            Directory.CreateDirectory(ShotDir);
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            var sb = new StringBuilder();
            sb.AppendLine("=== Stage1Upgrade12VerifyPass (cassandra.pearl3294 -> 2026-12-28 standard) ===");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var toonShader = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(CozyToonGuid));

            // 1. Re-enforce FBX importer settings + Texture ASTC 512px Pure Albedo on the 12 upgraded models
            foreach (var u in Upgraded12)
            {
                string fbxPath = $"{u.dir}/{u.stem}.fbx";
                string texPath = $"{u.dir}/{u.stem}_Albedo.png";

                var mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (mi != null)
                {
                    mi.isReadable = false;
                    mi.meshCompression = ModelImporterMeshCompression.Medium;
                    mi.optimizeMeshPolygons = true;
                    mi.optimizeMeshVertices = true;
                    mi.bakeAxisConversion = true;
                    // Old Meshy FBXs used cm-scaled internal vertices (prefabs compensate with localScale ~65-784x).
                    // Blender GLB->FBX exports in meters, so globalScale = 0.01 matches the EXACT old prefab sizes!
                    mi.globalScale = (u.stem == "F02_CombineHarvester") ? 1.0f : 0.01f;
                    mi.SaveAndReimport();
                }

                var ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
                if (ti != null)
                {
                    ti.sRGBTexture = true;
                    ti.maxTextureSize = 512;
                    ti.mipmapEnabled = true;
                    ti.wrapMode = TextureWrapMode.Clamp;
                    ti.SaveAndReimport();
                }
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

                // Bind freshly Self-AO baked Pure Albedo to matching materials
                int matHits = 0;
                foreach (var guid in AssetDatabase.FindAssets($"{u.stem} t:Material"))
                {
                    string mp = AssetDatabase.GUIDToAssetPath(guid);
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
                    if (mat == null) continue;
                    if (toonShader != null && (mat.shader == null || !mat.shader.name.Contains("LanternGlass")))
                        mat.shader = toonShader;
                    mat.enableInstancing = true;
                    if (tex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                    EditorUtility.SetDirty(mat);
                    matHits++;
                }
                sb.AppendLine($"[ASSET] {u.stem,-22} fbx={(mi != null ? "OK" : "MISS")} tex={(tex != null ? "OK" : "MISS")} matsUpdated={matHits}");
            }

            // 2. Also ensure all 22 Batch1-3 optimized FBXs have Medium compression + OptimizeMesh
            string[] batch123 =
            {
                "A10_AppleTree","A08_FlowerBed","A08_WoodBench","E09_BuntingFlags","E09_WeatherVane",
                "Door_FenceGateLeaf","Door_GarageLeaf","Door_ShopBackLeaf",
                "G01_Hat_Cashier","G01_Hat_Chicken","G01_Hat_Cow","G01_Hat_Mechanic","G01_Hat_Security","G01_Hat_Sheep","G01_Hat_Straw","G01_Hat_Vet",
                "H04_Prop_Broom","H04_Prop_Megaphone","H04_Prop_Syringe",
                "H03_AnimalPoop","H03_ShopTrash","H02_BlueDiamond","F05_CarSedan"
            };
            int bOk = 0;
            foreach (var s in batch123)
            {
                string fbxPath = $"Assets/_Game/Art/Models/Stage1/{s}.fbx";
                var mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (mi == null) continue;
                mi.isReadable = false;
                mi.meshCompression = ModelImporterMeshCompression.Medium;
                mi.optimizeMeshPolygons = true;
                mi.optimizeMeshVertices = true;
                mi.bakeAxisConversion = true;
                mi.SaveAndReimport();
                bOk++;
            }
            sb.AppendLine($"[BATCH123] Reimported {bOk}/{batch123.Length} optimized FBXs with Medium compression + OptimizeMesh.");

            // 3. Open Stage1_Ranch.scene, ensure TourBus / RedBarn / BlueTruck / ShopShelf mats bind cleanly, report stats & capture shots
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var texTour = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Models/Meshy/04_Vehicles/20_OrangeTourBus_Albedo.png");
            var texBarn = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Models/Meshy_Hero/E01_RedBarnSilo_Albedo.png");
            var texTruck = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Models/Meshy_Hero/F03_BlueTruck_Albedo.png");
            var texShelf = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Models/Meshy_Hero/E04_ShopShelf_Albedo.png");
            int relinked = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(true))
            {
                string n = r.gameObject.name;
                string pn = r.transform.parent != null ? r.transform.parent.name : "";
                Texture2D pick = null;
                if (n.Contains("TourBus") || pn.Contains("TourBus")) pick = texTour;
                else if (n.Contains("RedBarn") || pn.Contains("RedBarn")) pick = texBarn;
                else if (n.Contains("BlueTruck") || pn.Contains("BlueTruck")) pick = texTruck;
                else if (n.Contains("ShopShelf") || pn.Contains("ShopShelf")) pick = texShelf;
                if (pick == null) continue;
                foreach (var m in r.sharedMaterials)
                {
                    if (m != null && m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != pick)
                    {
                        m.SetTexture("_BaseMap", pick);
                        EditorUtility.SetDirty(m);
                        relinked++;
                    }
                }
            }
            sb.AppendLine($"[RELINK] Scene renderer materials updated: {relinked}");

            // Fix Mat_SoftGroundShadow using proven URP/Particles/Unlit transparent pipeline (eliminates red/black artifact in HDR RT!)
            var softMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/Stage1/Polish/Mat_SoftGroundShadow.mat");
            var softTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Textures/T_SoftShadow_Radial.png");
            var partUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (softMat != null && partUnlit != null)
            {
                softMat.shader = partUnlit;
                softMat.SetFloat("_Surface", 1f);
                softMat.SetFloat("_Blend", 0f);
                softMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                softMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                softMat.SetFloat("_ZWrite", 0f);
                softMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                softMat.SetOverrideTag("RenderType", "Transparent");
                softMat.renderQueue = 3001;
                softMat.enableInstancing = true;
                if (softTex != null && softMat.HasProperty("_BaseMap")) softMat.SetTexture("_BaseMap", softTex);
                if (softMat.HasProperty("_BaseColor")) softMat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.85f));
                EditorUtility.SetDirty(softMat);
                sb.AppendLine("[SOFT_AO_FIX] Switched Mat_SoftGroundShadow to URP/Particles/Unlit transparent.");
            }

            // Ensure Shop_FlatAwning_Overlay sits cleanly +0.05m above E03 awning to eliminate any overlap
            var overlay = GameObject.Find("Shop_FlatAwning_Overlay");
            if (overlay != null)
            {
                overlay.transform.position += new Vector3(0f, 0.05f, 0f);
                EditorUtility.SetDirty(overlay);
                sb.AppendLine("[AWNING_FIX] Raised Shop_FlatAwning_Overlay +0.05m for zero Z-overlap.");
            }

            // Set daytime shader globals for crisp verification renders
            Shader.SetGlobalFloat("_DayCloudShadowAmt", 1.0f);
            Shader.SetGlobalFloat("_DuskFactor", 0.0f);
            Shader.SetGlobalFloat("_NightFactor", 0.0f);
            Shader.SetGlobalColor("_AtmosphereShadowTint", new Color(0.518f, 0.659f, 0.769f));
            DynamicGI.UpdateEnvironment();

            ReportStats(sb);
            var list = new List<(float vol, string info)>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(false))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                var sz = r.bounds.size;
                float m = Mathf.Max(sz.x, sz.y, sz.z);
                if (m > 12f)
                    list.Add((m, $"{r.gameObject.name} (p={(r.transform.parent?r.transform.parent.name:"-")}) size=({sz.x:F2},{sz.y:F2},{sz.z:F2}) pos=({r.bounds.center.x:F1},{r.bounds.center.y:F1},{r.bounds.center.z:F1}) localScale={r.transform.localScale}"));
            }
            list.Sort((a, b) => b.vol.CompareTo(a.vol));
            sb.AppendLine($"[HUGE_BOUNDS] count={list.Count}");
            for (int i = 0; i < Math.Min(15, list.Count); i++) sb.AppendLine("  " + list[i].info);
            CaptureShots(sb);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            File.WriteAllText(ReportPath, sb.ToString(), Encoding.UTF8);
            Debug.Log(sb.ToString());
        }

        private static void ReportStats(StringBuilder sb)
        {
            long tris = 0; int renderers = 0; int shadowCasters = 0;
            var mats = new HashSet<Material>(); int instanced = 0;
            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(false))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                renderers++;
                if (r.shadowCastingMode != ShadowCastingMode.Off) shadowCasters++;
                foreach (var m in r.sharedMaterials)
                    if (m != null && mats.Add(m) && m.enableInstancing) instanced++;
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) tris += mf.sharedMesh.triangles.Length / 3;
                else if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null) tris += smr.sharedMesh.triangles.Length / 3;
            }
            sb.AppendLine($"[STATS] ActiveTris={tris:N0} (limit 350,000), Renderers={renderers}, UniqueMats={mats.Count} (Instanced={instanced}), ShadowCasters={shadowCasters}");
        }

        private static void CaptureShots(StringBuilder sb)
        {
            var camGo = new GameObject("_TempUpgrade12Cam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 44f;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 240f;
            cam.allowHDR = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.824f, 0.902f, 0.969f);
            var uacd = camGo.AddComponent<UniversalAdditionalCameraData>();
            uacd.renderPostProcessing = true;

            var rt = new RenderTexture(1024, 640, 24, RenderTextureFormat.DefaultHDR);
            cam.targetTexture = rt;
            var tex = new Texture2D(1024, 640, TextureFormat.RGB24, false);

            var shots = new (string file, Vector3 look, float dist, float yaw, float pitch)[]
            {
                ("upgrade12_south_shop.png", new Vector3(-2.0f, 1.0f, -20.0f), 19f,   8f, 38f),
                ("upgrade12_barn_north.png", new Vector3(11.0f, 1.6f,  21.0f), 20f, -15f, 36f),
                ("upgrade12_pens_cow.png",   new Vector3(-1.5f, 1.0f,  15.5f), 19f,  14f, 40f),
                ("upgrade12_overview.png",   new Vector3( 0.0f, 0.5f,   0.0f), 62f,   0f, 46f),
            };
            // Warmup frame
            cam.transform.position = new Vector3(0f, 20f, -30f);
            cam.transform.LookAt(Vector3.zero);
            cam.Render();

            foreach (var s in shots)
            {
                Quaternion q = Quaternion.Euler(s.pitch, s.yaw, 0f);
                cam.transform.position = s.look + q * (Vector3.back * s.dist);
                cam.transform.LookAt(s.look);
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1024, 640), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(ShotDir, s.file), tex.EncodeToPNG());
                sb.AppendLine($"[SHOT] {s.file}");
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
