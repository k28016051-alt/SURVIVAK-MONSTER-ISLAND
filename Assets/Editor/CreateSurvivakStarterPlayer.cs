#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEditor.Events;
using UnityEngine.SceneManagement;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;

/// <summary>Добавляет базового игрока, камеру и мобильные системы в открытую сцену.</summary>
public static class CreateSurvivakStarterPlayer
{
    [MenuItem("SURVIVAK/Добавить игрока и мобильный интерфейс")]
    public static void Create()
    {
        ThirdPersonPlayer existingPlayer = Object.FindFirstObjectByType<ThirdPersonPlayer>();
        if (existingPlayer != null)
        {
            EnsureNetworkManager();
            CreateNetworkPlayerPrefab(existingPlayer.gameObject);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("SURVIVAK",
                "Существующий игрок обновлён: сетевой Player Prefab создан и назначен. Второй игрок не создан.", "OK");
            return;
        }

        EnsureGround();
        EnsureEventSystem();
        EnsureNetworkManager();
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

        player.AddComponent<PvPPlayerIdentity>();
        player.AddComponent<AntiCheatMonitor>();
        // Кланы хранятся единым серверным компонентом на NetworkManager.
        player.AddComponent<PvPPlayerStats>();
        player.AddComponent<PvPKillFeed>();
        player.AddComponent<ThirdPersonPlayer>();
        player.AddComponent<Inventory>();
        player.AddComponent<ItemInventory>();
        player.AddComponent<SurvivalNeeds>();
        player.AddComponent<Health>();
        player.AddComponent<OxygenSystem>();
        player.AddComponent<PlayerInteractor>();
        player.AddComponent<PlayerSaveSystem>();
        player.AddComponent<PetSaveSystem>();
        player.AddComponent<WorldSaveSystem>();
        player.AddComponent<MobilePerformanceSettings>();
        player.AddComponent<PlayerStatusHUD>();
        player.AddComponent<RaidWindowHUD>();
        player.AddComponent<MobileInventoryPanel>();
        player.AddComponent<PlayerChatManager>();
        player.AddComponent<PlayerChatPanel>();
        player.AddComponent<WeaponCombatController>();
        player.AddComponent<CombatArmor>();
        player.AddComponent<MobileCombatPanel>();
        player.AddComponent<BuildSystem>();
        player.AddComponent<ServerBrowserManager>();
        player.AddComponent<ServerBrowserPanel>();
        player.AddComponent<PvPNetworkPanel>();

        FollowCamera follow = camera.GetComponent<FollowCamera>();
        if (follow == null) follow = camera.gameObject.AddComponent<FollowCamera>();
        follow.SetTarget(player.transform);
        camera.transform.position = spawn + new Vector3(0f, 3.5f, -5f);
        camera.transform.rotation = Quaternion.LookRotation(
            player.transform.position + Vector3.up * 1.4f - camera.transform.position);

        CreateMobileControls(player.transform, camera, player.GetComponent<ThirdPersonPlayer>(),
            player.GetComponent<PlayerInteractor>(), player.GetComponent<MobileInventoryPanel>(),
            player.GetComponent<PlayerChatPanel>(), player.GetComponent<ServerBrowserPanel>());

        CreateNetworkPlayerPrefab(player);

        Selection.activeGameObject = player;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("SURVIVAK: базовый игрок, камера, HUD, инвентарь и локальные сохранения добавлены. Сохрани сцену и проверь Play Mode.");
    }


