using System;
using System.Collections.Generic;

namespace WhereTheSoundingsEnd.World
{
    public enum LegendRarity
    {
        Mythic = 0,
        Legend = 1
    }

    public readonly struct MythicalCreatureSpec
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly string FolkloreTitle;
        public readonly LegendRarity Rarity;
        public readonly string RegionId;
        public readonly string ArtResourcePath;
        public readonly string SilhouetteResourcePath;
        public readonly float MinDread01;
        public readonly bool RequiresNight;
        public readonly float ObservationRadiusMeters;
        public readonly string EncounterCaption;
        public readonly string WhisperHint;

        public MythicalCreatureSpec(
            string id,
            string displayName,
            string folkloreTitle,
            LegendRarity rarity,
            string regionId,
            string artResourcePath,
            string silhouetteResourcePath,
            float minDread01,
            bool requiresNight,
            float observationRadiusMeters,
            string encounterCaption,
            string whisperHint)
        {
            Id = id ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            FolkloreTitle = folkloreTitle ?? string.Empty;
            Rarity = rarity;
            RegionId = regionId ?? string.Empty;
            ArtResourcePath = artResourcePath ?? string.Empty;
            SilhouetteResourcePath = silhouetteResourcePath ?? string.Empty;
            MinDread01 = Clamp01Finite(minDread01);
            RequiresNight = requiresNight;
            ObservationRadiusMeters = IsFinite(observationRadiusMeters) && observationRadiusMeters > 0f
                ? observationRadiusMeters
                : 48f;
            EncounterCaption = encounterCaption ?? string.Empty;
            WhisperHint = whisperHint ?? string.Empty;
        }

        private static float Clamp01Finite(float value)
        {
            if (!IsFinite(value)) return 0f;
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }

    /// <summary>
    /// Pure C# folklore registry and deterministic spawn/gating policy for the six
    /// canon-aligned North Atlantic maritime legends in Where the Soundings End.
    /// </summary>
    public static class MythicalCreaturePolicy
    {
        public const float MaxSpawnChance = 0.45f;

        public static readonly MythicalCreatureSpec[] Legends =
        {
            new MythicalCreatureSpec(
                id: "pale_leviathan",
                displayName: "The Pale Leviathan",
                folkloreTitle: "Salt-Scarred Sovereign",
                rarity: LegendRarity.Legend,
                regionId: "the_hollow_trench",
                artResourcePath: "Art/legends/pale_leviathan",
                silhouetteResourcePath: "Art/silhouettes/pale_leviathan_silhouette",
                minDread01: 0.72f,
                requiresNight: true,
                observationRadiusMeters: 64f,
                encounterCaption: "A ridge of chalk-white hide turns beneath the black swell.",
                whisperHint: "Kill the lamp when the sounding stops returning."),
            new MythicalCreatureSpec(
                id: "drowned_bell_keeper",
                displayName: "The Bell-Keeper",
                folkloreTitle: "Watcher of the Lower Mount",
                rarity: LegendRarity.Mythic,
                regionId: "the_drowned_parish",
                artResourcePath: "Art/legends/drowned_bell_keeper",
                silhouetteResourcePath: "Art/silhouettes/drowned_bell_keeper_silhouette",
                minDread01: 0.52f,
                requiresNight: true,
                observationRadiusMeters: 52f,
                encounterCaption: "Bronze tolls once from deeper water than any steeple stands.",
                whisperHint: "Answer no bell that rings without a buoy."),
            new MythicalCreatureSpec(
                id: "blackrock_wyrm",
                displayName: "Blackrock Wyrm",
                folkloreTitle: "Coil of the Backwash",
                rarity: LegendRarity.Mythic,
                regionId: "blackrock_reach",
                artResourcePath: "Art/legends/blackrock_wyrm",
                silhouetteResourcePath: "Art/silhouettes/blackrock_wyrm_silhouette",
                minDread01: 0.34f,
                requiresNight: false,
                observationRadiusMeters: 48f,
                encounterCaption: "Dark wet loops slip between the basalt teeth against the tide.",
                whisperHint: "Hold your bearing off the leeward surge."),
            new MythicalCreatureSpec(
                id: "shoals_kraken_arm",
                displayName: "Shoals Kraken",
                folkloreTitle: "The Reach Beneath the Ridge",
                rarity: LegendRarity.Legend,
                regionId: "the_outer_shoals",
                artResourcePath: "Art/legends/shoals_kraken_arm",
                silhouetteResourcePath: "Art/silhouettes/shoals_kraken_arm_silhouette",
                minDread01: 0.48f,
                requiresNight: true,
                observationRadiusMeters: 56f,
                encounterCaption: "A pale-suckered arc rises past the marker, then folds back into foam.",
                whisperHint: "Do not drag gear across the dark shelf after dusk."),
            new MythicalCreatureSpec(
                id: "oarfish_sovereign",
                displayName: "Oarfish Sovereign",
                folkloreTitle: "Crowned Omen of the Shelf",
                rarity: LegendRarity.Mythic,
                regionId: "the_shallows",
                artResourcePath: "Art/legends/oarfish_sovereign",
                silhouetteResourcePath: "Art/silhouettes/oarfish_sovereign_silhouette",
                minDread01: 0.22f,
                requiresNight: false,
                observationRadiusMeters: 44f,
                encounterCaption: "A ribbon of hammered silver and crimson crest glides near the keel.",
                whisperHint: "Old skippers turn home when the silver banner surfaces."),
            new MythicalCreatureSpec(
                id: "lantern_angler_god",
                displayName: "The Trench Lantern",
                folkloreTitle: "False Star of the Margin",
                rarity: LegendRarity.Legend,
                regionId: "the_hollow_trench",
                artResourcePath: "Art/legends/lantern_angler_god",
                silhouetteResourcePath: "Art/silhouettes/lantern_angler_god_silhouette",
                minDread01: 0.80f,
                requiresNight: true,
                observationRadiusMeters: 60f,
                encounterCaption: "A cold amber spark hangs motionless ahead where no vessel should be.",
                whisperHint: "Every beacon on the chart blinks; this one waits.")
        };

