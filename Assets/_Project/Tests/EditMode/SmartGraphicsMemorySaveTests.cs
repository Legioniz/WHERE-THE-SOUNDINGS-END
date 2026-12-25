using NUnit.Framework;
using WhereTheSoundingsEnd.Core;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class SmartGraphicsMemorySaveTests
    {
        [Test]
        public void RayTracingAndGraphicsPolicy_EnablesRtOnlyWhenSupportedAndFallsBackSafely()
        {
            RayTracingProfile ultraSupported = RayTracingAndGraphicsPolicy.ResolveProfile(
                GraphicsQualityTier.UltraRayTraced, true);
            Assert.That(ultraSupported.UseRayTracedReflections, Is.True);
            Assert.That(ultraSupported.UseRayTracedShadows, Is.True);
            Assert.That(ultraSupported.UseScreenSpaceFallback, Is.False);
            Assert.That(ultraSupported.MaxBounces, Is.GreaterThan(0));

            RayTracingProfile ultraFallback = RayTracingAndGraphicsPolicy.ResolveProfile(
                GraphicsQualityTier.UltraRayTraced, false);
            Assert.That(ultraFallback.Tier, Is.EqualTo(GraphicsQualityTier.High));
            Assert.That(ultraFallback.UseRayTracedReflections, Is.False);
            Assert.That(ultraFallback.UseScreenSpaceFallback, Is.True);

            RayTracingProfile low = RayTracingAndGraphicsPolicy.ResolveProfile(
                GraphicsQualityTier.Low, false);
            Assert.That(low.ReflectionResolutionScale, Is.EqualTo(0.25f).Within(0.001f));
        }

        [Test]
        public void SmartMemoryBudgetPolicy_EscalatesCleanupAndPoolTrimmingUnderPressure()
        {
            MemoryBudgetRecommendation normal = SmartMemoryBudgetPolicy.Evaluate(400L, 1000L);
            MemoryBudgetRecommendation elevated = SmartMemoryBudgetPolicy.Evaluate(750L, 1000L);
            MemoryBudgetRecommendation critical = SmartMemoryBudgetPolicy.Evaluate(920L, 1000L);

            Assert.That(normal.Pressure, Is.EqualTo(MemoryPressureLevel.Normal));
            Assert.That(normal.RequestUnusedAssetCleanup, Is.False);

            Assert.That(elevated.Pressure, Is.EqualTo(MemoryPressureLevel.Elevated));
            Assert.That(elevated.RequestUnusedAssetCleanup, Is.True);
            Assert.That(elevated.PoolCapacityMultiplier, Is.LessThan(normal.PoolCapacityMultiplier));

            Assert.That(critical.Pressure, Is.EqualTo(MemoryPressureLevel.Critical));
            Assert.That(critical.PoolCapacityMultiplier, Is.LessThan(elevated.PoolCapacityMultiplier));
            Assert.That(critical.DetailLodMultiplier, Is.LessThan(elevated.DetailLodMultiplier));
        }

        [Test]
        public void SmartSavePolicy_SkipsUnchangedAutosaveFingerprints()
        {
            ulong hashA = SmartSavePolicy.ComputeContentFingerprint("{\"day\":1,\"wallet\":2500}");
            ulong hashB = SmartSavePolicy.ComputeContentFingerprint("{\"day\":1,\"wallet\":2500}");
            ulong hashC = SmartSavePolicy.ComputeContentFingerprint("{\"day\":1,\"wallet\":2600}");

            Assert.That(SmartSavePolicy.ShouldWriteAutosave(false, 0UL, hashA), Is.True);
            Assert.That(SmartSavePolicy.ShouldWriteAutosave(true, hashA, hashB), Is.False);
            Assert.That(SmartSavePolicy.ShouldWriteAutosave(true, hashA, hashC), Is.True);
        }
    }
}
