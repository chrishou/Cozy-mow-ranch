using System.Collections.Generic;
using UnityEngine;

namespace CozyMowRanch
{
    /// <summary>
    /// Renders all standing grass tufts via Graphics.DrawMeshInstanced in batches of 1023.
    /// Zero GC per frame; WebGL 2.0 / Mini-Game compatible (no ComputeShader).
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(GrassFieldGrid))]
    public class GrassInstancedRenderer : MonoBehaviour
    {
        private const int MaxBatchSize = 1023;

        [Header("Rendering Assets")]
        [SerializeField] private Mesh grassMesh;
        [SerializeField] private Material grassMaterial;
        [SerializeField] private float tuftBaseScale = 1.08f;
        [SerializeField] private float cutStubbleHeight = 0.17f;
        [SerializeField] private Color stubbleBaseColor = new Color(0.42f, 0.64f, 0.28f, 1f);
        [SerializeField] private Color stubbleTipColor = new Color(0.68f, 0.82f, 0.42f, 1f);

        private GrassFieldGrid _grid;

        private readonly List<Matrix4x4[]> _matrixBatches = new List<Matrix4x4[]>();
        private readonly List<MaterialPropertyBlock> _propBlocks = new List<MaterialPropertyBlock>();
        private readonly List<int> _batchCounts = new List<int>();

        private readonly Vector4[] _tempBaseColors = new Vector4[MaxBatchSize];
        private readonly Vector4[] _tempTipColors = new Vector4[MaxBatchSize];
        private readonly float[] _tempHeights = new float[MaxBatchSize];
        private readonly float[] _tempPhases = new float[MaxBatchSize];

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int TipColorId = Shader.PropertyToID("_TipColor");
        private static readonly int HeightScaleId = Shader.PropertyToID("_HeightScale");
        private static readonly int WindPhaseId = Shader.PropertyToID("_WindPhase");

        public void SetMaterial(Material mat)
        {
            grassMaterial = mat;
        }

        private void OnEnable()
        {
            EnsureInitialized();
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (_grid == null) _grid = GetComponent<GrassFieldGrid>();

            if (grassMesh == null)
            {
                grassMesh = BuildProceduralLowPolyTuftMesh();
            }

            if (grassMaterial == null)
            {
                Shader shader = Shader.Find("CozyMow/GrassInstancedURP");
                if (shader == null)
                {
                    shader = Shader.Find("Universal Render Pipeline/Lit");
                }
                grassMaterial = new Material(shader) { enableInstancing = true };
            }
            else
            {
                grassMaterial.enableInstancing = true;
            }
        }

        private void LateUpdate()
        {
            DrawAllBatches(null);
        }

        public void DrawAllBatches(Camera targetCamera)
        {
            EnsureInitialized();
            if (_grid == null || _grid.Cells == null || grassMesh == null || grassMaterial == null)
                return;

            if (_grid.IsDirty || _batchCounts.Count == 0)
            {
                RebuildBatches();
                _grid.ClearDirtyFlag();
            }

            for (int b = 0; b < _batchCounts.Count; b++)
            {
                int count = _batchCounts[b];
                if (count <= 0) continue;

                Graphics.DrawMeshInstanced(
                    grassMesh,
                    0,
                    grassMaterial,
                    _matrixBatches[b],
                    count,
                    _propBlocks[b],
                    UnityEngine.Rendering.ShadowCastingMode.Off,
                    true,
                    0,
                    targetCamera
                );
            }
        }

        private void RebuildBatches()
        {
            GrassCell[] cells = _grid.Cells;
            GameConfigSO cfg = _grid.Config;
            int width = _grid.Width;
            int height = _grid.Height;

            int batchIndex = 0;
            int itemIndex = 0;

            EnsureBatchCapacity(0);
            for (int i = 0; i < _batchCounts.Count; i++)
            {
                _batchCounts[i] = 0;
            }

            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    int idx = z * width + x;
                    GrassCell cell = cells[idx];
                    if (cell.PatchType == GrassPatchType.None) continue;

                    if (itemIndex >= MaxBatchSize)
                    {
                        FlushBatchProperties(batchIndex, itemIndex);
                        batchIndex++;
                        itemIndex = 0;
                        EnsureBatchCapacity(batchIndex);
                    }

                    Vector3 pos = _grid.GetCellWorldPosition(x, z);
                    Quaternion rot = Quaternion.Euler(0f, cell.YawDegrees, 0f);
                    float s = tuftBaseScale * cell.ScaleVariance;
                    _matrixBatches[batchIndex][itemIndex] = Matrix4x4.TRS(pos, rot, new Vector3(s, s, s));

                    if (cell.IsStanding)
                    {
                        bool isLavender = cell.PatchType == GrassPatchType.Lavender;
                        Color baseCol = isLavender ? cfg.lavenderBaseColor : cfg.meadowBaseColor;
                        Color tipCol = isLavender ? cfg.lavenderTipColor : cfg.meadowTipColor;

                        // 4 distinct visual height stages by HP ratio:
                        // Stage 3: Full (> 2/3 HP)     -> 1.00
                        // Stage 2: Cut 1/3 (1/3..2/3)  -> 0.67
                        // Stage 1: Left 1/3 (0..1/3)   -> 0.38
                        // Stage 0: Cut to stubble (0)  -> cutStubbleHeight (handled in else branch)
                        float ratio = cell.HeightRatio;
                        float stageHeight;
                        if (ratio > 0.67f)
                        {
                            stageHeight = 1.0f;
                        }
                        else if (ratio > 0.34f)
                        {
                            stageHeight = 0.67f;
                            tipCol = Color.Lerp(tipCol, stubbleTipColor, 0.22f);
                        }
                        else
                        {
                            stageHeight = 0.38f;
                            baseCol = Color.Lerp(baseCol, stubbleBaseColor, 0.25f);
                            tipCol = Color.Lerp(tipCol, stubbleTipColor, 0.45f);
                        }

                        _tempBaseColors[itemIndex] = baseCol;
                        _tempTipColors[itemIndex] = tipCol;
                        _tempHeights[itemIndex] = stageHeight;
                    }
                    else
                    {
                        // Leave short, freshly-cut grass stubble instead of disappearing completely
                        bool isLavender = cell.PatchType == GrassPatchType.Lavender;
                        _tempBaseColors[itemIndex] = isLavender
                            ? Color.Lerp(stubbleBaseColor, cfg.lavenderBaseColor, 0.35f)
                            : stubbleBaseColor;
                        _tempTipColors[itemIndex] = isLavender
                            ? Color.Lerp(stubbleTipColor, cfg.lavenderTipColor, 0.30f)
                            : stubbleTipColor;
                        _tempHeights[itemIndex] = cutStubbleHeight;
                    }

                    _tempPhases[itemIndex] = cell.WindPhase;
                    itemIndex++;
                }
            }

            if (itemIndex > 0)
            {
                FlushBatchProperties(batchIndex, itemIndex);
            }
        }

        private void EnsureBatchCapacity(int index)
        {
            while (_matrixBatches.Count <= index)
            {
                _matrixBatches.Add(new Matrix4x4[MaxBatchSize]);
                _propBlocks.Add(new MaterialPropertyBlock());
                _batchCounts.Add(0);
            }
        }

        private void FlushBatchProperties(int batchIndex, int count)
        {
            _batchCounts[batchIndex] = count;
            MaterialPropertyBlock block = _propBlocks[batchIndex];
            block.Clear();
            block.SetVectorArray(BaseColorId, _tempBaseColors);
            block.SetVectorArray(TipColorId, _tempTipColors);
            block.SetFloatArray(HeightScaleId, _tempHeights);
            block.SetFloatArray(WindPhaseId, _tempPhases);
        }

        /// <summary>
        /// Generates a lush, taller 8-blade stylized low-poly grass tuft mesh (16 triangles <= 24 Tris budget, double-sided via Cull Off)
        /// with a dense inner crown + splayed outer blades so uncut grass forms a rich, bouncy meadow carpet.
        /// </summary>
        public static Mesh BuildProceduralLowPolyTuftMesh()
        {
            var mesh = new Mesh { name = "ProceduralLowPolyTuft_B01_4Stage" };
            var verts = new List<Vector3>(32);
            var norms = new List<Vector3>(32);
            var uvs = new List<Vector2>(32);
            var tris = new List<int>(48);

            // 5 outer splayed blades + 3 tall inner crown blades = 8 blades (16 tris, 2 tris per curved blade)
            float[] angles  = { 0f, 72f, 144f, 216f, 288f, 36f, 156f, 276f };
            float[] heights = { 1.30f, 1.18f, 1.26f, 1.12f, 1.22f, 1.44f, 1.38f, 1.40f };
            float[] lean    = { 0.30f, 0.34f, 0.28f, 0.32f, 0.29f, 0.14f, 0.16f, 0.15f };
            float[] widths  = { 0.16f, 0.15f, 0.16f, 0.15f, 0.16f, 0.14f, 0.14f, 0.14f };
            float[] offsets = { 0.11f, 0.11f, 0.11f, 0.11f, 0.11f, 0.04f, 0.04f, 0.04f };

            for (int b = 0; b < angles.Length; b++)
            {
                float rad = angles[b] * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                Vector3 side = new Vector3(-dir.z, 0f, dir.x);

                Vector3 rootCenter = dir * offsets[b];
                float halfW = widths[b];
                float h = heights[b];

                // Lower quad (2 verts base + 1 mid-bend) -> 2 triangles per blade = 16 triangles total!
                Vector3 p0 = rootCenter - side * halfW;
                Vector3 p1 = rootCenter + side * halfW;
                Vector3 pMid = rootCenter + dir * (lean[b] * 0.45f) + Vector3.up * (h * 0.56f);
                Vector3 p2 = pMid - side * (halfW * 0.52f);
                Vector3 p3 = pMid + side * (halfW * 0.52f);
                Vector3 pTip = rootCenter + dir * lean[b] + Vector3.up * h;

                // Use 1 quad (2 tris) for the blade body tapered to a crisp tip: p0, p1, pTip + mid-lift?
                // Wait: 4 verts (p0, p1, p2, pTip) or 4 verts (p0, p1, p3, pTip) gives 2 tris/blade = 16 tris!
                // Even better: 3 verts base/tip (1 tri) for 3 inner blades + 4 verts (2 tris) for 5 outer blades = 13 tris,
                // OR 8 blades x 2 tris (quad base-to-narrow-tip using 4 verts: p0, p1, pMidCenter, pTip) = 16 tris!
                int v0 = verts.Count;
                verts.Add(p0);
                verts.Add(p1);
                verts.Add(p2);
                verts.Add(pTip);

                Vector3 n = Vector3.Normalize(Vector3.up * 0.84f + dir * 0.38f);
                norms.Add(n); norms.Add(n); norms.Add(n); norms.Add(Vector3.up);
                uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f));
                uvs.Add(new Vector2(0.25f, 0.56f)); uvs.Add(new Vector2(0.5f, 1f));

                tris.Add(v0); tris.Add(v0 + 2); tris.Add(v0 + 1);
                tris.Add(v0 + 1); tris.Add(v0 + 2); tris.Add(v0 + 3);
            }

            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Generates a slender 4-blade stylized low-poly grass tuft mesh (sharp pointed blades,
        /// identical silhouette to ground grass) centered near its stem for flying cut particles.
        /// </summary>
        public static Mesh BuildFlyingBladeMesh()
        {
            var mesh = new Mesh { name = "ProceduralFlyingGrassTuft" };
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float[] angles = { 10f, 100f, 195f, 285f };
            float[] heights = { 0.66f, 0.56f, 0.62f, 0.50f };
            float[] leans = { 0.14f, 0.16f, 0.12f, 0.15f };
            float[] halfWidths = { 0.055f, 0.048f, 0.052f, 0.045f };

            for (int b = 0; b < angles.Length; b++)
            {
                float rad = angles[b] * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                Vector3 side = new Vector3(-dir.z, 0f, dir.x);

                // Offset Y downward slightly so the tuft tumbles around its lower stem
                Vector3 rootCenter = dir * 0.025f + new Vector3(0f, -0.22f, 0f);
                float halfW = halfWidths[b];
                float h = heights[b];

                int v0 = verts.Count;
                verts.Add(rootCenter - side * halfW);
                verts.Add(rootCenter + side * halfW);
                verts.Add(rootCenter + dir * leans[b] + Vector3.up * h);

                Vector3 n = Vector3.Normalize(Vector3.up * 0.80f + dir * 0.45f);
                norms.Add(n);
                norms.Add(n);
                norms.Add(Vector3.up);

                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(1f, 0f));
                uvs.Add(new Vector2(0.5f, 1f));

                tris.Add(v0);
                tris.Add(v0 + 2);
                tris.Add(v0 + 1);
            }

            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
