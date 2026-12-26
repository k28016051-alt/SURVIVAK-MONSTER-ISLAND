using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
[RequireComponent(typeof(Rigidbody))]
public class DroppedItemPickup : MonoBehaviour
{
    [SerializeField] private InventoryItemData item;
    [SerializeField, Min(1)] private int amount = 1;
    private bool collected;

    public void SetItem(InventoryItemData newItem, int newAmount)
    {
        item = newItem;
        amount = Mathf.Max(1, newAmount);
        gameObject.name = "Выпавший предмет - " + (item != null ? item.ItemName : "Неизвестно");
    }

    private void Awake()
    {
        SphereCollider trigger = GetComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 1.1f;

        Rigidbody body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected || item == null) return;

        ItemInventory inventory = other.GetComponentInParent<ItemInventory>();
        if (inventory == null) return;

        int leftOver = inventory.AddItem(item, amount);
        if (leftOver <= 0)
        {
            collected = true;
            Destroy(gameObject);
        }
        else
        {
            amount = leftOver;
            Debug.Log("SURVIVAK: инвентарь заполнен. Часть предметов осталась на земле.");
        }
    }
}