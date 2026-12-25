using UnityEngine;

namespace WhereTheSoundingsEnd.World
{
    public enum CreatureMood
    {
        Dormant,
        Curious,
        Territorial,
        Agitated,
        Frenzied
    }

    public enum PredatorTactic
    {
        IdlePatrol,
        InvestigateSound,
        ShadowOrbit,
        InterceptLead,
        AmbushStrike,
        FeintAndWithdraw
    }

    public enum PredatorThreatTier
    {
        Low,
        Guarded,
        Severe,
        Critical
    }

    public readonly struct IntelligentCreatureState
    {
        public readonly CreatureMood Mood;
        public readonly PredatorTactic Tactic;
        public readonly float Appetite;
        public readonly float Corruption;
        public readonly float Suspicion;
        public readonly float ContactConfidence;
        public readonly bool ShouldStrike;
        public readonly bool ShouldRetreat;

        public IntelligentCreatureState(
            CreatureMood mood,
            float appetite,
            float corruption,
            float suspicion,
            bool shouldStrike,
            bool shouldRetreat,
            PredatorTactic tactic = PredatorTactic.IdlePatrol,
            float contactConfidence = 0f)
        {
            Mood = mood;
            Tactic = tactic;
            Appetite = Mathf.Clamp01(appetite);
            Corruption = Mathf.Clamp01(corruption);
            Suspicion = Mathf.Clamp01(suspicion);
            ContactConfidence = Mathf.Clamp01(contactConfidence);
            ShouldStrike = shouldStrike;
            ShouldRetreat = shouldRetreat;
        }
    }

    /// <summary>
    /// Field-observer behavioral assessment derived strictly from observed creature state and history.
    /// </summary>
    public readonly struct PredatorBackgroundReport
    {
        public readonly string CreatureId;
        public readonly string Archetype;
        public readonly PredatorThreatTier ThreatTier;
        public readonly string PrimaryDriver;
        public readonly string RecommendedCounterplay;
        public readonly string BehavioralSummary;

        public PredatorBackgroundReport(
            string creatureId,
            string archetype,
            PredatorThreatTier threatTier,
            string primaryDriver,
            string recommendedCounterplay,
            string behavioralSummary)
        {
            CreatureId = creatureId ?? string.Empty;
            Archetype = archetype ?? "Unclassified Predator";
            ThreatTier = threatTier;
            PrimaryDriver = primaryDriver ?? "Unknown";
            RecommendedCounterplay = recommendedCounterplay ?? "Maintain distance and cut excess noise.";
            BehavioralSummary = behavioralSummary ?? string.Empty;
        }
    }

    /// <summary>
    /// Pure behavioral state machine for intelligent non-fish maritime predators.
    /// Models appetite, corruption, acoustic suspicion, contact confidence, tactical hunting
    /// (shadow orbiting, lead interception, ambush strikes, feint-and-withdraw), and encounter memory.
    /// Catchable fish remain strictly governed by FishingSystemDirector and ecological rules.
    /// </summary>
    public static class IntelligentCreaturePolicy
    {
        /// <summary>
        /// Backwards-compatible step preserving the original 9-argument contract.
        /// </summary>
        public static IntelligentCreatureState Step(
            float currentAppetite,
            float currentCorruption,
            float currentSuspicion,
            float hourOfDay,
            float acousticStimulus,
            int carriedFishCount,
            float harshness,
            float gameDeltaSeconds,
            bool isPlayerInSafeHarbour)
        {
            return StepPredator(
                currentAppetite,
                currentCorruption,
                currentSuspicion,
                contactConfidence: acousticStimulus > 0.05f ? 1f : 0.65f,
                distanceToTargetMeters: 18f,
                targetSpeedMetersPerSecond: 3.5f,
                targetHullNormalized: 0.85f,
                timesStruckTarget: 0,
                timesHarbourEscaped: 0,
                hourOfDay: hourOfDay,
                acousticStimulus: acousticStimulus,
                carriedFishCount: carriedFishCount,
                harshness: harshness,
                gameDeltaSeconds: gameDeltaSeconds,
                isPlayerInSafeHarbour: isPlayerInSafeHarbour,
                isRecoveringFromStrike: false);
        }

