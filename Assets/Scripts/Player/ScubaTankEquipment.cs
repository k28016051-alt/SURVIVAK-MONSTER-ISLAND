using UnityEngine;

// Компонент экипировки акваланга. Добавляется на объект игрока.
// Интерфейс инвентаря пока не вызывает эти методы автоматически.
[DisallowMultipleComponent]
[RequireComponent(typeof(OxygenSystem))]
public class ScubaTankEquipment : MonoBehaviour
{
    [SerializeField, Min(1f)] private float defaultTankBonus = 200f;
    private OxygenSystem oxygen;
    public bool IsEquipped { get; private set; }
    public InventoryItemData EquippedItem { get; private set; }

    private void Awake()
    {
        oxygen = GetComponent<OxygenSystem>();
    }

    public void EquipTank()
    {
        EquipTank(defaultTankBonus);
    }

    public void EquipTank(float extraOxygen, InventoryItemData item = null)
    {
        if (oxygen == null) oxygen = GetComponent<OxygenSystem>();
        if (oxygen == null) return;
        oxygen.SetEquipmentOxygenBonus(Mathf.Max(1f, extraOxygen));
        oxygen.RefillWithEquipment();
        EquippedItem = item;\n        IsEquipped = true;
    }

    public void UnequipTank()
    {
        if (oxygen == null) oxygen = GetComponent<OxygenSystem>();
        if (oxygen == null) return;
        oxygen.SetEquipmentOxygenBonus(0f);
        EquippedItem = null;\n        IsEquipped = false;
    }
}
