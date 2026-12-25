using System;

namespace WhereTheSoundingsEnd.World
{
    /// <summary>
    /// Pure calculations shared by sonar presentation, ecology and Edit Mode tests.
    /// The scattering layer is a biological water-column return, never a terrain surface.
    /// </summary>
    public static class DeepOceanSurveyMath
    {
        /// <summary>
        /// Returns a smooth 0..1 night factor. Dawn and dusk are transitions, not instant switches.
        /// The profile is intentionally simple until region-specific photoperiod data exists.
        /// </summary>
        public static float GetNightWeight(float hour)
        {
            hour = NormalizeHour(hour);
            return (float)(0.5 + 0.5 * Math.Cos(hour / 24.0 * Math.PI * 2.0));
        }

        public static float GetScatteringLayerDepth(float hour, float dayDepthMeters, float nightDepthMeters)
        {
            float safeDay = SanitizeNonNegative(dayDepthMeters);
            float safeNight = SanitizeNonNegative(nightDepthMeters);
            float nightWeight = GetNightWeight(hour);
            return safeDay + (safeNight - safeDay) * nightWeight;
        }

        public static bool IsDistinctMidwaterReturn(float layerDepthMeters, float seabedDepthMeters, float minimumSeparationMeters)
        {
            if (!IsFinite(layerDepthMeters) || !IsFinite(seabedDepthMeters) || !IsFinite(minimumSeparationMeters))
                return false;
            if (layerDepthMeters <= 0f || seabedDepthMeters <= 0f || minimumSeparationMeters < 0f)
                return false;

            return seabedDepthMeters - layerDepthMeters >= minimumSeparationMeters;
        }

        public static float CalculateReturnConfidence(float density, float signalQuality, float attenuation)
        {
            float usableSignal = Clamp01(signalQuality) * (1f - Clamp01(attenuation));
            return Clamp01(usableSignal * (0.35f + Clamp01(density) * 0.65f));
        }

        public static float CalculateSiteSignalConfidence(float signalStrength, float signalQuality, float attenuation)
        {
            return Clamp01(Clamp01(signalStrength) * Clamp01(signalQuality) * (1f - Clamp01(attenuation)));
        }

        public static bool IsIndependentLayerObservation(
            string previousRegionId,
            string currentRegionId,
            float previousHeading,
            float currentHeading,
            double elapsedSeconds,
            double maximumAgeSeconds,
            float minimumHeadingChangeDegrees)
        {
            if (string.IsNullOrWhiteSpace(previousRegionId) ||
                string.IsNullOrWhiteSpace(currentRegionId) ||
                !string.Equals(previousRegionId, currentRegionId, StringComparison.OrdinalIgnoreCase))
                return false;

            if (double.IsNaN(elapsedSeconds) || double.IsInfinity(elapsedSeconds) ||
                double.IsNaN(maximumAgeSeconds) || double.IsInfinity(maximumAgeSeconds) ||
                maximumAgeSeconds < 0.0 ||
                elapsedSeconds < 0.0 || elapsedSeconds > maximumAgeSeconds)
                return false;

            if (!IsFinite(previousHeading) || !IsFinite(currentHeading) ||
                !IsFinite(minimumHeadingChangeDegrees) || minimumHeadingChangeDegrees < 0f)
                return false;

            return Math.Abs(currentHeading - previousHeading) >= minimumHeadingChangeDegrees &&
                   Math.Abs(MathfDeltaAngle(previousHeading, currentHeading)) >= minimumHeadingChangeDegrees;
        }

        private static float MathfDeltaAngle(float current, float target)
        {
            float delta = (target - current) % 360f;
            if (!IsFinite(delta)) return 0f;
            if (delta > 180f) delta -= 360f;
            if (delta < -180f) delta += 360f;
            return delta;
        }

        /// <summary>Stable FNV-1a key for a named survey opportunity; independent of runtime RNG order.</summary>
        public static ulong StableKey(string value)
        {
            const ulong offset = 14695981039346656037UL;
            const ulong prime = 1099511628211UL;
            ulong hash = offset;
            if (string.IsNullOrEmpty(value)) return hash;

            for (int i = 0; i < value.Length; i++)
            {
                hash ^= value[i];
                hash = unchecked(hash * prime);
            }
            return hash;
        }

        /// <summary>
        /// Maps a seabed depth in meters to its maritime risk-tier label.
        /// Non-finite or negative depths are treated as 0m ("Estuary").
        /// </summary>
        public static string GetDepthRiskTierLabel(float depthMeters)
        {
            float safeDepth = SanitizeNonNegative(depthMeters);
            if (safeDepth < 40f) return "Estuary";
            if (safeDepth < 120f) return "Shelf";
            if (safeDepth < 260f) return "Drop-Off";
            if (safeDepth < 500f) return "Trench";
            return "Abyssal Margin";
        }

        /// <summary>
        /// Computes a finite, monotonically increasing payout multiplier in [1.0, 3.5]
        /// combining depth exposure and normalized hazard severity (0..1).
        /// </summary>
        public static float CalculateDepthRewardMultiplier(float depthMeters, float hazardSeverity01)
        {
            const float MaxDepthForScalingMeters = 600f;
            const float MinMultiplier = 1f;
            const float MaxDepthBonus = 1.5f;
            const float MaxHazardBonus = 1f;
            const float MaxMultiplier = MinMultiplier + MaxDepthBonus + MaxHazardBonus;

            float safeDepth = SanitizeNonNegative(depthMeters);
            float depthFactor = Clamp01(safeDepth / MaxDepthForScalingMeters);
            float safeHazard = Clamp01(hazardSeverity01);
            float multiplier = MinMultiplier + depthFactor * MaxDepthBonus + safeHazard * MaxHazardBonus;
            if (!IsFinite(multiplier)) return MinMultiplier;
            return multiplier < MinMultiplier ? MinMultiplier : multiplier > MaxMultiplier ? MaxMultiplier : multiplier;
        }

        public static float NormalizeHour(float hour)
        {
            if (!IsFinite(hour)) return 0f;
            float normalized = hour % 24f;
            return normalized < 0f ? normalized + 24f : normalized;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static float SanitizeNonNegative(float value)
        {
            if (!IsFinite(value) || value < 0f) return 0f;
            return value;
        }

        private static float Clamp01(float value)
        {
            if (!IsFinite(value)) return 0f;
            return value < 0f ? 0f : value > 1f ? 1f : value;
        }
    }
}