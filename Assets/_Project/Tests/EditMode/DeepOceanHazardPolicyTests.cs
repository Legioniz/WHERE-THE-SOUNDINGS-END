using NUnit.Framework;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class DeepOceanHazardPolicyTests
    {
        [Test]
        public void Evaluate_ReturnsZeroOutsideRadiusOrForInvalidInputs()
        {
            Assert.That(DeepOceanHazardPolicy.Evaluate(DeepOceanPhenomenonType.HydrothermalVent, 40f, 36f).Intensity, Is.EqualTo(0f));
            Assert.That(DeepOceanHazardPolicy.Evaluate(DeepOceanPhenomenonType.BrinePool, float.NaN, 36f).Intensity, Is.EqualTo(0f));
            Assert.That(DeepOceanHazardPolicy.Evaluate(DeepOceanPhenomenonType.ColdSeep, 5f, 0f).Intensity, Is.EqualTo(0f));
        }

        [Test]
        public void Evaluate_AppliesBoundedFalloffAndWarningForHazards()
        {
            DeepOceanHazardExposure center = DeepOceanHazardPolicy.Evaluate(
                DeepOceanPhenomenonType.HydrothermalVent, 0f, 36f);
            DeepOceanHazardExposure mid = DeepOceanHazardPolicy.Evaluate(
                DeepOceanPhenomenonType.HydrothermalVent, 18f, 36f);

            Assert.That(center.Intensity, Is.EqualTo(1f).Within(0.001f));
            Assert.That(mid.Intensity, Is.GreaterThan(0f).And.LessThan(center.Intensity));
            Assert.That(center.HullWearPerSecond, Is.GreaterThan(0f));
            Assert.That(center.EngineWearPerSecond, Is.GreaterThan(0f));
            Assert.That(center.WarningText, Is.Not.Empty);
        }

        [Test]
        public void Evaluate_WhaleFallIsNonHazardousSurveyEvidence()
        {
            DeepOceanHazardExposure exposure = DeepOceanHazardPolicy.Evaluate(
                DeepOceanPhenomenonType.WhaleFall, 0f, 36f);
            Assert.That(exposure.Intensity, Is.EqualTo(0f));
            Assert.That(exposure.HullWearPerSecond, Is.EqualTo(0f));
            Assert.That(exposure.EngineWearPerSecond, Is.EqualTo(0f));
        }
    }
}
