using UnityEngine;

namespace WhereTheSoundingsEnd.World
{
    /// <summary>
    /// Tracks regional/environmental dread, subtle compass drift, and spawns at most one
    /// collider-free distant fog apparition at a time well clear of the vessel (28m-52m).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DreadAndApparitionDirector : MonoBehaviour
    {
        private const float MinSpawnDistanceMeters = 28f;
        private const float MaxSpawnDistanceMeters = 52f;
        private const float MinCheckIntervalSeconds = 9f;
        private const float MaxCheckIntervalSeconds = 22f;
        private const float MinActiveDurationSeconds = 5.5f;
        private const float MaxActiveDurationSeconds = 9.5f;

        [Header("References")]
        [SerializeField] private SeaStateDirector seaState;
        [SerializeField] private RegionalChartController regionalChart;
        [SerializeField] private MaritimeEventDirector maritimeEvents;

        [Header("Tuning")]
        [SerializeField, Range(0f, 1f)] private float referenceMaxFogDensity = 0.04f;

        private GameObject activeApparitionObject;
        private Material apparitionMaterial;
        private Color baseApparitionColor;
        private float apparitionElapsed;
        private float apparitionDuration;
        private float nextCheckCountdown;

        private GUIStyle captionStyle;
        private GUIStyle panelStyle;
        private Texture2D panelTexture;

        public float CurrentDread01 { get; private set; }
        public float CompassDriftDegrees { get; private set; }
        public ApparitionKind ActiveApparition { get; private set; }
        public string ActiveSightingNote { get; private set; } = string.Empty;

        private void Awake()
        {
            if (seaState == null)
                seaState = FindFirstObjectByType<SeaStateDirector>();
            if (regionalChart == null)
                regionalChart = FindFirstObjectByType<RegionalChartController>();
            if (maritimeEvents == null)
                maritimeEvents = FindFirstObjectByType<MaritimeEventDirector>();

            nextCheckCountdown = Random.Range(MinCheckIntervalSeconds, MaxCheckIntervalSeconds);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (!IsFinite(dt) || dt <= 0f)
                return;

            string regionId = regionalChart != null ? regionalChart.CurrentRegionId : "greyhaven";
            float panic = seaState != null ? Sanitize01(seaState.PanicLevel) : 0f;
            bool isNight = seaState != null && seaState.IsNight;
            float harshness = maritimeEvents != null ? Sanitize01(maritimeEvents.CurrentHarshness) : 0f;
            float fog01 = ReadFogDensity01();

            float baseline = DreadAndApparitionPolicy.GetRegionDreadBaseline(regionId);
            CurrentDread01 = Mathf.Clamp01(
                baseline +
                panic * 0.22f +
                harshness * 0.14f +
                (isNight ? 0.10f : 0f) +
                fog01 * 0.12f);

            CompassDriftDegrees = DreadAndApparitionPolicy.CalculateCompassDriftDegrees(
                CurrentDread01,
                Time.time);

            if (ActiveApparition != ApparitionKind.None)
            {
                UpdateActiveApparition(dt);
                return;
            }

            nextCheckCountdown -= dt;
            if (nextCheckCountdown > 0f)
                return;

            bool nearGreyhaven = string.Equals(regionId, "greyhaven", System.StringComparison.OrdinalIgnoreCase);
            float baseInterval = Random.Range(MinCheckIntervalSeconds, MaxCheckIntervalSeconds);
            nextCheckCountdown = nearGreyhaven ? baseInterval * 2.25f : baseInterval;

            float chance = DreadAndApparitionPolicy.CalculateApparitionChance(
                CurrentDread01, panic, isNight, fog01);
            if (Random.value > chance)
                return;

            ApparitionKind kind = DreadAndApparitionPolicy.SelectApparitionKind(
                CurrentDread01, Random.value, isNight);
            if (kind == ApparitionKind.None)
                return;

            SpawnApparition(kind, fog01);
        }

        private void SpawnApparition(ApparitionKind kind, float fog01)
        {
            ClearActiveApparition();

            Vector3 origin = regionalChart != null ? regionalChart.VesselPosition : transform.position;
            if (!IsFiniteVector3(origin))
                origin = Vector3.zero;

            float angleRadians = Random.Range(0f, Mathf.PI * 2f);
            float distance = Random.Range(MinSpawnDistanceMeters, MaxSpawnDistanceMeters);
            Vector3 spawnPos = new Vector3(
                origin.x + Mathf.Cos(angleRadians) * distance,
                origin.y,
                origin.z + Mathf.Sin(angleRadians) * distance);

            GameObject go = CreateApparitionPrimitive(kind, spawnPos, fog01);
            activeApparitionObject = go;
            ActiveApparition = kind;
            ActiveSightingNote = DreadAndApparitionPolicy.FormatApparitionNote(kind);
            apparitionElapsed = 0f;
            apparitionDuration = Random.Range(MinActiveDurationSeconds, MaxActiveDurationSeconds);
        }

        private GameObject CreateApparitionPrimitive(ApparitionKind kind, Vector3 spawnPos, float fog01)
        {
            PrimitiveType primitiveType;
            Vector3 scale;
            float yOffset;
            Color tint;

            switch (kind)
            {
                case ApparitionKind.DistantLight:
                    primitiveType = PrimitiveType.Sphere;
                    scale = new Vector3(0.85f, 0.85f, 0.85f);
                    yOffset = 2.6f;
                    tint = Color.Lerp(new Color(0.55f, 0.62f, 0.54f, 0.72f), RenderSettings.fogColor, fog01 * 0.35f);
                    break;
                case ApparitionKind.FloatingSilhouette:
                    primitiveType = PrimitiveType.Capsule;
                    scale = new Vector3(0.75f, 1.45f, 0.75f);
                    yOffset = 1.4f;
                    tint = Color.Lerp(new Color(0.05f, 0.07f, 0.09f, 0.78f), RenderSettings.fogColor, fog01 * 0.45f);
                    break;
                case ApparitionKind.WakeShadow:
                    primitiveType = PrimitiveType.Cube;
                    scale = new Vector3(3.6f, 0.25f, 7.2f);
                    yOffset = -0.15f;
                    tint = Color.Lerp(new Color(0.02f, 0.04f, 0.06f, 0.68f), RenderSettings.fogColor, fog01 * 0.4f);
                    break;
                case ApparitionKind.InvertedReflection:
                    primitiveType = PrimitiveType.Cylinder;
                    scale = new Vector3(0.55f, 3.2f, 0.55f);
                    yOffset = -1.2f;
                    tint = Color.Lerp(new Color(0.08f, 0.12f, 0.15f, 0.62f), RenderSettings.fogColor, fog01 * 0.5f);
                    break;
                default:
                    primitiveType = PrimitiveType.Capsule;
                    scale = Vector3.one;
                    yOffset = 1f;
                    tint = new Color(0.06f, 0.08f, 0.10f, 0.6f);
                    break;
            }

            GameObject go = GameObject.CreatePrimitive(primitiveType);
            go.name = "FogApparition_" + kind;
            go.transform.position = new Vector3(spawnPos.x, spawnPos.y + yOffset, spawnPos.z);
            go.transform.localScale = scale;

            // Strictly collider-free so apparitions never block vessel navigation or physics.
            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
                Destroy(collider);

            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Standard");
                if (shader != null)
                {
                    apparitionMaterial = new Material(shader);
                    apparitionMaterial.color = tint;
                    if (apparitionMaterial.HasProperty("_BaseColor"))
                        apparitionMaterial.SetColor("_BaseColor", tint);
                    if (apparitionMaterial.HasProperty("_Color"))
                        apparitionMaterial.SetColor("_Color", tint);
                    renderer.sharedMaterial = apparitionMaterial;
                }
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            baseApparitionColor = tint;
            return go;
        }

        private void UpdateActiveApparition(float dt)
        {
            apparitionElapsed += dt;
            float t = apparitionDuration > 0.001f ? Mathf.Clamp01(apparitionElapsed / apparitionDuration) : 1f;

            // Smooth fade-in then dissolve-out.
            float alphaEnvelope = t < 0.2f
                ? t / 0.2f
                : (t > 0.65f ? Mathf.Clamp01((1f - t) / 0.35f) : 1f);

            if (activeApparitionObject != null && apparitionMaterial != null)
            {
                Color faded = baseApparitionColor;
                faded.a = baseApparitionColor.a * alphaEnvelope;
                apparitionMaterial.color = faded;
                if (apparitionMaterial.HasProperty("_BaseColor"))
                    apparitionMaterial.SetColor("_BaseColor", faded);
                if (apparitionMaterial.HasProperty("_Color"))
                    apparitionMaterial.SetColor("_Color", faded);
            }

            if (apparitionElapsed >= apparitionDuration)
                ClearActiveApparition();
        }

        private void ClearActiveApparition()
        {
            if (activeApparitionObject != null)
            {
                Destroy(activeApparitionObject);
                activeApparitionObject = null;
            }

            if (apparitionMaterial != null)
            {
                Destroy(apparitionMaterial);
                apparitionMaterial = null;
            }

            ActiveApparition = ApparitionKind.None;
            ActiveSightingNote = string.Empty;
            apparitionElapsed = 0f;
            apparitionDuration = 0f;
        }

        private float ReadFogDensity01()
        {
            float density = RenderSettings.fogDensity;
            if (!IsFinite(density) || density <= 0f)
                return 0f;

            float maxDensity = IsFinite(referenceMaxFogDensity) && referenceMaxFogDensity > 0.0001f
                ? referenceMaxFogDensity
                : 0.04f;
            return Mathf.Clamp01(density / maxDensity);
        }

        private void EnsureGuiStyles()
        {
            if (captionStyle != null && panelStyle != null)
                return;

            if (panelTexture == null)
            {
                panelTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                panelTexture.SetPixel(0, 0, GameColorSystem.UiPanelBackground);
                panelTexture.Apply();
            }

            panelStyle = new GUIStyle(GUI.skin.box);
            panelStyle.normal.background = panelTexture;
            panelStyle.padding = new RectOffset(14, 14, 8, 8);

            captionStyle = new GUIStyle(GUI.skin.label);
            captionStyle.alignment = TextAnchor.MiddleCenter;
            captionStyle.fontStyle = FontStyle.Italic;
            captionStyle.fontSize = 13;
            captionStyle.wordWrap = true;
            captionStyle.normal.textColor = GameColorSystem.UiTextMuted;
        }

        private void OnGUI()
        {
            if (ActiveApparition == ApparitionKind.None || string.IsNullOrEmpty(ActiveSightingNote))
                return;

            float t = apparitionDuration > 0.001f ? Mathf.Clamp01(apparitionElapsed / apparitionDuration) : 1f;
            float alpha = t < 0.15f
                ? t / 0.15f
                : (t > 0.7f ? Mathf.Clamp01((1f - t) / 0.3f) : 1f);
            if (alpha <= 0.01f)
                return;

            EnsureGuiStyles();

            Color previousColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha * 0.92f);

            float width = Mathf.Min(480f, Screen.width - 40f);
            float height = 38f;
            Rect rect = new Rect((Screen.width - width) * 0.5f, Screen.height - 108f, width, height);
            GUI.Box(rect, GUIContent.none, panelStyle);
            GUI.Label(rect, ActiveSightingNote, captionStyle);

            GUI.color = previousColor;
        }

        private void OnDestroy()
        {
            ClearActiveApparition();
            if (panelTexture != null)
            {
                Destroy(panelTexture);
                panelTexture = null;
            }
        }

        private static float Sanitize01(float value)
        {
            return IsFinite(value) ? Mathf.Clamp01(value) : 0f;
        }

        private static bool IsFiniteVector3(Vector3 value)
        {
            return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
