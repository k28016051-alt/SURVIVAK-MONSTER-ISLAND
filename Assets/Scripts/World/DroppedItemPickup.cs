using Unity.Netcode;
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
        NetworkObject pickupNetworkObject = GetComponent<NetworkObject>();
        if (pickupNetworkObject != null && pickupNetworkObject.IsSpawned && (pickupNetworkObject.NetworkManager == null || !pickupNetworkObject.NetworkManager.IsServer)) return;

        NetworkObject playerNetworkObject = other.GetComponentInParent<NetworkObject>();
        if (playerNetworkObject != null && playerNetworkObject.IsSpawned && (playerNetworkObject.NetworkManager == null || !playerNetworkObject.NetworkManager.IsServer)) return;
        if (pickupNetworkObject != null && pickupNetworkObject.IsSpawned &&
            (playerNetworkObject == null || !playerNetworkObject.IsSpawned)) return;

        ItemInventory inventory = other.GetComponentInParent<ItemInventory>();
        if (inventory == null) return;

        int leftOver = inventory.AddItem(item, amount);
        if (leftOver <= 0)
        {
            collected = true;
            if (pickupNetworkObject != null && pickupNetworkObject.IsSpawned)
            {
                if (pickupNetworkObject.NetworkManager != null && pickupNetworkObject.NetworkManager.IsServer) pickupNetworkObject.Despawn(true);
            }
            else Destroy(gameObject);
        }
        else
        {
            amount = leftOver;
            Debug.Log("SURVIVAK: инвентарь заполнен. Часть предметов осталась на земле.");
        }
    }
}