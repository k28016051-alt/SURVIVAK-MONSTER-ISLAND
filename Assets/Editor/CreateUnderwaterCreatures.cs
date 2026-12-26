using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using System.IO;
using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Components;

/// <summary>Создаёт простые тестовые подводные префабы, приманку и зону спавна.</summary>
public static class CreateUnderwaterCreatures
{
    private const string Root = "Assets/Resources/UnderwaterCreatures";
    private const string ItemPath = "Assets/Resources/Items/Loot/SeaweedBait.asset";
    private const float SeaLevel = 2.2f;

    [MenuItem("SURVIVAK/Создать подводных существ и приманку")]
    public static void CreateAll()
    {
        EnsureFolder("Assets/Resources");
        EnsureFolder("Assets/Resources/UnderwaterCreatures");
        EnsureFolder("Assets/Resources/Items");
        EnsureFolder("Assets/Resources/Items/Loot");

        InventoryItemData bait = AssetDatabase.LoadAssetAtPath<InventoryItemData>(ItemPath);
        if (bait == null)
        {
            bait = ScriptableObject.CreateInstance<InventoryItemData>();
            SerializedObject itemData = new SerializedObject(bait);
            itemData.FindProperty("itemName").stringValue = "Водорослевая приманка";
            itemData.FindProperty("description").stringValue = "Приманка для мирных и некоторых хищных подводных существ.";
            itemData.FindProperty("maxStack").intValue = 30;
            itemData.FindProperty("loseOnDeath").boolValue = true;
            itemData.FindProperty("scubaTank").boolValue = false;
            itemData.FindProperty("survivalType").enumValueIndex = 0;
            itemData.FindProperty("restoreAmount").floatValue = 0f;
            itemData.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(bait, ItemPath);
        }

        GameObject fish = CreateCreaturePrefab("ReefFish", new Vector3(1.25f, 0.7f, 0.65f),
            new Color(0.15f, 0.72f, 0.82f), bait, 3, 0, 2.6f);
        GameObject eel = CreateCreaturePrefab("ElectricEel", new Vector3(1.9f, 0.42f, 0.48f),
            new Color(0.65f, 0.78f, 0.12f), bait, 5, 1, 3.2f);
        GameObject shark = CreateCreaturePrefab("AbyssShark", new Vector3(2.4f, 0.9f, 1.05f),
            new Color(0.24f, 0.32f, 0.42f), bait, 8, 2, 3.8f);

        CreateOrUpdateSpawnZone(fish, eel, shark);
        GameObject leviathan = CreateLeviathanPrefab(bait);
        RegisterNetworkPrefabs(new[] { fish, eel, shark, leviathan });
        CreateLeviathanSpawnZone(leviathan);
        CreateBaitGathering(bait);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SURVIVAK: созданы тестовые подводные существа, приманка и зона спавна. Сохрани сцену (Ctrl+S).");
    }

    private static GameObject CreateCreaturePrefab(string assetName, Vector3 scale, Color color,
        InventoryItemData bait, int foodRequired, int temperament, float speed)
    {
        string path = Root + "/" + assetName + ".prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
        {
            EnsureNetworkComponents(path);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        GameObject creature = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        creature.name = assetName;
        creature.transform.localScale = scale;

        Renderer renderer = creature.GetComponent<Renderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        string materialPath = Root + "/" + assetName + "_Material.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(shader);
            material.name = assetName + "_Material";
            AssetDatabase.CreateAsset(material, materialPath);
        }
        material.color = color;
        EditorUtility.SetDirty(material);
        renderer.sharedMaterial = material;

        UnderwaterCreatureController controller = creature.AddComponent<UnderwaterCreatureController>();
        SerializedObject controllerData = new SerializedObject(controller);
        controllerData.FindProperty("temperament").enumValueIndex = temperament;
        controllerData.FindProperty("swimSpeed").floatValue = speed;
        controllerData.FindProperty("wanderRadius").floatValue = 9f;
        controllerData.FindProperty("detectionRange").floatValue = 10f;
        controllerData.ApplyModifiedPropertiesWithoutUndo();

        if (creature.GetComponent<NetworkObject>() == null) creature.AddComponent<NetworkObject>();
        if (creature.GetComponent<NetworkTransform>() == null) creature.AddComponent<NetworkTransform>();

        UnderwaterCreatureTaming taming = creature.AddComponent<UnderwaterCreatureTaming>();
        SerializedObject tameData = new SerializedObject(taming);
        tameData.FindProperty("preferredFood").objectReferenceValue = bait;
        tameData.FindProperty("foodRequired").intValue = foodRequired;
        tameData.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(creature, path);
        Object.DestroyImmediate(creature);
        return prefab;
    }

