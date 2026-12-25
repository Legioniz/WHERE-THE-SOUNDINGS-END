using UnityEngine;
using Yarn.Unity;
using System.Collections.Generic;
using WhereTheSoundingsEnd.Inventory;
using WhereTheSoundingsEnd.Core;
using WhereTheSoundingsEnd.Persistence;
using WhereTheSoundingsEnd.Streaming;

namespace WhereTheSoundingsEnd.World
{
    /// <summary>
    /// Greyhaven action-driven clock and psychological pressure director.
    /// Time advances only while the vessel is genuinely moving or a supported harvest / survey action is active.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SeaStateDirector : MonoBehaviour, ISaveParticipant
    {
        [Header("References")]
        [SerializeField] private Rigidbody vesselBody;
        [SerializeField] private DialogueRunner dialogueRunner;
        [SerializeField] private HarvestingMinigameController harvesting;
        [SerializeField] private SpatialCargoHold cargoHold;

        [Header("Clock")]
        [SerializeField, Min(1f)] private float gameSecondsPerRealSecond = 72f;
        [SerializeField, Min(0f)] private float movementThreshold = 0.25f;
        [SerializeField, Range(0f, 23f)] private float startingHour = 7f;
        [SerializeField] private float nightStartsAtHour = 19f;
        [SerializeField] private float dayStartsAtHour = 5f;

        [Header("Panic")]
        [SerializeField, Range(0f, 1f)] private float panicLevel;
        [SerializeField, Min(0f)] private float nightPanicPerGameMinute = 0.0012f;
        [SerializeField, Min(0f)] private float fogPanicPerGameMinute = 0.0025f;
        [SerializeField, Min(0f)] private float daylightRecoveryPerGameMinute = 0.00065f;
        [SerializeField, Min(0f)] private float safeHarbourRecoveryPerGameMinute = 0.0015f;

        [Header("Atmosphere")]
        [SerializeField] private float baseFogDensity = 0.0018f;
        [SerializeField] private Color dayFog = new Color(0.15f, 0.20f, 0.21f);
        [SerializeField] private Color nightFog = new Color(0.025f, 0.045f, 0.065f);

        private readonly WorldClock worldClock = new WorldClock();
        private RandomStreamCoordinator randomCoordinator;
        private Pcg32Random fallbackRng;
        private double timeOfDaySeconds;
        private float seaDisturbance;
        private float weatherFogPressure;
        private float fogRemainingGameSeconds;
        private float weatherShiftCooldown;
        private Material birdMaterial;
        private Material phantomMaterial;
        private GameObject pooledPhantom;
        private GameObject pooledBirdSwarm;
        private AddressablePrefabPool addressablePrefabPool;
        private GameObject addressablePhantom;
        private GameObject addressableBirdSwarm;
        private float phantomRemaining;
        private float birdSwarmRemaining;
        private bool harvestingActive;
        private bool surveyingActive;
        private int interactionClaimFrame = -1;
        private float hallucinationCooldown;
        private bool birdEventPending;
        private float birdEventCountdown;
        private float[] sourceBasePitch = System.Array.Empty<float>();
        private float[] sourceBaseVolume = System.Array.Empty<float>();
        private string latestOmen = string.Empty;
        private Light[] sceneLights = System.Array.Empty<Light>();
        private AudioSource[] soundscapeSources = System.Array.Empty<AudioSource>();

        public double ElapsedGameSeconds => worldClock.ElapsedSeconds;
        public double TimeOfDaySeconds => timeOfDaySeconds;
        public int DayNumber => Mathf.FloorToInt((float)(worldClock.ElapsedSeconds / 86400.0)) + 1;
        public float PanicLevel => panicLevel;
        public float SeaDisturbance => seaDisturbance;
        public bool IsNight => CurrentHour >= nightStartsAtHour || CurrentHour < dayStartsAtHour;
        public float CurrentHour => (float)(timeOfDaySeconds / 3600.0);
        public bool IsAdvancing { get; private set; }
        public float LastGameDeltaSeconds { get; private set; }
        public bool IsDialogueActive => dialogueRunner != null && dialogueRunner.IsDialogueRunning;
        public bool IsHarvesting => harvestingActive;
        public bool IsSurveying => surveyingActive;
        public bool IsGameplayActionBusy => IsDialogueActive || harvestingActive || surveyingActive;
        public string LatestOmen => latestOmen;

        /// <summary>
        /// Allows only one new player interaction to begin during a rendered frame.
        /// Active dialogue, harvesting and surveying actions remain exclusive until ended.
        /// </summary>
        public bool TryClaimInteraction()
        {
            if (IsGameplayActionBusy || interactionClaimFrame == Time.frameCount)
                return false;

            interactionClaimFrame = Time.frameCount;
            return true;
        }

        private Pcg32Random GetRandom()
        {
            if (randomCoordinator == null)
                randomCoordinator = FindFirstObjectByType<RandomStreamCoordinator>();
            if (randomCoordinator != null)
                return randomCoordinator.GetStream(SeededRandomRegistry.SeaStateStreamId);
            if (fallbackRng == null)
                fallbackRng = new Pcg32Random(SeededRandomRegistry.Hash64(SeededRandomRegistry.SeaStateStreamId), 54UL);
            return fallbackRng;
        }

        private void Awake()
        {
            RefreshSceneTargets();
            if (timeOfDaySeconds <= 0.0)
                timeOfDaySeconds = startingHour * 3600.0;
            weatherShiftCooldown = GetRandom().NextRange(900f, 1500f);
        }

        private void EnsureTransientPool(string address)
        {
            if (addressablePrefabPool != null && !addressablePrefabPool.IsReady(address))
                addressablePrefabPool.WarmPool(address, 1, 2);
        }

        private void Start()
        {
            addressablePrefabPool = FindFirstObjectByType<AddressablePrefabPool>();
            if (addressablePrefabPool == null) return;

            addressablePrefabPool.WarmPool("runtime.panic.shadow", 1, 2, (success, error) =>
            {
                if (!success)
                    Debug.LogWarning("[SeaState] Addressable phantom pool unavailable; using local pooled fallback. " + error, this);
            });
            addressablePrefabPool.WarmPool("runtime.panic.bird_swarm", 1, 2, (success, error) =>
            {
                if (!success)
                    Debug.LogWarning("[SeaState] Addressable bird pool unavailable; using local pooled fallback. " + error, this);
            });
        }

        public void Configure(Rigidbody boat, DialogueRunner runner, HarvestingMinigameController harvest, SpatialCargoHold hold)
        {
            vesselBody = boat;
            dialogueRunner = runner;
            harvesting = harvest;
            cargoHold = hold;
        }

        /// <summary>Refreshes ambience targets after an additive area activates or unloads.</summary>
        public void RefreshSceneTargets()
        {
            RestoreSoundscapeBaselines();
            sceneLights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            AudioSource[] allSources = FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
            List<AudioSource> ambientSources = new List<AudioSource>(allSources.Length);
            for (int i = 0; i < allSources.Length; i++)
            {
                // Warp looping ambience only so one-shot SFX and sonar pings keep their pitch/volume.
                if (allSources[i] != null && allSources[i].loop)
                    ambientSources.Add(allSources[i]);
            }
            soundscapeSources = ambientSources.ToArray();
            sourceBasePitch = new float[soundscapeSources.Length];
            sourceBaseVolume = new float[soundscapeSources.Length];
            for (int i = 0; i < soundscapeSources.Length; i++)
            {
                sourceBasePitch[i] = soundscapeSources[i] != null ? soundscapeSources[i].pitch : 1f;
                sourceBaseVolume[i] = soundscapeSources[i] != null ? soundscapeSources[i].volume : 1f;
            }
        }

        private void RestoreSoundscapeBaselines()
        {
            // Restore the previous atmosphere baselines before recapturing the active scene set.
            // Otherwise every area transition would treat already-warped pitch/volume as a new
            // baseline and progressively attenuate persistent ambience.
            for (int i = 0; i < soundscapeSources.Length; i++)
            {
                AudioSource source = soundscapeSources[i];
                if (source == null) continue;
                if (i < sourceBasePitch.Length) source.pitch = sourceBasePitch[i];
                if (i < sourceBaseVolume.Length) source.volume = sourceBaseVolume[i];
            }
        }

        public void SetHarvesting(bool active)
        {
            harvestingActive = active;
        }

        public void SetSurveying(bool active)
        {
            surveyingActive = active;
        }

        public void AddDisturbance(float amount)
        {
            seaDisturbance = Mathf.Clamp01(seaDisturbance + amount);
        }

        public void SetWeatherFogPressure(float normalizedPressure)
        {
            weatherFogPressure = Mathf.Clamp01(normalizedPressure);
        }

        public void AddPanic(float amount)
        {
            panicLevel = Mathf.Clamp01(panicLevel + amount);
        }

        public bool RollAberration()
        {
            float chance = FishingSimulationPolicy.CalculateAberrationChance(panicLevel, seaDisturbance);
            return GetRandom().NextFloat() < chance;
        }

        private void Update()
        {
            UpdateTransientVisualPools(Time.deltaTime);
            bool pausedByUi = Time.timeScale <= 0.0001f ||
                              (dialogueRunner != null && dialogueRunner.IsDialogueRunning);
            float speed = vesselBody == null ? 0f : HorizontalSpeed(vesselBody.linearVelocity);
            IsAdvancing = ActionDrivenClockPolicy.ShouldAdvance(speed, movementThreshold, harvestingActive || surveyingActive, pausedByUi);

            if (!IsAdvancing)
            {
                LastGameDeltaSeconds = 0f;
                UpdateAtmosphere(0f);
                return;
            }

            float gameDelta = Time.deltaTime * gameSecondsPerRealSecond;
            LastGameDeltaSeconds = gameDelta;
            worldClock.Advance(gameDelta);
            timeOfDaySeconds = (timeOfDaySeconds + gameDelta) % 86400.0;
            UpdateWeather(gameDelta);
            UpdatePanic(gameDelta);
            seaDisturbance = Mathf.MoveTowards(seaDisturbance, 0f, gameDelta / 60f * 0.0008f);
            UpdateAtmosphere(gameDelta);
            UpdateHallucination(gameDelta);
        }

        private void UpdateWeather(float gameDelta)
        {
            if (fogRemainingGameSeconds > 0f)
            {
                fogRemainingGameSeconds -= gameDelta;
                if (fogRemainingGameSeconds <= 0f)
                {
                    fogRemainingGameSeconds = 0f;
                    weatherFogPressure = 0f;
                }
                return;
            }

            weatherShiftCooldown -= gameDelta;
            if (weatherShiftCooldown > 0f) return;

            Pcg32Random rng = GetRandom();
            weatherShiftCooldown = rng.NextRange(1800f, 3600f);
            if (rng.NextFloat() < 0.34f)
            {
                weatherFogPressure = rng.NextRange(0.55f, 0.95f);
                fogRemainingGameSeconds = rng.NextRange(720f, 1200f);
            }
            else
            {
                weatherFogPressure = 0f;
            }
        }

        private void UpdatePanic(float gameDelta)
        {
            float minutes = gameDelta / 60f;
            bool foggy = weatherFogPressure > 0.1f;

            if (IsNight)
                panicLevel += nightPanicPerGameMinute * minutes;
            else
                panicLevel -= daylightRecoveryPerGameMinute * minutes;

            if (foggy)
                panicLevel += fogPanicPerGameMinute * weatherFogPressure * minutes;

            if (!IsNight && IsNearHarbour())
                panicLevel -= safeHarbourRecoveryPerGameMinute * minutes;

            panicLevel = Mathf.Clamp01(panicLevel);
        }

        private bool IsNearHarbour()
        {
            if (vesselBody == null) return false;
            Vector3 p = vesselBody.position;
            return p.x > -42f && p.x < 42f && p.z > -18f && p.z < 48f;
        }

        private void UpdateAtmosphere(float gameDelta)
        {
            float nightBlend = IsNight ? 1f : 0f;
            float panicFog = panicLevel * 0.0014f;
            RenderSettings.fog = true;
            RenderSettings.fogDensity = baseFogDensity + nightBlend * 0.0011f + panicFog + weatherFogPressure * 0.0024f;
            RenderSettings.fogColor = Color.Lerp(dayFog, nightFog, Mathf.Clamp01(nightBlend + panicLevel * 0.35f + weatherFogPressure * 0.25f));

            for (int i = 0; i < sceneLights.Length; i++)
            {
                if (sceneLights[i] == null || sceneLights[i].type != LightType.Directional) continue;
                float target = Mathf.Lerp(0.92f, 0.22f, nightBlend);
                target *= 1f - panicLevel * 0.16f;
                sceneLights[i].intensity = Mathf.MoveTowards(sceneLights[i].intensity, target, Time.unscaledDeltaTime * 0.2f);
            }

            float soundWarp = Mathf.Clamp01(nightBlend * 0.55f + panicLevel * 0.45f);
            for (int i = 0; i < soundscapeSources.Length; i++)
            {
                if (soundscapeSources[i] == null) continue;
                soundscapeSources[i].pitch = sourceBasePitch[i] * Mathf.Lerp(1f, 0.88f, soundWarp);
                soundscapeSources[i].volume = sourceBaseVolume[i] * Mathf.Lerp(1f, 0.72f, panicLevel * 0.5f);
            }
        }

        private void UpdateHallucination(float gameDelta)
        {
            // Once the omen has appeared, its countdown must continue independently of the next event cooldown.
            if (birdEventPending)
            {
                birdEventCountdown -= gameDelta;
                if (birdEventCountdown <= 0f)
                {
                    birdEventPending = false;
                    if (TryStealFish())
                    {
                        latestOmen = "The flock tears away one of the catches.";
                        SpawnBirdSwarm();
                    }
                    else
                    {
                        latestOmen = "The birds circle, but find nothing to take.";
                    }
                }
                return;
            }

            hallucinationCooldown -= gameDelta;
            if (panicLevel < 0.72f || hallucinationCooldown > 0f || vesselBody == null || !IsNight)
                return;

            Pcg32Random rng = GetRandom();
            hallucinationCooldown = rng.NextRange(55f, 105f);
            if (panicLevel > 0.9f && rng.NextFloat() < 0.34f)
            {
                birdEventPending = true;
                birdEventCountdown = 105f;
                latestOmen = "Black wings gather above the fog. Keep the catch covered.";
                return;
            }

            bool leviathan = rng.NextFloat() < 0.38f;
            latestOmen = leviathan
                ? "A vast shadow passes beneath the swell."
                : "A reef shape moves against the swell.";

            // Visual-only obstruction; reuse the cached object instead of allocating each omen.
            Vector3 forward = vesselBody.transform.forward;
            Vector3 side = vesselBody.transform.right;
            Vector3 position = vesselBody.position + forward * rng.NextRange(22f, 36f) +
                               side * rng.NextRange(-13f, 13f);
            if (addressablePhantom != null && addressablePrefabPool != null)
            {
                addressablePrefabPool.Return(addressablePhantom);
                addressablePhantom = null;
            }
            if (addressablePrefabPool != null &&
                addressablePrefabPool.IsReady("runtime.panic.shadow") &&
                addressablePrefabPool.TryRent("runtime.panic.shadow", position, Quaternion.identity, out addressablePhantom))
            {
                if (pooledPhantom != null) pooledPhantom.SetActive(false);
                addressablePhantom.name = leviathan
                    ? "Panic_Hallucination_Leviathan_Shadow"
                    : "Panic_Hallucination_Phantom_Reef";
                addressablePhantom.transform.localScale = leviathan
                    ? new Vector3(22f, 1.8f, 46f)
                    : new Vector3(5f, 1.4f, 8f);
                phantomRemaining = 6f;
                return;
            }

            if (pooledPhantom == null)
            {
                pooledPhantom = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                pooledPhantom.name = "Pooled_Panic_Hallucination";
                Collider phantomCollider = pooledPhantom.GetComponent<Collider>();
                if (phantomCollider != null) phantomCollider.enabled = false;
                Renderer phantomRenderer = pooledPhantom.GetComponent<Renderer>();
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (shader != null)
                {
                    phantomMaterial = new Material(shader);
                    phantomMaterial.color = new Color(0.015f, 0.025f, 0.03f, 0.7f);
                    if (phantomMaterial.HasProperty("_Surface")) phantomMaterial.SetFloat("_Surface", 1f);
                    if (phantomMaterial.HasProperty("_SrcBlend")) phantomMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    if (phantomMaterial.HasProperty("_DstBlend")) phantomMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    if (phantomMaterial.HasProperty("_ZWrite")) phantomMaterial.SetFloat("_ZWrite", 0f);
                    phantomMaterial.renderQueue = 3000;
                    phantomRenderer.sharedMaterial = phantomMaterial;
                }
            }
            pooledPhantom.name = leviathan
                ? "Panic_Hallucination_Leviathan_Shadow"
                : "Panic_Hallucination_Phantom_Reef";
            pooledPhantom.transform.SetPositionAndRotation(position, Quaternion.identity);
            pooledPhantom.transform.localScale = leviathan
                ? new Vector3(22f, 1.8f, 46f)
                : new Vector3(5f, 1.4f, 8f);
            pooledPhantom.SetActive(true);
            phantomRemaining = 6f;
        }

        private bool TryStealFish()
        {
            if (cargoHold == null) return false;
            IReadOnlyList<CargoPlacement> placements = cargoHold.Placements;
            List<CargoPlacement> exposedFish = new List<CargoPlacement>();
            for (int i = 0; i < placements.Count; i++)
            {
                CargoPlacement placement = placements[i];
                CargoItemDefinition definition = placement == null ? null : cargoHold.GetItemDefinition(placement.itemId);
                if (definition != null && definition.Category == CargoItemCategory.Fish && !definition.IsQuestCritical)
                    exposedFish.Add(placement);
            }
            if (exposedFish.Count == 0) return false;
            CargoPlacement stolen = exposedFish[GetRandom().NextInt(0, exposedFish.Count)];
            CargoPlacement removed;
            return cargoHold.TryRemove(stolen.instanceId, out removed);
        }

        private void SpawnBirdSwarm()
        {
            if (vesselBody == null) return;
            EnsureTransientPool("runtime.panic.bird_swarm");
            if (birdMaterial == null)
            {
                Shader birdShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (birdShader != null)
                {
                    birdMaterial = new Material(birdShader);
                    birdMaterial.color = new Color(0.015f, 0.02f, 0.025f);
                }
            }

            if (addressableBirdSwarm != null && addressablePrefabPool != null)
            {
                addressablePrefabPool.Return(addressableBirdSwarm);
                addressableBirdSwarm = null;
            }
            if (addressablePrefabPool != null &&
                addressablePrefabPool.IsReady("runtime.panic.bird_swarm") &&
                addressablePrefabPool.TryRent(
                    "runtime.panic.bird_swarm",
                    vesselBody.position + Vector3.up * 7f,
                    vesselBody.rotation,
                    vesselBody.transform,
                    out addressableBirdSwarm))
            {
                if (pooledBirdSwarm != null) pooledBirdSwarm.SetActive(false);
                birdSwarmRemaining = 5f;
                return;
            }

            if (pooledBirdSwarm == null)
            {
                pooledBirdSwarm = new GameObject("Pooled_Panic_Bird_Swarm");
                pooledBirdSwarm.transform.SetParent(vesselBody.transform, false);
                pooledBirdSwarm.transform.localPosition = Vector3.up * 7f;
                pooledBirdSwarm.AddComponent<PanicBirdSwarmVisual>();
                for (int i = 0; i < 7; i++)
                {
                    GameObject bird = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    bird.name = "Phantom_Seabird";
                    bird.transform.SetParent(pooledBirdSwarm.transform, false);
                    bird.transform.localPosition = new Vector3(
                        VisualRandom.Range(-5f, 5f), VisualRandom.Range(-1f, 2f), VisualRandom.Range(-5f, 5f));
                    bird.transform.localScale = new Vector3(0.45f, 0.18f, 0.8f);
                    Collider birdCollider = bird.GetComponent<Collider>();
                    if (birdCollider != null) birdCollider.enabled = false;
                    Renderer birdRenderer = bird.GetComponent<Renderer>();
                    if (birdMaterial != null) birdRenderer.sharedMaterial = birdMaterial;
                }
            }
            else
            {
                for (int i = 0; i < pooledBirdSwarm.transform.childCount; i++)
                {
                    Transform bird = pooledBirdSwarm.transform.GetChild(i);
                    bird.localPosition = new Vector3(
                        VisualRandom.Range(-5f, 5f), VisualRandom.Range(-1f, 2f), VisualRandom.Range(-5f, 5f));
                }
            }
            pooledBirdSwarm.SetActive(true);
            birdSwarmRemaining = 5f;
        }

        private void UpdateTransientVisualPools(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            if (addressablePhantom != null && !addressablePhantom.activeSelf)
                addressablePhantom = null;
            if (addressablePhantom != null)
            {
                phantomRemaining -= deltaTime;
                if (phantomRemaining <= 0f)
                {
                    if (addressablePrefabPool != null) addressablePrefabPool.Return(addressablePhantom);
                    addressablePhantom = null;
                }
            }
            if (addressableBirdSwarm != null && !addressableBirdSwarm.activeSelf)
                addressableBirdSwarm = null;
            if (addressableBirdSwarm != null)
            {
                birdSwarmRemaining -= deltaTime;
                if (birdSwarmRemaining <= 0f)
                {
                    if (addressablePrefabPool != null) addressablePrefabPool.Return(addressableBirdSwarm);
                    addressableBirdSwarm = null;
                }
            }
            if (pooledPhantom != null && pooledPhantom.activeSelf)
            {
                phantomRemaining -= deltaTime;
                if (phantomRemaining <= 0f) pooledPhantom.SetActive(false);
            }
            if (pooledBirdSwarm != null && pooledBirdSwarm.activeSelf)
            {
                birdSwarmRemaining -= deltaTime;
                if (birdSwarmRemaining <= 0f) pooledBirdSwarm.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (addressablePrefabPool != null && addressablePhantom != null)
                addressablePrefabPool.Return(addressablePhantom);
            if (addressablePrefabPool != null && addressableBirdSwarm != null)
                addressablePrefabPool.Return(addressableBirdSwarm);
            if (pooledPhantom != null) Destroy(pooledPhantom);
            if (pooledBirdSwarm != null) Destroy(pooledBirdSwarm);
            if (birdMaterial != null) Destroy(birdMaterial);
            if (phantomMaterial != null) Destroy(phantomMaterial);
        }

        private GUIStyle cachedHudTextStyle;
        private GUIStyle cachedOmenTextStyle;

        private void OnGUI()
        {
            float hour = CurrentHour;
            int displayHour = Mathf.FloorToInt(hour);
            int minute = Mathf.FloorToInt((hour - displayHour) * 60f);
            string period = displayHour >= 12 ? "PM" : "AM";
            int twelveHour = displayHour % 12;
            if (twelveHour == 0) twelveHour = 12;

            if (cachedHudTextStyle == null)
            {
                cachedHudTextStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color(0.88f, 0.86f, 0.76f) }
                };
            }
            GUIStyle text = cachedHudTextStyle;
            GUI.Box(new Rect(18, 18, 190, 54), GUIContent.none);
            GUI.Label(new Rect(30, 23, 170, 24),
                "DAY " + DayNumber +
                "   " + twelveHour.ToString("00") + ":" + minute.ToString("00") + " " + period, text);
            GUI.Label(new Rect(30, 47, 170, 20), IsAdvancing ? "SEA TIME: RUNNING" : "SEA TIME: HELD", text);

            GUI.Box(new Rect(Screen.width * 0.5f - 125, 18, 250, 44), GUIContent.none);
            GUIUtility.RotateAroundPivot(panicLevel * 720f, new Vector2(Screen.width * 0.5f - 94f, 34f));
            GUI.Label(new Rect(Screen.width * 0.5f - 110, 21, 28, 26), "◉", text);
            GUIUtility.RotateAroundPivot(-panicLevel * 720f, new Vector2(Screen.width * 0.5f - 94f, 34f));
            GUI.Label(new Rect(Screen.width * 0.5f - 78, 21, 192, 18),
                "PANIC  " + Mathf.RoundToInt(panicLevel * 100f) + "%", text);
            GUI.HorizontalSlider(new Rect(Screen.width * 0.5f - 110, 44, 220, 12), panicLevel, 0f, 1f);

            if (!string.IsNullOrEmpty(latestOmen) && panicLevel >= 0.72f)
            {
                if (cachedOmenTextStyle == null)
                {
                    cachedOmenTextStyle = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
                    cachedOmenTextStyle.normal.textColor = new Color(0.88f, 0.72f, 0.64f);
                }
                GUI.Label(new Rect(Screen.width * 0.5f - 240, 72, 480, 36), latestOmen, cachedOmenTextStyle);
            }
        }

