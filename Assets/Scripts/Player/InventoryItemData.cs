using UnityEngine;
[CreateAssetMenu(fileName="NewItem", menuName="SURVIVAK/Предмет")]
public class InventoryItemData : ScriptableObject
{
    [SerializeField] private string itemName = "Новый предмет";
    [TextArea] [SerializeField] private string description;
    [SerializeField] private Sprite icon;
    [Min(1)] [SerializeField] private int maxStack = 20;
    public string ItemName => itemName;
    public string Description => description;
    public Sprite Icon => icon;
    public int MaxStack => Mathf.Max(1, maxStack);
}