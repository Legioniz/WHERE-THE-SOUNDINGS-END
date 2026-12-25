using System;
using System.Collections.Generic;
using UnityEngine;

namespace WhereTheSoundingsEnd.Narrative
{
    public enum BestiaryEntryKind
    {
        CatchableFish,
        ShellfishOrFlora,
        AberrantSpecimen,
        CreatureOrEntity,
        MythicLegend
    }

    public enum BestiaryUnlockTier
    {
        Unknown = 0,   // Black silhouette, "???"
        Glance = 1,    // Black/muted silhouette, name & category unlocked
        Observed = 2,  // Full painted artwork + habitat & behavior note
        Studied = 3    // Full record + tip / anomaly / dread note
    }

    public readonly struct BestiaryEntryDefinition
    {
        public readonly string EntryId;
        public readonly string DisplayName;
        public readonly BestiaryEntryKind Kind;
        public readonly string RegionId;
        public readonly string ArtResourcePath;
        public readonly string SilhouetteResourcePath;
        public readonly int EncountersForGlance;
        public readonly float CloseSecondsForObserved;
        public readonly int EncountersForObserved;
        public readonly float CloseSecondsForStudied;
        public readonly int EncountersForStudied;
        public readonly string HabitatNote;
        public readonly string BehaviorNote;
        public readonly string FieldRecordNote;

        public BestiaryEntryDefinition(
            string entryId,
            string displayName,
            BestiaryEntryKind kind,
            string regionId,
            string artResourcePath,
            string silhouetteResourcePath,
            int encountersForGlance,
            float closeSecondsForObserved,
            int encountersForObserved,
            float closeSecondsForStudied,
            int encountersForStudied,
            string habitatNote,
            string behaviorNote,
            string fieldRecordNote)
        {
            EntryId = entryId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            Kind = kind;
            RegionId = regionId ?? "greyhaven";
            ArtResourcePath = artResourcePath ?? string.Empty;
            SilhouetteResourcePath = silhouetteResourcePath ?? string.Empty;
            EncountersForGlance = Math.Max(1, encountersForGlance);
            CloseSecondsForObserved = Math.Max(0f, closeSecondsForObserved);
            EncountersForObserved = Math.Max(EncountersForGlance, encountersForObserved);
            CloseSecondsForStudied = Math.Max(CloseSecondsForObserved, closeSecondsForStudied);
            EncountersForStudied = Math.Max(EncountersForObserved, encountersForStudied);
            HabitatNote = habitatNote ?? string.Empty;
            BehaviorNote = behaviorNote ?? string.Empty;
            FieldRecordNote = fieldRecordNote ?? string.Empty;
        }
    }