        public static IntelligentCreatureState StepPredator(
            float currentAppetite,
            float currentCorruption,
            float currentSuspicion,
            float contactConfidence,
            float distanceToTargetMeters,
            float targetSpeedMetersPerSecond,
            float targetHullNormalized,
            int timesStruckTarget,
            int timesHarbourEscaped,
            float hourOfDay,
            float acousticStimulus,
            int carriedFishCount,
            float harshness,
            float gameDeltaSeconds,
            bool isPlayerInSafeHarbour,
            bool isRecoveringFromStrike)
        {
            float dt = IsFinite(gameDeltaSeconds) ? Mathf.Max(0f, gameDeltaSeconds) : 0f;
            float minutes = dt / 60f;
            float h = Sanitize(harshness);
            float noise = Sanitize(acousticStimulus);
            float dist = IsFinite(distanceToTargetMeters) ? Mathf.Max(0f, distanceToTargetMeters) : 999f;
            float targetSpeed = IsFinite(targetSpeedMetersPerSecond) ? Mathf.Max(0f, targetSpeedMetersPerSecond) : 0f;
            float hull = Sanitize(targetHullNormalized);
            float safeHour = IsFinite(hourOfDay) ? Mathf.Repeat(hourOfDay, 24f) : 12f;
            bool isNight = safeHour >= 19f || safeHour < 5f;

            // Living rhythm: appetite grows aggressively when the player carries fresh catch or travels at night.
            float scentFactor = carriedFishCount > 0 ? Mathf.Min(1f, carriedFishCount / 5f) : 0f;
            float appetite = Mathf.Clamp01(
                Sanitize(currentAppetite) + (0.018f + scentFactor * 0.036f + (isNight ? 0.016f : 0f)) * minutes);

            // Corruption climbs rapidly under harshness and acoustic disturbance, easing minimally in calm daylight.
            float corruptionDrift = (h * 0.028f + noise * 0.045f - (isNight ? 0f : 0.004f)) * minutes;
            float corruption = Mathf.Clamp01(Sanitize(currentCorruption) + corruptionDrift);

            // Suspicion spikes sharply on acoustic stimulus and decays slowly when the player runs silent.
            float suspicion = Mathf.Clamp01(
                Sanitize(currentSuspicion) + noise * 0.55f - (noise < 0.05f ? 0.025f * minutes : 0f));

            // Contact confidence models non-omniscient perception: sounds refresh it; silence erodes it.
            float confidence = Sanitize(contactConfidence);
            if (noise > 0.05f)
                confidence = Mathf.Clamp01(Mathf.Max(confidence, 0.35f + noise * 0.65f));
            else if (dist <= 28f && (isNight ? scentFactor > 0.2f : true))
                confidence = Mathf.Clamp01(confidence + 0.12f * minutes);
            else
                confidence = Mathf.Clamp01(confidence - 0.10f * minutes);

            // Retreat immediately if the player reaches the sheltered harbour margin while un-frenzied.
            if (isPlayerInSafeHarbour && corruption < 0.9f)
            {
                return new IntelligentCreatureState(
                    CreatureMood.Dormant, appetite, corruption, suspicion * 0.5f,
                    false, true, PredatorTactic.FeintAndWithdraw, confidence * 0.4f);
            }

            // Predators grow bolder against weakened hulls and past successes, slightly more cautious after repeated escapes.
            float boldnessBonus = Mathf.Clamp(timesStruckTarget * 0.05f - timesHarbourEscaped * 0.04f, -0.16f, 0.20f);
            float vulnerabilityBonus = (1f - hull) * 0.14f;
            float hostility = appetite * 0.42f + corruption * 0.40f + suspicion * 0.35f +
                              h * 0.18f + boldnessBonus + vulnerabilityBonus;

            CreatureMood mood =
                hostility >= 0.95f ? CreatureMood.Frenzied :
                hostility >= 0.72f ? CreatureMood.Agitated :
                hostility >= 0.48f ? CreatureMood.Territorial :
                hostility >= 0.25f ? CreatureMood.Curious :
                CreatureMood.Dormant;

            bool shouldStrike = mood == CreatureMood.Frenzied ||
                                (mood == CreatureMood.Agitated && suspicion >= 0.55f);
            bool shouldRetreat = isPlayerInSafeHarbour && !shouldStrike;

            PredatorTactic tactic;
            if (isRecoveringFromStrike)
            {
                // Natural hit-and-run recovery: disengage briefly instead of blindly grinding the hull.
                tactic = PredatorTactic.FeintAndWithdraw;
            }
            else if (shouldStrike && dist <= 26f)
            {
                tactic = PredatorTactic.AmbushStrike;
            }
            else if (shouldStrike || (mood >= CreatureMood.Agitated && confidence >= 0.45f))
            {
                tactic = targetSpeed >= 1.2f ? PredatorTactic.InterceptLead : PredatorTactic.AmbushStrike;
            }
            else if (mood == CreatureMood.Territorial && confidence >= 0.35f)
            {
                // Circle from a flanking offset while sizing up the target.
                tactic = PredatorTactic.ShadowOrbit;
            }
            else if (mood >= CreatureMood.Curious && (noise > 0.05f || confidence >= 0.2f))
            {
                tactic = PredatorTactic.InvestigateSound;
            }
            else
            {
                tactic = PredatorTactic.IdlePatrol;
            }

            return new IntelligentCreatureState(
                mood, appetite, corruption, suspicion, shouldStrike, shouldRetreat, tactic, confidence);
        }

