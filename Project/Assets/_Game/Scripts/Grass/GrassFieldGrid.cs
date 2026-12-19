using System;
using UnityEngine;

namespace CozyMowRanch
{
    public struct GrassCell
    {
        public GrassPatchType PatchType;
        public float MaxHp;
        public float CurrentHp;
        public float RegrowTimer;
        public float RegrowDuration;
        public int Yield;
        public float ScaleVariance;
        public float YawDegrees;
        public float WindPhase;

        public bool IsStanding => PatchType != GrassPatchType.None && CurrentHp > 0f;
        public float HeightRatio => MaxHp > 0f ? Mathf.Clamp01(CurrentHp / MaxHp) : 0f;
    }

    /// <summary>
    /// Pure data-driven grass grid. Zero GameObjects and zero Colliders per grass tuft
    /// so WeChat / Douyin Mini-Game WASM memory stays well below 300 MB.
    /// </summary>
    [ExecuteAlways]
    public class GrassFieldGrid : MonoBehaviour
    {
        [SerializeField] private GameConfigSO config;
        [SerializeField] private Vector3 fieldOrigin = new Vector3(-16.5f, 0f, -11f);

        private GrassCell[] _cells;
        private int _width;
        private int _height;
        private float _cellSize;

        public int Width => _width;
        public int Height => _height;
        public float CellSize => _cellSize;
        public Vector3 FieldOrigin => fieldOrigin;
        public GrassCell[] Cells => _cells;
        public GameConfigSO Config => config;
        public bool IsDirty { get; private set; }

        public event Action<Vector3, int, GrassPatchType> OnTuftCut;
        public event Action<Vector3, GrassPatchType, bool> OnTuftDamaged;

        public void SetConfig(GameConfigSO newConfig, Vector3 origin)
        {
            config = newConfig;
            fieldOrigin = origin;
        }

        private void OnEnable()
        {
            if (_cells == null)
            {
                InitializeDefaultStage1Field();
            }
        }

        private void Awake()
        {
            if (_cells == null)
            {
                InitializeDefaultStage1Field();
            }
        }

        public void InitializeDefaultStage1Field()
        {
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<GameConfigSO>();
            }

            _width = Mathf.Max(8, config.gridWidth);
            _height = Mathf.Max(8, config.gridHeight);
            _cellSize = Mathf.Max(0.25f, config.cellSize);
            _cells = new GrassCell[_width * _height];

            var rng = new System.Random(20261201);

            for (int z = 0; z < _height; z++)
            {
                for (int x = 0; x < _width; x++)
                {
                    int idx = z * _width + x;

                    // Leave a clear central stone path (2 cells wide) and outer margin matching V9.0 2x2 grass plots
                    int midX = _width / 2;
                    int midZ = _height / 2;
                    bool onCentralPath = Mathf.Abs(x - midX) <= 1;
                    bool onHorizontalPath = z == midZ;
                    bool inMainMeadow = x >= 1 && x <= _width - 2 && z >= 1 && z <= _height - 2 && !onCentralPath && !onHorizontalPath;
                    if (!inMainMeadow)
                    {
                        _cells[idx].PatchType = GrassPatchType.None;
                        continue;
                    }

                    // Top-left sub-plot (plot_3) is higher-HP Lavender (HP = 3) for visual variety
                    bool inLavenderPatch = x < midX - 1 && z > midZ;
                    GrassPatchType patchType = inLavenderPatch ? GrassPatchType.Lavender : GrassPatchType.MeadowGreen;
                    float maxHp = inLavenderPatch ? config.lavenderMaxHp : config.meadowMaxHp;
                    int yield = inLavenderPatch ? config.lavenderYield : config.meadowYield;

                    _cells[idx] = new GrassCell
                    {
                        PatchType = patchType,
                        MaxHp = maxHp,
                        CurrentHp = maxHp,
                        RegrowTimer = 0f,
                        RegrowDuration = config.defaultRegrowSeconds + (float)rng.NextDouble() * 4f,
                        Yield = yield,
                        ScaleVariance = 0.85f + (float)rng.NextDouble() * 0.35f,
                        YawDegrees = (float)rng.NextDouble() * 360f,
                        WindPhase = (float)rng.NextDouble() * 6.28318f
                    };
                }
            }

