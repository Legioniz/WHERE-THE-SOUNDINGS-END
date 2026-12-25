using UnityEngine;

namespace WhereTheSoundingsEnd.World
{
    public enum CreatureDecisionKind
    {
        ConserveEnergy,
        InvestigateCue,
        StalkAndFlank,
        AmbushPrey,
        HarassAndTest,
        BreakContact,
        AvoidHarbourRefuge
    }

    public readonly struct CreatureDecisionContext
    {
        public readonly float Appetite;
        public readonly float Corruption;
        public readonly float Suspicion;
        public readonly float SensoryConfidence;
        public readonly PredatorSenseKind DominantSense;
        public readonly float DistanceMeters;
        public readonly float TargetSpeedMetersPerSecond;
        public readonly float TargetHullNormalized;
        public readonly int CarriedFishCount;
        public readonly int TimesStruckTarget;
        public readonly int TimesHarbourEscaped;
        public readonly float Harshness;
        public readonly bool IsNight;
        public readonly bool InSafeHarbour;
        public readonly bool IsRecoveringFromStrike;
        public readonly CreatureDecisionKind PreviousDecision;

        public CreatureDecisionContext(
            float appetite,
            float corruption,
            float suspicion,
            float sensoryConfidence,
            PredatorSenseKind dominantSense,
            float distanceMeters,
            float targetSpeedMetersPerSecond,
            float targetHullNormalized,
            int carriedFishCount,
            int timesStruckTarget,
            int timesHarbourEscaped,
            float harshness,
            bool isNight,
            bool inSafeHarbour,
            bool isRecoveringFromStrike,
            CreatureDecisionKind previousDecision)
        {
            Appetite = appetite;
            Corruption = corruption;
            Suspicion = suspicion;
            SensoryConfidence = sensoryConfidence;
            DominantSense = dominantSense;
            DistanceMeters = distanceMeters;
            TargetSpeedMetersPerSecond = targetSpeedMetersPerSecond;
            TargetHullNormalized = targetHullNormalized;
            CarriedFishCount = carriedFishCount;
            TimesStruckTarget = timesStruckTarget;
            TimesHarbourEscaped = timesHarbourEscaped;
            Harshness = harshness;
            IsNight = isNight;
            InSafeHarbour = inSafeHarbour;
            IsRecoveringFromStrike = isRecoveringFromStrike;
            PreviousDecision = previousDecision;
        }
    }

    public readonly struct CreatureDecisionResult
    {
        public readonly CreatureDecisionKind Decision;
        public readonly PredatorTactic RecommendedTactic;
        public readonly float UtilityScore;
        public readonly string Reason;

        public CreatureDecisionResult(
            CreatureDecisionKind decision,
            PredatorTactic recommendedTactic,
            float utilityScore,
            string reason)
        {
            Decision = decision;
            RecommendedTactic = recommendedTactic;
            UtilityScore = !float.IsNaN(utilityScore) && !float.IsInfinity(utilityScore)
                ? Mathf.Clamp01(utilityScore)
                : 0f;
            Reason = reason ?? string.Empty;
        }
    }

    /// <summary>
    /// Utility-based decision engine for intelligent non-fish maritime creatures.
    /// Weighs competing drives (hunger, corruption, curiosity, prey vulnerability, risk/memory,
    /// and energy conservation) with hysteresis so decisions feel deliberate rather than jittery.
    /// </summary>
    public static class CreatureDecisionPolicy
    {
        private const float HysteresisBonus = 0.06f;

