using System;
using System.Collections.Generic;

namespace WhereTheSoundingsEnd.Narrative
{
    public readonly struct HistoricalTimelineEntry
    {
        public readonly string EntryId;
        public readonly int RelativeYear;
        public readonly string RegionId;
        public readonly string Title;
        public readonly string Summary;
        public readonly bool IsUnresolvedMystery;

        public HistoricalTimelineEntry(
            string entryId,
            int relativeYear,
            string regionId,
            string title,
            string summary,
            bool isUnresolvedMystery)
        {
            EntryId = entryId ?? string.Empty;
            RelativeYear = relativeYear;
            RegionId = string.IsNullOrWhiteSpace(regionId) ? "greyhaven" : regionId.Trim().ToLowerInvariant();
            Title = title ?? string.Empty;
            Summary = summary ?? string.Empty;
            IsUnresolvedMystery = isUnresolvedMystery;
        }
    }

    public readonly struct PlotActBeat
    {
        public readonly int ActNumber;
        public readonly string BeatId;
        public readonly string RegionId;
        public readonly string Title;
        public readonly string Premise;
        public readonly string LinkedArtifactOrClueId;

        public PlotActBeat(
            int actNumber,
            string beatId,
            string regionId,
            string title,
            string premise,
            string linkedArtifactOrClueId)
        {
            ActNumber = actNumber;
            BeatId = beatId ?? string.Empty;
            RegionId = string.IsNullOrWhiteSpace(regionId) ? "greyhaven" : regionId.Trim().ToLowerInvariant();
            Title = title ?? string.Empty;
            Premise = premise ?? string.Empty;
            LinkedArtifactOrClueId = linkedArtifactOrClueId ?? string.Empty;
        }
    }

    public readonly struct RegionOverview
    {
        public readonly string RegionId;
        public readonly string DisplayName;
        public readonly string Summary;

        public RegionOverview(string regionId, string displayName, string summary)
        {
            RegionId = string.IsNullOrWhiteSpace(regionId) ? "greyhaven" : regionId.Trim().ToLowerInvariant();
            DisplayName = displayName ?? string.Empty;
            Summary = summary ?? string.Empty;
        }
    }

    /// <summary>
    /// Canon-aligned relative chronology (Year -40 relocation, Year -11 bell silence, Year -8 Orison loss, Year 0 opening)
    /// and four-act plot beat catalog derived from docs/02_LORE_AND_WORLD/TIMELINE.md.
    /// Keeps the Choir's origin deliberately unresolved and distinguishes the three separate bells.
    /// </summary>
    public static class RegionalHistoryAndPlotCatalog
    {
        public const int DrownedParishRelocationYear = -40;
        public const int LighthouseBellSilentYear = -11;
        public const int OrisonLossYear = -8;
        public const int OpeningYear = 0;

        public static readonly RegionOverview[] RegionOverviews =
        {
            new RegionOverview(
                "greyhaven",
                "Greyhaven",
                "The working harbour upslope from the old inlet, anchored by the west-headland lighthouse whose bell has not been confirmed since Year -11."),
            new RegionOverview(
                "the_shallows",
                "The Shallows",
                "Working reef flats and the Glass Channel where living currents test obsolete charts and establish an ordinary acoustic baseline."),
            new RegionOverview(
                "blackrock_reach",
                "Blackrock Reach",
                "Basalt walls and the Glass Cave where natural tide echoes complicate every sounding return until verified by bearing."),
            new RegionOverview(
                "the_outer_shoals",
                "The Outer Shoals",
                "Exposed banks north of the Long Ridge carrying drifted markers and survey plates older than the Orison loss."),
            new RegionOverview(
                "the_drowned_parish",
                "The Drowned Parish",
                "The submerged lower district abandoned around Year -40, holding its own empty bell mount distinct from Greyhaven's headland bell."),
            new RegionOverview(
                "the_hollow_trench",
                "The Hollow Trench",
                "The deep canyon edge along the route where the Orison vanished in Year -8 and where reliable soundings finally give way.")
        };

