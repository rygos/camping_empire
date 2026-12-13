using System;
using System.IO;
using System.Linq;
using CampingEmpire.RenderSpike.Benchmark;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CampingEmpire.RenderSpike
{
    // Geometry and physical dimensions deliberately shared by both render pipelines.
    // These are development proxies, not release art.
    public static class ReferenceFixture
    {
        public const string Root = "Assets/CampingEmpire/RenderSpike";
        public const string Generated = Root + "/Generated";
        public const string ScenePath = Generated + "/Reference.unity";
        public const int PitchCount = 8;
        public const int CaravanCount = 2;
        public const int GuestCount = 10;

        public static Vector3 PitchCenter(int index)
        {
            if (index < 0 || index >= PitchCount)
                throw new ArgumentOutOfRangeException(nameof(index));
            return new Vector3(-15 + 10 * (index % 4), 0.06f, index < 4 ? -8 : 8);
        }

        [MenuItem("Camping Empire/Render Spike/Generate Reference Fixture")]
        public static void Generate()
        {
            if (SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Save or close the dirty scene before generating.");
            if (!AssetDatabase.IsValidFolder(Generated))
                AssetDatabase.CreateFolder(Root, "Generated");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                PrepareGroundNormalMaps();
                Debug.Log("CE_REFERENCE_FIXTURE_EXISTS");
                return;
            }

            var pipeline = GraphicsSettings.currentRenderPipeline;
            string pipelineName = pipeline == null ? "" : pipeline.GetType().Name;
            bool hd = pipelineName == "HDRenderPipelineAsset";
            if (!hd && pipelineName != "UniversalRenderPipelineAsset")
                throw new InvalidOperationException("A configured URP or HDRP asset is required.");
            string shaderName = hd ? "HDRP/Lit" : "Universal Render Pipeline/Lit";
            Shader shader = Shader.Find(shaderName);
            if (shader == null || !shader.isSupported)
                throw new InvalidOperationException("Reference Lit shader is unavailable: " + shaderName);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var grass = MaterialFor(shader, "Grass", new Color(.22f, .34f, .15f), 0, .24f);
            var gravel = MaterialFor(shader, "Gravel", new Color(.45f, .42f, .36f), 0, .15f);
            var road = MaterialFor(shader, "Road", new Color(.16f, .17f, .18f), 0, .28f);
            var white = MaterialFor(shader, "CaravanPaint", new Color(.8f, .79f, .72f), .05f, .62f);
            var rubber = MaterialFor(shader, "Rubber", new Color(.045f, .047f, .05f), 0, .15f);
            var glass = MaterialFor(shader, "WindowProxy", new Color(.13f, .24f, .29f), .45f, .9f);
            var wood = MaterialFor(shader, "Wood", new Color(.32f, .18f, .09f), 0, .28f);
            var foliage = MaterialFor(shader, "Foliage", new Color(.13f, .28f, .10f), 0, .22f);
            var plaster = MaterialFor(shader, "Plaster", new Color(.73f, .71f, .64f), 0, .35f);
            var tile = MaterialFor(shader, "Tile", new Color(.63f, .68f, .69f), .02f, .68f);
            var chrome = MaterialFor(shader, "Chrome", new Color(.65f, .65f, .65f), .95f, .85f);
            var water = MaterialFor(shader, "WaterProxy", new Color(.12f, .31f, .39f), .1f, .94f);
            var clothing = MaterialFor(shader, "GuestClothing", new Color(.33f, .25f, .19f), 0, .3f);

            var site = Group("Reference Site");
            Box(site, "Ground", new Vector3(0, -.2f, 0), new Vector3(60, .4f, 52), grass);
            Box(site, "Access Road", new Vector3(0, .02f, 0), new Vector3(52, .04f, 5), road);
            var pitches = Group("Pitches", site);
            for (int i = 0; i < PitchCount; i++)
            {
                var pitch = Group("Pitch " + (i + 1).ToString("00"), pitches);
                pitch.localPosition = PitchCenter(i);
                Box(pitch, "Gravel Pad", Vector3.zero, new Vector3(8, .12f, 10), gravel);
                Box(pitch, "Utility Pedestal", new Vector3(3.2f, .55f, 3.8f), new Vector3(.35f, 1, .35f), plaster);
            }

            var caravans = Group("Caravans", site);
            for (int i = 0; i < CaravanCount; i++)
            {
                var caravan = Group("Caravan " + (i + 1).ToString("00"), caravans);
                caravan.localPosition = PitchCenter(i * 5);
                Box(caravan, "Body", new Vector3(0, 1.55f, 0), new Vector3(2.4f, 2.4f, 5.8f), white);
                Box(caravan, "Roof", new Vector3(0, 2.82f, 0), new Vector3(2.48f, .14f, 5.9f), white);
                Box(caravan, "Window L", new Vector3(-1.22f, 1.85f, -.6f), new Vector3(.04f, .8f, 1.8f), glass);
                Box(caravan, "Window R", new Vector3(1.22f, 1.85f, -.6f), new Vector3(.04f, .8f, 1.8f), glass);
                Box(caravan, "Door", new Vector3(1.22f, 1.37f, 1.65f), new Vector3(.05f, 1.8f, .65f), plaster);
                for (int side = -1; side <= 1; side += 2)
                {
                    var wheel = Primitive(caravan, "Wheel", PrimitiveType.Cylinder,
                        new Vector3(side * 1.15f, .42f, .3f), new Vector3(.82f, .16f, .82f), rubber);
                    wheel.localRotation = Quaternion.Euler(0, 0, 90);
                }
            }

            var vegetation = Group("Vegetation", site);
            for (int i = 0; i < 12; i++)
            {
                var tree = Group("Tree " + (i + 1).ToString("00"), vegetation);
                tree.localPosition = new Vector3(-25 + 10 * (i % 6), 0, i < 6 ? -19 : 19);
                Primitive(tree, "Trunk", PrimitiveType.Cylinder, new Vector3(0, 2, 0), new Vector3(.45f, 2, .45f), wood);
                Primitive(tree, "Crown", PrimitiveType.Sphere, new Vector3(0, 4.5f, 0), new Vector3(3.9f, 4.6f, 3.8f), foliage);
            }
            for (int i = 0; i < PitchCount; i++)
            {
                var pos = PitchCenter(i);
                Box(vegetation, "Hedge " + (i + 1).ToString("00"), pos + new Vector3(-4.4f, .65f, 0),
                    new Vector3(.7f, 1.3f, 8), foliage);
            }

            var pond = Group("Water Feature", site);
            pond.localPosition = new Vector3(-23, 0, 8);
            Box(pond, "Water Surface", new Vector3(0, .06f, 0), new Vector3(4.5f, .12f, 7), water);
            Box(pond, "Bank", new Vector3(-2.6f, .18f, 0), new Vector3(.7f, .36f, 7.6f), gravel);

            var room = Group("Sanitary Interior", site);
            room.localPosition = new Vector3(23, 0, 12);
            Box(room, "Floor", new Vector3(0, .08f, 0), new Vector3(8, .16f, 7), tile);
            Box(room, "Back Wall", new Vector3(0, 1.5f, 3.5f), new Vector3(8, 3, .18f), plaster);
            Box(room, "Left Wall", new Vector3(-4, 1.5f, 0), new Vector3(.18f, 3, 7), plaster);
            Box(room, "Right Wall", new Vector3(4, 1.5f, 0), new Vector3(.18f, 3, 7), plaster);
            Box(room, "Roof", new Vector3(0, 3.1f, 0), new Vector3(8.2f, .2f, 7.2f), plaster);
            for (int i = 0; i < 3; i++)
            {
                float x = -2.6f + 2.5f * i;
                Box(room, "Sink Counter " + i, new Vector3(x, .92f, 2.8f), new Vector3(1.1f, .15f, .65f), tile);
                Box(room, "Faucet " + i, new Vector3(x, 1.12f, 3), new Vector3(.12f, .32f, .12f), chrome);
                Box(room, "Mirror " + i, new Vector3(x, 1.8f, 3.38f), new Vector3(.9f, .8f, .035f), chrome);
            }
            var indoor = new GameObject("Interior Light").AddComponent<Light>();
            indoor.transform.SetParent(room, false);
            indoor.transform.localPosition = new Vector3(0, 2.75f, 0);
            indoor.type = LightType.Point;
            indoor.range = 9;
            indoor.intensity = 4;
            indoor.color = new Color(1f, .91f, .8f);
            indoor.shadows = LightShadows.Soft;

            var guests = Group("Guest Proxies", site);
            for (int i = 0; i < GuestCount; i++)
                Primitive(guests, "Guest " + (i + 1).ToString("00"), PrimitiveType.Capsule,
                    new Vector3(-19 + 4.2f * i, .9f, i % 2 == 0 ? 1.7f : -1.7f),
                    new Vector3(.52f, .9f, .52f), clothing);

            // Fixed rain volume placeholder; the later capture harness controls activation and seed.
            var rain = Group("Rain Volume", site);
            rain.localPosition = new Vector3(0, 12, 0);
            var particles = rain.gameObject.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.playOnAwake = false;
            main.startLifetime = 1.6f;
            main.startSpeed = 8f;
            main.startSize = .035f;
            main.maxParticles = 1200;
            particles.useAutoRandomSeed = false;
            particles.randomSeed = 417u;
            var emission = particles.emission;
            emission.rateOverTime = 500;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(46, .1f, 35);
            rain.localRotation = Quaternion.Euler(90, 0, 0);
            particles.GetComponent<ParticleSystemRenderer>().enabled = false;

            var light = new GameObject("Reference Sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(42, -38, 0);
            light.intensity = 1.2f;
            light.color = new Color(1f, .94f, .84f);
            light.shadows = LightShadows.Soft;
            RenderSettings.sun = light;
            var cameras = Group("Camera Anchors");
            AddCamera(cameras, "Overview", new Vector3(32, 24, -31), new Vector3(0, 0, 0), 55, true);
            AddCamera(cameras, "Pitch Eye Level", new Vector3(-21, 1.7f, -2.4f), new Vector3(-14, 1.4f, -8), 60, false);
            AddCamera(cameras, "Interior", new Vector3(23, 1.65f, 9.1f), new Vector3(23, 1.55f, 15), 60, false);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Could not save reference scene.");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            PrepareGroundNormalMaps();
            Debug.Log("CE_REFERENCE_FIXTURE_READY " + pipelineName);
        }

        // The reference-only saved materials carry imported normal maps so that
        // shader_feature variants are present at build time as well as in the editor.
        // Runtime base-map and wet-material clones inherit the authored maps.
        [MenuItem("Camping Empire/Render Spike/Prepare Ground Normal Maps")]
        public static void PrepareGroundNormalMaps()
        {
            string pipeline = GraphicsSettings.currentRenderPipeline?.GetType().Name;
            bool hd = pipeline == "HDRenderPipelineAsset";
            if (!hd && pipeline != "UniversalRenderPipelineAsset")
                throw new InvalidOperationException("Unsupported reference pipeline.");
            string property = hd ? "_NormalMap" : "_BumpMap";
            string scale = hd ? "_NormalScale" : "_BumpScale";
            string shader = hd ? "HDRP/Lit" : "Universal Render Pipeline/Lit";
            var kinds = new[] { SurfacePattern.Kind.Grass, SurfacePattern.Kind.Gravel, SurfacePattern.Kind.Road };
            var materials = kinds.Select(kind => AssetDatabase.LoadAssetAtPath<Material>(Generated + "/" + kind + ".mat")).ToArray();
            if (materials.Any(m => m == null || m.shader.name != shader ||
                !m.HasProperty(property) || !m.HasProperty(scale) || (hd && !m.HasProperty("_NormalMapSpace"))))
                throw new InvalidOperationException("Ground material palette or shader properties missing.");

            for (int i = 0; i < kinds.Length; i++)
            {
                var kind = kinds[i];
                string path = Generated + "/" + kind + "-normal-v1.png";
                var pixels = new Color32[SurfacePattern.Size * SurfacePattern.Size];
                for (int y = 0; y < SurfacePattern.Size; y++)
                for (int x = 0; x < SurfacePattern.Size; x++)
                {
                    var n = SurfacePattern.NormalSample(kind, x, y);
                    pixels[y * SurfacePattern.Size + x] = new Color32(n.R, n.G, n.B, 255);
                }
                string absolute = Path.Combine(Application.dataPath, path.Substring("Assets/".Length));
                var buffer = new Texture2D(SurfacePattern.Size, SurfacePattern.Size, TextureFormat.RGBA32, false, true);
                try
                {
                    if (File.Exists(absolute))
                    {
                        if (!ImageConversion.LoadImage(buffer, File.ReadAllBytes(absolute)) ||
                            buffer.width != SurfacePattern.Size || buffer.height != SurfacePattern.Size ||
                            !buffer.GetPixels32().SequenceEqual(pixels))
                            throw new InvalidOperationException("Existing authored normal map differs: " + path);
                    }
                    else
                    {
                        buffer.SetPixels32(pixels);
                        buffer.Apply(false, false);
                        File.WriteAllBytes(absolute, buffer.EncodeToPNG());
                        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                    }
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(buffer);
                }

                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Normal map import failed: " + path);
                if (importer.textureType != TextureImporterType.NormalMap || importer.sRGBTexture ||
                    importer.convertToNormalmap || importer.flipGreenChannel || !importer.mipmapEnabled ||
                    importer.wrapMode != TextureWrapMode.Repeat || importer.filterMode != FilterMode.Trilinear ||
                    importer.anisoLevel != 4 || importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    importer.sRGBTexture = false;
                    importer.convertToNormalmap = false;
                    importer.flipGreenChannel = false;
                    importer.mipmapEnabled = true;
                    importer.wrapMode = TextureWrapMode.Repeat;
                    importer.filterMode = FilterMode.Trilinear;
                    importer.anisoLevel = 4;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }
                var map = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (map == null || map.width != SurfacePattern.Size || map.height != SurfacePattern.Size || map.mipmapCount <= 1)
                    throw new InvalidOperationException("Invalid imported normal map: " + path);

                var material = materials[i];
                if (material.GetTexture(property) != map || material.GetFloat(scale) != 1f ||
                    !material.IsKeywordEnabled("_NORMALMAP") ||
                    (hd && (!material.IsKeywordEnabled("_NORMALMAP_TANGENT_SPACE") || material.GetFloat("_NormalMapSpace") != 0f)))
                {
                    material.SetTexture(property, map);
                    material.SetFloat(scale, 1f);
                    material.EnableKeyword("_NORMALMAP");
                    if (hd)
                    {
                        material.SetFloat("_NormalMapSpace", 0f);
                        material.EnableKeyword("_NORMALMAP_TANGENT_SPACE");
                    }
                    EditorUtility.SetDirty(material);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("CE_REFERENCE_GROUND_NORMALS_READY " + pipeline + " " + SurfacePattern.NormalRevision + " " + kinds.Length);
        }

        private static Material MaterialFor(Shader shader, string name, Color color, float metal, float smooth)
        {
            string path = Generated + "/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                if (existing.shader != shader)
                    throw new InvalidOperationException("Use an isolated pipeline project; material belongs to another pipeline: " + path);
                return existing;
            }
            var material = new Material(shader);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metal);
            material.SetFloat("_Smoothness", smooth);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Transform Group(string name, Transform parent = null)
        {
            var transform = new GameObject(name).transform;
            transform.SetParent(parent, false);
            return transform;
        }

        private static Transform Box(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
            => Primitive(parent, name, PrimitiveType.Cube, position, scale, material);

        private static Transform Primitive(Transform parent, string name, PrimitiveType type,
            Vector3 position, Vector3 scale, Material material)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            return obj.transform;
        }

        private static void AddCamera(Transform parent, string name, Vector3 position, Vector3 target, float fov, bool active)
        {
            var cam = Group(name, parent).gameObject.AddComponent<Camera>();
            cam.transform.position = position;
            cam.transform.LookAt(target);
            cam.fieldOfView = fov;
            cam.nearClipPlane = .05f;
            cam.farClipPlane = 180;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.47f, .63f, .79f);
            cam.enabled = active;
        }
    }
}
