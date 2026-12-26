using NUnit.Framework;

namespace CozyMowRanch.Tests
{
    public class GlobalTalentTests
    {
        [Test]
        public void StageCapFormula_MapsStage1To5_ToLv2Through10()
        {
            Assert.That(RanchGameplayRules.CalculateGlobalTalentCap(1), Is.EqualTo(2));
            Assert.That(RanchGameplayRules.CalculateGlobalTalentCap(2), Is.EqualTo(4));
            Assert.That(RanchGameplayRules.CalculateGlobalTalentCap(3), Is.EqualTo(6));
            Assert.That(RanchGameplayRules.CalculateGlobalTalentCap(4), Is.EqualTo(8));
            Assert.That(RanchGameplayRules.CalculateGlobalTalentCap(5), Is.EqualTo(10));
            Assert.That(RanchGameplayRules.CalculateGlobalTalentCap(6), Is.EqualTo(10));
        }

        [Test]
        public void DualLock_BlocksAtStageCapAndHigherStageTalents()
        {
            // Stage 1: Lv.0 -> Lv.1 (15) allowed with 15 diamonds
            Assert.That(RanchGameplayRules.CanUpgradeGlobalTalent(1, 1, 0, 15, 15), Is.True);
            // Stage 1: Lv.1 -> Lv.2 (30) allowed with 30 diamonds
            Assert.That(RanchGameplayRules.CanUpgradeGlobalTalent(1, 1, 1, 30, 30), Is.True);
            // Stage 1: Lv.2 -> Lv.3 (50) BLOCKED even with 999 diamonds
            Assert.That(RanchGameplayRules.CanUpgradeGlobalTalent(1, 1, 2, 999, 50), Is.False);
            // Stage 2 unlocked: Lv.2 -> Lv.3 (50) now allowed
            Assert.That(RanchGameplayRules.CanUpgradeGlobalTalent(2, 1, 2, 50, 50), Is.True);
            // Stage 2 talent at Stage 1: BLOCKED
            Assert.That(RanchGameplayRules.CanUpgradeGlobalTalent(1, 2, 0, 999, 15), Is.False);
            // Stage 3 talent at Stage 2: BLOCKED
            Assert.That(RanchGameplayRules.CanUpgradeGlobalTalent(2, 3, 0, 999, 15), Is.False);
            // Insufficient diamonds: BLOCKED
            Assert.That(RanchGameplayRules.CanUpgradeGlobalTalent(1, 1, 0, 14, 15), Is.False);
        }
    }
}
