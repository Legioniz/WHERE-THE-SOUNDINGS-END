using NUnit.Framework;
using WhereTheSoundingsEnd.Economy;

namespace WhereTheSoundingsEnd.Tests
{
    public sealed class CatchFreshnessTests
    {
        [Test]
        public void CalculateSpoilageRatePerMinute_BaseCalmDay_MatchesBaseRate()
        {
            float rate = CatchFreshnessAndIcePolicy.CalculateSpoilageRatePerMinute(
                hasIcePack: false,
                hasKelpPacking: false,
                ambientStormIntensity01: 0f,
                isNight: false);

            Assert.AreEqual(CatchFreshnessAndIcePolicy.BaseSpoilageRatePerMinute, rate, 0.0001f);
        }

        [Test]
        public void CalculateSpoilageRatePerMinute_IcePack_CutsSpoilageBySeventyPercent()
        {
            float baseRate = CatchFreshnessAndIcePolicy.CalculateSpoilageRatePerMinute(false, false, 0f, false);
            float icedRate = CatchFreshnessAndIcePolicy.CalculateSpoilageRatePerMinute(true, false, 0f, false);

            Assert.AreEqual(baseRate * 0.30f, icedRate, 0.0001f);
        }

        [Test]
        public void CalculateSpoilageRatePerMinute_KelpPacking_CutsSpoilageByThirtyPercent()
        {
            float baseRate = CatchFreshnessAndIcePolicy.CalculateSpoilageRatePerMinute(false, false, 0f, false);
            float kelpRate = CatchFreshnessAndIcePolicy.CalculateSpoilageRatePerMinute(false, true, 0f, false);

            Assert.AreEqual(baseRate * 0.70f, kelpRate, 0.0001f);
        }

        [Test]
        public void CalculateSpoilageRatePerMinute_Night_IsCoolerThanDay()
        {
            float dayRate = CatchFreshnessAndIcePolicy.CalculateSpoilageRatePerMinute(false, false, 0f, false);
            float nightRate = CatchFreshnessAndIcePolicy.CalculateSpoilageRatePerMinute(false, false, 0f, true);

            Assert.Less(nightRate, dayRate);
            Assert.AreEqual(dayRate * CatchFreshnessAndIcePolicy.NightSpoilageFactor, nightRate, 0.0001f);
        }

        [Test]
        public void CalculateSpoilageRatePerMinute_CombinedBonusesAndStorm_MultiplyCleanly()
        {
            float rate = CatchFreshnessAndIcePolicy.CalculateSpoilageRatePerMinute(
                hasIcePack: true,
                hasKelpPacking: true,
                ambientStormIntensity01: 1f,
                isNight: true);

            float expected = CatchFreshnessAndIcePolicy.BaseSpoilageRatePerMinute
                             * CatchFreshnessAndIcePolicy.IcePackSpoilageFactor
                             * CatchFreshnessAndIcePolicy.KelpPackingSpoilageFactor
                             * CatchFreshnessAndIcePolicy.NightSpoilageFactor
                             * (1f + CatchFreshnessAndIcePolicy.StormSpoilageBonusMax);

            Assert.AreEqual(expected, rate, 0.0001f);
        }

        [TestCase(float.NaN)]
        [TestCase(float.NegativeInfinity)]
        [TestCase(-2f)]
        public void CalculateSpoilageRatePerMinute_InvalidOrNegativeStorm_ClampsToZero(float storm)
        {
            float clamped = CatchFreshnessAndIcePolicy.CalculateSpoilageRatePerMinute(false, false, storm, false);
            float zero = CatchFreshnessAndIcePolicy.CalculateSpoilageRatePerMinute(false, false, 0f, false);

            Assert.AreEqual(zero, clamped, 0.0001f);
        }

        [TestCase(float.PositiveInfinity)]
        [TestCase(5f)]
        public void CalculateSpoilageRatePerMinute_OverRangeStorm_ClampsToOne(float storm)
        {
            float clamped = CatchFreshnessAndIcePolicy.CalculateSpoilageRatePerMinute(false, false, storm, false);
            float one = CatchFreshnessAndIcePolicy.CalculateSpoilageRatePerMinute(false, false, 1f, false);

            Assert.AreEqual(one, clamped, 0.0001f);
        }

