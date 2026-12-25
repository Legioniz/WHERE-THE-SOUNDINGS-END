using System.IO;
using NUnit.Framework;
using UnityEngine;
using WhereTheSoundingsEnd.Narrative;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class BestiaryCatalogTests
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
        public void AllEntries_HaveExistingFullArtAndBlackSilhouettePngs()
        {
            Assert.That(BestiaryCatalogPolicy.Entries.Length, Is.EqualTo(8));
            for (int i = 0; i < BestiaryCatalogPolicy.Entries.Length; i++)
            {
                BestiaryEntryDefinition e = BestiaryCatalogPolicy.Entries[i];
                Assert.That(File.Exists(ResourceToDiskPath(e.ArtResourcePath)), Is.True,
                    "Missing full art for " + e.EntryId);
                Assert.That(File.Exists(ResourceToDiskPath(e.SilhouetteResourcePath)), Is.True,
                    "Missing black silhouette for " + e.EntryId);
            }
        }

        [Test]
        public void ProgressiveUnlock_RequiresCountAndCloseObservationTime()
        {
            BestiaryEntryDefinition cod;
            Assert.That(BestiaryCatalogPolicy.TryGetById("cod", out cod), Is.True);

            Assert.That(BestiaryCatalogPolicy.EvaluateTier(cod, 0, 0f), Is.EqualTo(BestiaryUnlockTier.Unknown));
            Assert.That(BestiaryCatalogPolicy.EvaluateTier(cod, 1, 0f), Is.EqualTo(BestiaryUnlockTier.Glance));
            Assert.That(BestiaryCatalogPolicy.EvaluateTier(cod, 2, 2f), Is.EqualTo(BestiaryUnlockTier.Glance)); // not enough close time
            Assert.That(BestiaryCatalogPolicy.EvaluateTier(cod, 2, 5f), Is.EqualTo(BestiaryUnlockTier.Observed));
            Assert.That(BestiaryCatalogPolicy.EvaluateTier(cod, 4, 18f), Is.EqualTo(BestiaryUnlockTier.Studied));
        }

        [Test]
        public void SilhouetteAndMasking_HideInfoUntilConditionsAreMet()
        {
            BestiaryEntryDefinition stalker;
            Assert.That(BestiaryCatalogPolicy.TryGetById("abyssal_predator", out stalker), Is.True);

            Assert.That(BestiaryCatalogPolicy.ShouldShowSilhouette(BestiaryUnlockTier.Unknown), Is.True);
            Assert.That(BestiaryCatalogPolicy.ShouldShowSilhouette(BestiaryUnlockTier.Glance), Is.True);
            Assert.That(BestiaryCatalogPolicy.ShouldShowSilhouette(BestiaryUnlockTier.Observed), Is.False);
            Assert.That(BestiaryCatalogPolicy.ShouldShowSilhouette(BestiaryUnlockTier.Studied), Is.False);

            Assert.That(BestiaryCatalogPolicy.GetVisibleTitle(stalker, BestiaryUnlockTier.Unknown), Is.EqualTo("???"));
            Assert.That(BestiaryCatalogPolicy.GetVisibleTitle(stalker, BestiaryUnlockTier.Glance), Is.EqualTo(stalker.DisplayName));
            Assert.That(BestiaryCatalogPolicy.GetVisibleFieldRecord(stalker, BestiaryUnlockTier.Observed), Does.Contain("locked"));
            Assert.That(BestiaryCatalogPolicy.GetVisibleFieldRecord(stalker, BestiaryUnlockTier.Studied), Is.EqualTo(stalker.FieldRecordNote));
        }

        [Test]
        public void EvaluateTier_HandlesNegativeAndNaNInputsSafely()
        {
            BestiaryEntryDefinition cod;
            Assert.That(BestiaryCatalogPolicy.TryGetById("cod", out cod), Is.True);

            Assert.That(BestiaryCatalogPolicy.EvaluateTier(cod, -5, float.NaN), Is.EqualTo(BestiaryUnlockTier.Unknown));
            Assert.That(BestiaryCatalogPolicy.FormatProgressHint(cod, BestiaryUnlockTier.Glance, -1, float.PositiveInfinity), Does.Contain("Next:"));
        }
    }
}
