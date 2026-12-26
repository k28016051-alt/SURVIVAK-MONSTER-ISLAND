using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(SphereCollider))]
[RequireComponent(typeof(Rigidbody))]
public class DroppedItemPickup : NetworkBehaviour
{
    [SerializeField] private InventoryItemData[] itemCatalog;
    [SerializeField] private InventoryItemData item;
    [SerializeField, Min(1)] private int amount = 1;
    private readonly NetworkVariable<FixedString64Bytes> replicatedItemName = new NetworkVariable<FixedString64Bytes>(
        default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private readonly NetworkVariable<int> replicatedAmount = new NetworkVariable<int>(0,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private bool collected;

    public void SetItem(InventoryItemData newItem, int newAmount)
    {
        // Called by the server before Spawn, or on an offline drop.
        if (IsSpawned && !IsServer) return;
        item = newItem;
        amount = Mathf.Max(1, newAmount);
        gameObject.name = "Выпавший предмет - " + (item != null ? item.ItemName : "Неизвестно");
        if (IsSpawned && IsServer) PublishItem();
    }

    public override void OnNetworkSpawn()
    {
        replicatedItemName.OnValueChanged += OnItemChanged;
        replicatedAmount.OnValueChanged += OnAmountChanged;
        if (IsServer) PublishItem();
        else ApplyReplicatedItem();
    }

    public override void OnNetworkDespawn()
    {
        replicatedItemName.OnValueChanged -= OnItemChanged;
        replicatedAmount.OnValueChanged -= OnAmountChanged;
    }

    private void PublishItem()
    {
        if (!IsServer || item == null) return;
        replicatedItemName.Value = new FixedString64Bytes(item.name);
        replicatedAmount.Value = Mathf.Max(1, amount);
    }

    private void OnItemChanged(FixedString64Bytes previous, FixedString64Bytes current) => ApplyReplicatedItem();
    private void OnAmountChanged(int previous, int current) => ApplyReplicatedItem();

    private void ApplyReplicatedItem()
    {
        if (IsServer) return;
        string assetName = replicatedItemName.Value.ToString();
        item = null;
        if (!string.IsNullOrEmpty(assetName) && itemCatalog != null)
            foreach (InventoryItemData candidate in itemCatalog)
                if (candidate != null && candidate.name == assetName) { item = candidate; break; }
        amount = Mathf.Max(0, replicatedAmount.Value);
        gameObject.name = "Выпавший предмет - " + (item != null ? item.ItemName : assetName);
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
        if (IsSpawned && !IsServer) return;
        NetworkObject playerNetworkObject = other.GetComponentInParent<NetworkObject>();
        if (IsSpawned && (playerNetworkObject == null || !playerNetworkObject.IsSpawned ||
            playerNetworkObject.NetworkManager == null || !playerNetworkObject.NetworkManager.IsServer)) return;

        ItemInventory inventory = other.GetComponentInParent<ItemInventory>();
        if (inventory == null) return;
        int leftOver = inventory.AddItem(item, amount);
        int accepted = amount - leftOver;
        if (accepted <= 0) return;
        amount = leftOver;
        if (IsSpawned) replicatedAmount.Value = leftOver;
        if (leftOver <= 0)
        {
            collected = true;
            if (IsSpawned) NetworkObject.Despawn(true);
            else Destroy(gameObject);
        }
    }
}
