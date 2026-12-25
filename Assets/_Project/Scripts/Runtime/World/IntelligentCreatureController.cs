using System.Collections.Generic;
using UnityEngine;
using WhereTheSoundingsEnd.Boat;
using WhereTheSoundingsEnd.Inventory;

namespace WhereTheSoundingsEnd.World
{
    /// <summary>
    /// Living, non-fish maritime predator driven by mood, appetite, corruption, acoustic perception,
    /// contact confidence, encounter memory, and natural hunting tactics (shadow orbiting,
    /// lead-intercept pursuit, ambush lunges, and tactical feint-and-withdraw recovery).
    /// Subscribes to AcousticEventBus rather than polling AudioSources.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class IntelligentCreatureController : MonoBehaviour
    {
        [SerializeField] private string creatureId = "entity.unnamed_stalker";
        [SerializeField] private SeaStateDirector seaState;
        [SerializeField] private Transform playerVessel;
        [SerializeField] private Rigidbody playerBody;
        [SerializeField] private SpatialCargoHold playerCargo;
        [SerializeField] private VesselConditionController playerCondition;
        [SerializeField] private RegionalChartController regionalChart;
        [SerializeField, Min(1f)] private float patrolSpeed = 3.2f;
        [SerializeField, Min(1f)] private float stalkSpeed = 6.5f;
        [SerializeField, Min(1f)] private float lungeSpeed = 8.4f;
        [SerializeField, Min(8f)] private float shadowOrbitRadiusMeters = 26f;
        [SerializeField, Min(2f)] private float strikeDistanceMeters = 10f;
        [SerializeField, Min(2f)] private float pathCellSizeMeters = 12f;
        [SerializeField, Min(0.25f)] private float pathReplanIntervalSeconds = 1.5f;
        [SerializeField] private Vector3 waterCurrentDirection = new Vector3(0.4f, 0f, 0.9f);
        [SerializeField] private Vector3 harbourOrigin;

        private BoatPrototypeController playerBoat;
        private readonly List<NavigationObstacle> navigationObstacles = new List<NavigationObstacle>();
        private List<Vector3> activePath = new List<Vector3>();
        private int activePathIndex;
        private float nextPathReplanTime;
        private PredatorSenseKind dominantSense = PredatorSenseKind.None;
        private float sensoryConfidence;

        private float appetite = 0.2f;
        private float corruption = 0.1f;
        private float suspicion;
        private float contactConfidence;
        private float pendingAcousticStimulus;
        private Vector3 lastKnownContactPosition;
        private bool hasLastKnownContact;
        private float orbitAngleRadians;
        private float strikeCooldown;
        private float withdrawRemaining;
        private int timesStruckTarget;
        private int timesHarbourEscaped;
        private bool wasRetreatingForHarbour;
        private CreatureMood currentMood = CreatureMood.Dormant;
        private PredatorTactic currentTactic = PredatorTactic.IdlePatrol;
        private CreatureDecisionKind currentDecision = CreatureDecisionKind.ConserveEnergy;
        private float currentDecisionUtility;
        private string currentDecisionReason = "No compelling cue; conserving energy.";

        public string CreatureId => creatureId;
        public CreatureMood CurrentMood => currentMood;
        public PredatorTactic CurrentTactic => currentTactic;
        public CreatureDecisionKind CurrentDecision => currentDecision;
        public float CurrentDecisionUtility => currentDecisionUtility;
        public string CurrentDecisionReason => currentDecisionReason;
        public float Appetite => appetite;
        public float Corruption => corruption;
        public float Suspicion => suspicion;
        public float ContactConfidence => contactConfidence;
        public PredatorSenseKind DominantSense => dominantSense;
        public float SensoryConfidence => sensoryConfidence;
        public int TimesStruckTarget => timesStruckTarget;
        public int TimesHarbourEscaped => timesHarbourEscaped;

        /// <summary>Returns a field-observer behavioral background check for this predator.</summary>
        public PredatorBackgroundReport GetBackgroundCheck()
        {
            string region = regionalChart != null ? regionalChart.CurrentRegionId : "unknown";
            return IntelligentCreaturePolicy.BuildBackgroundCheck(
                creatureId,
                currentMood,
                currentTactic,
                appetite,
                corruption,
                suspicion,
                timesStruckTarget,
                timesHarbourEscaped,
                region);
        }

        private void OnEnable()
        {
            AcousticEventBus.SignalEmitted += HandleAcousticSignal;
        }

        private void OnDisable()
        {
            AcousticEventBus.SignalEmitted -= HandleAcousticSignal;
        }

        private void Awake()
        {
            if (seaState == null) seaState = FindFirstObjectByType<SeaStateDirector>();
            if (playerVessel == null)
            {
                Rigidbody body = FindFirstObjectByType<Rigidbody>();
                if (body != null)
                {
                    playerVessel = body.transform;
                    playerBody = body;
                }
            }
            if (playerVessel != null)
            {
                if (playerBody == null) playerBody = playerVessel.GetComponent<Rigidbody>();
                if (playerBoat == null) playerBoat = playerVessel.GetComponent<BoatPrototypeController>();
                if (playerCargo == null) playerCargo = playerVessel.GetComponent<SpatialCargoHold>();
                if (playerCondition == null) playerCondition = playerVessel.GetComponent<VesselConditionController>();
                if (regionalChart == null) regionalChart = playerVessel.GetComponent<RegionalChartController>();
            }
            RebuildNavigationObstacles();
            lastKnownContactPosition = transform.position;
        }

        private void RebuildNavigationObstacles()
        {
            navigationObstacles.Clear();
            DeepOceanPhenomenonSite[] sites = FindObjectsByType<DeepOceanPhenomenonSite>(FindObjectsSortMode.None);
            for (int i = 0; i < sites.Length; i++)
            {
                DeepOceanPhenomenonSite site = sites[i];
                if (site == null || !site.IsValidForRegion) continue;
                if (site.PhenomenonType == DeepOceanPhenomenonType.HydrothermalVent ||
                    site.PhenomenonType == DeepOceanPhenomenonType.BrinePool ||
                    site.PhenomenonType == DeepOceanPhenomenonType.GasHydrate)
                {
                    navigationObstacles.Add(new NavigationObstacle(site.transform.position, 18f));
                }
            }
        }

        private void HandleAcousticSignal(AcousticSignal signal)
        {
            float distance = Vector3.Distance(transform.position, signal.Position);
            if (distance > signal.RadiusMeters) return;
            float falloff = 1f - Mathf.Clamp01(distance / Mathf.Max(1f, signal.RadiusMeters));
            pendingAcousticStimulus = Mathf.Clamp01(pendingAcousticStimulus + signal.Loudness * falloff);
            lastKnownContactPosition = signal.Position;
            hasLastKnownContact = true;
        }

        private void Update()
        {
            if (playerVessel == null || Time.timeScale <= 0.0001f) return;

            float dt = Time.deltaTime;
            if (strikeCooldown > 0f) strikeCooldown -= dt;
            if (withdrawRemaining > 0f) withdrawRemaining -= dt;

            float gameDelta = seaState != null ? Mathf.Max(0f, seaState.LastGameDeltaSeconds) : 0f;
            float hour = seaState != null ? seaState.CurrentHour : 12f;
            float panic = seaState != null ? seaState.PanicLevel : 0f;
            float disturbance = seaState != null ? seaState.SeaDisturbance : 0f;
            int day = seaState != null ? seaState.DayNumber : 1;
            string region = regionalChart != null ? regionalChart.CurrentRegionId : "greyhaven";

            Vector3 flatPlayer = new Vector3(playerVessel.position.x, 0f, playerVessel.position.z);
            Vector3 flatHarbour = new Vector3(harbourOrigin.x, 0f, harbourOrigin.z);
            float playerHarbourDist = Vector3.Distance(flatPlayer, flatHarbour);
            bool inSafeHarbour = playerHarbourDist < 42f;

            float harshness = WorldEscalationPolicy.CalculateHarshness(
                day, playerHarbourDist, region, panic, disturbance);

            Vector3 targetVelocity = playerBody != null ? playerBody.linearVelocity : Vector3.zero;
            float targetSpeed = new Vector2(targetVelocity.x, targetVelocity.z).magnitude;
            float distanceToTarget = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z), flatPlayer);
            float targetHullNormalized = playerCondition != null
                ? Mathf.Clamp01(playerCondition.HullIntegrity / 100f)
                : 1f;

