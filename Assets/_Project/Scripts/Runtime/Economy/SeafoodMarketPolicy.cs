using System;
using WhereTheSoundingsEnd.Inventory;

namespace WhereTheSoundingsEnd.Economy
{
    /// <summary>Authored destination pricing matrix. Factors apply only where a sale occurs.</summary>
    public static class SeafoodMarketPolicy
    {
        public static bool IsSupportedRegion(string regionId)
        {
            switch (Normalize(regionId))
            {
                case "greyhaven":
                case "the_shallows":
                case "blackrock_reach":
                case "the_drowned_parish":
                case "the_outer_shoals":
                case "the_hollow_trench":
                    return true;
                default:
                    return false;
            }
        }

        public static string GetMarketName(string regionId)
        {
            switch (Normalize(regionId))
            {
                case "greyhaven": return "Greyhaven";
                case "the_shallows": return "The Shallows";
                case "blackrock_reach": return "Blackrock Reach";
                case "the_drowned_parish": return "The Drowned Parish";
                case "the_outer_shoals": return "The Outer Shoals";
                case "the_hollow_trench": return "The Hollow Trench";
                default: return "Uncharted Market";
            }
        }

        public static decimal GetDestinationFactor(string regionId, SeafoodMarketClass marketClass)
        {
            string region = Normalize(regionId);
            switch (region)
            {
                case "greyhaven":
                    return Factor(marketClass, 1.08m, 0.92m, 0.90m, 0.70m, 1.10m, 1.05m);
                case "the_shallows":
                    return Factor(marketClass, 0.95m, 1.20m, 0.95m, 0.75m, 1.15m, 1.15m);
                case "blackrock_reach":
                    return Factor(marketClass, 0.90m, 1.10m, 1.18m, 1.00m, 0.95m, 0.85m);
                case "the_drowned_parish":
                    return Factor(marketClass, 1.20m, 0.85m, 0.75m, 0.55m, 1.15m, 1.10m);
                case "the_outer_shoals":
                    return Factor(marketClass, 0.75m, 0.90m, 1.25m, 1.15m, 0.85m, 0.75m);
                case "the_hollow_trench":
                    return Factor(marketClass, 0.55m, 0.75m, 1.10m, 1.40m, 0.70m, 0.50m);
                default:
                    return 0m;
            }
        }

        private static readonly string[] SupportedRegionOrder =
        {
            "greyhaven",
            "the_shallows",
            "blackrock_reach",
            "the_drowned_parish",
            "the_outer_shoals",
            "the_hollow_trench"
        };

        /// <summary>
        /// Returns the supported region ID that offers the highest price multiplier
        /// for the given seafood class (ties broken deterministically by region order).
        /// </summary>
        public static string GetBestMarketRegionId(SeafoodMarketClass marketClass)
        {
            string bestRegion = SupportedRegionOrder[0];
            decimal bestFactor = GetDestinationFactor(bestRegion, marketClass);
            for (int i = 1; i < SupportedRegionOrder.Length; i++)
            {
                string candidate = SupportedRegionOrder[i];
                decimal factor = GetDestinationFactor(candidate, marketClass);
                if (factor > bestFactor)
                {
                    bestFactor = factor;
                    bestRegion = candidate;
                }
            }
            return bestRegion;
        }

        public static string GetBestMarketName(SeafoodMarketClass marketClass)
        {
            return GetMarketName(GetBestMarketRegionId(marketClass));
        }

        public static decimal GetBestDestinationFactor(SeafoodMarketClass marketClass)
        {
            return GetDestinationFactor(GetBestMarketRegionId(marketClass), marketClass);
        }

        /// <summary>
        /// Concise, actionable guidance comparing the current port to the peak buyer
        /// for a given catch class.
        /// </summary>
        public static string BuildMarketComparisonNote(string currentRegionId, SeafoodMarketClass marketClass)
        {
            decimal currentFactor = GetDestinationFactor(currentRegionId, marketClass);
            string bestRegion = GetBestMarketRegionId(marketClass);
            decimal bestFactor = GetDestinationFactor(bestRegion, marketClass);
            string bestName = GetMarketName(bestRegion);

            if (currentFactor <= 0m)
                return "No local buyer — haul to " + bestName + " for peak rates.";

            if (currentFactor >= bestFactor)
                return "Best price locally (" +
                    (currentFactor * 100m).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + "% base).";

            decimal upliftPercent = decimal.Round(
                ((bestFactor - currentFactor) / currentFactor) * 100m,
                0,
                MidpointRounding.AwayFromZero);
            return bestName + " pays +" +
                upliftPercent.ToString("0", System.Globalization.CultureInfo.InvariantCulture) +
                "% more than here.";
        }

        private static decimal Factor(SeafoodMarketClass marketClass,
            decimal inshore, decimal reef, decimal pelagic, decimal deepwater,
            decimal invertebrate, decimal seaweed)
        {
            switch (marketClass)
            {
                case SeafoodMarketClass.Inshore: return inshore;
                case SeafoodMarketClass.Reef: return reef;
                case SeafoodMarketClass.Pelagic: return pelagic;
                case SeafoodMarketClass.Deepwater: return deepwater;
                case SeafoodMarketClass.Invertebrate: return invertebrate;
                case SeafoodMarketClass.Seaweed: return seaweed;
                default: return 1m;
            }
        }

        private static string Normalize(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToLowerInvariant();
        }
    }
}