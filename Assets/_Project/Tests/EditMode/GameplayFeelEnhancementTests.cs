using NUnit.Framework;
using UnityEngine;
using WhereTheSoundingsEnd.Boat;
using WhereTheSoundingsEnd.CameraSystem;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests
{
    public sealed class GameplayFeelEnhancementTests
    {
        [Test]
        public void EffectiveRudderAuthority_BoostsLowSpeedWithoutExceedingBounds()
        {
            float linear = BoatMovementMath.CalculateRudderAuthority(0.4f, 0.25f, 1.1f, 4.5f);
            float effective = BoatMovementMath.CalculateEffectiveRudderAuthority(0.4f, 0.25f, 1.1f, 4.5f);
            float stopped = BoatMovementMath.CalculateEffectiveRudderAuthority(0f, 0f, 1.1f, 4.5f);
            float maxSpeed = BoatMovementMath.CalculateEffectiveRudderAuthority(10f, 1f, 1.1f, 4.5f);

            Assert.That(stopped, Is.EqualTo(0f));
            Assert.That(effective, Is.GreaterThan(linear));
            Assert.That(maxSpeed, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void SteeringDirectionFactor_BlendsSmoothlyAcrossZeroSpeed()
        {
            Assert.That(BoatMovementMath.CalculateSteeringDirectionFactor(1.5f, 1f, 0.35f), Is.EqualTo(1f));
            Assert.That(BoatMovementMath.CalculateSteeringDirectionFactor(-1.5f, -1f, 0.35f), Is.EqualTo(-1f));

            float gentleReverseBraking = BoatMovementMath.CalculateSteeringDirectionFactor(-0.175f, 1f, 0.35f);
            Assert.That(gentleReverseBraking, Is.EqualTo(0f).Within(0.001f));

            float nearZeroForward = BoatMovementMath.CalculateSteeringDirectionFactor(0.1f, 0f, 0.35f);
            Assert.That(nearZeroForward, Is.GreaterThan(0f).And.LessThanOrEqualTo(1f));
        }

        [Test]
        public void DampedLookAhead_SuppressesMooredWaveDriftAndPreservesDirection()
        {
            Vector3 bobbing = CameraFollowMath.CalculateDampedLookAhead(
                new Vector3(0.12f, 0.5f, -0.08f), 0.72f, 6f, 0.25f);
            Assert.That(bobbing, Is.EqualTo(Vector3.zero));

            Vector3 cruising = CameraFollowMath.CalculateDampedLookAhead(
                new Vector3(0f, 0f, 4f), 0.5f, 6f, 0.25f);
            Assert.That(cruising.z, Is.EqualTo(1.875f).Within(0.001f));
            Assert.That(cruising.x, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(cruising.y, Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void SeaStateSmoothTime_IncreasesInRoughSeasAndReducedMotion()
        {
            float calm = CameraFollowMath.CalculateSeaStateSmoothTime(0.28f, 0f, 0.35f, false);
            float rough = CameraFollowMath.CalculateSeaStateSmoothTime(0.28f, 1f, 0.35f, false);
            float calmReduced = CameraFollowMath.CalculateSeaStateSmoothTime(0.28f, 0f, 0.35f, true);

            Assert.That(calm, Is.EqualTo(0.28f).Within(0.0001f));
            Assert.That(rough, Is.GreaterThan(calm));
            Assert.That(calmReduced, Is.GreaterThan(calm));
        }

        [Test]
        public void RestrainedWaveTilt_RespectsClampingAndReducedMotion()
        {
            Vector3 steepNormal = new Vector3(0.8f, 0.5f, -0.8f).normalized;
            Vector2 normalTilt = CameraFollowMath.CalculateRestrainedWaveTilt(steepNormal, 0.25f, 1.5f, false);
            Vector2 reducedTilt = CameraFollowMath.CalculateRestrainedWaveTilt(steepNormal, 0.25f, 1.5f, true);

            Assert.That(normalTilt.x, Is.InRange(-1.5f, 1.5f));
            Assert.That(normalTilt.y, Is.InRange(-1.5f, 1.5f));
            Assert.That(reducedTilt, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void FairFightWindow_CapsEscalationAndStaysWithinFairBounds()
        {
            float early = FishingSimulationPolicy.CalculateFairFightWindow(0.12f, 1.0f, 1.0f, 0);
            float mid = FishingSimulationPolicy.CalculateFairFightWindow(0.12f, 1.0f, 1.0f, 4);
            float capped = FishingSimulationPolicy.CalculateFairFightWindow(0.12f, 1.0f, 1.0f, 8);
            float beyondCap = FishingSimulationPolicy.CalculateFairFightWindow(0.12f, 1.0f, 1.0f, 20);

            Assert.That(mid, Is.LessThan(early));
            Assert.That(beyondCap, Is.EqualTo(capped).Within(0.00001f));
            Assert.That(beyondCap, Is.GreaterThanOrEqualTo(0.055f));
        }

        [Test]
        public void TimingAlignment_ReturnsOneAtCenterAndZeroOutsideWindow()
        {
            Assert.That(FishingSimulationPolicy.CalculateTimingAlignment(0.5f, 0.5f, 0.1f), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(FishingSimulationPolicy.CalculateTimingAlignment(0.55f, 0.5f, 0.1f), Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(FishingSimulationPolicy.CalculateTimingAlignment(0.75f, 0.5f, 0.1f), Is.EqualTo(0f));
            Assert.That(FishingSimulationPolicy.CalculateTimingAlignment(0.5f, 0.5f, 0f), Is.EqualTo(0f));
        }

        [Test]
        public void TensionNormalizationAndUrgency_WarnBeforeSnapLimit()
        {
            Assert.That(FishingSimulationPolicy.CalculateNormalizedTensionRatio(0.6f, 1.2f), Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(FishingSimulationPolicy.CalculateNormalizedTensionRatio(2.0f, 1.2f), Is.EqualTo(1f));
            Assert.That(FishingSimulationPolicy.CalculateTensionUrgency(0.50f), Is.EqualTo(0f));
            Assert.That(FishingSimulationPolicy.CalculateTensionUrgency(0.75f), Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(FishingSimulationPolicy.CalculateTensionUrgency(0.95f), Is.EqualTo(1f).Within(0.0001f));
        }
    }
}
