using UnityEngine;

namespace WhereTheSoundingsEnd.Boat
{
    public enum HelmCountermeasureMode
    {
        Normal,
        SilentRunning,
        AnchorHeaveTo,
        BilgePump
    }

    public readonly struct BoatLoadModifiers
    {
        public readonly float AccelerationMultiplier;
        public readonly float MaxSpeedMultiplier;
        public readonly float TurnAuthorityMultiplier;
        public readonly float AddedDraftMeters;

        public BoatLoadModifiers(
            float accelerationMultiplier,
            float maxSpeedMultiplier,
            float turnAuthorityMultiplier,
            float addedDraftMeters)
        {
            AccelerationMultiplier = accelerationMultiplier;
            MaxSpeedMultiplier = maxSpeedMultiplier;
            TurnAuthorityMultiplier = turnAuthorityMultiplier;
            AddedDraftMeters = addedDraftMeters;
        }
    }

    /// <summary>
    /// Pure deterministic modifiers for cargo-weight handling, storm/squall crosswind drift,
    /// and active helm countermeasures (silent running, anchor heave-to, bilge pumping).
    /// </summary>
    public static class BoatLoadAndCountermeasurePolicy
    {
        public static BoatLoadModifiers CalculateLoadModifiers(int cargoCount, int maxReferenceCargo = 16)
        {
            int safeCount = cargoCount > 0 ? cargoCount : 0;
            int safeRef = maxReferenceCargo > 0 ? maxReferenceCargo : 16;
            float loadRatio = Mathf.Clamp01(safeCount / (float)safeRef);

            float accelMult = Mathf.Lerp(1.0f, 0.72f, loadRatio);
            float maxSpeedMult = Mathf.Lerp(1.0f, 0.80f, loadRatio);
            float turnMult = Mathf.Lerp(1.0f, 0.78f, loadRatio);
            float addedDraft = Mathf.Lerp(0.0f, 0.16f, loadRatio);

            return new BoatLoadModifiers(accelMult, maxSpeedMult, turnMult, addedDraft);
        }

        public static float GetThrottleCapForMode(HelmCountermeasureMode mode)
        {
            switch (mode)
            {
                case HelmCountermeasureMode.SilentRunning: return 0.38f;
                case HelmCountermeasureMode.AnchorHeaveTo: return 0.0f;
                case HelmCountermeasureMode.BilgePump: return 0.55f;
                default: return 1.0f;
            }
        }

        public static float GetAcousticNoiseMultiplier(HelmCountermeasureMode mode)
        {
            switch (mode)
            {
                case HelmCountermeasureMode.SilentRunning: return 0.25f;
                case HelmCountermeasureMode.AnchorHeaveTo: return 0.15f;
                case HelmCountermeasureMode.BilgePump: return 1.25f;
                default: return 1.0f;
            }
        }

        public static Vector3 CalculateCrosswindAcceleration(
            Vector3 windDirection,
            float harshness,
            float weatherFogPressure,
            HelmCountermeasureMode mode)
        {
            float h = IsFinite(harshness) ? Mathf.Clamp01(harshness) : 0f;
            float fog = IsFinite(weatherFogPressure) ? Mathf.Clamp01(weatherFogPressure) : 0f;
            Vector3 flat = new Vector3(windDirection.x, 0f, windDirection.z);
            if (!IsFinite(flat.sqrMagnitude) || flat.sqrMagnitude <= 0.0001f)
                return Vector3.zero;

            float strength = (h * 0.55f + fog * 0.35f);
            if (mode == HelmCountermeasureMode.AnchorHeaveTo)
                strength *= 0.20f;

            return flat.normalized * strength;
        }

        public static string GetLoadBandLabel(float loadRatio)
        {
            if (!IsFinite(loadRatio))
                return "Trim & Light";

            float clamped = Mathf.Max(0f, loadRatio);
            if (clamped < 0.25f) return "Trim & Light";
            if (clamped < 0.60f) return "Working Load";
            if (clamped < 0.90f) return "Heavy Hold";
            return "Overloaded";
        }

        public static float CalculateCountermeasureEffectiveness(float seaDisturbance01, float hullIntegrity01)
        {
            float disturbance = IsFinite(seaDisturbance01) ? Mathf.Clamp01(seaDisturbance01) : 0f;
            float integrity = IsFinite(hullIntegrity01) ? Mathf.Clamp01(hullIntegrity01) : 0f;

            float seaFactor = Mathf.Lerp(1.0f, 0.45f, disturbance);
            float hullFactor = Mathf.Lerp(0.35f, 1.0f, integrity);
            return Mathf.Clamp01(seaFactor * hullFactor);
        }

        public static string FormatBoatHandlingSummary(float loadRatio, float speedMultiplier, float turnMultiplier)
        {
            float safeLoad = IsFinite(loadRatio) ? Mathf.Max(0f, loadRatio) : 0f;
            float safeSpeed = IsFinite(speedMultiplier) ? Mathf.Clamp01(speedMultiplier) : 0f;
            float safeTurn = IsFinite(turnMultiplier) ? Mathf.Clamp01(turnMultiplier) : 0f;

            return GetLoadBandLabel(safeLoad) +
                " | SPD " + Mathf.RoundToInt(safeSpeed * 100f) + "%" +
                " | HELM " + Mathf.RoundToInt(safeTurn * 100f) + "%";
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
