using System;
using UnityEngine;

namespace WhereTheSoundingsEnd.World
{
    /// <summary>
    /// Deterministic difficulty/harshness curve.
    /// Greyhaven Day 1 remains intentionally forgiving; venturing into deeper regions,
    /// accumulating days, panic, and disturbance escalates the sea into an unforgiving opponent.
    /// </summary>
    public static class WorldEscalationPolicy
    {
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
            float distancePressure = safeDist <= 45f
                ? (safeDist / 45f) * 0.04f
                : Mathf.Clamp01((safeDist - 45f) / 180f) * 0.34f;

            float regionBias = GetRegionHarshnessBias(regionId);
            float safePanic = IsFinite(panicLevel) ? Mathf.Clamp01(panicLevel) : 0f;
            float safeDisturbance = IsFinite(seaDisturbance) ? Mathf.Clamp01(seaDisturbance) : 0f;

            float raw = dayPressure + distancePressure + regionBias +
                        safePanic * 0.22f + safeDisturbance * 0.16f;
            return Mathf.Clamp01(raw);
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

            float tripleChance = h >= 0.35f ? Mathf.Lerp(0.02f, 0.18f, (h - 0.35f) / 0.65f) : 0f;
            float doubleChance = h >= 0.12f ? Mathf.Lerp(0.08f, 0.36f, (h - 0.12f) / 0.88f) : 0.03f;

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
            float min = Mathf.Max(20f, baseMinSeconds);
            float max = Mathf.Max(min, baseMaxSeconds);
            float scale = Mathf.Lerp(1.15f, 0.24f, h);
            return Mathf.Lerp(min, max, t) * scale;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
