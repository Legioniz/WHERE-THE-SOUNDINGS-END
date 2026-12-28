using System;
using NUnit.Framework;
using WhereTheSoundingsEnd.Persistence;

namespace WhereTheSoundingsEnd.Tests
{
    public sealed class SaveSchemaTenMigrationTests
    {
        [Test]
        public void SchemaNineMigrationSplitsUuidOperationsAndMarksOldCatchDepthUnknown()
        {
            SaveGameData legacy = SaveGameData.CreateNew(1, "greyhaven");
            legacy.schemaVersion = 9;
            string transientId = "event.salvage." + Guid.NewGuid().ToString("N");
            legacy.economy.processedTransactionIds.Add("harbourmaster.research.specimen-01");
            legacy.economy.processedTransactionIds.Add(transientId);
            legacy.inventory.placements.Add(new CargoPlacementSaveData
            {
                instanceId = Guid.NewGuid().ToString("N"),
                itemId = "TEST-CATCH",
                anchorX = 0,
                anchorY = 0,
                rotationQuarterTurns = 0,
                quantity = 1,
                quality = 0.8f,
                freshness = 1f,
                saleQuantity = 0.12f,
                catchRegionId = "the_hollow_trench",
                catchTechniqueId = "DeepWater",
                catchLegal = true,
                catchSizeKg = 0.12f
            });

            string error;
            Assert.That(SaveGameDataMigration.TryPrepare(legacy, out error), Is.True, error);
            Assert.That(legacy.schemaVersion, Is.EqualTo(10));
            CollectionAssert.Contains(legacy.economy.processedTransactionIds, "harbourmaster.research.specimen-01");
            CollectionAssert.Contains(legacy.economy.recentTransactionIds, transientId);
            Assert.That(legacy.inventory.placements[0].catchDepthMetres, Is.EqualTo(0f));
        }

        [Test]
        public void CurrentSchemaRejectsMalformedRecentTransactionIds()
        {
            SaveGameData current = SaveGameData.CreateNew(1, "greyhaven");
            current.economy.recentTransactionIds.Add("not-a-guid-backed-operation");

            string error;
            Assert.That(SaveGameDataMigration.TryPrepare(current, out error), Is.False);
            StringAssert.Contains("recent transaction", error);
        }

        [Test]
        public void TransientTransactionClassifierRequiresNonEmptyGuidNFinalSegment()
        {
            Assert.That(SaveGameDataMigration.IsTransientTransactionId(
                "event.salvage." + Guid.NewGuid().ToString("N")), Is.True);
            Assert.That(SaveGameDataMigration.IsTransientTransactionId(
                "event.salvage.not-a-guid"), Is.False);
            Assert.That(SaveGameDataMigration.IsTransientTransactionId(
                "event.salvage." + Guid.Empty.ToString("N")), Is.False);
        }
    }
}
