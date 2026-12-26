#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class CreateDinosaurGearAssets
{
    [MenuItem("SURVIVAK/Создать предметы брони и седло")]
    public static void CreateAssets()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/Items"))
            AssetDatabase.CreateFolder("Assets/Resources", "Items");

        CreateGear("DinosaurSaddle","Седло динозавра","Седло для верховой езды.",DinosaurEquipmentItemType.Saddle,0f,100f);
        CreateGear("DinosaurLightArmor","Лёгкая броня динозавра","Лёгкая защита.",DinosaurEquipmentItemType.Armor,.15f,100f);
        CreateGear("DinosaurReinforcedArmor","Усиленная броня динозавра","Усиленная металлическая защита.",DinosaurEquipmentItemType.Armor,.30f,250f);
        CreateGear("DinosaurLegendaryArmor","Легендарная броня динозавра","Редкая броня высокой прочности.",DinosaurEquipmentItemType.Armor,.55f,600f);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SURVIVAK: предметы седла и трёх видов брони созданы.");
    }

    private static void CreateGear(string fileName,string title,string description,DinosaurEquipmentItemType type,float reduction,float durability)
    {
        string path="Assets/Resources/Items/"+fileName+".asset";
        InventoryItemData data=AssetDatabase.LoadAssetAtPath<InventoryItemData>(path);
        bool create=data==null;
        if(create)data=ScriptableObject.CreateInstance<InventoryItemData>();
        SerializedObject so=new SerializedObject(data);
        so.FindProperty("itemName").stringValue=title;
        so.FindProperty("description").stringValue=description;
        so.FindProperty("maxStack").intValue=1;
        so.FindProperty("loseOnDeath").boolValue=true;
        so.FindProperty("dinosaurEquipmentType").enumValueIndex=(int)type;
        so.FindProperty("armorDamageReduction").floatValue=reduction;
        so.FindProperty("armorDurability").floatValue=durability;
        so.ApplyModifiedPropertiesWithoutUndo();
        if(create)AssetDatabase.CreateAsset(data,path);
        EditorUtility.SetDirty(data);
    }
}
#endif