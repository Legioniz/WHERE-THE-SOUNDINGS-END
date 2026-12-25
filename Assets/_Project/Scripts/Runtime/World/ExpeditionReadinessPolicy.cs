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

        /// <summary>
        /// Computes a deterministic 0-100 departure risk score from vessel condition and conditions.
        /// 0 indicates ideal readiness; 100 indicates extreme hazard.
        /// </summary>
        public static int CalculateRiskScore(
            float hullIntegrityNormalized,
            float engineConditionNormalized,
            float fuelNormalized,
            int availableBaitCount,
            bool isHoldFull,
            bool isNight,
            float worldHarshness)
        {
            float hull = Sanitize01(hullIntegrityNormalized);
            float engine = Sanitize01(engineConditionNormalized);
            float fuel = Sanitize01(fuelNormalized);
            float harshness = Sanitize01(worldHarshness);

            int score = 0;
            if (hull < 0.35f) score += 30;
            else if (hull < 0.65f) score += 12;

            if (engine < 0.40f) score += 25;
            else if (engine < 0.65f) score += 8;

            if (fuel < 0.20f) score += 25;
            else if (fuel < 0.45f) score += 10;

            if (availableBaitCount <= 0) score += 8;
            if (isHoldFull) score += 10;
            if (isNight && harshness >= 0.45f) score += 15;
            else if (harshness >= 0.70f) score += 8;

            return score > 100 ? 100 : score;
        }

        /// <summary>
        /// Quick go/no-go check before leaving sheltered coastal waters for outer squalls.
        /// </summary>
        public static bool CanSafelyAttemptOuterWaters(
            float hullIntegrityNormalized,
            float engineConditionNormalized,
            float fuelNormalized,
            bool isNight,
            float worldHarshness)
        {
            float hull = Sanitize01(hullIntegrityNormalized);
            float engine = Sanitize01(engineConditionNormalized);
            float fuel = Sanitize01(fuelNormalized);
            float harshness = Sanitize01(worldHarshness);

            if (hull < 0.65f || engine < 0.60f || fuel < 0.45f)
                return false;
            if (isNight && harshness >= 0.65f)
                return false;
            return true;
        }

        /// <summary>
        /// Formats a readiness report into a concise, display-ready breakdown string.
        /// </summary>
        public static string BuildRiskBreakdown(ExpeditionReadinessReport report)
        {
            string summary = string.IsNullOrWhiteSpace(report.SummaryLine)
                ? "VESSEL READY FOR DEPARTURE"
                : report.SummaryLine;
            if (report.Warnings == null || report.Warnings.Count == 0)
                return summary;

            string[] lines = new string[report.Warnings.Count + 1];
            lines[0] = summary;
            for (int i = 0; i < report.Warnings.Count; i++)
                lines[i + 1] = "- " + report.Warnings[i];
            return string.Join("\n", lines);
        }

        private static float Sanitize01(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) ? Mathf.Clamp01(value) : 0f;
        }
    }
}
