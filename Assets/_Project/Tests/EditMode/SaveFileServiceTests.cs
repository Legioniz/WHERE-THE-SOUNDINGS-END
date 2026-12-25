using System;
using System.IO;
using System.Collections.Generic;
using NUnit.Framework;
using WhereTheSoundingsEnd.Persistence;

namespace WhereTheSoundingsEnd.Tests
{
    public sealed class SaveFileServiceTests
    {
        private string _temporaryDirectory;
        private SaveFileService _service;

        [SetUp]
        public void SetUp()
        {
            _temporaryDirectory = Path.Combine(
                Path.GetTempPath(),
                "WhereTheSoundingsEnd_SaveTests",
                Guid.NewGuid().ToString("N"));
            _service = new SaveFileService(_temporaryDirectory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_temporaryDirectory))
            {
                Directory.Delete(_temporaryDirectory, true);
            }
        }

        [Test]
        public void Save_UsesAnIndependentFileForEachSlot_AndRoundTripsData()
        {
            SaveGameData first = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            first.world.activeRegionId = "greyhaven";
            first.vessel.isPresent = true;
            first.vessel.fuel = 83.5f;

            SaveGameData second = SaveGameData.CreateNew(2, "Outer_Shoals");
            second.world.activeRegionId = "outer_shoals";
            second.totalPlaytimeSeconds = 1250.0;

            Assert.That(_service.Save(1, first).Success, Is.True);
            Assert.That(_service.Save(2, second).Success, Is.True);

            string firstPath = _service.GetSaveFilePath(1);
            string secondPath = _service.GetSaveFilePath(2);
            Assert.That(firstPath, Is.Not.EqualTo(secondPath));
            Assert.That(File.Exists(firstPath), Is.True);
            Assert.That(File.Exists(secondPath), Is.True);

            SaveGameData loaded;
            SaveOperationResult result = _service.TryLoad(1, out loaded);

            Assert.That(result.Success, Is.True, result.Message);
            Assert.That(loaded.world.activeRegionId, Is.EqualTo("greyhaven"));
            Assert.That(loaded.vessel.fuel, Is.EqualTo(83.5f).Within(0.001f));
            Assert.That(loaded.slotNumber, Is.EqualTo(1));
        }

        [Test]
        public void Load_RecoversPreviousSaveWhenPrimaryFileIsCorrupted()
        {
            SaveGameData first = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            first.world.activeRegionId = "first_saved_state";
            Assert.That(_service.Save(1, first).Success, Is.True);

            SaveGameData second = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            second.world.activeRegionId = "second_saved_state";
            Assert.That(_service.Save(1, second).Success, Is.True);

            string primaryPath = _service.GetSaveFilePath(1);
            Assert.That(File.Exists(primaryPath + ".bak"), Is.True);
            File.WriteAllText(primaryPath, "{ definitely not valid json");

            SaveGameData recovered;
            SaveOperationResult result = _service.TryLoad(1, out recovered);

            Assert.That(result.Success, Is.True, result.Message);
            Assert.That(result.RecoveredFromBackup, Is.True);
            Assert.That(recovered.world.activeRegionId, Is.EqualTo("first_saved_state"));
        }

        [Test]
        public void Load_MigratesAnUnversionedLegacyDocument()
        {
            Directory.CreateDirectory(_temporaryDirectory);
            File.WriteAllText(
                _service.GetSaveFilePath(1),
                "{\"saveId\":\"legacy-save\",\"player\":{\"health\":72.0}}");

            SaveGameData loaded;
            SaveOperationResult result = _service.TryLoad(1, out loaded);

            Assert.That(result.Success, Is.True, result.Message);
            Assert.That(loaded.schemaVersion, Is.EqualTo(SaveGameData.CurrentSchemaVersion));
            Assert.That(loaded.saveId, Is.EqualTo("legacy-save"));
            Assert.That(loaded.player.health, Is.EqualTo(72.0f).Within(0.001f));
            Assert.That(loaded.inventory.cargo, Is.Not.Null);
            Assert.That(loaded.progress.quests, Is.Not.Null);
        }

        [Test]
        public void Save_RejectsSaveFilesFromANewerSchema()
        {
            SaveGameData future = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            future.schemaVersion = SaveGameData.CurrentSchemaVersion + 10;

            SaveOperationResult result = _service.Save(1, future);

            Assert.That(result.Success, Is.False);
            Assert.That(result.Message, Does.Contain("newer"));
            Assert.That(File.Exists(_service.GetSaveFilePath(1)), Is.False);
        }