            IsDirty = true;
        }

        private void Update()
        {
            if (!Application.isPlaying || _cells == null) return;

            float dt = Time.deltaTime;
            bool changed = false;

            for (int i = 0; i < _cells.Length; i++)
            {
                if (_cells[i].PatchType == GrassPatchType.None) continue;
                if (_cells[i].CurrentHp > 0f) continue;

                _cells[i].RegrowTimer -= dt;
                if (_cells[i].RegrowTimer <= 0f)
                {
                    _cells[i].CurrentHp = _cells[i].MaxHp;
                    changed = true;
                }
            }

            if (changed)
            {
                IsDirty = true;
            }
        }

        /// <summary>
        /// Applies blade damage to all standing tufts within world-space circle.
        /// Returns total grass yield harvested this tick.
        /// </summary>
        public int MowCircle(Vector3 worldCenter, float radius, float bladeAtk, out int cutCount)
        {
            return MowCircle(worldCenter, radius, bladeAtk, out cutCount, out _);
        }

        /// <summary>
        /// Applies blade damage to all standing tufts within world-space circle.
        /// cutCount = tufts fully cut to stubble; hitCount = all tufts trimmed or cut.
        /// </summary>
        public int MowCircle(Vector3 worldCenter, float radius, float bladeAtk, out int cutCount, out int hitCount)
        {
            cutCount = 0;
            hitCount = 0;
            if (_cells == null) return 0;

            float localX = (worldCenter.x - fieldOrigin.x) / _cellSize;
            float localZ = (worldCenter.z - fieldOrigin.z) / _cellSize;
            int radiusCells = Mathf.CeilToInt(radius / _cellSize);

            int minX = Mathf.Clamp(Mathf.FloorToInt(localX) - radiusCells, 0, _width - 1);
            int maxX = Mathf.Clamp(Mathf.CeilToInt(localX) + radiusCells, 0, _width - 1);
            int minZ = Mathf.Clamp(Mathf.FloorToInt(localZ) - radiusCells, 0, _height - 1);
            int maxZ = Mathf.Clamp(Mathf.CeilToInt(localZ) + radiusCells, 0, _height - 1);

            float radiusSq = radius * radius;
            int totalYield = 0;
            bool anyChanged = false;

            for (int z = minZ; z <= maxZ; z++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    int idx = z * _width + x;
                    ref GrassCell cell = ref _cells[idx];
                    if (!cell.IsStanding) continue;

                    Vector3 cellPos = GetCellWorldPosition(x, z);
                    float dx = cellPos.x - worldCenter.x;
                    float dz = cellPos.z - worldCenter.z;
                    if (dx * dx + dz * dz > radiusSq) continue;

                    cell.CurrentHp -= bladeAtk;
                    anyChanged = true;
                    hitCount++;

                    bool wasCut = cell.CurrentHp <= 0f;
                    if (wasCut)
                    {
                        cell.CurrentHp = 0f;
                        cell.RegrowTimer = cell.RegrowDuration;
                        totalYield += cell.Yield;
                        cutCount++;
                        OnTuftCut?.Invoke(cellPos, cell.Yield, cell.PatchType);
                    }

                    OnTuftDamaged?.Invoke(cellPos, cell.PatchType, wasCut);
                }
            }

            if (anyChanged)
            {
                IsDirty = true;
            }

            return totalYield;
        }

        public Vector3 GetCellWorldPosition(int x, int z)
        {
            return new Vector3(
                fieldOrigin.x + (x + 0.5f) * _cellSize,
                fieldOrigin.y,
                fieldOrigin.z + (z + 0.5f) * _cellSize
            );
        }

        public void ClearDirtyFlag()
        {
            IsDirty = false;
        }
    }
}
