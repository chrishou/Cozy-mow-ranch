using System;
using UnityEngine;

namespace CozyMowRanch
{
    public struct RanchGrassTuft
    {
        public int PlotIndex;
        public Vector3 WorldPos;
        public float Hp;
        public float MaxHp;
        public bool Damaged;
        public float HitFlash;
        public float HitCooldown;
        public float VisualHeight;
        public float CutPop;
        public int StripeParity;
        public float ScaleVariance;
        public float YawDeg;
        public float WindPhase;
        public byte FarmTileState;     // 0=RockLocked, 2=EmptySoil, 3=Growing, 4=Mature, 5=Seeded(dry), 6=Watered(wet)
        public float FarmTileGrowth;   // 0..1 smooth growth progress per tuft
        public float SowLockTimer;     // brief cooldown after mowing
        public float EmergeDelay;      // wait for thrown seeds / water droplets to land before emerging
        public float VisualWaterBlend; // 0=dry seed, 1=moist watered sprout (smooth color/height lerp)
    }

    /// <summary>
    /// V9.0 SSOT 4-Plot GPU-Instanced Grass Field:
    /// Zero GameObjects / Zero Colliders per tuft; 0 B GC in Update/LateUpdate;
    /// Enforces 75% mature harvest threshold, 3-hit hard cap, 5 quality tiers, and real-tuft helper cutting.
    /// </summary>
    [ExecuteAlways]
    public class RanchGrassSystem : MonoBehaviour
    {
        private const int MaxBatch = 1023;
        private const int MaxTotalTufts = 3072; // V10 九个 SubPlot，按 1023 株分批实例化

        [SerializeField] private Material grassMaterial;
        [SerializeField] private float tuftBaseScale = 0.94f;
        [SerializeField] private float tuftHeightRatio = 0.72f;

        private EconomySSOT _ssot;
        private RanchGrassTuft[] _tufts;
        private readonly bool[] _plotsUnlocked = new bool[RanchV10Rules.CropPlotCount];
        private readonly Bounds[] _v10PlotBounds = new Bounds[RanchV10Rules.CropPlotCount];
        private bool _v10Mode;
        private bool _useFarmTileGrowth;
        private int _allowHarvestGroupMask = 7;
        private int _grassLv = 1;
        /// <summary>最近一次割草按 SubPlot 分布的收获数，供 V10 背包按作物类型结算；数组预分配，无每帧 GC。</summary>
        public readonly int[] LastHarvestCounts = new int[RanchV10Rules.CropPlotCount];
        private Mesh _tuftMesh;
        private RanchMeadow _meadow;
        private bool _pendingMeadow;
        private readonly Mesh[] _cropMeshes = new Mesh[3];
        private readonly int[] _cropEnds = new int[3];
        private bool _dirty = true;

        // Pre-allocated zero-GC multi-batch instancing buffers
        private readonly System.Collections.Generic.List<Matrix4x4[]> _matrixBatches = new System.Collections.Generic.List<Matrix4x4[]>(2);
        private readonly System.Collections.Generic.List<MaterialPropertyBlock> _propBlocks = new System.Collections.Generic.List<MaterialPropertyBlock>(2);
        private readonly System.Collections.Generic.List<int> _batchCounts = new System.Collections.Generic.List<int>(2);
        private readonly Vector4[] _baseColors = new Vector4[MaxBatch];
        private readonly Vector4[] _tipColors = new Vector4[MaxBatch];
        private readonly float[] _heights = new float[MaxBatch];
        private readonly float[] _phases = new float[MaxBatch];

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int TipColorId = Shader.PropertyToID("_TipColor");
        private static readonly int HeightScaleId = Shader.PropertyToID("_HeightScale");
        private static readonly int WindPhaseId = Shader.PropertyToID("_WindPhase");
        private static readonly int MowerPosId = Shader.PropertyToID("_MowerPos");
        private static readonly int MowerBendParamsId = Shader.PropertyToID("_MowerBendParams");
        private static readonly int MowerBladePosId = Shader.PropertyToID("_MowerBladePos");
        private static readonly int MowerBladeParamsId = Shader.PropertyToID("_MowerBladeParams");

        private static readonly Color[] TierBaseColors =
        {
            new Color(0.28f, 0.56f, 0.20f, 1f), // Lv.1 奶油嫩绿牧草
            new Color(0.14f, 0.48f, 0.24f, 1f), // Lv.2 翡翠三叶草
            new Color(0.34f, 0.25f, 0.58f, 1f), // Lv.3 紫花苜蓿
            new Color(0.64f, 0.46f, 0.12f, 1f), // Lv.4 黄金麦草
            new Color(0.14f, 0.50f, 0.58f, 1f)  // Lv.5 星辉灵草
        };
        private static readonly Color[] TierTipColors =
        {
            new Color(0.54f, 0.79f, 0.32f, 1f),
            new Color(0.42f, 0.88f, 0.54f, 1f),
            new Color(0.74f, 0.60f, 0.96f, 1f),
            new Color(1.00f, 0.84f, 0.38f, 1f),
            new Color(0.50f, 0.95f, 1.00f, 1f)
        };
        private static readonly Color StubbleBase = new Color(0.40f, 0.59f, 0.24f, 1f);
        private static readonly Color StubbleTip = new Color(0.66f, 0.84f, 0.39f, 1f);
        private static readonly Color LockedBase = new Color(0.22f, 0.39f, 0.21f, 1f);
        private static readonly Color LockedTip = new Color(0.64f, 0.72f, 0.31f, 1f);

        private static readonly Color[] CropRoots =
        {
            new Color(0.78f, 0.48f, 0.075f), new Color(0.06f, 0.39f, 0.20f), new Color(0.16f, 0.55f, 0.26f)
        };
        private static readonly Color[] CropTips =
        {
            new Color(1f, 0.85f, 0.38f), new Color(0.52f, 0.87f, 0.35f), new Color(0.72f, 0.40f, 1.0f)
        };

        public RanchGrassTuft[] Tufts => _tufts;
        public int MeadowTriangles => _v10Mode && _meadow != null ? _meadow.Triangles : 0;
        public int CropTriangles
        {
            get
            {
                if (_tufts == null || !isActiveAndEnabled) return 0;
                if (!_v10Mode) return _tufts.Length * (int)(_tuftMesh.GetIndexCount(0) / 3);
                int total = 0, start = 0;
                for (int i = 0; i < _cropMeshes.Length; i++)
                {
                    total += (_cropEnds[i] - start) * (int)(_cropMeshes[i].GetIndexCount(0) / 3);
                    start = _cropEnds[i];
                }
                return total;
            }
        }
        public int GrassLv => _grassLv;
        public event Action<Vector3, Color, bool> OnTuftDamaged;

        public void SetMaterial(Material mat) => grassMaterial = mat;

        private void OnEnable()
        {
#if UNITY_EDITOR
            // Show the same GPT crop meshes and anchor bounds in Scene view as in gameplay.
            if (!Application.isPlaying && GameObject.Find(RanchV10Nodes.BindingRoot) != null)
            {
                var nodes = new RanchV10Nodes();
                nodes.Resolve();
                var active = new bool[RanchV10Rules.CropPlotCount];
                for (int i = 0; i < active.Length; i++)
                    active[i] = nodes.SubPlots[i] != null && nodes.SubPlots[i].gameObject.activeInHierarchy;
                _useFarmTileGrowth = false;
                InitializeV10(EconomySSOT.LoadFromResources(), nodes.SubPlotBounds, active);
                return;
            }
#endif
            EnsureInit();
            if (_v10Mode && _meadow == null && _v10PlotBounds[0].size.x > 0f)
                _meadow = new RanchMeadow(_v10PlotBounds);
        }

        private void OnDisable()
        {
            _meadow?.Dispose();
            _meadow = null;
            ReleaseMesh(_tuftMesh);
            _tuftMesh = null;
            for (int i=0; i<_cropMeshes.Length; i++)
            {
                ReleaseMesh(_cropMeshes[i]);
                _cropMeshes[i] = null;
            }
            _dirty = true;
        }

