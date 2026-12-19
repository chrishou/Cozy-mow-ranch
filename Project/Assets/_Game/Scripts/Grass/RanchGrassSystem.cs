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

        [SerializeField] private Material grassMaterial;
        [SerializeField] private float tuftBaseScale = 1.48f;
        [SerializeField] private float tuftHeightRatio = 0.66f;

        private EconomySSOT _ssot;
        private RanchGrassTuft[] _tufts;
        private int _grassLv = 1;
        private Mesh _tuftMesh;
        private bool _dirty = true;

        // Pre-allocated zero-GC instancing buffers
        private readonly Matrix4x4[] _matrices = new Matrix4x4[MaxBatch];
        private readonly Vector4[] _baseColors = new Vector4[MaxBatch];
        private readonly Vector4[] _tipColors = new Vector4[MaxBatch];
        private readonly float[] _heights = new float[MaxBatch];
        private readonly float[] _phases = new float[MaxBatch];
        private MaterialPropertyBlock _propBlock;
        private int _drawCount;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int TipColorId = Shader.PropertyToID("_TipColor");
        private static readonly int HeightScaleId = Shader.PropertyToID("_HeightScale");
        private static readonly int WindPhaseId = Shader.PropertyToID("_WindPhase");
        private static readonly int MowerPosId = Shader.PropertyToID("_MowerPos");
        private static readonly int MowerBendParamsId = Shader.PropertyToID("_MowerBendParams");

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
        private static readonly Color StubbleBase = new Color(0.32f, 0.46f, 0.20f, 1f);
        private static readonly Color StubbleTip = new Color(0.54f, 0.68f, 0.32f, 1f);

        public RanchGrassTuft[] Tufts => _tufts;
        public int GrassLv => _grassLv;
        public event Action<Vector3, Color, bool> OnTuftDamaged;

        public void SetMaterial(Material mat) => grassMaterial = mat;

        private void OnEnable()
        {
            EnsureInit();
        }

        public void InitializeFromSSOT(EconomySSOT ssot, bool[] plotsUnlocked, int grassLv)
        {
            _ssot = ssot;
            // plotsUnlocked is a legacy API parameter; all Stage 1 plots are always active.
            _grassLv = Mathf.Clamp(grassLv, 1, 5);
            EnsureInit();
            BuildTufts();
        }

        private void EnsureInit()
        {
            if (_tuftMesh == null) _tuftMesh = GrassInstancedRenderer.BuildProceduralLowPolyTuftMesh();
            if (_propBlock == null) _propBlock = new MaterialPropertyBlock();
            if (grassMaterial == null)
            {
                Shader s = Shader.Find("CozyMow/GrassInstancedURP") ?? Shader.Find("Universal Render Pipeline/Lit");
                if (s != null) grassMaterial = new Material(s) { enableInstancing = true };
            }
            else grassMaterial.enableInstancing = true;

            if (_ssot == null) _ssot = EconomySSOT.LoadFromResources();
            if (_tufts == null && _ssot != null) BuildTufts();
        }

        private void BuildTufts()
        {
            if (_ssot == null || _ssot.grass_system == null || _ssot.grass_system.plots == null) return;
            var gs = _ssot.grass_system;
            // Compute per-plot dense tuft grid strictly filling each plot's width/height (<= MaxBatch total!)
            float pitch = gs.grid_per_plot != null ? gs.grid_per_plot.pitch_px : 26f;
            float tierHp = GetTierHp(_grassLv);
            var list = new System.Collections.Generic.List<RanchGrassTuft>(768);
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
                        if (list.Count >= MaxBatch) break;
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

        public void SyncState(bool[] plotsUnlocked, int grassLv)
        {
            bool changed = false;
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

            bool any = false;
            for (int i = 0; i < _tufts.Length; i++)
            {
                if (_tufts[i].HitFlash > 0f)
                {
                    _tufts[i].HitFlash = Mathf.Max(0f, _tufts[i].HitFlash - dt * 5f);
                    any = true;
                }
                if (_tufts[i].Hp < _tufts[i].MaxHp)
                {
                    _tufts[i].Hp = Mathf.Min(_tufts[i].MaxHp, _tufts[i].Hp + rate * dt);
                    any = true;
                }
            }
            if (any) _dirty = true;
        }

        public void PushMowerTrample(Vector3 worldPos, bool active, bool cargoFull)
        {
            if (!active)
            {
                Shader.SetGlobalVector(MowerBendParamsId, Vector4.zero);
                return;
            }
            Shader.SetGlobalVector(MowerPosId, new Vector4(worldPos.x, worldPos.y, worldPos.z, cargoFull ? 1f : 0f));
            Shader.SetGlobalVector(MowerBendParamsId, new Vector4(cargoFull ? 1.85f : 1.50f, cargoFull ? 1.1f : 0.85f, 0f, 0f));
        }

        /// <summary>
        /// Cuts mature tufts (>= 75% HP or already damaged) within worldRadiusMeters, enforcing Option C 3-hit hard cap.
        /// Returns number of tufts fully harvested.
        /// </summary>
        public int MowCircle(Vector3 center, float worldRadiusMeters, float rawAtk, out int hitCount)
        {
            hitCount = 0;
            int cutCount = 0;
            if (_tufts == null || _ssot == null) return 0;

            float matRatio = _ssot.grass_system.mature_harvest_hp_ratio;
            int maxHits = Mathf.Max(1, _ssot.grass_system.max_hits_hard_cap);
            float radSq = worldRadiusMeters * worldRadiusMeters;
            Color tipCol = TierTipColors[Mathf.Clamp(_grassLv - 1, 0, TierTipColors.Length - 1)];

            for (int i = 0; i < _tufts.Length; i++)
            {
                ref RanchGrassTuft g = ref _tufts[i];
                if (g.Hp <= 0.05f) continue;

                float dx = g.WorldPos.x - center.x;
                float dz = g.WorldPos.z - center.z;
                if (dx * dx + dz * dz > radSq) continue;

                if (g.Hp >= g.MaxHp * matRatio || g.Damaged)
                {
                    float effDmg = Mathf.Max(rawAtk, Mathf.Ceil(g.MaxHp / maxHits));
                    g.Hp = Mathf.Max(0f, g.Hp - effDmg);
                    g.Damaged = g.Hp > 0.05f;
                    g.HitFlash = 1f;
                    hitCount++;
                    bool wasCut = g.Hp <= 0.05f;
                    if (wasCut)
                    {
                        g.Hp = 0f;
                        g.Damaged = false;
                        cutCount++;
                    }
                    OnTuftDamaged?.Invoke(g.WorldPos, tipCol, wasCut);
                }
            }

            if (hitCount > 0) _dirty = true;
            return cutCount;
        }

        public int FindNearestMatureTuft(Vector3 fromPos)
        {
            if (_tufts == null || _ssot == null) return -1;
            float matRatio = _ssot.grass_system.mature_harvest_hp_ratio;
            int best = -1;
            float bestSq = float.MaxValue;
            for (int i = 0; i < _tufts.Length; i++)
            {
                ref RanchGrassTuft g = ref _tufts[i];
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
            if (g.Hp <= 0.05f) return false;
            int maxHits = Mathf.Max(1, _ssot.grass_system.max_hits_hard_cap);
            float effDmg = Mathf.Max(helperAtk, Mathf.Ceil(g.MaxHp / maxHits));
            g.Hp = Mathf.Max(0f, g.Hp - effDmg);
            g.Damaged = g.Hp > 0.05f;
            g.HitFlash = 1f;
            _dirty = true;
            if (g.Hp <= 0.05f)
            {
                g.Hp = 0f;
                g.Damaged = false;
                OnTuftDamaged?.Invoke(g.WorldPos, TierTipColors[Mathf.Clamp(_grassLv - 1, 0, TierTipColors.Length - 1)], true);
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
            if (_tufts == null || _tuftMesh == null || grassMaterial == null) return;

            if (_dirty)
            {
                RebuildBatch();
                _dirty = false;
            }

            if (_drawCount > 0)
            {
                Graphics.DrawMeshInstanced(
                    _tuftMesh, 0, grassMaterial, _matrices, _drawCount, _propBlock,
                    UnityEngine.Rendering.ShadowCastingMode.Off, true, 0, targetCamera);
            }
        }

        private void RebuildBatch()
        {
            int lvIdx = Mathf.Clamp(_grassLv - 1, 0, TierBaseColors.Length - 1);
            Color baseC = TierBaseColors[lvIdx];
            Color tipC = TierTipColors[lvIdx];
            float matRatio = _ssot != null ? _ssot.grass_system.mature_harvest_hp_ratio : 0.75f;

            _drawCount = 0;
            for (int i = 0; i < _tufts.Length && _drawCount < MaxBatch; i++)
            {
                ref RanchGrassTuft g = ref _tufts[i];

                float ratio = g.MaxHp > 0f ? Mathf.Clamp01(g.Hp / g.MaxHp) : 0f;
                float s = tuftBaseScale * g.ScaleVariance;
                _matrices[_drawCount] = Matrix4x4.TRS(g.WorldPos, Quaternion.Euler(0f, g.YawDeg, 0f), new Vector3(s, s * tuftHeightRatio, s));

                if (ratio <= 0.10f)
                {
                    _baseColors[_drawCount] = StubbleBase.linear;
                    _tipColors[_drawCount] = StubbleTip.linear;
                    _heights[_drawCount] = 0.16f;
                }
                else
                {
                    bool mature = ratio >= matRatio;
                    float h = mature ? 1.0f : (ratio > 0.4f ? 0.58f : 0.34f);
                    Color b = g.HitFlash > 0.2f ? Color.Lerp(baseC, Color.white, 0.55f) : baseC;
                    Color t = g.HitFlash > 0.2f ? Color.white : (mature ? tipC : Color.Lerp(tipC, StubbleTip, 0.35f));
                    _baseColors[_drawCount] = b.linear;
                    _tipColors[_drawCount] = t.linear;
                    _heights[_drawCount] = h;
                }
                _phases[_drawCount] = g.WindPhase;
                _drawCount++;
            }

            _propBlock.Clear();
            if (_drawCount > 0)
            {
                _propBlock.SetVectorArray(BaseColorId, _baseColors);
                _propBlock.SetVectorArray(TipColorId, _tipColors);
                _propBlock.SetFloatArray(HeightScaleId, _heights);
                _propBlock.SetFloatArray(WindPhaseId, _phases);
            }
        }
    }
}
