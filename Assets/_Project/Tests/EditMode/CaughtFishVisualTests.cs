using System;
using NUnit.Framework;
using UnityEngine;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class CaughtFishVisualTests
    {
        [TestCase("INV-COD-01", CaughtSpecimenArchetype.Cod)]
        [TestCase("Atlantic Haddock", CaughtSpecimenArchetype.Cod)]
        [TestCase("North Sea Herring", CaughtSpecimenArchetype.Herring)]
        [TestCase("Mackerel", CaughtSpecimenArchetype.Herring)]
        [TestCase("Red Rockfish", CaughtSpecimenArchetype.Rockfish)]
        [TestCase("Coldwater Lobster", CaughtSpecimenArchetype.Crustacean)]
        [TestCase("Harbour Crab", CaughtSpecimenArchetype.Crustacean)]
        [TestCase("Deep Squid", CaughtSpecimenArchetype.Squid)]
        [TestCase("Sugar Kelp", CaughtSpecimenArchetype.Kelp)]
        [TestCase("Pale_Eye Cod", CaughtSpecimenArchetype.AberrantFish)]
        [TestCase("Aberrant Herring", CaughtSpecimenArchetype.AberrantFish)]
        [TestCase("Abyssal Predator", CaughtSpecimenArchetype.AbyssalPredator)]
        [TestCase("", CaughtSpecimenArchetype.Cod)]
        [TestCase(null, CaughtSpecimenArchetype.Cod)]
        [TestCase("Unknown Mystery", CaughtSpecimenArchetype.Cod)]
        public void ResolveArchetype_MapsSpeciesKeywordsCleanly(string input, CaughtSpecimenArchetype expected)
        {
            Assert.That(CaughtFishModelPolicy.ResolveArchetype(input), Is.EqualTo(expected));
        }

        [Test]
        public void GetProfile_HasFiniteNonNegativeScalesAndRestrictsBioluminescence()
        {
            Array archetypes = Enum.GetValues(typeof(CaughtSpecimenArchetype));
            foreach (CaughtSpecimenArchetype archetype in archetypes)
            {
                CaughtSpecimenProfile profile = CaughtFishModelPolicy.GetProfile(archetype);

                Assert.That(profile.Archetype, Is.EqualTo(archetype));
                Assert.That(IsFiniteNonNegative(profile.BodyScale.x), Is.True);
                Assert.That(IsFiniteNonNegative(profile.BodyScale.y), Is.True);
                Assert.That(IsFiniteNonNegative(profile.BodyScale.z), Is.True);
                Assert.That(IsFiniteNonNegative(profile.FinScale), Is.True);
                Assert.That(IsFiniteNonNegative(profile.HoldDisplaySeconds), Is.True);
                Assert.That(profile.HoldDisplaySeconds, Is.GreaterThan(0f));

                if (archetype == CaughtSpecimenArchetype.AberrantFish)
                    Assert.That(profile.HasBioluminescence, Is.True);
                else
                    Assert.That(profile.HasBioluminescence, Is.False);
            }
        }

        [Test]
        public void FormatCatchCardTitle_HandlesNormalAberrantAndEmptyNames()
        {
            Assert.That(CaughtFishModelPolicy.FormatCatchCardTitle("Atlantic Cod", false), Is.EqualTo("Atlantic Cod"));
            Assert.That(CaughtFishModelPolicy.FormatCatchCardTitle("Pale-Eye Cod", true), Is.EqualTo("Pale-Eye Cod · ABERRANT"));
            Assert.That(CaughtFishModelPolicy.FormatCatchCardTitle("   ", false), Is.EqualTo("Unknown Specimen"));
            Assert.That(CaughtFishModelPolicy.FormatCatchCardTitle(null, true), Is.EqualTo("Unknown Specimen · ABERRANT"));
        }

        [Test]
        public void FormatCatchWeightLine_FormatsLegalityAndSanitizesInvalidWeights()
        {
            Assert.That(CaughtFishModelPolicy.FormatCatchWeightLine(3.46f, true), Is.EqualTo("3.5 kg · LEGAL"));
            Assert.That(CaughtFishModelPolicy.FormatCatchWeightLine(0.4f, false), Is.EqualTo("0.4 kg · ILLEGAL"));
            Assert.That(CaughtFishModelPolicy.FormatCatchWeightLine(-2f, true), Is.EqualTo("0.0 kg · LEGAL"));
            Assert.That(CaughtFishModelPolicy.FormatCatchWeightLine(float.NaN, false), Is.EqualTo("0.0 kg · ILLEGAL"));
            Assert.That(CaughtFishModelPolicy.FormatCatchWeightLine(float.PositiveInfinity, true), Is.EqualTo("0.0 kg · LEGAL"));
        }

        [Test]
        public void ProfileConstructor_SanitizesNaNAndNegativeValues()
        {
            CaughtSpecimenProfile profile = new CaughtSpecimenProfile(
                CaughtSpecimenArchetype.Cod,
                new Vector3(-1f, float.NaN, float.PositiveInfinity),
                Color.grey,
                Color.white,
                -3f,
                false,
                float.NaN);

            Assert.That(profile.BodyScale.x, Is.EqualTo(0f));
            Assert.That(profile.BodyScale.y, Is.EqualTo(0.15f));
            Assert.That(profile.BodyScale.z, Is.EqualTo(0.55f));
            Assert.That(profile.FinScale, Is.EqualTo(0f));
            Assert.That(profile.HoldDisplaySeconds, Is.EqualTo(3.5f));
        }

        private static bool IsFiniteNonNegative(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f;
        }
    }
}
