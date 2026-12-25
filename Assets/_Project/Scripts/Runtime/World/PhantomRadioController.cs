using UnityEngine;
using UnityEngine.InputSystem;

namespace WhereTheSoundingsEnd.World
{
    /// <summary>
    /// Vessel VHF receiver controller toggled with the V key. Samples sea state and
    /// regional dread safely and renders a restrained diegetic transcript line in the
    /// bottom-right corner only while powered on with an active transmission.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PhantomRadioController : MonoBehaviour
    {
        private const float TransmissionCycleSeconds = 9.5f;

        [Header("References")]
        [SerializeField] private SeaStateDirector seaState;
        [SerializeField] private RegionalChartController regionalChart;

        [Header("Settings")]
        [SerializeField] private bool startPoweredOn;
        [SerializeField, Min(2f)] private float transmissionRefreshSeconds = TransmissionCycleSeconds;

        private bool isRadioOn;
        private RadioChannelState currentState = RadioChannelState.Off;
        private float staticIntensity;
        private string lastTransmission = string.Empty;
        private float cycleTimer;
        private int transmissionSeed;

        private GUIStyle panelStyle;
        private GUIStyle headerStyle;
        private GUIStyle bodyStyle;
        private Texture2D panelTexture;
        private Texture2D borderTexture;

        public bool IsRadioOn => isRadioOn;
        public RadioChannelState CurrentState => currentState;
        public float StaticIntensity => staticIntensity;
        public string LastTransmission => lastTransmission;

        public void Configure(SeaStateDirector director, RegionalChartController chart)
        {
            seaState = director;
            regionalChart = chart;
            RefreshSignalState(true);
        }

        private void Awake()
        {
            if (seaState == null)
                seaState = FindFirstObjectByType<SeaStateDirector>();
            if (regionalChart == null)
                regionalChart = FindFirstObjectByType<RegionalChartController>();

            isRadioOn = startPoweredOn;
            RefreshSignalState(isRadioOn);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.vKey.wasPressedThisFrame)
                ToggleRadio();

            if (!isRadioOn)
                return;

            float dt = Time.deltaTime;
            if (IsFinite(dt) && dt > 0f)
                cycleTimer += dt;

            float interval = IsFinite(transmissionRefreshSeconds) && transmissionRefreshSeconds > 0f
                ? transmissionRefreshSeconds
                : TransmissionCycleSeconds;

            if (cycleTimer >= interval)
            {
                cycleTimer = 0f;
                transmissionSeed++;
                RefreshSignalState(true);
            }
            else
            {
                RefreshSignalState(false);
            }
        }

        public void ToggleRadio()
        {
            SetRadioPowered(!isRadioOn);
        }

        public void SetRadioPowered(bool powered)
        {
            if (isRadioOn == powered)
                return;

            isRadioOn = powered;
            cycleTimer = 0f;

            if (isRadioOn)
            {
                transmissionSeed++;
                RefreshSignalState(true);
            }
            else
            {
                currentState = RadioChannelState.Off;
                staticIntensity = 0f;
                lastTransmission = string.Empty;
            }
        }

        private void RefreshSignalState(bool selectNewLine)
        {
            if (!isRadioOn)
            {
                currentState = RadioChannelState.Off;
                staticIntensity = 0f;
                lastTransmission = string.Empty;
                return;
            }

            float panic01 = ReadPanic01();
            float disturbance01 = ReadSeaDisturbance01();
            bool isNight = seaState != null && seaState.IsNight;
            string regionId = regionalChart != null ? regionalChart.CurrentRegionId : string.Empty;
            float regionDread01 = ResolveRegionDread01(regionId);

            RadioChannelState evaluated = PhantomRadioAndReturnPolicy.EvaluateSignalState(
                true, panic01, disturbance01, isNight, regionDread01);

            bool stateChanged = evaluated != currentState;
            currentState = evaluated;
            staticIntensity = PhantomRadioAndReturnPolicy.CalculateStaticIntensity(
                currentState, panic01, disturbance01);

            if (selectNewLine || stateChanged || string.IsNullOrEmpty(lastTransmission))
            {
                lastTransmission = PhantomRadioAndReturnPolicy.SelectTransmissionLine(
                    currentState, transmissionSeed, regionId);
            }
        }

        private float ReadPanic01()
        {
            if (seaState == null)
                return 0f;

            float value = seaState.PanicLevel;
            return IsFinite(value) ? Mathf.Clamp01(value) : 0f;
        }