        [Test]
        public void Load_DoesNotRollBackFromANewerPrimaryToAnOlderBackup()
        {
            SaveGameData first = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            first.world.activeRegionId = "older_backup";
            Assert.That(_service.Save(1, first).Success, Is.True);

            SaveGameData second = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            second.world.activeRegionId = "newer_primary";
            Assert.That(_service.Save(1, second).Success, Is.True);

            File.WriteAllText(
                _service.GetSaveFilePath(1),
                "{\"schemaVersion\":999,\"saveId\":\"future-save\"}");

            SaveGameData loaded;
            SaveOperationResult result = _service.TryLoad(1, out loaded);

            Assert.That(result.Success, Is.False);
            Assert.That(result.Message, Does.Contain("newer game version"));
            Assert.That(result.RecoveredFromBackup, Is.False);
            Assert.That(loaded, Is.Null);
        }


        [Test]
        public void Autosave_UsesDedicatedFile_AndDoesNotOverwriteManualSlots()
        {
            SaveGameData manual = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            manual.world.activeRegionId = "manual_state";
            Assert.That(_service.Save(1, manual).Success, Is.True);

            SaveGameData automatic = SaveGameData.CreateNew(0, "Greyhaven_Blockout");
            automatic.world.activeRegionId = "automatic_state";
            Assert.That(_service.SaveAutosave(automatic).Success, Is.True);

            Assert.That(File.Exists(_service.GetSaveFilePath(1)), Is.True);
            Assert.That(File.Exists(_service.GetAutosaveFilePath()), Is.True);
            Assert.That(_service.GetAutosaveFilePath(), Is.Not.EqualTo(_service.GetSaveFilePath(1)));

            SaveGameData loadedManual;
            SaveGameData loadedAutosave;
            Assert.That(_service.TryLoad(1, out loadedManual).Success, Is.True);
            Assert.That(_service.TryLoadAutosave(out loadedAutosave).Success, Is.True);
            Assert.That(loadedManual.world.activeRegionId, Is.EqualTo("manual_state"));
            Assert.That(loadedAutosave.world.activeRegionId, Is.EqualTo("automatic_state"));
            Assert.That(loadedAutosave.slotNumber, Is.Zero);
            Assert.That(loadedAutosave.saveKind, Is.EqualTo("autosave"));
        }

        [Test]
        public void Autosave_LoadRecoversPreviousAutosaveWhenPrimaryIsCorrupted()
        {
            SaveGameData first = SaveGameData.CreateNew(0, "Greyhaven_Blockout");
            first.world.activeRegionId = "previous_autosave";
            Assert.That(_service.SaveAutosave(first).Success, Is.True);

            SaveGameData second = SaveGameData.CreateNew(0, "Greyhaven_Blockout");
            second.world.activeRegionId = "latest_autosave";
            Assert.That(_service.SaveAutosave(second).Success, Is.True);

            string path = _service.GetAutosaveFilePath();
            Assert.That(File.Exists(path + ".bak"), Is.True);
            File.WriteAllText(path, "{ invalid autosave json");

            SaveGameData recovered;
            SaveOperationResult result = _service.TryLoadAutosave(out recovered);

            Assert.That(result.Success, Is.True, result.Message);
            Assert.That(result.RecoveredFromBackup, Is.True);
            Assert.That(recovered.world.activeRegionId, Is.EqualTo("previous_autosave"));
        }

        [Test]
        public void DeleteAutosave_DoesNotDeleteManualSlots()
        {
            SaveGameData manual = SaveGameData.CreateNew(2, "Greyhaven_Blockout");
            SaveGameData automatic = SaveGameData.CreateNew(0, "Greyhaven_Blockout");
            Assert.That(_service.Save(2, manual).Success, Is.True);
            Assert.That(_service.SaveAutosave(automatic).Success, Is.True);

            Assert.That(_service.DeleteAutosave().Success, Is.True);

            SaveGameData loadedManual;
            SaveGameData loadedAutosave;
            Assert.That(_service.TryLoad(2, out loadedManual).Success, Is.True);
            Assert.That(_service.TryLoadAutosave(out loadedAutosave).Success, Is.False);
        }

