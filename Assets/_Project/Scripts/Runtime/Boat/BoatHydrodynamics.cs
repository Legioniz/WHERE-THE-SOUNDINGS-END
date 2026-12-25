using UnityEngine;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Boat
{
    /// <summary>
    /// Four-point spring buoyancy driven by the same analytic water surface as the visual waves.
    /// Each point applies force at its hull position, allowing heave, pitch and roll to emerge
    /// from Rigidbody physics without a full fluid solver.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class BoatHydrodynamics : MonoBehaviour
    {
        [SerializeField] private MaritimeSurfaceBehaviour waterSurface;
        [SerializeField] private Vector3[] buoyancyOffsets =
        {
            new Vector3(-0.72f, -0.22f, -1.72f),
            new Vector3(0.72f, -0.22f, -1.72f),
            new Vector3(-0.72f, -0.22f, 1.72f),
            new Vector3(0.72f, -0.22f, 1.72f)
        };
        [SerializeField, Min(0.05f)] private float targetDraft = 0.18f;
        [SerializeField, Min(0f)] private float maximumSubmersion = 0.65f;
        [SerializeField, Min(0.1f)] private float buoyancySafetyMultiplier = 1.65f;
        [SerializeField, Min(0f)] private float rollDamping = 2.1f;
        [SerializeField, Min(0f)] private float pitchDamping = 1.8f;

        private Rigidbody body;
        private float springStrength;
        private float springDamping;
        private float maximumPointForce;

        public MaritimeSurfaceBehaviour WaterSurface => waterSurface;

        public void Configure(MaritimeSurfaceBehaviour surface)
        {
            waterSurface = surface;
            RecalculateSpringSettings();
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            RecalculateSpringSettings();
        }

        private void Start()
        {
            if (waterSurface == null)
                waterSurface = FindFirstObjectByType<MaritimeSurfaceBehaviour>();
            if (waterSurface == null)
                Debug.LogError("BoatHydrodynamics requires a MaritimeSurfaceBehaviour in the active scene.", this);
            RecalculateSpringSettings();
        }

        private void OnValidate()
        {
            if (buoyancyOffsets == null || buoyancyOffsets.Length == 0)
            {
                buoyancyOffsets = new[]
                {
                    new Vector3(-0.72f, -0.22f, -1.72f),
                    new Vector3(0.72f, -0.22f, -1.72f),
                    new Vector3(-0.72f, -0.22f, 1.72f),
                    new Vector3(0.72f, -0.22f, 1.72f)
                };
            }
            targetDraft = Mathf.Max(0.05f, BoatHydrodynamicsMath.IsFinite(targetDraft) ? targetDraft : 0.18f);
            maximumSubmersion = Mathf.Max(targetDraft, BoatHydrodynamicsMath.IsFinite(maximumSubmersion) ? maximumSubmersion : 0.65f);
            buoyancySafetyMultiplier = Mathf.Max(0.1f, BoatHydrodynamicsMath.IsFinite(buoyancySafetyMultiplier) ? buoyancySafetyMultiplier : 1.65f);
            rollDamping = Mathf.Max(0f, BoatHydrodynamicsMath.IsFinite(rollDamping) ? rollDamping : 2.1f);
            pitchDamping = Mathf.Max(0f, BoatHydrodynamicsMath.IsFinite(pitchDamping) ? pitchDamping : 1.8f);
            RecalculateSpringSettings();
        }

        private void FixedUpdate()
        {
            if (body == null || waterSurface == null || buoyancyOffsets == null || buoyancyOffsets.Length == 0)
                return;

            for (int index = 0; index < buoyancyOffsets.Length; index++)
            {
                Vector3 point = transform.TransformPoint(buoyancyOffsets[index]);
                if (!waterSurface.TrySampleSurface(point, out Vector3 surfacePoint,
                    out Vector3 surfaceNormal, out Vector3 surfaceVelocity))
                    continue;
                if (!BoatHydrodynamicsMath.IsFinite(surfacePoint) ||
                    !BoatHydrodynamicsMath.IsFinite(surfaceNormal) ||
                    !BoatHydrodynamicsMath.IsFinite(surfaceVelocity) ||
                    surfaceNormal.sqrMagnitude <= 0.0001f)
                    continue;

                Vector3 unitNormal = surfaceNormal.normalized;
                float depth = Vector3.Dot(surfacePoint - point, unitNormal);
                depth = BoatHydrodynamicsMath.ClampSubmersionDepth(depth, maximumSubmersion);
                if (depth <= 0f) continue;

                Vector3 pointVelocity = body.GetPointVelocity(point);
                if (!BoatHydrodynamicsMath.IsFinite(pointVelocity)) continue;
                float relativeNormalVelocity = Vector3.Dot(pointVelocity - surfaceVelocity, unitNormal);
                float force = BoatHydrodynamicsMath.CalculateBuoyancyForce(
                    depth, relativeNormalVelocity, springStrength, springDamping, maximumPointForce);
                if (force > 0f && BoatHydrodynamicsMath.IsFinite(force))
                    body.AddForceAtPosition(unitNormal * force, point, ForceMode.Force);
            }

            // The hull can respond to waves, but the workboat should not tumble from small chop.
            // Unity +Z is forward (roll axis) and +X is right (pitch axis).
            Vector3 localAngularVelocity = transform.InverseTransformDirection(body.angularVelocity);
            if (!BoatHydrodynamicsMath.IsFinite(localAngularVelocity))
                return;
            Vector3 stabilizingTorque =
                -transform.right * (localAngularVelocity.x * pitchDamping) -
                transform.forward * (localAngularVelocity.z * rollDamping);
            if (BoatHydrodynamicsMath.IsFinite(stabilizingTorque))
                body.AddTorque(stabilizingTorque, ForceMode.Acceleration);
        }

        private void RecalculateSpringSettings()
        {
            if (body == null || buoyancyOffsets == null || buoyancyOffsets.Length == 0)
            {
                springStrength = 0f;
                springDamping = 0f;
                maximumPointForce = 0f;
                return;
            }

            float safeMass = BoatHydrodynamicsMath.IsFinite(body.mass) && body.mass > 0f ? body.mass : 0f;
            float gravityMag = Physics.gravity.magnitude;
            float safeGravity = BoatHydrodynamicsMath.IsFinite(gravityMag) && gravityMag > 0f ? gravityMag : 0f;
            float safeDraft = BoatHydrodynamicsMath.IsFinite(targetDraft) ? Mathf.Max(0.05f, targetDraft) : 0.18f;
            float safeMultiplier = BoatHydrodynamicsMath.IsFinite(buoyancySafetyMultiplier)
                ? Mathf.Max(0.1f, buoyancySafetyMultiplier)
                : 1.65f;

            if (safeMass <= 0f || safeGravity <= 0f)
            {
                springStrength = 0f;
                springDamping = 0f;
                maximumPointForce = 0f;
                return;
            }

            int pointCount = buoyancyOffsets.Length;
            float pointMass = safeMass / pointCount;
            float computedStrength = (safeMass * safeGravity) / (pointCount * safeDraft);
            float computedDamping = 2f * Mathf.Sqrt(Mathf.Max(0f, computedStrength * pointMass));
            float computedMaxForce = (safeMass * safeGravity * safeMultiplier) / pointCount;

            springStrength = BoatHydrodynamicsMath.IsFinite(computedStrength) ? computedStrength : 0f;
            springDamping = BoatHydrodynamicsMath.IsFinite(computedDamping) ? computedDamping : 0f;
            maximumPointForce = BoatHydrodynamicsMath.IsFinite(computedMaxForce) ? computedMaxForce : 0f;
        }
    }

    public static class BoatHydrodynamicsMath
    {
        public static float ClampSubmersionDepth(float depth, float maximumSubmersion)
        {
            if (!IsFinite(depth) || !IsFinite(maximumSubmersion))
                return 0f;

            return Mathf.Clamp(depth, 0f, Mathf.Max(0f, maximumSubmersion));
        }

        public static float CalculateBuoyancyForce(
            float depth, float relativeNormalVelocity,
            float springStrength, float springDamping, float maximumPointForce)
        {
            if (!IsFinite(depth) ||
                !IsFinite(relativeNormalVelocity) ||
                !IsFinite(springStrength) || springStrength < 0f ||
                !IsFinite(springDamping) || springDamping < 0f ||
                !IsFinite(maximumPointForce) || maximumPointForce < 0f)
                return 0f;
            if (depth <= 0f || maximumPointForce <= 0f) return 0f;

            float rawForce = depth * springStrength - relativeNormalVelocity * springDamping;
            if (!IsFinite(rawForce)) return 0f;
            return Mathf.Clamp(rawForce, 0f, maximumPointForce);
        }

        public static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        public static bool IsFinite(Vector3 value)
        {
            return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
        }
    }
}