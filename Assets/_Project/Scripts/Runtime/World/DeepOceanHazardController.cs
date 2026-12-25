using System;
using UnityEngine;

namespace WhereTheSoundingsEnd.World
{
    /// <summary>
    /// Evaluates physical site-hazard exposure around DeepOceanPhenomenonSite markers.
    /// Does not duplicate SoundingRigController or DeepOceanSiteInteractionController;
    /// it reads authored sites and applies bounded wear/warnings to existing owners.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DeepOceanHazardController : MonoBehaviour
    {
        [SerializeField] private VesselConditionController vesselCondition;
        [SerializeField] private SeaStateDirector seaState;
        [SerializeField, Min(5f)] private float hazardRadiusMeters = 36f;

        private DeepOceanPhenomenonSite[] sites = Array.Empty<DeepOceanPhenomenonSite>();
        private float currentIntensity;
        private string activeWarning = string.Empty;
        private GUIStyle cachedWarningStyle;

        public float CurrentIntensity => currentIntensity;
        public string ActiveWarning => activeWarning;

        public void Configure(VesselConditionController condition, SeaStateDirector director)
        {
            vesselCondition = condition;
            seaState = director;
        }

        private void Awake()
        {
            if (vesselCondition == null) vesselCondition = GetComponent<VesselConditionController>();
            if (seaState == null) seaState = FindFirstObjectByType<SeaStateDirector>();
            sites = FindObjectsByType<DeepOceanPhenomenonSite>(FindObjectsSortMode.None);
        }

        private void Update()
        {
            if (sites == null || sites.Length == 0 || Time.timeScale <= 0.0001f)
            {
                currentIntensity = 0f;
                activeWarning = string.Empty;
                return;
            }

            float strongest = 0f;
            string warning = string.Empty;
            float totalHullWear = 0f;
            float totalEngineWear = 0f;
            float totalPanic = 0f;
            Vector3 vesselPosition = transform.position;

            for (int i = 0; i < sites.Length; i++)
            {
                DeepOceanPhenomenonSite site = sites[i];
                if (site == null || !site.IsValidForRegion) continue;

                float dx = vesselPosition.x - site.transform.position.x;
                float dz = vesselPosition.z - site.transform.position.z;
                float distance = Mathf.Sqrt(dx * dx + dz * dz);
                DeepOceanHazardExposure exposure = DeepOceanHazardPolicy.Evaluate(
                    site.PhenomenonType, distance, hazardRadiusMeters);
                if (exposure.Intensity <= 0f) continue;

                totalHullWear += exposure.HullWearPerSecond;
                totalEngineWear += exposure.EngineWearPerSecond;
                totalPanic += exposure.PanicPerSecond;
                if (exposure.Intensity > strongest)
                {
                    strongest = exposure.Intensity;
                    warning = exposure.WarningText;
                }
            }

            currentIntensity = strongest;
            activeWarning = warning;

            float dt = Time.deltaTime;
            if (vesselCondition != null && (totalHullWear > 0f || totalEngineWear > 0f))
            {
                vesselCondition.ApplyWear(totalHullWear * dt, totalEngineWear * dt, activeWarning);
            }
            if (seaState != null && totalPanic > 0f)
            {
                seaState.AddPanic(totalPanic * dt);
            }
        }

        private void OnGUI()
        {
            if (currentIntensity <= 0.01f || string.IsNullOrEmpty(activeWarning)) return;
            if (cachedWarningStyle == null)
            {
                cachedWarningStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    wordWrap = true
                };
                cachedWarningStyle.normal.textColor = new Color(0.95f, 0.56f, 0.34f);
            }
            GUI.Label(new Rect(Screen.width * 0.5f - 280f, 114f, 560f, 28f), activeWarning, cachedWarningStyle);
        }
    }
}
