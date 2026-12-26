using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>Серверный снимок старого ItemInventory для репликации слотов всем клиентам.</summary>
[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(ItemInventory))]
public class NetworkItemInventorySync : NetworkBehaviour
{
    public struct SlotData : INetworkSerializable, System.IEquatable<SlotData>
    {
        public FixedString64Bytes itemName;
        public int amount;
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        { serializer.SerializeValue(ref itemName); serializer.SerializeValue(ref amount); }
        public bool Equals(SlotData other) => itemName.Equals(other.itemName) && amount == other.amount;
    }

    [SerializeField] private InventoryItemData[] itemCatalog;
    [SerializeField] private GameObject droppedItemPrefab;
    private NetworkList<SlotData> replicatedSlots;
    private ItemInventory localInventory;
    private bool applying;
    private float nextInventoryAction;

    private void Awake()
    {
        localInventory = GetComponent<ItemInventory>();
        replicatedSlots = new NetworkList<SlotData>();
    }

    public override void OnNetworkSpawn()
    {
        replicatedSlots.OnListChanged += OnSlotsChanged;
        if (IsServer) PublishInventory();
        else ApplySnapshot();
        if (localInventory != null) localInventory.OnInventoryChanged += OnLocalInventoryChanged;
    }

    public override void OnNetworkDespawn()
    {
        if (replicatedSlots != null) replicatedSlots.OnListChanged -= OnSlotsChanged;
        if (localInventory != null) localInventory.OnInventoryChanged -= OnLocalInventoryChanged;
    }

    // Клиентские операции не меняют локальный инвентарь: они запрашивают сервер.
    public void RequestMove(int from, int to)
    {
        if (IsOwner && IsSpawned) MoveSlotServerRpc(from, to);
    }

    public void RequestSplit(int slot)
    {
        if (IsOwner && IsSpawned) SplitSlotServerRpc(slot);
    }

    public void RequestUse(int slot)
    {
        if (IsOwner && IsSpawned) UseSlotServerRpc(slot);
    }

    public void RequestEquipScuba(int slot)
    {
        if (IsOwner && IsSpawned) EquipScubaServerRpc(slot);
    }

    public void RequestUnequipScuba()
    {
        if (IsOwner && IsSpawned) UnequipScubaServerRpc();
    }

    public void RequestDrop(int slot)
    {
        if (IsOwner && IsSpawned) DropSlotServerRpc(slot);
    }

    public void RequestTransfer(int slot, NetworkObject targetPlayer, int amount)
    {
        if (IsOwner && IsSpawned && targetPlayer != null && targetPlayer.IsSpawned && amount > 0)
            TransferServerRpc(slot, new NetworkObjectReference(targetPlayer), amount);
    }

    [ServerRpc]
    private void TransferServerRpc(int slot, NetworkObjectReference targetReference, int amount)
    {
        if (!IsServer || localInventory == null || slot < 0 || slot >= localInventory.SlotCount ||
            amount < 1 || amount > 999 || !targetReference.TryGet(out NetworkObject target) ||
            target == null || !target.IsSpawned || target == NetworkObject ||
            Vector3.Distance(transform.position, target.transform.position) > 3.5f) return;

        NetworkPlayerAuthority sourceAuthority = GetComponent<NetworkPlayerAuthority>();
        NetworkPlayerAuthority targetAuthority = target.GetComponent<NetworkPlayerAuthority>();
        if (sourceAuthority == null || targetAuthority == null || sourceAuthority.Health.Value <= 0f ||
            targetAuthority.Health.Value <= 0f) return;
        ItemInventory.Slot sourceSlot = localInventory.GetSlot(slot);
        ItemInventory targetInventory = target.GetComponent<ItemInventory>();
        NetworkItemInventorySync targetSync = target.GetComponent<NetworkItemInventorySync>();
        if (sourceSlot == null || sourceSlot.item == null || sourceSlot.amount < amount ||
            targetInventory == null || targetSync == null) return;

        InventoryItemData item = sourceSlot.item;
        if (!localInventory.RemoveFromSlot(slot, amount)) return;
        int left = targetInventory.AddItem(item, amount);
        int accepted = amount - left;
        if (left > 0) localInventory.AddItem(item, left);
        if (accepted > 0)
        {
            PublishInventory();
            targetSync.ServerPublishInventory();
        }
    }

    public void ServerPublishInventory()
    {
        if (IsServer) PublishInventory();
    }

    [ServerRpc]
    private void MoveSlotServerRpc(int from, int to)
    {
        if (!CanMutateInventory()) return;
        if (localInventory == null || from < 0 || to < 0 ||
            from >= localInventory.SlotCount || to >= localInventory.SlotCount || from == to) return;
        if (localInventory.MoveOrMerge(from, to)) PublishInventory();
    }

