using UnityEngine;

namespace CozyMowRanch
{
    /// <summary>
    /// Minimal Stage 1 vertical-slice loop for Day 1-2 whitebox validation:
    /// Mow Grass -> Auto-Feed Pens -> Earn Coins -> Upgrade Blade/Speed/Radius.
    /// Uses lightweight OnGUI HUD so zero TMP font assets are required on Day 1.
    /// </summary>
    public class WhiteboxGameLoop : MonoBehaviour
    {
        [SerializeField] private GameConfigSO config;
        [SerializeField] private MowerController mower;
        [SerializeField] private Transform feedZoneCenter;
        [SerializeField] private Transform upgradePadCenter;
        [SerializeField] private Transform[] feedHayBales;
        [SerializeField] private float zoneTriggerRadius = 2.6f;

        public int Coins { get; private set; }
        public int BladeLevel { get; private set; } = 1;
        public int TotalGrassDelivered { get; private set; }

        private float _upgradeCooldown;
        private float _feedPulseTimer;
        private GUIStyle _boxStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _warnStyle;

        public void BindReferences(
            GameConfigSO cfg,
            MowerController mowerCtrl,
            Transform feedZone,
            Transform upgradePad,
            Transform[] hayBales = null)
        {
            config = cfg;
            mower = mowerCtrl;
            feedZoneCenter = feedZone;
            upgradePadCenter = upgradePad;
            feedHayBales = hayBales;
            ApplyStatsToMower();
        }

        private void Start()
        {
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<GameConfigSO>();
            }
            ApplyStatsToMower();
            RefreshFeedHayPile();
        }

        private void Update()
        {
            if (mower == null) return;
            if (_upgradeCooldown > 0f) _upgradeCooldown -= Time.deltaTime;
            if (_feedPulseTimer > 0f)
            {
                _feedPulseTimer -= Time.deltaTime;
                if (feedZoneCenter != null)
                {
                    float s = 1f + Mathf.Sin((_feedPulseTimer / 0.25f) * Mathf.PI) * 0.12f;
                    feedZoneCenter.localScale = new Vector3(3.6f * s, 0.05f, 3.6f * s);
                }
            }

            Vector3 mowerPos = mower.transform.position;

            // 1. Feed zone: unload grass -> earn coins
            if (feedZoneCenter != null && mower.CurrentCargo > 0)
            {
                float dist = Vector3.Distance(
                    new Vector3(mowerPos.x, 0f, mowerPos.z),
                    new Vector3(feedZoneCenter.position.x, 0f, feedZoneCenter.position.z));

                if (dist <= zoneTriggerRadius)
                {
                    int delivered = mower.UnloadAllCargo();
                    TotalGrassDelivered += delivered;
                    Coins += delivered * 5;
                    _feedPulseTimer = 0.25f;
                    RefreshFeedHayPile();
                }
            }

            // 2. Upgrade pad: spend coins -> upgrade Blade ATK, Radius & Speed
            if (upgradePadCenter != null && _upgradeCooldown <= 0f)
            {
                float dist = Vector3.Distance(
                    new Vector3(mowerPos.x, 0f, mowerPos.z),
                    new Vector3(upgradePadCenter.position.x, 0f, upgradePadCenter.position.z));

                int cost = GetNextUpgradeCost();
                if (dist <= zoneTriggerRadius && Coins >= cost)
                {
                    Coins -= cost;
                    BladeLevel++;
                    _upgradeCooldown = 0.75f;
                    ApplyStatsToMower();
                }
            }
        }

        public int GetNextUpgradeCost()
        {
            if (config == null) return 25;
            return Mathf.RoundToInt(config.baseUpgradeCost * Mathf.Pow(config.upgradeCostMultiplier, BladeLevel - 1));
        }

        private void ApplyStatsToMower()
        {
            if (mower == null || config == null) return;
            int bonus = BladeLevel - 1;
            mower.BladeAtk = config.baseBladeAtk + bonus * config.atkPerLevel;
            mower.BladeRadius = config.baseBladeRadius + bonus * config.radiusPerLevel;
            mower.MoveSpeed = config.baseMoveSpeed + bonus * config.speedPerLevel;
            mower.CargoCapacity = config.baseCargoCapacity + bonus * 15;
        }

        private void RefreshFeedHayPile()
        {
            if (feedHayBales == null || feedHayBales.Length == 0) return;
            // Always show 3 starter hay bales so players immediately recognize the hay-pile zone,
            // then grow up to full stack as grass is delivered.
            int visible = Mathf.Clamp(3 + (TotalGrassDelivered / 20), 3, feedHayBales.Length);
            for (int i = 0; i < feedHayBales.Length; i++)
            {
                if (feedHayBales[i] != null)
                {
                    feedHayBales[i].gameObject.SetActive(i < visible);
                }
            }
        }

        private void OnGUI()
        {
            if (_boxStyle == null)
            {
                _boxStyle = new GUIStyle(GUI.skin.box) { fontSize = 18 };
                _labelStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 18,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = Color.white }
                };
                _warnStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 18,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color(1.0f, 0.90f, 0.25f) }
                };
            }

            bool isFull = mower != null && mower.IsCargoFull;
            GUI.Box(new Rect(16, 16, 400, isFull ? 182 : 148), "", _boxStyle);
            GUI.Label(new Rect(28, 24, 380, 28), $"Coins: {Coins} G   |   Blade Lv.{BladeLevel}", _labelStyle);
            int cargo = mower != null ? mower.CurrentCargo : 0;
            int cap = mower != null ? mower.CargoCapacity : 40;
            float atk = mower != null ? mower.BladeAtk : 1.2f;
            GUI.Label(new Rect(28, 56, 380, 28), $"Grass Cargo: {cargo} / {cap}   |   ATK: {atk:0.0}", _labelStyle);
            GUI.Label(new Rect(28, 88, 380, 28), $"Next Upgrade Pad Cost: {GetNextUpgradeCost()} G", _labelStyle);
            GUI.Label(new Rect(28, 120, 380, 28), "Move: WASD or Drag Mouse/Touch", _labelStyle);
            if (isFull)
            {
                GUI.Label(new Rect(28, 150, 380, 28), "CARGO FULL! Go to Golden Hay Pile (Right)", _warnStyle);
            }
        }
    }
}
