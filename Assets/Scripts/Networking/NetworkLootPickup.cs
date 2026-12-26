using Unity.Netcode;
using UnityEngine;

/// <summary>Server-owned pickup. Put on a dropped-item prefab with NetworkObject and trigger collider.</summary>
[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(Collider))]
public class NetworkLootPickup : NetworkBehaviour
{
    [SerializeField] private InventoryItemData item;
    [SerializeField, Min(1)] private int amount = 1;
    private bool collected;

    public void Configure(InventoryItemData data, int count)
    {
        if (IsSpawned && !IsServer) return;
        item = data;
        amount = Mathf.Clamp(count, 1, 9999);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer || !IsSpawned || collected || item == null) return;
        ItemInventory inventory = other.GetComponentInParent<ItemInventory>();
        NetworkObject playerObject = other.GetComponentInParent<NetworkObject>();
        if (inventory == null || playerObject == null || !playerObject.IsSpawned) return;

        int left = inventory.AddItem(item, amount);
        int accepted = amount - left;
        if (accepted <= 0) return;
        amount = left;
        if (amount <= 0)
        {
            collected = true;
            NetworkObject.Despawn(true);
        }
    }
}
