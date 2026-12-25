using UnityEngine;

namespace WhereTheSoundingsEnd.World
{
    public readonly struct RegionalVisualPalette
    {
        public readonly string RegionId;
        public readonly Color WaterDeep;
        public readonly Color WaterShallow;
        public readonly Color FogDay;
        public readonly Color FogNight;
        public readonly Color PracticalLight;
        public readonly float StoneRoughness;
        public readonly float WetTimberSmoothness;
        public readonly float OxidizedMetalMetallic;
        public readonly float SilhouetteContrast;

        public RegionalVisualPalette(
            string regionId,
            Color waterDeep,
            Color waterShallow,
            Color fogDay,
            Color fogNight,
            Color practicalLight,
            float stoneRoughness,
            float wetTimberSmoothness,
            float oxidizedMetalMetallic,
            float silhouetteContrast)
        {
            RegionId = regionId ?? "greyhaven";
            WaterDeep = waterDeep;
            WaterShallow = waterShallow;
            FogDay = fogDay;
            FogNight = fogNight;
            PracticalLight = practicalLight;
            StoneRoughness = Mathf.Clamp01(stoneRoughness);
            WetTimberSmoothness = Mathf.Clamp01(wetTimberSmoothness);
            OxidizedMetalMetallic = Mathf.Clamp01(oxidizedMetalMetallic);
            SilhouetteContrast = Mathf.Clamp01(silhouetteContrast);
        }
    }

    /// <summary>
    /// Authoritative procedural palette and PBR surface-response specification across all six regions.
    /// Keeps environments cold, grounded, and readable from the elevated 2.5D camera without flat color fills.
    /// </summary>
    public static class MaritimeVisualRichnessPolicy
    {
        public static RegionalVisualPalette GetPalette(string regionId)
        {
            string key = string.IsNullOrWhiteSpace(regionId)
                ? "greyhaven"
                : regionId.Trim().ToLowerInvariant();

            switch (key)
            {
                case "the_shallows":
                    return new RegionalVisualPalette(
                        "the_shallows",
                        new Color(0.04f, 0.17f, 0.21f),
                        new Color(0.11f, 0.34f, 0.35f),
                        new Color(0.24f, 0.33f, 0.34f),
                        new Color(0.03f, 0.06f, 0.08f),
                        new Color(0.95f, 0.74f, 0.42f),
                        0.72f, 0.36f, 0.42f, 0.68f);

                case "blackrock_reach":
                    return new RegionalVisualPalette(
                        "blackrock_reach",
                        new Color(0.02f, 0.07f, 0.10f),
                        new Color(0.08f, 0.15f, 0.18f),
                        new Color(0.16f, 0.20f, 0.22f),
                        new Color(0.02f, 0.03f, 0.045f),
                        new Color(0.98f, 0.62f, 0.30f),
                        0.86f, 0.44f, 0.56f, 0.88f);

                case "the_outer_shoals":
                    return new RegionalVisualPalette(
                        "the_outer_shoals",
                        new Color(0.012f, 0.055f, 0.085f),
                        new Color(0.05f, 0.14f, 0.17f),
                        new Color(0.14f, 0.20f, 0.23f),
                        new Color(0.018f, 0.038f, 0.058f),
                        new Color(0.96f, 0.72f, 0.38f),
                        0.80f, 0.48f, 0.52f, 0.82f);

                case "the_drowned_parish":
                    return new RegionalVisualPalette(
                        "the_drowned_parish",
                        new Color(0.025f, 0.065f, 0.072f),
                        new Color(0.09f, 0.16f, 0.15f),
                        new Color(0.17f, 0.21f, 0.20f),
                        new Color(0.022f, 0.036f, 0.040f),
                        new Color(0.92f, 0.66f, 0.36f),
                        0.90f, 0.52f, 0.46f, 0.79f);

                case "the_hollow_trench":
                    return new RegionalVisualPalette(
                        "the_hollow_trench",
                        new Color(0.005f, 0.018f, 0.038f),
                        new Color(0.02f, 0.055f, 0.082f),
                        new Color(0.07f, 0.10f, 0.13f),
                        new Color(0.008f, 0.016f, 0.028f),
                        new Color(0.88f, 0.46f, 0.24f),
                        0.92f, 0.58f, 0.62f, 0.94f);

                default:
                    return new RegionalVisualPalette(
                        "greyhaven",
                        new Color(0.022f, 0.078f, 0.096f),
                        new Color(0.085f, 0.185f, 0.195f),
                        new Color(0.18f, 0.24f, 0.25f),
                        new Color(0.025f, 0.045f, 0.065f),
                        new Color(1.00f, 0.76f, 0.40f),
                        0.82f, 0.42f, 0.50f, 0.76f);
            }
        }

        public static float CalculateSurfaceVariation(float worldX, float worldZ, float seedOffset = 0f)
        {
            float n1 = Mathf.Sin(worldX * 0.19f + seedOffset) * Mathf.Cos(worldZ * 0.17f - seedOffset * 0.5f);
            float n2 = Mathf.Sin((worldX + worldZ) * 0.073f + seedOffset * 1.3f);
            return Mathf.Clamp01(0.5f + n1 * 0.30f + n2 * 0.20f);
        }
    }
}
