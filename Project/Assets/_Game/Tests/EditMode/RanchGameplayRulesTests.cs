using System;
using NUnit.Framework;
using UnityEngine;

namespace CozyMowRanch.Tests
{
    public class RanchGameplayRulesTests
    {
        [Test]
        public void Stage2Gate_AtExactNetAndCompletionThresholds_Passes()
        {
            bool eligible = RanchGameplayRules.IsStage2Eligible(0.75f, 7000, 250, 300f, 0.75f, 1350);
            Assert.That(eligible, Is.True);
        }

        [Test]
        public void Stage2Gate_HighRevenueWithInsufficientNet_Fails()
        {
            bool eligible = RanchGameplayRules.IsStage2Eligible(0.90f, 20000, 14000, 300f, 0.75f, 1350);
            Assert.That(eligible, Is.False);
        }

        [Test]
        public void Stage2Gate_BelowExactDailyNetThreshold_FailsWithoutRoundingUp()
        {
            bool eligible = RanchGameplayRules.IsStage2Eligible(0.75f, 6749, 0, 300f, 0.75f, 1350);
            Assert.That(eligible, Is.False);
        }

        [Test]
        public void Stage2Gate_InsufficientCompletion_Fails()
        {
            bool eligible = RanchGameplayRules.IsStage2Eligible(0.749f, 7000, 250, 300f, 0.75f, 1350);
            Assert.That(eligible, Is.False);
        }

        [Test]
        public void NetPerMinute_UsesRevenueMinusWages()
        {
            int value = RanchGameplayRules.CalculateNetPerMinute(7000, 250, 300f);
            Assert.That(value, Is.EqualTo(1350));
        }

        [Test]
        public void OfflineGold_UsesTwentyFivePercentRule()
        {
            int gold = RanchGameplayRules.CalculateOfflineGold(100f, 60, 180, 0.25f);
            Assert.That(gold, Is.EqualTo(1500));
        }

        [Test]
        public void OfflineGold_ClampsTo180MinutesWithoutExtraGameDayCap()
        {
            int gold = RanchGameplayRules.CalculateOfflineGold(100f, 1000, 180, 0.25f);
            Assert.That(gold, Is.EqualTo(4500));
        }

        [Test]
        public void OfflineGold_NegativeAverageNet_ReturnsZero()
        {
            int gold = RanchGameplayRules.CalculateOfflineGold(-50f, 60, 180, 0.25f);
            Assert.That(gold, Is.Zero);
        }

        [Test]
        public void MowerOverflow_TransfersEveryGrassUnitToFeeder()
        {
            int stock = 30;
            int carried = 12;
            int transferred = RanchGameplayRules.TransferMowerGrassToFeeder(ref stock, ref carried);

            Assert.That(transferred, Is.EqualTo(12));
            Assert.That(stock, Is.EqualTo(42));
            Assert.That(carried, Is.Zero);
        }

        [Test]
        public void MowerOverflow_ZeroCarry_LeavesStockUnchanged()
        {
            int stock = 30;
            int carried = 0;
            int transferred = RanchGameplayRules.TransferMowerGrassToFeeder(ref stock, ref carried);

            Assert.That(transferred, Is.Zero);
            Assert.That(stock, Is.EqualTo(30));
            Assert.That(carried, Is.Zero);
        }

        [Test]
        public void SavedArray_ShorterSource_ClearsTrailingRuntimeValues()
        {
            int[] destination = { 9, 9, 9, 9 };
            RanchGameplayRules.CopySavedArray(new[] { 3, 4 }, destination, 4);
            Assert.That(destination, Is.EqualTo(new[] { 3, 4, 0, 0 }));
        }

        [Test]
        public void SavedArray_NullSource_ClearsRuntimeValues()
        {
            int[] destination = { 9, 9, 9 };
            RanchGameplayRules.CopySavedArray<int>(null, destination, 3);
            Assert.That(destination, Is.EqualTo(new[] { 0, 0, 0 }));
        }

