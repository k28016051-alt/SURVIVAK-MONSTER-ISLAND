using UnityEngine;

[CreateAssetMenu(fileName="CreatureProfile",menuName="SURVIVAK/Профиль существа")]
public class CreatureProfile : ScriptableObject
{
    [Header("Описание")]
    public string creatureName="Новое существо";
    [TextArea] public string description;
    public CreatureAI.CreatureRole role=CreatureAI.CreatureRole.Predator;

    [Header("Характеристики")]
    [Min(1)] public float health=150;
    [Min(0)] public float moveSpeed=3;
    [Min(0)] public float detectionRange=14;
    [Min(0)] public float attackRange=2.5f;
    [Min(0)] public float damage=15;
    [Min(.1f)] public float attackCooldown=2;

    [Header("Лут")]
    public CreatureLootTable lootTable;

    [Header("Приручение")]
    public InventoryItemData preferredFood;
    [Min(1)] public int foodRequired=5;
    public bool rideable;
    public bool canFly;
    [Min(0)] public float flightSpeed=9;
    [Min(0)] public float flightVerticalSpeed=6;
}