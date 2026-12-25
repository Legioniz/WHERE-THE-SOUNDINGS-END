using System;
using System.Collections.Generic;
using NUnit.Framework;
using WhereTheSoundingsEnd.Narrative;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class BestiaryProximityTests
    {
        [Test]
        public void SerializeAndDeserialize_RoundTripsCountsAndCloseTimes()
        {
            var sourceCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                { "cod", 3 },
                { "abyssal_predator", 2 },
                { "herring", 1 }
            };
            var sourceTimes = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase)
            {
                { "cod", 12.75f },
                { "abyssal_predator", 35.125f },
                { "kelp", 4.5f }
            };

            string serialized = BestiaryCatalogOverlay.SerializeProgress(sourceCounts, sourceTimes);
            Assert.That(serialized, Is.EqualTo("abyssal_predator:2:35.125;cod:3:12.75;herring:1:0;kelp:0:4.5"));

            var loadedCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var loadedTimes = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
            BestiaryCatalogOverlay.DeserializeProgress(serialized, loadedCounts, loadedTimes);

            Assert.That(loadedCounts["cod"], Is.EqualTo(3));
            Assert.That(loadedTimes["cod"], Is.EqualTo(12.75f).Within(0.001f));
            Assert.That(loadedCounts["abyssal_predator"], Is.EqualTo(2));
            Assert.That(loadedTimes["abyssal_predator"], Is.EqualTo(35.125f).Within(0.001f));
            Assert.That(loadedCounts["herring"], Is.EqualTo(1));
            Assert.That(loadedTimes["herring"], Is.EqualTo(0f).Within(0.001f));
            Assert.That(loadedCounts["kelp"], Is.EqualTo(0));
            Assert.That(loadedTimes["kelp"], Is.EqualTo(4.5f).Within(0.001f));
        }

        [Test]
        public void SerializeAndDeserialize_EmptyAndNullInputsAreSafe()
        {
            Assert.That(BestiaryCatalogOverlay.SerializeProgress(null, null), Is.EqualTo(string.Empty));
            Assert.That(
                BestiaryCatalogOverlay.SerializeProgress(
                    new Dictionary<string, int>(),
                    new Dictionary<string, float>()),
                Is.EqualTo(string.Empty));

            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var times = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
            Assert.DoesNotThrow(() => BestiaryCatalogOverlay.DeserializeProgress(null, counts, times));
            Assert.DoesNotThrow(() => BestiaryCatalogOverlay.DeserializeProgress("", counts, times));
            Assert.DoesNotThrow(() => BestiaryCatalogOverlay.DeserializeProgress("   ;  ", counts, times));
            Assert.DoesNotThrow(() => BestiaryCatalogOverlay.DeserializeProgress("cod:1:2", null, null));
            Assert.That(counts.Count, Is.EqualTo(0));
            Assert.That(times.Count, Is.EqualTo(0));
        }

        [Test]
        public void SerializeAndDeserialize_RejectsMalformedNaNInfinityAndNegativeValues()
        {
            var dirtyCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                { "cod", -2 },
                { "bad:key", 5 },
                { "bad;key", 5 },
                { "rockfish", 0 }
            };
            var dirtyTimes = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase)
            {
                { "cod", float.NaN },
                { "herring", float.PositiveInfinity },
                { "lobster", -9f },
                { "rockfish", 6.25f }
            };

            string serialized = BestiaryCatalogOverlay.SerializeProgress(dirtyCounts, dirtyTimes);
            Assert.That(serialized, Is.EqualTo("rockfish:0:6.25"));

            const string malformedRaw =
                "not_enough_parts;a:b:c:d;:2:3;badcount:xyz:4;badtime:2:abc;" +
                "nan_entry:2:NaN;inf_entry:1:Infinity;neg_entry:-4:-12.5;zero_entry:0:0;cod:2:9.5";

            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var times = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
            BestiaryCatalogOverlay.DeserializeProgress(malformedRaw, counts, times);

            Assert.That(counts.ContainsKey("badcount"), Is.False);
            Assert.That(counts.ContainsKey("badtime"), Is.False);
            Assert.That(counts.ContainsKey("neg_entry"), Is.False);
            Assert.That(counts.ContainsKey("zero_entry"), Is.False);

            Assert.That(counts["nan_entry"], Is.EqualTo(2));
            Assert.That(times["nan_entry"], Is.EqualTo(0f).Within(0.001f));
            Assert.That(counts["inf_entry"], Is.EqualTo(1));
            Assert.That(times["inf_entry"], Is.EqualTo(0f).Within(0.001f));
            Assert.That(counts["cod"], Is.EqualTo(2));
            Assert.That(times["cod"], Is.EqualTo(9.5f).Within(0.001f));
        }
    }
}
