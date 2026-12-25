using NUnit.Framework;
using UnityEngine;
using WhereTheSoundingsEnd.Economy;
using WhereTheSoundingsEnd.Inventory;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests
{
    public sealed class EconomyBalanceEnhancementTests
    {
        [Test]
        public void EconomyPolicy_OverflowAndInvalidInputsFailSafely()
        {
            Assert.That(EconomyPolicy.CalculateSaleLineCents(
                decimal.MaxValue, 10m, 1.5m, 1.2m, 1.0m, 1.35m, 1.15m, true),
                Is.EqualTo(long.MaxValue));
            Assert.That(EconomyPolicy.CalculateSaleLineCents(
                5m, -2m, 1m, 1m, 1m, 1m, 1m, true), Is.EqualTo(0L));
            Assert.That(EconomyPolicy.CalculateSaleLineCents(
                5m, 2m, -1m, 1m, 1m, 1m, 1m, true), Is.EqualTo(0L));

            Assert.That(EconomyPolicy.CalculateRepairCostCents(decimal.MaxValue, 2m),
                Is.EqualTo(long.MaxValue));
            Assert.That(EconomyPolicy.CalculateFuelCostCents(decimal.MaxValue, 2m),
                Is.EqualTo(long.MaxValue));
            Assert.That(EconomyPolicy.CalculateRepairCostCents(-5m, 2m), Is.EqualTo(0L));
            Assert.That(EconomyPolicy.CalculateFuelCostCents(5m, -2m), Is.EqualTo(0L));
        }

        [Test]
        public void EconomyPolicy_DemandFactorHandlesExtremeScarcityWithoutOverflow()
        {
            Assert.That(EconomyPolicy.CalculateDemandFactor(100, 10, decimal.MaxValue),
                Is.EqualTo(EconomyPolicy.MaximumDemandFactor));
            Assert.That(EconomyPolicy.CalculateDemandFactor(100, 500, decimal.MaxValue),
                Is.EqualTo(EconomyPolicy.MinimumDemandFactor));
            Assert.That(EconomyPolicy.CalculateDemandFactor(100, 100, decimal.MaxValue),
                Is.EqualTo(1.00m));
            Assert.That(EconomyPolicy.CalculateDemandFactor(0, 10, 0.5m), Is.EqualTo(1.00m));
            Assert.That(EconomyPolicy.CalculateDemandFactor(100, -1, 0.5m), Is.EqualTo(1.00m));
            Assert.That(EconomyPolicy.CalculateDemandFactor(100, 10, 0.5m, 0), Is.EqualTo(1.00m));
        }

        [Test]
        public void EconomyPolicy_ProfitabilityAndMarginHelpers()
        {
            Assert.That(EconomyPolicy.CalculateNetProfitCents(long.MinValue, 100L),
                Is.EqualTo(long.MinValue));
            Assert.That(EconomyPolicy.CalculateNetProfitCents(long.MaxValue, -100L),
                Is.EqualTo(long.MaxValue));

            Assert.That(EconomyPolicy.CalculateMarginPercent(0L, 500L), Is.EqualTo(0m));
            Assert.That(EconomyPolicy.CalculateMarginPercent(1000L, 1200L), Is.EqualTo(-20.0m));
            Assert.That(EconomyPolicy.CalculateMarginPercent(1000L, 250L), Is.EqualTo(75.0m));

            Assert.That(EconomyPolicy.IsTripProfitable(1000L, 400L, 500L), Is.True);
            Assert.That(EconomyPolicy.IsTripProfitable(900L, 400L, 500L), Is.False);
            Assert.That(EconomyPolicy.IsTripProfitable(800L, 400L, 500L), Is.False);

            StringAssert.Contains("BREAK-EVEN",
                EconomyPolicy.BuildTripProfitabilityNote(0L, 0L, 0L));
            StringAssert.Contains("BREAK-EVEN",
                EconomyPolicy.BuildTripProfitabilityNote(500L, 300L, 200L));
            StringAssert.Contains("LOSS",
                EconomyPolicy.BuildTripProfitabilityNote(400L, 300L, 250L));
            StringAssert.Contains("THIN MARGIN",
                EconomyPolicy.BuildTripProfitabilityNote(1000L, 500L, 400L));
            StringAssert.Contains("PROFITABLE",
                EconomyPolicy.BuildTripProfitabilityNote(1000L, 200L, 100L));
        }

        [Test]
        public void SeafoodMarketPolicy_BestMarketAndComparisonNote()
        {
            Assert.That(SeafoodMarketPolicy.GetBestMarketRegionId(SeafoodMarketClass.Deepwater),
                Is.EqualTo("the_hollow_trench"));
            Assert.That(SeafoodMarketPolicy.GetBestMarketName(SeafoodMarketClass.Deepwater),
                Is.EqualTo("The Hollow Trench"));
            Assert.That(SeafoodMarketPolicy.GetBestDestinationFactor(SeafoodMarketClass.Deepwater),
                Is.EqualTo(1.40m));

            Assert.That(SeafoodMarketPolicy.GetBestMarketRegionId(SeafoodMarketClass.Inshore),
                Is.EqualTo("the_drowned_parish"));
            Assert.That(SeafoodMarketPolicy.GetBestMarketRegionId(SeafoodMarketClass.Pelagic),
                Is.EqualTo("the_outer_shoals"));
            Assert.That(SeafoodMarketPolicy.GetBestMarketRegionId(SeafoodMarketClass.Reef),
                Is.EqualTo("the_shallows"));

            StringAssert.Contains("No local buyer",
                SeafoodMarketPolicy.BuildMarketComparisonNote("unknown_region", SeafoodMarketClass.Deepwater));
            StringAssert.Contains("Best price locally",
                SeafoodMarketPolicy.BuildMarketComparisonNote("the_hollow_trench", SeafoodMarketClass.Deepwater));
            StringAssert.Contains("The Hollow Trench pays +100% more",
                SeafoodMarketPolicy.BuildMarketComparisonNote("greyhaven", SeafoodMarketClass.Deepwater));
        }

        [Test]
        public void Telemetry_BuildMarginWarningReflectsTripOutcome()
        {
            GameObject owner = new GameObject("TelemetryMarginWarningTest");
            try
            {
                EconomyWalletController wallet = owner.AddComponent<EconomyWalletController>();
                owner.AddComponent<VesselFuelController>();
                ExpeditionEconomyTelemetry telemetry = owner.AddComponent<ExpeditionEconomyTelemetry>();

                Assert.That(telemetry.BuildMarginWarning(), Is.EqualTo(string.Empty));

                // Healthy trip (50% margin)
                telemetry.ObservePropulsion(1f);
                wallet.TryApplyTransaction("seed.healthy", 1000L);
                wallet.TryApplyTransaction("fuel.healthy", -500L);
                telemetry.CompleteTrip();
                Assert.That(telemetry.BuildMarginWarning(), Is.EqualTo(string.Empty));

                // Thin margin trip (10% margin)
                telemetry.ObservePropulsion(1f);
                wallet.TryApplyTransaction("sale.thin", 1000L);
                wallet.TryApplyTransaction("fuel.thin", -900L);
                telemetry.CompleteTrip();
                StringAssert.Contains("CAUTION", telemetry.BuildMarginWarning());

                // Loss trip
                telemetry.ObservePropulsion(1f);
                wallet.TryApplyTransaction("sale.loss", 200L);
                wallet.TryApplyTransaction("fuel.loss", -450L);
                telemetry.CompleteTrip();
                StringAssert.Contains("WARNING", telemetry.BuildMarginWarning());
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void ReadinessPolicy_RiskScoreOuterWatersAndBreakdown()
        {
            int idealScore = ExpeditionReadinessPolicy.CalculateRiskScore(
                1f, 1f, 1f, 5, false, false, 0.1f);
            Assert.That(idealScore, Is.EqualTo(0));

            int extremeScore = ExpeditionReadinessPolicy.CalculateRiskScore(
                0.1f, 0.1f, 0.05f, 0, true, true, 0.9f);
            Assert.That(extremeScore, Is.EqualTo(100));

            int nanScore = ExpeditionReadinessPolicy.CalculateRiskScore(
                float.NaN, float.PositiveInfinity, float.NegativeInfinity, 0, true, true, float.NaN);
            Assert.That(nanScore, Is.GreaterThanOrEqualTo(80));

            Assert.That(ExpeditionReadinessPolicy.CanSafelyAttemptOuterWaters(
                0.9f, 0.9f, 0.8f, false, 0.3f), Is.True);
            Assert.That(ExpeditionReadinessPolicy.CanSafelyAttemptOuterWaters(
                0.5f, 0.9f, 0.8f, false, 0.3f), Is.False);
            Assert.That(ExpeditionReadinessPolicy.CanSafelyAttemptOuterWaters(
                0.9f, 0.5f, 0.8f, false, 0.3f), Is.False);
            Assert.That(ExpeditionReadinessPolicy.CanSafelyAttemptOuterWaters(
                0.9f, 0.9f, 0.3f, false, 0.3f), Is.False);
            Assert.That(ExpeditionReadinessPolicy.CanSafelyAttemptOuterWaters(
                0.9f, 0.9f, 0.8f, true, 0.7f), Is.False);

            ExpeditionReadinessReport ready = ExpeditionReadinessPolicy.Evaluate(
                1f, 1f, 1f, 5, false, false, 0.1f);
            Assert.That(ExpeditionReadinessPolicy.BuildRiskBreakdown(ready),
                Is.EqualTo("VESSEL READY FOR DEPARTURE"));

            ExpeditionReadinessReport critical = ExpeditionReadinessPolicy.Evaluate(
                0.2f, 0.3f, 0.1f, 0, true, true, 0.8f);
            string breakdown = ExpeditionReadinessPolicy.BuildRiskBreakdown(critical);
            StringAssert.Contains("DEPARTURE RISK: CRITICAL", breakdown);
            StringAssert.Contains("- Hull integrity critically low", breakdown);
            StringAssert.Contains("- No bait aboard", breakdown);
        }
    }
}