        public static CreatureDecisionResult Decide(CreatureDecisionContext ctx)
        {
            float app = Sanitize01(ctx.Appetite);
            float cor = Sanitize01(ctx.Corruption);
            float sus = Sanitize01(ctx.Suspicion);
            float conf = Sanitize01(ctx.SensoryConfidence);
            float hull = Sanitize01(ctx.TargetHullNormalized);
            float h = Sanitize01(ctx.Harshness);
            float dist = IsFinite(ctx.DistanceMeters) ? Mathf.Max(0f, ctx.DistanceMeters) : 999f;
            float speed = IsFinite(ctx.TargetSpeedMetersPerSecond) ? Mathf.Max(0f, ctx.TargetSpeedMetersPerSecond) : 0f;
            int safeFish = Mathf.Max(0, ctx.CarriedFishCount);
            int safeStrikes = Mathf.Max(0, ctx.TimesStruckTarget);
            int safeEscapes = Mathf.Max(0, ctx.TimesHarbourEscaped);
            float fishBonus = safeFish > 0 ? Mathf.Min(1f, safeFish / 6f) : 0f;
            float boldness = Mathf.Clamp(safeStrikes * 0.06f - safeEscapes * 0.05f, -0.18f, 0.22f);
            float vulnerability = 1f - hull;

            // 1. Avoid sheltered harbour refuge unless corruption overrides self-preservation.
            float avoidHarbourScore = (ctx.InSafeHarbour && cor < 0.9f) ? 0.98f : 0f;

            // 2. Break contact / tactical recovery after a lunge or repeated failures.
            float breakContactScore = ctx.IsRecoveringFromStrike
                ? 0.92f
                : Mathf.Clamp01((safeEscapes * 0.14f) * (1f - cor * 0.7f) + (1f - conf) * 0.25f - app * 0.2f);

            // 3. Conserve energy when sensory evidence, hunger, and suspicion are low.
            float conserveScore = Mathf.Clamp01(
                0.55f - conf * 0.55f - app * 0.25f - sus * 0.20f - cor * 0.15f + (ctx.IsNight ? -0.08f : 0.06f));

            // 4. Investigate cue when a sense has contact but confidence/hostility is still developing.
            float investigateScore = conf >= 0.08f
                ? Mathf.Clamp01(0.28f + sus * 0.42f + conf * 0.30f - (conf > 0.75f ? 0.15f : 0f))
                : 0f;

            // 5. Stalk and flank when contact is solid and the predator wants to assess a healthy/fast vessel.
            float stalkScore = conf >= 0.25f
                ? Mathf.Clamp01(0.25f + app * 0.28f + conf * 0.26f + hull * 0.16f + (ctx.IsNight ? 0.10f : 0f) - (dist < 18f ? 0.15f : 0f))
                : 0f;

            // 6. Harass and test when moderately aggressive and target is within striking zone but not yet critical.
            float harassScore = (conf >= 0.35f && dist <= 55f)
                ? Mathf.Clamp01(0.20f + sus * 0.30f + cor * 0.25f + boldness + (speed < 2.5f ? 0.10f : 0f))
                : 0f;

            // 7. Ambush prey when hunger/corruption/vulnerability align for a decisive strike.
            float ambushScore = conf >= 0.35f
                ? Mathf.Clamp01(app * 0.34f + cor * 0.32f + vulnerability * 0.28f + fishBonus * 0.16f + h * 0.14f + boldness + (ctx.IsNight ? 0.08f : 0f) - (hull > 0.9f && app < 0.5f && cor < 0.5f ? 0.18f : 0f))
                : 0f;

            // Apply small hysteresis bonus to the previous decision to prevent frame-to-frame thrashing.
            CreatureDecisionKind bestKind = CreatureDecisionKind.ConserveEnergy;
            float bestScore = ApplyHysteresis(conserveScore, CreatureDecisionKind.ConserveEnergy, ctx.PreviousDecision);

            EvaluateCandidate(CreatureDecisionKind.AvoidHarbourRefuge, avoidHarbourScore, ctx.PreviousDecision, ref bestKind, ref bestScore);
            EvaluateCandidate(CreatureDecisionKind.BreakContact, breakContactScore, ctx.PreviousDecision, ref bestKind, ref bestScore);
            EvaluateCandidate(CreatureDecisionKind.InvestigateCue, investigateScore, ctx.PreviousDecision, ref bestKind, ref bestScore);
            EvaluateCandidate(CreatureDecisionKind.StalkAndFlank, stalkScore, ctx.PreviousDecision, ref bestKind, ref bestScore);
            EvaluateCandidate(CreatureDecisionKind.HarassAndTest, harassScore, ctx.PreviousDecision, ref bestKind, ref bestScore);
            EvaluateCandidate(CreatureDecisionKind.AmbushPrey, ambushScore, ctx.PreviousDecision, ref bestKind, ref bestScore);

            PredatorTactic tactic = MapToTactic(bestKind, dist, speed);
            string reason = BuildReason(bestKind, ctx.DominantSense, vulnerability, fishBonus, cor);
            return new CreatureDecisionResult(bestKind, tactic, bestScore, reason);
        }

        private static float ApplyHysteresis(
            float rawScore, CreatureDecisionKind candidate, CreatureDecisionKind previous)
        {
            if (rawScore <= 0f) return 0f;
            return candidate == previous ? Mathf.Clamp01(rawScore + HysteresisBonus) : rawScore;
        }