        private static void ReleaseMesh(Mesh mesh)
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }

        public void InitializeFromSSOT(EconomySSOT ssot, bool[] plotsUnlocked, int grassLv)
        {
            _v10Mode = false;
            _ssot = ssot;
            ApplyPlotUnlockFlags(plotsUnlocked);
            _grassLv = Mathf.Clamp(grassLv, 1, 5);
            EnsureInit(false);
            BuildTufts();
        }

        /// <summary>V10：直接读取 Wheat/Clover/Alfalfa 三组九个 SubPlot 的世界 Bounds。</summary>
        public void InitializeV10(EconomySSOT ssot, Bounds[] plotBounds, bool[] plotsUnlocked)
        {
            _ssot = ssot;
            _v10Mode = true;
            _grassLv = 1;
            if (plotBounds != null)
                for (int i = 0; i < _v10PlotBounds.Length && i < plotBounds.Length; i++) _v10PlotBounds[i] = plotBounds[i];
            ApplyPlotUnlockFlags(plotsUnlocked);
            EnsureInit(false);
            BuildTufts();
        }

        /// <summary>美术在运行前调整 SubPlot 后重建纯数据网格；解锁变化不会重建草簇。</summary>
        public void RefreshV10Bounds(Bounds[] plotBounds, bool[] plotsUnlocked)
        {
            if (!_v10Mode || plotBounds == null) return;
            bool boundsChanged = false;
            for (int i = 0; i < _v10PlotBounds.Length && i < plotBounds.Length; i++)
            {
                if ((_v10PlotBounds[i].center - plotBounds[i].center).sqrMagnitude > 0.0001f ||
                    (_v10PlotBounds[i].size - plotBounds[i].size).sqrMagnitude > 0.0001f)
                {
                    _v10PlotBounds[i] = plotBounds[i];
                    boundsChanged = true;
                }
            }
            bool unlockChanged = ApplyPlotUnlockFlags(plotsUnlocked);
            if (boundsChanged) BuildTufts();
            else if (unlockChanged) _dirty = true;
        }

        private bool ApplyPlotUnlockFlags(bool[] plotsUnlocked)
        {
            bool changed = false;
            for (int i = 0; i < _plotsUnlocked.Length; i++)
            {
                bool next = _v10Mode
                    ? (plotsUnlocked != null && i < plotsUnlocked.Length && plotsUnlocked[i])
                    : (i == 0 || (plotsUnlocked != null && i < plotsUnlocked.Length && plotsUnlocked[i]));
                if (_plotsUnlocked[i] != next)
                {
                    _plotsUnlocked[i] = next;
                    changed = true;
                }
            }
            return changed;
        }

        public void SetFarmTileGrowthMode(bool enabled)
        {
            if (_useFarmTileGrowth == enabled) return;
            _useFarmTileGrowth = enabled;
            _dirty = true;
        }

        public void SetAllowHarvestGroupMask(int mask) => _allowHarvestGroupMask = mask;

        /// <summary>
        /// 用 GPT 的 GPU 实例化作物草簇直接表现逐格状态（0=荒草石块, 2=空耕地, 5=已撒种待浇水, 6=已浇水, 3=生长中, 4=100%成熟）。
        /// </summary>
        public void ApplyFarmTileGrowth(int cropGroup, float minX, float maxX, float minZ, float maxZ, int tileState, float growth01, bool triggerCutPop = false)
        {
            if (!_v10Mode || _tufts == null) return;
            _useFarmTileGrowth = true;
            int start = cropGroup <= 0 ? 0 : _cropEnds[Mathf.Clamp(cropGroup - 1, 0, _cropEnds.Length - 1)];
            int end = _cropEnds[Mathf.Clamp(cropGroup, 0, _cropEnds.Length - 1)];
            byte st = (byte)Mathf.Clamp(tileState, 0, 6);
            float g01 = Mathf.Clamp01(growth01);
            bool changed = false;

            for (int i = start; i < end && i < _tufts.Length; i++)
            {
                ref RanchGrassTuft t = ref _tufts[i];
                if (t.WorldPos.x < minX || t.WorldPos.x > maxX || t.WorldPos.z < minZ || t.WorldPos.z > maxZ)
                    continue;
                if (t.FarmTileState != st || Mathf.Abs(t.FarmTileGrowth - g01) > 0.004f || triggerCutPop)
                {
                    t.FarmTileState = st;
                    t.FarmTileGrowth = g01;
                    t.EmergeDelay = 0f;
                    t.VisualWaterBlend = (st == 6 || st == 3 || st == 4) ? 1f : 0f;
                    t.VisualHeight = st <= 1 ? 0.62f : (st == 2 ? 0f : (st == 5 ? 0.11f : (st == 6 ? 0.18f : Mathf.Lerp(0.18f, 1.0f, g01))));
                    if (triggerCutPop)
                    {
                        t.HitFlash = 1f;
                        t.CutPop = 1f;
                    }
                    changed = true;
                }
            }
            if (changed) _dirty = true;
        }

        /// <summary>
        /// 1. 播种阶段：把玩家面前圆内允许播种的空耕地草簇转为 Seeded(5)（播下种子但尚未浇水，不生长）。
        /// </summary>
        public int SowFarmTuftsInCircle(Vector3 center, float radius, int allowGroupMask, out int sownGroup)
        {
            sownGroup = -1;
            if (!_v10Mode || !_useFarmTileGrowth || _tufts == null || allowGroupMask == 0) return 0;
            float radSq = radius * radius;
            int sown = 0;
            for (int i = 0; i < _tufts.Length; i++)
            {
                ref RanchGrassTuft t = ref _tufts[i];
                if (t.FarmTileState != 2 || t.SowLockTimer > 0f) continue;
                int grp = t.PlotIndex / 3;
                if ((allowGroupMask & (1 << grp)) == 0) continue;
                float dx = t.WorldPos.x - center.x;
                float dz = t.WorldPos.z - center.z;
                if (dx * dx + dz * dz > radSq) continue;
                t.FarmTileState = 5; // Seeded (dry)
                t.FarmTileGrowth = 0f;
                t.VisualHeight = 0f; // 从 0 平滑长出，避免突兀瞬显
                t.VisualWaterBlend = 0f;
                // 按草株离圆心距离错开延迟（0.28~0.48s），正好接上抛出的物理种子落地瞬间！
                float distRatio = Mathf.Sqrt(dx * dx + dz * dz) / Mathf.Max(0.1f, radius);
                t.EmergeDelay = 0.26f + distRatio * 0.20f;
                t.CutPop = 0.25f;
                sown++;
                if (sownGroup < 0) sownGroup = grp;
            }
            if (sown > 0) _dirty = true;
            return sown;
        }

        /// <summary>播种满 95% 后平滑补齐整块田剩余空耕地为 Seeded(5)。</summary>
        public void CompleteGroupSowing(int cropGroup)
        {
            if (!_v10Mode || _tufts == null) return;
            int start = cropGroup <= 0 ? 0 : _cropEnds[Mathf.Clamp(cropGroup - 1, 0, _cropEnds.Length - 1)];
            int end = _cropEnds[Mathf.Clamp(cropGroup, 0, _cropEnds.Length - 1)];
            bool changed = false;
            for (int i = start; i < end && i < _tufts.Length; i++)
            {
                ref RanchGrassTuft t = ref _tufts[i];
                if (t.FarmTileState == 2)
                {
                    t.FarmTileState = 5;
                    t.FarmTileGrowth = 0f;
                    t.VisualHeight = 0f;
                    t.VisualWaterBlend = 0f;
                    t.EmergeDelay = 0.08f + (t.WindPhase / 6.28318f) * 0.22f;
                    t.CutPop = 0.25f;
                    changed = true;
                }
            }
            if (changed) _dirty = true;
        }

