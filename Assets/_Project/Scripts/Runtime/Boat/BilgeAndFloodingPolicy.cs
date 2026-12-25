using UnityEngine;

namespace WhereTheSoundingsEnd.Boat
{
    /// <summary>
    /// Pure deterministic policy for hull water ingress, bilge pumping,
    /// waterlogged speed penalties, and severity classification.
    /// </summary>
    public static class BilgeAndFloodingPolicy
    {
        public const float DefaultPumpRatePerSecond = 0.14f;
        public const float DamageLeakThreshold01 = 0.75f;
        public const float MinSpeedMultiplier = 0.58f;
        public const float WarningThreshold01 = 0.35f;

        private const float MaxStormSprayIngressPerSecond = 0.004f;
        private const float CalmBreachIngressPerSecond = 0.015f;
        private const float StormBreachIngressPerSecond = 0.19f;

        public static float CalculateWaterIngressPerSecond(float hullIntegrity01, float stormIntensity01)
        {
            float hull = IsFinite(hullIntegrity01) ? Mathf.Clamp01(hullIntegrity01) : 1f;
            float storm = IsFinite(stormIntensity01) ? Mathf.Clamp01(stormIntensity01) : 0f;

            // Intact hulls take zero water in calm seas and negligible spray in storms.
            float sprayIngress = storm * storm * MaxStormSprayIngressPerSecond;

            float breachIngress = 0f;
            if (hull < DamageLeakThreshold01)
            {
                float breachSeverity = Mathf.Clamp01((DamageLeakThreshold01 - hull) / DamageLeakThreshold01);
                float weatherScale = Mathf.Lerp(CalmBreachIngressPerSecond, StormBreachIngressPerSecond, storm);
                breachIngress = breachSeverity * breachSeverity * weatherScale;
            }

            float total = sprayIngress + breachIngress;
            return IsFinite(total) && total > 0f ? total : 0f;
        }

        public static float AdvanceBilgeLevel(
            float currentLevel01,
            float deltaSeconds,
            float ingressPerSec,
            bool pumpActive,
            float pumpRatePerSec = DefaultPumpRatePerSecond)
        {
            float current = IsFinite(currentLevel01) ? Mathf.Clamp01(currentLevel01) : 0f;
            if (!IsFinite(deltaSeconds) || deltaSeconds <= 0f)
                return current;

            float ingress = IsFinite(ingressPerSec) && ingressPerSec > 0f ? ingressPerSec : 0f;
            float pump = pumpActive && IsFinite(pumpRatePerSec) && pumpRatePerSec > 0f ? pumpRatePerSec : 0f;

            float next = current + (ingress - pump) * deltaSeconds;
            if (!IsFinite(next))
                return current;

            return Mathf.Clamp01(next);
        }

        public static float CalculateSpeedPenaltyMultiplier(float bilgeLevel01)
        {
            float level = IsFinite(bilgeLevel01) ? Mathf.Clamp01(bilgeLevel01) : 0f;
            return Mathf.SmoothStep(1.0f, MinSpeedMultiplier, level);
        }

        public static string GetBilgeSeverityLabel(float bilgeLevel01)
        {
            float level = IsFinite(bilgeLevel01) ? Mathf.Clamp01(bilgeLevel01) : 0f;
            if (level < 0.05f) return "DRY";
            if (level < WarningThreshold01) return "DAMP";
            if (level < 0.70f) return "TAKING WATER";
            return "CRITICAL FLOOD";
        }

        public static bool ShouldShowBilgeWarning(float bilgeLevel01)
        {
            if (!IsFinite(bilgeLevel01))
                return false;

            return Mathf.Clamp01(bilgeLevel01) >= WarningThreshold01;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
