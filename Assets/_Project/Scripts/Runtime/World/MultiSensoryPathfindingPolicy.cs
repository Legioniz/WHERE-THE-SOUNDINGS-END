using System;
using System.Collections.Generic;
using UnityEngine;

namespace WhereTheSoundingsEnd.World
{
    public enum PredatorSenseKind
    {
        None,
        Hearing,
        Sight,
        Scent,
        LateralLine,
        Electroreception
    }

    public enum AcousticSignatureRisk
    {
        Silent,
        Faint,
        Moderate,
        High,
        Beacon
    }

    public readonly struct SensoryInput
    {
        public readonly Vector3 CreaturePosition;
        public readonly Vector3 TargetPosition;
        public readonly Vector3 TargetVelocity;
        public readonly Vector3 LastHeardPosition;
        public readonly float PendingAcousticStimulus;
        public readonly float HourOfDay;
        public readonly float FogPressure;
        public readonly int CarriedFishCount;
        public readonly Vector3 WaterCurrentDirection;
        public readonly float TargetEngineLoad;

        public SensoryInput(
            Vector3 creaturePosition,
            Vector3 targetPosition,
            Vector3 targetVelocity,
            Vector3 lastHeardPosition,
            float pendingAcousticStimulus,
            float hourOfDay,
            float fogPressure,
            int carriedFishCount,
            Vector3 waterCurrentDirection,
            float targetEngineLoad)
        {
            CreaturePosition = creaturePosition;
            TargetPosition = targetPosition;
            TargetVelocity = targetVelocity;
            LastHeardPosition = lastHeardPosition;
            PendingAcousticStimulus = pendingAcousticStimulus;
            HourOfDay = hourOfDay;
            FogPressure = fogPressure;
            CarriedFishCount = carriedFishCount;
            WaterCurrentDirection = waterCurrentDirection;
            TargetEngineLoad = targetEngineLoad;
        }
    }

