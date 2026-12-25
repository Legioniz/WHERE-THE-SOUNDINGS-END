using UnityEngine;
using WhereTheSoundingsEnd.Core;

namespace WhereTheSoundingsEnd.World
{
    /// <summary>
    /// Keeps rare unexplained warning cues separate from ordinary incident selection.
    /// The cue is atmospheric only and must never communicate a location or action.
    /// </summary>
    public static class UnexplainedWarningPolicy
    {
        public const float Probability = 0.055f;

        public static bool ShouldTrigger(float roll)
        {
            return !float.IsNaN(roll) && !float.IsInfinity(roll) &&
                   roll >= 0f && roll < Probability;
        }

        public static bool ShouldTriggerWithPity(
            float roll,
            int consecutiveMisses,
            float bonusPerMiss = 0.015f,
            float maxProbability = 0.16f)
        {
            if (float.IsNaN(roll) || float.IsInfinity(roll) || roll < 0f)
                return false;

            float effective = PityCounterPolicy.CalculateEffectiveProbability(
                Probability, consecutiveMisses, bonusPerMiss, maxProbability);
            return roll < effective;
        }

        public static float RemapIncidentRoll(float roll)
        {
            if (float.IsNaN(roll) || float.IsInfinity(roll))
                return 0f;

            return Mathf.Clamp01((roll - Probability) / (1f - Probability));
        }
    }
}
