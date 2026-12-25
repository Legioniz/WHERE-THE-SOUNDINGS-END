using UnityEngine;

namespace WhereTheSoundingsEnd.Core
{
    /// <summary>
    /// Non-persisted RNG helper exclusively for cosmetic VFX scatter (e.g., bird positions,
    /// particle offsets). Never use for gameplay outcomes, loot, weather, or incidents so
    /// visual changes can never perturb simulation streams.
    /// </summary>
    public static class VisualRandom
    {
        public static float Range(float minInclusive, float maxInclusive)
        {
            return Random.Range(minInclusive, maxInclusive);
        }

        public static float Value => Random.value;
    }

    /// <summary>
    /// Pure bounded bad-luck-protection (pity) helper for dry streaks.
    /// Probability stays strictly within [baseProbability, maxProbability].
    /// </summary>
    public static class PityCounterPolicy
    {
        public static float CalculateEffectiveProbability(
            float baseProbability,
            int consecutiveMisses,
            float bonusPerMiss,
            float maxProbability)
        {
            if (float.IsNaN(baseProbability) || float.IsInfinity(baseProbability) ||
                float.IsNaN(bonusPerMiss) || float.IsInfinity(bonusPerMiss) ||
                float.IsNaN(maxProbability) || float.IsInfinity(maxProbability))
            {
                return 0f;
            }

            float clampedBase = Mathf.Clamp01(baseProbability);
            float clampedMax = Mathf.Clamp(maxProbability, clampedBase, 1f);
            int misses = consecutiveMisses > 0 ? consecutiveMisses : 0;
            float bonus = Mathf.Max(0f, bonusPerMiss) * misses;
            return Mathf.Clamp(clampedBase + bonus, clampedBase, clampedMax);
        }

        public static float CalculateWaitMultiplier(int consecutiveDryCasts, float reductionPerMiss = 0.08f, float minimumMultiplier = 0.55f)
        {
            if (consecutiveDryCasts <= 0) return 1f;
            float safeReduction = Mathf.Max(0f, reductionPerMiss);
            float safeMin = Mathf.Clamp(minimumMultiplier, 0.1f, 1f);
            return Mathf.Max(safeMin, 1f - consecutiveDryCasts * safeReduction);
        }
    }
}
