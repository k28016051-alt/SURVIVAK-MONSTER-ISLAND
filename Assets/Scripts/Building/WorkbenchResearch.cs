using System;
using System.Collections.Generic;
using UnityEngine;

public class WorkbenchResearch : MonoBehaviour
{
    public enum ResearchBranch { Weapons, Tools, DinosaurGear }

    [Serializable]
    public class ResearchRecipe
    {
        public string itemId;
        public string displayName;
        public ResearchBranch branch;
        [Min(0)] public int scrapCost;
        [Min(0)] public int woodCost;
        public string prerequisiteId;
    }

    [Header("Инвентарь игрока")]
    [SerializeField] private Inventory inventory;
    [Header("Чертежи. Если список пуст, загрузится стандартное дерево изучения.")]
    [SerializeField] private List<ResearchRecipe> recipes = new List<ResearchRecipe>();

    private readonly HashSet<string> unlockedItems = new HashSet<string>();
    private const string SavePrefix = "SURVIVAK_RESEARCH_";

    public Inventory PlayerInventory => inventory;
    public IReadOnlyList<ResearchRecipe> Recipes => recipes;

    private void Awake()
    {
        if (inventory == null) inventory = GetComponent<Inventory>();
        if (recipes.Count == 0) CreateDefaultTree();
        LoadResearch();
    }

    private void CreateDefaultTree()
    {
        Add("weapon_stone_spear", "Каменное копьё", ResearchBranch.Weapons, 10, 15, "");
        Add("weapon_bow", "Лук", ResearchBranch.Weapons, 20, 25, "weapon_stone_spear");
        Add("weapon_crossbow", "Арбалет", ResearchBranch.Weapons, 45, 35, "weapon_bow");
        Add("weapon_revolver", "Револьвер", ResearchBranch.Weapons, 90, 50, "weapon_crossbow");
        Add("weapon_shotgun", "Дробовик", ResearchBranch.Weapons, 150, 70, "weapon_revolver");
        Add("weapon_rifle", "Штурмовая винтовка", ResearchBranch.Weapons, 250, 100, "weapon_shotgun");
        Add("weapon_advanced_rifle", "Современная винтовка", ResearchBranch.Weapons, 400, 150, "weapon_rifle");
        Add("tool_stone_axe", "Каменный топор", ResearchBranch.Tools, 8, 15, "");
        Add("tool_stone_pickaxe", "Каменная кирка", ResearchBranch.Tools, 15, 20, "tool_stone_axe");
        Add("tool_metal_axe", "Металлический топор", ResearchBranch.Tools, 35, 30, "tool_stone_pickaxe");
        Add("tool_metal_pickaxe", "Металлическая кирка", ResearchBranch.Tools, 60, 40, "tool_metal_axe");
        Add("tool_quality_axe", "Топор высокого качества", ResearchBranch.Tools, 110, 60, "tool_metal_pickaxe");
        Add("tool_quality_pickaxe", "Кирка высокого качества", ResearchBranch.Tools, 180, 80, "tool_quality_axe");
        Add("tool_jackhammer", "Отбойный молоток", ResearchBranch.Tools, 300, 120, "tool_quality_pickaxe");
        Add("dino_saddle", "Седло динозавра", ResearchBranch.DinosaurGear, 25, 30, "");
        Add("dino_light_armor", "Лёгкая броня динозавра", ResearchBranch.DinosaurGear, 45, 20, "dino_saddle");
        Add("dino_reinforced_armor", "Усиленная броня динозавра", ResearchBranch.DinosaurGear, 100, 40, "dino_light_armor");
        Add("dino_legendary_armor", "Легендарная броня динозавра", ResearchBranch.DinosaurGear, 250, 80, "dino_reinforced_armor");
    }

    private void Add(string id, string title, ResearchBranch branch, int scrap, int wood, string prerequisite)
    {
        recipes.Add(new ResearchRecipe { itemId = id, displayName = title, branch = branch,
            scrapCost = scrap, woodCost = wood, prerequisiteId = prerequisite });
    }

    public bool IsUnlocked(string itemId) =>
        !string.IsNullOrEmpty(itemId) && unlockedItems.Contains(itemId);

    public bool IsAvailable(ResearchRecipe recipe)
    {
        if (recipe == null || IsUnlocked(recipe.itemId)) return false;
        return string.IsNullOrEmpty(recipe.prerequisiteId) || IsUnlocked(recipe.prerequisiteId);
    }

    public bool HasResources(ResearchRecipe recipe) =>
        recipe != null && inventory != null &&
        inventory.Has(ResourceNode.ResourceType.Scrap, recipe.scrapCost) &&
        inventory.Has(ResourceNode.ResourceType.Wood, recipe.woodCost);

    public string GetStatus(ResearchRecipe recipe)
    {
        if (recipe == null) return "Ошибка чертежа";
        if (IsUnlocked(recipe.itemId)) return "ИЗУЧЕНО";
        if (!IsAvailable(recipe)) return "Сначала изучи предыдущий уровень";
        if (!HasResources(recipe)) return "Не хватает ресурсов";
        return "Можно изучить";
    }

    public bool Research(string itemId)
    {
        ResearchRecipe recipe = recipes.Find(r => r != null && r.itemId == itemId);
        if (recipe == null || !IsAvailable(recipe) || !HasResources(recipe)) return false;
        if (!inventory.Spend(ResourceNode.ResourceType.Scrap, recipe.scrapCost)) return false;
        if (!inventory.Spend(ResourceNode.ResourceType.Wood, recipe.woodCost))
        {
            inventory.Add(ResourceNode.ResourceType.Scrap, recipe.scrapCost);
            return false;
        }
        unlockedItems.Add(recipe.itemId);
        PlayerPrefs.SetInt(SavePrefix + recipe.itemId, 1);
        PlayerPrefs.Save();
        Debug.Log("Изучен чертёж: " + recipe.displayName);
        return true;
    }

    private void LoadResearch()
    {
        foreach (ResearchRecipe recipe in recipes)
            if (recipe != null && !string.IsNullOrEmpty(recipe.itemId) &&
                PlayerPrefs.GetInt(SavePrefix + recipe.itemId, 0) == 1)
                unlockedItems.Add(recipe.itemId);
    }

    public void ResearchRecipeAt(int recipeIndex)
    {
        if (recipeIndex >= 0 && recipeIndex < recipes.Count)
            Research(recipes[recipeIndex].itemId);
    }
}