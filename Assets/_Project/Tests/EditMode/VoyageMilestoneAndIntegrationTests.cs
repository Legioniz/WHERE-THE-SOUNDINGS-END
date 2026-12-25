using NUnit.Framework;
using WhereTheSoundingsEnd.Core;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class VoyageMilestoneAndIntegrationTests
    {
        [Test]
        public void CalculateTotalXp_HandlesNegativesAndAccumulatesLinearly()
        {
            Assert.That(VoyageMilestonePolicy.CalculateTotalXp(-5, -2, -1, -3), Is.EqualTo(0));

            int xp = VoyageMilestonePolicy.CalculateTotalXp(4, 1, 1, 2);
            int expected =
                4 * VoyageMilestonePolicy.XpPerCatch +
                1 * VoyageMilestonePolicy.XpPerOrderCompleted +
                1 * VoyageMilestonePolicy.XpPerQuestCompleted +
                2 * VoyageMilestonePolicy.XpPerDiscovery;
            Assert.That(xp, Is.EqualTo(expected));
        }

        [Test]
        public void EvaluateRank_ProgressesThroughAllFiveRanks()
        {
            Assert.That(VoyageMilestonePolicy.EvaluateRank(0).Rank, Is.EqualTo(VoyageRank.Deckhand));
            Assert.That(VoyageMilestonePolicy.EvaluateRank(120).Rank, Is.EqualTo(VoyageRank.CoastalHand));
            Assert.That(VoyageMilestonePolicy.EvaluateRank(320).Rank, Is.EqualTo(VoyageRank.ReefSounder));
            Assert.That(VoyageMilestonePolicy.EvaluateRank(650).Rank, Is.EqualTo(VoyageRank.TrenchDiver));
            Assert.That(VoyageMilestonePolicy.EvaluateRank(1500).Rank, Is.EqualTo(VoyageRank.AbyssalWatcher));
            Assert.That(VoyageMilestonePolicy.EvaluateRank(1500).ProgressToNext01, Is.EqualTo(1f));
        }

        [Test]
        public void FormatCaptainStatusLine_SanitizesInvalidStreakMultiplier()
        {
            VoyageRankSnapshot rank = VoyageMilestonePolicy.EvaluateRank(340);
            string line = VoyageMilestonePolicy.FormatCaptainStatusLine(rank, float.NaN, "PRIME (95%)");

            Assert.That(line, Does.Contain("REEF SOUNDER"));
            Assert.That(line, Does.Contain("STREAK x1.00"));
            Assert.That(line, Does.Contain("PRIME (95%)"));
        }
    }
}
