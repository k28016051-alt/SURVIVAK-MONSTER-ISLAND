using UnityEngine;

// Контейнер затонувшего корабля. Открывается вызовом Open из системы взаимодействия.
[DisallowMultipleComponent]
public class UnderwaterLootCrate : MonoBehaviour
{
    [System.Serializable]
    private class Reward
    {
        public string resourceAssetName;
        [Min(1)] public int minAmount = 1;
        [Min(1)] public int maxAmount = 2;
        [Range(0f, 1f)] public float chance = 1f;
    }

    [SerializeField] private Reward[] rewards =
    {
        new Reward { resourceAssetName = "BossScrap", minAmount = 1, maxAmount = 3, chance = .8f },
        new Reward { resourceAssetName = "DragonScale", minAmount = 1, maxAmount = 2, chance = .2f },
        new Reward { resourceAssetName = "CreatureBone", minAmount = 2, maxAmount = 5, chance = .65f }
    };
    public bool IsOpened { get; private set; }

    public bool Open(ItemInventory inventory)
    {
        if (IsOpened || inventory == null) return false;
        bool foundAny = false;
        foreach (Reward reward in rewards)
        {
            if (reward == null || string.IsNullOrEmpty(reward.resourceAssetName) || Random.value > reward.chance) continue;
            InventoryItemData item = Resources.Load<InventoryItemData>("Items/Loot/" + reward.resourceAssetName);
            if (item == null) continue;
            int min = Mathf.Max(1, Mathf.Min(reward.minAmount, reward.maxAmount));
            int max = Mathf.Max(min, Mathf.Max(reward.minAmount, reward.maxAmount));
            int amount = Random.Range(min, max + 1);
            int remaining = inventory.AddItem(item, amount);
            if (remaining > 0) SpawnRemainder(item, remaining);
            foundAny = true;
        }
        IsOpened = true;
        Debug.Log(foundAny ? "SURVIVAK: найден лут в затонувшем ящике." : "SURVIVAK: ящик пуст.");
        return true;
    }

    private void SpawnRemainder(InventoryItemData item, int amount)
    {
        GameObject drop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        drop.name = "Underwater_Loot_Drop";
        drop.transform.position = transform.position + Vector3.up * .5f + Random.insideUnitSphere * .4f;
        drop.transform.localScale = Vector3.one * .3f;
        DroppedItemPickup pickup = drop.AddComponent<DroppedItemPickup>();
        pickup.SetItem(item, amount);
    }
}
