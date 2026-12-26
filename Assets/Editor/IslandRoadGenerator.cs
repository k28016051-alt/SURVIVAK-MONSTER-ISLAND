#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class IslandRoadGenerator
{
    [MenuItem("SURVIVAK/Создать тестовые дороги и бочки")]
    public static void Generate()
    {
        if (!EditorUtility.DisplayDialog("Генератор дорог",
            "Создать тестовую дорогу и бочки со скрапом в новой сцене? Текущая сцена не будет изменена.", "Создать", "Отмена"))
            return;

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        GameObject root = new GameObject("Island_Roads_Blockout");

        Vector3[] points =
        {
            new Vector3(-45f, 0f, -30f),
            new Vector3(-20f, 0f, -8f),
            new Vector3(5f, 0f, 10f),
            new Vector3(28f, 0f, 25f),
            new Vector3(48f, 0f, 45f)
        };

        for (int i = 0; i < points.Length - 1; i++)
            CreateRoadSegment(root.transform, points[i], points[i + 1], i);

        for (int i = 0; i < points.Length - 1; i++)
        {
            Vector3 start = points[i];
            Vector3 end = points[i + 1];
            Vector3 direction = (end - start).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, direction).normalized;
            float length = Vector3.Distance(start, end);

            for (float distance = 7f; distance < length; distance += 13f)
            {
                Vector3 position = Vector3.Lerp(start, end, distance / length) + side * (i % 2 == 0 ? 4.5f : -4.5f);
                CreateBarrel(root.transform, position);
            }
        }

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Temporary_Island_Ground";
        ground.transform.SetParent(root.transform);
        ground.transform.position = new Vector3(0f, -0.15f, 5f);
        ground.transform.localScale = new Vector3(12f, 1f, 12f);

        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Создан серый макет дороги и бочек. Это тестовая геометрия, не финальная карта.");
    }

    private static void CreateRoadSegment(Transform parent, Vector3 start, Vector3 end, int index)
    {
        Vector3 midpoint = (start + end) * 0.5f;
        Vector3 direction = end - start;
        GameObject road = GameObject.CreatePrimitive(PrimitiveType.Cube);
        road.name = "Road_Segment_" + (index + 1);
        road.transform.SetParent(parent);
        road.transform.position = midpoint + Vector3.down * 0.02f;
        road.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        road.transform.localScale = new Vector3(7f, 0.2f, direction.magnitude + 1f);
    }

    private static void CreateBarrel(Transform parent, Vector3 position)
    {
        GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        barrel.name = "Scrap_Barrel";
        barrel.transform.SetParent(parent);
        barrel.transform.position = position + Vector3.up * 0.8f;
        barrel.transform.localScale = new Vector3(0.75f, 0.8f, 0.75f);
        barrel.AddComponent<ScrapBarrel>();
    }
}
#endif