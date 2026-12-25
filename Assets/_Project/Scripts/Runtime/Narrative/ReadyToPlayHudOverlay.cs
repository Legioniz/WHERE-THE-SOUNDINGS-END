using UnityEngine;
using UnityEngine.InputSystem;
using WhereTheSoundingsEnd.CameraSystem;
using WhereTheSoundingsEnd.Core;
using WhereTheSoundingsEnd.Economy;
using WhereTheSoundingsEnd.Inventory;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Narrative
{
    /// <summary>
    /// Ready-to-play HUD polish strip and F2 quick-settings drawer styled with GameColorSystem.
    /// Applies live graphics/RT tier, haptics, reduced motion, volume, and seed overlay settings
    /// directly to existing runtime coordinators without creating duplicate managers.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ReadyToPlayHudOverlay : MonoBehaviour
    {
        private PlayerSettingsState settings = PlayerSettingsState.Default;
        private bool settingsOpen;

        private GameIntelligenceDirector intelligence;
        private SmartHapticsAndCameraFxController hapticsFx;
        private CameraFollow2_5D cameraFollow;
        private RandomStreamCoordinator randomCoordinator;
        private VesselConditionController vesselCondition;
        private VesselFuelController fuelController;
        private SeaStateDirector seaState;
        private MaritimeEventDirector eventDirector;
        private SpatialCargoHold cargoHold;
        private ExpeditionEconomyTelemetry economyTelemetry;
        private FishingSystemDirector fishingSystem;
        private RegionalChartController regionalChart;
        private ImmersionAtmosphereBridge immersionBridge;

        private string lastObservedRegionId = string.Empty;
        private float regionBannerTimer;
        private string activeRegionBannerTitle = string.Empty;
        private string activeRegionBannerSummary = string.Empty;

        private GUIStyle cachedTitleStyle;
        private GUIStyle cachedBodyStyle;
        private GUIStyle cachedBadgeStyle;
        private GUIStyle cachedControlsStyle;

        public bool IsSettingsOpen => settingsOpen;
        public PlayerSettingsState CurrentSettings => settings;

        private void Awake()
        {
            intelligence = FindFirstObjectByType<GameIntelligenceDirector>();
            hapticsFx = FindFirstObjectByType<SmartHapticsAndCameraFxController>();
            cameraFollow = FindFirstObjectByType<CameraFollow2_5D>();
            randomCoordinator = FindFirstObjectByType<RandomStreamCoordinator>();
            vesselCondition = FindFirstObjectByType<VesselConditionController>();
            fuelController = FindFirstObjectByType<VesselFuelController>();
            seaState = FindFirstObjectByType<SeaStateDirector>();
            eventDirector = FindFirstObjectByType<MaritimeEventDirector>();
            cargoHold = FindFirstObjectByType<SpatialCargoHold>();
            economyTelemetry = FindFirstObjectByType<ExpeditionEconomyTelemetry>();
            fishingSystem = FindFirstObjectByType<FishingSystemDirector>();
            regionalChart = FindFirstObjectByType<RegionalChartController>();
            immersionBridge = FindFirstObjectByType<ImmersionAtmosphereBridge>();
            ApplySettings();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame)
                settingsOpen = !settingsOpen;

            if (regionBannerTimer > 0f)
                regionBannerTimer = Mathf.Max(0f, regionBannerTimer - Time.unscaledDeltaTime);

            if (regionalChart != null && !string.IsNullOrWhiteSpace(regionalChart.CurrentRegionId) &&
                !string.Equals(lastObservedRegionId, regionalChart.CurrentRegionId, System.StringComparison.OrdinalIgnoreCase))
            {
                lastObservedRegionId = regionalChart.CurrentRegionId;
                RegionalHistoryAndPlotCatalog.RegionOverview overview;
                if (RegionalHistoryAndPlotCatalog.GetRegionOverview(lastObservedRegionId, out overview))
                {
                    activeRegionBannerTitle = overview.DisplayName.ToUpperInvariant();
                    activeRegionBannerSummary = overview.Summary;
                }
                else
                {
                    activeRegionBannerTitle = FieldJournalPolicy.GetRegionDisplayName(lastObservedRegionId).ToUpperInvariant();
                    activeRegionBannerSummary = string.Empty;
                }
                regionBannerTimer = 5.5f;
            }
        }

        private void ApplySettings()
        {
            if (intelligence != null) intelligence.SetRequestedQualityTier(settings.GraphicsTier);
            if (hapticsFx != null)
            {
                hapticsFx.HapticsEnabled = settings.HapticsEnabled;
                hapticsFx.ReducedMotion = settings.ReducedMotion;
            }
            if (cameraFollow != null) cameraFollow.ReducedMotion = settings.ReducedMotion;
            if (randomCoordinator != null) randomCoordinator.SetShowDebugSeedOverlay(settings.ShowSeedOverlay);
            AudioListener.volume = settings.MasterVolume;
        }

        private void EnsureStyles()
        {
            if (cachedTitleStyle != null) return;
            cachedTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                normal = { textColor = GameColorSystem.UiTextPrimary }
            };
            cachedBodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                wordWrap = true,
                normal = { textColor = GameColorSystem.UiTextPrimary }
            };
            cachedBadgeStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = GameColorSystem.UiTextMuted }
            };
            cachedControlsStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = GameColorSystem.UiTextMuted }
            };
        }

        private void OnGUI()
        {
            EnsureStyles();

            // Compact bottom controls strip for immediate playability
            if (settings.ShowControlsHint && !settingsOpen)
            {
                GUI.Label(
                    new Rect(Screen.width * 0.5f - 360f, Screen.height - 22f, 720f, 18f),
                    PlayerSettingsAndHudPolicy.FormatCompactControlsLine(),
                    cachedControlsStyle);
            }

            // Adaptive pressure badge under top-center panic bar
            if ((intelligence != null || eventDirector != null) && !settingsOpen)
            {
                Color prev = cachedBadgeStyle.normal.textColor;
                float harshness = eventDirector != null ? eventDirector.CurrentHarshness : 0f;
                cachedBadgeStyle.normal.textColor =
                    (intelligence != null && intelligence.CurrentPacing.PressureBand == PlayerPressureBand.Critical) ? GameColorSystem.UiCritical :
                    (intelligence != null && intelligence.CurrentPacing.PressureBand == PlayerPressureBand.Strained) ? GameColorSystem.UiWarning :
                    GameColorSystem.UiTextMuted;

                string badgeText = intelligence != null
                    ? PlayerSettingsAndHudPolicy.FormatPacingBadge(intelligence.CurrentPacing)
                    : string.Empty;
                if (eventDirector != null)
                {
                    float lead = WorldEscalationPolicy.CalculateWarningLeadTimeSeconds(harshness);
                    string seaLine = WorldEscalationPolicy.GetTensionBandLabel(harshness) + "  ·  " +
                                     WorldEscalationPolicy.FormatWarningWindow(lead);
                    badgeText = string.IsNullOrEmpty(badgeText) ? seaLine : badgeText + "  ·  " + seaLine;
                }

                GUI.Label(
                    new Rect(Screen.width * 0.5f - 280f, 66f, 560f, 18f),
                    badgeText,
                    cachedBadgeStyle);
                cachedBadgeStyle.normal.textColor = prev;

                // Subtle maritime icon strip flanking the top pacing badge
                Texture2D iconTex = GameArtCatalog.LoadTexture(
                    GameArtCatalog.ResolveUiIconPath(
                        (intelligence != null && intelligence.CurrentPacing.PressureBand == PlayerPressureBand.Critical)
                            ? "hazard"
                            : "sonar"));
                if (iconTex != null)
                    GUI.DrawTexture(new Rect(Screen.width * 0.5f - 304f, 65f, 20f, 20f), iconTex, ScaleMode.ScaleToFit);
            }

            // Diegetic region-entry lore nameplate
            if (regionBannerTimer > 0f && !settingsOpen && !string.IsNullOrEmpty(activeRegionBannerTitle))
            {
                float fade = Mathf.Clamp01(regionBannerTimer / 1.2f);
                Color prevGui = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, fade);
                Texture2D compassIcon = GameArtCatalog.LoadTexture(GameArtCatalog.ResolveUiIconPath("compass"));
                if (compassIcon != null)
                    GUI.DrawTexture(new Rect(Screen.width * 0.5f - 220f, 94f, 22f, 22f), compassIcon, ScaleMode.ScaleToFit);
                GUI.Label(new Rect(Screen.width * 0.5f - 190f, 94f, 380f, 20f), activeRegionBannerTitle, cachedTitleStyle);
                if (!string.IsNullOrEmpty(activeRegionBannerSummary))
                    GUI.Label(new Rect(Screen.width * 0.5f - 220f, 116f, 440f, 34f), activeRegionBannerSummary, cachedControlsStyle);
                GUI.color = prevGui;
            }

            // Diegetic fishing tension & timing sweet-spot bars when hooking or fighting a catch
            if (fishingSystem != null && !settingsOpen &&
                (fishingSystem.Phase == FishingEncounterPhase.HookWindow || fishingSystem.Phase == FishingEncounterPhase.Fighting))
            {
                float barW = 240f;
                float barH = 10f;
                float barX = Screen.width * 0.5f - barW * 0.5f;
                float barY = Screen.height - 52f;
                float ratio = fishingSystem.NormalizedTensionRatio;
                float urgency = fishingSystem.TensionUrgency;

                Color prevBg = GUI.color;
                // Timing sweet-spot bar directly above tension bar
                float timingY = barY - 18f;
                float timingH = 7f;
                float targetCenter = Mathf.Clamp01(fishingSystem.CurrentTargetPhaseNormalized);
                float halfWidth = Mathf.Clamp(fishingSystem.CurrentTimingWindowHalfWidth, 0.02f, 0.45f);
                float winStart = Mathf.Clamp01(targetCenter - halfWidth);
                float winEnd = Mathf.Clamp01(targetCenter + halfWidth);
                float marker = Mathf.Clamp01(fishingSystem.CurrentTimingMarkerNormalized);

                GUI.color = new Color(0.08f, 0.11f, 0.12f, 0.85f);
                GUI.DrawTexture(new Rect(barX - 1f, timingY - 1f, barW + 2f, timingH + 2f), Texture2D.whiteTexture);
                GUI.color = new Color(0.42f, 0.72f, 0.64f, 0.85f);
                GUI.DrawTexture(new Rect(barX + winStart * barW, timingY, Mathf.Max(4f, (winEnd - winStart) * barW), timingH), Texture2D.whiteTexture);
                GUI.color = GameColorSystem.UiTextPrimary;
                GUI.DrawTexture(new Rect(barX + marker * barW - 2f, timingY - 2f, 4f, timingH + 4f), Texture2D.whiteTexture);

                // Line tension bar
                GUI.color = new Color(0.08f, 0.11f, 0.12f, 0.85f);
                GUI.DrawTexture(new Rect(barX - 1f, barY - 1f, barW + 2f, barH + 2f), Texture2D.whiteTexture);
                GUI.color = urgency >= 0.7f
                    ? GameColorSystem.UiCritical
                    : urgency >= 0.35f
                        ? GameColorSystem.UiWarning
                        : GameColorSystem.UiTextPrimary;
                GUI.DrawTexture(new Rect(barX, barY, barW * Mathf.Clamp01(ratio), barH), Texture2D.whiteTexture);
                GUI.color = prevBg;

                string label = fishingSystem.Phase == FishingEncounterPhase.HookWindow
                    ? "SET HOOK  [SPACE / F]"
                    : urgency >= 0.7f ? "LINE STRAINING" : "PLAYING LINE";
                GUI.Label(new Rect(barX, timingY - 18f, barW, 16f), label, cachedControlsStyle);
            }

            if (!settingsOpen) return;

            float w = 390f;
            float h = 410f;
            float x = Screen.width * 0.5f - w * 0.5f;
            float y = Screen.height * 0.5f - h * 0.5f;

            GUI.Box(new Rect(x, y, w, h), GUIContent.none);
            GUI.Label(new Rect(x + 18f, y + 14f, w - 36f, 22f), "SETTINGS & EXPEDITION READINESS  [F2]", cachedTitleStyle);

            if (GUI.Button(new Rect(x + 18f, y + 48f, w - 36f, 28f),
                "Graphics: " + PlayerSettingsAndHudPolicy.FormatGraphicsTierLabel(settings.GraphicsTier)))
            {
                settings = new PlayerSettingsState(
                    PlayerSettingsAndHudPolicy.CycleGraphicsTier(settings.GraphicsTier),
                    settings.HapticsEnabled, settings.HapticIntensity, settings.ReducedMotion,
                    settings.MasterVolume, settings.ShowSeedOverlay, settings.ShowControlsHint);
                ApplySettings();
            }

            if (GUI.Button(new Rect(x + 18f, y + 84f, w - 36f, 26f),
                "Haptics: " + (settings.HapticsEnabled ? "ON" : "OFF")))
            {
                settings = new PlayerSettingsState(
                    settings.GraphicsTier, !settings.HapticsEnabled, settings.HapticIntensity,
                    settings.ReducedMotion, settings.MasterVolume, settings.ShowSeedOverlay, settings.ShowControlsHint);
                ApplySettings();
            }

            if (GUI.Button(new Rect(x + 18f, y + 116f, w - 36f, 26f),
                "Reduced Motion: " + (settings.ReducedMotion ? "ON" : "OFF")))
            {
                settings = new PlayerSettingsState(
                    settings.GraphicsTier, settings.HapticsEnabled, settings.HapticIntensity,
                    !settings.ReducedMotion, settings.MasterVolume, settings.ShowSeedOverlay, settings.ShowControlsHint);
                ApplySettings();
            }

            if (GUI.Button(new Rect(x + 18f, y + 148f, w - 36f, 26f),
                "Show World Seed: " + (settings.ShowSeedOverlay ? "ON" : "OFF")))
            {
                settings = new PlayerSettingsState(
                    settings.GraphicsTier, settings.HapticsEnabled, settings.HapticIntensity,
                    settings.ReducedMotion, settings.MasterVolume, !settings.ShowSeedOverlay, settings.ShowControlsHint);
                ApplySettings();
            }

            if (GUI.Button(new Rect(x + 18f, y + 180f, w - 36f, 26f),
                "Controls Bar: " + (settings.ShowControlsHint ? "ON" : "OFF")))
            {
                settings = new PlayerSettingsState(
                    settings.GraphicsTier, settings.HapticsEnabled, settings.HapticIntensity,
                    settings.ReducedMotion, settings.MasterVolume, settings.ShowSeedOverlay, !settings.ShowControlsHint);
                ApplySettings();
            }

            GUI.Label(new Rect(x + 18f, y + 214f, 160f, 20f),
                "Master Volume: " + Mathf.RoundToInt(settings.MasterVolume * 100f) + "%", cachedBodyStyle);
            float nextVol = GUI.HorizontalSlider(new Rect(x + 178f, y + 219f, w - 196f, 14f), settings.MasterVolume, 0f, 1f);
            if (!Mathf.Approximately(nextVol, settings.MasterVolume))
            {
                settings = new PlayerSettingsState(
                    settings.GraphicsTier, settings.HapticsEnabled, settings.HapticIntensity,
                    settings.ReducedMotion, nextVol, settings.ShowSeedOverlay, settings.ShowControlsHint);
                ApplySettings();
            }

            // Live expedition readiness, risk score, outer-waters check, and last-trip margin warning
            float hullN = vesselCondition != null ? vesselCondition.HullIntegrity / 100f : 1f;
            float engineN = vesselCondition != null ? vesselCondition.EngineCondition / 100f : 1f;
            float fuelN = fuelController != null ? fuelController.FuelRatio : 1f;
            int baitCount = cargoHold != null ? cargoHold.GetAvailableQuantity("SUP-BAIT-WORM") : 1;
            bool isNight = seaState != null && seaState.IsNight;
            float currentHarshness = eventDirector != null ? eventDirector.CurrentHarshness : 0f;

            ExpeditionReadinessReport readiness = ExpeditionReadinessPolicy.Evaluate(
                hullN, engineN, fuelN, baitCount, false, isNight, currentHarshness);
            int riskScore = ExpeditionReadinessPolicy.CalculateRiskScore(
                hullN, engineN, fuelN, baitCount, false, isNight, currentHarshness);
            bool outerSafe = ExpeditionReadinessPolicy.CanSafelyAttemptOuterWaters(
                hullN, engineN, fuelN, isNight, currentHarshness);

            string readinessText = ExpeditionReadinessPolicy.BuildRiskBreakdown(readiness) +
                "\nRisk: " + riskScore + "/100  ·  Outer waters: " + (outerSafe ? "CLEARED" : "HOLD");
            if (economyTelemetry != null)
            {
                string marginWarning = economyTelemetry.BuildMarginWarning();
                if (!string.IsNullOrEmpty(marginWarning))
                    readinessText += "\n" + marginWarning;
            }
            if (immersionBridge != null && !string.IsNullOrEmpty(immersionBridge.ActiveMoodLabel))
            {
                readinessText += "\nAtmosphere: " + immersionBridge.ActiveMoodLabel +
                    " (" + Mathf.RoundToInt(immersionBridge.AudioTensionIndex * 100f) + "%)";
            }

            GUI.Label(new Rect(x + 18f, y + 244f, w - 36f, 118f), readinessText, cachedBodyStyle);

            Texture2D boatCard = GameArtCatalog.LoadWorkboatCard();
            if (boatCard != null)
            {
                GUI.DrawTexture(new Rect(x + w - 96f, y + 10f, 78f, 34f), boatCard, ScaleMode.ScaleAndCrop);
            }

            if (GUI.Button(new Rect(x + 18f, y + 372f, w - 36f, 26f), "Close  [F2]"))
                settingsOpen = false;
        }
    }
}
