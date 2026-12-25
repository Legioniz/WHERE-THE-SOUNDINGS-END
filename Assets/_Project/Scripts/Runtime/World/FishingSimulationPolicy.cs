using UnityEngine;
using WhereTheSoundingsEnd.Inventory;

namespace WhereTheSoundingsEnd.World
{
    /// <summary>Deterministic rules shared by the fishing runtime and Edit Mode tests.</summary>
    public static class FishingSimulationPolicy
    {
        public static bool IsTechniqueCompatible(FishPreferredTechnique preferred, FishingTechnique actual)
        {
            return preferred == FishPreferredTechnique.Any ||
                   (int)preferred == (int)actual + 1;
        }

        public static float CalculateAberrationChance(float panicLevel, float seaDisturbance)
        {
            float panic = Mathf.Clamp01(panicLevel);
            float disturbance = Mathf.Clamp01(seaDisturbance);
            return Mathf.Clamp(0.025f + panic * 0.22f + disturbance * 0.08f, 0.025f, 0.325f);
        }

        /// <summary>
        /// Converts a per-second event rate into a frame-duration probability using the
        /// exponential survival model. Splitting a time interval across frames preserves
        /// the same cumulative event probability.
        /// </summary>
        public static float CalculateEventChance(float eventsPerSecond, float deltaSeconds)
        {
            if (eventsPerSecond <= 0f || deltaSeconds <= 0f) return 0f;
            return Mathf.Clamp01(1f - Mathf.Exp(-eventsPerSecond * deltaSeconds));
        }

        /// <summary>Returns a relative candidate weight, not an absolute percentage.</summary>
        public static float CalculateCandidateWeight(
            float population, bool techniqueMatches, bool baitMatches, bool isAberrant)
        {
            if (population <= 0f) return 0f;
            float weight = population;
            if (!techniqueMatches) weight *= 0.35f;
            if (!baitMatches) weight *= 0.28f;
            if (isAberrant) weight *= 0.15f;
            return weight;
        }

        /// <summary>
        /// Converts an audible event into local ecological disturbance. Loudness and distance
        /// are bounded so a distant or quiet signal cannot empty a fishing ground.
        /// </summary>
        public static float CalculateAcousticDisturbanceGain(float loudness, float distance, float effectiveRadius)
        {
            if (effectiveRadius <= 0f || distance < 0f || distance > effectiveRadius) return 0f;
            float proximity = 1f - Mathf.Clamp01(distance / effectiveRadius);
            return Mathf.Clamp01(loudness) * proximity * 0.22f;
        }

        /// <summary>Exponential half-life decay; independent of frame rate.</summary>
        public static float DecayDisturbance(float disturbance, float elapsedSeconds, float halfLifeSeconds)
        {
            float current = Mathf.Clamp01(disturbance);
            if (current <= 0f || elapsedSeconds <= 0f) return current;
            if (halfLifeSeconds <= 0f) return 0f;
            return Mathf.Clamp01(current * Mathf.Pow(0.5f, elapsedSeconds / halfLifeSeconds));
        }

        public static float CalculateDisturbanceAvoidanceChance(float disturbance)
        {
            return Mathf.Clamp01(disturbance) * 0.65f;
        }

        public static float CalculateDisturbedBiteWaitMultiplier(float disturbance)
        {
            return Mathf.Clamp(1f + Mathf.Clamp01(disturbance) * 0.8f, 1f, 1.8f);
        }

        public static float CalculateTimingWindow(float baseWindow, float resistance, float tackleControl)
        {
            float difficultyPenalty = Mathf.Clamp(resistance, 0f, 3f) * 0.025f;
            float equipmentBonus = (Mathf.Clamp(tackleControl, 0.5f, 1.5f) - 1f) * 0.035f;
            return Mathf.Clamp(baseWindow - difficultyPenalty + equipmentBonus, 0.055f, 0.18f);
        }

        public static int CalculateMigrationAmount(int population, float migrationRate, float roll)
        {
            if (population <= 1 || migrationRate <= 0f) return 0;
            float expectedAmount = population * Mathf.Clamp01(migrationRate);
            int amount = Mathf.FloorToInt(expectedAmount);
            float fractionalPart = expectedAmount - amount;
            if (roll < fractionalPart) amount++;
            return Mathf.Clamp(amount, 0, Mathf.Max(1, population / 3));
        }

        public static float CalculateCatchQuality(int successfulBeats, float finalTension)
        {
            float timingContribution = Mathf.Clamp(successfulBeats, 0, 9) * 0.065f;
            float overloadPenalty = Mathf.Max(0f, finalTension - 0.65f) * 0.18f;
            return Mathf.Clamp01(0.45f + timingContribution - overloadPenalty);
        }

        public static bool IsWithinDepth(float depthMetres, float minimumDepth, float maximumDepth)
        {
            return depthMetres >= Mathf.Max(0f, minimumDepth) &&
                   depthMetres <= Mathf.Max(minimumDepth, maximumDepth);
        }

