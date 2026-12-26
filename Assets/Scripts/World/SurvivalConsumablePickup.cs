using UnityEngine;

public class SurvivalConsumablePickup : MonoBehaviour
{
    public enum ConsumableType { Food, Water }

    [Header("Настройки предмета")]
    [SerializeField] private ConsumableType type = ConsumableType.Food;
    [SerializeField, Min(1)] private float restoreAmount = 25f;
    [SerializeField] private bool destroyAfterUse = true;

    public bool TryUse(SurvivalNeeds needs)
    {
        if (needs == null) return false;
        if (type == ConsumableType.Food) needs.Eat(restoreAmount);
        else needs.Drink(restoreAmount);

        if (destroyAfterUse) Destroy(gameObject);
        return true;
    }
}