using System;
using System.Collections.Generic;
using UnityEngine;

public class WorkbenchCrafting : MonoBehaviour
{
    [Serializable]
    public class CraftRecipe
    {
        public string researchId;
        public string displayName;
        public InventoryItemData outputItem;
        [Min(1)] public int outputAmount = 1;
        [Min(0)] public int scrapCost;
        [Min(0)] public int woodCost;
    }

    [SerializeField] private WorkbenchResearch research;
    [SerializeField] private Inventory resources;
    [SerializeField] private ItemInventory itemInventory;
    [SerializeField] private List<CraftRecipe> recipes = new List<CraftRecipe>();

    public IReadOnlyList<CraftRecipe> Recipes => recipes;
    public Inventory Resources => resources;

    private void Awake()
    {
        if (research == null) research = GetComponent<WorkbenchResearch>();
        if (resources == null && research != null) resources = research.PlayerInventory;
        if (itemInventory == null) itemInventory = GetComponent<ItemInventory>();
        if (itemInventory == null && resources != null)
            itemInventory = resources.GetComponent<ItemInventory>();
    }

    public bool CanCraft(CraftRecipe recipe)
    {
        return recipe != null && research != null && resources != null && itemInventory != null &&
            recipe.outputItem != null && research.IsUnlocked(recipe.researchId) &&
            resources.Has(ResourceNode.ResourceType.Scrap, recipe.scrapCost) &&
            resources.Has(ResourceNode.ResourceType.Wood, recipe.woodCost);
    }

    public string GetStatus(CraftRecipe recipe)
    {
        if (recipe == null || recipe.outputItem == null) return "Не назначен предмет";
        if (research == null || !research.IsUnlocked(recipe.researchId)) return "Сначала изучи чертёж";
        if (resources == null) return "Не назначен инвентарь ресурсов";
        if (itemInventory == null) return "Не назначен инвентарь предметов";
        if (!resources.Has(ResourceNode.ResourceType.Scrap, recipe.scrapCost) ||
            !resources.Has(ResourceNode.ResourceType.Wood, recipe.woodCost)) return "Не хватает ресурсов";
        return "Можно изготовить";
    }

    public bool Craft(int recipeIndex)
    {
        if (recipeIndex < 0 || recipeIndex >= recipes.Count) return false;
        CraftRecipe recipe = recipes[recipeIndex];
        if (!CanCraft(recipe)) return false;

        // Сначала проверяем место в инвентаре, чтобы не списать ресурсы зря.
        int leftover = itemInventory.AddItem(recipe.outputItem, recipe.outputAmount);
        if (leftover > 0)
        {
            // Если часть не поместилась, убираем добавленное количество и отменяем изготовление.
            int added = recipe.outputAmount - leftover;
            RemoveAddedItem(recipe.outputItem, added);
            Debug.Log("В инвентаре недостаточно места.");
            return false;
        }

        bool scrapSpent = recipe.scrapCost == 0 || resources.Spend(ResourceNode.ResourceType.Scrap, recipe.scrapCost);
        bool woodSpent = recipe.woodCost == 0 || resources.Spend(ResourceNode.ResourceType.Wood, recipe.woodCost);
        if (!scrapSpent || !woodSpent)
        {
            if (scrapSpent && recipe.scrapCost > 0) resources.Add(ResourceNode.ResourceType.Scrap, recipe.scrapCost);
            if (woodSpent && recipe.woodCost > 0) resources.Add(ResourceNode.ResourceType.Wood, recipe.woodCost);
            RemoveAddedItem(recipe.outputItem, recipe.outputAmount);
            return false;
        }

        Debug.Log("Изготовлено: " + recipe.displayName);
        return true;
    }

    private void RemoveAddedItem(InventoryItemData item, int amount)
    {
        for (int i = itemInventory.SlotCount - 1; i >= 0 && amount > 0; i--)
        {
            ItemInventory.Slot slot = itemInventory.GetSlot(i);
            if (slot == null || slot.item != item) continue;
            int remove = Mathf.Min(amount, slot.amount);
            itemInventory.RemoveFromSlot(i, remove);
            amount -= remove;
        }
    }
}