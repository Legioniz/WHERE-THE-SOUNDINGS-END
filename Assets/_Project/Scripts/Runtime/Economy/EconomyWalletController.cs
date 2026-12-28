using System;
using System.Collections.Generic;
using UnityEngine;
using WhereTheSoundingsEnd.Persistence;

namespace WhereTheSoundingsEnd.Economy
{
    /// <summary>
    /// Persistent wallet owner. Stable semantic transactions remain in a permanent ledger;
    /// GUID-backed runtime operations use a bounded, persisted recent-idempotency window.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EconomyWalletController : MonoBehaviour, ISaveParticipant, ISaveDataValidator
    {
        private const long NewCampaignStartingBalanceCents = 2500L;

        [SerializeField, Min(0)] private long walletCents = NewCampaignStartingBalanceCents;
        [SerializeField] private List<string> processedTransactionIds = new List<string>();
        [SerializeField] private List<string> recentTransactionIds = new List<string>();

        private readonly HashSet<string> transactionLookup = new HashSet<string>(StringComparer.Ordinal);

        public long WalletCents { get { return walletCents; } }
        public int PermanentTransactionCount => processedTransactionIds != null ? processedTransactionIds.Count : 0;
        public int RecentTransactionCount => recentTransactionIds != null ? recentTransactionIds.Count : 0;

        public event Action<string, long, long> TransactionApplied;

        private void Awake()
        {
            EnsureLedgers();
            RebuildTransactionLookup();
            GrantStartingBalanceIfUninitialized();
        }

        private void OnValidate()
        {
            walletCents = Math.Max(0L, Math.Min(1000000000000L, walletCents));
            EnsureLedgers();
        }

        /// <summary>
        /// Applies a stable transaction permanently. UUID-backed operation IDs are automatically
        /// routed to the bounded recent ledger so repeated repairs, sales and world events cannot
        /// exhaust the permanent idempotency collection.
        /// </summary>
        public bool TryApplyTransaction(string transactionId, long deltaCents)
        {
            if (SaveGameDataMigration.IsTransientTransactionId(transactionId))
                return TryApplyTransientTransaction(transactionId, deltaCents);
            return TryApplyPermanentTransaction(transactionId, deltaCents);
        }

        /// <summary>
        /// Applies a one-off GUID-backed runtime operation using the rolling idempotency window.
        /// The caller must reuse the same transaction ID for retries of the same operation.
        /// </summary>
        public bool TryApplyTransientTransaction(string transactionId, long deltaCents)
        {
            if (!IsValidTransactionId(transactionId) ||
                !SaveGameDataMigration.IsTransientTransactionId(transactionId) ||
                deltaCents == 0L)
                return false;

            EnsureLedgers();
            RebuildTransactionLookupIfNeeded();
            if (transactionLookup.Contains(transactionId))
                return false;

            long nextBalance;
            if (!EconomyPolicy.TryApplyWalletDelta(walletCents, deltaCents, out nextBalance) ||
                nextBalance > 1000000000000L)
                return false;

            while (recentTransactionIds.Count >= SaveGameDataMigration.RecentTransactionIdCapacity)
            {
                string expiredId = recentTransactionIds[0];
                recentTransactionIds.RemoveAt(0);
                transactionLookup.Remove(expiredId);
            }

            walletCents = nextBalance;
            recentTransactionIds.Add(transactionId);
            transactionLookup.Add(transactionId);
            NotifyTransactionApplied(transactionId, deltaCents);
            return true;
        }

        private bool TryApplyPermanentTransaction(string transactionId, long deltaCents)
        {
            if (!IsValidTransactionId(transactionId) ||
                SaveGameDataMigration.IsTransientTransactionId(transactionId) ||
                deltaCents == 0L)
                return false;

            EnsureLedgers();
            if (processedTransactionIds.Count >= SaveGameDataMigration.MaximumCollectionEntries)
                return false;

            RebuildTransactionLookupIfNeeded();
            if (transactionLookup.Contains(transactionId))
                return false;

            long nextBalance;
            if (!EconomyPolicy.TryApplyWalletDelta(walletCents, deltaCents, out nextBalance) ||
                nextBalance > 1000000000000L)
                return false;

            walletCents = nextBalance;
            processedTransactionIds.Add(transactionId);
            transactionLookup.Add(transactionId);
            NotifyTransactionApplied(transactionId, deltaCents);
            return true;
        }

        public bool HasProcessedTransaction(string transactionId)
        {
            if (!IsValidTransactionId(transactionId)) return false;
            EnsureLedgers();
            RebuildTransactionLookupIfNeeded();
            return transactionLookup.Contains(transactionId);
        }

        public void CaptureSaveData(SaveGameData data)
        {
            if (data == null || data.economy == null)
                throw new ArgumentNullException(nameof(data), "Save data must contain economy data.");

            EnsureLedgers();
            data.economy.walletCents = walletCents;
            data.economy.processedTransactionIds.Clear();
            data.economy.processedTransactionIds.AddRange(processedTransactionIds);
            data.economy.recentTransactionIds.Clear();
            data.economy.recentTransactionIds.AddRange(recentTransactionIds);
        }

        public bool TryValidateSaveData(SaveGameData data, out string error)
        {
            error = null;
            if (data == null || data.economy == null ||
                data.economy.walletCents < 0L || data.economy.walletCents > 1000000000000L ||
                data.economy.processedTransactionIds == null ||
                data.economy.processedTransactionIds.Count > SaveGameDataMigration.MaximumCollectionEntries ||
                data.economy.recentTransactionIds == null ||
                data.economy.recentTransactionIds.Count > SaveGameDataMigration.RecentTransactionIdCapacity)
            {
                error = "The save contains invalid economy wallet data.";
                return false;
            }

            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < data.economy.processedTransactionIds.Count; i++)
            {
                string id = data.economy.processedTransactionIds[i];
                if (!IsValidTransactionId(id) || SaveGameDataMigration.IsTransientTransactionId(id) || !ids.Add(id))
                {
                    error = "The save contains a malformed, transient or duplicate permanent transaction ID.";
                    return false;
                }
            }

            for (int i = 0; i < data.economy.recentTransactionIds.Count; i++)
            {
                string id = data.economy.recentTransactionIds[i];
                if (!IsValidTransactionId(id) || !SaveGameDataMigration.IsTransientTransactionId(id) || !ids.Add(id))
                {
                    error = "The save contains a malformed or duplicate recent transaction ID.";
                    return false;
                }
            }

            return true;
        }