        public static float CalculateCatchSize(float minimumSize, float maximumSize, float quality, float sizeRoll)
        {
            float low = Mathf.Max(0.1f, minimumSize);
            float high = Mathf.Max(low, maximumSize);
            return Mathf.Lerp(low, high, Mathf.Clamp01(quality * Mathf.Clamp01(sizeRoll)));
        }

        /// <summary>
        /// Computes a fair fight beat timing window that scales smoothly with beat index
        /// while capping escalation so late beats remain readable and winnable.
        /// </summary>
        public static float CalculateFairFightWindow(
            float baseWindow, float resistance, float tackleControl, int fightBeatIndex)
        {
            int clampedBeat = Mathf.Clamp(fightBeatIndex, 0, 8);
            float escalation = 1f + clampedBeat * 0.035f;
            return CalculateTimingWindow(baseWindow, resistance * escalation, tackleControl);
        }

        /// <summary>
        /// Returns a 0..1 proximity score inside the timing window (1 = dead center, 0 = outside)
        /// for clear visual/audio/haptic strike and beat telegraphing.
        /// </summary>
        public static float CalculateTimingAlignment(
            float markerPosition, float targetPosition, float windowHalfWidth)
        {
            if (windowHalfWidth <= 0f) return 0f;
            float distance = Mathf.Abs(markerPosition - targetPosition);
            if (distance > windowHalfWidth) return 0f;
            return Mathf.Clamp01(1f - distance / windowHalfWidth);
        }

        /// <summary>Normalizes line tension relative to the active tackle's safe snap limit.</summary>
        public static float CalculateNormalizedTensionRatio(float currentTension, float safeLimit)
        {
            if (safeLimit <= 0.0001f) return 1f;
            return Mathf.Clamp01(Mathf.Max(0f, currentTension) / safeLimit);
        }

        /// <summary>
        /// Smooth 0..1 danger ramp starting above 55% of the tackle's safe limit so
        /// UI and audio can warn players before an abrupt line snap.
        /// </summary>
        public static float CalculateTensionUrgency(float normalizedTensionRatio)
        {
            return Mathf.Clamp01((Mathf.Clamp01(normalizedTensionRatio) - 0.55f) / 0.40f);
        }

        /// <summary>
        /// Estimates the probability of snagging junk instead of a fish. Shallow,
        /// disturbed waters with basic bait (tier 1) yield ~0.16–0.28, while upgraded
        /// bait (tiers 2–4) and deeper water meaningfully reduce the chance.
        /// </summary>
        public static float CalculateJunkCatchChance(int baitTier, float disturbance01, float depthMeters)
        {
            int effectiveTier = Mathf.Clamp(baitTier, 1, 4);
            float disturbance = float.IsNaN(disturbance01) ? 0f : Mathf.Clamp01(disturbance01);
            float depth = float.IsNaN(depthMeters) ? 0f : Mathf.Max(0f, depthMeters);

            float depthReduction = Mathf.Clamp01(depth / 35f) * 0.10f;
            float baitReduction = (effectiveTier - 1) * 0.045f;
            float chance = 0.16f + disturbance * 0.12f - depthReduction - baitReduction;
            return Mathf.Clamp(chance, 0.01f, 0.28f);
        }

        /// <summary>
        /// Progressive catch quality multiplier awarded for upgraded bait tiers:
        /// 0 → 1.00, 1 → 1.00, 2 → 1.15, 3 → 1.30, 4 → 1.45.
        /// </summary>
        public static float CalculateBaitUpgradeQualityBonus(int baitTier)
        {
            int clampedTier = Mathf.Clamp(baitTier, 1, 4);
            return 1f + (clampedTier - 1) * 0.15f;
        }

        /// <summary>
        /// Risk-reward multiplier for consecutive clean landings, adding +5% per
        /// landing and capped fairly at +25% (1.25x) at 5+ landings.
        /// </summary>
        public static float CalculateCatchStreakBonus(int consecutiveLandings)
        {
            int clampedStreak = Mathf.Clamp(consecutiveLandings, 0, 5);
            return 1f + clampedStreak * 0.05f;
        }

        /// <summary>Returns a concise, player-facing control prompt for the given encounter phase.</summary>
        public static string FormatPhasePrompt(FishingEncounterPhase phase)
        {
            switch (phase)
            {
                case FishingEncounterPhase.WaitingForBite:
                    return "Wait for bite  ·  ESC: reel in";
                case FishingEncounterPhase.HookWindow:
                    return "SPACE / ENTER: set hook!";
                case FishingEncounterPhase.Fighting:
                    return "SPACE / ENTER: strike beat";
                case FishingEncounterPhase.Idle:
                default:
                    return "F: cast line";
            }
        }
    }
}
