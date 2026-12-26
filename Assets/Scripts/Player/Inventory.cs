using UnityEngine;

public class Inventory : MonoBehaviour
{
    [Header("Ресурсы")]
    [SerializeField] private int wood;
    [SerializeField] private int stone;
    [SerializeField] private int fiber;
    [SerializeField] private int metal;
    [SerializeField] private int highQualityMetal;
    [SerializeField] private int scrap;

    public int Wood => wood;
    public int Stone => stone;
    public int Fiber => fiber;
    public int Metal => metal;
    public int HighQualityMetal => highQualityMetal;
    public int Scrap => scrap;


    /// <summary>Применяет ресурсный снимок, полученный от сервера.</summary>
    public void SetResourcesFromNetwork(int newWood, int newStone, int newFiber, int newMetal, int newHighQualityMetal, int newScrap)
    {
        wood = Mathf.Max(0, newWood);
        stone = Mathf.Max(0, newStone);
        fiber = Mathf.Max(0, newFiber);
        metal = Mathf.Max(0, newMetal);
        highQualityMetal = Mathf.Max(0, newHighQualityMetal);
        scrap = Mathf.Max(0, newScrap);
    }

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
            case ResourceNode.ResourceType.Scrap: scrap += amount; break;
            default: return false;
        }
        Debug.Log($"Ресурсы: дерево={wood}, камень={stone}, волокно={fiber}, металл={metal}, металл высокого качества={highQualityMetal}, скрап={scrap}");
        return true;
    }

    public bool Has(ResourceNode.ResourceType type, int amount) => amount >= 0 && GetAmount(type) >= amount;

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
            case ResourceNode.ResourceType.Scrap: scrap -= amount; break;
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
            case ResourceNode.ResourceType.Scrap: return scrap;
            default: return 0;
        }
    }
}