        [Test]
        public void SavedArray_Copy_RespectsDestinationAndCapacity()
        {
            int[] destination = { 9, 9, 9 };
            RanchGameplayRules.CopySavedArray(new[] { 1, 2, 3, 4 }, destination, 2);
            Assert.That(destination, Is.EqualTo(new[] { 1, 2, 0 }));
        }

        [Test]
        public void ProductShortNames_MatchProductTypeNumericOrder()
        {
            string[] expected = { "草捆", "蛋", "糕", "毛", "衣", "奶", "酪" };
            for (int i = 0; i < expected.Length; i++)
                Assert.That(RanchProductRules.GetShortName(i), Is.EqualTo(expected[i]));
        }

        [Test]
        public void FeederState_InvalidValue_FallsBackToIdle()
        {
            Assert.That(RanchGameplayRules.NormalizeFeederState("toBaler"), Is.EqualTo("idle"));
            Assert.That(RanchGameplayRules.NormalizeFeederState(null), Is.EqualTo("idle"));
            Assert.That(RanchGameplayRules.NormalizeFeederState("feeding"), Is.EqualTo("feeding"));
            Assert.That(RanchGameplayRules.NormalizeFeederState("returning"), Is.EqualTo("returning"));
        }

        [Test]
        public void StackVisibility_TracksInventoryAndClampsToPrebuiltSlots()
        {
            Assert.That(RanchGameplayRules.GetVisibleStackCount(0, 9), Is.Zero);
            Assert.That(RanchGameplayRules.GetVisibleStackCount(-2, 9), Is.Zero);
            Assert.That(RanchGameplayRules.GetVisibleStackCount(4, 9), Is.EqualTo(4));
            Assert.That(RanchGameplayRules.GetVisibleStackCount(12, 9), Is.EqualTo(9));
            Assert.That(RanchGameplayRules.GetVisibleStackCount(3, 0), Is.Zero);
        }

