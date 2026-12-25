using System;
using System.Collections.Generic;
using UnityEngine;
using WhereTheSoundingsEnd.Inventory;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Economy
{
    /// <summary>
    /// Periodically updates freshness for perishable catch placements in the spatial cargo hold
    /// using sea state, night cooling, ice-pack state, and kelp packing bonuses.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CatchFreshnessMonitor : MonoBehaviour
    {
        private const string KelpItemId = "SUP-KELP";

        [Header("References")]
        [SerializeField] private SpatialCargoHold cargoHold;
        [SerializeField] private SeaStateDirector seaStateDirector;

        [Header("Freshness Simulation")]
        [SerializeField, Min(0.1f)] private float updateIntervalSeconds = 1f;
        [SerializeField] private bool hasIcePack;

        private float elapsedSinceStep;
        private float accumulatedGameMinutes;

        public float AverageFreshness01 { get; private set; } = 1f;
        public CatchFreshnessGrade AverageGrade { get; private set; } = CatchFreshnessGrade.Prime;
        public int SpoiledLotCount { get; private set; }
        public bool HasIcePack => hasIcePack;
        public bool HasKelpPacking { get; private set; }

        public void SetIcePackActive(bool active)
        {
            hasIcePack = active;
        }

        public void Configure(SpatialCargoHold hold, SeaStateDirector seaState)
        {
            cargoHold = hold;
            seaStateDirector = seaState;
            RefreshSummary();
        }

        private void Awake()
        {
            if (cargoHold == null)
                cargoHold = FindFirstObjectByType<SpatialCargoHold>();
            if (seaStateDirector == null)
                seaStateDirector = FindFirstObjectByType<SeaStateDirector>();

            RefreshSummary();
        }

        private void Update()
        {
            elapsedSinceStep += Time.deltaTime;
            if (seaStateDirector != null && seaStateDirector.IsAdvancing)
            {
                accumulatedGameMinutes += seaStateDirector.LastGameDeltaSeconds / 60f;
            }
            else if (seaStateDirector == null)
            {
                accumulatedGameMinutes += Time.deltaTime / 60f;
            }

            if (elapsedSinceStep < updateIntervalSeconds)
                return;

            float deltaMinutes = accumulatedGameMinutes;
            elapsedSinceStep = 0f;
            accumulatedGameMinutes = 0f;

            if (deltaMinutes > 0f)
                StepFreshness(deltaMinutes);
            else
                RefreshSummary();
        }

        /// <summary>
        /// Applies freshness decay across perishable placements for the supplied elapsed game minutes
        /// and updates summary telemetry.
        /// </summary>
        public void StepFreshness(float deltaMinutes)
        {
            if (cargoHold == null || cargoHold.Placements == null)
            {
                ResetSummary();
                return;
            }

            IReadOnlyList<CargoPlacement> placements = cargoHold.Placements;
            HasKelpPacking = DetectKelpPacking(placements);
            bool effectiveIce = hasIcePack || DetectIceItem(placements);
            float stormIntensity = seaStateDirector != null ? seaStateDirector.SeaDisturbance : 0f;
            bool isNight = seaStateDirector != null && seaStateDirector.IsNight;

            float rate = CatchFreshnessAndIcePolicy.CalculateSpoilageRatePerMinute(
                effectiveIce,
                HasKelpPacking,
                stormIntensity,
                isNight);

            float freshnessSum = 0f;
            int lotCount = 0;
            int spoiledCount = 0;

            for (int i = 0; i < placements.Count; i++)
            {
                CargoPlacement placement = placements[i];
                if (placement == null || placement.quantity <= 0)
                    continue;

                if (!IsPerishableCatch(placement.itemId))
                    continue;

                placement.freshness = CatchFreshnessAndIcePolicy.AdvanceFreshness(
                    placement.freshness,
                    deltaMinutes,
                    rate);

                freshnessSum += placement.freshness;
                lotCount++;

                if (CatchFreshnessAndIcePolicy.GetGrade(placement.freshness) == CatchFreshnessGrade.Spoiled)
                    spoiledCount++;
            }

            ApplySummary(freshnessSum, lotCount, spoiledCount);
        }

        /// <summary>
        /// Recomputes summary telemetry without advancing decay.
        /// </summary>
        public void RefreshSummary()
        {
            if (cargoHold == null || cargoHold.Placements == null)
            {
                ResetSummary();
                return;
            }

            IReadOnlyList<CargoPlacement> placements = cargoHold.Placements;
            HasKelpPacking = DetectKelpPacking(placements);

            float freshnessSum = 0f;
            int lotCount = 0;
            int spoiledCount = 0;

            for (int i = 0; i < placements.Count; i++)
            {
                CargoPlacement placement = placements[i];
                if (placement == null || placement.quantity <= 0)
                    continue;

                if (!IsPerishableCatch(placement.itemId))
                    continue;

                float clamped = Mathf.Clamp01(float.IsNaN(placement.freshness) ? 0f : placement.freshness);
                freshnessSum += clamped;
                lotCount++;

                if (CatchFreshnessAndIcePolicy.GetGrade(clamped) == CatchFreshnessGrade.Spoiled)
                    spoiledCount++;
            }

            ApplySummary(freshnessSum, lotCount, spoiledCount);
        }

        private bool IsPerishableCatch(string itemId)
        {
            if (cargoHold == null || string.IsNullOrWhiteSpace(itemId))
                return false;

            CargoItemDefinition definition = cargoHold.GetItemDefinition(itemId);
            if (definition == null)
                return false;

            return definition.Category == CargoItemCategory.Fish ||
                   definition.Category == CargoItemCategory.Shellfish ||
                   definition.Category == CargoItemCategory.Cephalopod;
        }

        private static bool DetectKelpPacking(IReadOnlyList<CargoPlacement> placements)
        {
            for (int i = 0; i < placements.Count; i++)
            {
                CargoPlacement placement = placements[i];
                if (placement == null || placement.quantity <= 0 || string.IsNullOrWhiteSpace(placement.itemId))
                    continue;

                if (string.Equals(placement.itemId, KelpItemId, StringComparison.OrdinalIgnoreCase) ||
                    placement.itemId.IndexOf("kelp", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool DetectIceItem(IReadOnlyList<CargoPlacement> placements)
        {
            for (int i = 0; i < placements.Count; i++)
            {
                CargoPlacement placement = placements[i];
                if (placement == null || placement.quantity <= 0 || string.IsNullOrWhiteSpace(placement.itemId))
                    continue;

                if (placement.itemId.IndexOf("ice", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }

            return false;
        }

        private void ApplySummary(float freshnessSum, int lotCount, int spoiledCount)
        {
            if (lotCount <= 0)
            {
                ResetSummary();
                return;
            }

            AverageFreshness01 = Mathf.Clamp01(freshnessSum / lotCount);
            AverageGrade = CatchFreshnessAndIcePolicy.GetGrade(AverageFreshness01);
            SpoiledLotCount = spoiledCount;
        }

        private void ResetSummary()
        {
            AverageFreshness01 = 1f;
            AverageGrade = CatchFreshnessGrade.Prime;
            SpoiledLotCount = 0;
        }
    }
}
