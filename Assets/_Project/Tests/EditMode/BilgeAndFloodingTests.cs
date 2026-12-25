using NUnit.Framework;
using WhereTheSoundingsEnd.Boat;

namespace WhereTheSoundingsEnd.Tests
{
    public sealed class BilgeAndFloodingTests
    {
        [Test]
        public void CalculateWaterIngress_IntactHullCalmSeasIsZero()
        {
            float ingress = BilgeAndFloodingPolicy.CalculateWaterIngressPerSecond(1.0f, 0.0f);
            Assert.AreEqual(0f, ingress, 0.00001f);
        }

        [Test]
        public void CalculateWaterIngress_IntactHullStormIsNegligibleSpray()
        {
            float ingress = BilgeAndFloodingPolicy.CalculateWaterIngressPerSecond(1.0f, 1.0f);
            Assert.That(ingress, Is.GreaterThan(0f));
            Assert.That(ingress, Is.LessThan(0.01f));
        }

        [Test]
        public void CalculateWaterIngress_DamagedHullLeaksProgressivelyFasterInStorm()
        {
            float calmLightDamage = BilgeAndFloodingPolicy.CalculateWaterIngressPerSecond(0.55f, 0.0f);
            float calmHeavyDamage = BilgeAndFloodingPolicy.CalculateWaterIngressPerSecond(0.20f, 0.0f);
            float stormHeavyDamage = BilgeAndFloodingPolicy.CalculateWaterIngressPerSecond(0.20f, 1.0f);
            float stormCritical = BilgeAndFloodingPolicy.CalculateWaterIngressPerSecond(0.0f, 1.0f);

            Assert.That(calmLightDamage, Is.GreaterThan(0f));
            Assert.That(calmHeavyDamage, Is.GreaterThan(calmLightDamage));
            Assert.That(stormHeavyDamage, Is.GreaterThan(calmHeavyDamage));
            Assert.That(stormCritical, Is.GreaterThan(stormHeavyDamage));
        }

        [Test]
        public void AdvanceBilgeLevel_PumpDrainsAndClampsToZero()
        {
            float drained = BilgeAndFloodingPolicy.AdvanceBilgeLevel(0.5f, 2.0f, 0.02f, true);
            Assert.AreEqual(0.26f, drained, 0.0001f);

            float fullyDrained = BilgeAndFloodingPolicy.AdvanceBilgeLevel(0.1f, 5.0f, 0.0f, true);
            Assert.AreEqual(0f, fullyDrained, 0.0001f);
        }

        [Test]
        public void AdvanceBilgeLevel_OverwhelmingIngressStillFillsAndClampsToOne()
        {
            float rising = BilgeAndFloodingPolicy.AdvanceBilgeLevel(0.3f, 2.0f, 0.20f, true, 0.14f);
            Assert.AreEqual(0.42f, rising, 0.0001f);

            float capped = BilgeAndFloodingPolicy.AdvanceBilgeLevel(0.95f, 5.0f, 0.20f, false);
            Assert.AreEqual(1.0f, capped, 0.0001f);
        }

        [Test]
        public void CalculateSpeedPenaltyMultiplier_IsMonotonicFromOneToWaterloggedFloor()
        {
            float dry = BilgeAndFloodingPolicy.CalculateSpeedPenaltyMultiplier(0f);
            float quarter = BilgeAndFloodingPolicy.CalculateSpeedPenaltyMultiplier(0.25f);
            float half = BilgeAndFloodingPolicy.CalculateSpeedPenaltyMultiplier(0.5f);
            float threeQuarter = BilgeAndFloodingPolicy.CalculateSpeedPenaltyMultiplier(0.75f);
            float flooded = BilgeAndFloodingPolicy.CalculateSpeedPenaltyMultiplier(1.0f);

            Assert.AreEqual(1.0f, dry, 0.0001f);
            Assert.AreEqual(0.58f, flooded, 0.0001f);
            Assert.That(quarter, Is.LessThan(dry));
            Assert.That(half, Is.LessThan(quarter));
            Assert.That(threeQuarter, Is.LessThan(half));
            Assert.That(flooded, Is.LessThan(threeQuarter));
        }

        [Test]
        public void GetBilgeSeverityLabel_ReturnsExpectedBands()
        {
            Assert.AreEqual("DRY", BilgeAndFloodingPolicy.GetBilgeSeverityLabel(0.0f));
            Assert.AreEqual("DRY", BilgeAndFloodingPolicy.GetBilgeSeverityLabel(0.04f));
            Assert.AreEqual("DAMP", BilgeAndFloodingPolicy.GetBilgeSeverityLabel(0.15f));
            Assert.AreEqual("TAKING WATER", BilgeAndFloodingPolicy.GetBilgeSeverityLabel(0.35f));
            Assert.AreEqual("TAKING WATER", BilgeAndFloodingPolicy.GetBilgeSeverityLabel(0.69f));
            Assert.AreEqual("CRITICAL FLOOD", BilgeAndFloodingPolicy.GetBilgeSeverityLabel(0.70f));
            Assert.AreEqual("CRITICAL FLOOD", BilgeAndFloodingPolicy.GetBilgeSeverityLabel(1.0f));
        }

        [Test]
        public void ShouldShowBilgeWarning_MatchesThreshold()
        {
            Assert.IsFalse(BilgeAndFloodingPolicy.ShouldShowBilgeWarning(0.0f));
            Assert.IsFalse(BilgeAndFloodingPolicy.ShouldShowBilgeWarning(0.349f));
            Assert.IsTrue(BilgeAndFloodingPolicy.ShouldShowBilgeWarning(0.35f));
            Assert.IsTrue(BilgeAndFloodingPolicy.ShouldShowBilgeWarning(0.95f));
        }

        [Test]
        public void Policy_HandlesNaNAndInfinitySafely()
        {
            Assert.AreEqual(0f, BilgeAndFloodingPolicy.CalculateWaterIngressPerSecond(float.NaN, float.NaN), 0.0001f);
            Assert.AreEqual(0f, BilgeAndFloodingPolicy.CalculateWaterIngressPerSecond(float.PositiveInfinity, float.NegativeInfinity), 0.0001f);

            Assert.AreEqual(0f, BilgeAndFloodingPolicy.AdvanceBilgeLevel(float.NaN, 1f, 0.1f, true), 0.0001f);
            Assert.AreEqual(0.4f, BilgeAndFloodingPolicy.AdvanceBilgeLevel(0.4f, float.NaN, 0.1f, false), 0.0001f);
            Assert.AreEqual(0.4f, BilgeAndFloodingPolicy.AdvanceBilgeLevel(0.4f, -2f, 0.5f, false), 0.0001f);
            Assert.AreEqual(0.4f, BilgeAndFloodingPolicy.AdvanceBilgeLevel(0.4f, 1f, float.PositiveInfinity, true, float.NaN), 0.0001f);

            Assert.AreEqual(1.0f, BilgeAndFloodingPolicy.CalculateSpeedPenaltyMultiplier(float.NaN), 0.0001f);
            Assert.AreEqual(1.0f, BilgeAndFloodingPolicy.CalculateSpeedPenaltyMultiplier(float.NegativeInfinity), 0.0001f);
            Assert.AreEqual("DRY", BilgeAndFloodingPolicy.GetBilgeSeverityLabel(float.NaN));
            Assert.IsFalse(BilgeAndFloodingPolicy.ShouldShowBilgeWarning(float.NaN));
            Assert.IsFalse(BilgeAndFloodingPolicy.ShouldShowBilgeWarning(float.PositiveInfinity));
        }
    }
}
