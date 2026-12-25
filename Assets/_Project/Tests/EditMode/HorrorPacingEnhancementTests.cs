using NUnit.Framework;
using UnityEngine;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class HorrorPacingEnhancementTests
    {
        [Test]
        public void WorldEscalationPolicy_DistancePressureIsContinuousAndMonotonicAtHarbourBoundary()
        {
            float at44 = WorldEscalationPolicy.CalculateHarshness(1, 44f, "greyhaven", 0f, 0f);
            float at45 = WorldEscalationPolicy.CalculateHarshness(1, 45f, "greyhaven", 0f, 0f);
            float at46 = WorldEscalationPolicy.CalculateHarshness(1, 46f, "greyhaven", 0f, 0f);
            float at150 = WorldEscalationPolicy.CalculateHarshness(1, 150f, "greyhaven", 0f, 0f);

            Assert.That(at45, Is.GreaterThanOrEqualTo(at44));
            Assert.That(at46, Is.GreaterThanOrEqualTo(at45));
            Assert.That(at150, Is.GreaterThan(at46));
            Assert.That(at46 - at45, Is.LessThan(0.01f));
        }

        [Test]
        public void WorldEscalationPolicy_HandlesNaNAndInfinitySafely()
        {
            float h = WorldEscalationPolicy.CalculateHarshness(1, float.NaN, "greyhaven", float.PositiveInfinity, float.NegativeInfinity);
            Assert.That(h, Is.EqualTo(0f));

            float interval = WorldEscalationPolicy.CalculateEventIntervalGameSeconds(float.NaN, float.NaN, float.PositiveInfinity, float.NaN);
            Assert.That(float.IsNaN(interval), Is.False);
            Assert.That(float.IsInfinity(interval), Is.False);
            Assert.That(interval, Is.GreaterThanOrEqualTo(20f));

            Assert.That(WorldEscalationPolicy.GetTensionBand(float.NaN), Is.EqualTo(TensionBand.Sheltered));
            Assert.That(WorldEscalationPolicy.GetTensionBand(1.0f), Is.EqualTo(TensionBand.Abyssal));
            Assert.That(WorldEscalationPolicy.GetTensionBandLabel(0.5f), Is.Not.Empty);
        }

        [Test]
        public void WorldEscalationPolicy_WarningLeadTimeKeepsFairFloor()
        {
            float sheltered = WorldEscalationPolicy.CalculateWarningLeadTimeSeconds(0f);
            float abyssal = WorldEscalationPolicy.CalculateWarningLeadTimeSeconds(1f);

            Assert.That(sheltered, Is.GreaterThan(abyssal));
            Assert.That(abyssal, Is.GreaterThanOrEqualTo(3.5f));
            Assert.That(WorldEscalationPolicy.FormatWarningWindow(float.NaN), Does.Contain("warning"));
            Assert.That(WorldEscalationPolicy.FormatWarningWindow(0f), Does.Contain("3.5"));
        }

        [Test]
        public void CreatureDecisionPolicy_SanitizesInvalidScoresAndNegativeCounts()
        {
            CreatureDecisionResult nanResult = new CreatureDecisionResult(
                CreatureDecisionKind.ConserveEnergy, PredatorTactic.IdlePatrol, float.NaN, "test");
            Assert.That(nanResult.UtilityScore, Is.EqualTo(0f));

            CreatureDecisionResult infResult = new CreatureDecisionResult(
                CreatureDecisionKind.ConserveEnergy, PredatorTactic.IdlePatrol, float.PositiveInfinity, "test");
            Assert.That(infResult.UtilityScore, Is.EqualTo(0f));

            CreatureDecisionResult decided = CreatureDecisionPolicy.Decide(new CreatureDecisionContext(
                float.NaN, float.PositiveInfinity, float.NegativeInfinity, 0.5f,
                PredatorSenseKind.Hearing, float.NaN, float.NaN, float.NaN,
                carriedFishCount: -5, timesStruckTarget: -3, timesHarbourEscaped: -2,
                harshness: float.NaN, isNight: false, inSafeHarbour: false,
                isRecoveringFromStrike: false, previousDecision: CreatureDecisionKind.ConserveEnergy));

            Assert.That(float.IsNaN(decided.UtilityScore), Is.False);
            Assert.That(decided.UtilityScore, Is.InRange(0f, 1f));
        }

        [Test]
        public void CreatureDecisionPolicy_TelegraphWindowIsPositiveAndScalesWithDistance()
        {
            float nearAbyssal = CreatureDecisionPolicy.CalculateTelegraphWindowSeconds(
                CreatureDecisionKind.AmbushPrey, 0f, 1f);
            float farSheltered = CreatureDecisionPolicy.CalculateTelegraphWindowSeconds(
                CreatureDecisionKind.AmbushPrey, 80f, 0f);
            float stalkWindow = CreatureDecisionPolicy.CalculateTelegraphWindowSeconds(
                CreatureDecisionKind.StalkAndFlank, 40f, 0.5f);

            Assert.That(nearAbyssal, Is.GreaterThanOrEqualTo(1.8f));
            Assert.That(farSheltered, Is.GreaterThan(nearAbyssal));
            Assert.That(stalkWindow, Is.GreaterThan(nearAbyssal));
            Assert.That(CreatureDecisionPolicy.GetDecisionSummaryLabel(CreatureDecisionKind.AmbushPrey), Is.Not.Empty);
        }

        [Test]
        public void MultiSensoryPathfindingPolicy_SanitizesNaNInputsAndLastHeardPosition()
        {
            SensoryContactEstimate clamped = new SensoryContactEstimate(
                true, Vector3.zero, float.NaN, PredatorSenseKind.Sight,
                float.PositiveInfinity, float.NegativeInfinity, float.NaN, 0.5f, 0.2f);
            Assert.That(clamped.Confidence, Is.EqualTo(0f));
            Assert.That(clamped.HearingScore, Is.EqualTo(0f));
            Assert.That(clamped.SightScore, Is.EqualTo(0f));
            Assert.That(clamped.ScentScore, Is.EqualTo(0f));

            NavigationObstacle badObstacle = new NavigationObstacle(Vector3.zero, float.NaN);
            Assert.That(badObstacle.RadiusMeters, Is.EqualTo(0f));

            SensoryContactEstimate estimate = MultiSensoryPathfindingPolicy.FuseSenses(new SensoryInput(
                Vector3.zero,
                new Vector3(10f, 0f, 0f),
                Vector3.zero,
                new Vector3(float.NaN, float.NaN, float.NaN),
                0f,
                12f,
                0f,
                0,
                Vector3.zero,
                0f));
            Assert.That(float.IsNaN(estimate.EstimatedPosition.x), Is.False);
            Assert.That(float.IsNaN(estimate.Confidence), Is.False);

            Vector3 dir = MultiSensoryPathfindingPolicy.CalculateContextSteeringDirection(
                Vector3.zero, Vector3.zero, Vector3.zero, null, float.NaN);
            Assert.That(dir.sqrMagnitude, Is.GreaterThan(0.9f));

            var invalidPath = MultiSensoryPathfindingPolicy.PlanGridPath(
                new Vector3(float.NaN, 0f, 0f), new Vector3(10f, 0f, 10f), null);
            Assert.That(invalidPath, Is.Empty);
        }

        [Test]
        public void MultiSensoryPathfindingPolicy_AcousticRiskTierEscalatesMonotonically()
        {
            AcousticSignatureRisk silent = MultiSensoryPathfindingPolicy.EvaluateAcousticRiskTier(0f, 0f, 0);
            AcousticSignatureRisk faint = MultiSensoryPathfindingPolicy.EvaluateAcousticRiskTier(0.25f, 0.1f, 0);
            AcousticSignatureRisk high = MultiSensoryPathfindingPolicy.EvaluateAcousticRiskTier(0.8f, 0.7f, 4);
            AcousticSignatureRisk beacon = MultiSensoryPathfindingPolicy.EvaluateAcousticRiskTier(1f, 1f, 6);

            Assert.That(silent, Is.EqualTo(AcousticSignatureRisk.Silent));
            Assert.That((int)faint, Is.GreaterThan((int)silent));
            Assert.That((int)high, Is.GreaterThan((int)faint));
            Assert.That(beacon, Is.EqualTo(AcousticSignatureRisk.Beacon));
            Assert.That(MultiSensoryPathfindingPolicy.GetSenseDisplayLabel(PredatorSenseKind.LateralLine), Is.Not.Empty);
        }

        [Test]
        public void ImmersionCuePolicy_SanitizesMixAndComputesTensionIndex()
        {
            DynamicAudioMixState badMix = new DynamicAudioMixState(
                float.NaN, float.PositiveInfinity, float.NegativeInfinity, float.NaN, float.NaN);
            Assert.That(badMix.AmbienceVolume, Is.EqualTo(0f));
            Assert.That(badMix.WindHowlVolume, Is.EqualTo(0f));
            Assert.That(badMix.HullCreakVolume, Is.EqualTo(0f));
            Assert.That(badMix.HeartbeatTensionVolume, Is.EqualTo(0f));
            Assert.That(badMix.LowPassCutoffNormalized, Is.EqualTo(1f));

            DynamicAudioMixState calm = ImmersionCuePolicy.EvaluateAudioMix(0.05f, 0.05f, 1f, 0f, 0f, false);
            DynamicAudioMixState dread = ImmersionCuePolicy.EvaluateAudioMix(0.6f, 0.8f, 0.25f, 0.9f, 0.9f, true);

            Assert.That(ImmersionCuePolicy.CalculateAudioTensionIndex(dread),
                Is.GreaterThan(ImmersionCuePolicy.CalculateAudioTensionIndex(calm)));
            Assert.That(ImmersionCuePolicy.GetCueMoodLabel(ImmersionCueKind.PredatorShadow), Is.EqualTo("Dread"));
            Assert.That(ImmersionCuePolicy.GetCueMoodLabel(ImmersionCueKind.None), Is.EqualTo("Calm"));
        }
    }
}
