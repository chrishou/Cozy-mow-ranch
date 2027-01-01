using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyMowRanch
{
    public enum V10TomatoBedStage
    {
        LockedRock = 0, // 需铁锹 Lv.1 免费挖石解锁
        Empty = 1,      // 已翻耕空土床，可播种
        Seeded = 2,     // 已撒种，待浇水
        Growing = 3,    // 生长中：1株长出3颗番茄，成熟后自动落地
        PostHarvest = 4 // 收获后短暂枯萎回退为空土
    }

    /// <summary>单个番茄地块内的单株番茄运行数据（每块地同时种 3 株，位子与朝向/长速自然错落）。</summary>
    public sealed class V10TomatoPlantSlot
    {
        public Transform slotRoot;
        public Transform seedlingRoot;
        public Transform bushRoot;
        public readonly Transform[] fruits = new Transform[3];
        public readonly Renderer[] fruitRenderers = new Renderer[3];
        public float growth;          // 0..1 单株独立成长进度
        public float growSpeed = 1f;  // 0.90..1.10 自然错落成熟
        public float scaleMult = 1f;  // 0.84..1.08 株型大小微差
        public float visualScale;
        public bool dropped;
    }

    public sealed class V10TomatoBedRuntime
    {
        public const int PlantsPerBed = 2;

        public int index;
        public int row;
        public int col;
        public Vector3 worldPos;
        public float minX, maxX, minZ, maxZ;
        public float plotWidth, plotDepth;
        public V10TomatoBedStage stage;
        public int requiredShovelLv = 1;
        public float growth;         // 0..1 整块地平均成长进度（用于存盘与气泡）
        public float visualScale;    // 平滑缩放动画
        public float wetness;        // 0..1 土色干湿过渡
        public float sowHoldTimer;   // 刚播完苗的短暂停留，确保清晰看到嫩苗后再进入浇水
        public float postHarvestCd;
        public float obstacleHp;
        public float obstacleMaxHp;
        public float shakeTimer;
        public int layoutCycle;      // 每次重新播种微调 3 株的随机站位，避免机械重复

        public Transform root;
        public Renderer soilRenderer;
        public Material soilMat;
        public Transform rockRoot;
        public readonly V10TomatoPlantSlot[] plants = new V10TomatoPlantSlot[PlantsPerBed];
    }

    public sealed class V10WildGrassTuftRuntime
    {
        public Transform root;
        public Vector3 worldPos;
        public float hp;
        public float maxHp;
        public float regrowTimer;
        public float hitCd;
        public float shakeTimer;
        public bool alive;
    }

    public sealed class V10RescueObstacleRuntime
    {
        public Transform visual;
        public Vector3 worldPos;
        public Vector3 baseScale;
        public float hp;
        public float maxHp;
        public float hitCd;
        public float shakeTimer;
        public bool cleared;
    }

    /// <summary>
    /// V10.5 番茄循环 + 荒地野草 + 番茄榨汁机 + 镰刀升级NPC + 营救番茄助手NPC（零 GC）：
    /// 1. 荒地野草丛：靠近干草打包机 (-19.5, -44.0) 周围生长的可再生野草，供打包机专打包干草捆出售；
    /// 2. 番茄地 (-17.5, -29.5)：3×3 番茄畦（6块起步可用+3块Lv.1挖石免费解锁），1株长3颗番茄，熟了自动落地供玩家捡起；
    /// 3. 番茄榨汁机 (0.0, -26.5)：无上限投料/产出，🍅×2 → 🧃×1（4s CD，玩家搭把手 ×2.5）；
    /// 4. 镰刀升级NPC (-7.2, -37.0)：消耗 🧃番茄汁×N + 绿钞直接升级镰刀 (MowerLevel)；
    /// 5. 营救NPC (+7.5, -34.0)：清理周围 3 处 Lv.1 障碍救出后，自动跑去番茄地帮玩家持续播种+浇水！
    /// </summary>
    public sealed partial class RanchV10System
    {
        private Vector3 TomatoFieldCenter = new Vector3(-14f, 0.02f, -30f);
        private Vector3 TomatoJuicerPos = new Vector3(-2f, 0.04f, -30f);
        private Vector3 ScytheNpcPos = new Vector3(-7.2f, 0.04f, -37.0f);
        private Vector3 RescueNpcOriginPos = new Vector3(7.5f, 0.04f, -34.0f);

        public const float TomatoGrowDurationSec = 10.0f;
        public const float TomatoJuicerProcessSec = 4.0f;

        private readonly List<V10TomatoBedRuntime> _tomatoBeds = new List<V10TomatoBedRuntime>(16);
        private readonly List<V10WildGrassTuftRuntime> _starterWildGrass = new List<V10WildGrassTuftRuntime>(10);
        private readonly List<V10RescueObstacleRuntime> _rescueObstacles = new List<V10RescueObstacleRuntime>(4);

        private Material _tomatoBushMat;
        private Material _tomatoSeedlingLeafMat;
        private Material _tomatoStemMat;
        private Material _tomatoStakeMat;
        private Material _tomatoGreenFruitMat;
        private Material _tomatoHalfFruitMat;
        private Material _tomatoRedFruitMat;
        private Material _ringHighlightMat;
        private Texture2D _tomatoSoilTileTex;
        private static readonly Color DrySoilTileTint = new Color(0.92f, 0.78f, 0.62f);
        private static readonly Color WetSoilTileTint = new Color(0.50f, 0.37f, 0.25f);

        private float _tomatoPlayerActionCd;
        private float _tomatoFieldMinX, _tomatoFieldMaxX, _tomatoFieldMinZ, _tomatoFieldMaxZ;
        public IReadOnlyList<V10TomatoBedRuntime> TomatoBeds => _tomatoBeds;

        // 东侧靠近来路的两格先体验完整收成，第一批榨汁后再开放北侧两格。
        public bool IsTutorialBedLocked(V10TomatoBedRuntime bed) =>
            bed.col == 3 && bed.row >= 2 && !_tomatoExpansion;

        private bool TomatoRoundActive()
        {
            for (int i = 0; i < _tomatoBeds.Count; i++)
                if (_tomatoBeds[i].stage >= V10TomatoBedStage.Seeded) return true;
            return CountUncollectedTomatoDrops() > 0;
        }

        /// <summary>进行中的一轮不因工具升级而插入新格子。</summary>
        public int CountClearableTomatoBeds()
        {
            if (TomatoRoundActive()) return 0;
            int cnt = 0;
            int shovelLv = GetToolLevel(RanchV10Tool.Pick);
            for (int i = 0; i < _tomatoBeds.Count; i++)
            {
                var b = _tomatoBeds[i];
                if (b.stage == V10TomatoBedStage.LockedRock && !IsTutorialBedLocked(b) && shovelLv >= b.requiredShovelLv)
                    cnt++;
            }
            return cnt;
        }

        // 番茄榨汁机状态（无上限！）
        private Transform _juicerRoot;
        private Transform _juicerCrank;
        private readonly Transform[] _juicerOutSlots = new Transform[6];
        private int _juicerInput;
        private int _juicerInbound;
        private int _juicerOutput;
        private float _juicerTimer;
        private float _juicerInputCd;
        private float _juicerCollectCd;
        private float _juicerAssistFxCd;
        private bool _juicerAssisting;

        // 镰刀升级 NPC 状态
        private Transform _scytheNpcRoot;
        private Transform _scytheNpcVisual;
        private float _scytheNpcHoldTimer;
        private float _scytheNpcWarnCd;
        private const float ScytheNpcHoldSec = 0.65f;

        // 营救 NPC（番茄助手）+ 固定番茄堆放区状态
        public const int TomatoDropZoneCapacity = 24;
        public const int TomatoNpcCarryCapacity = 4;

        private Transform _rescueNpcVisual;
        private CozyMeshyPlayerMotion _rescueNpcMotion;
        private Vector3 _rescueNpcPos;
        private bool _tomatoNpcRescued;
        private float _rescueNpcStamina = 100f;
        private string _rescueNpcState = "Work"; // Work / CarryToZone / IdleFull / Resting
        private int _rescueNpcCarried;
        private int _rescueNpcTargetBed = -1;
        private float _rescueNpcWorkTimer;
        private float _rescueNpcWaveTimer;
        private float _rescueNpcCheerTimer;
        private float _rescueNpcIdleAnimCd;

        // 番茄地旁固定收集堆放区（NPC 把捡起的番茄堆放于此，铁锹二级起自动送货）
        private Vector3 _tomatoDropZonePos;
        private Transform _tomatoDropZoneRoot;
        private readonly Transform[] _tomatoDropZoneSlots = new Transform[12];
        private int _tomatoDropZoneCount;
        private float _tomatoDropZoneCollectCd;

        // 公开查询供 UI 气泡与测试使用
        public bool HasTomatoField => _tomatoBeds.Count > 0;
        public Vector3 TomatoFieldPosition => TomatoFieldCenter;
        public bool HasTomatoDropZone => _tomatoDropZoneRoot != null;
        public Vector3 TomatoDropZonePosition => _tomatoDropZonePos;
        public int TomatoDropZoneCount => _tomatoDropZoneCount;
        public bool IsTomatoDropZoneFull => _tomatoDropZoneCount >= TomatoDropZoneCapacity;
        public bool HasTomatoJuicer => _juicerRoot != null;
        public Vector3 TomatoJuicerPosition => TomatoJuicerPos;
        public int TomatoJuicerInput => _juicerInput;
        public int TomatoJuicerOutput => _juicerOutput;
        public float TomatoJuicerTimer => _juicerTimer;
        public bool TomatoJuicerIsWorking => _juicerInput >= 2;
        public bool TomatoJuicerPlayerAssisting => _juicerAssisting;

        public bool HasScytheNpc => _scytheNpcRoot != null;
        public Vector3 ScytheNpcPosition => ScytheNpcPos;
        public float ScytheNpcHoldProgress => Mathf.Clamp01(_scytheNpcHoldTimer / ScytheNpcHoldSec);

        public bool HasRescueNpc => _rescueNpcVisual != null;
        public bool IsTomatoNpcRescued => _tomatoNpcRescued;
        public Vector3 RescueNpcPosition => _rescueNpcPos;
        public float TomatoNpcStamina => _rescueNpcStamina;
        public string TomatoNpcState => _rescueNpcState;
        public int TomatoNpcCarried => _rescueNpcCarried;
        public int RescueRemainingObstacles
        {
            get
            {
                int rem = 0;
                for (int i = 0; i < _rescueObstacles.Count; i++)
                    if (!_rescueObstacles[i].cleared) rem++;
                return rem;
            }
        }

        private void ClearTomatoLoop()
        {
            _tomatoBeds.Clear();
            _starterWildGrass.Clear();
            _rescueObstacles.Clear();
            _juicerRoot = null;
            _juicerCrank = null;
            Array.Clear(_juicerOutSlots, 0, _juicerOutSlots.Length);
            _juicerInput = 0;
            _juicerInbound = 0;
            _juicerOutput = 0;
            _juicerTimer = 0f;
            _juicerAssisting = false;
            _scytheNpcRoot = null;
            _scytheNpcVisual = null;
            _scytheNpcHoldTimer = 0f;
            _scytheNpcWarnCd = 0f;
            _rescueNpcVisual = null;
            _rescueNpcMotion = null;
            _tomatoNpcRescued = false;
            _rescueNpcStamina = 100f;
            _rescueNpcState = "Work";
            _rescueNpcCarried = 0;
            _rescueNpcTargetBed = -1;
            _rescueNpcWorkTimer = 0f;
            _rescueNpcCheerTimer = 0f;
            _rescueNpcIdleAnimCd = 0f;
            _tomatoDropZoneRoot = null;
            Array.Clear(_tomatoDropZoneSlots, 0, _tomatoDropZoneSlots.Length);
            _tomatoDropZoneCount = 0;
            _tomatoDropZoneCollectCd = 0f;
        }

        private void EnsureTomatoMaterials()
        {
            if (_tomatoBushMat != null) return;
            _tomatoBushMat = CreateToonColorMaterial(new Color(0.18f, 0.58f, 0.20f));
            _tomatoSeedlingLeafMat = CreateToonColorMaterial(new Color(0.42f, 0.84f, 0.24f));
            _tomatoStemMat = CreateToonColorMaterial(new Color(0.24f, 0.50f, 0.14f));
            _tomatoStakeMat = CreateToonColorMaterial(new Color(0.58f, 0.38f, 0.18f));
            _tomatoGreenFruitMat = CreateToonColorMaterial(new Color(0.46f, 0.80f, 0.24f));
            _tomatoHalfFruitMat = CreateToonColorMaterial(new Color(0.98f, 0.56f, 0.14f));
            _tomatoRedFruitMat = CreateToonColorMaterial(new Color(0.96f, 0.14f, 0.12f));
            _ringHighlightMat = CreateToonColorMaterial(new Color(0.98f, 0.92f, 0.62f));
            EnsureTomatoSoilTileTexture();
        }

        /// <summary>生成单格翻耕泥土底图（128×128，缓存复用 0 GC）：带柔和翻土沟纹与微暗边缘，呈现“一整块逻辑土格”的质感，无需任何木框分隔物。</summary>
        private void EnsureTomatoSoilTileTexture()
        {
            if (_tomatoSoilTileTex != null) return;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "V10_SoilTileBaseMap",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                float edgeY = Mathf.Min(v, 1f - v);
                // 柔和翻土垄沟纹（5 道横向耕垄）
                float furrow = Mathf.Sin(v * Mathf.PI * 10f) * 0.065f;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    float edgeX = Mathf.Min(u, 1f - u);
                    float edge = Mathf.Min(edgeX, edgeY);

                    // 外圈 6% 柔和压暗形成自然土格接缝，绝不使用生硬黑线或3D围框
                    float rimMask = Mathf.SmoothStep(0.0f, 0.065f, edge);
                    float grain = (Mathf.PerlinNoise(u * 14.5f + 3.1f, v * 14.5f + 7.4f) - 0.5f) * 0.10f;
                    float shade = Mathf.Lerp(0.74f, 1.0f, rimMask) + furrow * rimMask + grain;

                    float r = Mathf.Clamp01(0.56f * shade);
                    float g = Mathf.Clamp01(0.39f * shade);
                    float b = Mathf.Clamp01(0.24f * shade);
                    pixels[y * size + x] = new Color(r, g, b, 1f);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            _tomatoSoilTileTex = tex;
        }

        private Material CreateSoilTileMaterial()
        {
            var m = CreateToonColorMaterial(DrySoilTileTint);
            if (_tomatoSoilTileTex != null)
            {
                m.mainTexture = _tomatoSoilTileTex;
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", _tomatoSoilTileTex);
            }
            return m;
        }

        /// <summary>从场景现有 Meshy 灌木/果树中提取真实 3D 代资源作为番茄植株原型（优先 BerryBush，其次 WildBush / AppleTree）。</summary>
        private GameObject FindTomatoBushProxyTemplate()
        {
            if (_nodes.GatherNodesRoot != null)
            {
                Transform fallbackBush = null;
                for (int i = 0; i < _nodes.GatherNodesRoot.childCount; i++)
                {
                    Transform c = _nodes.GatherNodesRoot.GetChild(i);
                    if (c == null || c.GetComponentInChildren<Renderer>(true) == null) continue;
                    if (c.name.IndexOf("Berry", StringComparison.OrdinalIgnoreCase) >= 0) return c.gameObject;
                    if (fallbackBush == null && c.name.IndexOf("Bush", StringComparison.OrdinalIgnoreCase) >= 0) fallbackBush = c;
                }
                if (fallbackBush != null) return fallbackBush.gameObject;
            }
            if (_gm != null && _gm.Bindings != null && _gm.Bindings.prefabAppleTree != null)
                return _gm.Bindings.prefabAppleTree;
            return null;
        }

        private static Transform InstantiateProxyPlantMesh(GameObject template, Transform parent, string name, float targetHeight)
        {
            if (template == null) return null;
            GameObject clone = UnityEngine.Object.Instantiate(template, parent);
            clone.name = name;
            clone.SetActive(true);
            clone.transform.localPosition = Vector3.zero;
            clone.transform.localRotation = Quaternion.identity;
            clone.transform.localScale = Vector3.one;

            var cols = clone.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) UnityEngine.Object.Destroy(cols[i]);
            var placed = clone.GetComponentsInChildren<PlacedInteractable>(true);
            for (int i = 0; i < placed.Length; i++) UnityEngine.Object.Destroy(placed[i]);
            var plots = clone.GetComponentsInChildren<EditablePlotZone>(true);
            for (int i = 0; i < plots.Length; i++) UnityEngine.Object.Destroy(plots[i]);

            var rends = clone.GetComponentsInChildren<Renderer>(true);
            bool hasBounds = false;
            Bounds b = default;
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] == null || rends[i].gameObject.name.IndexOf("Shadow", StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;
                if (!hasBounds) { b = rends[i].bounds; hasBounds = true; }
                else b.Encapsulate(rends[i].bounds);
            }
            if (hasBounds && b.size.y > 0.05f)
            {
                float s = targetHeight / b.size.y;
                clone.transform.localScale = Vector3.one * s;
                float bottomOffset = (b.min.y - clone.transform.position.y) * s;
                clone.transform.localPosition = new Vector3(0f, -bottomOffset, 0f);
            }
            return clone.transform;
        }

        private void InitializeTomatoLoop(RanchV10SaveData save)
        {
            ClearTomatoLoop();
            EnsureFarmTileMaterials();
            EnsureTomatoMaterials();

            // 同步场景中可编辑锚点 V105_StarterLayout/* 的最新世界坐标（在编辑器微调后自动生效！）
            TomatoFieldCenter = _nodes.V105TomatoFieldAnchor != null
                ? new Vector3(_nodes.V105TomatoFieldAnchor.position.x, 0.02f, _nodes.V105TomatoFieldAnchor.position.z)
                : new Vector3(-14f, 0.02f, -30f);
            TomatoJuicerPos = _nodes.V105TomatoJuicerAnchor != null
                ? new Vector3(_nodes.V105TomatoJuicerAnchor.position.x, 0.04f, _nodes.V105TomatoJuicerAnchor.position.z)
                : new Vector3(-2f, 0.04f, -30f);
            ScytheNpcPos = _nodes.V105ScytheNpcAnchor != null
                ? new Vector3(_nodes.V105ScytheNpcAnchor.position.x, 0.04f, _nodes.V105ScytheNpcAnchor.position.z)
                : new Vector3(-7.2f, 0.04f, -37.0f);
            RescueNpcOriginPos = _nodes.V105RescueNpcAnchor != null
                ? new Vector3(_nodes.V105RescueNpcAnchor.position.x, 0.04f, _nodes.V105RescueNpcAnchor.position.z)
                : new Vector3(7.5f, 0.04f, -34.0f);

            BuildStarterWildGrassPatch();
            BuildTomatoField(save);
            BuildTomatoDropZone(save);
            BuildTomatoJuicer(save);
            BuildScytheUpgradeNpc();
            BuildRescuableTomatoNpc(save);
            if (save != null)
                for (int i = 0; i < _rescueObstacles.Count; i++)
                    if ((save.rescueMask & (1 << i)) != 0)
                    {
                        var obstacle = _rescueObstacles[i];
                        obstacle.cleared = true;
                        if (obstacle.visual != null) obstacle.visual.gameObject.SetActive(false);
                    }
        }

        // =====================================================================
        // 1. 荒地野草丛（打包机专用原料来源，可再生）
        // =====================================================================
        private void BuildStarterWildGrassPatch()
        {
            var root = new GameObject("V10_StarterWildGrassPatch").transform;
            Own(root);

            Vector3[] offsets;
            if (_nodes.V105WildGrassRoot != null && _nodes.V105WildGrassRoot.childCount > 0)
            {
                offsets = new Vector3[_nodes.V105WildGrassRoot.childCount];
                for (int i = 0; i < offsets.Length; i++)
                {
                    Vector3 p = _nodes.V105WildGrassRoot.GetChild(i).position;
                    offsets[i] = new Vector3(p.x, 0.02f, p.z);
                }
            }
            else
            {
                offsets = new[]
                {
                    new Vector3(-3.1f, 0.02f, -41.6f),
                    new Vector3(-5.4f, 0.02f, -42.2f),
                    new Vector3(-7.5f, 0.02f, -43f),
                    new Vector3(-9.2f, 0.02f, -40.2f),
                    new Vector3(-12.7f, 0.02f, -40.1f),
                    new Vector3(-14.5f, 0.02f, -42.1f),
                    new Vector3(-13.8f, 0.02f, -44.7f),
                    new Vector3(-11.5f, 0.02f, -46.4f)
                };
            }

            for (int i = 0; i < offsets.Length; i++)
            {
                var tuftRoot = new GameObject("WildGrassTuft_" + i).transform;
                tuftRoot.SetParent(root, false);
                tuftRoot.position = offsets[i];

                if (_wildMesh == null) _wildMesh = StarterArt.Grass();
                AttachStarterArt(tuftRoot, _wildMesh);
                tuftRoot.localRotation = Quaternion.Euler(0, i * 137.5f, 0);

                _starterWildGrass.Add(new V10WildGrassTuftRuntime
                {
                    root = tuftRoot,
                    worldPos = offsets[i],
                    hp = 1.6f,
                    maxHp = 1.6f,
                    alive = true
                });
            }
        }

        private void TickStarterWildGrass(float dt, bool modalOpen)
        {
            Vector3 playerPos = _gm.PlayerPos;
            for (int i = 0; i < _starterWildGrass.Count; i++)
            {
                var wg = _starterWildGrass[i];
                if (wg.root == null) continue;

                if (!wg.alive)
                {
                    wg.regrowTimer -= dt;
                    if (wg.regrowTimer <= 0f)
                    {
                        wg.alive = true;
                        wg.hp = wg.maxHp;
                        wg.root.gameObject.SetActive(true);
                        wg.root.localScale = Vector3.one * 0.15f;
                    }
                    continue;
                }

                if (wg.root.localScale.x < 0.99f && wg.shakeTimer <= 0f)
                    wg.root.localScale = Vector3.Lerp(wg.root.localScale, Vector3.one, Mathf.Clamp01(dt * 5f));

                if (wg.shakeTimer > 0f)
                {
                    wg.shakeTimer = Mathf.Max(0f, wg.shakeTimer - dt);
                    float s = 1f + Mathf.Sin(wg.shakeTimer * 48f) * 0.14f;
                    wg.root.localScale = new Vector3(s, 1f / s, s);
                    if (wg.shakeTimer <= 0f) wg.root.localScale = Vector3.one;
                }

                if (modalOpen) continue;
                if (wg.hitCd > 0f) wg.hitCd -= dt;
                if (FlatDistance(playerPos, wg.worldPos) <= 1.75f && wg.hitCd <= 0f)
                {
                    wg.hitCd = 0.28f;
                    wg.shakeTimer = 0.18f;
                    ShowHandheldToolBriefly(RanchV10Tool.Mower);
                    TriggerFarmActionSlow(0.36f);
                    float dmg = 0.85f + (MowerLevel - 1) * 0.45f;
                    wg.hp -= dmg;
                    _gm.V10PlayObstacleHit(wg.worldPos + Vector3.up * 0.4f, false);
                    if (wg.hp <= 0f)
                    {
                        wg.alive = false;
                        wg.regrowTimer = 18f;
                        wg.root.gameObject.SetActive(false);
                        _gm.V10PlayObstacleHit(wg.worldPos + Vector3.up * 0.4f, true);
                        // 割下荒地野草掉在地上，走过去拾取背到身后去喂干草打包机！
                        SpawnGroundCropDrop(wg.worldPos, (int)RanchV10Resource.WildGrass, 2);
                    }
                }
            }
        }

        // =====================================================================
        // 2. 番茄地 (-17.5, -29.5)：物理逻辑上无缝划分 4×4 共 16 格（底图呈翻耕土块质感，无多余3D分隔木框），
        //    每格随机错落种 2 株番茄苗：先全部播苗(嫩绿两片子叶苗) → 再全部浇水 → 成长结果熟了自动落地！
        // =====================================================================
        private void BuildTomatoField(RanchV10SaveData save)
        {
            var fieldRoot = new GameObject("V10_TomatoField").transform;
            Own(fieldRoot);

            const int cols = 4;
            const int rows = 4;
            // 4×4 逻辑格无缝相接（总面积 10.4m × 9.0m），底图自带翻土沟纹与柔和格缘
            const float cellW = 2.60f;
            const float cellD = 2.25f;
            const float plotW = 2.58f;
            const float plotD = 2.23f;
            float totalW = cols * cellW;
            float totalD = rows * cellD;
            _tomatoFieldMinX = TomatoFieldCenter.x - totalW * 0.5f;
            _tomatoFieldMaxX = TomatoFieldCenter.x + totalW * 0.5f;
            _tomatoFieldMinZ = TomatoFieldCenter.z - totalD * 0.5f;
            _tomatoFieldMaxZ = TomatoFieldCenter.z + totalD * 0.5f;

            var saveMap = new Dictionary<int, V10TomatoPlantSave>(16);
            if (save?.tomatoPlants != null)
            {
                for (int i = 0; i < save.tomatoPlants.Length; i++)
                    if (save.tomatoPlants[i] != null) saveMap[save.tomatoPlants[i].index] = save.tomatoPlants[i];
            }

            GameObject bushProxyTemplate = FindTomatoBushProxyTemplate();

            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < cols; col++)
                {
                    int idx = row * cols + col;
                    float cx = _tomatoFieldMinX + (col + 0.5f) * cellW;
                    float cz = _tomatoFieldMinZ + (row + 0.5f) * cellD;
                    float minX = cx - cellW * 0.5f;
                    float maxX = cx + cellW * 0.5f;
                    float minZ = cz - cellD * 0.5f;
                    float maxZ = cz + cellD * 0.5f;
                    Vector3 center = new Vector3(cx, 0.02f, cz);

                    int reqShovel = 4 - col;
                    float maxHp = reqShovel == 1 ? 1.35f : (reqShovel == 2 ? 2.4f : 3.2f);
                    V10TomatoBedStage initStage = V10TomatoBedStage.LockedRock;
                    float initGrowth = 0f;
                    if (saveMap.TryGetValue(idx, out var sp))
                    {
                        initStage = (V10TomatoBedStage)Mathf.Clamp(sp.stage, 0, 3);
                        initGrowth = Mathf.Clamp01(sp.growth);
                    }

                    var bedRoot = new GameObject($"TomatoPlot_{row}_{col}").transform;
                    bedRoot.SetParent(fieldRoot, false);
                    bedRoot.position = center;

                    // 1) 单格翻耕土底图（平贴地面，自带翻土垄纹与柔和格缘，看起来像一整块一块的农田底图）
                    var soilGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    soilGo.name = "TomatoSoilTile";
                    UnityEngine.Object.Destroy(soilGo.GetComponent<Collider>());
                    soilGo.transform.SetParent(bedRoot, false);
                    soilGo.transform.localPosition = new Vector3(0f, 0.025f, 0f);
                    soilGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    soilGo.transform.localScale = new Vector3(plotW, plotD, 1f);
                    var soilMat = CreateSoilTileMaterial();
                    var soilRend = soilGo.GetComponent<Renderer>();
                    if (soilRend != null) { soilRend.sharedMaterial = soilMat; soilRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

                    // 2) 未开垦荒地石块 + 杂草堆
                    var rockRoot = new GameObject("TomatoRocks").transform;
                    rockRoot.SetParent(bedRoot, false);
                    DressRocks(rockRoot,reqShovel,idx);

                    var bed = new V10TomatoBedRuntime
                    {
                        index = idx,
                        row = row,
                        col = col,
                        worldPos = center,
                        minX = minX,
                        maxX = maxX,
                        minZ = minZ,
                        maxZ = maxZ,
                        plotWidth = plotW,
                        plotDepth = plotD,
                        stage = initStage,
                        requiredShovelLv = reqShovel,
                        growth = initGrowth,
                        visualScale = initStage == V10TomatoBedStage.Growing ? Mathf.Lerp(0.30f, 1.0f, initGrowth) : (initStage == V10TomatoBedStage.Seeded ? 1f : 0.01f),
                        wetness = initStage == V10TomatoBedStage.Growing ? 1f : 0f,
                        obstacleHp = initStage == V10TomatoBedStage.LockedRock ? maxHp : 0f,
                        obstacleMaxHp = maxHp,
                        layoutCycle = 0,
                        root = bedRoot,
                        soilRenderer = soilRend,
                        soilMat = soilMat,
                        rockRoot = rockRoot
                    };

                    // 3) 在该逻辑格内构建 3 株独立番茄（位子、旋转、大小、长速自然随机错落！）
                    Vector3[] fruitOffsets =
                    {
                        new Vector3(-0.34f, 0.48f,  0.26f),
                        new Vector3( 0.36f, 0.44f,  0.22f),
                        new Vector3( 0.00f, 0.72f, -0.26f)
                    };

                    for (int p = 0; p < V10TomatoBedRuntime.PlantsPerBed; p++)
                    {
                        var slotRoot = new GameObject($"TomatoPlantSlot_{p}").transform;
                        slotRoot.SetParent(bedRoot, false);

                        // 播种下去的是清晰可爱的「番茄幼苗」（嫩茎 + 两片舒展子叶 + 顶芽），等待浇水！
                        var seedlingRoot = new GameObject("TomatoSeedling").transform;
                        seedlingRoot.SetParent(slotRoot, false);
                        BuildTomatoSeedlingVisual(seedlingRoot);

                        // 浇水后长成的番茄成株（真实 3D Meshy 代资源灌木/果树 + 木支架 + 3 颗带绿蒂红番茄！）
                        var bushRoot = new GameObject("Bush").transform;
                        bushRoot.SetParent(slotRoot, false);

                        var stake = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        UnityEngine.Object.Destroy(stake.GetComponent<Collider>());
                        stake.transform.SetParent(bushRoot, false);
                        stake.transform.localPosition = new Vector3(0f, 0.50f, 0f);
                        stake.transform.localScale = new Vector3(0.065f, 0.50f, 0.065f);
                        var stR = stake.GetComponent<Renderer>();
                        if (stR != null) stR.sharedMaterial = _tomatoStakeMat;

                        if (bushProxyTemplate != null)
                        {
                            InstantiateProxyPlantMesh(bushProxyTemplate, bushRoot, "BushProxy", 0.84f);
                        }
                        else
                        {
                            var lf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                            UnityEngine.Object.Destroy(lf.GetComponent<Collider>());
                            lf.transform.SetParent(bushRoot, false);
                            lf.transform.localPosition = new Vector3(0f, 0.44f, 0f);
                            lf.transform.localScale = new Vector3(0.68f, 0.58f, 0.68f);
                            var lr = lf.GetComponent<Renderer>();
                            if (lr != null) lr.sharedMaterial = _tomatoBushMat;
                        }

                        var slot = new V10TomatoPlantSlot
                        {
                            slotRoot = slotRoot,
                            seedlingRoot = seedlingRoot,
                            bushRoot = bushRoot,
                            growth = initGrowth,
                            visualScale = initStage == V10TomatoBedStage.Growing ? Mathf.Lerp(0.28f, 1.0f, initGrowth) : (initStage == V10TomatoBedStage.Seeded ? 1f : 0.01f),
                            dropped = sp != null && initStage == V10TomatoBedStage.Growing && (sp.droppedMask & (1 << p)) != 0
                        };

                        for (int f = 0; f < 3; f++)
                        {
                            var fr = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                            fr.name = "TomatoFruit_" + f;
                            UnityEngine.Object.Destroy(fr.GetComponent<Collider>());
                            fr.transform.SetParent(bushRoot, false);
                            fr.transform.localPosition = fruitOffsets[f];
                            fr.transform.localScale = new Vector3(0.24f, 0.20f, 0.24f);
                            var frR = fr.GetComponent<Renderer>();
                            if (frR != null) frR.sharedMaterial = _tomatoGreenFruitMat;

                            var cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                            UnityEngine.Object.Destroy(cap.GetComponent<Collider>());
                            cap.transform.SetParent(fr.transform, false);
                            cap.transform.localPosition = new Vector3(0f, 0.46f, 0f);
                            cap.transform.localScale = new Vector3(0.42f, 0.14f, 0.42f);
                            var capR = cap.GetComponent<Renderer>();
                            if (capR != null) capR.sharedMaterial = _tomatoStemMat;

                            slot.fruits[f] = fr.transform;
                            slot.fruitRenderers[f] = frR;
                        }

                        bed.plants[p] = slot;
                    }

                    RandomizeTomatoPlantSlots(bed);
                    SyncTomatoBedVisuals(bed, instant: true);
                    _tomatoBeds.Add(bed);
                }
            }
        }

        /// <summary>构建清晰的番茄幼苗（嫩绿茎 + 两片舒展子叶 + 中心芽芯），一眼区别于杂草与成株。</summary>
        private void BuildTomatoSeedlingVisual(Transform parent)
        {
            var stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stem.name = "SproutStem";
            UnityEngine.Object.Destroy(stem.GetComponent<Collider>());
            stem.transform.SetParent(parent, false);
            stem.transform.localPosition = new Vector3(0f, 0.13f, 0f);
            stem.transform.localScale = new Vector3(0.055f, 0.13f, 0.055f);
            var stR = stem.GetComponent<Renderer>();
            if (stR != null) { stR.sharedMaterial = _tomatoStemMat; stR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

            // 左右两片展开的嫩绿子叶
            for (int side = -1; side <= 1; side += 2)
            {
                var leaf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                leaf.name = side < 0 ? "SproutLeaf_L" : "SproutLeaf_R";
                UnityEngine.Object.Destroy(leaf.GetComponent<Collider>());
                leaf.transform.SetParent(parent, false);
                leaf.transform.localPosition = new Vector3(side * 0.12f, 0.25f, 0f);
                leaf.transform.localRotation = Quaternion.Euler(0f, 0f, -side * 28f);
                leaf.transform.localScale = new Vector3(0.24f, 0.07f, 0.14f);
                var lr = leaf.GetComponent<Renderer>();
                if (lr != null) { lr.sharedMaterial = _tomatoSeedlingLeafMat; lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            }

            // 顶芽嫩芯
            var bud = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bud.name = "SproutBud";
            UnityEngine.Object.Destroy(bud.GetComponent<Collider>());
            bud.transform.SetParent(parent, false);
            bud.transform.localPosition = new Vector3(0f, 0.29f, 0f);
            bud.transform.localScale = new Vector3(0.09f, 0.11f, 0.09f);
            var br = bud.GetComponent<Renderer>();
            if (br != null) { br.sharedMaterial = _tomatoSeedlingLeafMat; br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        }

        /// <summary>在单块 4×4 番茄地逻辑格内生成 2 株自然错落、互不重叠且不越界的随机站位与株型。</summary>
        private static void RandomizeTomatoPlantSlots(V10TomatoBedRuntime bed)
        {
            if (bed == null) return;
            var rng = new System.Random(bed.index * 7919 + bed.layoutCycle * 104729 + 137);
            float maxOffX = bed.plotWidth * 0.5f - 0.44f;  // ~0.85m
            float maxOffZ = bed.plotDepth * 0.5f - 0.40f;  // ~0.71m
            float baseAng = (float)(rng.NextDouble() * Math.PI * 2.0);
            float sectorStep = (Mathf.PI * 2f) / Mathf.Max(1, V10TomatoBedRuntime.PlantsPerBed);
            Vector2[] placed = new Vector2[V10TomatoBedRuntime.PlantsPerBed];

            for (int p = 0; p < V10TomatoBedRuntime.PlantsPerBed; p++)
            {
                var slot = bed.plants[p];
                if (slot == null || slot.slotRoot == null) continue;

                Vector2 bestPos = Vector2.zero;
                for (int attempt = 0; attempt < 12; attempt++)
                {
                    float sectorAng = baseAng + p * sectorStep + (float)((rng.NextDouble() * 2.0 - 1.0) * 0.55f);
                    float rFrac = 0.50f + (float)(rng.NextDouble() * 0.45f);
                    float px = Mathf.Cos(sectorAng) * maxOffX * rFrac + (float)((rng.NextDouble() * 2.0 - 1.0) * 0.14f);
                    float pz = Mathf.Sin(sectorAng) * maxOffZ * rFrac + (float)((rng.NextDouble() * 2.0 - 1.0) * 0.12f);
                    px = Mathf.Clamp(px, -maxOffX, maxOffX);
                    pz = Mathf.Clamp(pz, -maxOffZ, maxOffZ);
                    Vector2 cand = new Vector2(px, pz);

                    bool ok = true;
                    for (int prev = 0; prev < p; prev++)
                    {
                        if (Vector2.Distance(cand, placed[prev]) < 0.88f) { ok = false; break; }
                    }
                    bestPos = cand;
                    if (ok) break;
                }

                placed[p] = bestPos;
                slot.slotRoot.localPosition = new Vector3(bestPos.x, 0.04f, bestPos.y);
                slot.slotRoot.localRotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                slot.scaleMult = 0.86f + (float)(rng.NextDouble() * 0.24f);
                slot.growSpeed = 0.90f + (float)(rng.NextDouble() * 0.20f);
            }
        }

        private void SyncTomatoBedVisuals(V10TomatoBedRuntime bed, bool instant)
        {
            if (bed == null) return;
            bool isLocked = bed.stage == V10TomatoBedStage.LockedRock;
            if (bed.rockRoot != null) bed.rockRoot.gameObject.SetActive(isLocked);
            if (bed.soilRenderer != null) bed.soilRenderer.gameObject.SetActive(!isLocked);

            bool showSeedling = bed.stage == V10TomatoBedStage.Seeded;
            bool showBush = bed.stage == V10TomatoBedStage.Growing || bed.stage == V10TomatoBedStage.PostHarvest;

            if (bed.soilMat != null)
                SetToonColor(bed.soilMat, Color.Lerp(DrySoilTileTint, WetSoilTileTint, bed.wetness));

            for (int p = 0; p < V10TomatoBedRuntime.PlantsPerBed; p++)
            {
                var slot = bed.plants[p];
                if (slot == null) continue;
                if (slot.seedlingRoot != null)
                {
                    slot.seedlingRoot.gameObject.SetActive(showSeedling);
                    if (showSeedling)
                        slot.seedlingRoot.localScale = Vector3.one * (Mathf.Clamp(slot.visualScale, 0.1f, 1.0f) * slot.scaleMult);
                }
                if (slot.bushRoot != null)
                {
                    slot.bushRoot.gameObject.SetActive(showBush);
                    if (showBush)
                    {
                        slot.bushRoot.localScale = Vector3.one * (Mathf.Clamp(slot.visualScale, 0.08f, 1.05f) * slot.scaleMult);
                        bool showFruits = bed.stage == V10TomatoBedStage.Growing && !slot.dropped && slot.growth > 0.18f;
                        float fruitPhase = Mathf.Clamp01((slot.growth - 0.18f) / 0.82f);
                        float fruitScale = Mathf.Lerp(0.10f, 0.28f, fruitPhase);
                        Material fMat = fruitPhase < 0.40f ? _tomatoGreenFruitMat
                            : (fruitPhase < 0.72f ? _tomatoHalfFruitMat : _tomatoRedFruitMat);
                        for (int f = 0; f < 3; f++)
                        {
                            if (slot.fruits[f] == null) continue;
                            slot.fruits[f].gameObject.SetActive(showFruits);
                            if (showFruits)
                            {
                                slot.fruits[f].localScale = new Vector3(fruitScale, fruitScale * 0.86f, fruitScale);
                                if (slot.fruitRenderers[f] != null) slot.fruitRenderers[f].sharedMaterial = fMat;
                            }
                        }
                    }
                    else if (instant)
                    {
                        slot.bushRoot.localScale = Vector3.one * 0.08f;
                    }
                }
            }
        }

        private bool IsPlayerInsideTomatoField(Vector3 playerPos)
        {
            return playerPos.x >= _tomatoFieldMinX - 0.15f && playerPos.x <= _tomatoFieldMaxX + 0.15f
                && playerPos.z >= _tomatoFieldMinZ - 0.15f && playerPos.z <= _tomatoFieldMaxZ + 0.15f;
        }

        private bool HasAnyEmptyTomatoBed()
        {
            for (int i = 0; i < _tomatoBeds.Count; i++)
                if (_tomatoBeds[i].stage == V10TomatoBedStage.Empty) return true;
            return false;
        }

        private bool HasAnyGrowingOrPostHarvestTomatoBed()
        {
            for (int i = 0; i < _tomatoBeds.Count; i++)
                if (_tomatoBeds[i].stage == V10TomatoBedStage.Growing || _tomatoBeds[i].stage == V10TomatoBedStage.PostHarvest)
                    return true;
            return false;
        }

        /// <summary>统计当前番茄地上尚未被玩家捡完的熟番茄数量。</summary>
        public int CountUncollectedTomatoDrops() => CountUncollectedGroundDropsByResource((int)RanchV10Resource.Tomato);

        /// <summary>是否满足开始新一轮番茄播苗的条件：当前可开荒地块已全清 + 本轮所有植株都已结果完毕 + 地上熟番茄全部捡完！</summary>
        private bool CanStartNextTomatoSowRound()
        {
            return !HasAnyGrowingOrPostHarvestTomatoBed() &&
                CountUncollectedTomatoDrops() == 0 && CountClearableTomatoBeds() == 0;
        }

        private void SowTomatoBed(V10TomatoBedRuntime bed, Vector3 actorPos, Vector3 actorFwd, bool byPlayer)
        {
            bed.stage = V10TomatoBedStage.Seeded;
            bed.growth = 0f;
            bed.visualScale = 0.12f;
            bed.sowHoldTimer = 0.90f;
            bed.layoutCycle++;
            RandomizeTomatoPlantSlots(bed);
            for (int p = 0; p < V10TomatoBedRuntime.PlantsPerBed; p++)
            {
                var slot = bed.plants[p];
                if (slot == null) continue;
                slot.growth = 0f;
                slot.visualScale = 0.12f;
                slot.dropped = false;
            }
            PlayFieldAction(false, actorPos, actorFwd, byPlayer);
            _gm.V10PlayPop(byPlayer ? 2 : 1);
            if (byPlayer)
            {
                TriggerFarmActionSlow(0.42f);
                _gm.AddPopup(bed.worldPos + Vector3.up * 1.15f, "🌱 种下 2 株番茄苗（待浇水）", new Color(0.54f, 0.94f, 0.44f));
            }
            if (!HasAnyEmptyTomatoBed())
            {
                _gm.V10PlayProduceSparkle(TomatoFieldCenter + Vector3.up * 0.5f, 8);
                _gm.ShowToast("🌱 番茄苗已全部种下！现在走过番茄地浇水吧 💧");
            }
            SyncTomatoBedVisuals(bed, instant: false);
        }

        private void WaterTomatoBed(V10TomatoBedRuntime bed, Vector3 actorPos, Vector3 actorFwd, bool byPlayer)
        {
            bed.stage = V10TomatoBedStage.Growing;
            bed.growth = 0.02f;
            bed.visualScale = 0.22f;
            for (int p = 0; p < V10TomatoBedRuntime.PlantsPerBed; p++)
            {
                var slot = bed.plants[p];
                if (slot == null) continue;
                slot.growth = 0.02f;
                slot.visualScale = 0.22f;
                slot.dropped = false;
            }
            PlayFieldAction(true, actorPos, actorFwd, byPlayer);
            _gm.V10PlayPop(byPlayer ? 4 : 2);
            if (byPlayer)
            {
                TriggerFarmActionSlow(0.42f);
                _gm.AddPopup(bed.worldPos + Vector3.up * 1.15f, "💧 浇水成功 · 2 株番茄成长中", new Color(0.36f, 0.86f, 1.0f));
            }
            SyncTomatoBedVisuals(bed, instant: false);
        }

        private void TickTomatoField(float dt, bool modalOpen)
        {
            if (_tomatoBeds.Count == 0) return;

            bool watering = false;
            for (int i = 0; i < _tomatoBeds.Count; i++)
                if (_tomatoBeds[i].stage == V10TomatoBedStage.Seeded) { watering = true; break; }

            // 1) 更新所有番茄块内 2 株番茄的独立生长 + 各自成熟后自动落 3 颗果到地上！
            for (int i = 0; i < _tomatoBeds.Count; i++)
            {
                var bed = _tomatoBeds[i];
                float targetWet = bed.stage == V10TomatoBedStage.Growing ? 1f : 0f;
                bed.wetness = Mathf.Lerp(bed.wetness, targetWet, Mathf.Clamp01(dt * 3.0f));

                if (bed.shakeTimer > 0f && bed.rockRoot != null)
                {
                    bed.shakeTimer = Mathf.Max(0f, bed.shakeTimer - dt);
                    float s = 1f + Mathf.Sin(bed.shakeTimer * 44f) * 0.12f;
                    bed.rockRoot.localScale = new Vector3(s, 1f / s, s);
                    if (bed.shakeTimer <= 0f) bed.rockRoot.localScale = Vector3.one;
                }

                if (bed.stage == V10TomatoBedStage.Seeded)
                {
                    if (bed.sowHoldTimer > 0f) bed.sowHoldTimer = Mathf.Max(0f, bed.sowHoldTimer - dt);
                    bed.visualScale = Mathf.Lerp(bed.visualScale, 1.0f, Mathf.Clamp01(dt * 4.5f));
                    for (int p = 0; p < V10TomatoBedRuntime.PlantsPerBed; p++)
                    {
                        var slot = bed.plants[p];
                        if (slot != null) slot.visualScale = Mathf.Lerp(slot.visualScale, 1.0f, Mathf.Clamp01(dt * 4.5f * slot.growSpeed));
                    }
                    SyncTomatoBedVisuals(bed, instant: false);
                }
                else if (bed.stage == V10TomatoBedStage.Growing)
                {
                    float sumGrowth = 0f;
                    int droppedCount = 0;
                    for (int p = 0; p < V10TomatoBedRuntime.PlantsPerBed; p++)
                    {
                        var slot = bed.plants[p];
                        if (slot == null) { droppedCount++; continue; }
                        if (!slot.dropped)
                        {
                            if (!watering) slot.growth += (dt / TomatoGrowDurationSec) * slot.growSpeed;
                            float targetSc = Mathf.Lerp(0.24f, 1.0f, Mathf.Clamp01(slot.growth));
                            slot.visualScale = Mathf.Lerp(slot.visualScale, targetSc, Mathf.Clamp01(dt * 5.0f));
                            if (slot.growth >= 1.0f)
                            {
                                slot.growth = 1.0f;
                                slot.dropped = true;
                                _tomatoHarvested = true;
                                // 单株熟了：3 颗红番茄自动脱落掉到地上，玩家走过来捡！
                                Vector3 plantCenter = slot.slotRoot != null ? slot.slotRoot.position : bed.worldPos;
                                for (int f = 0; f < 3; f++)
                                {
                                    Vector3 dropFrom = slot.fruits[f] != null
                                        ? slot.fruits[f].position
                                        : plantCenter + new Vector3((f - 1) * 0.28f, 0.45f, (f == 2 ? -0.22f : 0.22f));
                                    SpawnGroundCropDrop(dropFrom, (int)RanchV10Resource.Tomato, 1, mergeRadius: 0.34f);
                                }
                                _gm.V10PlayProduceSparkle(plantCenter + Vector3.up * 0.55f, 4);
                                _gm.AddPopup(plantCenter + Vector3.up * 1.25f, "🍅 成熟掉落 ×3", new Color(1.0f, 0.42f, 0.32f));
                                droppedCount++;
                            }
                        }
                        else
                        {
                            droppedCount++;
                        }
                        sumGrowth += Mathf.Clamp01(slot.growth);
                    }
                    bed.growth = sumGrowth / V10TomatoBedRuntime.PlantsPerBed;
                    if (droppedCount >= V10TomatoBedRuntime.PlantsPerBed)
                    {
                        bed.stage = V10TomatoBedStage.PostHarvest;
                        bed.postHarvestCd = 1.5f;
                        bed.growth = 0f;
                    }
                    SyncTomatoBedVisuals(bed, instant: false);
                }
                else if (bed.stage == V10TomatoBedStage.PostHarvest)
                {
                    bed.postHarvestCd -= dt;
                    for (int p = 0; p < V10TomatoBedRuntime.PlantsPerBed; p++)
                    {
                        var slot = bed.plants[p];
                        if (slot != null) slot.visualScale = Mathf.Lerp(slot.visualScale, 0.08f, Mathf.Clamp01(dt * 3.5f));
                    }
                    if (bed.postHarvestCd <= 0f)
                    {
                        bed.stage = V10TomatoBedStage.Empty;
                        bed.visualScale = 0.01f;
                        for (int p = 0; p < V10TomatoBedRuntime.PlantsPerBed; p++)
                        {
                            var slot = bed.plants[p];
                            if (slot != null) { slot.growth = 0f; slot.visualScale = 0.01f; slot.dropped = false; }
                        }
                    }
                    SyncTomatoBedVisuals(bed, instant: false);
                }
                else
                {
                    if (bed.soilMat != null) SetToonColor(bed.soilMat, Color.Lerp(DrySoilTileTint, WetSoilTileTint, bed.wetness));
                }
            }

            if (modalOpen) return;

            // 2) 玩家交互：挖石开垦番茄畦；必须先把当前工具等级可清理的地块全清完毕后，才能开始播种番茄！
            if (_tomatoPlayerActionCd > 0f) _tomatoPlayerActionCd -= dt;
            if (_tomatoPlayerActionCd > 0f) return;

            Vector3 playerPos = _gm.PlayerPos;
            Vector3 playerFwd = _gm.Bindings != null && _gm.Bindings.playerFootVisual != null
                ? _gm.Bindings.playerFootVisual.forward : Vector3.forward;
            playerFwd.y = 0f;
            if (playerFwd.sqrMagnitude < 0.001f) playerFwd = Vector3.forward;
            else playerFwd.Normalize();

            // 优先清理可用格，避免贴着高等级石头时反复打断播种。
            int shovelLv = GetToolLevel(RanchV10Tool.Pick);
            bool canExpand = !TomatoRoundActive();
            for (int i = 0; canExpand && i < _tomatoBeds.Count; i++)
            {
                var bed = _tomatoBeds[i];
                if (bed.stage != V10TomatoBedStage.LockedRock) continue;
                if (FlatDistance(playerPos, bed.worldPos) > 2.15f) continue;

                if (IsTutorialBedLocked(bed) || shovelLv < bed.requiredShovelLv) continue;

                _tomatoPlayerActionCd = 0.26f;
                bed.shakeTimer = 0.18f;
                ShowHandheldToolBriefly(RanchV10Tool.Pick);
                TriggerFarmActionSlow(0.42f);
                bed.obstacleHp -= 0.95f + (shovelLv - 1) * 0.55f;
                _gm.V10PlayObstacleHit(bed.worldPos + Vector3.up * 0.35f, false);
                if (bed.obstacleHp <= 0f)
                {
                    bed.stage = V10TomatoBedStage.Empty;
                    SyncTomatoBedVisuals(bed, instant: true);
                    AddToBagOrOverflow((int)RanchV10Resource.Stone, 2);
                    SpawnGroundCropDrop(bed.worldPos, (int)RanchV10Resource.WildGrass, 1);
                    _gm.V10PlayObstacleHit(bed.worldPos + Vector3.up * 0.4f, true);
                    int remClearable = CountClearableTomatoBeds();
                    if (remClearable == 0)
                    {
                        _gm.V10PlayUpgrade(TomatoFieldCenter + Vector3.up * 0.6f);
                        _gm.ShowToast("✨ 番茄地当前可开荒地块已全部清理完毕！现在可以种番茄啦！");
                        _gm.AddPopup(bed.worldPos + Vector3.up * 1.55f, "✨ 番茄地开荒完成！可以种番茄了！", new Color(0.46f, 1.0f, 0.56f));
                    }
                    else
                    {
                        _gm.AddPopup(bed.worldPos + Vector3.up * 1.4f, $"⛏️ 清理番茄荒地 +2🪨 +1🌿（还剩 {remClearable} 块）", new Color(0.56f, 0.94f, 0.46f));
                    }
                    _gm.SaveAutoNow();
                }
                return;
            }

            // 2b. 玩家必须真正进入番茄地内部才种苗/浇水：
            //     前置门控：本轮生成的熟番茄未全部捡完、或本轮植株尚未全部成熟落果、或可开荒荒地未全清，均严禁进入下一轮播苗！
            //     阶段1：先在所有空地格种下番茄苗 (Empty → Seeded)
            //     阶段2：全部种苗完毕后，再走过苗格洒水浇灌 (Seeded → Growing)
            if (!IsPlayerInsideTomatoField(playerPos)) return;
            bool canSowRound = CanStartNextTomatoSowRound();
            bool anyEmpty = HasAnyEmptyTomatoBed() && canSowRound;

            V10TomatoBedRuntime targetBed = null;
            float bestDist = 2.05f;
            for (int i = 0; i < _tomatoBeds.Count; i++)
            {
                var bed = _tomatoBeds[i];
                if (anyEmpty)
                {
                    if (bed.stage != V10TomatoBedStage.Empty) continue;
                }
                else
                {
                    if (bed.stage != V10TomatoBedStage.Seeded || bed.sowHoldTimer > 0f) continue;
                }
                float d = FlatDistance(playerPos, bed.worldPos);
                if (d < bestDist) { bestDist = d; targetBed = bed; }
            }
            if (targetBed == null) return;

            _tomatoPlayerActionCd = 0.32f;
            Vector3 toBed = targetBed.worldPos - playerPos;
            toBed.y = 0f;
            Vector3 dir = toBed.sqrMagnitude > 0.02f ? toBed.normalized : playerFwd;
            if (targetBed.stage == V10TomatoBedStage.Empty)
                SowTomatoBed(targetBed, playerPos, dir, byPlayer: true);
            else if (targetBed.stage == V10TomatoBedStage.Seeded)
                WaterTomatoBed(targetBed, playerPos, dir, byPlayer: true);
        }

        public string GetTomatoFieldSummaryText()
        {
            int clearable = CountClearableTomatoBeds();
            if (clearable > 0)
                return $"⛏️ 番茄地开荒中 · 剩 {clearable} 块可清理（全清后才能种苗）";
            int uncollected = CountUncollectedTomatoDrops();
            int empty = 0, seeded = 0, growing = 0, locked = 0;
            float sumGrow = 0f;
            for (int i = 0; i < _tomatoBeds.Count; i++)
            {
                switch (_tomatoBeds[i].stage)
                {
                    case V10TomatoBedStage.LockedRock: locked++; break;
                    case V10TomatoBedStage.Empty: empty++; break;
                    case V10TomatoBedStage.Seeded: seeded++; break;
                    case V10TomatoBedStage.Growing: growing++; sumGrow += _tomatoBeds[i].growth; break;
                }
            }
            if (growing > 0)
            {
                int pct = Mathf.RoundToInt((sumGrow / growing) * 100f);
                string dropTag = uncollected > 0 ? $" · 地上待捡 🍅×{uncollected}" : "（每株熟了自动落 3 果）";
                return $"🍅 番茄植株成长中 {pct}%{dropTag}";
            }
            if (uncollected > 0)
                return $"🍅 地上还有 {uncollected} 颗熟番茄待拾取（全部捡完才能进入下一轮）";
            if (empty > 0) return $"🌱 番茄地 (4×4) · 走入播苗（待种 {empty} 格 · 每格 2 株苗）";
            if (seeded > 0) return $"💧 番茄苗已种好 · 走入洒水浇灌（待浇 {seeded} 格）";
            return locked > 0 ? "🍅 番茄地 · 准备下一轮种植" : "🍅 番茄地";
        }

        // =====================================================================
        // 3. 番茄榨汁机 (0.0, -26.5)：无上限，🍅×2 → 🧃×1，4s CD（搭把手×2.5）
        // =====================================================================
        private void BuildTomatoJuicer(RanchV10SaveData save)
        {
            _juicerInput = save != null ? Mathf.Max(0, save.tomatoJuicerInput) : 0;
            _juicerOutput = save != null ? Mathf.Max(0, save.tomatoJuicerOutput) : 0;
            _juicerInbound = 0;
            _juicerTimer = 0f;
            _juicerAssisting = false;

            var root = new GameObject("V10_TomatoJuicer").transform;
            root.position = TomatoJuicerPos;
            Own(root);
            _juicerRoot = root;

            if (_pressMesh == null) _pressMesh = StarterArt.Workshop(true);
            if (_crankMesh == null) _crankMesh = StarterArt.Handle();
            AttachStarterArt(root, _pressMesh);
            _juicerCrank = new GameObject("Juicer_Crank").transform;
            _juicerCrank.SetParent(root, false);
            _juicerCrank.localPosition = new Vector3(-0.22f, 1.74f, 0);
            AttachStarterArt(_juicerCrank, _crankMesh);

            // 成品番茄汁瓶陈列架（最多展示 6 瓶，实际库存无上限）
            Vector3 trayOrigin = TomatoJuicerPos + new Vector3(1.65f, 0.04f, 0f);
            for (int i = 0; i < _juicerOutSlots.Length; i++)
            {
                Vector3 local = new Vector3((i % 2) * 0.36f - 0.18f, 0.24f + (i / 2) * 0.36f, ((i % 3) - 1) * 0.24f);
                Transform bottle = _gm.V10SpawnPrimitive("Juicer_Bottle_" + i, PrimitiveType.Cylinder, trayOrigin + local, new Vector3(0.22f, 0.24f, 0.22f), new Color(0.92f, 0.14f, 0.18f));
                if (bottle != null)
                {
                    bottle.SetParent(root, true);
                    bottle.gameObject.SetActive(false);
                }
                _juicerOutSlots[i] = bottle;
            }
            SyncTomatoJuicerOutputs();
        }

        private void SyncTomatoJuicerOutputs()
        {
            int visible = _juicerOutput <= 0 ? 0 : Mathf.Clamp(_juicerOutput, 1, _juicerOutSlots.Length);
            for (int i = 0; i < _juicerOutSlots.Length; i++)
                if (_juicerOutSlots[i] != null) _juicerOutSlots[i].gameObject.SetActive(i < visible);
        }

        private void TickTomatoJuicer(float dt, bool modalOpen)
        {
            if (_juicerRoot == null) return;
            Vector3 playerPos = _gm.PlayerPos;
            Vector3 padPos = TomatoJuicerPos + new Vector3(0f, 0f, -1.55f);
            Vector3 trayPos = TomatoJuicerPos + new Vector3(1.65f, 0.04f, 0f);
            bool nearJuicer = !modalOpen && (FlatDistance(playerPos, TomatoJuicerPos) <= 3.0f || FlatDistance(playerPos, padPos) <= 2.35f);

            // 1. 走近自动投入 🍅番茄（无上限！）
            if (nearJuicer && Bag[(int)RanchV10Resource.Tomato] > 0)
            {
                _juicerInputCd -= dt;
                if (_juicerInputCd <= 0f)
                {
                    _juicerInputCd = 0.08f;
                    Bag[(int)RanchV10Resource.Tomato]--;
                    _juicerInbound++;
                    SpawnResourceFlight(playerPos + Vector3.up, TomatoJuicerPos + Vector3.up * 1.45f, (int)RanchV10Resource.Tomato, () =>
                    {
                        _juicerInbound = Mathf.Max(0, _juicerInbound - 1);
                        _juicerInput++;
                    });
                    _gm.V10PlayPop(2);
                }
            }
            else _juicerInputCd = 0f;

            // 2. 自动榨汁：🍅×2 → 🧃×1（4.0s CD，无产出上限；站近搭把手 ×2.5）
            if (TomatoJuicerIsWorking)
            {
                _juicerAssisting = nearJuicer;
                float speed = (_waterwheelLeft > 0f ? 2f : 1f) * (_juicerAssisting ? 2.5f : 1f);
                if (_juicerCrank != null) _juicerCrank.Rotate(0f, 220f * speed * dt, 0f);
                if (_juicerAssisting)
                {
                    _juicerAssistFxCd -= dt;
                    if (_juicerAssistFxCd <= 0f)
                    {
                        _juicerAssistFxCd = 0.65f;
                        _gm.V10PlayProduceSparkle(TomatoJuicerPos + Vector3.up * 1.35f, 4);
                    }
                }
                float pulse = 1f + Mathf.Sin(Time.time * 11f) * 0.045f;
                _juicerRoot.localScale = new Vector3(pulse, 1f / Mathf.Sqrt(pulse), pulse);

                _juicerTimer += dt * speed;
                if (_juicerTimer >= TomatoJuicerProcessSec)
                {
                    _juicerTimer = 0f;
                    _juicerInput = Mathf.Max(0, _juicerInput - 2);
                    SpawnResourceFlight(TomatoJuicerPos + new Vector3(0.75f, 0.85f, 0f), trayPos + Vector3.up * 0.4f, (int)RanchV10Resource.TomatoJuice, () =>
                    {
                        _juicerOutput++;
                        _juiceProduced = true;
                        if (!_tomatoExpansion)
                        {
                            _tomatoExpansion = true;
                            _gm.ShowToast("第一杯果汁出炉！番茄田北侧可再开两格");
                        }
                        SyncTomatoJuicerOutputs();
                    });
                    _gm.AddPopup(trayPos + Vector3.up * 1.1f, "+1🧃 番茄汁", new Color(1.0f, 0.36f, 0.32f));
                }
            }
            else
            {
                _juicerAssisting = false;
                _juicerTimer = 0f;
                _juicerRoot.localScale = Vector3.Lerp(_juicerRoot.localScale, Vector3.one, Mathf.Clamp01(dt * 8f));
            }

            // 3. 走近自动拾取成品 🧃番茄汁
            bool nearTray = !modalOpen && (FlatDistance(playerPos, trayPos) <= 2.4f || nearJuicer);
            if (_juicerOutput > 0 && nearTray)
            {
                int free = BagCapacity - BagCount - _bagInbound;
                if (free > 0)
                {
                    _juicerCollectCd -= dt;
                    if (_juicerCollectCd <= 0f)
                    {
                        _juicerCollectCd = 0.08f;
                        _juicerOutput--;
                        SyncTomatoJuicerOutputs();
                        _bagInbound++;
                        SpawnResourceFlight(trayPos + Vector3.up * 0.4f, playerPos + Vector3.up, (int)RanchV10Resource.TomatoJuice, () =>
                        {
                            _bagInbound = Mathf.Max(0, _bagInbound - 1);
                            if (!TryAddBag((int)RanchV10Resource.TomatoJuice, 1))
                                AddToBagOrOverflow((int)RanchV10Resource.TomatoJuice, 1);
                            SyncPlayerBackStackVisuals(force: false);
                            _gm.NotifyUiDirty();
                        }, true);
                        _gm.V10PlayPop(_collectionCombo++);
                        _collectionComboTimer = 0.55f;
                    }
                }
            }
            else _juicerCollectCd = 0f;
        }

        // =====================================================================
        // 4. 镰刀升级 NPC (-7.2, -37.0)：消耗 🧃番茄汁×N + 绿钞直接升级镰刀
        // =====================================================================
        private void BuildScytheUpgradeNpc()
        {
            var root = new GameObject("V10_ScytheUpgradeNpc").transform;
            root.position = ScytheNpcPos;
            Own(root);
            _scytheNpcRoot = root;

            if (_farmMeshes[GrindstoneMesh] == null) _farmMeshes[GrindstoneMesh] = StarterArt.Grinder();
            AttachStarterArt(root,_farmMeshes[GrindstoneMesh]);

            GameObject prefab = _gm.Bindings?.prefabHelperMechanic ?? _gm.Bindings?.prefabShopperBoy;
            Transform npc = _gm.V10SpawnByHeight("ScytheMaster_Char", prefab, ScytheNpcPos, 1.78f, 180f, new Color(1.0f, 0.90f, 0.72f));
            if (npc != null)
            {
                npc.SetParent(root, true);
                DressVillager(npc,Look.Smith);
            }
            _scytheNpcVisual = npc;
        }

        public string GetScytheNpcBubbleText()
        {
            if (MowerLevel >= RanchV10Rules.ToolMaxLevel(RanchV10Tool.Mower))
                return "⚔️ 镰刀大师 · 镰刀已满级 Lv.4 ✨";
            var recipe = GetToolRecipe(RanchV10Tool.Mower);
            int needJuice = recipe.items != null ? recipe.items[(int)RanchV10Resource.TomatoJuice] : 0;
            int haveJuice = GetAvailableResource((int)RanchV10Resource.TomatoJuice);
            bool ok = CanAfford(recipe);
            string tag = ok ? "✅ 站入升级!" : "需要:";
            return $"⚔️ 镰刀升级 Lv.{MowerLevel}→Lv.{MowerLevel + 1}\n{tag} 🧃{haveJuice}/{needJuice} + {recipe.gold}G";
        }

        private void TickScytheUpgradeNpc(float dt, bool modalOpen)
        {
            if (_scytheNpcRoot == null) return;
            if (_scytheNpcWarnCd > 0f) _scytheNpcWarnCd -= dt;

            // NPC 朝向玩家亲切张望
            if (_scytheNpcVisual != null)
            {
                Vector3 toPlayer = _gm.PlayerPos - ScytheNpcPos;
                toPlayer.y = 0f;
                if (toPlayer.sqrMagnitude > 0.25f && toPlayer.sqrMagnitude < 100f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                    _scytheNpcVisual.rotation = Quaternion.Slerp(_scytheNpcVisual.rotation, targetRot, Mathf.Clamp01(dt * 4f));
                }
            }

            if (modalOpen) { _scytheNpcHoldTimer = 0f; return; }

            Vector3 ringPos = ScytheNpcPos + new Vector3(0f, 0f, -1.35f);
            bool inZone = FlatDistance(_gm.PlayerPos, ringPos) <= 1.85f || FlatDistance(_gm.PlayerPos, ScytheNpcPos) <= 2.1f;
            if (!inZone)
            {
                _scytheNpcHoldTimer = Mathf.Max(0f, _scytheNpcHoldTimer - dt * 2.5f);
                return;
            }

            if (MowerLevel >= RanchV10Rules.ToolMaxLevel(RanchV10Tool.Mower))
            {
                _scytheNpcHoldTimer = 0f;
                return;
            }

            var recipe = GetToolRecipe(RanchV10Tool.Mower);
            if (!CanAfford(recipe))
            {
                _scytheNpcHoldTimer = 0f;
                if (_scytheNpcWarnCd <= 0f)
                {
                    _scytheNpcWarnCd = 3.5f;
                    int needJuice = recipe.items[(int)RanchV10Resource.TomatoJuice];
                    _gm.AddPopup(ScytheNpcPos + Vector3.up * 2.1f, $"⚔️ 升级镰刀需 🧃×{needJuice} + {recipe.gold}G", new Color(1.0f, 0.78f, 0.34f));
                }
                return;
            }

            _scytheNpcHoldTimer += dt;
            if (_scytheNpcHoldTimer >= ScytheNpcHoldSec)
            {
                _scytheNpcHoldTimer = 0f;
                if (TryUpgradeTool(RanchV10Tool.Mower))
                {
                    _gm.V10PlayUpgrade(ScytheNpcPos + Vector3.up * 1.1f);
                    _gm.V10PlayProduceSparkle(ScytheNpcPos + Vector3.up * 1.2f, 12);
                    _gm.AddPopup(ScytheNpcPos + Vector3.up * 2.2f, $"⚔️ 镰刀升至 Lv.{MowerLevel}！", new Color(1.0f, 0.90f, 0.25f));
                }
            }
        }

        // =====================================================================
        // 2c. 番茄地旁固定堆放区（NPC 收集番茄堆放于此，铁锹二级起自动送货）
        // =====================================================================
        private void BuildTomatoDropZone(RanchV10SaveData save)
        {
            _tomatoDropZoneCount = save != null ? Mathf.Clamp(save.tomatoDropZoneCount, 0, TomatoDropZoneCapacity) : 0;
            _tomatoDropZonePos = new Vector3(_tomatoFieldMaxX + 1.85f, 0.03f, TomatoFieldCenter.z + 0.65f);

            var root = new GameObject("V10_TomatoDropZone").transform;
            root.position = _tomatoDropZonePos;
            Own(root);
            _tomatoDropZoneRoot = root;

            if (_farmMeshes[PalletMesh] == null) _farmMeshes[PalletMesh] = StarterArt.Pallet();
            AttachStarterArt(root,_farmMeshes[PalletMesh]);

            // 最多展示三层，库存独立计算。
            for (int i = 0; i < _tomatoDropZoneSlots.Length; i++)
            {
                int layer = i / 4;
                int slot = i % 4;
                int col = slot % 2;
                int row = slot / 2;
                Vector3 localPos = new Vector3(col == 0 ? -0.32f : 0.32f, 0.24f + layer * 0.24f, row == 0 ? -0.26f : 0.26f);
                Transform tom = SpawnResourceVisual("StackedTomato_" + i, (int)RanchV10Resource.Tomato,
                    _tomatoDropZonePos + localPos, 0.32f);
                if (tom != null)
                {
                    tom.SetParent(root, true);
                    tom.gameObject.SetActive(false);
                }
                _tomatoDropZoneSlots[i] = tom;
            }
            SyncTomatoDropZoneVisuals();
        }

        private void SyncTomatoDropZoneVisuals()
        {
            for (int i = 0; i < _tomatoDropZoneSlots.Length; i++)
                if (_tomatoDropZoneSlots[i] != null) _tomatoDropZoneSlots[i].gameObject.SetActive(i < _tomatoDropZoneCount);
        }

        private void TickTomatoDropZone(float dt, bool modalOpen)
        {
            if (_tomatoDropZoneRoot == null || modalOpen || _tomatoDropZoneCount <= 0)
            {
                _tomatoDropZoneCollectCd = 0f;
                return;
            }
            Vector3 playerPos = _gm.PlayerPos;
            if (FlatDistance(playerPos, _tomatoDropZonePos) > 2.05f)
            {
                _tomatoDropZoneCollectCd = 0f;
                return;
            }
            int free = BagCapacity - BagCount - _bagInbound;
            if (free <= 0) return;

            _tomatoDropZoneCollectCd -= dt;
            if (_tomatoDropZoneCollectCd > 0f) return;
            _tomatoDropZoneCollectCd = 0.08f;

            _tomatoDropZoneCount--;
            SyncTomatoDropZoneVisuals();
            _bagInbound++;
            SpawnResourceFlight(_tomatoDropZonePos + Vector3.up * 0.45f, GetPlayerBackStackWorldPos(), (int)RanchV10Resource.Tomato, () =>
            {
                _bagInbound = Mathf.Max(0, _bagInbound - 1);
                if (!TryAddBag((int)RanchV10Resource.Tomato, 1))
                    AddToBagOrOverflow((int)RanchV10Resource.Tomato, 1);
                SyncPlayerBackStackVisuals(force: false);
                _gm.NotifyUiDirty();
            }, true);
            _gm.V10PlayPop(_collectionCombo++);
            _collectionComboTimer = 0.55f;

            // 若 NPC 之前因堆放区已满在发呆，立即唤醒干活！
            if (_rescueNpcState == "IdleFull" && _tomatoDropZoneCount < TomatoDropZoneCapacity)
            {
                _rescueNpcState = _rescueNpcCarried > 0 ? "CarryToZone" : "Work";
                _rescueNpcMotion?.TriggerHappyCheer();
            }
        }

        // =====================================================================
        // 5. 营救 NPC (+7.5, -34.0)：清障救出后自动帮玩家种番茄 + 收集堆放到固定区 + 体力系统 + 慢速移动！
        // =====================================================================
        private void BuildRescuableTomatoNpc(RanchV10SaveData save)
        {
            _tomatoNpcRescued = save != null && save.tomatoNpcRescued;
            _rescueNpcStamina = save != null ? Mathf.Clamp(save.tomatoNpcStamina, 0f, 100f) : 100f;
            _rescueNpcState = _rescueNpcStamina <= 0f ? "Resting" : "Work";
            _rescueNpcCarried = Mathf.Max(0, save?.helperCarried ?? 0);
            if (_rescueNpcCarried > 0) _rescueNpcState = "CarryToZone";
            _rescueNpcPos = _tomatoNpcRescued ? (TomatoFieldCenter + new Vector3(0f, 0.02f, -3.5f)) : RescueNpcOriginPos;

            GameObject prefab = _gm.Bindings?.prefabFarmer ?? _gm.Bindings?.prefabShopperGirl;
            Transform npc = Own(_gm.V10SpawnByHeight("V10_TomatoHelperNpc", prefab, _rescueNpcPos, 1.66f, 0f, new Color(1.0f, 0.88f, 0.82f)));
            DressVillager(npc,Look.Tomato);
            _rescueNpcVisual = npc;
            _rescueNpcMotion = npc != null ? npc.GetComponentInChildren<CozyMeshyPlayerMotion>(true) : null;

            if (_rescueNpcMotion == null && npc != null && npc.GetComponentInChildren<Animator>(true) != null)
                _rescueNpcMotion = npc.gameObject.AddComponent<CozyMeshyPlayerMotion>();
            _rescueNpcMotion?.BindFarm(this, null);
            if (_tomatoNpcRescued) return;

            // 围困 NPC 的 3 处 Lv.1 障碍（荆棘灌木 + 碎石木桩），清理完即刻营救成功
            var obsRoot = new GameObject("V10_RescueObstacles").transform;
            Own(obsRoot);

            Vector3[] offsets =
            {
                new Vector3(-1.35f, 0.02f, -0.75f),
                new Vector3( 1.35f, 0.02f, -0.75f),
                new Vector3( 0.00f, 0.02f,  1.45f)
            };
            Color[] colors =
            {
                new Color(0.28f, 0.56f, 0.20f),
                new Color(0.56f, 0.58f, 0.60f),
                new Color(0.52f, 0.34f, 0.16f)
            };
            Vector3[] scales =
            {
                new Vector3(1.15f, 0.95f, 1.15f),
                new Vector3(1.10f, 0.82f, 1.05f),
                new Vector3(1.25f, 0.90f, 0.88f)
            };

            for (int i = 0; i < offsets.Length; i++)
            {
                Vector3 wp = RescueNpcOriginPos + offsets[i];
                PrimitiveType pType = i == 2 ? PrimitiveType.Cube : PrimitiveType.Sphere;
                Transform obs = _gm.V10SpawnPrimitive("RescueObs_" + i, pType, wp + Vector3.up * (scales[i].y * 0.45f), scales[i], colors[i]);
                if (obs != null) obs.SetParent(obsRoot, true);
                _rescueObstacles.Add(new V10RescueObstacleRuntime
                {
                    visual = obs,
                    worldPos = wp,
                    baseScale = scales[i],
                    hp = 2.0f,
                    maxHp = 2.0f,
                    cleared = false
                });
            }
        }

        private void TickRescuableTomatoNpc(float dt, bool modalOpen)
        {
            if (_rescueNpcVisual == null) return;

            // A) 未营救状态：挥手求救 + 玩家靠近清理 3 处 Lv.1 障碍
            if (!_tomatoNpcRescued)
            {
                _rescueNpcWaveTimer += dt;
                float bob = Mathf.Abs(Mathf.Sin(_rescueNpcWaveTimer * 3.8f)) * 0.16f;
                _rescueNpcVisual.position = new Vector3(_rescueNpcPos.x, 0.04f + bob, _rescueNpcPos.z);

                Vector3 toPlayer = _gm.PlayerPos - _rescueNpcPos;
                toPlayer.y = 0f;
                if (toPlayer.sqrMagnitude > 0.2f)
                    _rescueNpcVisual.rotation = Quaternion.Slerp(_rescueNpcVisual.rotation, Quaternion.LookRotation(toPlayer.normalized, Vector3.up), Mathf.Clamp01(dt * 5f));

                int remaining = 0;
                for (int i = 0; i < _rescueObstacles.Count; i++)
                {
                    var ob = _rescueObstacles[i];
                    if (ob.cleared) continue;
                    remaining++;

                    if (ob.shakeTimer > 0f && ob.visual != null)
                    {
                        ob.shakeTimer = Mathf.Max(0f, ob.shakeTimer - dt);
                        float s = 1f + Mathf.Sin(ob.shakeTimer * 48f) * 0.15f;
                        ob.visual.localScale = new Vector3(ob.baseScale.x * s, ob.baseScale.y / s, ob.baseScale.z * s);
                        if (ob.shakeTimer <= 0f) ob.visual.localScale = ob.baseScale;
                    }

                    if (modalOpen) continue;
                    if (ob.hitCd > 0f) ob.hitCd -= dt;
                    if (FlatDistance(_gm.PlayerPos, ob.worldPos) <= 2.15f && ob.hitCd <= 0f)
                    {
                        ob.hitCd = 0.28f;
                        ob.shakeTimer = 0.18f;
                        ShowHandheldToolBriefly(i == 1 ? RanchV10Tool.Pick : RanchV10Tool.Axe);
                        TriggerFarmActionSlow(0.38f);
                        float dmg = 0.9f + (Mathf.Max(AxeLevel, PickLevel) - 1) * 0.5f;
                        ob.hp -= dmg;
                        _gm.V10PlayObstacleHit(ob.worldPos + Vector3.up * 0.5f, false);
                        if (ob.hp <= 0f)
                        {
                            ob.cleared = true;
                            remaining--;
                            if (ob.visual != null) ob.visual.gameObject.SetActive(false);
                            _gm.V10PlayObstacleHit(ob.worldPos + Vector3.up * 0.5f, true);
                            AddToBagOrOverflow(i == 1 ? (int)RanchV10Resource.Stone : (int)RanchV10Resource.Log, 2);
                            SpawnGroundCropDrop(ob.worldPos, (int)RanchV10Resource.WildGrass, 1);
                            _gm.AddPopup(ob.worldPos + Vector3.up * 1.4f, "💥 清除障碍 +1🌿", new Color(0.62f, 0.94f, 0.48f));
                        }
                    }
                }

                if (remaining <= 0)
                {
                    _tomatoNpcRescued = true;
                    _rescueNpcCheerTimer = 1.4f;
                    _rescueNpcMotion?.TriggerHappyCheer();
                    _gm.V10PlayUpgrade(_rescueNpcPos + Vector3.up * 1.1f);
                    _gm.V10PlayProduceSparkle(_rescueNpcPos + Vector3.up * 1.1f, 14);
                    _gm.ShowToast("🎉 营救成功！番茄小助手已前往番茄地帮你自动种番茄！");
                    _gm.AddPopup(_rescueNpcPos + Vector3.up * 2.1f, "🎉 谢谢你！我去帮你种番茄啦！", new Color(1.0f, 0.88f, 0.28f));
                    _gm.SaveAutoNow();
                    _gm.NotifyUiDirty();
                }
                return;
            }

            // B) 已营救状态：欢呼后奔向番茄地，以比玩家地里再慢 30% 的移速自动收集堆放 + 播苗浇水，带体力与满仓发呆！
            if (_rescueNpcCheerTimer > 0f)
            {
                _rescueNpcCheerTimer = Mathf.Max(0f, _rescueNpcCheerTimer - dt);
                float hop = Mathf.Abs(Mathf.Sin(_rescueNpcCheerTimer * 7f)) * 0.25f;
                _rescueNpcVisual.position = new Vector3(_rescueNpcPos.x, 0.04f + hop, _rescueNpcPos.z);
                return;
            }

            float npcSpeed = GetNpcMoveSpeed(); // 严格比玩家在地里 (50%) 再慢 30%！
            Vector3 restSpot = new Vector3(_tomatoFieldMaxX + 1.65f, 0.04f, TomatoFieldCenter.z - 2.0f);
            Vector3 idleFullSpot = new Vector3(_tomatoDropZonePos.x, 0.04f, _tomatoDropZonePos.z - 1.55f);

            // 1. 体力耗尽：走去旁边发呆恢复体力（+10/s，满 100% 自动复工）
            if (_rescueNpcState != "Resting" && _rescueNpcStamina <= 0f)
            {
                _rescueNpcState = "Resting";
                _rescueNpcTargetBed = -1;
                _rescueNpcWorkTimer = 0f;
                _rescueNpcIdleAnimCd = 0f;
                _rescueNpcMotion?.SetWorking(false);
                _rescueNpcMotion?.TriggerWipeSweat();
            }

            if (_rescueNpcState == "Resting")
            {
                _rescueNpcMotion?.SetWorking(false);
                _rescueNpcMotion?.SetCarry(_rescueNpcCarried > 0);
                if (MoveVisual(_rescueNpcVisual, ref _rescueNpcPos, restSpot, npcSpeed, dt))
                {
                    _rescueNpcStamina = Mathf.Min(100f, _rescueNpcStamina + 10.0f * dt);
                    _rescueNpcIdleAnimCd -= dt;
                    if (_rescueNpcIdleAnimCd <= 0f)
                    {
                        _rescueNpcIdleAnimCd = 3.2f;
                        _rescueNpcMotion?.TriggerWipeSweat();
                    }
                    if (_rescueNpcStamina >= 100f)
                    {
                        _rescueNpcState = _rescueNpcCarried > 0 ? "CarryToZone" : "Work";
                        _rescueNpcMotion?.TriggerHappyCheer();
                        _gm.AddPopup(_rescueNpcPos + Vector3.up * 1.95f, "✨ 体力恢复！继续干活", new Color(0.54f, 0.96f, 0.50f));
                    }
                }
                return;
            }

            // 铁锹二级解锁送货。满托盘时也能主动搬走一批，不会被旧存档卡住。
            if (PickLevel >= 2 && _juicerRoot != null)
            {
                if (_rescueNpcCarried == 0 && _tomatoDropZoneCount >= 2)
                {
                    if (!MoveVisual(_rescueNpcVisual, ref _rescueNpcPos, _tomatoDropZonePos, npcSpeed, dt)) return;
                    _rescueNpcCarried = Mathf.Min(TomatoNpcCarryCapacity, _tomatoDropZoneCount);
                    _tomatoDropZoneCount -= _rescueNpcCarried;
                    SyncTomatoDropZoneVisuals();
                    _rescueNpcState = "CarryToZone";
                }
                if (_rescueNpcCarried > 0 && (_rescueNpcState == "CarryToZone" || _rescueNpcState == "IdleFull"))
                {
                    _rescueNpcMotion?.SetWorking(false);
                    _rescueNpcMotion?.SetCarry(true);
                    _rescueNpcStamina = Mathf.Max(0f, _rescueNpcStamina - 1.6f * dt);
                    if (!MoveVisual(_rescueNpcVisual, ref _rescueNpcPos, TomatoJuicerPos + Vector3.left * 1.2f, npcSpeed, dt)) return;
                    _juicerInput += _rescueNpcCarried;
                    _rescueNpcCarried = 0;
                    _rescueNpcState = "Work";
                    _rescueNpcMotion?.SetCarry(false);
                    _gm.V10PlayProduceSparkle(TomatoJuicerPos + Vector3.up, 5);
                    return;
                }
            }

            // 一级助手在托盘满后等待收货。
            if (_rescueNpcState == "IdleFull")
            {
                _rescueNpcMotion?.SetWorking(false);
                _rescueNpcMotion?.SetCarry(_rescueNpcCarried > 0);
                if (_tomatoDropZoneCount < TomatoDropZoneCapacity)
                {
                    _rescueNpcState = _rescueNpcCarried > 0 ? "CarryToZone" : "Work";
                    _rescueNpcMotion?.TriggerHappyCheer();
                    return;
                }
                if (MoveVisual(_rescueNpcVisual, ref _rescueNpcPos, idleFullSpot, npcSpeed, dt))
                {
                    _rescueNpcIdleAnimCd -= dt;
                    if (_rescueNpcIdleAnimCd <= 0f)
                    {
                        _rescueNpcIdleAnimCd = 5.0f;
                        _rescueNpcMotion?.TriggerWipeSweat();
                    }
                }
                return;
            }

            // 3. 正在搬运番茄送往固定堆放区
            if (_rescueNpcState == "CarryToZone")
            {
                _rescueNpcMotion?.SetWorking(false);
                _rescueNpcMotion?.SetCarry(_rescueNpcCarried > 0);
                if (_tomatoDropZoneCount >= TomatoDropZoneCapacity)
                {
                    _rescueNpcState = "IdleFull";
                    return;
                }
                _rescueNpcStamina = Mathf.Max(0f, _rescueNpcStamina - 1.6f * dt);
                if (MoveVisual(_rescueNpcVisual, ref _rescueNpcPos, _tomatoDropZonePos, npcSpeed, dt))
                {
                    int room = TomatoDropZoneCapacity - _tomatoDropZoneCount;
                    int give = Mathf.Min(_rescueNpcCarried, room);
                    if (give > 0)
                    {
                        _tomatoDropZoneCount += give;
                        _rescueNpcCarried -= give;
                        SyncTomatoDropZoneVisuals();
                        _gm.V10PlayPop(3);
                        _gm.AddPopup(_tomatoDropZonePos + Vector3.up * 1.15f, $"+{give}🍅 堆放区 ({_tomatoDropZoneCount}/{TomatoDropZoneCapacity})", new Color(1f, 0.56f, 0.34f));
                    }
                    _rescueNpcMotion?.SetCarry(_rescueNpcCarried > 0);
                    if (_tomatoDropZoneCount >= TomatoDropZoneCapacity || _rescueNpcCarried > 0)
                        _rescueNpcState = "IdleFull";
                    else
                        _rescueNpcState = "Work";
                }
                return;
            }

            // 4. 常规干活状态：优先捡起地上的熟番茄搬去堆放区，捡完后再播苗与浇水！
            int nearestDropIdx = FindNearestGroundCropDrop(_rescueNpcPos, (int)RanchV10Resource.Tomato, out Vector3 dropPos);
            if (nearestDropIdx >= 0)
            {
                if (_tomatoDropZoneCount >= TomatoDropZoneCapacity)
                {
                    _rescueNpcState = "IdleFull";
                    return;
                }
                if (_rescueNpcCarried >= TomatoNpcCarryCapacity || _tomatoDropZoneCount + _rescueNpcCarried >= TomatoDropZoneCapacity)
                {
                    _rescueNpcState = "CarryToZone";
                    return;
                }
                _rescueNpcMotion?.SetWorking(false);
                _rescueNpcMotion?.SetCarry(_rescueNpcCarried > 0);
                _rescueNpcStamina = Mathf.Max(0f, _rescueNpcStamina - 1.6f * dt);
                if (MoveVisual(_rescueNpcVisual, ref _rescueNpcPos, dropPos, npcSpeed, dt))
                {
                    if (TryNpcPickupGroundCropDrop(nearestDropIdx, out int pickedQty))
                    {
                        _rescueNpcCarried += pickedQty;
                        _rescueNpcStamina = Mathf.Max(0f, _rescueNpcStamina - 7.0f);
                        _rescueNpcMotion?.SetCarry(true);
                        _gm.V10PlayPop(2);
                        // 若已抱满 4 个、或地上已经没有更多熟番茄、或再捡就满仓，立刻送去堆放区！
                        bool moreDrops = FindNearestGroundCropDrop(_rescueNpcPos, (int)RanchV10Resource.Tomato, out _) >= 0;
                        if (_rescueNpcCarried >= TomatoNpcCarryCapacity || !moreDrops || _tomatoDropZoneCount + _rescueNpcCarried >= TomatoDropZoneCapacity)
                            _rescueNpcState = "CarryToZone";
                    }
                }
                return;
            }

            if (_rescueNpcCarried > 0)
            {
                _rescueNpcState = _tomatoDropZoneCount >= TomatoDropZoneCapacity ? "IdleFull" : "CarryToZone";
                return;
            }

            // 堆放区已满时不再继续催产，站旁边发呆等玩家收货
            if (_tomatoDropZoneCount >= TomatoDropZoneCapacity)
            {
                _rescueNpcState = "IdleFull";
                return;
            }

            // 5. 寻找需要播苗或浇水的番茄格（必须地上番茄全部捡完且可开荒格全清才允许播苗）
            bool canSowTomato = CanStartNextTomatoSowRound();
            bool anyEmptyBed = HasAnyEmptyTomatoBed() && canSowTomato;
            V10TomatoBedRuntime target = null;
            if (_rescueNpcTargetBed >= 0 && _rescueNpcTargetBed < _tomatoBeds.Count)
            {
                var cur = _tomatoBeds[_rescueNpcTargetBed];
                if (anyEmptyBed ? (cur.stage == V10TomatoBedStage.Empty && canSowTomato)
                    : (cur.stage == V10TomatoBedStage.Seeded && cur.sowHoldTimer <= 0f))
                    target = cur;
            }
            if (target == null)
            {
                float bestDist = float.MaxValue;
                for (int i = 0; i < _tomatoBeds.Count; i++)
                {
                    var bed = _tomatoBeds[i];
                    bool valid = anyEmptyBed
                        ? (bed.stage == V10TomatoBedStage.Empty && canSowTomato)
                        : (bed.stage == V10TomatoBedStage.Seeded && bed.sowHoldTimer <= 0f);
                    if (!valid) continue;
                    float d = FlatDistance(_rescueNpcPos, bed.worldPos);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        target = bed;
                        _rescueNpcTargetBed = i;
                    }
                }
            }

            if (target == null)
            {
                _rescueNpcTargetBed = -1;
                _rescueNpcWorkTimer = 0f;
                _rescueNpcMotion?.SetWorking(false);
                _rescueNpcMotion?.SetCarry(false);
                // 全部在生长中时，站在旁边巡视守候顺便小幅回气
                if (MoveVisual(_rescueNpcVisual, ref _rescueNpcPos, restSpot, npcSpeed, dt))
                    _rescueNpcStamina = Mathf.Min(100f, _rescueNpcStamina + 2.5f * dt);
                return;
            }

            _rescueNpcStamina = Mathf.Max(0f, _rescueNpcStamina - 1.5f * dt);
            bool arrived = MoveVisual(_rescueNpcVisual, ref _rescueNpcPos, target.worldPos, npcSpeed, dt);
            if (!arrived)
            {
                _rescueNpcMotion?.SetWorking(false);
                return;
            }

            _rescueNpcMotion?.SetWorking(true);
            _rescueNpcWorkTimer += dt;
            if (_rescueNpcWorkTimer >= 0.85f)
            {
                _rescueNpcWorkTimer = 0f;
                Vector3 fwd = _rescueNpcVisual.forward;
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                if (target.stage == V10TomatoBedStage.Empty)
                    SowTomatoBed(target, _rescueNpcPos, fwd.normalized, byPlayer: false);
                else if (target.stage == V10TomatoBedStage.Seeded)
                    WaterTomatoBed(target, _rescueNpcPos, fwd.normalized, byPlayer: false);
                _rescueNpcStamina = Mathf.Max(0f, _rescueNpcStamina - 9.0f);
                _rescueNpcTargetBed = -1;
                _rescueNpcMotion?.SetWorking(false);
            }
        }

        private void TickTomatoLoop(float dt, bool modalOpen)
        {
            TickStarterWildGrass(dt, modalOpen);
            TickTomatoField(dt, modalOpen);
            TickTomatoDropZone(dt, modalOpen);
            TickTomatoJuicer(dt, modalOpen);
            TickScytheUpgradeNpc(dt, modalOpen);
            TickRescuableTomatoNpc(dt, modalOpen);
        }

        private void FillTomatoLoopSave(RanchV10SaveData save)
        {
            if (save == null) return;
            for (int i = 0; i < _rescueObstacles.Count; i++)
                if (_rescueObstacles[i].cleared) save.rescueMask |= 1 << i;
            save.tomatoNpcRescued = _tomatoNpcRescued;
            save.tomatoNpcStamina = _rescueNpcStamina;
            save.tomatoDropZoneCount = _tomatoDropZoneCount;
            save.tomatoJuicerInput = _juicerInput;
            save.tomatoJuicerOutput = _juicerOutput;
            save.tomatoPlants = new V10TomatoPlantSave[_tomatoBeds.Count];
            for (int i = 0; i < _tomatoBeds.Count; i++)
            {
                var b = _tomatoBeds[i];
                int st = b.stage == V10TomatoBedStage.PostHarvest ? (int)V10TomatoBedStage.Empty : (int)b.stage;
                int mask = 0;
                for (int p = 0; p < b.plants.Length; p++)
                    if (b.plants[p] != null && b.plants[p].dropped) mask |= 1 << p;
                save.tomatoPlants[i] = new V10TomatoPlantSave
                {
                    index = b.index,
                    stage = st, droppedMask = mask,
                    growth = b.stage == V10TomatoBedStage.Growing ? b.growth : 0f
                };
            }
        }
    }
}
