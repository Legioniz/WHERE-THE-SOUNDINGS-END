using System;
using System.Collections.Generic;
using UnityEngine;
using WhereTheSoundingsEnd.Boat;
using WhereTheSoundingsEnd.Economy;
using WhereTheSoundingsEnd.Inventory;
using WhereTheSoundingsEnd.Narrative;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Core
{
    /// <summary>
    /// Unified gameplay integration hub linking newly landed catches to side-quest
    /// progression, catch-streak multipliers, Voyage Rank XP, and a compact top-right
    /// captain telemetry badge. Persistent state uses the current save schema v10.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MajorUpdateCoordinator : MonoBehaviour
    {
        private readonly HashSet<string> observedPlacementIds = new HashSet<string>(StringComparer.Ordinal);
        private bool seededPlacements;
        private LighthouseNightCrossingStage nightCrossingStage;
        private string nightCrossingStatus = string.Empty;

        private SpatialCargoHold cargoHold;
        private Rigidbody vesselBody;
        private VesselConditionController vesselCondition;
        private VesselFuelController fuelController;
        private MaritimeEventDirector eventDirector;
        private QuestLogOverlay questLog;
        private BountyAndBatchOrderBoard orderBoard;
        private CatchFreshnessMonitor freshnessMonitor;
        private BilgePumpController bilgePump;
        private SeaStateDirector seaState;
        private FishingSystemDirector fishingSystem;
        private ReadyToPlayHudOverlay hudOverlay;

        private int sessionCatchesLanded;
        private int consecutiveCleanLandings;
        private GUIStyle statusStyle;

        public int SessionCatchesLanded => sessionCatchesLanded;
        public int ConsecutiveCleanLandings => consecutiveCleanLandings;
        public float StreakMultiplier => FishingSimulationPolicy.CalculateCatchStreakBonus(consecutiveCleanLandings);
        public VoyageRankSnapshot CurrentRank { get; private set; } = VoyageMilestonePolicy.EvaluateRank(0);

        private void Awake()
        {
            cargoHold = FindFirstObjectByType<SpatialCargoHold>();
            vesselBody = cargoHold != null ? cargoHold.GetComponent<Rigidbody>() : null;
            vesselCondition = cargoHold != null
                ? cargoHold.GetComponent<VesselConditionController>()
                : FindFirstObjectByType<VesselConditionController>();
            fuelController = cargoHold != null
                ? cargoHold.GetComponent<VesselFuelController>()
                : FindFirstObjectByType<VesselFuelController>();
            eventDirector = FindFirstObjectByType<MaritimeEventDirector>();
            questLog = FindFirstObjectByType<QuestLogOverlay>();
            orderBoard = FindFirstObjectByType<BountyAndBatchOrderBoard>();
            freshnessMonitor = FindFirstObjectByType<CatchFreshnessMonitor>();
            bilgePump = FindFirstObjectByType<BilgePumpController>();
            seaState = FindFirstObjectByType<SeaStateDirector>();
            fishingSystem = FindFirstObjectByType<FishingSystemDirector>();
            hudOverlay = FindFirstObjectByType<ReadyToPlayHudOverlay>();
            SeedExistingPlacements();
            RefreshRank();
        }

        private void Update()
        {
            PollNewCargoForQuestsAndStreaks();
            CheckNightCrossingQuest();
            RefreshRank();
        }

        private void SeedExistingPlacements()
        {
            if (cargoHold == null || cargoHold.Placements == null) return;
            observedPlacementIds.Clear();
            IReadOnlyList<CargoPlacement> list = cargoHold.Placements;
            for (int i = 0; i < list.Count; i++)
            {
                CargoPlacement p = list[i];
                if (p != null && !string.IsNullOrEmpty(p.instanceId))
                    observedPlacementIds.Add(p.instanceId);
            }
            seededPlacements = true;
        }

        private void PollNewCargoForQuestsAndStreaks()
        {
            if (cargoHold == null)
            {
                cargoHold = FindFirstObjectByType<SpatialCargoHold>();
                if (cargoHold == null) return;
            }
            if (!seededPlacements)
            {
                SeedExistingPlacements();
                return;
            }

            IReadOnlyList<CargoPlacement> placements = cargoHold.Placements;
            if (placements == null) return;

            for (int i = 0; i < placements.Count; i++)
            {
                CargoPlacement p = placements[i];
                if (p == null || string.IsNullOrEmpty(p.instanceId)) continue;
                if (!observedPlacementIds.Add(p.instanceId)) continue;

                CargoItemDefinition def = cargoHold.GetItemDefinition(p.itemId);
                string key = ((p.itemId ?? string.Empty) + " " + (def != null ? def.DisplayName : string.Empty)).ToLowerInvariant();
                bool isJunk = key.Contains("jnk") || key.Contains("junk") || key.Contains("tin") || key.Contains("boot") || key.Contains("chain") || key.Contains("crate") || key.Contains("drum");
                bool isAberrant = (def != null && def.IsAberrant) || key.Contains("aberrant");
                string catchRegionId = p.catchRegionId ?? string.Empty;
                bool isCatch = def != null && (
                    def.Category == CargoItemCategory.Fish ||
                    def.Category == CargoItemCategory.Shellfish ||
                    def.Category == CargoItemCategory.Cephalopod ||
                    def.Category == CargoItemCategory.Seaweed);

                if (isCatch || isJunk)
                {
                    sessionCatchesLanded++;
                    if (isJunk) consecutiveCleanLandings = 0;
                    else consecutiveCleanLandings++;
                }

                if (questLog != null)
                {
                    if (isJunk)
                        questLog.AdvanceQuestProgress("side.tomas.clear_harbour_junk", 1);

                    if (def != null && QuestCargoProgressPolicy.ShouldCountInezBaitAndNet(
                            catchRegionId, def.Category, p.catchLegal, isAberrant))
                        questLog.AdvanceQuestProgress("side.inez.bait_and_net", 1);

                    if (def != null && QuestCargoProgressPolicy.ShouldCountDoctorColdSpecimen(
                            catchRegionId, def.Category, isAberrant))
                        questLog.AdvanceQuestProgress("side.doctor.cold_specimen", 1);

                    if (def != null && QuestCargoProgressPolicy.ShouldCountMaraFreshHaul(
                            catchRegionId, def.Category, p.catchLegal, isAberrant))
                        questLog.AdvanceQuestProgress("side.mara.fresh_haul", 1);

                    if (def != null && QuestCargoProgressPolicy.ShouldCountDeepCatchLedger(
                            catchRegionId, def.Category, def.Habitats, p.catchDepthMetres,
                            def.MinimumDepthMetres, def.MaximumDepthMetres,
                            p.catchLegal, isAberrant))
                        questLog.AdvanceQuestProgress("side.mara.deep_catch_ledger", 1);
                }
            }
        }

        private void CheckNightCrossingQuest()
        {
            const string questId = "side.keeper.fog_lens";
            if (questLog == null || seaState == null)
                return;

            if (questLog.IsQuestCompleted(questId))
            {
                nightCrossingStage = LighthouseNightCrossingStage.Completed;
                nightCrossingStatus = string.Empty;
                return;
            }

            if (vesselBody == null && cargoHold != null)
                vesselBody = cargoHold.GetComponent<Rigidbody>();
            if (vesselBody == null || vesselCondition == null || fuelController == null)
            {
                nightCrossingStage = LighthouseNightCrossingStage.NotStarted;
                nightCrossingStatus = string.Empty;
                return;
            }

            float harshness = eventDirector != null ? eventDirector.CurrentHarshness : 0f;
            bool vesselReady = ExpeditionReadinessPolicy.CanSafelyAttemptOuterWaters(
                vesselCondition.HullIntegrity / 100f,
                vesselCondition.EngineCondition / 100f,
                fuelController.FuelRatio,
                seaState.IsNight,
                harshness);
            float horizontalSpeed = new Vector2(
                vesselBody.linearVelocity.x, vesselBody.linearVelocity.z).magnitude;
            LighthouseNightCrossingStage previousStage = nightCrossingStage;

            nightCrossingStage = LighthouseNightCrossingPolicy.Advance(
                nightCrossingStage, vesselBody.position, horizontalSpeed, seaState.IsNight, vesselReady);

            switch (nightCrossingStage)
            {
                case LighthouseNightCrossingStage.ArmedAtHarbour:
                    nightCrossingStatus =
                        "NIGHT WATCH READY — DEPART THE MAIN DOCK AND MOOR AT THE WESTERN LIGHTHOUSE.";
                    break;
                case LighthouseNightCrossingStage.Crossing:
                    nightCrossingStatus =
                        "NIGHT CROSSING — MAINTAIN HULL, ENGINE AND FUEL READINESS.";
                    break;
                case LighthouseNightCrossingStage.Completed:
                    questLog.AdvanceQuestProgress(questId, 1);
                    nightCrossingStatus =
                        "NIGHT CROSSING RECORDED — THE LIGHTHOUSE WATCH IS COMPLETE.";
                    break;
                default:
                    if (previousStage != LighthouseNightCrossingStage.NotStarted)
                        nightCrossingStatus =
                            "NIGHT CROSSING ABORTED — RESTORE READINESS AND RETURN TO THE MAIN DOCK.";
                    else if (seaState.IsNight)
                        nightCrossingStatus = vesselReady
                            ? "NIGHT WATCH — HOLD AT THE MAIN DOCK TO BEGIN THE CROSSING."
                            : "NIGHT WATCH HELD — REPAIR THE VESSEL AND REFUEL BEFORE DEPARTURE.";
                    else
                        nightCrossingStatus = string.Empty;
                    break;
            }
        }

        private void RefreshRank()
        {
            int completedOrders = 0;
            if (orderBoard != null)
            {
                for (int i = 0; i < BountyAndBatchOrderPolicy.Orders.Length; i++)
                {
                    if (orderBoard.IsOrderCompleted(BountyAndBatchOrderPolicy.Orders[i].OrderId))
                        completedOrders++;
                }
            }

            int completedQuests = 0;
            if (questLog != null)
            {
                for (int i = 0; i < QuestCatalogAndTrackerPolicy.AllQuests.Length; i++)
                {
                    QuestDefinition q = QuestCatalogAndTrackerPolicy.AllQuests[i];
                    if (questLog.IsQuestCompleted(q.QuestId))
                        completedQuests++;
                }
            }

            int discoveries = fishingSystem != null && fishingSystem.DiscoveredFieldItemIds != null
                ? fishingSystem.DiscoveredFieldItemIds.Count
                : 0;

            int xp = VoyageMilestonePolicy.CalculateTotalXp(
                sessionCatchesLanded, completedOrders, completedQuests, discoveries);
            CurrentRank = VoyageMilestonePolicy.EvaluateRank(xp);
        }

        private void OnGUI()
        {
            if (Event.current == null) return;
            if (hudOverlay != null && hudOverlay.IsSettingsOpen) return;
            if (questLog != null && questLog.IsOpen) return;
            if (orderBoard != null && orderBoard.IsOpen) return;

            if (statusStyle == null)
            {
                statusStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleRight,
                    normal = { textColor = GameColorSystem.UiTextMuted }
                };
            }

            string freshness = freshnessMonitor != null
                ? CatchFreshnessAndIcePolicy.FormatFreshnessStatus(freshnessMonitor.AverageFreshness01)
                : string.Empty;

            string line = VoyageMilestonePolicy.FormatCaptainStatusLine(CurrentRank, StreakMultiplier, freshness);
            if (bilgePump != null && BilgeAndFloodingPolicy.ShouldShowBilgeWarning(bilgePump.BilgeLevel01))
                line += "  ·  BILGE: " + bilgePump.SeverityLabel;

            GUI.Label(new Rect(Screen.width - 520f, 12f, 504f, 20f), line, statusStyle);
            if (!string.IsNullOrEmpty(nightCrossingStatus))
                GUI.Label(new Rect(Screen.width - 520f, 32f, 504f, 30f), nightCrossingStatus, statusStyle);
        }
    }
}
