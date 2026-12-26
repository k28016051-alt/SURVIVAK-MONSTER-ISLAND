#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;
using Unity.Netcode.Components;

/// <summary>Создаёт сетевые blockout-префабы босса, яйца и приручаемого медведя.</summary>
public static class CreateSurvivakCreaturePrefabs
{
    [MenuItem("SURVIVAK/Создать Годзиллу, яйцо и медведя")]
    public static void CreateAll()
    {
        EnsureFolder("Assets/Prefabs");
        EnsureFolder("Assets/Prefabs/Creatures");
        EnsureFolder("Assets/Data");
        EnsureFolder("Assets/Data/Items");

        InventoryItemData meat = CreateFoodItem("Assets/Data/Items/SURVIVAK_RawMeat.asset", "Сырое мясо", 12f);
        InventoryItemData fish = CreateFoodItem("Assets/Data/Items/SURVIVAK_RawFish.asset", "Сырая рыба", 15f);
        GameObject hatchling = CreateCreature("Assets/Prefabs/Creatures/SURVIVAK_Godzilla_Hatchling.prefab",
            "Godzilla_Hatchling", PrimitiveType.Capsule, new Vector3(1.2f, 1.8f, 1.2f), 500f, 0f, false);
        GameObject godzilla = CreateCreature("Assets/Prefabs/Creatures/SURVIVAK_Godzilla_Boss.prefab",
            "Godzilla_Boss", PrimitiveType.Capsule, new Vector3(3.2f, 5f, 3.2f), 6000f, 0f, true);
        GameObject egg = CreateEgg("Assets/Prefabs/Creatures/SURVIVAK_Godzilla_Egg.prefab", hatchling);
        GameObject bear = CreateBear("Assets/Prefabs/Creatures/SURVIVAK_Bear.prefab", meat, fish);

        RegisterWithSceneNetworkManager(new[] { hatchling, godzilla, egg, bear });
        CreateSceneSpawns(godzilla, egg, bear);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.Refresh();
        if (!Application.isBatchMode)
            EditorUtility.DisplayDialog("SURVIVAK",
                "Созданы сетевые префабы, зона появления Годзиллы, яйцо в гнезде и зона появления медведей. Годзилла использует атомное дыхание, хвост, топот и рёв; медведя можно оглушить и приручить мясом или рыбой.",
                "OK");
    }

    private static void CreateSceneSpawns(GameObject godzilla, GameObject eggPrefab, GameObject bear)
    {
        Vector3 bossPosition = new Vector3(55f, 0f, 55f);
        Terrain terrain = Object.FindFirstObjectByType<Terrain>();
        if (terrain != null) bossPosition.y = terrain.SampleHeight(bossPosition) + terrain.transform.position.y;

        GameObject bossZoneObject = GameObject.Find("SURVIVAK_Godzilla_SpawnZone");
        if (bossZoneObject == null) bossZoneObject = new GameObject("SURVIVAK_Godzilla_SpawnZone");
        bossZoneObject.transform.position = bossPosition;
        BossSpawnZone bossZone = bossZoneObject.GetComponent<BossSpawnZone>();
        if (bossZone == null) bossZone = bossZoneObject.AddComponent<BossSpawnZone>();
        bossZone.Configure(godzilla, false, 300f, 10f);

        GameObject eggObject = GameObject.Find("SURVIVAK_Godzilla_Egg_Nest");
        if (eggObject == null)
        {
            eggObject = PrefabUtility.InstantiatePrefab(eggPrefab, SceneManager.GetActiveScene()) as GameObject;
            if (eggObject != null) eggObject.name = "SURVIVAK_Godzilla_Egg_Nest";
        }
        if (eggObject != null)
        {
            Vector3 eggPosition = bossPosition + new Vector3(7f, 1.2f, 5f);
            if (terrain != null) eggPosition.y = terrain.SampleHeight(eggPosition) + terrain.transform.position.y + 1.2f;
            eggObject.transform.SetPositionAndRotation(eggPosition, Quaternion.identity);
        }

        GameObject bearZoneObject = GameObject.Find("SURVIVAK_Bear_SpawnZone");
        if (bearZoneObject == null) bearZoneObject = new GameObject("SURVIVAK_Bear_SpawnZone");
        Vector3 bearPosition = new Vector3(-60f, 0f, -55f);
        if (terrain != null) bearPosition.y = terrain.SampleHeight(bearPosition) + terrain.transform.position.y;
        bearZoneObject.transform.position = bearPosition;
        CreatureSpawnZone bearZone = bearZoneObject.GetComponent<CreatureSpawnZone>();
        if (bearZone == null) bearZone = bearZoneObject.AddComponent<CreatureSpawnZone>();
        bearZone.Configure(CreatureSpawnZone.Biome.Jungle, 24f, 2, 60f);
        SerializedObject zoneData = new SerializedObject(bearZone);
        SerializedProperty creatures = zoneData.FindProperty("creatures");
        bool alreadyAdded = false;
        for (int i = 0; i < creatures.arraySize; i++)
            if (creatures.GetArrayElementAtIndex(i).FindPropertyRelative("prefab").objectReferenceValue == bear)
                alreadyAdded = true;
        if (!alreadyAdded)
        {
            int index = creatures.arraySize++;
            SerializedProperty entry = creatures.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("prefab").objectReferenceValue = bear;
            entry.FindPropertyRelative("weight").floatValue = 1f;
        }
        zoneData.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(bossZoneObject);
        if (eggObject != null) EditorUtility.SetDirty(eggObject);
        EditorUtility.SetDirty(bearZoneObject);
    }