            if (distanceToTarget <= 30f)
            {
                lastKnownContactPosition = playerVessel.position;
                hasLastKnownContact = true;
            }

            int fishCount = playerCargo != null ? playerCargo.Placements.Count : 0;
            float engineLoad = playerBoat != null ? playerBoat.CurrentEngineLoad : Mathf.Clamp01(targetSpeed / 6f);
            float fogPressure = seaState != null ? Mathf.Clamp01(seaState.PanicLevel * 0.5f) : 0f;

            SensoryContactEstimate sensory = MultiSensoryPathfindingPolicy.FuseSenses(new SensoryInput(
                transform.position,
                playerVessel.position,
                targetVelocity,
                lastKnownContactPosition,
                pendingAcousticStimulus,
                hour,
                fogPressure,
                fishCount,
                waterCurrentDirection,
                engineLoad));
            dominantSense = sensory.DominantSense;
            sensoryConfidence = sensory.Confidence;
            if (sensory.HasContact)
            {
                lastKnownContactPosition = sensory.EstimatedPosition;
                hasLastKnownContact = true;
            }

            float combinedStimulus = Mathf.Max(pendingAcousticStimulus, sensory.Confidence * 0.45f);
            IntelligentCreatureState next = IntelligentCreaturePolicy.StepPredator(
                appetite,
                corruption,
                suspicion,
                Mathf.Max(contactConfidence, sensory.Confidence),
                distanceToTarget,
                targetSpeed,
                targetHullNormalized,
                timesStruckTarget,
                timesHarbourEscaped,
                hour,
                combinedStimulus,
                fishCount,
                harshness,
                gameDelta,
                inSafeHarbour,
                withdrawRemaining > 0f);

