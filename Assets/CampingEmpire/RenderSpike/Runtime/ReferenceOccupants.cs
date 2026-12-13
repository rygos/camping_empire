#if UNITY_EDITOR || (DEVELOPMENT_BUILD && CE_RENDER_BENCHMARK)
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CampingEmpire.RenderSpike.Runtime
{
    // Static reference geometry, not guest simulation or production vehicle art.
    // One combined renderer per guest/caravan; source meshes and materials are read only.
    public sealed class ReferenceOccupants : IDisposable
    {
        public const string Revision = "guest-caravan-detail-v1";
        public const int GuestCount = 10, CaravanCount = 2;
        public const int VertexBudget = 100000, TriangleBudget = 200000;
        public const string DetailName = "Reference Occupant Detail";
        private readonly List<GameObject> generated = new List<GameObject>();
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly List<Material> materials = new List<Material>();
        private readonly List<(Renderer Renderer, bool Enabled)> originals = new List<(Renderer, bool)>();
        private bool disposed;

        public int RendererCount => generated.Count;
        public int VertexCount { get; private set; }
        public int TriangleCount { get; private set; }
        public int MaterialCount => materials.Count;

        public ReferenceOccupants(Transform site)
        {
            if (site == null) throw new ArgumentNullException(nameof(site));
            try
            {
                var guests = Require(site, "Guest Proxies");
                var caravans = Require(site, "Caravans");
                if (guests.Find(DetailName) != null)
                    throw new InvalidOperationException("Reference occupants already installed.");
                var firstGuest = Require(guests, "Guest 01");
                var firstCaravan = Require(caravans, "Caravan 01");
                var capsule = SourceMesh(firstGuest);
                var sphere = SourceMesh(Require(site, "Vegetation/Tree 01/Crown"));
                var body = Require(firstCaravan, "Body");
                var cube = SourceMesh(body);
                var wheel = SourceMesh(Require(firstCaravan, "Wheel"));
                var clothing = SourceMaterial(firstGuest);
                var paint = SourceMaterial(body);
                var glass = SourceMaterial(Require(firstCaravan, "Window L"));
                var rubber = SourceMaterial(Require(firstCaravan, "Wheel"));
                var shirts = new[] {
                    Clone(clothing, "Olive shirt", new Color(.24f,.32f,.18f)),
                    Clone(clothing, "Blue shirt", new Color(.15f,.27f,.43f)),
                    Clone(clothing, "Rust shirt", new Color(.49f,.23f,.16f))
                };
                var skins = new[] {
                    Clone(clothing, "Skin warm", new Color(.69f,.43f,.28f)),
                    Clone(clothing, "Skin deep", new Color(.34f,.19f,.12f)),
                    Clone(clothing, "Skin light", new Color(.83f,.65f,.49f))
                };
                var trousers = Clone(clothing, "Trousers", new Color(.18f,.21f,.25f));
                var hair = Clone(clothing, "Hair", new Color(.12f,.09f,.065f));
                var trim = Clone(paint, "Satin caravan trim", new Color(.38f,.41f,.43f));
                trim.SetFloat("_Metallic", .65f);
                trim.SetFloat("_Smoothness", .55f);
                var lamp = Clone(paint, "Rear lamp lens", new Color(.55f,.035f,.025f));

                for (int i = 0; i < GuestCount; i++)
                {
                    var anchor = Require(guests, "Guest " + (i + 1).ToString("00"));
                    var groups = Groups(5);
                    float pose = i % 2 == 0 ? 1f : -1f;
                    // Coordinates in metres relative to the original ground contact.
                    Part(groups[0], capsule, new Vector3(0,1.22f,0), new Vector3(.43f,.28f,.25f));
                    Part(groups[1], sphere, new Vector3(0,1.64f,0), new Vector3(.25f,.30f,.25f));
                    Part(groups[1], capsule, new Vector3(0,1.48f,0), new Vector3(.11f,.07f,.11f));
                    Part(groups[4], sphere, new Vector3(0,1.75f,-.025f), new Vector3(.255f,.10f,.25f));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var shoulder = new Vector3(side*.19f,1.40f,0);
                        var elbow = new Vector3(side*.25f,1.17f,side*pose*.04f);
                        var hand = new Vector3(side*.24f,.95f,side*pose*.10f);
                        Limb(groups[0], capsule, shoulder, elbow, .13f);
                        Limb(groups[1], capsule, elbow, hand, .095f);
                        Part(groups[1], sphere, hand, new Vector3(.105f,.13f,.095f));
                        var hip = new Vector3(side*.105f,.99f,0);
                        var knee = new Vector3(side*.11f,.53f,side*pose*.06f);
                        var ankle = new Vector3(side*.115f,.12f,side*pose*.10f);
                        Limb(groups[2], capsule, hip, knee, .19f);
                        Limb(groups[2], capsule, knee, ankle, .15f);
                        Part(groups[3], cube, ankle + new Vector3(0,-.055f,.05f), new Vector3(.17f,.13f,.28f));
                    }
                    Combine(guests, anchor.localPosition - Vector3.up*.9f,
                        Quaternion.Euler(0, (i*137)%360, 0), groups,
                        new[] { shirts[i%3], skins[(i/2)%3], trousers, rubber, hair });
                    Hide(anchor.GetComponent<MeshRenderer>());
                }

                for (int i = 0; i < CaravanCount; i++)
                {
                    var anchor = Require(caravans, "Caravan " + (i + 1).ToString("00"));
                    var groups = Groups(4);
                    // Preserve the saved body and wheels; add trim within the pitch envelope.
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Part(groups[0], cube, new Vector3(side*1.215f,.78f,0), new Vector3(.035f,.12f,5.7f));
                        Part(groups[0], cube, new Vector3(side*1.245f,1.39f,1.45f), new Vector3(.035f,.08f,.18f));
                        Part(groups[0], wheel, new Vector3(side*1.32f,.42f,.3f), new Vector3(.39f,.045f,.39f), Quaternion.Euler(0,0,90));
                        Part(groups[1], cube, new Vector3(side*.9f,.76f,-2.93f), new Vector3(.32f,.18f,.07f));
                        Part(groups[2], cube, new Vector3(side*.9f,.93f,-2.93f), new Vector3(.32f,.07f,.07f));
                        Part(groups[0], cube, new Vector3(side*.35f,.48f,3.10f), new Vector3(.12f,.12f,.57f), Quaternion.Euler(0,-side*25,0));
                    }
                    Part(groups[0], cube, new Vector3(0,.48f,3.39f), new Vector3(.20f,.13f,.28f));
                    Part(groups[2], cube, new Vector3(0,2.925f,-.3f), new Vector3(.85f,.10f,.78f));
                    Part(groups[3], cube, new Vector3(0,2.99f,-.3f), new Vector3(.75f,.07f,.68f));
                    Combine(anchor, Vector3.zero, Quaternion.identity, groups, new[] { trim, lamp, paint, glass });
                }
                if (RendererCount != GuestCount + CaravanCount || VertexCount <= 0 ||
                    VertexCount > VertexBudget || TriangleCount <= 0 || TriangleCount > TriangleBudget)
                    throw new InvalidOperationException("Reference occupant geometry budget exceeded.");
            }
            catch { Dispose(); throw; }
        }

        private static Transform Require(Transform parent, string name)
            => parent.Find(name) ?? throw new InvalidOperationException("Missing occupant anchor: " + name);

        private static Mesh SourceMesh(Transform source)
            => source.GetComponent<MeshFilter>()?.sharedMesh ?? throw new InvalidOperationException("Missing source mesh.");

        private static Material SourceMaterial(Transform source)
            => source.GetComponent<MeshRenderer>()?.sharedMaterial ?? throw new InvalidOperationException("Missing source material.");

        private Material Clone(Material original, string name, Color color)
        {
            if (!original.HasProperty("_BaseColor"))
                throw new InvalidOperationException("Missing reference base color property.");
            var material = new Material(original) { name = "Reference " + name };
            materials.Add(material);
            material.SetColor("_BaseColor", color);
            return material;
        }

        private static List<CombineInstance>[] Groups(int count)
        {
            var groups = new List<CombineInstance>[count];
            for (int i = 0; i < count; i++) groups[i] = new List<CombineInstance>();
            return groups;
        }

        private static void Part(List<CombineInstance> group, Mesh mesh, Vector3 position, Vector3 scale,
            Quaternion? rotation = null)
            => group.Add(new CombineInstance { mesh = mesh,
                transform = Matrix4x4.TRS(position, rotation ?? Quaternion.identity, scale) });

        private static void Limb(List<CombineInstance> group, Mesh mesh, Vector3 a, Vector3 b, float diameter)
        {
            var delta = b-a;
            Part(group, mesh, (a+b)*.5f, new Vector3(diameter, delta.magnitude*.5f, diameter),
                Quaternion.FromToRotation(Vector3.up, delta));
        }

        private void Combine(Transform parent, Vector3 position, Quaternion rotation,
            List<CombineInstance>[] groups, Material[] palette)
        {
            var parts = new List<CombineInstance>();
            var used = new List<Material>();
            var temporary = new List<Mesh>();
            try
            {
                for (int i = 0; i < groups.Length; i++)
                {
                    if (groups[i].Count == 0) continue;
                    var part = new Mesh { indexFormat = IndexFormat.UInt32 };
                    temporary.Add(part);
                    part.CombineMeshes(groups[i].ToArray(), true, true);
                    parts.Add(new CombineInstance { mesh = part, transform = Matrix4x4.identity });
                    used.Add(palette[i]);
                }
                var mesh = new Mesh { name = DetailName, indexFormat = IndexFormat.UInt32 };
                meshes.Add(mesh);
                mesh.CombineMeshes(parts.ToArray(), false, false);
                mesh.RecalculateBounds();
                VertexCount = checked(VertexCount + mesh.vertexCount);
                for (int i = 0; i < mesh.subMeshCount; i++)
                    TriangleCount = checked(TriangleCount + (int)(mesh.GetIndexCount(i)/3));
                var go = new GameObject(DetailName);
                generated.Add(go);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = position;
                go.transform.localRotation = rotation;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = used.ToArray();
            }
            finally { foreach (var mesh in temporary) Destroy(mesh); }
        }

        private void Hide(Renderer renderer)
        {
            if (renderer == null) throw new InvalidOperationException("Missing guest renderer.");
            originals.Add((renderer, renderer.enabled));
            renderer.enabled = false;
        }

        public void Dispose()
        {
            if (disposed) return;
            foreach (var entry in originals)
                if (entry.Renderer != null) entry.Renderer.enabled = entry.Enabled;
            foreach (var go in generated)
                if (go != null) { go.SetActive(false); Destroy(go); }
            foreach (var mesh in meshes) Destroy(mesh);
            foreach (var material in materials) Destroy(material);
            disposed = true;
        }

        private static void Destroy(UnityEngine.Object value)
        {
            if (value == null) return;
            if (UnityEngine.Application.isPlaying) UnityEngine.Object.Destroy(value);
            else UnityEngine.Object.DestroyImmediate(value);
        }
    }
}
#endif
