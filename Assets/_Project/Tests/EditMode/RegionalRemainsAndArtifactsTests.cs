using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using WhereTheSoundingsEnd.Editor;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class RegionalRemainsAndArtifactsTests
    {
        private static readonly string[] NonGreyhavenRegions =
        {
            "the_shallows",
            "blackrock_reach",
            "the_outer_shoals",
            "the_drowned_parish",
            "the_hollow_trench"
        };

        [Test]
        public void RegionalArtifactCatalog_ContainsUniqueValidIdsForAllFiveRegions()
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < RegionalArtifactCatalog.AllNonGreyhavenSpecs.Length; i++)
            {
                RegionalArtifactSpec spec = RegionalArtifactCatalog.AllNonGreyhavenSpecs[i];
                Assert.That(spec.ArtifactId, Is.Not.Null.And.Not.Empty);
                Assert.That(spec.DisplayName, Is.Not.Null.And.Not.Empty);
                Assert.That(ids.Add(spec.ArtifactId), Is.True, "Duplicate artifact ID: " + spec.ArtifactId);
            }

            for (int i = 0; i < NonGreyhavenRegions.Length; i++)
            {
                Assert.That(RegionalArtifactCatalog.GetForRegion(NonGreyhavenRegions[i]), Is.Not.Empty,
                    "Missing artifacts for region: " + NonGreyhavenRegions[i]);
            }
        }

        [Test]
        public void RegionalPhysicalRemainsBuilder_CreatesStaticColliderFreeProps()
        {
            GameObject root = new GameObject("Test_Regional_Remains_Root");
            try
            {
                for (int i = 0; i < NonGreyhavenRegions.Length; i++)
                {
                    Transform built = RegionalPhysicalRemainsBuilder.BuildForRegion(
                        root.transform, NonGreyhavenRegions[i], null, null, null, null);
                    Assert.That(built, Is.Not.Null, "Builder returned null for " + NonGreyhavenRegions[i]);
                    Assert.That(built.GetComponentsInChildren<Collider>(true), Is.Empty);
                    Assert.That(built.GetComponentsInChildren<Rigidbody>(true), Is.Empty);
                    Assert.That(built.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