    private static void CreateOrUpdateSpawnZone(GameObject fish, GameObject eel, GameObject shark)
    {
        GameObject zoneObject = GameObject.Find("Underwater_Creature_Spawn_Zone");
        if (zoneObject == null) zoneObject = new GameObject("Underwater_Creature_Spawn_Zone");

        UnderwaterCreatureSpawnZone zone = zoneObject.GetComponent<UnderwaterCreatureSpawnZone>();
        if (zone == null) zone = zoneObject.AddComponent<UnderwaterCreatureSpawnZone>();
        zone.Configure(SeaLevel, 135f, 10, 2f, 12f);

        SerializedObject zoneData = new SerializedObject(zone);
        SerializedProperty entries = zoneData.FindProperty("creatures");
        entries.ClearArray();
        AddEntry(entries, fish, 5f);
        AddEntry(entries, eel, 3f);
        AddEntry(entries, shark, 1f);
        zoneData.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(zone.gameObject.scene);
    }

    private static GameObject CreateLeviathanPrefab(InventoryItemData bait)
    {
        string path = Root + "/AbyssLeviathan.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
        {
            EnsureNetworkComponents(path);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        GameObject leviathan = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        leviathan.name = "AbyssLeviathan";
        leviathan.transform.localScale = new Vector3(9f, 3.5f, 3.2f);

        string materialPath = Root + "/AbyssLeviathan_Material.mat";
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(shader);
            material.name = "AbyssLeviathan_Material";
            AssetDatabase.CreateAsset(material, materialPath);
        }
        material.color = new Color(0.055f, 0.12f, 0.2f);
        EditorUtility.SetDirty(material);
        leviathan.GetComponent<Renderer>().sharedMaterial = material;
        CreateLeviathanPart(leviathan.transform, "Tail_Fin", new Vector3(0f, 0f, -5.2f), new Vector3(0.45f, 2.8f, 2.1f), material);
        CreateLeviathanPart(leviathan.transform, "Dorsal_Fin", new Vector3(0f, 2.2f, -0.4f), new Vector3(0.35f, 1.8f, 1.8f), material);
        CreateLeviathanPart(leviathan.transform, "Left_Pectoral_Fin", new Vector3(-3.2f, -0.5f, 0.1f), new Vector3(2.4f, 0.3f, 1.4f), material);
        CreateLeviathanPart(leviathan.transform, "Right_Pectoral_Fin", new Vector3(3.2f, -0.5f, 0.1f), new Vector3(2.4f, 0.3f, 1.4f), material);
        CreateLeviathanPart(leviathan.transform, "Lower_Jaw", new Vector3(0f, -0.9f, 3.2f), new Vector3(2.1f, 0.45f, 1.2f), material);

        UnderwaterCreatureController controller = leviathan.AddComponent<UnderwaterCreatureController>();
        SerializedObject bossData = new SerializedObject(controller);
        bossData.FindProperty("temperament").enumValueIndex = 2;
        bossData.FindProperty("swimSpeed").floatValue = 2.4f;
        bossData.FindProperty("detectionRange").floatValue = 28f;
        bossData.FindProperty("attackRange").floatValue = 5f;
        bossData.FindProperty("attackDamage").floatValue = 38f;
        bossData.FindProperty("attackCooldown").floatValue = 3.2f;
        bossData.FindProperty("maxHealth").floatValue = 2500f;
        bossData.FindProperty("isLeviathanBoss").boolValue = true;
        bossData.FindProperty("bossShockwaveRadius").floatValue = 14f;
        bossData.FindProperty("bossShockwaveDamage").floatValue = 32f;
        bossData.FindProperty("bossAbilityCooldown").floatValue = 12f;
        bossData.ApplyModifiedPropertiesWithoutUndo();

        if (leviathan.GetComponent<NetworkObject>() == null) leviathan.AddComponent<NetworkObject>();
        if (leviathan.GetComponent<NetworkTransform>() == null) leviathan.AddComponent<NetworkTransform>();

        UnderwaterCreatureTaming taming = leviathan.AddComponent<UnderwaterCreatureTaming>();
        SerializedObject tameData = new SerializedObject(taming);
        tameData.FindProperty("preferredFood").objectReferenceValue = bait;
        tameData.FindProperty("foodRequired").intValue = 20;
        tameData.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(leviathan, path);
        Object.DestroyImmediate(leviathan);
        return prefab;
    }


