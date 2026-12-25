using NUnit.Framework;
using UnityEngine;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class EscalationAndMultiEventTests
    {
        [Test]
        public void WorldEscalationPolicy_GentleInGreyhavenAndHarshInDeepWater()
        {
            float starter = WorldEscalationPolicy.CalculateHarshness(1, 10f, "greyhaven", 0f, 0f);
            float brutal = WorldEscalationPolicy.CalculateHarshness(12, 260f, "the_hollow_trench", 0.9f, 0.8f);

            Assert.That(starter, Is.LessThan(0.05f));
            Assert.That(brutal, Is.GreaterThan(0.90f));
        }

        [Test]
        public void RollSimultaneousEventCount_AllowsTripleOnlyAtHighHarshness()
        {
            Assert.That(WorldEscalationPolicy.RollSimultaneousEventCount(0.05f, 0.0f), Is.EqualTo(2));
            Assert.That(WorldEscalationPolicy.RollSimultaneousEventCount(0.05f, 0.5f), Is.EqualTo(1));
            Assert.That(WorldEscalationPolicy.RollSimultaneousEventCount(0.95f, 0.01f), Is.EqualTo(3));
        }

        [Test]
        public void MaritimeEventOutcomePolicy_PreventionCancelsAllLoss()
        {
            MaritimeEventPenalty prevented = MaritimeEventOutcomePolicy.CalculateFailurePenalty(
                MaritimeEventKind.HullBreachFlooding, 1f, true);
            MaritimeEventPenalty failed = MaritimeEventOutcomePolicy.CalculateFailurePenalty(
                MaritimeEventKind.HullBreachFlooding, 1f, false);

            Assert.That(prevented.HullLoss, Is.EqualTo(0f));
            Assert.That(prevented.WashOverFishAndCargo, Is.False);
            Assert.That(prevented.CanSinkRun, Is.False);

            Assert.That(failed.HullLoss, Is.GreaterThanOrEqualTo(99f));
            Assert.That(failed.WashOverFishAndCargo, Is.True);
            Assert.That(failed.CanSinkRun, Is.True);
        }

        [Test]
        public void IntelligentCreaturePolicy_EscalatesWithNoiseHungerAndCorruption()
        {
            IntelligentCreatureState calm = IntelligentCreaturePolicy.Step(
                0.1f, 0.05f, 0f, 12f, 0f, 0, 0.05f, 60f, false);
            IntelligentCreatureState frenzied = IntelligentCreaturePolicy.Step(
                0.85f, 0.82f, 0.65f, 23f, 0.9f, 6, 0.9f, 120f, false);

            Assert.That(calm.Mood, Is.EqualTo(CreatureMood.Dormant));
            Assert.That(calm.ShouldStrike, Is.False);
            Assert.That(frenzied.Mood, Is.EqualTo(CreatureMood.Frenzied));
            Assert.That(frenzied.ShouldStrike, Is.True);
        }

        [Test]
        public void ArtifactInstabilityPolicy_BecomesCorruptedUnderNightDisturbanceAndHarshness()
        {
            ArtifactInstabilitySnapshot calm = ArtifactInstabilityPolicy.Evaluate(12f, 0f, 0f, 0f);
            ArtifactInstabilitySnapshot corrupted = ArtifactInstabilityPolicy.Evaluate(23f, 0.9f, 0.85f, 0.9f);

            Assert.That(calm.State, Is.EqualTo(ArtifactResonanceState.Calm));
            Assert.That(corrupted.State, Is.EqualTo(ArtifactResonanceState.Corrupted));
            Assert.That(corrupted.AcousticEmission, Is.GreaterThan(calm.AcousticEmission));
            Assert.That(corrupted.PanicDelta, Is.GreaterThan(0f));
        }

        [Test]
        public void IntelligentCreaturePolicy_UsesNaturalPredatorTacticsAndInterceptLead()
        {
            // Territorial stalking with contact confidence uses ShadowOrbit.
            IntelligentCreatureState stalking = IntelligentCreaturePolicy.StepPredator(
                0.55f, 0.35f, 0.25f, 0.7f, 40f, 2f, 0.9f, 0, 0, 21f, 0f, 2, 0.25f, 60f, false, false);
            Assert.That(stalking.Mood, Is.EqualTo(CreatureMood.Territorial));
            Assert.That(stalking.Tactic, Is.EqualTo(PredatorTactic.ShadowOrbit));

            // Frenzied predator chasing a fast vessel selects InterceptLead.
            IntelligentCreatureState intercepting = IntelligentCreaturePolicy.StepPredator(
                0.85f, 0.8f, 0.6f, 0.9f, 50f, 5f, 0.6f, 2, 0, 23f, 0.6f, 4, 0.85f, 60f, false, false);
            Assert.That(intercepting.Tactic, Is.EqualTo(PredatorTactic.InterceptLead));

            // Recovering from a recent strike performs a tactical FeintAndWithdraw.
            IntelligentCreatureState withdrawing = IntelligentCreaturePolicy.StepPredator(
                0.85f, 0.8f, 0.6f, 0.9f, 8f, 5f, 0.6f, 2, 0, 23f, 0.6f, 4, 0.85f, 60f, false, true);
            Assert.That(withdrawing.Tactic, Is.EqualTo(PredatorTactic.FeintAndWithdraw));

            // Lead point projects ahead of the moving vessel's velocity.
            Vector3 lead = IntelligentCreaturePolicy.CalculateInterceptPoint(
                Vector3.zero, new Vector3(0f, 0f, 30f), new Vector3(6f, 0f, 0f), 6f);
            Assert.That(lead.x, Is.GreaterThan(0f));
        }

        [Test]
        public void IntelligentCreaturePolicy_BuildBackgroundCheckReflectsDominantDriver()
        {
            PredatorBackgroundReport acoustic = IntelligentCreaturePolicy.BuildBackgroundCheck(
                "entity.shoals_stalker", CreatureMood.Agitated, PredatorTactic.InvestigateSound,
                0.2f, 0.2f, 0.85f, 1, 2, "the_outer_shoals");
            Assert.That(acoustic.PrimaryDriver, Is.EqualTo("Acoustic curiosity"));
            Assert.That(acoustic.Archetype, Is.EqualTo("Acoustic Pursuer"));
            Assert.That(acoustic.ThreatTier, Is.EqualTo(PredatorThreatTier.Severe));
            Assert.That(acoustic.RecommendedCounterplay, Is.Not.Empty);

            PredatorBackgroundReport corrupted = IntelligentCreaturePolicy.BuildBackgroundCheck(
                "entity.trench_stalker", CreatureMood.Frenzied, PredatorTactic.AmbushStrike,
                0.6f, 0.92f, 0.5f, 3, 0, "the_hollow_trench");
            Assert.That(corrupted.PrimaryDriver, Is.EqualTo("Corruption"));
            Assert.That(corrupted.ThreatTier, Is.EqualTo(PredatorThreatTier.Critical));
        }
    }
}