        [Test]
        public void Save_RejectsInvalidCargoRecords()
        {
            SaveGameData data = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            data.inventory.cargo.Add(new InventoryStackSaveData
            {
                itemId = string.Empty,
                quantity = 1
            });

            SaveOperationResult result = _service.Save(1, data);

            Assert.That(result.Success, Is.False);
            Assert.That(result.Message, Does.Contain("cargo"));
        }


        [Test]
        public void Load_MigratesSchemaOneAndInitializesSpatialCargoAndDialogueCollections()
        {
            Directory.CreateDirectory(_temporaryDirectory);
            File.WriteAllText(
                _service.GetSaveFilePath(1),
                "{\"schemaVersion\":1,\"saveId\":\"schema-one\",\"inventory\":{},\"progress\":{}}");

            SaveGameData loaded;
            SaveOperationResult result = _service.TryLoad(1, out loaded);

            Assert.That(result.Success, Is.True, result.Message);
            Assert.That(loaded.schemaVersion, Is.EqualTo(SaveGameData.CurrentSchemaVersion));
            Assert.That(loaded.inventory.placements, Is.Not.Null);
            Assert.That(loaded.inventory.holdWidth, Is.EqualTo(7));
            Assert.That(loaded.inventory.holdHeight, Is.EqualTo(9));
            Assert.That(loaded.dialogue.floatVariables, Is.Not.Null);
            Assert.That(loaded.dialogue.stringVariables, Is.Not.Null);
            Assert.That(loaded.dialogue.boolVariables, Is.Not.Null);
        }

        [Test]
        public void Save_RejectsInvalidSpatialCargoPlacementRecords()
        {
            SaveGameData data = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            data.inventory.placements.Add(new CargoPlacementSaveData
            {
                itemId = string.Empty,
                quantity = 1
            });

            SaveOperationResult result = _service.Save(1, data);

            Assert.That(result.Success, Is.False);
            Assert.That(result.Message, Does.Contain("placement"));
        }

        [Test]
        public void Load_MigratesSchemaFiveNpcRelationshipDefaultAndMemoryLedger()
        {
            Directory.CreateDirectory(_temporaryDirectory);
            File.WriteAllText(
                _service.GetSaveFilePath(1),
                "{\"schemaVersion\":5,\"saveId\":\"schema-five-npc\",\"progress\":{\"npcStates\":[{\"npcId\":\"greyhaven.mara_venn\",\"relationshipId\":\"0\"}]}}");

            SaveGameData loaded;
            SaveOperationResult result = _service.TryLoad(1, out loaded);

            Assert.That(result.Success, Is.True, result.Message);
            Assert.That(loaded.schemaVersion, Is.EqualTo(SaveGameData.CurrentSchemaVersion));
            Assert.That(loaded.progress.npcStates, Has.Count.EqualTo(1));
            Assert.That(loaded.progress.npcStates[0].relationshipId, Is.EqualTo("50"));
            Assert.That(loaded.progress.npcStates[0].relationshipMemoryIds, Is.Not.Null);
            Assert.That(loaded.progress.npcStates[0].relationshipMemoryIds, Is.Empty);
        }

        [Test]
        public void Save_RejectsDuplicateNpcRelationshipMemoryIds()
        {
            SaveGameData data = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            data.progress.npcStates.Add(new NpcStateSaveData
            {
                npcId = "greyhaven.mara_venn",
                relationshipId = "50",
                relationshipMemoryIds = new List<string> { "mara.honest_catch", "mara.honest_catch" }
            });

            SaveOperationResult result = _service.Save(1, data);

            Assert.That(result.Success, Is.False);
            Assert.That(result.Message, Does.Contain("NPC relationship memory"));
            Assert.That(File.Exists(_service.GetSaveFilePath(1)), Is.False);
        }

        [Test]
        public void Load_RejectsOversizedPrimaryFileBeforeDeserialization()
        {
            Directory.CreateDirectory(_temporaryDirectory);
            File.WriteAllText(
                _service.GetSaveFilePath(1),
                new string('x', SaveFileService.MaximumSaveFileBytes + 1));

            SaveGameData loaded;
            SaveOperationResult result = _service.TryLoad(1, out loaded);

            Assert.That(result.Success, Is.False);
            Assert.That(result.Message, Does.Contain("size limit"));
            Assert.That(loaded, Is.Null);
        }