    /// <summary>
    /// Progressive bestiary & catch catalog policy.
    /// Information unlocks little by little based on encounter/catch count AND close-proximity
    /// observation time (seconds). Undiscovered/unmet entries render a black silhouette.
    /// </summary>
    public static class BestiaryCatalogPolicy
    {
        public static readonly BestiaryEntryDefinition[] Entries =
        {
            new BestiaryEntryDefinition(
                "cod", "Atlantic Cod", BestiaryEntryKind.CatchableFish, "greyhaven",
                "Art/seafood/cod", "Art/silhouettes/cod_silhouette",
                1, 5f, 2, 18f, 4,
                "Cold coastal bottom and estuary shelves (10–80 m).",
                "Steady bottom feeder; favours cut herring strips in overcast water.",
                "Prime specimens pay 1.15× at Mara's morning scale when iced promptly."),
            new BestiaryEntryDefinition(
                "herring", "Silver Herring", BestiaryEntryKind.CatchableFish, "greyhaven",
                "Art/seafood/herring", "Art/silhouettes/herring_silhouette",
                1, 4f, 2, 14f, 5,
                "Shallow pelagic schools inside sheltered harbour mouths.",
                "Moves in flickering bait clouds; drawn to steady light at dusk.",
                "Essential bulk catch for Inez's herring bait crates and batch orders."),
            new BestiaryEntryDefinition(
                "rockfish", "Crimson Rockfish", BestiaryEntryKind.CatchableFish, "the_shallows",
                "Art/seafood/rockfish", "Art/silhouettes/rockfish_silhouette",
                1, 6f, 2, 20f, 3,
                "Rocky reef cuts, Split Reef ledges, and basalt margins (20–110 m).",
                "Stubborn fighter with spiny dorsal crest; spikes line tension quickly.",
                "Wait for the sweet-spot timing window before hauling hard."),
            new BestiaryEntryDefinition(
                "lobster", "North Atlantic Lobster", BestiaryEntryKind.ShellfishOrFlora, "blackrock_reach",
                "Art/seafood/lobster", "Art/silhouettes/lobster_silhouette",
                1, 7f, 2, 22f, 3,
                "Exposed basalt shelves and cold boulder crevices.",
                "Heavy-clawed scavenger attracted to crushed shellfish chum.",
                "High value for Harbour Inn pot orders; keep damp with kelp packing."),
            new BestiaryEntryDefinition(
                "deep_squid", "Pale Deep-Water Squid", BestiaryEntryKind.ShellfishOrFlora, "the_outer_shoals",
                "Art/seafood/deep_squid", "Art/silhouettes/deep_squid_silhouette",
                1, 8f, 2, 24f, 3,
                "Open outer banks and cool night scattering layers.",
                "Rises after dark; pulses faintly when brought into lantern glare.",
                "Bought eagerly by the Village Doctor for anatomical records."),
            new BestiaryEntryDefinition(
                "kelp", "Cold-Water Kelp", BestiaryEntryKind.ShellfishOrFlora, "the_shallows",
                "Art/seafood/kelp", "Art/silhouettes/kelp_silhouette",
                1, 3f, 2, 10f, 4,
                "Ribbon meadows and tide-washed reef flats.",
                "Entangles shallow rigs; damp fronds keep crates cool.",
                "Carrying kelp in the hold cuts catch spoilage by ~30%."),
            new BestiaryEntryDefinition(
                "aberrant_fish", "Pale-Eyed Specimen", BestiaryEntryKind.AberrantSpecimen, "the_outer_shoals",
                "Art/seafood/aberrant_fish", "Art/silhouettes/aberrant_fish_silhouette",
                1, 10f, 2, 28f, 3,
                "Unusual cold pockets beyond the outer marker and deep shelf.",
                "Milky blind eyes and faint pale-cyan flanks; resists normal bait.",
                "Ineligible for ordinary market sale—deliver sealed to the Village Doctor."),
            new BestiaryEntryDefinition(
                "abyssal_predator", "Hollow-Trench Stalker", BestiaryEntryKind.CreatureOrEntity, "the_hollow_trench",
                "Art/seafood/abyssal_predator", "Art/silhouettes/abyssal_predator_silhouette",
                1, 12f, 2, 35f, 4,
                "Deep canyon margin and night waters past Blackrock Reach.",
                "Hunts by acoustic pulse, wake vibration, and scent of carried fish.",
                "Repeated foghorn blasts and high throttle draw it fast—cut engine and go silent."),
            new BestiaryEntryDefinition(
                "pale_leviathan", "The Pale Leviathan", BestiaryEntryKind.MythicLegend, "the_hollow_trench",
                "Art/legends/pale_leviathan", "Art/silhouettes/pale_leviathan_silhouette",
                1, 12f, 2, 35f, 3,
                "Abyssal drop-off of the Hollow Trench, far beneath charted soundings.",
                "An immense white silhouette that displaces the water in slow, silent swells.",
                "Cut engine and extinguish the lamp if the bottom readout suddenly vanishes."),
            new BestiaryEntryDefinition(
                "drowned_bell_keeper", "The Bell-Keeper", BestiaryEntryKind.MythicLegend, "the_drowned_parish",
                "Art/legends/drowned_bell_keeper", "Art/silhouettes/drowned_bell_keeper_silhouette",
                1, 10f, 2, 30f, 3,
                "Flooded spire and nave foundations of the Drowned Parish.",
                "Drifts near submerged stonework; preceded by a low bronze tolling carried through the hull.",
                "Old parish charts mark the belfry slack tide as the only safe passage."),
            new BestiaryEntryDefinition(
                "blackrock_wyrm", "Blackrock Wyrm", BestiaryEntryKind.MythicLegend, "blackrock_reach",
                "Art/legends/blackrock_wyrm", "Art/silhouettes/blackrock_wyrm_silhouette",
                1, 10f, 2, 28f, 3,
                "Jagged basalt trenches and cold current seams along Blackrock Reach.",
                "Coils through narrow rock chutes, surfacing briefly in foaming backwash.",
                "Keep wide of the outer basalt shelves when fog hides the reef line."),
            new BestiaryEntryDefinition(
                "shoals_kraken_arm", "Shoals Kraken", BestiaryEntryKind.MythicLegend, "the_outer_shoals",
                "Art/legends/shoals_kraken_arm", "Art/silhouettes/shoals_kraken_arm_silhouette",
                1, 12f, 2, 32f, 3,
                "Outer shoal shelves and night drop-offs beyond the last marker buoy.",
                "Raises pale tentacle limbs to test drifting hulls and snare baited lines.",
                "Heavy gear fouled beyond normal tension should be cut before it broaches the gunwale."),
            new BestiaryEntryDefinition(
                "oarfish_sovereign", "Oarfish Sovereign", BestiaryEntryKind.MythicLegend, "the_shallows",
                "Art/legends/oarfish_sovereign", "Art/silhouettes/oarfish_sovereign_silhouette",
                1, 8f, 2, 24f, 3,
                "Calm morning flats and reef margins in the Shallows before storms.",
                "A silver-ribboned giant crowned in crimson crest rays; glides serenely near the surface.",
                "Fishermen read its appearance as a warning that deeper water is turning."),
            new BestiaryEntryDefinition(
                "lantern_angler_god", "The Trench Lantern", BestiaryEntryKind.MythicLegend, "the_hollow_trench",
                "Art/legends/lantern_angler_god", "Art/silhouettes/lantern_angler_god_silhouette",
                1, 14f, 2, 40f, 3,
                "Lightless depths at the far edge of the Hollow Trench.",
                "Hangs a steady, cold beacon beneath the keel that mimics a harbour channel marker.",
                "Never steer toward an unchartable lantern when the compass needle starts to wander.")
        };

