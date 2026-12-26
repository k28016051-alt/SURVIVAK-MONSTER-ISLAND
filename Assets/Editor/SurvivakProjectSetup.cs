#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Единая команда сборки стартовой сцены SURVIVAK.
/// Создаёт остров, оформление, сетевых существ, игрока и включает сцену в Build Settings.
/// </summary>
public static class SurvivakProjectSetup
{
    private const string SceneFolder = "Assets/Scenes";
    private const string ScenePath = SceneFolder + "/SURVIVAK_Main.unity";

    [MenuItem("SURVIVAK/СОБРАТЬ ВСЮ ИГРУ (стартовая сцена)")]
    public static void BuildCompleteStarterScene()
    {
        if (!Application.isBatchMode && !EditorUtility.DisplayDialog(
            "SURVIVAK — полная сборка стартовой сцены",
            "Будет создана новая сцена острова и настроены игрок, мобильный интерфейс, сетевые существа и материалы. Текущая открытая сцена будет заменена.",
            "Собрать", "Отмена"))
            return;

        try
        {
            Debug.Log("[SURVIVAK] 1/5 Создание острова...");
            IslandRoadGenerator.Generate();

            Debug.Log("[SURVIVAK] 2/5 Настройка материалов и освещения...");
            IslandPresentationSetup.Apply();

            Debug.Log("[SURVIVAK] 3/6 Создание ресурсов, лута, оружия и экипировки...");
            CreateCreatureLootAssets.CreateAll();
            CreateCombatItems.CreateAll();
            CreateDinosaurGearAssets.CreateAssets();
            CreateUnderwaterCreatures.CreateAll();

            Debug.Log("[SURVIVAK] 4/6 Создание сетевых существ и префабов...");
            CreateSurvivakCreaturePrefabs.CreateAll();

            Debug.Log("[SURVIVAK] 5/6 Создание игрока, камеры, мобильного UI и сетевого менеджера...");
            CreateSurvivakStarterPlayer.Create();

            Debug.Log("[SURVIVAK] 6/6 Сохранение сцены и Build Settings...");
            EnsureFolder("Assets", "Scenes");
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid())
                throw new System.InvalidOperationException("Unity не создала активную сцену.");

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.InvalidOperationException("Не удалось сохранить сцену: " + ScenePath);

            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(x => x.path == ScenePath))
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SURVIVAK] ГОТОВО: " + ScenePath +
                ". Это стартовая процедурная сцена и placeholder-арт; перед релизом нужны Unity compile, тесты и финальные модели.");
            if (!Application.isBatchMode)
                EditorUtility.DisplayDialog("SURVIVAK — готово",
                    "Стартовая сцена сохранена и добавлена в Build Settings:\n" + ScenePath +
                    "\n\nВажно: это процедурный прототип. Unity-компиляция и Android-сборка должны быть проверены отдельно.",
                    "OK");
        }
        catch (System.Exception exception)
        {
            Debug.LogError("[SURVIVAK] Ошибка сборки стартовой сцены: " + exception);
            if (!Application.isBatchMode)
                EditorUtility.DisplayDialog("SURVIVAK — ошибка", exception.Message, "OK");
            throw;
        }
    }

    private static void EnsureFolder(string parent, string child)
    {
        string path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path))
            AssetDatabase.CreateFolder(parent, child);
    }
}
#endif