    public readonly struct SensoryContactEstimate
    {
        public readonly bool HasContact;
        public readonly Vector3 EstimatedPosition;
        public readonly float Confidence;
        public readonly PredatorSenseKind DominantSense;
        public readonly float HearingScore;
        public readonly float SightScore;
        public readonly float ScentScore;
        public readonly float LateralLineScore;
        public readonly float ElectroScore;

        public SensoryContactEstimate(
            bool hasContact,
            Vector3 estimatedPosition,
            float confidence,
            PredatorSenseKind dominantSense,
            float hearingScore,
            float sightScore,
            float scentScore,
            float lateralLineScore,
            float electroScore)
        {
            HasContact = hasContact;
            EstimatedPosition = estimatedPosition;
            Confidence = Finite01(confidence);
            DominantSense = dominantSense;
            HearingScore = Finite01(hearingScore);
            SightScore = Finite01(sightScore);
            ScentScore = Finite01(scentScore);
            LateralLineScore = Finite01(lateralLineScore);
            ElectroScore = Finite01(electroScore);
        }

        private static float Finite01(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) ? Mathf.Clamp01(value) : 0f;
        }
    }

    public readonly struct NavigationObstacle
    {
        public readonly Vector3 Center;
        public readonly float RadiusMeters;

        public NavigationObstacle(Vector3 center, float radiusMeters)
        {
            Center = center;
            RadiusMeters = !float.IsNaN(radiusMeters) && !float.IsInfinity(radiusMeters)
                ? Mathf.Max(0f, radiusMeters)
                : 0f;
        }
    }

    /// <summary>
    /// Deterministic multi-sensory perception fusion, context steering (16-ray interest/danger map),
    /// and bounded 2D A* grid pathfinding for maritime predators.
    /// Pure C# — no NavMesh or runtime allocations during Edit Mode tests.
    /// </summary>
    public static class MultiSensoryPathfindingPolicy
    {
        private const int SteeringRayCount = 16;

        public static SensoryContactEstimate FuseSenses(SensoryInput input)
        {
            Vector3 safeCreaturePos = IsFinite(input.CreaturePosition) ? input.CreaturePosition : Vector3.zero;
            Vector3 safeTargetPos = IsFinite(input.TargetPosition) ? input.TargetPosition : safeCreaturePos;
            Vector3 safeLastHeard = IsFinite(input.LastHeardPosition) ? input.LastHeardPosition : safeTargetPos;
            Vector3 safeTargetVel = IsFinite(input.TargetVelocity) ? input.TargetVelocity : Vector3.zero;
            Vector3 safeCurrent = IsFinite(input.WaterCurrentDirection) ? input.WaterCurrentDirection : Vector3.zero;

            Vector3 delta = Horizontal(safeTargetPos - safeCreaturePos);
            float distance = delta.magnitude;
            float safeHour = IsFinite(input.HourOfDay) ? Mathf.Repeat(input.HourOfDay, 24f) : 12f;
            bool isNight = safeHour >= 19f || safeHour < 5f;
            float fog = Sanitize01(input.FogPressure);

            // 1. Hearing (Acoustic): strong long-range cue driven by AcousticEventBus.
            float hearing = Sanitize01(input.PendingAcousticStimulus);

            // 2. Sight (Visual): degrades sharply with fog, night, and distance.
            float sightRange = Mathf.Lerp(70f, 22f, fog) * (isNight ? 0.45f : 1f);
            float sight = distance < sightRange
                ? (1f - distance / sightRange) * (1f - fog * 0.65f) * (isNight ? 0.55f : 1f)
                : 0f;
            sight = Sanitize01(sight);

            // 3. Scent (Olfaction): carried fish create a current-drifted plume.
            float scent = 0f;
            int safeFishCount = Mathf.Max(0, input.CarriedFishCount);
            if (safeFishCount > 0)
            {
                float fishStrength = Mathf.Clamp01(safeFishCount / 5f);
                float baseScentRange = Mathf.Lerp(45f, 110f, fishStrength);
                Vector3 current = Horizontal(safeCurrent);
                float downwindBonus = 1f;
                if (current.sqrMagnitude > 0.001f && distance > 0.1f)
                {
                    // Creature downstream of target (target->creature aligned with current) smells further.
                    float align = Vector3.Dot(current.normalized, -delta.normalized);
                    downwindBonus = Mathf.Lerp(0.55f, 1.35f, (align + 1f) * 0.5f);
                }
                float effectiveRange = baseScentRange * downwindBonus;
                if (distance < effectiveRange)
                    scent = Mathf.Clamp01((1f - distance / effectiveRange) * (0.45f + 0.55f * fishStrength));
            }

            // 4. Lateral line (Hydrodynamic vibration): detects hull wake and movement in darkness/fog.
            float targetSpeed = Horizontal(safeTargetVel).magnitude;
            float vibRange = Mathf.Lerp(18f, 65f, Mathf.Clamp01(targetSpeed / 8f));
            float lateralLine = (targetSpeed > 0.2f && distance < vibRange)
                ? Mathf.Clamp01((1f - distance / vibRange) * Mathf.Clamp01(targetSpeed / 6f))
                : 0f;

            // 5. Electroreception: close-range sensitivity to engine electrical load / active machinery.
            float engineLoad = Sanitize01(input.TargetEngineLoad);
            float electroRange = Mathf.Lerp(12f, 38f, engineLoad);
            float electro = (engineLoad > 0.08f && distance < electroRange)
                ? Mathf.Clamp01((1f - distance / electroRange) * engineLoad)
                : 0f;

            PredatorSenseKind dominant = PredatorSenseKind.None;
            float maxScore = 0.04f;
            CheckDominant(PredatorSenseKind.Hearing, hearing, ref dominant, ref maxScore);
            CheckDominant(PredatorSenseKind.Sight, sight, ref dominant, ref maxScore);
            CheckDominant(PredatorSenseKind.Scent, scent, ref dominant, ref maxScore);
            CheckDominant(PredatorSenseKind.LateralLine, lateralLine, ref dominant, ref maxScore);
            CheckDominant(PredatorSenseKind.Electroreception, electro, ref dominant, ref maxScore);

            // Combined confidence uses noisy-OR so multiple faint senses reinforce each other naturally.
            float missProb = (1f - hearing) * (1f - sight) * (1f - scent) * (1f - lateralLine) * (1f - electro);
            float confidence = Sanitize01(1f - missProb);

            if (dominant == PredatorSenseKind.None || confidence <= 0.04f)
            {
                return new SensoryContactEstimate(
                    false, safeLastHeard, 0f, PredatorSenseKind.None,
                    hearing, sight, scent, lateralLine, electro);
            }

            // Estimate position from weighted evidence: Hearing uses LastHeardPosition; direct senses use TargetPosition.
            float directWeight = sight + scent + lateralLine + electro;
            float totalWeight = hearing + directWeight;
            Vector3 estPos = totalWeight > 0.0001f
                ? (safeLastHeard * hearing + safeTargetPos * directWeight) / totalWeight
                : safeTargetPos;
            estPos.y = safeCreaturePos.y;

            return new SensoryContactEstimate(
                true, estPos, confidence, dominant,
                hearing, sight, scent, lateralLine, electro);
        }

        /// <summary>
        /// 16-direction context steering map balancing interest toward the goal against
        /// obstacle repulsion (rocks, vents, harbour margin) and current heading momentum.
        /// </summary>
        public static Vector3 CalculateContextSteeringDirection(
            Vector3 position,
            Vector3 currentForward,
            Vector3 destination,
            IReadOnlyList<NavigationObstacle> obstacles,
            float avoidanceMarginMeters = 12f)
        {
            Vector3 safePos = IsFinite(position) ? position : Vector3.zero;
            Vector3 safeDest = IsFinite(destination) ? destination : safePos;
            Vector3 safeForward = IsFinite(currentForward) ? Horizontal(currentForward) : Vector3.forward;
            Vector3 fallbackForward = safeForward.sqrMagnitude > 0.001f ? safeForward.normalized : Vector3.forward;

            Vector3 toGoal = Horizontal(safeDest - safePos);
            if (toGoal.sqrMagnitude < 0.01f) return fallbackForward;
            Vector3 goalDir = toGoal.normalized;
            Vector3 forwardDir = fallbackForward;

            float bestScore = float.NegativeInfinity;
            Vector3 bestDir = goalDir;
            float safeMargin = IsFinite(avoidanceMarginMeters) ? Mathf.Max(2f, avoidanceMarginMeters) : 12f;

            for (int i = 0; i < SteeringRayCount; i++)
            {
                float angle = (i / (float)SteeringRayCount) * Mathf.PI * 2f;
                Vector3 rayDir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

                float interest = Vector3.Dot(rayDir, goalDir);
                float momentum = Vector3.Dot(rayDir, forwardDir) * 0.22f;
                float danger = 0f;

                if (obstacles != null)
                {
                    for (int j = 0; j < obstacles.Count; j++)
                    {
                        NavigationObstacle obs = obstacles[j];
                        if (!IsFinite(obs.Center) || !IsFinite(obs.RadiusMeters)) continue;

                        Vector3 toObs = Horizontal(obs.Center - safePos);
                        float dist = toObs.magnitude;
                        float dangerRadius = obs.RadiusMeters + safeMargin;
                        if (dist >= dangerRadius || dist <= 0.001f) continue;

                        float alignment = Vector3.Dot(rayDir, toObs / dist);
                        if (alignment <= 0f) continue;

                        float proximity = 1f - Mathf.Clamp01((dist - obs.RadiusMeters) / safeMargin);
                        danger = Mathf.Max(danger, alignment * (0.4f + proximity * 1.8f));
                    }
                }

                float score = interest + momentum - danger * 1.6f;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestDir = rayDir;
                }
            }

            return bestDir;
        }

        /// <summary>
        /// Compact, bounded 2D A* grid pathfinder on the XZ plane for routing cleanly around
        /// large obstacles or the sheltered harbour exclusion zone.
        /// </summary>
        public static List<Vector3> PlanGridPath(
            Vector3 start,
            Vector3 goal,
            IReadOnlyList<NavigationObstacle> obstacles,
            float cellSizeMeters = 10f,
            int maxExpandedNodes = 256)
        {
            List<Vector3> path = new List<Vector3>();
            if (!IsFinite(start) || !IsFinite(goal)) return path;

            float cell = Mathf.Max(2f, IsFinite(cellSizeMeters) ? cellSizeMeters : 10f);
            int budget = Mathf.Clamp(maxExpandedNodes, 16, 1024);

            Vector2Int startCell = ToCell(start, cell);
            Vector2Int goalCell = ToCell(goal, cell);
            if (startCell == goalCell)
            {
                path.Add(new Vector3(goal.x, start.y, goal.z));
                return path;
            }

            Dictionary<Vector2Int, float> gScore = new Dictionary<Vector2Int, float> { { startCell, 0f } };
            Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();
            List<Vector2Int> open = new List<Vector2Int> { startCell };
            HashSet<Vector2Int> closed = new HashSet<Vector2Int>();

            Vector2Int bestFallback = startCell;
            float bestFallbackDist = Heuristic(startCell, goalCell);

            Vector2Int[] neighbors =
            {
                new Vector2Int(1, 0), new Vector2Int(-1, 0),
                new Vector2Int(0, 1), new Vector2Int(0, -1),
                new Vector2Int(1, 1), new Vector2Int(1, -1),
                new Vector2Int(-1, 1), new Vector2Int(-1, -1)
            };

            int expanded = 0;
            while (open.Count > 0 && expanded < budget)
            {
                int bestIndex = 0;
                float bestF = gScore[open[0]] + Heuristic(open[0], goalCell);
                for (int i = 1; i < open.Count; i++)
                {
                    float f = gScore[open[i]] + Heuristic(open[i], goalCell);
                    if (f < bestF)
                    {
                        bestF = f;
                        bestIndex = i;
                    }
                }

                Vector2Int current = open[bestIndex];
                open.RemoveAt(bestIndex);
                if (current == goalCell)
                {
                    Reconstruct(cameFrom, current, start.y, cell, path);
                    return path;
                }

                closed.Add(current);
                expanded++;

                float hCurrent = Heuristic(current, goalCell);
                if (hCurrent < bestFallbackDist)
                {
                    bestFallbackDist = hCurrent;
                    bestFallback = current;
                }

                for (int i = 0; i < neighbors.Length; i++)
                {
                    Vector2Int next = current + neighbors[i];
                    if (closed.Contains(next)) continue;

                    Vector3 nextWorld = ToWorld(next, start.y, cell);
                    if (next != goalCell && IsBlocked(nextWorld, obstacles)) continue;

                    float stepCost = (neighbors[i].x != 0 && neighbors[i].y != 0) ? 1.4142f : 1f;
                    float tentativeG = gScore[current] + stepCost;
                    float existingG;
                    if (!gScore.TryGetValue(next, out existingG) || tentativeG < existingG)
                    {
                        cameFrom[next] = current;
                        gScore[next] = tentativeG;
                        if (!open.Contains(next))
                            open.Add(next);
                    }
                }
            }

            if (bestFallback != startCell)
                Reconstruct(cameFrom, bestFallback, start.y, cell, path);
            else
                path.Add(new Vector3(goal.x, start.y, goal.z));
            return path;
        }

        private static void CheckDominant(
            PredatorSenseKind kind, float score, ref PredatorSenseKind dominant, ref float maxScore)
        {
            if (score > maxScore)
            {
                maxScore = score;
                dominant = kind;
            }
        }

        /// <summary>
        /// Classifies the vessel's current sensory footprint into a player-readable risk tier.
        /// </summary>
        public static AcousticSignatureRisk EvaluateAcousticRiskTier(
            float pendingAcousticStimulus,
            float targetEngineLoad,
            int carriedFishCount)
        {
            float acoustic = Sanitize01(pendingAcousticStimulus);
            float engine = Sanitize01(targetEngineLoad);
            float scent = Mathf.Clamp01(Mathf.Max(0, carriedFishCount) / 6f);
            float combined = Mathf.Clamp01(acoustic * 0.55f + engine * 0.25f + scent * 0.20f);

            if (combined < 0.08f) return AcousticSignatureRisk.Silent;
            if (combined < 0.28f) return AcousticSignatureRisk.Faint;
            if (combined < 0.52f) return AcousticSignatureRisk.Moderate;
            if (combined < 0.78f) return AcousticSignatureRisk.High;
            return AcousticSignatureRisk.Beacon;
        }

        /// <summary>
        /// Returns a readable label for the dominant predator sense.
        /// </summary>
        public static string GetSenseDisplayLabel(PredatorSenseKind sense)
        {
            switch (sense)
            {
                case PredatorSenseKind.Hearing: return "Acoustic Wake";
                case PredatorSenseKind.Sight: return "Visual Silhouette";
                case PredatorSenseKind.Scent: return "Catch Plume";
                case PredatorSenseKind.LateralLine: return "Hull Vibration";
                case PredatorSenseKind.Electroreception: return "Engine Hum";
                default: return "No Contact";
            }
        }

        private static bool IsBlocked(Vector3 worldPoint, IReadOnlyList<NavigationObstacle> obstacles)
        {
            if (obstacles == null) return false;
            for (int i = 0; i < obstacles.Count; i++)
            {
                if (!IsFinite(obstacles[i].Center) || !IsFinite(obstacles[i].RadiusMeters)) continue;
                float dx = worldPoint.x - obstacles[i].Center.x;
                float dz = worldPoint.z - obstacles[i].Center.z;
                float r = obstacles[i].RadiusMeters;
                if (dx * dx + dz * dz <= r * r)
                    return true;
            }
            return false;
        }

        private static void Reconstruct(
            Dictionary<Vector2Int, Vector2Int> cameFrom,
            Vector2Int current,
            float heightY,
            float cellSize,
            List<Vector3> outPath)
        {
            outPath.Add(ToWorld(current, heightY, cellSize));
            while (cameFrom.TryGetValue(current, out current))
            {
                outPath.Add(ToWorld(current, heightY, cellSize));
            }
            outPath.Reverse();
            if (outPath.Count > 1) outPath.RemoveAt(0);
        }

        private static Vector2Int ToCell(Vector3 pos, float cellSize)
        {
            return new Vector2Int(Mathf.RoundToInt(pos.x / cellSize), Mathf.RoundToInt(pos.z / cellSize));
        }

        private static Vector3 ToWorld(Vector2Int cell, float heightY, float cellSize)
        {
            return new Vector3(cell.x * cellSize, heightY, cell.y * cellSize);
        }

        private static float Heuristic(Vector2Int a, Vector2Int b)
        {
            float dx = a.x - b.x;
            float dy = a.y - b.y;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static Vector3 Horizontal(Vector3 v)
        {
            return new Vector3(v.x, 0f, v.z);
        }

        private static float Sanitize01(float value)
        {
            return IsFinite(value) ? Mathf.Clamp01(value) : 0f;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static bool IsFinite(Vector3 value)
        {
            return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
        }
    }
}
