using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Profiling;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Streaming
{
    [Serializable]
    public sealed class StreamedAreaDefinition
    {
        [SerializeField] private string areaId = string.Empty;
        [SerializeField] private string scenePath = string.Empty;
        [SerializeField] private string contentRevision = "1";
        [SerializeField] private Vector3 center;
        [SerializeField, Min(1f)] private float preloadRadius = 80f;
        [SerializeField, Min(1f)] private float unloadRadius = 110f;
        [SerializeField, Min(0f)] private float unloadGraceSeconds = 4f;
        [SerializeField] private bool loadAtStartup;

        public string AreaId => areaId;
        public string ScenePath => scenePath;
        public string ContentRevision => contentRevision;
        public Vector3 Center => center;
        public float PreloadRadius => preloadRadius;
        public float UnloadRadius => unloadRadius;
        public float UnloadGraceSeconds => unloadGraceSeconds;
        public bool LoadAtStartup => loadAtStartup;

        public StreamedAreaDefinition(
            string stableAreaId,
            string additiveScenePath,
            string revision,
            Vector3 areaCenter,
            float preloadDistance,
            float unloadDistance,
            float unloadGrace,
            bool preloadAtStartup)
        {
            areaId = stableAreaId;
            scenePath = additiveScenePath;
            contentRevision = revision;
            center = areaCenter;
            preloadRadius = preloadDistance;
            unloadRadius = unloadDistance;
            unloadGraceSeconds = unloadGrace;
            loadAtStartup = preloadAtStartup;
        }

        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(areaId) &&
                   !string.IsNullOrWhiteSpace(scenePath) &&
                   !string.IsNullOrWhiteSpace(contentRevision) &&
                   AreaStreamingPolicy.IsValidRadii(preloadRadius, unloadRadius) &&
                   !float.IsNaN(unloadGraceSeconds) &&
                   !float.IsInfinity(unloadGraceSeconds) &&
                   unloadGraceSeconds >= 0f &&
                   IsFinite(center.x) && IsFinite(center.y) && IsFinite(center.z);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }

    /// <summary>
    /// Preloads static area scenes before the player reaches them, activates their validated
    /// roots without a loading overlay, and unloads distant areas after a grace period.
    /// Gameplay controllers, NPCs, save participants, the player, water simulation and camera
    /// stay in the persistent scene to avoid broken cross-scene references and lost state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AreaStreamingDirector : MonoBehaviour
    {
        [SerializeField] private Transform trackedPlayer;
        [SerializeField] private List<StreamedAreaDefinition> areas =
            new List<StreamedAreaDefinition>();
        [SerializeField, Range(1, 3)] private int maximumConcurrentLoads = 1;
        [SerializeField, Min(0.05f)] private float distanceCheckInterval = 0.25f;
        [Header("POV Predictive Preloading")]
        [SerializeField, Min(0f)] private float povLookAheadMeters = 35f;
        [SerializeField] private Camera trackedCamera;

        private sealed class AreaState
        {
            public StreamedAreaDefinition Definition;
            public Scene Scene;
            public StreamedAreaSceneRoot Root;
            public bool IsLoading;
            public bool IsLoaded;
            public bool IsUnloading;
            public bool PendingLoad;
            public bool Failed;
            public bool ExplicitlyRequested;
            public bool IsStandby;
            public float OutsideSince = -1f;
            public double LoadStartedAt;
            public long AllocatedMemoryBeforeLoad;
        }

        private readonly List<AreaState> states = new List<AreaState>();
        private float nextDistanceCheck;
        private int activeLoadCount;
        [SerializeField] private bool enableIdleAssetCleanup = true;
        [SerializeField, Min(1)] private int unloadsBeforeAssetCleanup = 2;
        [SerializeField, Min(5f)] private float assetCleanupQuietSeconds = 12f;
        [SerializeField, Min(30f)] private float assetCleanupCooldownSeconds = 90f;
        private int unloadedAreasSinceCleanup;
        private float lastAreaActivityAt;
        private float lastAssetCleanupAt = -90f;
        private Coroutine assetCleanupRoutine;
        [SerializeField] private AddressableAssetResidencyService addressableResidency;

        public int FailedAreaCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < states.Count; i++)
                    if (states[i].Failed) count++;
                return count;
            }
        }

        public bool IsAreaLoaded(string areaId)
        {
            if (string.IsNullOrWhiteSpace(areaId)) return false;
            for (int i = 0; i < states.Count; i++)
                if (string.Equals(states[i].Definition.AreaId, areaId, StringComparison.Ordinal))
                    return states[i].IsLoaded && !states[i].IsUnloading;
            return false;
        }

        public int StandbyAreaCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < states.Count; i++)
                    if (states[i].IsLoaded && states[i].IsStandby) count++;
                return count;
            }
        }

        public int LoadedAreaCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < states.Count; i++)
                    if (states[i].IsLoaded) count++;
                return count;
            }
        }

        public bool IsAreaInStandby(string areaId)
        {
            if (string.IsNullOrWhiteSpace(areaId)) return false;
            for (int i = 0; i < states.Count; i++)
                if (string.Equals(states[i].Definition.AreaId, areaId, StringComparison.Ordinal))
                    return states[i].IsLoaded && states[i].IsStandby;
            return false;
        }

        /// <summary>Requests an area immediately, independent of vessel distance. Keep the request until ReleaseArea.</summary>
        public bool RequestArea(string areaId)
        {
            AreaState state = FindState(areaId);
            if (state == null) return false;
            state.ExplicitlyRequested = true;
            state.Failed = false;
            state.OutsideSince = -1f;
            if (state.IsUnloading)
                state.PendingLoad = true;
            else
            {
                if (state.IsLoaded && state.IsStandby && state.Root != null)
                {
                    state.Root.gameObject.SetActive(true);
                    state.IsStandby = false;
                    RefreshWorldSystems();
                }
                RequestLoad(state);
            }
            return true;
        }

        /// <summary>Releases an explicit area request; distance policy resumes control of residency.</summary>
        public bool ReleaseArea(string areaId)
        {
            AreaState state = FindState(areaId);
            if (state == null) return false;
            state.ExplicitlyRequested = false;
            if (state.IsLoaded && trackedPlayer != null &&
                AreaStreamingPolicy.ShouldStandby(
                    HorizontalDistance(trackedPlayer.position, state.Definition.Center),
                    state.Definition.PreloadRadius))
                EnterStandby(state);
            return true;
        }

        /// <summary>Retries a scene rejected earlier in this director lifetime.</summary>
        public bool RetryFailedArea(string areaId)
        {
            AreaState state = FindState(areaId);
            if (state == null || !state.Failed) return false;
            state.Failed = false;
            if (state.ExplicitlyRequested || state.Definition.LoadAtStartup ||
                (trackedPlayer != null && AreaStreamingPolicy.ShouldPreload(
                    HorizontalDistance(trackedPlayer.position, state.Definition.Center), state.Definition.PreloadRadius)))
                RequestLoad(state);
            return true;
        }

        private AreaState FindState(string areaId)
        {
            if (string.IsNullOrWhiteSpace(areaId)) return null;
            for (int i = 0; i < states.Count; i++)
                if (string.Equals(states[i].Definition.AreaId, areaId, StringComparison.Ordinal))
                    return states[i];
            return null;
        }

        private void EnterStandby(AreaState state)
        {
            if (state == null || !state.IsLoaded || state.IsStandby || state.ExplicitlyRequested)
                return;
            if (state.Root != null) state.Root.gameObject.SetActive(false);
            state.IsStandby = true;
            RefreshWorldSystems();
        }

        public void Configure(Transform player, IList<StreamedAreaDefinition> definitions)
        {
            trackedPlayer = player;
            areas = definitions == null
                ? new List<StreamedAreaDefinition>()
                : new List<StreamedAreaDefinition>(definitions);
            RebuildStates();
        }

        private void Awake()
        {
            RebuildStates();
        }

        private void RebuildStates()
        {
            states.Clear();
            HashSet<string> seenIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < areas.Count; i++)
            {
                StreamedAreaDefinition definition = areas[i];
                if (definition == null || !definition.IsValid())
                {
                    Debug.LogError("Area streaming contains an invalid area definition at index " + i + ".", this);
                    continue;
                }

                if (!seenIds.Add(definition.AreaId))
                {
                    Debug.LogError("Area streaming contains duplicate area ID '" + definition.AreaId + "'.", this);
                    continue;
                }

                states.Add(new AreaState { Definition = definition });
            }
        }

        private void Start()
        {
            if (addressableResidency == null)
                addressableResidency = FindFirstObjectByType<AddressableAssetResidencyService>();

            if (trackedPlayer == null)
            {
                Rigidbody vessel = FindFirstObjectByType<Rigidbody>();
                if (vessel != null) trackedPlayer = vessel.transform;
            }

            if (trackedPlayer == null)
            {
                Debug.LogError("Area streaming has no tracked player/vessel Transform. No areas will be loaded.", this);
                enabled = false;
                return;
            }

            for (int i = 0; i < states.Count; i++)
            {
                if (states[i].Definition.LoadAtStartup)
                    RequestLoad(states[i]);
            }

            lastAreaActivityAt = Time.unscaledTime;
            ProcessLoadQueue();
        }

        private void Update()
        {
            if (trackedPlayer == null) return;

            if (Time.unscaledTime >= nextDistanceCheck)
            {
                nextDistanceCheck = Time.unscaledTime + Mathf.Max(0.05f, distanceCheckInterval);
                EvaluateAreas();
            }

            ProcessLoadQueue();
            TryScheduleIdleAssetCleanup();
        }

        private Vector3 GetViewForward()
        {
            if (trackedCamera == null) trackedCamera = Camera.main;
            if (trackedCamera != null)
            {
                Vector3 camForward = trackedCamera.transform.forward;
                Vector3 flat = new Vector3(camForward.x, 0f, camForward.z);
                if (flat.sqrMagnitude > 0.0001f) return flat.normalized;
            }
            return trackedPlayer != null ? trackedPlayer.forward : Vector3.forward;
        }

        private void EvaluateAreas()
        {
            Vector3 playerPosition = trackedPlayer.position;
            Vector3 viewForward = GetViewForward();

            for (int i = 0; i < states.Count; i++)
            {
                AreaState state = states[i];
                StreamedAreaDefinition definition = state.Definition;
                float distance = HorizontalDistance(playerPosition, definition.Center);
                float preloadDistance = AreaStreamingPolicy.CalculateEffectivePreloadDistance(
                    playerPosition, viewForward, definition.Center, povLookAheadMeters);

                if (AreaStreamingPolicy.ShouldPreload(preloadDistance, definition.PreloadRadius))
                {
                    state.OutsideSince = -1f;
                    if (state.IsUnloading)
                        state.PendingLoad = true;
                    else
                    {
                        RequestLoad(state);
                        if (state.IsLoaded && state.IsStandby && state.Root != null)
                        {
                            state.Root.gameObject.SetActive(true);
                            state.IsStandby = false;
                            RefreshWorldSystems();
                        }
                    }
                    continue;
                }

                if (!state.IsLoaded || state.IsLoading || state.IsUnloading)
                {
                    if (!definition.LoadAtStartup && distance > definition.PreloadRadius)
                        state.PendingLoad = false;
                    continue;
                }

                if (state.ExplicitlyRequested)
                {
                    state.OutsideSince = -1f;
                    continue;
                }

                if (AreaStreamingPolicy.ShouldStandby(distance, definition.PreloadRadius))
                    EnterStandby(state);

                if (!AreaStreamingPolicy.ShouldUnload(distance, definition.UnloadRadius))
                {
                    state.OutsideSince = -1f;
                    continue;
                }

                if (state.OutsideSince < 0f)
                {
                    state.OutsideSince = Time.unscaledTime;
                    continue;
                }

                if (Time.unscaledTime - state.OutsideSince >= definition.UnloadGraceSeconds)
                    StartCoroutine(UnloadAreaRoutine(state));
            }
        }

        private void RequestLoad(AreaState state)
        {
            if (state == null || state.IsLoaded || state.IsLoading ||
                state.IsUnloading || state.PendingLoad || state.Failed)
                return;

            state.PendingLoad = true;
        }

        private void ProcessLoadQueue()
        {
            // Do not overlap scene activation with Unity's global unused-asset sweep.
            if (assetCleanupRoutine != null) return;
            Vector3 playerPosition = trackedPlayer != null ? trackedPlayer.position : Vector3.zero;
            Vector3 viewForward = GetViewForward();
            int concurrencyLimit = Mathf.Clamp(maximumConcurrentLoads, 1, 3);
            while (activeLoadCount < concurrencyLimit)
            {
                AreaState next = null;
                float bestPriority = float.NegativeInfinity;
                for (int i = 0; i < states.Count; i++)
                {
                    if (states[i].PendingLoad && !states[i].IsLoading &&
                        !states[i].IsLoaded && !states[i].IsUnloading && !states[i].Failed)
                    {
                        float preloadDistance = trackedPlayer != null
                            ? AreaStreamingPolicy.CalculateEffectivePreloadDistance(
                                playerPosition, viewForward, states[i].Definition.Center, povLookAheadMeters)
                            : float.PositiveInfinity;
                        if (!states[i].Definition.LoadAtStartup && !states[i].ExplicitlyRequested &&
                            !AreaStreamingPolicy.ShouldPreload(preloadDistance, states[i].Definition.PreloadRadius))
                        {
                            states[i].PendingLoad = false;
                            continue;
                        }

                        float priority = states[i].ExplicitlyRequested
                            ? float.PositiveInfinity
                            : AreaStreamingPolicy.CalculateViewPriority(playerPosition, viewForward, states[i].Definition.Center);
                        if (next == null || priority > bestPriority)
                        {
                            next = states[i];
                            bestPriority = priority;
                        }
                    }
                }

                if (next == null) return;
                next.PendingLoad = false;
                next.IsLoading = true;
                activeLoadCount++;
                StartCoroutine(LoadAreaRoutine(next));
            }
        }

        private IEnumerator LoadAreaRoutine(AreaState state)
        {
            string scenePath = state.Definition.ScenePath;
            state.LoadStartedAt = Time.realtimeSinceStartupAsDouble;
            state.AllocatedMemoryBeforeLoad = Profiler.GetTotalAllocatedMemoryLong();
            if (!Application.CanStreamedLevelBeLoaded(scenePath))
            {
                FailLoad(state, "Scene '" + scenePath + "' is not included in Build Settings.");
                yield break;
            }

            AsyncOperation operation;
            try
            {
                operation = SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            }
            catch (Exception exception)
            {
                FailLoad(state, "Could not begin loading scene '" + scenePath + "': " + exception.Message);
                yield break;
            }

            if (operation == null)
            {
                FailLoad(state, "Unity returned no load operation for scene '" + scenePath + "'.");
                yield break;
            }

            yield return operation;

            Scene loadedScene = SceneManager.GetSceneByPath(scenePath);
            if (!loadedScene.IsValid() || !loadedScene.isLoaded)
            {
                FailLoad(state, "Scene '" + scenePath + "' reported completion but is not loaded.");
                yield break;
            }

            GameObject[] roots = loadedScene.GetRootGameObjects();
            StreamedAreaSceneRoot areaRoot = null;
            int rootCount = 0;
            for (int i = 0; i < roots.Length; i++)
            {
                StreamedAreaSceneRoot candidate = roots[i].GetComponent<StreamedAreaSceneRoot>();
                if (candidate == null) continue;
                areaRoot = candidate;
                rootCount++;
            }

            string validationError = string.Empty;
            if (roots.Length != 1 || rootCount != 1 || areaRoot == null ||
                !areaRoot.TryValidate(
                    state.Definition.AreaId,
                    state.Definition.ContentRevision,
                    out validationError))
            {
                if (rootCount != 1)
                    validationError = "Expected one root object with exactly one StreamedAreaSceneRoot; found " +
                                      roots.Length + " root objects and " + rootCount + " area roots.";
                Debug.LogError("Rejected streamed area '" + state.Definition.AreaId + "': " +
                               validationError, this);
                AsyncOperation cleanup = SceneManager.UnloadSceneAsync(loadedScene);
                if (cleanup != null) yield return cleanup;
                state.Failed = true;
                FinishLoad(state);
                yield break;
            }

            state.Scene = loadedScene;
            state.Root = areaRoot;
            state.Root.gameObject.SetActive(true);
            state.IsStandby = false;
            state.IsLoaded = true;
            lastAreaActivityAt = Time.unscaledTime;
            state.OutsideSince = -1f;
            RefreshWorldSystems();
            LogAreaLoadMetrics(state);

            if (trackedPlayer != null &&
                HorizontalDistance(trackedPlayer.position, state.Definition.Center) >
                state.Definition.UnloadRadius)
            {
                state.OutsideSince = Time.unscaledTime;
            }

            FinishLoad(state);
        }

        private void FailLoad(AreaState state, string reason)
        {
            Debug.LogError("Area streaming failed for '" + state.Definition.AreaId + "': " + reason, this);
            state.Failed = true;
            FinishLoad(state);
        }

        private void FinishLoad(AreaState state)
        {
            state.IsLoading = false;
            activeLoadCount = Mathf.Max(0, activeLoadCount - 1);
        }

        private IEnumerator UnloadAreaRoutine(AreaState state)
        {
            if (state == null || !state.IsLoaded || state.IsUnloading || state.ExplicitlyRequested)
                yield break;

            float currentDistance = trackedPlayer != null
                ? HorizontalDistance(trackedPlayer.position, state.Definition.Center)
                : float.PositiveInfinity;
            if (!AreaStreamingPolicy.ShouldUnload(currentDistance, state.Definition.UnloadRadius))
            {
                state.OutsideSince = -1f;
                yield break;
            }

            state.IsUnloading = true;
            lastAreaActivityAt = Time.unscaledTime;
            double unloadStartedAt = Time.realtimeSinceStartupAsDouble;
            LogAreaUnloadStartMetrics(state);
            if (state.Root != null)
                state.Root.gameObject.SetActive(false);

            RefreshWorldSystems();

            if (state.Scene.IsValid() && state.Scene.isLoaded)
            {
                if (SceneManager.GetActiveScene() == state.Scene)
                    SceneManager.SetActiveScene(gameObject.scene);

                AsyncOperation operation = SceneManager.UnloadSceneAsync(state.Scene);
                if (operation != null) yield return operation;
            }

            state.Scene = default(Scene);
            state.Root = null;
            state.IsLoaded = false;
            state.IsUnloading = false;
            state.IsStandby = false;
            state.OutsideSince = -1f;
            unloadedAreasSinceCleanup++;
            lastAreaActivityAt = Time.unscaledTime;
            LogAreaUnloadCompleteMetrics(state, Time.realtimeSinceStartupAsDouble - unloadStartedAt);
        }

        private void LogAreaLoadMetrics(AreaState state)
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            AreaAssetResidency residency = CaptureAreaAssetResidency(state.Root);
            double elapsed = Math.Max(0d, Time.realtimeSinceStartupAsDouble - state.LoadStartedAt);
            long allocated = Profiler.GetTotalAllocatedMemoryLong();
            Debug.Log(
                "[AreaStreaming] LOAD area=" + state.Definition.AreaId +
                " durationMs=" + (elapsed * 1000d).ToString("F1") +
                " sceneAssets=" + residency.AssetCount +
                " mesh=" + residency.MeshCount +
                " material=" + residency.MaterialCount +
                " texture=" + residency.TextureCount +
                " sceneAssetBytes=" + residency.Bytes +
                " allocatedDeltaBytes=" + (allocated - state.AllocatedMemoryBeforeLoad) +
                " totalAllocatedBytes=" + allocated +
                " totalReservedBytes=" + Profiler.GetTotalReservedMemoryLong() +
                " monoUsedBytes=" + Profiler.GetMonoUsedSizeLong() +
                " gcUsedBytes=" + GC.GetTotalMemory(false),
                this);
        }

        private void LogAreaUnloadStartMetrics(AreaState state)
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            AreaAssetResidency residency = CaptureAreaAssetResidency(state.Root);
            Debug.Log(
                "[AreaStreaming] UNLOAD_START area=" + state.Definition.AreaId +
                " sceneAssets=" + residency.AssetCount +
                " sceneAssetBytes=" + residency.Bytes +
                " totalAllocatedBytes=" + Profiler.GetTotalAllocatedMemoryLong() +
                " totalReservedBytes=" + Profiler.GetTotalReservedMemoryLong(),
                this);
        }

        private void LogAreaUnloadCompleteMetrics(AreaState state, double durationSeconds)
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            Debug.Log(
                "[AreaStreaming] UNLOAD_COMPLETE area=" + state.Definition.AreaId +
                " durationMs=" + (Math.Max(0d, durationSeconds) * 1000d).ToString("F1") +
                " totalAllocatedBytes=" + Profiler.GetTotalAllocatedMemoryLong() +
                " totalReservedBytes=" + Profiler.GetTotalReservedMemoryLong() +
                " monoUsedBytes=" + Profiler.GetMonoUsedSizeLong() +
                " gcUsedBytes=" + GC.GetTotalMemory(false),
                this);
        }

        private sealed class AreaAssetResidency
        {
            public int AssetCount;
            public int MeshCount;
            public int MaterialCount;
            public int TextureCount;
            public long Bytes;
        }

        private static AreaAssetResidency CaptureAreaAssetResidency(StreamedAreaSceneRoot root)
        {
            AreaAssetResidency result = new AreaAssetResidency();
            if (root == null) return result;

            HashSet<int> meshIds = new HashSet<int>();
            HashSet<int> materialIds = new HashSet<int>();
            HashSet<int> textureIds = new HashSet<int>();

            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
                AddResidentAsset(filters[i] != null ? filters[i].sharedMesh : null, meshIds, result);

            SkinnedMeshRenderer[] skinned = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < skinned.Length; i++)
                AddResidentAsset(skinned[i] != null ? skinned[i].sharedMesh : null, meshIds, result);

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                Material[] materials = renderers[i].sharedMaterials;
                for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
                {
                    Material material = materials[materialIndex];
                    if (material == null) continue;
                    AddResidentAsset(material, materialIds, result);
                    string[] textureProperties = material.GetTexturePropertyNames();
                    for (int textureIndex = 0; textureIndex < textureProperties.Length; textureIndex++)
                        AddResidentAsset(material.GetTexture(textureProperties[textureIndex]), textureIds, result);
                }
            }

            result.MeshCount = meshIds.Count;
            result.MaterialCount = materialIds.Count;
            result.TextureCount = textureIds.Count;
            result.AssetCount = result.MeshCount + result.MaterialCount + result.TextureCount;
            return result;
        }

        private static void AddResidentAsset(
            UnityEngine.Object asset, HashSet<int> seen, AreaAssetResidency residency)
        {
            if (asset == null || !seen.Add(asset.GetInstanceID())) return;
            residency.Bytes += Profiler.GetRuntimeMemorySizeLong(asset);
        }

        private void TryScheduleIdleAssetCleanup()
        {
            if (!enableIdleAssetCleanup || assetCleanupRoutine != null ||
                unloadedAreasSinceCleanup < Mathf.Max(1, unloadsBeforeAssetCleanup) ||
                Time.unscaledTime - lastAreaActivityAt < Mathf.Max(5f, assetCleanupQuietSeconds) ||
                Time.unscaledTime - lastAssetCleanupAt < Mathf.Max(30f, assetCleanupCooldownSeconds) ||
                activeLoadCount > 0 ||
                (addressableResidency != null && addressableResidency.HasPendingOperations))
                return;

            for (int i = 0; i < states.Count; i++)
                if (states[i].IsLoading || states[i].IsUnloading || states[i].PendingLoad)
                    return;

            assetCleanupRoutine = StartCoroutine(UnloadUnusedAssetsDuringIdle());
        }

        private IEnumerator UnloadUnusedAssetsDuringIdle()
        {
            // A global sweep can cause a hitch; run only after multiple area retirements and a quiet window.
            yield return null;
            if (activeLoadCount > 0 ||
                (addressableResidency != null && addressableResidency.HasPendingOperations))
            {
                assetCleanupRoutine = null;
                yield break;
            }

            double startedAt = Time.realtimeSinceStartupAsDouble;
            AsyncOperation operation = Resources.UnloadUnusedAssets();
            if (operation != null) yield return operation;
            lastAssetCleanupAt = Time.unscaledTime;
            unloadedAreasSinceCleanup = 0;
            if (Application.isEditor || Debug.isDebugBuild)
                Debug.Log("[AreaStreaming] IDLE_ASSET_CLEANUP durationMs=" +
                    (Math.Max(0d, Time.realtimeSinceStartupAsDouble - startedAt) * 1000d).ToString("F1") +
                    " totalAllocatedBytes=" + Profiler.GetTotalAllocatedMemoryLong(), this);
            assetCleanupRoutine = null;
        }

        private void RefreshWorldSystems()
        {
            SeaStateDirector seaState = FindFirstObjectByType<SeaStateDirector>();
            if (seaState != null)
                seaState.RefreshSceneTargets();
        }

        private void OnDestroy()
        {
            if (!gameObject.scene.isLoaded) return;
            for (int i = 0; i < states.Count; i++)
            {
                AreaState state = states[i];
                if (!state.IsLoaded || !state.Scene.IsValid() || !state.Scene.isLoaded)
                    continue;

                if (state.Root != null)
                    state.Root.gameObject.SetActive(false);
                if (SceneManager.GetActiveScene() == state.Scene && gameObject.scene.IsValid())
                    SceneManager.SetActiveScene(gameObject.scene);
                SceneManager.UnloadSceneAsync(state.Scene);
            }
        }

        private static float HorizontalDistance(Vector3 first, Vector3 second)
        {
            float x = first.x - second.x;
            float z = first.z - second.z;
            return Mathf.Sqrt(x * x + z * z);
        }
    }
}
