using UnityEngine;

/// <summary>Прототип карьера: потребляет топливо и добавляет камень/металл в инвентарь владельца.</summary>
public class QuarryMachine : MonoBehaviour
{
    [Header("Владелец и топливо")]
    [SerializeField] private Inventory ownerInventory;
    [SerializeField] private ItemInventory itemInventory;
    [SerializeField] private InventoryItemData fuelItem;

    [Header("Производство за один цикл")]
    [SerializeField, Min(1)] private int fuelPerCycle = 2;
    [SerializeField, Min(0)] private int stonePerCycle = 20;
    [SerializeField, Min(0)] private int metalPerCycle = 5;
    [SerializeField, Min(1f)] private float cycleSeconds = 60f;
    [SerializeField] private bool running;

    private float timer;
    public bool IsRunning => running;

    public void Configure(Inventory resources, ItemInventory items, InventoryItemData fuel)
    {
        ownerInventory = resources;
        itemInventory = items;
        fuelItem = fuel;
    }

    public void SetRunning(bool value) { running = value; }

    private void Update()
    {
        if (!running || ownerInventory == null || itemInventory == null || fuelItem == null) return;
        timer += Time.deltaTime;
        if (timer < cycleSeconds) return;
        timer = 0f;

        if (!itemInventory.RemoveItem(fuelItem, fuelPerCycle))
        {
            running = false;
            Debug.Log("Карьер остановлен: закончилось топливо.");
            return;
        }

        if (stonePerCycle > 0) ownerInventory.Add(ResourceNode.ResourceType.Stone, stonePerCycle);
        if (metalPerCycle > 0) ownerInventory.Add(ResourceNode.ResourceType.Metal, metalPerCycle);
    }

    public bool TryStart()
    {
        if (ownerInventory == null || itemInventory == null || fuelItem == null) return false;
        if (!itemInventory.HasItem(fuelItem, fuelPerCycle)) return false;
        running = true;
        return true;
    }
}
