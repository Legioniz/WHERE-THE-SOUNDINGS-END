using System.IO;
using NUnit.Framework;
using UnityEngine;
using WhereTheSoundingsEnd.Narrative;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class GearAndJunkCatalogTests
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
        public void AllCatalogEntries_HaveValidMetadataAndExistingPngAssets()
        {
            Assert.That(GearAndJunkCatalogPolicy.Entries.Length, Is.GreaterThanOrEqualTo(24));

            for (int i = 0; i < GearAndJunkCatalogPolicy.Entries.Length; i++)
            {
                GearAndJunkEntry entry = GearAndJunkCatalogPolicy.Entries[i];
                Assert.That(entry.Id, Is.Not.Null.And.Not.Empty);
                Assert.That(entry.DisplayName, Is.Not.Null.And.Not.Empty);
                Assert.That(entry.ResourceArtPath, Is.Not.Null.And.Not.Empty);
                Assert.That(entry.PriceCents, Is.GreaterThanOrEqualTo(0L));
                Assert.That(File.Exists(ResourceToDiskPath(entry.ResourceArtPath)), Is.True,
                    "Missing PNG asset for " + entry.Id + " at " + entry.ResourceArtPath);
            }
        }

        [Test]
        public void EveryCategory_IsPopulated()
        {
            Assert.That(GearAndJunkCatalogPolicy.GetByCategory(MaritimeGearCategory.Junk).Count, Is.EqualTo(6));
            Assert.That(GearAndJunkCatalogPolicy.GetByCategory(MaritimeGearCategory.BaitUpgrade).Count, Is.EqualTo(4));
            Assert.That(GearAndJunkCatalogPolicy.GetByCategory(MaritimeGearCategory.Rod).Count, Is.EqualTo(3));
            Assert.That(GearAndJunkCatalogPolicy.GetByCategory(MaritimeGearCategory.Net).Count, Is.EqualTo(2));
            Assert.That(GearAndJunkCatalogPolicy.GetByCategory(MaritimeGearCategory.Tackle).Count, Is.EqualTo(3));
            Assert.That(GearAndJunkCatalogPolicy.GetByCategory(MaritimeGearCategory.BoatUpgrade).Count, Is.EqualTo(6));
        }

        [Test]
        public void GameArtCatalog_ResolvesGearAndJunkKeys()
        {
            string[] keys =
            {
                "JNK-TIN-CAN", "JNK-BOOT", "JNK-CHAIN", "JNK-NET", "JNK-CRATE", "JNK-DRUM",
                "bait-fish", "bait-shellfish", "lure",
                "carbon-rod", "deepwater-rod", "drift-net", "trawl-net",
                "upgrade_engine", "hull_plate", "fuel_tank", "propeller", "winch"
            };

            foreach (string key in keys)
            {
                string path = GameArtCatalog.ResolveGearOrJunkPath(key);
                Assert.That(path, Is.Not.Null.And.Not.Empty, "Missing gear/junk mapping for " + key);
                Assert.That(File.Exists(ResourceToDiskPath(path)), Is.True, "Missing PNG file for " + path);
            }
        }

        [Test]
        public void CaughtFishModelPolicy_MapsJunkToJunkArchetype()
        {
            Assert.That(CaughtFishModelPolicy.ResolveArchetype("JNK-BOOT"), Is.EqualTo(CaughtSpecimenArchetype.Junk));
            Assert.That(CaughtFishModelPolicy.ResolveArchetype("Rusted Tin Can"), Is.EqualTo(CaughtSpecimenArchetype.Junk));
            Assert.That(CaughtFishModelPolicy.ResolveArchetype("Dented Oil Drum"), Is.EqualTo(CaughtSpecimenArchetype.Junk));

            CaughtSpecimenProfile profile = CaughtFishModelPolicy.GetProfile(CaughtSpecimenArchetype.Junk);
            Assert.That(profile.HasBioluminescence, Is.False);
            Assert.That(profile.HoldDisplaySeconds, Is.GreaterThan(0f));
        }
    }
}
