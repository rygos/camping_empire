using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CampingEmpire.Tests
{
    public sealed class BootstrapSmokeTests
    {
        [Test]
        public void EditorMatchesPinnedVersion()
        {
            Assert.That(UnityEngine.Application.unityVersion, Is.EqualTo("6000.7.0f1"));
        }

        [Test]
        public void ProjectHasResolvedPackages()
        {
            string root = Path.GetDirectoryName(UnityEngine.Application.dataPath);
            Assert.That(File.Exists(Path.Combine(root, "Packages", "manifest.json")), Is.True);
            Assert.That(File.Exists(Path.Combine(root, "Packages", "packages-lock.json")), Is.True);
        }

        [Test]
        public void AssetsUseTextSerializationAndVisibleMetadata()
        {
            Assert.That(EditorSettings.serializationMode, Is.EqualTo(SerializationMode.ForceText));
            Assert.That(UnityEditor.VersionControl.Provider.isActive, Is.False);
            string guid = AssetDatabase.AssetPathToGUID("Assets/CampingEmpire/Tests/EditMode/BootstrapSmokeTests.cs");
            Assert.That(guid, Is.Not.Empty);
            Assert.That(File.Exists(Path.Combine(UnityEngine.Application.dataPath, "CampingEmpire/Tests/EditMode/BootstrapSmokeTests.cs.meta")), Is.True);
        }

        [Test]
        public void ProvisionalRenderPipelineIsConfigured()
        {
            Assert.That(GraphicsSettings.defaultRenderPipeline, Is.Not.Null);
            Assert.That(GraphicsSettings.defaultRenderPipeline.GetType().Name, Is.EqualTo("UniversalRenderPipelineAsset"));
        }

        [Test]
        public void ProductIdentityIsConfigured()
        {
            Assert.That(UnityEngine.Application.productName, Is.EqualTo("Camping Empire"));
        }
    }
}