    private static void EnsureNetworkComponents(string path)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (root.GetComponent<NetworkObject>() == null) root.AddComponent<NetworkObject>();
            if (root.GetComponent<NetworkTransform>() == null) root.AddComponent<NetworkTransform>();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void RegisterNetworkPrefabs(GameObject[] additions)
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
            if (prefab != null && prefab.GetComponent<NetworkObject>() != null && !combined.Contains(prefab))
                combined.Add(prefab);
        array.arraySize = combined.Count;
        for (int i = 0; i < combined.Count; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = combined[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        registry.RegisterPrefabs();
        EditorUtility.SetDirty(registry);
        EditorUtility.SetDirty(manager);
    }

    private static void CreateLeviathanPart(Transform parent, string partName,
        Vector3 localPosition, Vector3 localScale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = partName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
    }

    private static void CreateLeviathanSpawnZone(GameObject leviathan)
    {
        GameObject zoneObject = GameObject.Find("Underwater_Leviathan_Spawn_Zone");
        if (zoneObject == null) zoneObject = new GameObject("Underwater_Leviathan_Spawn_Zone");

        UnderwaterCreatureSpawnZone zone = zoneObject.GetComponent<UnderwaterCreatureSpawnZone>();
        if (zone == null) zone = zoneObject.AddComponent<UnderwaterCreatureSpawnZone>();
        zone.Configure(SeaLevel, 75f, 1, 16f, 23f, 240f);

        SerializedObject zoneData = new SerializedObject(zone);
        SerializedProperty entries = zoneData.FindProperty("creatures");
        entries.ClearArray();
        AddEntry(entries, leviathan, 1f);
        zoneData.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(zone.gameObject.scene);
    }

    private static void CreateBaitGathering(InventoryItemData bait)
    {
        GameObject root = GameObject.Find("Underwater_Bait_Gathering");
        if (root == null) root = new GameObject("Underwater_Bait_Gathering");
        for (int i = root.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(root.transform.GetChild(i).gameObject);

        string materialPath = Root + "/SeaweedBait_Material.mat";
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(shader);
            material.name = "SeaweedBait_Material";
            AssetDatabase.CreateAsset(material, materialPath);
        }
        material.color = new Color(0.12f, 0.48f, 0.2f);
        EditorUtility.SetDirty(material);

        for (int i = 0; i < 12; i++)
        {
            float angle = i * Mathf.PI * 2f / 12f;
            float radius = 22f + (i % 3) * 5f;
            Vector3 position = new Vector3(Mathf.Cos(angle) * radius,
                SeaLevel - 3.5f - (i % 2) * 0.7f, Mathf.Sin(angle) * radius);

            GameObject plant = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            plant.name = "Seaweed_Bait_Pickup";
            plant.transform.SetParent(root.transform);
            plant.transform.position = position;
            plant.transform.localScale = new Vector3(0.45f, 0.9f, 0.45f);
            plant.GetComponent<Renderer>().sharedMaterial = material;
            UnderwaterBaitPickup pickup = plant.AddComponent<UnderwaterBaitPickup>();
            pickup.Configure(bait, 1 + (i % 2));
        }
        EditorSceneManager.MarkSceneDirty(root.scene);
    }

    private static void AddEntry(SerializedProperty entries, GameObject prefab, float weight)
    {
        int index = entries.arraySize;
        entries.InsertArrayElementAtIndex(index);
        SerializedProperty entry = entries.GetArrayElementAtIndex(index);
        entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
        entry.FindPropertyRelative("weight").floatValue = weight;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace("\\", "/");
        string folder = Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folder);
    }
}
