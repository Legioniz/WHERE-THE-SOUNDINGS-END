using NUnit.Framework;
using UnityEngine;
using WhereTheSoundingsEnd.Editor;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class RegionalWorldPropDesignTests
    {
        [Test]
        public void PropDesignBuilder_CreatesStaticRenderOnlyStructuresIslandsAndArtifacts()
        {
            GameObject root = new GameObject("Test_Prop_Designs");
            try
            {
                Transform lighthouse = RegionalWorldPropDesignBuilder.BuildLighthouseStructure(
                    root.transform, "Test_Lighthouse", Vector3.zero, null, null, null, null);
                Transform boathouse = RegionalWorldPropDesignBuilder.BuildTimberBoathouse(
                    root.transform, "Test_Boathouse", new Vector3(12f, 0f, 0f), null, null, null, null);
                Transform crane = RegionalWorldPropDesignBuilder.BuildQuayDavitCrane(
                    root.transform, "Test_Crane", new Vector3(24f, 0f, 0f), null, null);
                Transform island = RegionalWorldPropDesignBuilder.BuildBasaltIslandOutcrop(
                    root.transform, "Test_Island", new Vector3(40f, 0f, 0f), "blackrock_reach", null, null, null);
                Transform recorder = RegionalWorldPropDesignBuilder.BuildArtifactPropAssembly(
                    root.transform, HistoricalArtifactType.SurveyEquipment, "Test_Recorder", Vector3.zero, null, null, null, null);

                Assert.That(lighthouse.GetComponentsInChildren<Renderer>(true).Length, Is.GreaterThanOrEqualTo(7));
                Assert.That(boathouse.GetComponentsInChildren<Renderer>(true).Length, Is.GreaterThanOrEqualTo(6));
                Assert.That(crane.GetComponentsInChildren<Renderer>(true).Length, Is.GreaterThanOrEqualTo(5));
                Assert.That(island.GetComponentsInChildren<Renderer>(true).Length, Is.GreaterThanOrEqualTo(5));
                Assert.That(recorder.GetComponentsInChildren<Renderer>(true).Length, Is.GreaterThanOrEqualTo(3));

                Assert.That(root.GetComponentsInChildren<Collider>(true), Is.Empty);
                Assert.That(root.GetComponentsInChildren<Rigidbody>(true), Is.Empty);
                Assert.That(root.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty);
                Assert.That(root.GetComponentsInChildren<Light>(true), Is.Empty);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
