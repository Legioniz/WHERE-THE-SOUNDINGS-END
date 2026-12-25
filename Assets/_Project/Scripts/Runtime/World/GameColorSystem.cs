using UnityEngine;

namespace WhereTheSoundingsEnd.World
{
    public enum MaritimeMaterialRole
    {
        TimberWeathered,
        TimberWet,
        BasaltDry,
        BasaltWet,
        OxidizedIron,
        SaltCanvas,
        TarredRope,
        CloudedGlass,
        ChippedCeramic,
        WarmPaper,
        BeaconAmber,
        HazardSignalRed
    }

    public readonly struct MaterialColorSpec
    {
        public readonly Color BaseColor;
        public readonly float Metallic;
        public readonly float Smoothness;
        public readonly Color EmissionColor;

        public MaterialColorSpec(Color baseColor, float metallic, float smoothness, Color emissionColor = default(Color))
        {
            BaseColor = baseColor;
            Metallic = Mathf.Clamp01(metallic);
            Smoothness = Mathf.Clamp01(smoothness);
            EmissionColor = emissionColor;
        }
    }

    public readonly struct AmbientColorGrade
    {
        public readonly Color FogColor;
        public readonly Color DirectionalLightColor;
        public readonly Color AmbientLightColor;
        public readonly float ExposureMultiplier;

        public AmbientColorGrade(
            Color fogColor,
            Color directionalLightColor,
            Color ambientLightColor,
            float exposureMultiplier)
        {
            FogColor = fogColor;
            DirectionalLightColor = directionalLightColor;
            AmbientLightColor = ambientLightColor;
            ExposureMultiplier = Mathf.Clamp(exposureMultiplier, 0.35f, 1.35f);
        }
    }

    /// <summary>
    /// Single source of truth for the entire game's color language:
    /// cold desaturated maritime base, warm amber practical accents, reserved signal red,
    /// high-contrast UI semantic tokens, and time/weather/panic ambient grading.
    /// </summary>
    public static class GameColorSystem
    {
        // UI / HUD Semantic Tokens (high readability against dark maritime scenes)
        public static readonly Color UiPanelBackground = new Color(0.035f, 0.068f, 0.086f, 0.84f);
        public static readonly Color UiPanelBorder = new Color(0.44f, 0.56f, 0.58f, 0.62f);
        public static readonly Color UiTextPrimary = new Color(0.89f, 0.87f, 0.78f, 1.0f);
        public static readonly Color UiTextMuted = new Color(0.62f, 0.72f, 0.72f, 1.0f);
        public static readonly Color UiPositive = new Color(0.48f, 0.78f, 0.62f, 1.0f);
        public static readonly Color UiNeutral = new Color(0.76f, 0.82f, 0.84f, 1.0f);
        public static readonly Color UiWarning = new Color(0.95f, 0.66f, 0.34f, 1.0f);
        public static readonly Color UiCritical = new Color(0.92f, 0.34f, 0.26f, 1.0f);
        public static readonly Color UiSonarReturn = new Color(0.48f, 0.84f, 0.86f, 1.0f);
        public static readonly Color UiArtifactAccent = new Color(0.90f, 0.78f, 0.52f, 1.0f);

        public static RegionalVisualPalette GetRegionPalette(string regionId)
        {
            return MaritimeVisualRichnessPolicy.GetPalette(regionId);
        }

