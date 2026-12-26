using System;
using System.Collections.Generic;
using WhereTheSoundingsEnd.Persistence;

namespace WhereTheSoundingsEnd.Narrative
{
    public enum QuestCategory
    {
        Main,
        Side
    }

    public enum QuestStatus
    {
        Locked,
        Available,
        Active,
        ReadyToCompare,
        Completed
    }

    public readonly struct QuestDefinition
    {
        public readonly string QuestId;
        public readonly string Title;
        public readonly QuestCategory Category;
        public readonly int ActNumber;
        public readonly string RegionId;
        public readonly string GiverName;
        public readonly string ObjectiveLabel;
        public readonly int TargetAmount;
        public readonly long RewardCents;
        public readonly string PrerequisiteQuestId;
        public readonly string Summary;

        public QuestDefinition(
            string questId,
            string title,
            QuestCategory category,
            int actNumber,
            string regionId,
            string giverName,
            string objectiveLabel,
            int targetAmount,
            long rewardCents,
            string prerequisiteQuestId,
            string summary)
        {
            QuestId = questId ?? string.Empty;
            Title = title ?? string.Empty;
            Category = category;
            ActNumber = actNumber < 1 ? 1 : actNumber;
            RegionId = regionId ?? "greyhaven";
            GiverName = giverName ?? string.Empty;
            ObjectiveLabel = objectiveLabel ?? string.Empty;
            TargetAmount = targetAmount < 1 ? 1 : targetAmount;
            RewardCents = rewardCents < 0 ? 0 : rewardCents;
            PrerequisiteQuestId = prerequisiteQuestId ?? string.Empty;
            Summary = summary ?? string.Empty;
        }
    }

    /// <summary>
    /// Canonical catalog and pure progression helpers for all Main Story quests (Acts I-IV)
    /// and Harbour Side Quests. Serializes directly into the existing SaveGameData.progress.quests
    /// DTO (schema v9 untouched).
    /// </summary>
    public static class QuestCatalogAndTrackerPolicy
    {
        public static readonly QuestDefinition[] AllQuests =
        {
            // === MAIN STORY QUESTS (Acts I - IV) ===
            new QuestDefinition(
                GreyhavenQuestPolicy.InvestigationQuestId,
                "Silent Waters",
                QuestCategory.Main,
                1,
                "greyhaven",
                "Harbourmaster",
                "Compare the four Greyhaven accounts",
                4,
                12000,
                "",
                "Recover the silent buoy from the western mudflat and cross-check the Harbourmaster's log, Mara's cold catches, Tomas's hull marks, and Inez's untorn net."),
            new QuestDefinition(
                "main.act2.living_shelf",
                "Baseline Beyond the Breakwater",
                QuestCategory.Main,
                2,
                "the_shallows",
                "Harbourmaster",
                "Log verified soundings in The Shallows & Blackrock Reach",
                3,
                24000,
                GreyhavenQuestPolicy.InvestigationQuestId,
                "Contrast obsolete reef charts against living depths in the Glass Channel, then separate canyon echo from true anomaly near Blackrock Reach."),
            new QuestDefinition(
                "main.act3.drowned_parish",
                "The Other Bell Mount",
                QuestCategory.Main,
                3,
                "the_drowned_parish",
                "Lighthouse Keeper",
                "Recover parish relocation plates & bell-mount records",
                3,
                38000,
                "main.act2.living_shelf",
                "Piecing together Year -40 relocation records reveals a submerged lower district whose empty bell mount is separate from Greyhaven's headland bell."),
            new QuestDefinition(
                "main.act4.last_sounding",
                "Where the Soundings End",
                QuestCategory.Main,
                4,
                "the_hollow_trench",
                "Harbourmaster",
                "Record repeatable returns along the Orison's last route",
                2,
                60000,
                "main.act3.drowned_parish",
                "Follow the Year -8 survey margin into The Hollow Trench and enter the final confirmed return into the campaign register."),

            // === SIDE QUESTS (8 Harbour & Sea Contracts) ===
            new QuestDefinition(
                "side.mara.fresh_haul",
                "Cold-Water Quota",
                QuestCategory.Side,
                1,
                "greyhaven",
                "Mara",
                "Land legal coastal catches for the morning scale",
                5,
                8500,
                "",
                "Mara needs steady inshore fish to keep the Greyhaven quay open after the bad week."),
            new QuestDefinition(
                "side.tomas.clear_harbour_junk",
                "Snag & Scrap",
                QuestCategory.Side,
                1,
                "greyhaven",
                "Tomas",
                "Haul rusted junk or debris out of the inner channel",
                4,
                7000,
                "",
                "Old tins, split crates, and tangled chain links are chewing props near the timber piers. Bring them to Tomas for scrap value."),
            new QuestDefinition(
                "side.inez.bait_and_net",
                "Mending Before Dusk",
                QuestCategory.Side,
                1,
                "the_shallows",
                "Inez",
                "Gather kelp fronds or coastal catch to test upgraded bait",
                3,
                9500,
                "",
                "Inez wants fresh nearshore stock to benchmark cut herring and crushed shellfish bait lines."),
            new QuestDefinition(
                "side.keeper.fog_lens",
                "Oil for the Headland",
                QuestCategory.Side,
                1,
                "greyhaven",
                "Lighthouse Keeper",
                "Complete a night crossing while holding vessel readiness",
                1,
                11000,
                "",
                "Keep the west-headland watch steady by checking fuel and hull wear before departing after dusk."),
            new QuestDefinition(
                "side.tomas.deep_salvage",
                "Outer-Channel Iron",
                QuestCategory.Side,
                2,
                "blackrock_reach",
                "Tomas",
                "Recover salvage or scrap metal from exposed basalt water",
                2,
                16500,
                "side.tomas.clear_harbour_junk",
                "Older iron plates wash along the backwash cut beneath Split Face. Tomas will reinforce your hull plating in return."),
            new QuestDefinition(
                "side.doctor.cold_specimen",
                "Pale Eyes on the Deck",
                QuestCategory.Side,
                2,
                "the_outer_shoals",
                "Village Doctor",
                "Secure an aberrant specimen for careful examination",
                1,
                19000,
                "side.mara.fresh_haul",
                "The doctor refuses to call the pale-eyed fish a sickness without seeing one sealed and recorded in your Field Journal."),
            new QuestDefinition(
                "side.elder.old_markers",
                "Pre-Orison Plates",
                QuestCategory.Side,
                2,
                "the_outer_shoals",
                "Elder Fisherman",
                "Record sightings beyond the Long Ridge marker line",
                2,
                17500,
                "",
                "Before the Orison vanished in Year -8, crews kept painted date plates along the northern ridge. Verify what remains."),
            new QuestDefinition(
                "side.mara.deep_catch_ledger",
                "Weights from the Drop-Off",
                QuestCategory.Side,
                3,
                "the_hollow_trench",
                "Mara",
                "Log heavy deep-water species from below the shelf edge",
                3,
                28000,
                "side.inez.bait_and_net",
                "Prove the deeper ledger can pay for diesel and winch upkeep with verified shelf and drop-off landings.")
        };

