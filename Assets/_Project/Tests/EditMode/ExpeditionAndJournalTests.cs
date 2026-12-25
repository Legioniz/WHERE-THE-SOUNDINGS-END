using System.Collections.Generic;
using NUnit.Framework;
using WhereTheSoundingsEnd.Narrative;
using WhereTheSoundingsEnd.Persistence;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class ExpeditionAndJournalTests
    {
        [Test]
        public void ExpeditionReadinessPolicy_FlagsReadyCautionAndCriticalStates()
        {
            ExpeditionReadinessReport ready = ExpeditionReadinessPolicy.Evaluate(
                1.0f, 1.0f, 0.9f, 5, false, false, 0.05f);
            Assert.That(ready.Level, Is.EqualTo(DepartureReadinessLevel.Ready));
            Assert.That(ready.Warnings, Is.Empty);

            ExpeditionReadinessReport caution = ExpeditionReadinessPolicy.Evaluate(
                0.9f, 0.9f, 0.8f, 0, true, false, 0.1f);
            Assert.That(caution.Level, Is.EqualTo(DepartureReadinessLevel.Caution));
            Assert.That(caution.Warnings.Count, Is.EqualTo(2));

            ExpeditionReadinessReport critical = ExpeditionReadinessPolicy.Evaluate(
                0.2f, 0.3f, 0.1f, 0, false, true, 0.7f);
            Assert.That(critical.Level, Is.EqualTo(DepartureReadinessLevel.CriticalWarning));
            Assert.That(critical.Warnings.Count, Is.GreaterThanOrEqualTo(4));
        }

        [Test]
        public void ArtifactJournalBridge_RecordsUniqueEntriesAndEvaluatesTrustGate()
        {
            List<JournalEntrySaveData> entries = new List<JournalEntrySaveData>();
            bool first = ArtifactJournalBridge.TryRecordArtifactInJournal(
                entries, "greyhaven.unposted_letter", "greyhaven", "2026-12-26T00:00:00Z");
            bool duplicate = ArtifactJournalBridge.TryRecordArtifactInJournal(
                entries, "greyhaven.unposted_letter", "greyhaven", "2026-12-26T00:05:00Z");

            Assert.That(first, Is.True);
            Assert.That(duplicate, Is.False);
            Assert.That(entries, Has.Count.EqualTo(1));

            string extracted;
            Assert.That(ArtifactJournalBridge.TryGetArtifactId(entries[0].entryId, out extracted), Is.True);
            Assert.That(extracted, Is.EqualTo("greyhaven.unposted_letter"));

            Assert.That(ArtifactJournalBridge.CanUnlockPersonalClueNote(30, 5), Is.False);
            Assert.That(ArtifactJournalBridge.CanUnlockPersonalClueNote(50, 2), Is.True);
            Assert.That(ArtifactJournalBridge.CanUnlockPersonalClueNote(80, 0), Is.True);
        }
    }
}
