using NUnit.Framework;
using UnityEngine;
using WhereTheSoundingsEnd.Narrative;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class LighthouseNightCrossingPolicyTests
    {
        [Test]
        public void NightCrossing_RequiresStationaryReadyDepartureAtMainDock()
        {
            Assert.That(LighthouseNightCrossingPolicy.Advance(
                LighthouseNightCrossingStage.NotStarted,
                LighthouseNightCrossingPolicy.HarbourApproachPoint, 0.5f, false, true),
                Is.EqualTo(LighthouseNightCrossingStage.NotStarted));
            Assert.That(LighthouseNightCrossingPolicy.Advance(
                LighthouseNightCrossingStage.NotStarted,
                LighthouseNightCrossingPolicy.HarbourApproachPoint, 0.5f, true, false),
                Is.EqualTo(LighthouseNightCrossingStage.NotStarted));
            Assert.That(LighthouseNightCrossingPolicy.Advance(
                LighthouseNightCrossingStage.NotStarted,
                LighthouseNightCrossingPolicy.HarbourApproachPoint, 1f, true, true),
                Is.EqualTo(LighthouseNightCrossingStage.NotStarted));
            Assert.That(LighthouseNightCrossingPolicy.Advance(
                LighthouseNightCrossingStage.NotStarted,
                LighthouseNightCrossingPolicy.HarbourApproachPoint, 0.5f, true, true),
                Is.EqualTo(LighthouseNightCrossingStage.ArmedAtHarbour));
        }

        [Test]
        public void NightCrossing_RequiresDepartureThenSlowArrivalAtLighthouse()
        {
            LighthouseNightCrossingStage state = LighthouseNightCrossingStage.ArmedAtHarbour;
            state = LighthouseNightCrossingPolicy.Advance(state,
                LighthouseNightCrossingPolicy.HarbourApproachPoint + Vector3.forward * 40f, 4f, true, true);
            Assert.That(state, Is.EqualTo(LighthouseNightCrossingStage.Crossing));
            state = LighthouseNightCrossingPolicy.Advance(state,
                LighthouseNightCrossingPolicy.LighthouseApproachPoint, 1.2f, true, true);
            Assert.That(state, Is.EqualTo(LighthouseNightCrossingStage.Crossing));
            state = LighthouseNightCrossingPolicy.Advance(state,
                LighthouseNightCrossingPolicy.LighthouseApproachPoint, 0.5f, true, true);
            Assert.That(state, Is.EqualTo(LighthouseNightCrossingStage.Completed));
        }

        [Test]
        public void NightCrossing_CannotCompleteByWaitingAtLighthouseWithoutDeparture()
        {
            Assert.That(LighthouseNightCrossingPolicy.Advance(
                LighthouseNightCrossingStage.NotStarted,
                LighthouseNightCrossingPolicy.LighthouseApproachPoint, 0f, true, true),
                Is.EqualTo(LighthouseNightCrossingStage.NotStarted));
        }

        [Test]
        public void NightCrossing_AbortsWhenNightOrVesselReadinessIsLost()
        {
            Assert.That(LighthouseNightCrossingPolicy.Advance(
                LighthouseNightCrossingStage.ArmedAtHarbour,
                LighthouseNightCrossingPolicy.HarbourApproachPoint + Vector3.forward * 40f, 3f, false, true),
                Is.EqualTo(LighthouseNightCrossingStage.NotStarted));
            Assert.That(LighthouseNightCrossingPolicy.Advance(
                LighthouseNightCrossingStage.Crossing,
                LighthouseNightCrossingPolicy.LighthouseApproachPoint, 0.2f, true, false),
                Is.EqualTo(LighthouseNightCrossingStage.NotStarted));
        }

        [Test]
        public void NightCrossing_ReturningToHarbourAllowsRetry()
        {
            Assert.That(LighthouseNightCrossingPolicy.Advance(
                LighthouseNightCrossingStage.Crossing,
                LighthouseNightCrossingPolicy.HarbourApproachPoint, 0.2f, true, true),
                Is.EqualTo(LighthouseNightCrossingStage.ArmedAtHarbour));
        }

        [Test]
        public void NightCrossing_CompletedStateIsTerminal()
        {
            Assert.That(LighthouseNightCrossingPolicy.Advance(
                LighthouseNightCrossingStage.Completed,
                LighthouseNightCrossingPolicy.HarbourApproachPoint, 0f, false, false),
                Is.EqualTo(LighthouseNightCrossingStage.Completed));
        }

        [Test]
        public void RouteBounds_RejectInvalidCoordinatesAndUseHorizontalRadius()
        {
            Assert.That(LighthouseNightCrossingPolicy.IsAtHarbour(new Vector3(float.NaN, 0f, 12f)), Is.False);
            Assert.That(LighthouseNightCrossingPolicy.IsAtLighthouse(
                LighthouseNightCrossingPolicy.LighthouseApproachPoint + Vector3.right * 28f), Is.False);
            Assert.That(LighthouseNightCrossingPolicy.IsAtHarbour(
                LighthouseNightCrossingPolicy.HarbourApproachPoint + Vector3.up * 100f), Is.True);
        }
    }
}