        [Test]
        public void TroughFill_UsesCurrentGrassAndCapacityWithSafeBoundaries()
        {
            Assert.That(RanchGameplayRules.CalculateFillRatio(10f, 40f), Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(RanchGameplayRules.CalculateFillRatio(50f, 40f), Is.EqualTo(1f));
            Assert.That(RanchGameplayRules.CalculateFillRatio(-1f, 40f), Is.Zero);
            Assert.That(RanchGameplayRules.CalculateFillRatio(10f, 0f), Is.Zero);
        }

        [Test]
        public void TrafficMovement_AdvancesInBothDirectionsAndHonorsNightSpeed()
        {
            Assert.That(RanchGameplayRules.AdvanceTrafficPosition(0f, 1, 3.2f, 0.5f, 1f), Is.EqualTo(1.6f).Within(0.0001f));
            Assert.That(RanchGameplayRules.AdvanceTrafficPosition(0f, -1, 3.2f, 0.5f, 2.2f), Is.EqualTo(-3.52f).Within(0.0001f));
            Assert.That(RanchGameplayRules.AdvanceTrafficPosition(2f, 1, 3.2f, 0f, 1f), Is.EqualTo(2f));
        }

        [Test]
        public void TrafficDespawn_OnlyRemovesVehiclesBeyondBothStreetEdges()
        {
            Assert.That(RanchGameplayRules.ShouldDespawnTraffic(-19f, 19f), Is.False);
            Assert.That(RanchGameplayRules.ShouldDespawnTraffic(19f, 19f), Is.False);
            Assert.That(RanchGameplayRules.ShouldDespawnTraffic(-19.01f, 19f), Is.True);
            Assert.That(RanchGameplayRules.ShouldDespawnTraffic(19.01f, 19f), Is.True);
        }

        [Test]
        public void TrafficPassengers_AmbientCarsOnlyCarryCustomersFromFourStars()
        {
            Assert.That(RanchGameplayRules.GetPasserbyRiderCount("car", 1, 4, 4), Is.Zero);
            Assert.That(RanchGameplayRules.GetPasserbyRiderCount("car", 3, 4, 4), Is.Zero);
            Assert.That(RanchGameplayRules.GetPasserbyRiderCount("car", 4, 4, 4), Is.EqualTo(4));
            Assert.That(RanchGameplayRules.GetPasserbyRiderCount("car", 5, 4, 4), Is.EqualTo(4));
            Assert.That(RanchGameplayRules.GetPasserbyRiderCount("trike", 3, 4, 4), Is.EqualTo(3));
            Assert.That(RanchGameplayRules.GetPasserbyRiderCount("walk", 1, 4, 4), Is.EqualTo(1));
        }

        [Test]
        public void BlobShadow_HumanoidUsesCompactEllipseInsteadOfLargeDisc()
        {
            RanchGameplayRules.GetBlobShadowDimensions("Humanoid", 1.42f, out float width, out float depth);
            Assert.That(width, Is.EqualTo(0.639f).Within(0.0001f));
            Assert.That(depth, Is.EqualTo(0.4686f).Within(0.0001f));
            Assert.That(width, Is.GreaterThan(depth));
        }

        [Test]
        public void BlobShadow_VehiclesUseLongFootprintsMatchedToTheirClass()
        {
            RanchGameplayRules.GetBlobShadowDimensions("Traffic_car", 2.9f, out float carW, out float carD);
            RanchGameplayRules.GetBlobShadowDimensions("Traffic_bike", 1.35f, out float bikeW, out float bikeD);
            RanchGameplayRules.GetBlobShadowDimensions("TouristBus", 4.4f, out float busW, out float busD);

            Assert.That(carW, Is.EqualTo(1.334f).Within(0.0001f));
            Assert.That(carD, Is.EqualTo(2.32f).Within(0.0001f));
            Assert.That(bikeW, Is.LessThan(carW));
            Assert.That(bikeD, Is.LessThan(carD));
            Assert.That(busW, Is.GreaterThan(carW));
            Assert.That(busD, Is.GreaterThan(carD));
            Assert.That(carD, Is.GreaterThan(carW));
            Assert.That(bikeD, Is.GreaterThan(bikeW));
        }

        [Test]
        public void BlobShadow_AnimalsUseSpeciesAndBodySizeSpecificFootprints()
        {
            RanchGameplayRules.GetBlobShadowDimensions("Animal_cow", 2.4f, out float cowW, out float cowD);
            RanchGameplayRules.GetBlobShadowDimensions("Animal_chicken", 0.96f, out float chickenW, out float chickenD);

            Assert.That(cowW, Is.EqualTo(1.2f).Within(0.0001f));
            Assert.That(cowD, Is.EqualTo(1.728f).Within(0.0001f));
            Assert.That(chickenW, Is.EqualTo(0.5952f).Within(0.0001f));
            Assert.That(chickenD, Is.EqualTo(0.5568f).Within(0.0001f));
            Assert.That(cowW, Is.GreaterThan(chickenW));
            Assert.That(cowD, Is.GreaterThan(chickenD));
        }

        [Test]
        public void GrassPlots_V91ProgressiveInitialization_UnlocksOnlyPlotOne()
        {
            bool[] plots = { true, true, true, true };
            RanchGameplayRules.InitializeProgressiveGrassPlots(plots);
            Assert.That(plots, Is.EqualTo(new[] { true, false, false, false }));
        }

        [Test]
        public void GrassPlots_V91SaveRestore_PreservesV91AndResetsLegacyAllOpen()
        {
            bool[] runtime = new bool[4];
            RanchGameplayRules.RestoreProgressiveGrassPlots(runtime, new[] { true, true, true, true }, 904);
            Assert.That(runtime, Is.EqualTo(new[] { true, false, false, false }));

            RanchGameplayRules.RestoreProgressiveGrassPlots(runtime, new[] { true, true, false, false }, 910);
            Assert.That(runtime, Is.EqualTo(new[] { true, true, false, false }));
        }

        [Test]
        public void FirstMowSurprise_GrantsGoldAndDiamondsByPlotTier()
        {
            RanchGameplayRules.GetFirstMowSurpriseReward(0, out int g0, out int d0);
            RanchGameplayRules.GetFirstMowSurpriseReward(1, out int g1, out int d1);
            RanchGameplayRules.GetFirstMowSurpriseReward(2, out int g2, out int d2);
            RanchGameplayRules.GetFirstMowSurpriseReward(3, out int g3, out int d3);

            Assert.That(g0, Is.GreaterThan(0));
            Assert.That(g1, Is.GreaterThan(g0));
            Assert.That(d1, Is.GreaterThan(0));
            Assert.That(g2, Is.GreaterThan(g1));
            Assert.That(d2, Is.GreaterThan(d1));
            Assert.That(g3, Is.GreaterThan(g2));
            Assert.That(d3, Is.GreaterThan(d2));
        }

        [Test]
        public void NightDewAndConfirmRings_MatchV91ExperienceRules()
        {
            Assert.That(RanchGameplayRules.GetNightDewYieldMultiplier(false), Is.EqualTo(1.0f));
            Assert.That(RanchGameplayRules.GetNightDewYieldMultiplier(true), Is.EqualTo(2.0f));
            Assert.That(RanchGameplayRules.GetPadConfirmHoldSeconds(110, 0.45f), Is.EqualTo(0.45f).Within(0.001f));
            Assert.That(RanchGameplayRules.GetPadConfirmHoldSeconds(110, 1.50f), Is.EqualTo(0.60f).Within(0.001f));
            Assert.That(RanchGameplayRules.GetPadConfirmHoldSeconds(110, 0.10f), Is.EqualTo(0.35f).Within(0.001f));
            Assert.That(RanchGameplayRules.GetPadConfirmHoldSeconds(0, 0.45f), Is.EqualTo(0.35f).Within(0.001f));
        }

        [Test]
        public void GrassPlots_NullLegacyArray_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => RanchGameplayRules.InitializeProgressiveGrassPlots(null));
            Assert.DoesNotThrow(() => RanchGameplayRules.UnlockAllGrassPlots(null));
        }

