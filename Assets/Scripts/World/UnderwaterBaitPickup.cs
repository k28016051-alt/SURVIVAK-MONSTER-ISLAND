using UnityEngine;

/// <summary>Сбор подводной водорослевой приманки для приручения.</summary>
public class UnderwaterBaitPickup : MonoBehaviour
{
    [SerializeField] private InventoryItemData baitItem;
    [SerializeField, Min(1)] private int amount = 1;
    [SerializeField] private bool collected;

    public void Configure(InventoryItemData item, int count = 1)
    {
        baitItem = item;
        amount = Mathf.Max(1, count);
        collected = false;
    }

    public bool TryCollect(ItemInventory inventory)
    {
        if (collected || inventory == null || baitItem == null) return false;
        ThirdPersonPlayer player = inventory.GetComponent<ThirdPersonPlayer>();
        if (player == null || !player.IsSwimming) return false;
        if (inventory.AddItem(baitItem, amount) > 0)
        {
            Debug.Log("SURVIVAK: в инвентаре нет места для приманки.");
            return false;
        }

        collected = true;
        Debug.Log("SURVIVAK: собрана водорослевая приманка x" + amount);
        Destroy(gameObject);
        return true;
    }
}
