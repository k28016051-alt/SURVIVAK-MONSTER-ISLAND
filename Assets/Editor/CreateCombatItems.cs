using UnityEditor;
using UnityEngine;
using System.IO;

public static class CreateCombatItems
{
    private const string Folder="Assets/Resources/Combat";
    [MenuItem("SURVIVAK/Создать оружие, инструменты и броню")]
    public static void CreateAll()
    {
        if(!AssetDatabase.IsValidFolder("Assets/Resources"))AssetDatabase.CreateFolder("Assets","Resources");
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Resources","Combat");
        Create("Hatchet",CombatItemType.Hatchet,18,0.65f,3,0,2.2f,0,100);
        Create("Pickaxe",CombatItemType.Pickaxe,20,0.8f,3,0,2.5f,0,120);
        Create("Spear",CombatItemType.Spear,35,0.9f,3.2f,0,1.2f,0,120);
        Create("Pistol",CombatItemType.Pistol,28,0.35f,35,0,0.7f,0,250);
        Create("Rifle",CombatItemType.Rifle,42,0.12f,80,0,0.8f,0,500);
        Create("Shotgun",CombatItemType.Shotgun,75,0.9f,18,0,1.1f,0,180);
        Create("RPG",CombatItemType.RPG,220,2.5f,100,6,2.5f,0,1);
        Create("C4",CombatItemType.C4,350,1f,5,5,3f,0,1);
        Create("WoodenArmor",CombatItemType.WoodenArmor,0,0,0,0,0,0.15f,100);
        Create("LeatherArmor",CombatItemType.LeatherArmor,0,0,0,0,0,0.30f,180);
        Create("IronArmor",CombatItemType.IronArmor,0,0,0,0,0,0.50f,350);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SURVIVAK: созданы оружие, инструменты и броня в Resources/Combat.");
    }

    private static void Create(string name,CombatItemType type,float damage,float cooldown,float range,float radius,float structureMultiplier,float reduction,float durability)
    {
        string path=Folder+"/"+name+".asset";
        CombatItemData asset=AssetDatabase.LoadAssetAtPath<CombatItemData>(path);
        if(asset==null){asset=ScriptableObject.CreateInstance<CombatItemData>();AssetDatabase.CreateAsset(asset,path);}
        SerializedObject so=new SerializedObject(asset);
        so.FindProperty("displayName").stringValue=name;
        so.FindProperty("description").stringValue="Предмет SURVIVAK";
        so.FindProperty("itemType").enumValueIndex=(int)type;
        so.FindProperty("damage").floatValue=damage;
        so.FindProperty("cooldown").floatValue=cooldown;
        so.FindProperty("range").floatValue=range;
        so.FindProperty("explosionRadius").floatValue=radius;
        so.FindProperty("structureDamageMultiplier").floatValue=structureMultiplier;
        so.FindProperty("damageReduction").floatValue=reduction;
        so.FindProperty("durability").floatValue=durability;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(asset);
    }
}