        /// <summary>
        /// Calculates a horizontal lead-intercept point so the predator cuts off a moving vessel
        /// instead of tail-chasing its wake.
        /// </summary>
        public static Vector3 CalculateInterceptPoint(
            Vector3 predatorPosition,
            Vector3 targetPosition,
            Vector3 targetVelocity,
            float predatorSpeedMetersPerSecond,
            float maxLeadSeconds = 4.5f)
        {
            if (predatorSpeedMetersPerSecond <= 0.1f || !IsFinite(maxLeadSeconds) || maxLeadSeconds <= 0f)
                return targetPosition;

            Vector3 flatDelta = new Vector3(
                targetPosition.x - predatorPosition.x, 0f, targetPosition.z - predatorPosition.z);
            Vector3 flatVelocity = new Vector3(targetVelocity.x, 0f, targetVelocity.z);
            float distance = flatDelta.magnitude;
            float leadTime = Mathf.Clamp(distance / predatorSpeedMetersPerSecond, 0f, maxLeadSeconds);
            Vector3 intercept = targetPosition + flatVelocity * leadTime;
            intercept.y = predatorPosition.y;
            return intercept;
        }

        /// <summary>
        /// Calculates a flanking orbit point around the target for ShadowOrbit stalking behavior.
        /// </summary>
        public static Vector3 CalculateShadowOrbitPoint(
            Vector3 targetPosition,
            float orbitRadiusMeters,
            float orbitAngleRadians,
            float creatureHeightY)
        {
            float radius = Mathf.Max(8f, IsFinite(orbitRadiusMeters) ? orbitRadiusMeters : 24f);
            float angle = IsFinite(orbitAngleRadians) ? orbitAngleRadians : 0f;
            return new Vector3(
                targetPosition.x + Mathf.Cos(angle) * radius,
                creatureHeightY,
                targetPosition.z + Mathf.Sin(angle) * radius);
        }

        /// <summary>
        /// Produces a structured behavioral background check explaining what drives a predator,
        /// how dangerous it has become, and what seamanship counterplay counters its habits.
        /// </summary>
        public static PredatorBackgroundReport BuildBackgroundCheck(
            string creatureId,
            CreatureMood mood,
            PredatorTactic tactic,
            float appetite,
            float corruption,
            float suspicion,
            int timesStruckTarget,
            int timesHarbourEscaped,
            string regionId)
        {
            float app = Sanitize(appetite);
            float cor = Sanitize(corruption);
            float sus = Sanitize(suspicion);

            string primaryDriver;
            string archetype;
            string counterplay;

            if (cor >= app && cor >= sus && cor >= 0.45f)
            {
                primaryDriver = "Corruption";
                archetype = cor >= 0.8f ? "Corrupted Territorial Apex" : "Disturbed Reef Stalker";
                counterplay = "Avoid night sonar pulses and retreat toward Greyhaven's sheltered margin before corruption reaches 90%.";
            }
            else if (sus >= app && sus >= 0.4f)
            {
                primaryDriver = "Acoustic curiosity";
                archetype = "Acoustic Pursuer";
                counterplay = "Throttle down, suspend Sounding Rig pings, and drift quietly until its contact confidence fades.";
            }
            else if (app >= 0.45f)
            {
                primaryDriver = "Hunger";
                archetype = timesStruckTarget >= 2 ? "Conditioned Ambush Hunter" : "Opportunistic Scavenger-Predator";
                counterplay = "Offload or minimize fresh catch in the hold; heavy fish cargo accelerates its hunting appetite.";
            }
            else
            {
                primaryDriver = "Territorial defense";
                archetype = "Cautious Shadow Stalker";
                counterplay = "Skirt the outer perimeter calmly; steady low-noise passage avoids triggering a lead intercept.";
            }

            PredatorThreatTier tier =
                mood == CreatureMood.Frenzied || cor >= 0.85f ? PredatorThreatTier.Critical :
                mood == CreatureMood.Agitated || timesStruckTarget >= 2 ? PredatorThreatTier.Severe :
                mood == CreatureMood.Territorial || mood == CreatureMood.Curious ? PredatorThreatTier.Guarded :
                PredatorThreatTier.Low;

            string regionLabel = string.IsNullOrWhiteSpace(regionId) ? "unknown waters" : regionId.Trim();
            string summary = string.Format(
                "{0} in {1}: {2} ({3}). Mood={4}, Tactic={5}. Strikes={6}, HarbourEscapes={7}.",
                archetype,
                regionLabel,
                primaryDriver,
                tier,
                mood,
                tactic,
                Mathf.Max(0, timesStruckTarget),
                Mathf.Max(0, timesHarbourEscaped));

            return new PredatorBackgroundReport(
                creatureId, archetype, tier, primaryDriver, counterplay, summary);
        }

        private static float Sanitize(float value)
        {
            return IsFinite(value) ? Mathf.Clamp01(value) : 0f;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
