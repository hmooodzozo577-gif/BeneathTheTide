using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace BeneathTheTide.EditorTools
{
    /// <summary>
    /// One-click (or batch-mode) generation of the whole game: project settings, placeholder art and audio,
    /// materials, prefabs, all five scenes and the build settings.
    /// Menu: Beneath the Tide / Build Everything.   Batch: -executeMethod BeneathTheTide.EditorTools.ProjectBuilder.BuildAllBatch
    /// </summary>
    public static class ProjectBuilder
    {
        static readonly string[] SceneOrder = { "MainMenu", "Stage1", "Stage2", "Stage3", "Ending" };

        [MenuItem("Beneath the Tide/Build Everything")]
        public static void BuildAll()
        {
            ConfigureProject();
            ArtGenerator.GenerateAll();
            ArtImporter.ApplyAll();
            EditorAssets.CreateMaterials();
            AudioGenerator.GenerateAll();
            ArtAssets.BuildAll();
            PrefabFactory.BuildAll();

            MenuEndingBuilder.BuildMenu();
            Stage1Builder.Build();
            Stage2Builder.Build();
            Stage3Builder.Build();
            MenuEndingBuilder.BuildEnding();
            RegisterScenes();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Beneath the Tide: build complete.");
        }

        [MenuItem("Beneath the Tide/Rebuild Scenes Only")]
        public static void BuildScenesOnly()
        {
            ArtDb.ClearCache();
            EditorAssets.CreateMaterials();
            ArtAssets.BuildAll();
            PrefabFactory.BuildAll();
            MenuEndingBuilder.BuildMenu();
            Stage1Builder.Build();
            Stage2Builder.Build();
            Stage3Builder.Build();
            MenuEndingBuilder.BuildEnding();
            RegisterScenes();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Imports the art package settings, then rebuilds libraries, prefabs and every scene with the final art.</summary>
        [MenuItem("Beneath the Tide/Art/Integrate art package (import + rebuild scenes)")]
        public static void IntegrateArt()
        {
            ArtImporter.ApplyAll();
            ArtGenerator.GenerateCitiesOnly();
            AudioGenerator.GenerateMusicOnly();
            BuildScenesOnly();
            Debug.Log("Beneath the Tide: art package integrated.");
        }

        public static void IntegrateArtBatch() => RunBatch(IntegrateArt);

        public static void BuildAllBatch() => RunBatch(BuildAll);

        public static void BuildScenesBatch() => RunBatch(BuildScenesOnly);

        static void RunBatch(Action action)
        {
            try
            {
                action();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        static void ConfigureProject()
        {
            PlayerSettings.companyName = "Mohammed Ziyad";
            PlayerSettings.productName = "Beneath the Tide";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            Physics2D.gravity = Vector2.zero;
            QualitySettings.vSyncCount = 1;
        }

        static void RegisterScenes()
        {
            var scenes = new EditorBuildSettingsScene[SceneOrder.Length];
            for (int i = 0; i < SceneOrder.Length; i++)
                scenes[i] = new EditorBuildSettingsScene("Assets/Scenes/" + SceneOrder[i] + ".unity", true);
            EditorBuildSettings.scenes = scenes;
        }

        /// <summary>Builds a Windows 64-bit player into Builds/Windows (batch: -executeMethod ...BuildWindowsPlayer).</summary>
        public static void BuildWindowsPlayer()
        {
            try
            {
                string dir = Path.GetFullPath("Builds/Windows");
                Directory.CreateDirectory(dir);
                var options = new BuildPlayerOptions
                {
                    scenes = Array.ConvertAll(EditorBuildSettings.scenes, s => s.path),
                    locationPathName = Path.Combine(dir, "BeneathTheTide.exe"),
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None
                };
                var report = BuildPipeline.BuildPlayer(options);
                Debug.Log("Build result: " + report.summary.result + ", size " + report.summary.totalSize + " bytes, errors " + report.summary.totalErrors);
                EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }
    }
}
