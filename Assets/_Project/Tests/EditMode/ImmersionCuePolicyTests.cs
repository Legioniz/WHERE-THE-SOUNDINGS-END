using NUnit.Framework;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class ImmersionCuePolicyTests
    {
        [Test]
        public void EvaluateAudioMix_DucksAmbienceAndRaisesHeartbeatUnderPredatorThreat()
        {
            DynamicAudioMixState calm = ImmersionCuePolicy.EvaluateAudioMix(0.1f, 0.05f, 1.0f, 0.0f, 0.0f, false);
            DynamicAudioMixState stalked = ImmersionCuePolicy.EvaluateAudioMix(0.4f, 0.6f, 0.3f, 0.8f, 0.85f, true);

            Assert.That(stalked.AmbienceVolume, Is.LessThan(calm.AmbienceVolume));
            Assert.That(stalked.HeartbeatTensionVolume, Is.GreaterThan(calm.HeartbeatTensionVolume));
            Assert.That(stalked.LowPassCutoffNormalized, Is.LessThan(calm.LowPassCutoffNormalized));
        }

        [Test]
        public void SelectCue_PrioritizesThreatAndAvoidsImmediateRepeat()
        {
            ImmersionCueResult first = ImmersionCuePolicy.SelectCue(
                0.3f, 0.5f, 0.8f, 0.8f, 0.6f, 0.4f, false, ImmersionCueKind.None);
            Assert.That(first.Kind, Is.EqualTo(ImmersionCueKind.PredatorShadow));

            ImmersionCueResult second = ImmersionCuePolicy.SelectCue(
                0.3f, 0.5f, 0.8f, 0.8f, 0.6f, 0.4f, false, ImmersionCueKind.PredatorShadow);
            Assert.That(second.Kind, Is.Not.EqualTo(ImmersionCueKind.PredatorShadow));
            Assert.That(second.HasCue, Is.True);
        }
    }
}