            pendingAcousticStimulus = 0f;
            appetite = next.Appetite;
            corruption = next.Corruption;
            suspicion = next.Suspicion;
            contactConfidence = next.ContactConfidence;
            currentMood = next.Mood;

            bool isNight = hour >= 19f || hour < 5f;
            CreatureDecisionResult decision = CreatureDecisionPolicy.Decide(new CreatureDecisionContext(
                appetite,
                corruption,
                suspicion,
                contactConfidence,
                dominantSense,
                distanceToTarget,
                targetSpeed,
                targetHullNormalized,
                fishCount,
                timesStruckTarget,
                timesHarbourEscaped,
                harshness,
                isNight,
                inSafeHarbour,
                withdrawRemaining > 0f,
                currentDecision));

            currentDecision = decision.Decision;
            currentDecisionUtility = decision.UtilityScore;
            currentDecisionReason = decision.Reason;
            currentTactic = decision.RecommendedTactic;

            bool shouldRetreat = next.ShouldRetreat ||
                                 currentDecision == CreatureDecisionKind.AvoidHarbourRefuge;
            if (shouldRetreat && !wasRetreatingForHarbour)
                timesHarbourEscaped++;
            wasRetreatingForHarbour = shouldRetreat;

            IntelligentCreatureState tacticState = new IntelligentCreatureState(
                next.Mood, next.Appetite, next.Corruption, next.Suspicion,
                next.ShouldStrike, shouldRetreat, currentTactic, next.ContactConfidence);
            ExecuteTacticMovement(tacticState, targetVelocity, dt);

