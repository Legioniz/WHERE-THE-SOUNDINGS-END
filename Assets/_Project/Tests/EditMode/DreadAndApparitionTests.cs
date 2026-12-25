using NUnit.Framework;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class DreadAndApparitionTests
    {
        [Test]
        public void GetRegionDreadBaseline_EscalatesAcrossAllSixCanonRegions()
        {
            float greyhaven = DreadAndApparitionPolicy.GetRegionDreadBaseline("greyhaven");
            float shallows = DreadAndApparitionPolicy.GetRegionDreadBaseline("the_shallows");
            float blackrock = DreadAndApparitionPolicy.GetRegionDreadBaseline("blackrock_reach");
            float shoals = DreadAndApparitionPolicy.GetRegionDreadBaseline("the_outer_shoals");
            float parish = DreadAndApparitionPolicy.GetRegionDreadBaseline("the_drowned_parish");
            float trench = DreadAndApparitionPolicy.GetRegionDreadBaseline("the_hollow_trench");

            Assert.That(greyhaven, Is.EqualTo(0.05f).Within(0.0001f));
            Assert.That(shallows, Is.EqualTo(0.15f).Within(0.0001f));
            Assert.That(blackrock, Is.EqualTo(0.35f).Within(0.0001f));
            Assert.That(shoals, Is.EqualTo(0.50f).Within(0.0001f));
            Assert.That(parish, Is.EqualTo(0.72f).Within(0.0001f));
            Assert.That(trench, Is.EqualTo(0.90f).Within(0.0001f));

            Assert.That(greyhaven, Is.LessThan(shallows));
            Assert.That(shallows, Is.LessThan(blackrock));
            Assert.That(blackrock, Is.LessThan(shoals));
            Assert.That(shoals, Is.LessThan(parish));
            Assert.That(parish, Is.LessThan(trench));

            Assert.That(DreadAndApparitionPolicy.GetRegionDreadBaseline("  BLACKROCK_REACH "), Is.EqualTo(0.35f).Within(0.0001f));
            Assert.That(DreadAndApparitionPolicy.GetRegionDreadBaseline("uncharted_abyss"), Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(DreadAndApparitionPolicy.GetRegionDreadBaseline(null), Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(DreadAndApparitionPolicy.GetRegionDreadBaseline(string.Empty), Is.EqualTo(0.25f).Within(0.0001f));
        }

        [Test]
        public void CalculateApparitionChance_IsMonotonicRareInHarbourAndCapped()
        {
            float calmHarbour = DreadAndApparitionPolicy.CalculateApparitionChance(0.05f, 0.0f, false, 0.0f);
            float mildDay = DreadAndApparitionPolicy.CalculateApparitionChance(0.25f, 0.2f, false, 0.2f);
            float foggyDay = DreadAndApparitionPolicy.CalculateApparitionChance(0.25f, 0.2f, false, 0.8f);
            float foggyNight = DreadAndApparitionPolicy.CalculateApparitionChance(0.25f, 0.2f, true, 0.8f);
            float panickedNight = DreadAndApparitionPolicy.CalculateApparitionChance(0.60f, 0.7f, true, 0.8f);
            float extreme = DreadAndApparitionPolicy.CalculateApparitionChance(1.0f, 1.0f, true, 1.0f);

            Assert.That(calmHarbour, Is.GreaterThanOrEqualTo(0f).And.LessThan(0.02f));
            Assert.That(mildDay, Is.GreaterThan(calmHarbour));
            Assert.That(foggyDay, Is.GreaterThan(mildDay));
            Assert.That(foggyNight, Is.GreaterThan(foggyDay));
            Assert.That(panickedNight, Is.GreaterThan(foggyNight));
            Assert.That(extreme, Is.EqualTo(0.85f).Within(0.0001f));
        }

        [Test]
        public void SelectApparitionKind_IsDeterministicAndEscalatesWithDread()
        {
            Assert.That(DreadAndApparitionPolicy.SelectApparitionKind(0.02f, 0.30f, false), Is.EqualTo(ApparitionKind.None));
            Assert.That(DreadAndApparitionPolicy.SelectApparitionKind(0.02f, 0.95f, false), Is.EqualTo(ApparitionKind.DistantLight));

            ApparitionKind lowMid = DreadAndApparitionPolicy.SelectApparitionKind(0.20f, 0.40f, false);
            Assert.That(lowMid, Is.EqualTo(DreadAndApparitionPolicy.SelectApparitionKind(0.20f, 0.40f, false)));
            Assert.That(lowMid, Is.EqualTo(ApparitionKind.DistantLight));

            Assert.That(DreadAndApparitionPolicy.SelectApparitionKind(0.50f, 0.50f, true), Is.EqualTo(ApparitionKind.FloatingSilhouette));
            Assert.That(DreadAndApparitionPolicy.SelectApparitionKind(0.50f, 0.75f, true), Is.EqualTo(ApparitionKind.WakeShadow));
            Assert.That(DreadAndApparitionPolicy.SelectApparitionKind(0.90f, 0.92f, true), Is.EqualTo(ApparitionKind.InvertedReflection));
        }

        [Test]
        public void CalculateCompassDriftDegrees_IsZeroInCalmWatersAndCappedAtTwentyTwo()
        {
            Assert.That(DreadAndApparitionPolicy.CalculateCompassDriftDegrees(0.0f, 12.5f), Is.EqualTo(0f));
            Assert.That(DreadAndApparitionPolicy.CalculateCompassDriftDegrees(0.249f, 12.5f), Is.EqualTo(0f));

            bool sawPositive = false;
            bool sawNegative = false;
            for (int i = 0; i < 200; i++)
            {
                float t = i * 0.75f;
                float drift = DreadAndApparitionPolicy.CalculateCompassDriftDegrees(1.0f, t);
                Assert.That(drift, Is.InRange(-22f, 22f));
                if (drift > 1f) sawPositive = true;
                if (drift < -1f) sawNegative = true;
            }

            Assert.That(sawPositive, Is.True);
            Assert.That(sawNegative, Is.True);
        }

        [Test]
        public void FormatApparitionNote_IsEmptyForNoneAndNonEmptyForActiveKinds()
        {
            Assert.That(DreadAndApparitionPolicy.FormatApparitionNote(ApparitionKind.None), Is.EqualTo(string.Empty));

            ApparitionKind[] activeKinds =
            {
                ApparitionKind.DistantLight,
                ApparitionKind.FloatingSilhouette,
                ApparitionKind.WakeShadow,
                ApparitionKind.InvertedReflection
            };

            foreach (ApparitionKind kind in activeKinds)
            {
                string note = DreadAndApparitionPolicy.FormatApparitionNote(kind);
                Assert.That(note, Is.Not.Null.And.Not.Empty);
                Assert.That(note.Contains("\n"), Is.False);
            }
        }

        [Test]
        public void PolicyMethods_GuardAgainstNaNAndInfinity()
        {
            float nanChance = DreadAndApparitionPolicy.CalculateApparitionChance(float.NaN, float.PositiveInfinity, false, float.NegativeInfinity);
            Assert.That(float.IsNaN(nanChance) || float.IsInfinity(nanChance), Is.False);
            Assert.That(nanChance, Is.InRange(0f, 0.85f));

            Assert.That(DreadAndApparitionPolicy.SelectApparitionKind(0.9f, float.NaN, true), Is.EqualTo(ApparitionKind.None));
            Assert.That(DreadAndApparitionPolicy.SelectApparitionKind(0.9f, float.PositiveInfinity, true), Is.EqualTo(ApparitionKind.None));
            Assert.That(DreadAndApparitionPolicy.SelectApparitionKind(float.NaN, 0.2f, false), Is.EqualTo(ApparitionKind.None));

            Assert.That(DreadAndApparitionPolicy.CalculateCompassDriftDegrees(float.NaN, 10f), Is.EqualTo(0f));
            Assert.That(DreadAndApparitionPolicy.CalculateCompassDriftDegrees(0.8f, float.NaN), Is.EqualTo(0f));
            Assert.That(DreadAndApparitionPolicy.CalculateCompassDriftDegrees(float.PositiveInfinity, 10f), Is.EqualTo(0f));
            Assert.That(DreadAndApparitionPolicy.CalculateCompassDriftDegrees(0.8f, float.NegativeInfinity), Is.EqualTo(0f));
        }
    }
}
