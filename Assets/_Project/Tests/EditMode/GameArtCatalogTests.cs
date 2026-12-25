using System.IO;
using NUnit.Framework;
using UnityEngine;
using WhereTheSoundingsEnd.Narrative;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class GameArtCatalogTests
    {
        private static string ResourceToDiskPath(string resourcePath)
        {
            return Path.Combine(Application.dataPath, "_Project", "Resources", resourcePath.Replace('/', Path.DirectorySeparatorChar) + ".png");
        }

        [Test]
        public void CorePlates_ExistInResources()
        {
            Assert.That(File.Exists(ResourceToDiskPath(GameArtCatalog.TitleBackdropPath)), Is.True);
            Assert.That(File.Exists(ResourceToDiskPath(GameArtCatalog.ChartBackgroundPath)), Is.True);
            Assert.That(File.Exists(ResourceToDiskPath(GameArtCatalog.WorkboatCardPath)), Is.True);
            Assert.That(GameArtCatalog.CountKnownCatalogEntries(), Is.EqualTo(93));
        }

        [Test]
        public void Portraits_ResolveAllCanonRolesAndExist()
        {
            string[] speakers =
            {
                "Harbourmaster",
                "Lighthouse Keeper",
                "Mara",
                "Tomas",
                "Inez",
                "Elder Fisherman",
                "Village Doctor",
                "Protagonist"
            };

            foreach (string speaker in speakers)
            {
                string path = GameArtCatalog.ResolvePortraitPath(speaker);
                Assert.That(path, Is.Not.Null.And.Not.Empty, "Missing portrait mapping for " + speaker);
                Assert.That(File.Exists(ResourceToDiskPath(path)), Is.True, "Missing portrait file for " + path);
            }
        }

        [Test]
        public void Regions_ResolveAllSixRegionsAndExist()
        {
            string[] regions =
            {
                "greyhaven",
                "the_shallows",
                "blackrock_reach",
                "the_outer_shoals",
                "the_drowned_parish",
                "the_hollow_trench"
            };

            foreach (string region in regions)
            {
                string path = GameArtCatalog.ResolveRegionPlatePath(region);
                Assert.That(path, Is.Not.Null.And.Not.Empty, "Missing region mapping for " + region);
                Assert.That(File.Exists(ResourceToDiskPath(path)), Is.True, "Missing region file for " + path);
            }
        }

        [Test]
        public void Artifacts_And_Catches_ResolveAndExist()
        {
            HistoricalArtifactType[] types =
            {
                HistoricalArtifactType.Letter,
                HistoricalArtifactType.Logbook,
                HistoricalArtifactType.Map,
                HistoricalArtifactType.Photograph,
                HistoricalArtifactType.Tool,
                HistoricalArtifactType.SurveyEquipment,
                HistoricalArtifactType.Identification,
                HistoricalArtifactType.AudioOrSignalling
            };

            foreach (HistoricalArtifactType t in types)
            {
                string path = GameArtCatalog.ResolveArtifactPath(t);
                Assert.That(path, Is.Not.Null.And.Not.Empty, "Missing artifact mapping for " + t);
                Assert.That(File.Exists(ResourceToDiskPath(path)), Is.True, "Missing artifact file for " + path);
            }

            string[] items =
            {
                "fishing_rod", "line_spool", "circle_hook", "sealed_reel",
                "bait_box", "storm_lantern", "fuel_jerrycan", "hull_repair_kit",
                "cod", "herring", "rockfish", "lobster",
                "deep_squid", "kelp", "aberrant_fish", "abyssal_predator"
            };

            foreach (string item in items)
            {
                string path = GameArtCatalog.ResolveItemOrCatchPath(item);
                Assert.That(path, Is.Not.Null.And.Not.Empty, "Missing item mapping for " + item);
                Assert.That(File.Exists(ResourceToDiskPath(path)), Is.True, "Missing item file for " + path);
            }
        }

        [Test]
        public void Structures_ResolveAndExist()
        {
            string[] structures =
            {
                "lighthouse", "boathouse", "pier_module",
                "davit_crane", "basalt_outcrop", "market_stall"
            };

            foreach (string s in structures)
            {
                string path = GameArtCatalog.ResolveStructurePath(s);
                Assert.That(path, Is.Not.Null.And.Not.Empty, "Missing structure mapping for " + s);
                Assert.That(File.Exists(ResourceToDiskPath(path)), Is.True, "Missing structure file for " + path);
            }
        }

        [Test]
        public void UiIcons_ResolveAndExist()
        {
            string[] icons =
            {
                "compass", "hull", "fuel", "lantern",
                "sonar", "journal", "anchor", "hazard"
            };

            foreach (string icon in icons)
            {
                string path = GameArtCatalog.ResolveUiIconPath(icon);
                Assert.That(path, Is.Not.Null.And.Not.Empty, "Missing UI icon mapping for " + icon);
                Assert.That(File.Exists(ResourceToDiskPath(path)), Is.True, "Missing UI icon file for " + path);
            }
        }

        [Test]
        public void Legends_ResolveAndExist()
        {
            string[] legends =
            {
                "pale_leviathan", "drowned_bell_keeper", "blackrock_wyrm",
                "shoals_kraken_arm", "oarfish_sovereign", "lantern_angler_god"
            };

            foreach (string legend in legends)
            {
                string path = GameArtCatalog.ResolveLegendPath(legend);
                Assert.That(path, Is.Not.Null.And.Not.Empty, "Missing legend mapping for " + legend);
                Assert.That(File.Exists(ResourceToDiskPath(path)), Is.True, "Missing legend file for " + path);
            }
        }

        [Test]
        public void Silhouettes_ResolveAndExist()
        {
            string[] silhouettes =
            {
                "aberrant_fish", "abyssal_predator", "cod", "deep_squid",
                "herring", "kelp", "lobster", "rockfish",
                "pale_leviathan", "drowned_bell_keeper", "blackrock_wyrm",
                "shoals_kraken_arm", "oarfish_sovereign", "lantern_angler_god"
            };

            foreach (string entry in silhouettes)
            {
                string path = GameArtCatalog.ResolveSilhouettePath(entry);
                Assert.That(path, Is.Not.Null.And.Not.Empty, "Missing silhouette mapping for " + entry);
                Assert.That(File.Exists(ResourceToDiskPath(path)), Is.True, "Missing silhouette file for " + path);
            }
        }
    }
}
