using System;
using System.Collections.Generic;
using UnityEngine;
using Yarn.Unity;
using WhereTheSoundingsEnd.Persistence;

namespace WhereTheSoundingsEnd.Narrative
{
    /// <summary>
    /// Tracks and persists Greyhaven's Act I investigation quest using existing Yarn clue flags
    /// and SaveGameData.progress.quests. Does not invent a separate quest save file or schema.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GreyhavenQuestController : MonoBehaviour, ISaveParticipant, ISaveDataValidator
    {
        [SerializeField] private DialogueRunner dialogueRunner;

        private readonly HashSet<string> completedClueIds = new HashSet<string>(StringComparer.Ordinal);
        private bool soundingJobAccepted;
        private bool comparisonRecorded;

        public GreyhavenQuestStage CurrentStage
        {
            get
            {
                SyncFromDialogueVariables();
                return GreyhavenQuestPolicy.EvaluateStage(
                    soundingJobAccepted, completedClueIds.Count, comparisonRecorded);
            }
        }

        public int CompletedClueCount
        {
            get
            {
                SyncFromDialogueVariables();
                return completedClueIds.Count;
            }
        }

        public bool SoundingJobAccepted
        {
            get
            {
                SyncFromDialogueVariables();
                return soundingJobAccepted;
            }
        }

        public bool ComparisonRecorded
        {
            get
            {
                SyncFromDialogueVariables();
                return comparisonRecorded;
            }
        }

        public void Configure(DialogueRunner runner)
        {
            dialogueRunner = runner;
        }

        public void SyncFromDialogueVariables()
        {
            if (dialogueRunner == null || dialogueRunner.VariableStorage == null) return;

            bool jobValue;
            if (dialogueRunner.VariableStorage.TryGetValue(GreyhavenQuestPolicy.SoundingJobFlag, out jobValue) && jobValue)
                soundingJobAccepted = true;

            for (int i = 0; i < GreyhavenQuestPolicy.ClueObjectives.Length; i++)
            {
                GreyhavenClueObjectiveDefinition objective = GreyhavenQuestPolicy.ClueObjectives[i];
                bool flagValue;
                if (dialogueRunner.VariableStorage.TryGetValue(objective.YarnFlagName, out flagValue) && flagValue)
                    completedClueIds.Add(objective.ObjectiveId);
            }

            bool comparisonValue;
            if (dialogueRunner.VariableStorage.TryGetValue("$gh_comparison_recorded", out comparisonValue) &&
                comparisonValue)
                MarkComparisonRecorded();
        }

        public bool RecordClue(string objectiveId)
        {
            if (!GreyhavenQuestPolicy.IsValidObjectiveId(objectiveId)) return false;
            return completedClueIds.Add(objectiveId);
        }

        public void MarkSoundingJobAccepted()
        {
            soundingJobAccepted = true;
        }

        public bool MarkComparisonRecorded()
        {
            if (completedClueIds.Count < GreyhavenQuestPolicy.ClueObjectives.Length)
                return false;
            comparisonRecorded = true;
            return true;
        }

        public void CaptureSaveData(SaveGameData data)
        {
            if (data == null || data.progress == null)
                throw new ArgumentNullException(nameof(data), "Save data must contain progress state.");

            SyncFromDialogueVariables();
            if (data.progress.quests == null)
                data.progress.quests = new List<QuestProgressSaveData>();

            data.progress.quests.RemoveAll(q =>
                q != null && string.Equals(q.questId, GreyhavenQuestPolicy.InvestigationQuestId, StringComparison.Ordinal));
            data.progress.quests.Add(
                GreyhavenQuestPolicy.BuildSnapshot(soundingJobAccepted, completedClueIds, comparisonRecorded));
        }

        public bool TryValidateSaveData(SaveGameData data, out string error)
        {
            error = null;
            if (data == null || data.progress == null || data.progress.quests == null)
            {
                error = "The save contains invalid quest progress state.";
                return false;
            }

            for (int i = 0; i < data.progress.quests.Count; i++)
            {
                QuestProgressSaveData quest = data.progress.quests[i];
                if (quest == null || !string.Equals(quest.questId, GreyhavenQuestPolicy.InvestigationQuestId, StringComparison.Ordinal))
                    continue;

                if (quest.objectives == null)
                {
                    error = "Greyhaven investigation quest is missing its objectives list.";
                    return false;
                }

                for (int j = 0; j < quest.objectives.Count; j++)
                {
                    ObjectiveProgressSaveData obj = quest.objectives[j];
                    if (obj == null || !GreyhavenQuestPolicy.IsValidObjectiveId(obj.objectiveId))
                    {
                        error = "Greyhaven investigation quest contains an unknown objective ID.";
                        return false;
                    }
                }
            }

            return true;
        }

        public void RestoreSaveData(SaveGameData data)
        {
            if (data == null || data.progress == null || data.progress.quests == null) return;

            string error;
            if (!TryValidateSaveData(data, out error))
                throw new InvalidOperationException(error);

            completedClueIds.Clear();
            soundingJobAccepted = false;
            comparisonRecorded = false;

            for (int i = 0; i < data.progress.quests.Count; i++)
            {
                QuestProgressSaveData quest = data.progress.quests[i];
                if (quest == null || !string.Equals(quest.questId, GreyhavenQuestPolicy.InvestigationQuestId, StringComparison.Ordinal))
                    continue;

                comparisonRecorded = string.Equals(quest.stateId, "completed", StringComparison.OrdinalIgnoreCase);
                soundingJobAccepted = !string.Equals(quest.stateId, "inactive", StringComparison.OrdinalIgnoreCase);

                for (int j = 0; j < quest.objectives.Count; j++)
                {
                    ObjectiveProgressSaveData obj = quest.objectives[j];
                    if (obj != null && obj.completed)
                        completedClueIds.Add(obj.objectiveId);
                }
                break;
            }
        }
    }
}