        [Test]
        public void Save_RejectsEmptyCargoInstanceGuid()
        {
            SaveGameData data = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            data.inventory.placements.Add(new CargoPlacementSaveData
            {
                instanceId = "00000000000000000000000000000000",
                itemId = "salvage.test"
            });

            SaveOperationResult result = _service.Save(1, data);

            Assert.That(result.Success, Is.False);
            Assert.That(result.Message, Does.Contain("cargo instance identifier"));
        }

        [Test]
        public void Save_RejectsNonFiniteVesselPhysicsValues()
        {
            SaveGameData data = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            data.vessel.isPresent = true;
            data.vessel.position.x = float.PositiveInfinity;

            SaveOperationResult result = _service.Save(1, data);

            Assert.That(result.Success, Is.False);
            Assert.That(result.Message, Does.Contain("physics coordinates"));
            Assert.That(File.Exists(_service.GetSaveFilePath(1)), Is.False);
        }

        [Test]
        public void Save_RejectsDuplicateCargoInstanceIdentifiers()
        {
            SaveGameData data = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            const string duplicateId = "11111111111111111111111111111111";
            data.inventory.placements.Add(new CargoPlacementSaveData
            {
                instanceId = duplicateId,
                itemId = "salvage.test",
                anchorX = 0,
                anchorY = 0
            });
            data.inventory.placements.Add(new CargoPlacementSaveData
            {
                instanceId = duplicateId,
                itemId = "salvage.test",
                anchorX = 2,
                anchorY = 0
            });

            SaveOperationResult result = _service.Save(1, data);

            Assert.That(result.Success, Is.False);
            Assert.That(result.Message, Does.Contain("cargo instance identifier"));
        }

        [Test]
        public void Save_RejectsMalformedCargoInstanceIdentifiers()
        {
            SaveGameData data = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            data.inventory.placements.Add(new CargoPlacementSaveData
            {
                instanceId = "not-a-guid",
                itemId = "salvage.test"
            });

            SaveOperationResult result = _service.Save(1, data);

            Assert.That(result.Success, Is.False);
            Assert.That(result.Message, Does.Contain("cargo instance identifier"));
        }

        [Test]
        public void Save_RejectsMalformedQuestCollectionEntries()
        {
            SaveGameData data = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            data.progress.quests.Add(null);

            SaveOperationResult result = _service.Save(1, data);

            Assert.That(result.Success, Is.False);
            Assert.That(result.Message, Does.Contain("malformed quest collection"));
        }

        [Test]
        public void Save_RejectsOversizedCollectionsBeforeSerialization()
        {
            SaveGameData data = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            for (int index = 0; index <= SaveGameDataMigration.MaximumCollectionEntries; index++)
                data.world.heardAcousticEventIds.Add("event." + index);

            SaveOperationResult result = _service.Save(1, data);

            Assert.That(result.Success, Is.False);
            Assert.That(result.Message, Does.Contain("oversized collection"));
        }

        [Test]
        public void Restore_RollsBackEveryParticipantWhenALaterParticipantThrows()
        {
            SnapshotValueParticipant first = new SnapshotValueParticipant(false, 12);
            SnapshotValueParticipant second = new SnapshotValueParticipant(true, 8);
            second.ThrowWhenValueEquals = 99;

            SaveGameData candidate = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            candidate.world.soundingPulseCount = 88;
            candidate.world.dayNumber = 99;

            string error;
            bool restored = SaveRestoreTransaction.TryApply(
                candidate,
                new List<ISaveParticipant> { first, second },
                out error);

            Assert.That(restored, Is.False);
            Assert.That(error, Does.Contain("previous gameplay state was restored"));
            Assert.That(first.Value, Is.EqualTo(12));
            Assert.That(second.Value, Is.EqualTo(8));
        }

        [Test]
        public void Restore_RejectsAnUnsafeRollbackSnapshotBeforeMutatingParticipants()
        {
            SnapshotValueParticipant participant = new SnapshotValueParticipant(false, 12);
            participant.RejectValidationValue = 12;

            SaveGameData candidate = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            candidate.world.soundingPulseCount = 88;

            string error;
            bool restored = SaveRestoreTransaction.TryApply(
                candidate,
                new List<ISaveParticipant> { participant },
                out error);

            Assert.That(restored, Is.False);
            Assert.That(error, Does.Contain("previous gameplay state could not be safely restored"));
            Assert.That(participant.Value, Is.EqualTo(12));
        }

