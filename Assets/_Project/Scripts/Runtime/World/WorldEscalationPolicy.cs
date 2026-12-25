using System;
using UnityEngine;

namespace WhereTheSoundingsEnd.World
{
    public enum TensionBand
    {
        Sheltered,
        Uneasy,
        Strained,
        Hostile,
        Abyssal
    }

    /// <summary>
    /// Deterministic difficulty/harshness curve.
    /// Greyhaven Day 1 remains intentionally forgiving; venturing into deeper regions,
    /// accumulating days, panic, and disturbance escalates the sea into an unforgiving opponent.
    /// </summary>
    public static class WorldEscalationPolicy
    {
        private const float GreyhavenSafeRadiusMeters = 45f;
        private const float MinimumWarningLeadSeconds = 3.5f;
        private const float ShelteredWarningLeadSeconds = 13.5f;

        public static float CalculateHarshness(
            int dayNumber,
            float distanceFromHarbourMeters,
            string regionId,
            float panicLevel,
            float seaDisturbance)
        {
            float safeDays = Mathf.Max(1, dayNumber) - 1f;
            float dayPressure = Mathf.Clamp01(safeDays / 6f) * 0.42f;

            float safeDist = IsFinite(distanceFromHarbourMeters) ? Mathf.Max(0f, distanceFromHarbourMeters) : 0f;
            // Inside Greyhaven's sheltered starter zone (< 45m), harshness stays gentle.
            // Beyond 45m it rises continuously from 0.04 to 0.34 without a drop or spike.
            float distancePressure = safeDist <= GreyhavenSafeRadiusMeters
                ? (safeDist / GreyhavenSafeRadiusMeters) * 0.04f
                : 0.04f + Mathf.Clamp01((safeDist - GreyhavenSafeRadiusMeters) / 180f) * 0.30f;

            float regionBias = GetRegionHarshnessBias(regionId);
            float safePanic = IsFinite(panicLevel) ? Mathf.Clamp01(panicLevel) : 0f;
            float safeDisturbance = IsFinite(seaDisturbance) ? Mathf.Clamp01(seaDisturbance) : 0f;

            float raw = dayPressure + distancePressure + regionBias +
                        safePanic * 0.22f + safeDisturbance * 0.16f;
            return IsFinite(raw) ? Mathf.Clamp01(raw) : 0f;
        }

        public static float GetRegionHarshnessBias(string regionId)
        {
            if (string.IsNullOrWhiteSpace(regionId)) return 0f;
            switch (regionId.Trim().ToLowerInvariant())
            {
                case "greyhaven": return 0.0f;
                case "the_shallows": return 0.10f;
                case "blackrock_reach": return 0.20f;
                case "the_outer_shoals": return 0.26f;
                case "the_drowned_parish": return 0.30f;
                case "the_hollow_trench": return 0.38f;
                default: return 0.12f;
            }
        }

        /// <summary>
        /// Rolls how many events fire simultaneously (1 normally, rare 2, very rare 3).
        /// Three simultaneous events only become eligible at elevated harshness.
        /// </summary>
        public static int RollSimultaneousEventCount(float harshness, float roll)
        {
            if (!IsFinite(roll) || roll < 0f) return 1;
            float h = IsFinite(harshness) ? Mathf.Clamp01(harshness) : 0f;

            float tripleChance = h >= 0.35f ? Mathf.Lerp(0.0f, 0.18f, (h - 0.35f) / 0.65f) : 0f;
            float doubleChance = h >= 0.12f ? Mathf.Lerp(0.03f, 0.36f, (h - 0.12f) / 0.88f) : 0.03f;

            if (roll < tripleChance) return 3;
            if (roll < tripleChance + doubleChance) return 2;
            return 1;
        }

        /// <summary>
        /// Shortens the interval between random events as harshness climbs.
        /// </summary>
        public static float CalculateEventIntervalGameSeconds(float harshness, float baseMinSeconds, float baseMaxSeconds, float sample01)
        {
            float h = IsFinite(harshness) ? Mathf.Clamp01(harshness) : 0f;
            float t = IsFinite(sample01) ? Mathf.Clamp01(sample01) : 0.5f;
            float safeBaseMin = IsFinite(baseMinSeconds) ? baseMinSeconds : 20f;
            float safeBaseMax = IsFinite(baseMaxSeconds) ? baseMaxSeconds : safeBaseMin;
            float min = Mathf.Max(20f, safeBaseMin);
            float max = Mathf.Max(min, safeBaseMax);
            float scale = Mathf.Lerp(1.15f, 0.24f, h);
            return Mathf.Lerp(min, max, t) * scale;
        }

        /// <summary>
        /// Maps continuous harshness [0, 1] onto a readable maritime tension band.
        /// </summary>
        public static TensionBand GetTensionBand(float harshness)
        {
            float h = IsFinite(harshness) ? Mathf.Clamp01(harshness) : 0f;
            if (h < 0.18f) return TensionBand.Sheltered;
            if (h < 0.38f) return TensionBand.Uneasy;
            if (h < 0.62f) return TensionBand.Strained;
            if (h < 0.82f) return TensionBand.Hostile;
            return TensionBand.Abyssal;
        }

        /// <summary>
        /// Returns a concise, diegetic label for the current tension band.
        /// </summary>
        public static string GetTensionBandLabel(float harshness)
        {
            switch (GetTensionBand(harshness))
            {
                case TensionBand.Sheltered: return "Sheltered Waters";
                case TensionBand.Uneasy: return "Uneasy Swell";
                case TensionBand.Strained: return "Strained Reach";
                case TensionBand.Hostile: return "Hostile Sea";
                case TensionBand.Abyssal: return "Abyssal Dread";
                default: return "Sheltered Waters";
            }
        }

        /// <summary>
        /// Returns the minimum warning lead time (in seconds) before a hazard peaks.
        /// Never drops below a fair floor so outer waters escalate without zero-warning spikes.
        /// </summary>
        public static float CalculateWarningLeadTimeSeconds(float harshness)
        {
            float h = IsFinite(harshness) ? Mathf.Clamp01(harshness) : 0f;
            return Mathf.Lerp(ShelteredWarningLeadSeconds, MinimumWarningLeadSeconds, h);
        }

        /// <summary>
        /// Formats a warning lead-time value for HUD/telemetry display.
        /// </summary>
        public static string FormatWarningWindow(float leadTimeSeconds)
        {
            float safeSeconds = IsFinite(leadTimeSeconds)
                ? Mathf.Max(MinimumWarningLeadSeconds, leadTimeSeconds)
                : ShelteredWarningLeadSeconds;
            return $"~{safeSeconds:0.0}s warning";
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