    private static void CreateMobileControls(Transform player, Camera camera,
        ThirdPersonPlayer movement, PlayerInteractor interactor, MobileInventoryPanel inventory,
        PlayerChatPanel chat, ServerBrowserPanel serverBrowser)
    {
        GameObject canvasObject = new GameObject("SURVIVAK_MobileControls",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject root = new GameObject("MobileControlsRoot", typeof(RectTransform));
        root.transform.SetParent(canvasObject.transform, false);
        root.AddComponent<MobileControlLayout>();

        GameObject joystick = CreateImage(root.transform, "Joystick_Area",
            new Vector2(0f, 0f), new Vector2(145f, 135f), new Vector2(260f, 260f),
            new Color(0.05f, 0.08f, 0.1f, 0.38f));
        RectTransform joystickRect = joystick.GetComponent<RectTransform>();
        GameObject handle = CreateImage(joystick.transform, "Joystick_Handle",
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(112f, 112f),
            new Color(0.55f, 0.72f, 0.78f, 0.72f));
        MobileJoystick joystickInput = joystick.AddComponent<MobileJoystick>();
        joystickInput.Configure(joystickRect, handle.GetComponent<RectTransform>(), movement);

        CreateActionButton(root.transform, "ПРЫЖОК", new Vector2(1f, 0f),
            new Vector2(-135f, 130f), new Vector2(165f, 82f), movement.Jump);
        CreateActionButton(root.transform, "ПРИСЕСТЬ", new Vector2(1f, 0f),
            new Vector2(-315f, 130f), new Vector2(165f, 82f), movement.ToggleCrouch);
        CreateActionButton(root.transform, "ВЗАИМОДЕЙСТВИЕ", new Vector2(1f, 0f),
            new Vector2(-135f, 230f), new Vector2(165f, 82f), interactor.Interact);
        CreateActionButton(root.transform, "АТАКА", new Vector2(1f, 0f),
            new Vector2(-315f, 230f), new Vector2(165f, 82f), interactor.Attack);
        if (inventory != null)
            CreateActionButton(root.transform, "ИНВЕНТАРЬ", new Vector2(1f, 0f),
                new Vector2(-135f, 330f), new Vector2(165f, 82f), inventory.TogglePanel);
        if (chat != null)
            CreateActionButton(root.transform, "ЧАТ", new Vector2(1f, 0f),
                new Vector2(-135f, 430f), new Vector2(165f, 82f), chat.TogglePanel);
        if (serverBrowser != null)
            CreateActionButton(root.transform, "СЕРВЕРЫ", new Vector2(1f, 0f),
                new Vector2(-315f, 430f), new Vector2(165f, 82f), serverBrowser.TogglePanel);

        CreateHoldButton(root.transform, "ВСПЛЫТЬ", new Vector2(1f, 0f),
            new Vector2(-315f, 330f), new Vector2(165f, 82f), movement, true);
        CreateHoldButton(root.transform, "ПОГРУЗИТЬСЯ", new Vector2(1f, 0f),
            new Vector2(-495f, 330f), new Vector2(165f, 82f), movement, false);
    }

    private static GameObject CreateImage(Transform parent, string objectName,
        Vector2 anchor, Vector2 position, Vector2 size, Color color)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        go.GetComponent<Image>().color = color;
        return go;
    }

    private static void CreateActionButton(Transform parent, string caption,
        Vector2 anchor, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
    {
        GameObject go = CreateImage(parent, caption, anchor, position, size,
            new Color(0.08f, 0.2f, 0.27f, 0.78f));
        Button button = go.AddComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();
        UnityEventTools.AddPersistentListener(button.onClick, action);

        GameObject label = new GameObject("Label", typeof(RectTransform), typeof(Text));
        label.transform.SetParent(go.transform, false);
        RectTransform rect = label.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(5f, 4f);
        rect.offsetMax = new Vector2(-5f, -4f);
        Text text = label.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = 17;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.text = caption;
        text.raycastTarget = false;
    }

    private static void CreateHoldButton(Transform parent, string caption,
        Vector2 anchor, Vector2 position, Vector2 size, ThirdPersonPlayer player, bool swimUp)
    {
        GameObject go = CreateImage(parent, caption, anchor, position, size,
            new Color(0.04f, 0.3f, 0.42f, 0.78f));
        go.AddComponent<MobileSwimButton>().Configure(player, swimUp);

        GameObject label = new GameObject("Label", typeof(RectTransform), typeof(Text));
        label.transform.SetParent(go.transform, false);
        RectTransform rect = label.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(5f, 4f);
        rect.offsetMax = new Vector2(-5f, -4f);
        Text text = label.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = 17;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.text = caption;
        text.raycastTarget = false;
    }


    private static T EnsureComponent<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        return component != null ? component : target.AddComponent<T>();
    }

