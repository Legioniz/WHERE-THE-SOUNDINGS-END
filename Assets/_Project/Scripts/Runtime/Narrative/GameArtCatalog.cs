using System;
using System.Collections.Generic;
using UnityEngine;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Narrative
{
    /// <summary>
    /// Centralized runtime lookup mapping NPC speakers, regions, historical artifacts,
    /// equipment, seafood catches, and structures to sliced PNG assets under Resources/Art/.
    /// Safe in both Editor and standalone builds; returns null gracefully if an asset is absent.
    /// </summary>
    public static class GameArtCatalog
    {
        public const string TitleBackdropPath = "Art/title_backdrop";
        public const string ChartBackgroundPath = "Art/chart_background";
        public const string WorkboatCardPath = "Art/workboat_card";

        private static readonly Dictionary<string, Texture2D> Cache =
            new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);

        public static Texture2D LoadTexture(string resourcePath)
        {
            if (string.IsNullOrWhiteSpace(resourcePath)) return null;

            Texture2D cached;
            if (Cache.TryGetValue(resourcePath, out cached) && cached != null)
                return cached;

            Texture2D loaded = Resources.Load<Texture2D>(resourcePath);
            if (loaded != null)
                Cache[resourcePath] = loaded;
            return loaded;
        }

        public static Texture2D LoadTitleBackdrop() => LoadTexture(TitleBackdropPath);
        public static Texture2D LoadChartBackground() => LoadTexture(ChartBackgroundPath);
        public static Texture2D LoadWorkboatCard() => LoadTexture(WorkboatCardPath);

        public static string ResolvePortraitPath(string speakerOrNpcId)
        {
            if (string.IsNullOrWhiteSpace(speakerOrNpcId)) return null;
            string key = speakerOrNpcId.Trim().ToLowerInvariant();

            if (key.Contains("harbourmaster") || key.Contains("harbormaster") || key.Contains("harbour_master"))
                return "Art/portraits/harbourmaster";
            if (key.Contains("lighthouse") || key.Contains("keeper"))
                return "Art/portraits/lighthouse_keeper";
            if (key.Contains("mara") || key.Contains("fishmonger") || key.Contains("market"))
                return "Art/portraits/fishmonger";
            if (key.Contains("tomas") || key.Contains("mechanic") || key.Contains("repair"))
                return "Art/portraits/boat_mechanic";
            if (key.Contains("inez") || key.Contains("net") || key.Contains("mender"))
                return "Art/portraits/net_mender";
            if (key.Contains("elder") || key.Contains("old_fisherman") || key.Contains("veteran"))
                return "Art/portraits/elder_fisherman";
            if (key.Contains("doctor") || key.Contains("physician") || key.Contains("medic"))
                return "Art/portraits/village_doctor";
            if (key.Contains("player") || key.Contains("protagonist") || key.Contains("deckhand") || key.Contains("you"))
                return "Art/portraits/protagonist";

            return null;
        }

        public static string ResolveRegionPlatePath(string regionId)
        {
            if (string.IsNullOrWhiteSpace(regionId)) return null;
            string key = regionId.Trim().ToLowerInvariant();

            if (key.Contains("greyhaven") || key.Contains("harbour") || key.Contains("harbor"))
                return "Art/regions/greyhaven";
            if (key.Contains("shallow"))
                return "Art/regions/the_shallows";
            if (key.Contains("blackrock"))
                return "Art/regions/blackrock_reach";
            if (key.Contains("shoal"))
                return "Art/regions/the_outer_shoals";
            if (key.Contains("drowned") || key.Contains("parish"))
                return "Art/regions/the_drowned_parish";
            if (key.Contains("hollow") || key.Contains("trench") || key.Contains("deep"))
                return "Art/regions/the_hollow_trench";

            return null;
        }

        public static string ResolveArtifactPath(HistoricalArtifactType type)
        {
            switch (type)
            {
                case HistoricalArtifactType.Letter: return "Art/artifacts/unposted_letter";
                case HistoricalArtifactType.Logbook: return "Art/artifacts/keepers_logbook";
                case HistoricalArtifactType.Map: return "Art/artifacts/working_chart";
                case HistoricalArtifactType.Photograph: return "Art/artifacts/glass_plate_photo";
                case HistoricalArtifactType.Tool: return "Art/artifacts/tool_roll";
                case HistoricalArtifactType.SurveyEquipment: return "Art/artifacts/bottom_recorder";
                case HistoricalArtifactType.Identification: return "Art/artifacts/bronze_buoy_plate";
                case HistoricalArtifactType.AudioOrSignalling: return "Art/artifacts/sounding_hammers";
                default: return null;
            }
        }

        public static string ResolveItemOrCatchPath(string itemIdOrName)
        {
            if (string.IsNullOrWhiteSpace(itemIdOrName)) return null;
            string key = itemIdOrName.Trim().ToLowerInvariant();

            // Equipment & supplies
            if (key.Contains("rod")) return "Art/equipment/fishing_rod";
            if (key.Contains("line") || key.Contains("spool")) return "Art/equipment/line_spool";
            if (key.Contains("hook")) return "Art/equipment/circle_hook";
            if (key.Contains("reel")) return "Art/equipment/sealed_reel";
            if (key.Contains("bait")) return "Art/equipment/bait_box";
            if (key.Contains("lantern") || key.Contains("lamp")) return "Art/equipment/storm_lantern";
            if (key.Contains("fuel") || key.Contains("diesel") || key.Contains("jerry")) return "Art/equipment/fuel_jerrycan";
            if (key.Contains("repair") || key.Contains("patch") || key.Contains("hull_kit")) return "Art/equipment/hull_repair_kit";

            // Historical artifacts
            if (key.Contains("letter") || key.Contains("envelope")) return "Art/artifacts/unposted_letter";
            if (key.Contains("log") || key.Contains("journal") || key.Contains("notebook")) return "Art/artifacts/keepers_logbook";
            if (key.Contains("chart") || key.Contains("map")) return "Art/artifacts/working_chart";
            if (key.Contains("photo") || key.Contains("plate")) return "Art/artifacts/glass_plate_photo";
            if (key.Contains("tool") || key.Contains("roll")) return "Art/artifacts/tool_roll";
            if (key.Contains("recorder") || key.Contains("sounding")) return "Art/artifacts/bottom_recorder";
            if (key.Contains("buoy") && key.Contains("plate")) return "Art/artifacts/bronze_buoy_plate";
            if (key.Contains("hammer") || key.Contains("bell")) return "Art/artifacts/sounding_hammers";

            // Seafood & creatures
            if (key.Contains("aberrant") || key.Contains("pale_eye") || key.Contains("mutat") || key.Contains("anomal"))
                return "Art/seafood/aberrant_fish";
            if (key.Contains("predator") || key.Contains("leviathan") || key.Contains("abyss"))
                return "Art/seafood/abyssal_predator";
            if (key.Contains("squid") || key.Contains("cephalopod")) return "Art/seafood/deep_squid";
            if (key.Contains("kelp") || key.Contains("seaweed") || key.Contains("algae")) return "Art/seafood/kelp";
            if (key.Contains("lobster") || key.Contains("crab") || key.Contains("shellfish")) return "Art/seafood/lobster";
            if (key.Contains("rockfish") || key.Contains("redfish") || key.Contains("perch")) return "Art/seafood/rockfish";
            if (key.Contains("herring") || key.Contains("mackerel") || key.Contains("smelt")) return "Art/seafood/herring";
            if (key.Contains("cod") || key.Contains("haddock") || key.Contains("pollock")) return "Art/seafood/cod";

            return null;
        }

        public static string ResolveStructurePath(string structureId)
        {
            if (string.IsNullOrWhiteSpace(structureId)) return null;
            string key = structureId.Trim().ToLowerInvariant();

            if (key.Contains("lighthouse")) return "Art/structures/lighthouse";
            if (key.Contains("boathouse") || key.Contains("shed")) return "Art/structures/boathouse";
            if (key.Contains("pier") || key.Contains("dock") || key.Contains("jetty")) return "Art/structures/pier_module";
            if (key.Contains("davit") || key.Contains("crane")) return "Art/structures/davit_crane";
            if (key.Contains("basalt") || key.Contains("outcrop") || key.Contains("rock")) return "Art/structures/basalt_outcrop";
            if (key.Contains("market") || key.Contains("stall")) return "Art/structures/market_stall";

            return null;
        }

        public static string ResolveUiIconPath(string iconId)
        {
            if (string.IsNullOrWhiteSpace(iconId)) return null;
            string key = iconId.Trim().ToLowerInvariant();

            if (key.Contains("compass") || key.Contains("chart") || key.Contains("nav")) return "Art/ui/compass";
            if (key.Contains("hull") || key.Contains("shield") || key.Contains("repair")) return "Art/ui/hull";
            if (key.Contains("fuel") || key.Contains("diesel") || key.Contains("tank")) return "Art/ui/fuel";
            if (key.Contains("lantern") || key.Contains("light") || key.Contains("beacon")) return "Art/ui/lantern";
            if (key.Contains("sonar") || key.Contains("sounding") || key.Contains("acoustic")) return "Art/ui/sonar";
            if (key.Contains("journal") || key.Contains("log") || key.Contains("book")) return "Art/ui/journal";
            if (key.Contains("anchor") || key.Contains("moor") || key.Contains("harbour")) return "Art/ui/anchor";
            if (key.Contains("hazard") || key.Contains("warn") || key.Contains("alert") || key.Contains("danger")) return "Art/ui/hazard";

            return null;
        }

        public static string ResolveGearOrJunkPath(string idOrName)
        {
            if (string.IsNullOrWhiteSpace(idOrName)) return null;
            string key = idOrName.Trim().ToLowerInvariant();

            // Junk & debris
            if (key.Contains("tin") || key.Contains("can")) return "Art/gear/junk_tin_can";
            if (key.Contains("boot")) return "Art/gear/junk_boot";
            if (key.Contains("chain")) return "Art/gear/junk_chain";
            if (key.Contains("tangled") || key.Contains("ghost_net") || key.Contains("jnk-net")) return "Art/gear/junk_tangled_net";
            if (key.Contains("crate") || key.Contains("box")) return "Art/gear/junk_crate";
            if (key.Contains("drum") || key.Contains("barrel")) return "Art/gear/junk_oil_drum";

            // Bait upgrades
            if (key.Contains("bait-fish") || key.Contains("small-fish") || key.Contains("small_fish") || key.Contains("cut herring"))
                return "Art/gear/bait_small_fish";
            if (key.Contains("bait-shellfish") || key.Contains("crushed shellfish"))
                return "Art/gear/bait_shellfish";
            if (key.Contains("lure") || key.Contains("spoon"))
                return "Art/gear/bait_lure";

            // Rods & nets
            if (key.Contains("carbon-rod") || key.Contains("carbon_rod") || key.Contains("carbon rod"))
                return "Art/gear/rod_carbon";
            if (key.Contains("deepwater-rod") || key.Contains("deepwater_rod") || key.Contains("deepwater rod"))
                return "Art/gear/rod_deepwater";
            if (key.Contains("trawl"))
                return "Art/gear/net_trawl";
            if (key.Contains("drift") && key.Contains("net"))
                return "Art/gear/net_drift";

            // Boat upgrades
            if (key.Contains("engine")) return "Art/gear/upgrade_engine";
            if (key.Contains("hull_plate") || key.Contains("hull-plate") || key.Contains("plating") || key.Contains("upg-hull"))
                return "Art/gear/upgrade_hull_plate";
            if (key.Contains("fuel_tank") || key.Contains("diesel tank") || key.Contains("upg-fuel"))
                return "Art/gear/upgrade_fuel_tank";
            if (key.Contains("prop") || key.Contains("blade")) return "Art/gear/upgrade_propeller";
            if (key.Contains("winch") || key.Contains("a-frame") || key.Contains("aframe")) return "Art/gear/upgrade_winch";

            return null;
        }

        public static string ResolveLegendPath(string legendIdOrName)
        {
            if (string.IsNullOrWhiteSpace(legendIdOrName)) return null;
            string key = legendIdOrName.Trim().ToLowerInvariant();

            if (key.Contains("pale_leviathan") || key.Contains("pale leviathan"))
                return "Art/legends/pale_leviathan";
            if (key.Contains("bell_keeper") || key.Contains("bell-keeper") || key.Contains("bell keeper") || key.Contains("drowned_bell"))
                return "Art/legends/drowned_bell_keeper";
            if (key.Contains("blackrock_wyrm") || key.Contains("blackrock wyrm") || key.Contains("wyrm"))
                return "Art/legends/blackrock_wyrm";
            if (key.Contains("shoals_kraken") || key.Contains("shoals kraken") || key.Contains("kraken"))
                return "Art/legends/shoals_kraken_arm";
            if (key.Contains("oarfish_sovereign") || key.Contains("oarfish sovereign") || key.Contains("oarfish"))
                return "Art/legends/oarfish_sovereign";
            if (key.Contains("lantern_angler") || key.Contains("trench_lantern") || key.Contains("trench lantern") || key.Contains("angler_god") || key.Contains("angler god"))
                return "Art/legends/lantern_angler_god";

            return null;
        }

        public static string ResolveSilhouettePath(string itemIdOrName)
        {
            if (string.IsNullOrWhiteSpace(itemIdOrName)) return null;
            string key = itemIdOrName.Trim().ToLowerInvariant();

            // Check mythic legends before generic creature/seafood keywords
            if (key.Contains("pale_leviathan") || key.Contains("pale leviathan"))
                return "Art/silhouettes/pale_leviathan_silhouette";
            if (key.Contains("bell_keeper") || key.Contains("bell-keeper") || key.Contains("bell keeper") || key.Contains("drowned_bell"))
                return "Art/silhouettes/drowned_bell_keeper_silhouette";
            if (key.Contains("blackrock_wyrm") || key.Contains("blackrock wyrm") || key.Contains("wyrm"))
                return "Art/silhouettes/blackrock_wyrm_silhouette";
            if (key.Contains("shoals_kraken") || key.Contains("shoals kraken") || key.Contains("kraken"))
                return "Art/silhouettes/shoals_kraken_arm_silhouette";
            if (key.Contains("oarfish_sovereign") || key.Contains("oarfish sovereign") || key.Contains("oarfish"))
                return "Art/silhouettes/oarfish_sovereign_silhouette";
            if (key.Contains("lantern_angler") || key.Contains("trench_lantern") || key.Contains("trench lantern") || key.Contains("angler_god") || key.Contains("angler god"))
                return "Art/silhouettes/lantern_angler_god_silhouette";

            if (key.Contains("aberrant") || key.Contains("pale_eye") || key.Contains("mutat") || key.Contains("anomal"))
                return "Art/silhouettes/aberrant_fish_silhouette";
            if (key.Contains("predator") || key.Contains("leviathan") || key.Contains("abyss"))
                return "Art/silhouettes/abyssal_predator_silhouette";
            if (key.Contains("squid") || key.Contains("cephalopod"))
                return "Art/silhouettes/deep_squid_silhouette";
            if (key.Contains("kelp") || key.Contains("seaweed") || key.Contains("algae"))
                return "Art/silhouettes/kelp_silhouette";
            if (key.Contains("lobster") || key.Contains("crab") || key.Contains("shellfish"))
                return "Art/silhouettes/lobster_silhouette";
            if (key.Contains("rockfish") || key.Contains("redfish") || key.Contains("perch"))
                return "Art/silhouettes/rockfish_silhouette";
            if (key.Contains("herring") || key.Contains("mackerel") || key.Contains("smelt"))
                return "Art/silhouettes/herring_silhouette";
            if (key.Contains("cod") || key.Contains("haddock") || key.Contains("pollock"))
                return "Art/silhouettes/cod_silhouette";

            return null;
        }

        public static int CountKnownCatalogEntries()
        {
            return 3 + 8 + 6 + 8 + 8 + 8 + 6 + 8 + 18 + 8 + 6 + 6;
        }
    }
}
