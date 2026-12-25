using UnityEngine;

namespace WhereTheSoundingsEnd.Core
{
    public enum GraphicsQualityTier
    {
        Low,
        Medium,
        High,
        UltraRayTraced
    }

    public readonly struct RayTracingProfile
    {
        public readonly GraphicsQualityTier Tier;
        public readonly bool UseRayTracedReflections;
        public readonly bool UseRayTracedShadows;
        public readonly bool UseScreenSpaceFallback;
        public readonly int MaxBounces;
        public readonly float ReflectionResolutionScale;
        public readonly int MaxRaysPerPixel;

        public RayTracingProfile(
            GraphicsQualityTier tier,
            bool useRayTracedReflections,
            bool useRayTracedShadows,
            bool useScreenSpaceFallback,
            int maxBounces,
            float reflectionResolutionScale,
            int maxRaysPerPixel)
        {
            Tier = tier;
            UseRayTracedReflections = useRayTracedReflections;
            UseRayTracedShadows = useRayTracedShadows;
            UseScreenSpaceFallback = useScreenSpaceFallback;
            MaxBounces = Mathf.Max(0, maxBounces);
            ReflectionResolutionScale = Mathf.Clamp(reflectionResolutionScale, 0.25f, 1.0f);
            MaxRaysPerPixel = Mathf.Max(0, maxRaysPerPixel);
        }
    }

    /// <summary>
    /// Selects a safe ray-tracing / reflection profile matching hardware capability.
    /// Because this project uses URP 17.3.0, UltraRayTraced gracefully falls back to
    /// screen-space/planar reflection settings when DXR ray tracing is unavailable.
    /// </summary>
    public static class RayTracingAndGraphicsPolicy
    {
        public static RayTracingProfile ResolveProfile(GraphicsQualityTier requestedTier, bool hardwareSupportsRayTracing)
        {
            if (requestedTier == GraphicsQualityTier.UltraRayTraced && hardwareSupportsRayTracing)
            {
                return new RayTracingProfile(
                    GraphicsQualityTier.UltraRayTraced,
                    useRayTracedReflections: true,
                    useRayTracedShadows: true,
                    useScreenSpaceFallback: false,
                    maxBounces: 2,
                    reflectionResolutionScale: 1.0f,
                    maxRaysPerPixel: 2);
            }

            if (requestedTier == GraphicsQualityTier.UltraRayTraced || requestedTier == GraphicsQualityTier.High)
            {
                return new RayTracingProfile(
                    GraphicsQualityTier.High,
                    useRayTracedReflections: false,
                    useRayTracedShadows: false,
                    useScreenSpaceFallback: true,
                    maxBounces: 0,
                    reflectionResolutionScale: 0.75f,
                    maxRaysPerPixel: 0);
            }

            if (requestedTier == GraphicsQualityTier.Medium)
            {
                return new RayTracingProfile(
                    GraphicsQualityTier.Medium,
                    useRayTracedReflections: false,
                    useRayTracedShadows: false,
                    useScreenSpaceFallback: true,
                    maxBounces: 0,
                    reflectionResolutionScale: 0.5f,
                    maxRaysPerPixel: 0);
            }

            return new RayTracingProfile(
                GraphicsQualityTier.Low,
                useRayTracedReflections: false,
                useRayTracedShadows: false,
                useScreenSpaceFallback: false,
                maxBounces: 0,
                reflectionResolutionScale: 0.25f,
                maxRaysPerPixel: 0);
        }
    }

    public enum MemoryPressureLevel
    {
        Normal,
        Elevated,
        Critical
    }

    public readonly struct MemoryBudgetRecommendation
    {
        public readonly MemoryPressureLevel Pressure;
        public readonly float UsageRatio;
        public readonly float PoolCapacityMultiplier;
        public readonly float DetailLodMultiplier;
        public readonly bool RequestUnusedAssetCleanup;

        public MemoryBudgetRecommendation(
            MemoryPressureLevel pressure,
            float usageRatio,
            float poolCapacityMultiplier,
            float detailLodMultiplier,
            bool requestUnusedAssetCleanup)
        {
            Pressure = pressure;
            UsageRatio = Mathf.Clamp01(usageRatio);
            PoolCapacityMultiplier = Mathf.Clamp(poolCapacityMultiplier, 0.25f, 1.0f);
            DetailLodMultiplier = Mathf.Clamp(detailLodMultiplier, 0.4f, 1.0f);
            RequestUnusedAssetCleanup = requestUnusedAssetCleanup;
        }
    }

    /// <summary>
    /// Adaptive memory-budget policy for trimming pools and scheduling idle cleanup
    /// before memory pressure triggers garbage-collection hitches.
    /// </summary>
    public static class SmartMemoryBudgetPolicy
    {
        public static MemoryBudgetRecommendation Evaluate(long allocatedBytes, long budgetBytes)
        {
            if (budgetBytes <= 0L || allocatedBytes < 0L)
            {
                return new MemoryBudgetRecommendation(MemoryPressureLevel.Normal, 0f, 1.0f, 1.0f, false);
            }

            float ratio = Mathf.Clamp01(allocatedBytes / (float)budgetBytes);
            if (ratio >= 0.88f)
            {
                return new MemoryBudgetRecommendation(MemoryPressureLevel.Critical, ratio, 0.40f, 0.55f, true);
            }

            if (ratio >= 0.70f)
            {
                return new MemoryBudgetRecommendation(MemoryPressureLevel.Elevated, ratio, 0.70f, 0.80f, true);
            }

            return new MemoryBudgetRecommendation(MemoryPressureLevel.Normal, ratio, 1.0f, 1.0f, false);
        }
    }

    /// <summary>
    /// Smart save fingerprinting helpers that skip redundant autosave writes when
    /// the serialized campaign payload has not meaningfully changed.
    /// </summary>
    public static class SmartSavePolicy
    {
        public static ulong ComputeContentFingerprint(string serializedPayload)
        {
            return SeededRandomRegistry.Hash64(serializedPayload ?? string.Empty);
        }

        public static bool ShouldWriteAutosave(bool hasPreviousHash, ulong previousHash, ulong currentHash)
        {
            if (!hasPreviousHash) return true;
            return previousHash != currentHash;
        }
    }
}
