using System.Collections.Generic;
using NUnit.Framework;
using WhereTheSoundingsEnd.Economy;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class BountyAndBatchOrderTests
    {
        [Test]
        public void AllOrders_HaveUniqueIdsAndValidCounts()
        {
            HashSet<string> ids = new HashSet<string>();
            Assert.That(BountyAndBatchOrderPolicy.GetByKind(MaritimeOrderKind.Bounty).Count, Is.EqualTo(5));
            Assert.That(BountyAndBatchOrderPolicy.GetByKind(MaritimeOrderKind.BatchOrder).Count, Is.EqualTo(5));

            for (int i = 0; i < BountyAndBatchOrderPolicy.Orders.Length; i++)
            {
                MaritimeOrderDefinition o = BountyAndBatchOrderPolicy.Orders[i];
                Assert.That(o.OrderId, Is.Not.Null.And.Not.Empty);
                Assert.That(ids.Add(o.OrderId), Is.True, "Duplicate order ID: " + o.OrderId);
                Assert.That(o.RequiredCount, Is.GreaterThanOrEqualTo(1));
                Assert.That(o.BaseRewardCents, Is.GreaterThan(0L));
                Assert.That(o.TotalPayoutCents, Is.GreaterThanOrEqualTo(o.BaseRewardCents));
            }
        }

        [Test]
        public void MatchesCatch_EnforcesSpeciesWeightLegalityAndAberrantFlags()
        {
            MaritimeOrderDefinition heavyCod;
            Assert.That(BountyAndBatchOrderPolicy.TryGetById("bounty.cod.heavy_bull", out heavyCod), Is.True);
            Assert.That(BountyAndBatchOrderPolicy.MatchesCatch(heavyCod, "Atlantic Cod", 9.0f, true, false), Is.True);
            Assert.That(BountyAndBatchOrderPolicy.MatchesCatch(heavyCod, "Atlantic Cod", 4.0f, true, false), Is.False);
            Assert.That(BountyAndBatchOrderPolicy.MatchesCatch(heavyCod, "Atlantic Cod", 9.0f, false, false), Is.False);
            Assert.That(BountyAndBatchOrderPolicy.MatchesCatch(heavyCod, "Atlantic Cod", float.NaN, true, false), Is.False);

            MaritimeOrderDefinition aberrant;
            Assert.That(BountyAndBatchOrderPolicy.TryGetById("bounty.aberrant.pale_eye", out aberrant), Is.True);
            Assert.That(BountyAndBatchOrderPolicy.MatchesCatch(aberrant, "Aberrant Cod", 2.5f, false, false), Is.False);
            Assert.That(BountyAndBatchOrderPolicy.MatchesCatch(aberrant, "Aberrant Cod", 2.5f, false, true), Is.True);
        }

        [Test]
        public void CalculateOrderPayoutCents_ProRatesPartialAndAwardsBonusOnCompletion()
        {
            MaritimeOrderDefinition herringBatch;
            Assert.That(BountyAndBatchOrderPolicy.TryGetById("batch.herring.bait_crate", out herringBatch), Is.True);

            Assert.That(BountyAndBatchOrderPolicy.CalculateOrderPayoutCents(herringBatch, 0), Is.EqualTo(0L));
            Assert.That(BountyAndBatchOrderPolicy.CalculateOrderPayoutCents(herringBatch, 3), Is.EqualTo(herringBatch.BaseRewardCents / 2));
            Assert.That(BountyAndBatchOrderPolicy.CalculateOrderPayoutCents(herringBatch, 6), Is.EqualTo(herringBatch.TotalPayoutCents));
            Assert.That(BountyAndBatchOrderPolicy.FormatOrderPayout(herringBatch), Is.EqualTo("$100.00"));
        }
    }
}