        public static IReadOnlyList<MythicalCreatureSpec> All => Legends;

        public static bool TryGetById(string id, out MythicalCreatureSpec spec)
        {
            spec = default(MythicalCreatureSpec);
            if (string.IsNullOrWhiteSpace(id)) return false;

            string trimmed = id.Trim();
            for (int i = 0; i < Legends.Length; i++)
            {
                if (string.Equals(Legends[i].Id, trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    spec = Legends[i];
                    return true;
                }
            }
            return false;
        }

        public static MythicalCreatureSpec[] GetByRegion(string regionId)
        {
            if (string.IsNullOrWhiteSpace(regionId))
                return Array.Empty<MythicalCreatureSpec>();

            string normalized = regionId.Trim().ToLowerInvariant();
            List<MythicalCreatureSpec> matches = new List<MythicalCreatureSpec>(2);
            for (int i = 0; i < Legends.Length; i++)
            {
                if (string.Equals(Legends[i].RegionId, normalized, StringComparison.OrdinalIgnoreCase))
                    matches.Add(Legends[i]);
            }
            return matches.ToArray();
        }

        /// <summary>
        /// Computes the probability [0, 0.45] that the given legend emerges under current conditions.
        /// Strictly returns 0 if night is required during daytime, or if dread is below MinDread01.
        /// </summary>
        public static float CalculateSpawnChance(
            MythicalCreatureSpec spec,
            float dread01,
            float panic01,
            bool isNight,
            float fogDensity01)
        {
            if (!IsFinite(dread01)) return 0f;
            float safeDread = Clamp01(dread01);
            float safeMinDread = IsFinite(spec.MinDread01) ? Clamp01(spec.MinDread01) : 1f;

            if (spec.RequiresNight && !isNight)
                return 0f;

            if (safeDread < safeMinDread)
                return 0f;

            float safePanic = Sanitize01(panic01);
            float safeFog = Sanitize01(fogDensity01);

            float rarityBase = spec.Rarity == LegendRarity.Legend ? 0.04f : 0.07f;
            float dreadHeadroom = Math.Max(0.05f, 1f - safeMinDread);
            float dreadFactor = Clamp01((safeDread - safeMinDread) / dreadHeadroom);

            float chance = rarityBase
                           + dreadFactor * 0.16f
                           + safePanic * 0.12f
                           + safeFog * 0.08f
                           + (isNight ? 0.05f : 0f);

            if (!IsFinite(chance) || chance < 0f) return 0f;
            return chance > MaxSpawnChance ? MaxSpawnChance : chance;
        }

        /// <summary>
        /// Deterministically selects an eligible legend for a region based on dread, night state,
        /// and a normalized roll in [0, 1]. Returns false if none are eligible or inputs are non-finite.
        /// </summary>
        public static bool SelectLegendForRegion(
            string regionId,
            float dread01,
            bool isNight,
            float roll01,
            out MythicalCreatureSpec selected)
        {
            selected = default(MythicalCreatureSpec);
            if (!IsFinite(dread01) || !IsFinite(roll01))
                return false;

            MythicalCreatureSpec[] candidates = GetByRegion(regionId);
            if (candidates.Length == 0)
                return false;

            float safeDread = Clamp01(dread01);
            List<MythicalCreatureSpec> eligible = new List<MythicalCreatureSpec>(candidates.Length);
            for (int i = 0; i < candidates.Length; i++)
            {
                MythicalCreatureSpec candidate = candidates[i];
                if (candidate.RequiresNight && !isNight) continue;
                if (safeDread < candidate.MinDread01) continue;
                eligible.Add(candidate);
            }

            if (eligible.Count == 0)
                return false;

            float clampedRoll = Clamp01(roll01);
            int index = (int)Math.Floor(clampedRoll * eligible.Count);
            if (index >= eligible.Count)
                index = eligible.Count - 1;
            if (index < 0)
                index = 0;

            selected = eligible[index];
            return true;
        }

        public static string FormatEncounterBanner(MythicalCreatureSpec spec)
        {
            string name = string.IsNullOrWhiteSpace(spec.DisplayName) ? "Unknown Legend" : spec.DisplayName.Trim();
            string title = string.IsNullOrWhiteSpace(spec.FolkloreTitle) ? string.Empty : spec.FolkloreTitle.Trim();
            string caption = string.IsNullOrWhiteSpace(spec.EncounterCaption) ? string.Empty : spec.EncounterCaption.Trim();

            string header = title.Length > 0 ? name + " — " + title : name;
            return caption.Length > 0 ? header + "\n" + caption : header;
        }

        private static float Sanitize01(float value)
        {
            return IsFinite(value) ? Clamp01(value) : 0f;
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