        [Test]
        public void PenExpansion_DimensionsStayFivePointTwoAndGrowOnlyWest()
        {
            RanchGameplayRules.GetExpandedPenDimensions(1, out float w1, out float d1);
            RanchGameplayRules.GetExpandedPenDimensions(2, out float w2, out float d2);
            RanchGameplayRules.GetExpandedPenDimensions(3, out float w3, out float d3);
            Assert.That(new[] { w1, w2, w3 }, Is.EqualTo(new[] { 8f, 12f, 16f }));
            Assert.That(new[] { d1, d2, d3 }, Is.All.EqualTo(5.2f));
        }

        [Test]
        public void PenExpansion_CapacitiesAndTroughMigrationUseSavedZeroBasedLevel()
        {
            int[] chicken = { 3, 5, 7 };
            Assert.That(RanchGameplayRules.GetPenAnimalCapacity(chicken, 0), Is.EqualTo(3));
            Assert.That(RanchGameplayRules.GetPenAnimalCapacity(chicken, 1), Is.EqualTo(5));
            Assert.That(RanchGameplayRules.GetPenAnimalCapacity(chicken, 2), Is.EqualTo(7));
            Assert.That(RanchGameplayRules.GetPenAnimalCapacity(null, 2), Is.Zero);
            Assert.That(RanchGameplayRules.GetExpansionTroughLevel(2, 0, 8), Is.EqualTo(2));
            Assert.That(RanchGameplayRules.GetExpansionTroughLevel(1, 6, 8), Is.EqualTo(6));
        }

        [Test]
        public void SouthGatePads_AreExactlyTwoTenthsOutsideFence()
        {
            Assert.That(RanchGameplayRules.GetSouthGatePadZ(19.2f), Is.EqualTo(16.4f).Within(0.0001f));
            Assert.That(RanchGameplayRules.GetSouthGatePadZ(12.2f), Is.EqualTo(9.4f).Within(0.0001f));
            Assert.That(RanchGameplayRules.GetSouthGatePadZ(5.1f), Is.EqualTo(2.3f).Within(0.0001f));
        }

