using UnityEngine;

public class ScrapBarrel : MonoBehaviour
{
    [Header("Бочка со скрапом")]
    [SerializeField] private float durability = 30f;
    [SerializeField] private int minimumScrap = 3;
    [SerializeField] private int maximumScrap = 8;
    [SerializeField] private bool destroyed;

    public void Hit(float damage, Inventory inventory)
    {
        if (destroyed || inventory == null || damage <= 0f) return;
        durability -= damage;
        if (durability > 0f) return;

        destroyed = true;
        int amount = Random.Range(minimumScrap, maximumScrap + 1);
        inventory.Add(ResourceNode.ResourceType.Scrap, amount);
        Debug.Log($"Бочка разбита. Получено скрапа: {amount}");
        Destroy(gameObject);
    }
}