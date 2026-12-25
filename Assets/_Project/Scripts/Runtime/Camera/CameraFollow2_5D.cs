using UnityEngine;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.CameraSystem
{
    /// <summary>
    /// Elevated orthographic chase camera for the 2.5D boat prototype.
    /// Anticipates the vessel's actual travel vector and reacts gently to the
    /// shared maritime surface without rotating toward threats.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CameraFollow2_5D : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private Rigidbody targetBody;
        [SerializeField] private MaritimeSurfaceBehaviour seaSurface;

        [Header("Framing")]
        [SerializeField] private Vector3 offset = new Vector3(0.0f, 48.0f, -36.0f);
        [SerializeField, Min(0.01f)] private float smoothTime = 0.28f;
        [SerializeField] private Vector3 cameraEulerAngles = new Vector3(55.0f, 0.0f, 0.0f);

        [Header("Movement anticipation")]
        [SerializeField, Min(0.0f)] private float lookAheadSeconds = 0.72f;
        [SerializeField, Min(0.0f)] private float maximumLookAheadDistance = 6.0f;
        [SerializeField, Min(0.0f)] private float lookAheadDeadzoneSpeed = 0.25f;

        [Header("Turning response")]
        [SerializeField, Min(0.0f)] private float turnBankSensitivity = 1.35f;
        [SerializeField, Range(0.0f, 6.0f)] private float maximumTurnBank = 2.5f;

        [Header("Sea response")]
        [SerializeField, Range(0.0f, 1.0f)] private float waveTiltInfluence = 0.25f;
        [SerializeField, Range(0.0f, 5.0f)] private float maximumWaveTilt = 1.5f;
        [SerializeField, Min(0.01f)] private float rotationSmoothTime = 0.34f;
        [SerializeField, Range(0.0f, 1.0f)] private float seaStateSmoothTimeScale = 0.35f;

        [Header("Dynamic framing & accessibility")]
        [SerializeField, Min(0.0f)] private float speedZoomOutAmount = 5.5f;
        [SerializeField, Min(0.05f)] private float zoomSmoothTime = 0.55f;
        [SerializeField, Range(0.0f, 1.0f)] private float shakeIntensity;
        [SerializeField] private bool reducedMotion;

        private Vector3 smoothVelocity;
        private Vector3 rotationSmoothVelocity;
        private Camera cachedCamera;
        private SeaStateDirector cachedSeaState;
        private float baseOrthoSize;
        private float zoomVelocity;

        public bool ReducedMotion { get => reducedMotion; set => reducedMotion = value; }
        public void SetShakeIntensity(float normalized) { shakeIntensity = Mathf.Clamp01(normalized); }

        public Transform Target
        {
            get => target;
            set
            {
                target = value;
                targetBody = target != null ? target.GetComponent<Rigidbody>() : null;
            }
        }

        public Vector3 Offset { get => offset; set => offset = value; }
        public Vector3 CameraEulerAngles { get => cameraEulerAngles; set => cameraEulerAngles = value; }
        public float SmoothTime { get => smoothTime; set => smoothTime = Mathf.Max(0.01f, value); }
        public MaritimeSurfaceBehaviour SeaSurface { get => seaSurface; set => seaSurface = value; }

        private void Awake()
        {
            ResolveTargetBody();
            cachedCamera = GetComponent<Camera>();
            cachedSeaState = FindFirstObjectByType<SeaStateDirector>();
            if (cachedCamera != null) baseOrthoSize = cachedCamera.orthographicSize;
        }

        private void OnValidate()
        {
            smoothTime = Mathf.Max(0.01f, smoothTime);
            rotationSmoothTime = Mathf.Max(0.01f, rotationSmoothTime);
            lookAheadSeconds = Mathf.Max(0.0f, lookAheadSeconds);
            maximumLookAheadDistance = Mathf.Max(0.0f, maximumLookAheadDistance);
            lookAheadDeadzoneSpeed = Mathf.Max(0.0f, lookAheadDeadzoneSpeed);
            turnBankSensitivity = Mathf.Max(0.0f, turnBankSensitivity);
            seaStateSmoothTimeScale = Mathf.Clamp01(seaStateSmoothTimeScale);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            ResolveTargetBody();
            if (cachedSeaState == null)
                cachedSeaState = FindFirstObjectByType<SeaStateDirector>();

            Vector3 vesselVelocity = targetBody != null
                ? targetBody.linearVelocity
                : Vector3.zero;

            Vector3 movementLead = CameraFollowMath.CalculateDampedLookAhead(
                vesselVelocity,
                lookAheadSeconds,
                maximumLookAheadDistance,
                lookAheadDeadzoneSpeed);

            Vector3 waveNormal = Vector3.up;
            bool sampledWave = seaSurface != null &&
                seaSurface.TrySampleSurface(
                    target.position,
                    out _,
                    out waveNormal,
                    out _);

            float seaDisturbance = cachedSeaState != null ? cachedSeaState.SeaDisturbance : 0.0f;
            float activeSmoothTime = CameraFollowMath.CalculateSeaStateSmoothTime(
                smoothTime, seaDisturbance, seaStateSmoothTimeScale, reducedMotion);

            // The hull already heaves through buoyancy. Do not add a second camera wave-height
            // offset; follow the physical vessel motion and use only a restrained surface tilt.
            Vector3 desiredPosition = target.position + offset + movementLead;
            if (!reducedMotion && shakeIntensity > 0.001f)
            {
                desiredPosition += CameraFollowMath.CalculateStormShakeOffset(
                    Time.unscaledTime, shakeIntensity, 0.85f);
            }
            transform.position = Vector3.SmoothDamp(
                transform.position,
                desiredPosition,
                ref smoothVelocity,
                activeSmoothTime);

            if (cachedCamera != null && cachedCamera.orthographic && baseOrthoSize > 0.1f)
            {
                float speed = new Vector2(vesselVelocity.x, vesselVelocity.z).magnitude;
                float targetOrtho = CameraFollowMath.CalculateDynamicOrthoSize(
                    baseOrthoSize, speed, 8.5f, reducedMotion ? 0f : speedZoomOutAmount);
                cachedCamera.orthographicSize = Mathf.SmoothDamp(
                    cachedCamera.orthographicSize, targetOrtho, ref zoomVelocity, zoomSmoothTime);
            }

            float turnBank = targetBody != null && !reducedMotion
                ? CameraFollowMath.CalculateTurnBank(
                    targetBody.angularVelocity.y,
                    turnBankSensitivity,
                    maximumTurnBank)
                : 0.0f;

            Vector2 waveTilt = sampledWave
                ? CameraFollowMath.CalculateRestrainedWaveTilt(
                    waveNormal, waveTiltInfluence, maximumWaveTilt, reducedMotion)
                : Vector2.zero;

            Vector3 desiredEuler = cameraEulerAngles + new Vector3(waveTilt.x, 0.0f, waveTilt.y + turnBank);
            Vector3 currentEuler = transform.eulerAngles;
            currentEuler.x = Mathf.SmoothDampAngle(
                currentEuler.x, desiredEuler.x, ref rotationSmoothVelocity.x, rotationSmoothTime);
            currentEuler.y = Mathf.SmoothDampAngle(
                currentEuler.y, desiredEuler.y, ref rotationSmoothVelocity.y, rotationSmoothTime);
            currentEuler.z = Mathf.SmoothDampAngle(
                currentEuler.z, desiredEuler.z, ref rotationSmoothVelocity.z, rotationSmoothTime);
            transform.rotation = Quaternion.Euler(currentEuler);
        }

        private void ResolveTargetBody()
        {
            if (target != null && targetBody == null)
                targetBody = target.GetComponent<Rigidbody>();
        }
    }

    /// <summary>
    /// Pure camera framing helpers kept separate so movement response can be
    /// regression-tested without constructing a scene or running a camera.
    /// </summary>
    public static class CameraFollowMath
    {
        public static Vector3 CalculateLookAhead(Vector3 velocity, float leadTime, float maximumDistance)
        {
            Vector3 horizontalVelocity = Vector3.ProjectOnPlane(velocity, Vector3.up);
            float safeLeadTime = Mathf.Max(0.0f, leadTime);
            float safeMaximumDistance = Mathf.Max(0.0f, maximumDistance);

            return Vector3.ClampMagnitude(horizontalVelocity * safeLeadTime, safeMaximumDistance);
        }

        public static float CalculateTurnBank(
            float angularVelocityY,
            float sensitivity,
            float maximumBankDegrees)
        {
            float safeSensitivity = Mathf.Max(0.0f, sensitivity);
            float safeMaximum = Mathf.Max(0.0f, maximumBankDegrees);
            return Mathf.Clamp(-angularVelocityY * safeSensitivity, -safeMaximum, safeMaximum);
        }

        public static float CalculateDynamicOrthoSize(
            float baseOrthoSize,
            float horizontalSpeed,
            float referenceMaxSpeed,
            float maximumZoomOut)
        {
            float safeBase = Mathf.Max(1.0f, baseOrthoSize);
            float safeMaxSpeed = Mathf.Max(0.1f, referenceMaxSpeed);
            float speedRatio = Mathf.Clamp01(Mathf.Max(0.0f, horizontalSpeed) / safeMaxSpeed);
            return safeBase + Mathf.Max(0.0f, maximumZoomOut) * speedRatio;
        }

        public static Vector3 CalculateStormShakeOffset(
            float timeSeconds,
            float intensity,
            float maxAmplitudeMeters)
        {
            float safeIntensity = Mathf.Clamp01(intensity);
            if (safeIntensity <= 0.0001f) return Vector3.zero;
            float amp = Mathf.Max(0.0f, maxAmplitudeMeters) * safeIntensity;
            float x = Mathf.Sin(timeSeconds * 17.3f) * amp;
            float z = Mathf.Cos(timeSeconds * 13.7f) * amp;
            return new Vector3(x, 0.0f, z);
        }

        /// <summary>
        /// Look-ahead with a small horizontal speed deadzone so wave bobbing while
        /// moored does not introduce subtle camera drift.
        /// </summary>
        public static Vector3 CalculateDampedLookAhead(
            Vector3 velocity,
            float leadTime,
            float maximumDistance,
            float deadzoneSpeed)
        {
            Vector3 horizontalVelocity = Vector3.ProjectOnPlane(velocity, Vector3.up);
            float speed = horizontalVelocity.magnitude;
            float safeDeadzone = Mathf.Max(0.0f, deadzoneSpeed);
            if (speed <= safeDeadzone) return Vector3.zero;

            float effectiveSpeed = speed - safeDeadzone;
            Vector3 scaledVelocity = horizontalVelocity * (effectiveSpeed / speed);
            return CalculateLookAhead(scaledVelocity, leadTime, maximumDistance);
        }

        /// <summary>
        /// Increases position damping slightly in rough seas and reduced-motion mode
        /// so the camera feels weighty without high-frequency horizon jitter.
        /// </summary>
        public static float CalculateSeaStateSmoothTime(
            float baseSmoothTime,
            float seaDisturbance,
            float disturbanceScale,
            bool reducedMotion)
        {
            float safeBase = Mathf.Max(0.01f, baseSmoothTime);
            float clampedDisturbance = Mathf.Clamp01(seaDisturbance);
            float safeScale = Mathf.Clamp01(disturbanceScale);
            float motionMultiplier = reducedMotion ? 1.2f : 1.0f;
            return safeBase * (1.0f + clampedDisturbance * safeScale) * motionMultiplier;
        }

        /// <summary>
        /// Converts a water surface normal into bounded pitch (x) and roll (y) degrees,
        /// returning zero when reduced motion is enabled.
        /// </summary>
        public static Vector2 CalculateRestrainedWaveTilt(
            Vector3 waveNormal,
            float influence,
            float maximumTiltDegrees,
            bool reducedMotion)
        {
            if (reducedMotion || waveNormal.y <= 0.0001f) return Vector2.zero;
            float safeInfluence = Mathf.Clamp01(influence);
            float safeMax = Mathf.Max(0.0f, maximumTiltDegrees);
            float pitch = Mathf.Atan2(-waveNormal.z, waveNormal.y) * Mathf.Rad2Deg * safeInfluence;
            float roll = Mathf.Atan2(waveNormal.x, waveNormal.y) * Mathf.Rad2Deg * safeInfluence;
            return new Vector2(
                Mathf.Clamp(pitch, -safeMax, safeMax),
                Mathf.Clamp(roll, -safeMax, safeMax));
        }
    }
}