        public static readonly HistoricalTimelineEntry[] Timeline =
        {
            new HistoricalTimelineEntry(
                "hist.drowned_parish_relocation", DrownedParishRelocationYear, "the_drowned_parish",
                "Gradual Abandonment of the Lower District",
                "Families carried sill beams and iron fasteners upslope over several winters before water overtook the lower landing.",
                false),
            new HistoricalTimelineEntry(
                "hist.greyhaven_bell_silent", LighthouseBellSilentYear, "greyhaven",
                "Last Confirmed Lighthouse Bell Sounding",
                "The west-headland bell is inspected after Year -11, but no keeper confirms another ring. The reason it stopped remains unknown.",
                true),
            new HistoricalTimelineEntry(
                "hist.orison_lost", OrisonLossYear, "the_hollow_trench",
                "Loss of Survey Vessel Orison",
                "Three years after the bell went silent, the Orison disappears along the deep-water route. Only the apprentice Sounder is recovered.",
                true),
            new HistoricalTimelineEntry(
                "hist.three_boats_opening", OpeningYear, "greyhaven",
                "Three Boats Beyond the Outer Marker",
                "One boat returns from beyond the outer marker; two remain missing. The returning skipper repeatedly asks whether the lighthouse bell is still ringing.",
                true),
            new HistoricalTimelineEntry(
                "hist.western_mudflat_buoy", OpeningYear, "greyhaven",
                "The Silent Buoy at Western Mudflat",
                "A sounding buoy washes into Greyhaven's western mudflat. The Harbourmaster asks you to recover it and keep its transmitter switched off.",
                true)
        };

        public static readonly PlotActBeat[] ActBeats =
        {
            new PlotActBeat(
                1, "act1.buoy_recovery", "greyhaven",
                "Recover the Drifted Buoy",
                "Bring back the sounding buoy from the western mudflat without activating it.",
                "clue.bell_log"),
            new PlotActBeat(
                1, "act1.four_accounts", "greyhaven",
                "Compare Four Independent Accounts",
                "Cross-check the Harbourmaster's silent-bell log, Mara's cold-centred catches, Tomas's hull scoring, and Inez's untorn empty net.",
                "clue.net_return"),
            new PlotActBeat(
                2, "act2.shallows_baseline", "the_shallows",
                "Establish the Living Reef Baseline",
                "Contrast obsolete reef charts against current water depths in the Glass Channel and Split Reef.",
                "shallows.reef_marker_plate"),
            new PlotActBeat(
                2, "act2.blackrock_echo", "blackrock_reach",
                "Separate Echo from Anomaly",
                "Examine reflected knocks outside the Glass Cave and Lee Shelf before attributing them to the Choir.",
                "blackrock.glass_cave_note"),
            new PlotActBeat(
                2, "act2.outer_shoals_drift", "the_outer_shoals",
                "Trace the Older Survey Record",
                "Recover pre-Orison lead-line and buoy maintenance records north of the Long Ridge.",
                "outer_shoals.buoy_date_plate"),
            new PlotActBeat(
                3, "act3.parish_records", "the_drowned_parish",
                "Reconstruct the Diversion",
                "Piece together the Drowned Parish's layered relocation and the missing bell mount, distinct from Greyhaven's lighthouse bell.",
                "drowned_parish.bell_house_plate"),
            new PlotActBeat(
                4, "act4.last_sounding", "the_hollow_trench",
                "The Last Reliable Return",
                "At the canyon edge of the Hollow Trench, choose explicitly to follow, silence, or mark the signal.",
                "hollow_trench.slope_depth_strip")
        };

        public static List<HistoricalTimelineEntry> GetHistoryForRegion(string regionId)
        {
            List<HistoricalTimelineEntry> matches = new List<HistoricalTimelineEntry>();
            if (string.IsNullOrWhiteSpace(regionId)) return matches;
            string normalized = regionId.Trim().ToLowerInvariant();
            for (int i = 0; i < Timeline.Length; i++)
            {
                if (string.Equals(Timeline[i].RegionId, normalized, StringComparison.Ordinal))
                    matches.Add(Timeline[i]);
            }
            return matches;
        }

        public static string FormatRelativeYear(int relativeYear)
        {
            return "Year " + relativeYear;
        }

        public static bool GetRegionOverview(string regionId, out RegionOverview overview)
        {
            overview = default(RegionOverview);
            if (string.IsNullOrWhiteSpace(regionId)) return false;
            string normalized = regionId.Trim().ToLowerInvariant();
            for (int i = 0; i < RegionOverviews.Length; i++)
            {
                if (string.Equals(RegionOverviews[i].RegionId, normalized, StringComparison.Ordinal))
                {
                    overview = RegionOverviews[i];
                    return true;
                }
            }
            return false;
        }

        public static List<HistoricalTimelineEntry> GetOrderedTimeline()
        {
            List<HistoricalTimelineEntry> ordered = new List<HistoricalTimelineEntry>(Timeline);
            ordered.Sort((a, b) => a.RelativeYear.CompareTo(b.RelativeYear));
            return ordered;
        }

        public static List<PlotActBeat> GetBeatsForAct(int actNumber)
        {
            List<PlotActBeat> matches = new List<PlotActBeat>();
            for (int i = 0; i < ActBeats.Length; i++)
            {
                if (ActBeats[i].ActNumber == actNumber)
                    matches.Add(ActBeats[i]);
            }
            return matches;
        }
    }
}
