using NUnit.Framework;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class PhantomRadioTests
    {
        [Test]
        public void EvaluateSignalState_ReturnsOffWhenUnpowered()
        {
            Assert.That(
                PhantomRadioAndReturnPolicy.EvaluateSignalState(false, 0f, 0f, false, 0f),
                Is.EqualTo(RadioChannelState.Off));
            Assert.That(
                PhantomRadioAndReturnPolicy.EvaluateSignalState(false, 1f, 1f, true, 1f),
                Is.EqualTo(RadioChannelState.Off));
        }

        [Test]
        public void EvaluateSignalState_EscalatesWithPressureNightAndRegionDread()
        {
            Assert.That(
                PhantomRadioAndReturnPolicy.EvaluateSignalState(true, 0f, 0f, false, 0f),
                Is.EqualTo(RadioChannelState.Clear));

            Assert.That(
                PhantomRadioAndReturnPolicy.EvaluateSignalState(true, 0.25f, 0.25f, false, 0.1f),
                Is.EqualTo(RadioChannelState.Static));

            Assert.That(
                PhantomRadioAndReturnPolicy.EvaluateSignalState(true, 0.45f, 0.35f, true, 0.35f),
                Is.EqualTo(RadioChannelState.EchoReturn));

            Assert.That(
                PhantomRadioAndReturnPolicy.EvaluateSignalState(true, 0.9f, 0.85f, true, 0.9f),
                Is.EqualTo(RadioChannelState.UnexplainedVoice));
        }

        [Test]
        public void EvaluateSignalState_HandlesNaNAndInfinitySafely()
        {
            Assert.That(
                PhantomRadioAndReturnPolicy.EvaluateSignalState(true, float.NaN, float.NaN, false, float.NaN),
                Is.EqualTo(RadioChannelState.Clear));

            Assert.That(
                PhantomRadioAndReturnPolicy.EvaluateSignalState(
                    true, float.PositiveInfinity, float.NegativeInfinity, false, float.PositiveInfinity),
                Is.EqualTo(RadioChannelState.Clear));
        }

        [Test]
        public void CalculateStaticIntensity_RespectsBoundsAndEscalation()
        {
            Assert.That(PhantomRadioAndReturnPolicy.CalculateStaticIntensity(RadioChannelState.Off, 1f, 1f), Is.EqualTo(0f));

            float clear = PhantomRadioAndReturnPolicy.CalculateStaticIntensity(RadioChannelState.Clear, 0f, 0f);
            float stat = PhantomRadioAndReturnPolicy.CalculateStaticIntensity(RadioChannelState.Static, 0.3f, 0.3f);
            float echo = PhantomRadioAndReturnPolicy.CalculateStaticIntensity(RadioChannelState.EchoReturn, 0.5f, 0.5f);
            float voice = PhantomRadioAndReturnPolicy.CalculateStaticIntensity(RadioChannelState.UnexplainedVoice, 0.9f, 0.9f);

            Assert.That(clear, Is.InRange(0f, 1f));
            Assert.That(stat, Is.GreaterThan(clear).And.InRange(0f, 1f));
            Assert.That(echo, Is.GreaterThan(stat).And.InRange(0f, 1f));
            Assert.That(voice, Is.GreaterThan(echo).And.InRange(0f, 1f));

            float saturated = PhantomRadioAndReturnPolicy.CalculateStaticIntensity(RadioChannelState.UnexplainedVoice, 5f, 5f);
            Assert.That(saturated, Is.EqualTo(1f).Within(0.0001f));

            float nanStatic = PhantomRadioAndReturnPolicy.CalculateStaticIntensity(RadioChannelState.Static, float.NaN, float.PositiveInfinity);
            Assert.That(float.IsNaN(nanStatic) || float.IsInfinity(nanStatic), Is.False);
            Assert.That(nanStatic, Is.InRange(0f, 1f));
        }

        [Test]
        public void SelectTransmissionLine_IsNonEmptyAndWrapsNegativeAndExtremeIndices()
        {
            RadioChannelState[] states =
            {
                RadioChannelState.Off,
                RadioChannelState.Clear,
                RadioChannelState.Static,
                RadioChannelState.EchoReturn,
                RadioChannelState.UnexplainedVoice
            };

            string[] regions = { "greyhaven", "blackrock_reach", "the_drowned_parish", "the_hollow_trench", null };
            int[] seeds = { int.MinValue, -100, -1, 0, 1, 3, 999, int.MaxValue };

            foreach (RadioChannelState state in states)
            {
                foreach (string region in regions)
                {
                    foreach (int seed in seeds)
                    {
                        string line = PhantomRadioAndReturnPolicy.SelectTransmissionLine(state, seed, region);
                        Assert.That(string.IsNullOrWhiteSpace(line), Is.False,
                            $"Expected non-empty line for state={state}, region={region}, seed={seed}");
                    }
                }
            }
        }

        [Test]
        public void CalculateSecondReturnDelaySeconds_ScalesToElevenSecondsAndClamps()
        {
            float zero = PhantomRadioAndReturnPolicy.CalculateSecondReturnDelaySeconds(0f);
            float shallow = PhantomRadioAndReturnPolicy.CalculateSecondReturnDelaySeconds(25f);
            float deep = PhantomRadioAndReturnPolicy.CalculateSecondReturnDelaySeconds(180f);
            float abyss = PhantomRadioAndReturnPolicy.CalculateSecondReturnDelaySeconds(1000f);

            Assert.That(zero, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(shallow, Is.GreaterThan(zero).And.LessThan(deep));
            Assert.That(deep, Is.GreaterThan(shallow).And.LessThanOrEqualTo(11.0f));
            Assert.That(abyss, Is.EqualTo(11.0f).Within(0.0001f));
        }

        [Test]
        public void CalculateSecondReturnDelaySeconds_HandlesInvalidInputsSafely()
        {
            Assert.That(PhantomRadioAndReturnPolicy.CalculateSecondReturnDelaySeconds(float.NaN), Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(PhantomRadioAndReturnPolicy.CalculateSecondReturnDelaySeconds(float.NegativeInfinity), Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(PhantomRadioAndReturnPolicy.CalculateSecondReturnDelaySeconds(float.PositiveInfinity), Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(PhantomRadioAndReturnPolicy.CalculateSecondReturnDelaySeconds(-45f), Is.EqualTo(0.5f).Within(0.0001f));
        }
    }
}
