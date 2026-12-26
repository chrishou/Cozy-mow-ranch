using System;

namespace CozyMowRanch
{
    /// <summary>
    /// Pure V9.0 Option C rules shared by runtime code and EditMode regression tests.
    /// </summary>
    public static class RanchGameplayRules
    {
        public static int CalculateNetPerMinute(int dailyRevenue, int dailyWages, float dayTotalSeconds)
        {
            if (dayTotalSeconds <= 0f) return 0;
            int net = dailyRevenue - dailyWages;
            return (int)Math.Round(net / (dayTotalSeconds / 60f), MidpointRounding.ToEven);
        }

        public static bool IsStage2Eligible(
            float completionRatio,
            int dailyRevenue,
            int dailyWages,
            float dayTotalSeconds,
            float minCompletionRatio,
            int minNetPerMinute)
        {
            if (completionRatio < minCompletionRatio || dayTotalSeconds <= 0f) return false;
            float exactNetPerMinute = (dailyRevenue - dailyWages) / (dayTotalSeconds / 60f);
            return exactNetPerMinute >= minNetPerMinute;
        }

        public static int CalculateOfflineGold(float averageNetPerMinute, int awayMinutes, int maxMinutes, float rate)
        {
            int minutes = Math.Max(0, Math.Min(awayMinutes, Math.Max(0, maxMinutes)));
            float safeAverage = Math.Max(0f, averageNetPerMinute);
            float safeRate = Math.Max(0f, rate);
            return Math.Max(0, (int)Math.Round(safeAverage * safeRate * minutes, MidpointRounding.ToEven));
        }

        public static int TransferMowerGrassToFeeder(ref int feederStock, ref int carriedGrass)
        {
            int transferred = Math.Max(0, carriedGrass);
            feederStock = Math.Max(0, feederStock) + transferred;
            carriedGrass = 0;
            return transferred;
        }

        public static string NormalizeFeederState(string state)
        {
            switch (state)
            {
                case "loading":
                case "to_lane":
                case "feeding":
                case "returning":
                    return state;
                default:
                    return "idle";
            }
        }

        public static int GetVisibleStackCount(int logicalCount, int slotCount)
        {
            if (logicalCount <= 0 || slotCount <= 0) return 0;
            return Math.Min(logicalCount, slotCount);
        }

        public static float CalculateFillRatio(float amount, float capacity)
        {
            if (amount <= 0f || capacity <= 0f) return 0f;
            if (amount >= capacity) return 1f;
            return amount / capacity;
        }

        public static float AdvanceTrafficPosition(float positionX, int direction, float speed, float dt, float nightMultiplier)
        {
            if (direction == 0 || speed <= 0f || dt <= 0f || nightMultiplier <= 0f) return positionX;
            return positionX + Math.Sign(direction) * speed * nightMultiplier * dt;
        }

        public static bool ShouldDespawnTraffic(float positionX, float despawnAbsX)
        {
            float limit = Math.Abs(despawnAbsX);
            return positionX < -limit || positionX > limit;
        }

        public static int GetPasserbyRiderCount(string type, int ranchStar, int carUnlockStar, int carRiders)
        {
            if (type == "car") return ranchStar >= carUnlockStar ? Math.Max(0, carRiders) : 0;
            if (type == "trike") return 3;
            return 1;
        }