        /// <summary>
        /// 2. 洒水阶段：把玩家面前圆内已播种草簇 Seeded(5) 平滑浇灌为 Watered(6)。
        /// </summary>
        public int WaterFarmTuftsInCircle(Vector3 center, float radius, int allowGroupMask, out int wateredGroup)
        {
            wateredGroup = -1;
            if (!_v10Mode || !_useFarmTileGrowth || _tufts == null || allowGroupMask == 0) return 0;
            float radSq = radius * radius;
            int watered = 0;
            for (int i = 0; i < _tufts.Length; i++)
            {
                ref RanchGrassTuft t = ref _tufts[i];
                if (t.FarmTileState != 5) continue;
                int grp = t.PlotIndex / 3;
                if ((allowGroupMask & (1 << grp)) == 0) continue;
                float dx = t.WorldPos.x - center.x;
                float dz = t.WorldPos.z - center.z;
                if (dx * dx + dz * dz > radSq) continue;
                t.FarmTileState = 6; // Watered (wet sprout)
                t.FarmTileGrowth = 0.04f;
                float distRatio = Mathf.Sqrt(dx * dx + dz * dz) / Mathf.Max(0.1f, radius);
                t.EmergeDelay = 0.20f + distRatio * 0.18f; // 等洒出的水花落地再舒展变绿
                t.CutPop = 0.30f;
                watered++;
                if (wateredGroup < 0) wateredGroup = grp;
            }
            if (watered > 0) _dirty = true;
            return watered;
        }

        /// <summary>浇水满 95% 后一键补齐整块田为 100% 浇灌并统一平滑开始生长 Growing(3)。</summary>
        public void CompleteGroupWateringAndStartGrowth(int cropGroup)
        {
            if (!_v10Mode || _tufts == null) return;
            int start = cropGroup <= 0 ? 0 : _cropEnds[Mathf.Clamp(cropGroup - 1, 0, _cropEnds.Length - 1)];
            int end = _cropEnds[Mathf.Clamp(cropGroup, 0, _cropEnds.Length - 1)];
            bool changed = false;
            for (int i = start; i < end && i < _tufts.Length; i++)
            {
                ref RanchGrassTuft t = ref _tufts[i];
                if (t.FarmTileState == 5 || t.FarmTileState == 6)
                {
                    bool wasDry = t.FarmTileState == 5;
                    t.FarmTileState = 3; // Growing
                    t.FarmTileGrowth = 0.04f;
                    t.EmergeDelay = wasDry ? (0.08f + (t.WindPhase / 6.28318f) * 0.18f) : 0f;
                    t.CutPop = 0.28f;
                    changed = true;
                }
            }
            if (changed) _dirty = true;
        }

        /// <summary>收割满 95% 后自动平滑收尾清理剩余零星成熟草株并返回被收尾的株数。</summary>
        public int CompleteGroupHarvesting(int cropGroup)
        {
            if (!_v10Mode || _tufts == null) return 0;
            int start = cropGroup <= 0 ? 0 : _cropEnds[Mathf.Clamp(cropGroup - 1, 0, _cropEnds.Length - 1)];
            int end = _cropEnds[Mathf.Clamp(cropGroup, 0, _cropEnds.Length - 1)];
            int cleared = 0;
            for (int i = start; i < end && i < _tufts.Length; i++)
            {
                ref RanchGrassTuft t = ref _tufts[i];
                if (t.FarmTileState == 3 || t.FarmTileState == 4)
                {
                    t.FarmTileState = 2;
                    t.FarmTileGrowth = 0f;
                    t.SowLockTimer = 0.85f;
                    t.HitFlash = 1f;
                    t.CutPop = 1f;
                    cleared++;
                }
            }
            if (cleared > 0) _dirty = true;
            return cleared;
        }

        /// <summary>
        /// 检查整块农田中所有尚未完成该阶段（state == pendingState 或收割阶段 state==3/4）的剩余草株，
        /// 是否全部位于已开垦农田的周边边缘带（离外缘 &lt;= edgeMargin），避免视野中间残块突然跳变！
        /// </summary>
        public bool AreAllRemainingTuftsOnEdge(int cropGroup, byte pendingState, bool checkHarvestAny,
            float minX, float maxX, float minZ, float maxZ, float edgeMargin = 0.85f)
        {
            if (!_v10Mode || _tufts == null) return true;
            int start = cropGroup <= 0 ? 0 : _cropEnds[Mathf.Clamp(cropGroup - 1, 0, _cropEnds.Length - 1)];
            int end = _cropEnds[Mathf.Clamp(cropGroup, 0, _cropEnds.Length - 1)];
            float innerMinX = minX + edgeMargin;
            float innerMaxX = maxX - edgeMargin;
            float innerMinZ = minZ + edgeMargin;
            float innerMaxZ = maxZ - edgeMargin;
            if (innerMinX >= innerMaxX || innerMinZ >= innerMaxZ) return true;

            for (int i = start; i < end && i < _tufts.Length; i++)
            {
                ref RanchGrassTuft t = ref _tufts[i];
                bool isPending = checkHarvestAny ? (t.FarmTileState == 3 || t.FarmTileState == 4) : (t.FarmTileState == pendingState);
                if (!isPending) continue;
                // 若存在任何一株仍在田地中间视觉区域（远离四条边缘），则禁止提前自动跳阶段！
                if (t.WorldPos.x > innerMinX && t.WorldPos.x < innerMaxX &&
                    t.WorldPos.z > innerMinZ && t.WorldPos.z < innerMaxZ)
                    return false;
            }
            return true;
        }

        /// <summary>统计整块农田（所有已解锁区域作为一个整体）的空地/已播/已浇水/生长中/完全成熟数量（零 GC）。</summary>
        public void GetCropGroupFullStats(int cropGroup, out int emptyCount, out int seededCount, out int wateredCount, out int growingCount, out int matureCount, out float avgGrowth)
        {
            emptyCount = seededCount = wateredCount = growingCount = matureCount = 0;
            avgGrowth = 0f;
            if (!_v10Mode || _tufts == null) return;
            int start = cropGroup <= 0 ? 0 : _cropEnds[Mathf.Clamp(cropGroup - 1, 0, _cropEnds.Length - 1)];
            int end = _cropEnds[Mathf.Clamp(cropGroup, 0, _cropEnds.Length - 1)];
            float growSum = 0f;
            for (int i = start; i < end && i < _tufts.Length; i++)
            {
                ref RanchGrassTuft t = ref _tufts[i];
                switch (t.FarmTileState)
                {
                    case 2: emptyCount++; break;
                    case 5: seededCount++; break;
                    case 6: wateredCount++; break;
                    case 3: growingCount++; growSum += t.FarmTileGrowth; break;
                    case 4: matureCount++; growSum += 1f; break;
                }
            }
            int activeGrow = growingCount + matureCount;
            avgGrowth = activeGrow > 0 ? growSum / activeGrow : 0f;
        }

        /// <summary>统计某格农田内各状态草簇数量（零 GC，用于 UI 提示与存盘）。</summary>
        public void GetFarmTileTuftStats(int cropGroup, float minX, float maxX, float minZ, float maxZ,
            out int emptyCount, out int growingCount, out int matureCount, out float avgGrowth)
        {
            emptyCount = growingCount = matureCount = 0;
            avgGrowth = 0f;
            if (!_v10Mode || _tufts == null) return;
            int start = cropGroup <= 0 ? 0 : _cropEnds[Mathf.Clamp(cropGroup - 1, 0, _cropEnds.Length - 1)];
            int end = _cropEnds[Mathf.Clamp(cropGroup, 0, _cropEnds.Length - 1)];
            float growSum = 0f;
            for (int i = start; i < end && i < _tufts.Length; i++)
            {
                ref RanchGrassTuft t = ref _tufts[i];
                if (t.WorldPos.x < minX || t.WorldPos.x > maxX || t.WorldPos.z < minZ || t.WorldPos.z > maxZ) continue;
                if (t.FarmTileState == 2) emptyCount++;
                else if (t.FarmTileState == 3) { growingCount++; growSum += t.FarmTileGrowth; }
                else if (t.FarmTileState == 4) { matureCount++; growSum += 1f; }
            }
            int planted = growingCount + matureCount;
            avgGrowth = planted > 0 ? growSum / planted : 0f;
        }

