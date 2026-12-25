using System;
using System.Collections.Generic;
using WhereTheSoundingsEnd.Persistence;

namespace WhereTheSoundingsEnd.Narrative
{
    public enum GreyhavenQuestStage
    {
        NotStarted,
        Investigating,
        ReadyToCompare,
        Recorded
    }

    public readonly struct GreyhavenClueObjectiveDefinition
    {
        public readonly string ObjectiveId;
        public readonly string YarnFlagName;
        public readonly string Label;

        public GreyhavenClueObjectiveDefinition(string objectiveId, string yarnFlagName, string label)
        {
            ObjectiveId = objectiveId;
            YarnFlagName = yarnFlagName;
            Label = label;
        }
    }

    /// <summary>
    /// Pure deterministic rules for Act I's Greyhaven investigation chain (VS-06).
    /// Binds directly to the four existing Yarn clue flags in Greyhaven_Harbourmaster.yarn
    /// and the existing QuestProgressSaveData DTO with no schema version change.
    /// </summary>
    public static class GreyhavenQuestPolicy
    {
        public const string InvestigationQuestId = "greyhaven.act1.silent_waters";
        public const string SoundingJobFlag = "$gh_accepted_sounding_job";

        public static readonly GreyhavenClueObjectiveDefinition[] ClueObjectives =
        {
            new GreyhavenClueObjectiveDefinition("clue.bell_log", "$gh_clue_bell_log", "Harbourmaster's silent-bell log"),
            new GreyhavenClueObjectiveDefinition("clue.cold_catch", "$gh_clue_cold_catch", "Mara's cold-centred catches"),
            new GreyhavenClueObjectiveDefinition("clue.hull_marks", "$gh_clue_hull_marks", "Tomas's unexplained hull scoring"),
            new GreyhavenClueObjectiveDefinition("clue.net_return", "$gh_clue_net_return", "Inez's empty, untorn net")
        };

        public static GreyhavenQuestStage EvaluateStage(
            bool soundingJobAccepted,
            int completedClueCount,
            bool comparisonRecorded)
        {
            if (comparisonRecorded) return GreyhavenQuestStage.Recorded;
            if (completedClueCount >= ClueObjectives.Length) return GreyhavenQuestStage.ReadyToCompare;
            if (soundingJobAccepted || completedClueCount > 0) return GreyhavenQuestStage.Investigating;
            return GreyhavenQuestStage.NotStarted;
        }

        public static QuestProgressSaveData BuildSnapshot(
            bool soundingJobAccepted,
            IReadOnlyCollection<string> completedObjectiveIds,
            bool comparisonRecorded)
        {
            HashSet<string> completedSet = new HashSet<string>(StringComparer.Ordinal);
            if (completedObjectiveIds != null)
            {
                foreach (string id in completedObjectiveIds)
                {
                    if (!string.IsNullOrWhiteSpace(id))
                        completedSet.Add(id.Trim());
                }
            }

            List<ObjectiveProgressSaveData> objectives = new List<ObjectiveProgressSaveData>(ClueObjectives.Length);
            int completedCount = 0;
            for (int i = 0; i < ClueObjectives.Length; i++)
            {
                bool done = completedSet.Contains(ClueObjectives[i].ObjectiveId);
                if (done) completedCount++;
                objectives.Add(new ObjectiveProgressSaveData
                {
                    objectiveId = ClueObjectives[i].ObjectiveId,
                    currentAmount = done ? 1 : 0,
                    completed = done
                });
            }

            GreyhavenQuestStage stage = EvaluateStage(soundingJobAccepted, completedCount, comparisonRecorded);
            return new QuestProgressSaveData
            {
                questId = InvestigationQuestId,
                stateId = stage == GreyhavenQuestStage.Recorded ? "completed" :
                          stage == GreyhavenQuestStage.NotStarted ? "inactive" : "active",
                stageId = stage.ToString().ToLowerInvariant(),
                objectives = objectives
            };
        }

        public static bool IsValidObjectiveId(string objectiveId)
        {
            if (string.IsNullOrWhiteSpace(objectiveId)) return false;
            for (int i = 0; i < ClueObjectives.Length; i++)
            {
                if (string.Equals(ClueObjectives[i].ObjectiveId, objectiveId, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }
    }
}
