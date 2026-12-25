using UnityEngine;
using UnityEngine.InputSystem;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Boat
{
    /// <summary>
    /// Tracks hull water ingress from sea state and hull damage, manages the player-operated
    /// bilge pump (toggled with P), and draws a compact diegetic meter when relevant.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BilgePumpController : MonoBehaviour
    {
        private const float HudVisibilityThreshold = 0.15f;

        [SerializeField, Range(0f, 1f)] private float bilgeLevel01;
        [SerializeField] private bool isPumpRunning;
        [SerializeField, Min(0f)] private float pumpRatePerSecond = BilgeAndFloodingPolicy.DefaultPumpRatePerSecond;

        private VesselConditionController vesselCondition;
        private SeaStateDirector seaState;

        private Texture2D solidTexture;
        private GUIStyle labelStyle;
        private GUIStyle statusStyle;

        public float BilgeLevel01 => bilgeLevel01;
        public bool IsPumpRunning => isPumpRunning;
        public float SpeedPenaltyMultiplier => BilgeAndFloodingPolicy.CalculateSpeedPenaltyMultiplier(bilgeLevel01);
        public string SeverityLabel => BilgeAndFloodingPolicy.GetBilgeSeverityLabel(bilgeLevel01);

        private void Awake()
        {
            vesselCondition = FindFirstObjectByType<VesselConditionController>();
            seaState = FindFirstObjectByType<SeaStateDirector>();
            bilgeLevel01 = float.IsNaN(bilgeLevel01) || float.IsInfinity(bilgeLevel01)
                ? 0f
                : Mathf.Clamp01(bilgeLevel01);
        }

        private void OnValidate()
        {
            bilgeLevel01 = float.IsNaN(bilgeLevel01) || float.IsInfinity(bilgeLevel01)
                ? 0f
                : Mathf.Clamp01(bilgeLevel01);
            if (float.IsNaN(pumpRatePerSecond) || float.IsInfinity(pumpRatePerSecond) || pumpRatePerSecond < 0f)
                pumpRatePerSecond = BilgeAndFloodingPolicy.DefaultPumpRatePerSecond;
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame)
                TogglePump();

            float hullIntegrity01 = vesselCondition != null
                ? Mathf.Clamp01(vesselCondition.HullIntegrity * 0.01f)
                : 1f;
            float stormIntensity01 = seaState != null
                ? Mathf.Clamp01(seaState.SeaDisturbance)
                : 0f;

            float ingress = BilgeAndFloodingPolicy.CalculateWaterIngressPerSecond(
                hullIntegrity01,
                stormIntensity01);

            bilgeLevel01 = BilgeAndFloodingPolicy.AdvanceBilgeLevel(
                bilgeLevel01,
                Time.deltaTime,
                ingress,
                isPumpRunning,
                pumpRatePerSecond);
        }

        public void TogglePump()
        {
            isPumpRunning = !isPumpRunning;
        }

        public void SetPumpRunning(bool running)
        {
            isPumpRunning = running;
        }

        private void OnDestroy()
        {
            if (solidTexture != null)
            {
                Destroy(solidTexture);
                solidTexture = null;
            }
        }

        private void OnGUI()
        {
            if (bilgeLevel01 < HudVisibilityThreshold && !isPumpRunning)
                return;

            EnsureGuiResources();

            Rect panel = new Rect(18f, 154f, 240f, 54f);
            DrawRect(panel, GameColorSystem.UiPanelBackground);
            DrawBorder(panel, GameColorSystem.UiPanelBorder, 1f);

            Color severityColor = GetSeverityColor(bilgeLevel01);
            labelStyle.normal.textColor = GameColorSystem.UiTextPrimary;
            statusStyle.normal.textColor = severityColor;

            string severity = SeverityLabel;
            int percent = Mathf.RoundToInt(bilgeLevel01 * 100f);
            GUI.Label(new Rect(panel.x + 10f, panel.y + 6f, 150f, 18f), "BILGE  " + percent + "%", labelStyle);

            string pumpText = isPumpRunning ? "PUMP ON [P]" : "PUMP OFF [P]";
            statusStyle.alignment = TextAnchor.MiddleRight;
            Color savedColor = statusStyle.normal.textColor;
            statusStyle.normal.textColor = isPumpRunning ? GameColorSystem.UiSonarReturn : GameColorSystem.UiTextMuted;
            GUI.Label(new Rect(panel.x + 130f, panel.y + 6f, 100f, 18f), pumpText, statusStyle);

            // Meter track and fill
            Rect track = new Rect(panel.x + 10f, panel.y + 27f, panel.width - 20f, 8f);
            DrawRect(track, new Color(0.02f, 0.03f, 0.04f, 0.90f));
            if (bilgeLevel01 > 0.001f)
            {
                Rect fill = new Rect(track.x, track.y, track.width * Mathf.Clamp01(bilgeLevel01), track.height);
                DrawRect(fill, severityColor);
            }

            statusStyle.alignment = TextAnchor.MiddleLeft;
            statusStyle.normal.textColor = savedColor;
            GUI.Label(new Rect(panel.x + 10f, panel.y + 37f, panel.width - 20f, 14f), severity, statusStyle);
        }

        private void EnsureGuiResources()
        {
            if (solidTexture == null)
            {
                solidTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                solidTexture.SetPixel(0, 0, Color.white);
                solidTexture.Apply();
            }

            if (labelStyle == null)
            {
                labelStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft
                };
            }

            if (statusStyle == null)
            {
                statusStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 10,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft
                };
            }
        }

        private Color GetSeverityColor(float level01)
        {
            if (level01 >= 0.70f) return GameColorSystem.UiCritical;
            if (BilgeAndFloodingPolicy.ShouldShowBilgeWarning(level01)) return GameColorSystem.UiWarning;
            if (isPumpRunning) return GameColorSystem.UiSonarReturn;
            return GameColorSystem.UiPositive;
        }

        private void DrawRect(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, solidTexture);
            GUI.color = previous;
        }

        private void DrawBorder(Rect rect, Color color, float thickness)
        {
            DrawRect(new Rect(rect.x, rect.y, rect.width, thickness), color);
            DrawRect(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            DrawRect(new Rect(rect.x, rect.y, thickness, rect.height), color);
            DrawRect(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }
    }
}