        [Test]
        public void RuntimeSsot_UsesV91ProgressivePlotsZeroWagesAndCompressedEndgame()
        {
            TextAsset json = Resources.Load<TextAsset>("economy_v9");
            Assert.That(json, Is.Not.Null);
            EconomyConfigFixture ssot = JsonUtility.FromJson<EconomyConfigFixture>(json.text);

            // Strict 0 / 110 / 325 / 800G progressive grass plot unlock
            Assert.That(ssot.grass_system.plots, Has.Length.EqualTo(4));
            Assert.That(ssot.grass_system.plots[0].unlock_cost, Is.EqualTo(0));
            Assert.That(ssot.grass_system.plots[1].unlock_cost, Is.EqualTo(110));
            Assert.That(ssot.grass_system.plots[2].unlock_cost, Is.EqualTo(325));
            Assert.That(ssot.grass_system.plots[3].unlock_cost, Is.EqualTo(800));

            // Zero daily wages across all 8 helper roles + 24h non-stop shift
            Assert.That(ssot.helpers.shift_hours, Is.EqualTo(new[] { 0f, 24f }));
            for (int i = 0; i < ssot.helpers.roles.Length; i++)
                Assert.That(ssot.helpers.roles[i].daily_wage, Is.Zero);

            // Animal caps & V9.1 smoother late-game unlock costs
            Assert.That(ssot.pens.items.chicken.animal_caps, Is.EqualTo(new[] { 3, 5, 7 }));
            Assert.That(ssot.pens.items.sheep.animal_caps, Is.EqualTo(new[] { 2, 4, 6 }));
            Assert.That(ssot.pens.items.cow.animal_caps, Is.EqualTo(new[] { 2, 4, 6 }));
            Assert.That(ssot.pens.items.sheep.unlock_cost, Is.EqualTo(240));
            Assert.That(ssot.pens.items.cow.unlock_cost, Is.EqualTo(520));

            // Confirm ring anti-misclick window 0.35s-0.6s
            Assert.That(ssot.time_and_progression.confirm_rings.build_or_upgrade_sec, Is.InRange(0.35f, 0.60f));
            Assert.That(ssot.time_and_progression.confirm_rings.machine_or_baler_feed_sec, Is.Zero);
        }

