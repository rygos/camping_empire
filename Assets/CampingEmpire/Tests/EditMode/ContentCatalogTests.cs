using System;
using System.IO;
using System.Linq;
using System.Text;
using CampingEmpire.Core;
using CampingEmpire.Infrastructure;
using CampingEmpire.UnityAdapters;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CampingEmpire.Tests
{
    public sealed class ContentCatalogTests
    {
        private const string ReferencePath = "Assets/CampingEmpire/Content/ReferenceCatalog.json";
        private const string ReferenceHash = "0d7ed93caa586211df0f0c3d9bdd13e3044b4612040d37de93bf8f576b8e7c95";

        [Test]
        public void ReferenceCatalogHashIsStableAcrossInputOrders()
        {
            TextAsset fixture = AssetDatabase.LoadAssetAtPath<TextAsset>(ReferencePath);
            Assert.That(fixture, Is.Not.Null);
            ContentCatalog reference = ContentCatalogJson.Decode(fixture.bytes);
            ContentCatalog reordered = Decode(
                "{\"definitions\":[{\"references\":[],\"version\":1,\"id\":\"base:pitch\"},"
                + "{\"id\":\"base:\\u0074ap\",\"references\":[\"base:pitch\",\"base:water\"],\"version\":1},"
                + "{\"id\":\"base:water\",\"version\":1,\"references\":[]}],\"schemaVersion\":1}");

            Assert.That(reference.Definitions.Select(definition => definition.Id), Is.EqualTo(new[] { "base:pitch", "base:tap", "base:water" }));
            Assert.That(reference.Hash, Is.EqualTo(ReferenceHash));
            Assert.That(reordered.Hash, Is.EqualTo(ReferenceHash));
            TestContext.WriteLine($"P01-03 reference SHA-256: {reference.Hash}");
        }

        [Test]
        public void VersionAndReferenceEditsChangeTheHash()
        {
            ContentCatalog previous = CatalogWithTap(1, "base:water");

            Assert.That(CatalogWithTap(2, "base:water").Hash, Is.Not.EqualTo(previous.Hash));
            Assert.That(CatalogWithTap(1, "base:pitch").Hash, Is.Not.EqualTo(previous.Hash));
        }

        [Test]
        public void DuplicateDefinitionsAndUnresolvedReferencesAreRejected()
        {
            var water = new ContentDefinition("base:water", 1, Array.Empty<string>());
            var duplicate = new ContentDefinition("base:water", 2, Array.Empty<string>());
            var tap = new ContentDefinition("base:tap", 1, new[] { "base:missing" });

            Assert.That(Assert.Throws<InvalidDataException>(() => new ContentCatalog(1, new[] { water, duplicate })).Message,
                Does.Contain("Duplicate definition 'base:water'"));
            Assert.That(Assert.Throws<InvalidDataException>(() => new ContentCatalog(1, new[] { tap, water })).Message,
                Does.Contain("missing definition 'base:missing'"));
        }

        [TestCase("{", TestName = "Malformed JSON is rejected")]
        [TestCase(" \t\r\n", TestName = "Whitespace-only input is rejected")]
        [TestCase("[]", TestName = "Catalog root must be an object")]
        [TestCase("{\"schemaVersion\":2,\"definitions\":[]}", TestName = "Future schema version is rejected")]
        [TestCase("{\"schemaVersion\":\"1\",\"definitions\":[]}", TestName = "String version is rejected")]
        [TestCase("{\"schemaVersion\":1,\"definitions\":{}}", TestName = "Definitions must be an array")]
        [TestCase("{\"schemaVersion\":1,\"definitions\":[],\"definitions\":[]}", TestName = "Repeated JSON member is rejected")]
        [TestCase("{\"schemaVersion\":1,\"definitions\":[],\"unexpected\":0}", TestName = "Unknown JSON member is rejected")]
        [TestCase("{\"schemaVersion\":1,\"definitions\":[{\"id\":\"base:tap\",\"version\":1}]}", TestName = "Definition needs a reference list")]
        [TestCase("{\"schemaVersion\":1,\"definitions\":[]}{}", TestName = "Trailing JSON object is rejected")]
        public void InvalidJsonCatalogIsRejected(string input) => Assert.Throws<InvalidDataException>(() => Decode(input));

        [Test]
        public void Utf8BomAndTrailingWhitespaceDoNotChangeTheHash()
        {
            const string empty = "{\"schemaVersion\":1,\"definitions\":[]}";
            byte[] document = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(Encoding.UTF8.GetBytes(" \r\n" + empty + "\t\n")).ToArray();

            Assert.That(ContentCatalogJson.Decode(document).Hash, Is.EqualTo(Decode(empty).Hash));
        }

        [Test]
        public void PersistedScriptableObjectBuildsTheSameCatalogWithoutChangingTheAsset()
        {
            string path = $"Assets/P0103CatalogTest-{Guid.NewGuid():N}.asset";
            ContentCatalogAsset asset = ScriptableObject.CreateInstance<ContentCatalogAsset>();
            try
            {
                using (var serialized = new SerializedObject(asset))
                {
                    SerializedProperty definitions = serialized.FindProperty("definitions");
                    definitions.arraySize = 3;
                    SetEntry(definitions.GetArrayElementAtIndex(0), "base:tap", "base:pitch", "base:water");
                    SetEntry(definitions.GetArrayElementAtIndex(1), "base:pitch");
                    SetEntry(definitions.GetArrayElementAtIndex(2), "base:water");
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }

                AssetDatabase.CreateAsset(asset, path);
                AssetDatabase.SaveAssetIfDirty(asset);
                byte[] saved = File.ReadAllBytes(path);
                string serializedBefore = EditorJsonUtility.ToJson(asset);

                ContentCatalog first = asset.BuildCatalog();
                ContentCatalog second = AssetDatabase.LoadAssetAtPath<ContentCatalogAsset>(path).BuildCatalog();

                Assert.That(first.Hash, Is.EqualTo(ReferenceHash));
                Assert.That(second.Hash, Is.EqualTo(first.Hash));
                Assert.That(EditorUtility.IsDirty(asset), Is.False);
                Assert.That(EditorJsonUtility.ToJson(asset), Is.EqualTo(serializedBefore));
                Assert.That(File.ReadAllBytes(path), Is.EqualTo(saved));
            }
            finally
            {
                if (AssetDatabase.Contains(asset))
                    AssetDatabase.DeleteAsset(path);
                else
                    UnityEngine.Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void InputReferenceArrayIsCopiedAndCannotChangeTheCatalog()
        {
            string[] references = { "base:water" };
            var tap = new ContentDefinition("base:tap", 1, references);
            references[0] = "base:missing";
            var water = new ContentDefinition("base:water", 1, Array.Empty<string>());

            Assert.That(new ContentCatalog(1, new[] { tap, water }).Definitions[0].References,
                Is.EqualTo(new[] { "base:water" }));
        }

        [TestCase("Base:tap")]
        [TestCase("base:tap\n")]
        [TestCase("no-namespace")]
        public void InvalidDefinitionIdIsRejected(string id) =>
            Assert.Throws<InvalidDataException>(() => new ContentDefinition(id, 1, Array.Empty<string>()));

        private static void SetEntry(SerializedProperty entry, string id, params string[] referenceIds)
        {
            entry.FindPropertyRelative("id").stringValue = id;
            entry.FindPropertyRelative("version").intValue = 1;
            SerializedProperty references = entry.FindPropertyRelative("references");
            references.arraySize = referenceIds.Length;
            for (int i = 0; i < referenceIds.Length; i++)
                references.GetArrayElementAtIndex(i).stringValue = referenceIds[i];
        }

        private static ContentCatalog Decode(string text) => ContentCatalogJson.Decode(Encoding.UTF8.GetBytes(text));

        private static ContentCatalog CatalogWithTap(int version, string reference) => new ContentCatalog(1, new[]
        {
            new ContentDefinition("base:tap", version, new[] { reference }),
            new ContentDefinition("base:water", 1, Array.Empty<string>()),
            new ContentDefinition("base:pitch", 1, Array.Empty<string>())
        });
    }
}