    private static void CreateNetworkPlayerPrefab(GameObject scenePlayer)
    {
        EnsureComponent<CharacterController>(scenePlayer);
        EnsureComponent<PvPPlayerIdentity>(scenePlayer);
        EnsureComponent<Inventory>(scenePlayer);
        EnsureComponent<ItemInventory>(scenePlayer);
        EnsureComponent<SurvivalNeeds>(scenePlayer);
        EnsureComponent<Health>(scenePlayer);
        EnsureComponent<WeaponCombatController>(scenePlayer);
        EnsureComponent<CombatArmor>(scenePlayer);
        EnsureComponent<MobileCombatPanel>(scenePlayer);
        EnsureComponent<BuildSystem>(scenePlayer);

        if (scenePlayer.GetComponent<NetworkObject>() == null)
            scenePlayer.AddComponent<NetworkObject>();
        if (scenePlayer.GetComponent<NetworkTransform>() == null)
            scenePlayer.AddComponent<NetworkTransform>();
        if (scenePlayer.GetComponent<NetworkPlayerAuthority>() == null)
            scenePlayer.AddComponent<NetworkPlayerAuthority>();
        if (scenePlayer.GetComponent<NetworkItemInventorySync>() == null)
            scenePlayer.AddComponent<NetworkItemInventorySync>();
        if (scenePlayer.GetComponent<NetworkResourceInventorySync>() == null)
            scenePlayer.AddComponent<NetworkResourceInventorySync>();
        if (scenePlayer.GetComponent<NetworkGameplayCommands>() == null)
            scenePlayer.AddComponent<NetworkGameplayCommands>();
        if (scenePlayer.GetComponent<NetworkCreatureCommands>() == null)
            scenePlayer.AddComponent<NetworkCreatureCommands>();
        if (scenePlayer.GetComponent<NetworkBuildingCommands>() == null)
            scenePlayer.AddComponent<NetworkBuildingCommands>();
        if (scenePlayer.GetComponent<NetworkDinosaurTamingCommands>() == null)
            scenePlayer.AddComponent<NetworkDinosaurTamingCommands>();
        if (scenePlayer.GetComponent<NetworkClanCommands>() == null)
            scenePlayer.AddComponent<NetworkClanCommands>();
        if (scenePlayer.GetComponent<NetworkClanPanel>() == null)
            scenePlayer.AddComponent<NetworkClanPanel>();
        ClanSystem localClanSystem = scenePlayer.GetComponent<ClanSystem>();
        if (localClanSystem != null) Object.DestroyImmediate(localClanSystem);
        if (scenePlayer.GetComponent<NetworkBuildCommand>() == null)
            scenePlayer.AddComponent<NetworkBuildCommand>();
        if (scenePlayer.GetComponent<NetworkWeaponAuthority>() == null)
            scenePlayer.AddComponent<NetworkWeaponAuthority>();
        if (scenePlayer.GetComponent<NetworkPlayerPersistence>() == null)
            scenePlayer.AddComponent<NetworkPlayerPersistence>();

        string folder = "Assets/Prefabs";
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets", "Prefabs");

        GameObject droppedPrefab = EnsureNetworkDropPrefab(folder);
        GameObject rocketPrefab = EnsureNetworkRocketPrefab(folder);
        GameObject c4Prefab = EnsureNetworkC4Prefab(folder);
        GameObject[,] buildPrefabs = EnsureNetworkBuildPrefabs(folder);

        BuildSystem sceneBuildSystem = scenePlayer.GetComponent<BuildSystem>();
        if (sceneBuildSystem != null)
        {
            SerializedObject sceneBuildData = new SerializedObject(sceneBuildSystem);
            AssignBuildPrefabArrays(sceneBuildData, buildPrefabs);
            sceneBuildData.ApplyModifiedPropertiesWithoutUndo();
        }

        string path = folder + "/SURVIVAK_Player.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(scenePlayer, path);
        if (prefab == null)
        {
            Debug.LogError("SURVIVAK: не удалось создать сетевой Player Prefab.");
            return;
        }

        InventoryItemData[] items = AssetDatabase.FindAssets("t:InventoryItemData")
            .Select(guid => AssetDatabase.LoadAssetAtPath<InventoryItemData>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(item => item != null).ToArray();
        CombatItemData[] weapons = AssetDatabase.FindAssets("t:CombatItemData")
            .Select(guid => AssetDatabase.LoadAssetAtPath<CombatItemData>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(item => item != null).ToArray();

        DroppedItemPickup droppedPickup = droppedPrefab.GetComponent<DroppedItemPickup>();
        if (droppedPickup != null)
        {
            SerializedObject droppedData = new SerializedObject(droppedPickup);
            SerializedProperty droppedCatalog = droppedData.FindProperty("itemCatalog");
            droppedCatalog.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
                droppedCatalog.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            droppedData.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SavePrefabAsset(droppedPrefab);
        }

        NetworkBuildCommand buildCommand = prefab.GetComponent<NetworkBuildCommand>();
        if (buildCommand != null)
        {
            SerializedObject serialized = new SerializedObject(buildCommand);
            AssignBuildPrefabArrays(serialized, buildPrefabs);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        BuildSystem buildSystem = prefab.GetComponent<BuildSystem>();
        if (buildSystem != null)
        {
            SerializedObject serialized = new SerializedObject(buildSystem);
            AssignBuildPrefabArrays(serialized, buildPrefabs);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        NetworkItemInventorySync itemSync = prefab.GetComponent<NetworkItemInventorySync>();
        if (itemSync != null)
        {
            SerializedObject serialized = new SerializedObject(itemSync);
            serialized.FindProperty("droppedItemPrefab").objectReferenceValue = droppedPrefab;
            serialized.FindProperty("itemCatalog").arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
                serialized.FindProperty("itemCatalog").GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        NetworkPlayerPersistence playerPersistence = prefab.GetComponent<NetworkPlayerPersistence>();
        if (playerPersistence != null)
        {
            SerializedObject serialized = new SerializedObject(playerPersistence);
            SerializedProperty catalog = serialized.FindProperty("itemCatalog");
            catalog.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
                catalog.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        NetworkWeaponAuthority weaponSync = prefab.GetComponent<NetworkWeaponAuthority>();
        if (weaponSync != null)
        {
            SerializedObject serialized = new SerializedObject(weaponSync);
            serialized.FindProperty("networkRocketPrefab").objectReferenceValue = rocketPrefab;
            serialized.FindProperty("networkC4Prefab").objectReferenceValue = c4Prefab;
            serialized.FindProperty("weaponCatalog").arraySize = weapons.Length;
            for (int i = 0; i < weapons.Length; i++)
                serialized.FindProperty("weaponCatalog").GetArrayElementAtIndex(i).objectReferenceValue = weapons[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        Health prefabHealth = prefab.GetComponent<Health>();
        if (prefabHealth != null)
        {
            SerializedObject serialized = new SerializedObject(prefabHealth);
            serialized.FindProperty("droppedItemPrefab").objectReferenceValue = droppedPrefab;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        NetworkManager manager = Object.FindFirstObjectByType<NetworkManager>();
        if (manager != null)
        {
            if (manager.GetComponent<ClanSystem>() == null)
                manager.gameObject.AddComponent<ClanSystem>();
            manager.NetworkConfig.PlayerPrefab = prefab;
            NetworkPrefabRegistry registry = manager.GetComponent<NetworkPrefabRegistry>();
            if (registry == null) registry = manager.gameObject.AddComponent<NetworkPrefabRegistry>();
            GameObject[] registeredPrefabs = new GameObject[27];
            registeredPrefabs[0] = droppedPrefab;
            registeredPrefabs[1] = rocketPrefab;
            registeredPrefabs[2] = c4Prefab;
            int prefabIndex = 3;
            for (int piece = 0; piece < 6; piece++)
                for (int tier = 0; tier < 4; tier++)
                    registeredPrefabs[prefabIndex++] = buildPrefabs[piece, tier];
            GameObject[] additionalNetworkPrefabs = AssetDatabase.FindAssets("t:Prefab")
                .Select(guid => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(asset => asset != null && asset != prefab && asset.GetComponent<NetworkObject>() != null)
                .ToArray();
            registeredPrefabs = registeredPrefabs.Concat(additionalNetworkPrefabs).Where(asset => asset != null).Distinct().ToArray();
            SerializedObject registryData = new SerializedObject(registry);
            SerializedProperty prefabArray = registryData.FindProperty("prefabs");
            prefabArray.arraySize = registeredPrefabs.Length;
            for (int i = 0; i < registeredPrefabs.Length; i++)
                prefabArray.GetArrayElementAtIndex(i).objectReferenceValue = registeredPrefabs[i];
            registryData.ApplyModifiedPropertiesWithoutUndo();

            ServerWorldPersistence worldPersistence = manager.GetComponent<ServerWorldPersistence>();
            if (worldPersistence == null) worldPersistence = manager.gameObject.AddComponent<ServerWorldPersistence>();
            SerializedObject worldData = new SerializedObject(worldPersistence);
            SerializedProperty buildingEntries = worldData.FindProperty("buildingPrefabs");
            buildingEntries.arraySize = 24;
            int buildingIndex = 0;
            for (int piece = 0; piece < 6; piece++)
            for (int tier = 0; tier < 4; tier++)
            {
                SerializedProperty entry = buildingEntries.GetArrayElementAtIndex(buildingIndex++);
                entry.FindPropertyRelative("key").stringValue = buildPrefabs[piece, tier].name;
                entry.FindPropertyRelative("prefab").objectReferenceValue = buildPrefabs[piece, tier];
            }
            worldData.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(worldPersistence);
            EditorUtility.SetDirty(manager);
        }
        EditorUtility.SetDirty(prefab);

        // The scene preview player stays offline; only the prefab asset is spawned by Netcode.
        Object.DestroyImmediate(scenePlayer.GetComponent<NetworkPlayerPersistence>());
        Object.DestroyImmediate(scenePlayer.GetComponent<NetworkClanPanel>());
        Object.DestroyImmediate(scenePlayer.GetComponent<NetworkClanCommands>());
        Object.DestroyImmediate(scenePlayer.GetComponent<NetworkBuildingCommands>());
        Object.DestroyImmediate(scenePlayer.GetComponent<NetworkDinosaurTamingCommands>());
        Object.DestroyImmediate(scenePlayer.GetComponent<PvPPlayerIdentity>());
        Object.DestroyImmediate(scenePlayer.GetComponent<PlayerChatManager>());
        Object.DestroyImmediate(scenePlayer.GetComponent<NetworkWeaponAuthority>());
        Object.DestroyImmediate(scenePlayer.GetComponent<NetworkBuildCommand>());
        Object.DestroyImmediate(scenePlayer.GetComponent<NetworkGameplayCommands>());
        Object.DestroyImmediate(scenePlayer.GetComponent<NetworkCreatureCommands>());
        Object.DestroyImmediate(scenePlayer.GetComponent<NetworkResourceInventorySync>());
        Object.DestroyImmediate(scenePlayer.GetComponent<NetworkItemInventorySync>());
        Object.DestroyImmediate(scenePlayer.GetComponent<NetworkPlayerAuthority>());
        Object.DestroyImmediate(scenePlayer.GetComponent<NetworkTransform>());
        Object.DestroyImmediate(scenePlayer.GetComponent<NetworkObject>());

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SURVIVAK: создан Assets/Prefabs/SURVIVAK_Player.prefab с сетевыми компонентами и каталогами предметов. Player Prefab назначен в NetworkManager.");
    }

    private static void AssignBuildPrefabArrays(SerializedObject serialized, GameObject[,] prefabs)
    {
        string[] fields = { "foundationPrefabs", "ceilingPrefabs", "halfWallPrefabs", "roofPrefabs", "wallPrefabs", "stairsPrefabs" };
        for (int piece = 0; piece < fields.Length; piece++)
        {
            SerializedProperty array = serialized.FindProperty(fields[piece]);
            if (array == null) continue;
            array.arraySize = 4;
            for (int tier = 0; tier < 4; tier++)
                array.GetArrayElementAtIndex(tier).objectReferenceValue = prefabs[piece, tier];
        }
    }

    private static GameObject[,] EnsureNetworkBuildPrefabs(string folder)
    {
        string buildFolder = folder + "/Building";
        if (!AssetDatabase.IsValidFolder(buildFolder))
            AssetDatabase.CreateFolder(folder, "Building");
        GameObject[,] result = new GameObject[6, 4];
        Vector3[] scales =
        {
            new Vector3(4f, 0.25f, 4f),
            new Vector3(4f, 0.2f, 4f),
            new Vector3(4f, 1.5f, 0.25f),
            new Vector3(4f, 0.2f, 4f),
            new Vector3(4f, 3f, 0.25f),
            new Vector3(4f, 0.25f, 1.5f)
        };
        string[] pieceNames = { "Foundation", "Ceiling", "HalfWall", "Roof", "Wall", "Stairs" };
        string[] tierNames = { "Wood", "Stone", "Metal", "HighQualityMetal" };
        for (int piece = 0; piece < 6; piece++)
        for (int tier = 0; tier < 4; tier++)
        {
            string path = buildFolder + "/" + pieceNames[piece] + "_" + tierNames[tier] + ".prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = pieceNames[piece] + "_" + tierNames[tier];
                go.transform.localScale = scales[piece];
                BuildableStructure marker = go.AddComponent<BuildableStructure>();
                marker.SetData((BuildableStructure.PieceType)piece, (BuildableStructure.MaterialTier)tier);
                go.AddComponent<NetworkObject>();
                go.AddComponent<NetworkTransform>();
                go.AddComponent<BuildingSaveIdentity>().Configure(go.name, string.Empty);
                go.AddComponent<CombatStructureHealth>();
                prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
                Object.DestroyImmediate(go);
            }
            result[piece, tier] = prefab;
        }
        return result;
    }

    private static GameObject EnsureNetworkDropPrefab(string folder)
    {
        const string path = "Assets/Prefabs/SURVIVAK_DroppedItem.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "SURVIVAK_DroppedItem";
        go.transform.localScale = Vector3.one * 0.35f;
        go.AddComponent<Rigidbody>().isKinematic = true;
        go.AddComponent<NetworkObject>();
        go.AddComponent<NetworkTransform>();
        go.AddComponent<DroppedItemPickup>();
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return saved;
    }

    private static GameObject EnsureNetworkRocketPrefab(string folder)
    {
        const string path = "Assets/Prefabs/SURVIVAK_NetworkRocket.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "SURVIVAK_NetworkRocket";
        go.transform.localScale = Vector3.one * 0.28f;
        go.AddComponent<Rigidbody>();
        go.AddComponent<NetworkObject>();
        go.AddComponent<NetworkTransform>();
        go.AddComponent<RocketProjectile>();
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return saved;
    }

    private static GameObject EnsureNetworkC4Prefab(string folder)
    {
        const string path = "Assets/Prefabs/SURVIVAK_NetworkC4.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "SURVIVAK_NetworkC4";
        go.transform.localScale = new Vector3(0.35f, 0.18f, 0.35f);
        go.AddComponent<NetworkObject>();
        go.AddComponent<NetworkTransform>();
        go.AddComponent<TimedCombatExplosive>();
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return saved;
    }

    private static void EnsureNetworkManager()
    {
        NetworkManager manager = Object.FindFirstObjectByType<NetworkManager>();
        if (manager == null)
        {
            GameObject networkObject = new GameObject("SURVIVAK_NetworkManager");
            Undo.RegisterCreatedObjectUndo(networkObject, "Create SURVIVAK Network Manager");
            manager = networkObject.AddComponent<NetworkManager>();
            UnityTransport transport = networkObject.AddComponent<UnityTransport>();
            manager.NetworkConfig.NetworkTransport = transport;
            networkObject.AddComponent<PvPNetworkSession>();
        }

        // ClanSystem must live on the server's NetworkManager, not on each player prefab.
        if (manager.GetComponent<ClanSystem>() == null)
            manager.gameObject.AddComponent<ClanSystem>();
        Debug.Log("SURVIVAK: NetworkManager, UnityTransport, PvPNetworkSession и серверный ClanSystem готовы. Player Prefab назначается генератором.");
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
