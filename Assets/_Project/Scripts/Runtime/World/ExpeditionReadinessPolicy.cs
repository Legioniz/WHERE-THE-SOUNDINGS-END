using System;
using System.Collections.Generic;
using UnityEngine;

namespace WhereTheSoundingsEnd.World
{
    public enum DepartureReadinessLevel
    {
        Ready,
        Caution,
        CriticalWarning
    }

    public readonly struct ExpeditionReadinessReport
    {
        public readonly DepartureReadinessLevel Level;
        public readonly IReadOnlyList<string> Warnings;
        public readonly string SummaryLine;

        public ExpeditionReadinessReport(
            DepartureReadinessLevel level,
            IReadOnlyList<string> warnings,
            string summaryLine)
        {
            Level = level;
            Warnings = warnings ?? Array.Empty<string>();
            SummaryLine = summaryLine ?? string.Empty;
        }
    }

    /// <summary>
    /// Pre-departure readiness check helping players connect harbour preparation (fuel, hull,
    /// engine, bait, cargo room, and night/harshness risk) to the expedition loop.
    /// </summary>
    public static class ExpeditionReadinessPolicy
    {
        public static ExpeditionReadinessReport Evaluate(
            float hullIntegrityNormalized,
            float engineConditionNormalized,
            float fuelNormalized,
            int availableBaitCount,
            bool isHoldFull,
            bool isNight,
            float worldHarshness)
        {
            List<string> warnings = new List<string>();
            bool critical = false;

            float hull = Sanitize01(hullIntegrityNormalized);
            float engine = Sanitize01(engineConditionNormalized);
            float fuel = Sanitize01(fuelNormalized);
            float harshness = Sanitize01(worldHarshness);

            if (hull < 0.35f)
            {
                warnings.Add("Hull integrity critically low — repair at Tomas's shed.");
                critical = true;
            }
            else if (hull < 0.65f)
            {
                warnings.Add("Hull shows wear; outer squalls may breach it.");
            }

            if (engine < 0.40f)
            {
                warnings.Add("Engine worn — thrust and steering authority reduced.");
                critical = true;
            }

            if (fuel < 0.20f)
            {
                warnings.Add("Main tank nearly dry — only low-power reserve remains.");
                critical = true;
            }
            else if (fuel < 0.45f)
            {
                warnings.Add("Fuel below half; plan a short loop.");
            }

            if (availableBaitCount <= 0)
            {
                warnings.Add("No bait aboard — visit Inez before fishing.");
            }

            if (isHoldFull)
            {
                warnings.Add("Cargo hold is full — sell catches at Mara's market first.");
            }

            if (isNight && harshness >= 0.45f)
            {
                warnings.Add("Night departure in harsh waters — expect elevated predator activity.");
            }

            DepartureReadinessLevel level = critical
                ? DepartureReadinessLevel.CriticalWarning
                : warnings.Count > 0
                    ? DepartureReadinessLevel.Caution
                    : DepartureReadinessLevel.Ready;

            string summary = level == DepartureReadinessLevel.Ready
                ? "VESSEL READY FOR DEPARTURE"
                : level == DepartureReadinessLevel.Caution
                    ? "DEPART WITH CAUTION (" + warnings.Count + " note" + (warnings.Count == 1 ? "" : "s") + ")"
                    : "DEPARTURE RISK: CRITICAL (" + warnings.Count + " warning" + (warnings.Count == 1 ? "" : "s") + ")";

            return new ExpeditionReadinessReport(level, warnings, summary);
        }

        private static float Sanitize01(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) ? Mathf.Clamp01(value) : 0f;
        }
    }
}
