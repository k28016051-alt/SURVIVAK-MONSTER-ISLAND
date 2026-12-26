using System;
using System.Collections.Generic;
using UnityEngine;

public class ItemInventory : MonoBehaviour
{
    [Serializable] public class Slot { public InventoryItemData item; [Min(0)] public int amount; }
    [Serializable] private class SaveData { public List<SaveSlot> slots = new List<SaveSlot>(); }
    [Serializable] private class SaveSlot { public string itemAssetName; public int amount; }

    [SerializeField, Min(1)] private int slotCount = 24;
    [SerializeField] private List<Slot> slots = new List<Slot>();
    public int SlotCount => slots.Count;
    public Slot GetSlot(int index) => index >= 0 && index < slots.Count ? slots[index] : null;
    public event Action OnInventoryChanged;

    private void Awake()
    {
        while (slots.Count < slotCount) slots.Add(new Slot());
        while (slots.Count > slotCount) slots.RemoveAt(slots.Count - 1);
    }


    /// <summary>Применяет подтверждённый сервером слот на клиенте.</summary>
    public void SetSlotFromNetwork(int index, InventoryItemData item, int amount)
    {
        if (index < 0 || index >= slots.Count) return;
        Slot slot = slots[index];
        slot.item = item;
        slot.amount = item != null ? Mathf.Clamp(amount, 0, item.MaxStack) : 0;
        OnInventoryChanged?.Invoke();
    }

    // Возвращает количество, которое не поместилось.
    public int AddItem(InventoryItemData item, int amount)
    {
        if (item == null || amount <= 0) return amount;
        for (int i = 0; i < slots.Count && amount > 0; i++)
        {
            Slot s = slots[i]; if (s.item != item || s.amount >= item.MaxStack) continue;
            int n = Mathf.Min(amount, item.MaxStack - s.amount); s.amount += n; amount -= n;
        }
        for (int i = 0; i < slots.Count && amount > 0; i++)
        {
            Slot s = slots[i]; if (s.item != null) continue;
            int n = Mathf.Min(amount, item.MaxStack); s.item = item; s.amount = n; amount -= n;
        }
        OnInventoryChanged?.Invoke(); return amount;
    }

    // Использует одну единицу еды или воды из выбранного слота.
    public bool UseItem(int index, SurvivalNeeds needs)
    {
        Slot slot = GetSlot(index);
        if (slot == null || slot.item == null || needs == null || !slot.item.IsConsumable) return false;

        if (slot.item.SurvivalType == SurvivalItemType.Food) needs.Eat(slot.item.RestoreAmount);
        else if (slot.item.SurvivalType == SurvivalItemType.Water) needs.Drink(slot.item.RestoreAmount);
        else return false;

        slot.amount--;
        if (slot.amount <= 0) { slot.amount = 0; slot.item = null; }
        OnInventoryChanged?.Invoke();
        return true;
    }

    // Экипирует акваланг из выбранного слота. Предмет переносится в слот экипировки компонента.
    public bool EquipScubaTank(int slotIndex)
    {
        Slot slot = GetSlot(slotIndex);
        if (slot == null || slot.item == null || !slot.item.IsScubaTank || slot.amount < 1) return false;
        ScubaTankEquipment equipment = GetComponent<ScubaTankEquipment>();
        if (equipment == null) equipment = gameObject.AddComponent<ScubaTankEquipment>();
        if (equipment.IsEquipped) return false;

        InventoryItemData tank = slot.item;
        slot.amount--;
        if (slot.amount <= 0) { slot.amount = 0; slot.item = null; }
        equipment.EquipTank(200f, tank);
        OnInventoryChanged?.Invoke();
        Debug.Log("SURVIVAK: акваланг экипирован. Запас кислорода увеличен.");
        return true;
    }

    // Снимает акваланг, только если для него есть место в инвентаре.
    public bool UnequipScubaTank(InventoryItemData tankItem)
    {
        ScubaTankEquipment equipment = GetComponent<ScubaTankEquipment>();
        if (equipment == null || !equipment.IsEquipped || tankItem == null || !tankItem.IsScubaTank) return false;
        if (AddItem(tankItem, 1) > 0) return false;
        equipment.UnequipTank();
        Debug.Log("SURVIVAK: акваланг снят.");
        return true;
    }

    public int CountItem(InventoryItemData item)
    {
        if (item == null) return 0;
        int total = 0;
        foreach (Slot slot in slots) if (slot.item == item) total += slot.amount;
        return total;
    }

    public bool HasItem(InventoryItemData item, int amount)
    {
        return item != null && amount > 0 && CountItem(item) >= amount;
    }

    public bool RemoveItem(InventoryItemData item, int amount)
    {
        if (!HasItem(item, amount)) return false;
        int remaining = amount;
        for (int i = 0; i < slots.Count && remaining > 0; i++)
        {
            Slot slot = slots[i];
            if (slot.item != item) continue;
            int take = Mathf.Min(slot.amount, remaining);
            slot.amount -= take;
            remaining -= take;
            if (slot.amount <= 0) { slot.amount = 0; slot.item = null; }
        }
        OnInventoryChanged?.Invoke();
        return true;
    }

    public bool RemoveFromSlot(int index, int amount)
    {
        Slot s = GetSlot(index); if (s == null || s.item == null || amount <= 0 || s.amount < amount) return false;
        s.amount -= amount; if (s.amount == 0) s.item = null;
        OnInventoryChanged?.Invoke(); return true;
    }

