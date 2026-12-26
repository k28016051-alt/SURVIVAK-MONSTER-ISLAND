using UnityEngine;

public class ResourceNode : MonoBehaviour
{
    public enum ResourceType
    {
        Wood,
        Stone,
        Fiber,
        Metal,
        HighQualityMetal
    }

    [SerializeField] private ResourceType resourceType = ResourceType.Wood;
    [SerializeField] private int amountRemaining = 10;
    [SerializeField] private int amountPerHit = 1;

    public ResourceType Type => resourceType;
    public int AmountRemaining => amountRemaining;

    public int Harvest()
    {
        if (amountRemaining <= 0) return 0;

        int gathered = Mathf.Min(amountPerHit, amountRemaining);
        amountRemaining -= gathered;

        if (amountRemaining <= 0)
            gameObject.SetActive(false);

        return gathered;
    }
}
