#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>Проверяет открытую сцену SURVIVAK и выводит список найденных проблем.</summary>
public static class ProjectValidationReport
{
    [MenuItem("SURVIVAK/Проверить тестовую сцену")]
    public static void Validate()
    {
        List<string> errors = new List<string>();
        List<string> warnings = new List<string>();
        List<string> passed = new List<string>();

        Check(Object.FindFirstObjectByType<Terrain>() != null,
            "Terrain острова найден", "Не найден Terrain. Сначала создай остров.", errors, passed);
        Check(Object.FindFirstObjectByType<ThirdPersonPlayer>() != null,
            "Игрок ThirdPersonPlayer найден", "Не найден игрок. Используй «Добавить игрока и мобильный интерфейс».", errors, passed);
        Check(Camera.main != null,
            "Камера MainCamera найдена", "Не найдена камера с тегом MainCamera.", errors, passed);
        Check(Object.FindFirstObjectByType<EventSystem>() != null,
            "EventSystem найден", "Не найден EventSystem: мобильные UI-кнопки могут не работать.", warnings, passed);

        Check(Object.FindFirstObjectByType<Inventory>() != null,
            "Inventory найден", "На игроке отсутствует Inventory.", errors, passed);
        Check(Object.FindFirstObjectByType<ItemInventory>() != null,
            "ItemInventory найден", "На игроке отсутствует ItemInventory.", errors, passed);
        Check(Object.FindFirstObjectByType<SurvivalNeeds>() != null,
            "SurvivalNeeds найден", "Не найдена система голода и жажды.", warnings, passed);
        Check(Object.FindFirstObjectByType<Health>() != null,
            "Health найден", "Не найдена система здоровья.", errors, passed);
        Check(Object.FindFirstObjectByType<PlayerSaveSystem>() != null,
            "PlayerSaveSystem найден", "Не найдена система локального сохранения игрока.", warnings, passed);
        Check(Object.FindFirstObjectByType<PetSaveSystem>() != null,
            "PetSaveSystem найден", "Не найдена система сохранения прирученных существ.", warnings, passed);
        Check(Object.FindFirstObjectByType<WorldSaveSystem>() != null,
            "WorldSaveSystem найден", "Не найдена система сохранения мира.", warnings, passed);

        GameObject mobileCanvas = GameObject.Find("SURVIVAK_MobileControls");
        Check(mobileCanvas != null,
            "Мобильный Canvas найден", "Не найден SURVIVAK_MobileControls. Создай мобильный интерфейс.", warnings, passed);

        int creatureZones = Object.FindObjectsByType<CreatureSpawnZone>(FindObjectsSortMode.None).Length;
        int bossZones = Object.FindObjectsByType<BossSpawnZone>(FindObjectsSortMode.None).Length;
        if (creatureZones > 0) passed.Add("Зоны обычных существ: " + creatureZones);
        else warnings.Add("Не настроены CreatureSpawnZone. Дикие существа не будут появляться через эти зоны.");
        if (bossZones > 0) passed.Add("Зоны боссов: " + bossZones);
        else warnings.Add("Не настроены BossSpawnZone. Боссы автоматически появляться не будут.");

        int missingScripts = CountMissingScripts(SceneManager.GetActiveScene());
        if (missingScripts == 0) passed.Add("Отсутствующие компоненты не обнаружены");
        else errors.Add("Найдено отсутствующих компонентов (Missing Script): " + missingScripts);

        StringBuilder report = new StringBuilder();
        report.AppendLine("SURVIVAK — ПРОВЕРКА СЦЕНЫ");
        report.AppendLine("Сцена: " + SceneManager.GetActiveScene().name);
        report.AppendLine();
        AppendSection(report, "ГОТОВО", passed);
        AppendSection(report, "ПРЕДУПРЕЖДЕНИЯ", warnings);
        AppendSection(report, "ОШИБКИ", errors);
        report.AppendLine();
        report.AppendLine("Проверка анализирует состав открытой сцены, но не заменяет запуск Play Mode, проверку Console и сборку Android.");

        string result = report.ToString();
        Debug.Log(result);
        EditorUtility.DisplayDialog("SURVIVAK — проверка сцены",
            "Готово: " + passed.Count + "\nПредупреждения: " + warnings.Count +
            "\nОшибки: " + errors.Count + "\n\nПодробный отчёт записан в Unity Console.",
            "OK");
    }

    private static void Check(bool condition, string success, string problem,
        List<string> problems, List<string> passed)
    {
        if (condition) passed.Add(success);
        else problems.Add(problem);
    }

    private static int CountMissingScripts(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded) return 0;
        int count = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Component[] components = root.GetComponentsInChildren<Component>(true);
            foreach (Component component in components)
                if (component == null) count++;
        }
        return count;
    }

    private static void AppendSection(StringBuilder report, string title, List<string> items)
    {
        report.AppendLine(title + ":");
        if (items.Count == 0) report.AppendLine("  Нет");
        foreach (string item in items) report.AppendLine("  • " + item);
        report.AppendLine();
    }
}
#endif
