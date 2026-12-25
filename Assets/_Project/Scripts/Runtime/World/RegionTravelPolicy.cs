using System;
using System.Collections.Generic;

namespace WhereTheSoundingsEnd.World
{
    public readonly struct RegionRoute
    {
        public readonly string FromRegionId;
        public readonly string ToRegionId;
        public readonly string RequiredPermitRegionId;
        public readonly float MinimumHullIntegrity;

        public RegionRoute(
            string fromRegionId,
            string toRegionId,
            string requiredPermitRegionId = null,
            float minimumHullIntegrity = 0f)
        {
            FromRegionId = fromRegionId ?? string.Empty;
            ToRegionId = toRegionId ?? string.Empty;
            RequiredPermitRegionId = requiredPermitRegionId ?? string.Empty;
            MinimumHullIntegrity = minimumHullIntegrity < 0f ? 0f : minimumHullIntegrity;
        }
    }

    public readonly struct RegionTravelDecision
    {
        public readonly bool Allowed;
        public readonly string Reason;

        public RegionTravelDecision(bool allowed, string reason)
        {
            Allowed = allowed;
            Reason = reason ?? string.Empty;
        }
    }

    /// <summary>
    /// Deterministic inter-region travel rules across the six documented regions.
    /// Does not reveal unvisited region names on the chart or bypass physical entry discovery.
    /// </summary>
    public static class RegionTravelPolicy
    {
        public static readonly RegionRoute[] Routes =
        {
            new RegionRoute("greyhaven", "the_shallows", null, 0f),
            new RegionRoute("the_shallows", "greyhaven", null, 0f),
            new RegionRoute("the_shallows", "blackrock_reach", null, 20f),
            new RegionRoute("blackrock_reach", "the_shallows", null, 0f),
            new RegionRoute("blackrock_reach", "the_outer_shoals", "the_outer_shoals", 35f),
            new RegionRoute("the_outer_shoals", "blackrock_reach", null, 0f),
            new RegionRoute("the_shallows", "the_drowned_parish", "the_drowned_parish", 30f),
            new RegionRoute("the_drowned_parish", "the_shallows", null, 0f),
            new RegionRoute("the_outer_shoals", "the_hollow_trench", "the_hollow_trench", 55f),
            new RegionRoute("the_hollow_trench", "the_outer_shoals", null, 0f)
        };

        public static bool TryFindRoute(string fromRegionId, string toRegionId, out RegionRoute route)
        {
            route = default(RegionRoute);
            if (string.IsNullOrWhiteSpace(fromRegionId) || string.IsNullOrWhiteSpace(toRegionId))
                return false;

            string from = fromRegionId.Trim().ToLowerInvariant();
            string to = toRegionId.Trim().ToLowerInvariant();
            for (int i = 0; i < Routes.Length; i++)
            {
                if (string.Equals(Routes[i].FromRegionId, from, StringComparison.Ordinal) &&
                    string.Equals(Routes[i].ToRegionId, to, StringComparison.Ordinal))
                {
                    route = Routes[i];
                    return true;
                }
            }
            return false;
        }

        public static RegionTravelDecision CanTravel(
            string fromRegionId,
            string toRegionId,
            float hullIntegrity,
            float vesselSpeedMetersPerSecond,
            bool hasRequiredPermit,
            bool isGameplayBusy)
        {
            if (isGameplayBusy)
                return new RegionTravelDecision(false, "Finish the active interaction before leaving the region.");

            RegionRoute route;
            if (!TryFindRoute(fromRegionId, toRegionId, out route))
                return new RegionTravelDecision(false, "No charted sea passage connects these regions.");

            if (!string.IsNullOrEmpty(route.RequiredPermitRegionId) && !hasRequiredPermit)
                return new RegionTravelDecision(false, "A harbour clearance permit is required for this passage.");

            if (hullIntegrity < route.MinimumHullIntegrity)
                return new RegionTravelDecision(false, "Hull integrity is too low for the outer passage.");

            if (vesselSpeedMetersPerSecond > 6.5f)
                return new RegionTravelDecision(false, "Reduce speed before crossing the regional boundary.");

            return new RegionTravelDecision(true, "Passage clear.");
        }

        public static List<string> GetAdjacentRegions(string regionId)
        {
            List<string> results = new List<string>();
            if (string.IsNullOrWhiteSpace(regionId)) return results;
            string from = regionId.Trim().ToLowerInvariant();
            for (int i = 0; i < Routes.Length; i++)
            {
                if (string.Equals(Routes[i].FromRegionId, from, StringComparison.Ordinal))
                    results.Add(Routes[i].ToRegionId);
            }
            return results;
        }
    }
}
