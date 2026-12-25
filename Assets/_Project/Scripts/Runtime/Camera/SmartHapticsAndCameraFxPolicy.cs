using UnityEngine;

namespace WhereTheSoundingsEnd.CameraSystem
{
    public readonly struct HapticOutput
    {
        public readonly float LowFrequency;
        public readonly float HighFrequency;

        public HapticOutput(float lowFrequency, float highFrequency)
        {
            LowFrequency = Mathf.Clamp01(lowFrequency);
            HighFrequency = Mathf.Clamp01(highFrequency);
        }

        public bool IsActive => LowFrequency > 0.001f || HighFrequency > 0.001f;
    }

    public readonly struct CameraScreenEffectState
    {
        public readonly float VignetteIntensity;
        public readonly float ChromaticShift;
        public readonly float Desaturation;
        public readonly float GrainIntensity;
        public readonly float ColdTintBlend;
        public readonly float StormShakeIntensity;

        public CameraScreenEffectState(
            float vignetteIntensity,
            float chromaticShift,
            float desaturation,
            float grainIntensity,
            float coldTintBlend,
            float stormShakeIntensity)
        {
            VignetteIntensity = Mathf.Clamp01(vignetteIntensity);
            ChromaticShift = Mathf.Clamp01(chromaticShift);
            Desaturation = Mathf.Clamp01(desaturation);
            GrainIntensity = Mathf.Clamp01(grainIntensity);
            ColdTintBlend = Mathf.Clamp01(coldTintBlend);
            StormShakeIntensity = Mathf.Clamp01(stormShakeIntensity);
        }
    }

    /// <summary>
    /// Pure deterministic mixer for controller haptics and screen/camera atmosphere effects
    /// driven by weather, sea disturbance, hull damage, panic, and nearby creature encounters.
    /// Respects hapticsEnabled, intensityScale, and reducedMotion accessibility controls.
    /// </summary>
    public static class SmartHapticsAndCameraFxPolicy
    {
        public static HapticOutput EvaluateHaptics(
            float engineLoad,
            float seaDisturbance,
            float creatureProximityThreat,
            float hazardIntensity,
            float impactPulse,
            bool hapticsEnabled,
            float intensityScale = 1.0f)
        {
            if (!hapticsEnabled)
                return new HapticOutput(0f, 0f);

            float scale = IsFinite(intensityScale) ? Mathf.Clamp(intensityScale, 0f, 1.5f) : 1f;
            if (scale <= 0.001f)
                return new HapticOutput(0f, 0f);

            float engine = Sanitize01(engineLoad);
            float sea = Sanitize01(seaDisturbance);
            float creature = Sanitize01(creatureProximityThreat);
            float hazard = Sanitize01(hazardIntensity);
            float impact = Sanitize01(impactPulse);

            // Low motor carries hull thud, sea chop, engine rumble, and deep predator heartbeat.
            float low = (engine * 0.14f + sea * 0.24f + creature * 0.42f + hazard * 0.35f + impact * 0.90f) * scale;
            // High motor carries sharp scrape, thermal/corrosive hazard buzz, and impact snap.
            float high = (sea * 0.08f + creature * 0.22f + hazard * 0.55f + impact * 0.85f) * scale;

            return new HapticOutput(low, high);
        }

        public static CameraScreenEffectState EvaluateScreenEffects(
            float fogPressure,
            float seaDisturbance,
            float panicLevel,
            float hullIntegrityNormalized,
            float creatureProximityThreat,
            bool isNight,
            bool reducedMotion)
        {
            float fog = Sanitize01(fogPressure);
            float sea = Sanitize01(seaDisturbance);
            float panic = Sanitize01(panicLevel);
            float hullWear = 1f - Sanitize01(hullIntegrityNormalized);
            float creature = Sanitize01(creatureProximityThreat);

            float vignette = Mathf.Clamp01(0.10f + panic * 0.42f + creature * 0.32f + hullWear * 0.24f + (isNight ? 0.12f : 0f));
            float chromatic = reducedMotion
                ? 0f
                : Mathf.Clamp01(panic * 0.28f + creature * 0.45f + hullWear * 0.20f);
            float desaturation = Mathf.Clamp01(fog * 0.32f + panic * 0.35f + (isNight ? 0.15f : 0f));
            float grain = Mathf.Clamp01(fog * 0.20f + panic * 0.38f + (isNight ? 0.14f : 0f));
            float coldTint = Mathf.Clamp01(fog * 0.35f + (isNight ? 0.30f : 0f) + creature * 0.22f);
            float shake = reducedMotion
                ? 0f
                : Mathf.Clamp01(sea * 0.42f + creature * 0.38f + hullWear * 0.22f);

            return new CameraScreenEffectState(vignette, chromatic, desaturation, grain, coldTint, shake);
        }

        public static float CalculateCreatureThreatFactor(float distanceMeters, float maxDetectionRange, float moodThreat01)
        {
            if (!IsFinite(distanceMeters) || !IsFinite(maxDetectionRange) || maxDetectionRange <= 0.1f)
                return 0f;
            float proximity = 1f - Mathf.Clamp01(Mathf.Max(0f, distanceMeters) / maxDetectionRange);
            return Mathf.Clamp01(proximity * Sanitize01(moodThreat01));
        }

        private static float Sanitize01(float value)
        {
            return IsFinite(value) ? Mathf.Clamp01(value) : 0f;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
