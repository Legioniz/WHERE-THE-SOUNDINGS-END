using UnityEngine;

namespace WhereTheSoundingsEnd.World
{
    public readonly struct SurfaceWeatheringState
    {
        public readonly float Wetness;
        public readonly float SaltCrust;
        public readonly float RustCreep;
        public readonly float HullScarring;
        public readonly float BarnacleFouling;

        public SurfaceWeatheringState(
            float wetness,
            float saltCrust,
            float rustCreep,
            float hullScarring,
            float barnacleFouling)
        {
            Wetness = Mathf.Clamp01(wetness);
            SaltCrust = Mathf.Clamp01(saltCrust);
            RustCreep = Mathf.Clamp01(rustCreep);
            HullScarring = Mathf.Clamp01(hullScarring);
            BarnacleFouling = Mathf.Clamp01(barnacleFouling);
        }
    }

    /// <summary>
    /// Deterministic smart weathering state driven by voyage age, fog/spray exposure,
    /// hull/engine wear, and regional harshness.
    /// </summary>
    public static class SmartWeatheringPolicy
    {
        public static SurfaceWeatheringState Evaluate(
            int dayNumber,
            float fogPressure,
            float seaDisturbance,
            float hullIntegrityNormalized,
            float engineConditionNormalized,
            float harshness)
        {
            float days = Mathf.Max(0f, dayNumber - 1f);
            float ageFactor = Mathf.Clamp01(days / 14f);
            float fog = Sanitize01(fogPressure);
            float dist = Sanitize01(seaDisturbance);
            float hullWear = 1f - Sanitize01(hullIntegrityNormalized);
            float engineWear = 1f - Sanitize01(engineConditionNormalized);
            float h = Sanitize01(harshness);

            float wetness = Mathf.Clamp01(0.18f + fog * 0.55f + dist * 0.35f + h * 0.15f);
            float saltCrust = Mathf.Clamp01(ageFactor * 0.45f + dist * 0.30f + h * 0.25f - fog * 0.12f);
            float rustCreep = Mathf.Clamp01(ageFactor * 0.40f + engineWear * 0.42f + hullWear * 0.25f);
            float hullScarring = Mathf.Clamp01(hullWear * 0.85f + h * 0.15f);
            float barnacles = Mathf.Clamp01(ageFactor * 0.65f + (1f - dist) * 0.10f);

            return new SurfaceWeatheringState(wetness, saltCrust, rustCreep, hullScarring, barnacles);
        }

        private static float Sanitize01(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) ? Mathf.Clamp01(value) : 0f;
        }
    }

    public readonly struct MaritimeDetailProfile
    {
        public readonly float WakeFoamIntensity;
        public readonly float BowSprayIntensity;
        public readonly float LanternFlickerStrength;
        public readonly float DistantMistOpacity;
        public readonly float PropDetailDensity;

        public MaritimeDetailProfile(
            float wakeFoamIntensity,
            float bowSprayIntensity,
            float lanternFlickerStrength,
            float distantMistOpacity,
            float propDetailDensity)
        {
            WakeFoamIntensity = Mathf.Clamp01(wakeFoamIntensity);
            BowSprayIntensity = Mathf.Clamp01(bowSprayIntensity);
            LanternFlickerStrength = Mathf.Clamp01(lanternFlickerStrength);
            DistantMistOpacity = Mathf.Clamp01(distantMistOpacity);
            PropDetailDensity = Mathf.Clamp01(propDetailDensity);
        }
    }

    /// <summary>
    /// Scales visual detail cues (wake foam, bow spray, lantern flicker, mist density)
    /// smoothly with speed, weather, night, and camera distance.
    /// </summary>
    public static class EnvironmentalDetailPolicy
    {
        public static MaritimeDetailProfile Evaluate(
            float speedRatio,
            float seaDisturbance,
            float fogPressure,
            bool isNight,
            float cameraDistanceMeters)
        {
            float speed = Sanitize01(speedRatio);
            float dist = Sanitize01(seaDisturbance);
            float fog = Sanitize01(fogPressure);
            float camDist = !float.IsNaN(cameraDistanceMeters) && !float.IsInfinity(cameraDistanceMeters)
                ? Mathf.Max(0f, cameraDistanceMeters)
                : 50f;

            float lodFactor = 1f - Mathf.Clamp01((camDist - 40f) / 160f) * 0.65f;
            float wakeFoam = Mathf.Clamp01((speed * 0.85f + dist * 0.25f) * lodFactor);
            float bowSpray = Mathf.Clamp01((speed * 0.65f + dist * 0.55f - 0.15f) * lodFactor);
            float flicker = Mathf.Clamp01((isNight ? 0.35f : 0.08f) + dist * 0.45f + fog * 0.15f);
            float mist = Mathf.Clamp01(fog * 0.72f + (isNight ? 0.18f : 0.04f));

            return new MaritimeDetailProfile(wakeFoam, bowSpray, flicker, mist, lodFactor);
        }

        private static float Sanitize01(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) ? Mathf.Clamp01(value) : 0f;
        }
    }

    /// <summary>
    /// Deterministic procedural animation curves for vessel sway, lantern swing,
    /// buoy bobbing, and creature undulation with reduced-motion scaling.
    /// </summary>
    public static class MaritimeAnimationPolicy
    {
        public static float CalculateBuoyBob(float timeSeconds, float seaDisturbance, float phaseOffset, bool reducedMotion)
        {
            if (reducedMotion) return 0f;
            float amp = Mathf.Lerp(0.08f, 0.42f, Sanitize01(seaDisturbance));
            float freq = Mathf.Lerp(1.1f, 2.2f, Sanitize01(seaDisturbance));
            return Mathf.Sin(timeSeconds * freq + phaseOffset) * amp;
        }

        public static float CalculateLanternSwingDegrees(float timeSeconds, float windStrength, bool reducedMotion)
        {
            float amp = Mathf.Lerp(1.5f, 14f, Sanitize01(windStrength));
            if (reducedMotion) amp *= 0.2f;
            return Mathf.Sin(timeSeconds * 1.85f) * amp;
        }

        public static float CalculateCreatureSwimWave(float timeSeconds, float normalizedSpeed, float segmentIndex, bool reducedMotion)
        {
            float speed = Sanitize01(normalizedSpeed);
            float freq = Mathf.Lerp(1.4f, 4.8f, speed);
            float amp = Mathf.Lerp(0.10f, 0.38f, speed);
            if (reducedMotion) amp *= 0.35f;
            return Mathf.Sin(timeSeconds * freq - segmentIndex * 0.65f) * amp;
        }

        private static float Sanitize01(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) ? Mathf.Clamp01(value) : 0f;
        }
    }
}
