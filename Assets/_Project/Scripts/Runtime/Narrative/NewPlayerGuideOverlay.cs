using UnityEngine;
using UnityEngine.InputSystem;
using WhereTheSoundingsEnd.Boat;
using WhereTheSoundingsEnd.Interaction;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Narrative
{
    /// <summary>
    /// Optional, non-blocking top-left onboarding card that walks new players through the
    /// core loop. Persists completion and dismissal strictly via PlayerPrefs so campaign save schema v10
    /// remains untouched. Press F1 at any time to toggle or reopen the guide.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NewPlayerGuideOverlay : MonoBehaviour
    {
        public const string CompletedPrefKey = "wse.newPlayerGuideCompleted";
        public const string DismissedPrefKey = "wse.newPlayerGuideDismissed";
        private const float CastOffDistanceThresholdMeters = 6f;

        private GuideStepId currentStep = GuideStepId.CastOff;
        private bool isVisible;
        private bool isCompleted;
        private bool isDismissed;

        private BoatPrototypeController boatController;
        private FishingSystemDirector fishingSystem;
        private DocksideHubController docksideHub;

        private bool hasStartPosition;
        private Vector3 startPosition;
        private int initialDiscoveredCount;

        private GUIStyle cachedHeaderStyle;
        private GUIStyle cachedBodyStyle;
        private GUIStyle cachedKeyStyle;
        private GUIStyle cachedButtonStyle;
        private Texture2D cachedBackgroundTex;
        private Texture2D cachedBorderTex;
        private Texture2D cachedProgressFillTex;

        public GuideStepId CurrentStep => currentStep;
        public bool IsVisible => isVisible;
        public bool IsCompleted => isCompleted;
        public bool IsDismissed => isDismissed;

        private void Awake()
        {
            ResolveDependencies();
            LoadPreferences();
            CaptureStartSnapshot();
        }

        private void OnDestroy()
        {
            DestroyGeneratedTexture(ref cachedBackgroundTex);
            DestroyGeneratedTexture(ref cachedBorderTex);
            DestroyGeneratedTexture(ref cachedProgressFillTex);
        }

        private void ResolveDependencies()
        {
            if (boatController == null)
                boatController = FindFirstObjectByType<BoatPrototypeController>();
            if (fishingSystem == null)
                fishingSystem = FindFirstObjectByType<FishingSystemDirector>();
            if (docksideHub == null)
                docksideHub = FindFirstObjectByType<DocksideHubController>();
        }

        private void LoadPreferences()
        {
            isCompleted = PlayerPrefs.GetInt(CompletedPrefKey, 0) == 1;
            isDismissed = PlayerPrefs.GetInt(DismissedPrefKey, 0) == 1;

            if (isCompleted)
            {
                currentStep = GuideStepId.Complete;
                isVisible = false;
            }
            else if (isDismissed)
            {
                currentStep = GuideStepId.CastOff;
                isVisible = false;
            }
            else
            {
                currentStep = GuideStepId.CastOff;
                isVisible = true;
            }
        }

        private void CaptureStartSnapshot()
        {
            if (boatController != null)
            {
                startPosition = boatController.transform.position;
                hasStartPosition = true;
            }
            else
            {
                hasStartPosition = false;
            }

            initialDiscoveredCount = fishingSystem != null && fishingSystem.DiscoveredFieldItemIds != null
                ? fishingSystem.DiscoveredFieldItemIds.Count
                : 0;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f1Key.wasPressedThisFrame)
                ToggleGuide();

            if (!isVisible || currentStep == GuideStepId.Complete)
                return;

            if (CheckCurrentStepCompleted(keyboard))
                AdvanceToNextStep();
        }

        private bool CheckCurrentStepCompleted(Keyboard keyboard)
        {
            switch (currentStep)
            {
                case GuideStepId.CastOff:
                    return HasCastOff(keyboard);

                case GuideStepId.CheckChartAndReadiness:
                    return keyboard != null &&
                           (keyboard.mKey.wasPressedThisFrame || keyboard.f2Key.wasPressedThisFrame);

                case GuideStepId.CastAndFish:
                    return HasStartedFishingOrCaught();

                case GuideStepId.OpenCargoHold:
                    return keyboard != null && keyboard.iKey.wasPressedThisFrame;

                case GuideStepId.InspectFieldJournal:
                    return keyboard != null && keyboard.jKey.wasPressedThisFrame;

                case GuideStepId.ReturnToMarket:
                    return docksideHub != null && docksideHub.IsMenuOpen;

                case GuideStepId.Complete:
                default:
                    return false;
            }
        }

        private bool HasCastOff(Keyboard keyboard)
        {
            if (boatController != null)
            {
                if (!hasStartPosition)
                {
                    startPosition = boatController.transform.position;
                    hasStartPosition = true;
                }
                else
                {
                    Vector3 delta = boatController.transform.position - startPosition;
                    delta.y = 0f;
                    if (delta.sqrMagnitude > CastOffDistanceThresholdMeters * CastOffDistanceThresholdMeters)
                        return true;
                }

                if (Mathf.Abs(boatController.CurrentThrottle) > 0.05f)
                    return true;
            }

            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed || keyboard.sKey.isPressed ||
                    keyboard.aKey.isPressed || keyboard.dKey.isPressed ||
                    keyboard.upArrowKey.isPressed || keyboard.downArrowKey.isPressed)
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasStartedFishingOrCaught()
        {
            if (fishingSystem == null)
                return false;

            if (fishingSystem.Phase == FishingEncounterPhase.WaitingForBite ||
                fishingSystem.Phase == FishingEncounterPhase.HookWindow ||
                fishingSystem.Phase == FishingEncounterPhase.Fighting)
            {
                return true;
            }

            if (fishingSystem.DiscoveredFieldItemIds != null &&
                fishingSystem.DiscoveredFieldItemIds.Count > initialDiscoveredCount)
            {
                return true;
            }

            return false;
        }

        public void ToggleGuide()
        {
            isVisible = !isVisible;
            if (isVisible && isDismissed && !isCompleted)
            {
                isDismissed = false;
                PlayerPrefs.SetInt(DismissedPrefKey, 0);
                PlayerPrefs.Save();
            }
        }

        public void AdvanceToNextStep()
        {
            currentStep = NewPlayerGuidePolicy.AdvanceStep(currentStep);
            if (currentStep == GuideStepId.Complete)
            {
                isCompleted = true;
                PlayerPrefs.SetInt(CompletedPrefKey, 1);
                PlayerPrefs.Save();
            }
        }

        public void SkipGuide()
        {
            isDismissed = true;
            isVisible = false;
            PlayerPrefs.SetInt(DismissedPrefKey, 1);
            PlayerPrefs.Save();
        }

        public void RestartGuide()
        {
            currentStep = GuideStepId.CastOff;
            isCompleted = false;
            isDismissed = false;
            isVisible = true;
            CaptureStartSnapshot();
            PlayerPrefs.SetInt(CompletedPrefKey, 0);
            PlayerPrefs.SetInt(DismissedPrefKey, 0);
            PlayerPrefs.Save();
        }

        private void EnsureStylesAndTextures()
        {
            if (cachedHeaderStyle == null)
            {
                cachedHeaderStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Bold,
                    wordWrap = false,
                    normal = { textColor = GameColorSystem.UiArtifactAccent }
                };
            }

            if (cachedBodyStyle == null)
            {
                cachedBodyStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    wordWrap = true,
                    normal = { textColor = GameColorSystem.UiTextPrimary }
                };
            }

            if (cachedKeyStyle == null)
            {
                cachedKeyStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 10,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = GameColorSystem.UiSonarReturn }
                };
            }

            if (cachedButtonStyle == null)
            {
                cachedButtonStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = GameColorSystem.UiTextPrimary }
                };
            }

            if (cachedBackgroundTex == null)
                cachedBackgroundTex = CreateSolidTexture(GameColorSystem.UiPanelBackground);
            if (cachedBorderTex == null)
                cachedBorderTex = CreateSolidTexture(GameColorSystem.UiPanelBorder);
            if (cachedProgressFillTex == null)
                cachedProgressFillTex = CreateSolidTexture(GameColorSystem.UiArtifactAccent);
        }

        private static Texture2D CreateSolidTexture(Color color)
        {
            Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.SetPixel(0, 0, color);
            tex.Apply(false, true);
            return tex;
        }

        private static void DestroyGeneratedTexture(ref Texture2D tex)
        {
            if (tex == null) return;
            Destroy(tex);
            tex = null;
        }

        private void OnGUI()
        {
            if (!isVisible)
                return;

            EnsureStylesAndTextures();

            GuideStepInfo info = NewPlayerGuidePolicy.GetStepInfo(currentStep);
            float progress = NewPlayerGuidePolicy.GetProgressRatio(currentStep);

            // Anchored top-left, clear of top-center pacing badge, bottom controls strip, and F2 drawer.
            const float x = 16f;
            const float y = 16f;
            const float w = 316f;
            const float h = 132f;

            // Panel border and background
            GUI.DrawTexture(new Rect(x - 1f, y - 1f, w + 2f, h + 2f), cachedBorderTex);
            GUI.DrawTexture(new Rect(x, y, w, h), cachedBackgroundTex);

            // Progress bar along top edge
            float barW = w * Mathf.Clamp01(progress);
            if (barW > 0.5f)
                GUI.DrawTexture(new Rect(x, y, barW, 3f), cachedProgressFillTex);

            // Icon
            Texture2D iconTex = GameArtCatalog.LoadTexture(GameArtCatalog.ResolveUiIconPath(info.IconKey));
            float textOffsetX = x + 12f;
            if (iconTex != null)
            {
                GUI.DrawTexture(new Rect(x + 12f, y + 12f, 22f, 22f), iconTex, ScaleMode.ScaleToFit);
                textOffsetX = x + 40f;
            }

            // Header and key hint chip
            string header = NewPlayerGuidePolicy.FormatStepHeader(info);
            GUI.Label(new Rect(textOffsetX, y + 10f, w - (textOffsetX - x) - 74f, 18f), header, cachedHeaderStyle);

            if (!string.IsNullOrEmpty(info.KeyHint))
            {
                Rect chipRect = new Rect(x + w - 72f, y + 10f, 60f, 18f);
                GUI.DrawTexture(chipRect, cachedBorderTex);
                GUI.DrawTexture(new Rect(chipRect.x + 1f, chipRect.y + 1f, chipRect.width - 2f, chipRect.height - 2f), cachedBackgroundTex);
                GUI.Label(chipRect, info.KeyHint, cachedKeyStyle);
            }

            // Instruction body
            GUI.Label(new Rect(x + 12f, y + 38f, w - 24f, 52f), info.Instruction, cachedBodyStyle);

            // Action row
            float btnY = y + h - 32f;
            if (currentStep == GuideStepId.Complete)
            {
                if (GUI.Button(new Rect(x + 12f, btnY, 108f, 22f), "Restart Guide", cachedButtonStyle))
                    RestartGuide();
                if (GUI.Button(new Rect(x + w - 88f, btnY, 76f, 22f), "Got it", cachedButtonStyle))
                    SkipGuide();
            }
            else
            {
                string nextLabel = currentStep == GuideStepId.ReturnToMarket ? "Got it" : "Next";
                if (GUI.Button(new Rect(x + 12f, btnY, 72f, 22f), nextLabel, cachedButtonStyle))
                    AdvanceToNextStep();
                if (GUI.Button(new Rect(x + 90f, btnY, 64f, 22f), "Skip", cachedButtonStyle))
                    SkipGuide();
                if (GUI.Button(new Rect(x + w - 116f, btnY, 104f, 22f), "Restart Guide", cachedButtonStyle))
                    RestartGuide();
            }
        }
    }
}