        public bool IsPlotUnlocked(int plotIndex)
        {
            if (!_v10Mode && plotIndex == 0) return true;
            if (plotIndex < 0 || plotIndex >= _plotsUnlocked.Length) return false;
            return _plotsUnlocked[plotIndex];
        }

        public bool IsWorldPosInUnlockedPlot(Vector3 worldPos, float marginMeters = 0.40f)
        {
            if (_v10Mode)
            {
                if (_useFarmTileGrowth && _tufts != null)
                {
                    float r = marginMeters + 1.25f;
                    float rSq = r * r;
                    for (int i = 0; i < _tufts.Length; i++)
                    {
                        ref RanchGrassTuft g = ref _tufts[i];
                        if (g.FarmTileState < 2) continue;
                        float dx = g.WorldPos.x - worldPos.x;
                        float dz = g.WorldPos.z - worldPos.z;
                        if (dx * dx + dz * dz <= rSq) return true;
                    }
                    return false;
                }
                for (int p = 0; p < _v10PlotBounds.Length; p++)
                {
                    if (!IsPlotUnlocked(p)) continue;
                    Bounds b = _v10PlotBounds[p];
                    if (worldPos.x >= b.min.x - marginMeters && worldPos.x <= b.max.x + marginMeters &&
                        worldPos.z >= b.min.z - marginMeters && worldPos.z <= b.max.z + marginMeters) return true;
                }
                return false;
            }
            if (_ssot == null || _ssot.grass_system == null || _ssot.grass_system.plots == null) return false;
            Vector2 px = RanchCoords.WorldToPx(worldPos);
            float marginPx = marginMeters * RanchCoords.PixelsPerMeter;
            var plots = _ssot.grass_system.plots;
            for (int p = 0; p < plots.Length; p++)
            {
                if (!IsPlotUnlocked(p)) continue;
                var pl = plots[p];
                if (px.x >= pl.x - marginPx && px.x <= pl.x + pl.w + marginPx &&
                    px.y >= pl.y - marginPx && px.y <= pl.y + pl.h + marginPx)
                {
                    return true;
                }
            }
            return false;
        }

        public Vector3 GetPlotCenterWorld(int plotIndex)
        {
            if (_v10Mode)
                return plotIndex >= 0 && plotIndex < _v10PlotBounds.Length ? _v10PlotBounds[plotIndex].center : Vector3.zero;
            if (_ssot == null || _ssot.grass_system == null || _ssot.grass_system.plots == null) return Vector3.zero;
            var plots = _ssot.grass_system.plots;
            if (plotIndex < 0 || plotIndex >= plots.Length) return Vector3.zero;
            var pl = plots[plotIndex];
            return RanchCoords.PxToWorld(pl.x + pl.w * 0.5f, pl.y + pl.h * 0.5f, 0.05f);
        }

        public int GetV10CropResourceAt(int plotIndex) => RanchV10Rules.CropResourceForGroup(plotIndex / 3);

        /// <summary>
        /// Places each locked plot's unlock pad on its inner corner facing the central cross path (P08)
        /// so players can walk straight from the main path to unlock Plots 2/3/4 without obstruction.
        /// </summary>
        public Vector3 GetPlotUnlockPadWorld(int plotIndex)
        {
            if (_ssot == null || _ssot.grass_system == null || _ssot.grass_system.plots == null) return Vector3.zero;
            var plots = _ssot.grass_system.plots;
            if (plotIndex < 0 || plotIndex >= plots.Length) return Vector3.zero;
            var pl = plots[plotIndex];
            const float insetPx = 56f;
            float cx = plotIndex == 0 || plotIndex == 1 ? (pl.x + insetPx) : (pl.x + pl.w - insetPx);
            float cy = plotIndex == 0 || plotIndex == 2 ? (pl.y + pl.h - insetPx) : (pl.y + insetPx);
            return RanchCoords.PxToWorld(cx, cy, 0.05f);
        }

        private void EnsureInit(bool initializeGrid = true)
        {
            if (_v10Mode)
            {
                for (int i=0; i<_cropMeshes.Length; i++)
                    if (_cropMeshes[i] == null) _cropMeshes[i] = CropTuftMesh.Build(i);
            }
            else if (_tuftMesh == null) _tuftMesh = GrassInstancedRenderer.BuildProceduralLowPolyTuftMesh();
            if (_matrixBatches.Count == 0)
            {
                _matrixBatches.Add(new Matrix4x4[MaxBatch]);
                _propBlocks.Add(new MaterialPropertyBlock());
                _batchCounts.Add(0);
            }
            if (grassMaterial == null)
            {
                Shader s = Shader.Find("CozyMow/GrassInstancedURP") ?? Shader.Find("Universal Render Pipeline/Lit");
                if (s != null) grassMaterial = new Material(s) { enableInstancing = true };
            }
            else grassMaterial.enableInstancing = true;

            if (_ssot == null) _ssot = EconomySSOT.LoadFromResources();
            if (initializeGrid && _tufts == null && _ssot != null) BuildTufts();
        }

