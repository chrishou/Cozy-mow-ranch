using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyMowRanch
{
    public enum V10FieldPhase
    {
        Sowing = 0,     // 1. 播种阶段（满 80% 自动补齐 100% 并进入洒水）
        Watering = 1,   // 2. 洒水阶段（满 80% 自动补齐 100% 并开始生长）
        Growing = 2,    // 3. 生长阶段（必须 100% 完全成熟后才允许收割）
        Harvesting = 3  // 4. 收割阶段（必须全部收割完毕后才允许重新播种）
    }

    public enum V10FarmTileState
    {
        LockedExpand = 0, // 未开荒石块格（需铁锹挖掉石头解锁，不花钱）
        Wilderness = 1,   // 待挖石头格（同上，向后兼容旧存档）
        EmptySoil = 2,    // 已开耕地（玩家面向空耕地自动撒一把种子，随后按株慢慢长大、按株收割）
        Growing = 3,      // 兼容旧存档状态（运行态细粒度由 RanchGrassSystem 每株独立驱动）
        Mature = 4        // 兼容旧存档状态
    }

    public sealed class V10FarmTileRuntime
    {
        public int group;        // 0=Wheat, 1=Clover, 2=Alfalfa
        public int row;          // 0..2
        public int col;          // 0..2
        public int tileIndex;    // 0..8 within group
        public Vector3 worldPos;
        public float minX, maxX, minZ, maxZ;
        public float tileWidth, tileDepth;
        public V10FarmTileState state;
        public int requiredShovelLv = 1; // 挖石头开地所需铁锹等级 (Lv.1~4)
        public float obstacleHp = 3f;
        public float obstacleMaxHp = 3f;
        public float growthProgress;     // 兼容存盘
        public float cachedAvgGrowth;
        public int cachedEmptyCount;
        public int cachedGrowingCount;
        public int cachedMatureCount;
        public float actionCooldown;
        public float shakeTimer;

        public Transform root;
        public Transform soilVisual;
        public Transform weedRockRoot;
    }

    /// <summary>
    /// 物理感前向撒种粒子 + 地上掉落可拾取作物(带作物图标) + 玩家背后真实堆叠 +
    /// 默认 5m×4m 免费起步农田 + 挖石头(需高级铁锹)免费开地系统（零 GC）：
    /// 1. 起步即赠送 5m×4m 耕好的黄金麦田空地，零花费，面向空地即朝正前方撒出一把带重力弹跳的物理种子；
    /// 2. GPT 原生 GPU 实例化小麦/牧草/紫花苜蓿草簇从嫩芽按株慢慢长高成熟；
    /// 3. 割草只割玩家面前的成熟草株，不整块瞬清；割下的作物掉在地上并悬停作物图标，走过去拾取飞到玩家背后背堆；
    /// 4. 其余农田不花钱扩建，全部靠铁锹挖掉覆盖的石头免费解锁（越往外/越往北需铁锹 Lv.2~Lv.4）。
    /// </summary>
    public sealed partial class RanchV10System
    {
        public const int FarmGridSide = 3;
        public const int FarmTilesPerGroup = FarmGridSide * FarmGridSide; // 9 tiles per field
        private readonly List<V10FarmTileRuntime> _farmTiles = new List<V10FarmTileRuntime>(27);
        private Material[] _farmGroupSoilMats;
        private readonly float[] _fieldSoilWetness = new float[3];
        private Material _farmSeedMat;
        private Material _farmWaterMat;
        private Material _dropRingMat;
        private static readonly Color DrySoilColor = new Color(0.45f, 0.30f, 0.17f);
        private static readonly Color WetSoilColor = new Color(0.25f, 0.15f, 0.08f);

        // 1. 预分配物理撒种粒子池（0 GC）
        private struct SeedParticle
        {
            public Transform tf;
            public Vector3 pos;
            public Vector3 vel;
            public float life;
            public float maxLife;
            public bool grounded;
            public bool active;
        }
        private const int SeedPoolSize = 36;
        private readonly SeedParticle[] _seedPool = new SeedParticle[SeedPoolSize];
        private int _seedCursor;
        private float _sowActionCooldown;

        // 1b. 预分配物理洒水粒子池（0 GC）
        private const int WaterPoolSize = 42;
        private readonly SeedParticle[] _waterPool = new SeedParticle[WaterPoolSize];
        private int _waterCursor;
        private float _waterActionCooldown;

        // 2. 割草掉落在地上的作物拾取物（带 3D 束 + 悬浮作物图标 + 金色地面光环）
        private sealed class V10GroundCropDrop
        {
            public Transform root;
            public Transform iconBillboard;
            public int resource;
            public int qty;
            public Vector3 startPos;
            public Vector3 landPos;
            public float age;
            public bool collecting;
        }
        private readonly List<V10GroundCropDrop> _groundCropDrops = new List<V10GroundCropDrop>(48);

        // 3. 玩家背后木箱 2×2 四格一层堆叠挂载点（压在下面的不渲染，仅显示最顶上 4 个）
        private Transform _playerBackStackMount;
        private Transform _backStackUnderFiller;
        private readonly List<Transform> _backStackVisuals = new List<Transform>(4);
        private readonly List<int> _backStackTypes = new List<int>(64);
        private int _lastBackStackHash = -1;
        private int _lastBackStackTotal;
        private float _tileStatsSyncTimer;
        private float _farmActionSlowTimer;
        private float _farmActionSpeedMult = 1f;

        /// <summary>执行播种/洒水/割草/挖石等农作操作时，移动速度平滑降至 70%。</summary>
        public float FarmActionSpeedMult => _farmActionSpeedMult;

        public void TriggerFarmActionSlow(float holdSeconds = 0.42f)
        {
            if (holdSeconds > _farmActionSlowTimer) _farmActionSlowTimer = holdSeconds;
        }

        // 4. 整块农田统一四段生命周期（播种 95%边缘满 → 洒水 95%边缘满 → 100%成熟 → 95%边缘收割完重播）
        private readonly V10FieldPhase[] _fieldPhase = new V10FieldPhase[3];
        private readonly int[] _fieldEmptyCounts = new int[3];
        private readonly int[] _fieldSeededCounts = new int[3];
        private readonly int[] _fieldWateredCounts = new int[3];
        private readonly int[] _fieldGrowingCounts = new int[3];
        private readonly int[] _fieldMatureCounts = new int[3];
        private readonly float[] _fieldAvgGrowth = new float[3];
        private readonly float[] _fieldSowLockWarnCd = new float[3];

        public V10FieldPhase GetFieldPhase(int group) =>
            (group >= 0 && group < 3) ? _fieldPhase[group] : V10FieldPhase.Sowing;

        public bool IsFieldLockedForHarvest(int group) =>
            group >= 0 && group < 3 && _fieldPhase[group] == V10FieldPhase.Harvesting;

        public int GetFieldRemainingPlants(int group) =>
            (group >= 0 && group < 3) ? (_fieldGrowingCounts[group] + _fieldMatureCounts[group]) : 0;

        public float GetFieldAvgGrowth(int group) =>
            (group >= 0 && group < 3) ? _fieldAvgGrowth[group] : 0f;

        public float GetFieldPhaseProgress01(int group)
        {
            if (group < 0 || group >= 3) return -1f;
            int total = _fieldEmptyCounts[group] + _fieldSeededCounts[group] + _fieldWateredCounts[group] + _fieldGrowingCounts[group] + _fieldMatureCounts[group];
            if (total <= 0) return -1f;
            switch (_fieldPhase[group])
            {
                case V10FieldPhase.Sowing:
                    return _fieldSeededCounts[group] > 0 ? Mathf.Clamp01(_fieldSeededCounts[group] / (total * 0.95f)) : -1f;
                case V10FieldPhase.Watering:
                    int waterPool = _fieldSeededCounts[group] + _fieldWateredCounts[group];
                    return waterPool > 0 && _fieldWateredCounts[group] > 0 ? Mathf.Clamp01(_fieldWateredCounts[group] / (waterPool * 0.95f)) : -1f;
                case V10FieldPhase.Growing:
                    return Mathf.Clamp01(_fieldAvgGrowth[group]);
                case V10FieldPhase.Harvesting:
                    int harvested = total - (_fieldMatureCounts[group] + _fieldGrowingCounts[group]);
                    return harvested > 0 ? Mathf.Clamp01(harvested / (total * 0.95f)) : -1f;
                default:
                    return -1f;
            }
        }

        public void NotifyFieldHarvested(int group)
        {
            if (group < 0 || group >= 3) return;
            _fieldPhase[group] = V10FieldPhase.Harvesting;
        }

        public IReadOnlyList<V10FarmTileRuntime> FarmTiles => _farmTiles;
        public bool HasClearedAnyStarterFarmTile
        {
            get
            {
                for (int i = 0; i < _farmTiles.Count; i++)
                    if (_farmTiles[i].group == 0 && _farmTiles[i].state >= V10FarmTileState.EmptySoil)
                        return true;
                return false;
            }
        }

        private void ClearFarmTiles()
        {
            _farmTiles.Clear();
            _groundCropDrops.Clear();
            _backStackVisuals.Clear();
            _backStackTypes.Clear();
            _playerBackStackMount = null;
            _backStackUnderFiller = null;
            _lastBackStackHash = -1;
            _lastBackStackTotal = 0;
            _farmActionSlowTimer = 0f;
            _farmActionSpeedMult = 1f;
            Array.Clear(_fieldPhase, 0, _fieldPhase.Length);
            Array.Clear(_fieldEmptyCounts, 0, _fieldEmptyCounts.Length);
            Array.Clear(_fieldSeededCounts, 0, _fieldSeededCounts.Length);
            Array.Clear(_fieldWateredCounts, 0, _fieldWateredCounts.Length);
            Array.Clear(_fieldGrowingCounts, 0, _fieldGrowingCounts.Length);
            Array.Clear(_fieldMatureCounts, 0, _fieldMatureCounts.Length);
            Array.Clear(_fieldAvgGrowth, 0, _fieldAvgGrowth.Length);
            Array.Clear(_fieldSowLockWarnCd, 0, _fieldSowLockWarnCd.Length);
            for (int i = 0; i < _seedPool.Length; i++) _seedPool[i] = default;
            for (int i = 0; i < _waterPool.Length; i++) _waterPool[i] = default;
            if (_gm != null && _gm.Bindings != null && _gm.Bindings.grassSystem != null)
                _gm.Bindings.grassSystem.SetFarmTileGrowthMode(false);
        }

        private static Material CreateToonColorMaterial(Color c)
        {
            Shader toon = Shader.Find("CozyMow/CozyToonURP") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(toon) { color = c, hideFlags = HideFlags.DontSave };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            return m;
        }

        private static void SetToonColor(Material m, Color c)
        {
            if (m == null) return;
            m.color = c;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        }

        private void EnsureFarmTileMaterials()
        {
            if (_farmGroupSoilMats != null) return;
            _farmGroupSoilMats = new Material[3];
            for (int g = 0; g < 3; g++)
                _farmGroupSoilMats[g] = CreateToonColorMaterial(DrySoilColor);
            _farmSeedMat = CreateToonColorMaterial(new Color(0.92f, 0.72f, 0.26f));
            _farmWaterMat = CreateToonColorMaterial(new Color(0.28f, 0.78f, 0.95f));
            _dropRingMat = CreateToonColorMaterial(new Color(1.00f, 0.88f, 0.34f));
        }

        private void InitializeFarmTiles(RanchV10SaveData save)
        {
            _farmTiles.Clear();
            _groundCropDrops.Clear();
            _backStackVisuals.Clear();
            _backStackTypes.Clear();
            _lastBackStackHash = -1;
            _sowActionCooldown = 0f;
            EnsureFarmTileMaterials();

            // 隐藏旧版 SubPlot 2/3 的静态障碍，改由石块开地系统统一管理
            string[] legacyObs =
            {
                "Obstacles_Wheat_2", "Obstacles_Wheat_3",
                "Obstacles_Clover_2", "Obstacles_Clover_3",
                "Obstacles_Alfalfa_2", "Obstacles_Alfalfa_3"
            };
            for (int p = 0; p < legacyObs.Length; p++)
            {
                var go = GameObject.Find(legacyObs[p]);
                if (go != null) go.SetActive(false);
            }

            Bounds[] fallbackBounds =
            {
                new Bounds(new Vector3( 21.00f, 0.02f, -44.00f), new Vector3(14.5f, 0.2f, 10.0f)),
                new Bounds(new Vector3(-19.75f, 0.02f,  11.75f), new Vector3(13.5f, 0.2f, 10.5f)),
                new Bounds(new Vector3(  8.50f, 0.02f,  18.25f), new Vector3( 7.0f, 0.2f, 14.5f))
            };

            var saveMap = new Dictionary<int, V10FarmTileSave>(32);
            if (save?.farmTiles != null)
            {
                for (int i = 0; i < save.farmTiles.Length; i++)
                {
                    var s = save.farmTiles[i];
                    if (s != null) saveMap[s.group * 16 + s.tileIndex] = s;
                }
            }

            var farmRoot = new GameObject("V10_InteractiveFarmTiles").transform;
            Own(farmRoot);

            // 初始化物理种子粒子池
            var seedRoot = new GameObject("V10_SeedParticlePool").transform;
            seedRoot.SetParent(farmRoot, false);
            for (int i = 0; i < SeedPoolSize; i++)
            {
                var sg = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sg.name = "Seed_" + i;
                UnityEngine.Object.Destroy(sg.GetComponent<Collider>());
                sg.transform.SetParent(seedRoot, false);
                sg.transform.localScale = new Vector3(0.09f, 0.055f, 0.13f);
                var r = sg.GetComponent<Renderer>();
                if (r != null) { r.sharedMaterial = _farmSeedMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                sg.SetActive(false);
                _seedPool[i] = new SeedParticle { tf = sg.transform, active = false };
            }

            // 初始化物理洒水粒子池
            var waterRoot = new GameObject("V10_WaterParticlePool").transform;
            waterRoot.SetParent(farmRoot, false);
            for (int i = 0; i < WaterPoolSize; i++)
            {
                var wg = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                wg.name = "WaterDrop_" + i;
                UnityEngine.Object.Destroy(wg.GetComponent<Collider>());
                wg.transform.SetParent(waterRoot, false);
                wg.transform.localScale = new Vector3(0.11f, 0.11f, 0.16f);
                var wr = wg.GetComponent<Renderer>();
                if (wr != null) { wr.sharedMaterial = _farmWaterMat; wr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                wg.SetActive(false);
                _waterPool[i] = new SeedParticle { tf = wg.transform, active = false };
            }
            _waterActionCooldown = 0f;

            if (_gm != null && _gm.Bindings != null && _gm.Bindings.grassSystem != null)
                _gm.Bindings.grassSystem.SetFarmTileGrowthMode(true);

            for (int g = 0; g < 3; g++)
            {
                Bounds fb = GetCombinedFarmGroupBounds(g, fallbackBounds[g]);

                // 小麦田精确切出 5m × 4m 默认起步格 (位于右下角麦田最靠西侧 col=0，方便从出生点与鸡栏往返)，其余 8 格严丝合缝铺满整块麦田！
                float[] xEdges;
                float[] zEdges;
                if (g == 0 && fb.size.x >= 10f && fb.size.z >= 8f)
                {
                    float startMaxX = fb.min.x + 5.0f;
                    float midX = (startMaxX + fb.max.x) * 0.5f;
                    xEdges = new[] { fb.min.x, startMaxX, midX, fb.max.x };

                    float z1 = fb.min.z + 2.0f;
                    float z2 = Mathf.Min(fb.max.z - 1.5f, z1 + 4.0f);
                    zEdges = new[] { fb.min.z, z1, z2, fb.max.z };
                }
                else
                {
                    float sx = fb.size.x / FarmGridSide;
                    float sz = fb.size.z / FarmGridSide;
                    xEdges = new[] { fb.min.x, fb.min.x + sx, fb.min.x + sx * 2f, fb.max.x };
                    zEdges = new[] { fb.min.z, fb.min.z + sz, fb.min.z + sz * 2f, fb.max.z };
                }

                for (int row = 0; row < FarmGridSide; row++)
                {
                    for (int col = 0; col < FarmGridSide; col++)
                    {
                        int idx = row * FarmGridSide + col;
                        float minX = xEdges[col];
                        float maxX = xEdges[col + 1];
                        float minZ = zEdges[row];
                        float maxZ = zEdges[row + 1];
                        float w = maxX - minX;
                        float d = maxZ - minZ;
                        Vector3 pos = new Vector3((minX + maxX) * 0.5f, 0.02f, (minZ + maxZ) * 0.5f);

                        // 所有农田格初始均为待开荒荒地，必须先把当前工具等级可开荒的地块全部清理完毕后才能开始播种！
                        int reqShovel = ComputeRequiredShovelLevel(g, row, col);
                        float maxHp = 1.6f + (reqShovel - 1) * 1.2f;

                        V10FarmTileState initState = V10FarmTileState.LockedExpand;
                        float initGrow = 0f;
                        float initHp = maxHp;
                        if (saveMap.TryGetValue(g * 16 + idx, out var savedTile))
                        {
                            initState = (V10FarmTileState)Mathf.Clamp(savedTile.state, 0, 4);
                            initGrow = Mathf.Clamp01(savedTile.growthProgress);
                            if (initState >= V10FarmTileState.EmptySoil) initHp = 0f;
                        }

                        var tile = new V10FarmTileRuntime
                        {
                            group = g,
                            row = row,
                            col = col,
                            tileIndex = idx,
                            worldPos = pos,
                            minX = minX - 0.06f,
                            maxX = maxX + 0.06f,
                            minZ = minZ - 0.06f,
                            maxZ = maxZ + 0.06f,
                            tileWidth = w,
                            tileDepth = d,
                            state = initState,
                            requiredShovelLv = reqShovel,
                            obstacleHp = initHp,
                            obstacleMaxHp = maxHp,
                            growthProgress = initGrow
                        };
                        BuildFarmTileVisuals(tile, farmRoot);
                        SyncFarmTileVisuals(tile, pushGrass: true);
                        _farmTiles.Add(tile);
                    }
                }
            }

            EnsurePlayerBackStackMount();
            SyncPlayerBackStackVisuals(force: true);
            // 还原各块整田阶段
            for (int g = 0; g < 3; g++)
            {
                bool hasMature = false, hasGrowing = false;
                for (int i = 0; i < _farmTiles.Count; i++)
                {
                    var t = _farmTiles[i];
                    if (t.group != g) continue;
                    if (t.state == V10FarmTileState.Mature) hasMature = true;
                    else if (t.state == V10FarmTileState.Growing) hasGrowing = true;
                }
                _fieldPhase[g] = hasMature ? V10FieldPhase.Harvesting : (hasGrowing ? V10FieldPhase.Growing : V10FieldPhase.Sowing);
                _fieldSoilWetness[g] = (_fieldPhase[g] == V10FieldPhase.Growing || _fieldPhase[g] == V10FieldPhase.Harvesting) ? 1f : 0f;
                if (_farmGroupSoilMats != null && _farmGroupSoilMats[g] != null)
                    SetToonColor(_farmGroupSoilMats[g], Color.Lerp(DrySoilColor, WetSoilColor, _fieldSoilWetness[g]));
            }
        }

        private void TickFieldSoilMoistureSmooth(float dt)
        {
            if (_farmGroupSoilMats == null) return;
            for (int g = 0; g < 3; g++)
            {
                float targetWet = 0f;
                if (_fieldPhase[g] == V10FieldPhase.Growing || _fieldPhase[g] == V10FieldPhase.Harvesting) targetWet = 1f;
                else if (_fieldPhase[g] == V10FieldPhase.Watering)
                {
                    int pool = _fieldSeededCounts[g] + _fieldWateredCounts[g];
                    targetWet = pool > 0 ? Mathf.Clamp01(_fieldWateredCounts[g] / (pool * 0.95f)) : 0f;
                }
                if (Mathf.Abs(_fieldSoilWetness[g] - targetWet) > 0.004f)
                {
                    _fieldSoilWetness[g] = Mathf.Lerp(_fieldSoilWetness[g], targetWet, Mathf.Clamp01(dt * 2.8f));
                    if (_farmGroupSoilMats[g] != null)
                        SetToonColor(_farmGroupSoilMats[g], Color.Lerp(DrySoilColor, WetSoilColor, _fieldSoilWetness[g]));
                }
            }
        }

        private static int ComputeRequiredShovelLevel(int group, int row, int col)
        {
            if (group == 0)
            {
                // 麦田：紧贴西侧 5×4 起步区 (col=0) 的周边格用 Lv.1 铁锹可挖，最东侧格 (col=2) 需升级 Lv.2 铁锹
                return col == 2 ? 2 : 1;
            }
            if (group == 1)
            {
                // 北西牧草田：东半边需 Lv.2 铁锹，西半边需 Lv.3 铁锹
                return col == 0 ? 3 : 2;
            }
            // 北东苜蓿田：南半边需 Lv.3 铁锹，最北端需满级 Lv.4 铁锹
            return row == 2 ? 4 : 3;
        }

        private Bounds GetCombinedFarmGroupBounds(int group, Bounds fallback)
        {
            bool hasAny = false;
            Bounds combined = default;
            for (int lv = 0; lv < 3; lv++)
            {
                int plotIdx = RanchV10Nodes.PlotIndex(group, lv);
                if (plotIdx < 0 || plotIdx >= _nodes.SubPlotBounds.Length) continue;
                Bounds b = _nodes.SubPlotBounds[plotIdx];
                if (b.size.sqrMagnitude <= 0.25f) continue;
                if (!hasAny) { combined = b; hasAny = true; }
                else combined.Encapsulate(b);
            }
            return hasAny ? combined : fallback;
        }

        private void BuildFarmTileVisuals(V10FarmTileRuntime tile, Transform parent)
        {
            var root = new GameObject($"FarmTile_{tile.group}_{tile.row}_{tile.col}").transform;
            root.SetParent(parent, false);
            root.position = tile.worldPos;
            tile.root = root;

            // 1. 翻耕后的深棕耕地土块（无缝拼接成一整块连续农田，GPT 作物从上面长出来）
            var soilGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            soilGo.name = "PlowedSoil";
            UnityEngine.Object.Destroy(soilGo.GetComponent<Collider>());
            soilGo.transform.SetParent(root, false);
            soilGo.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            soilGo.transform.localScale = new Vector3(tile.tileWidth + 0.06f, 0.05f, tile.tileDepth + 0.06f);
            var sr = soilGo.GetComponent<Renderer>();
            if (sr != null && _farmGroupSoilMats != null) { sr.sharedMaterial = _farmGroupSoilMats[tile.group]; sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            tile.soilVisual = soilGo.transform;

            // 2. 未解锁农田格上的石头堆（按铁锹等级越高，石块越粗壮，需用对应等级铁锹挖掉解锁）
            var wrRoot = new GameObject("DigRocks").transform;
            wrRoot.SetParent(root, false);
            wrRoot.localPosition = Vector3.zero;
            tile.weedRockRoot = wrRoot;

            float tierScale = 0.85f + (tile.requiredShovelLv - 1) * 0.22f;
            DressRocks(wrRoot,tile.requiredShovelLv,tile.tileIndex);
            var blocker = new GameObject("FarmRock_0").transform;
            blocker.SetParent(wrRoot,false);
            blocker.localPosition = new Vector3(tile.tileWidth*0.013f,0.22f*tierScale,-tile.tileDepth*0.026f);
            blocker.localRotation = Quaternion.Euler(14f,tile.tileIndex*23f,12f);
            blocker.gameObject.AddComponent<BoxCollider>().size = new Vector3(1,0.72f,0.88f)*(0.86f*tierScale);
        }

        private void SyncFarmTileVisuals(V10FarmTileRuntime tile, bool pushGrass = true)
        {
            if (tile == null) return;
            bool isRockLocked = tile.state == V10FarmTileState.LockedExpand || tile.state == V10FarmTileState.Wilderness;
            if (tile.weedRockRoot != null) tile.weedRockRoot.gameObject.SetActive(isRockLocked);
            if (tile.soilVisual != null) tile.soilVisual.gameObject.SetActive(!isRockLocked);

            if (pushGrass && _gm != null && _gm.Bindings != null && _gm.Bindings.grassSystem != null)
            {
                int grassState = isRockLocked ? 0 : (int)tile.state;
                _gm.Bindings.grassSystem.ApplyFarmTileGrowth(
                    tile.group, tile.minX, tile.maxX, tile.minZ, tile.maxZ,
                    grassState, tile.growthProgress, triggerCutPop: false);
            }
        }

        public bool IsFarmGroupOpened(int group)
        {
            if (group == 0) return true;
            if (group == 1) return IsPlotZoneCompleted("plot_bridge_left") || IsPlotZoneCompleted("plot_north_west_pasture");
            if (group == 2) return IsPlotZoneCompleted("plot_bridge_right") || IsPlotZoneCompleted("plot_north_east_pasture");
            return false;
        }

        /// <summary>统计某块农田中当前工具等级已可清理但尚未清理完毕的荒地格数。</summary>
        public int CountClearableLockedFarmTiles(int group)
        {
            int cnt = 0;
            int shovelLv = GetToolLevel(RanchV10Tool.Pick);
            for (int i = 0; i < _farmTiles.Count; i++)
            {
                var t = _farmTiles[i];
                if (t.group == group && t.state < V10FarmTileState.EmptySoil && shovelLv >= t.requiredShovelLv)
                    cnt++;
            }
            return cnt;
        }

        /// <summary>该石块农田格是否可被铁锹交互（当前可开荒格直接允许挖掘，高一级锁格允许靠近查看等级提示）。</summary>
        public bool IsFarmTileDiggable(V10FarmTileRuntime tile)
        {
            if (tile == null || tile.state >= V10FarmTileState.EmptySoil) return false;
            if (!IsFarmGroupOpened(tile.group)) return false;
            return true;
        }

        /// <summary>统计某种资源当前尚未被玩家捡起的地上掉落数量（总件数）。</summary>
        public int CountUncollectedGroundDropsByResource(int resource)
        {
            int total = 0;
            for (int i = 0; i < _groundCropDrops.Count; i++)
            {
                var d = _groundCropDrops[i];
                if (d != null && d.root != null && !d.collecting && d.resource == resource)
                    total += Mathf.Max(1, d.qty);
            }
            return total;
        }

        private int FindNearestGroundCropDrop(Vector3 fromPos, int resource, out Vector3 dropPos)
        {
            int bestIdx = -1;
            float bestDist = float.MaxValue;
            dropPos = Vector3.zero;
            for (int i = 0; i < _groundCropDrops.Count; i++)
            {
                var d = _groundCropDrops[i];
                if (d == null || d.root == null || d.collecting || d.resource != resource || d.age < 0.34f) continue;
                float dist = FlatDistance(fromPos, d.landPos);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    bestIdx = i;
                    dropPos = d.landPos;
                }
            }
            return bestIdx;
        }

        private bool TryNpcPickupGroundCropDrop(int index, out int qty)
        {
            qty = 0;
            if (index < 0 || index >= _groundCropDrops.Count) return false;
            var drop = _groundCropDrops[index];
            if (drop == null || drop.root == null || drop.collecting) return false;
            qty = Mathf.Max(1, drop.qty);
            UnityEngine.Object.Destroy(drop.root.gameObject);
            _groundCropDrops.RemoveAt(index);
            return true;
        }

        /// <summary>统计某块常规农田（小麦/牧草/苜蓿）地上尚未捡完的作物数。</summary>
        public int CountUncollectedFieldCropDrops(int group)
        {
            int res = RanchV10Rules.CropResourceForGroup(group);
            return res >= 0 ? CountUncollectedGroundDropsByResource(res) : 0;
        }

        public string GetWholeFieldHintText(int group)
        {
            if (group < 0 || group >= 3) return string.Empty;
            int cropRes = RanchV10Rules.CropResourceForGroup(group);
            string cropName = RanchV10Rules.ResourceNames[cropRes];
            int clearableRem = CountClearableLockedFarmTiles(group);
            if (_fieldPhase[group] == V10FieldPhase.Sowing && clearableRem > 0)
                return $"⛏️ {cropName}田开荒中 · 剩 {clearableRem} 块可清理（全清后才能播种）";
            int uncollected = CountUncollectedFieldCropDrops(group);
            if (_fieldPhase[group] == V10FieldPhase.Sowing && uncollected > 0)
                return $"{RanchV10Rules.ResourceIcons[cropRes]} 地上还有 {uncollected} 份{cropName}没捡完（捡完才能播种）";
            int total = _fieldEmptyCounts[group] + _fieldSeededCounts[group] + _fieldWateredCounts[group] + _fieldGrowingCounts[group] + _fieldMatureCounts[group];
            switch (_fieldPhase[group])
            {
                case V10FieldPhase.Sowing:
                    if (_fieldSeededCounts[group] > 0 && total > 0)
                    {
                        int pct = Mathf.Min(99, Mathf.RoundToInt(_fieldSeededCounts[group] / (total * 0.95f) * 100f));
                        return $"🌱 {cropName}田播种中 {pct}%（满 95% 且仅剩边缘自动补全）";
                    }
                    return $"🌱 {cropName}田空耕地 · 面向耕地撒种";
                case V10FieldPhase.Watering:
                    int waterPool = _fieldSeededCounts[group] + _fieldWateredCounts[group];
                    if (_fieldWateredCounts[group] > 0 && waterPool > 0)
                    {
                        int pct = Mathf.Min(99, Mathf.RoundToInt(_fieldWateredCounts[group] / (waterPool * 0.95f) * 100f));
                        return $"💧 {cropName}田洒水中 {pct}%（满 95% 且仅剩边缘自动生长）";
                    }
                    return $"💧 {cropName}田已播完！走过田地开始洒水";
                case V10FieldPhase.Growing:
                    int growPct = Mathf.Min(99, Mathf.RoundToInt(_fieldAvgGrowth[group] * 100f));
                    return $"🌿 整片{cropName}田生长中 {growPct}%（完全成熟后可收割）";
                case V10FieldPhase.Harvesting:
                    int rem = _fieldMatureCounts[group] + _fieldGrowingCounts[group];
                    int harvPct = total > 0 ? Mathf.Min(99, Mathf.RoundToInt((total - rem) / (total * 0.95f) * 100f)) : 0;
                    return $"🌾 {cropName}田收割中 {harvPct}%（满 95% 且仅剩边缘收尾）";
                default:
                    return string.Empty;
            }
        }

        private bool TryGetUnlockedFieldBounds(int group, out float minX, out float maxX, out float minZ, out float maxZ)
        {
            minX = minZ = float.MaxValue;
            maxX = maxZ = float.MinValue;
            bool any = false;
            for (int i = 0; i < _farmTiles.Count; i++)
            {
                var t = _farmTiles[i];
                if (t.group != group || t.state < V10FarmTileState.EmptySoil) continue;
                if (t.minX < minX) minX = t.minX;
                if (t.maxX > maxX) maxX = t.maxX;
                if (t.minZ < minZ) minZ = t.minZ;
                if (t.maxZ > maxZ) maxZ = t.maxZ;
                any = true;
            }
            return any;
        }

        public Vector3 GetUnlockedFieldCenter(int group)
        {
            Vector3 sum = Vector3.zero;
            int cnt = 0;
            for (int i = 0; i < _farmTiles.Count; i++)
            {
                var t = _farmTiles[i];
                if (t.group == group && t.state >= V10FarmTileState.EmptySoil)
                {
                    sum += t.worldPos;
                    cnt++;
                }
            }
            return cnt > 0 ? sum / cnt : Vector3.zero;
        }

        public string GetFarmTileHintText(V10FarmTileRuntime tile)
        {
            if (tile == null) return string.Empty;
            if (tile.state < V10FarmTileState.EmptySoil)
            {
                if (!IsFarmTileDiggable(tile)) return string.Empty;
                return PickLevel >= tile.requiredShovelLv
                    ? $"⛏️ 挖石头免费开地 [铁锹 Lv.{tile.requiredShovelLv}]"
                    : $"🔒 需铁匠铺升级 铁锹 Lv.{tile.requiredShovelLv}";
            }
            return GetWholeFieldHintText(tile.group);
        }

        public Vector3 GetStarterFarmGuideTarget()
        {
            for (int i = 0; i < _farmTiles.Count; i++)
            {
                var t = _farmTiles[i];
                if (t.group == 0 && t.state < V10FarmTileState.EmptySoil && PickLevel >= t.requiredShovelLv)
                    return t.worldPos;
            }
            for (int i = 0; i < _farmTiles.Count; i++)
            {
                var t = _farmTiles[i];
                if (t.group == 0 && t.state >= V10FarmTileState.EmptySoil)
                    return t.worldPos;
            }
            return new Vector3(16.5f, 0f, -44.0f);
        }

        // =====================================================================
        // 1. 朝玩家正方向撒出一把物理感种子粒子（纯视觉，0 GC）
        // =====================================================================
        private void SpawnSeedTossBurst(Vector3 handPos, Vector3 forward)
        {
            Vector3 fwd = new Vector3(forward.x, 0f, forward.z);
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            else fwd.Normalize();
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);

            const int burstCount = 11;
            for (int k = 0; k < burstCount; k++)
            {
                int idx = _seedCursor;
                _seedCursor = (_seedCursor + 1) % SeedPoolSize;
                ref var p = ref _seedPool[idx];
                if (p.tf == null) continue;

                float spreadDeg = UnityEngine.Random.Range(-28f, 28f);
                Vector3 dir = Quaternion.Euler(0f, spreadDeg, 0f) * fwd;
                float hSpeed = UnityEngine.Random.Range(2.1f, 4.1f);
                float vSpeed = UnityEngine.Random.Range(2.3f, 3.8f);

                p.pos = handPos + right * UnityEngine.Random.Range(-0.08f, 0.08f);
                p.vel = dir * hSpeed + Vector3.up * vSpeed;
                p.life = 0f;
                p.maxLife = UnityEngine.Random.Range(0.75f, 1.05f);
                p.grounded = false;
                p.active = true;

                p.tf.position = p.pos;
                // 抛出瞬间从 0.25x 平滑变大到 1.0x，不突兀闪现
                p.tf.localScale = new Vector3(0.095f, 0.058f, 0.135f) * 0.25f;
                p.tf.rotation = UnityEngine.Random.rotation;
                p.tf.gameObject.SetActive(true);
            }
        }

        private void TickSeedParticles(float dt)
        {
            for (int i = 0; i < _seedPool.Length; i++)
            {
                ref var p = ref _seedPool[i];
                if (!p.active || p.tf == null) continue;
                p.life += dt;
                if (p.life >= p.maxLife)
                {
                    p.active = false;
                    p.tf.gameObject.SetActive(false);
                    continue;
                }

                if (!p.grounded)
                {
                    // 空中前 0.12s 平滑变大至 1.0x
                    float growIn = Mathf.SmoothStep(0.25f, 1.0f, Mathf.Clamp01(p.life / 0.12f));
                    p.tf.localScale = new Vector3(0.095f, 0.058f, 0.135f) * growIn;
                    p.vel.y -= 13.5f * dt;
                    p.pos += p.vel * dt;
                    if (p.pos.y <= 0.055f)
                    {
                        p.pos.y = 0.055f;
                        if (Mathf.Abs(p.vel.y) > 0.75f)
                        {
                            // 落地轻弹一次，物理颗粒感十足
                            p.vel.y = -p.vel.y * 0.28f;
                            p.vel.x *= 0.42f;
                            p.vel.z *= 0.42f;
                        }
                        else
                        {
                            p.vel = Vector3.zero;
                            p.grounded = true;
                        }
                    }
                    p.tf.Rotate(360f * dt, 240f * dt, 180f * dt, Space.Self);
                }
                else
                {
                    // 落土后平滑融进泥土，同时草芽从 0 慢慢长出接力
                    float remain01 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((p.maxLife - p.life) / 0.30f));
                    p.tf.localScale = new Vector3(0.095f, 0.058f, 0.135f) * remain01;
                }
                p.tf.position = p.pos;
            }
        }

        // =====================================================================
        // 1b. 朝玩家正方向洒出一道物理感水花粒子（纯视觉，0 GC）
        // =====================================================================
        private void SpawnWaterSprayBurst(Vector3 spoutPos, Vector3 forward)
        {
            Vector3 fwd = new Vector3(forward.x, 0f, forward.z);
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            else fwd.Normalize();
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);

            const int sprayCount = 5;
            for (int k = 0; k < sprayCount; k++)
            {
                int idx = _waterCursor;
                _waterCursor = (_waterCursor + 1) % WaterPoolSize;
                ref var p = ref _waterPool[idx];
                if (p.tf == null) continue;

                float spreadDeg = UnityEngine.Random.Range(-17f, 17f);
                Vector3 dir = Quaternion.Euler(0f, spreadDeg, 0f) * fwd;
                float hSpeed = UnityEngine.Random.Range(1.05f, 2.55f);
                float vSpeed = UnityEngine.Random.Range(0.24f, 1.38f);

                p.pos = spoutPos + right * UnityEngine.Random.Range(-0.032f, 0.032f);
                p.vel = dir * hSpeed + Vector3.up * vSpeed;
                p.life = 0f;
                p.maxLife = UnityEngine.Random.Range(0.55f, 0.80f);
                p.grounded = false;
                p.active = true;

                p.tf.position = p.pos;
                p.tf.localScale = new Vector3(0.095f, 0.095f, 0.16f) * 0.28f;
                p.tf.rotation = Quaternion.LookRotation(dir);
                p.tf.gameObject.SetActive(true);
            }
        }

        private void TickWaterParticles(float dt)
        {
            for (int i = 0; i < _waterPool.Length; i++)
            {
                ref var p = ref _waterPool[i];
                if (!p.active || p.tf == null) continue;
                p.life += dt;
                if (p.life >= p.maxLife)
                {
                    p.active = false;
                    p.tf.gameObject.SetActive(false);
                    continue;
                }

                if (!p.grounded)
                {
                    float growIn = Mathf.SmoothStep(0.28f, 1.0f, Mathf.Clamp01(p.life / 0.10f));
                    p.tf.localScale = new Vector3(0.052f, 0.052f, 0.104f) * growIn;
                    p.vel.y -= 13.8f * dt;
                    p.pos += p.vel * dt;
                    if (p.pos.y <= 0.05f)
                    {
                        // 落土溅开成小水花圆片
                        p.pos.y = 0.05f;
                        p.vel = Vector3.zero;
                        p.grounded = true;
                        p.tf.rotation = Quaternion.identity;
                        p.tf.localScale = new Vector3(0.18f, 0.03f, 0.18f);
                    }
                }
                else
                {
                    float remain01 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((p.maxLife - p.life) / 0.24f));
                    float expand = 1f + (1f - remain01) * 0.65f;
                    p.tf.localScale = new Vector3(0.22f * expand * remain01, 0.03f, 0.22f * expand * remain01);
                }
                p.tf.position = p.pos;
            }
        }

        // =====================================================================
        // 2. 割下的草掉在地上（带 3D 作物束 + 悬浮草图标），玩家走去拾取飞到背后
        // =====================================================================
        public void SpawnGroundCropDrop(Vector3 cutPos, int resource, int qty, float mergeRadius = 1.25f, bool restoring = false)
        {
            if (qty <= 0 || resource < 0 || resource >= RanchV10Rules.ResourceCount) return;

            // 上限保护防场景堆积过多（超过 48 个或间距小于 mergeRadius 时合并进附近同类型掉落）
            float effectiveMerge = _groundCropDrops.Count >= 48 ? Mathf.Max(mergeRadius, 1.35f) : mergeRadius;
            for (int i = 0; i < _groundCropDrops.Count; i++)
            {
                var ex = _groundCropDrops[i];
                if (!ex.collecting && ex.resource == resource && FlatDistance(ex.landPos, cutPos) <= effectiveMerge)
                {
                    ex.qty += qty;
                    ex.age = Mathf.Min(ex.age, 0.30f);
                    return;
                }
            }

            var root = new GameObject("V10_GroundDrop_" + resource).transform;
            Own(root);
            Vector2 scatter = restoring ? Vector2.zero : UnityEngine.Random.insideUnitCircle * 0.65f;
            Vector3 land = new Vector3(cutPos.x + scatter.x, 0.06f, cutPos.z + scatter.y);
            root.position = cutPos + Vector3.up * 0.25f;

            // 1) 地上 3D 作物束
            Transform bundle = SpawnResourceVisual("DropBundle", resource, root.position, 0.30f);
            if (bundle != null)
            {
                bundle.SetParent(root, false);
                bundle.localPosition = new Vector3(0f, 0.14f, 0f);
            }

            // 2) 底部柔和金色拾取环
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "DropGlowRing";
            UnityEngine.Object.Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(root, false);
            ring.transform.localPosition = new Vector3(0f, 0.015f, 0f);
            ring.transform.localScale = new Vector3(0.62f, 0.015f, 0.62f);
            var rr = ring.GetComponent<Renderer>();
            if (rr != null) { rr.sharedMaterial = _dropRingMat; rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

            // 3) 上方清晰悬浮草/作物图标（面向主相机）
            Transform iconTf = null;
            Sprite spr = JellyUITheme.GetResourceSprite((RanchV10Resource)resource);
            if (spr != null)
            {
                var iconGo = new GameObject("DropCropIcon");
                iconGo.transform.SetParent(root, false);
                iconGo.transform.localPosition = new Vector3(0f, 0.72f, 0f);
                iconGo.transform.localScale = Vector3.one * 0.56f;
                var sr = iconGo.AddComponent<SpriteRenderer>();
                sr.sprite = spr;
                sr.sortingOrder = 15;
                iconTf = iconGo.transform;
            }

            _groundCropDrops.Add(new V10GroundCropDrop
            {
                root = root,
                iconBillboard = iconTf,
                resource = resource,
                qty = qty,
                startPos = cutPos + Vector3.up * 0.25f,
                landPos = land,
                age = restoring ? 0.35f : 0f,
                collecting = false
            });
        }

        private void TickGroundCropDrops(float dt, bool modalOpen)
        {
            if (_groundCropDrops.Count == 0 || _gm == null) return;
            int tomatoesLeft = CountUncollectedTomatoDrops();
            Vector3 playerPos = _gm.PlayerPos;
            Camera mainCam = Camera.main;
            Quaternion camRot = mainCam != null ? mainCam.transform.rotation : Quaternion.identity;

            for (int i = _groundCropDrops.Count - 1; i >= 0; i--)
            {
                var drop = _groundCropDrops[i];
                if (drop.root == null) { _groundCropDrops.RemoveAt(i); continue; }
                drop.age += dt;

                // 图标面向相机并轻柔浮动
                if (drop.iconBillboard != null)
                {
                    drop.iconBillboard.rotation = camRot;
                    drop.iconBillboard.localPosition = new Vector3(0f, 0.72f + Mathf.Sin(drop.age * 4.5f + i) * 0.08f, 0f);
                }

                if (drop.age < 0.34f)
                {
                    // 割下时平滑弹跳长大落到地上（不突兀闪现）
                    float u = drop.age / 0.34f;
                    Vector3 p = Vector3.Lerp(drop.startPos, drop.landPos, u);
                    p.y += Mathf.Sin(u * Mathf.PI) * 0.72f;
                    drop.root.position = p;
                    float sc = Mathf.SmoothStep(0.18f, 1.0f, u);
                    drop.root.localScale = Vector3.one * sc;
                    continue;
                }
                if (drop.root.localScale.x < 0.99f) drop.root.localScale = Vector3.one;

                // 稳稳落在地上微微旋转，等玩家来捡
                drop.root.position = new Vector3(drop.landPos.x, drop.landPos.y + Mathf.Sin(drop.age * 3.2f + i) * 0.03f, drop.landPos.z);

                if (modalOpen) continue;

                // 余果仅在田边吸附，合并掉落按背包实际余量拆分。
                bool lastFruit = drop.resource == (int)RanchV10Resource.Tomato && tomatoesLeft <= 3;
                if (FlatDistance(playerPos, drop.landPos) <= (lastFruit ? 6f : 1.85f))
                {
                    bool freeCarry = RanchV10Rules.IsSlotFreeCarryMaterial(drop.resource);
                    int space = freeCarry ? drop.qty : BagCapacity - BagCount - _bagInbound;
                    if (space <= 0)
                    {
                        if (_bagFullNoticeCooldown <= 0f)
                        {
                            _bagFullNoticeCooldown = 2.8f;
                            _gm.ShowToast("🎒 背后已装满！先送去鸡栏/摊位/打包机，或去铁匠铺扩容");
                        }
                        continue;
                    }

                    int res = drop.resource;
                    int qty = Mathf.Min(drop.qty, space);
                    Vector3 fromPos = drop.root.position + Vector3.up * 0.25f;
                    drop.qty -= qty;
                    if (drop.qty == 0)
                    {
                        UnityEngine.Object.Destroy(drop.root.gameObject);
                        _groundCropDrops.RemoveAt(i);
                    }
                    if (!freeCarry) _bagInbound += qty;

                    Vector3 backWorld = GetPlayerBackStackWorldPos();
                    SpawnResourceFlight(fromPos, backWorld, res, () =>
                    {
                        if (!freeCarry) _bagInbound = Mathf.Max(0, _bagInbound - qty);
                        int remaining = qty - AddToBagOrOverflow(res, qty);
                        if (remaining > 0) SpawnGroundCropDrop(fromPos, res, remaining);
                        SyncPlayerBackStackVisuals(force: false);
                        _gm.NotifyUiDirty();
                    }, true);
                    _gm.V10PlayPop(_collectionCombo++);
                    _collectionComboTimer = 0.6f;
                    _gm.AddPopup(playerPos + Vector3.up * 1.45f, $"+{qty}{RanchV10Rules.ResourceIcons[res]} 背到身后", new Color(0.98f, 0.90f, 0.34f));

                    // 当地上最后一颗番茄捡完且田里无在长植株时，给出进入下一轮播种的爽快提示
                    if (res == (int)RanchV10Resource.Tomato && CountUncollectedGroundDropsByResource(res) == 0
                        && !HasAnyGrowingOrPostHarvestTomatoBed() && HasAnyEmptyTomatoBed() && CountClearableTomatoBeds() == 0)
                    {
                        _gm.V10PlayProduceSparkle(TomatoFieldCenter + Vector3.up * 0.5f, 8);
                        _gm.ShowToast("✨ 地上番茄已全部捡完！现在可以进入下一轮播苗啦 🌱");
                    }
                }
            }
        }

        // =====================================================================
        // 3. 玩家背后木箱真实 3D 堆叠表现：4 个一组 (2×2) 往上垒，压在下面的不显示，只显示最上面的 4 个！
        // =====================================================================
        private void EnsurePlayerBackStackMount()
        {
            if (_playerBackStackMount != null || _gm == null || _gm.Bindings == null) return;
            // 优先挂在玩家背后真实木箱 playerBackDrawerRoot 内，绝不穿模到草帽里
            Transform parent = _gm.Bindings.playerBackDrawerRoot != null
                ? _gm.Bindings.playerBackDrawerRoot
                : _gm.Bindings.playerFootVisual;
            if (parent == null) return;

            Transform existing = parent.Find("V10_PlayerBackStack");
            if (existing != null)
            {
                _playerBackStackMount = existing;
                _backStackUnderFiller = existing.Find("UnderLayerCrateFill");
                return;
            }
            var mount = new GameObject("V10_PlayerBackStack").transform;
            mount.SetParent(parent, false);
            mount.localPosition = _gm.Bindings.playerBackDrawerRoot != null
                ? Vector3.zero
                : new Vector3(0f, 0.56f, -0.36f);
            mount.localRotation = Quaternion.identity;
            _playerBackStackMount = mount;
            _backStackUnderFiller = null;
        }

        private Bounds _cachedBackCrateLocalBounds;
        private bool _hasBackCrateLocalBounds;

        private Bounds GetBackCrateLocalBounds()
        {
            if (_hasBackCrateLocalBounds) return _cachedBackCrateLocalBounds;
            if (_playerBackStackMount != null && _gm?.Bindings?.playerBackDrawerRoot != null)
            {
                Transform drawer = _gm.Bindings.playerBackDrawerRoot;
                // Hidden legacy drawer slots include the full upgrade stack, well above the rim.
                var crateVisual = drawer.Find("H04_BackCrate_Visual");
                var mfs = (crateVisual != null ? crateVisual : drawer).GetComponentsInChildren<MeshFilter>(true);
                Matrix4x4 toMount = _playerBackStackMount.worldToLocalMatrix;
                bool found = false;
                Bounds acc = default;
                for (int i = 0; i < mfs.Length; i++)
                {
                    MeshFilter mf = mfs[i];
                    if (mf == null || mf.sharedMesh == null) continue;
                    if (!mf.TryGetComponent<Renderer>(out var visible) || !visible.enabled) continue;
                    if (crateVisual == null && (!mf.gameObject.activeInHierarchy || mf.name.StartsWith("Slot_"))) continue;
                    if (mf.transform == _playerBackStackMount || mf.transform.IsChildOf(_playerBackStackMount)) continue;
                    if (mf.name.IndexOf("BlobShadow", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    Matrix4x4 m = toMount * mf.transform.localToWorldMatrix;
                    Bounds mb = mf.sharedMesh.bounds;
                    Vector3 c = mb.center;
                    Vector3 e = mb.extents;
                    for (int cx = -1; cx <= 1; cx += 2)
                    for (int cy = -1; cy <= 1; cy += 2)
                    for (int cz = -1; cz <= 1; cz += 2)
                    {
                        Vector3 lp = m.MultiplyPoint3x4(new Vector3(c.x + e.x * cx, c.y + e.y * cy, c.z + e.z * cz));
                        if (!found) { acc = new Bounds(lp, Vector3.zero); found = true; }
                        else acc.Encapsulate(lp);
                    }
                }
                if (found && acc.size.x > 0.1f && acc.size.y > 0.08f && acc.size.z > 0.1f)
                {
                    _cachedBackCrateLocalBounds = acc;
                    _hasBackCrateLocalBounds = true;
                    return acc;
                }
            }
            return new Bounds(new Vector3(0f, 0.15f, 0f), new Vector3(0.46f, 0.30f, 0.36f));
        }

        private Vector3 GetPlayerBackStackWorldPos()
        {
            EnsurePlayerBackStackMount();
            if (_playerBackStackMount != null)
            {
                Bounds crate = GetBackCrateLocalBounds();
                return _playerBackStackMount.TransformPoint(new Vector3(crate.center.x, crate.max.y + 0.04f, crate.center.z));
            }
            return _gm != null ? _gm.PlayerPos + Vector3.up * 0.78f : Vector3.zero;
        }

        private void SyncPlayerBackStackVisuals(bool force)
        {
            EnsurePlayerBackStackMount();
            if (_playerBackStackMount == null) return;

            int hash = 17;
            for (int r = 0; r < RanchV10Rules.ResourceCount; r++)
            {
                if (RanchV10Rules.IsSlotFreeCarryMaterial(r)) continue;
                int cnt = Bag[r];
                if (cnt > 0) hash = hash * 31 + (r * 97 + cnt);
            }
            if (!force && hash == _lastBackStackHash) return;
            _lastBackStackHash = hash;

            _backStackTypes.Clear();
            const int maxTrack = 64;
            for (int r = 0; r < RanchV10Rules.ResourceCount && _backStackTypes.Count < maxTrack; r++)
            {
                if (RanchV10Rules.IsSlotFreeCarryMaterial(r)) continue;
                int cnt = Bag[r];
                if (cnt <= 0) continue;
                int take = Mathf.Min(cnt, maxTrack - _backStackTypes.Count);
                for (int b = 0; b < take; b++) _backStackTypes.Add(r);
            }

            int totalCount = _backStackTypes.Count;
            _lastBackStackTotal = totalCount;

            // 清理旧模型（仅在背包内容变化时触发，最多重建 4 个最顶层物体！）
            for (int i = 0; i < _backStackVisuals.Count; i++)
                if (_backStackVisuals[i] != null) UnityEngine.Object.Destroy(_backStackVisuals[i].gameObject);
            _backStackVisuals.Clear();

            if (totalCount <= 0)
            {
                if (_backStackUnderFiller != null) _backStackUnderFiller.gameObject.SetActive(false);
                return;
            }

            // 按背后真实木箱 H04_BackCrate_Visual 网格包围盒严格居中摆放 2×2 最顶层 4 个物品（绝不歪斜、绝不悬浮！）
            Bounds crate = GetBackCrateLocalBounds();
            float itemSize = Mathf.Clamp(Mathf.Min(crate.size.x, crate.size.z) * 0.36f, 0.11f, 0.17f);
            float halfSpanX = crate.size.x * 0.21f;
            float halfSpanZ = crate.size.z * 0.20f;
            // <=4 件稳稳嵌在木箱口内；>4 件（压在下面的已隐藏）稳稳贴在木箱上沿，绝不悬空高飘或穿模草帽！
            bool isOverflowLayer = totalCount > 4;
            float targetBottomY = isOverflowLayer
                ? (crate.max.y - itemSize * 0.18f)
                : (crate.max.y - itemSize * 0.65f);

            int startIdx = Mathf.Max(0, totalCount - 4);
            if (_backStackUnderFiller != null) _backStackUnderFiller.gameObject.SetActive(false);

            for (int idx = startIdx; idx < totalCount; idx++)
            {
                int slot = idx % 4;
                int col = slot % 2; // 0=左, 1=右
                int row = slot / 2; // 0=靠背, 1=靠外

                Transform v = SpawnResourceVisual("BackItem_" + slot, _backStackTypes[idx], _playerBackStackMount.position, itemSize);
                if (v == null) continue;
                v.SetParent(_playerBackStackMount, false);
                v.localPosition = Vector3.zero;
                v.localRotation = Quaternion.Euler(0f, (slot * 23) % 24 - 12f, 0f);

                float lx = crate.center.x + (col == 0 ? -halfSpanX : halfSpanX);
                float lz = crate.center.z + (row == 0 ? halfSpanZ : -halfSpanZ);
                AlignBackStackItemToSlot(v, _playerBackStackMount, lx, targetBottomY, lz, itemSize);
                _backStackVisuals.Add(v);
            }
        }

        private static void AlignBackStackItemToSlot(Transform item, Transform mount, float targetX, float targetBottomY, float targetZ, float maxItemDim)
        {
            if (item == null || mount == null) return;
            if (!TryMeasureItemInMountSpace(item, mount, out Bounds b))
            {
                item.localPosition = new Vector3(targetX, targetBottomY + maxItemDim * 0.5f, targetZ);
                return;
            }
            float curMax = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (curMax > maxItemDim * 1.15f && curMax > 0.001f)
            {
                item.localScale *= (maxItemDim / curMax);
                TryMeasureItemInMountSpace(item, mount, out b);
            }
            item.localPosition += new Vector3(
                targetX - b.center.x,
                targetBottomY - b.min.y,
                targetZ - b.center.z);
        }

        private static bool TryMeasureItemInMountSpace(Transform item, Transform mount, out Bounds localBounds)
        {
            localBounds = default;
            var mfs = item.GetComponentsInChildren<MeshFilter>(true);
            Matrix4x4 toMount = mount.worldToLocalMatrix;
            bool found = false;
            for (int i = 0; i < mfs.Length; i++)
            {
                MeshFilter mf = mfs[i];
                if (mf == null || mf.sharedMesh == null) continue;
                Matrix4x4 m = toMount * mf.transform.localToWorldMatrix;
                Bounds mb = mf.sharedMesh.bounds;
                Vector3 c = mb.center;
                Vector3 e = mb.extents;
                for (int cx = -1; cx <= 1; cx += 2)
                for (int cy = -1; cy <= 1; cy += 2)
                for (int cz = -1; cz <= 1; cz += 2)
                {
                    Vector3 lp = m.MultiplyPoint3x4(new Vector3(c.x + e.x * cx, c.y + e.y * cy, c.z + e.z * cz));
                    if (!found) { localBounds = new Bounds(lp, Vector3.zero); found = true; }
                    else localBounds.Encapsulate(lp);
                }
            }
            return found;
        }

        // =====================================================================
        // 4. 主循环：前向撒种 + 铁锹挖石免费开地 + 物理粒子 + 拾取物 + 背后堆叠同步
        // =====================================================================
        /// <summary>严格判断玩家本人坐标是否已经真正踏入某块已开垦农田内部（在田外绝不提前开始撒种/洒水/割草）。</summary>
        public bool IsPlayerInsideUnlockedField(Vector3 playerPos, out int fieldGroup)
        {
            for (int i = 0; i < _farmTiles.Count; i++)
            {
                var t = _farmTiles[i];
                if (t.state < V10FarmTileState.EmptySoil) continue;
                if (playerPos.x >= t.minX && playerPos.x <= t.maxX &&
                    playerPos.z >= t.minZ && playerPos.z <= t.maxZ)
                {
                    fieldGroup = t.group;
                    return true;
                }
            }
            fieldGroup = -1;
            return false;
        }

        private void TickFarmTiles(float dt, bool modalOpen)
        {
            if (_gm == null) return;
            // 平滑更新农作操作减速倍率（操作中降至 50%，结束后平滑回升 100%）
            if (_farmActionSlowTimer > 0f) _farmActionSlowTimer = Mathf.Max(0f, _farmActionSlowTimer - dt);
            float targetSpdMult = _farmActionSlowTimer > 0f ? 0.50f : 1.0f;
            _farmActionSpeedMult = Mathf.Lerp(_farmActionSpeedMult, targetSpdMult, Mathf.Clamp01(dt * 12f));

            TickSeedParticles(dt);
            TickWaterParticles(dt);
            TickFieldSoilMoistureSmooth(dt);
            TickGroundCropDrops(dt, modalOpen);
            SyncPlayerBackStackVisuals(force: false);

            if (_farmTiles.Count == 0) return;

            var grassSys = _gm.Bindings != null ? _gm.Bindings.grassSystem : null;
            Vector3 playerPos = _gm.PlayerPos;
            Vector3 playerFwd = Quaternion.Euler(0f, _gm.PlayerYawDeg, 0f) * Vector3.forward;

            // 定期刷新整块农田四段状态机（0.10s 一次，零 GC）：
            // Sowing(>=95% 且残余都在边缘 → 自动进入Watering) → Watering(>=95% 且残余都在边缘 → 自动进入Growing) → Growing(100%成熟→Harvesting) → Harvesting(>=95% 且残余都在边缘 → Sowing)
            _tileStatsSyncTimer -= dt;
            if (_tileStatsSyncTimer <= 0f && grassSys != null)
            {
                _tileStatsSyncTimer = 0.10f;
                int allowHarvestMask = 0;

                for (int g = 0; g < 3; g++)
                {
                    if (_fieldSowLockWarnCd[g] > 0f) _fieldSowLockWarnCd[g] = Mathf.Max(0f, _fieldSowLockWarnCd[g] - 0.10f);
                    grassSys.GetCropGroupFullStats(g,
                        out _fieldEmptyCounts[g], out _fieldSeededCounts[g], out _fieldWateredCounts[g],
                        out _fieldGrowingCounts[g], out _fieldMatureCounts[g], out _fieldAvgGrowth[g]);

                    int cropRes = RanchV10Rules.CropResourceForGroup(g);
                    string cropName = RanchV10Rules.ResourceNames[cropRes];
                    int totalUnlocked = _fieldEmptyCounts[g] + _fieldSeededCounts[g] + _fieldWateredCounts[g] + _fieldGrowingCounts[g] + _fieldMatureCounts[g];
                    bool hasBounds = TryGetUnlockedFieldBounds(g, out float fMinX, out float fMaxX, out float fMinZ, out float fMaxZ);

                    if (_fieldPhase[g] == V10FieldPhase.Sowing)
                    {
                        bool canAutoSow = totalUnlocked > 0 && (_fieldEmptyCounts[g] == 0
                            || (_fieldSeededCounts[g] >= Mathf.CeilToInt(totalUnlocked * 0.95f)
                                && hasBounds && grassSys.AreAllRemainingTuftsOnEdge(g, 2, false, fMinX, fMaxX, fMinZ, fMaxZ, 0.85f)));
                        if (canAutoSow)
                        {
                            grassSys.CompleteGroupSowing(g);
                            _fieldSeededCounts[g] = totalUnlocked;
                            _fieldEmptyCounts[g] = 0;
                            _fieldPhase[g] = V10FieldPhase.Watering;
                            Vector3 center = GetUnlockedFieldCenter(g);
                            _gm.V10PlayProduceSparkle(center + Vector3.up * 0.45f, 8);
                            _gm.ShowToast($"🌱 {cropName}田播种完成！走过田地开始洒水浇灌");
                        }
                    }
                    else if (_fieldPhase[g] == V10FieldPhase.Watering)
                    {
                        int waterPool = _fieldSeededCounts[g] + _fieldWateredCounts[g];
                        bool canAutoWater = waterPool > 0 && (_fieldSeededCounts[g] == 0
                            || (_fieldWateredCounts[g] >= Mathf.CeilToInt(waterPool * 0.95f)
                                && hasBounds && grassSys.AreAllRemainingTuftsOnEdge(g, 5, false, fMinX, fMaxX, fMinZ, fMaxZ, 0.85f)));
                        if (canAutoWater)
                        {
                            grassSys.CompleteGroupWateringAndStartGrowth(g);
                            _fieldGrowingCounts[g] = waterPool;
                            _fieldSeededCounts[g] = 0;
                            _fieldWateredCounts[g] = 0;
                            _fieldPhase[g] = V10FieldPhase.Growing;
                            Vector3 center = GetUnlockedFieldCenter(g);
                            _gm.V10PlayProduceSparkle(center + Vector3.up * 0.55f, 10);
                            _gm.ShowToast($"💧 {cropName}田洒水完成！作物开始茁壮生长");
                        }
                    }
                    else if (_fieldPhase[g] == V10FieldPhase.Growing)
                    {
                        // 必须 100% 全部植物完全成熟（growing == 0 且 mature > 0），才能进入收割状态！
                        if (_fieldGrowingCounts[g] == 0 && _fieldMatureCounts[g] > 0)
                        {
                            _fieldPhase[g] = V10FieldPhase.Harvesting;
                            Vector3 center = GetUnlockedFieldCenter(g);
                            _gm.V10PlayUpgrade(center + Vector3.up * 0.55f);
                            _gm.ShowToast($"🌾 {cropName}田已完全成熟！挥镰收割吧");
                        }
                    }
                    else if (_fieldPhase[g] == V10FieldPhase.Harvesting)
                    {
                        int remPlants = _fieldMatureCounts[g] + _fieldGrowingCounts[g];
                        int harvested = totalUnlocked - remPlants;
                        bool canAutoHarvest = totalUnlocked > 0 && (remPlants == 0
                            || (harvested >= Mathf.CeilToInt(totalUnlocked * 0.95f)
                                && hasBounds && grassSys.AreAllRemainingTuftsOnEdge(g, 4, true, fMinX, fMaxX, fMinZ, fMaxZ, 0.85f)));
                        if (canAutoHarvest)
                        {
                            int autoCleared = grassSys.CompleteGroupHarvesting(g);
                            if (autoCleared > 0)
                            {
                                int bonusBundles = Mathf.Max(1, Mathf.RoundToInt(autoCleared * 0.45f));
                                SpawnGroundCropDrop(playerPos, cropRes, bonusBundles);
                            }
                            _fieldMatureCounts[g] = 0;
                            _fieldGrowingCounts[g] = 0;
                            _fieldEmptyCounts[g] = totalUnlocked;
                            _fieldPhase[g] = V10FieldPhase.Sowing;
                            Vector3 center = GetUnlockedFieldCenter(g);
                            _gm.V10PlayProduceSparkle(center + Vector3.up * 0.45f, 8);
                            _gm.ShowToast($"✨ {cropName}田收割完成！现在可以重新播种");
                        }
                    }

                    if (_fieldPhase[g] == V10FieldPhase.Harvesting)
                        allowHarvestMask |= (1 << g);
                }

                grassSys.SetAllowHarvestGroupMask(allowHarvestMask);

                for (int i = 0; i < _farmTiles.Count; i++)
                {
                    var t = _farmTiles[i];
                    if (t.state < V10FarmTileState.EmptySoil) continue;
                    grassSys.GetFarmTileTuftStats(t.group, t.minX, t.maxX, t.minZ, t.maxZ,
                        out t.cachedEmptyCount, out t.cachedGrowingCount, out t.cachedMatureCount, out t.cachedAvgGrowth);
                    t.growthProgress = t.cachedAvgGrowth;
                }
            }

            // 必须玩家本人真正踏入已开垦农田内部才开始撒种/洒水动作，在田外绝不触发！
            bool playerInField = IsPlayerInsideUnlockedField(playerPos, out int insideGroup);
            int insideGroupBit = playerInField ? (1 << insideGroup) : 0;

            // 计算当前允许播种与允许洒水的整田掩码（仅限玩家当前身处的那块田；且播种必须先把当前所有可开荒格全部清理完毕！）
            int allowSowMask = 0;
            int allowWaterMask = 0;
            for (int g = 0; g < 3; g++)
            {
                if ((insideGroupBit & (1 << g)) == 0) continue;
                if (_fieldPhase[g] == V10FieldPhase.Sowing)
                {
                    int clearableRem = CountClearableLockedFarmTiles(g);
                    int uncollectedDrops = CountUncollectedFieldCropDrops(g);
                    if (clearableRem == 0 && uncollectedDrops == 0) allowSowMask |= (1 << g);
                    else if (!modalOpen && _fieldSowLockWarnCd[g] <= 0f)
                    {
                        _fieldSowLockWarnCd[g] = 2.8f;
                        if (clearableRem > 0)
                            _gm.AddPopup(playerPos + Vector3.up * 1.55f, $"⛏️ 请先清理完当前可开荒的 {clearableRem} 块荒地，再开始播种！", new Color(1f, 0.80f, 0.28f));
                        else
                            _gm.AddPopup(playerPos + Vector3.up * 1.55f, $"🌾 地上还有 {uncollectedDrops} 份作物没捡完，全部捡完才能重新播种！", new Color(1f, 0.82f, 0.32f));
                    }
                }
                else if (_fieldPhase[g] == V10FieldPhase.Watering) allowWaterMask |= (1 << g);
            }

            // 1) 前向撒种（仅玩家走进田内且处于 Sowing 阶段）
            if (_sowActionCooldown > 0f) _sowActionCooldown = Mathf.Max(0f, _sowActionCooldown - dt);
            if (!modalOpen && playerInField && _sowActionCooldown <= 0f && allowSowMask != 0 && grassSys != null)
            {
                Vector3 sowCenter = playerPos + playerFwd * 0.90f;
                int sown = grassSys.SowFarmTuftsInCircle(sowCenter, 1.50f, allowSowMask, out int sownGroup);
                if (sown > 0)
                {
                    _sowActionCooldown = 0.28f;
                    TriggerFarmActionSlow(0.45f);
                    PlayFieldAction(false, playerPos, playerFwd, true);
                    _gm.V10PlayPop(1);
                }
            }

            // 2) 前向洒水浇灌（仅玩家走进田内且处于 Watering 阶段：朝正前方洒出蓝色物理水花粒子！）
            if (_waterActionCooldown > 0f) _waterActionCooldown = Mathf.Max(0f, _waterActionCooldown - dt);
            if (!modalOpen && playerInField && _waterActionCooldown <= 0f && allowWaterMask != 0 && grassSys != null)
            {
                Vector3 waterCenter = playerPos + playerFwd * 0.95f;
                int watered = grassSys.WaterFarmTuftsInCircle(waterCenter, 1.60f, allowWaterMask, out int wateredGroup);
                if (watered > 0)
                {
                    _waterActionCooldown = 0.26f;
                    TriggerFarmActionSlow(0.45f);
                    PlayFieldAction(true, playerPos, playerFwd, true);
                    _gm.V10PlayPop(2);
                }
            }

            // 3) 站在未收完的空地或未成熟田里时的清晰状态提示
            if (!modalOpen)
            {
                for (int i = 0; i < _farmTiles.Count; i++)
                {
                    var t = _farmTiles[i];
                    if (t.state < V10FarmTileState.EmptySoil) continue;
                    int g = t.group;
                    if (_fieldSowLockWarnCd[g] > 0f) continue;
                    if (FlatDistance(playerPos, t.worldPos) > 2.2f) continue;
                    if (_fieldPhase[g] == V10FieldPhase.Harvesting && t.cachedEmptyCount > 0)
                    {
                        int rem = _fieldMatureCounts[g];
                        if (rem > 0)
                        {
                            _fieldSowLockWarnCd[g] = 3.2f;
                            _gm.AddPopup(playerPos + Vector3.up * 1.55f, $"🌾 还剩 {rem} 株未收割，全部收完才能重新播种", new Color(1f, 0.84f, 0.34f));
                        }
                        break;
                    }
                }
            }

            // 2) 挖石头免费开地（不花钱，需对应等级铁锹！）
            for (int i = 0; i < _farmTiles.Count; i++)
            {
                var tile = _farmTiles[i];
                if (tile.actionCooldown > 0f) tile.actionCooldown = Mathf.Max(0f, tile.actionCooldown - dt);

                if (tile.shakeTimer > 0f && tile.weedRockRoot != null)
                {
                    tile.shakeTimer = Mathf.Max(0f, tile.shakeTimer - dt * 5f);
                    float pulse = 1f + Mathf.Sin(tile.shakeTimer * Mathf.PI) * 0.22f;
                    tile.weedRockRoot.localScale = new Vector3(pulse, 1f / Mathf.Sqrt(pulse), pulse);
                }
                else if (tile.weedRockRoot != null && tile.weedRockRoot.localScale != Vector3.one)
                {
                    tile.weedRockRoot.localScale = Vector3.one;
                }

                if (modalOpen || tile.state >= V10FarmTileState.EmptySoil) continue;
                if (!IsFarmTileDiggable(tile)) continue;

                float digRad = Mathf.Max(2.25f, Mathf.Max(tile.tileWidth, tile.tileDepth) * 0.62f);
                if (FlatDistance(playerPos, tile.worldPos) > digRad || tile.actionCooldown > 0f) continue;

                int shovelLv = GetToolLevel(RanchV10Tool.Pick);
                if (shovelLv < tile.requiredShovelLv)
                {
                    tile.actionCooldown = 2.6f;
                    tile.shakeTimer = 0.45f;
                    ShowHandheldToolBriefly(RanchV10Tool.Pick);
                    _gm.V10PlayObstacleHit(tile.worldPos + Vector3.up * 0.45f, false);
                    _gm.AddPopup(tile.worldPos + Vector3.up * 1.45f,
                        $"🔒 挖石开地需铁匠铺升级 铁锹 Lv.{tile.requiredShovelLv}", new Color(1f, 0.72f, 0.24f));
                    continue;
                }

                tile.actionCooldown = Mathf.Max(0.22f, 0.42f - (shovelLv - 1) * 0.05f);
                TriggerFarmActionSlow(0.48f);
                tile.obstacleHp -= 1f + (shovelLv - 1) * 0.5f;
                tile.shakeTimer = 1f;
                ShowHandheldToolBriefly(RanchV10Tool.Pick);
                _gm.V10PlayObstacleHit(tile.worldPos + Vector3.up * 0.45f, false);

                if (tile.obstacleHp <= 0f)
                {
                    tile.state = V10FarmTileState.EmptySoil;
                    tile.growthProgress = 0f;
                    tile.obstacleHp = 0f;
                    SyncFarmTileVisuals(tile, pushGrass: true);

                    AddToBagOrOverflow((int)RanchV10Resource.Stone, 2);
                    AddToBagOrOverflow((int)RanchV10Resource.WildGrass, 2);
                    _gm.V10PlayUpgrade(tile.worldPos + Vector3.up * 0.45f);
                    int leftClearable = CountClearableLockedFarmTiles(tile.group);
                    if (leftClearable == 0)
                    {
                        string cName = RanchV10Rules.ResourceNames[RanchV10Rules.CropResourceForGroup(tile.group)];
                        _gm.ShowToast($"✨ {cName}田当前可开荒地块已全部清理完毕！走进田里开始播种吧！");
                        _gm.AddPopup(tile.worldPos + Vector3.up * 1.65f, "✨ 开荒完成！可以播种啦！", new Color(0.46f, 1.0f, 0.56f));
                    }
                    else
                    {
                        _gm.AddPopup(tile.worldPos + Vector3.up * 1.45f,
                            $"⛏️ 清理完成 +2🪨 +2🌿（本区还剩 {leftClearable} 块可开荒）", new Color(0.58f, 0.95f, 0.58f));
                    }
                    _gm.NotifyUiDirty();
                    _gm.SaveAutoNow();
                }
            }
        }

        private void FillFarmTilesSave(RanchV10SaveData save)
        {
            if (save == null) return;
            save.farmTiles = new V10FarmTileSave[_farmTiles.Count];
            for (int i = 0; i < _farmTiles.Count; i++)
            {
                var t = _farmTiles[i];
                int savedSt = (int)t.state;
                if (t.state >= V10FarmTileState.EmptySoil)
                {
                    if (t.cachedMatureCount > 0) savedSt = (int)V10FarmTileState.Mature;
                    else if (t.cachedGrowingCount > 0) savedSt = (int)V10FarmTileState.Growing;
                    else savedSt = (int)V10FarmTileState.EmptySoil;
                }
                save.farmTiles[i] = new V10FarmTileSave
                {
                    group = t.group,
                    tileIndex = t.tileIndex,
                    state = savedSt,
                    growthProgress = t.cachedAvgGrowth
                };
            }
        }

        public V10FarmTileRuntime FindWorkerTargetTile(Vector3 fromPos, int cropGroup, out bool wantSow)
        {
            wantSow = false;
            if (cropGroup < 0 || cropGroup >= 3) return null;
            V10FarmTileRuntime bestMature = null;
            float bestMatureDist = float.MaxValue;
            V10FarmTileRuntime bestWork = null;
            float bestWorkDist = float.MaxValue;
            V10FieldPhase ph = _fieldPhase[cropGroup];
            for (int i = 0; i < _farmTiles.Count; i++)
            {
                var t = _farmTiles[i];
                if (t.group != cropGroup || t.state < V10FarmTileState.EmptySoil) continue;
                float d = FlatDistance(fromPos, t.worldPos);
                if (ph == V10FieldPhase.Harvesting && t.cachedMatureCount > 0 && d < bestMatureDist)
                {
                    bestMatureDist = d;
                    bestMature = t;
                }
                else if (((ph == V10FieldPhase.Sowing && CountClearableLockedFarmTiles(cropGroup) == 0 && CountUncollectedFieldCropDrops(cropGroup) == 0) || ph == V10FieldPhase.Watering) && d < bestWorkDist)
                {
                    bestWorkDist = d;
                    bestWork = t;
                }
            }
            if (bestMature != null) return bestMature;
            if (bestWork != null) { wantSow = true; return bestWork; }
            return null;
        }

        public void WorkerCompleteFarmTile(V10FarmTileRuntime tile, bool sow)
        {
            if (tile == null || _gm?.Bindings?.grassSystem == null) return;
            var gs = _gm.Bindings.grassSystem;
            int g = tile.group;
            float rad = Mathf.Max(tile.tileWidth, tile.tileDepth) * 0.65f;
            if (sow)
            {
                if (_fieldPhase[g] == V10FieldPhase.Sowing)
                    gs.SowFarmTuftsInCircle(tile.worldPos, rad, 1 << g, out _);
                else if (_fieldPhase[g] == V10FieldPhase.Watering)
                    gs.WaterFarmTuftsInCircle(tile.worldPos, rad, 1 << g, out _);
            }
            else if (_fieldPhase[g] == V10FieldPhase.Harvesting)
            {
                gs.MowCircle(tile.worldPos, rad, 99f, out _);
            }
        }
    }
}
