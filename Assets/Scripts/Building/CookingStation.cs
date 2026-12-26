using System;
using System.Collections.Generic;
using UnityEngine;

public class CookingStation : MonoBehaviour
{
    [Serializable] public class Recipe
    {
        public string recipeName;
        public InventoryItemData inputItem;
        [Min(1)] public int inputAmount=2;
        public InventoryItemData outputFood;
        [Min(1)] public int outputAmount=1;
        [Min(0)] public float cookingSeconds=5f;
    }

    [SerializeField] private ItemInventory playerInventory;
    [SerializeField] private List<Recipe> recipes=new List<Recipe>();
    private bool cooking;

    public bool StartCooking(int recipeIndex)
    {
        if(cooking || playerInventory==null || recipeIndex<0 || recipeIndex>=recipes.Count) return false;
        Recipe recipe=recipes[recipeIndex];
        if(recipe==null || recipe.inputItem==null || recipe.outputFood==null ||
            !playerInventory.HasItem(recipe.inputItem,recipe.inputAmount)) return false;
        if(!playerInventory.RemoveItem(recipe.inputItem,recipe.inputAmount)) return false;
        StartCoroutine(CookRoutine(recipe));
        return true;
    }

    private System.Collections.IEnumerator CookRoutine(Recipe recipe)
    {
        cooking=true;
        yield return new WaitForSeconds(Mathf.Max(.1f,recipe.cookingSeconds));
        int left=playerInventory.AddItem(recipe.outputFood,recipe.outputAmount);
        if(left>0) Debug.LogWarning("SURVIVAK: не хватило места для готовой еды; остаток потерян.");
        cooking=false;
    }
}