using System;
using System.Collections.Generic;
using UnityEngine;
using WhereTheSoundingsEnd.Inventory;

namespace WhereTheSoundingsEnd.World
{
    /// <summary>
    /// Authored fishing-ground volume replacing hardcoded coordinate/distance heuristics.
    /// FishingSystemDirector prefers matching scene grounds and falls back only when none apply.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FishingGroundDefinition : MonoBehaviour
    {
        [SerializeField] private string groundId = "ground.unconfigured";
        [SerializeField] private string regionId = "greyhaven";
        [SerializeField] private FishHabitat habitat = FishHabitat.Nearshore;
        [SerializeField, Min(1f)] private float radiusMeters = 35f;
        [SerializeField, Min(0.5f)] private float nominalDepthMeters = 8f;
        [SerializeField, Min(0f)] private float depthVariationMeters = 2f;
        [SerializeField] private int priority;

        public string GroundId => groundId;
        public string RegionId => regionId;
        public FishHabitat Habitat => habitat;
        public float RadiusMeters => radiusMeters;
        public float NominalDepthMeters => nominalDepthMeters;
        public float DepthVariationMeters => depthVariationMeters;
        public int Priority => priority;

        public bool IsValid =>
            !string.IsNullOrWhiteSpace(groundId) &&
            !string.IsNullOrWhiteSpace(regionId) &&
            !float.IsNaN(radiusMeters) && !float.IsInfinity(radiusMeters) && radiusMeters > 0f &&
            !float.IsNaN(nominalDepthMeters) && !float.IsInfinity(nominalDepthMeters) && nominalDepthMeters > 0f &&
            !float.IsNaN(depthVariationMeters) && !float.IsInfinity(depthVariationMeters) && depthVariationMeters >= 0f;

        public void Configure(
            string id,
            string region,
            FishHabitat groundHabitat,
            float radius,
            float depthMeters,
            float depthVariation,
            int groundPriority = 0)
        {
            groundId = string.IsNullOrWhiteSpace(id) ? "ground.unconfigured" : id.Trim();
            regionId = string.IsNullOrWhiteSpace(region) ? "greyhaven" : region.Trim().ToLowerInvariant();
            habitat = groundHabitat;
            radiusMeters = Mathf.Max(1f, radius);
            nominalDepthMeters = Mathf.Max(0.5f, depthMeters);
            depthVariationMeters = Mathf.Max(0f, depthVariation);
            priority = groundPriority;
        }
    }

    public readonly struct FishingGroundCandidate
    {
        public readonly string GroundId;
        public readonly string RegionId;
        public readonly Vector3 Center;
        public readonly float RadiusMeters;
        public readonly FishHabitat Habitat;
        public readonly float NominalDepthMeters;
        public readonly float DepthVariationMeters;
        public readonly int Priority;

        public FishingGroundCandidate(
            string groundId,
            string regionId,
            Vector3 center,
            float radiusMeters,
            FishHabitat habitat,
            float nominalDepthMeters,
            float depthVariationMeters,
            int priority = 0)
        {
            GroundId = groundId ?? string.Empty;
            RegionId = regionId ?? string.Empty;
            Center = center;
            RadiusMeters = radiusMeters;
            Habitat = habitat;
            NominalDepthMeters = nominalDepthMeters;
            DepthVariationMeters = depthVariationMeters;
            Priority = priority;
        }
    }

    /// <summary>
    /// Pure deterministic resolver for authored fishing grounds.
    /// Picks the highest-priority valid ground containing the cast point (ties break by horizontal distance).
    /// </summary>
    public static class FishingGroundResolver
    {
        public static bool TryResolve(
            IReadOnlyList<FishingGroundCandidate> grounds,
            string activeRegionId,
            Vector3 castPoint,
            out FishingGroundCandidate match,
            out float estimatedDepthMeters)
        {
            match = default(FishingGroundCandidate);
            estimatedDepthMeters = 0f;

            if (grounds == null || grounds.Count == 0 ||
                !IsFinite(castPoint.x) || !IsFinite(castPoint.z))
            {
                return false;
            }

            string normalizedRegion = string.IsNullOrWhiteSpace(activeRegionId)
                ? "greyhaven"
                : activeRegionId.Trim();

            bool found = false;
            int bestPriority = int.MinValue;
            float bestDistanceSqr = float.PositiveInfinity;

            for (int i = 0; i < grounds.Count; i++)
            {
                FishingGroundCandidate candidate = grounds[i];
                if (string.IsNullOrWhiteSpace(candidate.GroundId) ||
                    string.IsNullOrWhiteSpace(candidate.RegionId) ||
                    !IsFinite(candidate.RadiusMeters) || candidate.RadiusMeters <= 0f ||
                    !IsFinite(candidate.NominalDepthMeters) || candidate.NominalDepthMeters <= 0f ||
                    !IsFinite(candidate.Center.x) || !IsFinite(candidate.Center.z))
                {
                    continue;
                }

                if (!string.Equals(candidate.RegionId.Trim(), normalizedRegion, StringComparison.OrdinalIgnoreCase))
                    continue;

                float dx = castPoint.x - candidate.Center.x;
                float dz = castPoint.z - candidate.Center.z;
                float distSqr = dx * dx + dz * dz;
                float radiusSqr = candidate.RadiusMeters * candidate.RadiusMeters;
                if (distSqr > radiusSqr) continue;

                if (!found ||
                    candidate.Priority > bestPriority ||
                    (candidate.Priority == bestPriority && distSqr < bestDistanceSqr))
                {
                    found = true;
                    match = candidate;
                    bestPriority = candidate.Priority;
                    bestDistanceSqr = distSqr;
                }
            }

            if (!found) return false;

            float safeVariation = IsFinite(match.DepthVariationMeters) && match.DepthVariationMeters > 0f
                ? match.DepthVariationMeters
                : 0f;
            float normalizedDistance = Mathf.Clamp01(Mathf.Sqrt(bestDistanceSqr) / Mathf.Max(0.01f, match.RadiusMeters));
            estimatedDepthMeters = Mathf.Max(0.5f, match.NominalDepthMeters + (normalizedDistance - 0.5f) * 2f * safeVariation * 0.5f);
            return true;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
