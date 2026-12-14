using System;
using CampingEmpire.Core;
using UnityEngine;

namespace CampingEmpire.UnityAdapters
{
    /// <summary>One visible floor for a loaded chunk. The transform sits on the chunk's minimum corner.</summary>
    public sealed class GrayboxChunk : MonoBehaviour
    {
        public int X;
        public int Z;
        public string RegionId;
        private Material swatch;

        public void Assign(Material material) => swatch = material;

        private void OnDestroy()
        {
            if (swatch == null)
                return;
            if (UnityEngine.Application.isPlaying)
                Destroy(swatch);
            else
                DestroyImmediate(swatch);
        }
    }

    /// <summary>
    /// Draws the loaded chunks of a <see cref="ChunkWorld"/>. The floor extends +X and +Z from the chunk origin.
    /// </summary>
    public sealed class GrayboxTerrain : MonoBehaviour
    {
        public const string RootName = "Graybox Terrain";
        private static Mesh floor;

        public ChunkWorld World { get; private set; }

        public static GrayboxTerrain Present(ChunkWorld world)
        {
            if (world == null)
                throw new ArgumentNullException(nameof(world));

            var existing = GameObject.Find(RootName);
            var view = existing != null
                ? existing.GetComponent<GrayboxTerrain>() ?? existing.AddComponent<GrayboxTerrain>()
                : new GameObject(RootName).AddComponent<GrayboxTerrain>();
            view.Rebuild(world);
            return view;
        }

        private void Rebuild(ChunkWorld world)
        {
            World = world;
            for (int i = transform.childCount - 1; i >= 0; i--)
                DestroyObject(transform.GetChild(i).gameObject);

            foreach (ChunkAddress address in world.Loaded())
            {
                long originX = ChunkWorld.OriginX(address);
                long originZ = ChunkWorld.OriginZ(address);
                GroundSample sample = world.Sample(originX + ChunkWorld.ChunkCentimeters / 2, originZ + ChunkWorld.ChunkCentimeters / 2);
                var chunk = new GameObject("chunk-" + address.X + "-" + address.Z);
                chunk.transform.SetParent(transform, false);
                chunk.transform.localPosition = new Vector3(originX / 100f, 0f, originZ / 100f);
                chunk.transform.localRotation = Quaternion.identity;
                chunk.transform.localScale = Vector3.one;
                var mark = chunk.AddComponent<GrayboxChunk>();
                mark.X = address.X;
                mark.Z = address.Z;
                mark.RegionId = sample.RegionId;
                var filter = chunk.AddComponent<MeshFilter>();
                filter.sharedMesh = FloorMesh();
                var renderer = chunk.AddComponent<MeshRenderer>();
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                    continue;
                var material = new Material(shader) { name = "Graybox " + sample.RegionId };
                if (material.HasProperty("_BaseColor"))
                    material.SetColor("_BaseColor", ColorFor(sample.Cover));
                renderer.sharedMaterial = material;
                mark.Assign(material);
            }
        }

        private static Mesh FloorMesh()
        {
            if (floor != null)
                return floor;
            floor = new Mesh { name = "Graybox Floor" };
            floor.vertices = new[]
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(64f, 0f, 0f),
                new Vector3(64f, 0f, 64f),
                new Vector3(0f, 0f, 64f)
            };
            floor.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 };
            floor.RecalculateNormals();
            floor.RecalculateBounds();
            floor.hideFlags = HideFlags.HideAndDontSave;
            return floor;
        }

        private static Color ColorFor(GroundCover cover)
        {
            switch (cover)
            {
                case GroundCover.Road: return new Color(0.35f, 0.35f, 0.33f);
                case GroundCover.Meadow: return new Color(0.30f, 0.48f, 0.22f);
                case GroundCover.Water: return new Color(0.15f, 0.35f, 0.55f);
                default: return new Color(0.12f, 0.28f, 0.14f);
            }
        }

        private void DestroyObject(UnityEngine.Object target)
        {
            if (target == null)
                return;
            if (UnityEngine.Application.isPlaying)
                Destroy(target);
            else
                DestroyImmediate(target);
        }
    }
}
