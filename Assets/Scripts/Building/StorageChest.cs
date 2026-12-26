using UnityEngine;

public class StorageChest : MonoBehaviour
{
    [Header("Вместимость сундука (всего предметов)")]
    [SerializeField] private int capacity = 500;

    private int wood;
    private int stone;
    private int fiber;
    private int metal;
    private int highQualityMetal;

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
        if (inventory == null || requested <= 0) return 0;

        int free = Capacity - StoredTotal;
        int amount = Mathf.Min(requested, free);
        if (amount <= 0 || !inventory.Spend(type, amount)) return 0;

        Change(type, amount);
        return amount;
    }

    public int Withdraw(Inventory inventory, ResourceNode.ResourceType type, int requested)
    {
        if (inventory == null || requested <= 0) return 0;

        int amount = Mathf.Min(requested, GetAmount(type));
        if (amount <= 0 || !inventory.Add(type, amount)) return 0;

        Change(type, -amount);
        return amount;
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
    }
}
