using UnityEngine;

namespace WhereTheSoundingsEnd.Streaming
{
    /// <summary>Pure distance rules for area preloading and unload hysteresis.</summary>
    public static class AreaStreamingPolicy
    {
        public static bool IsValidRadii(float preloadRadius, float unloadRadius)
        {
            return IsFinite(preloadRadius) &&
                   IsFinite(unloadRadius) &&
                   preloadRadius > 0f &&
                   unloadRadius > preloadRadius;
        }

        public static bool ShouldPreload(float distance, float preloadRadius)
        {
            return IsFinite(distance) &&
                   IsFinite(preloadRadius) &&
                   distance >= 0f &&
                   preloadRadius > 0f &&
                   distance <= preloadRadius;
        }

        public static bool ShouldUnload(float distance, float unloadRadius)
        {
            return IsFinite(distance) &&
                   IsFinite(unloadRadius) &&
                   distance >= 0f &&
                   unloadRadius > 0f &&
                   distance > unloadRadius;
        }

        /// <summary>Disables area rendering outside preload range while retaining loaded scene assets for quick re-entry.</summary>
        public static bool ShouldStandby(float distance, float preloadRadius)
        {
            return IsFinite(distance) && IsFinite(preloadRadius) &&
                   distance >= 0f && preloadRadius > 0f && distance > preloadRadius;
        }

        /// <summary>
        /// Projects a look-ahead point along the player's horizontal POV direction and returns the
        /// shorter horizontal distance to the area center (current position vs. look-ahead point).
        /// </summary>
        public static float CalculateEffectivePreloadDistance(
            Vector3 playerPosition,
            Vector3 viewForward,
            Vector3 areaCenter,
            float lookAheadMeters)
        {
            float directDistance = HorizontalDistance(playerPosition, areaCenter);
            if (!IsFinite(lookAheadMeters) || lookAheadMeters <= 0f)
                return directDistance;

            Vector3 flatForward = new Vector3(viewForward.x, 0f, viewForward.z);
            float forwardMagSqr = flatForward.sqrMagnitude;
            if (!IsFinite(forwardMagSqr) || forwardMagSqr <= 0.0001f)
                return directDistance;

            Vector3 lookAheadPoint = playerPosition + (flatForward / Mathf.Sqrt(forwardMagSqr)) * lookAheadMeters;
            float lookAheadDistance = HorizontalDistance(lookAheadPoint, areaCenter);
            return Mathf.Min(directDistance, lookAheadDistance);
        }

        /// <summary>
        /// Ranks queued loads so areas directly inside the player's forward POV cone load before
        /// off-axis or behind-camera areas. Higher value means higher priority.
        /// </summary>
        public static float CalculateViewPriority(
            Vector3 playerPosition,
            Vector3 viewForward,
            Vector3 areaCenter)
        {
            Vector3 toArea = new Vector3(areaCenter.x - playerPosition.x, 0f, areaCenter.z - playerPosition.z);
            float distance = toArea.magnitude;
            float proximityScore = 1f / (1f + distance * 0.02f);

            Vector3 flatForward = new Vector3(viewForward.x, 0f, viewForward.z);
            if (!IsFinite(flatForward.sqrMagnitude) || flatForward.sqrMagnitude <= 0.0001f || distance <= 0.0001f)
                return proximityScore;

            float alignment = Vector3.Dot(flatForward.normalized, toArea / distance);
            return alignment * 1.5f + proximityScore;
        }

        private static float HorizontalDistance(Vector3 first, Vector3 second)
        {
            float dx = first.x - second.x;
            float dz = first.z - second.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
