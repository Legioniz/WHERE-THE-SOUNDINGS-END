using System;
using System.Collections.Generic;
using WhereTheSoundingsEnd.Persistence;

namespace WhereTheSoundingsEnd.Narrative
{
    /// <summary>
    /// Connects inspected HistoricalArtifact IDs to persistent Field Journal entries
    /// and computes NPC trust bonuses without changing the current schema v10 or mutating
    /// phenomenon-site discovery records.
    /// </summary>
    public static class ArtifactJournalBridge
    {
        public const string EntryPrefix = "artifact:";

        public static string CreateArtifactEntryId(string artifactId)
        {
            if (string.IsNullOrWhiteSpace(artifactId))
                throw new ArgumentException("Artifact ID cannot be empty.", nameof(artifactId));
            return EntryPrefix + artifactId.Trim();
        }

        public static bool TryGetArtifactId(string entryId, out string artifactId)
        {
            artifactId = string.Empty;
            if (string.IsNullOrWhiteSpace(entryId) ||
                !entryId.StartsWith(EntryPrefix, StringComparison.Ordinal))
                return false;

            string raw = entryId.Substring(EntryPrefix.Length).Trim();
            if (string.IsNullOrEmpty(raw)) return false;
            artifactId = raw;
            return true;
        }

        public static bool TryRecordArtifactInJournal(
            IList<JournalEntrySaveData> journalEntries,
            string artifactId,
            string regionId,
            string recordedAtUtc)
        {
            if (journalEntries == null || string.IsNullOrWhiteSpace(artifactId))
                return false;

            string entryId = CreateArtifactEntryId(artifactId);
            for (int i = 0; i < journalEntries.Count; i++)
            {
                if (journalEntries[i] != null &&
                    string.Equals(journalEntries[i].entryId, entryId, StringComparison.Ordinal))
                {
                    return false;
                }
            }

            journalEntries.Add(new JournalEntrySaveData
            {
                entryId = entryId,
                interpretationId = FieldJournalPolicy.NormalizeRegionId(regionId),
                recordedAtUtc = string.IsNullOrWhiteSpace(recordedAtUtc)
                    ? DateTime.UtcNow.ToString("O")
                    : recordedAtUtc,
                read = true
            });
            return true;
        }

        /// <summary>
        /// Grants a modest trust-gated clue unlock check for Act I dialogue progression.
        /// Keeps core investigation evidence reachable at Neutral (45+) trust.
        /// </summary>
        public static bool CanUnlockPersonalClueNote(int npcRelationshipScore, int inspectedArtifactCount)
        {
            if (npcRelationshipScore >= 75) return true;
            return npcRelationshipScore >= 45 && inspectedArtifactCount >= 2;
        }
    }
}
