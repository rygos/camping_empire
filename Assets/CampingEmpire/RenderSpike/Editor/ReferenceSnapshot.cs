using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CampingEmpire.RenderSpike
{
    /// <summary>Exports shared scene inputs, not pipeline-specific renderer internals or benchmark results.</summary>
    public static class ReferenceSnapshot
    {
        public static void Export()
        {
            var scene = SceneManager.GetSceneByPath(ReferenceFixture.ScenePath);
            bool alreadyLoaded = scene.IsValid() && scene.isLoaded;
            if (!alreadyLoaded)
                scene = EditorSceneManager.OpenScene(ReferenceFixture.ScenePath, OpenSceneMode.Additive);
            try
            {
                string root = Path.GetDirectoryName(UnityEngine.Application.dataPath);
                string output = Path.Combine(root, "TestResults", "render-reference-layout.txt");
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                File.WriteAllText(output, Describe(scene), new UTF8Encoding(false));
                Debug.Log("CE_REFERENCE_SNAPSHOT_READY");
            }
            finally
            {
                if (!alreadyLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        public static string Describe(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                throw new ArgumentException("Expected a loaded reference scene.", nameof(scene));
            var lines = new List<string>();
            foreach (var root in scene.GetRootGameObjects().OrderBy(o => o.name, StringComparer.Ordinal))
                DescribeNode(root.transform, "", lines);
            return string.Join("\n", lines) + "\n";
        }

        private static void DescribeNode(Transform node, string parent, List<string> lines)
        {
            string key = parent + "/" + node.GetSiblingIndex().ToString(CultureInfo.InvariantCulture) + ":" + node.name;
            lines.Add(key + "|transform|" + V(node.localPosition) + "|" + Q(node.localRotation) + "|" +
                      V(node.localScale) + "|" + node.gameObject.activeSelf);
            var mesh = node.GetComponent<MeshFilter>();
            var renderer = node.GetComponent<MeshRenderer>();
            if (mesh != null && renderer != null)
            {
                if (mesh.sharedMesh == null || renderer.sharedMaterial == null)
                    throw new InvalidOperationException("Incomplete reference geometry at " + key);
                var material = renderer.sharedMaterial;
                foreach (string property in new[] { "_BaseColor", "_Metallic", "_Smoothness" })
                    if (!material.HasProperty(property))
                        throw new InvalidOperationException("Shared material property missing: " + property);
                lines.Add(key + "|mesh|" + mesh.sharedMesh.name + "|" + material.name + "|" +
                          C(material.GetColor("_BaseColor")) + "|" + F(material.GetFloat("_Metallic")) + "|" +
                          F(material.GetFloat("_Smoothness")));
            }
            var camera = node.GetComponent<Camera>();
            if (camera != null)
                lines.Add(key + "|camera|" + F(camera.fieldOfView) + "|" + F(camera.nearClipPlane) + "|" +
                          F(camera.farClipPlane) + "|" + camera.enabled + "|" + camera.clearFlags + "|" + C(camera.backgroundColor));
            var light = node.GetComponent<Light>();
            if (light != null)
                lines.Add(key + "|light|" + light.type + "|" + C(light.color) + "|" + F(light.intensity) + "|" +
                          F(light.range) + "|" + light.shadows);
            var particles = node.GetComponent<ParticleSystem>();
            if (particles != null)
            {
                var main = particles.main;
                var shape = particles.shape;
                var emission = particles.emission;
                lines.Add(key + "|rain|" + particles.randomSeed + "|" + particles.useAutoRandomSeed + "|" +
                          main.playOnAwake + "|" + F(main.startLifetime.constant) + "|" + F(main.startSpeed.constant) +
                          "|" + F(main.startSize.constant) + "|" + main.maxParticles + "|" +
                          shape.shapeType + "|" + V(shape.scale) + "|" + F(emission.rateOverTime.constant));
            }
            for (int i = 0; i < node.childCount; i++)
                DescribeNode(node.GetChild(i), key, lines);
        }

        private static string F(float value) => value.ToString("R", CultureInfo.InvariantCulture);
        private static string V(Vector3 value) => F(value.x) + "," + F(value.y) + "," + F(value.z);
        private static string Q(Quaternion value) => F(value.x) + "," + F(value.y) + "," + F(value.z) + "," + F(value.w);
        private static string C(Color value) => F(value.r) + "," + F(value.g) + "," + F(value.b) + "," + F(value.a);
    }
}
