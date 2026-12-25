using UnityEngine;

namespace WhereTheSoundingsEnd.NPC
{
    public enum NpcShelterState
    {
        NormalSchedule,
        CautiousIndoors,
        LockdownShelter
    }

    /// <summary>
    /// Evaluates whether Greyhaven residents remain at their working stations or shelter
    /// due to nightfall, rising panic, or escalating sea harshness.
    /// </summary>
    public static class NpcShelterPolicy
    {
        public static NpcShelterState EvaluateShelter(
            float hourOfDay,
            float seaDisturbance,
            float panicLevel,
            float harshness)
        {
            float safeHour = IsFinite(hourOfDay) ? Mathf.Repeat(hourOfDay, 24f) : 12f;
            bool isLateNight = safeHour >= 21f || safeHour < 5f;
            float dist = Sanitize01(seaDisturbance);
            float panic = Sanitize01(panicLevel);
            float h = Sanitize01(harshness);

            if (h >= 0.72f || panic >= 0.80f || dist >= 0.78f)
                return NpcShelterState.LockdownShelter;

            if (isLateNight || h >= 0.42f || panic >= 0.50f || dist >= 0.45f)
                return NpcShelterState.CautiousIndoors;

            return NpcShelterState.NormalSchedule;
        }

        public static string GetMoodDescriptor(NpcShelterState shelter, int relationshipScore)
        {
            if (shelter == NpcShelterState.LockdownShelter)
                return "barricaded and strained";
            if (shelter == NpcShelterState.CautiousIndoors)
                return relationshipScore >= 60 ? "quietly uneasy" : "guarded";
            return relationshipScore >= 75 ? "steady and welcoming" :
                   relationshipScore >= 45 ? "working" : "distant";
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