        private float ReadSeaDisturbance01()
        {
            if (seaState == null)
                return 0f;

            float value = seaState.SeaDisturbance;
            return IsFinite(value) ? Mathf.Clamp01(value) : 0f;
        }

        private static float ResolveRegionDread01(string regionId)
        {
            switch (RegionalChartPolicy.NormalizeId(regionId))
            {
                case "greyhaven":
                    return 0.0f;
                case "the_shallows":
                    return 0.18f;
                case "blackrock_reach":
                    return 0.42f;
                case "the_outer_shoals":
                    return 0.58f;
                case "the_drowned_parish":
                    return 0.78f;
                case "the_hollow_trench":
                    return 0.94f;
                default:
                    return 0.25f;
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private void EnsureGuiStyles()
        {
            if (panelStyle != null && headerStyle != null && bodyStyle != null)
                return;

            if (panelTexture == null)
            {
                panelTexture = new Texture2D(1, 1);
                panelTexture.hideFlags = HideFlags.HideAndDontSave;
                panelTexture.SetPixel(0, 0, GameColorSystem.UiPanelBackground);
                panelTexture.Apply();
            }

            if (borderTexture == null)
            {
                borderTexture = new Texture2D(1, 1);
                borderTexture.hideFlags = HideFlags.HideAndDontSave;
                borderTexture.SetPixel(0, 0, GameColorSystem.UiPanelBorder);
                borderTexture.Apply();
            }

            panelStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(10, 10, 6, 6)
            };
            panelStyle.normal.background = panelTexture;

            headerStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                wordWrap = false
            };
            headerStyle.normal.textColor = GameColorSystem.UiTextMuted;

            bodyStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.UpperLeft,
                fontSize = 11,
                fontStyle = FontStyle.Normal,
                wordWrap = true
            };
            bodyStyle.normal.textColor = GameColorSystem.UiTextPrimary;
        }

        private void OnGUI()
        {
            if (!isRadioOn || string.IsNullOrEmpty(lastTransmission))
                return;

            EnsureGuiStyles();

            const float margin = 18f;
            const float width = 340f;
            const float height = 56f;
            Rect rect = new Rect(
                Screen.width - width - margin,
                Screen.height - height - margin,
                width,
                height);

            Color previousColor = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(rect.x - 1f, rect.y - 1f, rect.width + 2f, rect.height + 2f), borderTexture);
            GUI.Box(rect, GUIContent.none, panelStyle);

            Color stateColor = ResolveStateColor(currentState);
            headerStyle.normal.textColor = stateColor;
            string header = $"VHF · {FormatStateLabel(currentState)} · STATIC {Mathf.RoundToInt(staticIntensity * 100f)}% [V]";
            GUI.Label(new Rect(rect.x + 10f, rect.y + 5f, rect.width - 20f, 16f), header, headerStyle);

            bodyStyle.normal.textColor = GameColorSystem.UiTextPrimary;
            GUI.Label(new Rect(rect.x + 10f, rect.y + 21f, rect.width - 20f, 30f), lastTransmission, bodyStyle);

            GUI.color = previousColor;
        }

        private static Color ResolveStateColor(RadioChannelState state)
        {
            switch (state)
            {
                case RadioChannelState.Clear:
                    return GameColorSystem.UiSonarReturn;
                case RadioChannelState.Static:
                    return GameColorSystem.UiTextMuted;
                case RadioChannelState.EchoReturn:
                    return GameColorSystem.UiWarning;
                case RadioChannelState.UnexplainedVoice:
                    return GameColorSystem.UiCritical;
                default:
                    return GameColorSystem.UiTextMuted;
            }
        }

        private static string FormatStateLabel(RadioChannelState state)
        {
            switch (state)
            {
                case RadioChannelState.Clear:
                    return "CLEAR";
                case RadioChannelState.Static:
                    return "STATIC";
                case RadioChannelState.EchoReturn:
                    return "ECHO RETURN";
                case RadioChannelState.UnexplainedVoice:
                    return "ANOMALOUS VOICE";
                default:
                    return "OFF";
            }
        }

        private void OnDestroy()
        {
            if (panelTexture != null)
            {
                Destroy(panelTexture);
                panelTexture = null;
            }
            if (borderTexture != null)
            {
                Destroy(borderTexture);
                borderTexture = null;
            }
        }
    }
}