    public bool MoveOrMerge(int from, int to)
    {
        if (from == to) return false;
        Slot a = GetSlot(from), b = GetSlot(to);
        if (a == null || b == null || a.item == null) return false;
        if (b.item == null) { b.item = a.item; b.amount = a.amount; a.item = null; a.amount = 0; }
        else if (b.item == a.item && b.amount < b.item.MaxStack)
        {
            int n = Mathf.Min(a.amount, b.item.MaxStack - b.amount); b.amount += n; a.amount -= n;
            if (a.amount == 0) a.item = null;
        }
        else { InventoryItemData item = a.item; int n = a.amount; a.item = b.item; a.amount = b.amount; b.item = item; b.amount = n; }
        OnInventoryChanged?.Invoke(); return true;
    }

    public bool SplitStack(int index)
    {
        Slot s = GetSlot(index); if (s == null || s.item == null || s.amount < 2) return false;
        for (int i = 0; i < slots.Count; i++) if (i != index && slots[i].item == null)
        {
            int half = s.amount / 2; s.amount -= half; slots[i].item = s.item; slots[i].amount = half;
            OnInventoryChanged?.Invoke(); return true;
        }
        return false;
    }

    // Создаёт на земле отдельную стопку для каждого теряемого предмета.
    public void DropItemsMarkedForDeath(Vector3 dropPosition, GameObject dropPrefab)
    {
        bool changed = false;
        int dropIndex = 0;
        foreach (Slot slot in slots)
        {
            if (slot.item == null || !slot.item.LoseOnDeath || slot.amount <= 0) continue;

            Vector3 offset = new Vector3(
                Mathf.Cos(dropIndex * 1.7f) * 0.8f,
                0.25f,
                Mathf.Sin(dropIndex * 1.7f) * 0.8f);
            GameObject drop = dropPrefab != null
                ? Instantiate(dropPrefab, dropPosition + offset, Quaternion.identity)
                : GameObject.CreatePrimitive(PrimitiveType.Sphere);

            if (dropPrefab == null)
            {
                drop.transform.position = dropPosition + offset;
                drop.transform.localScale = Vector3.one * 0.35f;
            }

            DroppedItemPickup pickup = drop.GetComponent<DroppedItemPickup>();
            if (pickup == null) pickup = drop.AddComponent<DroppedItemPickup>();
            pickup.SetItem(slot.item, slot.amount);

            Unity.Netcode.NetworkObject playerNetworkObject = GetComponent<Unity.Netcode.NetworkObject>();
            if (playerNetworkObject != null && playerNetworkObject.IsSpawned)
            {
                Unity.Netcode.NetworkObject dropNetworkObject = drop.GetComponent<Unity.Netcode.NetworkObject>();
                if (playerNetworkObject.NetworkManager != null && playerNetworkObject.NetworkManager.IsServer && dropNetworkObject != null && !dropNetworkObject.IsSpawned)
                    dropNetworkObject.Spawn(true);
                else if (playerNetworkObject.NetworkManager != null && playerNetworkObject.NetworkManager.IsServer && dropNetworkObject == null)
                    Debug.LogWarning("SURVIVAK: сетевой дроп требует NetworkObject на prefab выпавшего предмета.");
            }

            slot.item = null;
            slot.amount = 0;
            changed = true;
            dropIndex++;
        }

        if (changed) OnInventoryChanged?.Invoke();
        Debug.Log("SURVIVAK: потерянные предметы выпали рядом с игроком.");
    }

    // Сохраняет имя Unity-ассета предмета и количество в каждом слоте.
    public string SaveToJson()
    {
        SaveData data = new SaveData();
        foreach (Slot slot in slots)
            data.slots.Add(new SaveSlot {
                itemAssetName = slot.item != null ? slot.item.name : "",
                amount = slot.item != null ? slot.amount : 0
            });
        return JsonUtility.ToJson(data);
    }

    // Каталог — все InventoryItemData, используемые в игре.
    public void LoadFromJson(string json, InventoryItemData[] catalog)
    {
        if (string.IsNullOrEmpty(json)) return;
        SaveData data;
        try { data = JsonUtility.FromJson<SaveData>(json); }
        catch (Exception e) { Debug.LogWarning("SURVIVAK: не удалось прочитать сохранение инвентаря: " + e.Message); return; }
        if (data == null || data.slots == null) return;

        foreach (Slot slot in slots) { slot.item = null; slot.amount = 0; }
        int count = Mathf.Min(slots.Count, data.slots.Count);
        for (int i = 0; i < count; i++)
        {
            SaveSlot saved = data.slots[i];
            if (saved == null || string.IsNullOrEmpty(saved.itemAssetName) || saved.amount <= 0) continue;
            InventoryItemData found = null;
            if (catalog != null)
                foreach (InventoryItemData candidate in catalog)
                    if (candidate != null && candidate.name == saved.itemAssetName) { found = candidate; break; }
            if (found != null)
            {
                slots[i].item = found;
                slots[i].amount = Mathf.Clamp(saved.amount, 1, found.MaxStack);
            }
            else Debug.LogWarning("SURVIVAK: предмет '" + saved.itemAssetName + "' отсутствует в каталоге сохранения.");
        }
        OnInventoryChanged?.Invoke();
    }
}