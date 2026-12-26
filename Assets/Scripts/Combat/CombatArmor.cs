using UnityEngine;

public class CombatArmor : MonoBehaviour
{
    [SerializeField] private CombatItemData equippedArmor;
    [SerializeField,Min(0f)] private float currentDurability;
    public CombatItemData EquippedArmor=>equippedArmor;
    public float CurrentDurability=>currentDurability;

    public bool Equip(CombatItemData armor)
    {
        if(armor==null || !armor.IsArmor)return false;
        equippedArmor=armor;
        currentDurability=armor.Durability;
        return true;
    }

    public void ApplyServerArmorState(CombatItemData armor, float durability)
    {
        equippedArmor = armor != null && armor.IsArmor ? armor : null;
        currentDurability = equippedArmor != null ? Mathf.Clamp(durability, 0f, equippedArmor.Durability) : 0f;
    }

    public float Absorb(float incomingDamage)
    {
        if(equippedArmor==null || currentDurability<=0f || incomingDamage<=0f)return incomingDamage;
        float blocked=incomingDamage*equippedArmor.DamageReduction;
        currentDurability=Mathf.Max(0f,currentDurability-blocked);
        if(currentDurability<=0f)
        {
            Debug.Log("SURVIVAK: броня сломалась: "+equippedArmor.DisplayName);
            equippedArmor=null;
        }
        return incomingDamage-blocked;
    }

    public bool Repair(float amount)
    {
        if(equippedArmor==null || amount<=0f)return false;
        currentDurability=Mathf.Min(equippedArmor.Durability,currentDurability+amount);
        return true;
    }
}
