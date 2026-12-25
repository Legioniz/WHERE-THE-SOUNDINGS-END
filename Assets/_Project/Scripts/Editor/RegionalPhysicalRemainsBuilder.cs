using System;
using System.Collections.Generic;
using UnityEngine;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Editor
{
    /// <summary>
    /// Deterministic, static, collider-free physical-remains builders for the five regions
    /// outside Greyhaven, matching docs/05_WORLD_AND_LEVEL_DESIGN/REGIONAL-PHYSICAL-REMAINS.md.
    /// Does not create colliders, rigidbodies, lights, or runtime scripts on decorative props.
    /// </summary>
    public static class RegionalPhysicalRemainsBuilder
    {
        public static Transform BuildForRegion(
            Transform parent,
            string regionId,
            Material timber,
            Material stone,
            Material rust,
            Material canvas)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            if (string.IsNullOrWhiteSpace(regionId)) return null;

            string normalized = regionId.Trim().ToLowerInvariant();
            switch (normalized)
            {
                case "the_shallows":
                    return BuildShallowsRemains(parent, timber, stone, rust, canvas);
                case "blackrock_reach":
                    return BuildBlackrockReachRemains(parent, timber, stone, rust, canvas);
                case "the_outer_shoals":
                    return BuildOuterShoalsRemains(parent, timber, stone, rust, canvas);
                case "the_drowned_parish":
                    return BuildDrownedParishRemains(parent, timber, stone, rust, canvas);
                case "the_hollow_trench":
                    return BuildHollowTrenchRemains(parent, timber, stone, rust, canvas);
                default:
                    return null;
            }
        }

        public static Transform BuildArtifactAnchors(Transform parent, string regionId)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            List<RegionalArtifactSpec> specs = RegionalArtifactCatalog.GetForRegion(regionId);
            if (specs.Count == 0) return null;

            Transform root = Group("Historical_Artifact_Inspection_Anchors_" + regionId, parent);
            for (int i = 0; i < specs.Count; i++)
            {
                RegionalArtifactSpec spec = specs[i];
                GameObject anchorObject = new GameObject("Artifact_" + spec.ArtifactId);
                anchorObject.transform.SetParent(root, false);
                anchorObject.transform.localPosition = spec.LocalPosition;
                HistoricalArtifact anchor = anchorObject.AddComponent<HistoricalArtifact>();
                anchor.Configure(
                    spec.ArtifactId,
                    spec.RegionId,
                    spec.ArtifactType,
                    spec.DisplayName,
                    spec.DateOrPeriod,
                    spec.ConditionSummary,
                    spec.Provenance,
                    spec.ReadingText);
            }

            return root;
        }

        public static Transform BuildShallowsRemains(
            Transform parent, Material timber, Material stone, Material rust, Material canvas)
        {
            Transform root = Group("The_Shallows_Physical_Remains", parent);
            // Split Reef marker line (two bases, one surviving upright)
            Cube(root, "Split_Reef_Base_A", new Vector3(-28f, -0.15f, 18f), new Vector3(1.8f, 0.7f, 1.8f), stone, 12f);
            Cylinder(root, "Split_Reef_Upright_A", new Vector3(-28f, 1.3f, 18f), new Vector3(0.28f, 1.5f, 0.28f), timber, 4f);
            Cube(root, "Split_Reef_Base_B_Empty", new Vector3(-12f, -0.2f, 26f), new Vector3(1.7f, 0.65f, 1.7f), stone, -8f);
            // Glass Channel mismatched stakes
            for (int i = 0; i < 4; i++)
            {
                float height = i % 2 == 0 ? 1.1f : 0.45f;
                Cylinder(root, "Glass_Channel_Stake_" + i,
                    new Vector3(-6f + i * 8f, height * 0.4f - 0.3f, -10f + i * 5f),
                    new Vector3(0.2f, height, 0.2f), timber, i * 17f);
            }
            // Ribbon Meadow working edge & reef salvage fragments
            Cube(root, "Ribbon_Meadow_Rolled_Net", new Vector3(34f, 0.1f, -14f), new Vector3(2.4f, 0.45f, 0.8f), canvas, 22f);
            Cube(root, "Reef_Gutter_Timber_Fragment", new Vector3(18f, -0.35f, -24f), new Vector3(3.6f, 0.22f, 0.4f), timber, -31f);
            Cube(root, "Reef_Gutter_Fastener_Scrap", new Vector3(19.5f, -0.32f, -23.2f), new Vector3(0.55f, 0.18f, 0.25f), rust, 40f);
            return root;
        }

        public static Transform BuildBlackrockReachRemains(
            Transform parent, Material timber, Material stone, Material rust, Material canvas)
        {
            Transform root = Group("Blackrock_Reach_Physical_Remains", parent);
            // Lee Shelf seasonal camp
            Cube(root, "Lee_Shelf_Windbreak_A", new Vector3(-42f, 0.3f, 22f), new Vector3(4.2f, 0.9f, 0.85f), stone, -18f);
            Cube(root, "Lee_Shelf_Windbreak_B", new Vector3(-39.6f, 0.25f, 24.4f), new Vector3(0.8f, 0.8f, 3.1f), stone, -18f);
            Cylinder(root, "Lee_Shelf_Hearth_Pad", new Vector3(-41.2f, 0.02f, 23.6f), new Vector3(1.1f, 0.12f, 1.1f), stone, 0f);
            Cube(root, "Lee_Shelf_Driftwood_Rack", new Vector3(-44.5f, 0.22f, 21.2f), new Vector3(2.2f, 0.28f, 0.4f), timber, 32f);
            // Backwash Cut rock anchor & Glass Cave approach eye
            Cube(root, "Backwash_Cut_Anchor_Rock", new Vector3(14f, 0.4f, -12f), new Vector3(2.6f, 1.2f, 2.2f), stone, 15f);
            Cylinder(root, "Backwash_Cut_Anchor_Ring", new Vector3(14f, 0.9f, -10.8f), new Vector3(0.42f, 0.1f, 0.42f), rust, 0f);
            Cylinder(root, "Glass_Cave_Mooring_Eye", new Vector3(26f, 0.55f, 38f), new Vector3(0.38f, 0.16f, 0.38f), rust, 25f);
            // Storm-scattered wreck spar
            Cylinder(root, "Blackrock_Stripped_Spar", new Vector3(32f, 0.1f, 29f), new Vector3(0.32f, 5.2f, 0.32f), timber, 72f);
            Cube(root, "Blackrock_Wedged_Plank", new Vector3(29.5f, 0.05f, 31.2f), new Vector3(3.1f, 0.18f, 0.48f), canvas, -44f);
            return root;
        }

        public static Transform BuildOuterShoalsRemains(
            Transform parent, Material timber, Material stone, Material rust, Material canvas)
        {
            Transform root = Group("Outer_Shoals_Physical_Remains", parent);
            // Three Bearings low survey marks (asymmetric, offset, one nearly buried)
            Cylinder(root, "Three_Bearings_Mark_North", new Vector3(-18f, 0.35f, 64f), new Vector3(1.1f, 0.9f, 1.1f), stone, 0f);
            Cylinder(root, "Three_Bearings_Mark_East_Offset", new Vector3(58f, 0.2f, 14f), new Vector3(1.0f, 0.65f, 1.0f), rust, 0f);
            Cylinder(root, "Three_Bearings_Mark_West_Buried", new Vector3(-72f, -0.25f, -24f), new Vector3(1.2f, 0.35f, 1.2f), stone, 0f);
            // Abandoned sounding work platform & reel frame
            Cube(root, "Sounding_Work_Platform", new Vector3(-62f, -0.05f, 24f), new Vector3(4.5f, 0.3f, 3.2f), timber, 19f);
            Cube(root, "Broken_Lead_Reel_Frame", new Vector3(-61.2f, 0.35f, 24.4f), new Vector3(1.1f, 0.65f, 0.7f), rust, -12f);
            // Severed empty buoy housing
            Cylinder(root, "Empty_Buoy_Lamp_Housing", new Vector3(48f, 0.0f, -32f), new Vector3(1.2f, 0.85f, 1.2f), rust, 38f);
            // Current-aligned wreck scatter (no tidy intact hull)
            for (int i = 0; i < 4; i++)
            {
                Cube(root, "Current_Wreck_Plank_" + i,
                    new Vector3(-188f + i * 7.5f, -0.22f, -158f + i * 3.8f),
                    new Vector3(4.2f, 0.2f, 0.55f), i % 2 == 0 ? timber : canvas, 24f + i * 3f);
            }
            return root;
        }

        public static Transform BuildDrownedParishRemains(
            Transform parent, Material timber, Material stone, Material rust, Material canvas)
        {
            Transform root = Group("The_Drowned_Parish_Physical_Remains", parent);
            // Old Landing layered repairs
            Cube(root, "Old_Landing_Stone_Step", new Vector3(-34f, -0.15f, -38f), new Vector3(5.2f, 0.6f, 2.4f), stone, 8f);
            Cube(root, "Old_Landing_Timber_Facing", new Vector3(-31.8f, 0.0f, -35.8f), new Vector3(4.8f, 0.35f, 0.8f), timber, 8f);
            // Partial house/workyard foundations
            Cube(root, "Parish_Foundation_Wall_A", new Vector3(-18f, 0.1f, -26f), new Vector3(6.5f, 0.75f, 0.8f), stone, -4f);
            Cube(root, "Parish_Foundation_Threshold", new Vector3(-15.5f, 0.05f, -23.2f), new Vector3(2.2f, 0.28f, 1.1f), timber, -4f);
            // Upper Steps relocation path
            for (int i = 0; i < 5; i++)
            {
                Cube(root, "Upper_Steps_Tread_" + i,
                    new Vector3(4f + i * 2.1f, 0.15f + i * 0.24f, -8f + i * 2.4f),
                    new Vector3(3.2f, 0.24f, 1.1f), i == 2 ? timber : stone, 32f);
            }
            // Bell House empty bolted mount (no bell present)
            Cube(root, "Bell_House_Mount_Base", new Vector3(22f, 0.45f, 14f), new Vector3(2.8f, 0.9f, 2.8f), stone, 0f);
            Cube(root, "Bell_House_Empty_Bracket", new Vector3(22f, 1.25f, 14f), new Vector3(1.6f, 0.25f, 0.35f), rust, 0f);
            Cube(root, "Record_Room_Collapsed_Shelf", new Vector3(-17.2f, 0.25f, -27.2f), new Vector3(2.6f, 0.3f, 0.9f), canvas, 14f);
            return root;
        }

        public static Transform BuildHollowTrenchRemains(
            Transform parent, Material timber, Material stone, Material rust, Material canvas)
        {
            Transform root = Group("Hollow_Trench_Physical_Remains", parent);
            // Upper Slope survey line & canyon-edge mount (sparse, instrumental)
            Cylinder(root, "Upper_Slope_Corroded_Weight", new Vector3(-55f, -0.2f, -35f), new Vector3(0.9f, 0.7f, 0.9f), rust, 0f);
            Cube(root, "Canyon_Edge_Transducer_Mount", new Vector3(68f, -0.15f, 44f), new Vector3(1.9f, 0.45f, 1.4f), rust, 27f);
            // Natural site dressing aligned to existing Hollow Trench sandbox site positions
            Cylinder(root, "Seep_Field_Mineral_Crust", new Vector3(-135f, -0.3f, 105f), new Vector3(6.5f, 0.25f, 5.2f), stone, 12f);
            Cylinder(root, "Brine_Boundary_Saline_Lip", new Vector3(95f, -0.32f, 25f), new Vector3(8.5f, 0.22f, 6.8f), canvas, -18f);
            Cube(root, "Whale_Fall_Ridge_Segment_A", new Vector3(-195f, -0.22f, -165f), new Vector3(5.8f, 0.48f, 1.4f), stone, 35f);
            Cube(root, "Whale_Fall_Ridge_Segment_B", new Vector3(-190f, -0.25f, -168f), new Vector3(3.4f, 0.35f, 0.9f), timber, -20f);
            return root;
        }

        private static Transform Group(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static void Cube(Transform parent, string name, Vector3 pos, Vector3 scale, Material material, float yaw)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = scale;
            if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
            RemoveCollider(go);
        }

        private static void Cylinder(Transform parent, string name, Vector3 pos, Vector3 scale, Material material, float yaw)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = scale;
            if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
            RemoveCollider(go);
        }

        private static void RemoveCollider(GameObject go)
        {
            Collider collider = go.GetComponent<Collider>();
            if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
        }
    }
}
