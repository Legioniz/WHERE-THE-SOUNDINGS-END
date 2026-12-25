using System;
using UnityEngine;

namespace WhereTheSoundingsEnd.World
{
    public enum UnsettlingVfxTier
    {
        None = 0,
        Minor = 1,
        Moderate = 2,
        Major = 3,
        Abyssal = 4
    }

    public readonly struct UnsettlingVfxFrameState
    {
        public readonly UnsettlingVfxTier Tier;
        public readonly float CombinedScore01;

        // Minor elements (always subtle, atmospheric)
        public readonly float VignetteAlpha;
        public readonly float GrainAlpha;
        public readonly float LensMistAlpha;

        // Moderate elements (building unease)
        public readonly float EdgeFrostAlpha;
        public readonly float DreadPulse01;
        public readonly float CyanShimmerAlpha;

        // Major elements (rare, restrained high-tension peaks)
        public readonly float StaticTearAlpha;
        public readonly float LightningFlashAlpha;
        public readonly float LanternFlickerMultiplier;
        public readonly float ChromaticSplitNormalized;

        public UnsettlingVfxFrameState(
            UnsettlingVfxTier tier,
            float combinedScore01,
            float vignetteAlpha,
            float grainAlpha,
            float lensMistAlpha,
            float edgeFrostAlpha,
            float dreadPulse01,
            float cyanShimmerAlpha,
            float staticTearAlpha,
            float lightningFlashAlpha,
            float lanternFlickerMultiplier,
            float chromaticSplitNormalized)
        {
            Tier = tier;
            CombinedScore01 = Clamp01Finite(combinedScore01);
            VignetteAlpha = Clamp01Finite(vignetteAlpha);
            GrainAlpha = Clamp01Finite(grainAlpha);
            LensMistAlpha = Clamp01Finite(lensMistAlpha);
            EdgeFrostAlpha = Clamp01Finite(edgeFrostAlpha);
            DreadPulse01 = Clamp01Finite(dreadPulse01);
            CyanShimmerAlpha = Clamp01Finite(cyanShimmerAlpha);
            StaticTearAlpha = Clamp01Finite(staticTearAlpha);
            LightningFlashAlpha = Clamp01Finite(lightningFlashAlpha);
            LanternFlickerMultiplier = Mathf.Clamp(IsFinite(lanternFlickerMultiplier) ? lanternFlickerMultiplier : 1f, 0.45f, 1f);
            ChromaticSplitNormalized = Clamp01Finite(chromaticSplitNormalized);
        }

        private static bool IsFinite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
        private static float Clamp01Finite(float v) => IsFinite(v) ? Mathf.Clamp01(v) : 0f;
    }

    /// <summary>
    /// Pure deterministic policy driving minor-to-major unsettling visual effects:
    /// vignette, salt-mist grain, cold lens frost, dread pulse, cyan anomaly shimmer,
    /// radio static tear bands, restrained distant lightning flashes, and lantern flicker.
    /// Honors ReducedMotion by suppressing sharp flashes, flicker, and chromatic split.
    /// </summary>
    public static class UnsettlingVfxPolicy
    {
        private static readonly string[] MinorCues =
        {
            "Moisture gathers along the wheelhouse glass.",
            "The wake flattens for a breath before curling back.",
            "A cold draft slides across the floorboards.",
            "The lantern glass ticks softly in the damp air."
        };

        private static readonly string[] ModerateCues =
        {
            "Frost feathers at the corners of the porthole.",
            "The harbour behind you seems further than it should.",
            "Something beneath the hull shifts against the keel wash.",
            "The rigging hums a note lower than the wind."
        };

        private static readonly string[] MajorCues =
        {
            "Every compass shadow tilts toward open water.",
            "Pale light pulses briefly beneath the surface skin.",
            "The air smells of rusted iron and deep silt.",
            "Your own reflection lags a fraction behind the roll."
        };

        public static UnsettlingVfxTier ClassifyTier(float combinedScore01)
        {
            float s = Clamp01Finite(combinedScore01);
            if (s < 0.08f) return UnsettlingVfxTier.None;
            if (s < 0.30f) return UnsettlingVfxTier.Minor;
            if (s < 0.56f) return UnsettlingVfxTier.Moderate;
            if (s < 0.80f) return UnsettlingVfxTier.Major;
            return UnsettlingVfxTier.Abyssal;
        }

