using System;
using System.Collections.Generic;
using UnityEngine;

public class WorkbenchResearch : MonoBehaviour
{
    [Serializable]
    public class ResearchRecipe
    {
        public string itemId = "stone_axe";
        public string displayName = "Каменный топор";
        [Min(0)] public int scrapCost = 25;
        [Min(0)] public int woodCost = 10;
    }

    [Header("Инвентарь игрока")]
    [SerializeField] private Inventory inventory;
    [Header("Чертежи для изучения")]
    [SerializeField] private List<ResearchRecipe> recipes = new List<ResearchRecipe>();

    private readonly HashSet<string> unlockedItems = new HashSet<string>();

    public bool IsUnlocked(string itemId) => !string.IsNullOrEmpty(itemId) && unlockedItems.Contains(itemId);

    // Передай номер рецепта из кнопки верстака.
    public void ResearchRecipeAt(int recipeIndex)
    {
        if (recipeIndex < 0 || recipeIndex >= recipes.Count)
        {
            Debug.LogWarning("Такого чертежа на верстаке нет.");
            return;
        }
        ResearchRecipe recipe = recipes[recipeIndex];
        if (recipe == null || string.IsNullOrWhiteSpace(recipe.itemId)) return;
        if (IsUnlocked(recipe.itemId))
        {
            Debug.Log($"Уже изучено: {recipe.displayName}");
            return;
        }
        if (inventory == null)
        {
            Debug.LogWarning("Назначь Inventory игрока в WorkbenchResearch.");
            return;
        }
        if (!inventory.Has(ResourceNode.ResourceType.Scrap, recipe.scrapCost) ||
            !inventory.Has(ResourceNode.ResourceType.Wood, recipe.woodCost))
        {
            Debug.Log($"Не хватает ресурсов. Нужно: скрап {recipe.scrapCost}, дерево {recipe.woodCost}.");
            return;
        }

        // Сначала проверяем оба ресурса, затем списываем их.
        if (!inventory.Spend(ResourceNode.ResourceType.Scrap, recipe.scrapCost)) return;
        if (!inventory.Spend(ResourceNode.ResourceType.Wood, recipe.woodCost))
        {
            inventory.Add(ResourceNode.ResourceType.Scrap, recipe.scrapCost);
            return;
        }

        unlockedItems.Add(recipe.itemId);
        Debug.Log($"Изучено: {recipe.displayName}. Теперь предмет можно открыть для изготовления.");
    }
}