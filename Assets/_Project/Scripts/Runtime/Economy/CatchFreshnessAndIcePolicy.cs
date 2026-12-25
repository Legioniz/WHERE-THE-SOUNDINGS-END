using System;

namespace WhereTheSoundingsEnd.Economy
{
    public enum CatchFreshnessGrade
    {
        Prime,
        Fresh,
        Soft,
        Spoiled
    }

    /// <summary>
    /// Pure gameplay policy for catch freshness decay, ice/kelp preservation bonuses,
    /// grading thresholds, payout multipliers, and HUD status formatting.
    /// </summary>
    public static class CatchFreshnessAndIcePolicy
    {
        public const float BaseSpoilageRatePerMinute = 0.01f;
        public const float IcePackSpoilageFactor = 0.30f;
        public const float KelpPackingSpoilageFactor = 0.70f;
        public const float NightSpoilageFactor = 0.80f;
        public const float StormSpoilageBonusMax = 0.50f;

        public const float PrimeThreshold = 0.80f;
        public const float FreshThreshold = 0.50f;
        public const float SoftThreshold = 0.20f;

        public const float PrimePayoutMultiplier = 1.15f;
        public const float FreshPayoutMultiplier = 1.00f;
        public const float SoftPayoutMultiplier = 0.70f;
        public const float SpoiledPayoutMultiplier = 0.25f;

        /// <summary>
        /// Calculates freshness loss per game minute. Ice cuts spoilage by ~70%,
        /// kelp packing reduces it by ~30%, night is slightly cooler (-20%),
        /// and storm intensity increases spoilage pressure up to +50%.
        /// </summary>
        public static float CalculateSpoilageRatePerMinute(
            bool hasIcePack,
            bool hasKelpPacking,
            float ambientStormIntensity01,
            bool isNight)
        {
            float storm = Clamp01Safe(ambientStormIntensity01);
            float rate = BaseSpoilageRatePerMinute;

            if (hasIcePack)
                rate *= IcePackSpoilageFactor;

            if (hasKelpPacking)
                rate *= KelpPackingSpoilageFactor;

            if (isNight)
                rate *= NightSpoilageFactor;

            rate *= 1f + (storm * StormSpoilageBonusMax);

            if (float.IsNaN(rate) || float.IsInfinity(rate) || rate < 0f)
                return 0f;

            return rate;
        }

        /// <summary>
        /// Advances a normalized freshness value [0, 1] over the supplied delta minutes
        /// and spoilage rate per minute. Safe against NaN, Infinity, and negative inputs.
        /// </summary>
        public static float AdvanceFreshness(float currentFreshness01, float deltaMinutes, float ratePerMinute)
        {
            float current = Clamp01Safe(currentFreshness01);
            if (!IsFinite(deltaMinutes) || deltaMinutes <= 0f)
                return current;
            if (!IsFinite(ratePerMinute) || ratePerMinute <= 0f)
                return current;

            float loss = deltaMinutes * ratePerMinute;
            if (!IsFinite(loss) || loss <= 0f)
                return current;

            return Clamp01Safe(current - loss);
        }

        /// <summary>
        /// Maps a normalized freshness value [0, 1] to a market grade.
        /// </summary>
        public static CatchFreshnessGrade GetGrade(float freshness01)
        {
            float value = Clamp01Safe(freshness01);
            if (value >= PrimeThreshold)
                return CatchFreshnessGrade.Prime;
            if (value >= FreshThreshold)
                return CatchFreshnessGrade.Fresh;
            if (value >= SoftThreshold)
                return CatchFreshnessGrade.Soft;
            return CatchFreshnessGrade.Spoiled;
        }

        /// <summary>
        /// Returns the market payout multiplier for the given freshness grade.
        /// </summary>
        public static float GetPayoutMultiplier(CatchFreshnessGrade grade)
        {
            switch (grade)
            {
                case CatchFreshnessGrade.Prime:
                    return PrimePayoutMultiplier;
                case CatchFreshnessGrade.Fresh:
                    return FreshPayoutMultiplier;
                case CatchFreshnessGrade.Soft:
                    return SoftPayoutMultiplier;
                case CatchFreshnessGrade.Spoiled:
                default:
                    return SpoiledPayoutMultiplier;
            }
        }

        /// <summary>
        /// Formats a freshness readout suitable for HUD display (e.g., "PRIME (92%)").
        /// </summary>
        public static string FormatFreshnessStatus(float freshness01)
        {
            float clamped = Clamp01Safe(freshness01);
            int percent = (int)Math.Round(clamped * 100f);
            CatchFreshnessGrade grade = GetGrade(clamped);
            return string.Format("{0} ({1}%)", grade.ToString().ToUpperInvariant(), percent);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static float Clamp01Safe(float value)
        {
            if (float.IsNaN(value) || float.IsNegativeInfinity(value) || value <= 0f)
                return 0f;
            if (float.IsPositiveInfinity(value) || value >= 1f)
                return 1f;
            return value;
        }
    }
}
