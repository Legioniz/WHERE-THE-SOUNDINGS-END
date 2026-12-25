using NUnit.Framework;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class FoghornAndBeaconTests
    {
        [Test]
        public void CalculateEchoDelaySeconds_ComputesRoundTripAndClampsToRange()
        {
            float delay = FoghornAndBeaconPolicy.CalculateEchoDelaySeconds(343f);
            Assert.That(delay, Is.EqualTo(2.0f).Within(0.001f));

            float customSpeed = FoghornAndBeaconPolicy.CalculateEchoDelaySeconds(300f, 300f);
            Assert.That(customSpeed, Is.EqualTo(2.0f).Within(0.001f));

            Assert.That(FoghornAndBeaconPolicy.CalculateEchoDelaySeconds(0f), Is.EqualTo(0.15f).Within(0.0001f));
            Assert.That(FoghornAndBeaconPolicy.CalculateEchoDelaySeconds(5f), Is.EqualTo(0.15f).Within(0.0001f));
            Assert.That(FoghornAndBeaconPolicy.CalculateEchoDelaySeconds(5000f), Is.EqualTo(8.0f).Within(0.0001f));
        }

        [Test]
        public void CalculateEchoDelaySeconds_HandlesInvalidInputsSafely()
        {
            Assert.That(FoghornAndBeaconPolicy.CalculateEchoDelaySeconds(float.NaN), Is.EqualTo(0.15f).Within(0.0001f));
            Assert.That(FoghornAndBeaconPolicy.CalculateEchoDelaySeconds(float.NegativeInfinity), Is.EqualTo(0.15f).Within(0.0001f));
            Assert.That(FoghornAndBeaconPolicy.CalculateEchoDelaySeconds(float.PositiveInfinity), Is.EqualTo(0.15f).Within(0.0001f));
            Assert.That(FoghornAndBeaconPolicy.CalculateEchoDelaySeconds(-120f), Is.EqualTo(0.15f).Within(0.0001f));

            float fallbackSpeed = FoghornAndBeaconPolicy.CalculateEchoDelaySeconds(343f, float.NaN);
            Assert.That(fallbackSpeed, Is.EqualTo(2.0f).Within(0.001f));

            float zeroSpeed = FoghornAndBeaconPolicy.CalculateEchoDelaySeconds(343f, 0f);
            Assert.That(zeroSpeed, Is.EqualTo(2.0f).Within(0.001f));
        }

        [Test]
        public void CalculateEchoIntensity_AttenuatesWithDistanceAndFog()
        {
            float nearClear = FoghornAndBeaconPolicy.CalculateEchoIntensity(0f, 0f);
            float midClear = FoghornAndBeaconPolicy.CalculateEchoIntensity(420f, 0f);
            float farClear = FoghornAndBeaconPolicy.CalculateEchoIntensity(1200f, 0f);
            float midFoggy = FoghornAndBeaconPolicy.CalculateEchoIntensity(420f, 1f);

            Assert.That(nearClear, Is.EqualTo(1.0f).Within(0.001f));
            Assert.That(midClear, Is.GreaterThan(farClear).And.LessThan(nearClear));
            Assert.That(midFoggy, Is.GreaterThan(0f).And.LessThan(midClear));
        }

        [Test]
        public void CalculateEchoIntensity_HandlesInvalidInputsSafely()
        {
            Assert.That(FoghornAndBeaconPolicy.CalculateEchoIntensity(float.NaN, 0.5f), Is.EqualTo(0f));
            Assert.That(FoghornAndBeaconPolicy.CalculateEchoIntensity(float.PositiveInfinity, 0.5f), Is.EqualTo(0f));
            Assert.That(FoghornAndBeaconPolicy.CalculateEchoIntensity(float.NegativeInfinity, 0.5f), Is.EqualTo(0f));

            float nanFog = FoghornAndBeaconPolicy.CalculateEchoIntensity(100f, float.NaN);
            Assert.That(float.IsNaN(nanFog) || float.IsInfinity(nanFog), Is.False);
            Assert.That(nanFog, Is.InRange(0f, 1f));
        }

        [Test]
        public void CalculatePredatorAttractionRisk_IsMonotonicAndClamped()
        {
            Assert.That(FoghornAndBeaconPolicy.CalculatePredatorAttractionRisk(0, 0.5f), Is.EqualTo(0f));
            Assert.That(FoghornAndBeaconPolicy.CalculatePredatorAttractionRisk(-3, 1.0f), Is.EqualTo(0f));

            float calm1 = FoghornAndBeaconPolicy.CalculatePredatorAttractionRisk(1, 0f);
            float calm2 = FoghornAndBeaconPolicy.CalculatePredatorAttractionRisk(2, 0f);
            float calm4 = FoghornAndBeaconPolicy.CalculatePredatorAttractionRisk(4, 0f);
            Assert.That(calm1, Is.GreaterThan(0f));
            Assert.That(calm2, Is.GreaterThan(calm1));
            Assert.That(calm4, Is.GreaterThan(calm2).And.LessThanOrEqualTo(1f));

            float rough1 = FoghornAndBeaconPolicy.CalculatePredatorAttractionRisk(1, 1f);
            Assert.That(rough1, Is.GreaterThan(calm1).And.LessThanOrEqualTo(1f));

            float saturated = FoghornAndBeaconPolicy.CalculatePredatorAttractionRisk(50, 1f);
            Assert.That(saturated, Is.EqualTo(1f).Within(0.0001f));

            float nanDisturbance = FoghornAndBeaconPolicy.CalculatePredatorAttractionRisk(2, float.NaN);
            Assert.That(nanDisturbance, Is.EqualTo(calm2).Within(0.0001f));
        }

        [Test]
        public void FormatEchoBearingNote_FormatsAllCardinalSectorsAndHandlesInvalidInputs()
        {
            Assert.That(FoghornAndBeaconPolicy.FormatEchoBearingNote(420f, 45f), Is.EqualTo("ECHO ~420m · STARBOARD"));
            Assert.That(FoghornAndBeaconPolicy.FormatEchoBearingNote(180.4f, 0f), Is.EqualTo("ECHO ~180m · DEAD AHEAD"));
            Assert.That(FoghornAndBeaconPolicy.FormatEchoBearingNote(180f, 370f), Is.EqualTo("ECHO ~180m · DEAD AHEAD"));
            Assert.That(FoghornAndBeaconPolicy.FormatEchoBearingNote(250f, -90f), Is.EqualTo("ECHO ~250m · PORT"));
            Assert.That(FoghornAndBeaconPolicy.FormatEchoBearingNote(250f, 270f), Is.EqualTo("ECHO ~250m · PORT"));
            Assert.That(FoghornAndBeaconPolicy.FormatEchoBearingNote(610f, 180f), Is.EqualTo("ECHO ~610m · ASTERN"));
            Assert.That(FoghornAndBeaconPolicy.FormatEchoBearingNote(610f, -170f), Is.EqualTo("ECHO ~610m · ASTERN"));

            Assert.That(FoghornAndBeaconPolicy.FormatEchoBearingNote(float.NaN, float.NaN), Is.EqualTo("ECHO ~0m · DEAD AHEAD"));
            Assert.That(FoghornAndBeaconPolicy.FormatEchoBearingNote(-50f, float.PositiveInfinity), Is.EqualTo("ECHO ~0m · DEAD AHEAD"));
        }
    }
}
