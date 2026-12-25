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
            ApplySettings();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame)
                settingsOpen = !settingsOpen;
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
            if (intelligence != null && !settingsOpen)
            {
                Color prev = cachedBadgeStyle.normal.textColor;
                cachedBadgeStyle.normal.textColor =
                    intelligence.CurrentPacing.PressureBand == PlayerPressureBand.Critical ? GameColorSystem.UiCritical :
                    intelligence.CurrentPacing.PressureBand == PlayerPressureBand.Strained ? GameColorSystem.UiWarning :
                    GameColorSystem.UiTextMuted;
                GUI.Label(
                    new Rect(Screen.width * 0.5f - 220f, 66f, 440f, 18f),
                    PlayerSettingsAndHudPolicy.FormatPacingBadge(intelligence.CurrentPacing),
                    cachedBadgeStyle);
                cachedBadgeStyle.normal.textColor = prev;
            }

            if (!settingsOpen) return;

            float w = 360f;
            float h = 330f;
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

            // Live expedition readiness summary
            ExpeditionReadinessReport readiness = ExpeditionReadinessPolicy.Evaluate(
                vesselCondition != null ? vesselCondition.HullIntegrity / 100f : 1f,
                vesselCondition != null ? vesselCondition.EngineCondition / 100f : 1f,
                fuelController != null ? fuelController.FuelRatio : 1f,
                cargoHold != null ? cargoHold.GetAvailableQuantity("SUP-BAIT-WORM") : 1,
                false,
                seaState != null && seaState.IsNight,
                eventDirector != null ? eventDirector.CurrentHarshness : 0f);
            GUI.Label(new Rect(x + 18f, y + 244f, w - 36f, 44f), readiness.SummaryLine, cachedBodyStyle);

            Texture2D boatCard = GameArtCatalog.LoadWorkboatCard();
            if (boatCard != null)
            {
                GUI.DrawTexture(new Rect(x + w - 96f, y + 10f, 78f, 34f), boatCard, ScaleMode.ScaleAndCrop);
            }

            if (GUI.Button(new Rect(x + 18f, y + 292f, w - 36f, 26f), "Close  [F2]"))
                settingsOpen = false;
        }
    }
}
