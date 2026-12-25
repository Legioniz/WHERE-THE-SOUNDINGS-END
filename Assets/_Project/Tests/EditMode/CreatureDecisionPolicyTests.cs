using NUnit.Framework;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class CreatureDecisionPolicyTests
    {
        [Test]
        public void Decide_ConservesEnergyWhenNoCueOrDriveIsPresent()
        {
            CreatureDecisionResult result = CreatureDecisionPolicy.Decide(new CreatureDecisionContext(
                appetite: 0.1f, corruption: 0.05f, suspicion: 0f, sensoryConfidence: 0f,
                dominantSense: PredatorSenseKind.None, distanceMeters: 120f,
                targetSpeedMetersPerSecond: 0f, targetHullNormalized: 1f,
                carriedFishCount: 0, timesStruckTarget: 0, timesHarbourEscaped: 0,
                harshness: 0.05f, isNight: false, inSafeHarbour: false,
                isRecoveringFromStrike: false, previousDecision: CreatureDecisionKind.ConserveEnergy));

            Assert.That(result.Decision, Is.EqualTo(CreatureDecisionKind.ConserveEnergy));
            Assert.That(result.RecommendedTactic, Is.EqualTo(PredatorTactic.IdlePatrol));
        }

        [Test]
        public void Decide_PrioritizesHarbourAvoidanceUnlessCorrupted()
        {
            CreatureDecisionResult uncorrupted = CreatureDecisionPolicy.Decide(new CreatureDecisionContext(
                0.9f, 0.4f, 0.8f, 0.9f, PredatorSenseKind.Hearing, 20f, 3f, 0.5f, 4, 1, 0,
                0.5f, true, inSafeHarbour: true, isRecoveringFromStrike: false,
                previousDecision: CreatureDecisionKind.AmbushPrey));

            Assert.That(uncorrupted.Decision, Is.EqualTo(CreatureDecisionKind.AvoidHarbourRefuge));
            Assert.That(uncorrupted.RecommendedTactic, Is.EqualTo(PredatorTactic.FeintAndWithdraw));

            CreatureDecisionResult deeplyCorrupted = CreatureDecisionPolicy.Decide(new CreatureDecisionContext(
                0.9f, 0.95f, 0.8f, 0.9f, PredatorSenseKind.Hearing, 20f, 3f, 0.4f, 4, 2, 0,
                0.9f, true, inSafeHarbour: true, isRecoveringFromStrike: false,
                previousDecision: CreatureDecisionKind.StalkAndFlank));

            Assert.That(deeplyCorrupted.Decision, Is.EqualTo(CreatureDecisionKind.AmbushPrey));
        }

        [Test]
        public void Decide_ChoosesBreakContactDuringRecoveryAndAmbushWhenHungryAgainstWeakHull()
        {
            CreatureDecisionResult recovery = CreatureDecisionPolicy.Decide(new CreatureDecisionContext(
                0.8f, 0.7f, 0.6f, 0.9f, PredatorSenseKind.Sight, 10f, 2f, 0.5f, 3, 2, 0,
                0.7f, true, false, isRecoveringFromStrike: true,
                previousDecision: CreatureDecisionKind.AmbushPrey));

            Assert.That(recovery.Decision, Is.EqualTo(CreatureDecisionKind.BreakContact));
            Assert.That(recovery.RecommendedTactic, Is.EqualTo(PredatorTactic.FeintAndWithdraw));

            CreatureDecisionResult ambush = CreatureDecisionPolicy.Decide(new CreatureDecisionContext(
                0.9f, 0.5f, 0.5f, 0.9f, PredatorSenseKind.Scent, 40f, 5f, 0.35f, 6, 2, 0,
                0.75f, true, false, isRecoveringFromStrike: false,
                previousDecision: CreatureDecisionKind.StalkAndFlank));

            Assert.That(ambush.Decision, Is.EqualTo(CreatureDecisionKind.AmbushPrey));
            Assert.That(ambush.RecommendedTactic, Is.EqualTo(PredatorTactic.InterceptLead));
            Assert.That(ambush.Reason, Is.Not.Empty);
        }
    }
}
