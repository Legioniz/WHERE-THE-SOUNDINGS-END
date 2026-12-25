using System;
using System.Collections.Generic;
using NUnit.Framework;
using WhereTheSoundingsEnd.Narrative;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class RegionalHistoryAndPlotTests
    {
        [Test]
        public void Timeline_PreservesCanonicalRelativeIntervalsAndUniqueIds()
        {
            Assert.That(
                RegionalHistoryAndPlotCatalog.OrisonLossYear - RegionalHistoryAndPlotCatalog.LighthouseBellSilentYear,
                Is.EqualTo(3));

            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < RegionalHistoryAndPlotCatalog.Timeline.Length; i++)
            {
                HistoricalTimelineEntry entry = RegionalHistoryAndPlotCatalog.Timeline[i];
                Assert.That(ids.Add(entry.EntryId), Is.True, "Duplicate timeline ID: " + entry.EntryId);
                Assert.That(entry.RelativeYear, Is.LessThanOrEqualTo(RegionalHistoryAndPlotCatalog.OpeningYear));
            }
        }

        [Test]
        public void ActBeats_CoverAllFourActsWithUniqueIds()
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < RegionalHistoryAndPlotCatalog.ActBeats.Length; i++)
            {
                Assert.That(ids.Add(RegionalHistoryAndPlotCatalog.ActBeats[i].BeatId), Is.True);
            }

            Assert.That(RegionalHistoryAndPlotCatalog.GetBeatsForAct(1), Is.Not.Empty);
            Assert.That(RegionalHistoryAndPlotCatalog.GetBeatsForAct(2), Is.Not.Empty);
            Assert.That(RegionalHistoryAndPlotCatalog.GetBeatsForAct(3), Is.Not.Empty);
            Assert.That(RegionalHistoryAndPlotCatalog.GetBeatsForAct(4), Is.Not.Empty);
        }
    }
}
