using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace CozyMowRanch
{
    /// <summary>
    /// 编辑器可摆放的 GPU 实例化草簇地块：
    /// 严格遵守 agent.md WebGL 2.0 性能红线 —— 单株草 0 GameObject / 0 Collider，
    /// 通过 Graphics.DrawMeshInstanced 单批渲染（上限 1023 株），EditMode 实时预览，PlayMode 直接可割！
    /// </summary>
    [ExecuteAlways]
    public class PlacedGrassPatch : MonoBehaviour
    {
        public const int MaxTuftsPerPatch = 1023;
        public static readonly List<PlacedGrassPatch> ActivePatches = new List<PlacedGrassPatch>(16);

        [Header("Grass Patch Layout")]
        public Vector2 size = new Vector2(4f, 4f);
        [Range(0.28f, 1.2f)] public float tuftPitch = 0.52f;
        [Range(0, 2)] public int cropGroup = 0; // 0=嫩绿麦草, 1=翡翠三叶草, 2=紫花苜蓿
        public int randomSeed = 20261227;

        [Header("Grass Gameplay Stats")]
        public float maxHp = 10f;
        public float regrowSeconds = 25f;
        public float matureHarvestRatio = 0.75f;
        public float tuftBaseScale = 0.94f;
        public float tuftHeightRatio = 0.72f;
        public Material grassMaterial;

        private struct LocalTuft
        {
            public Vector3 localOffset;
            public float hp;
            public float maxHp;
            public bool damaged;
            public float hitFlash;
            public float hitCooldown;
            public float visualHeight;
            public float cutPop;
            public int stripeParity;
            public float scaleVar;
            public float yawDeg;
            public float windPhase;
        }

        private LocalTuft[] _tufts;
        private Mesh _tuftMesh;
        private Matrix4x4[] _matrices;
        private Vector4[] _baseColors;
        private Vector4[] _tipColors;
        private float[] _heights;
        private float[] _phases;
        private MaterialPropertyBlock _mpb;
        private bool _dirty = true;
        private bool _needsRebuild = true;

        private Vector3 _lastPos;
        private Quaternion _lastRot;
        private Vector2 _lastSize;
        private float _lastPitch;
        private int _lastCropGroup;
        private int _lastSeed;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int TipColorId = Shader.PropertyToID("_TipColor");
        private static readonly int HeightScaleId = Shader.PropertyToID("_HeightScale");
        private static readonly int WindPhaseId = Shader.PropertyToID("_WindPhase");

        private static readonly Color[] GroupBaseColors =
        {
            new Color(0.28f, 0.56f, 0.20f, 1f),
            new Color(0.14f, 0.48f, 0.24f, 1f),
            new Color(0.34f, 0.25f, 0.58f, 1f)
        };
        private static readonly Color[] GroupTipColors =
        {
            new Color(0.54f, 0.79f, 0.32f, 1f),
            new Color(0.42f, 0.88f, 0.54f, 1f),
            new Color(0.74f, 0.60f, 0.96f, 1f)
        };
        private static readonly Color StubbleBase = new Color(0.40f, 0.59f, 0.24f, 1f);
        private static readonly Color StubbleTip = new Color(0.66f, 0.84f, 0.39f, 1f);

        public int TuftCount => _tufts != null ? _tufts.Length : 0;

        public int EstimateTuftCount()
        {
            float sx = Mathf.Max(0.5f, size.x);
            float sz = Mathf.Max(0.5f, size.y);
            float p = Mathf.Max(0.28f, tuftPitch);
            int cols = Mathf.Max(2, Mathf.FloorToInt(sx / p) + 1);
            int rows = Mathf.Max(2, Mathf.FloorToInt(sz / p) + 1);
            return Mathf.Min(MaxTuftsPerPatch, cols * rows);
        }

        private void OnEnable()
        {
            if (!ActivePatches.Contains(this)) ActivePatches.Add(this);
            EnsureResources();
            _needsRebuild = true;
            _dirty = true;
        }

        private void OnDisable()
        {
            ActivePatches.Remove(this);
        }

        private void OnValidate()
        {
            size.x = Mathf.Max(0.6f, size.x);
            size.y = Mathf.Max(0.6f, size.y);
            tuftPitch = Mathf.Clamp(tuftPitch, 0.28f, 1.2f);
            maxHp = Mathf.Max(1f, maxHp);
            regrowSeconds = Mathf.Max(2f, regrowSeconds);
            _needsRebuild = true;
            _dirty = true;
        }

        public void RebuildTuftsNow()
        {
            EnsureResources();
            BuildTufts();
            _needsRebuild = false;
            _dirty = true;
        }

        private void EnsureResources()
        {
            if (_tuftMesh == null) _tuftMesh = GrassInstancedRenderer.BuildProceduralLowPolyTuftMesh();
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            if (_matrices == null)
            {
                _matrices = new Matrix4x4[MaxTuftsPerPatch];
                _baseColors = new Vector4[MaxTuftsPerPatch];
                _tipColors = new Vector4[MaxTuftsPerPatch];
                _heights = new float[MaxTuftsPerPatch];
                _phases = new float[MaxTuftsPerPatch];
            }
            if (grassMaterial == null)
            {
                Shader sh = Shader.Find("CozyMow/GrassInstancedURP") ?? Shader.Find("Universal Render Pipeline/Lit");
                if (sh != null) grassMaterial = new Material(sh) { enableInstancing = true };
            }
            else
            {
                grassMaterial.enableInstancing = true;
            }
        }

        private void BuildTufts()
        {
            float sx = Mathf.Max(0.6f, size.x);
            float sz = Mathf.Max(0.6f, size.y);
            float p = Mathf.Max(0.28f, tuftPitch);
            int cols = Mathf.Clamp(Mathf.FloorToInt(sx / p) + 1, 2, 48);
            int rows = Mathf.Clamp(Mathf.FloorToInt(sz / p) + 1, 2, 48);
            int count = Mathf.Min(MaxTuftsPerPatch, cols * rows);

            var rng = new System.Random(randomSeed);
            _tufts = new LocalTuft[count];
            int idx = 0;
            for (int r = 0; r < rows && idx < count; r++)
            {
                float tz = rows <= 1 ? 0f : Mathf.Lerp(-sz * 0.5f + 0.12f, sz * 0.5f - 0.12f, r / (float)(rows - 1));
                for (int c = 0; c < cols && idx < count; c++)
                {
                    float tx = cols <= 1 ? 0f : Mathf.Lerp(-sx * 0.5f + 0.12f, sx * 0.5f - 0.12f, c / (float)(cols - 1));
                    tx += ((float)rng.NextDouble() - 0.5f) * p * 0.28f;
                    tz += ((float)rng.NextDouble() - 0.5f) * p * 0.28f;
                    tx = Mathf.Clamp(tx, -sx * 0.5f, sx * 0.5f);
                    tz = Mathf.Clamp(tz, -sz * 0.5f, sz * 0.5f);

                    _tufts[idx++] = new LocalTuft
                    {
                        localOffset = new Vector3(tx, 0.04f, tz),
                        hp = maxHp,
                        maxHp = maxHp,
                        visualHeight = 1f,
                        stripeParity = (c / 3) & 1,
                        scaleVar = 0.86f + (float)rng.NextDouble() * 0.30f,
                        yawDeg = (float)rng.NextDouble() * 360f,
                        windPhase = (float)rng.NextDouble() * 6.28318f
                    };
                }
            }

            _lastSize = size;
            _lastPitch = tuftPitch;
            _lastCropGroup = cropGroup;
            _lastSeed = randomSeed;
            _lastPos = transform.position;
            _lastRot = transform.rotation;
        }

        private void Update()
        {
            if (_needsRebuild || _tufts == null ||
                (_lastSize - size).sqrMagnitude > 0.0001f ||
                Mathf.Abs(_lastPitch - tuftPitch) > 0.001f ||
                _lastSeed != randomSeed)
            {
                BuildTufts();
                _needsRebuild = false;
                _dirty = true;
            }
            if (_lastCropGroup != cropGroup ||
                (_lastPos - transform.position).sqrMagnitude > 0.00001f ||
                Quaternion.Angle(_lastRot, transform.rotation) > 0.05f)
            {
                _lastCropGroup = cropGroup;
                _lastPos = transform.position;
                _lastRot = transform.rotation;
                _dirty = true;
            }

            if (!Application.isPlaying || _tufts == null) return;
            float dt = Time.deltaTime;
            float regrowRate = maxHp / Mathf.Max(2f, regrowSeconds);
            bool any = false;

            for (int i = 0; i < _tufts.Length; i++)
            {
                ref LocalTuft g = ref _tufts[i];
                if (g.hitCooldown > 0f) g.hitCooldown = Mathf.Max(0f, g.hitCooldown - dt);
                if (g.hitFlash > 0f) { g.hitFlash = Mathf.Max(0f, g.hitFlash - dt * 6.5f); any = true; }
                if (g.cutPop > 0f) { g.cutPop = Mathf.Max(0f, g.cutPop - dt * 8.5f); any = true; }
                if (g.hp < g.maxHp) { g.hp = Mathf.Min(g.maxHp, g.hp + regrowRate * dt); any = true; }

                float ratio = g.maxHp > 0f ? Mathf.Clamp01(g.hp / g.maxHp) : 0f;
                float targetH = ratio <= 0.10f ? 0.14f : (ratio >= matureHarvestRatio ? 1f : (ratio > 0.4f ? 0.58f : 0.34f));
                if (Mathf.Abs(g.visualHeight - targetH) > 0.004f)
                {
                    float speed = targetH < g.visualHeight ? 20f : 6.5f;
                    g.visualHeight = Mathf.Lerp(g.visualHeight, targetH, Mathf.Clamp01(dt * speed));
                    any = true;
                }
            }
            if (any) _dirty = true;
        }

        private void LateUpdate()
        {
            EnsureResources();
            if (_tufts == null || _tufts.Length == 0 || _tuftMesh == null || grassMaterial == null) return;

            if (_dirty)
            {
                RebuildRenderBuffers();
                _dirty = false;
            }

            Graphics.DrawMeshInstanced(
                _tuftMesh, 0, grassMaterial, _matrices, _tufts.Length, _mpb,
                UnityEngine.Rendering.ShadowCastingMode.Off, true, 0, null);
        }

        private void RebuildRenderBuffers()
        {
            int gi = Mathf.Clamp(cropGroup, 0, 2);
            Color baseC = GroupBaseColors[gi];
            Color tipC = GroupTipColors[gi];
            Transform tr = transform;
            Vector3 origin = tr.position;
            Quaternion rot = tr.rotation;

            for (int i = 0; i < _tufts.Length; i++)
            {
                ref LocalTuft g = ref _tufts[i];
                Vector3 wp = origin + rot * g.localOffset;
                float s = tuftBaseScale * g.scaleVar;
                float popFlare = 1f + g.cutPop * 0.22f;
                _matrices[i] = Matrix4x4.TRS(wp, rot * Quaternion.Euler(0f, g.yawDeg, 0f), new Vector3(s * popFlare, s * tuftHeightRatio, s * popFlare));

                float ratio = g.maxHp > 0f ? Mathf.Clamp01(g.hp / g.maxHp) : 0f;
                if (ratio <= 0.10f)
                {
                    float stripe = g.stripeParity == 0 ? 1.07f : 0.93f;
                    Color sb = new Color(StubbleBase.r * stripe, StubbleBase.g * stripe, StubbleBase.b * stripe, 1f);
                    Color st = new Color(StubbleTip.r * stripe, StubbleTip.g * stripe, StubbleTip.b * stripe, 1f);
                    if (g.hitFlash > 0.12f) st = Color.Lerp(st, Color.white, g.hitFlash * 0.55f);
                    _baseColors[i] = sb.linear;
                    _tipColors[i] = st.linear;
                }
                else
                {
                    Color bc = g.hitFlash > 0.15f ? Color.Lerp(baseC, Color.white, g.hitFlash * 0.45f) : baseC;
                    Color tc = g.hitFlash > 0.15f ? Color.Lerp(tipC, Color.white, g.hitFlash * 0.85f)
                        : (ratio >= matureHarvestRatio ? tipC : Color.Lerp(tipC, StubbleTip, 0.35f));
                    _baseColors[i] = bc.linear;
                    _tipColors[i] = tc.linear;
                }
                _heights[i] = Mathf.Max(0.14f, g.visualHeight);
                _phases[i] = g.windPhase;
            }

            _mpb.Clear();
            _mpb.SetVectorArray(BaseColorId, _baseColors);
            _mpb.SetVectorArray(TipColorId, _tipColors);
            _mpb.SetFloatArray(HeightScaleId, _heights);
            _mpb.SetFloatArray(WindPhaseId, _phases);
        }

        public int MowCircle(Vector3 center, float worldRadiusMeters, float rawAtk, float perTuftCooldown, out int hitCount)
        {
            hitCount = 0;
            if (_tufts == null || _tufts.Length == 0) return 0;

            // Fast bounding-circle rejection before scanning individual tufts
            float halfDiag = Mathf.Sqrt(size.x * size.x + size.y * size.y) * 0.5f + worldRadiusMeters;
            float bdx = transform.position.x - center.x;
            float bdz = transform.position.z - center.z;
            if (bdx * bdx + bdz * bdz > halfDiag * halfDiag) return 0;

            float radSq = worldRadiusMeters * worldRadiusMeters;
            Vector3 origin = transform.position;
            Quaternion rot = transform.rotation;
            int cutCount = 0;

            for (int i = 0; i < _tufts.Length; i++)
            {
                ref LocalTuft g = ref _tufts[i];
                if (g.hp <= 0.05f) continue;
                if (perTuftCooldown > 0f && g.hitCooldown > 0f) continue;

                Vector3 wp = origin + rot * g.localOffset;
                float dx = wp.x - center.x;
                float dz = wp.z - center.z;
                if (dx * dx + dz * dz > radSq) continue;

                if (g.hp >= g.maxHp * matureHarvestRatio || g.damaged)
                {
                    float effDmg = Mathf.Max(rawAtk, Mathf.Ceil(g.maxHp / 3f));
                    g.hp = Mathf.Max(0f, g.hp - effDmg);
                    g.damaged = g.hp > 0.05f;
                    g.hitFlash = 1f;
                    g.cutPop = 1f;
                    if (perTuftCooldown > 0f) g.hitCooldown = perTuftCooldown;
                    hitCount++;
                    if (g.hp <= 0.05f)
                    {
                        g.hp = 0f;
                        g.damaged = false;
                        cutCount++;
                    }
                }
            }
            if (hitCount > 0) _dirty = true;
            return cutCount;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.32f, 0.90f, 0.36f, 0.45f);
            Matrix4x4 prev = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3(0f, 0.12f, 0f), new Vector3(size.x, 0.24f, size.y));
            Gizmos.matrix = prev;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.50f, 1.0f, 0.42f, 0.95f);
            Matrix4x4 prev = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3(0f, 0.18f, 0f), new Vector3(size.x, 0.36f, size.y));
            Gizmos.matrix = prev;
            string[] names = { "小麦嫩草", "翡翠三叶草", "紫花苜蓿" };
            string cropName = names[Mathf.Clamp(cropGroup, 0, 2)];
            Handles.Label(transform.position + Vector3.up * 0.85f, $"草地 [{cropName}] {size.x:0.0}×{size.y:0.0}m ({TuftCount} 株 GPU)");
        }
#endif
    }
}
