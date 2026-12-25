using System;
using System.Collections.Generic;
using NUnit.Framework;
using WhereTheSoundingsEnd.Narrative;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class NarrativePolishTests
    {
        private static readonly string[] CanonicalRegions =
        {
            "greyhaven",
            "the_shallows",
            "blackrock_reach",
            "the_outer_shoals",
            "the_drowned_parish",
            "the_hollow_trench"
        };

        private static readonly string[] PlaceholderTokens =
        {
            "todo",
            "tbd",
            "placeholder",
            "lorem ipsum",
            "xxx"
        };

        [Test]
        public void FieldJournalPolicy_ResolvesAllSixRegionDisplayNamesAndCategories()
        {
            Assert.That(FieldJournalPolicy.GetRegionDisplayName("greyhaven"), Is.EqualTo("Greyhaven"));
            Assert.That(FieldJournalPolicy.GetRegionDisplayName("the_shallows"), Is.EqualTo("The Shallows"));
            Assert.That(FieldJournalPolicy.GetRegionDisplayName("blackrock_reach"), Is.EqualTo("Blackrock Reach"));
            Assert.That(FieldJournalPolicy.GetRegionDisplayName("the_outer_shoals"), Is.EqualTo("The Outer Shoals"));
            Assert.That(FieldJournalPolicy.GetRegionDisplayName("the_drowned_parish"), Is.EqualTo("The Drowned Parish"));
            Assert.That(FieldJournalPolicy.GetRegionDisplayName("the_hollow_trench"), Is.EqualTo("The Hollow Trench"));
            Assert.That(FieldJournalPolicy.GetRegionDisplayName("  "), Is.EqualTo("Uncharted Water"));

            Assert.That(FieldJournalPolicy.FormatEntryCategory("field-discovery:FSH-01"), Is.EqualTo("Field Specimen"));
            Assert.That(FieldJournalPolicy.FormatEntryCategory("field-finding:site.01"), Is.EqualTo("Sounding Finding"));
            Assert.That(FieldJournalPolicy.FormatEntryCategory("note:01"), Is.EqualTo("Archive Note"));
        }

        [Test]
        public void FieldJournalPolicy_ArchiveSummaryAndProgressMetricsHandleEdges()
        {
            Assert.That(FieldJournalPolicy.CalculateCompletionRatio(0, 0), Is.EqualTo(0f));
            Assert.That(FieldJournalPolicy.CalculateCompletionRatio(5, 4), Is.EqualTo(1f));
            Assert.That(FieldJournalPolicy.ComputeUnreadCount(3, 5), Is.EqualTo(0));
            Assert.That(FieldJournalPolicy.ComputeUnreadCount(4, 1), Is.EqualTo(3));

            Assert.That(FieldJournalPolicy.BuildArchiveSummary(0, 0, 0), Does.Contain("empty"));
            Assert.That(FieldJournalPolicy.BuildArchiveSummary(2, 6, 1), Is.EqualTo("2/6 entries catalogued · 1 unread."));
            Assert.That(FieldJournalPolicy.BuildArchiveSummary(6, 6, 0), Is.EqualTo("Ledger complete — 6/6 entries catalogued."));
        }

        [Test]
        public void FieldDiscoveryPolicy_EvaluateProgressTracksCompletionAndUnreadCounts()
        {
            string[] catalog = { "FSH-01", "FSH-02", "FSH-03", "FSH-04" };
            string[] discovered = { "FSH-01", "FSH-01", " FSH-02 ", "OTHER-99", "" };
            string[] read = { "FSH-01" };

            Assert.That(FieldDiscoveryPolicy.CountRegistered(discovered, catalog), Is.EqualTo(2));

            FieldDiscoveryProgress progress = FieldDiscoveryPolicy.EvaluateProgress(discovered, catalog, read);
            Assert.That(progress.DiscoveredCount, Is.EqualTo(2));
            Assert.That(progress.TotalCount, Is.EqualTo(4));
            Assert.That(progress.UnreadCount, Is.EqualTo(1));
            Assert.That(progress.CompletionPercent, Is.EqualTo(50));
            Assert.That(progress.IsComplete, Is.False);
            Assert.That(progress.FormatSummary(), Is.EqualTo("2/4 entries catalogued · 1 unread."));

            Assert.That(FieldDiscoveryPolicy.BuildUnreadHint(0), Is.EqualTo("All logged records reviewed."));
            Assert.That(FieldDiscoveryPolicy.BuildUnreadHint(1), Is.EqualTo("1 unread return in the ledger."));
            Assert.That(FieldDiscoveryPolicy.BuildUnreadHint(3), Is.EqualTo("3 unread returns in the ledger."));
        }

        [Test]
        public void RegionalHistoryAndPlotCatalog_LinksAllSixRegionsWithCanonDatesAndNoPlaceholders()
        {
            Assert.That(RegionalHistoryAndPlotCatalog.DrownedParishRelocationYear, Is.EqualTo(-40));
            Assert.That(RegionalHistoryAndPlotCatalog.LighthouseBellSilentYear, Is.EqualTo(-11));
            Assert.That(RegionalHistoryAndPlotCatalog.OrisonLossYear, Is.EqualTo(-8));
            Assert.That(RegionalHistoryAndPlotCatalog.OpeningYear, Is.EqualTo(0));

            Assert.That(RegionalHistoryAndPlotCatalog.FormatRelativeYear(-40), Is.EqualTo("Year -40"));
            Assert.That(RegionalHistoryAndPlotCatalog.FormatRelativeYear(-11), Is.EqualTo("Year -11"));
            Assert.That(RegionalHistoryAndPlotCatalog.FormatRelativeYear(-8), Is.EqualTo("Year -8"));
            Assert.That(RegionalHistoryAndPlotCatalog.FormatRelativeYear(0), Is.EqualTo("Year 0"));

            List<HistoricalTimelineEntry> ordered = RegionalHistoryAndPlotCatalog.GetOrderedTimeline();
            Assert.That(ordered, Has.Count.EqualTo(RegionalHistoryAndPlotCatalog.Timeline.Length));
            for (int i = 1; i < ordered.Count; i++)
            {
                Assert.That(ordered[i].RelativeYear, Is.GreaterThanOrEqualTo(ordered[i - 1].RelativeYear));
            }

            HashSet<string> regionSet = new HashSet<string>(CanonicalRegions, StringComparer.Ordinal);
            Assert.That(RegionalHistoryAndPlotCatalog.RegionOverviews, Has.Length.EqualTo(CanonicalRegions.Length));
            for (int i = 0; i < CanonicalRegions.Length; i++)
            {
                RegionOverview overview;
                Assert.That(RegionalHistoryAndPlotCatalog.GetRegionOverview(CanonicalRegions[i], out overview), Is.True);
                Assert.That(overview.DisplayName, Is.Not.Empty);
                Assert.That(overview.Summary, Is.Not.Empty);
                AssertNoPlaceholders(overview.Summary, overview.RegionId);
            }

            for (int i = 0; i < RegionalHistoryAndPlotCatalog.Timeline.Length; i++)
            {
                HistoricalTimelineEntry entry = RegionalHistoryAndPlotCatalog.Timeline[i];
                Assert.That(regionSet.Contains(entry.RegionId), Is.True, "Unknown timeline region: " + entry.RegionId);
                AssertNoPlaceholders(entry.Title, entry.EntryId);
                AssertNoPlaceholders(entry.Summary, entry.EntryId);
            }

            for (int i = 0; i < RegionalHistoryAndPlotCatalog.ActBeats.Length; i++)
            {
                PlotActBeat beat = RegionalHistoryAndPlotCatalog.ActBeats[i];
                Assert.That(regionSet.Contains(beat.RegionId), Is.True, "Unknown beat region: " + beat.RegionId);
                AssertNoPlaceholders(beat.Title, beat.BeatId);
                AssertNoPlaceholders(beat.Premise, beat.BeatId);
            }
        }

        [Test]
        public void GreyhavenQuestPolicy_ProvidesClearNextStepGuidanceForEveryStage()
        {
            Assert.That(GreyhavenQuestPolicy.GetStageTitle(GreyhavenQuestStage.NotStarted), Is.EqualTo("Unstarted"));
            Assert.That(GreyhavenQuestPolicy.GetStageTitle(GreyhavenQuestStage.Investigating), Is.EqualTo("Silent Waters"));
            Assert.That(GreyhavenQuestPolicy.GetStageTitle(GreyhavenQuestStage.ReadyToCompare), Is.EqualTo("Ready to Compare"));
            Assert.That(GreyhavenQuestPolicy.GetStageTitle(GreyhavenQuestStage.Recorded), Is.EqualTo("Accounts Recorded"));

            string notStarted = GreyhavenQuestPolicy.GetNextStepGuidance(GreyhavenQuestStage.NotStarted);
            Assert.That(notStarted, Does.Contain("Harbourmaster"));

            string[] logged = { "clue.bell_log" };
            List<GreyhavenClueObjectiveDefinition> remaining = GreyhavenQuestPolicy.GetRemainingClues(logged);
            Assert.That(remaining, Has.Count.EqualTo(3));

            string investigating = GreyhavenQuestPolicy.GetNextStepGuidance(GreyhavenQuestStage.Investigating, logged);
            Assert.That(investigating, Does.Contain("1/4 logged"));
            Assert.That(investigating, Does.Contain(remaining[0].Label));

            string ready = GreyhavenQuestPolicy.GetNextStepGuidance(GreyhavenQuestStage.ReadyToCompare);
            Assert.That(ready, Does.Contain("All four accounts are logged"));

            string recorded = GreyhavenQuestPolicy.GetNextStepGuidance(GreyhavenQuestStage.Recorded);
            Assert.That(recorded, Does.Contain("The Shallows"));
        }

        private static void AssertNoPlaceholders(string text, string context)
        {
            string lower = (text ?? string.Empty).ToLowerInvariant();
            for (int i = 0; i < PlaceholderTokens.Length; i++)
            {
                Assert.That(lower.Contains(PlaceholderTokens[i]), Is.False,
                    "Placeholder token '" + PlaceholderTokens[i] + "' found in " + context);
            }
        }
    }
}