        public static string GetTierLabel(UnsettlingVfxTier tier)
        {
            switch (tier)
            {
                case UnsettlingVfxTier.None: return "Calm";
                case UnsettlingVfxTier.Minor: return "Uneasy";
                case UnsettlingVfxTier.Moderate: return "Disturbed";
                case UnsettlingVfxTier.Major: return "Harrowing";
                case UnsettlingVfxTier.Abyssal: return "Abyssal";
                default: return "Calm";
            }
        }

        public static UnsettlingVfxFrameState EvaluateState(
            float panic01,
            float dread01,
            float anomalyIntensity01,
            float stormIntensity01,
            float radioStatic01,
            float temperatureDropCelsius,
            float timeSeconds,
            bool isNight,
            bool reducedMotion)
        {
            float panic = Clamp01Finite(panic01);
            float dread = Clamp01Finite(dread01);
            float anomaly = Clamp01Finite(anomalyIntensity01);
            float storm = Clamp01Finite(stormIntensity01);
            float radio = Clamp01Finite(radioStatic01);
            float tempDrop = IsFinite(temperatureDropCelsius) ? Mathf.Max(0f, -temperatureDropCelsius) : 0f;
            float t = IsFinite(timeSeconds) ? timeSeconds : 0f;

            float combined = Clamp01Finite(
                panic * 0.30f +
                dread * 0.30f +
                anomaly * 0.22f +
                storm * 0.14f +
                (isNight ? 0.12f : 0f));

            UnsettlingVfxTier tier = ClassifyTier(combined);

            // Minor atmospheric layers
            float vignette = Mathf.Lerp(0.06f, 0.52f, combined) + (isNight ? 0.08f : 0f);
            float grain = Mathf.Lerp(0.02f, 0.16f, combined);
            float lensMist = Mathf.Clamp01(storm * 0.22f + (isNight ? 0.06f : 0.02f));

            // Moderate layers
            float frostFromTemp = Mathf.Clamp01(tempDrop / 7.5f) * 0.45f;
            float edgeFrost = Mathf.Clamp01(frostFromTemp + Mathf.Max(0f, dread - 0.30f) * 0.25f);
            float pulseWave = (Mathf.Sin(t * Mathf.Lerp(0.9f, 2.2f, combined)) * 0.5f) + 0.5f;
            float dreadPulse = combined >= 0.28f ? pulseWave * Mathf.Clamp01((combined - 0.25f) * 1.15f) : 0f;
            float cyanShimmer = anomaly >= 0.20f ? anomaly * 0.18f * (0.65f + 0.35f * Mathf.Sin(t * 1.7f)) : 0f;

            // Major layers
            float staticTear = radio >= 0.25f ? Mathf.Clamp01(radio * 0.28f) : 0f;

            // Rare distant cold lightning flash strictly during severe storms / major dread
            float lightning = 0f;
            if (!reducedMotion && (storm >= 0.55f || tier >= UnsettlingVfxTier.Major))
            {
                float hash = Mathf.Abs(Mathf.Sin(Mathf.Floor(t * 0.35f) * 127.1f + 311.7f));
                float window = Mathf.Repeat(t * 0.35f, 1f);
                if (hash > 0.90f && window < 0.09f)
                    lightning = (1f - window / 0.09f) * Mathf.Clamp01(0.18f + storm * 0.22f);
            }

            float flicker = 1f;
            if (!reducedMotion && tier >= UnsettlingVfxTier.Moderate)
            {
                float flickerWave = Mathf.Sin(t * 13.7f) * Mathf.Sin(t * 4.3f);
                flicker = Mathf.Clamp(1f - Mathf.Max(0f, flickerWave) * combined * 0.32f, 0.55f, 1f);
            }

            float chromatic = reducedMotion
                ? 0f
                : Mathf.Clamp01(Mathf.Max(0f, combined - 0.45f) * 1.35f);

            return new UnsettlingVfxFrameState(
                tier,
                combined,
                Mathf.Clamp01(vignette),
                Mathf.Clamp01(grain),
                lensMist,
                edgeFrost,
                dreadPulse,
                cyanShimmer,
                staticTear,
                lightning,
                flicker,
                chromatic);
        }

        public static string SelectAtmosphereWhisper(int seedIndex, UnsettlingVfxTier tier)
        {
            string[] pool;
            if (tier >= UnsettlingVfxTier.Major) pool = MajorCues;
            else if (tier == UnsettlingVfxTier.Moderate) pool = ModerateCues;
            else pool = MinorCues;

            int idx = (int)(((long)Math.Abs((long)seedIndex)) % pool.Length);
            return pool[idx];
        }

        private static bool IsFinite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
        private static float Clamp01Finite(float v) => IsFinite(v) ? Mathf.Clamp01(v) : 0f;
    }
}