        public static MaterialColorSpec GetMaterialSpec(MaritimeMaterialRole role, string regionId = "greyhaven")
        {
            RegionalVisualPalette region = MaritimeVisualRichnessPolicy.GetPalette(regionId);
            switch (role)
            {
                case MaritimeMaterialRole.TimberWeathered:
                    return new MaterialColorSpec(new Color(0.28f, 0.22f, 0.17f), 0.02f, 0.18f);
                case MaritimeMaterialRole.TimberWet:
                    return new MaterialColorSpec(new Color(0.18f, 0.14f, 0.11f), 0.04f, region.WetTimberSmoothness);
                case MaritimeMaterialRole.BasaltDry:
                    return new MaterialColorSpec(new Color(0.17f, 0.19f, 0.20f), 0.05f, 1f - region.StoneRoughness);
                case MaritimeMaterialRole.BasaltWet:
                    return new MaterialColorSpec(new Color(0.09f, 0.11f, 0.12f), 0.08f, Mathf.Clamp01((1f - region.StoneRoughness) + 0.30f));
                case MaritimeMaterialRole.OxidizedIron:
                    return new MaterialColorSpec(new Color(0.32f, 0.18f, 0.13f), region.OxidizedMetalMetallic, 0.28f);
                case MaritimeMaterialRole.SaltCanvas:
                    return new MaterialColorSpec(new Color(0.56f, 0.55f, 0.50f), 0.0f, 0.12f);
                case MaritimeMaterialRole.TarredRope:
                    return new MaterialColorSpec(new Color(0.16f, 0.12f, 0.09f), 0.0f, 0.10f);
                case MaritimeMaterialRole.CloudedGlass:
                    return new MaterialColorSpec(new Color(0.42f, 0.54f, 0.56f, 0.72f), 0.10f, 0.72f);
                case MaritimeMaterialRole.ChippedCeramic:
                    return new MaterialColorSpec(new Color(0.62f, 0.59f, 0.54f), 0.0f, 0.34f);
                case MaritimeMaterialRole.WarmPaper:
                    return new MaterialColorSpec(new Color(0.76f, 0.71f, 0.58f), 0.0f, 0.08f);
                case MaritimeMaterialRole.BeaconAmber:
                    return new MaterialColorSpec(
                        region.PracticalLight, 0.0f, 0.65f, region.PracticalLight * 1.15f);
                case MaritimeMaterialRole.HazardSignalRed:
                    return new MaterialColorSpec(new Color(0.68f, 0.20f, 0.16f), 0.12f, 0.32f);
                default:
                    return new MaterialColorSpec(new Color(0.4f, 0.4f, 0.4f), 0.0f, 0.25f);
            }
        }

        public static AmbientColorGrade EvaluateAmbientGrade(
            string regionId,
            float hourOfDay,
            float fogPressure,
            float panicLevel,
            float harshness)
        {
            RegionalVisualPalette palette = MaritimeVisualRichnessPolicy.GetPalette(regionId);
            float safeHour = !float.IsNaN(hourOfDay) && !float.IsInfinity(hourOfDay)
                ? Mathf.Repeat(hourOfDay, 24f) : 12f;

            // Smooth day-to-night factor (0 = midday, 1 = deep night)
            float nightFactor = (safeHour >= 19f || safeHour < 5f)
                ? 1.0f
                : (safeHour >= 17f)
                    ? (safeHour - 17f) / 2f
                    : (safeHour < 7f)
                        ? 1f - (safeHour - 5f) / 2f
                        : 0f;

            float fog = Sanitize01(fogPressure);
            float panic = Sanitize01(panicLevel);
            float h = Sanitize01(harshness);

            Color panicTint = new Color(0.06f, 0.025f, 0.025f);
            Color fogColor = Color.Lerp(palette.FogDay, palette.FogNight, Mathf.Clamp01(nightFactor + fog * 0.25f + h * 0.18f));
            fogColor = Color.Lerp(fogColor, panicTint, panic * 0.35f);

            Color dayLight = new Color(0.76f, 0.82f, 0.84f);
            Color nightLight = new Color(0.28f, 0.38f, 0.50f);
            Color directional = Color.Lerp(dayLight, nightLight, nightFactor);
            directional = Color.Lerp(directional, new Color(0.55f, 0.60f, 0.62f), fog * 0.45f);

            Color ambient = Color.Lerp(
                new Color(0.20f, 0.25f, 0.27f),
                new Color(0.035f, 0.055f, 0.075f),
                nightFactor);

            float exposure = Mathf.Lerp(1.05f, 0.62f, Mathf.Clamp01(nightFactor * 0.65f + fog * 0.20f + h * 0.20f));
            return new AmbientColorGrade(fogColor, directional, ambient, exposure);
        }

        private static float Sanitize01(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) ? Mathf.Clamp01(value) : 0f;
        }
    }
}
