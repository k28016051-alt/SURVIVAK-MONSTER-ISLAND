#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class CreateCreatureLootAssets
{
    private const string ItemFolder = "Assets/Resources/Items/Loot";
    private const string LootFolder = "Assets/Resources/CreatureLoot";
    private const string ProfileFolder = "Assets/Resources/CreatureProfiles";

    [MenuItem("SURVIVAK/Создать базовый лут динозавров и боссов")]
    public static void CreateAll()
    {
        EnsureFolder("Assets/Resources");
        EnsureFolder("Assets/Resources/Items");
        EnsureFolder(ItemFolder);
        EnsureFolder(LootFolder);
        EnsureFolder(ProfileFolder);

        InventoryItemData meat = CreateItem("RawMeat", "Сырое мясо", "Мясо, добытое с существ.", 50);
        InventoryItemData hide = CreateItem("CreatureHide", "Шкура существа", "Прочная шкура животных.", 100);
        InventoryItemData bone = CreateItem("CreatureBone", "Кости", "Кости крупных существ.", 100);
        InventoryItemData scale = CreateItem("DragonScale", "Чешуя дракона", "Редкая прочная чешуя дракона.", 50);
        InventoryItemData core = CreateItem("TitanCore", "Ядро Титана", "Редкий трофей с Титана Ноль.", 5);
        InventoryItemData scrap = CreateItem("BossScrap", "Древний сплав", "Ценный сплав с опасных существ.", 50);
        InventoryItemData fang = CreateItem("PredatorFang", "Клык древнего хищника", "Редкий трофей с сильных хищников.", 10);
        InventoryItemData heart = CreateItem("DragonHeart", "Сердце дракона", "Очень редкий трофей с дракона.", 5);
        InventoryItemData titanFragment = CreateItem("TitanFragment", "Фрагмент Титана", "Гарантированный уникальный трофей Титана Ноль.", 10);
        InventoryItemData relic = CreateItem("AncientRelic", "Древняя реликвия", "Чрезвычайно редкая награда за победу над Титаном Ноль.", 1);\n        InventoryItemData scubaTank = CreateItem("ScubaTank", "Акваланг", "Баллон с дополнительным запасом кислорода для погружений.", 1);\n        SerializedObject scubaData = new SerializedObject(scubaTank);\n        scubaData.FindProperty("scubaTank").boolValue = true;\n        scubaData.ApplyModifiedPropertiesWithoutUndo();\n        EditorUtility.SetDirty(scubaTank);

        CreatureLootTable herbivore = CreateLoot("Loot_Herbivore", new[]
        {
            Entry(meat, 1f, 2, 5), Entry(hide, .65f, 1, 3), Entry(bone, .25f, 1, 2)
        });
        CreatureLootTable predator = CreateLoot("Loot_Predator", new[]
        {
            Entry(meat, 1f, 3, 7), Entry(hide, .9f, 2, 4), Entry(bone, .7f, 1, 3), Entry(scrap, .08f, 1, 1), Entry(fang, .2f, 1, 1)
        });
        CreatureLootTable dragon = CreateLoot("Loot_Dragon", new[]
        {
            Entry(meat, 1f, 4, 8), Entry(hide, 1f, 3, 6), Entry(bone, .8f, 2, 4),
            Entry(scale, .75f, 1, 3), Entry(scrap, .25f, 1, 2), Entry(heart, .18f, 1, 1)
        });
        CreatureLootTable titan = CreateLoot("Loot_TitanZero", new[]
        {
            Entry(meat, 1f, 8, 15), Entry(hide, 1f, 6, 12), Entry(bone, 1f, 5, 10),
            Entry(scale, .9f, 3, 7), Entry(scrap, .8f, 3, 8), Entry(core, .35f, 1, 1),
            Entry(titanFragment, 1f, 1, 2), Entry(relic, .12f, 1, 1)
        });

        CreateProfile("Profile_Herbivore", "Травоядный", CreatureAI.CreatureRole.Passive, 180f, 2.4f, herbivore);
        CreateProfile("Profile_Predator", "Хищник", CreatureAI.CreatureRole.Predator, 260f, 3.6f, predator);
        CreateProfile("Profile_Dragon", "Дракон", CreatureAI.CreatureRole.Predator, 900f, 5f, dragon);
        CreateProfile("Profile_TitanZero", "Титан Ноль", CreatureAI.CreatureRole.Boss, 12000f, 2.8f, titan);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SURVIVAK: созданы предметы лута, акваланг, 4 таблицы и 4 шаблона профилей. Назначь профиль соответствующему prefab через CreatureAI.");
    }

    private static CreatureLootTable.LootEntry Entry(InventoryItemData item, float chance, int min, int max)
    {
        return new CreatureLootTable.LootEntry
        {
            item = item,
            dropChance = chance,
            minAmount = min,
            maxAmount = max
        };
    }

    private static InventoryItemData CreateItem(string file, string title, string description, int stack)
    {
        string path = ItemFolder + "/" + file + ".asset";
        InventoryItemData data = AssetDatabase.LoadAssetAtPath<InventoryItemData>(path);
        bool isNew = data == null;
        if (isNew) data = ScriptableObject.CreateInstance<InventoryItemData>();

        SerializedObject so = new SerializedObject(data);
        so.FindProperty("itemName").stringValue = title;
        so.FindProperty("description").stringValue = description;
        so.FindProperty("maxStack").intValue = stack;
        so.FindProperty("loseOnDeath").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();

        if (isNew) AssetDatabase.CreateAsset(data, path);
        EditorUtility.SetDirty(data);
        return data;
    }

    private static CreatureLootTable CreateLoot(string file, CreatureLootTable.LootEntry[] entries)
    {
        string path = LootFolder + "/" + file + ".asset";
        CreatureLootTable table = AssetDatabase.LoadAssetAtPath<CreatureLootTable>(path);
        bool isNew = table == null;
        if (isNew) table = ScriptableObject.CreateInstance<CreatureLootTable>();

        SerializedObject so = new SerializedObject(table);
        SerializedProperty list = so.FindProperty("entries");
        list.arraySize = entries.Length;

        for (int i = 0; i < entries.Length; i++)
        {
            SerializedProperty element = list.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("item").objectReferenceValue = entries[i].item;
            element.FindPropertyRelative("dropChance").floatValue = entries[i].dropChance;
            element.FindPropertyRelative("minAmount").intValue = entries[i].minAmount;
            element.FindPropertyRelative("maxAmount").intValue = entries[i].maxAmount;
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        if (isNew) AssetDatabase.CreateAsset(table, path);
        EditorUtility.SetDirty(table);
        return table;
    }

    private static void CreateProfile(string file, string title, CreatureAI.CreatureRole role,
        float health, float speed, CreatureLootTable loot)
    {
        string path = ProfileFolder + "/" + file + ".asset";
        CreatureProfile profile = AssetDatabase.LoadAssetAtPath<CreatureProfile>(path);
        bool isNew = profile == null;
        if (isNew) profile = ScriptableObject.CreateInstance<CreatureProfile>();

        profile.creatureName = title;
        profile.role = role;
        profile.health = health;
        profile.moveSpeed = speed;
        profile.detectionRange = role == CreatureAI.CreatureRole.Boss ? 35f : 16f;
        profile.attackRange = role == CreatureAI.CreatureRole.Boss ? 5f : 2.5f;
        profile.damage = role == CreatureAI.CreatureRole.Boss ? 90f : (role == CreatureAI.CreatureRole.Predator ? 28f : 8f);
        profile.attackCooldown = role == CreatureAI.CreatureRole.Boss ? 2.5f : 1.8f;
        profile.lootTable = loot;

        if (isNew) AssetDatabase.CreateAsset(profile, path);
        EditorUtility.SetDirty(profile);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
        string folder = System.IO.Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folder);
    }
}
#endif