        private static void EvaluateCandidate(
            CreatureDecisionKind candidate,
            float rawScore,
            CreatureDecisionKind previous,
            ref CreatureDecisionKind bestKind,
            ref float bestScore)
        {
            float score = ApplyHysteresis(rawScore, candidate, previous);
            if (score > bestScore)
            {
                bestScore = score;
                bestKind = candidate;
            }
        }

        private static PredatorTactic MapToTactic(CreatureDecisionKind decision, float distance, float targetSpeed)
        {
            switch (decision)
            {
                case CreatureDecisionKind.AvoidHarbourRefuge:
                case CreatureDecisionKind.BreakContact:
                    return PredatorTactic.FeintAndWithdraw;
                case CreatureDecisionKind.InvestigateCue:
                    return PredatorTactic.InvestigateSound;
                case CreatureDecisionKind.StalkAndFlank:
                    return PredatorTactic.ShadowOrbit;
                case CreatureDecisionKind.HarassAndTest:
                    return distance <= 22f ? PredatorTactic.AmbushStrike : PredatorTactic.InterceptLead;
                case CreatureDecisionKind.AmbushPrey:
                    return (distance <= 26f || targetSpeed < 1.2f)
                        ? PredatorTactic.AmbushStrike
                        : PredatorTactic.InterceptLead;
                default:
                    return PredatorTactic.IdlePatrol;
            }
        }

        private static string BuildReason(
            CreatureDecisionKind decision,
            PredatorSenseKind sense,
            float vulnerability,
            float fishBonus,
            float corruption)
        {
            switch (decision)
            {
                case CreatureDecisionKind.AvoidHarbourRefuge:
                    return "Sheltered harbour margin deters approach.";
                case CreatureDecisionKind.BreakContact:
                    return "Disengaging to recover and reassess risk.";
                case CreatureDecisionKind.InvestigateCue:
                    return "Confirming contact via " + sense + ".";
                case CreatureDecisionKind.StalkAndFlank:
                    return "Circling target to size up speed and defenses.";
                case CreatureDecisionKind.HarassAndTest:
                    return "Testing prey response under disturbance.";
                case CreatureDecisionKind.AmbushPrey:
                    if (corruption >= 0.7f) return "Corruption overrides caution; committing to ambush.";
                    if (vulnerability >= 0.4f) return "Damaged hull detected; exploiting weakness.";
                    if (fishBonus >= 0.5f) return "Heavy fresh catch scent driving full pursuit.";
                    return "Conditions favor decisive ambush.";
                default:
                    return "No compelling cue; conserving energy.";
            }
        }

        /// <summary>
        /// Returns a readable summary label for a creature's current decision state.
        /// </summary>
        public static string GetDecisionSummaryLabel(CreatureDecisionKind decision)
        {
            switch (decision)
            {
                case CreatureDecisionKind.AvoidHarbourRefuge: return "Harbour Deterred";
                case CreatureDecisionKind.BreakContact: return "Breaking Contact";
                case CreatureDecisionKind.InvestigateCue: return "Investigating Cue";
                case CreatureDecisionKind.StalkAndFlank: return "Shadowing Flank";
                case CreatureDecisionKind.HarassAndTest: return "Harassing Pass";
                case CreatureDecisionKind.AmbushPrey: return "Ambush Commit";
                default: return "Conserving Energy";
            }
        }

        /// <summary>
        /// Returns the minimum telegraph window (in seconds) before a predator commits to contact.
        /// Ensures even aggressive outer-water ambushes give the player time to read and react.
        /// </summary>
        public static float CalculateTelegraphWindowSeconds(
            CreatureDecisionKind decision, float distanceMeters, float harshness)
        {
            float safeDist = IsFinite(distanceMeters) ? Mathf.Max(0f, distanceMeters) : 0f;
            float h = Sanitize01(harshness);
            float distBonus = Mathf.Clamp01(safeDist / 80f) * 2.5f;

            float baseWindow;
            switch (decision)
            {
                case CreatureDecisionKind.AmbushPrey:
                    baseWindow = Mathf.Lerp(4.2f, 2.2f, h);
                    break;
                case CreatureDecisionKind.HarassAndTest:
                    baseWindow = Mathf.Lerp(5.0f, 2.8f, h);
                    break;
                case CreatureDecisionKind.StalkAndFlank:
                    baseWindow = Mathf.Lerp(7.5f, 4.5f, h);
                    break;
                default:
                    baseWindow = Mathf.Lerp(8.5f, 5.5f, h);
                    break;
            }

            return Mathf.Max(1.8f, baseWindow + distBonus);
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