        private void BuildTufts()
        {
            if (_v10Mode) { BuildV10Tufts(); return; }
            if (_ssot == null || _ssot.grass_system == null || _ssot.grass_system.plots == null) return;
            var gs = _ssot.grass_system;
            // Compute per-plot dense tuft grid strictly filling each plot's width/height (<= MaxBatch total!)
            float pitch = gs.grid_per_plot != null ? gs.grid_per_plot.pitch_px : 16f;
            float tierHp = GetTierHp(_grassLv);
            var list = new System.Collections.Generic.List<RanchGrassTuft>(MaxTotalTufts);
            var rng = new System.Random(20261206);

            for (int p = 0; p < gs.plots.Length; p++)
            {
                var plot = gs.plots[p];
                // Fill the plot edge-to-edge (zero留白): span the full w/h, then hard-clamp
                // jittered positions inside the plot rect so tufts touch the paths/fences.
                int cols = Mathf.Max(5, Mathf.FloorToInt(plot.w / pitch) + 1);
                int rows = Mathf.Max(5, Mathf.FloorToInt(plot.h / pitch) + 1);
                float spanW = (cols - 1) * pitch;
                float spanH = (rows - 1) * pitch;
                float ox = plot.x + (plot.w - spanW) * 0.5f;
                float oy = plot.y + (plot.h - spanH) * 0.5f;
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        if (list.Count >= MaxTotalTufts) break;
                        float jitterX = ((float)rng.NextDouble() - 0.5f) * pitch * 0.36f;
                        float jitterY = ((float)rng.NextDouble() - 0.5f) * pitch * 0.36f;
                        float px = ox + c * pitch + ((r % 2) * 4f - 2f) + jitterX;
                        float py = oy + r * pitch + jitterY;
                        px = Mathf.Clamp(px, plot.x, plot.x + plot.w);
                        py = Mathf.Clamp(py, plot.y, plot.y + plot.h);
                        list.Add(new RanchGrassTuft
                        {
                            PlotIndex = p,
                            WorldPos = RanchCoords.PxToWorld(px, py, 0.04f),
                            Hp = tierHp,
                            MaxHp = tierHp,
                            Damaged = false,
                            HitFlash = 0f,
                            HitCooldown = 0f,
                            VisualHeight = 1.0f,
                            CutPop = 0f,
                            StripeParity = (c / 3) & 1,
                            ScaleVariance = 0.88f + (float)rng.NextDouble() * 0.30f,
                            YawDeg = (float)rng.NextDouble() * 360f,
                            WindPhase = (float)rng.NextDouble() * 6.28318f
                        });
                    }
                }
            }
            _tufts = list.ToArray();
            _dirty = true;
        }

        private void BuildV10Tufts()
        {
            if (_ssot == null || _ssot.grass_system == null) return;
            _meadow?.Dispose();
            _meadow = null;
            float tierHp = GetTierHp(1);
            var list = new System.Collections.Generic.List<RanchGrassTuft>(MaxTotalTufts);
            var rng = new System.Random(20261226);

            // 按整块农田（合并 3 个 SubPlot 的完整矩形）均匀铺草，彻底消除旧版窄条 SubPlot_3 列数被截断到 18 导致下疏上密的缝隙！
            const int maxTuftsPerCrop = 960; // 严格 <= MaxBatch(1023)，保持每作物 1 DrawCall
            for (int g = 0; g < 3; g++)
            {
                bool hasAny = false;
                Bounds combined = default;
                for (int lv = 0; lv < 3; lv++)
                {
                    Bounds sb = _v10PlotBounds[g * 3 + lv];
                    if (sb.size.sqrMagnitude <= 0.01f) continue;
                    if (!hasAny) { combined = sb; hasAny = true; }
                    else combined.Encapsulate(sb);
                }

                if (hasAny)
                {
                    float w = Mathf.Max(0.5f, combined.size.x);
                    float d = Mathf.Max(0.5f, combined.size.z);
                    float idealPitch = Mathf.Max(0.36f, Mathf.Sqrt((w * d) / maxTuftsPerCrop));
                    int cols = Mathf.Max(4, Mathf.RoundToInt(w / idealPitch) + 1);
                    int rows = Mathf.Max(4, Mathf.RoundToInt(d / idealPitch) + 1);
                    while (cols * rows > maxTuftsPerCrop)
                    {
                        if (cols >= rows) cols--;
                        else rows--;
                    }
                    float stepX = w / Mathf.Max(1, cols - 1);
                    float stepZ = d / Mathf.Max(1, rows - 1);

                    for (int r = 0; r < rows; r++)
                    {
                        for (int c = 0; c < cols; c++)
                        {
                            if (list.Count >= MaxTotalTufts) break;
                            float x = Mathf.Lerp(combined.min.x + 0.14f, combined.max.x - 0.14f, cols <= 1 ? 0.5f : c / (float)(cols - 1));
                            float z = Mathf.Lerp(combined.min.z + 0.14f, combined.max.z - 0.14f, rows <= 1 ? 0.5f : r / (float)(rows - 1));
                            x += ((float)rng.NextDouble() - 0.5f) * stepX * 0.26f;
                            z += ((float)rng.NextDouble() - 0.5f) * stepZ * 0.26f;
                            x = Mathf.Clamp(x, combined.min.x + 0.06f, combined.max.x - 0.06f);
                            z = Mathf.Clamp(z, combined.min.z + 0.06f, combined.max.z - 0.06f);

                            int subPlotIdx = g * 3;
                            for (int lv = 0; lv < 3; lv++)
                            {
                                Bounds sb = _v10PlotBounds[g * 3 + lv];
                                if (x >= sb.min.x - 0.05f && x <= sb.max.x + 0.05f &&
                                    z >= sb.min.z - 0.05f && z <= sb.max.z + 0.05f)
                                {
                                    subPlotIdx = g * 3 + lv;
                                    break;
                                }
                            }

                            list.Add(new RanchGrassTuft
                            {
                                PlotIndex = subPlotIdx,
                                WorldPos = new Vector3(x, combined.center.y, z),
                                Hp = tierHp,
                                MaxHp = tierHp,
                                VisualHeight = 1f,
                                StripeParity = (c / 3) & 1,
                                ScaleVariance = 0.86f + (float)rng.NextDouble() * 0.30f,
                                YawDeg = (float)rng.NextDouble() * 360f,
                                WindPhase = (float)rng.NextDouble() * 6.28318f
                            });
                        }
                    }
                }
                _cropEnds[g] = list.Count;
            }
            // Wait until the starter stations and removable farm rocks have also been bound.
            _pendingMeadow = _v10PlotBounds[0].size.x > 0f && GameObject.Find(RanchV10Nodes.BindingRoot) != null;
            _tufts = list.ToArray();
            Array.Clear(LastHarvestCounts, 0, LastHarvestCounts.Length);
            _dirty = true;
        }

        public void SyncState(bool[] plotsUnlocked, int grassLv)
        {
            bool changed = ApplyPlotUnlockFlags(plotsUnlocked);
            grassLv = Mathf.Clamp(grassLv, 1, 5);
            if (_grassLv != grassLv)
            {
                _grassLv = grassLv;
                float newMax = GetTierHp(_grassLv);
                if (_tufts != null)
                {
                    for (int i = 0; i < _tufts.Length; i++)
                    {
                        float ratio = _tufts[i].MaxHp > 0f ? _tufts[i].Hp / _tufts[i].MaxHp : 1f;
                        _tufts[i].MaxHp = newMax;
                        _tufts[i].Hp = Mathf.Clamp(ratio * newMax, 0f, newMax);
                    }
                }
                changed = true;
            }
            if (changed) _dirty = true;
        }

        public void BoostAllTuftsPercent(float pct)
        {
            if (_tufts == null) return;
            for (int i = 0; i < _tufts.Length; i++)
            {
                _tufts[i].Hp = Mathf.Min(_tufts[i].MaxHp, _tufts[i].Hp + _tufts[i].MaxHp * pct);
            }
            _dirty = true;
        }

        public float GetTierHp(int lv)
        {
            if (_ssot?.grass_system?.tiers != null && lv >= 1 && lv <= _ssot.grass_system.tiers.Length)
                return _ssot.grass_system.tiers[lv - 1].hp;
            return 10f;
        }

        public float GetTierRegrow(int lv)
        {
            if (_ssot?.grass_system?.tiers != null && lv >= 1 && lv <= _ssot.grass_system.tiers.Length)
                return _ssot.grass_system.tiers[lv - 1].regrow_day_sec;
            return 130f;
        }

        public void TickRegrowth(float dt, bool isNight, int grassTalentLv)
        {
            if (_tufts == null || _ssot == null) return;
            if (_v10Mode && _useFarmTileGrowth)
            {
                bool anyTile = false;
                float nightMultTile = isNight ? 1.45f : 1f;
                for (int i = 0; i < _tufts.Length; i++)
                {
                    ref RanchGrassTuft g = ref _tufts[i];
                    if (g.HitCooldown > 0f) g.HitCooldown = Mathf.Max(0f, g.HitCooldown - dt);
                    if (g.SowLockTimer > 0f) g.SowLockTimer = Mathf.Max(0f, g.SowLockTimer - dt);
                    if (g.HitFlash > 0f) { g.HitFlash = Mathf.Max(0f, g.HitFlash - dt * 6.5f); anyTile = true; }
                    if (g.CutPop > 0f) { g.CutPop = Mathf.Max(0f, g.CutPop - dt * 7.5f); anyTile = true; }
                    if (g.EmergeDelay > 0f)
                    {
                        g.EmergeDelay = Mathf.Max(0f, g.EmergeDelay - dt);
                        anyTile = true;
                    }

                    if (g.FarmTileState == 3)
                    {
                        int grp = g.PlotIndex / 3;
                        float dur = grp == 0 ? 10.5f : (grp == 1 ? 14.5f : 18.5f);
                        g.FarmTileGrowth += (dt * nightMultTile) / dur;
                        if (g.FarmTileGrowth >= 1f)
                        {
                            g.FarmTileGrowth = 1f;
                            g.FarmTileState = 4;
                        }
                        anyTile = true;
                    }

                    // 平滑过渡每一株的高度与湿润色泽（播种萌芽 / 洒水变绿 / 生长拔高 / 割草收拢全无突兀瞬变）
                    float targetH;
                    float targetWater = 0f;
                    float hSpeed = 5.5f;
                    if (g.FarmTileState <= 1) { targetH = 0.62f; }
                    else if (g.FarmTileState == 2) { targetH = 0f; hSpeed = 16.0f; } // 割完丝滑收拢消失
                    else if (g.FarmTileState == 5) { targetH = g.EmergeDelay > 0f ? 0f : 0.11f; hSpeed = 3.8f; }
                    else if (g.FarmTileState == 6) { targetH = g.EmergeDelay > 0f ? 0.11f : 0.18f; targetWater = g.EmergeDelay > 0f ? 0f : 1f; hSpeed = 4.2f; }
                    else
                    {
                        float rawG = g.FarmTileState == 4 ? 1f : Mathf.Clamp01(g.FarmTileGrowth);
                        float phaseVar = (g.WindPhase / 6.28318f - 0.5f) * 0.12f;
                        float effG = g.FarmTileState == 4 ? 1f : Mathf.Clamp01(rawG + phaseVar * Mathf.Sin(rawG * Mathf.PI));
                        targetH = Mathf.Lerp(0.18f, 1.0f, effG);
                        targetWater = 1f;
                        hSpeed = 5.0f;
                    }

                    if (Mathf.Abs(g.VisualHeight - targetH) > 0.002f)
                    {
                        g.VisualHeight = Mathf.Lerp(g.VisualHeight, targetH, Mathf.Clamp01(dt * hSpeed));
                        if (Mathf.Abs(g.VisualHeight - targetH) <= 0.002f) g.VisualHeight = targetH;
                        anyTile = true;
                    }
                    if (Mathf.Abs(g.VisualWaterBlend - targetWater) > 0.004f)
                    {
                        g.VisualWaterBlend = Mathf.Lerp(g.VisualWaterBlend, targetWater, Mathf.Clamp01(dt * 4.5f));
                        if (Mathf.Abs(g.VisualWaterBlend - targetWater) <= 0.004f) g.VisualWaterBlend = targetWater;
                        anyTile = true;
                    }
                }
                if (anyTile) _dirty = true;
                return;
            }
            float tierHp = GetTierHp(_grassLv);
            float regrowSec = Mathf.Max(5f, GetTierRegrow(_grassLv));
            float nightMult = isNight ? _ssot.time_and_progression.night_dew_regrow_mult : 1f;
            float rate = (tierHp / regrowSec) * (1f + grassTalentLv * 0.15f) * nightMult;
            float matRatio = _ssot.grass_system.mature_harvest_hp_ratio;

            bool any = false;
            for (int i = 0; i < _tufts.Length; i++)
            {
                ref RanchGrassTuft g = ref _tufts[i];
                if (g.HitCooldown > 0f)
                {
                    g.HitCooldown = Mathf.Max(0f, g.HitCooldown - dt);
                }
                if (g.HitFlash > 0f)
                {
                    g.HitFlash = Mathf.Max(0f, g.HitFlash - dt * 6.5f);
                    any = true;
                }
                if (g.CutPop > 0f)
                {
                    g.CutPop = Mathf.Max(0f, g.CutPop - dt * 8.5f);
                    any = true;
                }
                if (g.Hp < g.MaxHp)
                {
                    g.Hp = Mathf.Min(g.MaxHp, g.Hp + rate * dt);
                    any = true;
                }

                float targetH = ComputeTargetHeight(in g, matRatio);
                if (Mathf.Abs(g.VisualHeight - targetH) > 0.004f)
                {
                    float speed = targetH < g.VisualHeight ? 20f : 6.5f;
                    g.VisualHeight = Mathf.Lerp(g.VisualHeight, targetH, Mathf.Clamp01(dt * speed));
                    if (Mathf.Abs(g.VisualHeight - targetH) <= 0.004f) g.VisualHeight = targetH;
                    any = true;
                }
            }
            if (any) _dirty = true;
        }

        private float ComputeTargetHeight(in RanchGrassTuft g, float matRatio)
        {
            if (!IsPlotUnlocked(g.PlotIndex)) return 0.72f;
            float ratio = g.MaxHp > 0f ? Mathf.Clamp01(g.Hp / g.MaxHp) : 0f;
            if (ratio <= 0.10f) return 0.14f;
            if (ratio >= matRatio) return 1.0f;
            return ratio > 0.4f ? 0.58f : 0.34f;
        }

        public void PushMowerTrample(Vector3 worldPos, bool active, bool cargoFull)
        {
            if (!active)
            {
                Shader.SetGlobalVector(MowerBendParamsId, Vector4.zero);
                Shader.SetGlobalVector(MowerBladeParamsId, Vector4.zero);
                return;
            }
            Shader.SetGlobalVector(MowerPosId, new Vector4(worldPos.x, worldPos.y, worldPos.z, cargoFull ? 1f : 0f));
            Shader.SetGlobalVector(MowerBendParamsId, new Vector4(cargoFull ? 1.95f : 1.50f, cargoFull ? 1.18f : 0.85f, 0f, 0f));
        }

        public void PushMowerBladeRipple(Vector3 bladeWorldPos, float bladeRadius, float wavePhase01, float strength, float swirlStrength = 0f, float spinAngleRad = 0f)
        {
            if ((strength <= 0.001f && swirlStrength <= 0.001f) || bladeRadius <= 0.01f)
            {
                Shader.SetGlobalVector(MowerBladeParamsId, Vector4.zero);
                return;
            }
            Shader.SetGlobalVector(MowerBladePosId, new Vector4(bladeWorldPos.x, bladeWorldPos.y, bladeWorldPos.z, Mathf.Clamp01(wavePhase01)));
            Shader.SetGlobalVector(MowerBladeParamsId, new Vector4(bladeRadius, strength, swirlStrength, spinAngleRad));
        }

        /// <summary>
        /// Cuts mature tufts (>= 75% HP or already damaged) within worldRadiusMeters on unlocked plots only,
        /// enforcing Option C 3-hit hard cap. Returns number of tufts fully harvested.
        /// </summary>
        public int MowCircle(Vector3 center, float worldRadiusMeters, float rawAtk, out int hitCount)
        {
            return MowCircle(center, worldRadiusMeters, rawAtk, out hitCount, out _);
        }

        public int MowCircle(Vector3 center, float worldRadiusMeters, float rawAtk, out int hitCount, out int cutPlotMask)
        {
            return MowCircleInternal(center, worldRadiusMeters, rawAtk, 0f, out hitCount, out cutPlotMask);
        }

        /// <summary>
        /// Continuous zero-lag mowing sweep: newly touched tufts slice immediately on contact,
        /// while per-tuft HitCooldown enforces SSOT tick_sec on multi-hit tufts.
        /// </summary>
        public int MowCircleContinuous(Vector3 center, float worldRadiusMeters, float rawAtk, float perTuftCooldown, out int hitCount, out int cutPlotMask)
        {
            return MowCircleInternal(center, worldRadiusMeters, rawAtk, perTuftCooldown, out hitCount, out cutPlotMask);
        }

        private int MowCircleInternal(Vector3 center, float worldRadiusMeters, float rawAtk, float perTuftCooldown, out int hitCount, out int cutPlotMask)
        {
            hitCount = 0;
            cutPlotMask = 0;
            int cutCount = 0;
            Array.Clear(LastHarvestCounts, 0, LastHarvestCounts.Length);
            if (_tufts == null || _ssot == null) return 0;

            float matRatio = _ssot.grass_system.mature_harvest_hp_ratio;
            int maxHits = Mathf.Max(1, _ssot.grass_system.max_hits_hard_cap);
            float radSq = worldRadiusMeters * worldRadiusMeters;
            Color tipCol = TierTipColors[Mathf.Clamp(_grassLv - 1, 0, TierTipColors.Length - 1)];

            for (int i = 0; i < _tufts.Length; i++)
            {
                ref RanchGrassTuft g = ref _tufts[i];
                if (_v10Mode && _useFarmTileGrowth)
                {
                    // 严格遵守：植物必须 100% 完全成熟 (FarmTileState == 4) 且整块田已进入收割阶段，才能挥镰收割！
                    int grpT = g.PlotIndex / 3;
                    if (g.FarmTileState != 4 || (_allowHarvestGroupMask & (1 << grpT)) == 0) continue;
                    if (perTuftCooldown > 0f && g.HitCooldown > 0f) continue;
                    float dxT = g.WorldPos.x - center.x;
                    float dzT = g.WorldPos.z - center.z;
                    if (dxT * dxT + dzT * dzT > radSq) continue;

                    g.FarmTileState = 2; // 回到空耕地，等整片田收割完毕后重新播种
                    g.FarmTileGrowth = 0f;
                    g.SowLockTimer = 0.85f;
                    g.HitFlash = 1f;
                    g.CutPop = 1f;
                    if (perTuftCooldown > 0f) g.HitCooldown = perTuftCooldown;
                    hitCount++;
                    cutCount++;
                    if (g.PlotIndex >= 0 && g.PlotIndex < 31) cutPlotMask |= (1 << g.PlotIndex);
                    if (g.PlotIndex >= 0 && g.PlotIndex < LastHarvestCounts.Length) LastHarvestCounts[g.PlotIndex]++;
                    OnTuftDamaged?.Invoke(g.WorldPos, CropTips[Mathf.Clamp(grpT, 0, CropTips.Length - 1)], true);
                    continue;
                }
                if (!IsPlotUnlocked(g.PlotIndex)) continue;
                if (g.Hp <= 0.05f) continue;
                if (perTuftCooldown > 0f && g.HitCooldown > 0f) continue;

                float dx = g.WorldPos.x - center.x;
                float dz = g.WorldPos.z - center.z;
                if (dx * dx + dz * dz > radSq) continue;

                if (g.Hp >= g.MaxHp * matRatio || g.Damaged)
                {
                    float effDmg = Mathf.Max(rawAtk, Mathf.Ceil(g.MaxHp / maxHits));
                    g.Hp = Mathf.Max(0f, g.Hp - effDmg);
                    g.Damaged = g.Hp > 0.05f;
                    g.HitFlash = 1f;
                    g.CutPop = 1f;
                    if (perTuftCooldown > 0f) g.HitCooldown = perTuftCooldown;
                    hitCount++;
                    bool wasCut = g.Hp <= 0.05f;
                    if (wasCut)
                    {
                        g.Hp = 0f;
                        g.Damaged = false;
                        cutCount++;
                        if (g.PlotIndex >= 0 && g.PlotIndex < 31)
                            cutPlotMask |= (1 << g.PlotIndex);
                    }
                    if (wasCut && g.PlotIndex >= 0 && g.PlotIndex < LastHarvestCounts.Length)
                        LastHarvestCounts[g.PlotIndex]++;
                    Color harvestTip = _v10Mode ? CropTips[g.PlotIndex / 3] : tipCol;
                    OnTuftDamaged?.Invoke(g.WorldPos, harvestTip, wasCut);
                }
            }

            if (hitCount > 0) _dirty = true;
            return cutCount;
        }

        /// <summary>Counts mature cuttable tufts near a world circle (for full-bin feedback without cutting).</summary>
        public bool HasMatureTuftInCircle(Vector3 center, float worldRadiusMeters)
        {
            if (_tufts == null || _ssot == null) return false;
            float matRatio = _ssot.grass_system.mature_harvest_hp_ratio;
            float radSq = worldRadiusMeters * worldRadiusMeters;
            for (int i = 0; i < _tufts.Length; i++)
            {
                ref RanchGrassTuft g = ref _tufts[i];
                if (_v10Mode && _useFarmTileGrowth)
                {
                    int grpT = g.PlotIndex / 3;
                    if (g.FarmTileState != 4 || (_allowHarvestGroupMask & (1 << grpT)) == 0) continue;
                    float dxT = g.WorldPos.x - center.x;
                    float dzT = g.WorldPos.z - center.z;
                    if (dxT * dxT + dzT * dzT <= radSq) return true;
                    continue;
                }
                if (!IsPlotUnlocked(g.PlotIndex)) continue;
                if (g.Hp < g.MaxHp * matRatio && !g.Damaged) continue;
                float dx = g.WorldPos.x - center.x;
                float dz = g.WorldPos.z - center.z;
                if (dx * dx + dz * dz <= radSq) return true;
            }
            return false;
        }

        public int FindNearestMatureTuft(Vector3 fromPos) => FindNearestMatureTuft(fromPos, -1);

        public int FindNearestMatureTuft(Vector3 fromPos, int cropGroup)
        {
            if (_tufts == null || _ssot == null) return -1;
            float matRatio = _ssot.grass_system.mature_harvest_hp_ratio;
            int best = -1;
            float bestSq = float.MaxValue;
            for (int i = 0; i < _tufts.Length; i++)
            {
                ref RanchGrassTuft g = ref _tufts[i];
                if (_v10Mode && _useFarmTileGrowth)
                {
                    int grpT = g.PlotIndex / 3;
                    if (cropGroup >= 0 && grpT != cropGroup) continue;
                    if (g.FarmTileState != 4 || (_allowHarvestGroupMask & (1 << grpT)) == 0) continue;
                    float dxT = g.WorldPos.x - fromPos.x;
                    float dzT = g.WorldPos.z - fromPos.z;
                    float dSqT = dxT * dxT + dzT * dzT;
                    if (dSqT < bestSq) { bestSq = dSqT; best = i; }
                    continue;
                }
                if (!IsPlotUnlocked(g.PlotIndex)) continue;
                if (cropGroup >= 0 && g.PlotIndex / 3 != cropGroup) continue;
                if (g.Hp < g.MaxHp * matRatio && !g.Damaged) continue;
                float dx = g.WorldPos.x - fromPos.x;
                float dz = g.WorldPos.z - fromPos.z;
                float dSq = dx * dx + dz * dz;
                if (dSq < bestSq) { bestSq = dSq; best = i; }
            }
            return best;
        }

        public bool DamageTuftByHelper(int tuftIdx, float helperAtk)
        {
            if (_tufts == null || tuftIdx < 0 || tuftIdx >= _tufts.Length) return false;
            ref RanchGrassTuft g = ref _tufts[tuftIdx];
            if (!IsPlotUnlocked(g.PlotIndex)) return false;
            if (g.Hp <= 0.05f) return false;
            int maxHits = Mathf.Max(1, _ssot.grass_system.max_hits_hard_cap);
            float effDmg = Mathf.Max(helperAtk, Mathf.Ceil(g.MaxHp / maxHits));
            g.Hp = Mathf.Max(0f, g.Hp - effDmg);
            g.Damaged = g.Hp > 0.05f;
            g.HitFlash = 1f;
            g.CutPop = 1f;
            _dirty = true;
            if (g.Hp <= 0.05f)
            {
                g.Hp = 0f;
                g.Damaged = false;
                if (g.PlotIndex >= 0 && g.PlotIndex < LastHarvestCounts.Length) LastHarvestCounts[g.PlotIndex]++;
                OnTuftDamaged?.Invoke(g.WorldPos, _v10Mode ? CropTips[g.PlotIndex / 3] : TierTipColors[_grassLv - 1], true);
                return true;
            }
            return false;
        }

        private void LateUpdate()
        {
            DrawAllBatches(null);
        }

        public void DrawAllBatches(Camera targetCamera)
        {
            EnsureInit();
            if (_tufts == null || grassMaterial == null) return;
            if (_v10Mode && _pendingMeadow)
            {
                _pendingMeadow = false;
                if (_meadow == null) _meadow = new RanchMeadow(_v10PlotBounds);
            }
            if (_v10Mode) _meadow?.Draw(targetCamera);

            if (_dirty)
            {
                RebuildBatch();
                _dirty = false;
            }

            for (int b = 0; b < _batchCounts.Count; b++)
            {
                int cnt = _batchCounts[b];
                if (cnt <= 0) continue;
                Graphics.DrawMeshInstanced(
                    _v10Mode ? _cropMeshes[b] : _tuftMesh, 0, grassMaterial, _matrixBatches[b], cnt, _propBlocks[b],
                    UnityEngine.Rendering.ShadowCastingMode.Off, true, 0, targetCamera);
            }
        }

        private void RebuildBatch()
        {
            int lvIdx = Mathf.Clamp(_grassLv - 1, 0, TierBaseColors.Length - 1);
            Color baseC = TierBaseColors[lvIdx];
            Color tipC = TierTipColors[lvIdx];
            float matRatio = _ssot != null ? _ssot.grass_system.mature_harvest_hp_ratio : 0.75f;

            int numBatches = _v10Mode ? _cropMeshes.Length : Mathf.Max(1, Mathf.CeilToInt(_tufts.Length / (float)MaxBatch));
            while (_matrixBatches.Count < numBatches)
            {
                _matrixBatches.Add(new Matrix4x4[MaxBatch]);
                _propBlocks.Add(new MaterialPropertyBlock());
                _batchCounts.Add(0);
            }
            for (int b = 0; b < _batchCounts.Count; b++) _batchCounts[b] = 0;

            int start = 0;
            for (int b = 0; b < numBatches; b++)
            {
                int cnt = 0;
                Matrix4x4[] mats = _matrixBatches[b];
                int end = _v10Mode ? _cropEnds[b] : _tufts.Length;
                for (int i = start; i < end && cnt < MaxBatch; i++)
                {
                    ref RanchGrassTuft g = ref _tufts[i];

                    if (_v10Mode && _useFarmTileGrowth)
                    {
                        // 高度平滑收拢至 0.008 以下才隐藏（割草时呈现丝滑收拢，播种后从 0 慢慢长出来，绝不突兀瞬现！）
                        float tileVisH = g.VisualHeight;
                        if (g.FarmTileState == 2 && tileVisH <= 0.01f) continue;
                        if ((g.FarmTileState == 5 || g.FarmTileState == 6) && tileVisH <= 0.006f) continue;

                        float sTile = tuftBaseScale * g.ScaleVariance;
                        // 刚萌芽时水平也跟着微微舒展长大（0.45 → 1.0），彻底消除“小矮胖突兀出现”
                        float widthGrow = Mathf.Clamp01(0.45f + tileVisH * 2.2f);
                        float popTile = 1f + g.CutPop * 0.22f;
                        mats[cnt] = Matrix4x4.TRS(g.WorldPos, Quaternion.Euler(0f, g.YawDeg, 0f),
                            new Vector3(sTile * widthGrow * popTile, sTile * tuftHeightRatio, sTile * widthGrow * popTile));

                        if (g.FarmTileState <= 1)
                        {
                            _baseColors[cnt] = LockedBase.linear;
                            _tipColors[cnt] = LockedTip.linear;
                            _heights[cnt] = 0.34f + 0.13f * g.ScaleVariance;
                        }
                        else if (g.FarmTileState == 5 || g.FarmTileState == 6)
                        {
                            // 干黄种子芽 → 水润嫩绿芽（按 VisualWaterBlend 平滑渐变）
                            Color dryBase = new Color(0.56f, 0.44f, 0.18f, 1f);
                            Color dryTip = new Color(0.84f, 0.72f, 0.30f, 1f);
                            Color wetBase = new Color(0.18f, 0.56f, 0.24f, 1f);
                            Color wetTip = new Color(0.42f, 0.88f, 0.48f, 1f);
                            float wb = Mathf.Clamp01(g.VisualWaterBlend);
                            _baseColors[cnt] = Color.Lerp(dryBase, wetBase, wb).linear;
                            _tipColors[cnt] = Color.Lerp(dryTip, wetTip, wb).linear;
                            _heights[cnt] = Mathf.Max(0.01f, tileVisH);
                        }
                        else
                        {
                            float rawG = g.FarmTileState == 4 ? 1f : Mathf.Clamp01(g.FarmTileGrowth);
                            float phaseVar = (g.WindPhase / 6.28318f - 0.5f) * 0.12f;
                            float effG = g.FarmTileState == 4 ? 1f : Mathf.Clamp01(rawG + phaseVar * Mathf.Sin(rawG * Mathf.PI));

                            Color sproutBase = new Color(0.20f, 0.57f, 0.22f, 1f);
                            Color sproutTip = new Color(0.46f, 0.87f, 0.38f, 1f);
                            float ripenT = Mathf.SmoothStep(0.22f, 1.0f, effG);
                            Color bc = Color.Lerp(sproutBase, CropRoots[b], ripenT);
                            Color tc = Color.Lerp(sproutTip, CropTips[b], ripenT);

                            float tint = 0.93f + 0.07f * g.WindPhase / 6.28318f
                                + 0.06f * Mathf.Sin(g.WorldPos.x * 1.6f + g.WorldPos.z * 0.83f);
                            tc *= tint;
                            bc *= tint;
                            if (g.HitFlash > 0.15f)
                            {
                                bc = Color.Lerp(bc, Color.white, g.HitFlash * 0.45f);
                                tc = Color.Lerp(tc, Color.white, g.HitFlash * 0.85f);
                            }
                            _baseColors[cnt] = bc.linear;
                            _tipColors[cnt] = tc.linear;
                            _heights[cnt] = Mathf.Max(0.01f, tileVisH);
                        }
                        _phases[cnt] = g.WindPhase;
                        cnt++;
                        continue;
                    }

                    float ratio = g.MaxHp > 0f ? Mathf.Clamp01(g.Hp / g.MaxHp) : 0f;
                    float s = tuftBaseScale * g.ScaleVariance;
                    float popFlare = 1f + g.CutPop * 0.22f;
                    mats[cnt] = Matrix4x4.TRS(g.WorldPos, Quaternion.Euler(0f, g.YawDeg, 0f), new Vector3(s * popFlare, s * tuftHeightRatio, s * popFlare));

                    float targetH = ComputeTargetHeight(in g, matRatio);
                    float visH = g.VisualHeight > 0.01f ? g.VisualHeight : targetH;

                    if (!IsPlotUnlocked(g.PlotIndex))
                    {
                        _baseColors[cnt] = LockedBase.linear;
                        _tipColors[cnt] = LockedTip.linear;
                        _heights[cnt] = 0.72f;
                    }
                    else if (ratio <= 0.10f)
                    {
                        // Freshly mowed stadium lawn stripe contrast (±7% brightness by column band)
                        float stripe = g.StripeParity == 0 ? 1.07f : 0.93f;
                        Color sb = new Color(StubbleBase.r * stripe, StubbleBase.g * stripe, StubbleBase.b * stripe, 1f);
                        Color st = new Color(StubbleTip.r * stripe, StubbleTip.g * stripe, StubbleTip.b * stripe, 1f);
                        if (g.HitFlash > 0.12f)
                        {
                            st = Color.Lerp(st, Color.white, g.HitFlash * 0.55f);
                        }
                        _baseColors[cnt] = sb.linear;
                        _tipColors[cnt] = st.linear;
                        _heights[cnt] = Mathf.Max(0.14f, visH);
                    }
                    else
                    {
                        bool mature = ratio >= matRatio;
                        Color plotBase = _v10Mode ? CropRoots[b] : baseC;
                        Color plotTip = _v10Mode ? CropTips[b] : tipC;
                        Color bc = g.HitFlash > 0.15f ? Color.Lerp(plotBase, Color.white, g.HitFlash * 0.45f) : plotBase;
                        Color tc = g.HitFlash > 0.15f ? Color.Lerp(plotTip, Color.white, g.HitFlash * 0.85f) : (mature ? plotTip : Color.Lerp(plotTip, StubbleTip, 0.35f));
                        if (_v10Mode)
                        {
                            // Broad ripening patches plus a stable, subtler variation per plant.
                            float tint = 0.93f + 0.07f * g.WindPhase / 6.28318f
                                + 0.06f * Mathf.Sin(g.WorldPos.x * 1.6f + g.WorldPos.z * 0.83f);
                            tc *= tint;
                            bc *= tint;
                        }
                        _baseColors[cnt] = bc.linear;
                        _tipColors[cnt] = tc.linear;
                        _heights[cnt] = Mathf.Max(0.14f, visH);
                    }
                    _phases[cnt] = g.WindPhase;
                    cnt++;
                }
                start = _v10Mode ? end : (start + cnt);
                _batchCounts[b] = cnt;
                var pb = _propBlocks[b];
                pb.Clear();
                if (cnt > 0)
                {
                    pb.SetVectorArray(BaseColorId, _baseColors);
                    pb.SetVectorArray(TipColorId, _tipColors);
                    pb.SetFloatArray(HeightScaleId, _heights);
                    pb.SetFloatArray(WindPhaseId, _phases);
                }
            }
        }
    }
}
