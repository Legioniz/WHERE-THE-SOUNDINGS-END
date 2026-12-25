using System;

namespace WhereTheSoundingsEnd.Narrative
{
    /// <summary>Stable namespace and validation rules for campaign field-journal entries.</summary>
    public static class FieldJournalPolicy
    {
        public const string EntryPrefix = "field-discovery:";
        public const string FindingPrefix = "field-finding:";

        public static string CreateEntryId(string itemId)
        {
            return string.IsNullOrWhiteSpace(itemId) ? string.Empty : EntryPrefix + itemId.Trim();
        }

        public static bool TryGetItemId(string entryId, out string itemId)
        {
            itemId = string.Empty;
            if (string.IsNullOrWhiteSpace(entryId) ||
                !entryId.StartsWith(EntryPrefix, StringComparison.Ordinal))
                return false;

            string candidate = entryId.Substring(EntryPrefix.Length).Trim();
            if (candidate.Length == 0) return false;
            itemId = candidate;
            return true;
        }

        public static string CreateFindingEntryId(string siteId)
        {
            return string.IsNullOrWhiteSpace(siteId) ? string.Empty : FindingPrefix + siteId.Trim();
        }

        public static bool TryGetSiteId(string entryId, out string siteId)
        {
            siteId = string.Empty;
            if (string.IsNullOrWhiteSpace(entryId) ||
                !entryId.StartsWith(FindingPrefix, StringComparison.Ordinal))
                return false;

            string candidate = entryId.Substring(FindingPrefix.Length).Trim();
            if (candidate.Length == 0) return false;
            siteId = candidate;
            return true;
        }

        public static string NormalizeRegionId(string regionId)
        {
            return string.IsNullOrWhiteSpace(regionId) ? "unknown" : regionId.Trim().ToLowerInvariant();
        }

        public static string GetRegionDisplayName(string regionId)
        {
            switch (NormalizeRegionId(regionId))
            {
                case "greyhaven": return "Greyhaven";
                case "the_shallows": return "The Shallows";
                case "blackrock_reach": return "Blackrock Reach";
                case "the_outer_shoals": return "The Outer Shoals";
                case "the_drowned_parish": return "The Drowned Parish";
                case "the_hollow_trench": return "The Hollow Trench";
                default: return "Uncharted Water";
            }
        }

        public static string FormatEntryCategory(string entryId)
        {
            string id;
            if (TryGetItemId(entryId, out id)) return "Field Specimen";
            if (TryGetSiteId(entryId, out id)) return "Sounding Finding";
            return "Archive Note";
        }

        public static float CalculateCompletionRatio(int discoveredCount, int totalCount)
        {
            if (totalCount <= 0) return 0f;
            if (discoveredCount <= 0) return 0f;
            if (discoveredCount >= totalCount) return 1f;
            return (float)discoveredCount / totalCount;
        }

        public static int ComputeUnreadCount(int discoveredCount, int readCount)
        {
            int safeDiscovered = discoveredCount < 0 ? 0 : discoveredCount;
            int safeRead = readCount < 0 ? 0 : readCount;
            int unread = safeDiscovered - safeRead;
            return unread > 0 ? unread : 0;
        }

        public static string BuildArchiveSummary(int discoveredCount, int totalCount, int unreadCount)
        {
            int safeTotal = totalCount < 0 ? 0 : totalCount;
            int safeDiscovered = discoveredCount < 0 ? 0 : (safeTotal > 0 && discoveredCount > safeTotal ? safeTotal : discoveredCount);
            int safeUnread = unreadCount < 0 ? 0 : unreadCount;

            if (safeTotal == 0)
                return safeDiscovered == 0
                    ? "Archive ledger empty — no verified returns logged yet."
                    : safeUnread > 0
                        ? safeDiscovered + " returns logged · " + safeUnread + " unread."
                        : safeDiscovered + " returns logged.";

            if (safeDiscovered == 0)
                return "0/" + safeTotal + " entries catalogued — log returns along the chart to fill the ledger.";

            string status = safeDiscovered >= safeTotal
                ? "Ledger complete — " + safeDiscovered + "/" + safeTotal + " entries catalogued"
                : safeDiscovered + "/" + safeTotal + " entries catalogued";

            return safeUnread > 0
                ? status + " · " + safeUnread + " unread."
                : status + ".";
        }
    }
}
