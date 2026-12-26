#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Создаёт стартовую сцену и собирает Android AAB или Linux Dedicated Server в CI.</summary>
public static class SurvivakBuildBootstrap
{
    public static void Build()
    {
        try
        {
            Debug.Log("SURVIVAK CI: создаём игровые данные и стартовую сцену.");
            CreateCreatureLootAssets.CreateAll();
            CreateCombatItems.CreateAll();
            CreateDinosaurGearAssets.CreateAssets();

            IslandRoadGenerator.Generate();
            IslandPresentationSetup.Apply();
            CreateUnderwaterCreatures.CreateAll();
            CreateSurvivakCreaturePrefabs.CreateAll();
            CreateSurvivakStarterPlayer.Create();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            const string sceneFolder = "Assets/Scenes";
            if (!AssetDatabase.IsValidFolder(sceneFolder))
                AssetDatabase.CreateFolder("Assets", "Scenes");
            const string scenePath = sceneFolder + "/SURVIVAK_Main.unity";
            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), scenePath))
                throw new Exception("Не удалось сохранить SURVIVAK_Main.unity");

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(scenePath, true)
            };

            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
            string outputPath;
            if (target == BuildTarget.Android)
            {
                EditorUserBuildSettings.buildAppBundle = true;
                EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
                outputPath = "build/Android/SURVIVAK.aab";
            }
            else if (target == BuildTarget.StandaloneLinux64)
            {
                EditorUserBuildSettings.standaloneBuildSubtarget = StandaloneBuildSubtarget.Server;
                outputPath = "build/StandaloneLinux64/SURVIVAK-Server.x86_64";
            }
            else
            {
                throw new Exception("Неподдерживаемая цель сборки: " + target +
                    ". Используй Android или StandaloneLinux64.");
            }

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { scenePath },
                locationPathName = outputPath,
                target = target,
                options = BuildOptions.None
            };
            if (target == BuildTarget.StandaloneLinux64)
                options.subtarget = (int)StandaloneBuildSubtarget.Server;

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Unity build завершился со статусом " + report.summary.result +
                    ", ошибок: " + report.summary.totalErrors);
            Debug.Log("SURVIVAK CI: сборка готова: " + outputPath +
                ", размер: " + report.summary.totalSize + " байт.");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorApplication.Exit(1);
            throw;
        }
    }
}
#endif
