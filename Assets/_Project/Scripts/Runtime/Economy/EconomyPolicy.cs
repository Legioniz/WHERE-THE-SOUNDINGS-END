using System;

namespace WhereTheSoundingsEnd.Economy
{
    /// <summary>
    /// Deterministic, side-effect-free economy calculations.
    /// All prices are USD; monetary results are integer cents.
    /// Runtime systems must pass authored item prices and destination factors.
    /// </summary>
    public static class EconomyPolicy
    {
        public const decimal MinimumQualityFactor = 0.60m;
        public const decimal MaximumQualityFactor = 1.20m;
        public const decimal MinimumFreshnessFactor = 0.35m;
        public const decimal MaximumFreshnessFactor = 1.00m;
        public const decimal MinimumDemandFactor = 0.75m;
        public const decimal MaximumDemandFactor = 1.35m;
        public const decimal MinimumLiveConditionFactor = 1.00m;
        public const decimal MaximumLiveConditionFactor = 1.15m;

        /// <summary>
        /// Returns a line total in cents. The sale unit is supplied by the caller:
        /// kilograms for ordinary seafood, or the authored individual/unit for special goods.
        /// Ineligible or unsupported cargo always returns zero.
        /// </summary>
        public static long CalculateSaleLineCents(
            decimal saleQuantity,
            decimal basePriceUsdPerUnit,
            decimal destinationFactor,
            decimal qualityFactor,
            decimal freshnessFactor,
            decimal demandFactor,
            decimal liveConditionFactor,
            bool ordinarySaleEligible)
        {
            if (!ordinarySaleEligible || saleQuantity <= 0m || basePriceUsdPerUnit <= 0m ||
                destinationFactor <= 0m)
                return 0L;

            decimal quality = Clamp(qualityFactor, MinimumQualityFactor, MaximumQualityFactor);
            decimal freshness = Clamp(freshnessFactor, MinimumFreshnessFactor, MaximumFreshnessFactor);
            decimal demand = Clamp(demandFactor, MinimumDemandFactor, MaximumDemandFactor);
            decimal live = Clamp(liveConditionFactor, MinimumLiveConditionFactor, MaximumLiveConditionFactor);

            try
            {
                decimal revenueUsd = saleQuantity * basePriceUsdPerUnit * destinationFactor *
                                     quality * freshness * demand * live;
                return ToCents(revenueUsd);
            }
            catch (OverflowException)
            {
                return long.MaxValue;
            }
        }

        /// <summary>
        /// Buyer-specific demand from target stock and current stock.
        /// A fully stocked buyer trends below neutral; a depleted buyer trends above it.
        /// </summary>
        public static decimal CalculateDemandFactor(
            int targetStock,
            int currentStock,
            decimal scarcityResponse,
            int minimumStock = 1)
        {
            if (targetStock < 1 || currentStock < 0 || minimumStock < 1)
                return 1.00m;

            decimal denominator = Math.Max(targetStock, minimumStock);
            decimal shortageRatio = (targetStock - (decimal)currentStock) / denominator;
            decimal response = Math.Max(0m, scarcityResponse);
            try
            {
                return Clamp(1m + response * shortageRatio, MinimumDemandFactor, MaximumDemandFactor);
            }
            catch (OverflowException)
            {
                if (shortageRatio > 0m) return MaximumDemandFactor;
                if (shortageRatio < 0m) return MinimumDemandFactor;
                return 1.00m;
            }
        }

        public static long CalculateRepairCostCents(decimal missingIntegrity, decimal costUsdPerIntegrityPoint)
        {
            if (missingIntegrity <= 0m || costUsdPerIntegrityPoint <= 0m) return 0L;
            return MultiplyToCents(missingIntegrity, costUsdPerIntegrityPoint);
        }

        public static long CalculateFuelCostCents(decimal fuelUnits, decimal costUsdPerFuelUnit)
        {
            if (fuelUnits <= 0m || costUsdPerFuelUnit <= 0m) return 0L;
            return MultiplyToCents(fuelUnits, costUsdPerFuelUnit);
        }

