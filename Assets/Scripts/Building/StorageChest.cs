using System;
using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(NetworkObject))]
public class StorageChest : NetworkBehaviour
{
    [Header("Вместимость сундука (всего предметов)")]
    [SerializeField] private int capacity = 500;

    private int wood;
    private int stone;
    private int fiber;
    private int metal;
    private int highQualityMetal;
    private readonly NetworkVariable<int> netWood = new NetworkVariable<int>(0);
    private readonly NetworkVariable<int> netStone = new NetworkVariable<int>(0);
    private readonly NetworkVariable<int> netFiber = new NetworkVariable<int>(0);
    private readonly NetworkVariable<int> netMetal = new NetworkVariable<int>(0);
    private readonly NetworkVariable<int> netHighQualityMetal = new NetworkVariable<int>(0);

    public override void OnNetworkSpawn()
    {
        netWood.OnValueChanged += OnNetworkContentsChanged;
        netStone.OnValueChanged += OnNetworkContentsChanged;
        netFiber.OnValueChanged += OnNetworkContentsChanged;
        netMetal.OnValueChanged += OnNetworkContentsChanged;
        netHighQualityMetal.OnValueChanged += OnNetworkContentsChanged;
        if (IsServer) PublishContents(); else ApplyNetworkContents();
    }

    public override void OnNetworkDespawn()
    {
        netWood.OnValueChanged -= OnNetworkContentsChanged;
        netStone.OnValueChanged -= OnNetworkContentsChanged;
        netFiber.OnValueChanged -= OnNetworkContentsChanged;
        netMetal.OnValueChanged -= OnNetworkContentsChanged;
        netHighQualityMetal.OnValueChanged -= OnNetworkContentsChanged;
    }

    private void OnNetworkContentsChanged(int previous, int current) { if (!IsServer) ApplyNetworkContents(); }
    private void ApplyNetworkContents()
    {
        wood = netWood.Value; stone = netStone.Value; fiber = netFiber.Value;
        metal = netMetal.Value; highQualityMetal = netHighQualityMetal.Value;
    }
    private void PublishContents()
    {
        if (!IsServer || !IsSpawned) return;
        netWood.Value = wood; netStone.Value = stone; netFiber.Value = fiber;
        netMetal.Value = metal; netHighQualityMetal.Value = highQualityMetal;
    }

    [Serializable] private class ChestSaveData { public int wood; public int stone; public int fiber; public int metal; public int highQualityMetal; }

    public int Capacity => Mathf.Max(0, capacity);
    public int StoredTotal => wood + stone + fiber + metal + highQualityMetal;

    public int GetAmount(ResourceNode.ResourceType type)
    {
        switch (type)
        {
            case ResourceNode.ResourceType.Wood: return wood;
            case ResourceNode.ResourceType.Stone: return stone;
            case ResourceNode.ResourceType.Fiber: return fiber;
            case ResourceNode.ResourceType.Metal: return metal;
            case ResourceNode.ResourceType.HighQualityMetal: return highQualityMetal;
            default: return 0;
        }
    }

    public int Deposit(Inventory inventory, ResourceNode.ResourceType type, int requested)
    {
        if (IsSpawned && !IsServer) return 0;
        if (inventory == null || requested <= 0) return 0;

        int free = Capacity - StoredTotal;
        int amount = Mathf.Min(requested, free);
        if (amount <= 0 || !inventory.Spend(type, amount)) return 0;

        Change(type, amount);
        return amount;
    }

    public int Withdraw(Inventory inventory, ResourceNode.ResourceType type, int requested)
    {
        if (IsSpawned && !IsServer) return 0;
        if (inventory == null || requested <= 0) return 0;

        int amount = Mathf.Min(requested, GetAmount(type));
        if (amount <= 0 || !inventory.Add(type, amount)) return 0;

        Change(type, -amount);
        return amount;
    }

    public string SaveToJson()
    {
        return JsonUtility.ToJson(new ChestSaveData { wood = wood, stone = stone, fiber = fiber, metal = metal, highQualityMetal = highQualityMetal });
    }

    public void LoadFromJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return;
        try
        {
            ChestSaveData data = JsonUtility.FromJson<ChestSaveData>(json);
            if (data == null) return;
            wood = Mathf.Max(0, data.wood);
            stone = Mathf.Max(0, data.stone);
            fiber = Mathf.Max(0, data.fiber);
            metal = Mathf.Max(0, data.metal);
            highQualityMetal = Mathf.Max(0, data.highQualityMetal);
            int excess = Mathf.Max(0, StoredTotal - Capacity);
            if (excess > 0) highQualityMetal = Mathf.Max(0, highQualityMetal - excess);
        }
        catch (Exception e) { Debug.LogWarning("SURVIVAK: ошибка загрузки сундука: " + e.Message); }
    }

    private void Change(ResourceNode.ResourceType type, int amount)
    {
        switch (type)
        {
            case ResourceNode.ResourceType.Wood: wood += amount; break;
            case ResourceNode.ResourceType.Stone: stone += amount; break;
            case ResourceNode.ResourceType.Fiber: fiber += amount; break;
            case ResourceNode.ResourceType.Metal: metal += amount; break;
            case ResourceNode.ResourceType.HighQualityMetal: highQualityMetal += amount; break;
        }
        PublishContents();
    }
}