            bool strikeAllowed = currentDecision == CreatureDecisionKind.AmbushPrey ||
                                 currentDecision == CreatureDecisionKind.HarassAndTest ||
                                 next.ShouldStrike;
            if (strikeAllowed && withdrawRemaining <= 0f && strikeCooldown <= 0f &&
                distanceToTarget <= strikeDistanceMeters)
            {
                strikeCooldown = 8f;
                withdrawRemaining = 3.5f;
                timesStruckTarget++;
                if (playerCondition != null)
                {
                    float damage = Mathf.Lerp(10f, 32f, corruption);
                    playerCondition.ApplyWear(damage, damage * 0.35f,
                        "UNIDENTIFIED CONTACT — hull struck in the dark.");
                }
                WhereTheSoundingsEnd.CameraSystem.SmartHapticsAndCameraFxController fx =
                    FindFirstObjectByType<WhereTheSoundingsEnd.CameraSystem.SmartHapticsAndCameraFxController>();
                if (fx != null) fx.TriggerImpactPulse(Mathf.Lerp(0.65f, 1.0f, corruption));
                if (seaState != null) seaState.AddPanic(0.11f);
            }
        }

        private void ExecuteTacticMovement(IntelligentCreatureState state, Vector3 targetVelocity, float dt)
        {
            Vector3 destination;
            float speed;

            switch (state.Tactic)
            {
                case PredatorTactic.FeintAndWithdraw:
                    Vector3 away = transform.position - playerVessel.position;
                    away.y = 0f;
                    if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
                    destination = transform.position + away.normalized * 24f;
                    speed = stalkSpeed;
                    break;

                case PredatorTactic.AmbushStrike:
                    destination = playerVessel.position;
                    speed = lungeSpeed;
                    break;

                case PredatorTactic.InterceptLead:
                    destination = IntelligentCreaturePolicy.CalculateInterceptPoint(
                        transform.position, playerVessel.position, targetVelocity, stalkSpeed);
                    speed = stalkSpeed;
                    break;

                case PredatorTactic.ShadowOrbit:
                    orbitAngleRadians = Mathf.Repeat(orbitAngleRadians + dt * 0.48f, Mathf.PI * 2f);
                    destination = IntelligentCreaturePolicy.CalculateShadowOrbitPoint(
                        hasLastKnownContact ? lastKnownContactPosition : playerVessel.position,
                        shadowOrbitRadiusMeters,
                        orbitAngleRadians,
                        transform.position.y);
                    speed = patrolSpeed * 1.35f;
                    break;

                case PredatorTactic.InvestigateSound:
                    destination = hasLastKnownContact ? lastKnownContactPosition : transform.position;
                    speed = patrolSpeed;
                    break;

                default:
                    return;
            }

            destination.y = transform.position.y;
            Vector3 steeringGoal = ResolvePathWaypoint(destination, dt);
            Vector3 steerDir = MultiSensoryPathfindingPolicy.CalculateContextSteeringDirection(
                transform.position, transform.forward, steeringGoal, navigationObstacles, 14f);
            if (steerDir.sqrMagnitude > 0.001f)
            {
                transform.position += steerDir * (speed * dt);
                Quaternion desiredRotation = Quaternion.LookRotation(steerDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, Mathf.Clamp01(dt * 4.2f));
            }
        }

        private Vector3 ResolvePathWaypoint(Vector3 destination, float dt)
        {
            nextPathReplanTime -= dt;
            float goalDist = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z),
                new Vector3(destination.x, 0f, destination.z));

            if (goalDist <= pathCellSizeMeters * 1.5f)
                return destination;

            if (nextPathReplanTime <= 0f || activePath.Count == 0)
            {
                activePath = MultiSensoryPathfindingPolicy.PlanGridPath(
                    transform.position, destination, navigationObstacles, pathCellSizeMeters, 192);
                activePathIndex = 0;
                nextPathReplanTime = pathReplanIntervalSeconds;
            }

            while (activePathIndex < activePath.Count)
            {
                Vector3 wp = activePath[activePathIndex];
                float distToWp = Vector3.Distance(
                    new Vector3(transform.position.x, 0f, transform.position.z),
                    new Vector3(wp.x, 0f, wp.z));
                if (distToWp <= pathCellSizeMeters * 0.65f)
                    activePathIndex++;
                else
                    return wp;
            }

            return destination;
        }
    }
}