        public static bool TryGetById(string entryId, out BestiaryEntryDefinition entry)
        {
            entry = default(BestiaryEntryDefinition);
            if (string.IsNullOrWhiteSpace(entryId)) return false;

            string trimmed = entryId.Trim();
            for (int i = 0; i < Entries.Length; i++)
            {
                if (string.Equals(Entries[i].EntryId, trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    entry = Entries[i];
                    return true;
                }
            }
            return false;
        }

        public static string MatchEntryId(string itemIdOrName)
        {
            if (string.IsNullOrWhiteSpace(itemIdOrName)) return null;
            string key = itemIdOrName.Trim().ToLowerInvariant();

            // Check mythic legends before generic creature/seafood keywords
            if (key.Contains("pale_leviathan") || key.Contains("pale leviathan"))
                return "pale_leviathan";
            if (key.Contains("bell_keeper") || key.Contains("bell-keeper") || key.Contains("bell keeper") || key.Contains("drowned_bell"))
                return "drowned_bell_keeper";
            if (key.Contains("blackrock_wyrm") || key.Contains("blackrock wyrm") || key.Contains("wyrm"))
                return "blackrock_wyrm";
            if (key.Contains("shoals_kraken") || key.Contains("shoals kraken") || key.Contains("kraken"))
                return "shoals_kraken_arm";
            if (key.Contains("oarfish_sovereign") || key.Contains("oarfish sovereign") || key.Contains("oarfish"))
                return "oarfish_sovereign";
            if (key.Contains("lantern_angler") || key.Contains("trench_lantern") || key.Contains("trench lantern") || key.Contains("angler_god") || key.Contains("angler god"))
                return "lantern_angler_god";

            if (key.Contains("aberrant") || key.Contains("pale_eye") || key.Contains("mutat") || key.Contains("anomal"))
                return "aberrant_fish";
            if (key.Contains("predator") || key.Contains("stalker") || key.Contains("leviathan") || key.Contains("abyss"))
                return "abyssal_predator";
            if (key.Contains("squid") || key.Contains("cephalopod")) return "deep_squid";
            if (key.Contains("kelp") || key.Contains("seaweed")) return "kelp";
            if (key.Contains("lobster") || key.Contains("crab") || key.Contains("shellfish")) return "lobster";
            if (key.Contains("rockfish") || key.Contains("redfish")) return "rockfish";
            if (key.Contains("herring") || key.Contains("mackerel")) return "herring";
            if (key.Contains("cod") || key.Contains("haddock")) return "cod";
            return null;
        }

        public static BestiaryUnlockTier EvaluateTier(
            BestiaryEntryDefinition entry,
            int encounterCount,
            float closeTimeSeconds)
        {
            int count = Math.Max(0, encounterCount);
            float time = (!float.IsNaN(closeTimeSeconds) && !float.IsInfinity(closeTimeSeconds) && closeTimeSeconds > 0f)
                ? closeTimeSeconds
                : 0f;

            if (count >= entry.EncountersForStudied && time >= entry.CloseSecondsForStudied)
                return BestiaryUnlockTier.Studied;
            if (count >= entry.EncountersForObserved && time >= entry.CloseSecondsForObserved)
                return BestiaryUnlockTier.Observed;
            if (count >= entry.EncountersForGlance)
                return BestiaryUnlockTier.Glance;
            return BestiaryUnlockTier.Unknown;
        }

        public static bool ShouldShowSilhouette(BestiaryUnlockTier tier)
        {
            return tier < BestiaryUnlockTier.Observed;
        }

        public static string GetVisibleTitle(BestiaryEntryDefinition entry, BestiaryUnlockTier tier)
        {
            return tier == BestiaryUnlockTier.Unknown ? "???" : entry.DisplayName;
        }

        public static string GetVisibleHabitat(BestiaryEntryDefinition entry, BestiaryUnlockTier tier)
        {
            return tier >= BestiaryUnlockTier.Observed
                ? entry.HabitatNote
                : "Habitat unverified — observe closer or catch again.";
        }

        public static string GetVisibleBehavior(BestiaryEntryDefinition entry, BestiaryUnlockTier tier)
        {
            return tier >= BestiaryUnlockTier.Observed
                ? entry.BehaviorNote
                : "Behavior unknown — maintain close proximity to log movement.";
        }

        public static string GetVisibleFieldRecord(BestiaryEntryDefinition entry, BestiaryUnlockTier tier)
        {
            return tier >= BestiaryUnlockTier.Studied
                ? entry.FieldRecordNote
                : "Field notes locked until fully studied.";
        }

        public static string FormatProgressHint(
            BestiaryEntryDefinition entry,
            BestiaryUnlockTier tier,
            int encounterCount,
            float closeTimeSeconds)
        {
            int count = Math.Max(0, encounterCount);
            float time = (!float.IsNaN(closeTimeSeconds) && !float.IsInfinity(closeTimeSeconds) && closeTimeSeconds > 0f)
                ? closeTimeSeconds
                : 0f;

            switch (tier)
            {
                case BestiaryUnlockTier.Unknown:
                    return "Next: Encounter or catch " + entry.EncountersForGlance + "× (" + count + "/" + entry.EncountersForGlance + ")";
                case BestiaryUnlockTier.Glance:
                    return "Next: " + count + "/" + entry.EncountersForObserved + " encounters · " +
                           time.ToString("0.0") + "/" + entry.CloseSecondsForObserved.ToString("0.0") + "s close";
                case BestiaryUnlockTier.Observed:
                    return "Next: " + count + "/" + entry.EncountersForStudied + " encounters · " +
                           time.ToString("0.0") + "/" + entry.CloseSecondsForStudied.ToString("0.0") + "s close";
                case BestiaryUnlockTier.Studied:
                default:
                    return "FULLY STUDIED (" + count + " encounters · " + time.ToString("0.0") + "s close)";
            }
        }
    }
}
