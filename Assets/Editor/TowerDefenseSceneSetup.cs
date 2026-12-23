using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ComboDemo.TowerDefense.Editor
{
    [InitializeOnLoad]
    public static class TowerDefenseSceneSetup
    {
        private const string ScenePath = "Assets/Scenes/TowerDefense.unity";
        private const string ArtRoot = "Assets/Resources/TowerDefense";
        private static bool running;

        static TowerDefenseSceneSetup()
        {
            EditorApplication.delayCall += Setup;
        }

        [MenuItem("Tools/Tower Defense/Setup 2D Scene")]
        public static void SetupMenu()
        {
            Setup();
        }

        private static void Setup()
        {
            if (running || EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            running = true;
            try
            {
                ConfigureArt();
                CreateSceneIfNeeded();
                AddSceneToBuildSettings();
                AssetDatabase.SaveAssets();
            }
            finally
            {
                running = false;
            }
        }

        private static void ConfigureArt()
        {
            if (!Directory.Exists(ArtRoot))
                return;
            var paths = new List<string>();
            paths.AddRange(Directory.GetFiles(ArtRoot, "*.png", SearchOption.AllDirectories));
            paths.AddRange(Directory.GetFiles(ArtRoot, "*.jpg", SearchOption.AllDirectories));
            foreach (var fullPath in paths)
            {
                var path = fullPath.Replace('\\', '/');
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                    continue;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                var isPng = path.EndsWith(".png");
                var needsImport = settings.textureType != TextureImporterType.Sprite ||
                    settings.spriteMode != (int)SpriteImportMode.Single ||
                    settings.spriteMeshType != SpriteMeshType.FullRect ||
                    settings.mipmapEnabled ||
                    settings.alphaIsTransparency != isPng;
                if (!needsImport)
                    continue;

                settings.textureType = TextureImporterType.Sprite;
                settings.spriteMode = (int)SpriteImportMode.Single;
                settings.spritePixelsPerUnit = 100f;
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.mipmapEnabled = false;
                settings.alphaIsTransparency = isPng;
                settings.filterMode = FilterMode.Bilinear;
                settings.wrapMode = TextureWrapMode.Clamp;
                importer.SetTextureSettings(settings);
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.SaveAndReimport();
            }
        }

        private static void CreateSceneIfNeeded()
        {
            if (File.Exists(ScenePath))
                return;

            var previousScene = SceneManager.GetActiveScene();
            var useSingleScene = string.IsNullOrEmpty(previousScene.path);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                useSingleScene ? NewSceneMode.Single : NewSceneMode.Additive);
            if (!useSingleScene)
                SceneManager.SetActiveScene(scene);

            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5.4f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 50f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.04f, 0.08f, 0.13f, 1f);
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            cameraObject.AddComponent<AudioListener>();

            new GameObject("TowerDefenseBattle").AddComponent<TowerDefenseBattle>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            if (!useSingleScene)
            {
                if (previousScene.IsValid())
                    SceneManager.SetActiveScene(previousScene);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void AddSceneToBuildSettings()
        {
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (scene.path == ScenePath)
                    return;
            }
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
