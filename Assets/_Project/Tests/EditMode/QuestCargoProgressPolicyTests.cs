using NUnit.Framework;
using WhereTheSoundingsEnd.Inventory;
using WhereTheSoundingsEnd.Narrative;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class QuestCargoProgressPolicyTests
    {
        [Test]
        public void MaraFreshHaul_RequiresLegalOrdinaryCoastalCatchFromGreyhaven()
        {
            Assert.That(QuestCargoProgressPolicy.ShouldCountMaraFreshHaul(
                "greyhaven", CargoItemCategory.Fish, true, false), Is.True);
            Assert.That(QuestCargoProgressPolicy.ShouldCountMaraFreshHaul(
                "the_shallows", CargoItemCategory.Fish, true, false), Is.False);
            Assert.That(QuestCargoProgressPolicy.ShouldCountMaraFreshHaul(
                "greyhaven", CargoItemCategory.Seaweed, true, false), Is.False);
            Assert.That(QuestCargoProgressPolicy.ShouldCountMaraFreshHaul(
                "greyhaven", CargoItemCategory.Fish, false, false), Is.False);
            Assert.That(QuestCargoProgressPolicy.ShouldCountMaraFreshHaul(
                "greyhaven", CargoItemCategory.Fish, true, true), Is.False);
        }

        [Test]
        public void InezBaitAndNet_CountsLegalCoastalCatchOrKelpOnlyInTheShallows()
        {
            Assert.That(QuestCargoProgressPolicy.ShouldCountInezBaitAndNet(
                "the_shallows", CargoItemCategory.Fish, true, false), Is.True);
            Assert.That(QuestCargoProgressPolicy.ShouldCountInezBaitAndNet(
                "the_shallows", CargoItemCategory.Seaweed, true, false), Is.True);
            Assert.That(QuestCargoProgressPolicy.ShouldCountInezBaitAndNet(
                "greyhaven", CargoItemCategory.Fish, true, false), Is.False);
            Assert.That(QuestCargoProgressPolicy.ShouldCountInezBaitAndNet(
                "the_shallows", CargoItemCategory.Fish, false, false), Is.False);
            Assert.That(QuestCargoProgressPolicy.ShouldCountInezBaitAndNet(
                "the_shallows", CargoItemCategory.Fish, true, true), Is.False);
        }

        [Test]
        public void DoctorSpecimen_RequiresAberrantSeafoodFromOuterShoals()
        {
            Assert.That(QuestCargoProgressPolicy.ShouldCountDoctorColdSpecimen(
                "the_outer_shoals", CargoItemCategory.Fish, true), Is.True);
            Assert.That(QuestCargoProgressPolicy.ShouldCountDoctorColdSpecimen(
                "greyhaven", CargoItemCategory.Fish, true), Is.False);
            Assert.That(QuestCargoProgressPolicy.ShouldCountDoctorColdSpecimen(
                "the_outer_shoals", CargoItemCategory.Fish, false), Is.False);
            Assert.That(QuestCargoProgressPolicy.ShouldCountDoctorColdSpecimen(
                "the_outer_shoals", CargoItemCategory.Salvage, true), Is.False);
            Assert.That(QuestCargoProgressPolicy.ShouldCountDoctorColdSpecimen(
                "the_outer_shoals", CargoItemCategory.Seaweed, true), Is.False);
        }

        [Test]
        public void DeepCatchLedger_RequiresLegalDeepwaterFishInHollowTrench()
        {
            Assert.That(QuestCargoProgressPolicy.ShouldCountDeepCatchLedger(
                "the_hollow_trench", CargoItemCategory.Fish, FishHabitat.DeepWater,
                220f, 180f, 300f, true, false), Is.True);
            Assert.That(QuestCargoProgressPolicy.ShouldCountDeepCatchLedger(
                "greyhaven", CargoItemCategory.Fish, FishHabitat.DeepWater,
                220f, 180f, 300f, true, false), Is.False);
            Assert.That(QuestCargoProgressPolicy.ShouldCountDeepCatchLedger(
                "the_hollow_trench", CargoItemCategory.Fish, FishHabitat.Nearshore,
                220f, 180f, 300f, true, false), Is.False);
            Assert.That(QuestCargoProgressPolicy.ShouldCountDeepCatchLedger(
                "the_hollow_trench", CargoItemCategory.Fish, FishHabitat.DeepWater,
                80f, 0f, 300f, true, false), Is.False);
            Assert.That(QuestCargoProgressPolicy.ShouldCountDeepCatchLedger(
                "the_hollow_trench", CargoItemCategory.Fish, FishHabitat.DeepWater,
                float.NaN, 0f, 300f, true, false), Is.False);
            Assert.That(QuestCargoProgressPolicy.ShouldCountDeepCatchLedger(
                "the_hollow_trench", CargoItemCategory.Fish, FishHabitat.DeepWater,
                350f, 120f, 300f, true, false), Is.False);
            Assert.That(QuestCargoProgressPolicy.ShouldCountDeepCatchLedger(
                "the_hollow_trench", CargoItemCategory.Fish, FishHabitat.DeepWater,
                220f, 180f, 300f, false, false), Is.False);
        }
    }
}
