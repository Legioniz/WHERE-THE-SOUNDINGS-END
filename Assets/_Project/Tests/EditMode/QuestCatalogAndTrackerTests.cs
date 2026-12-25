using System.Collections.Generic;
using NUnit.Framework;
using WhereTheSoundingsEnd.Narrative;
using WhereTheSoundingsEnd.Persistence;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class QuestCatalogAndTrackerTests
    {
        [Test]
        public void AllQuests_HaveUniqueIdsAndValidMetadata()
        {
            HashSet<string> ids = new HashSet<string>();
            for (int i = 0; i < QuestCatalogAndTrackerPolicy.AllQuests.Length; i++)
            {
                QuestDefinition q = QuestCatalogAndTrackerPolicy.AllQuests[i];
                Assert.That(q.QuestId, Is.Not.Null.And.Not.Empty);
                Assert.That(ids.Add(q.QuestId), Is.True, "Duplicate quest ID: " + q.QuestId);
                Assert.That(q.Title, Is.Not.Null.And.Not.Empty);
                Assert.That(q.ObjectiveLabel, Is.Not.Null.And.Not.Empty);
                Assert.That(q.TargetAmount, Is.GreaterThanOrEqualTo(1));
                Assert.That(q.RewardCents, Is.GreaterThanOrEqualTo(0L));
            }
        }

        [Test]
        public void MainAndSideCategories_HaveExpectedCountsAndActIAnchor()
        {
            List<QuestDefinition> mainQuests = QuestCatalogAndTrackerPolicy.GetByCategory(QuestCategory.Main);
            List<QuestDefinition> sideQuests = QuestCatalogAndTrackerPolicy.GetByCategory(QuestCategory.Side);

            Assert.That(mainQuests.Count, Is.EqualTo(4));
            Assert.That(sideQuests.Count, Is.EqualTo(8));
            Assert.That(mainQuests[0].QuestId, Is.EqualTo(GreyhavenQuestPolicy.InvestigationQuestId));
        }

        [Test]
        public void EvaluateStatus_RespectsPrerequisitesAndCompletion()
        {
            QuestDefinition act2;
            Assert.That(QuestCatalogAndTrackerPolicy.TryGetById("main.act2.living_shelf", out act2), Is.True);

            Assert.That(QuestCatalogAndTrackerPolicy.EvaluateStatus(act2, 0, false), Is.EqualTo(QuestStatus.Locked));
            Assert.That(QuestCatalogAndTrackerPolicy.EvaluateStatus(act2, 0, true, false), Is.EqualTo(QuestStatus.Available));
            Assert.That(QuestCatalogAndTrackerPolicy.EvaluateStatus(act2, 1, true, true), Is.EqualTo(QuestStatus.Active));
            Assert.That(QuestCatalogAndTrackerPolicy.EvaluateStatus(act2, 3, true, true), Is.EqualTo(QuestStatus.Completed));
        }

        [Test]
        public void BuildQuestSnapshot_ClampsAndFormatsRewardCleanly()
        {
            QuestDefinition def;
            Assert.That(QuestCatalogAndTrackerPolicy.TryGetById("side.tomas.clear_harbour_junk", out def), Is.True);

            QuestProgressSaveData active = QuestCatalogAndTrackerPolicy.BuildQuestSnapshot(def, 2, false);
            Assert.That(active.stateId, Is.EqualTo("active"));
            Assert.That(active.objectives[0].currentAmount, Is.EqualTo(2));
            Assert.That(active.objectives[0].completed, Is.False);

            QuestProgressSaveData done = QuestCatalogAndTrackerPolicy.BuildQuestSnapshot(def, 99, false);
            Assert.That(done.stateId, Is.EqualTo("completed"));
            Assert.That(done.objectives[0].currentAmount, Is.EqualTo(def.TargetAmount));
            Assert.That(done.objectives[0].completed, Is.True);

            Assert.That(QuestCatalogAndTrackerPolicy.FormatRewardUsd(7000), Is.EqualTo("$70.00"));
            Assert.That(QuestCatalogAndTrackerPolicy.BuildLogSummary(1, 4, 2, 8), Is.EqualTo("MAIN 1/4  ·  SIDE 2/8"));
        }
    }
}