        public void CaptureSaveData(SaveGameData data)
        {
            data.world.elapsedGameSeconds = worldClock.ElapsedSeconds;
            data.world.timeOfDaySeconds = timeOfDaySeconds;
            data.world.dayNumber = Mathf.FloorToInt((float)(worldClock.ElapsedSeconds / 86400.0)) + 1;
            data.world.panicLevel = panicLevel;
            data.world.seaDisturbance = seaDisturbance;
            data.world.weatherId = weatherFogPressure >= 0.65f ? "dense_fog" : weatherFogPressure > 0.1f ? "mist" : "clear";
            data.world.weatherFogPressure = weatherFogPressure;
            data.world.weatherRemainingGameSeconds = System.Math.Max(0.0, fogRemainingGameSeconds);
            data.world.weatherShiftCooldownGameSeconds = System.Math.Max(0.0, weatherShiftCooldown);
            data.world.hallucinationCooldownGameSeconds = System.Math.Max(0.0, hallucinationCooldown);
            data.world.birdEventPending = birdEventPending;
            data.world.birdEventCountdownGameSeconds = System.Math.Max(0.0, birdEventCountdown);
            data.world.latestOmen = latestOmen ?? string.Empty;
        }

        public void RestoreSaveData(SaveGameData data)
        {
            if (data == null || data.world == null) return;
            worldClock.Reset(System.Math.Max(0.0, data.world.elapsedGameSeconds));
            timeOfDaySeconds = System.Math.Max(0.0, System.Math.Min(86399.0, data.world.timeOfDaySeconds));
            panicLevel = Mathf.Clamp01(data.world.panicLevel);
            seaDisturbance = Mathf.Clamp01(data.world.seaDisturbance);
            weatherFogPressure = Mathf.Clamp01(data.world.weatherFogPressure);
            if (weatherFogPressure <= 0f)
                weatherFogPressure = data.world.weatherId == "dense_fog" ? 0.85f :
                    data.world.weatherId == "mist" ? 0.4f : 0f;
            fogRemainingGameSeconds = (float)System.Math.Max(0.0, data.world.weatherRemainingGameSeconds);
            weatherShiftCooldown = (float)System.Math.Max(0.0, data.world.weatherShiftCooldownGameSeconds);
            hallucinationCooldown = (float)System.Math.Max(0.0, data.world.hallucinationCooldownGameSeconds);
            birdEventPending = data.world.birdEventPending;
            birdEventCountdown = (float)System.Math.Max(0.0, data.world.birdEventCountdownGameSeconds);
            latestOmen = data.world.latestOmen ?? string.Empty;
        }

        private static float HorizontalSpeed(Vector3 velocity)
        {
            velocity.y = 0f;
            return velocity.magnitude;
        }
    }
}