        [Test]
        public void AdvanceFreshness_NormalDecay_SubtractsCorrectAmount()
        {
            float result = CatchFreshnessAndIcePolicy.AdvanceFreshness(1f, 10f, 0.02f);
            Assert.AreEqual(0.80f, result, 0.0001f);
        }

        [Test]
        public void AdvanceFreshness_ClampsToZeroAndOne()
        {
            Assert.AreEqual(0f, CatchFreshnessAndIcePolicy.AdvanceFreshness(0.1f, 50f, 0.05f), 0.0001f);
            Assert.AreEqual(1f, CatchFreshnessAndIcePolicy.AdvanceFreshness(1.5f, 0f, 0.01f), 0.0001f);
            Assert.AreEqual(0f, CatchFreshnessAndIcePolicy.AdvanceFreshness(-0.5f, 1f, 0.01f), 0.0001f);
        }

        [TestCase(float.NaN, 5f, 0.01f, 0f)]
        [TestCase(0.8f, float.NaN, 0.01f, 0.8f)]
        [TestCase(0.8f, -5f, 0.01f, 0.8f)]
        [TestCase(0.8f, 5f, float.NaN, 0.8f)]
        [TestCase(0.8f, 5f, -0.02f, 0.8f)]
        [TestCase(0.8f, float.PositiveInfinity, 0.01f, 0.8f)]
        public void AdvanceFreshness_InvalidInputs_RemainSafeAndBounded(
            float current, float deltaMinutes, float rate, float expected)
        {
            float result = CatchFreshnessAndIcePolicy.AdvanceFreshness(current, deltaMinutes, rate);
            Assert.AreEqual(expected, result, 0.0001f);
        }

        [TestCase(1.00f, CatchFreshnessGrade.Prime)]
        [TestCase(0.80f, CatchFreshnessGrade.Prime)]
        [TestCase(0.7999f, CatchFreshnessGrade.Fresh)]
        [TestCase(0.50f, CatchFreshnessGrade.Fresh)]
        [TestCase(0.4999f, CatchFreshnessGrade.Soft)]
        [TestCase(0.20f, CatchFreshnessGrade.Soft)]
        [TestCase(0.1999f, CatchFreshnessGrade.Spoiled)]
        [TestCase(0.00f, CatchFreshnessGrade.Spoiled)]
        [TestCase(-0.25f, CatchFreshnessGrade.Spoiled)]
        [TestCase(float.NaN, CatchFreshnessGrade.Spoiled)]
        [TestCase(1.25f, CatchFreshnessGrade.Prime)]
        public void GetGrade_ReturnsExpectedGradeForBoundariesAndInvalidValues(
            float freshness, CatchFreshnessGrade expected)
        {
            Assert.AreEqual(expected, CatchFreshnessAndIcePolicy.GetGrade(freshness));
        }

        [TestCase(CatchFreshnessGrade.Prime, 1.15f)]
        [TestCase(CatchFreshnessGrade.Fresh, 1.00f)]
        [TestCase(CatchFreshnessGrade.Soft, 0.70f)]
        [TestCase(CatchFreshnessGrade.Spoiled, 0.25f)]
        public void GetPayoutMultiplier_ReturnsExpectedMultiplier(
            CatchFreshnessGrade grade, float expected)
        {
            Assert.AreEqual(expected, CatchFreshnessAndIcePolicy.GetPayoutMultiplier(grade), 0.0001f);
        }

        [TestCase(0.92f, "PRIME (92%)")]
        [TestCase(0.65f, "FRESH (65%)")]
        [TestCase(0.33f, "SOFT (33%)")]
        [TestCase(0.05f, "SPOILED (5%)")]
        [TestCase(float.NaN, "SPOILED (0%)")]
        [TestCase(1.40f, "PRIME (100%)")]
        [TestCase(-0.30f, "SPOILED (0%)")]
        public void FormatFreshnessStatus_FormatsGradeAndRoundedPercentage(
            float freshness, string expected)
        {
            Assert.AreEqual(expected, CatchFreshnessAndIcePolicy.FormatFreshnessStatus(freshness));
        }
    }
}