        /// <summary>
        /// World-space fake-shadow footprint shared by runtime entities and the ArtSource scene builder.
        /// Width is local X and depth is local Z, so vehicle ellipses rotate with the vehicle.
        /// </summary>
        public static void GetBlobShadowDimensions(string entityName, float targetSize, out float width, out float depth)
        {
            float size = Math.Max(0.1f, targetSize);
            string kind = entityName ?? string.Empty;
            if (kind.StartsWith("V10_", StringComparison.Ordinal)) kind = kind.Substring(4);

            if (kind.StartsWith("Animal_cow", StringComparison.OrdinalIgnoreCase)) { width = size * 0.50f; depth = size * 0.72f; return; }
            if (kind.StartsWith("Animal_sheep", StringComparison.OrdinalIgnoreCase)) { width = size * 0.52f; depth = size * 0.70f; return; }
            if (kind.StartsWith("Animal_chicken", StringComparison.OrdinalIgnoreCase)) { width = size * 0.62f; depth = size * 0.58f; return; }
            if (kind.StartsWith("Raccoon", StringComparison.Ordinal)) { width = size * 0.54f; depth = size * 0.72f; return; }
            if (kind.StartsWith("Animal_", StringComparison.OrdinalIgnoreCase)) { width = size * 0.52f; depth = size * 0.68f; return; }

            if (kind.StartsWith("Traffic_car", StringComparison.Ordinal)) { width = size * 0.46f; depth = size * 0.80f; return; }
            if (kind.StartsWith("Traffic_trike", StringComparison.Ordinal)) { width = size * 0.44f; depth = size * 0.78f; return; }
            if (kind.StartsWith("Traffic_bike", StringComparison.Ordinal)) { width = size * 0.40f; depth = size * 0.82f; return; }
            if (kind.StartsWith("TouristBus", StringComparison.Ordinal)) { width = size * 0.40f; depth = size * 0.82f; return; }
            if (kind.StartsWith("PlayerMower", StringComparison.Ordinal)) { width = 1.45f; depth = 1.85f; return; }
            if (kind.StartsWith("FeederPickup", StringComparison.Ordinal)) { width = 1.45f; depth = 2.55f; return; }
            if (kind.StartsWith("WholesaleTruck", StringComparison.Ordinal)) { width = 1.85f; depth = 3.45f; return; }

            // Farmers, customers, helpers and walking passersby share a compact two-foot ellipse.
            width = Math.Max(0.48f, size * 0.45f);
            depth = Math.Max(0.34f, size * 0.33f);
        }

        /// <summary>
        /// V9.1 Progressive grass plot initialization: strictly Plot 1 (0G) unlocked, Plots 2/3/4 (110/325/800G) locked.
        /// </summary>
        public static void InitializeProgressiveGrassPlots(bool[] plots)
        {
            if (plots == null || plots.Length == 0) return;
            plots[0] = true;
            for (int i = 1; i < plots.Length; i++) plots[i] = false;
        }

        /// <summary>
        /// V9.1 Progressive grass plot save restore: preserves saved unlocks for V9.1+ saves (version >= 910);
        /// older legacy saves that had forced all-unlock are reset to progressive unlock unless explicitly V9.1+.
        /// </summary>
        public static void RestoreProgressiveGrassPlots(bool[] target, bool[] saved, int saveVersion)
        {
            if (target == null || target.Length == 0) return;
            InitializeProgressiveGrassPlots(target);
            if (saved == null || saveVersion < 910) return;
            int count = Math.Min(target.Length, saved.Length);
            for (int i = 1; i < count; i++) target[i] = saved[i];
            target[0] = true;
        }

        /// <summary>
        /// Debug/free-explore helper only; never called during normal V9.1 runtime initialization.
        /// </summary>
        public static void UnlockAllGrassPlots(bool[] plots)
        {
            if (plots == null) return;
            for (int i = 0; i < plots.Length; i++) plots[i] = true;
        }

        /// <summary>V9.1 First-mow surprise treasure per grass plot (0..3).</summary>
        public static void GetFirstMowSurpriseReward(int plotIndex, out int goldBonus, out int diamondBonus)
        {
            switch (plotIndex)
            {
                case 0: goldBonus = 25; diamondBonus = 0; break;
                case 1: goldBonus = 45; diamondBonus = 2; break;
                case 2: goldBonus = 90; diamondBonus = 4; break;
                case 3: goldBonus = 180; diamondBonus = 8; break;
                default: goldBonus = 25; diamondBonus = 0; break;
            }
        }

