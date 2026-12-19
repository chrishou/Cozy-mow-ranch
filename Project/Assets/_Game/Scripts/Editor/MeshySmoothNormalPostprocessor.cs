#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CozyMowRanch.Editor
{
    /// <summary>
    /// Automatically computes averaged smooth normals for co-located vertices and stores them in UV3 (TEXCOORD3)
    /// during FBX/model import, preventing hard-edged Low-Poly models from splitting cracks along inverted-hull outlines.
    /// </summary>
    public class MeshySmoothNormalPostprocessor : AssetPostprocessor
    {
        private void OnPostprocessModel(GameObject g)
        {
            if (g == null || string.IsNullOrEmpty(assetPath)) return;
            // Only bake smooth normals for Meshy & ThirdParty character/building/prop models (skip terrain/grass)
            bool relevant = assetPath.StartsWith("Assets/_Game/Art/Models/Meshy/")
                || assetPath.StartsWith("Assets/ThirdParty/");
            if (!relevant) return;

            var filters = g.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i].sharedMesh != null) BakeSmoothNormalsToUV3(filters[i].sharedMesh);
            }
            var smrs = g.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < smrs.Length; i++)
            {
                if (smrs[i].sharedMesh != null) BakeSmoothNormalsToUV3(smrs[i].sharedMesh);
            }
        }

        public static void BakeSmoothNormalsToUV3(Mesh mesh)
        {
            if (mesh == null) return;
            Vector3[] verts = mesh.vertices;
            Vector3[] normals = mesh.normals;
            if (verts == null || normals == null || verts.Length == 0 || verts.Length != normals.Length) return;

            var accum = new Dictionary<Vector3Int, Vector3>(verts.Length);
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3Int key = QuantizePos(verts[i]);
                if (accum.TryGetValue(key, out Vector3 sum)) accum[key] = sum + normals[i];
                else accum[key] = normals[i];
            }

            var smoothList = new List<Vector3>(verts.Length);
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 avg = accum[QuantizePos(verts[i])];
                smoothList.Add(avg.sqrMagnitude > 0.00001f ? avg.normalized : normals[i]);
            }
            mesh.SetUVs(3, smoothList);
        }

        private static Vector3Int QuantizePos(Vector3 p)
        {
            return new Vector3Int(
                Mathf.RoundToInt(p.x * 1000f),
                Mathf.RoundToInt(p.y * 1000f),
                Mathf.RoundToInt(p.z * 1000f));
        }

        public static void ReimportMeshyModelsForSmoothNormals()
        {
            string[] dirs =
            {
                "Assets/_Game/Art/Models/Meshy",
                "Assets/ThirdParty/Farm Life/Content/Models/Trees & Bushes",
                "Assets/ThirdParty/Farm Life/Content/Models/Fences"
            };
            int count = 0;
            for (int d = 0; d < dirs.Length; d++)
            {
                if (!System.IO.Directory.Exists(dirs[d])) continue;
                string[] guids = AssetDatabase.FindAssets("t:Model", new[] { dirs[d] });
                for (int i = 0; i < guids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                    if (imp != null && path.StartsWith("Assets/_Game/Art/Models/Meshy/") && imp.meshCompression != ModelImporterMeshCompression.Off)
                    {
                        imp.meshCompression = ModelImporterMeshCompression.Off;
                        imp.SaveAndReimport();
                    }
                    else
                    {
                        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                    }
                    count++;
                }
            }
            Debug.Log($"[CozyMow] Reimported {count} Meshy & Tree/Fence models with uncompressed averaged UV3 smooth normals for speckle-free outlines.");
        }
    }
}
#endif
