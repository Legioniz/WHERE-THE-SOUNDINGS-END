using UnityEngine;
using UnityEngine.InputSystem;
using WhereTheSoundingsEnd.Boat;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.CameraSystem
{
    /// <summary>
    /// Connects weather, sea state, hull condition, deep-ocean hazards, and nearby creature
    /// encounters to gamepad haptics and CameraFollow2_5D screen/shake responses.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SmartHapticsAndCameraFxController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CameraFollow2_5D cameraFollow;
        [SerializeField] private SeaStateDirector seaState;
        [SerializeField] private BoatPrototypeController boatController;
        [SerializeField] private VesselConditionController vesselCondition;
        [SerializeField] private DeepOceanHazardController hazardController;
        [SerializeField] private Transform playerVessel;

        [Header("Accessibility & Tuning")]
        [SerializeField] private bool hapticsEnabled = true;
        [SerializeField, Range(0f, 1.5f)] private float hapticIntensityScale = 1.0f;
        [SerializeField] private bool reducedMotion;
        [SerializeField, Min(10f)] private float creatureThreatRangeMeters = 85f;

        private IntelligentCreatureController[] creatures = System.Array.Empty<IntelligentCreatureController>();
        private float impactPulse;
        private CameraScreenEffectState currentEffects;
        private HapticOutput currentHaptics;
        private Texture2D vignetteTexture;

        public CameraScreenEffectState CurrentEffects => currentEffects;
        public HapticOutput CurrentHaptics => currentHaptics;
        public bool HapticsEnabled { get => hapticsEnabled; set { hapticsEnabled = value; if (!value) StopRumble(); } }
        public bool ReducedMotion { get => reducedMotion; set => reducedMotion = value; }

        public void TriggerImpactPulse(float strength01)
        {
            impactPulse = Mathf.Max(impactPulse, Mathf.Clamp01(strength01));
        }

        private void Awake()
        {
            if (cameraFollow == null) cameraFollow = GetComponent<CameraFollow2_5D>();
            if (seaState == null) seaState = FindFirstObjectByType<SeaStateDirector>();
            if (boatController == null) boatController = FindFirstObjectByType<BoatPrototypeController>();
            if (vesselCondition == null) vesselCondition = FindFirstObjectByType<VesselConditionController>();
            if (hazardController == null) hazardController = FindFirstObjectByType<DeepOceanHazardController>();
            if (playerVessel == null && boatController != null) playerVessel = boatController.transform;
            creatures = FindObjectsByType<IntelligentCreatureController>(FindObjectsSortMode.None);
            vignetteTexture = BuildEdgeTintTexture(64);
        }

        private void Update()
        {
            if (Time.timeScale <= 0.0001f)
            {
                StopRumble();
                return;
            }

            if (impactPulse > 0f)
                impactPulse = Mathf.MoveTowards(impactPulse, 0f, Time.unscaledDeltaTime * 2.4f);

            float engineLoad = boatController != null ? boatController.CurrentEngineLoad : 0f;
            float seaDist = seaState != null ? seaState.SeaDisturbance : 0f;
            float panic = seaState != null ? seaState.PanicLevel : 0f;
            bool isNight = seaState != null && seaState.IsNight;
            float hullNorm = vesselCondition != null ? Mathf.Clamp01(vesselCondition.HullIntegrity / 100f) : 1f;
            float hazard = hazardController != null ? hazardController.CurrentIntensity : 0f;
            float creatureThreat = EvaluateStrongestCreatureThreat();

            currentHaptics = SmartHapticsAndCameraFxPolicy.EvaluateHaptics(
                engineLoad, seaDist, creatureThreat, hazard, impactPulse,
                hapticsEnabled, hapticIntensityScale);

            currentEffects = SmartHapticsAndCameraFxPolicy.EvaluateScreenEffects(
                seaDist * 0.6f, seaDist, panic, hullNorm, creatureThreat, isNight, reducedMotion);

            if (cameraFollow != null)
            {
                cameraFollow.ReducedMotion = reducedMotion;
                cameraFollow.SetShakeIntensity(currentEffects.StormShakeIntensity);
            }

            ApplyRumble(currentHaptics);
        }

        private float EvaluateStrongestCreatureThreat()
        {
            if (playerVessel == null || creatures == null || creatures.Length == 0) return 0f;
            float strongest = 0f;
            Vector3 vesselPos = playerVessel.position;

            for (int i = 0; i < creatures.Length; i++)
            {
                IntelligentCreatureController c = creatures[i];
                if (c == null) continue;
                float moodThreat = c.CurrentMood == CreatureMood.Frenzied ? 1.0f :
                                   c.CurrentMood == CreatureMood.Agitated ? 0.78f :
                                   c.CurrentMood == CreatureMood.Territorial ? 0.50f :
                                   c.CurrentMood == CreatureMood.Curious ? 0.25f : 0.0f;
                if (moodThreat <= 0f) continue;

                float dist = Vector3.Distance(vesselPos, c.transform.position);
                float factor = SmartHapticsAndCameraFxPolicy.CalculateCreatureThreatFactor(
                    dist, creatureThreatRangeMeters, moodThreat);
                if (factor > strongest) strongest = factor;
            }
            return strongest;
        }

        private static void ApplyRumble(HapticOutput output)
        {
            if (Gamepad.current == null) return;
            Gamepad.current.SetMotorSpeeds(output.LowFrequency, output.HighFrequency);
        }

        private static void StopRumble()
        {
            if (Gamepad.current == null) return;
            Gamepad.current.SetMotorSpeeds(0f, 0f);
        }

        private void OnGUI()
        {
            if (vignetteTexture == null || currentEffects.VignetteIntensity <= 0.12f) return;
            Color previous = GUI.color;
            GUI.color = Color.Lerp(
                new Color(0.02f, 0.05f, 0.07f, currentEffects.VignetteIntensity * 0.65f),
                new Color(0.08f, 0.02f, 0.02f, currentEffects.VignetteIntensity * 0.72f),
                currentEffects.ChromaticShift);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), vignetteTexture);
            GUI.color = previous;
        }

        private static Texture2D BuildEdgeTintTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float maxDist = center.magnitude;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float norm = Vector2.Distance(new Vector2(x, y), center) / maxDist;
                    float alpha = Mathf.SmoothStep(0.35f, 1.0f, norm);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return tex;
        }

        private void OnDisable()
        {
            StopRumble();
        }

        private void OnDestroy()
        {
            StopRumble();
            if (vignetteTexture != null) Destroy(vignetteTexture);
        }
    }
}
