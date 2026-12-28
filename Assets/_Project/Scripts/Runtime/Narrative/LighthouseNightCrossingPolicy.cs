using UnityEngine;

namespace WhereTheSoundingsEnd.Narrative
{
    public enum LighthouseNightCrossingStage
    {
        NotStarted,
        ArmedAtHarbour,
        Crossing,
        Completed
    }

    /// <summary>
    /// Authored Greyhaven night-crossing route and deterministic progression rules.
    /// These same approach points are used by the generated dockside hub.
    /// </summary>
    public static class LighthouseNightCrossingPolicy
    {
        public static readonly Vector3 HarbourApproachPoint = new Vector3(0f, 0f, 12f);
        public const float HarbourApproachRadius = 26f;
        public static readonly Vector3 LighthouseApproachPoint = new Vector3(-86f, 0f, -22f);
        public const float LighthouseApproachRadius = 27f;
        public const float MaximumDockingSpeed = 0.85f;

        public static LighthouseNightCrossingStage Advance(
            LighthouseNightCrossingStage current,
            Vector3 vesselPosition,
            float horizontalSpeed,
            bool isNight,
            bool vesselReady)
        {
            if (current == LighthouseNightCrossingStage.Completed)
                return LighthouseNightCrossingStage.Completed;
            if (!isNight || !vesselReady || !IsFinite(vesselPosition) ||
                !IsFinite(horizontalSpeed) || horizontalSpeed < 0f)
                return LighthouseNightCrossingStage.NotStarted;

            bool atHarbour = IsWithinHorizontalRadius(vesselPosition, HarbourApproachPoint, HarbourApproachRadius);
            bool atLighthouse = IsWithinHorizontalRadius(vesselPosition, LighthouseApproachPoint, LighthouseApproachRadius);
            bool safelyMooring = horizontalSpeed <= MaximumDockingSpeed;

            switch (current)
            {
                case LighthouseNightCrossingStage.NotStarted:
                    return atHarbour && safelyMooring
                        ? LighthouseNightCrossingStage.ArmedAtHarbour
                        : LighthouseNightCrossingStage.NotStarted;
                case LighthouseNightCrossingStage.ArmedAtHarbour:
                    return atHarbour
                        ? LighthouseNightCrossingStage.ArmedAtHarbour
                        : LighthouseNightCrossingStage.Crossing;
                case LighthouseNightCrossingStage.Crossing:
                    if (atLighthouse && safelyMooring)
                        return LighthouseNightCrossingStage.Completed;
                    if (atHarbour && safelyMooring)
                        return LighthouseNightCrossingStage.ArmedAtHarbour;
                    return LighthouseNightCrossingStage.Crossing;
                default:
                    return LighthouseNightCrossingStage.NotStarted;
            }
        }

        public static bool IsAtHarbour(Vector3 position)
        {
            return IsWithinHorizontalRadius(position, HarbourApproachPoint, HarbourApproachRadius);
        }

        public static bool IsAtLighthouse(Vector3 position)
        {
            return IsWithinHorizontalRadius(position, LighthouseApproachPoint, LighthouseApproachRadius);
        }

        public static bool IsWithinHorizontalRadius(Vector3 position, Vector3 centre, float radius)
        {
            if (!IsFinite(position) || !IsFinite(centre) || !IsFinite(radius) || radius <= 0f)
                return false;
            float dx = position.x - centre.x;
            float dz = position.z - centre.z;
            return dx * dx + dz * dz <= radius * radius;
        }

        private static bool IsFinite(Vector3 value)
        {
            return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