        /// <summary>
        /// Computes net profit in cents without overflow or underflow wrap-around.
        /// </summary>
        public static long CalculateNetProfitCents(long grossRevenueCents, long operatingExpenseCents)
        {
            decimal net = (decimal)grossRevenueCents - operatingExpenseCents;
            if (net >= long.MaxValue) return long.MaxValue;
            if (net <= long.MinValue) return long.MinValue;
            return (long)net;
        }

        /// <summary>
        /// Returns operating profit margin as a percentage rounded to one decimal place.
        /// Returns 0 when gross revenue is zero or negative.
        /// </summary>
        public static decimal CalculateMarginPercent(long grossRevenueCents, long operatingExpenseCents)
        {
            if (grossRevenueCents <= 0L) return 0m;
            decimal net = (decimal)grossRevenueCents - operatingExpenseCents;
            decimal margin = (net / grossRevenueCents) * 100m;
            return decimal.Round(margin, 1, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Quick break-even check comparing gross catch revenue against fuel and repair outlays.
        /// </summary>
        public static bool IsTripProfitable(long grossRevenueCents, long fuelCostCents, long repairCostCents)
        {
            decimal safeFuel = Math.Max(0m, fuelCostCents);
            decimal safeRepair = Math.Max(0m, repairCostCents);
            return (decimal)grossRevenueCents > safeFuel + safeRepair;
        }

        /// <summary>
        /// Concise, actionable break-even assessment for a completed or planned expedition.
        /// </summary>
        public static string BuildTripProfitabilityNote(
            long grossRevenueCents,
            long fuelCostCents,
            long repairCostCents)
        {
            decimal safeGross = Math.Max(0m, grossRevenueCents);
            decimal safeFuel = Math.Max(0m, fuelCostCents);
            decimal safeRepair = Math.Max(0m, repairCostCents);
            decimal totalCost = safeFuel + safeRepair;
            decimal net = safeGross - totalCost;

            string netText = (Math.Abs(net) / 100m).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            if (safeGross <= 0m && totalCost <= 0m)
                return "BREAK-EVEN: No revenue or operating expenses recorded.";
            if (net < 0m)
                return "LOSS: Short by $" + netText + " — reduce fuel burn or target higher-value markets.";
            if (net == 0m)
                return "BREAK-EVEN: Revenue covered fuel and repairs with $0.00 surplus.";

            decimal marginPercent = decimal.Round((net / safeGross) * 100m, 1, MidpointRounding.AwayFromZero);
            if (marginPercent < 15m)
                return "THIN MARGIN: $" + netText + " profit (" +
                    marginPercent.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) +
                    "%) — watch fuel and hull wear.";
            return "PROFITABLE: $" + netText + " net (" +
                marginPercent.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "% margin).";
        }

        /// <summary>
        /// Computes a wallet result without mutating state. Callers commit only after
        /// every other transaction precondition has passed.
        /// </summary>
        public static bool TryApplyWalletDelta(long currentCents, long deltaCents, out long resultCents)
        {
            resultCents = currentCents;
            if (currentCents < 0L) return false;

            if (deltaCents < 0L)
            {
                if (deltaCents == long.MinValue || currentCents < -deltaCents) return false;
                resultCents = currentCents + deltaCents;
                return true;
            }

            if (long.MaxValue - currentCents < deltaCents) return false;
            resultCents = currentCents + deltaCents;
            return true;
        }

        private static long MultiplyToCents(decimal quantity, decimal unitPriceUsd)
        {
            try
            {
                return ToCents(quantity * unitPriceUsd);
            }
            catch (OverflowException)
            {
                return long.MaxValue;
            }
        }

        private static long ToCents(decimal amountUsd)
        {
            if (amountUsd <= 0m) return 0L;
            try
            {
                decimal cents = decimal.Round(amountUsd * 100m, 0, MidpointRounding.AwayFromZero);
                return cents >= long.MaxValue ? long.MaxValue : Math.Max(0L, (long)cents);
            }
            catch (OverflowException)
            {
                return long.MaxValue;
            }
        }

        private static decimal Clamp(decimal value, decimal minimum, decimal maximum)
        {
            if (value < minimum) return minimum;
            if (value > maximum) return maximum;
            return value;
        }
    }
}
