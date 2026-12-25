using NUnit.Framework;
using UnityEngine;
using WhereTheSoundingsEnd.Editor;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class MaritimeVisualRichnessTests
    {
        [Test]
        public void MaritimeVisualRichnessPolicy_ReturnsDistinctPalettesAndValidRanges()
        {
            RegionalVisualPalette shallows = MaritimeVisualRichnessPolicy.GetPalette("the_shallows");
            RegionalVisualPalette trench = MaritimeVisualRichnessPolicy.GetPalette("the_hollow_trench");

            Assert.That(shallows.WaterDeep, Is.Not.EqualTo(trench.WaterDeep));
            Assert.That(trench.SilhouetteContrast, Is.GreaterThan(shallows.SilhouetteContrast));
            Assert.That(MaritimeVisualRichnessPolicy.CalculateSurfaceVariation(12f, -34f), Is.InRange(0f, 1f));
        }

        [Test]
        public void MaritimeVisualDetailBuilder_CreatesLayeredDetailWithoutCollidersOrScripts()
        {
            GameObject root = new GameObject("Test_Visual_Detail_Root");
            try
            {
                Transform cluster = MaritimeVisualDetailBuilder.BuildCoastalAccentCluster(
                    root.transform, "Test_Cluster", Vector3.zero, "greyhaven", null, null, null, null, null);

                Assert.That(cluster, Is.Not.Null);
                Assert.That(cluster.GetComponentsInChildren<Renderer>(true).Length, Is.GreaterThanOrEqualTo(10));
                Assert.That(cluster.GetComponentsInChildren<Collider>(true), Is.Empty);
                Assert.That(cluster.GetComponentsInChildren<Rigidbody>(true), Is.Empty);
                Assert.That(cluster.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty);
                Assert.That(cluster.GetComponentsInChildren<Light>(true), Is.Empty);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
