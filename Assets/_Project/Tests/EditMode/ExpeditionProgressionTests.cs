using NUnit.Framework;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class ExpeditionProgressionTests
    {
        [Test]
        public void GetDepthRiskTierLabel_MapsThresholdBands()
        {
            Assert.That(DeepOceanSurveyMath.GetDepthRiskTierLabel(0f), Is.EqualTo("Estuary"));
            Assert.That(DeepOceanSurveyMath.GetDepthRiskTierLabel(39.9f), Is.EqualTo("Estuary"));
            Assert.That(DeepOceanSurveyMath.GetDepthRiskTierLabel(40f), Is.EqualTo("Shelf"));
            Assert.That(DeepOceanSurveyMath.GetDepthRiskTierLabel(119.9f), Is.EqualTo("Shelf"));
            Assert.That(DeepOceanSurveyMath.GetDepthRiskTierLabel(120f), Is.EqualTo("Drop-Off"));
            Assert.That(DeepOceanSurveyMath.GetDepthRiskTierLabel(259.9f), Is.EqualTo("Drop-Off"));
            Assert.That(DeepOceanSurveyMath.GetDepthRiskTierLabel(260f), Is.EqualTo("Trench"));
            Assert.That(DeepOceanSurveyMath.GetDepthRiskTierLabel(499.9f), Is.EqualTo("Trench"));
            Assert.That(DeepOceanSurveyMath.GetDepthRiskTierLabel(500f), Is.EqualTo("Abyssal Margin"));
            Assert.That(DeepOceanSurveyMath.GetDepthRiskTierLabel(1200f), Is.EqualTo("Abyssal Margin"));
        }

        [Test]
        public void GetDepthRiskTierLabel_SanitizesInvalidInputsToEstuary()
        {
            Assert.That(DeepOceanSurveyMath.GetDepthRiskTierLabel(-50f), Is.EqualTo("Estuary"));
            Assert.That(DeepOceanSurveyMath.GetDepthRiskTierLabel(float.NaN), Is.EqualTo("Estuary"));
            Assert.That(DeepOceanSurveyMath.GetDepthRiskTierLabel(float.PositiveInfinity), Is.EqualTo("Estuary"));
            Assert.That(DeepOceanSurveyMath.GetDepthRiskTierLabel(float.NegativeInfinity), Is.EqualTo("Estuary"));
        }

        [Test]
        public void CalculateDepthRewardMultiplier_IsClampedAndFiniteForEdgeCases()
        {
            Assert.That(DeepOceanSurveyMath.CalculateDepthRewardMultiplier(0f, 0f), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(DeepOceanSurveyMath.CalculateDepthRewardMultiplier(600f, 1f), Is.EqualTo(3.5f).Within(0.0001f));
            Assert.That(DeepOceanSurveyMath.CalculateDepthRewardMultiplier(5000f, 10f), Is.EqualTo(3.5f).Within(0.0001f));

            Assert.That(DeepOceanSurveyMath.CalculateDepthRewardMultiplier(-100f, -2f), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(DeepOceanSurveyMath.CalculateDepthRewardMultiplier(float.NaN, float.NaN), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(DeepOceanSurveyMath.CalculateDepthRewardMultiplier(float.PositiveInfinity, float.PositiveInfinity), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(DeepOceanSurveyMath.CalculateDepthRewardMultiplier(float.NegativeInfinity, float.NegativeInfinity), Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void CalculateDepthRewardMultiplier_IncreasesMonotonicallyWithDepthAndHazard()
        {
            float[] depths = { 0f, 40f, 120f, 260f, 500f, 600f };
            float[] severities = { 0f, 0.25f, 0.5f, 0.75f, 1f };

            for (int h = 0; h < severities.Length; h++)
            {
                float previous = DeepOceanSurveyMath.CalculateDepthRewardMultiplier(depths[0], severities[h]);
                for (int d = 1; d < depths.Length; d++)
                {
                    float current = DeepOceanSurveyMath.CalculateDepthRewardMultiplier(depths[d], severities[h]);
                    Assert.That(current, Is.GreaterThan(previous));
                    previous = current;
                }
            }

            for (int d = 0; d < depths.Length; d++)
            {
                float previous = DeepOceanSurveyMath.CalculateDepthRewardMultiplier(depths[d], severities[0]);
                for (int h = 1; h < severities.Length; h++)
                {
                    float current = DeepOceanSurveyMath.CalculateDepthRewardMultiplier(depths[d], severities[h]);
                    Assert.That(current, Is.GreaterThan(previous));
                    previous = current;
                }
            }
        }

        [Test]
        public void FormatHazardWarning_EscalatesAndSanitizesInputs()
        {
            string clear = DeepOceanHazardPolicy.FormatHazardWarning(0f);
            string minor = DeepOceanHazardPolicy.FormatHazardWarning(0.15f);
            string elevated = DeepOceanHazardPolicy.FormatHazardWarning(0.50f);
            string severe = DeepOceanHazardPolicy.FormatHazardWarning(0.75f);
            string critical = DeepOceanHazardPolicy.FormatHazardWarning(0.95f);

            Assert.That(clear, Is.Not.Empty);
            Assert.That(minor, Is.Not.EqualTo(clear));
            Assert.That(elevated, Is.Not.EqualTo(minor));
            Assert.That(severe, Is.Not.EqualTo(elevated));
            Assert.That(critical, Is.Not.EqualTo(severe));

            Assert.That(DeepOceanHazardPolicy.FormatHazardWarning(-1f), Is.EqualTo(clear));
            Assert.That(DeepOceanHazardPolicy.FormatHazardWarning(float.NaN), Is.EqualTo(clear));
            Assert.That(DeepOceanHazardPolicy.FormatHazardWarning(float.PositiveInfinity), Is.EqualTo(clear));
            Assert.That(DeepOceanHazardPolicy.FormatHazardWarning(float.NegativeInfinity), Is.EqualTo(clear));
            Assert.That(DeepOceanHazardPolicy.FormatHazardWarning(5f), Is.EqualTo(critical));
        }

        [Test]
        public void DeepOceanHazardExposure_SanitizesNonFiniteAndNegativeValues()
        {
            DeepOceanHazardExposure exposure = new DeepOceanHazardExposure(
                float.NaN,
                float.PositiveInfinity,
                -5f,
                float.NegativeInfinity,
                null);

            Assert.That(exposure.Intensity, Is.EqualTo(0f));
            Assert.That(exposure.HullWearPerSecond, Is.EqualTo(0f));
            Assert.That(exposure.EngineWearPerSecond, Is.EqualTo(0f));
            Assert.That(exposure.PanicPerSecond, Is.EqualTo(0f));
            Assert.That(exposure.WarningText, Is.EqualTo(string.Empty));
        }

        [Test]
        public void DeepOceanSurveyMath_SanitizesNonFiniteHoursAndDepths()
        {
            Assert.That(DeepOceanSurveyMath.NormalizeHour(float.NaN), Is.EqualTo(0f));
            Assert.That(DeepOceanSurveyMath.NormalizeHour(float.PositiveInfinity), Is.EqualTo(0f));
            Assert.That(DeepOceanSurveyMath.NormalizeHour(float.NegativeInfinity), Is.EqualTo(0f));
            Assert.That(DeepOceanSurveyMath.GetNightWeight(float.NaN), Is.EqualTo(1f).Within(0.0001f));

            Assert.That(DeepOceanSurveyMath.GetScatteringLayerDepth(float.NaN, float.NaN, -10f), Is.EqualTo(0f));
            Assert.That(DeepOceanSurveyMath.IsDistinctMidwaterReturn(10f, float.PositiveInfinity, 5f), Is.False);
            Assert.That(DeepOceanSurveyMath.IsIndependentLayerObservation("r", "r", float.NaN, 10f, 1.0, 10.0, 5f), Is.False);
            Assert.That(DeepOceanSurveyMath.IsIndependentLayerObservation("r", "r", 0f, 10f, 1.0, 10.0, -5f), Is.False);
            Assert.That(DeepOceanSurveyMath.IsIndependentLayerObservation("r", "r", 0f, 10f, 1.0, double.NaN, 5f), Is.False);
        }
    }
}
