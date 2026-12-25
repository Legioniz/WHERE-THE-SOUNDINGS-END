using System;
using System.Collections.Generic;
using NUnit.Framework;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class AnomalySignatureTests
    {
        [Test]
        public void CalculateAnomalyIntensity_IsBoundedAndMonotonicAcrossInputs()
        {
            float baseline = AnomalySignaturePolicy.CalculateAnomalyIntensity(0f, 0f, 0f, false);
            float withDisturbance = AnomalySignaturePolicy.CalculateAnomalyIntensity(0.6f, 0f, 0f, false);
            float withPanic = AnomalySignaturePolicy.CalculateAnomalyIntensity(0f, 0.6f, 0f, false);
            float withDepth = AnomalySignaturePolicy.CalculateAnomalyIntensity(0f, 0f, 120f, false);
            float withNight = AnomalySignaturePolicy.CalculateAnomalyIntensity(0f, 0f, 0f, true);
            float extreme = AnomalySignaturePolicy.CalculateAnomalyIntensity(10f, 10f, 5000f, true);

            Assert.That(baseline, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(withDisturbance, Is.GreaterThan(baseline).And.LessThanOrEqualTo(1f));
            Assert.That(withPanic, Is.GreaterThan(baseline).And.LessThanOrEqualTo(1f));
            Assert.That(withDepth, Is.GreaterThan(baseline).And.LessThanOrEqualTo(1f));
            Assert.That(withNight, Is.GreaterThan(baseline).And.LessThanOrEqualTo(1f));
            Assert.That(extreme, Is.InRange(0f, 1f));
        }

        [Test]
        public void EvaluateAnomaly_NearHarbourNeverReturnsAggressiveAnomalies()
        {
            for (int i = 0; i <= 20; i++)
            {
                float intensity = i / 20f;
                for (int r = 0; r <= 40; r++)
                {
                    float roll = r / 40f;
                    DeckAnomalyKind kind = AnomalySignaturePolicy.EvaluateAnomaly(intensity, roll, true);
                    Assert.That(
                        kind == DeckAnomalyKind.None ||
                        kind == DeckAnomalyKind.ColdSpot ||
                        kind == DeckAnomalyKind.PhantomBell,
                        Is.True,
                        $"Unexpected harbour anomaly {kind} at intensity={intensity}, roll={roll}");
                }
            }
        }

        [Test]
        public void EvaluateAnomaly_OpenSeaCoversAllAnomalyKindsAtHighIntensity()
        {
            var seen = new HashSet<DeckAnomalyKind>();
            for (int r = 0; r <= 100; r++)
            {
                float roll = r / 100f;
                seen.Add(AnomalySignaturePolicy.EvaluateAnomaly(0.95f, roll, false));
            }

            Assert.That(seen.Contains(DeckAnomalyKind.None), Is.True);
            Assert.That(seen.Contains(DeckAnomalyKind.ColdSpot), Is.True);
            Assert.That(seen.Contains(DeckAnomalyKind.PhantomBell), Is.True);
            Assert.That(seen.Contains(DeckAnomalyKind.WrongDepthEcho), Is.True);
            Assert.That(seen.Contains(DeckAnomalyKind.BioluminescentWake), Is.True);
            Assert.That(seen.Contains(DeckAnomalyKind.HullKnock), Is.True);
        }

        [Test]
        public void GetAnomalySensoryNote_IsCompleteAndDistinctForAllKinds()
        {
            Assert.That(AnomalySignaturePolicy.GetAnomalySensoryNote(DeckAnomalyKind.None), Is.EqualTo(string.Empty));

            var notes = new HashSet<string>(StringComparer.Ordinal);
            foreach (DeckAnomalyKind kind in Enum.GetValues(typeof(DeckAnomalyKind)))
            {
                if (kind == DeckAnomalyKind.None)
                    continue;

                string note = AnomalySignaturePolicy.GetAnomalySensoryNote(kind);
                Assert.That(string.IsNullOrWhiteSpace(note), Is.False, $"Missing sensory note for {kind}");
                Assert.That(notes.Add(note), Is.True, $"Duplicate sensory note for {kind}");
            }
        }

        [Test]
        public void CalculateTemperatureDropCelsius_IsNonPositiveFiniteAndScalesWithIntensity()
        {
            Assert.That(AnomalySignaturePolicy.CalculateTemperatureDropCelsius(DeckAnomalyKind.None, 1f), Is.EqualTo(0f));
            Assert.That(AnomalySignaturePolicy.CalculateTemperatureDropCelsius(DeckAnomalyKind.ColdSpot, 0f), Is.EqualTo(0f));

            float coldHalf = AnomalySignaturePolicy.CalculateTemperatureDropCelsius(DeckAnomalyKind.ColdSpot, 0.5f);
            float coldFull = AnomalySignaturePolicy.CalculateTemperatureDropCelsius(DeckAnomalyKind.ColdSpot, 1.0f);
            Assert.That(coldFull, Is.EqualTo(-7.5f).Within(0.001f));
            Assert.That(coldHalf, Is.GreaterThan(coldFull).And.LessThan(0f));

            foreach (DeckAnomalyKind kind in Enum.GetValues(typeof(DeckAnomalyKind)))
            {
                float drop = AnomalySignaturePolicy.CalculateTemperatureDropCelsius(kind, 0.8f);
                Assert.That(float.IsNaN(drop) || float.IsInfinity(drop), Is.False);
                Assert.That(drop, Is.LessThanOrEqualTo(0f));
            }
        }

        [Test]
        public void PolicyMethods_HandleNaNAndInfinitySafely()
        {
            float nanIntensity = AnomalySignaturePolicy.CalculateAnomalyIntensity(
                float.NaN, float.PositiveInfinity, float.NegativeInfinity, false);
            Assert.That(float.IsNaN(nanIntensity) || float.IsInfinity(nanIntensity), Is.False);
            Assert.That(nanIntensity, Is.EqualTo(0f));

            Assert.That(AnomalySignaturePolicy.EvaluateAnomaly(float.NaN, 0.1f, false), Is.EqualTo(DeckAnomalyKind.None));
            Assert.That(AnomalySignaturePolicy.EvaluateAnomaly(0.8f, float.NaN, false), Is.EqualTo(DeckAnomalyKind.None));
            Assert.That(AnomalySignaturePolicy.EvaluateAnomaly(float.PositiveInfinity, 0.1f, false), Is.EqualTo(DeckAnomalyKind.None));
            Assert.That(AnomalySignaturePolicy.EvaluateAnomaly(0.8f, float.NegativeInfinity, true), Is.EqualTo(DeckAnomalyKind.None));

            float nanDrop = AnomalySignaturePolicy.CalculateTemperatureDropCelsius(DeckAnomalyKind.ColdSpot, float.NaN);
            float infDrop = AnomalySignaturePolicy.CalculateTemperatureDropCelsius(DeckAnomalyKind.ColdSpot, float.PositiveInfinity);
            Assert.That(nanDrop, Is.EqualTo(0f));
            Assert.That(infDrop, Is.EqualTo(0f));
        }
    }
}
