using UnityEngine;

public class Inventory : MonoBehaviour
{
    [Header("Resource totals")]
    [SerializeField] private int wood;
    [SerializeField] private int stone;
    [SerializeField] private int fiber;

    public int Wood => wood;
    public int Stone => stone;
    public int Fiber => fiber;

    public bool Add(ResourceNode.ResourceType type, int amount)
    {
        if (amount <= 0) return false;

        switch (type)
        {
            case ResourceNode.ResourceType.Wood:
                wood += amount;
                break;
            case ResourceNode.ResourceType.Stone:
                stone += amount;
                break;
            case ResourceNode.ResourceType.Fiber:
                fiber += amount;
                break;
            default:
                return false;
        }

        Debug.Log($"Inventory: wood={wood}, stone={stone}, fiber={fiber}");
        return true;
    }
}
