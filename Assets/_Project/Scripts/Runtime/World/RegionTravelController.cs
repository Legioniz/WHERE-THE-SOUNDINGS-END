using UnityEngine;
using UnityEngine.SceneManagement;

namespace WhereTheSoundingsEnd.World
{
    /// <summary>
    /// Enforces RegionTravelPolicy before transitioning between authored regional scenes.
    /// Does not bypass permits, hull checks, or reveal unvisited regions on the chart.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RegionTravelController : MonoBehaviour
    {
        [SerializeField] private RegionalChartController regionalChart;
        [SerializeField] private VesselConditionController vesselCondition;
        [SerializeField] private SeaStateDirector seaState;
        [SerializeField] private Rigidbody vesselBody;

        public string LastTravelMessage { get; private set; } = string.Empty;

        private void Awake()
        {
            if (regionalChart == null) regionalChart = GetComponent<RegionalChartController>();
            if (vesselCondition == null) vesselCondition = GetComponent<VesselConditionController>();
            if (seaState == null) seaState = FindFirstObjectByType<SeaStateDirector>();
            if (vesselBody == null) vesselBody = GetComponent<Rigidbody>();
        }

        public bool TryTravelTo(string destinationRegionId, string destinationSceneName)
        {
            string fromRegion = regionalChart != null ? regionalChart.CurrentRegionId : "greyhaven";
            float hull = vesselCondition != null ? vesselCondition.HullIntegrity : 100f;
            float speed = vesselBody != null
                ? new Vector2(vesselBody.linearVelocity.x, vesselBody.linearVelocity.z).magnitude
                : 0f;
            bool hasPermit = regionalChart != null && regionalChart.HasPermit(destinationRegionId);
            bool busy = seaState != null && seaState.IsGameplayActionBusy;

            RegionTravelDecision decision = RegionTravelPolicy.CanTravel(
                fromRegion, destinationRegionId, hull, speed, hasPermit, busy);
            LastTravelMessage = decision.Reason;
            if (!decision.Allowed) return false;

            if (string.IsNullOrWhiteSpace(destinationSceneName) ||
                !Application.CanStreamedLevelBeLoaded(destinationSceneName))
            {
                LastTravelMessage = "Destination scene '" + destinationSceneName + "' is not registered in Build Settings.";
                return false;
            }

            SceneManager.LoadSceneAsync(destinationSceneName, LoadSceneMode.Single);
            return true;
        }
    }
}
