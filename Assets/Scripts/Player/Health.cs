using UnityEngine;

public class Health : MonoBehaviour
{
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private bool destroyWhenHealthIsZero = false;
    [SerializeField] private bool dropMarkedItemsOnDeath = true;
    [SerializeField] private GameObject droppedItemPrefab;

    public float CurrentHealth { get; private set; }
    private bool deathHandled;

    private void Awake()
    {
        CurrentHealth = maxHealth;
    }

    public void TakeDamage(float damage)
    {
        if (damage <= 0f || CurrentHealth <= 0f)
            return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - damage);
        Debug.Log($"{name}: здоровье {CurrentHealth}/{maxHealth}");

        if (CurrentHealth <= 0f)
        {
            if (!deathHandled)
            {
                deathHandled = true;
                if (dropMarkedItemsOnDeath)
                {
                    ItemInventory inventory = GetComponent<ItemInventory>();
                    if (inventory != null)
                        inventory.DropItemsMarkedForDeath(transform.position, droppedItemPrefab);
                }
            }

            if (destroyWhenHealthIsZero)
                Destroy(gameObject);
            else
                gameObject.SetActive(false);
        }
    }
}