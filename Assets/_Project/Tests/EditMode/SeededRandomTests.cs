using NUnit.Framework;
using WhereTheSoundingsEnd.Core;
using WhereTheSoundingsEnd.Persistence;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class SeededRandomTests
    {
        [Test]
        public void Pcg32Random_FromState_ContinuesExactSequence()
        {
            Pcg32Random original = new Pcg32Random(123456789UL, 99UL);
            original.NextUInt();
            original.NextUInt();

            ulong savedState = original.State;
            ulong savedIncrement = original.Increment;

            uint expected1 = original.NextUInt();
            uint expected2 = original.NextUInt();
            float expectedFloat = original.NextFloat();

            Pcg32Random restored = Pcg32Random.FromState(savedState, savedIncrement);
            Assert.That(restored.NextUInt(), Is.EqualTo(expected1));
            Assert.That(restored.NextUInt(), Is.EqualTo(expected2));
            Assert.That(restored.NextFloat(), Is.EqualTo(expectedFloat));
        }

        [Test]
        public void Pcg32Random_NextRange_StaysWithinBoundsAndHandlesInvalidInputs()
        {
            Pcg32Random rng = new Pcg32Random(42UL, 7UL);
            for (int i = 0; i < 64; i++)
            {
                float value = rng.NextRange(10f, 20f);
                Assert.That(value, Is.GreaterThanOrEqualTo(10f).And.LessThanOrEqualTo(20f));
            }

            Assert.That(rng.NextRange(5f, 5f), Is.EqualTo(5f));
            Assert.That(rng.NextRange(float.NaN, 10f), Is.EqualTo(0f));
        }

        [Test]
        public void SeededRandomRegistry_IsolatesStreamsAndRoundTripsThroughSaveData()
        {
            SeededRandomRegistry first = new SeededRandomRegistry("greyhaven-test-seed");
            Pcg32Random fishingA = first.GetStream(SeededRandomRegistry.FishingStreamId);
            Pcg32Random weatherA = first.GetStream(SeededRandomRegistry.SeaStateStreamId);

            // Advance fishing stream heavily; weather stream must match a fresh registry.
            for (int i = 0; i < 25; i++) fishingA.NextUInt();
            uint weatherFirst = weatherA.NextUInt();

            SeededRandomRegistry fresh = new SeededRandomRegistry("greyhaven-test-seed");
            Assert.That(fresh.GetStream(SeededRandomRegistry.SeaStateStreamId).NextUInt(), Is.EqualTo(weatherFirst));

            SaveGameData snapshot = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            first.CaptureSaveData(snapshot);

            string error;
            Assert.That(SaveGameDataMigration.TryPrepare(snapshot, out error), Is.True, error);

            uint nextFishing = fishingA.NextUInt();
            uint nextWeather = weatherA.NextUInt();

            SeededRandomRegistry restored = new SeededRandomRegistry("different-seed");
            restored.RestoreSaveData(snapshot);
            Assert.That(restored.WorldSeed, Is.EqualTo("greyhaven-test-seed"));
            Assert.That(restored.GetStream(SeededRandomRegistry.FishingStreamId).NextUInt(), Is.EqualTo(nextFishing));
            Assert.That(restored.GetStream(SeededRandomRegistry.SeaStateStreamId).NextUInt(), Is.EqualTo(nextWeather));
        }

        [Test]
        public void SeededRandomRegistry_RejectsMalformedStreamState()
        {
            SaveGameData snapshot = SaveGameData.CreateNew(1, "Greyhaven_Blockout");
            snapshot.progress.randomStreams.Add(new RandomStreamSaveData
            {
                streamId = SeededRandomRegistry.FishingStreamId,
                state = "not-a-number",
                increment = "11"
            });

            SeededRandomRegistry registry = new SeededRandomRegistry("seed");
            string error;
            Assert.That(registry.TryValidateSaveData(snapshot, out error), Is.False);
            Assert.That(error, Does.Contain("unparseable"));
        }

        [Test]
        public void SeededRandomRegistry_CreateKeyed_IsOrderIndependent()
        {
            Pcg32Random a = SeededRandomRegistry.CreateKeyed("seed-alpha", "region:greyhaven:loot:01");
            Pcg32Random b = SeededRandomRegistry.CreateKeyed("seed-alpha", "region:greyhaven:loot:01");
            Pcg32Random other = SeededRandomRegistry.CreateKeyed("seed-alpha", "region:greyhaven:loot:02");

            uint firstA = a.NextUInt();
            Assert.That(b.NextUInt(), Is.EqualTo(firstA));
            Assert.That(other.NextUInt(), Is.Not.EqualTo(firstA));
        }

        [Test]
        public void PityCounterPolicy_ScalesBoundedProbabilityAndReducesDryWait()
        {
            Assert.That(PityCounterPolicy.CalculateEffectiveProbability(0.055f, 0, 0.015f, 0.16f),
                Is.EqualTo(0.055f).Within(0.0001f));
            Assert.That(PityCounterPolicy.CalculateEffectiveProbability(0.055f, 20, 0.015f, 0.16f),
                Is.EqualTo(0.16f).Within(0.0001f));
            Assert.That(PityCounterPolicy.CalculateWaitMultiplier(0), Is.EqualTo(1f));
            Assert.That(PityCounterPolicy.CalculateWaitMultiplier(3), Is.EqualTo(0.76f).Within(0.0001f));
            Assert.That(PityCounterPolicy.CalculateWaitMultiplier(20), Is.EqualTo(0.55f).Within(0.0001f));
        }
    }
}
