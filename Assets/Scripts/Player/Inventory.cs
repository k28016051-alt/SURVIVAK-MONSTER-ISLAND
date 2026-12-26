using UnityEngine;

public class Inventory : MonoBehaviour
{
    [Header("Ресурсы")]
    [SerializeField] private int wood;
    [SerializeField] private int stone;
    [SerializeField] private int fiber;
    [SerializeField] private int metal;
    [SerializeField] private int highQualityMetal;

    public int Wood => wood;
    public int Stone => stone;
    public int Fiber => fiber;
    public int Metal => metal;
    public int HighQualityMetal => highQualityMetal;

    public bool Add(ResourceNode.ResourceType type, int amount)
    {
        if (amount <= 0) return false;

        switch (type)
        {
            case ResourceNode.ResourceType.Wood: wood += amount; break;
            case ResourceNode.ResourceType.Stone: stone += amount; break;
            case ResourceNode.ResourceType.Fiber: fiber += amount; break;
            case ResourceNode.ResourceType.Metal: metal += amount; break;
            case ResourceNode.ResourceType.HighQualityMetal: highQualityMetal += amount; break;
            default: return false;
        }

        Debug.Log($"Ресурсы: дерево={wood}, камень={stone}, волокно={fiber}, металл={metal}, металл высокого качества={highQualityMetal}");
        return true;
    }

    public bool Has(ResourceNode.ResourceType type, int amount)
    {
        if (amount < 0) return false;
        return GetAmount(type) >= amount;
    }

    public bool Spend(ResourceNode.ResourceType type, int amount)
    {
        if (amount <= 0 || !Has(type, amount)) return false;

        switch (type)
        {
            case ResourceNode.ResourceType.Wood: wood -= amount; break;
            case ResourceNode.ResourceType.Stone: stone -= amount; break;
            case ResourceNode.ResourceType.Fiber: fiber -= amount; break;
            case ResourceNode.ResourceType.Metal: metal -= amount; break;
            case ResourceNode.ResourceType.HighQualityMetal: highQualityMetal -= amount; break;
            default: return false;
        }

        return true;
    }

    private int GetAmount(ResourceNode.ResourceType type)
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
}
