using System;
using UnityEngine;

namespace CozyMowRanch
{
    public enum ProductType : byte
    {
        HayBale = 0,
        Egg = 1,
        Cake = 2,
        Wool = 3,
        Sweater = 4,
        Milk = 5,
        Cheese = 6
    }

    public static class ProductMeta
    {
        public const int Count = 7;

        public static readonly string[] Keys = { "hay_bale", "egg", "cake", "wool", "sweater", "milk", "cheese" };
        public static readonly string[] Names = { "干草捆", "鸡蛋", "蛋糕", "羊毛", "毛衣", "鲜奶", "奶酪" };
        public static readonly string[] Icons = { "🌾", "🥚", "🍰", "🧶", "🧥", "🥛", "🧀" };
        public static readonly Color[] Colors =
        {
            new Color(0.86f, 0.72f, 0.24f),
            new Color(0.98f, 0.94f, 0.80f),
            new Color(0.96f, 0.56f, 0.44f),
            new Color(0.95f, 0.95f, 0.98f),
            new Color(0.45f, 0.66f, 0.92f),
            new Color(0.92f, 0.97f, 1.00f),
            new Color(0.98f, 0.80f, 0.22f)
        };

        public static bool IsActiveProduct(ProductType pt) => pt != ProductType.HayBale;
        public static string GetShortName(ProductType pt) => RanchProductRules.GetShortName((int)pt);

        public static ProductType FromKey(string key)
        {
            for (int i = 0; i < Keys.Length; i++)
            {
                if (Keys[i] == key) return (ProductType)i;
            }
            return ProductType.Egg;
        }
    }

    /// <summary>
    /// Coordinate helper aligning 3D world meters strictly to V9.0 9:16 SSOT pixels (40 px = 1 m).
    /// </summary>
    public static class RanchCoords
    {
        public const float PixelsPerMeter = 40f;
        public const float HalfWidthPx = 720f;   // Plan D: 36.0m wide (1440 px)
        public const float HalfHeightPx = 1280f; // Plan D: 64.0m tall (2560 px)
        public const float CentralAxisPx = 635f; // Strict vertical central axis matching reference image!

        public static Vector3 PxToWorld(float px, float py, float y = 0f)
        {
            return new Vector3((px - HalfWidthPx) / PixelsPerMeter, y, (HalfHeightPx - py) / PixelsPerMeter);
        }

        public static Vector2 WorldToPx(Vector3 pos)
        {
            return new Vector2(pos.x * PixelsPerMeter + HalfWidthPx, HalfHeightPx - pos.z * PixelsPerMeter);
        }

        public static float PxToMeters(float px) => px / PixelsPerMeter;
    }

    [Serializable]
    public class EconomySSOT
    {
        public MetaConfig meta;
        public TimeAndProgressionConfig time_and_progression;
        public GrassSystemConfig grass_system;
        public MowerBenchConfig mower_bench;
        public PensConfig pens;
        public ProcessingAndPricingConfig processing_and_pricing;
        public HelpersConfig helpers;
        public ShopAndEventsConfig shop_and_events;
        public WholesaleAndDiamondsConfig wholesale_and_diamonds;
        public MonetizationAndOfflineConfig monetization_and_offline;
        public MapLayoutConfig map_layout_portrait_9_16;

        public static EconomySSOT LoadFromResources()
        {
            TextAsset ta = Resources.Load<TextAsset>("economy_v9");
            if (ta == null)
            {
                Debug.LogError("[CozyMow] Missing Resources/economy_v9.json!");
                return null;
            }
            return JsonUtility.FromJson<EconomySSOT>(ta.text);
        }

        public int GetBasePrice(ProductType pt)
        {
            if (processing_and_pricing == null || processing_and_pricing.products == null) return 20;
            var p = processing_and_pricing.products;
            switch (pt)
            {
                case ProductType.HayBale: return p.hay_bale != null ? p.hay_bale.base_price : 25;
                case ProductType.Egg:     return p.egg != null ? p.egg.base_price : 20;
                case ProductType.Cake:    return p.cake != null ? p.cake.base_price : 60;
                case ProductType.Wool:    return p.wool != null ? p.wool.base_price : 45;
                case ProductType.Sweater: return p.sweater != null ? p.sweater.base_price : 136;
                case ProductType.Milk:    return p.milk != null ? p.milk.base_price : 95;
                case ProductType.Cheese:  return p.cheese != null ? p.cheese.base_price : 280;
                default: return 20;
            }
        }
    }

    [Serializable] public class MetaConfig { public string project; public string version; public string status; }

