using UnityEngine;
using WhereTheSoundingsEnd.Core;

namespace WhereTheSoundingsEnd.Narrative
{
    public readonly struct PlayerSettingsState
    {
        public readonly GraphicsQualityTier GraphicsTier;
        public readonly bool HapticsEnabled;
        public readonly float HapticIntensity;
        public readonly bool ReducedMotion;
        public readonly float MasterVolume;
        public readonly bool ShowSeedOverlay;
        public readonly bool ShowControlsHint;

        public PlayerSettingsState(
            GraphicsQualityTier graphicsTier,
            bool hapticsEnabled,
            float hapticIntensity,
            bool reducedMotion,
            float masterVolume,
            bool showSeedOverlay,
            bool showControlsHint)
        {
            GraphicsTier = graphicsTier;
            HapticsEnabled = hapticsEnabled;
            HapticIntensity = Clamp01Finite(hapticIntensity, 1.0f);
            ReducedMotion = reducedMotion;
            MasterVolume = Clamp01Finite(masterVolume, 0.85f);
            ShowSeedOverlay = showSeedOverlay;
            ShowControlsHint = showControlsHint;
        }

        public static PlayerSettingsState Default => new PlayerSettingsState(
            GraphicsQualityTier.High, true, 1.0f, false, 0.85f, false, true);

        private static float Clamp01Finite(float value, float fallback)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return fallback;
            return Mathf.Clamp01(value);
        }
    }

    /// <summary>
    /// Pure formatting and cycling helpers for the ready-to-play menu, settings drawer,
    /// and compact expedition HUD. Keeps UI presentation logic testable outside Unity.
    /// </summary>
    public static class PlayerSettingsAndHudPolicy
    {
        public static GraphicsQualityTier CycleGraphicsTier(GraphicsQualityTier current)
        {
            switch (current)
            {
                case GraphicsQualityTier.Low: return GraphicsQualityTier.Medium;
                case GraphicsQualityTier.Medium: return GraphicsQualityTier.High;
                case GraphicsQualityTier.High: return GraphicsQualityTier.UltraRayTraced;
                default: return GraphicsQualityTier.Low;
            }
        }

        public static string FormatGraphicsTierLabel(GraphicsQualityTier tier)
        {
            switch (tier)
            {
                case GraphicsQualityTier.Low: return "Low";
                case GraphicsQualityTier.Medium: return "Medium";
                case GraphicsQualityTier.High: return "High (SSR)";
                case GraphicsQualityTier.UltraRayTraced: return "Ultra (RT/Fallback)";
                default: return "High";
            }
        }

        public static string FormatCompactControlsLine()
        {
            return "WASD Helm  ·  E Interact  ·  F Fish  ·  H Horn  ·  V Radio  ·  P Bilge  ·  C Catalog  ·  L Quests  ·  B Bounties  ·  M Chart  ·  F1 Guide  ·  F2 Settings";
        }

        public static string FormatPacingBadge(AdaptivePacingState pacing)
        {
            return "PRESSURE: " + pacing.PressureBand.ToString().ToUpperInvariant() +
                   " (" + Mathf.RoundToInt(pacing.CombinedPressure * 100f) + "%)  ·  " + pacing.PrimaryRisk;
        }
    }
}
