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
    }
}
