using NUnit.Framework;
using UnityEngine;
using WhereTheSoundingsEnd.CameraSystem;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class WeatheringDetailCameraAnimationTests
    {
        [Test]
        public void SmartWeatheringPolicy_IntensifiesWithAgeWearAndHarshness()
        {
            SurfaceWeatheringState fresh = SmartWeatheringPolicy.Evaluate(1, 0f, 0f, 1f, 1f, 0f);
            SurfaceWeatheringState battered = SmartWeatheringPolicy.Evaluate(15, 0.8f, 0.9f, 0.2f, 0.3f, 0.9f);

            Assert.That(battered.Wetness, Is.GreaterThan(fresh.Wetness));
            Assert.That(battered.RustCreep, Is.GreaterThan(fresh.RustCreep));
            Assert.That(battered.HullScarring, Is.GreaterThan(fresh.HullScarring));
            Assert.That(battered.BarnacleFouling, Is.GreaterThan(fresh.BarnacleFouling));
        }

        [Test]
        public void EnvironmentalDetailPolicy_ScalesWithSpeedWeatherAndCameraDistance()
        {
            MaritimeDetailProfile nearFast = EnvironmentalDetailPolicy.Evaluate(1f, 0.8f, 0.6f, true, 30f);
            MaritimeDetailProfile farCalm = EnvironmentalDetailPolicy.Evaluate(0f, 0.1f, 0.1f, false, 200f);

            Assert.That(nearFast.WakeFoamIntensity, Is.GreaterThan(farCalm.WakeFoamIntensity));
            Assert.That(nearFast.BowSprayIntensity, Is.GreaterThan(farCalm.BowSprayIntensity));
            Assert.That(nearFast.PropDetailDensity, Is.GreaterThan(farCalm.PropDetailDensity));
            Assert.That(nearFast.LanternFlickerStrength, Is.GreaterThan(farCalm.LanternFlickerStrength));
        }

        [Test]
        public void MaritimeAnimationPolicy_RespectsReducedMotion()
        {
            Assert.That(MaritimeAnimationPolicy.CalculateBuoyBob(1.5f, 0.9f, 0f, true), Is.EqualTo(0f));
            Assert.That(Mathf.Abs(MaritimeAnimationPolicy.CalculateLanternSwingDegrees(1f, 1f, true)),
                Is.LessThan(Mathf.Abs(MaritimeAnimationPolicy.CalculateLanternSwingDegrees(1f, 1f, false))));
            Assert.That(Mathf.Abs(MaritimeAnimationPolicy.CalculateCreatureSwimWave(0.8f, 1f, 0f, true)),
                Is.LessThan(Mathf.Abs(MaritimeAnimationPolicy.CalculateCreatureSwimWave(0.8f, 1f, 0f, false))));
        }

        [Test]
        public void CameraFollowMath_DynamicZoomAndStormShakeStayBounded()
        {
            float idleOrtho = CameraFollowMath.CalculateDynamicOrthoSize(30f, 0f, 8.5f, 5.5f);
            float fastOrtho = CameraFollowMath.CalculateDynamicOrthoSize(30f, 8.5f, 8.5f, 5.5f);

            Assert.That(idleOrtho, Is.EqualTo(30f));
            Assert.That(fastOrtho, Is.EqualTo(35.5f).Within(0.001f));
            Assert.That(CameraFollowMath.CalculateStormShakeOffset(2f, 0f, 0.85f), Is.EqualTo(Vector3.zero));
            Assert.That(CameraFollowMath.CalculateStormShakeOffset(2f, 1f, 0.85f).magnitude, Is.GreaterThan(0f));
        }
    }
}
