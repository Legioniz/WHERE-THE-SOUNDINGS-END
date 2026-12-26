using NUnit.Framework;
using WhereTheSoundingsEnd.Narrative;
using WhereTheSoundingsEnd.Persistence;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class GreyhavenQuestControllerTests
    {
        [Test]
        public void EvaluateStage_ProgressesFromNotStartedThroughRecorded()
        {
            Assert.That(GreyhavenQuestPolicy.EvaluateStage(false, 0, false), Is.EqualTo(GreyhavenQuestStage.NotStarted));
            Assert.That(GreyhavenQuestPolicy.EvaluateStage(true, 0, false), Is.EqualTo(GreyhavenQuestStage.Investigating));
            Assert.That(GreyhavenQuestPolicy.EvaluateStage(false, 2, false), Is.EqualTo(GreyhavenQuestStage.Investigating));
            Assert.That(GreyhavenQuestPolicy.EvaluateStage(true, 4, false), Is.EqualTo(GreyhavenQuestStage.ReadyToCompare));
            Assert.That(GreyhavenQuestPolicy.EvaluateStage(true, 4, true), Is.EqualTo(GreyhavenQuestStage.Recorded));
        }

        [Test]
        public void BuildSnapshot_ReadyToCompareWaitsForHarbourmasterComparison()
        {
            string[] allClues =
            {
                "clue.bell_log",
                "clue.cold_catch",
                "clue.hull_marks",
                "clue.net_return"
            };

            QuestProgressSaveData ready = GreyhavenQuestPolicy.BuildSnapshot(true, allClues, false);
            Assert.That(ready.stageId, Is.EqualTo("readytocompare"));
            Assert.That(ready.stateId, Is.EqualTo("active"));
            Assert.That(ready.objectives, Has.Count.EqualTo(4));
            for (int i = 0; i < ready.objectives.Count; i++)
                Assert.That(ready.objectives[i].completed, Is.True);
            Assert.That(
                QuestCatalogAndTrackerPolicy.FormatStatusBadge(QuestStatus.ReadyToCompare),
                Is.EqualTo("READY"));

            QuestProgressSaveData recorded = GreyhavenQuestPolicy.BuildSnapshot(true, allClues, true);
            Assert.That(recorded.stageId, Is.EqualTo("recorded"));
            Assert.That(recorded.stateId, Is.EqualTo("completed"));
        }

        [Test]
        public void BuildSnapshot_ProducesValidQuestDtoAcceptedBySaveValidation()
        {
            SaveGameData data = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            QuestProgressSaveData quest = GreyhavenQuestPolicy.BuildSnapshot(
                true,
                new[] { "clue.bell_log", "clue.hull_marks" },
                false);
            data.progress.quests.Add(quest);

            string error;
            bool ok = SaveGameDataMigration.TryPrepare(data, out error);

            Assert.That(ok, Is.True, error);
            Assert.That(quest.questId, Is.EqualTo(GreyhavenQuestPolicy.InvestigationQuestId));
            Assert.That(quest.stateId, Is.EqualTo("active"));
            Assert.That(quest.objectives, Has.Count.EqualTo(GreyhavenQuestPolicy.ClueObjectives.Length));
        }
    }
}
