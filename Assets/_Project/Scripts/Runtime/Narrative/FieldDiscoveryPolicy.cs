using System;
using System.Collections.Generic;

namespace WhereTheSoundingsEnd.Narrative
{
    public readonly struct FieldDiscoveryProgress
    {
        public readonly int DiscoveredCount;
        public readonly int TotalCount;
        public readonly int UnreadCount;
        public readonly float CompletionRatio;

        public int CompletionPercent
        {
            get { return (int)Math.Round(CompletionRatio * 100f); }
        }

        public bool IsComplete
        {
            get { return TotalCount > 0 && DiscoveredCount >= TotalCount; }
        }

        public FieldDiscoveryProgress(int discoveredCount, int totalCount, int unreadCount)
        {
            TotalCount = totalCount < 0 ? 0 : totalCount;
            int clampedDiscovered = discoveredCount < 0 ? 0 : discoveredCount;
            if (TotalCount > 0 && clampedDiscovered > TotalCount)
                clampedDiscovered = TotalCount;

            DiscoveredCount = clampedDiscovered;
            UnreadCount = unreadCount < 0 ? 0 : (unreadCount > clampedDiscovered ? clampedDiscovered : unreadCount);
            CompletionRatio = FieldJournalPolicy.CalculateCompletionRatio(DiscoveredCount, TotalCount);
        }

        public string FormatSummary()
        {
            return FieldJournalPolicy.BuildArchiveSummary(DiscoveredCount, TotalCount, UnreadCount);
        }
    }

    /// <summary>Guards first-time field discoveries against blank IDs and duplicate reveals.</summary>
    public static class FieldDiscoveryPolicy
    {
        public static bool TryRegister(ISet<string> discoveredIds, string itemId)
        {
            if (discoveredIds == null || string.IsNullOrWhiteSpace(itemId))
                return false;

            return discoveredIds.Add(itemId.Trim());
        }

        public static bool IsRegistered(IEnumerable<string> discoveredIds, string itemId)
        {
            if (discoveredIds == null || string.IsNullOrWhiteSpace(itemId))
                return false;

            foreach (string discoveredId in discoveredIds)
                if (string.Equals(discoveredId, itemId.Trim(), StringComparison.Ordinal))
                    return true;
            return false;
        }

        public static int CountRegistered(IEnumerable<string> discoveredIds, IEnumerable<string> catalogIds)
        {
            if (discoveredIds == null || catalogIds == null)
                return 0;

            HashSet<string> discoveredSet = BuildTrimmedSet(discoveredIds);
            if (discoveredSet.Count == 0)
                return 0;

            HashSet<string> matched = new HashSet<string>(StringComparer.Ordinal);
            foreach (string catalogId in catalogIds)
            {
                if (string.IsNullOrWhiteSpace(catalogId)) continue;
                string trimmed = catalogId.Trim();
                if (discoveredSet.Contains(trimmed))
                    matched.Add(trimmed);
            }

            return matched.Count;
        }

        public static FieldDiscoveryProgress EvaluateProgress(
            IEnumerable<string> discoveredIds,
            IEnumerable<string> catalogIds,
            IEnumerable<string> readIds = null)
        {
            HashSet<string> catalogSet = BuildTrimmedSet(catalogIds);
            HashSet<string> discoveredSet = BuildTrimmedSet(discoveredIds);
            HashSet<string> readSet = BuildTrimmedSet(readIds);

            if (catalogSet.Count == 0)
            {
                int unreadFree = 0;
                foreach (string id in discoveredSet)
                {
                    if (!readSet.Contains(id)) unreadFree++;
                }
                return new FieldDiscoveryProgress(discoveredSet.Count, 0, unreadFree);
            }

            int discoveredCount = 0;
            int unreadCount = 0;
            foreach (string id in catalogSet)
            {
                if (!discoveredSet.Contains(id)) continue;
                discoveredCount++;
                if (!readSet.Contains(id))
                    unreadCount++;
            }

            return new FieldDiscoveryProgress(discoveredCount, catalogSet.Count, unreadCount);
        }

        public static string BuildUnreadHint(int unreadCount)
        {
            if (unreadCount <= 0) return "All logged records reviewed.";
            if (unreadCount == 1) return "1 unread return in the ledger.";
            return unreadCount + " unread returns in the ledger.";
        }

        private static HashSet<string> BuildTrimmedSet(IEnumerable<string> ids)
        {
            HashSet<string> result = new HashSet<string>(StringComparer.Ordinal);
            if (ids == null) return result;
            foreach (string id in ids)
            {
                if (!string.IsNullOrWhiteSpace(id))
                    result.Add(id.Trim());
            }
            return result;
        }
    }
}
