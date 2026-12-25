using System;
using UnityEngine;
using WhereTheSoundingsEnd.Narrative;

namespace WhereTheSoundingsEnd.World
{
    /// <summary>
    /// Spawns at most one collider-free distant 3D folklore silhouette (38m-64m) when regional
    /// dread, night, and fog conditions align, using deterministic counter hashing.
    /// Logs sightings and observation duration to the progressive [C] BestiaryCatalogOverlay.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MythicalCreatureEncounterDirector : MonoBehaviour
    {
        private const float MinSpawnDistanceMeters = 38f;
        private const float MaxSpawnDistanceMeters = 64f;
        private const float MinCheckIntervalSeconds = 18f;
        private const float MaxCheckIntervalSeconds = 36f;
        private const float MinActiveDurationSeconds = 7f;
        private const float MaxActiveDurationSeconds = 12f;

        [Header("References")]
        [SerializeField] private SeaStateDirector seaState;
        [SerializeField] private RegionalChartController regionalChart;
        [SerializeField] private DreadAndApparitionDirector dreadDirector;
        [SerializeField] private BestiaryCatalogOverlay bestiary;

        [Header("Tuning")]
        [SerializeField, Range(0f, 1f)] private float referenceMaxFogDensity = 0.04f;
        [SerializeField] private uint deterministicSeed = 0x5EED4201u;

        private uint checkCounter;
        private float nextCheckCountdown;

        private GameObject activeSilhouetteObject;
        private Material silhouetteMaterial;
        private Color baseSilhouetteColor;
        private float encounterElapsed;
        private float encounterDuration;
        private bool hasActiveEncounter;

        private GUIStyle bannerPanelStyle;
        private GUIStyle bannerTitleStyle;
        private GUIStyle bannerCaptionStyle;
        private Texture2D bannerPanelTexture;

        public bool HasActiveEncounter => hasActiveEncounter;
        public MythicalCreatureSpec ActiveLegend { get; private set; }
        public string ActiveBannerText { get; private set; } = string.Empty;

        private void Awake()
        {
            if (seaState == null)
                seaState = FindFirstObjectByType<SeaStateDirector>();
            if (regionalChart == null)
                regionalChart = FindFirstObjectByType<RegionalChartController>();
            if (dreadDirector == null)
                dreadDirector = FindFirstObjectByType<DreadAndApparitionDirector>();
            if (bestiary == null)
                bestiary = FindFirstObjectByType<BestiaryCatalogOverlay>();

            nextCheckCountdown = NextRange(MinCheckIntervalSeconds, MaxCheckIntervalSeconds, 11u);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (!IsFinite(dt) || dt <= 0f)
                return;

            if (hasActiveEncounter)
            {
                UpdateActiveEncounter(dt);
                return;
            }

            nextCheckCountdown -= dt;
            if (nextCheckCountdown > 0f)
                return;

            checkCounter++;
            nextCheckCountdown = NextRange(MinCheckIntervalSeconds, MaxCheckIntervalSeconds, 17u);

            string regionId = regionalChart != null ? regionalChart.CurrentRegionId : string.Empty;
            if (string.IsNullOrWhiteSpace(regionId))
                return;

            float dread01 = dreadDirector != null ? Sanitize01(dreadDirector.CurrentDread01) : 0f;
            float panic01 = seaState != null ? Sanitize01(seaState.PanicLevel) : 0f;
            bool isNight = seaState != null && seaState.IsNight;
            float fog01 = ReadFogDensity01();

            float selectionRoll = NextHash01(checkCounter, 29u, regionId);
            MythicalCreatureSpec candidate;
            if (!MythicalCreaturePolicy.SelectLegendForRegion(regionId, dread01, isNight, selectionRoll, out candidate))
                return;

            float spawnChance = MythicalCreaturePolicy.CalculateSpawnChance(
                candidate, dread01, panic01, isNight, fog01);
            float spawnRoll = NextHash01(checkCounter, 53u, candidate.Id);
            if (spawnRoll > spawnChance)
                return;

            SpawnEncounter(candidate, fog01, dt);
        }

        private void SpawnEncounter(MythicalCreatureSpec spec, float fog01, float initialDt)
        {
            ClearActiveEncounter();

            Vector3 origin = regionalChart != null ? regionalChart.VesselPosition : transform.position;
            if (!IsFiniteVector3(origin))
                origin = Vector3.zero;

            float angleRadians = NextHash01(checkCounter, 71u, spec.Id) * Mathf.PI * 2f;
            float distance = Mathf.Lerp(
                MinSpawnDistanceMeters,
                MaxSpawnDistanceMeters,
                NextHash01(checkCounter, 97u, spec.Id));

            Vector3 spawnPos = new Vector3(
                origin.x + Mathf.Cos(angleRadians) * distance,
                origin.y,
                origin.z + Mathf.Sin(angleRadians) * distance);

            activeSilhouetteObject = CreateSilhouettePrimitive(spec, spawnPos, fog01);
            ActiveLegend = spec;
            ActiveBannerText = MythicalCreaturePolicy.FormatEncounterBanner(spec);
            encounterElapsed = 0f;
            encounterDuration = Mathf.Lerp(
                MinActiveDurationSeconds,
                MaxActiveDurationSeconds,
                NextHash01(checkCounter, 131u, spec.Id));
            hasActiveEncounter = true;

            if (bestiary != null)
                bestiary.RecordEncounter(ActiveLegend.Id, initialDt);
        }

        private GameObject CreateSilhouettePrimitive(MythicalCreatureSpec spec, Vector3 spawnPos, float fog01)
        {
            PrimitiveType primitiveType;
            Vector3 scale;
            float yOffset;
            Color tint;

            switch (spec.Id)
            {
                case "pale_leviathan":
                    primitiveType = PrimitiveType.Capsule;
                    scale = new Vector3(4.2f, 8.5f, 4.2f);
                    yOffset = 0.8f;
                    tint = Color.Lerp(new Color(0.14f, 0.17f, 0.19f, 0.78f), RenderSettings.fogColor, fog01 * 0.45f);
                    break;
                case "drowned_bell_keeper":
                    primitiveType = PrimitiveType.Cylinder;
                    scale = new Vector3(1.6f, 4.8f, 1.6f);
                    yOffset = 3.2f;
                    tint = Color.Lerp(new Color(0.05f, 0.07f, 0.08f, 0.84f), RenderSettings.fogColor, fog01 * 0.40f);
                    break;
                case "blackrock_wyrm":
                    primitiveType = PrimitiveType.Capsule;
                    scale = new Vector3(1.8f, 6.2f, 1.8f);
                    yOffset = 1.6f;
                    tint = Color.Lerp(new Color(0.04f, 0.05f, 0.07f, 0.82f), RenderSettings.fogColor, fog01 * 0.42f);
                    break;
                case "shoals_kraken_arm":
                    primitiveType = PrimitiveType.Cylinder;
                    scale = new Vector3(1.1f, 5.4f, 1.1f);
                    yOffset = 2.8f;
                    tint = Color.Lerp(new Color(0.08f, 0.09f, 0.11f, 0.78f), RenderSettings.fogColor, fog01 * 0.45f);
                    break;
                case "oarfish_sovereign":
                    primitiveType = PrimitiveType.Cube;
                    scale = new Vector3(0.55f, 1.8f, 11.5f);
                    yOffset = 0.4f;
                    tint = Color.Lerp(new Color(0.24f, 0.28f, 0.30f, 0.76f), RenderSettings.fogColor, fog01 * 0.40f);
                    break;
                case "lantern_angler_god":
                    primitiveType = PrimitiveType.Sphere;
                    scale = new Vector3(1.35f, 1.35f, 1.35f);
                    yOffset = 2.4f;
                    tint = Color.Lerp(GameColorSystem.UiArtifactAccent, RenderSettings.fogColor, fog01 * 0.30f);
                    tint.a = 0.76f;
                    break;
                default:
                    primitiveType = PrimitiveType.Capsule;
                    scale = new Vector3(1.5f, 3.6f, 1.5f);
                    yOffset = 1.8f;
                    tint = new Color(0.05f, 0.07f, 0.09f, 0.78f);
                    break;
            }

            GameObject go = GameObject.CreatePrimitive(primitiveType);
            go.name = "MythicalLegend_" + spec.Id;
            go.transform.position = new Vector3(spawnPos.x, spawnPos.y + yOffset, spawnPos.z);
            go.transform.localScale = scale;

            if (string.Equals(spec.Id, "pale_leviathan", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(spec.Id, "blackrock_wyrm", StringComparison.OrdinalIgnoreCase))
            {
                go.transform.rotation = Quaternion.Euler(0f, NextHash01(checkCounter, 151u, spec.Id) * 360f, 78f);
            }
            else
            {
                go.transform.rotation = Quaternion.Euler(0f, NextHash01(checkCounter, 151u, spec.Id) * 360f, 0f);
            }

            // Strictly collider-free so distant legends never obstruct vessel physics.
            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
                Destroy(collider);

            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit")
                                ?? Shader.Find("Unlit/Color")
                                ?? Shader.Find("Standard");
                if (shader != null)
                {
                    silhouetteMaterial = new Material(shader);
                    silhouetteMaterial.color = tint;
                    if (silhouetteMaterial.HasProperty("_BaseColor"))
                        silhouetteMaterial.SetColor("_BaseColor", tint);
                    if (silhouetteMaterial.HasProperty("_Color"))
                        silhouetteMaterial.SetColor("_Color", tint);
                    renderer.sharedMaterial = silhouetteMaterial;
                }
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            baseSilhouetteColor = tint;
            return go;
        }

        private void UpdateActiveEncounter(float dt)
        {
            encounterElapsed += dt;
            if (bestiary != null)
                bestiary.AddCloseTime(ActiveLegend.Id, dt);

            float t = encounterDuration > 0.001f ? Mathf.Clamp01(encounterElapsed / encounterDuration) : 1f;
            float alphaEnvelope = t < 0.2f
                ? t / 0.2f
                : (t > 0.65f ? Mathf.Clamp01((1f - t) / 0.35f) : 1f);

            if (activeSilhouetteObject != null && silhouetteMaterial != null)
            {
                Color faded = baseSilhouetteColor;
                faded.a = baseSilhouetteColor.a * alphaEnvelope;
                silhouetteMaterial.color = faded;
                if (silhouetteMaterial.HasProperty("_BaseColor"))
                    silhouetteMaterial.SetColor("_BaseColor", faded);
                if (silhouetteMaterial.HasProperty("_Color"))
                    silhouetteMaterial.SetColor("_Color", faded);
            }

            if (encounterElapsed >= encounterDuration)
                ClearActiveEncounter();
        }

        private void ClearActiveEncounter()
        {
            if (activeSilhouetteObject != null)
            {
                Destroy(activeSilhouetteObject);
                activeSilhouetteObject = null;
            }

            if (silhouetteMaterial != null)
            {
                Destroy(silhouetteMaterial);
                silhouetteMaterial = null;
            }

            hasActiveEncounter = false;
            ActiveLegend = default(MythicalCreatureSpec);
            ActiveBannerText = string.Empty;
            encounterElapsed = 0f;
            encounterDuration = 0f;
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

        private float NextRange(float min, float max, uint salt)
        {
            return Mathf.Lerp(min, max, NextHash01(checkCounter, salt, string.Empty));
        }

        private float NextHash01(uint counter, uint salt, string key)
        {
            uint h = deterministicSeed ^ (counter * 0x9E3779B1u) ^ (salt * 0x85EBCA77u);
            if (!string.IsNullOrEmpty(key))
            {
                for (int i = 0; i < key.Length; i++)
                {
                    h ^= key[i];
                    h *= 0x01000193u;
                }
            }

            h ^= h >> 16;
            h *= 0x7FEB352Du;
            h ^= h >> 15;
            h *= 0x846CA68Bu;
            h ^= h >> 16;

            return (h & 0x00FFFFFFu) / 16777216f;
        }

        private void EnsureGuiStyles()
        {
            if (bannerPanelStyle != null && bannerTitleStyle != null && bannerCaptionStyle != null)
                return;

            if (bannerPanelTexture == null)
            {
                bannerPanelTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                bannerPanelTexture.SetPixel(0, 0, GameColorSystem.UiPanelBackground);
                bannerPanelTexture.Apply();
            }

            bannerPanelStyle = new GUIStyle(GUI.skin.box);
            bannerPanelStyle.normal.background = bannerPanelTexture;
            bannerPanelStyle.padding = new RectOffset(18, 18, 10, 10);

            bannerTitleStyle = new GUIStyle(GUI.skin.label);
            bannerTitleStyle.alignment = TextAnchor.MiddleCenter;
            bannerTitleStyle.fontStyle = FontStyle.Bold;
            bannerTitleStyle.fontSize = 14;
            bannerTitleStyle.normal.textColor = GameColorSystem.UiArtifactAccent;

            bannerCaptionStyle = new GUIStyle(GUI.skin.label);
            bannerCaptionStyle.alignment = TextAnchor.MiddleCenter;
            bannerCaptionStyle.fontStyle = FontStyle.Italic;
            bannerCaptionStyle.fontSize = 12;
            bannerCaptionStyle.wordWrap = true;
            bannerCaptionStyle.normal.textColor = GameColorSystem.UiTextMuted;
        }

        private void OnGUI()
        {
            if (!hasActiveEncounter || string.IsNullOrEmpty(ActiveBannerText))
                return;

            float t = encounterDuration > 0.001f ? Mathf.Clamp01(encounterElapsed / encounterDuration) : 1f;
            float alpha = t < 0.15f
                ? t / 0.15f
                : (t > 0.7f ? Mathf.Clamp01((1f - t) / 0.3f) : 1f);
            if (alpha <= 0.01f)
                return;

            EnsureGuiStyles();

            Color previousColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha * 0.92f);

            float width = Mathf.Min(520f, Screen.width - 40f);
            float height = 56f;
            Rect rect = new Rect((Screen.width - width) * 0.5f, 76f, width, height);
            GUI.Box(rect, GUIContent.none, bannerPanelStyle);

            string title = string.IsNullOrWhiteSpace(ActiveLegend.FolkloreTitle)
                ? ActiveLegend.DisplayName
                : ActiveLegend.DisplayName + " — " + ActiveLegend.FolkloreTitle;
            GUI.Label(new Rect(rect.x + 12f, rect.y + 6f, rect.width - 24f, 22f), title, bannerTitleStyle);
            GUI.Label(new Rect(rect.x + 12f, rect.y + 27f, rect.width - 24f, 22f), ActiveLegend.EncounterCaption, bannerCaptionStyle);

            GUI.color = previousColor;
        }

        private void OnDestroy()
        {
            ClearActiveEncounter();
            if (bannerPanelTexture != null)
            {
                Destroy(bannerPanelTexture);
                bannerPanelTexture = null;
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
