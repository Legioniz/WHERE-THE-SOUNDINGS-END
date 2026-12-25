using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Persistence
{
    /// <summary>
    /// Scene-level entry point for manual saves and the dedicated autosave.
    /// Gameplay components implement ISaveParticipant to contribute their state.
    /// </summary>
    public sealed class SaveGameCoordinator : MonoBehaviour
    {
        private SaveFileService _saveFiles;
        private static SaveGameData _pendingCrossSceneSnapshot;

        private SaveFileService SaveFiles
        {
            get
            {
                if (_saveFiles == null) _saveFiles = new SaveFileService();
                return _saveFiles;
            }
        }

        private void Start()
        {
            if (_pendingCrossSceneSnapshot == null) return;
            string activeScene = SceneManager.GetActiveScene().name;
            if (!string.Equals(_pendingCrossSceneSnapshot.sceneId, activeScene, StringComparison.Ordinal))
                return;

            SaveGameData pending = _pendingCrossSceneSnapshot;
            _pendingCrossSceneSnapshot = null;
            RestoreSnapshot(pending);
        }

        public SaveOperationResult LoadSlotWithSceneTransition(int slotNumber)
        {
            SaveGameData data;
            SaveOperationResult result = SaveFiles.TryLoad(slotNumber, out data);
            if (!result.Success) return result;

            string activeScene = SceneManager.GetActiveScene().name;
            if (!string.IsNullOrWhiteSpace(data.sceneId) &&
                !string.Equals(data.sceneId, activeScene, StringComparison.Ordinal))
            {
                if (!Application.CanStreamedLevelBeLoaded(data.sceneId))
                {
                    return SaveOperationResult.Failed(
                        "Cannot load save: scene '" + data.sceneId + "' is not available in Build Settings.");
                }

                _pendingCrossSceneSnapshot = data;
                SceneManager.LoadSceneAsync(data.sceneId, LoadSceneMode.Single);
                return SaveOperationResult.Succeeded("Loading scene '" + data.sceneId + "' to restore save.");
            }

            return RestoreSnapshot(data);
        }

        public SaveOperationResult SaveSlot(int slotNumber)
        {
            SaveGameData data;
            SaveOperationResult failure;
            if (!TryCaptureSnapshot(slotNumber, "manual", string.Empty, out data, out failure))
                return failure;
            return SaveFiles.Save(slotNumber, data);
        }

        public SaveOperationResult SaveAutosave(string reason)
        {
            SaveGameData data;
            SaveOperationResult failure;
            if (!TryCaptureSnapshot(0, "autosave", reason, out data, out failure))
                return failure;
            return SaveFiles.SaveAutosave(data);
        }

        public SaveOperationResult LoadSlot(int slotNumber)
        {
            SaveGameData data;
            SaveOperationResult result = SaveFiles.TryLoad(slotNumber, out data);
            return result.Success ? RestoreSnapshot(data) : result;
        }

        public SaveOperationResult LoadAutosave()
        {
            SaveGameData data;
            SaveOperationResult result = SaveFiles.TryLoadAutosave(out data);
            return result.Success ? RestoreSnapshot(data) : result;
        }

        public List<SaveSlotInfo> GetSlots() { return SaveFiles.GetSlotInfos(); }
        public SaveOperationResult DeleteSlot(int slotNumber) { return SaveFiles.Delete(slotNumber); }
        public SaveOperationResult DeleteAutosave() { return SaveFiles.DeleteAutosave(); }

        private bool TryCaptureSnapshot(
            int slotNumber,
            string saveKind,
            string reason,
            out SaveGameData data,
            out SaveOperationResult failure)
        {
            data = SaveGameData.CreateNew(slotNumber, SceneManager.GetActiveScene().name);
            data.saveKind = saveKind;
            data.saveReason = reason ?? string.Empty;

            List<ISaveParticipant> participants = FindSaveParticipants();
            for (int index = 0; index < participants.Count; index++)
            {
                try
                {
                    participants[index].CaptureSaveData(data);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    data = null;
                    failure = SaveOperationResult.Failed(
                        "Saving was cancelled because a gameplay component could not provide its state: " +
                        exception.Message);
                    return false;
                }
            }

            failure = SaveOperationResult.Succeeded("Snapshot captured.");
            return true;
        }

        private SaveOperationResult RestoreSnapshot(SaveGameData data)
        {
            SeaStateDirector seaState = FindFirstObjectByType<SeaStateDirector>();
            if (seaState != null && seaState.IsGameplayActionBusy)
            {
                return SaveOperationResult.Failed(
                    "Finish the active dialogue, harvest or sounding action before loading a save.");
            }

            string activeScene = SceneManager.GetActiveScene().name;
            if (!string.IsNullOrWhiteSpace(data.sceneId) &&
                !string.Equals(data.sceneId, activeScene, StringComparison.Ordinal))
            {
                return SaveOperationResult.Failed(
                    "This save belongs to scene '" + data.sceneId +
                    "'. Load that scene before restoring this save.");
            }

            List<ISaveParticipant> participants = FindSaveParticipants();
            string error;
            if (!SaveRestoreTransaction.TryApply(data, participants, out error))
            {
                Debug.LogError("Save restore transaction failed: " + error, this);
                return SaveOperationResult.Failed(error);
            }

            return SaveOperationResult.Succeeded("Save data restored atomically.");
        }

        private static List<ISaveParticipant> FindSaveParticipants()
        {
            MonoBehaviour[] behaviours = FindObjectsByType<MonoBehaviour>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            List<MonoBehaviour> participantBehaviours = new List<MonoBehaviour>();
            for (int index = 0; index < behaviours.Length; index++)
            {
                if (behaviours[index] is ISaveParticipant)
                    participantBehaviours.Add(behaviours[index]);
            }

            // Deterministic ordering prevents intermittent cross-participant capture/restore issues.
            participantBehaviours.Sort((a, b) =>
            {
                int typeCompare = string.CompareOrdinal(a.GetType().FullName, b.GetType().FullName);
                if (typeCompare != 0) return typeCompare;
                int nameCompare = string.CompareOrdinal(a.name, b.name);
                if (nameCompare != 0) return nameCompare;
                return a.GetInstanceID().CompareTo(b.GetInstanceID());
            });

            List<ISaveParticipant> participants = new List<ISaveParticipant>(participantBehaviours.Count);
            for (int index = 0; index < participantBehaviours.Count; index++)
            {
                participants.Add((ISaveParticipant)participantBehaviours[index]);
            }

            return participants;
        }
    }

    public interface ISaveParticipant
    {
        void CaptureSaveData(SaveGameData data);
        void RestoreSaveData(SaveGameData data);
    }

    /// <summary>Optional runtime-aware validation performed before any save participant mutates state.</summary>
    public interface ISaveDataValidator
    {
        bool TryValidateSaveData(SaveGameData data, out string error);
    }
}