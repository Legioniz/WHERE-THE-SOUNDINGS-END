using NUnit.Framework;
using UnityEngine;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class GameColorSystemTests
    {
        [Test]
        public void MaterialSpecs_ReserveEmissionForPracticalBeaconsAndRespectRanges()
        {
            MaterialColorSpec timber = GameColorSystem.GetMaterialSpec(MaritimeMaterialRole.TimberWeathered);
            MaterialColorSpec beacon = GameColorSystem.GetMaterialSpec(MaritimeMaterialRole.BeaconAmber);
            MaterialColorSpec wetTimber = GameColorSystem.GetMaterialSpec(MaritimeMaterialRole.TimberWet, "the_hollow_trench");

            Assert.That(timber.EmissionColor.maxColorComponent, Is.EqualTo(0f));
            Assert.That(beacon.EmissionColor.maxColorComponent, Is.GreaterThan(0.5f));
            Assert.That(wetTimber.Smoothness, Is.GreaterThan(timber.Smoothness));
        }

        [Test]
        public void EvaluateAmbientGrade_DarkensAtNightAndStaysBounded()
        {
            AmbientColorGrade noon = GameColorSystem.EvaluateAmbientGrade("greyhaven", 12f, 0f, 0f, 0f);
            AmbientColorGrade midnight = GameColorSystem.EvaluateAmbientGrade("the_hollow_trench", 23f, 0.8f, 0.8f, 0.9f);

            Assert.That(midnight.ExposureMultiplier, Is.LessThan(noon.ExposureMultiplier));
            Assert.That(midnight.AmbientLightColor.grayscale, Is.LessThan(noon.AmbientLightColor.grayscale));
            Assert.That(midnight.ExposureMultiplier, Is.InRange(0.35f, 1.35f));
        }
    }
}
