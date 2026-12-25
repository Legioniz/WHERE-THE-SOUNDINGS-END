using UnityEngine;

namespace WhereTheSoundingsEnd.Core
{
    public enum PlayerPressureBand
    {
        Calm,
        Cautious,
        Strained,
        Critical
    }

    public readonly struct AdaptivePacingState
    {
        public readonly PlayerPressureBand PressureBand;
        public readonly float CombinedPressure;
        public readonly float PacingMultiplier;
        public readonly string PrimaryRisk;

        public AdaptivePacingState(
            PlayerPressureBand pressureBand,
            float combinedPressure,
            float pacingMultiplier,
            string primaryRisk)
        {
            PressureBand = pressureBand;
            CombinedPressure = Mathf.Clamp01(combinedPressure);
            PacingMultiplier = Mathf.Clamp(pacingMultiplier, 0.55f, 1.35f);
            PrimaryRisk = primaryRisk ?? "None";
        }
    }

    /// <summary>
    /// Unified adaptive pacing policy that reads live player condition, sea harshness,
    /// encounter pressure, and recent streak to keep the game relentlessly engaging
    /// (pushes harder when thriving, grants a brief tactical breather after severe loss).
    /// </summary>
    public static class GameIntelligencePolicy
    {
        public static AdaptivePacingState EvaluatePacing(
            float hullIntegrityNormalized,
            float fuelNormalized,
            float panicLevel,
            float worldHarshness,
            float creatureThreat,
            int consecutiveEventsPrevented,
            int consecutiveFailures)
        {
            float hullWear = 1f - Sanitize01(hullIntegrityNormalized);
            float fuelWear = 1f - Sanitize01(fuelNormalized);
            float panic = Sanitize01(panicLevel);
            float harshness = Sanitize01(worldHarshness);
            float creature = Sanitize01(creatureThreat);

            float combined = Mathf.Clamp01(
                hullWear * 0.30f +
                fuelWear * 0.12f +
                panic * 0.22f +
                harshness * 0.18f +
                creature * 0.28f);

            PlayerPressureBand band =
                combined >= 0.78f ? PlayerPressureBand.Critical :
                combined >= 0.55f ? PlayerPressureBand.Strained :
                combined >= 0.28f ? PlayerPressureBand.Cautious :
                PlayerPressureBand.Calm;

            // Skilled players who prevent consecutive threats get tougher pacing;
            // players taking repeated unprevented hits get a small rebound breather.
            int wins = consecutiveEventsPrevented > 0 ? consecutiveEventsPrevented : 0;
            int losses = consecutiveFailures > 0 ? consecutiveFailures : 0;
            float pacing = 1.0f + Mathf.Clamp(wins * 0.06f, 0f, 0.35f) - Mathf.Clamp(losses * 0.10f, 0f, 0.35f);
            if (band == PlayerPressureBand.Critical)
                pacing = Mathf.Min(pacing, 0.78f);

            string risk;
            if (hullWear >= 0.65f) risk = "Critical hull integrity";
            else if (creature >= 0.60f) risk = "Active predator threat";
            else if (fuelWear >= 0.80f) risk = "Low fuel margin";
            else if (panic >= 0.70f) risk = "Elevated crew panic";
            else if (harshness >= 0.60f) risk = "Severe sea conditions";
            else risk = "Manageable";

            return new AdaptivePacingState(band, combined, pacing, risk);
        }

        private static float Sanitize01(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) ? Mathf.Clamp01(value) : 0f;
        }
    }
}