    [Serializable]
    public class TimeAndProgressionConfig
    {
        public float day_total_sec = 300f;
        public float day_sec = 270f;
        public float night_sec = 30f;
        public float day_start_hour = 8f;
        public float night_start_hour = 20f;
        public float night_dew_regrow_mult = 1.55f;
        public SettlementUiConfig settlement_ui;
        public Stage2GateConfig stage2_gate;
        public ConfirmRingsConfig confirm_rings;
        public float player_base_speed_px_s = 300f;
        public float cash_magnet_radius_px = 65f;
        public int starting_gold = 60;
        public float mower_mount_speed_mult = 1.08f;
        public bool mount_mower_in_grass_frame = true;
        public float mower_auto_return_speed_px_s = 340f;
        public RanchStarConfig[] ranch_stars;
    }

    [Serializable] public class SettlementUiConfig { public string mode; public float double_profit_ad_expires_game_hour = 12f; }
    [Serializable] public class Stage2GateConfig { public float min_completion_ratio = 0.75f; public int min_net_per_min = 1350; public string metric; }
    [Serializable] public class ConfirmRingsConfig { public float build_or_upgrade_sec = 1.15f; public float machine_or_baler_feed_sec = 0.95f; }
    [Serializable] public class RanchStarConfig { public int star; public string name; public string perk; public int shelf_bonus; public float cust_cd_mult = 1f; public float truck_gem_mult = 1f; }

    [Serializable]
    public class GrassSystemConfig
    {
        public float mature_harvest_hp_ratio = 0.75f;
        public int max_hits_hard_cap = 3;
        public float hit_interval_sec = 0.22f;
        public int helper_fixed_yield_per_tuft = 1;
        public bool helper_must_damage_real_tuft = true;
        public GridPerPlotConfig grid_per_plot;
        public GrassPlotConfig[] plots;
        public GrassTierConfig[] tiers;
    }

    [Serializable] public class GridPerPlotConfig { public int cols = 13; public int rows = 7; public float pitch_px = 28f; }
    [Serializable] public class GrassPlotConfig { public string id; public string name; public string region; public int unlock_cost; public float x; public float y; public float w; public float h; }
    [Serializable] public class GrassTierConfig { public int lv; public string name; public float hp; public float player_yield; public float price_mult; public float regrow_day_sec; public int upgrade_cost; }

    [Serializable]
    public class MowerBenchConfig
    {
        public MowerAtkConfig atk;
        public MowerRadiusConfig radius;
        public MowerCapacityConfig grass_bin;
        public MowerCapacityConfig product_bag;
        public MowerEvolutionTier[] evolution_tiers;
    }

    [Serializable] public class MowerAtkConfig { public int max_lv = 5; public float[] paired_hp_values; public float cost_base = 60f; public float cost_mult = 1.85f; public float frenzy_buff_mult = 2.5f; }
    [Serializable] public class MowerRadiusConfig { public int max_lv = 5; public float base_px = 36f; public float step_px = 9f; public float cost_base = 75f; public float cost_mult = 1.9f; }
    [Serializable] public class MowerCapacityConfig { public int max_lv = 10; public int[] values; public float cost_base = 55f; public float cost_mult = 1.8f; public int[] upgrade_costs; }
    [Serializable] public class MowerEvolutionTier { public int tier; public string name; public float speed_bonus; public float tick_sec = 0.22f; }

    [Serializable]
    public class PensConfig
    {
        public bool qty_upgrade_multiplies_grass;
        public float[] sick_interval_sec;
        public float sick_chance = 0.45f;
        public float heal_duration_sec = 2.4f;
        public float vet_heal_duration_sec = 2.6f;
        public PenSizeConfig[] dynamic_pen_sizes_px;
        public PenItemsConfig items;
        public PoopSystemConfig poop_system;
    }

    [Serializable] public class PenSizeConfig { public int lv; public float w; public float h; }
    [Serializable] public class PenItemsConfig { public PenItemConfig chicken; public PenItemConfig sheep; public PenItemConfig cow; }
    [Serializable]
    public class PenItemConfig
    {
        public string name;
        public int unlock_cost;
        public int[] expand_costs;
        public int[] animal_caps;
        public float buy_base_cost;
        public float buy_cost_mult;
        public int[] trough_caps;
        public int[] trough_upgrade_costs;
        public int grass_per_eat;
        public float prod_cd_sec;
        public int[] qty_upgrade_costs;
        public int[] floor_egg_caps;
        public string raw_product;
    }

    [Serializable]
    public class PoopSystemConfig
    {
        public float poop_chance_on_prod = 0.35f;
        public int max_poops_per_pen = 10;
        public int sick_poop_threshold = 4;
        public float sick_speed_bonus_per_excess_poop = 0.45f;
        public float sick_chance_bonus_per_excess_poop = 0.10f;
        public float max_sick_chance = 0.95f;
        public float player_clean_radius_px = 38f;
        public bool vet_auto_cleans_poop = true;
    }

