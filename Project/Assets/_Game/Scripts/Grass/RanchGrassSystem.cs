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
        private int _grassLv = 1;
        /// <summary>最近一次割草按 SubPlot 分布的收获数，供 V10 背包按作物类型结算；数组预分配，无每帧 GC。</summary>
        public readonly int[] LastHarvestCounts = new int[RanchV10Rules.CropPlotCount];
        private Mesh _tuftMesh;
        private RanchMeadow _meadow;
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
        private static readonly Color LockedBase = new Color(0.24f, 0.32f, 0.22f, 1f);
        private static readonly Color LockedTip = new Color(0.42f, 0.50f, 0.36f, 1f);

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
            // Show the same crop meshes and anchor bounds in Scene view as in gameplay.
            if (!Application.isPlaying && GameObject.Find(RanchV10Nodes.BindingRoot) != null)
            {
                var nodes = new RanchV10Nodes();
                nodes.Resolve();
                var active = new bool[RanchV10Rules.CropPlotCount];
                for (int i = 0; i < active.Length; i++)
                    active[i] = nodes.SubPlots[i] != null && nodes.SubPlots[i].gameObject.activeInHierarchy;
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

        public bool IsPlotUnlocked(int plotIndex)
        {
            if (plotIndex == 0) return true;
            if (plotIndex < 0 || plotIndex >= _plotsUnlocked.Length) return false;
            return _plotsUnlocked[plotIndex];
        }

        public bool IsWorldPosInUnlockedPlot(Vector3 worldPos, float marginMeters = 0.40f)
        {
            if (_v10Mode)
            {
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
            float pitch = Mathf.Max(0.34f, RanchCoords.PxToMeters(_ssot.grass_system.grid_per_plot != null ? _ssot.grass_system.grid_per_plot.pitch_px : 16f));
            var list = new System.Collections.Generic.List<RanchGrassTuft>(MaxTotalTufts);
            var rng = new System.Random(20261226);
            for (int p = 0; p < _v10PlotBounds.Length; p++)
            {
                Bounds b = _v10PlotBounds[p];
                int cols = Mathf.Clamp(Mathf.FloorToInt(b.size.x / pitch) + 1, 4, 18);
                int rows = Mathf.Clamp(Mathf.FloorToInt(b.size.z / pitch) + 1, 4, 18);
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        if (list.Count >= MaxTotalTufts) break;
                        float x = Mathf.Lerp(b.min.x + 0.12f, b.max.x - 0.12f, cols <= 1 ? 0.5f : c / (float)(cols - 1));
                        float z = Mathf.Lerp(b.min.z + 0.12f, b.max.z - 0.12f, rows <= 1 ? 0.5f : r / (float)(rows - 1));
                        x += ((float)rng.NextDouble() - 0.5f) * pitch * 0.28f;
                        z += ((float)rng.NextDouble() - 0.5f) * pitch * 0.28f;
                        x = Mathf.Clamp(x, b.min.x + 0.06f, b.max.x - 0.06f);
                        z = Mathf.Clamp(z, b.min.z + 0.06f, b.max.z - 0.06f);
                        list.Add(new RanchGrassTuft
                        {
                            PlotIndex = p,
                            WorldPos = new Vector3(x, b.center.y, z),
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
                // At most 3 * 18 * 18 = 972 tufts per crop, below the 1023 instance limit.
                _cropEnds[p / 3] = list.Count;
            }
            if (_v10PlotBounds[0].size.x > 0f && GameObject.Find(RanchV10Nodes.BindingRoot) != null)
                _meadow = new RanchMeadow(_v10PlotBounds);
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
                start += cnt;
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
