using UnityEngine;

namespace WhereTheSoundingsEnd.World
{
    public enum RadioChannelState
    {
        Off,
        Clear,
        Static,
        EchoReturn,
        UnexplainedVoice
    }

    /// <summary>
    /// Pure evaluation rules for the vessel VHF receiver and deep-water late second-return
    /// echo delay. Deterministic, NaN-safe, and aligned with Greyhaven's restrained North Atlantic tone.
    /// </summary>
    public static class PhantomRadioAndReturnPolicy
    {
        public const float MinSecondReturnDelaySeconds = 0.5f;
        public const float MaxSecondReturnDelaySeconds = 11.0f;
        private const float DepthForMaxReturnSeconds = 220f;

        private static readonly string[] ClearLines =
        {
            "CH 16 · Greyhaven breakwater beacon steady. Light swell from the north-west.",
            "CH 16 · Outer harbour bar clear at slack water. Visibility three miles.",
            "CH 16 · Carrier tone steady. No advisory traffic on this watch.",
            "CH 16 · Coast watch log: barometer flat, wind backing two points."
        };

        private static readonly string[] StaticLines =
        {
            "CH 16 · ...carrier breaking over swell... repeat bearing when clear...",
            "CH 16 · ...weather line unreadable past the outer shelf...",
            "CH 16 · ...heavy iron hiss on the watch channel. Squelch holding...",
            "CH 16 · ...signal thinning through salt mist... stand by..."
        };

        private static readonly string[] EchoReturnLines =
        {
            "CH 16 · Second return lagging eleven seconds behind the mark.",
            "CH 16 · ...late echo on the receiver... same cadence, deeper pitch...",
            "CH 16 · Hearing our own call-sign return after the watch went quiet.",
            "CH 16 · ...double strike off the shelf. Interval does not match the chart..."
        };

        private static readonly string[] UnexplainedVoiceLines =
        {
            "CH 16 · \"...do not hold over the slack where the wire runs light...\"",
            "CH 16 · \"...count the second knock. Never answer the third...\"",
            "CH 16 · \"...the lamps on the wall are lit for the wrong side of the tide...\"",
            "CH 16 · \"...we logged the depth twice. It came back closer the second time...\""
        };

        private static readonly string[] DrownedParishLines =
        {
            "CH 16 · ...low bell resonance beneath the carrier... no vessel listed...",
            "CH 16 · ...masonry echo returning slow across the submerged basin..."
        };

        private static readonly string[] HollowTrenchLines =
        {
            "CH 16 · ...eleven-second delay holds steady over open black water...",
            "CH 16 · ...no floor mark on the first return. Listening for the second..."
        };

        private static readonly string[] BlackrockReachLines =
        {
            "CH 16 · ...basalt scatter clipping the upper channel past Blackrock...",
            "CH 16 · ...iron shoal bearings drifting off the summer table..."
        };

        /// <summary>
        /// Evaluates the active VHF channel state from vessel power, psychological pressure,
        /// sea disturbance, nightfall, and regional dread.
        /// </summary>
        public static RadioChannelState EvaluateSignalState(
            bool radioPowered,
            float panic01,
            float seaDisturbance01,
            bool isNight,
            float regionDread01)
        {
            if (!radioPowered)
                return RadioChannelState.Off;

            float safePanic = Sanitize01(panic01);
            float safeDisturbance = Sanitize01(seaDisturbance01);
            float safeDread = Sanitize01(regionDread01);
            float nightBias = isNight ? 0.18f : 0f;

            float composite =
                safePanic * 0.34f +
                safeDisturbance * 0.24f +
                safeDread * 0.24f +
                nightBias;

            if (!IsFinite(composite) || composite < 0.15f)
                return RadioChannelState.Clear;
            if (composite < 0.42f)
                return RadioChannelState.Static;
            if (composite < 0.72f)
                return RadioChannelState.EchoReturn;

            return RadioChannelState.UnexplainedVoice;
        }

