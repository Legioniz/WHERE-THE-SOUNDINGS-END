using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class MythicalCreatureTests
    {
        private static string ResourceToDiskPath(string resourcePath)
        {
            return Path.Combine(
                Application.dataPath,
                "_Project",
                "Resources",
                resourcePath.Replace('/', Path.DirectorySeparatorChar) + ".png");
        }

        [Test]
        public void Legends_ContainsAllSixUniqueCanonEntries()
        {
            Assert.That(MythicalCreaturePolicy.Legends.Length, Is.EqualTo(6));

            var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < MythicalCreaturePolicy.Legends.Length; i++)
            {
                MythicalCreatureSpec spec = MythicalCreaturePolicy.Legends[i];
                Assert.That(spec.Id, Is.Not.Null.And.Not.Empty);
                Assert.That(seenIds.Add(spec.Id), Is.True, "Duplicate legend ID: " + spec.Id);
                Assert.That(spec.DisplayName, Is.Not.Null.And.Not.Empty);
                Assert.That(spec.FolkloreTitle, Is.Not.Null.And.Not.Empty);
                Assert.That(spec.RegionId, Is.Not.Null.And.Not.Empty);
                Assert.That(spec.EncounterCaption, Is.Not.Null.And.Not.Empty);
                Assert.That(spec.WhisperHint, Is.Not.Null.And.Not.Empty);
                Assert.That(spec.MinDread01, Is.InRange(0f, 1f));
                Assert.That(spec.ObservationRadiusMeters, Is.GreaterThan(0f));
            }

            Assert.That(seenIds.Contains("pale_leviathan"), Is.True);
            Assert.That(seenIds.Contains("drowned_bell_keeper"), Is.True);
            Assert.That(seenIds.Contains("blackrock_wyrm"), Is.True);
            Assert.That(seenIds.Contains("shoals_kraken_arm"), Is.True);
            Assert.That(seenIds.Contains("oarfish_sovereign"), Is.True);
            Assert.That(seenIds.Contains("lantern_angler_god"), Is.True);
        }

        [Test]
        public void AllLegends_HaveExistingFullArtAndSilhouettePngs()
        {
            for (int i = 0; i < MythicalCreaturePolicy.Legends.Length; i++)
            {
                MythicalCreatureSpec spec = MythicalCreaturePolicy.Legends[i];
                Assert.That(File.Exists(ResourceToDiskPath(spec.ArtResourcePath)), Is.True,
                    "Missing full art PNG for " + spec.Id + " at " + spec.ArtResourcePath);
                Assert.That(File.Exists(ResourceToDiskPath(spec.SilhouetteResourcePath)), Is.True,
                    "Missing silhouette PNG for " + spec.Id + " at " + spec.SilhouetteResourcePath);
            }
        }

        [Test]
        public void TryGetByIdAndGetByRegion_NormalizeLookupAndReturnExpectedEntries()
        {
            MythicalCreatureSpec leviathan;
            Assert.That(MythicalCreaturePolicy.TryGetById("  PALE_LEVIATHAN ", out leviathan), Is.True);
            Assert.That(leviathan.DisplayName, Is.EqualTo("The Pale Leviathan"));
            Assert.That(leviathan.Rarity, Is.EqualTo(LegendRarity.Legend));
            Assert.That(leviathan.RequiresNight, Is.True);
            Assert.That(leviathan.MinDread01, Is.EqualTo(0.72f).Within(0.0001f));

            MythicalCreatureSpec missing;
            Assert.That(MythicalCreaturePolicy.TryGetById("nonexistent_beast", out missing), Is.False);
            Assert.That(MythicalCreaturePolicy.TryGetById(null, out missing), Is.False);

            MythicalCreatureSpec[] trenchLegends = MythicalCreaturePolicy.GetByRegion("the_hollow_trench");
            Assert.That(trenchLegends.Length, Is.EqualTo(2));

            MythicalCreatureSpec[] harbourLegends = MythicalCreaturePolicy.GetByRegion("greyhaven");
            Assert.That(harbourLegends.Length, Is.EqualTo(0));
        }

        [Test]
        public void CalculateSpawnChance_GatesStrictlyOnNightAndDreadAndCapsAtPoint45()
        {
            MythicalCreatureSpec leviathan;
            Assert.That(MythicalCreaturePolicy.TryGetById("pale_leviathan", out leviathan), Is.True);

            // Requires night -> strictly 0 during day even at max dread/panic/fog
            Assert.That(MythicalCreaturePolicy.CalculateSpawnChance(leviathan, 1f, 1f, false, 1f), Is.EqualTo(0f));

            // Below min dread -> strictly 0 even at night
            Assert.That(MythicalCreaturePolicy.CalculateSpawnChance(leviathan, 0.719f, 1f, true, 1f), Is.EqualTo(0f));

            // At threshold at night -> positive and <= 0.45
            float thresholdChance = MythicalCreaturePolicy.CalculateSpawnChance(leviathan, 0.72f, 0f, true, 0f);
            Assert.That(thresholdChance, Is.GreaterThan(0f).And.LessThanOrEqualTo(0.45f));

            // Extreme night conditions -> capped at 0.45
            float maxChance = MythicalCreaturePolicy.CalculateSpawnChance(leviathan, 1f, 1f, true, 1f);
            Assert.That(maxChance, Is.EqualTo(0.45f).Within(0.0001f));

            // Day-capable legend emerges during daylight when dread threshold is met
            MythicalCreatureSpec oarfish;
            Assert.That(MythicalCreaturePolicy.TryGetById("oarfish_sovereign", out oarfish), Is.True);
            Assert.That(MythicalCreaturePolicy.CalculateSpawnChance(oarfish, 0.25f, 0.1f, false, 0.2f), Is.GreaterThan(0f));
        }

        [Test]
        public void SelectLegendForRegion_FiltersEligibilityAndIsDeterministic()
        {
            MythicalCreatureSpec selected;

            // Daytime in Hollow Trench: both legends require night
            Assert.That(MythicalCreaturePolicy.SelectLegendForRegion("the_hollow_trench", 0.95f, false, 0.2f, out selected), Is.False);

            // Nighttime in Hollow Trench at 0.75: only pale_leviathan (0.72) is eligible, not lantern_angler_god (0.80)
            Assert.That(MythicalCreaturePolicy.SelectLegendForRegion("the_hollow_trench", 0.75f, true, 0.9f, out selected), Is.True);
            Assert.That(selected.Id, Is.EqualTo("pale_leviathan"));

            // Nighttime in Hollow Trench at 0.85: both eligible, roll selects deterministically
            Assert.That(MythicalCreaturePolicy.SelectLegendForRegion("the_hollow_trench", 0.85f, true, 0.1f, out selected), Is.True);
            Assert.That(selected.Id, Is.EqualTo("pale_leviathan"));

            Assert.That(MythicalCreaturePolicy.SelectLegendForRegion("the_hollow_trench", 0.85f, true, 0.9f, out selected), Is.True);
            Assert.That(selected.Id, Is.EqualTo("lantern_angler_god"));
        }

        [Test]
        public void PolicyMethods_GuardAgainstNaNAndInfinity()
        {
            MythicalCreatureSpec wyrm;
            Assert.That(MythicalCreaturePolicy.TryGetById("blackrock_wyrm", out wyrm), Is.True);

            Assert.That(MythicalCreaturePolicy.CalculateSpawnChance(wyrm, float.NaN, 0.5f, true, 0.5f), Is.EqualTo(0f));
            Assert.That(MythicalCreaturePolicy.CalculateSpawnChance(wyrm, float.PositiveInfinity, 0.5f, true, 0.5f), Is.EqualTo(0f));
            Assert.That(MythicalCreaturePolicy.CalculateSpawnChance(wyrm, float.NegativeInfinity, 0.5f, true, 0.5f), Is.EqualTo(0f));

            float sanitized = MythicalCreaturePolicy.CalculateSpawnChance(wyrm, 0.5f, float.NaN, false, float.PositiveInfinity);
            Assert.That(float.IsNaN(sanitized) || float.IsInfinity(sanitized), Is.False);
            Assert.That(sanitized, Is.InRange(0f, 0.45f));

            MythicalCreatureSpec ignored;
            Assert.That(MythicalCreaturePolicy.SelectLegendForRegion("blackrock_reach", float.NaN, false, 0.5f, out ignored), Is.False);
            Assert.That(MythicalCreaturePolicy.SelectLegendForRegion("blackrock_reach", 0.5f, false, float.NaN, out ignored), Is.False);
            Assert.That(MythicalCreaturePolicy.SelectLegendForRegion("blackrock_reach", 0.5f, false, float.PositiveInfinity, out ignored), Is.False);
        }

        [Test]
        public void FormatEncounterBanner_IncludesNameTitleAndCaption()
        {
            MythicalCreatureSpec bellKeeper;
            Assert.That(MythicalCreaturePolicy.TryGetById("drowned_bell_keeper", out bellKeeper), Is.True);

            string banner = MythicalCreaturePolicy.FormatEncounterBanner(bellKeeper);
            Assert.That(banner, Does.Contain(bellKeeper.DisplayName));
            Assert.That(banner, Does.Contain(bellKeeper.FolkloreTitle));
            Assert.That(banner, Does.Contain(bellKeeper.EncounterCaption));
        }
    }
}
