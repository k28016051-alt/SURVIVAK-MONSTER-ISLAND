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
        [Min(0)] public int stoneCost;
        [Min(0)] public int fiberCost;
        [Min(0)] public int metalCost;
        [Min(0)] public int highQualityMetalCost;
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
        if (recipes.Count == 0) CreateDefaultDinosaurRecipes();
    }

    private void CreateDefaultDinosaurRecipes()
    {
        AddDefaultRecipe("dino_saddle", "Седло динозавра", "Items/DinosaurSaddle", 1, 0, 30, 0, 0, 15, 0);
        AddDefaultRecipe("dino_light_armor", "Лёгкая броня динозавра", "Items/DinosaurLightArmor", 1, 15, 10, 5, 10, 25, 0);
        AddDefaultRecipe("dino_reinforced_armor", "Усиленная броня динозавра", "Items/DinosaurReinforcedArmor", 1, 35, 15, 10, 15, 60, 0);
        AddDefaultRecipe("dino_legendary_armor", "Легендарная броня динозавра", "Items/DinosaurLegendaryArmor", 1, 100, 30, 20, 25, 100, 20);
    }

    private void AddDefaultRecipe(string id,string title,string resourcePath,int amount,int scrap,int wood,int stone,int fiber,int metal,int highQualityMetal)
    {
        InventoryItemData output=Resources.Load<InventoryItemData>(resourcePath);
        if(output==null)
        {
            Debug.LogWarning("SURVIVAK: не найден предмет экипировки "+resourcePath+". Создай ассеты через меню SURVIVAK.");
            return;
        }
        recipes.Add(new CraftRecipe
        {
            researchId=id, displayName=title, outputItem=output, outputAmount=amount,
            scrapCost=scrap, woodCost=wood, stoneCost=stone, fiberCost=fiber,
            metalCost=metal, highQualityMetalCost=highQualityMetal
        });
    }

    public bool CanCraft(CraftRecipe recipe)
    {
        return recipe != null && research != null && resources != null && itemInventory != null &&
            recipe.outputItem != null && research.IsUnlocked(recipe.researchId) &&
            resources.Has(ResourceNode.ResourceType.Scrap, recipe.scrapCost) &&
            resources.Has(ResourceNode.ResourceType.Wood, recipe.woodCost) &&
            resources.Has(ResourceNode.ResourceType.Stone, recipe.stoneCost) &&
            resources.Has(ResourceNode.ResourceType.Fiber, recipe.fiberCost) &&
            resources.Has(ResourceNode.ResourceType.Metal, recipe.metalCost) &&
            resources.Has(ResourceNode.ResourceType.HighQualityMetal, recipe.highQualityMetalCost);
    }

    public string GetStatus(CraftRecipe recipe)
    {
        if (recipe == null || recipe.outputItem == null) return "Не назначен предмет";
        if (research == null || !research.IsUnlocked(recipe.researchId)) return "Сначала изучи чертёж";
        if (resources == null) return "Не назначен инвентарь ресурсов";
        if (itemInventory == null) return "Не назначен инвентарь предметов";
        if (!resources.Has(ResourceNode.ResourceType.Scrap, recipe.scrapCost) ||
            !resources.Has(ResourceNode.ResourceType.Wood, recipe.woodCost) ||
            !resources.Has(ResourceNode.ResourceType.Stone, recipe.stoneCost) ||
            !resources.Has(ResourceNode.ResourceType.Fiber, recipe.fiberCost) ||
            !resources.Has(ResourceNode.ResourceType.Metal, recipe.metalCost) ||
            !resources.Has(ResourceNode.ResourceType.HighQualityMetal, recipe.highQualityMetalCost)) return "Не хватает ресурсов";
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

        ResourceNode.ResourceType[] types = {
            ResourceNode.ResourceType.Scrap, ResourceNode.ResourceType.Wood,
            ResourceNode.ResourceType.Stone, ResourceNode.ResourceType.Fiber,
            ResourceNode.ResourceType.Metal, ResourceNode.ResourceType.HighQualityMetal
        };
        int[] costs = { recipe.scrapCost, recipe.woodCost, recipe.stoneCost, recipe.fiberCost, recipe.metalCost, recipe.highQualityMetalCost };
        int spent = 0;
        for (int i = 0; i < types.Length; i++)
        {
            if (costs[i] == 0) { spent++; continue; }
            if (!resources.Spend(types[i], costs[i])) break;
            spent++;
        }
        if (spent != types.Length)
        {
            for (int i = 0; i < spent; i++)
                if (costs[i] > 0) resources.Add(types[i], costs[i]);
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