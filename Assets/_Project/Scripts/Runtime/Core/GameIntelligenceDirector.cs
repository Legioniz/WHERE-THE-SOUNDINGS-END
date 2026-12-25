using UnityEngine;
using UnityEngine.Profiling;
using WhereTheSoundingsEnd.CameraSystem;
using WhereTheSoundingsEnd.Economy;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Core
{
    /// <summary>
    /// Lightweight scene-level coordinator connecting adaptive pacing, graphics/RT tier selection,
    /// memory budget monitoring, and accessibility controls into one readable snapshot.
    /// Does not replace existing simulation owners; it observes and advises them.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameIntelligenceDirector : MonoBehaviour
    {
        [Header("Quality & Memory Targets")]
        [SerializeField] private GraphicsQualityTier requestedQualityTier = GraphicsQualityTier.High;
        [SerializeField, Min(64)] private int memoryBudgetMegabytes = 1536;
        [SerializeField, Min(0.25f)] private float evaluationIntervalSeconds = 1.0f;

        [Header("Optional Scene Owners")]
        [SerializeField] private SeaStateDirector seaState;
        [SerializeField] private VesselConditionController vesselCondition;
        [SerializeField] private VesselFuelController fuelController;
        [SerializeField] private MaritimeEventDirector eventDirector;
        [SerializeField] private SmartHapticsAndCameraFxController hapticsAndFx;

        private float nextEvaluationTime;
        private int consecutiveEventsPrevented;
        private int consecutiveFailures;

        public AdaptivePacingState CurrentPacing { get; private set; }
        public RayTracingProfile ActiveGraphicsProfile { get; private set; }
        public MemoryBudgetRecommendation CurrentMemoryBudget { get; private set; }

        public void SetRequestedQualityTier(GraphicsQualityTier tier)
        {
            requestedQualityTier = tier;
            ActiveGraphicsProfile = RayTracingAndGraphicsPolicy.ResolveProfile(
                requestedQualityTier, SystemInfo.supportsRayTracing);
        }

        public void RecordEventPrevented()
        {
            consecutiveEventsPrevented++;
            consecutiveFailures = 0;
        }

        public void RecordEventFailure()
        {
            consecutiveFailures++;
            consecutiveEventsPrevented = 0;
        }

        private void Awake()
        {
            if (seaState == null) seaState = FindFirstObjectByType<SeaStateDirector>();
            if (vesselCondition == null) vesselCondition = FindFirstObjectByType<VesselConditionController>();
            if (fuelController == null) fuelController = FindFirstObjectByType<VesselFuelController>();
            if (eventDirector == null) eventDirector = FindFirstObjectByType<MaritimeEventDirector>();
            if (hapticsAndFx == null) hapticsAndFx = FindFirstObjectByType<SmartHapticsAndCameraFxController>();

            ActiveGraphicsProfile = RayTracingAndGraphicsPolicy.ResolveProfile(
                requestedQualityTier, SystemInfo.supportsRayTracing);
            EvaluateNow();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextEvaluationTime) return;
            nextEvaluationTime = Time.unscaledTime + Mathf.Max(0.25f, evaluationIntervalSeconds);
            EvaluateNow();
        }

        public void EvaluateNow()
        {
            float hullNorm = vesselCondition != null ? Mathf.Clamp01(vesselCondition.HullIntegrity / 100f) : 1f;
            float fuelNorm = fuelController != null ? fuelController.FuelRatio : 1f;
            float panic = seaState != null ? seaState.PanicLevel : 0f;
            float harshness = eventDirector != null ? eventDirector.CurrentHarshness : 0f;
            float creatureThreat = hapticsAndFx != null ? hapticsAndFx.CurrentEffects.ChromaticShift : 0f;

            CurrentPacing = GameIntelligencePolicy.EvaluatePacing(
                hullNorm, fuelNorm, panic, harshness, creatureThreat,
                consecutiveEventsPrevented, consecutiveFailures);

            long allocated = Profiler.GetTotalAllocatedMemoryLong();
            long budgetBytes = (long)Mathf.Max(64, memoryBudgetMegabytes) * 1024L * 1024L;
            CurrentMemoryBudget = SmartMemoryBudgetPolicy.Evaluate(allocated, budgetBytes);
        }
    }
}
