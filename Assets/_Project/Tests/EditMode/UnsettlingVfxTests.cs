using NUnit.Framework;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class UnsettlingVfxTests
    {
        [Test]
        public void EvaluateState_EscalatesSmoothlyFromCalmToAbyssal()
        {
            UnsettlingVfxFrameState calm = UnsettlingVfxPolicy.EvaluateState(
                0f, 0f, 0f, 0f, 0f, 0f, 1f, false, false);
            UnsettlingVfxFrameState minor = UnsettlingVfxPolicy.EvaluateState(
                0.2f, 0.2f, 0.1f, 0.1f, 0f, 0f, 2f, false, false);
            UnsettlingVfxFrameState major = UnsettlingVfxPolicy.EvaluateState(
                0.8f, 0.8f, 0.7f, 0.7f, 0.6f, -6f, 3f, true, false);

            Assert.That(calm.Tier, Is.EqualTo(UnsettlingVfxTier.None));
            Assert.That(minor.Tier, Is.EqualTo(UnsettlingVfxTier.Minor));
            Assert.That(major.Tier, Is.EqualTo(UnsettlingVfxTier.Major).Or.EqualTo(UnsettlingVfxTier.Abyssal));
            Assert.That(major.VignetteAlpha, Is.GreaterThan(minor.VignetteAlpha));
            Assert.That(major.EdgeFrostAlpha, Is.GreaterThan(minor.EdgeFrostAlpha));
        }

        [Test]
        public void ReducedMotion_SuppressesLightningFlickerAndChromaticSplit()
        {
            UnsettlingVfxFrameState state = UnsettlingVfxPolicy.EvaluateState(
                1f, 1f, 1f, 1f, 0.9f, -7.5f, 10f, true, true);

            Assert.That(state.LightningFlashAlpha, Is.EqualTo(0f));
            Assert.That(state.LanternFlickerMultiplier, Is.EqualTo(1f));
            Assert.That(state.ChromaticSplitNormalized, Is.EqualTo(0f));
        }

        [Test]
        public void EvaluateState_HandlesNaNAndInfinitySafely()
        {
            UnsettlingVfxFrameState state = UnsettlingVfxPolicy.EvaluateState(
                float.NaN, float.PositiveInfinity, float.NegativeInfinity, float.NaN,
                float.NaN, float.NaN, float.NaN, true, false);

            Assert.That(float.IsNaN(state.CombinedScore01), Is.False);
            Assert.That(float.IsNaN(state.VignetteAlpha), Is.False);
            Assert.That(float.IsNaN(state.EdgeFrostAlpha), Is.False);
            Assert.That(float.IsNaN(state.LanternFlickerMultiplier), Is.False);
            Assert.That(state.CombinedScore01, Is.InRange(0f, 1f));
        }

        [Test]
        public void SelectAtmosphereWhisper_HandlesNegativeAndLargeSeeds()
        {
            Assert.That(UnsettlingVfxPolicy.SelectAtmosphereWhisper(-99, UnsettlingVfxTier.Minor), Is.Not.Empty);
            Assert.That(UnsettlingVfxPolicy.SelectAtmosphereWhisper(int.MinValue, UnsettlingVfxTier.Moderate), Is.Not.Empty);
            Assert.That(UnsettlingVfxPolicy.SelectAtmosphereWhisper(int.MaxValue, UnsettlingVfxTier.Major), Is.Not.Empty);
            Assert.That(UnsettlingVfxPolicy.GetTierLabel(UnsettlingVfxTier.Abyssal), Is.EqualTo("Abyssal"));
        }
    }
}