        public void RestoreSaveData(SaveGameData data)
        {
            if (data == null || data.economy == null) return;

            string error;
            if (!TryValidateSaveData(data, out error))
                throw new InvalidOperationException(error);

            // Replace both ledgers only after the complete incoming state has passed validation.
            List<string> restoredPermanentIds = new List<string>(data.economy.processedTransactionIds);
            List<string> restoredRecentIds = new List<string>(data.economy.recentTransactionIds);
            walletCents = data.economy.walletCents;
            processedTransactionIds = restoredPermanentIds;
            recentTransactionIds = restoredRecentIds;
            GrantStartingBalanceIfUninitialized();
            RebuildTransactionLookup();
        }

        private void GrantStartingBalanceIfUninitialized()
        {
            if (walletCents == 0L &&
                processedTransactionIds.Count == 0 &&
                recentTransactionIds.Count == 0)
                walletCents = NewCampaignStartingBalanceCents;
        }

        private void EnsureLedgers()
        {
            if (processedTransactionIds == null)
                processedTransactionIds = new List<string>();
            if (recentTransactionIds == null)
                recentTransactionIds = new List<string>();
        }

        private void RebuildTransactionLookupIfNeeded()
        {
            int expectedCount = processedTransactionIds.Count + recentTransactionIds.Count;
            if (transactionLookup.Count != expectedCount)
                RebuildTransactionLookup();
        }

        private void RebuildTransactionLookup()
        {
            EnsureLedgers();
            transactionLookup.Clear();
            for (int i = 0; i < processedTransactionIds.Count; i++)
            {
                string id = processedTransactionIds[i];
                if (!string.IsNullOrWhiteSpace(id))
                    transactionLookup.Add(id);
            }
            for (int i = 0; i < recentTransactionIds.Count; i++)
            {
                string id = recentTransactionIds[i];
                if (!string.IsNullOrWhiteSpace(id))
                    transactionLookup.Add(id);
            }
        }

        private void NotifyTransactionApplied(string transactionId, long deltaCents)
        {
            Action<string, long, long> handler = TransactionApplied;
            if (handler == null) return;

            Delegate[] listeners = handler.GetInvocationList();
            for (int i = 0; i < listeners.Length; i++)
            {
                try
                {
                    ((Action<string, long, long>)listeners[i])(transactionId, deltaCents, walletCents);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("Wallet transaction listener failed: " + exception.Message, this);
                }
            }
        }

        private static bool IsValidTransactionId(string transactionId)
        {
            return !string.IsNullOrWhiteSpace(transactionId) &&
                   transactionId.Length <= 128 &&
                   string.Equals(transactionId, transactionId.Trim(), StringComparison.Ordinal);
        }
    }
}
