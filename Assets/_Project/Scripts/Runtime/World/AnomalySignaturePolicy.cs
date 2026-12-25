using System;

namespace WhereTheSoundingsEnd.World
{
    public enum DeckAnomalyKind
    {
        None = 0,
        ColdSpot = 1,
        PhantomBell = 2,
        WrongDepthEcho = 3,
        BioluminescentWake = 4,
        HullKnock = 5
    }

    /// <summary>
    /// Pure C# rules for deck-level maritime anomalies, temperature drops, and sensory notes.
    /// Deterministic and safe against NaN, Infinity, and negative numeric inputs.
    /// </summary>
    public static class AnomalySignaturePolicy
    {
        public const float ColdSpotMaxDropCelsius = -7.5f;

        private const float DepthHalfSaturationMeters = 60f;
        private const float MinimumEvaluationIntensity = 0.12f;
        private const float HarbourMaxTriggerChance = 0.28f;
        private const float OpenSeaTriggerScale = 0.85f;
        private const float OpenSeaMaxTriggerChance = 0.90f;
        private const float HullKnockIntensityThreshold = 0.55f;

        /// <summary>
        /// Computes a NaN-safe anomaly intensity in [0, 1] that rises smoothly with
        /// sea disturbance, panic, water depth, and darkness.
        /// </summary>
        public static float CalculateAnomalyIntensity(
            float seaDisturbance01,
            float panic01,
            float depthMeters,
            bool isNight)
        {
            float disturbance = Sanitize01(seaDisturbance01);
            float panic = Sanitize01(panic01);
            float depth = SanitizeNonNegative(depthMeters);
            float depthFactor = depth / (depth + DepthHalfSaturationMeters);
            float nightFactor = isNight ? 1f : 0f;

            float intensity =
                disturbance * 0.26f +
                panic * 0.28f +
                depthFactor * 0.26f +
                nightFactor * 0.20f;

            return Sanitize01(intensity);
        }

        /// <summary>
        /// Selects a deck anomaly deterministically from normalized intensity and roll values.
        /// Near harbour waters only permit rare ColdSpot or PhantomBell anomalies; aggressive
        /// HullKnock signatures never occur in harbour shelter.
        /// </summary>
        public static DeckAnomalyKind EvaluateAnomaly(float intensity01, float roll01, bool nearHarbour)
        {
            if (!IsFinite(intensity01) || !IsFinite(roll01))
                return DeckAnomalyKind.None;

            float intensity = Clamp01(intensity01);
            float roll = Clamp01(roll01);

            if (intensity < MinimumEvaluationIntensity)
                return DeckAnomalyKind.None;

            if (nearHarbour)
            {
                float harbourChance = intensity * HarbourMaxTriggerChance;
                if (roll >= harbourChance)
                    return DeckAnomalyKind.None;

                return roll < harbourChance * 0.55f
                    ? DeckAnomalyKind.ColdSpot
                    : DeckAnomalyKind.PhantomBell;
            }

            float openSeaChance = Math.Min(OpenSeaMaxTriggerChance, intensity * OpenSeaTriggerScale);
            if (roll >= openSeaChance || openSeaChance <= 0f)
                return DeckAnomalyKind.None;

            float bucket = roll / openSeaChance;
            if (intensity >= HullKnockIntensityThreshold)
            {
                if (bucket < 0.20f) return DeckAnomalyKind.ColdSpot;
                if (bucket < 0.38f) return DeckAnomalyKind.PhantomBell;
                if (bucket < 0.58f) return DeckAnomalyKind.WrongDepthEcho;
                if (bucket < 0.78f) return DeckAnomalyKind.BioluminescentWake;
                return DeckAnomalyKind.HullKnock;
            }

            if (bucket < 0.30f) return DeckAnomalyKind.ColdSpot;
            if (bucket < 0.52f) return DeckAnomalyKind.PhantomBell;
            if (bucket < 0.76f) return DeckAnomalyKind.WrongDepthEcho;
            return DeckAnomalyKind.BioluminescentWake;
        }

        /// <summary>
        /// Returns a brief, grounded sensory note for the given anomaly kind.
        /// </summary>
        public static string GetAnomalySensoryNote(DeckAnomalyKind kind)
        {
            switch (kind)
            {
                case DeckAnomalyKind.ColdSpot:
                    return "Rime settles on the gunwale; breath turns white over a cold-centred catch.";
                case DeckAnomalyKind.PhantomBell:
                    return "One flat stroke crosses the water from the silent headland bell.";
                case DeckAnomalyKind.WrongDepthEcho:
                    return "The lead line reads twice the charted fathom, then stops dead.";
                case DeckAnomalyKind.BioluminescentWake:
                    return "Pale green threads trail the rudder and hold their shape too long.";
                case DeckAnomalyKind.HullKnock:
                    return "Three dry knocks beneath the keel, spaced like knuckles on pine.";
                case DeckAnomalyKind.None:
                default:
                    return string.Empty;
            }
        }

        /// <summary>
        /// Calculates the finite, non-positive air temperature drop in Celsius for an anomaly.
        /// </summary>
        public static float CalculateTemperatureDropCelsius(DeckAnomalyKind kind, float intensity01)
        {
            float intensity = Sanitize01(intensity01);
            if (intensity <= 0f || kind == DeckAnomalyKind.None)
                return 0f;

            float maxDrop;
            switch (kind)
            {
                case DeckAnomalyKind.ColdSpot:
                    maxDrop = ColdSpotMaxDropCelsius;
                    break;
                case DeckAnomalyKind.PhantomBell:
                    maxDrop = -2.0f;
                    break;
                case DeckAnomalyKind.WrongDepthEcho:
                    maxDrop = -1.8f;
                    break;
                case DeckAnomalyKind.BioluminescentWake:
                    maxDrop = -0.8f;
                    break;
                case DeckAnomalyKind.HullKnock:
                    maxDrop = -3.2f;
                    break;
                default:
                    return 0f;
            }

            float drop = maxDrop * intensity;
            if (!IsFinite(drop) || drop >= 0f)
                return 0f;

            return drop;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }

        private static float Sanitize01(float value)
        {
            return IsFinite(value) ? Clamp01(value) : 0f;
        }

        private static float SanitizeNonNegative(float value)
        {
            if (!IsFinite(value) || value <= 0f)
                return 0f;
            return value;
        }
    }
}
