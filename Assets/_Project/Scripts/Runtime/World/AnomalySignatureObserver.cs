using UnityEngine;

namespace WhereTheSoundingsEnd.World
{
    /// <summary>
    /// Periodically samples deck anomaly signatures from sea state and chart context using
    /// a deterministic internal counter hash. Renders a quiet corner badge only while an
    /// anomaly is active.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AnomalySignatureObserver : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SeaStateDirector seaState;
        [SerializeField] private RegionalChartController regionalChart;

        [Header("Sampling")]
        [SerializeField, Min(0.5f)] private float sampleIntervalSeconds = 6f;

        private uint sampleCounter;
        private float nextSampleTime;

        private GUIStyle panelStyle;
        private GUIStyle titleStyle;
        private GUIStyle noteStyle;
        private Texture2D panelTexture;
        private Texture2D borderTexture;

        public DeckAnomalyKind ActiveAnomaly { get; private set; }
        public float AnomalyIntensity01 { get; private set; }
        public float TemperatureDropCelsius { get; private set; }
        public string ActiveSensoryNote { get; private set; } = string.Empty;

        public void Configure(SeaStateDirector director, RegionalChartController chart)
        {
            seaState = director;
            regionalChart = chart;
        }

        private void Awake()
        {
            if (seaState == null)
                seaState = FindFirstObjectByType<SeaStateDirector>();
            if (regionalChart == null)
                regionalChart = FindFirstObjectByType<RegionalChartController>();
        }

        private void OnEnable()
        {
            nextSampleTime = 0f;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            if (!IsFinite(now) || now < nextSampleTime)
                return;

            float interval = IsFinite(sampleIntervalSeconds) && sampleIntervalSeconds >= 0.5f
                ? sampleIntervalSeconds
                : 6f;
            nextSampleTime = now + interval;
            SampleNow();
        }

        /// <summary>
        /// Evaluates a single deterministic anomaly sample from current world references.
        /// </summary>
        public void SampleNow()
        {
            float disturbance = seaState != null ? seaState.SeaDisturbance : 0f;
            float panic = seaState != null ? seaState.PanicLevel : 0f;
            bool isNight = seaState != null && seaState.IsNight;
            bool nearHarbour = ResolveNearHarbour();
            float depthMeters = ResolveDepthMeters(nearHarbour);

            AnomalyIntensity01 = AnomalySignaturePolicy.CalculateAnomalyIntensity(
                disturbance, panic, depthMeters, isNight);

            float roll01 = NextDeterministicRoll01();
            ActiveAnomaly = AnomalySignaturePolicy.EvaluateAnomaly(
                AnomalyIntensity01, roll01, nearHarbour);
            TemperatureDropCelsius = AnomalySignaturePolicy.CalculateTemperatureDropCelsius(
                ActiveAnomaly, AnomalyIntensity01);
            ActiveSensoryNote = AnomalySignaturePolicy.GetAnomalySensoryNote(ActiveAnomaly);
        }

        private bool ResolveNearHarbour()
        {
            if (regionalChart != null)
            {
                string regionId = RegionalChartPolicy.NormalizeId(regionalChart.CurrentRegionId);
                if (regionId.Length > 0)
                    return regionId == "greyhaven";

                Vector3 chartPos = regionalChart.VesselPosition;
                if (IsFinite(chartPos.x) && IsFinite(chartPos.z))
                    return chartPos.x > -42f && chartPos.x < 42f && chartPos.z > -18f && chartPos.z < 48f;
            }

            Vector3 pos = transform.position;
            if (!IsFinite(pos.x) || !IsFinite(pos.z))
                return false;

            return pos.x > -42f && pos.x < 42f && pos.z > -18f && pos.z < 48f;
        }

        private float ResolveDepthMeters(bool nearHarbour)
        {
            if (nearHarbour)
                return 10f;

            if (regionalChart != null)
            {
                switch (RegionalChartPolicy.NormalizeId(regionalChart.CurrentRegionId))
                {
                    case "the_shallows": return 22f;
                    case "blackrock_reach": return 55f;
                    case "the_outer_shoals": return 70f;
                    case "the_drowned_parish": return 95f;
                    case "the_hollow_trench": return 180f;
                }

                Vector3 pos = regionalChart.VesselPosition;
                if (IsFinite(pos.x) && IsFinite(pos.z))
                {
                    float dist = Mathf.Sqrt(pos.x * pos.x + pos.z * pos.z);
                    return Mathf.Clamp(12f + dist * 0.25f, 12f, 180f);
                }
            }

            return 25f;
        }

        private float NextDeterministicRoll01()
        {
            unchecked
            {
                sampleCounter++;
                uint h = sampleCounter * 0x9E3779B9u;
                h ^= h >> 16;
                h *= 0x85EBCA6Bu;
                h ^= h >> 13;
                h *= 0xC2B2AE35u;
                h ^= h >> 16;
                return (h & 0x00FFFFFFu) / 16777216f;
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private void EnsureGuiStyles()
        {
            if (panelStyle != null && titleStyle != null && noteStyle != null)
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

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false
            };
            titleStyle.normal.textColor = GameColorSystem.UiSonarReturn;

            noteStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 10,
                fontStyle = FontStyle.Normal,
                alignment = TextAnchor.UpperLeft,
                wordWrap = true
            };
            noteStyle.normal.textColor = GameColorSystem.UiTextMuted;
        }

        private void OnGUI()
        {
            if (ActiveAnomaly == DeckAnomalyKind.None)
                return;

            EnsureGuiStyles();

            const float width = 270f;
            const float height = 56f;
            Rect rect = new Rect(18f, Screen.height - height - 18f, width, height);

            Color previousColor = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(rect.x - 1f, rect.y - 1f, rect.width + 2f, rect.height + 2f), borderTexture);
            GUI.Box(rect, GUIContent.none, panelStyle);

            Color accent = ActiveAnomaly == DeckAnomalyKind.HullKnock
                ? GameColorSystem.UiCritical
                : ActiveAnomaly == DeckAnomalyKind.ColdSpot || ActiveAnomaly == DeckAnomalyKind.PhantomBell
                    ? GameColorSystem.UiSonarReturn
                    : GameColorSystem.UiWarning;
            titleStyle.normal.textColor = accent;

            string label = FormatAnomalyTitle(ActiveAnomaly);
            string tempSuffix = TemperatureDropCelsius < 0f
                ? $" · {TemperatureDropCelsius:0.0}°C"
                : string.Empty;

            GUI.Label(new Rect(rect.x + 10f, rect.y + 6f, rect.width - 20f, 16f), label + tempSuffix, titleStyle);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 23f, rect.width - 20f, 28f), ActiveSensoryNote, noteStyle);

            GUI.color = previousColor;
        }

        private static string FormatAnomalyTitle(DeckAnomalyKind kind)
        {
            switch (kind)
            {
                case DeckAnomalyKind.ColdSpot: return "COLD SPOT";
                case DeckAnomalyKind.PhantomBell: return "HEADLAND BELL";
                case DeckAnomalyKind.WrongDepthEcho: return "FALSE SOUNDING";
                case DeckAnomalyKind.BioluminescentWake: return "PALE WAKE";
                case DeckAnomalyKind.HullKnock: return "KEEL KNOCK";
                default: return string.Empty;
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