    [Serializable]
    public class ProcessingAndPricingConfig
    {
        public float machine_speed_bonus_per_lv = 0.65f;
        public float player_overclock_mult = 2.2f;
        public MachinesGroupConfig machines;
        public ProductsGroupConfig products;
    }

    [Serializable] public class MachinesGroupConfig { public HayBalerConfig hay_baler; public MachineConfig bakery; public MachineConfig loom; public MachineConfig cheese_maker; }
    [Serializable] public class HayBalerConfig { public string name; public int input_qty = 10; public int[] hopper_caps; public int[] upgrade_costs; public float[] process_sec_by_lv; public int[] output_caps; public float overclock_mult = 1.8f; }
    [Serializable] public class MachineConfig { public string name; public string input_item; public int input_qty = 2; public string output_item; public int[] build_and_upgrade_costs; public float base_process_sec = 10f; public int[] hopper_caps; public int output_cap = 8; }
    [Serializable] public class ProductsGroupConfig { public ProductItemConfig hay_bale; public ProductItemConfig egg; public ProductItemConfig cake; public ProductItemConfig wool; public ProductItemConfig sweater; public ProductItemConfig milk; public ProductItemConfig cheese; }
    [Serializable] public class ProductItemConfig { public string name; public int grass_equiv; public int base_price; }

    [Serializable]
    public class HelpersConfig
    {
        public float[] shift_hours;
        public float hire_cost_mult = 1.65f;
        public float speed_cost_mult = 1.75f;
        public int speed_max_lv = 5;
        public HelperRoleConfig[] roles;
        public float base_speed_px_s = 175f;
        public float speed_bonus_per_lv = 0.28f;
        public int mower_carry_base = 4;
        public int mower_carry_per_lv = 1;
        public int workshop_feed_carry_per_trip = 3;
    }

    [Serializable] public class HelperRoleConfig { public string id; public string name; public int max_count; public int first_hire_cost; public int speed_base_cost; public int daily_wage; }

    [Serializable]
    public class ShopAndEventsConfig
    {
        public int[] shelves_unlock_costs;
        public int shelf_base_cap = 6;
        public int shelf_cap_bonus_per_talent_lv = 2;
        public float cashier_checkout_sec = 1.6f;
        public float customer_impatient_wait_sec = 14f;
        public DemandWeightConfig customer_demand_weighting;
        public WarehouseConfig warehouse;
        public PharmacyConfig pharmacy;
        public RaccoonConfig raccoon_thief;
        public StreetShoutConfig street_shout;
        public StreetTrafficConfig street_traffic;
        public float[] passive_customer_interval_sec;
        public int max_customers_in_shop = 8;
        public float[] customer_browse_sec;
        public int customer_qty_cap = 6;
        public ShopEnvConfig shop_environment;
        public ShopCapLevelsConfig shop_capacity_levels;
    }

    [Serializable] public class DemandWeightConfig { public float in_stock_weight = 0.8f; }
    [Serializable] public class WarehouseConfig { public int base_cap = 120; public int cap_step = 80; public float upgrade_cost_base = 180f; public float upgrade_cost_mult = 1.9f; }
    [Serializable] public class PharmacyConfig { public int max_pills_held = 2; }
    [Serializable] public class RaccoonConfig { public int unlock_min_shelves = 2; public int unlock_min_day = 3; public float spawn_chance = 0.1f; public int hp = 3; public int max_active = 2; public int[] steal_target_count; }
    [Serializable] public class StreetShoutConfig { public float trigger_min_y = 1880f; public float interval_sec = 6f; public float active_sec = 1.2f; public float radius_px = 190f; }
    [Serializable]
    public class StreetTrafficConfig
    {
        public float[] passerby_spawn_interval_sec = { 1.7f, 3.0f };
        public int max_active_passersby = 12;
        public float[] car_spawn_interval_sec = { 4.0f, 5.5f };
        public int max_active_cars = 2;
        public float car_speed = 3.2f;
        public float car_target_size = 2.9f;
        public int car_passenger_unlock_star = 4;
        public int car_riders = 4;
        public float[] initial_car_positions_x = { -6.0f, 7.0f };
    }
    [Serializable] public class ShopEnvConfig { public int max_score = 100; public float litter_chance_on_buy = 0.38f; public int max_trash_on_floor = 10; public int penalty_per_trash = 12; public int dirty_walkout_threshold = 65; public float player_sweep_radius_px = 42f; }
    [Serializable] public class ShopCapLevelsConfig { public int max_lv = 6; public int[] caps; public int[] upgrade_costs; }