        /// <summary>V9.1 Night Dew double mowing yield bonus during the 30s night window.</summary>
        public static float GetNightDewYieldMultiplier(bool isNight) => isNight ? 2.0f : 1.0f;

        /// <summary>V9.1 Anti-misclick hold duration: 0.35s-0.60s strictly for paid unlock/upgrade pads.</summary>
        public static float GetPadConfirmHoldSeconds(int cost, float configuredSec)
        {
            if (cost <= 0) return 0.70f;
            float clamped = configuredSec < 0.70f ? 0.70f : (configuredSec > 1.20f ? 1.20f : configuredSec);
            return clamped;
        }

        public static void GetExpandedPenDimensions(int displayLevel, out float width, out float depth)
        {
            width = displayLevel >= 3 ? 16f : displayLevel == 2 ? 12f : 8f;
            depth = 5.2f;
        }

        public static int GetPenAnimalCapacity(int[] capacities, int savedLevelIndex)
        {
            if (capacities == null || capacities.Length == 0) return 0;
            int index = Math.Max(0, Math.Min(savedLevelIndex, capacities.Length - 1));
            return Math.Max(0, capacities[index]);
        }

        public static int GetExpansionTroughLevel(int savedLevelIndex, int currentTroughLevel, int troughLevelCount)
        {
            int minimum = Math.Max(0, savedLevelIndex);
            int maximum = Math.Max(0, troughLevelCount - 1);
            return Math.Max(0, Math.Min(Math.Max(currentTroughLevel, minimum), maximum));
        }

        public static float GetSouthGatePadZ(float penCenterZ)
        {
            return penCenterZ - 5.2f * 0.5f - 0.2f;
        }

        // 0=hidden, 1=active, 2=completion flash, 3=cooldown.
        public static int GetStreetShoutVisualState(float activeLeft, float flashLeft, float cooldownLeft,
            float activeDuration, float cooldownDuration, out float fill)
        {
            if (activeLeft > 0f)
            {
                fill = Math.Max(0f, Math.Min(1f, activeLeft / Math.Max(0.001f, activeDuration)));
                return 1;
            }
            if (flashLeft > 0f) { fill = 1f; return 2; }
            if (cooldownLeft > 0f)
            {
                fill = Math.Max(0f, Math.Min(1f, 1f - cooldownLeft / Math.Max(0.001f, cooldownDuration)));
                return 3;
            }
            fill = 0f;
            return 0;
        }

        public static void CopySavedArray<T>(T[] source, T[] destination, int capacity)
        {
            if (destination == null) return;
            Array.Clear(destination, 0, destination.Length);
            if (source == null) return;
            int count = Math.Min(Math.Min(source.Length, destination.Length), Math.Max(0, capacity));
            if (count > 0) Array.Copy(source, destination, count);
        }

        /// <summary>全局天赋关卡等级上限公式：min(10, HighestUnlockedStage * 2)。</summary>
        public static int CalculateGlobalTalentCap(int highestUnlockedStage, int maxLevel = 10, int levelsPerStage = 2)
        {
            int clampedStage = Math.Max(1, Math.Min(5, highestUnlockedStage));
            return Math.Min(maxLevel, clampedStage * levelsPerStage);
        }

        /// <summary>全局天赋双锁校验（关卡解锁 + 关卡上限 + 蓝钻消耗）。</summary>
        public static bool CanUpgradeGlobalTalent(int highestUnlockedStage, int unlockStage, int currentLevel, int currentDiamonds, int nextLevelCost, int maxLevel = 10, int levelsPerStage = 2)
        {
            if (highestUnlockedStage < unlockStage) return false;
            int cap = CalculateGlobalTalentCap(highestUnlockedStage, maxLevel, levelsPerStage);
            if (currentLevel >= cap || currentLevel >= maxLevel) return false;
            return nextLevelCost > 0 && currentDiamonds >= nextLevelCost;
        }
    }
}