    [ServerRpc]
    private void SplitSlotServerRpc(int slot)
    {
        if (!CanMutateInventory()) return;
        if (localInventory == null || slot < 0 || slot >= localInventory.SlotCount) return;
        if (localInventory.SplitStack(slot)) PublishInventory();
    }

    [ServerRpc]
    private void UseSlotServerRpc(int slot)
    {
        if (!CanMutateInventory()) return;
        if (localInventory == null || slot < 0 || slot >= localInventory.SlotCount) return;
        SurvivalNeeds needs = GetComponent<SurvivalNeeds>();
        if (needs != null && localInventory.UseItem(slot, needs)) PublishInventory();
    }

    [ServerRpc]
    private void DropSlotServerRpc(int slot)
    {
        if (!CanMutateInventory()) return;
        if (localInventory == null || droppedItemPrefab == null ||
            slot < 0 || slot >= localInventory.SlotCount) return;
        ItemInventory.Slot entry = localInventory.GetSlot(slot);
        if (entry == null || entry.item == null || entry.amount < 1) return;
        NetworkObject prefabNetworkObject = droppedItemPrefab.GetComponent<NetworkObject>();
        if (prefabNetworkObject == null) return;

        InventoryItemData droppedItem = entry.item;
        Vector3 position = transform.position + transform.forward * 1.2f + Vector3.up * 0.3f;
        GameObject dropped = Instantiate(droppedItemPrefab, position, Quaternion.identity);
        DroppedItemPickup pickup = dropped.GetComponent<DroppedItemPickup>();
        NetworkObject droppedNetworkObject = dropped.GetComponent<NetworkObject>();
        if (pickup == null || droppedNetworkObject == null) { Destroy(dropped); return; }
        pickup.SetItem(droppedItem, 1);
        if (!localInventory.RemoveFromSlot(slot, 1)) { Destroy(dropped); return; }
        droppedNetworkObject.Spawn(true);
        PublishInventory();
    }

    [ServerRpc]
    private void EquipScubaServerRpc(int slot)
    {
        if (!CanMutateInventory()) return;
        if (localInventory == null || slot < 0 || slot >= localInventory.SlotCount) return;
        if (localInventory.EquipScubaTank(slot)) PublishInventory();
    }

    [ServerRpc]
    private void UnequipScubaServerRpc()
    {
        if (!CanMutateInventory()) return;
        ScubaTankEquipment equipment = GetComponent<ScubaTankEquipment>();
        if (equipment == null || !equipment.IsEquipped || equipment.EquippedItem == null) return;
        if (localInventory != null && localInventory.UnequipScubaTank(equipment.EquippedItem))
            PublishInventory();
    }

    private bool CanMutateInventory()
    {
        if (!IsServer || !IsSpawned || localInventory == null || Time.time < nextInventoryAction) return false;
        NetworkPlayerAuthority authority = GetComponent<NetworkPlayerAuthority>();
        if (authority == null || authority.Health.Value <= 0f) return false;
        nextInventoryAction = Time.time + 0.08f;
        return true;
    }

    private void OnLocalInventoryChanged()
    {
        if (IsServer && !applying) PublishInventory();
    }

    private void PublishInventory()
    {
        if (!IsServer || localInventory == null) return;
        replicatedSlots.Clear();
        for (int i = 0; i < localInventory.SlotCount; i++)
        {
            ItemInventory.Slot slot = localInventory.GetSlot(i);
            replicatedSlots.Add(new SlotData {
                itemName = slot != null && slot.item != null ? new FixedString64Bytes(slot.item.name) : default,
                amount = slot != null && slot.item != null ? slot.amount : 0
            });
        }
    }

    private void OnSlotsChanged(NetworkListEvent<SlotData> change)
    {
        if (!IsServer) ApplySnapshot();
    }

    private void ApplySnapshot()
    {
        if (IsServer || localInventory == null) return;
        applying = true;
        int count = Mathf.Min(localInventory.SlotCount, replicatedSlots.Count);
        for (int i = 0; i < count; i++)
        {
            SlotData data = replicatedSlots[i];
            InventoryItemData found = null;
            string name = data.itemName.ToString();
            if (!string.IsNullOrEmpty(name) && itemCatalog != null)
                foreach (InventoryItemData item in itemCatalog)
                    if (item != null && item.name == name) { found = item; break; }
            localInventory.SetSlotFromNetwork(i, found, found != null ? Mathf.Clamp(data.amount, 0, found.MaxStack) : 0);
        }
        applying = false;
    }
}
