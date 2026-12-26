using UnityEngine;

// Подключите визуальные префабы брони в Inspector.
// Логическая защита остаётся в DinosaurEquipment.
public class DinosaurArmorVisuals : MonoBehaviour
{
    [SerializeField] private DinosaurEquipment equipment;
    [SerializeField] private GameObject lightArmor;
    [SerializeField] private GameObject reinforcedArmor;
    [SerializeField] private GameObject legendaryArmor;
    [SerializeField] private float refreshInterval = 0.25f;
    private float nextRefresh;

    private void Awake()
    {
        if (equipment == null) equipment = GetComponent<DinosaurEquipment>();
        Refresh();
    }

    private void Update()
    {
        if (Time.time < nextRefresh) return;
        nextRefresh = Time.time + Mathf.Max(0.05f, refreshInterval);
        Refresh();
    }

    public void Refresh()
    {
        bool active = equipment != null && equipment.HasArmor && equipment.ArmorDurability > 0f;
        Set(lightArmor, active && equipment.ArmorDamageReduction < 0.25f);
        Set(reinforcedArmor, active && equipment.ArmorDamageReduction >= 0.25f && equipment.ArmorDamageReduction < 0.5f);
        Set(legendaryArmor, active && equipment.ArmorDamageReduction >= 0.5f);
    }

    private static void Set(GameObject target, bool value)
    {
        if (target != null && target.activeSelf != value) target.SetActive(value);
    }
}
