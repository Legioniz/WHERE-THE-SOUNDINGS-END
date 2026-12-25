using UnityEngine;

namespace WhereTheSoundingsEnd.World
{
    public readonly struct DeepOceanHazardExposure
    {
        public readonly float Intensity;
        public readonly float HullWearPerSecond;
        public readonly float EngineWearPerSecond;
        public readonly float PanicPerSecond;
        public readonly string WarningText;

        public DeepOceanHazardExposure(
            float intensity,
            float hullWearPerSecond,
            float engineWearPerSecond,
            float panicPerSecond,
            string warningText)
        {
            Intensity = Mathf.Clamp01(intensity);
            HullWearPerSecond = Mathf.Max(0f, hullWearPerSecond);
            EngineWearPerSecond = Mathf.Max(0f, engineWearPerSecond);
            PanicPerSecond = Mathf.Max(0f, panicPerSecond);
            WarningText = warningText ?? string.Empty;
        }
    }

    /// <summary>
    /// Pure deterministic hazard rules for deep-ocean sites.
    /// Every hazard uses finite falloff, readable warning text, and retreat counterplay.
    /// </summary>
    public static class DeepOceanHazardPolicy
    {
        public static DeepOceanHazardExposure Evaluate(
            DeepOceanPhenomenonType type,
            float horizontalDistanceMeters,
            float hazardRadiusMeters)
        {
            if (float.IsNaN(horizontalDistanceMeters) || float.IsInfinity(horizontalDistanceMeters) ||
                horizontalDistanceMeters < 0f ||
                float.IsNaN(hazardRadiusMeters) || float.IsInfinity(hazardRadiusMeters) ||
                hazardRadiusMeters <= 0f ||
                horizontalDistanceMeters >= hazardRadiusMeters)
            {
                return default(DeepOceanHazardExposure);
            }

            float falloff = 1f - Mathf.Clamp01(horizontalDistanceMeters / hazardRadiusMeters);
            float scaled = falloff * falloff;

            switch (type)
            {
                case DeepOceanPhenomenonType.HydrothermalVent:
                    return new DeepOceanHazardExposure(
                        scaled, 0.70f * scaled, 1.05f * scaled, 0.010f * scaled,
                        "THERMAL PLUME — hull heat critical. Clear the vent column immediately.");
                case DeepOceanPhenomenonType.BrinePool:
                    return new DeepOceanHazardExposure(
                        scaled, 0.52f * scaled, 0.34f * scaled, 0.012f * scaled,
                        "BRINE BOUNDARY — severe corrosive perimeter. Retreat now.");
                case DeepOceanPhenomenonType.ColdSeep:
                    return new DeepOceanHazardExposure(
                        scaled, 0.28f * scaled, 0.42f * scaled, 0.006f * scaled,
                        "SEEP PLUME — heavy gas pocket degrading buoyancy.");
                case DeepOceanPhenomenonType.GasHydrate:
                    return new DeepOceanHazardExposure(
                        scaled, 0.48f * scaled, 0.60f * scaled, 0.010f * scaled,
                        "HYDRATE INSTABILITY — violent pressure shear detected.");
                case DeepOceanPhenomenonType.DerelictVessel:
                    return new DeepOceanHazardExposure(
                        scaled, 0.36f * scaled, 0.24f * scaled, 0.005f * scaled,
                        "WRECK DEBRIS — hull snag and propeller fouling danger.");
                case DeepOceanPhenomenonType.DamagedFishingGear:
                    return new DeepOceanHazardExposure(
                        scaled, 0.14f * scaled, 0.62f * scaled, 0.004f * scaled,
                        "FOULED GEAR — acute prop entanglement risk.");
                default:
                    return default(DeepOceanHazardExposure);
            }
        }
    }
}
