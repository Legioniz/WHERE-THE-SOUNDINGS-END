using System;

namespace WhereTheSoundingsEnd.World
{
    public enum ApparitionKind
    {
        None,
        DistantLight,
        FloatingSilhouette,
        WakeShadow,
        InvertedReflection
    }

    /// <summary>
    /// Pure deterministic policy for regional dread baselines, distant fog apparition
    /// probability/selection, subtle compass needle drift, and restrained sighting notes.
    /// </summary>
    public static class DreadAndApparitionPolicy
    {
        public const float MaxApparitionChance = 0.85f;
        public const float CompassDriftThreshold = 0.25f;
        public const float MaxCompassDriftDegrees = 22f;
        public const float UnknownRegionBaseline = 0.25f;

        /// <summary>
        /// Returns the grounded dread baseline for each canon region, or 0.25 for unknown IDs.
        /// </summary>
        public static float GetRegionDreadBaseline(string regionId)
        {
            if (string.IsNullOrWhiteSpace(regionId))
                return UnknownRegionBaseline;

            switch (regionId.Trim().ToLowerInvariant())
            {
                case "greyhaven":
                    return 0.05f;
                case "the_shallows":
                    return 0.15f;
                case "blackrock_reach":
                    return 0.35f;
                case "the_outer_shoals":
                    return 0.50f;
                case "the_drowned_parish":
                    return 0.72f;
                case "the_hollow_trench":
                    return 0.90f;
                default:
                    return UnknownRegionBaseline;
            }
        }

        /// <summary>
        /// Computes a finite apparition spawn probability in [0, 0.85]. Very rare near
        /// Greyhaven in calm daylight, rising smoothly with dread, panic, night, and fog.
        /// </summary>
        public static float CalculateApparitionChance(
            float dread01,
            float panic01,
            bool isNight,
            float fogDensity01)
        {
            float dread = Sanitize01(dread01);
            float panic = Sanitize01(panic01);
            float fog = Sanitize01(fogDensity01);

            float baseChance = dread * 0.24f + panic * 0.18f;
            float nightBoost = isNight ? 0.14f * (0.35f + 0.65f * dread) : 0f;
            float fogBoost = fog * (0.16f + 0.18f * dread);
            float synergy = dread * panic * (isNight ? 0.18f : 0.08f);
            float chance = baseChance + nightBoost + fogBoost + synergy;

            if (dread <= 0.10f && panic <= 0.10f && !isNight && fog <= 0.15f)
                chance *= 0.25f;

            return Clamp(chance, 0f, MaxApparitionChance);
        }

        /// <summary>
        /// Deterministically maps dread, roll in [0, 1], and time-of-day into an ApparitionKind.
        /// NaN or infinite inputs safely fall back to ApparitionKind.None.
        /// </summary>
        public static ApparitionKind SelectApparitionKind(float dread01, float roll01, bool isNight)
        {
            if (!IsFinite(roll01))
                return ApparitionKind.None;

            float dread = Sanitize01(dread01);
            float roll = Clamp(roll01, 0f, 1f);

            if (dread < 0.08f)
            {
                float threshold = isNight ? 0.72f : 0.88f;
                return roll >= threshold ? ApparitionKind.DistantLight : ApparitionKind.None;
            }

            if (dread < 0.35f)
            {
                if (roll < 0.12f)
                    return ApparitionKind.None;
                if (isNight)
                {
                    if (roll < 0.56f) return ApparitionKind.DistantLight;
                    if (roll < 0.84f) return ApparitionKind.FloatingSilhouette;
                    return ApparitionKind.WakeShadow;
                }
                if (roll < 0.54f) return ApparitionKind.DistantLight;
                if (roll < 0.86f) return ApparitionKind.WakeShadow;
                return ApparitionKind.FloatingSilhouette;
            }

            if (dread < 0.65f)
            {
                if (isNight)
                {
                    if (roll < 0.30f) return ApparitionKind.DistantLight;
                    if (roll < 0.60f) return ApparitionKind.FloatingSilhouette;
                    if (roll < 0.86f) return ApparitionKind.WakeShadow;
                    return ApparitionKind.InvertedReflection;
                }
                if (roll < 0.34f) return ApparitionKind.DistantLight;
                if (roll < 0.62f) return ApparitionKind.FloatingSilhouette;
                if (roll < 0.90f) return ApparitionKind.WakeShadow;
                return ApparitionKind.InvertedReflection;
            }

            if (isNight)
            {
                if (roll < 0.18f) return ApparitionKind.DistantLight;
                if (roll < 0.44f) return ApparitionKind.FloatingSilhouette;
                if (roll < 0.68f) return ApparitionKind.WakeShadow;
                return ApparitionKind.InvertedReflection;
            }

            if (roll < 0.22f) return ApparitionKind.DistantLight;
            if (roll < 0.50f) return ApparitionKind.FloatingSilhouette;
            if (roll < 0.78f) return ApparitionKind.WakeShadow;
            return ApparitionKind.InvertedReflection;
        }

        /// <summary>
        /// Computes subtle slow compass needle drift in degrees. Returns 0 below 0.25 dread
        /// and is gently capped at +/-22 degrees. NaN/Infinity inputs return 0.
        /// </summary>
        public static float CalculateCompassDriftDegrees(float dread01, float timeSeconds)
        {
            if (!IsFinite(dread01) || !IsFinite(timeSeconds))
                return 0f;

            float dread = Clamp(dread01, 0f, 1f);
            if (dread < CompassDriftThreshold)
                return 0f;

            float intensity = (dread - CompassDriftThreshold) / (1f - CompassDriftThreshold);
            double t = timeSeconds;
            float wave = (float)(Math.Sin(t * 0.27) * 0.65 + Math.Sin(t * 0.11 + 1.3) * 0.35);
            return Clamp(wave * intensity * MaxCompassDriftDegrees, -MaxCompassDriftDegrees, MaxCompassDriftDegrees);
        }

        /// <summary>
        /// Returns a restrained, evocative 1-line sighting note, or empty for ApparitionKind.None.
        /// </summary>
        public static string FormatApparitionNote(ApparitionKind kind)
        {
            switch (kind)
            {
                case ApparitionKind.DistantLight:
                    return "A lantern-dim glow hangs over empty water, then goes dark.";
                case ApparitionKind.FloatingSilhouette:
                    return "A still figure drifts upright in the fog, never turning.";
                case ApparitionKind.WakeShadow:
                    return "Something broader than the keel slips across your wake.";
                case ApparitionKind.InvertedReflection:
                    return "The sea reflects a mast and sky that are not overhead.";
                default:
                    return string.Empty;
            }
        }

        private static float Sanitize01(float value)
        {
            return IsFinite(value) ? Clamp(value, 0f, 1f) : 0f;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
