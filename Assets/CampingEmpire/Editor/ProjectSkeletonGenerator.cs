using System;
using System.Linq;
using CampingEmpire.Application;
using CampingEmpire.UI;
using CampingEmpire.UnityAdapters;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace CampingEmpire.Editor
{
    /// <summary>Creates missing assets and restores missing runtime panel references.</summary>
    public static class ProjectSkeletonGenerator
    {
        private const string PanelPath = "Assets/CampingEmpire/UI/OfflinePanelSettings.asset";
        private const string ThemePath = "Assets/CampingEmpire/UI/RuntimeTheme.tss";
        private const string GroundPath = "Assets/CampingEmpire/Scenes/DevelopmentGround.mat";

        [MenuItem("Camping Empire/Generate Missing Skeleton Assets")]
        public static void Generate()
        {
            if (SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Save or close the dirty scene before generating the skeleton.");

            var panel = LoadOrCreatePanel();
            CreateSceneIfMissing(SceneCatalog.Bootstrap, () =>
            {
                AddCamera(new Vector3(0, 0, -10), Quaternion.identity);
                new GameObject("Bootstrap").AddComponent<BootstrapEntry>();
            });
            CreateSceneIfMissing(SceneCatalog.MainMenu, () =>
            {
                AddCamera(new Vector3(0, 0, -10), Quaternion.identity);
                AddScreen(panel, false);
            });
            CreateSceneIfMissing(SceneCatalog.World, () =>
            {
                var camera = AddCamera(new Vector3(0, 12, -16), Quaternion.Euler(30, 0, 0));
                var sun = new GameObject("Development Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = 1.2f;
                sun.transform.rotation = Quaternion.Euler(45, -35, 0);
                var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.name = "Development Ground";
                ground.transform.localScale = new Vector3(5, 1, 5);
                ground.GetComponent<Renderer>().sharedMaterial = LoadOrCreateGround();
                AddScreen(panel, true);
                FirstPersonPresence.Ensure(camera);
            });

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(SceneCatalog.PathFor(SceneCatalog.Bootstrap), true),
                new EditorBuildSettingsScene(SceneCatalog.PathFor(SceneCatalog.MainMenu), true),
                new EditorBuildSettingsScene(SceneCatalog.PathFor(SceneCatalog.World), true)
            };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            RestoreMissingPanels();
            Debug.Log("Camping Empire skeleton assets ready.");
        }

        [MenuItem("Camping Empire/Repair Offline UI Panels")]
        public static void RestoreMissingPanels()
        {
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (panel == null || panel.themeStyleSheet == null)
                throw new InvalidOperationException("Missing offline panel or theme: " + PanelPath);
            if (panel.screenMatchMode != PanelScreenMatchMode.Expand)
            {
                if (EditorUtility.IsDirty(panel))
                    throw new InvalidOperationException("Save or revert the edited panel first: " + PanelPath);
                panel.screenMatchMode = PanelScreenMatchMode.Expand;
                EditorUtility.SetDirty(panel);
                AssetDatabase.SaveAssetIfDirty(panel);
                Debug.Log("Restored offline panel scaling: " + PanelPath);
            }
            RestorePanel(SceneCatalog.MainMenu, panel);
            RestorePanel(SceneCatalog.World, panel);
        }

        private static void RestorePanel(string sceneName, PanelSettings panel)
        {
            string path = SceneCatalog.PathFor(sceneName);
            Scene scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened)
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                if (scene.isDirty)
                    throw new InvalidOperationException("Save or close the dirty scene first: " + path);
                var entry = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<OfflineEntry>(true)).Single();
                var document = entry.GetComponent<UIDocument>();
                if (document == null)
                    throw new InvalidOperationException("Missing offline UI document: " + path);
                if (document.panelSettings != null)
                    return;

                document.panelSettings = panel;
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, path))
                    throw new InvalidOperationException("Could not save scene: " + path);
                Debug.Log("Restored offline UI panel: " + path);
            }
            finally
            {
                if (opened)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static PanelSettings LoadOrCreatePanel()
        {
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (panel != null)
                return panel;
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            if (theme == null)
                throw new InvalidOperationException("Runtime theme not imported: " + ThemePath);
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = theme;
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.screenMatchMode = PanelScreenMatchMode.Expand;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            AssetDatabase.CreateAsset(panel, PanelPath);
            return panel;
        }

        private static Material LoadOrCreateGround()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(GroundPath);
            if (material != null)
                return material;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                throw new InvalidOperationException("Provisional URP Lit shader is unavailable.");
            material = new Material(shader) { color = new Color(0.23f, 0.35f, 0.17f) };
            AssetDatabase.CreateAsset(material, GroundPath);
            return material;
        }

        private static void CreateSceneIfMissing(string name, Action populate)
        {
            string path = SceneCatalog.PathFor(name);
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
                return;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            populate();
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new InvalidOperationException("Could not save scene: " + path);
        }

        private static Camera AddCamera(Vector3 position, Quaternion rotation)
        {
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetPositionAndRotation(position, rotation);
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.16f, 0.23f, 0.29f);
            cameraObject.AddComponent<AudioListener>();
            return camera;
        }

        private static void AddScreen(PanelSettings panel, bool world)
        {
            var root = new GameObject(world ? "World Entry" : "Main Menu Entry");
            root.AddComponent<UIDocument>().panelSettings = panel;
            root.AddComponent<OfflineScreen>();
            root.AddComponent<OfflineEntry>().ConfigureAsWorld(world);
        }
    }
}
