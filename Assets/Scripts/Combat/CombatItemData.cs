using UnityEngine;

public enum CombatItemType { Hatchet, Pickaxe, Spear, Pistol, Rifle, Shotgun, RPG, C4, WoodenArmor, LeatherArmor, IronArmor }

[CreateAssetMenu(fileName="CombatItem",menuName="SURVIVAK/Оружие, инструмент или броня")]
public class CombatItemData : ScriptableObject
{
    [SerializeField] private string displayName="Предмет";
    [TextArea] [SerializeField] private string description;
    [SerializeField] private CombatItemType itemType;
    [SerializeField,Min(0f)] private float damage=10f;
    [SerializeField,Min(0.05f)] private float cooldown=0.5f;
    [SerializeField,Min(1f)] private float range=3f;
    [SerializeField,Min(0f)] private float explosionRadius=0f;
    [SerializeField,Min(0f)] private float structureDamageMultiplier=1f;
    [SerializeField,Range(0f,0.9f)] private float damageReduction=0f;
    [SerializeField,Min(0f)] private float durability=100f;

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
    public bool IsArmor=>itemType==CombatItemType.WoodenArmor || itemType==CombatItemType.LeatherArmor || itemType==CombatItemType.IronArmor;
    public bool IsExplosive=>itemType==CombatItemType.RPG || itemType==CombatItemType.C4;
}
