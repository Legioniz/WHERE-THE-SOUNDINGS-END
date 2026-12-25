using NUnit.Framework;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests
{
    public sealed class FishingGameplayLoopTests
    {
        [Test]
        public void JunkCatchChance_BasicBaitInShallowDisturbedWater_IsModestAndBounded()
        {
            float calmShallow = FishingSimulationPolicy.CalculateJunkCatchChance(1, 0f, 0f);
            float disturbedShallow = FishingSimulationPolicy.CalculateJunkCatchChance(1, 1f, 0f);

            Assert.That(calmShallow, Is.InRange(0.14f, 0.28f));
            Assert.That(disturbedShallow, Is.InRange(0.14f, 0.28f));
            Assert.That(disturbedShallow, Is.GreaterThan(calmShallow));
        }

        [Test]
        public void JunkCatchChance_UpgradedBaitAndDepth_MonotonicallyReduceChance()
        {
            float tier1 = FishingSimulationPolicy.CalculateJunkCatchChance(1, 0.5f, 5f);
            float tier2 = FishingSimulationPolicy.CalculateJunkCatchChance(2, 0.5f, 5f);
            float tier3 = FishingSimulationPolicy.CalculateJunkCatchChance(3, 0.5f, 5f);
            float tier4 = FishingSimulationPolicy.CalculateJunkCatchChance(4, 0.5f, 5f);

            Assert.That(tier2, Is.LessThan(tier1));
            Assert.That(tier3, Is.LessThan(tier2));
            Assert.That(tier4, Is.LessThan(tier3));

            float shallow = FishingSimulationPolicy.CalculateJunkCatchChance(1, 0.5f, 2f);
            float mid = FishingSimulationPolicy.CalculateJunkCatchChance(1, 0.5f, 18f);
            float deep = FishingSimulationPolicy.CalculateJunkCatchChance(1, 0.5f, 40f);

            Assert.That(mid, Is.LessThan(shallow));
            Assert.That(deep, Is.LessThan(mid));
        }

        [Test]
        public void JunkCatchChance_HandlesInvalidAndExtremeInputsSafely()
        {
            float nanInputs = FishingSimulationPolicy.CalculateJunkCatchChance(1, float.NaN, float.NaN);
            float infInputs = FishingSimulationPolicy.CalculateJunkCatchChance(1, float.PositiveInfinity, float.PositiveInfinity);
            float negInfInputs = FishingSimulationPolicy.CalculateJunkCatchChance(-5, float.NegativeInfinity, float.NegativeInfinity);
            float overTier = FishingSimulationPolicy.CalculateJunkCatchChance(99, 0f, 100f);

            Assert.That(float.IsNaN(nanInputs), Is.False);
            Assert.That(float.IsInfinity(nanInputs), Is.False);
            Assert.That(nanInputs, Is.EqualTo(FishingSimulationPolicy.CalculateJunkCatchChance(1, 0f, 0f)).Within(0.0001f));

            Assert.That(infInputs, Is.InRange(0.01f, 0.28f));
            Assert.That(negInfInputs, Is.InRange(0.01f, 0.28f));
            Assert.That(overTier, Is.InRange(0.01f, 0.28f));
            Assert.That(overTier, Is.EqualTo(FishingSimulationPolicy.CalculateJunkCatchChance(4, 0f, 100f)).Within(0.0001f));
        }

        [TestCase(-1, 1.00f)]
        [TestCase(0, 1.00f)]
        [TestCase(1, 1.00f)]
        [TestCase(2, 1.15f)]
        [TestCase(3, 1.30f)]
        [TestCase(4, 1.45f)]
        [TestCase(10, 1.45f)]
        public void BaitUpgradeQualityBonus_FollowsProgressiveTierScale(int baitTier, float expected)
        {
            Assert.That(FishingSimulationPolicy.CalculateBaitUpgradeQualityBonus(baitTier),
                Is.EqualTo(expected).Within(0.0001f));
        }

        [TestCase(-3, 1.00f)]
        [TestCase(0, 1.00f)]
        [TestCase(1, 1.05f)]
        [TestCase(2, 1.10f)]
        [TestCase(3, 1.15f)]
        [TestCase(4, 1.20f)]
        [TestCase(5, 1.25f)]
        [TestCase(12, 1.25f)]
        public void CatchStreakBonus_RewardsCleanLandingsAndCapsFairly(int consecutiveLandings, float expected)
        {
            Assert.That(FishingSimulationPolicy.CalculateCatchStreakBonus(consecutiveLandings),
                Is.EqualTo(expected).Within(0.0001f));
        }

        [TestCase(FishingEncounterPhase.Idle)]
        [TestCase(FishingEncounterPhase.WaitingForBite)]
        [TestCase(FishingEncounterPhase.HookWindow)]
        [TestCase(FishingEncounterPhase.Fighting)]
        public void FormatPhasePrompt_ReturnsNonEmptyDistinctPromptPerPhase(FishingEncounterPhase phase)
        {
            string prompt = FishingSimulationPolicy.FormatPhasePrompt(phase);
            Assert.That(prompt, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        public void FormatPhasePrompt_PhasesAreAllDistinct()
        {
            string idle = FishingSimulationPolicy.FormatPhasePrompt(FishingEncounterPhase.Idle);
            string waiting = FishingSimulationPolicy.FormatPhasePrompt(FishingEncounterPhase.WaitingForBite);
            string hook = FishingSimulationPolicy.FormatPhasePrompt(FishingEncounterPhase.HookWindow);
            string fighting = FishingSimulationPolicy.FormatPhasePrompt(FishingEncounterPhase.Fighting);

            Assert.That(new[] { idle, waiting, hook, fighting }, Is.Unique);
        }
    }
}
