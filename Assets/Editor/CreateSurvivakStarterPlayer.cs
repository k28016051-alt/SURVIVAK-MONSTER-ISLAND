#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>Добавляет базового игрока, камеру и мобильные системы в открытую сцену.</summary>
public static class CreateSurvivakStarterPlayer
{
    [MenuItem("SURVIVAK/Добавить игрока и мобильный интерфейс")]
    public static void Create()
    {
        if (Object.FindFirstObjectByType<ThirdPersonPlayer>() != null)
        {
            EditorUtility.DisplayDialog("SURVIVAK",
                "Игрок уже найден в сцене. Второй игрок не создан.", "OK");
            return;
        }

        EnsureGround();
        EnsureEventSystem();
        Camera camera = EnsureCamera();

        Vector3 spawn = FindSpawnPosition();
        GameObject player = new GameObject("SURVIVAK_Player");
        Undo.RegisterCreatedObjectUndo(player, "Create SURVIVAK player");
        player.transform.position = spawn;
        player.tag = "Player";

        CharacterController controller = player.AddComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = 0.35f;
        controller.center = new Vector3(0f, 0.9f, 0f);
        controller.slopeLimit = 45f;
        controller.stepOffset = 0.3f;

        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        visual.name = "Player_Visual_Blockout";
        visual.transform.SetParent(player.transform, false);
        visual.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        visual.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
        Collider visualCollider = visual.GetComponent<Collider>();
        if (visualCollider != null) Object.DestroyImmediate(visualCollider);

        player.AddComponent<ThirdPersonPlayer>();
        player.AddComponent<Inventory>();
        player.AddComponent<ItemInventory>();
        player.AddComponent<SurvivalNeeds>();
        player.AddComponent<Health>();
        player.AddComponent<OxygenSystem>();
        player.AddComponent<PlayerInteractor>();
        player.AddComponent<PlayerSaveSystem>();
        player.AddComponent<MobilePerformanceSettings>();
        player.AddComponent<PlayerStatusHUD>();
        player.AddComponent<MobileInventoryPanel>();

        FollowCamera follow = camera.GetComponent<FollowCamera>();
        if (follow == null) follow = camera.gameObject.AddComponent<FollowCamera>();
        follow.SetTarget(player.transform);
        camera.transform.position = spawn + new Vector3(0f, 3.5f, -5f);
        camera.transform.rotation = Quaternion.LookRotation(
            player.transform.position + Vector3.up * 1.4f - camera.transform.position);

        Selection.activeGameObject = player;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("SURVIVAK: базовый игрок, камера, HUD, инвентарь и локальные сохранения добавлены. Сохрани сцену и проверь Play Mode.");
    }

    private static void EnsureGround()
    {
        if (Object.FindFirstObjectByType<Terrain>() != null) return;

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "SURVIVAK_Test_Ground";
        ground.transform.position = Vector3.zero;
        ground.transform.localScale = new Vector3(25f, 1f, 25f);
        Undo.RegisterCreatedObjectUndo(ground, "Create SURVIVAK ground");
    }

    private static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;

        GameObject eventSystem = new GameObject("EventSystem",
            typeof(EventSystem), typeof(StandaloneInputModule));
        Undo.RegisterCreatedObjectUndo(eventSystem, "Create EventSystem");
    }

    private static Camera EnsureCamera()
    {
        Camera camera = Camera.main;
        if (camera != null) return camera;

        GameObject cameraObject = new GameObject("Main Camera");
        Undo.RegisterCreatedObjectUndo(cameraObject, "Create Main Camera");
        cameraObject.tag = "MainCamera";
        camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 60f;
        cameraObject.AddComponent<AudioListener>();
        return camera;
    }

    private static Vector3 FindSpawnPosition()
    {
        Terrain terrain = Object.FindFirstObjectByType<Terrain>();
        if (terrain == null) return new Vector3(0f, 0.2f, 0f);

        Vector3 position = terrain.transform.position + new Vector3(
            terrain.terrainData.size.x * 0.5f, 0f,
            terrain.terrainData.size.z * 0.5f);
        position.y = terrain.SampleHeight(position) + terrain.transform.position.y + 0.2f;
        return position;
    }
}
#endif
