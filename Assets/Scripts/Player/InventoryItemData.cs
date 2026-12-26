using UnityEngine;

public enum SurvivalItemType { None, Food, Water }

[CreateAssetMenu(fileName = "NewItem", menuName = "SURVIVAK/Предмет")]
public class InventoryItemData : ScriptableObject
{
    [SerializeField] private string itemName = "Новый предмет";
    [TextArea] [SerializeField] private string description;
    [SerializeField] private Sprite icon;
    [Min(1)] [SerializeField] private int maxStack = 20;
    [SerializeField] private bool loseOnDeath = false;

    [Header("Использование")]
    [SerializeField] private SurvivalItemType survivalType = SurvivalItemType.None;
    [SerializeField, Min(0)] private float restoreAmount = 0f;

    public string ItemName => itemName;
    public string Description => description;
    public Sprite Icon => icon;
    public int MaxStack => Mathf.Max(1, maxStack);
    public bool LoseOnDeath => loseOnDeath;
    public SurvivalItemType SurvivalType => survivalType;
    public float RestoreAmount => Mathf.Max(0, restoreAmount);
    public bool IsConsumable => survivalType != SurvivalItemType.None && restoreAmount > 0;
}