using UnityEngine;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Editor
{
    /// <summary>
    /// Applies GameColorSystem PBR specs (base color, metallic, smoothness, optional emission)
    /// cleanly to URP Lit or Standard materials without duplicating magic color values in builders.
    /// </summary>
    public static class GameColorMaterialApplier
    {
        public static void Apply(Material material, MaritimeMaterialRole role, string regionId = "greyhaven")
        {
            if (material == null) return;
            MaterialColorSpec spec = GameColorSystem.GetMaterialSpec(role, regionId);

            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", spec.BaseColor);
            material.color = spec.BaseColor;

            if (material.HasProperty("_Metallic"))
                material.SetFloat("_Metallic", spec.Metallic);
            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", spec.Smoothness);

            if (spec.EmissionColor.maxColorComponent > 0.01f && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", spec.EmissionColor);
            }
        }
    }
}