        /// <summary>
        /// Computes finite static bed intensity in [0, 1] for the given receiver state.
        /// </summary>
        public static float CalculateStaticIntensity(
            RadioChannelState state,
            float panic01,
            float seaDisturbance01)
        {
            if (state == RadioChannelState.Off)
                return 0f;

            float safePanic = Sanitize01(panic01);
            float safeDisturbance = Sanitize01(seaDisturbance01);

            float intensity;
            switch (state)
            {
                case RadioChannelState.Clear:
                    intensity = 0.05f + safePanic * 0.12f + safeDisturbance * 0.10f;
                    break;
                case RadioChannelState.Static:
                    intensity = 0.32f + safePanic * 0.22f + safeDisturbance * 0.26f;
                    break;
                case RadioChannelState.EchoReturn:
                    intensity = 0.48f + safePanic * 0.22f + safeDisturbance * 0.20f;
                    break;
                case RadioChannelState.UnexplainedVoice:
                    intensity = 0.62f + safePanic * 0.20f + safeDisturbance * 0.18f;
                    break;
                default:
                    intensity = 0f;
                    break;
            }

            return IsFinite(intensity) ? Mathf.Clamp01(intensity) : 0f;
        }

        /// <summary>
        /// Returns a restrained, canon-aligned maritime transmission line for the active
        /// radio state and region. Negative, large, or extreme seed indices wrap safely.
        /// </summary>
        public static string SelectTransmissionLine(RadioChannelState state, int seedIndex, string regionId)
        {
            if (state == RadioChannelState.Off)
                return "CH 16 · RECEIVER OFF";

            string normalizedRegion = RegionalChartPolicy.NormalizeId(regionId);
            if ((state == RadioChannelState.EchoReturn || state == RadioChannelState.UnexplainedVoice) &&
                TrySelectRegionOverride(normalizedRegion, seedIndex, out string regionLine))
            {
                return regionLine;
            }

            string[] pool = GetPool(state);
            int index = WrapIndex(seedIndex, pool.Length);
            return pool[index];
        }

        /// <summary>
        /// Computes the late second-return echo delay in seconds, scaling smoothly from
        /// shallow water toward the canon 11.0-second deep-water delay. Clamped to [0.5s, 11.0s].
        /// </summary>
        public static float CalculateSecondReturnDelaySeconds(float depthMeters)
        {
            if (!IsFinite(depthMeters) || depthMeters <= 0f)
                return MinSecondReturnDelaySeconds;

            float t = Mathf.Clamp01(depthMeters / DepthForMaxReturnSeconds);
            float delay = Mathf.Lerp(MinSecondReturnDelaySeconds, MaxSecondReturnDelaySeconds, t);
            return IsFinite(delay)
                ? Mathf.Clamp(delay, MinSecondReturnDelaySeconds, MaxSecondReturnDelaySeconds)
                : MaxSecondReturnDelaySeconds;
        }

        private static bool TrySelectRegionOverride(string normalizedRegion, int seedIndex, out string line)
        {
            line = null;
            // Every third index pulls a region-specific line while keeping the broader pool alive.
            if (WrapIndex(seedIndex, 3) != 0)
                return false;

            string[] regionalPool;
            switch (normalizedRegion)
            {
                case "the_drowned_parish":
                    regionalPool = DrownedParishLines;
                    break;
                case "the_hollow_trench":
                    regionalPool = HollowTrenchLines;
                    break;
                case "blackrock_reach":
                    regionalPool = BlackrockReachLines;
                    break;
                default:
                    return false;
            }

            line = regionalPool[WrapIndex(seedIndex, regionalPool.Length)];
            return true;
        }

        private static string[] GetPool(RadioChannelState state)
        {
            switch (state)
            {
                case RadioChannelState.Clear:
                    return ClearLines;
                case RadioChannelState.Static:
                    return StaticLines;
                case RadioChannelState.EchoReturn:
                    return EchoReturnLines;
                case RadioChannelState.UnexplainedVoice:
                    return UnexplainedVoiceLines;
                default:
                    return ClearLines;
            }
        }

        private static int WrapIndex(int value, int length)
        {
            if (length <= 0)
                return 0;

            long mod = value % (long)length;
            if (mod < 0)
                mod += length;
            return (int)mod;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static float Sanitize01(float value)
        {
            return IsFinite(value) ? Mathf.Clamp01(value) : 0f;
        }
    }
}
