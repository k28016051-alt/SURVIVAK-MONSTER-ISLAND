using UnityEngine;
public enum CombatItemType { Hatchet, Pickaxe, WoodenClub, Spear, Pistol, Rifle, Shotgun, RPG, C4, WoodenArmor, LeatherArmor, IronArmor }
public enum CombatAmmoType { None, Pistol, Rifle, ShotgunShell, Rocket }
[CreateAssetMenu(fileName="CombatItem",menuName="SURVIVAK/Оружие, инструмент или броня")]
public class CombatItemData : ScriptableObject
{
[SerializeField] private string displayName="Предмет";
[TextArea][SerializeField] private string description;
[SerializeField] private CombatItemType itemType;
[SerializeField,Min(0f)] private float damage=10f;
[SerializeField,Min(.05f)] private float cooldown=.5f;
[SerializeField,Min(1f)] private float range=3f;
[SerializeField,Min(0f)] private float explosionRadius;
[SerializeField,Min(0f)] private float structureDamageMultiplier=1f;
[SerializeField,Range(0f,.9f)] private float damageReduction;
[SerializeField,Min(0f)] private float durability=100f;
[Header("Боеприпасы")]
[SerializeField] private CombatAmmoType ammoType;
[SerializeField,Min(0)] private int magazineSize;
[SerializeField,Min(.1f)] private float reloadTime=2f;
[SerializeField] private InventoryItemData ammoInventoryItem;
public string DisplayName=>displayName;
public string Description=>description;
public CombatItemType ItemType=>itemType;
public float Damage=>damage;
public float Cooldown=>cooldown;
public float Range=>range;
public float ExplosionRadius=>explosionRadius;
public float StructureDamageMultiplier=>structureDamageMultiplier;
public float DamageReduction=>damageReduction;
public float Durability=>durability;
public CombatAmmoType AmmoType=>ammoType;
public int MagazineSize=>magazineSize;
public float ReloadTime=>reloadTime;
public InventoryItemData AmmoInventoryItem=>ammoInventoryItem;
public bool UsesAmmo=>ammoType!=CombatAmmoType.None && magazineSize>0;
public bool IsArmor=>itemType==CombatItemType.WoodenArmor || itemType==CombatItemType.LeatherArmor || itemType==CombatItemType.IronArmor;
public bool IsExplosive=>itemType==CombatItemType.RPG || itemType==CombatItemType.C4;
}