        [Test]
        public void StreetShoutFeedback_ActiveFlashCooldownThenHidden()
        {
            Assert.That(RanchGameplayRules.GetStreetShoutVisualState(0.6f, 0f, 5.4f, 1.2f, 6f, out float activeFill), Is.EqualTo(1));
            Assert.That(activeFill, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(RanchGameplayRules.GetStreetShoutVisualState(0f, 0.18f, 4.8f, 1.2f, 6f, out _), Is.EqualTo(2));
            Assert.That(RanchGameplayRules.GetStreetShoutVisualState(0f, 0f, 3f, 1.2f, 6f, out float cooldownFill), Is.EqualTo(3));
            Assert.That(cooldownFill, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(RanchGameplayRules.GetStreetShoutVisualState(0f, 0f, 0f, 1.2f, 6f, out _), Is.Zero);
        }

        [Test]
        public void BlobShadowDimensions_SupportsV10PrefixedAnimalNames()
        {
            RanchGameplayRules.GetBlobShadowDimensions("Animal_cow", 2.4f, out float cowW, out float cowD);
            RanchGameplayRules.GetBlobShadowDimensions("V10_Animal_Cow", 2.4f, out float v10CowW, out float v10CowD);
            Assert.That(v10CowW, Is.EqualTo(cowW).Within(0.0001f));
            Assert.That(v10CowD, Is.EqualTo(cowD).Within(0.0001f));

            RanchGameplayRules.GetBlobShadowDimensions("Animal_sheep", 1.7f, out float sheepW, out float sheepD);
            RanchGameplayRules.GetBlobShadowDimensions("V10_Animal_Sheep", 1.7f, out float v10SheepW, out float v10SheepD);
            Assert.That(v10SheepW, Is.EqualTo(sheepW).Within(0.0001f));
            Assert.That(v10SheepD, Is.EqualTo(sheepD).Within(0.0001f));

            RanchGameplayRules.GetBlobShadowDimensions("Animal_chicken", 0.9f, out float chickW, out float chickD);
            RanchGameplayRules.GetBlobShadowDimensions("V10_Animal_Chicken", 0.9f, out float v10ChickW, out float v10ChickD);
            Assert.That(v10ChickW, Is.EqualTo(chickW).Within(0.0001f));
            Assert.That(v10ChickD, Is.EqualTo(chickD).Within(0.0001f));
        }

        [Test]
        public void RuntimeSsot_UsesV91NetGateAndOfflineRule()
        {
            TextAsset json = Resources.Load<TextAsset>("economy_v9");
            Assert.That(json, Is.Not.Null);
            Assert.That(json.text, Does.Not.Contain("min_daily_revenue"));
            Assert.That(json.text, Does.Not.Contain("max_game_days_equiv"));

            EconomyConfigFixture config = JsonUtility.FromJson<EconomyConfigFixture>(json.text);
            Assert.That(config.time_and_progression.stage2_gate.min_completion_ratio, Is.EqualTo(0.65f));
            Assert.That(config.time_and_progression.stage2_gate.min_net_per_min, Is.EqualTo(900));
            Assert.That(config.time_and_progression.stage2_gate.metric, Is.EqualTo("net_per_minute"));
            Assert.That(config.monetization_and_offline.offline_earnings.rate_of_avg_net_per_min, Is.EqualTo(0.25f));
            Assert.That(config.monetization_and_offline.offline_earnings.max_minutes, Is.EqualTo(180));
            Assert.That(config.shop_and_events.street_traffic.max_active_cars, Is.EqualTo(2));
            Assert.That(config.shop_and_events.street_traffic.car_passenger_unlock_star, Is.EqualTo(4));
            Assert.That(config.shop_and_events.street_traffic.initial_car_positions_x, Has.Length.EqualTo(2));
        }

        [Serializable]
        private class EconomyConfigFixture
        {
            public ProgressionFixture time_and_progression;
            public GrassSystemFixture grass_system;
            public HelpersFixture helpers;
            public MonetizationFixture monetization_and_offline;
            public ShopAndEventsFixture shop_and_events;
            public PensFixture pens;
        }

        [Serializable] private class GrassSystemFixture { public GrassPlotFixture[] plots; }
        [Serializable] private class GrassPlotFixture { public string id; public int unlock_cost; }
        [Serializable] private class HelpersFixture { public float[] shift_hours; public HelperRoleFixture[] roles; }
        [Serializable] private class HelperRoleFixture { public string id; public int daily_wage; }
        [Serializable] private class ConfirmRingsFixture { public float build_or_upgrade_sec; public float machine_or_baler_feed_sec; }

        [Serializable]
        private class PensFixture { public PenItemsFixture items; }

        [Serializable]
        private class PenItemsFixture
        {
            public PenItemFixture chicken;
            public PenItemFixture sheep;
            public PenItemFixture cow;
        }

        [Serializable]
        private class PenItemFixture
        {
            public int[] animal_caps;
            public int unlock_cost;
        }

        [Serializable]
        private class ShopAndEventsFixture
        {
            public StreetTrafficFixture street_traffic;
            public StreetShoutFixture street_shout;
        }

        [Serializable]
        private class StreetShoutFixture { public float radius_px; public float active_sec; }

        [Serializable]
        private class StreetTrafficFixture
        {
            public int max_active_cars;
            public int car_passenger_unlock_star;
            public float[] initial_car_positions_x;
        }

        [Serializable]
        private class ProgressionFixture
        {
            public Stage2GateFixture stage2_gate;
            public ConfirmRingsFixture confirm_rings;
        }

        [Serializable]
        private class Stage2GateFixture
        {
            public float min_completion_ratio;
            public int min_net_per_min;
            public string metric;
        }

        [Serializable]
        private class MonetizationFixture
        {
            public OfflineFixture offline_earnings;
        }

        [Serializable]
        private class OfflineFixture
        {
            public float rate_of_avg_net_per_min;
            public int max_minutes;
        }
    }
}
