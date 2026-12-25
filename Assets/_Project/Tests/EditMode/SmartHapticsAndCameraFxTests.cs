using NUnit.Framework;
using WhereTheSoundingsEnd.CameraSystem;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class SmartHapticsAndCameraFxTests
    {
        [Test]
        public void EvaluateHaptics_DisabledProducesZeroAndThreatIncreasesRumble()
        {
            HapticOutput disabled = SmartHapticsAndCameraFxPolicy.EvaluateHaptics(
                0.8f, 0.9f, 1f, 1f, 1f, false, 1f);
            Assert.That(disabled.IsActive, Is.False);

            HapticOutput calm = SmartHapticsAndCameraFxPolicy.EvaluateHaptics(
                0.1f, 0.05f, 0f, 0f, 0f, true, 1f);
            HapticOutput danger = SmartHapticsAndCameraFxPolicy.EvaluateHaptics(
                0.6f, 0.5f, 0.9f, 0.8f, 0.5f, true, 1f);

            Assert.That(danger.LowFrequency, Is.GreaterThan(calm.LowFrequency));
            Assert.That(danger.HighFrequency, Is.GreaterThan(calm.HighFrequency));
        }

        [Test]
        public void EvaluateScreenEffects_RespectsReducedMotionAndEscalatesWithEncounter()
        {
            CameraScreenEffectState normal = SmartHapticsAndCameraFxPolicy.EvaluateScreenEffects(
                0.7f, 0.8f, 0.85f, 0.3f, 0.9f, true, false);
            CameraScreenEffectState reduced = SmartHapticsAndCameraFxPolicy.EvaluateScreenEffects(
                0.7f, 0.8f, 0.85f, 0.3f, 0.9f, true, true);

            Assert.That(normal.StormShakeIntensity, Is.GreaterThan(0.5f));
            Assert.That(normal.ChromaticShift, Is.GreaterThan(0.4f));
            Assert.That(reduced.StormShakeIntensity, Is.EqualTo(0f));
            Assert.That(reduced.ChromaticShift, Is.EqualTo(0f));
            Assert.That(reduced.VignetteIntensity, Is.GreaterThan(0.5f));
        }

        [Test]
        public void CalculateCreatureThreatFactor_DropsToZeroOutsideRange()
        {
            Assert.That(SmartHapticsAndCameraFxPolicy.CalculateCreatureThreatFactor(100f, 85f, 1f), Is.EqualTo(0f));
            Assert.That(SmartHapticsAndCameraFxPolicy.CalculateCreatureThreatFactor(0f, 85f, 0.8f), Is.EqualTo(0.8f).Within(0.001f));
        }
    }
}
