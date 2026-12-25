using System;
using UnityEngine;

namespace WhereTheSoundingsEnd.World
{
    public enum CaughtSpecimenArchetype
    {
        Cod,
        Herring,
        Rockfish,
        Crustacean,
        Squid,
        Kelp,
        AberrantFish,
        AbyssalPredator,
        Junk
    }

    public readonly struct CaughtSpecimenProfile
    {
        public readonly CaughtSpecimenArchetype Archetype;
        public readonly Vector3 BodyScale;
        public readonly Color BodyColor;
        public readonly Color AccentColor;
        public readonly float FinScale;
        public readonly bool HasBioluminescence;
        public readonly float HoldDisplaySeconds;

        public CaughtSpecimenProfile(
            CaughtSpecimenArchetype archetype,
            Vector3 bodyScale,
            Color bodyColor,
            Color accentColor,
            float finScale,
            bool hasBioluminescence,
            float holdDisplaySeconds)
        {
            Archetype = archetype;
            BodyScale = new Vector3(
                SanitizeNonNegative(bodyScale.x, 0.25f),
                SanitizeNonNegative(bodyScale.y, 0.15f),
                SanitizeNonNegative(bodyScale.z, 0.55f));
            BodyColor = bodyColor;
            AccentColor = accentColor;
            FinScale = SanitizeNonNegative(finScale, 1f);
            HasBioluminescence = hasBioluminescence;
            HoldDisplaySeconds = SanitizeNonNegative(holdDisplaySeconds, 3.5f);
        }

        private static float SanitizeNonNegative(float value, float fallback)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return fallback;
            return value < 0f ? 0f : value;
        }
    }

    /// <summary>
    /// Pure policy mapping species identifiers to grounded North Atlantic specimen
    /// archetypes, muted painterly material palettes, and trophy-card display formatting.
    /// </summary>
    public static class CaughtFishModelPolicy
    {
        public static CaughtSpecimenArchetype ResolveArchetype(string itemIdOrName)
        {
            if (string.IsNullOrWhiteSpace(itemIdOrName))
                return CaughtSpecimenArchetype.Cod;

            string key = itemIdOrName.Trim().ToLowerInvariant();

            if (key.Contains("aberrant") || key.Contains("pale_eye") || key.Contains("pale eye") ||
                key.Contains("mutat") || key.Contains("anomal"))
                return CaughtSpecimenArchetype.AberrantFish;

            if (key.Contains("predator") || key.Contains("leviathan") || key.Contains("abyss") ||
                key.Contains("angler") || key.Contains("gulper") || key.Contains("oarfish"))
                return CaughtSpecimenArchetype.AbyssalPredator;

            if (key.Contains("squid") || key.Contains("cephalopod") || key.Contains("octopus") ||
                key.Contains("cuttle"))
                return CaughtSpecimenArchetype.Squid;

            if (key.Contains("kelp") || key.Contains("seaweed") || key.Contains("algae") ||
                key.Contains("wrack") || key.Contains("frond"))
                return CaughtSpecimenArchetype.Kelp;

            if (key.Contains("lobster") || key.Contains("crab") || key.Contains("shellfish") ||
                key.Contains("prawn") || key.Contains("shrimp") || key.Contains("scallop") ||
                key.Contains("mussel") || key.Contains("clam"))
                return CaughtSpecimenArchetype.Crustacean;

            if (key.Contains("rockfish") || key.Contains("redfish") || key.Contains("perch") ||
                key.Contains("scorpion") || key.Contains("ling") || key.Contains("bass"))
                return CaughtSpecimenArchetype.Rockfish;

            if (key.Contains("herring") || key.Contains("mackerel") || key.Contains("smelt") ||
                key.Contains("sardine") || key.Contains("sprat") || key.Contains("capelin"))
                return CaughtSpecimenArchetype.Herring;

            if (key.Contains("jnk") || key.Contains("junk") || key.Contains("debris") ||
                key.Contains("scrap") || key.Contains("tin") || key.Contains("boot") ||
                key.Contains("chain") || key.Contains("crate") || key.Contains("drum") ||
                key.Contains("tangled"))
                return CaughtSpecimenArchetype.Junk;

            if (key.Contains("cod") || key.Contains("haddock") || key.Contains("pollock") ||
                key.Contains("coalfish") || key.Contains("saithe") || key.Contains("whiting") ||
                key.Contains("halibut") || key.Contains("plaice") || key.Contains("flounder"))
                return CaughtSpecimenArchetype.Cod;

            return CaughtSpecimenArchetype.Cod;
        }

        public static CaughtSpecimenProfile GetProfile(CaughtSpecimenArchetype archetype)
        {
            switch (archetype)
            {
                case CaughtSpecimenArchetype.Cod:
                    return new CaughtSpecimenProfile(
                        CaughtSpecimenArchetype.Cod,
                        new Vector3(0.24f, 0.22f, 0.72f),
                        new Color(0.36f, 0.40f, 0.34f), // Muted olive-slate dorsal tone
                        new Color(0.70f, 0.71f, 0.65f), // Salt-pale belly/fins
                        1.0f,
                        false,
                        3.6f);

                case CaughtSpecimenArchetype.Herring:
                    return new CaughtSpecimenProfile(
                        CaughtSpecimenArchetype.Herring,
                        new Vector3(0.12f, 0.16f, 0.54f),
                        new Color(0.31f, 0.41f, 0.47f), // Cold blue-slate
                        new Color(0.72f, 0.76f, 0.78f), // Tarnished silver flank
                        0.85f,
                        false,
                        3.2f);

                case CaughtSpecimenArchetype.Rockfish:
                    return new CaughtSpecimenProfile(
                        CaughtSpecimenArchetype.Rockfish,
                        new Vector3(0.22f, 0.26f, 0.60f),
                        new Color(0.52f, 0.27f, 0.22f), // Weathered rust-terracotta
                        new Color(0.68f, 0.50f, 0.38f), // Ochre-bone spines
                        1.25f,
                        false,
                        3.6f);

                case CaughtSpecimenArchetype.Crustacean:
                    return new CaughtSpecimenProfile(
                        CaughtSpecimenArchetype.Crustacean,
                        new Vector3(0.26f, 0.14f, 0.58f),
                        new Color(0.26f, 0.22f, 0.20f), // Dark cold-water slate-brown
                        new Color(0.49f, 0.24f, 0.19f), // Muted rust claw tips
                        1.0f,
                        false,
                        3.8f);

                case CaughtSpecimenArchetype.Squid:
                    return new CaughtSpecimenProfile(
                        CaughtSpecimenArchetype.Squid,
                        new Vector3(0.16f, 0.16f, 0.58f),
                        new Color(0.46f, 0.44f, 0.46f), // Pale ash-violet
                        new Color(0.34f, 0.24f, 0.26f), // Dried-ink mottling
                        1.1f,
                        false,
                        3.9f);

                case CaughtSpecimenArchetype.Kelp:
                    return new CaughtSpecimenProfile(
                        CaughtSpecimenArchetype.Kelp,
                        new Vector3(0.22f, 0.04f, 0.78f),
                        new Color(0.20f, 0.28f, 0.19f), // Cold kelp olive
                        new Color(0.34f, 0.39f, 0.22f), // Wet frond edge
                        1.15f,
                        false,
                        3.0f);

                case CaughtSpecimenArchetype.AberrantFish:
                    return new CaughtSpecimenProfile(
                        CaughtSpecimenArchetype.AberrantFish,
                        new Vector3(0.23f, 0.24f, 0.70f),
                        new Color(0.22f, 0.28f, 0.30f), // Bruised slate-teal
                        new Color(0.62f, 0.84f, 0.86f), // Faint pale-cyan bioluminescence
                        1.35f,
                        true,
                        4.5f);

                case CaughtSpecimenArchetype.AbyssalPredator:
                    return new CaughtSpecimenProfile(
                        CaughtSpecimenArchetype.AbyssalPredator,
                        new Vector3(0.30f, 0.28f, 0.92f),
                        new Color(0.11f, 0.13f, 0.15f), // Trench charcoal
                        new Color(0.44f, 0.46f, 0.43f), // Bone-grey teeth/spines
                        1.4f,
                        false,
                        4.8f);

                case CaughtSpecimenArchetype.Junk:
                    return new CaughtSpecimenProfile(
                        CaughtSpecimenArchetype.Junk,
                        new Vector3(0.28f, 0.22f, 0.34f),
                        new Color(0.30f, 0.24f, 0.21f), // Salt-rusted scrap iron
                        new Color(0.50f, 0.30f, 0.22f), // Oxidized rust edge
                        0.8f,
                        false,
                        2.8f);

                default:
                    return GetProfile(CaughtSpecimenArchetype.Cod);
            }
        }

        public static string FormatCatchCardTitle(string displayName, bool isAberrant)
        {
            string safeName = string.IsNullOrWhiteSpace(displayName)
                ? "Unknown Specimen"
                : displayName.Trim();
            return isAberrant ? safeName + " · ABERRANT" : safeName;
        }

        public static string FormatCatchWeightLine(float weightKg, bool isLegal)
        {
            float safeWeight = (!float.IsNaN(weightKg) && !float.IsInfinity(weightKg) && weightKg > 0f)
                ? weightKg
                : 0f;
            string status = isLegal ? "LEGAL" : "ILLEGAL";
            return safeWeight.ToString("0.0") + " kg · " + status;
        }
    }
}