    [Serializable]
    public class WholesaleAndDiamondsConfig
    {
        public float unlock_completion_ratio = 0.35f;
        public int unlock_min_star = 4;
        public float stay_sec = 45f;
        public float cooldown_sec = 35f;
        public int max_trucks_per_game_day = 5;
        public TargetedOrdersConfig targeted_orders;
        public DiamondFormulaConfig diamond_formula;
        public CrossStageTalentsConfig cross_stage_talents;
    }

    [Serializable] public class TargetedOrdersConfig { public bool enabled = true; public float gold_premium_mult = 1.15f; public float full_order_gem_mult = 1.5f; public bool partial_departure_pays = true; }
    [Serializable] public class DiamondFormulaConfig { public float coeff = 0.2f; public float exponent = 0.5f; public int min_per_truck = 1; public int max_per_truck = 18; }
    [Serializable] public class CrossStageTalentsConfig { public TalentTreesConfig trees; }
    [Serializable] public class TalentTreesConfig { public TalentTreeConfig speed; public TalentTreeConfig wage; public TalentTreeConfig shelf; public TalentTreeConfig grass; }
    [Serializable] public class TalentTreeConfig { public string name; public int max_lv; public int[] costs; }

    [Serializable]
    public class MonetizationAndOfflineConfig
    {
        public MainRewardedAdsConfig main_rewarded_ads;
        public FieldPickupAdsConfig field_pickup_ads;
        public OfflineEarningsConfig offline_earnings;
    }

    [Serializable] public class MainRewardedAdsConfig { public AdSlotConfig settlement_2x; public AdSlotConfig offline_2x; public TourBusAdConfig tour_bus; public AdSlotConfig wholesale_2x; }
    [Serializable] public class AdSlotConfig { public int real_day_cap = 5; public float cooldown_sec = 180f; public float expires_next_game_hour = 12f; }
    [Serializable] public class TourBusAdConfig { public int real_day_cap = 4; public float cooldown_sec = 240f; public float[] allowed_game_hours; public int spawn_customers = 14; }
    [Serializable] public class FieldPickupAdsConfig { public int shared_real_day_cap = 10; public float lifetime_sec = 40f; public float blink_last_sec = 8f; }
    [Serializable] public class OfflineEarningsConfig { public int lookback_game_days = 3; public float rate_of_avg_net_per_min = 0.25f; public int max_minutes = 180; public bool requires_settled_day = true; }

    [Serializable]
    public class MapLayoutConfig
    {
        public WorldBoundsConfig world;
        public LeftStripConfig left_service_strip;
        public PenPipelinesConfig pen_pipelines;
        public RightColumnConfig right_logistics_column;
        public RectPx grass_field_frame;
        public ShopLayoutConfig shop;
        public TruckBayLayoutConfig wholesale_truck_bay;
        public StreetLayoutConfig street;
    }

    [Serializable] public class WorldBoundsConfig { public float w = 1260f; public float h = 2240f; public float north_scenic_mountain_ext_px = 320f; }
    [Serializable] public class RectPx { public float x; public float y; public float w; public float h; }
    [Serializable] public class PointPx { public float cx; public float cy; public float w; public float h; }
    [Serializable] public class LeftStripConfig { public PointPx pharmacy; public PointPx vet_hire; public PointPx grass_pavilion; public PointPx mower_hire; }
    [Serializable] public class PenPipelinesConfig { public PenPipeLayout cow; public PenPipeLayout sheep; public PenPipeLayout chicken; }
    [Serializable] public class PenPipeLayout { public RectPx pen_max_rect; public PointPx trough; public PointPx processor; public PointPx manage_pad; public PointPx processor_upgrade_pad; public PointPx trough_upgrade_pad; }
    [Serializable] public class RightColumnConfig { public PointPx stage2_gate; public PointPx workshop_hire; public WarehouseLayout warehouse; public PointPx mower_bench; public PointPx hay_baler; public PointPx hay_baler_upgrade; }
    [Serializable] public class WarehouseLayout { public float x; public float y; public float w; public float h; public PointPx deposit_pad; public PointPx manage_pad; }
    [Serializable] public class ShopLayoutConfig { public RectPx bounds; public PointPx[] shelves; public PointPx cashier_counter; public PointPx cash_stack; public SouthPadsLayout south_pads; public PointPx capacity_upgrade_pad; }
    [Serializable] public class SouthPadsLayout { public PointPx security_hire; public PointPx tour_bus_ad; public PointPx diamond_talent; public PointPx cashier_hire; }
    [Serializable] public class TruckBayLayoutConfig { public RectPx bounds; public PointPx load_pad; public PointPx double_gem_ad; public RectPx truck_park_rect; }
    [Serializable] public class StreetLayoutConfig { public RectPx bounds; }
}
