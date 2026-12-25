using System;
using UnityEngine;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Editor
{
    /// <summary>
    /// Deterministic, static, collider-free micro-detail layer that adds height variation,
    /// silhouette depth, wrack lines, mooring hardware, and practical lantern accents
    /// so generated coastal environments never read as flat blockout boxes.
    /// </summary>
    public static class MaritimeVisualDetailBuilder
    {
        public static Transform BuildCoastalAccentCluster(
            Transform parent,
            string clusterName,
            Vector3 localOrigin,
            string regionId,
            Material timber,
            Material stone,
            Material rust,
            Material canvas,
            Material glassGlow)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            RegionalVisualPalette palette = MaritimeVisualRichnessPolicy.GetPalette(regionId);

            GameObject rootObj = new GameObject(string.IsNullOrWhiteSpace(clusterName) ? "Coastal_Visual_Detail" : clusterName);
            Transform root = rootObj.transform;
            root.SetParent(parent, false);
            root.localPosition = localOrigin;

            // Layered rock shelf base (3 asymmetric heights to break flatness)
            Part(PrimitiveType.Cube, root, "Rock_Base_Main",
                new Vector3(0f, -0.05f, 0f), new Vector3(3.6f, 0.45f, 2.4f), Quaternion.Euler(0f, 14f, 0f), stone);
            Part(PrimitiveType.Cube, root, "Rock_Step_East",
                new Vector3(1.55f, 0.14f, 0.65f), new Vector3(1.9f, 0.62f, 1.5f), Quaternion.Euler(0f, -22f, 4f), stone);
            Part(PrimitiveType.Cube, root, "Rock_Edge_West",
                new Vector3(-1.45f, -0.18f, -0.55f), new Vector3(1.6f, 0.28f, 1.3f), Quaternion.Euler(0f, 36f, -3f), stone);

            // Weathered timber piling pair + cross-brace
            float lean = (palette.SilhouetteContrast - 0.5f) * 8f;
            Part(PrimitiveType.Cylinder, root, "Piling_Tall",
                new Vector3(-0.75f, 0.95f, 0.25f), new Vector3(0.24f, 1.05f, 0.24f), Quaternion.Euler(lean * 0.4f, 0f, lean), timber);
            Part(PrimitiveType.Cylinder, root, "Piling_Short",
                new Vector3(0.65f, 0.68f, -0.35f), new Vector3(0.22f, 0.78f, 0.22f), Quaternion.Euler(-lean * 0.5f, 12f, -lean * 0.6f), timber);
            Part(PrimitiveType.Cube, root, "Piling_CrossBrace",
                new Vector3(-0.05f, 0.92f, -0.05f), new Vector3(1.75f, 0.14f, 0.18f), Quaternion.Euler(0f, -24f, 11f), timber);

            // Mooring hardware & salt-faded canvas tarp drape
            Part(PrimitiveType.Cylinder, root, "Iron_Mooring_Ring",
                new Vector3(-0.75f, 1.55f, 0.25f), new Vector3(0.32f, 0.06f, 0.32f), Quaternion.Euler(0f, 0f, 90f), rust);
            Part(PrimitiveType.Cube, root, "Weathered_Canvas_Tarp",
                new Vector3(0.35f, 0.28f, 0.65f), new Vector3(1.35f, 0.18f, 0.95f), Quaternion.Euler(6f, 28f, -5f), canvas);

            // Shoreline foam / wrack edge strip
            Part(PrimitiveType.Cube, root, "Shoreline_Wrack_Edge",
                new Vector3(0.1f, -0.24f, -1.35f), new Vector3(3.9f, 0.06f, 0.42f), Quaternion.Euler(0f, 7f, 0f), canvas);

            // Practical glass lantern cap (render-only accent, no dynamic Light overhead)
            Part(PrimitiveType.Cube, root, "Lantern_Cap",
                new Vector3(-0.75f, 2.08f, 0.25f), new Vector3(0.28f, 0.08f, 0.28f), Quaternion.identity, rust);
            Part(PrimitiveType.Sphere, root, "Lantern_Glass_Core",
                new Vector3(-0.75f, 1.94f, 0.25f), new Vector3(0.18f, 0.22f, 0.18f), Quaternion.identity, glassGlow);

            return root;
        }

        private static void Part(
            PrimitiveType primitive,
            Transform parent,
            string name,
            Vector3 localPos,
            Vector3 localScale,
            Quaternion localRot,
            Material material)
        {
            GameObject go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;

            Collider collider = go.GetComponent<Collider>();
            if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
        }
    }
}
