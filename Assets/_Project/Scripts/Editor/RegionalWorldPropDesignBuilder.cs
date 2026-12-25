using System;
using UnityEngine;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Editor
{
    /// <summary>
    /// Deterministic, static, collider-free visual assembly builder for coastal structures,
    /// stepped island landforms, and distinctive artifact/item prop silhouettes.
    /// Produces render-only geometry with zero colliders, rigidbodies, scripts, or dynamic lights.
    /// </summary>
    public static class RegionalWorldPropDesignBuilder
    {
        public static Transform BuildLighthouseStructure(
            Transform parent,
            string name,
            Vector3 localPosition,
            Material stone,
            Material plaster,
            Material rust,
            Material glassGlow)
        {
            Transform root = CreateRoot(parent, name ?? "Lighthouse_Structure", localPosition);
            // Stepped basalt plinth
            Part(PrimitiveType.Cylinder, root, "Plinth_Base", new Vector3(0f, 0.45f, 0f), new Vector3(5.6f, 0.45f, 5.6f), Quaternion.identity, stone);
            Part(PrimitiveType.Cylinder, root, "Plinth_Upper", new Vector3(0f, 1.05f, 0f), new Vector3(4.6f, 0.35f, 4.6f), Quaternion.identity, stone);
            // Tapered tower shaft (2 stacked drums)
            Part(PrimitiveType.Cylinder, root, "Shaft_Lower", new Vector3(0f, 4.2f, 0f), new Vector3(3.3f, 2.9f, 3.3f), Quaternion.identity, plaster);
            Part(PrimitiveType.Cylinder, root, "Shaft_Upper", new Vector3(0f, 8.2f, 0f), new Vector3(2.6f, 2.1f, 2.6f), Quaternion.identity, plaster);
            // Gallery deck + iron rail band
            Part(PrimitiveType.Cylinder, root, "Gallery_Deck", new Vector3(0f, 10.4f, 0f), new Vector3(3.5f, 0.18f, 3.5f), Quaternion.identity, rust);
            Part(PrimitiveType.Cylinder, root, "Gallery_Rail", new Vector3(0f, 10.95f, 0f), new Vector3(3.45f, 0.08f, 3.45f), Quaternion.identity, rust);
            // Lantern room + dome cap
            Part(PrimitiveType.Cylinder, root, "Lantern_Glass", new Vector3(0f, 11.45f, 0f), new Vector3(1.85f, 0.85f, 1.85f), Quaternion.identity, glassGlow);
            Part(PrimitiveType.Sphere, root, "Lantern_Dome", new Vector3(0f, 12.35f, 0f), new Vector3(2.2f, 1.15f, 2.2f), Quaternion.identity, rust);
            return root;
        }

        public static Transform BuildTimberBoathouse(
            Transform parent,
            string name,
            Vector3 localPosition,
            Material timber,
            Material stone,
            Material rust,
            Material canvas)
        {
            Transform root = CreateRoot(parent, name ?? "Timber_Boathouse", localPosition);
            Part(PrimitiveType.Cube, root, "Foundation_Slab", new Vector3(0f, 0.25f, 0f), new Vector3(6.8f, 0.5f, 4.8f), Quaternion.identity, stone);
            Part(PrimitiveType.Cube, root, "Walls_Main", new Vector3(0f, 1.9f, 0f), new Vector3(6.2f, 2.8f, 4.2f), Quaternion.identity, timber);
            // Pitched gable roof slabs
            Part(PrimitiveType.Cube, root, "Roof_Slope_North", new Vector3(0f, 3.75f, 1.15f), new Vector3(6.8f, 0.22f, 2.9f), Quaternion.Euler(26f, 0f, 0f), rust);
            Part(PrimitiveType.Cube, root, "Roof_Slope_South", new Vector3(0f, 3.75f, -1.15f), new Vector3(6.8f, 0.22f, 2.9f), Quaternion.Euler(-26f, 0f, 0f), rust);
            // Double door recess trim & awning
            Part(PrimitiveType.Cube, root, "Door_Frame", new Vector3(0f, 1.45f, -2.14f), new Vector3(2.2f, 1.9f, 0.14f), Quaternion.identity, rust);
            Part(PrimitiveType.Cube, root, "Work_Awning", new Vector3(0f, 2.55f, -2.85f), new Vector3(3.4f, 0.12f, 1.35f), Quaternion.Euler(14f, 0f, 0f), canvas);
            return root;
        }

        public static Transform BuildQuayDavitCrane(
            Transform parent,
            string name,
            Vector3 localPosition,
            Material timber,
            Material rust)
        {
            Transform root = CreateRoot(parent, name ?? "Quay_Davit_Crane", localPosition);
            Part(PrimitiveType.Cylinder, root, "Base_Plate", new Vector3(0f, 0.18f, 0f), new Vector3(1.4f, 0.18f, 1.4f), Quaternion.identity, rust);
            Part(PrimitiveType.Cylinder, root, "Vertical_Mast", new Vector3(0f, 2.3f, 0f), new Vector3(0.32f, 2.1f, 0.32f), Quaternion.identity, rust);
            Part(PrimitiveType.Cube, root, "Jib_Boom", new Vector3(1.65f, 4.15f, 0f), new Vector3(3.6f, 0.24f, 0.24f), Quaternion.Euler(0f, 0f, 16f), timber);
            Part(PrimitiveType.Cube, root, "Brace_Strut", new Vector3(0.95f, 2.95f, 0f), new Vector3(2.4f, 0.16f, 0.16f), Quaternion.Euler(0f, 0f, 48f), rust);
            Part(PrimitiveType.Cylinder, root, "Hoist_Hook_Block", new Vector3(3.2f, 3.35f, 0f), new Vector3(0.26f, 0.28f, 0.26f), Quaternion.identity, rust);
            return root;
        }

        public static Transform BuildBasaltIslandOutcrop(
            Transform parent,
            string name,
            Vector3 localPosition,
            string regionId,
            Material stone,
            Material wetTrim,
            Material foliage)
        {
            RegionalVisualPalette palette = MaritimeVisualRichnessPolicy.GetPalette(regionId);
            Transform root = CreateRoot(parent, name ?? "Basalt_Island_Outcrop", localPosition);
            float heightBoost = 1f + palette.SilhouetteContrast * 0.45f;

            Part(PrimitiveType.Cube, root, "Shelf_Outer", new Vector3(0f, 0.1f, 0f), new Vector3(14f, 0.8f, 11f), Quaternion.Euler(0f, 12f, 0f), wetTrim);
            Part(PrimitiveType.Cube, root, "Mass_Central", new Vector3(-1.2f, 1.4f * heightBoost, 0.8f), new Vector3(8.5f, 2.6f * heightBoost, 7.2f), Quaternion.Euler(2f, -18f, -3f), stone);
            Part(PrimitiveType.Cube, root, "Ridge_East", new Vector3(3.2f, 1.9f * heightBoost, -1.5f), new Vector3(5.2f, 3.4f * heightBoost, 4.4f), Quaternion.Euler(-4f, 27f, 5f), stone);
            Part(PrimitiveType.Cube, root, "Stack_Spire", new Vector3(-3.8f, 2.8f * heightBoost, -2.4f), new Vector3(2.8f, 4.8f * heightBoost, 2.6f), Quaternion.Euler(5f, 9f, -6f), stone);
            // Sparse coastal turf cap
            Part(PrimitiveType.Cube, root, "Coastal_Turf_Cap", new Vector3(-1.1f, 2.75f * heightBoost, 0.8f), new Vector3(6.8f, 0.28f, 5.4f), Quaternion.Euler(0f, -18f, 0f), foliage);
            return root;
        }

        public static Transform BuildPierModule(
            Transform parent,
            string name,
            Vector3 localPosition,
            Material timber,
            Material rust,
            Material rope)
        {
            Transform root = CreateRoot(parent, name ?? "Timber_Pier_Module", localPosition);
            // Major deck & support bents
            Part(PrimitiveType.Cube, root, "Deck_Main", new Vector3(0f, 0.8f, 0f), new Vector3(4.6f, 0.28f, 8.0f), Quaternion.identity, timber);
            Part(PrimitiveType.Cube, root, "Edge_Curb_West", new Vector3(-2.15f, 0.98f, 0f), new Vector3(0.28f, 0.16f, 8.0f), Quaternion.identity, timber);
            Part(PrimitiveType.Cube, root, "Edge_Curb_East", new Vector3(2.15f, 0.98f, 0f), new Vector3(0.28f, 0.16f, 8.0f), Quaternion.identity, timber);
            for (int z = -1; z <= 1; z++)
            {
                float zOff = z * 3.1f;
                Part(PrimitiveType.Cylinder, root, "Piling_West_" + (z + 1), new Vector3(-2.0f, 0.0f, zOff), new Vector3(0.32f, 1.35f, 0.32f), Quaternion.identity, timber);
                Part(PrimitiveType.Cylinder, root, "Piling_East_" + (z + 1), new Vector3(2.0f, 0.0f, zOff), new Vector3(0.32f, 1.35f, 0.32f), Quaternion.identity, timber);
                Part(PrimitiveType.Cube, root, "Cross_Beam_" + (z + 1), new Vector3(0f, 0.45f, zOff), new Vector3(4.4f, 0.22f, 0.26f), Quaternion.identity, timber);
            }
            // Mooring cleats & bumper rope
            Part(PrimitiveType.Cube, root, "Cleat_West", new Vector3(-2.05f, 1.12f, 2.2f), new Vector3(0.22f, 0.12f, 0.56f), Quaternion.identity, rust);
            Part(PrimitiveType.Cube, root, "Cleat_East", new Vector3(2.05f, 1.12f, -2.2f), new Vector3(0.22f, 0.12f, 0.56f), Quaternion.identity, rust);
            Part(PrimitiveType.Cylinder, root, "Fender_Rope_West", new Vector3(-2.35f, 0.42f, 0f), new Vector3(0.14f, 2.8f, 0.14f), Quaternion.Euler(90f, 0f, 0f), rope);
            return root;
        }

        public static Transform BuildMarketStall(
            Transform parent,
            string name,
            Vector3 localPosition,
            Material timber,
            Material canvas,
            Material rust)
        {
            Transform root = CreateRoot(parent, name ?? "Dockside_Market_Stall", localPosition);
            // Medium service structure
            Part(PrimitiveType.Cube, root, "Counter_Base", new Vector3(0f, 0.45f, 0f), new Vector3(3.4f, 0.9f, 1.2f), Quaternion.identity, timber);
            Part(PrimitiveType.Cube, root, "Counter_Top", new Vector3(0f, 0.94f, 0f), new Vector3(3.6f, 0.10f, 1.36f), Quaternion.identity, timber);
            Part(PrimitiveType.Cylinder, root, "Post_Left", new Vector3(-1.55f, 1.55f, 0.45f), new Vector3(0.14f, 1.1f, 0.14f), Quaternion.identity, timber);
            Part(PrimitiveType.Cylinder, root, "Post_Right", new Vector3(1.55f, 1.55f, 0.45f), new Vector3(0.14f, 1.1f, 0.14f), Quaternion.identity, timber);
            Part(PrimitiveType.Cube, root, "Canopy_Tarp", new Vector3(0f, 2.25f, 0.1f), new Vector3(3.75f, 0.10f, 1.85f), Quaternion.Euler(12f, 0f, 0f), canvas);
            Part(PrimitiveType.Cylinder, root, "Hanging_Scale_Pan", new Vector3(0.95f, 1.22f, -0.25f), new Vector3(0.42f, 0.06f, 0.42f), Quaternion.identity, rust);
            return root;
        }

        public static Transform BuildNavigationBuoy(
            Transform parent,
            string name,
            Vector3 localPosition,
            Material rust,
            Material glassGlow)
        {
            Transform root = CreateRoot(parent, name ?? "Navigation_Buoy", localPosition);
            Part(PrimitiveType.Cylinder, root, "Buoy_Float_Body", new Vector3(0f, 0.28f, 0f), new Vector3(1.5f, 0.42f, 1.5f), Quaternion.identity, rust);
            Part(PrimitiveType.Cylinder, root, "Buoy_Collar", new Vector3(0f, 0.72f, 0f), new Vector3(1.1f, 0.12f, 1.1f), Quaternion.identity, rust);
            Part(PrimitiveType.Cube, root, "Tower_Leg_A", new Vector3(-0.28f, 1.35f, 0f), new Vector3(0.10f, 1.35f, 0.10f), Quaternion.Euler(0f, 0f, -10f), rust);
            Part(PrimitiveType.Cube, root, "Tower_Leg_B", new Vector3(0.28f, 1.35f, 0f), new Vector3(0.10f, 1.35f, 0.10f), Quaternion.Euler(0f, 0f, 10f), rust);
            Part(PrimitiveType.Sphere, root, "Beacon_Lens", new Vector3(0f, 2.1f, 0f), new Vector3(0.32f, 0.36f, 0.32f), Quaternion.identity, glassGlow);
            return root;
        }

        public static Transform BuildCrateAndBarrelCluster(
            Transform parent,
            string name,
            Vector3 localPosition,
            Material timber,
            Material rust,
            Material rope)
        {
            Transform root = CreateRoot(parent, name ?? "Crate_And_Barrel_Cluster", localPosition);
            // Minor working-yard clutter
            Part(PrimitiveType.Cube, root, "Fish_Crate_A", new Vector3(-0.55f, 0.28f, 0.15f), new Vector3(0.88f, 0.56f, 0.58f), Quaternion.Euler(0f, 14f, 0f), timber);
            Part(PrimitiveType.Cube, root, "Fish_Crate_B", new Vector3(-0.48f, 0.78f, 0.10f), new Vector3(0.76f, 0.44f, 0.50f), Quaternion.Euler(0f, -18f, 0f), timber);
            Part(PrimitiveType.Cylinder, root, "Stave_Barrel_A", new Vector3(0.52f, 0.46f, -0.18f), new Vector3(0.58f, 0.46f, 0.58f), Quaternion.identity, timber);
            Part(PrimitiveType.Cylinder, root, "Barrel_Hoop_Top", new Vector3(0.52f, 0.72f, -0.18f), new Vector3(0.61f, 0.04f, 0.61f), Quaternion.identity, rust);
            Part(PrimitiveType.Cylinder, root, "Barrel_Hoop_Low", new Vector3(0.52f, 0.20f, -0.18f), new Vector3(0.61f, 0.04f, 0.61f), Quaternion.identity, rust);
            Part(PrimitiveType.Cylinder, root, "Rope_Coil_Minor", new Vector3(0.18f, 0.08f, 0.58f), new Vector3(0.52f, 0.08f, 0.52f), Quaternion.identity, rope);
            return root;
        }

        public static Transform BuildMooringFloatLineCluster(
            Transform parent,
            string name,
            Vector3 localPosition,
            Material rope,
            Material glassGlow,
            Material rust)
        {
            Transform root = CreateRoot(parent, name ?? "Mooring_Float_Line", localPosition);
            Part(PrimitiveType.Cylinder, root, "Anchor_Line", new Vector3(0f, 0.05f, 0f), new Vector3(0.06f, 1.8f, 0.06f), Quaternion.Euler(0f, 18f, 90f), rope);
            Part(PrimitiveType.Sphere, root, "Glass_Float_A", new Vector3(-0.75f, 0.14f, -0.12f), new Vector3(0.28f, 0.28f, 0.28f), Quaternion.identity, glassGlow);
            Part(PrimitiveType.Sphere, root, "Glass_Float_B", new Vector3(0.05f, 0.14f, 0.08f), new Vector3(0.24f, 0.24f, 0.24f), Quaternion.identity, glassGlow);
            Part(PrimitiveType.Cylinder, root, "Iron_Shackle", new Vector3(1.15f, 0.09f, 0.22f), new Vector3(0.18f, 0.06f, 0.18f), Quaternion.Euler(0f, 0f, 90f), rust);
            return root;
        }

        public static Transform BuildArtifactPropAssembly(
            Transform parent,
            HistoricalArtifactType type,
            string name,
            Vector3 localPosition,
            Material timber,
            Material rust,
            Material canvas,
            Material glassGlow)
        {
            Transform root = CreateRoot(parent, name ?? "Artifact_Prop_" + type, localPosition);
            switch (type)
            {
                case HistoricalArtifactType.SurveyEquipment:
                    Part(PrimitiveType.Cylinder, root, "Recorder_Casing", new Vector3(0f, 0.28f, 0f), new Vector3(0.48f, 0.28f, 0.48f), Quaternion.Euler(0f, 0f, 90f), rust);
                    Part(PrimitiveType.Sphere, root, "Sensor_Lens", new Vector3(0.3f, 0.28f, 0f), new Vector3(0.18f, 0.18f, 0.18f), Quaternion.identity, glassGlow);
                    Part(PrimitiveType.Cube, root, "Mounting_Skid", new Vector3(0f, 0.06f, 0f), new Vector3(0.75f, 0.10f, 0.56f), Quaternion.identity, timber);
                    break;
                case HistoricalArtifactType.Map:
                case HistoricalArtifactType.Logbook:
                    Part(PrimitiveType.Cube, root, "Case_Base", new Vector3(0f, 0.08f, 0f), new Vector3(0.95f, 0.14f, 0.68f), Quaternion.Euler(0f, 12f, 0f), timber);
                    Part(PrimitiveType.Cube, root, "Parchment_Sheet", new Vector3(0f, 0.17f, 0f), new Vector3(0.82f, 0.04f, 0.56f), Quaternion.Euler(0f, 15f, 0f), canvas);
                    Part(PrimitiveType.Cylinder, root, "Corner_Weight", new Vector3(0.28f, 0.21f, -0.18f), new Vector3(0.10f, 0.04f, 0.10f), Quaternion.identity, rust);
                    break;
                case HistoricalArtifactType.Photograph:
                    Part(PrimitiveType.Cube, root, "Plate_Frame", new Vector3(0f, 0.18f, 0f), new Vector3(0.56f, 0.06f, 0.42f), Quaternion.Euler(18f, -10f, 0f), timber);
                    Part(PrimitiveType.Cube, root, "Glass_Emulsion", new Vector3(0f, 0.22f, 0f), new Vector3(0.46f, 0.02f, 0.34f), Quaternion.Euler(18f, -10f, 0f), glassGlow);
                    break;
                default:
                    Part(PrimitiveType.Cube, root, "Satchel_Roll", new Vector3(0f, 0.10f, 0f), new Vector3(0.68f, 0.16f, 0.38f), Quaternion.Euler(0f, -8f, 0f), canvas);
                    Part(PrimitiveType.Cylinder, root, "Iron_Tool_Handle", new Vector3(0.18f, 0.20f, 0.05f), new Vector3(0.08f, 0.26f, 0.08f), Quaternion.Euler(0f, 22f, 84f), rust);
                    break;
            }
            return root;
        }

        private static Transform CreateRoot(Transform parent, string name, Vector3 localPosition)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            return go.transform;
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
