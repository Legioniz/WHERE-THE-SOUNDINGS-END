using NUnit.Framework;
using UnityEngine;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class MultiSensoryPathfindingTests
    {
        [Test]
        public void FuseSenses_PrefersHearingForLoudDistantSignalAndScentDownwind()
        {
            SensoryContactEstimate heard = MultiSensoryPathfindingPolicy.FuseSenses(new SensoryInput(
                Vector3.zero,
                new Vector3(0f, 0f, 150f),
                Vector3.zero,
                new Vector3(0f, 0f, 140f),
                0.85f,
                22f,
                0.8f,
                0,
                Vector3.forward,
                0f));

            Assert.That(heard.HasContact, Is.True);
            Assert.That(heard.DominantSense, Is.EqualTo(PredatorSenseKind.Hearing));
            Assert.That(heard.Confidence, Is.GreaterThan(0.8f));

            // Heavy fish cargo with current drifting from target (+Z) toward creature (origin): current = -Z.
            SensoryContactEstimate scented = MultiSensoryPathfindingPolicy.FuseSenses(new SensoryInput(
                Vector3.zero,
                new Vector3(0f, 0f, 80f),
                Vector3.zero,
                Vector3.zero,
                0f,
                23f,
                0.9f,
                6,
                Vector3.back,
                0f));

            Assert.That(scented.HasContact, Is.True);
            Assert.That(scented.ScentScore, Is.GreaterThan(0f));
            Assert.That(scented.DominantSense, Is.EqualTo(PredatorSenseKind.Scent));
        }

        [Test]
        public void FuseSenses_DetectsMovingHullViaLateralLineAndEngineViaElectroreception()
        {
            SensoryContactEstimate vibration = MultiSensoryPathfindingPolicy.FuseSenses(new SensoryInput(
                Vector3.zero,
                new Vector3(30f, 0f, 0f),
                new Vector3(7f, 0f, 0f),
                Vector3.zero,
                0f,
                23f,
                1f,
                0,
                Vector3.zero,
                0.1f));

            Assert.That(vibration.HasContact, Is.True);
            Assert.That(vibration.LateralLineScore, Is.GreaterThan(vibration.SightScore));

            SensoryContactEstimate electro = MultiSensoryPathfindingPolicy.FuseSenses(new SensoryInput(
                Vector3.zero,
                new Vector3(14f, 0f, 0f),
                Vector3.zero,
                Vector3.zero,
                0f,
                23f,
                1f,
                0,
                Vector3.zero,
                0.95f));

            Assert.That(electro.HasContact, Is.True);
            Assert.That(electro.ElectroScore, Is.GreaterThan(0.4f));
        }

        [Test]
        public void ContextSteering_RoutesAroundBlockingObstacle()
        {
            NavigationObstacle[] obstacles =
            {
                new NavigationObstacle(new Vector3(0f, 0f, 18f), 10f)
            };

            Vector3 dir = MultiSensoryPathfindingPolicy.CalculateContextSteeringDirection(
                Vector3.zero, Vector3.forward, new Vector3(0f, 0f, 50f), obstacles, 12f);

            // Should deflect laterally rather than driving straight into the obstacle center.
            Assert.That(Mathf.Abs(dir.x), Is.GreaterThan(0.2f));
        }

        [Test]
        public void PlanGridPath_DetoursAroundObstacleToReachGoal()
        {
            NavigationObstacle[] obstacles =
            {
                new NavigationObstacle(new Vector3(0f, 0f, 30f), 14f)
            };

            var path = MultiSensoryPathfindingPolicy.PlanGridPath(
                Vector3.zero, new Vector3(0f, 0f, 60f), obstacles, 10f, 256);

            Assert.That(path, Is.Not.Empty);
            for (int i = 0; i < path.Count; i++)
            {
                float distToObs = Vector3.Distance(
                    new Vector3(path[i].x, 0f, path[i].z),
                    new Vector3(0f, 0f, 30f));
                Assert.That(distToObs, Is.GreaterThan(14f));
            }
        }
    }
}
