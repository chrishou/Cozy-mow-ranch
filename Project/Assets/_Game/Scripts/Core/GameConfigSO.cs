using UnityEngine;

namespace CozyMowRanch
{
    public enum GrassPatchType : byte
    {
        None = 0,
        MeadowGreen = 1,
        Lavender = 2,
        GoldenTall = 3
    }

    [CreateAssetMenu(fileName = "Stage1_GameConfig", menuName = "CozyMow/Game Config")]
    public class GameConfigSO : ScriptableObject
    {
        [Header("Grass Grid (Stage 1 Default: ~2,400 tufts)")]
        public int gridWidth = 60;
        public int gridHeight = 40;
        public float cellSize = 0.55f;
        public float defaultRegrowSeconds = 18f;

        [Header("Grass HP & Reward")]
        public float meadowMaxHp = 1f;
        public int meadowYield = 1;
        public float lavenderMaxHp = 3f;
        public int lavenderYield = 3;

        [Header("Mower Base Stats")]
        public float baseMoveSpeed = 7.5f;
        public float baseBladeRadius = 1.45f;
        public float baseBladeAtk = 1.2f;
        public float mowTickInterval = 0.12f;
        public int baseCargoCapacity = 40;

        [Header("Upgrade Curve")]
        public float upgradeCostMultiplier = 1.45f;
        public int baseUpgradeCost = 25;
        public float atkPerLevel = 0.6f;
        public float radiusPerLevel = 0.18f;
        public float speedPerLevel = 0.6f;

        [Header("Palette (Stage 1 Morning Meadow)")]
        public Color meadowBaseColor = new Color(0.24f, 0.58f, 0.20f, 1f);
        public Color meadowTipColor = new Color(0.56f, 0.88f, 0.25f, 1f);
        public Color lavenderBaseColor = new Color(0.32f, 0.48f, 0.28f, 1f);
        public Color lavenderTipColor = new Color(0.65f, 0.45f, 0.92f, 1f);

        [Header("V10.3 Base Map (76m x 76m) & Three-Stage Build CD")]
        [Tooltip("Global build CD multiplier for EditablePlotZone (1.0 = full D1-D7 curve; e.g. 0.05 for fast QA testing).")]
        [Range(0.001f, 5f)]
        public float buildTimeScale = 1.0f;
        [Tooltip("Speed multiplier when player stands beside a constructing scaffold.")]
        public float nearbyBuildSpeedMult = 2.0f;
        [Tooltip("Interval in seconds between parabolic cash/material deposits inside a ReadyToPay ring.")]
        public float payTickInterval = 0.075f;
        [Tooltip("Cash (G) deducted per pay tick inside a ReadyToPay ring.")]
        public int cashPerPayTick = 10;

        [Header("V10.3 Single-File Shop Queue & Camera")]
        public int maxShopQueueLength = 5;
        public float shopQueueSpacingMeters = 1.4f;
        public float rvTrialDurationSeconds = 90f;
        public float rvBladeRadiusMultiplier = 3.0f;
        public float rvMoveSpeedMultiplier = 2.0f;
        public float cameraPitchDeg = 52f;
        public float cameraFovDeg = 35f;
        public float cameraHeightMeters = 13.2f;
        public float cameraOffsetZMeters = -10.2f;
    }
}
