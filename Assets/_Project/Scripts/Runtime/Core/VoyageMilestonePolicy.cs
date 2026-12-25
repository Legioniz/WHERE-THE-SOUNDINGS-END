using System;
using UnityEngine;

namespace WhereTheSoundingsEnd.Core
{
    public enum VoyageRank
    {
        Deckhand = 0,
        CoastalHand = 1,
        ReefSounder = 2,
        TrenchDiver = 3,
        AbyssalWatcher = 4
    }

    public readonly struct VoyageRankSnapshot
    {
        public readonly VoyageRank Rank;
        public readonly string Title;
        public readonly int TotalXp;
        public readonly int NextRankXp;
        public readonly float ProgressToNext01;

        public VoyageRankSnapshot(
            VoyageRank rank,
            string title,
            int totalXp,
            int nextRankXp,
            float progressToNext01)
        {
            Rank = rank;
            Title = title ?? "Deckhand";
            TotalXp = totalXp < 0 ? 0 : totalXp;
            NextRankXp = nextRankXp < 0 ? 0 : nextRankXp;
            ProgressToNext01 = float.IsNaN(progressToNext01) || float.IsInfinity(progressToNext01)
                ? 0f
                : Mathf.Clamp01(progressToNext01);
        }
    }

    /// <summary>
    /// Pure deterministic progression policy unifying catches, orders, quests,
    /// and discoveries into a single Captain's Voyage Rank.
    /// Zero save-schema changes required; computed dynamically from live game state.
    /// </summary>
    public static class VoyageMilestonePolicy
    {
        public const int XpPerCatch = 15;
        public const int XpPerOrderCompleted = 60;
        public const int XpPerQuestCompleted = 140;
        public const int XpPerDiscovery = 40;

        public static readonly int[] RankThresholds = { 0, 120, 320, 650, 1100 };

        public static int CalculateTotalXp(
            int catchesLanded,
            int ordersCompleted,
            int questsCompleted,
            int discoveriesLogged)
        {
            long total =
                (long)Math.Max(0, catchesLanded) * XpPerCatch +
                (long)Math.Max(0, ordersCompleted) * XpPerOrderCompleted +
                (long)Math.Max(0, questsCompleted) * XpPerQuestCompleted +
                (long)Math.Max(0, discoveriesLogged) * XpPerDiscovery;
            return total > int.MaxValue ? int.MaxValue : (int)total;
        }

        public static VoyageRankSnapshot EvaluateRank(int totalXp)
        {
            int xp = Math.Max(0, totalXp);

            if (xp >= RankThresholds[4])
                return new VoyageRankSnapshot(VoyageRank.AbyssalWatcher, "Abyssal Watcher", xp, RankThresholds[4], 1f);
            if (xp >= RankThresholds[3])
                return BuildSnapshot(VoyageRank.TrenchDiver, "Trench Diver", xp, RankThresholds[3], RankThresholds[4]);
            if (xp >= RankThresholds[2])
                return BuildSnapshot(VoyageRank.ReefSounder, "Reef Sounder", xp, RankThresholds[2], RankThresholds[3]);
            if (xp >= RankThresholds[1])
                return BuildSnapshot(VoyageRank.CoastalHand, "Coastal Hand", xp, RankThresholds[1], RankThresholds[2]);

            return BuildSnapshot(VoyageRank.Deckhand, "Deckhand", xp, RankThresholds[0], RankThresholds[1]);
        }

        private static VoyageRankSnapshot BuildSnapshot(
            VoyageRank rank,
            string title,
            int xp,
            int floorXp,
            int nextXp)
        {
            int span = Math.Max(1, nextXp - floorXp);
            float progress = Mathf.Clamp01((float)(xp - floorXp) / span);
            return new VoyageRankSnapshot(rank, title, xp, nextXp, progress);
        }

        public static string FormatCaptainStatusLine(
            VoyageRankSnapshot rank,
            float streakMultiplier,
            string freshnessStatus)
        {
            float safeStreak = (!float.IsNaN(streakMultiplier) && !float.IsInfinity(streakMultiplier) && streakMultiplier >= 1f)
                ? streakMultiplier
                : 1f;
            string line = "RANK: " + rank.Title.ToUpperInvariant() +
                          " (" + rank.TotalXp + " XP)" +
                          "  ·  STREAK x" + safeStreak.ToString("0.00");
            if (!string.IsNullOrWhiteSpace(freshnessStatus))
                line += "  ·  HOLD: " + freshnessStatus;
            return line;
        }
    }
}
