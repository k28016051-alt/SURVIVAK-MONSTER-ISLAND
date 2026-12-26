using UnityEngine;
using Unity.Netcode;

public class ScrapBarrel : MonoBehaviour
{
    [Header("Бочка со скрапом")]
    [SerializeField] private float durability = 30f;
    [SerializeField] private int minimumScrap = 3;
    [SerializeField] private int maximumScrap = 8;
    [SerializeField] private bool destroyed;

    public void Hit(float damage, Inventory inventory)
    {
        NetworkObject networkObject = GetComponent<NetworkObject>();
        if (networkObject != null && networkObject.IsSpawned &&
            (networkObject.NetworkManager == null || !networkObject.NetworkManager.IsServer)) return;
        if (destroyed || inventory == null || damage <= 0f) return;
        durability -= damage;
        if (durability > 0f) return;

        destroyed = true;
        int amount = Random.Range(minimumScrap, maximumScrap + 1);
        inventory.Add(ResourceNode.ResourceType.Scrap, amount);
        Debug.Log($"Бочка разбита. Получено скрапа: {amount}");
        if (networkObject != null && networkObject.IsSpawned) networkObject.Despawn(true);
        else Destroy(gameObject);
    }
}