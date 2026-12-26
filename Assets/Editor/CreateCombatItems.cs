using UnityEditor;
using UnityEngine;
public static class CreateCombatItems
{
private const string Folder="Assets/Resources/Combat";
[MenuItem("SURVIVAK/Создать оружие, инструменты, броню и патроны")]
public static void CreateAll()
{
if(!AssetDatabase.IsValidFolder("Assets/Resources"))AssetDatabase.CreateFolder("Assets","Resources");
if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Resources","Combat");
InventoryItemData pistol=Ammo("PistolAmmo","Пистолетные патроны",InventoryAmmoType.Pistol,100);
InventoryItemData rifle=Ammo("RifleAmmo","Винтовочные патроны",InventoryAmmoType.Rifle,120);
InventoryItemData shells=Ammo("ShotgunShells","Дробь",InventoryAmmoType.ShotgunShell,60);
InventoryItemData rockets=Ammo("RocketAmmo","Ракеты RPG",InventoryAmmoType.Rocket,10);
Make("Hatchet",CombatItemType.Hatchet,18,.65f,3,0,2.2f,0,100,CombatAmmoType.None,0,0,null);
Make("Pickaxe",CombatItemType.Pickaxe,20,.8f,3,0,2.5f,0,120,CombatAmmoType.None,0,0,null);
Make("Spear",CombatItemType.Spear,35,.9f,3.2f,0,1.2f,0,120,CombatAmmoType.None,0,0,null);
Make("Pistol",CombatItemType.Pistol,28,.35f,35,0,.7f,0,250,CombatAmmoType.Pistol,12,1.5f,pistol);
Make("Rifle",CombatItemType.Rifle,42,.12f,80,0,.8f,0,500,CombatAmmoType.Rifle,30,2f,rifle);
Make("Shotgun",CombatItemType.Shotgun,75,.9f,18,0,1.1f,0,180,CombatAmmoType.ShotgunShell,6,2.4f,shells);
Make("RPG",CombatItemType.RPG,220,2.5f,100,6,2.5f,0,300,CombatAmmoType.Rocket,1,3f,rockets);
Make("C4",CombatItemType.C4,350,1,5,5,3,0,1,CombatAmmoType.None,0,0,null);
Make("WoodenArmor",CombatItemType.WoodenArmor,0,0,0,0,0,.15f,100,CombatAmmoType.None,0,0,null);
Make("LeatherArmor",CombatItemType.LeatherArmor,0,0,0,0,0,.30f,180,CombatAmmoType.None,0,0,null);
Make("IronArmor",CombatItemType.IronArmor,0,0,0,0,0,.50f,350,CombatAmmoType.None,0,0,null);
AssetDatabase.SaveAssets();AssetDatabase.Refresh();
Debug.Log("SURVIVAK: созданы оружие и боеприпасы. Назначь Rocket Prefab в WeaponCombatController.");
}
private static InventoryItemData Ammo(string file,string label,InventoryAmmoType type,int stack)
{
string path=Folder+"/"+file+".asset";
InventoryItemData a=AssetDatabase.LoadAssetAtPath<InventoryItemData>(path);
if(a==null){a=ScriptableObject.CreateInstance<InventoryItemData>();AssetDatabase.CreateAsset(a,path);}
SerializedObject so=new SerializedObject(a);
so.FindProperty("itemName").stringValue=label;
so.FindProperty("description").stringValue="Боеприпасы SURVIVAK";
so.FindProperty("maxStack").intValue=stack;
so.FindProperty("ammoType").enumValueIndex=(int)type;
so.ApplyModifiedProperties();EditorUtility.SetDirty(a);return a;
}
private static void Make(string name,CombatItemType type,float damage,float cooldown,float range,float radius,float multiplier,float reduction,float durability,CombatAmmoType ammo,int magazine,float reload,InventoryItemData ammoItem)
{
string path=Folder+"/"+name+".asset";
CombatItemData a=AssetDatabase.LoadAssetAtPath<CombatItemData>(path);
if(a==null){a=ScriptableObject.CreateInstance<CombatItemData>();AssetDatabase.CreateAsset(a,path);}
SerializedObject so=new SerializedObject(a);
so.FindProperty("displayName").stringValue=name;so.FindProperty("description").stringValue="Предмет SURVIVAK";
so.FindProperty("itemType").enumValueIndex=(int)type;so.FindProperty("damage").floatValue=damage;
so.FindProperty("cooldown").floatValue=cooldown;so.FindProperty("range").floatValue=range;
so.FindProperty("explosionRadius").floatValue=radius;so.FindProperty("structureDamageMultiplier").floatValue=multiplier;
so.FindProperty("damageReduction").floatValue=reduction;so.FindProperty("durability").floatValue=durability;
so.FindProperty("ammoType").enumValueIndex=(int)ammo;so.FindProperty("magazineSize").intValue=magazine;
so.FindProperty("reloadTime").floatValue=reload;so.FindProperty("ammoInventoryItem").objectReferenceValue=ammoItem;
so.ApplyModifiedProperties();EditorUtility.SetDirty(a);
}
}