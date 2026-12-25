using NUnit.Framework;
using UnityEngine;
using WhereTheSoundingsEnd.Boat;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests
{
    public sealed class VesselGameplayFeelTests
    {
        [Test]
        public void HydrodynamicsMath_GuardsAgainstNonFiniteAndOverflowInputs()
        {
            Assert.AreEqual(0f, BoatHydrodynamicsMath.ClampSubmersionDepth(float.NaN, 1f));
            Assert.AreEqual(0f, BoatHydrodynamicsMath.ClampSubmersionDepth(float.PositiveInfinity, 1f));
            Assert.AreEqual(0f, BoatHydrodynamicsMath.ClampSubmersionDepth(0.5f, float.NaN));
            Assert.AreEqual(0f, BoatHydrodynamicsMath.ClampSubmersionDepth(0.5f, float.NegativeInfinity));

            Assert.AreEqual(0f, BoatHydrodynamicsMath.CalculateBuoyancyForce(float.NaN, 0f, 1000f, 100f, 1200f));
            Assert.AreEqual(0f, BoatHydrodynamicsMath.CalculateBuoyancyForce(0.2f, float.PositiveInfinity, 1000f, 100f, 1200f));
            Assert.AreEqual(0f, BoatHydrodynamicsMath.CalculateBuoyancyForce(0.2f, 0f, float.MaxValue, 0f, float.MaxValue));
            Assert.IsFalse(BoatHydrodynamicsMath.IsFinite(new Vector3(0f, float.NaN, 0f)));
            Assert.IsTrue(BoatHydrodynamicsMath.IsFinite(new Vector3(1f, 2f, 3f)));
        }

        [Test]
        public void LoadBandLabel_CoversAllBandsAndInvalidValues()
        {
            Assert.AreEqual("Trim & Light", BoatLoadAndCountermeasurePolicy.GetLoadBandLabel(float.NaN));
            Assert.AreEqual("Trim & Light", BoatLoadAndCountermeasurePolicy.GetLoadBandLabel(float.PositiveInfinity));
            Assert.AreEqual("Trim & Light", BoatLoadAndCountermeasurePolicy.GetLoadBandLabel(-0.25f));
            Assert.AreEqual("Trim & Light", BoatLoadAndCountermeasurePolicy.GetLoadBandLabel(0.0f));
            Assert.AreEqual("Trim & Light", BoatLoadAndCountermeasurePolicy.GetLoadBandLabel(0.24f));
            Assert.AreEqual("Working Load", BoatLoadAndCountermeasurePolicy.GetLoadBandLabel(0.25f));
            Assert.AreEqual("Working Load", BoatLoadAndCountermeasurePolicy.GetLoadBandLabel(0.59f));
            Assert.AreEqual("Heavy Hold", BoatLoadAndCountermeasurePolicy.GetLoadBandLabel(0.60f));
            Assert.AreEqual("Heavy Hold", BoatLoadAndCountermeasurePolicy.GetLoadBandLabel(0.89f));
            Assert.AreEqual("Overloaded", BoatLoadAndCountermeasurePolicy.GetLoadBandLabel(0.90f));
            Assert.AreEqual("Overloaded", BoatLoadAndCountermeasurePolicy.GetLoadBandLabel(1.40f));
        }

        [Test]
        public void CountermeasureEffectiveness_IsFiniteBoundedAndMonotonic()
        {
            float calmIntact = BoatLoadAndCountermeasurePolicy.CalculateCountermeasureEffectiveness(0f, 1f);
            float roughIntact = BoatLoadAndCountermeasurePolicy.CalculateCountermeasureEffectiveness(1f, 1f);
            float calmDamaged = BoatLoadAndCountermeasurePolicy.CalculateCountermeasureEffectiveness(0f, 0.25f);
            float roughWrecked = BoatLoadAndCountermeasurePolicy.CalculateCountermeasureEffectiveness(1f, 0f);

            Assert.That(calmIntact, Is.InRange(0f, 1f));
            Assert.That(roughWrecked, Is.InRange(0f, 1f));
            Assert.That(calmIntact, Is.GreaterThan(roughIntact));
            Assert.That(calmIntact, Is.GreaterThan(calmDamaged));
            Assert.That(roughIntact, Is.GreaterThan(roughWrecked));

            float fromNaN = BoatLoadAndCountermeasurePolicy.CalculateCountermeasureEffectiveness(float.NaN, float.NaN);
            float fromInf = BoatLoadAndCountermeasurePolicy.CalculateCountermeasureEffectiveness(float.PositiveInfinity, float.NegativeInfinity);
            Assert.IsFalse(float.IsNaN(fromNaN) || float.IsInfinity(fromNaN));
            Assert.IsFalse(float.IsNaN(fromInf) || float.IsInfinity(fromInf));
            Assert.That(fromNaN, Is.InRange(0f, 1f));
            Assert.That(fromInf, Is.InRange(0f, 1f));
        }

        [Test]
        public void FormatBoatHandlingSummary_ProducesConciseDiegeticOutputAndHandlesInvalidInputs()
        {
            string working = BoatLoadAndCountermeasurePolicy.FormatBoatHandlingSummary(0.5f, 0.9f, 0.89f);
            Assert.AreEqual("Working Load | SPD 90% | HELM 89%", working);

            string overloaded = BoatLoadAndCountermeasurePolicy.FormatBoatHandlingSummary(1.2f, 1.5f, -0.2f);
            Assert.AreEqual("Overloaded | SPD 100% | HELM 0%", overloaded);

            string invalid = BoatLoadAndCountermeasurePolicy.FormatBoatHandlingSummary(float.NaN, float.PositiveInfinity, float.NaN);
            Assert.AreEqual("Trim & Light | SPD 0% | HELM 0%", invalid);
            Assert.That(invalid, Does.Not.Contain("NaN"));
            Assert.That(invalid, Does.Not.Contain("Infinity"));
        }

        [Test]
        public void LoadModifiers_AreMonotonicAndSafeOnBadReference()
        {
            BoatLoadModifiers empty = BoatLoadAndCountermeasurePolicy.CalculateLoadModifiers(0, 16);
            BoatLoadModifiers half = BoatLoadAndCountermeasurePolicy.CalculateLoadModifiers(8, 16);
            BoatLoadModifiers full = BoatLoadAndCountermeasurePolicy.CalculateLoadModifiers(16, 16);
            BoatLoadModifiers badRef = BoatLoadAndCountermeasurePolicy.CalculateLoadModifiers(-3, 0);

            Assert.That(empty.MaxSpeedMultiplier, Is.GreaterThan(half.MaxSpeedMultiplier));
            Assert.That(half.MaxSpeedMultiplier, Is.GreaterThan(full.MaxSpeedMultiplier));
            Assert.That(empty.TurnAuthorityMultiplier, Is.GreaterThan(full.TurnAuthorityMultiplier));
            Assert.That(full.AddedDraftMeters, Is.GreaterThan(empty.AddedDraftMeters));
            Assert.AreEqual(1.0f, badRef.MaxSpeedMultiplier, 0.001f);
        }

        [Test]
        public void CrosswindAcceleration_GuardsNonFiniteInputsAndAnchorReducesDrift()
        {
            Assert.AreEqual(Vector3.zero, BoatLoadAndCountermeasurePolicy.CalculateCrosswindAcceleration(
                new Vector3(float.NaN, 0f, 1f), 1f, 1f, HelmCountermeasureMode.Normal));
            Assert.AreEqual(Vector3.zero, BoatLoadAndCountermeasurePolicy.CalculateCrosswindAcceleration(
                Vector3.zero, 1f, 1f, HelmCountermeasureMode.Normal));

            Vector3 normal = BoatLoadAndCountermeasurePolicy.CalculateCrosswindAcceleration(
                new Vector3(1f, 0f, 0f), 1f, 0.5f, HelmCountermeasureMode.Normal);
            Vector3 anchored = BoatLoadAndCountermeasurePolicy.CalculateCrosswindAcceleration(
                new Vector3(1f, 0f, 0f), 1f, 0.5f, HelmCountermeasureMode.AnchorHeaveTo);

            Assert.That(normal.magnitude, Is.GreaterThan(anchored.magnitude));
            Assert.AreEqual(normal.magnitude * 0.2f, anchored.magnitude, 0.001f);
        }

        [Test]
        public void VesselImpactMath_GuardsNonFiniteAndClampsOverflowDamage()
        {
            Assert.AreEqual(0f, VesselImpactMath.CalculateNormalImpactSpeed(new Vector3(float.NaN, 0f, 0f), Vector3.forward));
            Assert.AreEqual(0f, VesselImpactMath.CalculateNormalImpactSpeed(Vector3.forward, Vector3.zero));
            Assert.AreEqual(0f, VesselImpactMath.CalculateHullDamage(float.NaN, 4.2f, 2.2f));
            Assert.AreEqual(0f, VesselImpactMath.CalculateHullDamage(float.PositiveInfinity, 4.2f, 2.2f));
            Assert.AreEqual(0f, VesselImpactMath.CalculateEngineDamage(float.NaN, 0.18f));

            float overflowDamage = VesselImpactMath.CalculateHullDamage(float.MaxValue, 4.2f, float.MaxValue, 2f, 28f);
            Assert.AreEqual(28f, overflowDamage, 0.001f);

            float light = VesselImpactMath.CalculateHullDamage(6f, 4.2f, 2.2f, 2f, 28f);
            float heavy = VesselImpactMath.CalculateHullDamage(12f, 4.2f, 2.2f, 2f, 28f);
            Assert.That(heavy, Is.GreaterThan(light));
        }
    }
}
