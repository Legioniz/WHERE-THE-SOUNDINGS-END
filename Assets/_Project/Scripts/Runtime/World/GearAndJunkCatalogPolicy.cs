using System;
using System.Collections.Generic;

namespace WhereTheSoundingsEnd.World
{
    public enum MaritimeGearCategory
    {
        Junk,
        BaitUpgrade,
        Rod,
        Net,
        Tackle,
        BoatUpgrade
    }

    public readonly struct GearAndJunkEntry
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly MaritimeGearCategory Category;
        public readonly int Tier;
        public readonly long PriceCents;
        public readonly string ResourceArtPath;
        public readonly string Summary;

        public GearAndJunkEntry(
            string id,
            string displayName,
            MaritimeGearCategory category,
            int tier,
            long priceCents,
            string resourceArtPath,
            string summary)
        {
            Id = id ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            Category = category;
            Tier = tier < 0 ? 0 : tier;
            PriceCents = priceCents < 0 ? 0 : priceCents;
            ResourceArtPath = resourceArtPath ?? string.Empty;
            Summary = summary ?? string.Empty;
        }
    }

    /// <summary>
    /// Canonical catalog of junk/debris catches, bait upgrades, rods, nets, fishing tackle,
    /// and boat upgrade modules with matching runtime art paths under Resources/Art/.
    /// </summary>
    public static class GearAndJunkCatalogPolicy
    {
        public static readonly GearAndJunkEntry[] Entries =
        {
            // Junk / Debris catches (6)
            new GearAndJunkEntry("JNK-TIN-CAN", "Rusted Tin Can", MaritimeGearCategory.Junk, 0, 200, "Art/gear/junk_tin_can", "Salt-eaten ration tin snagged on shallow bottom."),
            new GearAndJunkEntry("JNK-BOOT", "Waterlogged Boot", MaritimeGearCategory.Junk, 0, 350, "Art/gear/junk_boot", "Heavy deck boot filled with silt and barnacles."),
            new GearAndJunkEntry("JNK-CHAIN", "Rusted Chain Link", MaritimeGearCategory.Junk, 0, 650, "Art/gear/junk_chain", "Corroded mooring link dragged from an old piling."),
            new GearAndJunkEntry("JNK-NET", "Tangled Drift Net", MaritimeGearCategory.Junk, 0, 800, "Art/gear/junk_tangled_net", "Knotted ghost netting fouled with kelp."),
            new GearAndJunkEntry("JNK-CRATE", "Cracked Fish Crate", MaritimeGearCategory.Junk, 0, 500, "Art/gear/junk_crate", "Split pine slat box stamped too faint to read."),
            new GearAndJunkEntry("JNK-DRUM", "Dented Oil Drum", MaritimeGearCategory.Junk, 0, 1200, "Art/gear/junk_oil_drum", "Weathered steel drum; scrap value only at Tomas's quay."),

            // Bait upgrades (4)
            new GearAndJunkEntry("SUP-BAIT-WORM", "Sea Worm Bait", MaritimeGearCategory.BaitUpgrade, 1, 600, "Art/equipment/bait_box", "Basic inshore bait suited to shallow estuary grounds."),
            new GearAndJunkEntry("SUP-BAIT-FISH", "Cut Herring Bait", MaritimeGearCategory.BaitUpgrade, 2, 1200, "Art/gear/bait_small_fish", "Oily strip bait that draws rockfish and heavy cod."),
            new GearAndJunkEntry("SUP-BAIT-SHELLFISH", "Crushed Shellfish Bait", MaritimeGearCategory.BaitUpgrade, 3, 1800, "Art/gear/bait_shellfish", "Strong-scented chum favored by coastal crustaceans and deep feeders."),
            new GearAndJunkEntry("SUP-BAIT-LURE", "Brass Spoon Lure", MaritimeGearCategory.BaitUpgrade, 4, 2600, "Art/gear/bait_lure", "Reusable weighted flash lure built for open shoals and deep drops."),

            // Fishing rods (3)
            new GearAndJunkEntry("GEAR-ROD-SHORE", "Shore Rod", MaritimeGearCategory.Rod, 1, 0, "Art/equipment/fishing_rod", "Starter timber-grip rod for sheltered Greyhaven water."),
            new GearAndJunkEntry("GEAR-ROD-CARBON", "Carbon Rod", MaritimeGearCategory.Rod, 2, 9500, "Art/gear/rod_carbon", "Lighter flex rod extending cast distance and hook control."),
            new GearAndJunkEntry("GEAR-ROD-DEEPWATER", "Deepwater Rod", MaritimeGearCategory.Rod, 3, 21000, "Art/gear/rod_deepwater", "Heavy reinforced blank rated for trench tension and large hauls."),

            // Fishing nets (2)
            new GearAndJunkEntry("GEAR-NET-DRIFT", "Drift Net", MaritimeGearCategory.Net, 1, 14000, "Art/gear/net_drift", "Buoyed gill line that catches schooling fish while holding station."),
            new GearAndJunkEntry("GEAR-NET-TRAWL", "Heavy Trawl Net", MaritimeGearCategory.Net, 2, 28000, "Art/gear/net_trawl", "Reinforced frame net capable of hauling shellfish and benthic debris."),

            // Tackle upgrades (3)
            new GearAndJunkEntry("GEAR-LINE-SPOOL", "Braided Line Spool", MaritimeGearCategory.Tackle, 2, 6500, "Art/equipment/line_spool", "Low-stretch braided line with higher snap threshold."),
            new GearAndJunkEntry("GEAR-HOOK-CIRCLE", "Circle Hook Pack", MaritimeGearCategory.Tackle, 2, 4200, "Art/equipment/circle_hook", "Offset forged hooks that widen the safe landing window."),
            new GearAndJunkEntry("GEAR-REEL-SEALED", "Sealed Drag Reel", MaritimeGearCategory.Tackle, 2, 11500, "Art/equipment/sealed_reel", "Salt-sealed drum improving retrieve speed and drag stability."),

            // Boat upgrades & deck gear (6)
            new GearAndJunkEntry("BOAT-UPG-ENGINE", "Auxiliary Engine Tuned Block", MaritimeGearCategory.BoatUpgrade, 2, 24000, "Art/gear/upgrade_engine", "Raises forward thrust and improves rough-sea recovery."),
            new GearAndJunkEntry("BOAT-UPG-HULL", "Riveted Hull Plating", MaritimeGearCategory.BoatUpgrade, 2, 19500, "Art/gear/upgrade_hull_plate", "Reduces squall and reef impact damage to vessel integrity."),
            new GearAndJunkEntry("BOAT-UPG-FUEL", "Expanded Diesel Tank", MaritimeGearCategory.BoatUpgrade, 2, 16000, "Art/gear/upgrade_fuel_tank", "Extends expedition range toward The Outer Shoals and beyond."),
            new GearAndJunkEntry("BOAT-UPG-PROP", "Three-Blade Brass Propeller", MaritimeGearCategory.BoatUpgrade, 2, 15000, "Art/gear/upgrade_propeller", "Tightens low-speed docking authority and fuel efficiency."),
            new GearAndJunkEntry("BOAT-UPG-WINCH", "A-Frame Sounding Winch", MaritimeGearCategory.BoatUpgrade, 2, 22000, "Art/gear/upgrade_winch", "Speeds deep-water Sounding Rig deployment and heavy salvage lifts."),
            new GearAndJunkEntry("BOAT-UPG-LANTERN", "Storm Bow Lantern", MaritimeGearCategory.BoatUpgrade, 1, 5500, "Art/equipment/storm_lantern", "Warm amber housing that cuts fog glare during night crossings.")
        };

        public static List<GearAndJunkEntry> GetByCategory(MaritimeGearCategory category)
        {
            List<GearAndJunkEntry> list = new List<GearAndJunkEntry>();
            for (int i = 0; i < Entries.Length; i++)
            {
                if (Entries[i].Category == category)
                    list.Add(Entries[i]);
            }
            return list;
        }

        public static bool TryGetById(string id, out GearAndJunkEntry entry)
        {
            entry = default(GearAndJunkEntry);
            if (string.IsNullOrWhiteSpace(id)) return false;

            string trimmed = id.Trim();
            for (int i = 0; i < Entries.Length; i++)
            {
                if (string.Equals(Entries[i].Id, trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    entry = Entries[i];
                    return true;
                }
            }
            return false;
        }
    }
}