    private static InventoryItemData CreateFoodItem(string path, string displayName, float restore)
    {
        InventoryItemData item = AssetDatabase.LoadAssetAtPath<InventoryItemData>(path);
        if (item != null) return item;
        item = ScriptableObject.CreateInstance<InventoryItemData>();
        SerializedObject so = new SerializedObject(item);
        so.FindProperty("itemName").stringValue = displayName;
        so.FindProperty("description").stringValue = "Съедобный ресурс для выживания и приручения медведя.";
        so.FindProperty("maxStack").intValue = 20;
        so.FindProperty("survivalType").enumValueIndex = (int)SurvivalItemType.Food;
        so.FindProperty("restoreAmount").floatValue = restore;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.CreateAsset(item, path);
        return item;
    }

    private static GameObject CreateCreature(string path, string objectName, PrimitiveType shape,
        Vector3 scale, float health, float damage, bool godzilla)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;
        GameObject go = GameObject.CreatePrimitive(shape);
        go.name = objectName;
        go.transform.localScale = scale;
        go.AddComponent<NetworkObject>();
        go.AddComponent<NetworkTransform>();
        CreatureAI ai = go.AddComponent<CreatureAI>();
        SerializedObject aiData = new SerializedObject(ai);
        aiData.FindProperty("role").enumValueIndex = (int)CreatureAI.CreatureRole.Passive;
        aiData.FindProperty("maxHealth").floatValue = health;
        aiData.FindProperty("damage").floatValue = damage;
        aiData.ApplyModifiedPropertiesWithoutUndo();
        if (godzilla)
        {
            ai.enabled = false;
            go.AddComponent<GodzillaBossController>();
        }
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return saved;
    }

    private static GameObject CreateEgg(string path, GameObject hatchling)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Godzilla_Egg";
        go.transform.localScale = new Vector3(1.8f, 2.3f, 1.8f);
        go.AddComponent<NetworkObject>();
        go.AddComponent<NetworkTransform>();
        GodzillaEgg egg = go.AddComponent<GodzillaEgg>();
        SerializedObject so = new SerializedObject(egg);
        so.FindProperty("godzillaHatchlingPrefab").objectReferenceValue = hatchling;
        so.FindProperty("incubationSeconds").floatValue = 1800f;
        so.ApplyModifiedPropertiesWithoutUndo();
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return saved;
    }

    private static GameObject CreateBear(string path, InventoryItemData meat, InventoryItemData fish)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "SURVIVAK_Bear";
        go.transform.localScale = new Vector3(1.5f, 1.35f, 2f);
        go.AddComponent<NetworkObject>();
        go.AddComponent<NetworkTransform>();
        CreatureAI ai = go.AddComponent<CreatureAI>();
        SerializedObject aiData = new SerializedObject(ai);
        aiData.FindProperty("role").enumValueIndex = (int)CreatureAI.CreatureRole.Defensive;
        aiData.FindProperty("maxHealth").floatValue = 650f;
        aiData.FindProperty("damage").floatValue = 24f;
        aiData.ApplyModifiedPropertiesWithoutUndo();
        go.AddComponent<PetCompanionController>();
        BearTaming taming = go.AddComponent<BearTaming>();
        SerializedObject tameData = new SerializedObject(taming);
        tameData.FindProperty("meatItem").objectReferenceValue = meat;
        tameData.FindProperty("fishItem").objectReferenceValue = fish;
        tameData.FindProperty("meatRequired").intValue = 8;
        tameData.ApplyModifiedPropertiesWithoutUndo();
        PetSaveIdentity identity = go.AddComponent<PetSaveIdentity>();
        identity.Configure("Bear");
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return saved;
    }

    private static void RegisterWithSceneNetworkManager(GameObject[] additions)
    {
        NetworkManager manager = Object.FindFirstObjectByType<NetworkManager>();
        if (manager == null) return;
        NetworkPrefabRegistry registry = manager.GetComponent<NetworkPrefabRegistry>();
        if (registry == null) registry = manager.gameObject.AddComponent<NetworkPrefabRegistry>();
        SerializedObject so = new SerializedObject(registry);
        SerializedProperty array = so.FindProperty("prefabs");
        List<GameObject> combined = new List<GameObject>();
        for (int i = 0; i < array.arraySize; i++)
        {
            GameObject current = array.GetArrayElementAtIndex(i).objectReferenceValue as GameObject;
            if (current != null && !combined.Contains(current)) combined.Add(current);
        }
        foreach (GameObject prefab in additions)
            if (prefab != null && !combined.Contains(prefab)) combined.Add(prefab);
        array.arraySize = combined.Count;
        for (int i = 0; i < combined.Count; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = combined[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(manager);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
        string name = System.IO.Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }
}
#endif
