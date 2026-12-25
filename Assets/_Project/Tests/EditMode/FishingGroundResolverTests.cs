using NUnit.Framework;
using UnityEngine;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class FishingGroundResolverTests
    {
        [Test]
        public void TryResolve_SelectsHighestPriorityMatchingGroundInRegion()
        {
            FishingGroundCandidate[] grounds =
            {
                new FishingGroundCandidate("outer", "greyhaven", Vector3.zero, 60f, FishHabitat.Nearshore, 10f, 2f, 0),
                new FishingGroundCandidate("kelp_patch", "greyhaven", new Vector3(10f, 0f, 10f), 20f, FishHabitat.Kelp, 16f, 4f, 5),
                new FishingGroundCandidate("other_region", "the_outer_shoals", new Vector3(10f, 0f, 10f), 20f, FishHabitat.DeepWater, 120f, 10f, 100)
            };

            FishingGroundCandidate match;
            float depth;
            bool resolved = FishingGroundResolver.TryResolve(grounds, "greyhaven", new Vector3(12f, 0f, 10f), out match, out depth);

            Assert.That(resolved, Is.True);
            Assert.That(match.GroundId, Is.EqualTo("kelp_patch"));
            Assert.That(match.Habitat, Is.EqualTo(FishHabitat.Kelp));
            Assert.That(depth, Is.GreaterThan(0.5f));
        }

        [Test]
        public void TryResolve_BreaksPriorityTiesByHorizontalDistance()
        {
            FishingGroundCandidate[] grounds =
            {
                new FishingGroundCandidate("far", "greyhaven", new Vector3(20f, 0f, 0f), 40f, FishHabitat.OpenWater, 40f, 0f, 1),
                new FishingGroundCandidate("near", "greyhaven", new Vector3(2f, 0f, 0f), 40f, FishHabitat.Estuary, 4f, 0f, 1)
            };

            FishingGroundCandidate match;
            float depth;
            bool resolved = FishingGroundResolver.TryResolve(grounds, "greyhaven", Vector3.zero, out match, out depth);

            Assert.That(resolved, Is.True);
            Assert.That(match.GroundId, Is.EqualTo("near"));
            Assert.That(depth, Is.EqualTo(3.8f).Within(0.25f));
        }

        [Test]
        public void TryResolve_RejectsNonFiniteCastPointOrOutsideRadius()
        {
            FishingGroundCandidate[] grounds =
            {
                new FishingGroundCandidate("bay", "greyhaven", Vector3.zero, 10f, FishHabitat.Nearshore, 8f, 1f, 0)
            };

            FishingGroundCandidate match;
            float depth;
            Assert.That(FishingGroundResolver.TryResolve(grounds, "greyhaven", new Vector3(50f, 0f, 0f), out match, out depth), Is.False);
            Assert.That(FishingGroundResolver.TryResolve(grounds, "greyhaven", new Vector3(float.NaN, 0f, 0f), out match, out depth), Is.False);
        }
    }
}
