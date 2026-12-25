using UnityEngine;
using WhereTheSoundingsEnd.CameraSystem;
using WhereTheSoundingsEnd.Economy;

namespace WhereTheSoundingsEnd.World
{
    /// <summary>
    /// Observes live vessel, weather, predator, and artifact state to surface restrained,
    /// non-repeating diegetic micro-cues and compute the dynamic ambient audio mix.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ImmersionAtmosphereBridge : MonoBehaviour
    {
        [SerializeField, Min(6f)] private float cueCooldownSeconds = 18f;
        [SerializeField, Min(1f)] private float cueDisplaySeconds = 4.2f;

        private SeaStateDirector seaState;
        private VesselConditionController vesselCondition;
        private VesselFuelController fuelController;
        private MaritimeEventDirector eventDirector;
        private SmartHapticsAndCameraFxController hapticsAndFx;
        private float nextCueAtTime;
        private float cueRemaining;
        private ImmersionCueKind lastCue = ImmersionCueKind.None;
        private string activeCueText = string.Empty;
        private GUIStyle cachedCueStyle;

        public DynamicAudioMixState CurrentAudioMix { get; private set; }
        public ImmersionCueKind LastCue => lastCue;
        public string ActiveMoodLabel => ImmersionCuePolicy.GetCueMoodLabel(lastCue);
        public float AudioTensionIndex => ImmersionCuePolicy.CalculateAudioTensionIndex(CurrentAudioMix);

        private void Awake()
        {
            seaState = FindFirstObjectByType<SeaStateDirector>();
            vesselCondition = FindFirstObjectByType<VesselConditionController>();
            fuelController = FindFirstObjectByType<VesselFuelController>();
            eventDirector = FindFirstObjectByType<MaritimeEventDirector>();
            hapticsAndFx = FindFirstObjectByType<SmartHapticsAndCameraFxController>();
            nextCueAtTime = Time.unscaledTime + 8f;
        }

        private void Update()
        {
            if (Time.timeScale <= 0.0001f) return;
            if (cueRemaining > 0f) cueRemaining -= Time.unscaledDeltaTime;

            float hullNorm = vesselCondition != null ? Mathf.Clamp01(vesselCondition.HullIntegrity / 100f) : 1f;
            float engineNorm = vesselCondition != null ? Mathf.Clamp01(vesselCondition.EngineCondition / 100f) : 1f;
            float fuelNorm = fuelController != null ? fuelController.FuelRatio : 1f;
            float dist = seaState != null ? seaState.SeaDisturbance : 0f;
            float panic = seaState != null ? seaState.PanicLevel : 0f;
            bool isNight = seaState != null && seaState.IsNight;
            float harshness = eventDirector != null ? eventDirector.CurrentHarshness : 0f;
            float creatureThreat = hapticsAndFx != null ? hapticsAndFx.CurrentEffects.ChromaticShift : 0f;

            CurrentAudioMix = ImmersionCuePolicy.EvaluateAudioMix(
                dist, harshness, hullNorm, panic, creatureThreat, isNight);

            if (Time.unscaledTime < nextCueAtTime) return;

            bool artifactCorrupted = seaState != null &&
                ArtifactInstabilityPolicy.Evaluate(seaState.CurrentHour, dist, panic, harshness).State ==
                ArtifactResonanceState.Corrupted;

            ImmersionCueResult cue = ImmersionCuePolicy.SelectCue(
                hullNorm, fuelNorm, engineNorm, creatureThreat, harshness, dist, artifactCorrupted, lastCue);

            if (cue.HasCue)
            {
                lastCue = cue.Kind;
                activeCueText = cue.Text;
                cueRemaining = cueDisplaySeconds;
                nextCueAtTime = Time.unscaledTime + Mathf.Max(6f, cueCooldownSeconds);
            }
            else
            {
                nextCueAtTime = Time.unscaledTime + 4f;
            }
        }

        private void OnGUI()
        {
            if (cueRemaining <= 0f || string.IsNullOrEmpty(activeCueText)) return;
            if (cachedCueStyle == null)
            {
                cachedCueStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 13,
                    fontStyle = FontStyle.Italic,
                    wordWrap = true,
                    normal = { textColor = new Color(0.80f, 0.86f, 0.85f, 0.90f) }
                };
            }
            string cueLine = string.IsNullOrEmpty(ActiveMoodLabel)
                ? activeCueText
                : "[" + ActiveMoodLabel.ToUpperInvariant() + "]  " + activeCueText;
            GUI.Label(new Rect(Screen.width * 0.5f - 290f, Screen.height - 126f, 580f, 26f), cueLine, cachedCueStyle);
        }
    }
}
