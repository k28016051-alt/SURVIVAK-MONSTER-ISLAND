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
    private NetworkList<SlotData> replicatedSlots;
    private ItemInventory localInventory;
    private bool applying;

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

    [ServerRpc]
    private void MoveSlotServerRpc(int from, int to)
    {
        if (localInventory == null || from < 0 || to < 0 ||
            from >= localInventory.SlotCount || to >= localInventory.SlotCount || from == to) return;
        if (localInventory.MoveOrMerge(from, to)) PublishInventory();
    }

    [ServerRpc]
    private void SplitSlotServerRpc(int slot)
    {
        if (localInventory == null || slot < 0 || slot >= localInventory.SlotCount) return;
        if (localInventory.SplitStack(slot)) PublishInventory();
    }

    [ServerRpc]
    private void UseSlotServerRpc(int slot)
    {
        if (localInventory == null || slot < 0 || slot >= localInventory.SlotCount) return;
        SurvivalNeeds needs = GetComponent<SurvivalNeeds>();
        if (needs != null && localInventory.UseItem(slot, needs)) PublishInventory();
    }

    [ServerRpc]
    private void EquipScubaServerRpc(int slot)
    {
        if (localInventory == null || slot < 0 || slot >= localInventory.SlotCount) return;
        if (localInventory.EquipScubaTank(slot)) PublishInventory();
    }

    [ServerRpc]
    private void UnequipScubaServerRpc()
    {
        ScubaTankEquipment equipment = GetComponent<ScubaTankEquipment>();
        if (equipment == null || !equipment.IsEquipped || equipment.EquippedItem == null) return;
        if (localInventory != null && localInventory.UnequipScubaTank(equipment.EquippedItem))
            PublishInventory();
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
