using UnityEngine;

namespace WhereTheSoundingsEnd.World
{
    public enum ArtifactResonanceState
    {
        Calm,
        Humming,
        Unsettled,
        Corrupted
    }

    public readonly struct ArtifactInstabilitySnapshot
    {
        public readonly ArtifactResonanceState State;
        public readonly float Instability;
        public readonly float AcousticEmission;
        public readonly float PanicDelta;
        public readonly float CorruptionBias;

        public ArtifactInstabilitySnapshot(
            ArtifactResonanceState state,
            float instability,
            float acousticEmission,
            float panicDelta,
            float corruptionBias)
        {
            State = state;
            Instability = Mathf.Clamp01(instability);
            AcousticEmission = Mathf.Clamp01(acousticEmission);
            PanicDelta = Mathf.Max(0f, panicDelta);
            CorruptionBias = Mathf.Clamp01(corruptionBias);
        }
    }

    /// <summary>
    /// Gives archival artifacts a living resonance cycle influenced by time of day,
    /// sea disturbance, panic, and regional harshness without altering saved artifact IDs.
    /// </summary>
    public static class ArtifactInstabilityPolicy
    {
        public static ArtifactInstabilitySnapshot Evaluate(
            float hourOfDay,
            float seaDisturbance,
            float panicLevel,
            float harshness)
        {
            float safeHour = IsFinite(hourOfDay) ? Mathf.Repeat(hourOfDay, 24f) : 12f;
            float nightFactor = (safeHour >= 20f || safeHour < 5f) ? 0.25f : 0f;
            float pulse = 0.08f * (0.5f + 0.5f * Mathf.Sin(safeHour * 1.15f));

            float disturbance = IsFinite(seaDisturbance) ? Mathf.Clamp01(seaDisturbance) : 0f;
            float panic = IsFinite(panicLevel) ? Mathf.Clamp01(panicLevel) : 0f;
            float h = IsFinite(harshness) ? Mathf.Clamp01(harshness) : 0f;

            float instability = Mathf.Clamp01(
                nightFactor + pulse + disturbance * 0.28f + panic * 0.30f + h * 0.32f);

            ArtifactResonanceState state =
                instability >= 0.78f ? ArtifactResonanceState.Corrupted :
                instability >= 0.54f ? ArtifactResonanceState.Unsettled :
                instability >= 0.30f ? ArtifactResonanceState.Humming :
                ArtifactResonanceState.Calm;

            float acoustic = state == ArtifactResonanceState.Corrupted ? 0.65f :
                             state == ArtifactResonanceState.Unsettled ? 0.38f :
                             state == ArtifactResonanceState.Humming ? 0.14f : 0f;

            float panicDelta = state == ArtifactResonanceState.Corrupted ? 0.055f :
                               state == ArtifactResonanceState.Unsettled ? 0.022f : 0f;

            return new ArtifactInstabilitySnapshot(state, instability, acoustic, panicDelta, instability * 0.6f);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
