using UnityEngine;

namespace WhereTheSoundingsEnd.World
{
    public enum ImmersionCueKind
    {
        None,
        EngineStrain,
        HullCreak,
        PredatorShadow,
        StormFront,
        EerieSilence,
        LowFuelGutter,
        ArtifactHum
    }

    public readonly struct DynamicAudioMixState
    {
        public readonly float AmbienceVolume;
        public readonly float WindHowlVolume;
        public readonly float HullCreakVolume;
        public readonly float HeartbeatTensionVolume;
        public readonly float LowPassCutoffNormalized;

        public DynamicAudioMixState(
            float ambienceVolume,
            float windHowlVolume,
            float hullCreakVolume,
            float heartbeatTensionVolume,
            float lowPassCutoffNormalized)
        {
            AmbienceVolume = Mathf.Clamp01(ambienceVolume);
            WindHowlVolume = Mathf.Clamp01(windHowlVolume);
            HullCreakVolume = Mathf.Clamp01(hullCreakVolume);
            HeartbeatTensionVolume = Mathf.Clamp01(heartbeatTensionVolume);
            LowPassCutoffNormalized = Mathf.Clamp(lowPassCutoffNormalized, 0.15f, 1.0f);
        }
    }

    public readonly struct ImmersionCueResult
    {
        public readonly ImmersionCueKind Kind;
        public readonly string Text;

        public ImmersionCueResult(ImmersionCueKind kind, string text)
        {
            Kind = kind;
            Text = text ?? string.Empty;
        }

        public bool HasCue => Kind != ImmersionCueKind.None && !string.IsNullOrEmpty(Text);
    }

    /// <summary>
    /// Pure deterministic policy for restrained, diegetic sensory immersion:
    /// dynamic audio mix shaping, subtle fog/light mood tints, and non-repeating
    /// atmospheric micro-cues driven by live vessel, weather, and predator state.
    /// </summary>
    public static class ImmersionCuePolicy
    {
        public static DynamicAudioMixState EvaluateAudioMix(
            float seaDisturbance,
            float harshness,
            float hullIntegrityNormalized,
            float panicLevel,
            float creatureThreat,
            bool isNight)
        {
            float dist = Sanitize01(seaDisturbance);
            float h = Sanitize01(harshness);
            float hullWear = 1f - Sanitize01(hullIntegrityNormalized);
            float panic = Sanitize01(panicLevel);
            float creature = Sanitize01(creatureThreat);

            // Brief acoustic hush when a predator closes in heightens dread.
            float ducking = creature >= 0.65f ? 0.52f : 1.0f;
            float ambience = Mathf.Clamp01((isNight ? 0.58f : 0.78f) * ducking);
            float wind = Mathf.Clamp01((dist * 0.60f + h * 0.45f) * (creature >= 0.75f ? 0.45f : 1.0f));
            float creak = Mathf.Clamp01(hullWear * 0.65f + dist * 0.30f);
            float heartbeat = Mathf.Clamp01(creature * 0.65f + panic * 0.35f + (hullWear >= 0.65f ? 0.20f : 0f));
            float cutoff = Mathf.Clamp(1.0f - (panic * 0.45f + creature * 0.35f), 0.18f, 1.0f);

            return new DynamicAudioMixState(ambience, wind, creak, heartbeat, cutoff);
        }

        public static ImmersionCueResult SelectCue(
            float hullIntegrityNormalized,
            float fuelNormalized,
            float engineConditionNormalized,
            float creatureThreat,
            float harshness,
            float seaDisturbance,
            bool artifactCorrupted,
            ImmersionCueKind previousCue)
        {
            float hullWear = 1f - Sanitize01(hullIntegrityNormalized);
            float fuel = Sanitize01(fuelNormalized);
            float engineWear = 1f - Sanitize01(engineConditionNormalized);
            float creature = Sanitize01(creatureThreat);
            float h = Sanitize01(harshness);
            float dist = Sanitize01(seaDisturbance);

            if (creature >= 0.62f && previousCue != ImmersionCueKind.PredatorShadow)
                return new ImmersionCueResult(ImmersionCueKind.PredatorShadow, "[something heavy moves parallel beneath the wake]");
            if (creature >= 0.40f && dist < 0.35f && previousCue != ImmersionCueKind.EerieSilence)
                return new ImmersionCueResult(ImmersionCueKind.EerieSilence, "[the swell holds its breath around the hull]");
            if (hullWear >= 0.55f && previousCue != ImmersionCueKind.HullCreak)
                return new ImmersionCueResult(ImmersionCueKind.HullCreak, "[wet timber answers every wave with a long creak]");
            if (fuel <= 0.18f && previousCue != ImmersionCueKind.LowFuelGutter)
                return new ImmersionCueResult(ImmersionCueKind.LowFuelGutter, "[the tank gauge ticks near empty — every knot counts]");
            if (engineWear >= 0.50f && previousCue != ImmersionCueKind.EngineStrain)
                return new ImmersionCueResult(ImmersionCueKind.EngineStrain, "[the diesel stutters, then catches a beat late]");
            if (artifactCorrupted && previousCue != ImmersionCueKind.ArtifactHum)
                return new ImmersionCueResult(ImmersionCueKind.ArtifactHum, "[the recovered chart case hums softly against the deck]");
            if ((h >= 0.60f || dist >= 0.65f) && previousCue != ImmersionCueKind.StormFront)
                return new ImmersionCueResult(ImmersionCueKind.StormFront, "[cold spray stings the wheelhouse glass]");

            return new ImmersionCueResult(ImmersionCueKind.None, string.Empty);
        }

        private static float Sanitize01(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) ? Mathf.Clamp01(value) : 0f;
        }
    }
}
