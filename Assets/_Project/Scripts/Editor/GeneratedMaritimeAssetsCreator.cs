using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Editor
{
    /// <summary>
    /// Converts GameColorSystem roles and RegionalWorldPropDesignBuilder / MaritimeVisualDetailBuilder
    /// assemblies into real, reusable Unity .mat Material and .prefab Prefab assets under
    /// Assets/_Project/Art/Generated/.
    /// </summary>
    public static class GeneratedMaritimeAssetsCreator
    {
        public const string GeneratedRoot = "Assets/_Project/Art/Generated";
        public const string MaterialsFolder = GeneratedRoot + "/Materials";
        public const string PrefabsFolder = GeneratedRoot + "/Prefabs";

        [MenuItem("Tools/WHERE THE SOUNDINGS END/Generate Maritime Materials & Prefabs")]
        public static void GenerateAll()
        {
            EnsureFolder(GeneratedRoot);
            EnsureFolder(MaterialsFolder);
            EnsureFolder(PrefabsFolder);

            Material timber = CreateOrUpdateMaterial("Mat_TimberWeathered.mat", MaritimeMaterialRole.TimberWeathered);
            Material timberWet = CreateOrUpdateMaterial("Mat_TimberWet.mat", MaritimeMaterialRole.TimberWet);
            Material basalt = CreateOrUpdateMaterial("Mat_BasaltDry.mat", MaritimeMaterialRole.BasaltDry);
            Material basaltWet = CreateOrUpdateMaterial("Mat_BasaltWet.mat", MaritimeMaterialRole.BasaltWet);
            Material rust = CreateOrUpdateMaterial("Mat_OxidizedIron.mat", MaritimeMaterialRole.OxidizedIron);
            Material canvas = CreateOrUpdateMaterial("Mat_SaltCanvas.mat", MaritimeMaterialRole.SaltCanvas);
            Material rope = CreateOrUpdateMaterial("Mat_TarredRope.mat", MaritimeMaterialRole.TarredRope);
            Material glass = CreateOrUpdateMaterial("Mat_CloudedGlass.mat", MaritimeMaterialRole.CloudedGlass);
            Material ceramic = CreateOrUpdateMaterial("Mat_ChippedCeramic.mat", MaritimeMaterialRole.ChippedCeramic);
            Material paper = CreateOrUpdateMaterial("Mat_WarmPaper.mat", MaritimeMaterialRole.WarmPaper);
            Material beacon = CreateOrUpdateMaterial("Mat_BeaconAmber.mat", MaritimeMaterialRole.BeaconAmber);
            CreateOrUpdateMaterial("Mat_HazardSignalRed.mat", MaritimeMaterialRole.HazardSignalRed);

            // Major structures & landform prefabs
            SavePrefab("PF_Lighthouse.prefab", root =>
                RegionalWorldPropDesignBuilder.BuildLighthouseStructure(root, "PF_Lighthouse", Vector3.zero, basalt, ceramic, rust, beacon));
            SavePrefab("PF_TimberBoathouse.prefab", root =>
                RegionalWorldPropDesignBuilder.BuildTimberBoathouse(root, "PF_TimberBoathouse", Vector3.zero, timber, basalt, rust, canvas));
            SavePrefab("PF_PierModule.prefab", root =>
                RegionalWorldPropDesignBuilder.BuildPierModule(root, "PF_PierModule", Vector3.zero, timberWet, rust, rope));
            SavePrefab("PF_QuayDavitCrane.prefab", root =>
                RegionalWorldPropDesignBuilder.BuildQuayDavitCrane(root, "PF_QuayDavitCrane", Vector3.zero, timber, rust));
            SavePrefab("PF_BasaltIslandOutcrop.prefab", root =>
                RegionalWorldPropDesignBuilder.BuildBasaltIslandOutcrop(root, "PF_BasaltIslandOutcrop", Vector3.zero, "blackrock_reach", basalt, basaltWet, canvas));

            // Medium assemblies
            SavePrefab("PF_MarketStall.prefab", root =>
                RegionalWorldPropDesignBuilder.BuildMarketStall(root, "PF_MarketStall", Vector3.zero, timber, canvas, rust));
            SavePrefab("PF_NavigationBuoy.prefab", root =>
                RegionalWorldPropDesignBuilder.BuildNavigationBuoy(root, "PF_NavigationBuoy", Vector3.zero, rust, beacon));
            SavePrefab("PF_CoastalAccentCluster.prefab", root =>
                MaritimeVisualDetailBuilder.BuildCoastalAccentCluster(root, "PF_CoastalAccentCluster", Vector3.zero, "greyhaven", timberWet, basaltWet, rust, canvas, glass));

            // Minor clutter & artifact prefabs
            SavePrefab("PF_CrateAndBarrelCluster.prefab", root =>
                RegionalWorldPropDesignBuilder.BuildCrateAndBarrelCluster(root, "PF_CrateAndBarrelCluster", Vector3.zero, timber, rust, rope));
            SavePrefab("PF_MooringFloatLine.prefab", root =>
                RegionalWorldPropDesignBuilder.BuildMooringFloatLineCluster(root, "PF_MooringFloatLine", Vector3.zero, rope, glass, rust));
            SavePrefab("PF_Artifact_SurveyEquipment.prefab", root =>
                RegionalWorldPropDesignBuilder.BuildArtifactPropAssembly(root, HistoricalArtifactType.SurveyEquipment, "PF_Artifact_SurveyEquipment", Vector3.zero, timber, rust, paper, beacon));
            SavePrefab("PF_Artifact_Map.prefab", root =>
                RegionalWorldPropDesignBuilder.BuildArtifactPropAssembly(root, HistoricalArtifactType.Map, "PF_Artifact_Map", Vector3.zero, timber, rust, paper, glass));
            SavePrefab("PF_Artifact_Photograph.prefab", root =>
                RegionalWorldPropDesignBuilder.BuildArtifactPropAssembly(root, HistoricalArtifactType.Photograph, "PF_Artifact_Photograph", Vector3.zero, timber, rust, paper, glass));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[GeneratedMaritimeAssets] Created/updated 12 materials and 13 prefabs under " + GeneratedRoot);
        }

        private static Material CreateOrUpdateMaterial(string fileName, MaritimeMaterialRole role)
        {
            string path = MaterialsFolder + "/" + fileName;
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (shader == null)
                    throw new InvalidOperationException("No supported material shader (URP Lit / Standard) was found.");
                mat = new Material(shader) { name = Path.GetFileNameWithoutExtension(fileName) };
                AssetDatabase.CreateAsset(mat, path);
            }

            GameColorMaterialApplier.Apply(mat, role, "greyhaven");
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void SavePrefab(string fileName, Func<Transform, Transform> build)
        {
            GameObject tempRoot = new GameObject(Path.GetFileNameWithoutExtension(fileName));
            try
            {
                Transform built = build(tempRoot.transform);
                if (built != null)
                {
                    built.SetParent(null, false);
                    string path = PrefabsFolder + "/" + fileName;
                    PrefabUtility.SaveAsPrefabAsset(built.gameObject, path);
                    UnityEngine.Object.DestroyImmediate(built.gameObject);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempRoot);
            }
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            string parent = Path.GetDirectoryName(folderPath)?.Replace("\\", "/");
            string leaf = Path.GetFileName(folderPath);
            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(leaf))
                throw new IOException("Invalid Unity folder path: " + folderPath);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
