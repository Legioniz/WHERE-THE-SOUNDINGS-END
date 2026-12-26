using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using WhereTheSoundingsEnd.Persistence;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Narrative
{
    /// <summary>
    /// Compact, toggleable Quest Log overlay [L] presenting all Main Story (Acts I-IV)
    /// and Harbour Side Quests with live progress sync against GreyhavenQuestController.
    /// Persists inside existing SaveGameData.progress.quests (schema v9 untouched).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class QuestLogOverlay : MonoBehaviour, ISaveParticipant
    {
        private bool isOpen;
        private QuestCategory activeTab = QuestCategory.Main;
        private Vector2 scrollPos;

        private readonly Dictionary<string, int> progressByQuestId =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        private GreyhavenQuestController greyhavenQuest;

        private GUIStyle headerStyle;
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle mutedStyle;
        private Texture2D whitePixel;

        public bool IsOpen => isOpen;
        public QuestCategory ActiveTab => activeTab;

        private void Awake()
        {
            greyhavenQuest = FindFirstObjectByType<GreyhavenQuestController>();
        }

        private void OnDestroy()
        {
            if (whitePixel != null)
            {
                Destroy(whitePixel);
                whitePixel = null;
            }
        }

        private GreyhavenQuestController ResolveGreyhavenQuest()
        {
            if (greyhavenQuest == null)
                greyhavenQuest = FindFirstObjectByType<GreyhavenQuestController>();
            return greyhavenQuest;
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.lKey.wasPressedThisFrame)
                isOpen = !isOpen;
        }

        public void Toggle()
        {
            isOpen = !isOpen;
        }

        public void SetProgress(string questId, int amount)
        {
            QuestDefinition def;
            if (!QuestCatalogAndTrackerPolicy.TryGetById(questId, out def)) return;
            progressByQuestId[def.QuestId] = Mathf.Clamp(amount, 0, def.TargetAmount);
        }

        public int GetProgress(string questId)
        {
            GreyhavenQuestController quest = ResolveGreyhavenQuest();
            if (string.Equals(questId, GreyhavenQuestPolicy.InvestigationQuestId, StringComparison.OrdinalIgnoreCase) &&
                quest != null)
            {
                return quest.ComparisonRecorded
                    ? GreyhavenQuestPolicy.ClueObjectives.Length
                    : quest.CompletedClueCount;
            }

            int value;
            return !string.IsNullOrEmpty(questId) && progressByQuestId.TryGetValue(questId, out value)
                ? value
                : 0;
        }

        public void AdvanceQuestProgress(string questId, int delta = 1)
        {
            if (delta <= 0) return;
            SetProgress(questId, GetProgress(questId) + delta);
        }

        public bool IsQuestCompleted(string questId)
        {
            if (string.Equals(
                    questId, GreyhavenQuestPolicy.InvestigationQuestId, StringComparison.OrdinalIgnoreCase))
            {
                GreyhavenQuestController quest = ResolveGreyhavenQuest();
                return quest != null && quest.ComparisonRecorded;
            }

            QuestDefinition def;
            if (!QuestCatalogAndTrackerPolicy.TryGetById(questId, out def)) return false;
            return GetProgress(questId) >= def.TargetAmount;
        }

        public void CaptureSaveData(SaveGameData data)
        {
            if (data == null || data.progress == null) return;
            if (data.progress.quests == null)
                data.progress.quests = new List<QuestProgressSaveData>();

            for (int i = 0; i < QuestCatalogAndTrackerPolicy.AllQuests.Length; i++)
            {
                QuestDefinition def = QuestCatalogAndTrackerPolicy.AllQuests[i];
                if (string.Equals(def.QuestId, GreyhavenQuestPolicy.InvestigationQuestId, StringComparison.OrdinalIgnoreCase))
                    continue; // Managed by GreyhavenQuestController.

                int current = GetProgress(def.QuestId);
                data.progress.quests.RemoveAll(q =>
                    q != null && string.Equals(q.questId, def.QuestId, StringComparison.OrdinalIgnoreCase));
                if (current > 0)
                {
                    data.progress.quests.Add(
                        QuestCatalogAndTrackerPolicy.BuildQuestSnapshot(def, current, current >= def.TargetAmount));
                }
            }
        }

        public void RestoreSaveData(SaveGameData data)
        {
            progressByQuestId.Clear();
            if (data == null || data.progress == null || data.progress.quests == null) return;

            for (int i = 0; i < data.progress.quests.Count; i++)
            {
                QuestProgressSaveData q = data.progress.quests[i];
                if (q == null || string.IsNullOrWhiteSpace(q.questId)) continue;
                if (string.Equals(q.questId, GreyhavenQuestPolicy.InvestigationQuestId, StringComparison.OrdinalIgnoreCase))
                    continue;

                QuestDefinition def;
                if (!QuestCatalogAndTrackerPolicy.TryGetById(q.questId, out def)) continue;

                int amount = 0;
                if (string.Equals(q.stateId, "completed", StringComparison.OrdinalIgnoreCase))
                {
                    amount = def.TargetAmount;
                }
                else if (q.objectives != null && q.objectives.Count > 0 && q.objectives[0] != null)
                {
                    amount = q.objectives[0].completed ? def.TargetAmount : q.objectives[0].currentAmount;
                }
                SetProgress(def.QuestId, amount);
            }
        }

        private void EnsureStyles()
        {
            if (whitePixel == null)
            {
                whitePixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                whitePixel.SetPixel(0, 0, Color.white);
                whitePixel.Apply();
            }

            if (headerStyle == null)
            {
                headerStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = GameColorSystem.UiArtifactAccent }
                };
                titleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = GameColorSystem.UiTextPrimary }
                };
                bodyStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    wordWrap = true,
                    normal = { textColor = GameColorSystem.UiTextPrimary }
                };
                mutedStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 10,
                    wordWrap = true,
                    normal = { textColor = GameColorSystem.UiTextMuted }
                };
            }
        }

        private void OnGUI()
        {
            if (!isOpen || Event.current == null) return;
            EnsureStyles();

            int mainDone = 0, mainTotal = 0, sideDone = 0, sideTotal = 0;
            for (int i = 0; i < QuestCatalogAndTrackerPolicy.AllQuests.Length; i++)
            {
                QuestDefinition def = QuestCatalogAndTrackerPolicy.AllQuests[i];
                if (def.Category == QuestCategory.Main)
                {
                    mainTotal++;
                    if (IsQuestCompleted(def.QuestId)) mainDone++;
                }
                else
                {
                    sideTotal++;
                    if (IsQuestCompleted(def.QuestId)) sideDone++;
                }
            }

            float w = Mathf.Min(460f, Screen.width - 36f);
            float h = Mathf.Min(500f, Screen.height - 64f);
            float x = Screen.width - w - 18f;
            float y = 78f;

            DrawSolid(new Rect(x, y, w, h), GameColorSystem.UiPanelBackground);
            DrawBorder(new Rect(x, y, w, h), GameColorSystem.UiPanelBorder, 1.5f);

            GUI.Label(new Rect(x + 14f, y + 10f, w - 100f, 22f), "QUEST LOG  [L]", headerStyle);
            GUI.Label(new Rect(x + 14f, y + 30f, w - 100f, 16f),
                QuestCatalogAndTrackerPolicy.BuildLogSummary(mainDone, mainTotal, sideDone, sideTotal), mutedStyle);

            if (GUI.Button(new Rect(x + w - 70f, y + 12f, 56f, 24f), "Close"))
                isOpen = false;

            if (GUI.Button(new Rect(x + 14f, y + 52f, (w - 36f) * 0.5f, 24f),
                activeTab == QuestCategory.Main ? "[ MAIN QUESTS ]" : "MAIN QUESTS"))
            {
                activeTab = QuestCategory.Main;
                scrollPos = Vector2.zero;
            }
            if (GUI.Button(new Rect(x + 22f + (w - 36f) * 0.5f, y + 52f, (w - 36f) * 0.5f, 24f),
                activeTab == QuestCategory.Side ? "[ SIDE QUESTS ]" : "SIDE QUESTS"))
            {
                activeTab = QuestCategory.Side;
                scrollPos = Vector2.zero;
            }

            List<QuestDefinition> quests = QuestCatalogAndTrackerPolicy.GetByCategory(activeTab);
            float listTop = y + 86f;
            float listHeight = h - 100f;
            float cardH = 98f;
            Rect viewRect = new Rect(0f, 0f, w - 42f, quests.Count * (cardH + 8f));

            scrollPos = GUI.BeginScrollView(new Rect(x + 12f, listTop, w - 24f, listHeight), scrollPos, viewRect);
            for (int i = 0; i < quests.Count; i++)
            {
                QuestDefinition def = quests[i];
                int cur = GetProgress(def.QuestId);
                bool prereqMet = string.IsNullOrEmpty(def.PrerequisiteQuestId) || IsQuestCompleted(def.PrerequisiteQuestId);
                QuestStatus status = QuestCatalogAndTrackerPolicy.EvaluateStatus(def, cur, prereqMet, cur > 0 || prereqMet);
                bool isGreyhavenInvestigation = string.Equals(
                    def.QuestId, GreyhavenQuestPolicy.InvestigationQuestId, StringComparison.OrdinalIgnoreCase);
                if (isGreyhavenInvestigation && greyhavenQuest != null &&
                    greyhavenQuest.CurrentStage == GreyhavenQuestStage.ReadyToCompare)
                    status = QuestStatus.ReadyToCompare;

                float ratio = QuestCatalogAndTrackerPolicy.CalculateProgressRatio(cur, def.TargetAmount);
                float cy = i * (cardH + 8f);
                Rect card = new Rect(0f, cy, viewRect.width, cardH);

                DrawSolid(card, new Color(0.06f, 0.10f, 0.12f, 0.90f));
                DrawBorder(card, status == QuestStatus.Completed ? GameColorSystem.UiPositive : GameColorSystem.UiPanelBorder, 1f);

                string badge = QuestCatalogAndTrackerPolicy.FormatStatusBadge(status);
                GUI.Label(new Rect(10f, cy + 6f, card.width - 96f, 18f),
                    "ACT " + def.ActNumber + "  ·  " + def.Title, titleStyle);
                GUI.Label(new Rect(card.width - 80f, cy + 6f, 70f, 18f),
                    badge + "  " + cur + "/" + def.TargetAmount, mutedStyle);

                GUI.Label(new Rect(10f, cy + 24f, card.width - 20f, 15f),
                    def.GiverName + "  ·  " + FieldJournalPolicy.GetRegionDisplayName(def.RegionId) +
                    "  ·  " + QuestCatalogAndTrackerPolicy.FormatRewardUsd(def.RewardCents), mutedStyle);

                string objectiveLabel = def.ObjectiveLabel;
                if (isGreyhavenInvestigation && greyhavenQuest != null)
                {
                    if (greyhavenQuest.CurrentStage == GreyhavenQuestStage.ReadyToCompare)
                        objectiveLabel = "All four accounts are logged. Return to the Harbourmaster's desk to compare them.";
                    else if (greyhavenQuest.CurrentStage == GreyhavenQuestStage.Recorded)
                        objectiveLabel = "Accounts compared and recorded. Prepare to chart the waters beyond the breakwater.";
                }
                GUI.Label(new Rect(10f, cy + 42f, card.width - 20f, 34f), objectiveLabel, bodyStyle);

                Rect barBg = new Rect(10f, cy + 82f, card.width - 20f, 6f);
                DrawSolid(barBg, new Color(0.14f, 0.20f, 0.22f, 0.95f));
                if (ratio > 0f)
                {
                    DrawSolid(new Rect(barBg.x, barBg.y, barBg.width * ratio, barBg.height),
                        status == QuestStatus.Completed ? GameColorSystem.UiPositive : GameColorSystem.UiSonarReturn);
                }
            }
            GUI.EndScrollView();
        }

        private void DrawSolid(Rect rect, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, whitePixel);
            GUI.color = prev;
        }

        private void DrawBorder(Rect rect, Color color, float thickness)
        {
            DrawSolid(new Rect(rect.x, rect.y, rect.width, thickness), color);
            DrawSolid(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            DrawSolid(new Rect(rect.x, rect.y, thickness, rect.height), color);
            DrawSolid(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }
    }
}
