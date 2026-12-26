using System;
using UnityEngine;

[CreateAssetMenu(fileName = "CreatureLootTable", menuName = "SURVIVAK/Таблица лута существа")]
public class CreatureLootTable : ScriptableObject
{
    [Serializable]
    public class LootEntry
    {
        public InventoryItemData item;
        [Range(0f, 1f)] public float dropChance = 1f;
        [Min(1)] public int minAmount = 1;
        [Min(1)] public int maxAmount = 1;
    }

    [Header("Предметы и ресурсы")]
    public LootEntry[] entries;

    [Header("Выпадение")]
    [SerializeField] private GameObject droppedItemPrefab;
    [SerializeField, Min(0f)] private float scatterRadius = 1.2f;
    [SerializeField, Min(0f)] private float spawnHeight = .25f;

    public void DropAt(Vector3 position)
    {
        if (entries == null || entries.Length == 0) return;
        int dropIndex = 0;

        foreach (LootEntry entry in entries)
        {
            if (entry == null || entry.item == null || entry.dropChance <= 0f) continue;
            if (UnityEngine.Random.value > Mathf.Clamp01(entry.dropChance)) continue;

            int min = Mathf.Max(1, Mathf.Min(entry.minAmount, entry.maxAmount));
            int max = Mathf.Max(min, Mathf.Max(entry.minAmount, entry.maxAmount));
            int amount = UnityEngine.Random.Range(min, max + 1);
            Vector2 offset = UnityEngine.Random.insideUnitCircle * scatterRadius;
            Vector3 spawnPosition = position + new Vector3(offset.x, spawnHeight + dropIndex * .04f, offset.y);

            GameObject drop;
            if (droppedItemPrefab != null)
                drop = Instantiate(droppedItemPrefab, spawnPosition, Quaternion.identity);
            else
            {
                drop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                drop.transform.position = spawnPosition;
                drop.transform.localScale = Vector3.one * .32f;
            }

            DroppedItemPickup pickup = drop.GetComponent<DroppedItemPickup>();
            if (pickup == null) pickup = drop.AddComponent<DroppedItemPickup>();
            pickup.SetItem(entry.item, amount);
            dropIndex++;
        }
    }
}