        [Test]
        public void Delete_RemovesPrimaryAndBackupFiles()
        {
            SaveGameData first = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            Assert.That(_service.Save(1, first).Success, Is.True);

            SaveGameData second = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            Assert.That(_service.Save(1, second).Success, Is.True);

            string primaryPath = _service.GetSaveFilePath(1);
            Assert.That(File.Exists(primaryPath), Is.True);
            Assert.That(File.Exists(primaryPath + ".bak"), Is.True);

            SaveOperationResult result = _service.Delete(1);

            Assert.That(result.Success, Is.True, result.Message);
            Assert.That(File.Exists(primaryPath), Is.False);
            Assert.That(File.Exists(primaryPath + ".bak"), Is.False);
        }

        [Test]
        public void Operations_RejectSlotNumbersOutsideConfiguredRange()
        {
            SaveGameData data = SaveGameData.CreateNew(0, "Greyhaven_Blockout");
            SaveOperationResult saveResult = _service.Save(0, data);

            SaveGameData loaded;
            SaveOperationResult loadResult = _service.TryLoad(6, out loaded);

            Assert.That(saveResult.Success, Is.False);
            Assert.That(loadResult.Success, Is.False);
            Assert.That(loaded, Is.Null);
        }

        [Test]
        public void Save_RejectsMalformedOrDuplicateMarketStockEntries()
        {
            SaveGameData data = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            data.economy.marketStocks.Add(new MarketStockSaveData
            {
                vendorId = "greyhaven.mara_venn",
                itemId = "SUP-BAIT-WORM",
                currentStock = -1,
                targetStock = 10,
                lastRestockDay = 1
            });

            SaveOperationResult negativeResult = _service.Save(1, data);
            Assert.That(negativeResult.Success, Is.False);
            Assert.That(negativeResult.Message, Does.Contain("market stock"));

            data.economy.marketStocks[0].currentStock = 5;
            data.economy.marketStocks.Add(new MarketStockSaveData
            {
                vendorId = "greyhaven.mara_venn",
                itemId = "SUP-BAIT-WORM",
                currentStock = 3,
                targetStock = 10,
                lastRestockDay = 1
            });

            SaveOperationResult duplicateResult = _service.Save(1, data);
            Assert.That(duplicateResult.Success, Is.False);
            Assert.That(duplicateResult.Message, Does.Contain("market stock"));
        }

        [Test]
        public void TryPrepare_FlagsNewerSchemaVersionWithoutStringMatching()
        {
            SaveGameData data = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            data.schemaVersion = SaveGameData.CurrentSchemaVersion + 1;

            string error;
            bool isNewer;
            bool ok = SaveGameDataMigration.TryPrepare(data, out error, out isNewer);

            Assert.That(ok, Is.False);
            Assert.That(isNewer, Is.True);
            Assert.That(error, Is.Not.Empty);
        }

        private sealed class SnapshotValueParticipant : ISaveParticipant, ISaveDataValidator
        {
            private readonly bool _usesDayNumber;

            public int Value { get; private set; }
            public int ThrowWhenValueEquals = int.MinValue;
            public int RejectValidationValue = int.MinValue;

            public SnapshotValueParticipant(bool usesDayNumber, int initialValue)
            {
                _usesDayNumber = usesDayNumber;
                Value = initialValue;
            }

            public void CaptureSaveData(SaveGameData data)
            {
                if (_usesDayNumber)
                    data.world.dayNumber = Value;
                else
                    data.world.soundingPulseCount = Value;
            }

            public void RestoreSaveData(SaveGameData data)
            {
                int incoming = _usesDayNumber
                    ? data.world.dayNumber
                    : data.world.soundingPulseCount;
                if (incoming == ThrowWhenValueEquals)
                    throw new InvalidOperationException("Intentional test restore failure.");

                Value = incoming;
            }

            public bool TryValidateSaveData(SaveGameData data, out string error)
            {
                int incoming = _usesDayNumber
                    ? data.world.dayNumber
                    : data.world.soundingPulseCount;
                if (incoming == RejectValidationValue)
                {
                    error = "Intentional test snapshot rejection.";
                    return false;
                }

                error = null;
                return true;
            }
        }
    }
}