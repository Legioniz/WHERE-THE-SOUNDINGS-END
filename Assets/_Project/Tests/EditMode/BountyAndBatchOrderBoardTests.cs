using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using WhereTheSoundingsEnd.Economy;
using WhereTheSoundingsEnd.Inventory;
using WhereTheSoundingsEnd.Persistence;

namespace WhereTheSoundingsEnd.Tests
{
    public sealed class BountyAndBatchOrderBoardTests
    {
        private GameObject owner;
        private SpatialCargoHold hold;
        private EconomyWalletController wallet;
        private BountyAndBatchOrderBoard board;
        private CargoItemDefinition cod;

        [SetUp]
        public void SetUp()
        {
            owner = new GameObject("Maritime order board test");
            hold = owner.AddComponent<SpatialCargoHold>();
            wallet = owner.AddComponent<EconomyWalletController>();

            cod = ScriptableObject.CreateInstance<CargoItemDefinition>();
            SetPrivateField(cod, "itemId", "TEST-COD");
            SetPrivateField(cod, "displayName", "Atlantic Cod");
            SetPrivateField(cod, "category", CargoItemCategory.Fish);
            SetPrivateField(cod, "occupiedCells", new[] { Vector2Int.zero });
            hold.SetItemDefinitions(new[] { cod });

            board = owner.AddComponent<BountyAndBatchOrderBoard>();
            SetPrivateField(board, "cargoHold", hold);
            SetPrivateField(board, "wallet", wallet);
        }

        [TearDown]
        public void TearDown()
        {
            if (owner != null) Object.DestroyImmediate(owner);
            if (cod != null) Object.DestroyImmediate(cod);
        }

        [Test]
        public void FailedWalletPayoutLeavesCargoAndOrderProgressUntouched()
        {
            SetPrivateField(wallet, "walletCents", 1000000000000L);
            AddCod("greyhaven", 9f);

            Assert.IsFalse(board.TryDeliverMatchingFromHold("bounty.cod.heavy_bull"));
            Assert.AreEqual(1, hold.Placements.Count);
            Assert.AreEqual(0, board.GetDeliveredCount("bounty.cod.heavy_bull"));
            Assert.IsFalse(wallet.HasProcessedTransaction("order.bounty.cod.heavy_bull.1"));
        }

        [Test]
        public void SuccessfulDeliveryCommitsCargoWalletAndProgressTogether()
        {
            SetPrivateField(wallet, "walletCents", 50000L);
            AddCod("greyhaven", 9f);
            long before = wallet.WalletCents;

            Assert.IsTrue(board.TryDeliverMatchingFromHold("bounty.cod.heavy_bull"));

            Assert.AreEqual(0, hold.Placements.Count);
            Assert.AreEqual(1, board.GetDeliveredCount("bounty.cod.heavy_bull"));
            Assert.AreEqual(before + 9000L, wallet.WalletCents);
            Assert.IsTrue(wallet.HasProcessedTransaction("order.bounty.cod.heavy_bull.1"));
        }

        [Test]
        public void OrderProgressPersistsAndPreventsDuplicateDeliveryAfterRestore()
        {
            SetPrivateField(wallet, "walletCents", 50000L);
            AddCod("greyhaven", 9f);
            Assert.IsTrue(board.TryDeliverMatchingFromHold("bounty.cod.heavy_bull"));

            SaveGameData snapshot = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            board.CaptureSaveData(snapshot);
            wallet.CaptureSaveData(snapshot);

            string error;
            Assert.IsTrue(SaveGameDataMigration.TryPrepare(snapshot, out error), error);

            GameObject restoredOwner = new GameObject("Restored maritime order board");
            try
            {
                BountyAndBatchOrderBoard restored = restoredOwner.AddComponent<BountyAndBatchOrderBoard>();
                SetPrivateField(restored, "cargoHold", hold);
                SetPrivateField(restored, "wallet", wallet);
                restored.RestoreSaveData(snapshot);

                Assert.AreEqual(1, restored.GetDeliveredCount("bounty.cod.heavy_bull"));
                Assert.IsTrue(restored.IsOrderCompleted("bounty.cod.heavy_bull"));
                Assert.IsFalse(restored.TryDeliverMatchingFromHold("bounty.cod.heavy_bull"));
                Assert.AreEqual(0, hold.Placements.Count);
            }
            finally
            {
                Object.DestroyImmediate(restoredOwner);
            }
        }

        [Test]
        public void LegacyProgressCanBeRecoveredFromPermanentOrderPayoutIds()
        {
            SaveGameData legacy = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            legacy.economy.processedTransactionIds.Add("order.bounty.cod.heavy_bull.1");

            GameObject restoredOwner = new GameObject("Legacy maritime order restore");
            try
            {
                BountyAndBatchOrderBoard restored = restoredOwner.AddComponent<BountyAndBatchOrderBoard>();
                restored.RestoreSaveData(legacy);

                Assert.AreEqual(1, restored.GetDeliveredCount("bounty.cod.heavy_bull"));
                Assert.IsTrue(restored.IsOrderCompleted("bounty.cod.heavy_bull"));
            }
            finally
            {
                Object.DestroyImmediate(restoredOwner);
            }
        }

        [Test]
        public void WrongRegionCatchDoesNotSatisfyOrderOrLeaveCargoHold()
        {
            AddCod("the_shallows", 9f);

            Assert.IsFalse(board.TryDeliverMatchingFromHold("bounty.cod.heavy_bull"));
            Assert.AreEqual(1, hold.Placements.Count);
            Assert.AreEqual(0, board.GetDeliveredCount("bounty.cod.heavy_bull"));
        }

        [Test]
        public void ValidatorRejectsUnknownOrDuplicateOrderProgress()
        {
            SaveGameData invalid = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            invalid.progress.worldFlags.Add(new WorldFlagSaveData
            {
                flagId = BountyAndBatchOrderBoard.SaveFlagId,
                value = true,
                stringValue = "unknown.order=1"
            });

            string error;
            Assert.IsFalse(board.TryValidateSaveData(invalid, out error));
            StringAssert.Contains("unknown order", error);

            invalid.progress.worldFlags.Clear();
            invalid.progress.worldFlags.Add(new WorldFlagSaveData
            {
                flagId = BountyAndBatchOrderBoard.SaveFlagId,
                value = true,
                stringValue = "bounty.cod.heavy_bull=1;bounty.cod.heavy_bull=1"
            });
            Assert.IsFalse(board.TryValidateSaveData(invalid, out error));
        }

        private void AddCod(string regionId, float weightKg)
        {
            string instanceId;
            Assert.IsTrue(hold.TryPlace(
                "TEST-COD", 0, 0, 0, 1, 0.9f, 1f, out instanceId, weightKg));
            Assert.IsTrue(hold.TrySetCatchLegality(
                instanceId, regionId, "StillFishing", weightKg, true, string.Empty));
        }

        private static void SetPrivateField<T>(object target, string fieldName, T value)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Expected serialized field " + fieldName);
            field.SetValue(target, value);
        }
    }
}
