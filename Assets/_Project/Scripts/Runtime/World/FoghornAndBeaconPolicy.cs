using UnityEngine;

namespace WhereTheSoundingsEnd.World
{
    /// <summary>
    /// Pure acoustic math and formatting helpers for vessel foghorn blasts,
    /// harbour/beacon echo returns, and predator attraction risk.
    /// </summary>
    public static class FoghornAndBeaconPolicy
    {
        public const float DefaultSpeedOfSoundMetersPerSec = 343f;
        public const float MinEchoDelaySeconds = 0.15f;
        public const float MaxEchoDelaySeconds = 8.0f;

        /// <summary>
        /// NaN-safe round-trip acoustic echo delay (2 * d / c), clamped to [0.15s, 8.0s].
        /// </summary>
        public static float CalculateEchoDelaySeconds(
            float distanceMeters,
            float speedOfSoundMetersPerSec = DefaultSpeedOfSoundMetersPerSec)
        {
            if (!IsFinite(distanceMeters) || distanceMeters <= 0f)
                return MinEchoDelaySeconds;

            float safeSpeed = IsFinite(speedOfSoundMetersPerSec) && speedOfSoundMetersPerSec > 1f
                ? speedOfSoundMetersPerSec
                : DefaultSpeedOfSoundMetersPerSec;

            float delay = (2f * distanceMeters) / safeSpeed;
            if (!IsFinite(delay))
                return MaxEchoDelaySeconds;

            return Mathf.Clamp(delay, MinEchoDelaySeconds, MaxEchoDelaySeconds);
        }

        /// <summary>
        /// Attenuates echo return strength with distance and fog density, finite [0, 1].
        /// </summary>
        public static float CalculateEchoIntensity(float distanceMeters, float fogDensity01)
        {
            if (!IsFinite(distanceMeters))
                return 0f;

            float safeDistance = Mathf.Max(0f, distanceMeters);
            float safeFog = Sanitize01(fogDensity01);

            float distanceFactor = 1f / (1f + safeDistance / 420f);
            float fogFactor = Mathf.Lerp(1f, 0.35f, safeFog);
            float intensity = distanceFactor * fogFactor;

            return IsFinite(intensity) ? Mathf.Clamp01(intensity) : 0f;
        }

        /// <summary>
        /// Computes monotonic predator attraction risk [0, 1] from repeated foghorn blasts
        /// in calm or disturbed seas. Zero when consecutiveBlasts &lt;= 0.
        /// </summary>
        public static float CalculatePredatorAttractionRisk(int consecutiveBlasts, float seaDisturbance01)
        {
            if (consecutiveBlasts <= 0)
                return 0f;

            float safeDisturbance = Sanitize01(seaDisturbance01);
            float blastFactor = 1f - Mathf.Exp(-consecutiveBlasts * 0.42f);
            float disturbanceMultiplier = 1f + safeDisturbance * 0.75f;
            float risk = blastFactor * disturbanceMultiplier;

            return IsFinite(risk) ? Mathf.Clamp01(risk) : 0f;
        }

        /// <summary>
        /// Formats a concise diegetic echo bearing notice such as
        /// "ECHO ~420m · STARBOARD", "DEAD AHEAD", "PORT", or "ASTERN".
        /// </summary>
        public static string FormatEchoBearingNote(float distanceMeters, float relativeAngleDegrees)
        {
            float safeDistance = IsFinite(distanceMeters) && distanceMeters > 0f ? distanceMeters : 0f;
            int roundedMeters = Mathf.RoundToInt(safeDistance);

            float normalizedAngle = IsFinite(relativeAngleDegrees)
                ? Mathf.Repeat(relativeAngleDegrees + 180f, 360f) - 180f
                : 0f;

            string bearing;
            float absAngle = Mathf.Abs(normalizedAngle);
            if (absAngle <= 22.5f)
            {
                bearing = "DEAD AHEAD";
            }
            else if (absAngle >= 157.5f)
            {
                bearing = "ASTERN";
            }
            else if (normalizedAngle > 0f)
            {
                bearing = "STARBOARD";
            }
            else
            {
                bearing = "PORT";
            }

            return $"ECHO ~{roundedMeters}m · {bearing}";
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static float Sanitize01(float value)
        {
            return IsFinite(value) ? Mathf.Clamp01(value) : 0f;
        }
    }
}
