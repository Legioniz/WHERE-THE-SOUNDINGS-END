using NUnit.Framework;
using WhereTheSoundingsEnd.Core;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class GameIntelligencePolicyTests
    {
        [Test]
        public void EvaluatePacing_PushesHarderForSkilledPlayersAndEasesAtCriticalPressure()
        {
            AdaptivePacingState calmSkilled = GameIntelligencePolicy.EvaluatePacing(
                1.0f, 1.0f, 0.0f, 0.1f, 0.0f, consecutiveEventsPrevented: 4, consecutiveFailures: 0);
            Assert.That(calmSkilled.PressureBand, Is.EqualTo(PlayerPressureBand.Calm));
            Assert.That(calmSkilled.PacingMultiplier, Is.GreaterThan(1.1f));

            AdaptivePacingState critical = GameIntelligencePolicy.EvaluatePacing(
                0.2f, 0.15f, 0.9f, 0.9f, 0.85f, consecutiveEventsPrevented: 0, consecutiveFailures: 2);
            Assert.That(critical.PressureBand, Is.EqualTo(PlayerPressureBand.Critical));
            Assert.That(critical.PacingMultiplier, Is.LessThan(0.8f));
            Assert.That(critical.PrimaryRisk, Is.EqualTo("Critical hull integrity"));
        }

        [Test]
        public void EvaluatePacing_ReportsDominantRiskAccurately()
        {
            AdaptivePacingState predator = GameIntelligencePolicy.EvaluatePacing(
                0.9f, 0.9f, 0.2f, 0.2f, 0.75f, 0, 0);
            Assert.That(predator.PrimaryRisk, Is.EqualTo("Active predator threat"));

            AdaptivePacingState fuel = GameIntelligencePolicy.EvaluatePacing(
                0.9f, 0.1f, 0.2f, 0.2f, 0.0f, 0, 0);
            Assert.That(fuel.PrimaryRisk, Is.EqualTo("Low fuel margin"));
        }
    }
}
