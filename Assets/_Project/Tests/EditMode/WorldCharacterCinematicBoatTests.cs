using NUnit.Framework;
using UnityEngine;
using WhereTheSoundingsEnd.Boat;
using WhereTheSoundingsEnd.Narrative;
using WhereTheSoundingsEnd.NPC;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class WorldCharacterCinematicBoatTests
    {
        [Test]
        public void RegionTravelPolicy_EnforcesConnectionsPermitsAndHullLimits()
        {
            Assert.That(RegionTravelPolicy.CanTravel("greyhaven", "the_shallows", 100f, 2f, false, false).Allowed, Is.True);
            Assert.That(RegionTravelPolicy.CanTravel("greyhaven", "the_hollow_trench", 100f, 2f, true, false).Allowed, Is.False);
            Assert.That(RegionTravelPolicy.CanTravel("the_outer_shoals", "the_hollow_trench", 80f, 2f, false, false).Allowed, Is.False);
            Assert.That(RegionTravelPolicy.CanTravel("the_outer_shoals", "the_hollow_trench", 30f, 2f, true, false).Allowed, Is.False);
            Assert.That(RegionTravelPolicy.CanTravel("the_outer_shoals", "the_hollow_trench", 80f, 2f, true, false).Allowed, Is.True);
            Assert.That(RegionTravelPolicy.CanTravel("greyhaven", "the_shallows", 100f, 2f, false, true).Allowed, Is.False);
        }

        [Test]
        public void NpcShelterPolicy_TransitionsWithNightPanicAndHarshness()
        {
            Assert.That(NpcShelterPolicy.EvaluateShelter(12f, 0.1f, 0.1f, 0.1f), Is.EqualTo(NpcShelterState.NormalSchedule));
            Assert.That(NpcShelterPolicy.EvaluateShelter(22f, 0.1f, 0.1f, 0.1f), Is.EqualTo(NpcShelterState.CautiousIndoors));
            Assert.That(NpcShelterPolicy.EvaluateShelter(12f, 0.85f, 0.85f, 0.8f), Is.EqualTo(NpcShelterState.LockdownShelter));
        }

        [Test]
        public void CinematicSequencePolicy_ProvidesMilestoneCuesAndReducedMotionFallback()
        {
            CinematicCueSpec full = CinematicSequencePolicy.GetMilestoneCue(CinematicMilestone.AllCluesGathered, false);
            CinematicCueSpec reduced = CinematicSequencePolicy.GetMilestoneCue(CinematicMilestone.AllCluesGathered, true);

            Assert.That(full.ShotPreset, Is.EqualTo(CinematicShotPreset.LighthousePan));
            Assert.That(full.UseStaticFadeWhenReducedMotion, Is.False);
            Assert.That(reduced.UseStaticFadeWhenReducedMotion, Is.True);
            Assert.That(reduced.DurationSeconds, Is.LessThan(full.DurationSeconds));
        }

        [Test]
        public void BoatLoadAndCountermeasurePolicy_ScalesHandlingAndReducesNoiseAndDrift()
        {
            BoatLoadModifiers empty = BoatLoadAndCountermeasurePolicy.CalculateLoadModifiers(0);
            BoatLoadModifiers heavy = BoatLoadAndCountermeasurePolicy.CalculateLoadModifiers(16);

            Assert.That(heavy.AccelerationMultiplier, Is.LessThan(empty.AccelerationMultiplier));
            Assert.That(heavy.MaxSpeedMultiplier, Is.LessThan(empty.MaxSpeedMultiplier));
            Assert.That(heavy.AddedDraftMeters, Is.GreaterThan(empty.AddedDraftMeters));

            Assert.That(BoatLoadAndCountermeasurePolicy.GetAcousticNoiseMultiplier(HelmCountermeasureMode.SilentRunning),
                Is.LessThan(BoatLoadAndCountermeasurePolicy.GetAcousticNoiseMultiplier(HelmCountermeasureMode.Normal)));

            Vector3 normalDrift = BoatLoadAndCountermeasurePolicy.CalculateCrosswindAcceleration(
                Vector3.right, 0.8f, 0.5f, HelmCountermeasureMode.Normal);
            Vector3 anchoredDrift = BoatLoadAndCountermeasurePolicy.CalculateCrosswindAcceleration(
                Vector3.right, 0.8f, 0.5f, HelmCountermeasureMode.AnchorHeaveTo);
            Assert.That(anchoredDrift.magnitude, Is.LessThan(normalDrift.magnitude));
        }
    }
}
