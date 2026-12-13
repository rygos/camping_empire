using System;
using System.Linq;
using CampingEmpire.Core;
using UnityEngine;

namespace CampingEmpire.UnityAdapters
{
    [CreateAssetMenu(menuName = "Camping Empire/Content Catalog", fileName = "ContentCatalog")]
    public sealed class ContentCatalogAsset : ScriptableObject
    {
        [SerializeField] private int schemaVersion = ContentCatalog.CurrentSchemaVersion;
        [SerializeField] private DefinitionEntry[] definitions = Array.Empty<DefinitionEntry>();

        public ContentCatalog BuildCatalog() => new ContentCatalog(schemaVersion, definitions?.Select(entry => entry?.CopyToCore()));

        [Serializable]
        private sealed class DefinitionEntry
        {
            [SerializeField] private string id = string.Empty;
            [SerializeField] private int version = 1;
            [SerializeField] private string[] references = Array.Empty<string>();

            public ContentDefinition CopyToCore() => new ContentDefinition(id, version, references);
        }
    }
}
