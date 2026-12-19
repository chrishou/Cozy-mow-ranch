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

            if (kind.StartsWith("Animal_cow", StringComparison.Ordinal)) { width = size * 0.50f; depth = size * 0.72f; return; }
            if (kind.StartsWith("Animal_sheep", StringComparison.Ordinal)) { width = size * 0.52f; depth = size * 0.70f; return; }
            if (kind.StartsWith("Animal_chicken", StringComparison.Ordinal)) { width = size * 0.62f; depth = size * 0.58f; return; }
            if (kind.StartsWith("Raccoon", StringComparison.Ordinal)) { width = size * 0.46f; depth = size * 0.64f; return; }
            if (kind.StartsWith("Animal_", StringComparison.Ordinal)) { width = size * 0.52f; depth = size * 0.68f; return; }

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
        /// Stage 1 grass plots are always available. The legacy save array remains serialized
        /// so older saves can be migrated without changing their schema or dropping other fields.
        /// </summary>
        public static void UnlockAllGrassPlots(bool[] plots)
        {
            if (plots == null) return;
            for (int i = 0; i < plots.Length; i++) plots[i] = true;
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
    }
}
