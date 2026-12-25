using System;
using System.Collections.Generic;
using UnityEngine;

namespace WhereTheSoundingsEnd.World
{
    public sealed class RegionalArtifactSpec
    {
        public readonly string ArtifactId;
        public readonly string RegionId;
        public readonly HistoricalArtifactType ArtifactType;
        public readonly string DisplayName;
        public readonly string DateOrPeriod;
        public readonly string ConditionSummary;
        public readonly string Provenance;
        public readonly string ReadingText;
        public readonly Vector3 LocalPosition;

        public RegionalArtifactSpec(
            string artifactId,
            string regionId,
            HistoricalArtifactType artifactType,
            string displayName,
            string dateOrPeriod,
            string conditionSummary,
            string provenance,
            string readingText,
            Vector3 localPosition)
        {
            ArtifactId = artifactId;
            RegionId = regionId;
            ArtifactType = artifactType;
            DisplayName = displayName;
            DateOrPeriod = dateOrPeriod;
            ConditionSummary = conditionSummary;
            Provenance = provenance;
            ReadingText = readingText;
            LocalPosition = localPosition;
        }
    }

    /// <summary>
    /// Stable-ID catalog of proposed archival artifacts for the five regions outside Greyhaven.
    /// IDs are distinct from Greyhaven's existing six artifacts and carry no chart-mark or quest-gate side effects.
    /// </summary>
    public static class RegionalArtifactCatalog
    {
        public static readonly RegionalArtifactSpec[] AllNonGreyhavenSpecs =
        {
            // The Shallows
            new RegionalArtifactSpec(
                "shallows.reef_marker_plate", "the_shallows", HistoricalArtifactType.Map,
                "Obsolete Split Reef Bearing Card", "Period uncertain (pre-relocation)",
                "Salt-bleached oilcloth; corners torn around brass grommets.",
                "Tucked beneath a surviving marker socket on the outer reef head.",
                "Two pencil bearings converge on a cut that has since silted over. No date or surveyor initials remain.",
                new Vector3(-28f, 0.25f, 18f)),
            new RegionalArtifactSpec(
                "shallows.nursery_tally_slate", "the_shallows", HistoricalArtifactType.Logbook,
                "Ribbon Meadow Season Slate", "Recurring local use",
                "Chipped dark slate; faint chalk tallies along one edge.",
                "Wedged beside the low working-edge stakes.",
                "Counts are grouped by tide window rather than calendar month. Three columns are deliberately erased.",
                new Vector3(34f, 0.25f, -14f)),

            // Blackrock Reach
            new RegionalArtifactSpec(
                "blackrock.camp_hammer_pair", "blackrock_reach", HistoricalArtifactType.Tool,
                "Mismatched Sounding Hammers", "Seasonal use",
                "Two iron heads with uneven peen wear; shafts replaced.",
                "Left behind the Lee Shelf stone windbreak.",
                "One face is pitted by sharp rock strikes, the other worn smooth in a narrow crescent. Neither bears a maker's stamp.",
                new Vector3(-42f, 0.35f, 22f)),
            new RegionalArtifactSpec(
                "blackrock.glass_cave_note", "blackrock_reach", HistoricalArtifactType.Letter,
                "Folded Surge-Window Warning", "Undated",
                "Heavy rag paper stained brown along the fold.",
                "Weighted inside a dry recess outside the Glass Cave mouth.",
                "\"Count the return twice before committing the stern line. The second knock is not always the sea wall.\"",
                new Vector3(26f, 0.35f, 38f)),

            // The Outer Shoals
            new RegionalArtifactSpec(
                "outer_shoals.buoy_date_plate", "the_outer_shoals", HistoricalArtifactType.SurveyEquipment,
                "Severed Marker Date Plate", "Year -11 maintenance cycle",
                "Oxidized bronze; one rivet sheared cleanly off.",
                "Recovered beside the empty lamp housing north of the Long Ridge.",
                "Stamped station numerals match no current coastal list. The anchor chain is absent from the mooring eye.",
                new Vector3(48f, 0.3f, -32f)),
            new RegionalArtifactSpec(
                "outer_shoals.three_bearings_lead", "the_outer_shoals", HistoricalArtifactType.Tool,
                "Annotated Lead Line Reel", "Pre-Orison survey era",
                "Splintered hardwood frame; waxed twine knotted every fathom.",
                "Resting on the abandoned temporary work platform.",
                "Several fathom marks are double-whipped in dark thread, as though a second observer disagreed with the original tally.",
                new Vector3(-62f, 0.3f, 24f)),

            // The Drowned Parish
            new RegionalArtifactSpec(
                "drowned_parish.record_room_receipts", "the_drowned_parish", HistoricalArtifactType.Logbook,
                "Water-Warped Timber Receipts", "Layered settlement era",
                "Bundle of brittle slips fused at the lower corner.",
                "Behind a later shelving partition in the Record Room footprint.",
                "Entries list reused sill beams and iron fasteners carted upslope in three separate winters.",
                new Vector3(-18f, 0.35f, -26f)),
            new RegionalArtifactSpec(
                "drowned_parish.bell_house_plate", "the_drowned_parish", HistoricalArtifactType.Photograph,
                "Cracked Glass Plate — Bell Mount", "Late Parish period",
                "Emulsion flaking around the diagonal fracture; image partly legible.",
                "Dry niche beneath the former Record Room threshold.",
                "Shows the empty bolted mount against overcast sky. The bell itself is already missing from the frame.",
                new Vector3(22f, 0.35f, 14f)),

            // The Hollow Trench
            new RegionalArtifactSpec(
                "hollow_trench.transducer_housing", "the_hollow_trench", HistoricalArtifactType.SurveyEquipment,
                "Recovered Transducer Housing", "Year -8 survey period",
                "Pressure-scored alloy casing; cable cleanly parted.",
                "Upper Slope survey line anchor point.",
                "Serial etching belongs to an older coastal vessel registry. The internal storage cylinder has been removed.",
                new Vector3(-55f, 0.3f, -35f)),
            new RegionalArtifactSpec(
                "hollow_trench.slope_depth_strip", "the_hollow_trench", HistoricalArtifactType.Map,
                "Fragmented Bathymetric Strip", "Year -8 (attribution unverified)",
                "Curled thermal paper sealed in cracked acetate.",
                "Weighted clip near the canyon-edge reference mount.",
                "Three consecutive traces dip abruptly past chart limit before returning a flat shelf for forty seconds.",
                new Vector3(68f, 0.3f, 44f))
        };

        public static List<RegionalArtifactSpec> GetForRegion(string regionId)
        {
            List<RegionalArtifactSpec> matches = new List<RegionalArtifactSpec>();
            if (string.IsNullOrWhiteSpace(regionId)) return matches;

            string normalized = regionId.Trim().ToLowerInvariant();
            for (int i = 0; i < AllNonGreyhavenSpecs.Length; i++)
            {
                if (string.Equals(AllNonGreyhavenSpecs[i].RegionId, normalized, StringComparison.Ordinal))
                    matches.Add(AllNonGreyhavenSpecs[i]);
            }
            return matches;
        }
    }
}
