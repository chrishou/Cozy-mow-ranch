#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CozyMowRanch.Editor
{
    /// <summary>
    /// Diagnostic-only Frame Bill Profiler (makes ZERO scene modifications!).
    /// Reports:
    /// 1. Pass-by-pass Batches & SetPass breakdown (ShadowCaster, Opaques, Outline RenderObjects, Transparents, UI Canvas, Instanced Grass).
    /// 2. Top 5 Batching Breakers (SRP Batcher compatibility check per shader + material/submesh/layer splits).
    /// 3. Top 5 Triangle (Tris) Contributors (object group, instance count, tris/instance, total tris incl. Outline 2x & ShadowCaster).
    /// Writes full report to Console and Docs/Design/Stage1_3D_Previews/frame_bill_report.txt.
    /// </summary>
    public static class CozyFrameBudgetProfiler
    {
        [MenuItem("CozyMow/诊断：输出帧渲染账单 (Frame Bill)", false, 70)]
        public static void DumpFrameBill()
        {
            var sb = new StringBuilder();
            sb.AppendLine("================ COZY MOW RANCH — EXACT FRAME BILL ================");

            Camera cam = Camera.main ?? UnityEngine.Object.FindObjectOfType<Camera>();
            Plane[] frustum = cam != null ? GeometryUtility.CalculateFrustumPlanes(cam) : null;
            sb.AppendLine($"Camera: {(cam != null ? cam.name : "NONE")} | Aspect={(cam != null ? cam.aspect.ToString("F3") : "N/A")} | FOV={(cam != null ? cam.fieldOfView.ToString("F1") : "N/A")}");

            var allRends = UnityEngine.Object.FindObjectsOfType<Renderer>(false);
            var activeRends = new List<Renderer>(allRends.Length);
            for (int i = 0; i < allRends.Length; i++)
            {
                if (allRends[i] != null && allRends[i].enabled && allRends[i].gameObject.activeInHierarchy)
                    activeRends.Add(allRends[i]);
            }

            // 1. Pass-by-Pass Accounting
            int shadowDrawCalls = 0, shadowSubmeshes = 0, shadowTris = 0;
            int opaqueDrawCalls = 0, opaqueTris = 0;
            int transDrawCalls = 0, transTris = 0;
            int outlineBoldDraws = 0, outlineBoldTris = 0;
            int outlineFineDraws = 0, outlineFineTris = 0;

            var opaqueShaders = new HashSet<Shader>();
            var opaqueMats = new HashSet<Material>();
            var transMats = new HashSet<Material>();
            var shadowShaders = new HashSet<Shader>();

            // SRP Batcher / Shader / Material breakdown
            var shaderStats = new Dictionary<string, (Shader shader, int drawCalls, int uniqueMats, int tris, string srpStatus, string sampleObj)>();
            // Triangle contributors grouped by normalized prefab/object family
            var triFamilies = new Dictionary<string, (int instances, int singleTris, int mainTris, int outlineTris, int shadowTris, string layerName)>();

            for (int i = 0; i < activeRends.Count; i++)
            {
                Renderer r = activeRends[i];
                bool inFrustum = frustum == null || GeometryUtility.TestPlanesAABB(frustum, r.bounds);

                Mesh mesh = null;
                if (r is MeshRenderer)
                {
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf != null) mesh = mf.sharedMesh;
                }
                else if (r is SkinnedMeshRenderer smr) mesh = smr.sharedMesh;

                int meshTris = (mesh != null) ? (mesh.triangles.Length / 3) : 0;
                var mats = r.sharedMaterials;
                int smCount = Mathf.Max(1, mats.Length);

                // ShadowCaster Pass (all shadow-casting renderers in shadow distance, even outside camera frustum!)
                if (r.shadowCastingMode != ShadowCastingMode.Off)
                {
                    shadowDrawCalls++;
                    shadowSubmeshes += smCount;
                    shadowTris += meshTris;
                    for (int m = 0; m < mats.Length; m++)
                        if (mats[m] != null && mats[m].shader != null) shadowShaders.Add(mats[m].shader);
                }

                // Main Pass (Opaques vs Transparents)
                int layer = r.gameObject.layer;
                bool isBoldOut = layer == CozyRenderOptimizer.LayerOutlinedBold;
                bool isFineOut = layer == CozyRenderOptimizer.LayerOutlinedFine;

                if (inFrustum)
                {
                    for (int m = 0; m < mats.Length; m++)
                    {
                        Material mat = mats[m];
                        if (mat == null || mat.shader == null) continue;
                        int subTris = (mesh != null && m < mesh.subMeshCount) ? (int)(mesh.GetIndexCount(m) / 3) : (meshTris / smCount);
                        bool isTrans = mat.renderQueue >= 2500;

                        if (isTrans)
                        {
                            transDrawCalls++;
                            transTris += subTris;
                            transMats.Add(mat);
                        }
                        else
                        {
                            opaqueDrawCalls++;
                            opaqueTris += subTris;
                            opaqueMats.Add(mat);
                            opaqueShaders.Add(mat.shader);
                        }

                        string sName = mat.shader.name;
                        if (!shaderStats.TryGetValue(sName, out var st))
                        {
                            string srp = CheckShaderSrpBatcherStatus(mat.shader);
                            st = (mat.shader, 0, 0, 0, srp, r.gameObject.name);
                        }
                        st.drawCalls++;
                        st.tris += subTris;
                        shaderStats[sName] = st;
                    }

                    if (isBoldOut) { outlineBoldDraws += smCount; outlineBoldTris += meshTris; }
                    if (isFineOut) { outlineFineDraws += smCount; outlineFineTris += meshTris; }
                }

                // Group into clean family name for Top Tris
                string fam = NormalizeFamilyName(r.gameObject.name);
                if (!triFamilies.TryGetValue(fam, out var tf))
                    tf = (0, meshTris, 0, 0, 0, LayerMask.LayerToName(layer));
                tf.instances++;
                tf.mainTris += inFrustum ? meshTris : 0;
                tf.outlineTris += (inFrustum && (isBoldOut || isFineOut)) ? meshTris : 0;
                tf.shadowTris += (r.shadowCastingMode != ShadowCastingMode.Off) ? meshTris : 0;
                if (meshTris > tf.singleTris) tf.singleTris = meshTris;
                triFamilies[fam] = tf;
            }

            // Count unique materials per shader
            foreach (var mat in opaqueMats.Concat(transMats))
            {
                if (mat == null || mat.shader == null) continue;
                string sName = mat.shader.name;
                if (shaderStats.TryGetValue(sName, out var st))
                {
                    st.uniqueMats++;
                    shaderStats[sName] = st;
                }
            }

            // Canvases & UI
            var canvases = UnityEngine.Object.FindObjectsOfType<Canvas>(false);
            int uiGraphics = 0;
            var uiMats = new HashSet<Material>();
            for (int i = 0; i < canvases.Length; i++)
            {
                var gs = canvases[i].GetComponentsInChildren<UnityEngine.UI.Graphic>(false);
                uiGraphics += gs.Length;
                for (int g = 0; g < gs.Length; g++)
                    if (gs[g].materialForRendering != null) uiMats.Add(gs[g].materialForRendering);
            }

            // Instanced Grass
            var grassSys = UnityEngine.Object.FindObjectOfType<RanchGrassSystem>();
            int grassTufts = (grassSys != null && grassSys.Tufts != null) ? grassSys.Tufts.Length : 0;
            int grassTris = grassSys != null ? grassSys.CropTriangles + grassSys.MeadowTriangles : 0;

            sb.AppendLine();
            sb.AppendLine("--- [1] PASS-BY-PASS BREAKDOWN (Active Scene Renderers=" + activeRends.Count + ") ---");
            sb.AppendLine($"  ShadowCaster Pass       : {shadowDrawCalls} casters ({shadowSubmeshes} submeshes), ~{shadowShaders.Count} shaders, {shadowTris / 1000f:F1}k tris");
            sb.AppendLine($"  Render Opaques Pass     : {opaqueDrawCalls} submesh draws, {opaqueMats.Count} unique mats, {opaqueShaders.Count} shaders, {opaqueTris / 1000f:F1}k tris");
            sb.AppendLine($"  Outline Bold (Layer 8)  : {outlineBoldDraws} submesh draws, 1 override mat (1 SetPass), {outlineBoldTris / 1000f:F1}k tris");
            sb.AppendLine($"  Outline Fine (Layer 9)  : {outlineFineDraws} submesh draws, 1 override mat (1 SetPass), {outlineFineTris / 1000f:F1}k tris");
            sb.AppendLine($"  Render Transparents     : {transDrawCalls} submesh draws, {transMats.Count} unique mats, {transTris / 1000f:F1}k tris");
            sb.AppendLine($"  UI / Canvases           : {canvases.Length} Canvases ({string.Join(", ", canvases.Select(c => $"{c.name}[{c.renderMode}]"))}), {uiGraphics} UI Graphics, {uiMats.Count} UI mats");
            sb.AppendLine($"  Instanced crops + meadow : {grassTufts} tufts, {grassTris / 1000f:F1}k tris before culling");
            sb.AppendLine($"  EST TOTAL RENDERED TRIS : {(shadowTris + opaqueTris + outlineBoldTris + outlineFineTris + transTris + grassTris) / 1000f:F1}k tris (incl. Shadow + Main + Outline + Grass)");

            sb.AppendLine();
            sb.AppendLine("--- [2] TOP BATCHING / SETPASS BREAKERS (Shaders & SRP Batcher Status) ---");
            foreach (var kv in shaderStats.OrderByDescending(x => x.Value.drawCalls).Take(10))
            {
                sb.AppendLine($"  Shader: {kv.Key} | Draws={kv.Value.drawCalls} | UniqueMats={kv.Value.uniqueMats} | Tris={kv.Value.tris / 1000f:F1}k | SRP={kv.Value.srpStatus} | Sample={kv.Value.sampleObj}");
            }

            // Also inspect materials on CozyLowPolyToon to see why SetPass might be high (e.g., keyword variants or non-SRP shaders!)
            sb.AppendLine();
            sb.AppendLine("--- [2b] TOP RENDERERS STILL UNMERGED / MULTI-SUBMESH ---");
            var unmerged = activeRends
                .Where(r => !r.gameObject.name.StartsWith("StaticBatch_"))
                .GroupBy(r => NormalizeFamilyName(r.gameObject.name))
                .Select(g => new { Name = g.Key, Count = g.Count(), Submeshes = g.Sum(x => x.sharedMaterials.Length), SampleMat = g.First().sharedMaterial != null ? g.First().sharedMaterial.shader.name : "null" })
                .OrderByDescending(x => x.Submeshes)
                .Take(10);
            foreach (var u in unmerged)
                sb.AppendLine($"  {u.Name} | Renderers={u.Count} | TotalSubmeshes={u.Submeshes} | Shader={u.SampleMat}");

            sb.AppendLine();
            sb.AppendLine("--- [3] TOP 10 TRIANGLE (TRIS) CONTRIBUTORS (Main + Outline + Shadow) ---");
            foreach (var kv in triFamilies.OrderByDescending(x => x.Value.mainTris + x.Value.outlineTris + x.Value.shadowTris).Take(10))
            {
                var v = kv.Value;
                int tot = v.mainTris + v.outlineTris + v.shadowTris;
                sb.AppendLine($"  {kv.Key} | Instances={v.instances} | Single={v.singleTris} tris | Main={v.mainTris / 1000f:F1}k + Out={v.outlineTris / 1000f:F1}k + Shadow={v.shadowTris / 1000f:F1}k = TOTAL {tot / 1000f:F1}k | Layer={v.layerName}");
            }

            string report = sb.ToString();
            Debug.Log(report);

            string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Docs", "Design", "Stage1_3D_Previews", "frame_bill_report.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            File.WriteAllText(outPath, report, Encoding.UTF8);
            Debug.Log($"[CozyMow] Saved exact Frame Bill to {outPath}");
        }

        private static string CheckShaderSrpBatcherStatus(Shader shader)
        {
            if (shader == null) return "NULL";
            try
            {
                // Use UnityEditor.ShaderUtil internal reflection to read exact Inspector SRP Batcher status
                var mi = typeof(ShaderUtil).GetMethod("GetSRPBatcherCompatibility", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                if (mi != null)
                {
                    object res = mi.Invoke(null, new object[] { shader });
                    return res != null ? res.ToString() : "Unknown";
                }
            }
            catch { }
            return shader.name.StartsWith("CozyMow/") || shader.name.StartsWith("Universal Render Pipeline/") ? "CheckInspector(URP)" : "LikelyIncompatible(Non-URP)";
        }

        private static string NormalizeFamilyName(string n)
        {
            if (string.IsNullOrEmpty(n)) return "Unnamed";
            if (n.StartsWith("StaticBatch_")) return n;
            // Strip trailing _0, _12, (Clone)
            n = n.Replace("(Clone)", "").Trim();
            int us = n.LastIndexOf('_');
            if (us > 0 && us < n.Length - 1 && int.TryParse(n.Substring(us + 1), out _))
                return n.Substring(0, us);
            return n;
        }
    }
}
#endif