        public static List<QuestDefinition> GetByCategory(QuestCategory category)
        {
            List<QuestDefinition> result = new List<QuestDefinition>();
            for (int i = 0; i < AllQuests.Length; i++)
            {
                if (AllQuests[i].Category == category)
                    result.Add(AllQuests[i]);
            }
            return result;
        }

        public static bool TryGetById(string questId, out QuestDefinition definition)
        {
            definition = default(QuestDefinition);
            if (string.IsNullOrWhiteSpace(questId)) return false;

            string trimmed = questId.Trim();
            for (int i = 0; i < AllQuests.Length; i++)
            {
                if (string.Equals(AllQuests[i].QuestId, trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    definition = AllQuests[i];
                    return true;
                }
            }
            return false;
        }

        public static QuestStatus EvaluateStatus(
            QuestDefinition definition,
            int currentAmount,
            bool isPrerequisiteCompleted,
            bool isAccepted = true)
        {
            if (currentAmount >= definition.TargetAmount)
                return QuestStatus.Completed;
            if (!string.IsNullOrEmpty(definition.PrerequisiteQuestId) && !isPrerequisiteCompleted)
                return QuestStatus.Locked;
            if (!isAccepted && currentAmount <= 0)
                return QuestStatus.Available;
            return QuestStatus.Active;
        }

        public static float CalculateProgressRatio(int currentAmount, int targetAmount)
        {
            if (targetAmount <= 0) return 0f;
            if (currentAmount <= 0) return 0f;
            if (currentAmount >= targetAmount) return 1f;
            return (float)currentAmount / targetAmount;
        }

        public static string FormatRewardUsd(long rewardCents)
        {
            long safe = rewardCents < 0 ? 0 : rewardCents;
            decimal dollars = safe / 100m;
            return "$" + dollars.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        }

        public static string FormatStatusBadge(QuestStatus status)
        {
            switch (status)
            {
                case QuestStatus.Completed: return "DONE";
                case QuestStatus.Active: return "ACTIVE";
                case QuestStatus.ReadyToCompare: return "READY";
                case QuestStatus.Available: return "OPEN";
                case QuestStatus.Locked: return "LOCKED";
                default: return "OPEN";
            }
        }

        public static QuestProgressSaveData BuildQuestSnapshot(
            QuestDefinition definition,
            int currentAmount,
            bool completed)
        {
            int clamped = currentAmount < 0 ? 0 : (currentAmount > definition.TargetAmount ? definition.TargetAmount : currentAmount);
            bool done = completed || clamped >= definition.TargetAmount;
            return new QuestProgressSaveData
            {
                questId = definition.QuestId,
                stateId = done ? "completed" : (clamped > 0 ? "active" : "inactive"),
                stageId = done ? "complete" : "in_progress",
                objectives = new List<ObjectiveProgressSaveData>
                {
                    new ObjectiveProgressSaveData
                    {
                        objectiveId = definition.QuestId + ".primary",
                        currentAmount = done ? definition.TargetAmount : clamped,
                        completed = done
                    }
                }
            };
        }

        public static string BuildLogSummary(int mainCompleted, int mainTotal, int sideCompleted, int sideTotal)
        {
            int mc = Math.Max(0, mainCompleted);
            int mt = Math.Max(0, mainTotal);
            int sc = Math.Max(0, sideCompleted);
            int st = Math.Max(0, sideTotal);
            return "MAIN " + mc + "/" + mt + "  ·  SIDE " + sc + "/" + st;
        }
    }
}
