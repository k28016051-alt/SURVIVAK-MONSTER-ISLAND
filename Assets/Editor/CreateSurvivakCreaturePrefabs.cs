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
        GameObject go = new GameObject(objectName);
        go.transform.localScale = scale;
        CapsuleCollider rootCollider = go.AddComponent<CapsuleCollider>();
        rootCollider.height = 1.8f;
        rootCollider.radius = 0.45f;
        rootCollider.center = new Vector3(0f, 0.9f, 0f);
        BuildGodzillaVisual(go.transform, godzilla, godzilla ? new Vector3(0.9f, 1.1f, 0.9f) : new Vector3(0.38f, 0.48f, 0.38f));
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
        GameObject go = new GameObject("Godzilla_Egg");
        SphereCollider eggCollider = go.AddComponent<SphereCollider>();
        eggCollider.radius = 1f;
        GameObject shell = AddVisual(go.transform, PrimitiveType.Sphere, "Egg_Shell", new Vector3(0f, 1.1f, 0f), new Vector3(1.8f, 2.3f, 1.8f), CreateMaterial("Godzilla_EggShell", new Color(0.28f, 0.19f, 0.12f)));
        AddVisual(go.transform, PrimitiveType.Sphere, "Egg_Glow", new Vector3(0f, 1.15f, 0f), new Vector3(1.1f, 1.65f, 1.1f), CreateMaterial("Godzilla_EggGlow", new Color(0.18f, 0.55f, 0.38f)));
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
        GameObject go = new GameObject("SURVIVAK_Bear");
        CapsuleCollider rootCollider = go.AddComponent<CapsuleCollider>();
        rootCollider.height = 1.8f;
        rootCollider.radius = 0.48f;
        rootCollider.center = new Vector3(0f, 0.9f, 0f);
        BuildBearVisual(go.transform);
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


    private static void BuildGodzillaVisual(Transform root, bool adult, Vector3 size)
    {
        Material hide = CreateMaterial("Godzilla_Hide", new Color(0.075f, 0.19f, 0.17f));
        Material belly = CreateMaterial("Godzilla_Belly", new Color(0.30f, 0.34f, 0.25f));
        Material plates = CreateMaterial("Godzilla_Dorsal", new Color(0.08f, 0.48f, 0.37f), new Color(0.03f, 0.16f, 0.12f));
        Material eyes = CreateMaterial("Godzilla_Eyes", new Color(1f, 0.48f, 0.08f), new Color(0.8f, 0.15f, 0.01f));
        AddVisual(root, PrimitiveType.Sphere, "Torso", new Vector3(0f, 1.05f, 0f), new Vector3(1.25f, 0.9f, 1.75f), hide);
        AddVisual(root, PrimitiveType.Sphere, "Chest", new Vector3(0f, 1.45f, 0.62f), new Vector3(1.05f, 0.85f, 0.85f), hide);
        AddVisual(root, PrimitiveType.Sphere, "Belly", new Vector3(0f, 0.96f, 0.78f), new Vector3(0.78f, 0.74f, 0.48f), belly);
        AddVisual(root, PrimitiveType.Capsule, "Neck", new Vector3(0f, 1.78f, 0.92f), new Vector3(0.62f, 1.0f, 0.62f), hide, new Vector3(-24f, 0f, 0f));
        AddVisual(root, PrimitiveType.Sphere, "Skull", new Vector3(0f, 2.35f, 1.35f), new Vector3(0.88f, 0.68f, 0.86f), hide);
        AddVisual(root, PrimitiveType.Cube, "Upper_Jaw", new Vector3(0f, 2.15f, 1.92f), new Vector3(0.74f, 0.25f, 0.82f), hide);
        AddVisual(root, PrimitiveType.Cube, "Lower_Jaw", new Vector3(0f, 1.96f, 1.88f), new Vector3(0.65f, 0.14f, 0.74f), belly);
        AddVisual(root, PrimitiveType.Sphere, "Eye_L", new Vector3(-0.34f, 2.42f, 1.72f), new Vector3(0.14f, 0.12f, 0.08f), eyes);
        AddVisual(root, PrimitiveType.Sphere, "Eye_R", new Vector3(0.34f, 2.42f, 1.72f), new Vector3(0.14f, 0.12f, 0.08f), eyes);
        AddVisual(root, PrimitiveType.Capsule, "Arm_L", new Vector3(-0.72f, 1.38f, 0.7f), new Vector3(0.24f, 0.65f, 0.25f), hide, new Vector3(0f, 0f, -24f));
        AddVisual(root, PrimitiveType.Capsule, "Arm_R", new Vector3(0.72f, 1.38f, 0.7f), new Vector3(0.24f, 0.65f, 0.25f), hide, new Vector3(0f, 0f, 24f));
        AddVisual(root, PrimitiveType.Capsule, "Leg_L", new Vector3(-0.48f, 0.52f, -0.15f), new Vector3(0.48f, 0.88f, 0.55f), hide);
        AddVisual(root, PrimitiveType.Capsule, "Leg_R", new Vector3(0.48f, 0.52f, -0.15f), new Vector3(0.48f, 0.88f, 0.55f), hide);
        for (int i = 0; i < (adult ? 9 : 6); i++)
        {
            float z = 0.9f - i * 0.34f;
            float y = 2.02f - i * 0.045f;
            float width = adult ? 0.46f : 0.28f;
            AddVisual(root, PrimitiveType.Cube, "Dorsal_Plate_" + i, new Vector3(0f, y, z),
                new Vector3(width, adult ? 0.72f : 0.42f, adult ? 0.32f : 0.22f), plates,
                new Vector3(0f, 0f, i % 2 == 0 ? 8f : -8f));
        }
        AddVisual(root, PrimitiveType.Capsule, "Tail_Base", new Vector3(0f, 0.95f, -1.05f), new Vector3(0.62f, 1.0f, 0.9f), hide, new Vector3(90f, 0f, 0f));
        AddVisual(root, PrimitiveType.Capsule, "Tail_Mid", new Vector3(0f, 0.78f, -1.9f), new Vector3(0.4f, 1.25f, 0.55f), hide, new Vector3(90f, 0f, 0f));
        AddVisual(root, PrimitiveType.Capsule, "Tail_Tip", new Vector3(0f, 0.63f, -2.72f), new Vector3(0.18f, 1.2f, 0.24f), hide, new Vector3(90f, 0f, 0f));
        root.localScale = size;
    }

    private static void BuildBearVisual(Transform root)
    {
        Material fur = CreateMaterial("Bear_Fur", new Color(0.26f, 0.13f, 0.065f));
        Material muzzle = CreateMaterial("Bear_Muzzle", new Color(0.43f, 0.27f, 0.16f));
        Material nose = CreateMaterial("Bear_Nose", new Color(0.035f, 0.025f, 0.02f));
        Material eyes = CreateMaterial("Bear_Eyes", new Color(0.95f, 0.58f, 0.12f), new Color(0.45f, 0.16f, 0.02f));
        AddVisual(root, PrimitiveType.Sphere, "Bear_Body", new Vector3(0f, 0.92f, 0f), new Vector3(1.45f, 1.05f, 1.95f), fur);
        AddVisual(root, PrimitiveType.Sphere, "Bear_Shoulder_Hump", new Vector3(0f, 1.38f, 0.55f), new Vector3(1.28f, 0.92f, 1.0f), fur);
        AddVisual(root, PrimitiveType.Sphere, "Bear_Head", new Vector3(0f, 1.85f, 1.02f), new Vector3(0.92f, 0.86f, 0.9f), fur);
        AddVisual(root, PrimitiveType.Sphere, "Bear_Snout", new Vector3(0f, 1.56f, 1.68f), new Vector3(0.52f, 0.38f, 0.52f), muzzle);
        AddVisual(root, PrimitiveType.Sphere, "Bear_Nose", new Vector3(0f, 1.68f, 2.08f), new Vector3(0.22f, 0.16f, 0.13f), nose);
        AddVisual(root, PrimitiveType.Sphere, "Bear_Ear_L", new Vector3(-0.55f, 2.42f, 0.95f), new Vector3(0.32f, 0.36f, 0.25f), fur);
        AddVisual(root, PrimitiveType.Sphere, "Bear_Ear_R", new Vector3(0.55f, 2.42f, 0.95f), new Vector3(0.32f, 0.36f, 0.25f), fur);
        AddVisual(root, PrimitiveType.Sphere, "Bear_Eye_L", new Vector3(-0.31f, 1.99f, 1.73f), new Vector3(0.12f, 0.12f, 0.08f), eyes);
        AddVisual(root, PrimitiveType.Sphere, "Bear_Eye_R", new Vector3(0.31f, 1.99f, 1.73f), new Vector3(0.12f, 0.12f, 0.08f), eyes);
        AddVisual(root, PrimitiveType.Capsule, "Bear_Leg_FL", new Vector3(-0.48f, 0.48f, 0.72f), new Vector3(0.42f, 0.82f, 0.44f), fur);
        AddVisual(root, PrimitiveType.Capsule, "Bear_Leg_FR", new Vector3(0.48f, 0.48f, 0.72f), new Vector3(0.42f, 0.82f, 0.44f), fur);
        AddVisual(root, PrimitiveType.Capsule, "Bear_Leg_BL", new Vector3(-0.48f, 0.48f, -0.68f), new Vector3(0.48f, 0.88f, 0.52f), fur);
        AddVisual(root, PrimitiveType.Capsule, "Bear_Leg_BR", new Vector3(0.48f, 0.48f, -0.68f), new Vector3(0.48f, 0.88f, 0.52f), fur);
    }

    private static GameObject AddVisual(Transform root, PrimitiveType shape, string objectName,
        Vector3 position, Vector3 scale, Material material, Vector3? euler = null)
    {
        GameObject part = GameObject.CreatePrimitive(shape);
        part.name = objectName;
        part.transform.SetParent(root, false);
        part.transform.localPosition = position;
        part.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
        part.transform.localScale = scale;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
        Renderer renderer = part.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = material;
        return part;
    }

    private static Material CreateMaterial(string name, Color color, Color? emission = null)
    {
        string folder = "Assets/Art/Generated";
        EnsureFolder(folder);
        string path = folder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = color;
        if (emission.HasValue)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission.Value);
        }
        EditorUtility.SetDirty(material);
        return material;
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
